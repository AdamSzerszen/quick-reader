using System.Globalization;

namespace QuickReader.Core;

public enum AppLanguage
{
    /// <summary>Polski na polskim Windows, w pozostałych angielski.</summary>
    System,
    Polish,
    English,
}

public static class AppLanguageExtensions
{
    /// <param name="system">Język interfejsu Windows.</param>
    public static bool IsPolish(this AppLanguage language, CultureInfo system) => language switch
    {
        AppLanguage.Polish => true,
        AppLanguage.English => false,
        _ => system.TwoLetterISOLanguageName == "pl",
    };
}
