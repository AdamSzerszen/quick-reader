namespace QuickReader.Core.Tests;

internal static class Make
{
    /// <summary>Wiersz o wysokości 20 px, znak ma 10 px szerokości.</summary>
    public static TextLine Line(string text, double y = 100, bool endsParagraph = false)
    {
        double x = 10;
        var words = new List<Word>();
        foreach (var t in text.Split(' '))
        {
            words.Add(new Word(t, new Box(x, y, t.Length * 10, 20)));
            x += (t.Length + 1) * 10;
        }
        return new TextLine(words, endsParagraph);
    }

    public static List<TextLine> Page(double top, params string[] lines) =>
        lines.Select((t, i) => Line(t, top + i * 30)).ToList();
}

public class ChunkerTests
{
    private const string Sentence = "Stary latarnik opisał w dzienniku zardzewiały kompas i zwój lin, a potem wrócił do domu przez las.";

    [Fact]
    public void KeepsEveryWordInOrderWithinLimits()
    {
        var chunks = new Chunker(4, 25).Split(Make.Line(Sentence));
        Assert.Equal(Sentence, string.Join(' ', chunks.Select(c => c.Text)));
        Assert.All(chunks, c => Assert.True(c.Words.Count <= 4 && c.Text.Length <= 25, c.Text));
    }

    [Fact]
    public void BreaksAtPunctuationAndNotAfterConnectors()
    {
        var chunks = new Chunker(4, 25).Split(Make.Line(Sentence)).Select(c => c.Text).ToList();
        Assert.Contains(chunks, c => c.EndsWith("lin,"));
        Assert.DoesNotContain(chunks, c => c.EndsWith(" w") || c.EndsWith(" i") || c.EndsWith(" a") || c.EndsWith(" do"));
    }

    [Fact]
    public void VeryLongWordGetsItsOwnChunk()
    {
        var chunks = new Chunker(4, 25).Split(Make.Line("To konstantynopolitańczykowianeczka właśnie"));
        Assert.Contains(chunks, c => c.Text == "konstantynopolitańczykowianeczka");
    }

    [Fact]
    public void OnlyLastChunkEndsParagraph()
    {
        var chunks = new Chunker().Split(Make.Line(Sentence, endsParagraph: true));
        Assert.True(chunks[^1].EndsParagraph);
        Assert.All(chunks.SkipLast(1), c => Assert.False(c.EndsParagraph));
    }
}

public class PacingTests
{
    private static Chunk Chunk(string text, bool paragraph = false) => new(Make.Line(text).Words, paragraph);

    [Fact]
    public void AverageWordsMatchRequestedTempo() =>
        Assert.Equal(60_000 * 2 / 250.0, PacingEngine.Duration(Chunk("abcdef abcdef"), 250).TotalMilliseconds, 1);

    [Fact]
    public void PunctuationAndParagraphsAddTime()
    {
        double plain = PacingEngine.Duration(Chunk("dom kota1"), 250).TotalMilliseconds;
        double clause = PacingEngine.Duration(Chunk("dom kota,"), 250).TotalMilliseconds;
        double sentence = PacingEngine.Duration(Chunk("dom kota."), 250).TotalMilliseconds;
        double paragraph = PacingEngine.Duration(Chunk("dom kota.", true), 250).TotalMilliseconds;
        Assert.True(plain < clause && clause < sentence && sentence < paragraph);
    }

    [Theory]
    [InlineData("koniec.”", Pause.Sentence)]
    [InlineData("(tak),", Pause.Clause)]
    [InlineData("słowo", Pause.None)]
    public void ClassifiesPunctuation(string word, Pause expected) => Assert.Equal(expected, Punctuation.Classify(word));
}

public class LayoutTests
{
    [Fact]
    public void OrdersShuffledWordsIntoLines()
    {
        var words = Make.Page(50, "ala ma kota", "a kot ma alę").SelectMany(l => l.Words).Reverse();
        var lines = LayoutAnalyzer.Analyze(words, 400);
        Assert.Equal(["ala ma kota", "a kot ma alę"], lines.Select(l => l.Text));
    }

    [Fact]
    public void ShortGlyphsStayInTheirLine()
    {
        Word[] words = [new("dom", new Box(10, 50, 30, 20)), new("—", new Box(50, 60, 10, 2)), new("las", new Box(70, 50, 30, 20))];
        Assert.Equal("dom — las", Assert.Single(LayoutAnalyzer.Analyze(words, 400)).Text);
    }

    [Fact]
    public void DropsLinesCutByTheEdge()
    {
        var words = Make.Page(0, "ucięty górny", "cały wiersz", "ucięty dolny").SelectMany(l => l.Words);
        Assert.Equal("cały wiersz", Assert.Single(LayoutAnalyzer.Analyze(words, 80)).Text);
    }

    [Fact]
    public void MarksParagraphAtLargerGap()
    {
        var words = Make.Page(50, "raz raz", "dwa dwa", "trzy trzy").Concat(Make.Page(170, "nowy akapit", "dalej tekst")).SelectMany(l => l.Words);
        Assert.Equal([false, false, true, false, false], LayoutAnalyzer.Analyze(words, 600).Select(l => l.EndsParagraph));
    }
}

public class ScrollAlignerTests
{
    private static readonly string[] Text =
    [
        "Stary latarnik opisał w dzienniku", "zardzewiały kompas i zwój lin", "a potem wrócił do domu",
        "Młoda badaczka zauważyła światło", "nad zatoką o samym świcie", "i nikt jej w to nie uwierzył",
    ];

    [Fact]
    public void FindsShiftDespiteOcrTypos()
    {
        var before = Make.Page(200, Text[..4]);
        var after = Make.Page(50, ["zardzewialy kornpas i zwój lin", "a potem wrócił do dornu", .. Text[3..]]);
        double? shift = ScrollAligner.FindShift(before, after);
        Assert.Equal(180, shift!.Value, 1);

        // Ostatni przeczytany był trzeci wiersz, więc wznawiamy od czwartego.
        double y = before[2].Box.CenterY - shift.Value + 8;
        Assert.Equal(Text[3], after[ScrollAligner.FirstLineBelow(after, y)].Text);
    }

    [Fact]
    public void IgnoresStickyHeaderAndRepeatedLines()
    {
        var header = Make.Line("Przyklejony nagłówek strony", 10);
        List<TextLine> before = [header, .. Make.Page(200, Text)];
        List<TextLine> after = [header, .. Make.Page(110, [.. Text[1..], Text[0]])];
        Assert.Equal(120, ScrollAligner.FindShift(before, after)!.Value, 1);
    }

    [Fact]
    public void FindsUnmovedHeader()
    {
        var header = Make.Line("Przyklejony nagłówek strony", 10);
        List<TextLine> before = [header, .. Make.Page(200, Text[..3])];
        List<TextLine> after = [header, .. Make.Page(200, Text[3..])];
        Assert.Equal([0], ScrollAligner.UnmovedLines(before, after));
    }

    [Fact]
    public void NoCommonTextMeansNewPage() =>
        Assert.Null(ScrollAligner.FindShift(Make.Page(50, Text[..3]), Make.Page(50, Text[3..])));

    [Fact]
    public void UnchangedPageHasZeroShift() =>
        Assert.Equal(0, ScrollAligner.FindShift(Make.Page(50, Text), Make.Page(50, Text))!.Value, 1);
}
