namespace QuickReader.Core;

/// <summary>Układa słowa z OCR w wiersze w kolejności czytania (jedna kolumna).</summary>
public static class LayoutAnalyzer
{
    private const double EdgeMargin = 2;

    public static IReadOnlyList<TextLine> Analyze(IEnumerable<Word> words, double regionHeight)
    {
        var rows = new List<(Box Box, List<Word> Words)>();

        // Najwyższe słowa najpierw: wyznaczają pełny zakres wiersza, do którego trafiają potem niskie znaki.
        // Wyjątkiem są znacznie wyższe od reszty, np. inicjał na dwa wiersze: te dołączają na końcu.
        var all = words.Where(w => w.Text.Length > 0).ToList();
        double medianHeight = all.Count == 0 ? 0 : all.Select(w => w.Box.Height).Order().ElementAt(all.Count / 2);
        foreach (var word in all.OrderBy(w => w.Box.Height > medianHeight * 1.8).ThenByDescending(w => w.Box.Height))
        {
            int best = -1;
            double bestOverlap = 0.5;
            for (int i = 0; i < rows.Count; i++)
            {
                double overlap = VerticalOverlap(rows[i].Box, word.Box);
                if (overlap > bestOverlap) (best, bestOverlap) = (i, overlap);
            }

            if (best < 0) rows.Add((word.Box, [word]));
            else rows[best].Words.Add(word);
        }

        var lines = rows
            .Select(r => new TextLine(r.Words.OrderBy(w => w.Box.X).ToList()))
            .Where(l => l.Text.Any(char.IsLetterOrDigit))
            .Where(l => l.Box.Y > EdgeMargin && l.Box.Bottom < regionHeight - EdgeMargin)
            .OrderBy(l => l.Box.CenterY)
            .ToList();

        return MarkParagraphs(lines);
    }

    private static double VerticalOverlap(Box a, Box b)
    {
        double common = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Y, b.Y);
        return common / Math.Max(1, Math.Min(a.Height, b.Height));
    }

    private static List<TextLine> MarkParagraphs(List<TextLine> lines)
    {
        if (lines.Count < 2) return lines;

        var pitches = lines.Zip(lines.Skip(1), (a, b) => b.Box.CenterY - a.Box.CenterY).ToList();
        double typical = pitches.Order().ElementAt((pitches.Count - 1) / 2);
        for (int i = 0; i < pitches.Count; i++)
            if (pitches[i] > typical * 1.35) lines[i] = lines[i] with { EndsParagraph = true };
        return lines;
    }
}
