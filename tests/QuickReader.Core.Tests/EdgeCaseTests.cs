namespace QuickReader.Core.Tests;

public class ChunkerEdgeCaseTests
{
    private static List<string> Split(string text, int maxWords) =>
        new Chunker(maxWords).Split(Make.Line(text)).Select(c => c.Text).ToList();

    [Theory]
    [InlineData("Koniec")]
    [InlineData("a")]
    [InlineData("—")]
    [InlineData("* * *")]
    public void ShortestLinesMakeOneChunk(string text) => Assert.Equal([text], Split(text, 4));

    [Fact]
    public void TwoWordLimitKeepsConnectorsWithNextWord() =>
        Assert.Equal(["dom", "w lesie", "i kot"], Split("dom w lesie i kot", 2));

    [Theory]
    [InlineData(2, 3)]
    [InlineData(6, 1)]
    public void LineOfConnectorsFillsWholeChunks(int maxWords, int expectedChunks)
    {
        const string text = "i w to na do za";
        var chunks = Split(text, maxWords);
        Assert.Equal(text, string.Join(' ', chunks));
        Assert.Equal(expectedChunks, chunks.Count);
    }
}

public class PacingEdgeCaseTests
{
    [Theory]
    [InlineData(-50, PacingEngine.MinWpm)]
    [InlineData(0, PacingEngine.MinWpm)]
    [InlineData(int.MaxValue, PacingEngine.MaxWpm)]
    public void TempoIsClamped(int requested, int effective)
    {
        var chunk = new Chunk(Make.Line("dom kota").Words, false);
        Assert.Equal(PacingEngine.Duration(chunk, effective), PacingEngine.Duration(chunk, requested));
    }

    [Theory]
    [InlineData("”", Pause.None)]
    [InlineData("—", Pause.Clause)]
    [InlineData("...", Pause.Sentence)]
    public void ClassifiesWordsMadeOfPunctuation(string word, Pause expected) => Assert.Equal(expected, Punctuation.Classify(word));
}

public class LayoutEdgeCaseTests
{
    private static Word Word(string text, double x, double y, double height) => new(text, new Box(x, y, text.Length * height / 2, height));

    [Fact]
    public void NoWordsGiveNoLines() => Assert.Empty(LayoutAnalyzer.Analyze([], 400));

    [Fact]
    public void SeparatorLineIsDroppedButEndsParagraph()
    {
        var words = Make.Page(50, "raz raz", "dwa dwa", "* * *", "trzy", "cztery").SelectMany(l => l.Words);
        var lines = LayoutAnalyzer.Analyze(words, 400);
        Assert.Equal(["raz raz", "dwa dwa", "trzy", "cztery"], lines.Select(l => l.Text));
        Assert.Equal([false, true, false, false], lines.Select(l => l.EndsParagraph));
    }

    [Fact]
    public void LargeHeadingStaysSeparateFromBody()
    {
        Word[] heading = [Word("Wielki", 10, 50, 44), Word("tytuł", 160, 50, 44)];
        var words = heading.Concat(Make.Page(96, "pierwszy wiersz", "drugi wiersz").SelectMany(l => l.Words));
        Assert.Equal(["Wielki tytuł", "pierwszy wiersz", "drugi wiersz"], LayoutAnalyzer.Analyze(words, 400).Select(l => l.Text));
    }

    [Fact]
    public void DropCapDoesNotMergeBodyLines()
    {
        // Inicjał na wysokość dwóch wierszy, tekst obok niego.
        Word[] words =
        [
            Word("W", 10, 50, 50),
            Word("dawnych", 60, 50, 20), Word("czasach", 140, 50, 20),
            Word("za", 60, 80, 20), Word("lasem", 90, 80, 20),
        ];
        var lines = LayoutAnalyzer.Analyze(words, 400).Select(l => l.Text).ToList();
        Assert.Equal(2, lines.Count);
        Assert.EndsWith("dawnych czasach", lines[0]);
        Assert.EndsWith("za lasem", lines[1]);
    }

    [Fact]
    public void UnevenWordHeightsStayInTheirLines()
    {
        // Ciasna interlinia: ramki sąsiednich wierszy stykają się przez ogonki i akcenty.
        Word[] words =
        [
            Word("źródło", 10, 48, 24), Word("nas", 90, 56, 11), Word("gryzą", 130, 56, 17),
            Word("same", 10, 78, 11), Word("Łąki", 60, 70, 24), Word("oraz", 120, 78, 11),
        ];
        Assert.Equal(["źródło nas gryzą", "same Łąki oraz"], LayoutAnalyzer.Analyze(words, 400).Select(l => l.Text));
    }
}

public class ScrollAlignerEdgeCaseTests
{
    private static readonly string[] Text =
        ["Stary latarnik opisał w dzienniku", "zardzewiały kompas i zwój lin", "a potem wrócił do domu", "Młoda badaczka zauważyła światło"];

    [Fact]
    public void EmptyReadingHasNoShift()
    {
        var page = Make.Page(50, Text);
        Assert.Null(ScrollAligner.FindShift([], []));
        Assert.Null(ScrollAligner.FindShift(page, []));
        Assert.Null(ScrollAligner.FindShift([], page));
    }

    [Theory]
    [InlineData(12)]
    [InlineData(30)]
    public void FindsShiftOfAboutOneLine(double shift) =>
        Assert.Equal(shift, ScrollAligner.FindShift(Make.Page(100, Text), Make.Page(100 - shift, Text))!.Value, 1);

    [Fact]
    public void ManyIdenticalLinesDoNotHideTheShift()
    {
        string[] page = [Text[0], .. Enumerable.Repeat("brak danych", 8), Text[1]];
        Assert.Equal(60, ScrollAligner.FindShift(Make.Page(200, page), Make.Page(140, page))!.Value, 1);
    }

    [Fact]
    public void NumberedLinesDoNotHideTheShift()
    {
        // Spis treści: wiersze różnią się jednym znakiem, ale każdy ma dokładnie jeden identyczny odpowiednik.
        var items = Enumerable.Range('A', 15).Select(c => $"Załącznik {(char)c}").ToArray();
        var before = Make.Page(50, items[..10]);
        var after = Make.Page(50, items[5..]);
        Assert.Equal(150, ScrollAligner.FindShift(before, after)!.Value, 1);
    }

    [Fact]
    public void VeryShortLinesDoNotOutvoteLongOne()
    {
        var before = Make.Page(200, "Tak", "Nie", "Tak", Text[0], "Nie", "Tak");
        var after = Make.Page(110, "Tak", "Nie", "Tak", Text[0], "Nie", "Tak");
        Assert.Equal(90, ScrollAligner.FindShift(before, after)!.Value, 1);
    }

    [Fact]
    public void FirstLineBelowStaysInBounds()
    {
        var lines = Make.Page(50, Text); // środki: 60, 90, 120, 150
        Assert.Equal(0, ScrollAligner.FirstLineBelow([], 100));
        Assert.Equal(0, ScrollAligner.FirstLineBelow(lines, -500));
        Assert.Equal(1, ScrollAligner.FirstLineBelow(lines, 60));
        Assert.Equal(3, ScrollAligner.FirstLineBelow(lines, 149));
        Assert.Equal(lines.Count, ScrollAligner.FirstLineBelow(lines, 5000));
    }
}
