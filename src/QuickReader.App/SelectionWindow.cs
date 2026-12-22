using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using QuickReader.App.Interop;

namespace QuickReader.App;

/// <summary>Wybór prostokąta do czytania, jak w narzędziu Wycinanie.</summary>
public sealed class SelectionWindow : ScreenLayer
{
    private const int MinWidthPx = 120, MinHeightPx = 60;
    private static readonly Brush Dim = Frozen(Color.FromArgb(110, 0, 0, 0));
    // Alfa 1: niewidoczne, ale w odróżnieniu od pełnej przezroczystości nadal odbiera mysz.
    private static readonly Brush Catcher = Frozen(Color.FromArgb(1, 0, 0, 0));
    private static readonly Pen Border = new(Frozen(Color.FromRgb(90, 170, 255)), 2);

    private readonly TaskCompletionSource<PixelRect?> _result = new();
    private Native.POINT? _anchor;
    private Native.POINT _current;

    private SelectionWindow(PixelRect monitor) : base(monitor) => Cursor = Cursors.Cross;

    /// <returns>Zaznaczony obszar albo null po rezygnacji (Esc lub prawy przycisk).</returns>
    public static async Task<PixelRect?> PickAsync(HotkeyService hotkeys)
    {
        Native.GetCursorPos(out var p);
        var window = new SelectionWindow(Native.MonitorAt(p.X, p.Y));
        using var escape = hotkeys.Register(ModifierKeys.None, Key.Escape, () => window._result.TrySetResult(null));
        window.Closed += (_, _) => window._result.TrySetResult(null);
        window.Show();
        var result = await window._result.Task;
        window.Close();
        return result;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Native.GetCursorPos(out _current);
        _anchor = _current;
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_anchor is null) return;
        Native.GetCursorPos(out _current);
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (_anchor is null) return;
        Native.GetCursorPos(out _current);
        var r = Selected();
        _anchor = null;
        ReleaseMouseCapture();
        InvalidateVisual();
        if (r.Width >= MinWidthPx && r.Height >= MinHeightPx) _result.TrySetResult(r);
    }

    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e) => _result.TrySetResult(null);

    private PixelRect Selected()
    {
        var a = _anchor!.Value;
        int left = Math.Max(Monitor.X, Math.Min(a.X, _current.X)), top = Math.Max(Monitor.Y, Math.Min(a.Y, _current.Y));
        int right = Math.Min(Monitor.Right, Math.Max(a.X, _current.X)), bottom = Math.Min(Monitor.Bottom, Math.Max(a.Y, _current.Y));
        return new PixelRect(left, top, right - left, bottom - top);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var screen = WholeScreen;
        if (_anchor is null)
        {
            dc.DrawRectangle(Dim, null, screen);
            DrawPill(dc, "Zaznacz obszar do czytania (jedną kolumnę)  ·  Esc: anuluj", new Point(screen.Width / 2, 60), 16);
            return;
        }
        var r = Selected();
        var hole = ToDip(r.X, r.Y, r.Width, r.Height);
        dc.DrawGeometry(Dim, null, HighlightRenderer.Outside(screen, hole, 0));
        dc.DrawRectangle(Catcher, Border, hole);
    }
}
