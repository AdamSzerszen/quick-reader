using System.Windows;
using System.Windows.Media;
using QuickReader.App.Interop;
using QuickReader.Core;

namespace QuickReader.App;

/// <summary>Przyciemnienie z jasnym wycięciem na bieżącą grupę słów. Przepuszcza mysz do okien pod spodem.</summary>
public sealed class OverlayWindow : ScreenLayer
{
    private readonly PixelRect _region;
    private readonly HighlightRenderer _renderer;
    private Box? _line;
    private Chunk? _chunk;
    private ChunkContent? _content;
    private string? _notice;
    private string _status = "";

    public OverlayWindow(PixelRect region, ReadingProfile profile)
        : base(Native.MonitorAt(region.X + region.Width / 2, region.Y + region.Height / 2), Native.WS_EX_TRANSPARENT | Native.WS_EX_LAYERED)
    {
        _region = region;
        _renderer = new HighlightRenderer(profile);
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    /// <summary>Bez wykluczenia ze zrzutów OCR widziałby przyciemniony tekst.</summary>
    public bool IsExcludedFromCapture { get; private set; }

    protected override void OnHandleReady(nint handle) => IsExcludedFromCapture = Native.ExcludeFromCapture(handle);

    /// <param name="frame">Zrzut, z którego pochodzi wiersz.</param>
    /// <param name="fontHeight">Wysokość wiersza w pikselach, od której liczymy wielkość czcionki.</param>
    public void Highlight(Frame frame, Box line, Chunk chunk, double fontHeight) => Update(() =>
    {
        (_line, _chunk, _notice) = (line, chunk, null);
        _content = ChunkContent.FromScreen(frame, line, chunk, fontHeight, Scale);
    });

    public void ClearHighlight() => Update(() => (_line, _chunk) = (null, null));
    public void ShowNotice(string? text) => Update(() => _notice = text);
    public void ShowStatus(string text) => Update(() => _status = text);

    private void Update(Action change)
    {
        change();
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        var screen = WholeScreen;
        if (_line is { } line && _chunk is { } chunk && _content is { } content)
            _renderer.Draw(dc, screen, InRegion(line), InRegion(chunk.Box), content, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        else _renderer.DrawEmpty(dc, screen);

        var region = ToDip(_region.X, _region.Y, _region.Width, _region.Height);
        if (_notice is not null)
            DrawPill(dc, _notice, new Point(region.X + region.Width / 2, region.Y + region.Height / 2), 22);
        if (_status.Length > 0)
            DrawPill(dc, _status, new Point(screen.Width / 2, screen.Height - 28), 13);
    }

    private Rect InRegion(Box box) => ToDip(_region.X + box.X, _region.Y + box.Y, box.Width, box.Height);
}
