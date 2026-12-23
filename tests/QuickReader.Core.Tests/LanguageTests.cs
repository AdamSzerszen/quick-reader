using System.Globalization;

namespace QuickReader.Core.Tests;

public class LanguageTests
{
    [Theory]
    [InlineData(AppLanguage.System, "pl-PL", true)]
    [InlineData(AppLanguage.System, "en-US", false)]
    [InlineData(AppLanguage.System, "de-DE", false)]
    [InlineData(AppLanguage.Polish, "en-US", true)]
    [InlineData(AppLanguage.English, "pl-PL", false)]
    public void ChoosesPolishOrEnglish(AppLanguage language, string system, bool polish) =>
        Assert.Equal(polish, language.IsPolish(CultureInfo.GetCultureInfo(system)));

    [Fact]
    public void LanguageSurvivesSavingAsReadableText()
    {
        string json = new AppSettings { Language = AppLanguage.English }.ToJson();
        Assert.Contains("\"Language\": \"English\"", json);
        Assert.Equal(AppLanguage.English, AppSettings.FromJson(json).Language);
    }

    [Fact]
    public void SettingsFromVersion010KeepSystemLanguage() =>
        Assert.Equal(AppLanguage.System, AppSettings.FromJson("""{"ActiveProfile":"Adam","Profiles":[{"Name":"Adam"}]}""").Language);

    [Fact]
    public void UnknownLanguageNumberFallsBackToSystem() =>
        Assert.Equal(AppLanguage.System, (new AppSettings { Language = (AppLanguage)99 }).Normalized().Language);
}
