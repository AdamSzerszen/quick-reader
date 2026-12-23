using System.IO;
using System.Text.Json;
using QuickReader.Core;

namespace QuickReader.App;

public sealed class SettingsStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "QuickReader", "settings.json");

    public AppSettings Current { get; private set; } = Load();

    /// <summary>Zmiana tylko na czas działania programu, bez zapisu do pliku.</summary>
    public void Override(AppSettings settings) => Current = settings.Normalized();

    /// <returns>False, gdy pliku nie udało się zapisać; ustawienia działają wtedy do zamknięcia programu.</returns>
    public bool Save(AppSettings settings)
    {
        Current = settings.Normalized();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            // Zapis przez plik tymczasowy: przerwanie w połowie nie skasuje profili.
            string temporary = FilePath + ".tmp";
            File.WriteAllText(temporary, Current.ToJson());
            File.Move(temporary, FilePath, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath)) return AppSettings.FromJson(File.ReadAllText(FilePath));
        }
        catch (JsonException)
        {
            // Uszkodzony plik nie może blokować startu, ale zachowujemy go, bo zawiera profile użytkownika.
            try { File.Copy(FilePath, FilePath + ".uszkodzony", overwrite: true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return new AppSettings { Profiles = [new ReadingProfile { Name = Texts.DefaultProfile }] }.Normalized();
    }
}
