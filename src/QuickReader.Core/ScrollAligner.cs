namespace QuickReader.Core;

/// <summary>Ustala, o ile pikseli przesunął się tekst między dwoma odczytami OCR.</summary>
public static class ScrollAligner
{
    private const double MinSimilarity = 0.75;
    private const int MinLength = 4;

    /// <returns>Przesunięcie w górę w pikselach albo null, gdy odczyty nie mają wspólnego tekstu.</returns>
    public static double? FindShift(IReadOnlyList<TextLine> before, IReadOnlyList<TextLine> after)
    {
        // Każda para podobnych wierszy głosuje na swoje przesunięcie. Wygrywa najliczniejsza grupa głosów,
        // więc powtórzone zdania i przyklejone nagłówki nie mylą wyniku.
        var votes = new List<(double Shift, double Weight)>();
        var similarity = new double[before.Count, after.Count];
        var bestBefore = new double[before.Count];
        var bestAfter = new double[after.Count];
        for (int i = 0; i < before.Count; i++)
            for (int j = 0; j < after.Count; j++)
            {
                if (Math.Min(before[i].Text.Length, after[j].Text.Length) < MinLength) continue;
                double s = similarity[i, j] = Similarity(before[i].Text, after[j].Text);
                bestBefore[i] = Math.Max(bestBefore[i], s);
                bestAfter[j] = Math.Max(bestAfter[j], s);
            }

        // Liczą się tylko pary najlepsze dla obu stron: „Załącznik A” przypomina „Załącznik B”, ale nim nie jest.
        for (int i = 0; i < before.Count; i++)
            for (int j = 0; j < after.Count; j++)
            {
                double s = similarity[i, j];
                if (s >= MinSimilarity && s >= Math.Max(bestBefore[i], bestAfter[j]) - 0.01)
                    votes.Add((before[i].Box.CenterY - after[j].Box.CenterY, s * s * before[i].Text.Length));
            }
        if (votes.Count == 0) return null;

        double tolerance = before.Concat(after).Select(l => l.Box.Height).Order().ElementAt((before.Count + after.Count) / 2) * 0.4;
        var best = votes.MaxBy(v => votes.Where(o => Near(o, v)).Sum(o => o.Weight));
        var group = votes.Where(o => Near(o, best)).ToList();
        return group.Sum(v => v.Shift * v.Weight) / group.Sum(v => v.Weight);

        bool Near((double Shift, double) a, (double Shift, double) b) => Math.Abs(a.Shift - b.Shift) <= tolerance;
    }

    /// <summary>Indeksy wierszy z <paramref name="after"/>, które nie zmieniły miejsca, np. przyklejony nagłówek.</summary>
    public static IReadOnlySet<int> UnmovedLines(IReadOnlyList<TextLine> before, IReadOnlyList<TextLine> after) =>
        Enumerable.Range(0, after.Count)
            .Where(j => before.Any(b => Math.Abs(b.Box.CenterY - after[j].Box.CenterY) < 3
                                        && Similarity(b.Text, after[j].Text) >= MinSimilarity))
            .ToHashSet();

    /// <summary>Indeks pierwszego wiersza, którego środek leży poniżej <paramref name="y"/>.</summary>
    public static int FirstLineBelow(IReadOnlyList<TextLine> lines, double y)
    {
        int i = 0;
        while (i < lines.Count && lines[i].Box.CenterY <= y) i++;
        return i;
    }

    public static double Similarity(string a, string b)
    {
        a = Normalize(a);
        b = Normalize(b);
        int longest = Math.Max(a.Length, b.Length);
        if (longest == 0) return 0;
        if (Math.Min(a.Length, b.Length) < longest * MinSimilarity) return 0; // i tak poniżej progu
        return 1 - (double)EditDistance(a, b) / longest;
    }

    private static string Normalize(string s) => string.Concat(s.Where(char.IsLetterOrDigit)).ToLowerInvariant();

    private static int EditDistance(string a, string b)
    {
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (int i = 1; i <= a.Length; i++)
        {
            int diagonal = row[0];
            row[0] = i;
            for (int j = 1; j <= b.Length; j++)
            {
                int substitute = diagonal + (a[i - 1] == b[j - 1] ? 0 : 1);
                diagonal = row[j];
                row[j] = Math.Min(substitute, Math.Min(row[j], row[j - 1]) + 1);
            }
        }
        return row[b.Length];
    }
}
