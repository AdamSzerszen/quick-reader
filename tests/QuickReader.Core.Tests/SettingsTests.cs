using System.Text.Json;

namespace QuickReader.Core.Tests;

public class SettingsTests
{
    private static AppSettings With(string active, params string[] names) =>
        new() { Profiles = names.Select(n => new ReadingProfile { Name = n }).ToList(), ActiveProfile = active };

    private static IEnumerable<string> Names(AppSettings settings) => settings.Profiles.Select(p => p.Name);

    [Fact]
    public void JsonRoundTripKeepsEverything()
    {
        var night = new ReadingProfile
        {
            Name = "Żółta łódź", WordsPerMinute = 425, MaxWordsInChunk = 1, MaxCharsInChunk = 40, DimStrength = 0.85,
            LineDimStrength = 0.15, Style = HighlightStyle.Underline, Color = "#12ABEF", Padding = 9,
        };
        var settings = new AppSettings { HotkeyModifiers = 6, HotkeyKey = 50, Profiles = [new(), night], ActiveProfile = night.Name };

        string json = settings.ToJson();
        var loaded = AppSettings.FromJson(json);

        Assert.Contains("\"Żółta łódź\"", json);
        Assert.Contains("\"Underline\"", json);
        Assert.Equal((6, 50, night.Name), (loaded.HotkeyModifiers, loaded.HotkeyKey, loaded.ActiveProfile));
        Assert.Equal(settings.Profiles, loaded.Profiles);
        Assert.Equal(night, loaded.Active);
    }

    [Fact]
    public void FlatFileBecomesOneProfile()
    {
        var settings = AppSettings.FromJson(
            """{"HotkeyModifiers":5,"HotkeyKey":62,"WordsPerMinute":400,"MaxWordsInChunk":3,"DimStrength":0.8,"HotkeyText":"Ctrl+Shift+S"}""");
        Assert.Equal((5, 62), (settings.HotkeyModifiers, settings.HotkeyKey));
        Assert.Equal(new ReadingProfile { WordsPerMinute = 400, MaxWordsInChunk = 3, DimStrength = 0.8 }, Assert.Single(settings.Profiles));
        Assert.Equal(ReadingProfile.DefaultName, settings.ActiveProfile);
    }

    [Fact]
    public void OutOfRangeValuesAreClamped()
    {
        var low = new ReadingProfile { WordsPerMinute = -1, MaxWordsInChunk = 0, MaxCharsInChunk = 0, DimStrength = -1, LineDimStrength = -1, Padding = -1 };
        var high = new ReadingProfile { WordsPerMinute = 9999, MaxWordsInChunk = 99, MaxCharsInChunk = 999, DimStrength = 1, LineDimStrength = 2, Padding = 99, Style = (HighlightStyle)99 };
        Assert.Equal(new ReadingProfile { WordsPerMinute = 100, MaxWordsInChunk = 1, MaxCharsInChunk = 10, DimStrength = 0, LineDimStrength = 0, Padding = 0 }, low.Normalized());
        Assert.Equal(new ReadingProfile { WordsPerMinute = 900, MaxWordsInChunk = 8, MaxCharsInChunk = 60, DimStrength = 0.95, LineDimStrength = 0.95, Padding = 20 }, high.Normalized());
    }

    [Theory]
    [InlineData("#a1b2c3", "#A1B2C3")]
    [InlineData("red", ReadingProfile.DefaultColor)]
    [InlineData("#FFF", ReadingProfile.DefaultColor)]
    [InlineData("#80FFD54A", ReadingProfile.DefaultColor)]
    [InlineData("#12345G", ReadingProfile.DefaultColor)]
    [InlineData("#123456\n", ReadingProfile.DefaultColor)]
    public void BadColorFallsBackToDefault(string color, string expected) =>
        Assert.Equal(expected, new ReadingProfile { Color = color }.Normalized().Color);

    [Theory]
    [InlineData("""{"Profiles":null}""")]
    [InlineData("""{"Profiles":[]}""")]
    [InlineData("""{"Profiles":[null]}""")]
    [InlineData("""{"Profiles":[{"Name":null,"Color":null}],"ActiveProfile":null}""")]
    [InlineData("{}")]
    [InlineData("null")]
    public void MissingDataGivesDefaultProfile(string json)
    {
        var settings = AppSettings.FromJson(json);
        Assert.Equal(new ReadingProfile(), Assert.Single(settings.Profiles));
        Assert.Equal(ReadingProfile.DefaultName, settings.ActiveProfile);
    }

    [Fact]
    public void DuplicateNamesGetNumbers() =>
        Assert.Equal(["Nocny", "NOCNY 2", "Nocny 3"], Names(With("Nocny", "Nocny", "NOCNY", "  Nocny ").Normalized()));

