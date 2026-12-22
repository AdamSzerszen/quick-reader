using System.Globalization;
using System.Windows;
using System.Windows.Media;
using QuickReader.Core;

namespace QuickReader.App;

/// <summary>Rysuje przyciemnienie i podświetlenie. Używają go nakładka oraz podgląd w ustawieniach.</summary>
public sealed class HighlightRenderer
{
    private const double Radius = 4;
    private readonly ReadingProfile _profile;
    private readonly Brush _dim, _lineDim, _marker, _accent;
    private readonly Pen _frame;
    private readonly Typeface _typeface;

    public HighlightRenderer(ReadingProfile profile)
    {
        _profile = profile.Normalized();
        var color = (Color)ColorConverter.ConvertFromString(_profile.Color);
        _dim = Solid(Colors.Black, _profile.DimStrength);
        _lineDim = Solid(Colors.Black, _profile.LineDimStrength);
        _marker = Solid(color, 0.35);
        _accent = Solid(color, 1);
        _frame = new Pen(_accent, 2);
        _frame.Freeze();
        // Segoe UI na końcu listy uzupełnia czcionkę nieobecną w systemie lub bez polskich liter.
        _typeface = new Typeface(_profile.FontFamily.Length > 0 ? $"{_profile.FontFamily}, Segoe UI" : "Segoe UI");
    }

    /// <param name="line">Bieżący wiersz, bez marginesów.</param>
    /// <param name="chunk">Podświetlona grupa słów, bez marginesów.</param>
    /// <param name="content">Treść grupy; używana tylko, gdy profil zmienia czcionkę lub wielkość.</param>
    public void Draw(DrawingContext dc, Rect screen, Rect line, Rect chunk, ChunkContent content, double pixelsPerDip)
    {
        // Wysokość bierzemy z wiersza, żeby okienko nie skakało między słowami z ogonkami i bez.
        chunk = new Rect(chunk.X, line.Y, chunk.Width, line.Height);
        var original = chunk.Size;
        // W pionie margines jest ograniczony, żeby duży nie zasłaniał sąsiednich wierszy.
        double vertical = Math.Min(_profile.Padding * 0.75, line.Height * 0.25);
        chunk.Inflate(_profile.Padding, vertical);
        line.Inflate(_profile.Padding + 2, vertical);

        dc.DrawGeometry(_dim, null, Outside(screen, line, 0));
        dc.DrawGeometry(_lineDim, null, Outside(line, chunk, Radius));
        if (_profile.RedrawsText) chunk = DrawCard(dc, screen, chunk, content, original, pixelsPerDip);

        switch (_profile.Style)
        {
            case HighlightStyle.Marker:
                dc.DrawRoundedRectangle(_marker, null, chunk, Radius, Radius);
                break;
            case HighlightStyle.Underline:
                dc.DrawRectangle(_accent, null, new Rect(chunk.X, Math.Min(chunk.Bottom, screen.Bottom - 3), chunk.Width, 3));
                break;
            case HighlightStyle.Frame:
                dc.DrawRoundedRectangle(null, _frame, chunk, Radius, Radius);
                break;
        }
    }

    /// <summary>Rysuje słowa w wybranej wielkości i czcionce na tle takim jak na stronie.</summary>
    /// <returns>Obszar karty; zakrywa całą oryginalną grupę i mieści się na ekranie.</returns>
    private Rect DrawCard(DrawingContext dc, Rect screen, Rect chunk, ChunkContent content, Size original, double pixelsPerDip)
    {
        double zoom = _profile.Zoom / 100.0;
        FormattedText? text = null;
        Size size;
        if (_profile.FontFamily.Length == 0 && content.Image is not null)
        {
            size = new Size(original.Width * zoom, original.Height * zoom);
        }
        else
        {
            text = new FormattedText(content.Text, CultureInfo.GetCultureInfo("pl-PL"), FlowDirection.LeftToRight,
                _typeface, Math.Max(1, content.EmSize * zoom), new SolidColorBrush(content.Foreground), pixelsPerDip);
            size = new Size(text.Width, text.Height);
        }

        double available = Math.Max(1, screen.Width - 2 * _profile.Padding);
        double fit = Math.Min(1, available / size.Width);
        size = new Size(size.Width * fit, size.Height * fit);

        var center = new Point(chunk.X + chunk.Width / 2, chunk.Y + chunk.Height / 2);
        double width = Math.Max(chunk.Width, size.Width + 2 * _profile.Padding), height = Math.Max(chunk.Height, size.Height + _profile.Padding);
        var card = new Rect(
            Math.Max(screen.X, Math.Min(center.X - width / 2, screen.Right - width)),
            Math.Max(screen.Y, Math.Min(center.Y - height / 2, screen.Bottom - height)), width, height);

        dc.DrawRoundedRectangle(new SolidColorBrush(content.Background), null, card, Radius, Radius);
        var place = new Rect(card.X + (width - size.Width) / 2, card.Y + (height - size.Height) / 2, size.Width, size.Height);
        if (text is null)
        {
            dc.DrawImage(content.Image, place);
        }
        else
        {
            dc.PushTransform(new MatrixTransform(fit, 0, 0, fit, place.X, place.Y));
            dc.DrawText(text, new Point());
            dc.Pop();
        }
        return card;
    }

    public void DrawEmpty(DrawingContext dc, Rect screen) => dc.DrawRectangle(_dim, null, screen);

    private static Brush Solid(Color color, double opacity)
    {
        color.A = (byte)Math.Round(255 * opacity);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>Prostokąt z wyciętym otworem.</summary>
    internal static Geometry Outside(Rect outer, Rect hole, double radius)
    {
        var g = new GeometryGroup { FillRule = FillRule.EvenOdd };
        g.Children.Add(new RectangleGeometry(outer));
        g.Children.Add(new RectangleGeometry(hole, radius, radius));
        g.Freeze();
        return g;
    }
}
