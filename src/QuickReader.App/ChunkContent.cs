using System.Windows.Media;
using System.Windows.Media.Imaging;
using QuickReader.Core;

namespace QuickReader.App;

/// <summary>Treść podświetlonej grupy, potrzebna do narysowania jej w innej wielkości lub czcionce.</summary>
/// <param name="EmSize">Wielkość czcionki oryginału w jednostkach WPF.</param>
/// <param name="Image">Wycinek ekranu z tą grupą; bez niego oryginalny wygląd zastępuje Segoe UI.</param>
public sealed record ChunkContent(string Text, double EmSize, Color Background, Color Foreground, ImageSource? Image = null)
{
    /// <summary>Wysokość ramki wiersza z OCR względem wielkości czcionki; zmierzona średnia dla popularnych czcionek.</summary>
    private const double BoxToEm = 1.02;

    /// <param name="fontHeight">Wysokość wiersza w pikselach, od której liczymy wielkość czcionki.</param>
    /// <param name="scale">Piksele na jednostkę WPF.</param>
    public static ChunkContent FromScreen(Frame frame, Box line, Chunk chunk, double fontHeight, double scale)
    {
        int left = Math.Clamp((int)chunk.Box.X, 0, frame.Width - 1), right = Math.Clamp((int)Math.Ceiling(chunk.Box.Right), left + 1, frame.Width);
        int top = Math.Clamp((int)line.Y, 0, frame.Height - 1), bottom = Math.Clamp((int)Math.Ceiling(line.Bottom), top + 1, frame.Height);
        int width = right - left, height = bottom - top;

        var pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
            Array.Copy(frame.Pixels, ((top + y) * frame.Width + left) * 4, pixels, y * width * 4, width * 4);
        var image = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, pixels, width * 4);
        image.Freeze();

        var (background, foreground) = Colors(pixels);
        return new ChunkContent(chunk.Text, fontHeight / BoxToEm / scale, background, foreground, image);
    }

    /// <summary>Tło to najczęstszy kolor, a tekst to najczęstszy z kolorów wyraźnie od niego różnych.</summary>
    private static (Color Background, Color Foreground) Colors(byte[] bgr)
    {
        var counts = new Dictionary<int, int>();
        for (int i = 0; i < bgr.Length; i += 4)
        {
            int color = bgr[i + 2] << 16 | bgr[i + 1] << 8 | bgr[i];
            counts[color] = counts.GetValueOrDefault(color) + 1;
        }
        var back = ToColor(counts.MaxBy(c => c.Value).Key);
        // Krawędzie liter są rozmyte, więc kolor bliższy skrajnemu liczy się bardziej niż pośrednie.
        var (best, score) = (default(Color), 0.0);
        foreach (var (key, count) in counts)
        {
            var color = ToColor(key);
            double s = count * Math.Pow(Distance(color, back), 3);
            if (s > score) (best, score) = (color, s);
        }
        if (score == 0 || Distance(best, back) < 120)
            best = back.R * 0.3 + back.G * 0.59 + back.B * 0.11 > 128 ? System.Windows.Media.Colors.Black : System.Windows.Media.Colors.White;
        return (back, best);
    }

    private static Color ToColor(int rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    private static double Distance(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
}