    [Fact]
    public void LongNamesStayUniqueWithinLimit()
    {
        string name = new('ż', ReadingProfile.MaxNameLength);
        var names = Names(With(name, Enumerable.Repeat(name + "x", 11).ToArray()).Normalized()).ToList();
        Assert.Equal(11, names.Distinct(StringComparer.CurrentCultureIgnoreCase).Count());
        Assert.All(names, n => Assert.True(n.Length <= ReadingProfile.MaxNameLength, n));
    }

    [Theory]
    [InlineData("Nie ma", "Dzienny")]
    [InlineData(" nocny ", "Nocny")]
    public void ActiveProfileAlwaysExists(string active, string expected)
    {
        var settings = With(active, "Dzienny", "Nocny").Normalized();
        Assert.Equal((expected, expected), (settings.ActiveProfile, settings.Active.Name));
    }

    [Fact]
    public void WithActiveReplacesOnlyActiveProfile()
    {
        var before = With("Nocny", "Dzienny", "Nocny");
        var after = before.WithActive(before.Active with { Name = "Wieczorny", WordsPerMinute = 500 });
        Assert.Equal(["Dzienny", "Wieczorny"], Names(after));
        Assert.Equal(before.Profiles[0], after.Profiles[0]);
        Assert.Equal(("Wieczorny", 500), (after.ActiveProfile, after.Active.WordsPerMinute));
    }

    /// <summary>Edytowany profil ma pozostać aktywny, choć normalizacja zmienia jego nazwę.</summary>
    [Theory]
    [InlineData("Dzienny")]
    [InlineData("")]
    [InlineData("Bardzo długa nazwa profilu, która przekracza limit znaków")]
    public void WithActiveKeepsEditedProfileActiveWhenNameChanges(string name)
    {
        var before = With("Nocny", "Dzienny", "Nocny");
        var after = before.WithActive(before.Active with { Name = name, WordsPerMinute = 500 });
        Assert.Equal(2, Names(after).Distinct().Count());
        Assert.Equal(500, after.Active.WordsPerMinute);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{\"Profiles\":[")]
    [InlineData("[]")]
    [InlineData("""{"Profiles":[{"WordsPerMinute":"szybko"}]}""")]
    public void BrokenJsonThrows(string json) => Assert.ThrowsAny<JsonException>(() => AppSettings.FromJson(json));

    [Theory]
    [InlineData(-50, 100)]
    [InlineData(99, 100)]
    [InlineData(100, 100)]
    [InlineData(175, 175)]
    [InlineData(300, 300)]
    [InlineData(301, 300)]
    public void ZoomIsClamped(int zoom, int expected) =>
        Assert.Equal(expected, new ReadingProfile { Zoom = zoom }.Normalized().Zoom);

    [Theory]
    [InlineData(null, "")]
    [InlineData(" \t ", "")]
    [InlineData("  Georgia ", "Georgia")]
    public void FontFamilyIsTrimmed(string? font, string expected) =>
        Assert.Equal(expected, new ReadingProfile { FontFamily = font! }.Normalized().FontFamily);

    [Fact]
    public void JsonRoundTripKeepsFontAndZoom()
    {
        var profile = new ReadingProfile { FontFamily = "Georgia", Zoom = 175 };
        Assert.Equal(profile, AppSettings.FromJson(new AppSettings { Profiles = [profile] }.ToJson()).Active);
    }

    /// <summary>Plik z wersji bez wyboru czcionki i wielkości; null może wpisać użytkownik.</summary>
    [Theory]
    [InlineData("""{"Profiles":[{"Name":"Nocny","Padding":9}],"ActiveProfile":"Nocny"}""")]
    [InlineData("""{"Profiles":[{"Name":"Nocny","Padding":9,"FontFamily":null}],"ActiveProfile":"Nocny"}""")]
    public void ProfileWithoutFontAndZoomKeepsOriginalLook(string json)
    {
        var profile = AppSettings.FromJson(json).Active;
        Assert.Equal(("Nocny", 9, "", 100), (profile.Name, profile.Padding, profile.FontFamily, profile.Zoom));
        Assert.False(profile.RedrawsText);
    }

    [Theory]
    [InlineData("", 100, false)]
    [InlineData("", 101, true)]
    [InlineData("Georgia", 100, true)]
    [InlineData("Georgia", 200, true)]
    public void TextIsRedrawnOnlyWhenFontOrZoomChanges(string font, int zoom, bool expected) =>
        Assert.Equal(expected, new ReadingProfile { FontFamily = font, Zoom = zoom }.RedrawsText);

    [Fact]
    public void OneWordLimitGivesEveryWordItsOwnChunk()
    {
        var chunks = new Chunker(1).Split(Make.Line("dom w lesie, i kot", endsParagraph: true));
        Assert.Equal(["dom", "w", "lesie,", "i", "kot"], chunks.Select(c => c.Text));
        Assert.Equal([false, false, false, false, true], chunks.Select(c => c.EndsParagraph));
    }
}
