using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using QuickReader.Core;

namespace QuickReader.App;

/// <summary>Okno ustawień. Pracuje na kopii: nic nie zmienia się w programie aż do „Zapisz”.</summary>
public partial class SettingsWindow : Window
{
    private static KeyValuePair<HighlightStyle, string>[] Styles =>
    [
        new(HighlightStyle.Window, Texts.StyleWindow),
        new(HighlightStyle.Marker, Texts.StyleMarker),
        new(HighlightStyle.Underline, Texts.StyleUnderline),
        new(HighlightStyle.Frame, Texts.StyleFrame),
    ];

    private static KeyValuePair<string, string>[] Presets =>
    [
        new(ReadingProfile.DefaultColor, Texts.Yellow),
        new("#FFA040", Texts.Orange),
        new("#7ED957", Texts.Green),
        new("#4FC3F7", Texts.Blue),
        new("#B388FF", Texts.Purple),
        new("#FF80AB", Texts.Pink),
    ];

    /// <summary>Nazwy języków zawsze we własnym języku, żeby każdy znalazł swój.</summary>
    private static KeyValuePair<AppLanguage, string>[] Languages =>
    [
        new(AppLanguage.System, Texts.LanguageSystem),
        new(AppLanguage.Polish, "Polski"),
        new(AppLanguage.English, "English"),
    ];

    private readonly AppSettings _settings;
    private readonly Func<AppSettings, string?> _apply;
    private readonly ObservableCollection<ProfileDraft> _drafts;
    private readonly List<FontChoice> _fonts;
    private ModifierKeys _hotkeyModifiers;
    private Key _hotkeyKey;
    private string _previewColor = ReadingProfile.DefaultColor;
    private bool _loading = true; // kontrolki zmienia program, nie użytkownik

    /// <param name="apply">Zapisuje ustawienia; zwraca null albo treść błędu do pokazania w oknie.</param>
    public SettingsWindow(AppSettings settings, Func<AppSettings, string?> apply)
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height;
        _settings = settings.Normalized();
        _apply = apply;
        _hotkeyModifiers = (ModifierKeys)_settings.HotkeyModifiers;
        _hotkeyKey = (Key)_settings.HotkeyKey;
        HotkeyBox.Text = HotkeyText.Format(_hotkeyModifiers, _hotkeyKey);

        SetRange(TempoSlider, PacingEngine.MinWpm, PacingEngine.MaxWpm);
        TempoSlider.TickFrequency = TempoSlider.SmallChange = PacingEngine.WpmStep;
        TempoSlider.LargeChange = 2 * PacingEngine.WpmStep;
        SetRange(WordsSlider, ReadingProfile.MinWords, ReadingProfile.MaxWords);
        SetRange(CharsSlider, ReadingProfile.MinChars, ReadingProfile.MaxChars);
        SetRange(DimSlider, 0, Percent(ReadingProfile.MaxDim));
        SetRange(LineDimSlider, 0, Percent(ReadingProfile.MaxDim));
        SetRange(PaddingSlider, 0, ReadingProfile.MaxPadding);
        SetRange(ZoomSlider, ReadingProfile.MinZoom, ReadingProfile.MaxZoom);
        NameBox.MaxLength = ReadingProfile.MaxNameLength;
        StyleBox.ItemsSource = Styles;
        LanguageBox.ItemsSource = Languages;
        LanguageBox.SelectedValue = _settings.Language;
        Swatches.ItemsSource = Presets;
        FontBox.ItemsSource = _fonts = ListFonts(_settings.Profiles);

