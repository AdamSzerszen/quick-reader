using System.Diagnostics;
using System.Drawing;
using System.IO;

namespace QuickReader.App;

/// <summary>Diagnostyka: <c>--probe x,y,w,h plik.png</c> zapisuje zrzut z ramkami słów i rozpoznany tekst.</summary>
internal static class Probe
{
    public static async Task RunAsync(PixelRect region, string outputPath)
    {
        var frame = ScreenCapture.Grab(region);
        var ocr = new OcrService();
        var clock = Stopwatch.StartNew();
        var lines = await ocr.ReadLinesAsync(frame);
        long elapsed = clock.ElapsedMilliseconds;

        using var bitmap = frame.ToBitmap();
        using (var g = Graphics.FromImage(bitmap))
            foreach (var box in lines.SelectMany(l => l.Words).Select(w => w.Box))
                g.DrawRectangle(Pens.Red, (float)box.X, (float)box.Y, (float)box.Width, (float)box.Height);
        bitmap.Save(outputPath);

        File.WriteAllLines(Path.ChangeExtension(outputPath, ".txt"),
            lines.Select(l => $"{l.Box.Y,6:0} {(l.EndsParagraph ? "¶" : " ")} {l.Text}").Prepend($"OCR: {elapsed} ms"));
    }
}
