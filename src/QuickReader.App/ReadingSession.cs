using System.Diagnostics;
using System.Windows.Input;
using QuickReader.App.Interop;
using QuickReader.Core;

namespace QuickReader.App;

/// <summary>Jedno czytanie zaznaczonego obszaru: OCR, prowadzenie wzroku i przewijanie aż do końca tekstu.</summary>
public sealed class ReadingSession(PixelRect region, SettingsStore settings, HotkeyService hotkeys, OcrService ocr, Action<string> log)
{
    private const double ScrollThreshold = 0.65, ScrollTarget = 0.15;
    private const int MaxEmptyScreens = 12;

    private readonly OverlayWindow _overlay = new(region, settings.Current.Active);
    private readonly Scroller _scroller = new(region);
    private readonly Chunker _chunker = new(settings.Current.Active.MaxWordsInChunk, settings.Current.Active.MaxCharsInChunk);
    private readonly CancellationTokenSource _cancel = new();
    private int _wpm = settings.Current.Active.WordsPerMinute;
    private readonly string _profileName = settings.Current.Active.Name;
    private bool _paused, _tempoChanged, _blocked, _canScroll = true;
    /// <summary>Dolna krawędź przyklejonego nagłówka strony, pod którym tekst jest niewidoczny.</summary>
    private double _headerBottom;

    private Frame _frame = null!;
    private IReadOnlyList<TextLine> _lines = [];
    /// <summary>Następny wiersz do przeczytania.</summary>
    private int _next;

    public void Stop() => _cancel.Cancel();

    public async Task RunAsync()
    {
        var ct = _cancel.Token;
        var keys = new[]
        {
            hotkeys.Register(ModifierKeys.None, Key.Escape, Stop),
            hotkeys.Register(ModifierKeys.None, Key.Space, TogglePause),
            hotkeys.Register(ModifierKeys.None, Key.Up, () => ChangeTempo(+PacingEngine.WpmStep), allowRepeat: true),
            hotkeys.Register(ModifierKeys.None, Key.Down, () => ChangeTempo(-PacingEngine.WpmStep), allowRepeat: true),
        };
        try
        {
            _overlay.Show();
            if (!_overlay.IsExcludedFromCapture)
                throw new InvalidOperationException("System nie pozwala ukryć nakładki przed OCR (wymagany Windows 10 w wersji 2004 lub nowszy).");
            UpdateStatus();
            await ReadAsync(ct);
        }
        catch (OperationCanceledException) { log("# przerwane przez użytkownika"); }
        finally
        {
            foreach (var key in keys) key?.Dispose();
            _overlay.Close();
            // Profil przełączony w trakcie czytania zachowuje własne tempo.
            if (_tempoChanged && settings.Current.Active.Name == _profileName)
                settings.Save(settings.Current.WithActive(settings.Current.Active with { WordsPerMinute = _wpm }));
        }
    }

    private async Task ReadAsync(CancellationToken ct)
    {
        _overlay.ShowNotice("Rozpoznaję tekst…");
        _scroller.ParkCursor();
        await Task.Delay(150, ct); // okno wyboru i podświetlenie pod kursorem muszą zniknąć ze zrzutu
        _frame = ScreenCapture.Grab(region);
        _lines = await ocr.ReadLinesAsync(_frame);
        if (_lines.Count == 0)
        {
            await NoticeAsync("Nie znalazłem tekstu w tym obszarze", ct);
            return;
        }
        if (Native.IsBlockedByElevation(region.X + region.Width / 2, region.Y + region.Height / 2))
        {
            _blocked = true;
            _canScroll = false;
            await NoticeAsync("To okno działa jako administrator: przeczytam tylko widoczny tekst", ct);
        }
        for (int i = 3; i > 0; i--)
        {
            _overlay.ShowNotice(i.ToString());
            await Task.Delay(600, ct);
        }

        while (true)
        {
            if (_canScroll && NeedsScroll) await ScrollAsync(ct);
            if (_next >= _lines.Count) break;
            await ReadLineAsync(ct);
        }
        log("# koniec tekstu");
        await NoticeAsync("Koniec tekstu", ct);
    }

