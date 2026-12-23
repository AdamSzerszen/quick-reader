using System.Text.Json;
using System.Text.Json.Serialization;

namespace QuickReader.Core;

/// <summary>Ustawienia programu. Zawsze zawierają co najmniej jeden profil, a nazwy profili są unikalne.</summary>
public sealed record AppSettings
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        IgnoreReadOnlyProperties = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Wartości System.Windows.Input.ModifierKeys i Key; domyślnie Ctrl+Alt+R.</summary>
    public int HotkeyModifiers { get; init; } = 3;
    public int HotkeyKey { get; init; } = 61;
    public AppLanguage Language { get; init; } = AppLanguage.System;
    public string ActiveProfile { get; init; } = ReadingProfile.DefaultName;
    public IReadOnlyList<ReadingProfile> Profiles { get; init; } = [new ReadingProfile()];

    [JsonIgnore]
    public ReadingProfile Active => Profiles.FirstOrDefault(p => SameName(p.Name, ActiveProfile)) ?? Profiles[0];

    public static bool SameName(string a, string b) => string.Equals(a.Trim(), b.Trim(), StringComparison.CurrentCultureIgnoreCase);

    /// <summary>Podmienia aktywny profil, także gdy zmieniła się jego nazwa.</summary>
    public AppSettings WithActive(ReadingProfile profile)
    {
        var active = Active;
        // Nazwę ustalamy przed szukaniem aktywnego profilu, inaczej po zmianie na zajętą trafilibyśmy w inny.
        profile = profile.Normalized();
        profile = profile with { Name = UniqueName(profile.Name, Profiles.Where(p => !ReferenceEquals(p, active)).Select(p => p.Name)) };
        return (this with
        {
            Profiles = Profiles.Select(p => ReferenceEquals(p, active) ? profile : p).ToList(),
            ActiveProfile = profile.Name,
        }).Normalized();
    }

    /// <summary>Nazwa wolna wśród profili: „Nocny”, „Nocny 2”, „Nocny 3”…</summary>
    public static string UniqueName(string wanted, IEnumerable<string> taken)
    {
        var used = taken.ToList();
        string name = wanted;
        for (int i = 2; used.Any(u => SameName(u, name)); i++)
        {
            string suffix = $" {i}";
            name = wanted[..Math.Min(wanted.Length, ReadingProfile.MaxNameLength - suffix.Length)] + suffix;
        }
        return name;
    }

    public AppSettings Normalized()
    {
        var profiles = new List<ReadingProfile>();
        foreach (var profile in (Profiles ?? []).Where(p => p is not null).Select(p => p.Normalized()))
            profiles.Add(profile with { Name = UniqueName(profile.Name, profiles.Select(p => p.Name)) });
        if (profiles.Count == 0) profiles.Add(new ReadingProfile());

        var active = profiles.FirstOrDefault(p => SameName(p.Name, ActiveProfile ?? "")) ?? profiles[0];
        return this with
        {
            Profiles = profiles,
            ActiveProfile = active.Name,
            Language = Enum.IsDefined(Language) ? Language : AppLanguage.System,
        };
    }

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    /// <exception cref="JsonException">Tekst nie jest poprawnym plikiem ustawień.</exception>
    public static AppSettings FromJson(string text)
    {
        var settings = JsonSerializer.Deserialize<AppSettings>(text, Json) ?? new AppSettings();

        // Pierwsza wersja programu trzymała ustawienia czytania wprost w pliku, bez profili.
        using var document = JsonDocument.Parse(text);
        if (document.RootElement.ValueKind == JsonValueKind.Object && !document.RootElement.TryGetProperty(nameof(Profiles), out _))
            settings = settings with { Profiles = [JsonSerializer.Deserialize<ReadingProfile>(text, Json) ?? new ReadingProfile()] };
        return settings.Normalized();
    }
}
