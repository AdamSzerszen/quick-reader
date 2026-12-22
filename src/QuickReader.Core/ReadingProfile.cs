using System.Text.RegularExpressions;

namespace QuickReader.Core;

public enum HighlightStyle
{
    /// <summary>Jasne okienko w przyciemnieniu.</summary>
    Window,
    /// <summary>Okienko zabarwione jak zakreślaczem.</summary>
    Marker,
    /// <summary>Okienko z kolorową linią pod tekstem.</summary>
    Underline,
    /// <summary>Okienko w kolorowej ramce.</summary>
    Frame,
}

/// <summary>Komplet ustawień czytania, który można nazwać i przełączać.</summary>
public sealed partial record ReadingProfile
{
    public const int MinWords = 1, MaxWords = 8, MinChars = 10, MaxChars = 60, MaxPadding = 20, MaxNameLength = 40;
    public const int MinZoom = 100, MaxZoom = 300;
    public const double MaxDim = 0.95;
    public const string DefaultName = "Domyślny", DefaultColor = "#FFD54A";

    public string Name { get; init; } = DefaultName;
    public int WordsPerMinute { get; init; } = 250;
    public int MaxWordsInChunk { get; init; } = 4;
    /// <summary>Szerokość podświetlenia: najwięcej znaków w grupie.</summary>
    public int MaxCharsInChunk { get; init; } = 25;
    /// <summary>Krycie przyciemnienia reszty ekranu, 0–<see cref="MaxDim"/>.</summary>
    public double DimStrength { get; init; } = 0.7;
    /// <summary>Krycie przyciemnienia bieżącego wiersza poza grupą, 0–<see cref="MaxDim"/>.</summary>
    public double LineDimStrength { get; init; } = 0.4;
    public HighlightStyle Style { get; init; } = HighlightStyle.Window;
    /// <summary>Kolor zakreślacza, podkreślenia lub ramki jako #RRGGBB.</summary>
    public string Color { get; init; } = DefaultColor;
    /// <summary>Margines wokół podświetlonych słów w jednostkach WPF.</summary>
    public int Padding { get; init; } = 4;
    /// <summary>Czcionka podświetlonych słów; pusta oznacza oryginalny wygląd z ekranu.</summary>
    public string FontFamily { get; init; } = "";
    /// <summary>Wielkość podświetlonych słów w procentach oryginału.</summary>
    public int Zoom { get; init; } = MinZoom;

    /// <summary>Czy podświetlone słowa trzeba narysować od nowa, a nie tylko odsłonić.</summary>
    public bool RedrawsText => FontFamily.Length > 0 || Zoom > MinZoom;

    public ReadingProfile Normalized()
    {
        string name = (Name ?? "").Trim();
        if (name.Length > MaxNameLength) name = name[..MaxNameLength].Trim();
        return this with
        {
            Name = name.Length == 0 ? DefaultName : name,
            WordsPerMinute = Math.Clamp(WordsPerMinute, PacingEngine.MinWpm, PacingEngine.MaxWpm),
            MaxWordsInChunk = Math.Clamp(MaxWordsInChunk, MinWords, MaxWords),
            MaxCharsInChunk = Math.Clamp(MaxCharsInChunk, MinChars, MaxChars),
            DimStrength = Math.Clamp(DimStrength, 0, MaxDim),
            LineDimStrength = Math.Clamp(LineDimStrength, 0, MaxDim),
            Style = Enum.IsDefined(Style) ? Style : HighlightStyle.Window,
            Color = Color is not null && HexColor().IsMatch(Color) ? Color.ToUpperInvariant() : DefaultColor,
            Padding = Math.Clamp(Padding, 0, MaxPadding),
            FontFamily = (FontFamily ?? "").Trim(),
            Zoom = Math.Clamp(Zoom, MinZoom, MaxZoom),
        };
    }

    [GeneratedRegex(@"^#[0-9A-Fa-f]{6}\z")]
    private static partial Regex HexColor();
}
