namespace QuickReader.Core;

/// <summary>Dzieli wiersz na grupy słów, wybierając podział o najniższym łącznym koszcie.</summary>
public sealed class Chunker(int maxWords = 4, int maxChars = 25)
{
    private static readonly HashSet<string> Connectors = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "i", "o", "u", "w", "z", "we", "ze", "do", "na", "od", "po", "za", "ku", "że", "by", "co", "bez", "dla",
        "nad", "pod", "przy", "przez", "oraz", "lub", "ale", "nie", "się",
        "the", "an", "of", "to", "in", "on", "at", "and", "or", "for", "with", "from",
    };

    public IReadOnlyList<Chunk> Split(TextLine line)
    {
        var words = line.Words;
        int n = words.Count;
        var cost = new double[n + 1];
        var start = new int[n + 1];

        for (int end = 1; end <= n; end++)
        {
            cost[end] = double.MaxValue;
            for (int from = end - 1; from >= 0 && end - from <= maxWords; from--)
            {
                double? c = Cost(words, from, end);
                if (c is null) break; // dłuższa grupa też się nie zmieści
                if (cost[from] + c < cost[end]) (cost[end], start[end]) = (cost[from] + c.Value, from);
            }
        }

        var chunks = new List<Chunk>();
        for (int end = n; end > 0; end = start[end])
            chunks.Add(new Chunk(words.Skip(start[end]).Take(end - start[end]).ToList(), line.EndsParagraph && end == n));
        chunks.Reverse();
        return chunks;
    }

    private double? Cost(IReadOnlyList<Word> words, int from, int end)
    {
        int count = end - from;
        int chars = count - 1;
        for (int i = from; i < end; i++) chars += words[i].Text.Length;
        if (chars > maxChars && count > 1) return null;

        double cost = 1; // każda grupa kosztuje, więc niepotrzebnie krótkie przegrywają
        if (count == 1 && chars < maxChars * 0.5) cost += 1;
        for (int i = from; i < end - 1; i++)
            if (Punctuation.Classify(words[i].Text) != Pause.None) cost += 1.6;
        if (end < words.Count && Connectors.Contains(words[end - 1].Text)) cost += 1.5;
        return cost;
    }
}
