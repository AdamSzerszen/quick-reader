using System.Globalization;
using QuickReader.Core;

namespace QuickReader.App;

/// <summary>Wszystkie teksty interfejsu, po polsku i po angielsku. Znak _ poprzedza literę skrótu z klawiszem Alt.</summary>
public static class Texts
{
    private static readonly CultureInfo SystemCulture = CultureInfo.CurrentUICulture;
    private static bool _polish = AppLanguage.System.IsPolish(SystemCulture);

    /// <summary>Otwarte okna zachowują dotychczasowy język; nowy obowiązuje od następnego odczytu tekstu.</summary>
    public static void Use(AppLanguage language) => _polish = language.IsPolish(SystemCulture);

    private static string T(string polish, string english) => _polish ? polish : english;

    // Zasobnik i powiadomienia
    public static string AlreadyRunning => T("Quick Reader już działa. Znajdziesz go w zasobniku systemowym.", "Quick Reader is already running. You'll find it in the system tray.");
    public static string Ready(string hotkey) => T($"Naciśnij {hotkey} i zaznacz tekst. Ustawienia: dwuklik ikony w zasobniku.", $"Press {hotkey} and select text. For settings, double-click the tray icon.");
    public static string HotkeyTakenAtStart(string hotkey) => T($"Skrót {hotkey} jest zajęty przez inny program. Zmień go w ustawieniach.", $"Another program is using {hotkey}. Change the shortcut in settings.");
    public static string HotkeyTaken(string hotkey) => T($"Skrót {hotkey} jest zajęty przez inny program. Wybierz inny.", $"Another program is using {hotkey}. Choose a different shortcut.");
    public static string NotSaved => T("Nie udało się zapisać pliku ustawień. Zmiany działają do zamknięcia programu.", "The settings file couldn't be saved. Your changes will last until you exit the app.");
    public static string ReadingStopped(string reason) => T($"Czytanie przerwane: {reason}", $"Reading stopped: {reason}");
    public static string MenuRead => T("Czytaj zaznaczony obszar", "Read a selected area");
    public static string MenuProfile => T("Profil", "Profile");
    public static string MenuSettings => T("Ustawienia…", "Settings…");
    public static string MenuExit => T("Zakończ", "Exit");
    public static string Speed(int wpm) => T($"{wpm} słów/min", $"{wpm} wpm");
    public static string DefaultProfile => T(ReadingProfile.DefaultName, "Default");

    // Zaznaczanie i czytanie
    public static string SelectArea => T("Zaznacz obszar do czytania (jedną kolumnę)  ·  Esc: anuluj", "Select the area to read (one column)  ·  Esc: cancel");
    public static string Recognizing => T("Rozpoznaję tekst…", "Recognizing text…");
    public static string NoText => T("Nie znalazłem tekstu w tym obszarze", "No text found in this area");
    public static string Elevated => T("To okno działa jako administrator: przeczytam tylko widoczny tekst", "This window is running as administrator: only the visible text will be read");
    public static string EndOfText => T("Koniec tekstu", "End of text");
    public static string NoOcrLanguage => T("W systemie Windows nie ma zainstalowanego żadnego języka OCR.", "Windows has no OCR language installed.");
    public static string CannotHideOverlay => T("System nie pozwala ukryć nakładki przed OCR (wymagany Windows 10 w wersji 2004 lub nowszy).", "Windows can't hide the overlay from OCR (Windows 10 version 2004 or later is required).");
    public static string Status(bool paused, string profile, int wpm) => T(
        $"{(paused ? "Pauza  ·  " : "")}{profile}  ·  {Speed(wpm)}  ·  ↑↓ tempo  ·  Spacja: {(paused ? "czytaj" : "pauza")}  ·  Esc: koniec",
        $"{(paused ? "Paused  ·  " : "")}{profile}  ·  {Speed(wpm)}  ·  ↑↓ speed  ·  Space: {(paused ? "resume" : "pause")}  ·  Esc: stop");

