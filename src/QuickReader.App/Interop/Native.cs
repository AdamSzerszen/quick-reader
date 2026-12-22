using System.Runtime.InteropServices;

namespace QuickReader.App.Interop;

internal static class Native
{
    public const int WM_HOTKEY = 0x0312;
    public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_WIN = 8, MOD_NOREPEAT = 0x4000;

    private const int GWL_EXSTYLE = -20;
    public const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x8000000;
    private const uint WDA_EXCLUDEFROMCAPTURE = 0x11;
    private const uint SWP_NOACTIVATE = 0x10;
    private const uint MONITOR_DEFAULTTONEAREST = 2;
    private const uint MOUSEEVENTF_WHEEL = 0x0800;

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO { public int Size; public RECT Monitor, Work; public uint Flags; }

    // MOUSEINPUT jest największym wariantem unii INPUT, więc wystarcza do poprawnego rozmiaru.
    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT { public int Dx, Dy; public int MouseData; public uint Flags, Time; public nint ExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT { public uint Type; public MOUSEINPUT Mouse; }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(nint hWnd, int id, uint modifiers, uint vk);
    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(nint hWnd, int id);
    [DllImport("user32.dll")]
    public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")]
    public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowLongPtr(nint hWnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern nint SetWindowLongPtr(nint hWnd, int index, nint value);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowDisplayAffinity(nint hWnd, uint affinity);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint hWnd, nint after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")]
    private static extern nint MonitorFromPoint(POINT p, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    private static extern bool GetMonitorInfo(nint monitor, ref MONITORINFO info);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, INPUT[] inputs, int size);
    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(POINT p);
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint hWnd, out uint pid);
    [DllImport("kernel32.dll")]
    private static extern nint OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(nint process, uint access, out nint token);
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool GetTokenInformation(nint token, int infoClass, out int info, int length, out int returned);

    public static PixelRect MonitorAt(int x, int y)
    {
        var info = new MONITORINFO { Size = Marshal.SizeOf<MONITORINFO>() };
        GetMonitorInfo(MonitorFromPoint(new POINT { X = x, Y = y }, MONITOR_DEFAULTTONEAREST), ref info);
        var r = info.Monitor;
        return new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
    }

    public static void AddExStyle(nint hWnd, int style) =>
        SetWindowLongPtr(hWnd, GWL_EXSTYLE, GetWindowLongPtr(hWnd, GWL_EXSTYLE) | (nint)style);

    public static bool ExcludeFromCapture(nint hWnd) => SetWindowDisplayAffinity(hWnd, WDA_EXCLUDEFROMCAPTURE);

    public static void PlaceTopmost(nint hWnd, PixelRect r) =>
        SetWindowPos(hWnd, -1, r.X, r.Y, r.Width, r.Height, SWP_NOACTIVATE);

    public static bool SendWheel(int delta)
    {
        var input = new INPUT { Mouse = new MOUSEINPUT { MouseData = delta, Flags = MOUSEEVENTF_WHEEL } };
        return SendInput(1, [input], Marshal.SizeOf<INPUT>()) == 1;
    }

    /// <summary>Ctrl z kółkiem powiększa stronę, a Shift przewija ją w bok.</summary>
    public static bool IsScrollModifierDown() =>
        GetAsyncKeyState(0x10) < 0 || GetAsyncKeyState(0x11) < 0 || GetAsyncKeyState(0x12) < 0;

    /// <summary>Czy okno pod punktem należy do procesu z uprawnieniami administratora, a my ich nie mamy.</summary>
    public static bool IsBlockedByElevation(int x, int y)
    {
        if (Environment.IsPrivilegedProcess) return false;
        GetWindowThreadProcessId(WindowFromPoint(new POINT { X = x, Y = y }), out uint pid);
        if (pid == 0) return false;

        const uint queryLimited = 0x1000, tokenQuery = 8;
        const int tokenElevation = 20;
        nint process = OpenProcess(queryLimited, false, pid);
        if (process == 0) return true;
        try
        {
            if (!OpenProcessToken(process, tokenQuery, out nint token)) return true;
            try { return GetTokenInformation(token, tokenElevation, out int elevated, 4, out _) && elevated != 0; }
            finally { CloseHandle(token); }
        }
        finally { CloseHandle(process); }
    }
}
