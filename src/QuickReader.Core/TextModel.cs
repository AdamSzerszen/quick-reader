namespace QuickReader.Core;

/// <summary>Prostokąt w fizycznych pikselach, względem lewego górnego rogu czytanego obszaru.</summary>
public readonly record struct Box(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;
    public double Bottom => Y + Height;
    public double CenterY => Y + Height / 2;

    public Box Union(Box o)
    {
        double x = Math.Min(X, o.X), y = Math.Min(Y, o.Y);
        return new Box(x, y, Math.Max(Right, o.Right) - x, Math.Max(Bottom, o.Bottom) - y);
    }

    public static Box Around(IEnumerable<Box> boxes) => boxes.Aggregate((a, b) => a.Union(b));
}

public sealed record Word(string Text, Box Box);

public sealed record TextLine(IReadOnlyList<Word> Words, bool EndsParagraph = false)
{
    // Liczone z bieżących słów: wartość zapamiętana w polu przeszłaby przez „with” nieaktualna.
    public Box Box => Box.Around(Words.Select(w => w.Box));
    public string Text => string.Join(' ', Words.Select(w => w.Text));
}

public sealed record Chunk(IReadOnlyList<Word> Words, bool EndsParagraph)
{
    public Box Box { get; } = Box.Around(Words.Select(w => w.Box));
    public string Text => string.Join(' ', Words.Select(w => w.Text));
}
