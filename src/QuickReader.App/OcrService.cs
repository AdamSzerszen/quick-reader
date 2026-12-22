using System.Runtime.InteropServices.WindowsRuntime;
using QuickReader.Core;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace QuickReader.App;

public sealed class OcrService
{
    private readonly OcrEngine _engine =
        OcrEngine.TryCreateFromUserProfileLanguages()
        ?? OcrEngine.AvailableRecognizerLanguages.Select(OcrEngine.TryCreateFromLanguage).FirstOrDefault(e => e is not null)
        ?? throw new InvalidOperationException("W systemie Windows nie ma zainstalowanego żadnego języka OCR.");

    public async Task<IReadOnlyList<TextLine>> ReadLinesAsync(Frame frame)
    {
        // Tekst ekranowy bywa za mały dla OCR; powiększenie wyraźnie poprawia wykrywanie słów.
        int scale = Math.Max(frame.Width, frame.Height) * 2 <= OcrEngine.MaxImageDimension ? 2 : 1;

        var (words, angle) = await Task.Run(async () =>
        {
            var image = scale == 1 ? frame : ScreenCapture.Upscale(frame, scale);
            using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(
                image.Pixels.AsBuffer(), BitmapPixelFormat.Bgra8, image.Width, image.Height, BitmapAlphaMode.Ignore);
            var result = await _engine.RecognizeAsync(bitmap);
            var found = result.Lines.SelectMany(l => l.Words).Select(w =>
            {
                var b = w.BoundingRect;
                return new Word(w.Text, new Box(b.X / scale, b.Y / scale, b.Width / scale, b.Height / scale));
            }).ToList();
            return (found, result.TextAngle ?? 0);
        });
        var lines = LayoutAnalyzer.Analyze(words, frame.Height);
        return angle == 0 ? lines : lines.Select(l => l with { Words = l.Words.Select(w => w with { Box = Rotate(w.Box) }).ToList() }).ToList();

        // Gdy OCR uzna tekst za przekrzywiony (czasem mylnie), podaje ramki w obrazie wyprostowanym wokół środka.
        // Wiersze układamy w wyprostowanym, a potem przenosimy ramki z powrotem na ekran.
        Box Rotate(Box box)
        {
            double cos = Math.Cos(angle * Math.PI / 180), sin = Math.Sin(angle * Math.PI / 180);
            double x = box.X + box.Width / 2 - frame.Width / 2.0, y = box.CenterY - frame.Height / 2.0;
            return box with
            {
                X = frame.Width / 2.0 + x * cos - y * sin - box.Width / 2,
                Y = frame.Height / 2.0 + x * sin + y * cos - box.Height / 2,
            };
        }
    }
}
