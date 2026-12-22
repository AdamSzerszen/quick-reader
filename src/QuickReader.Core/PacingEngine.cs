namespace QuickReader.Core;

public enum Pause { None, Clause, Sentence }

public static class Punctuation
{
    public static Pause Classify(string word)
    {
        var t = word.TrimEnd('"', '”', '’', '\'', ')', ']', '»');
        if (t.Length == 0) return Pause.None;
        return t[^1] switch
        {
            '.' or '!' or '?' or '…' => Pause.Sentence,
            ',' or ';' or ':' or '–' or '—' => Pause.Clause,
            _ => Pause.None,
        };
    }
}

/// <summary>Czas wyświetlania grupy: tempo bazowe, długość słów i oddech na interpunkcji.</summary>
public static class PacingEngine
{
    public const int MinWpm = 100, MaxWpm = 900, WpmStep = 25;
    private const double AverageWordLength = 6;

    public static TimeSpan Duration(Chunk chunk, int wpm)
    {
        double beats = chunk.Words.Sum(w => 0.4 + 0.6 * w.Text.Length / AverageWordLength);
        beats += Punctuation.Classify(chunk.Words[^1].Text) switch
        {
            Pause.Clause => 0.3,
            Pause.Sentence => 0.7,
            _ => 0,
        };
        if (chunk.EndsParagraph) beats += 0.6;
        return TimeSpan.FromMinutes(beats / Math.Clamp(wpm, MinWpm, MaxWpm));
    }
}
