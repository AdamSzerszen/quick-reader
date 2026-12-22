using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace QuickReader.App;

/// <summary>Zrzut fragmentu ekranu; piksele BGRA bez dopełnienia wierszy.</summary>
public sealed class Frame(int width, int height, byte[] pixels)
{
    public int Width => width;
    public int Height => height;
    public byte[] Pixels => pixels;

    /// <summary>Czy obrazy są takie same, z tolerancją na migający kursor lub małą animację.</summary>
    public bool LooksLike(Frame other)
    {
        const int step = 3, tolerance = 24;
        int sampled = 0, different = 0;
        for (int y = 0; y < height; y += step)
            for (int x = 0; x < width; x += step)
            {
                int i = (y * width + x) * 4 + 1; // kanał zielony
                sampled++;
                if (Math.Abs(pixels[i] - other.Pixels[i]) > tolerance) different++;
            }
        return different <= sampled * 0.002;
    }

    public Bitmap ToBitmap()
    {
        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppRgb);
        var data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, bitmap.PixelFormat);
        Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
        bitmap.UnlockBits(data);
        return bitmap;
    }

    public static Frame FromBitmap(Bitmap bitmap)
    {
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        var pixels = new byte[bitmap.Width * bitmap.Height * 4]; // przy 32 bpp stride == szerokość * 4
        Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        bitmap.UnlockBits(data);
        return new Frame(bitmap.Width, bitmap.Height, pixels);
    }
}

public static class ScreenCapture
{
    public static Frame Grab(PixelRect r)
    {
        using var bitmap = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(bitmap))
            g.CopyFromScreen(r.X, r.Y, 0, 0, bitmap.Size);
        return Frame.FromBitmap(bitmap);
    }

    public static Frame Upscale(Frame source, int factor)
    {
        using var input = source.ToBitmap();
        using var output = new Bitmap(source.Width * factor, source.Height * factor, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(output))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(input, new Rectangle(0, 0, output.Width, output.Height));
        }
        return Frame.FromBitmap(output);
    }
}
