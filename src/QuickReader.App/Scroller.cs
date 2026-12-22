using QuickReader.App.Interop;

namespace QuickReader.App;

/// <summary>Przewija okno pod kursorem i uczy się, ile pikseli daje jeden ząbek kółka.</summary>
public sealed class Scroller(PixelRect region)
{
    private const int Notch = 120;
    private const int StableSamples = 2;
    private static readonly TimeSpan FirstChangeTimeout = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan SettleTimeout = TimeSpan.FromMilliseconds(1500);
    private double? _pixelsPerUnit;

    /// <summary>Kółko działa na okno pod kursorem; prawy brzeg obszaru rzadko trafia w link.</summary>
    public void ParkCursor() => Native.SetCursorPos(ParkX, ParkY);

    private int ParkX => region.Right - Math.Min(12, region.Width / 4);
    private int ParkY => region.Y + region.Height / 2;

    /// <summary>Wielkość ruchu kółka, która nie przekroczy podanej odległości.</summary>
    public int UnitsFor(double pixels)
    {
        if (_pixelsPerUnit is not { } ratio) return pixels >= 200 ? Notch : Notch / 3;
        int units = (int)(pixels / ratio);
        return units >= Notch ? units / Notch * Notch : Math.Max(units, Notch / 6);
    }

    public void Calibrate(int units, double shift)
    {
        if (shift / units is > 0.1 and var ratio && (_pixelsPerUnit is not { } known || ratio > known)) _pixelsPerUnit = ratio;
    }

    /// <returns>Ustabilizowany obraz po ruchu albo null, gdy nic się nie przesunęło.</returns>
    public async Task<(Frame Frame, int Units)?> ScrollAsync(int units, CancellationToken ct)
    {
        if (await TryScrollAsync(units, ct) is { } frame) return (frame, units);
        // Część programów ignoruje ruch mniejszy niż pełny ząbek. W niskim obszarze pełny mógłby przeskoczyć tekst.
        if (units % Notch == 0 || region.Height < 250) return null;
        return await TryScrollAsync(Notch, ct) is { } full ? (full, Notch) : null;
    }

    /// <summary>Czeka, aż obraz przestanie się ruszać.</summary>
    public async Task<Frame> SettleAsync(Frame previous, CancellationToken ct)
    {
        long start = Environment.TickCount64;
        int stable = 0;
        while (true)
        {
            await Task.Delay(40, ct);
            var current = ScreenCapture.Grab(region);
            stable = current.LooksLike(previous) ? stable + 1 : 0;
            if (stable >= StableSamples || Environment.TickCount64 - start > SettleTimeout.TotalMilliseconds) return current;
            previous = current;
        }
    }

    private async Task<Frame?> TryScrollAsync(int units, CancellationToken ct)
    {
        while (Native.IsScrollModifierDown()) await Task.Delay(30, ct);

        // Mysz może leżeć gdziekolwiek: na czas przewijania wchodzi w obszar, a potem wraca na miejsce.
        bool borrowed = Native.GetCursorPos(out var origin) && !region.Contains(origin.X, origin.Y);
        if (borrowed) ParkCursor();
        try
        {
            return await SendWheelAsync(units, ct);
        }
        finally
        {
            // Jeśli użytkownik w tym czasie poruszył myszą, zostawiamy ją tam, gdzie jest.
            if (borrowed && Native.GetCursorPos(out var now) && now.X == ParkX && now.Y == ParkY)
                Native.SetCursorPos(origin.X, origin.Y);
        }
    }

    private async Task<Frame?> SendWheelAsync(int units, CancellationToken ct)
    {
        var before = ScreenCapture.Grab(region);
        Native.SendWheel(-units);

        long start = Environment.TickCount64;
        while (Environment.TickCount64 - start < FirstChangeTimeout.TotalMilliseconds)
        {
            await Task.Delay(40, ct);
            var current = ScreenCapture.Grab(region);
            if (!current.LooksLike(before)) return await SettleAsync(current, ct);
        }
        return null;
    }
}
