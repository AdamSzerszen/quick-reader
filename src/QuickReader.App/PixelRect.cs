namespace QuickReader.App;

/// <summary>Prostokąt ekranu w fizycznych pikselach.</summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
    public bool Contains(int x, int y) => x >= X && x < Right && y >= Y && y < Bottom;

    public static PixelRect Parse(string text)
    {
        var p = text.Split(',').Select(int.Parse).ToArray();
        return new PixelRect(p[0], p[1], p[2], p[3]);
    }
}