    private bool NeedsScroll =>
        _next >= _lines.Count || (_next > 0 && _lines[_next - 1].Box.Bottom > region.Height * ScrollThreshold);

    private async Task ReadLineAsync(CancellationToken ct)
    {
        var line = _lines[_next];
        var chunks = _chunker.Split(line);
        for (int i = 0; i < chunks.Count; i++)
        {
            _overlay.Highlight(_frame, line.Box, chunks[i], FontHeight(line.Box.Height));
            await HoldAsync(chunks[i], ct);
            if (!_paused) continue;

            await WaitWhilePausedAsync(ct);
            if (await ResyncAsync(ct))
            {
                _canScroll = !_blocked; // po ręcznym powrocie w górę znów jest co przewijać
                if (_next >= _lines.Count) return;
                bool sameLine = ScrollAligner.Similarity(line.Text, _lines[_next].Text) > 0.75;
                line = _lines[_next];
                chunks = _chunker.Split(line);
                i = sameLine ? Math.Min(i, chunks.Count - 1) : 0;
            }
            i--; // po pauzie pokaż tę samą grupę od nowa
        }
        log(line.Text);
        _next++;
    }

    /// <summary>Ramka wiersza bez ogonków jest niższa, więc zwykły tekst dostaje wysokość typową dla strony.</summary>
    private double FontHeight(double lineHeight)
    {
        double typical = _lines.Select(l => l.Box.Height).Order().ElementAt(_lines.Count / 2);
        return Math.Abs(lineHeight - typical) < typical * 0.25 ? typical : lineHeight;
    }

    /// <summary>Czeka przez czas grupy. Zmiana tempa działa od razu, a pauza przerywa czekanie.</summary>
    private async Task HoldAsync(Chunk chunk, CancellationToken ct)
    {
        double progress = 0;
        long last = Stopwatch.GetTimestamp();
        while (progress < 1 && !_paused)
        {
            await Task.Delay(10, ct);
            long now = Stopwatch.GetTimestamp();
            progress += Stopwatch.GetElapsedTime(last, now) / PacingEngine.Duration(chunk, _wpm);
            last = now;
        }
    }

    private async Task WaitWhilePausedAsync(CancellationToken ct)
    {
        while (_paused) await Task.Delay(30, ct);
    }

    /// <summary>Stronę mógł w międzyczasie przewinąć użytkownik; odszukujemy wtedy miejsce, w którym skończyliśmy.</summary>
    /// <returns>Czy obraz się zmienił i wiersze zostały odczytane od nowa.</returns>
    private async Task<bool> ResyncAsync(CancellationToken ct)
    {
        var frame = ScreenCapture.Grab(region);
        if (frame.LooksLike(_frame)) return false;
        frame = await _scroller.SettleAsync(frame, ct);
        await AdoptAsync(frame, ct);
        return true;
    }

    /// <summary>Odczytuje nowy obraz i ustawia następny wiersz tam, gdzie przerwano czytanie.</summary>
    /// <returns>Przesunięcie tekstu albo null, gdy nie ma wspólnej treści.</returns>
    private async Task<double?> AdoptAsync(Frame frame, CancellationToken ct)
    {
        var lines = await ocr.ReadLinesAsync(frame);
        ct.ThrowIfCancellationRequested();

        double? shift = ScrollAligner.FindShift(_lines, lines);
        var unmoved = ScrollAligner.UnmovedLines(_lines, lines);
        int header = 0;
        while (unmoved.Contains(header)) header++;

        // Bez ruchu stoi tylko nagłówek, a reszta się wymieniła: to nowa treść, a nie ta sama strona.
        if (shift is { } still && Math.Abs(still) < 3 && unmoved.Count < 0.8 * Math.Max(_lines.Count, lines.Count)) shift = null;

        if (shift is { } s)
        {
            double y = _next > 0
                ? _lines[_next - 1].Box.CenterY + _lines[_next - 1].Box.Height * 0.4
                : _lines[0].Box.CenterY - _lines[0].Box.Height * 0.4;
            if (_next > 0 && Math.Abs(s) >= 3) _headerBottom = header > 0 ? lines[header - 1].Box.Bottom : 0;
            _next = ScrollAligner.FirstLineBelow(lines, y - s);
        }
        else
        {
            _next = header;
        }
        (_frame, _lines) = (frame, lines);
        return shift;
    }