    // Okno ustawień
    public static string SettingsTitle => T("Quick Reader: ustawienia", "Quick Reader: settings");
    public static string Save => T("_Zapisz", "_Save");
    public static string Cancel => T("Anuluj", "Cancel");
    public static string ProfileGroup => T("Profil", "Profile");
    public static string SelectedProfile => T("Wybrany _profil", "Selected _profile");
    public static string ProfileName => T("Nazw_a", "N_ame");
    public static string NewProfile => T("_Nowy", "_New");
    public static string NewProfileHint => T("Tworzy kopię wybranego profilu", "Creates a copy of the selected profile");
    public static string DeleteProfile => T("_Usuń", "_Delete");
    public static string ReadingGroup => T("Czytanie", "Reading");
    public static string SpeedLabel => T("T_empo", "Sp_eed");
    public static string SpeedFormat => T("{0:0} słów/min", "{0:0} wpm");
    public static string MaxWords => T("Najwięcej _słów w grupie", "Max _words per group");
    public static string HighlightWidth => T("Sze_rokość podświetlenia", "Highlight wid_th");
    public static string HighlightWidthHint => T("Najwięcej znaków w jednej grupie słów", "Maximum characters in one group of words");
    public static string CharsFormat => T("do {0:0} znaków", "up to {0:0} chars");
    public static string WordsGroup => T("Podświetlone słowa", "Highlighted words");
    public static string Font => T("_Czcionka", "_Font");
    public static string FontHint => T("Inna czcionka pokazuje tekst rozpoznany przez OCR, więc mogą pojawić się literówki. Oryginalny wygląd ich nie ma.", "Another font shows text recognized by OCR, so typos may appear. The original look avoids this.");
    public static string OriginalFont => T("Oryginalna (z ekranu)", "Original (from the screen)");
    public static string MissingFont(string name) => T($"{name} (brak w systemie)", $"{name} (not installed)");
    public static string Size => T("W_ielkość", "Si_ze");
    public static string AppearanceGroup => T("Wygląd", "Appearance");
    public static string DimRest => T("Przyciemnienie reszty te_kstu", "Dim the rest of the te_xt");
    public static string DimLine => T("Przyciemnienie _wiersza", "Dim the current _line");
    public static string DimLineHint => T("Pozostałe słowa w czytanym wierszu", "Other words in the line being read");
    public static string Margin => T("_Margines wokół słów", "_Margin around words");
    public static string Style => T("Sposó_b podświetlenia", "Highlight st_yle");
    public static string StyleWindow => T("Okienko", "Window");
    public static string StyleMarker => T("Zakreślacz", "Marker");
    public static string StyleUnderline => T("Podkreślenie", "Underline");
    public static string StyleFrame => T("Ramka", "Frame");
    public static string ColorLabel => T("Ko_lor (#RRGGBB)", "_Color (#RRGGBB)");
    public static string ColorPresets => T("Gotowe kolory", "Preset colors");
    public static string Yellow => T("Żółty", "Yellow");
    public static string Orange => T("Pomarańczowy", "Orange");
    public static string Green => T("Zielony", "Green");
    public static string Blue => T("Niebieski", "Blue");
    public static string Purple => T("Fioletowy", "Purple");
    public static string Pink => T("Różowy", "Pink");
    public static string SharedGroup => T("Wspólne dla wszystkich profili", "Shared by all profiles");
    public static string Hotkey => T("Skró_t", "Sho_rtcut");
    public static string HotkeyHint => T("Kliknij pole skrótu i naciśnij kombinację z Ctrl, Alt lub Win.", "Click the shortcut box and press a combination with Ctrl, Alt or Win.");
    public static string Language => T("_Język", "Lan_guage");
    public static string LanguageSystem => T("Systemowy", "System default");
    public static string PreviewGroup => T("Podgląd w ustawionym tempie", "Preview at the chosen speed");
    public static string NameRequired => T("Podaj nazwę profilu.", "Enter a profile name.");
    public static string NameRepeated(string name) => T($"Nazwa „{name}” się powtarza. Każdy profil musi mieć inną.", $"The name “{name}” is used more than once. Each profile needs its own.");
    public static string BadColor => T("Kolor podaj jako # i sześć cyfr szesnastkowych, na przykład #FFD54A.", "Enter the color as # and six hexadecimal digits, for example #FFD54A.");
    public static string PreviewSample => T(
        "Wprawny czytelnik nie śledzi pojedynczych liter, lecz obejmuje wzrokiem całe grupy słów. Podświetlenie prowadzi oczy przez tekst w równym tempie, więc rzadziej wracasz do tego, co już za tobą. Zacznij spokojnie, a gdy poczujesz się pewnie, zwiększ prędkość o jeden krok. Zrozumienie jest ważniejsze niż sam wynik.",
        "A practiced reader does not follow single letters, but takes in whole groups of words. The highlight leads your eyes through the text at a steady pace, so you go back less often to what you have already read. Start slowly, and once you feel confident, raise the speed by one step. Understanding matters more than the number.");
}
