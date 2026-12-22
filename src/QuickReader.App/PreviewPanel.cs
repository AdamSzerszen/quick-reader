using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using QuickReader.Core;

namespace QuickReader.App;

/// <summary>Żywy podgląd profilu na przykładowym tekście, w prawdziwym tempie czytania.</summary>
public sealed class PreviewPanel : FrameworkElement
{
    private const string Sample =
        "Wprawny czytelnik nie śledzi pojedynczych liter, lecz obejmuje wzrokiem całe grupy słów. " +
        "Podświetlenie prowadzi oczy przez tekst w równym tempie, więc rzadziej wracasz do tego, co już za tobą. " +
        "Zacznij spokojnie, a gdy poczujesz się pewnie, zwiększ prędkość o jeden krok. " +
        "Zrozumienie jest ważniejsze niż sam wynik.";
    private const double FontSize = 17, LineSpacing = 30, SideMargin = 24;
    private static readonly Typeface Face = new("Segoe UI");

    private readonly DispatcherTimer _timer = new();
    private readonly List<(TextLine Line, FormattedText Text, Point Origin)> _lines = [];
    private List<(TextLine Line, Chunk Chunk)> _steps = [];
    private ReadingProfile _profile = new();
    private HighlightRenderer _renderer = new(new ReadingProfile());
    private int _step;

    public PreviewPanel()
    {
        ClipToBounds = true;
        _timer.Tick += (_, _) => Advance();
        Loaded += (_, _) => StartTimer();
        Unloaded += (_, _) => _timer.Stop();
    }

    /// <summary>Pokazuje profil. Podświetlenie zostaje w miejscu, a nowe tempo działa od następnej grupy.</summary>
    public void Show(ReadingProfile profile)
    {
        _profile = profile.Normalized();
        _renderer = new HighlightRenderer(_profile);
        SplitIntoChunks();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        LayOutText();
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        LayOutText();
    }

    protected override void OnRender(DrawingContext dc)
    {
        var bounds = new Rect(RenderSize);
        dc.DrawRectangle(Brushes.White, null, bounds);
        foreach (var (_, text, origin) in _lines) dc.DrawText(text, origin);
        if (_steps.Count == 0) return;

        var (line, chunk) = _steps[_step];
        _renderer.Draw(dc, bounds, Bounds(line.Words), Bounds(chunk.Words),
            new ChunkContent(chunk.Text, FontSize, Colors.White, Colors.Black), VisualTreeHelper.GetDpi(this).PixelsPerDip);
    }

    private void StartTimer()
    {
        if (_steps.Count == 0) return;
        _timer.Interval = PacingEngine.Duration(_steps[_step].Chunk, _profile.WordsPerMinute);
        _timer.Start();
    }

    private void Advance()
    {
        _timer.Stop();
        if (_steps.Count == 0) return;
        _step = (_step + 1) % _steps.Count;
        InvalidateVisual();
        StartTimer();
    }

    private void LayOutText()
    {
        _lines.Clear();
        double width = ActualWidth - 2 * SideMargin;
        if (width <= 0) return;

        var rows = new List<List<string>> { new() };
        foreach (string word in Sample.Split(' '))
        {
            if (rows[^1].Count > 0 && Measure(string.Join(' ', rows[^1].Append(word))).Width > width) rows.Add([]);
            rows[^1].Add(word);
        }

        double top = (ActualHeight - rows.Count * LineSpacing) / 2;
        for (int i = 0; i < rows.Count; i++)
        {
            var text = Measure(string.Join(' ', rows[i]));
            var origin = new Point(SideMargin, top + i * LineSpacing + (LineSpacing - text.Height) / 2);
            // Ramki ciasno wokół liter, tak jak zwraca je OCR na ekranie.
            double bottom = origin.Y + text.Height + text.OverhangAfter;
            var words = new List<Word>();
            string before = "";
            foreach (string word in rows[i])
            {
                double left = Measure(before).WidthIncludingTrailingWhitespace;
                double right = Measure(before + word).WidthIncludingTrailingWhitespace;
                words.Add(new Word(word, new Box(origin.X + left, bottom - text.Extent, right - left, text.Extent)));
                before += word + " ";
            }
            _lines.Add((new TextLine(words, i == rows.Count - 1), text, origin));
        }
        SplitIntoChunks();
    }

    private void SplitIntoChunks()
    {
        var current = _steps.Count > 0 ? _steps[_step].Chunk.Words[0] : null;
        var chunker = new Chunker(_profile.MaxWordsInChunk, _profile.MaxCharsInChunk);
        _steps = _lines.SelectMany(l => chunker.Split(l.Line).Select(c => (l.Line, c))).ToList();
        _step = Math.Max(0, _steps.FindIndex(s => s.Chunk.Words.Any(w => ReferenceEquals(w, current))));
        InvalidateVisual();
    }

    private static Rect Bounds(IReadOnlyList<Word> words)
    {
        var bounds = Rect.Empty;
        foreach (var word in words) bounds.Union(new Rect(word.Box.X, word.Box.Y, word.Box.Width, word.Box.Height));
        return bounds;
    }

    private FormattedText Measure(string text) =>
        new(text, CultureInfo.GetCultureInfo("pl-PL"), FlowDirection.LeftToRight, Face, FontSize, Brushes.Black, VisualTreeHelper.GetDpi(this).PixelsPerDip);
}
