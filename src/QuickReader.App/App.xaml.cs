using System.IO;
using System.Windows;
using System.Windows.Input;
using QuickReader.Core;

namespace QuickReader.App;

public partial class App : Application
{
    private readonly SettingsStore _settings = new();
    private HotkeyService _hotkeys = null!;
    private TrayIcon? _tray;
    private Mutex? _singleInstance;
    private IDisposable? _readHotkey;
    private OcrService? _ocr;
    private ReadingSession? _session;
    private SettingsWindow? _settingsWindow;
    private bool _busy;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _hotkeys = new HotkeyService();
        Texts.Use(_settings.Current.Language);

        // Tryby diagnostyczne: bez zasobnika, kończą program po wykonaniu zadania.
        if (e.Args is ["--probe", var probeRegion, var image])
        {
            await Probe.RunAsync(PixelRect.Parse(probeRegion), image);
            Shutdown();
            return;
        }
        if (e.Args is ["--read", var readRegion, var logPath, .. var tempo])
        {
            if (tempo is [var wpm]) 
                _settings.Override(_settings.Current.WithActive(_settings.Current.Active with { WordsPerMinute = int.Parse(wpm) }));
            await using (var log = new StreamWriter(logPath) { AutoFlush = true })
                await new ReadingSession(PixelRect.Parse(readRegion), _settings, _hotkeys, new OcrService(), log.WriteLine).RunAsync();
            Shutdown();
            return;
        }

        _singleInstance = new Mutex(true, "QuickReader.SingleInstance", out bool first);
        if (!first)
        {
            MessageBox.Show(Texts.AlreadyRunning, "Quick Reader");
            Shutdown();
            return;
        }

        _tray = new TrayIcon(StartReading, OpenSettings, Shutdown, () => _settings.Current, ChooseProfile);
        _tray.Notify(RegisterReadHotkey()
            ? Texts.Ready(CurrentHotkey)
            : Texts.HotkeyTakenAtStart(CurrentHotkey));
    }

    private string CurrentHotkey =>
        HotkeyText.Format((ModifierKeys)_settings.Current.HotkeyModifiers, (Key)_settings.Current.HotkeyKey);

    private void ChooseProfile(string name)
    {
        if (!_settings.Save(_settings.Current with { ActiveProfile = name })) _tray?.Notify(Texts.NotSaved);
    }

    private bool RegisterReadHotkey()
    {
        _readHotkey?.Dispose();
        _readHotkey = _hotkeys.Register((ModifierKeys)_settings.Current.HotkeyModifiers, (Key)_settings.Current.HotkeyKey, StartReading);
        return _readHotkey is not null;
    }

    private async void StartReading()
    {
        if (_busy)
        {
            _session?.Stop(); // ponowne naciśnięcie skrótu kończy czytanie
            return;
        }
        _busy = true;
        try
        {
            if (await SelectionWindow.PickAsync(_hotkeys) is not { } region) return;
            _session = new ReadingSession(region, _settings, _hotkeys, _ocr ??= new OcrService(), _ => { });
            await _session.RunAsync();
        }
        catch (Exception ex)
        {
            _tray?.Notify(Texts.ReadingStopped(ex.Message));
        }
        finally
        {
            _session = null;
            _busy = false;
        }
    }

    private void OpenSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(_settings.Current, ApplySettings);
            // Aktywny skrót przechwyciłby kombinację wpisywaną w polu skrótu.
            _settingsWindow.Activated += (_, _) => _readHotkey?.Dispose();
            _settingsWindow.Deactivated += (_, _) => RegisterReadHotkey();
            _settingsWindow.Closed += (_, _) =>
            {
                _settingsWindow = null;
                RegisterReadHotkey();
            };
            _settingsWindow.Show();
        }
        _settingsWindow.Activate();
    }

    /// <returns>Null po zapisaniu albo opis problemu dla użytkownika.</returns>
    private string? ApplySettings(AppSettings updated)
    {
        var previous = _settings.Current;
        bool saved = _settings.Save(updated);
        if (RegisterReadHotkey())
        {
            Texts.Use(_settings.Current.Language);
            if (!saved) _tray?.Notify(Texts.NotSaved);
            return null;
        }
        string taken = CurrentHotkey;
        _settings.Save(previous); // skrót wróci, gdy okno ustawień straci fokus
        return Texts.HotkeyTaken(taken);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _hotkeys.Dispose();
        base.OnExit(e);
    }
}
