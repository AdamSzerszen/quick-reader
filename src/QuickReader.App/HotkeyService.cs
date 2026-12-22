using System.Windows.Input;
using System.Windows.Interop;
using QuickReader.App.Interop;

namespace QuickReader.App;

/// <summary>Globalne skróty klawiszowe obsługiwane przez niewidoczne okno komunikatów.</summary>
public sealed class HotkeyService : IDisposable
{
    private const nint MessageOnlyParent = -3;
    private readonly HwndSource _source = new(new HwndSourceParameters("QuickReaderHotkeys") { ParentWindow = MessageOnlyParent });
    private readonly Dictionary<int, Action> _actions = [];
    private int _nextId = 1;

    public HotkeyService() => _source.AddHook(OnMessage);

    /// <returns>Uchwyt zwalniający skrót albo null, gdy zajęła go inna aplikacja.</returns>
    public IDisposable? Register(ModifierKeys modifiers, Key key, Action action, bool allowRepeat = false)
    {
        uint mods = allowRepeat ? 0 : Native.MOD_NOREPEAT;
        if (modifiers.HasFlag(ModifierKeys.Alt)) mods |= Native.MOD_ALT;
        if (modifiers.HasFlag(ModifierKeys.Control)) mods |= Native.MOD_CONTROL;
        if (modifiers.HasFlag(ModifierKeys.Shift)) mods |= Native.MOD_SHIFT;
        if (modifiers.HasFlag(ModifierKeys.Windows)) mods |= Native.MOD_WIN;

        int id = _nextId++;
        if (!Native.RegisterHotKey(_source.Handle, id, mods, (uint)KeyInterop.VirtualKeyFromKey(key))) return null;
        _actions[id] = action;
        return new Registration(() =>
        {
            Native.UnregisterHotKey(_source.Handle, id);
            _actions.Remove(id);
        });
    }

    private nint OnMessage(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == Native.WM_HOTKEY && _actions.TryGetValue((int)wParam, out var action))
        {
            handled = true;
            action();
        }
        return 0;
    }

    public void Dispose() => _source.Dispose();

    private sealed class Registration(Action release) : IDisposable
    {
        private Action? _release = release;
        public void Dispose() => Interlocked.Exchange(ref _release, null)?.Invoke();
    }
}