        _drafts = new(_settings.Profiles.Select(p => new ProfileDraft(p)));
        ProfileBox.ItemsSource = _drafts;
        ProfileBox.SelectedItem = _drafts.First(d => AppSettings.SameName(d.Name, _settings.ActiveProfile));
    }

    private ProfileDraft Selected => (ProfileDraft)ProfileBox.SelectedItem;

    private void OnProfileSelected(object sender, SelectionChangedEventArgs e)
    {
        if (ProfileBox.SelectedItem is not ProfileDraft draft) return;
        var profile = draft.Profile;
        _loading = true;
        NameBox.Text = profile.Name;
        TempoSlider.Value = profile.WordsPerMinute;
        WordsSlider.Value = profile.MaxWordsInChunk;
        CharsSlider.Value = profile.MaxCharsInChunk;
        DimSlider.Value = Percent(profile.DimStrength);
        LineDimSlider.Value = Percent(profile.LineDimStrength);
        PaddingSlider.Value = profile.Padding;
        FontBox.SelectedItem = _fonts.Find(f => SameFont(f.Name, profile.FontFamily));
        ZoomSlider.Value = profile.Zoom;
        StyleBox.SelectedValue = profile.Style;
        ColorBox.Text = profile.Color;
        Swatches.SelectedValue = profile.Color.ToUpperInvariant();
        _loading = false;
        DeleteButton.IsEnabled = _drafts.Count > 1;
        _previewColor = ReadingProfile.DefaultColor;
        Refresh();
    }

    private void OnNewProfile(object sender, RoutedEventArgs e)
    {
        string wanted = Selected.Name.Trim();
        if (wanted.Length == 0) wanted = Texts.DefaultProfile;
        var draft = new ProfileDraft(Selected.Profile with { Name = AppSettings.UniqueName(wanted, _drafts.Select(d => d.Name)) });
        _drafts.Add(draft);
        ProfileBox.SelectedItem = draft;
        FocusOn(NameBox);
    }

    private void OnDeleteProfile(object sender, RoutedEventArgs e)
    {
        if (_drafts.Count < 2) return;
        var removed = Selected;
        int index = ProfileBox.SelectedIndex;
        // Najpierw zmiana wyboru, żeby lista ani na chwilę nie została bez wybranego profilu.
        ProfileBox.SelectedIndex = index == _drafts.Count - 1 ? index - 1 : index + 1;
        _drafts.Remove(removed);
        DeleteButton.IsEnabled = _drafts.Count > 1;
        if (!DeleteButton.IsEnabled) ProfileBox.Focus();
    }

    private void OnNameChanged(object sender, TextChangedEventArgs e) => Edit(p => p with { Name = NameBox.Text });

    private void OnValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Edit(p => p with
    {
        WordsPerMinute = (int)Math.Round(TempoSlider.Value),
        MaxWordsInChunk = (int)Math.Round(WordsSlider.Value),
        MaxCharsInChunk = (int)Math.Round(CharsSlider.Value),
        DimStrength = Math.Round(DimSlider.Value) / 100,
        LineDimStrength = Math.Round(LineDimSlider.Value) / 100,
        Padding = (int)Math.Round(PaddingSlider.Value),
        Zoom = (int)Math.Round(ZoomSlider.Value),
    });

    private void OnFontChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FontBox.SelectedItem is FontChoice font) Edit(p => p with { FontFamily = font.Name });
    }

    private void OnStyleChanged(object sender, SelectionChangedEventArgs e) =>
        Edit(p => p with { Style = (HighlightStyle)StyleBox.SelectedValue });

    private void OnColorTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading) return;
        _loading = true;
        Swatches.SelectedValue = ColorBox.Text.ToUpperInvariant();
        _loading = false;
        Edit(p => p with { Color = ColorBox.Text });
    }

    private void OnSwatchSelected(object sender, SelectionChangedEventArgs e)
    {
        if (!_loading && Swatches.SelectedValue is string color) ColorBox.Text = color;
    }

    private void Edit(Func<ReadingProfile, ReadingProfile> change)
    {
        if (_loading) return;
        Selected.Profile = change(Selected.Profile);
        Refresh();
    }

    private void Refresh()
    {
        var profile = Selected.Profile;
        ErrorText.Text = "";
        ColorPanel.IsEnabled = profile.Style != HighlightStyle.Window;
        // Podczas wpisywania koloru podgląd trzyma ostatni poprawny.
        if (HasValidColor(profile)) _previewColor = profile.Color;
        Preview.Show(profile with { Color = _previewColor });
    }

    private void OnHotkeyKeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            Key.DeadCharProcessed => e.DeadCharProcessedKey,
            _ => e.Key,
        };
        var modifiers = Keyboard.Modifiers;
        if (Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin)) modifiers |= ModifierKeys.Windows;

        // Bez Ctrl, Alt lub Win skrót odebrałby zwykły klawisz wszystkim programom.
        if ((modifiers & ~ModifierKeys.Shift) == 0) return;
        if (modifiers == ModifierKeys.Alt && key == Key.F4) return; // zamyka okno
        e.Handled = true;
        if (key is Key.None or Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
        (_hotkeyModifiers, _hotkeyKey) = (modifiers, key);
        HotkeyBox.Text = HotkeyText.Format(modifiers, key);
        ErrorText.Text = "";
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        foreach (var draft in _drafts)
        {
            if (draft.Name.Trim().Length == 0)
            {
                ShowError(draft, NameBox, Texts.NameRequired);
                return;
            }
            if (_drafts.Any(d => d != draft && AppSettings.SameName(d.Name, draft.Name)))
            {
                // Wskazujemy wybrany profil, jeśli to on powtarza nazwę.
                ShowError(AppSettings.SameName(Selected.Name, draft.Name) ? Selected : draft, NameBox,
                    Texts.NameRepeated(draft.Name.Trim()));
                return;
            }
            if (draft.Profile.Style != HighlightStyle.Window && !HasValidColor(draft.Profile))
            {
                ShowError(draft, ColorBox, Texts.BadColor);
                return;
            }
        }

        var error = _apply((_settings with
        {
            HotkeyModifiers = (int)_hotkeyModifiers,
            HotkeyKey = (int)_hotkeyKey,
            Language = (AppLanguage)LanguageBox.SelectedValue,
            Profiles = _drafts.Select(d => d.Profile).ToList(),
            ActiveProfile = Selected.Name,
        }).Normalized());
        if (error is null) Close();
        else ErrorText.Text = error;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => Close();

    private void ShowError(ProfileDraft draft, TextBox field, string message)
    {
        ProfileBox.SelectedItem = draft; // zmiana profilu czyści komunikat
        ErrorText.Text = message;
        FocusOn(field);
    }

    private static void FocusOn(TextBox field)
    {
        field.Focus();
        field.SelectAll();
    }

    private static bool HasValidColor(ReadingProfile profile) =>
        string.Equals(profile.Normalized().Color, profile.Color, StringComparison.OrdinalIgnoreCase);

    /// <summary>Oryginał, czcionki z profili nieobecne w systemie, a dalej zainstalowane według nazwy.</summary>
    private static List<FontChoice> ListFonts(IEnumerable<ReadingProfile> profiles)
    {
        var installed = Fonts.SystemFontFamilies.Select(f => f.Source)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var missing = profiles.Select(p => p.FontFamily)
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Except(installed, StringComparer.OrdinalIgnoreCase);
        return
        [
            new("", Texts.OriginalFont, false),
            .. missing.Select(name => new FontChoice(name, Texts.MissingFont(name), false)),
            .. installed.Select(name => new FontChoice(name, name, true)),
        ];
    }

    private static bool SameFont(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static double Percent(double fraction) => Math.Round(fraction * 100);

    private static void SetRange(Slider slider, double minimum, double maximum) =>
        (slider.Minimum, slider.Maximum) = (minimum, maximum);

    /// <summary>Pozycja listy czcionek; klasa, bo rekord zmieniałby skrót po wczytaniu <see cref="Face"/> i lista gubiłaby wybór.</summary>
    private sealed class FontChoice(string name, string label, bool installed)
    {
        private static readonly FontFamily Readable = new("Segoe UI");
        private FontFamily? _face;

        /// <summary>Wartość zapisywana w profilu.</summary>
        public string Name => name;
        public string Label => label;

        /// <summary>Czcionka pozycji na liście, wczytywana dopiero przy pokazaniu. Nazwy czcionek z symbolami byłyby nieczytelne.</summary>
        public FontFamily Face => _face ??= installed
            && new Typeface(name).TryGetGlyphTypeface(out var glyphs) && !glyphs.Symbol && name.All(c => glyphs.CharacterToGlyphMap.ContainsKey(c))
            ? new FontFamily(name) : Readable;
    }

    /// <summary>Profil w trakcie edycji; klasa, bo lista rozróżnia pozycje po tożsamości, a rekordy bywają równe.</summary>
    private sealed class ProfileDraft(ReadingProfile profile) : INotifyPropertyChanged
    {
        private ReadingProfile _profile = profile;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string Name => _profile.Name;

        public ReadingProfile Profile
        {
            get => _profile;
            set
            {
                _profile = value;
                PropertyChanged?.Invoke(this, new(nameof(Name)));
            }
        }
    }
}