    private async Task ScrollAsync(CancellationToken ct)
    {
        _overlay.ClearHighlight();
        for (int empty = 0; empty < MaxEmptyScreens; empty++)
        {
            if (!await ScrollOnceAsync(ct)) break;
            if (_next < _lines.Count) return;
            // Sam obrazek lub pusta przestrzeń: przewijaj dalej, aż pojawi się tekst.
        }
        _canScroll = false;
    }

    /// <returns>False, gdy strona już się nie przesuwa, czyli to koniec tekstu.</returns>
    private async Task<bool> ScrollOnceAsync(CancellationToken ct)
    {
        await WaitWhilePausedAsync(ct);
        if (await ResyncAsync(ct) && !NeedsScroll) return true;

        // Ostatni przeczytany wiersz ma trafić w górną część obszaru, ale nie pod przyklejony nagłówek.
        // Pierwszy ruch w sesji to jeden ząbek kółka: dopiero on pokazuje, ile pikseli przewija dany program.
        double distance = 0;
        if (_next > 0)
        {
            var last = _lines[_next - 1].Box;
            double target = Math.Max(region.Height * ScrollTarget, Math.Min(_headerBottom + last.Height * 1.5, region.Height * 0.4));
            distance = last.Bottom - target;
        }
        if (_next >= _lines.Count && distance < region.Height * 0.2) distance = region.Height * 0.5;

        var clock = Stopwatch.StartNew();
        if (await _scroller.ScrollAsync(_scroller.UnitsFor(distance), ct) is not { } moved)
        {
            log("# strona się nie przesuwa");
            return false;
        }
        long scrolled = clock.ElapsedMilliseconds;
        double? shift = await AdoptAsync(moved.Frame, ct);
        log($"# przewinięcie {moved.Units}: {shift?.ToString("0") ?? "brak wspólnego tekstu"} px, {scrolled} ms + OCR {clock.ElapsedMilliseconds - scrolled} ms");

        if (shift is { } s)
        {
            _scroller.Calibrate(moved.Units, s);
            if (Math.Abs(s) < 3)
            {
                // Zmieniło się tylko tło. Wolny program mógł jeszcze nie zareagować na kółko.
                await Task.Delay(400, ct);
                double before = _lines.Count > 0 ? _lines[0].Box.Y : 0;
                return await ResyncAsync(ct) && _lines.Count > 0 && Math.Abs(_lines[0].Box.Y - before) >= 3;
            }
        }
        return true;
    }

    private async Task NoticeAsync(string text, CancellationToken ct)
    {
        _overlay.ClearHighlight();
        _overlay.ShowNotice(text);
        await Task.Delay(1500, ct);
    }

    private void TogglePause()
    {
        _paused = !_paused;
        UpdateStatus();
    }

    private void ChangeTempo(int delta)
    {
        _tempoChanged = true;
        _wpm = Math.Clamp(_wpm + delta, PacingEngine.MinWpm, PacingEngine.MaxWpm);
        UpdateStatus();
    }

    private void UpdateStatus() => _overlay.ShowStatus(
        $"{(_paused ? "Pauza  ·  " : "")}{_profileName}  ·  {_wpm} słów/min  ·  ↑↓ tempo  ·  Spacja: {(_paused ? "czytaj" : "pauza")}  ·  Esc: koniec");
}
