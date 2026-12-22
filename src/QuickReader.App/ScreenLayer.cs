using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using QuickReader.App.Interop;

namespace QuickReader.App;

/// <summary>Przezroczyste okno na cały monitor, które nigdy nie zabiera fokusu czytanej aplikacji.</summary>
public abstract class ScreenLayer : Window
{
    private readonly int _extraStyle;

    protected ScreenLayer(PixelRect monitor, int extraStyle = 0)
    {
        Monitor = monitor;
        _extraStyle = extraStyle;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        UseLayoutRounding = true;
    }

    protected PixelRect Monitor { get; }
    protected double Scale { get; private set; } = 1;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        nint handle = new WindowInteropHelper(this).Handle;
        Native.AddExStyle(handle, Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW | _extraStyle);
        OnHandleReady(handle);
        // Pierwsze ustawienie przenosi okno na właściwy monitor i może zmienić DPI, drugie poprawia rozmiar.
        Native.PlaceTopmost(handle, Monitor);
        Native.PlaceTopmost(handle, Monitor);
        Scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        Scale = newDpi.DpiScaleX;
        InvalidateVisual();
    }

    protected virtual void OnHandleReady(nint handle) { }

    /// <summary>Piksele ekranu na jednostki WPF tego okna.</summary>
    protected Rect ToDip(double x, double y, double width, double height) =>
        new((x - Monitor.X) / Scale, (y - Monitor.Y) / Scale, width / Scale, height / Scale);

    protected Rect WholeScreen => ToDip(Monitor.X, Monitor.Y, Monitor.Width, Monitor.Height);

    protected static Brush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    protected void DrawPill(DrawingContext dc, string text, Point center, double fontSize)
    {
        var formatted = new FormattedText(text, System.Globalization.CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), fontSize, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var box = new Rect(center.X - formatted.Width / 2 - 16, center.Y - formatted.Height / 2 - 8, formatted.Width + 32, formatted.Height + 16);
        dc.DrawRoundedRectangle(PillBrush, null, box, 10, 10);
        dc.DrawText(formatted, new Point(box.X + 16, box.Y + 8));
    }

    private static readonly Brush PillBrush = Frozen(Color.FromArgb(235, 32, 34, 40));
}
