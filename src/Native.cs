using System.Runtime.InteropServices;
using System.Text;

namespace QingpingWidget;

static class Native
{
    const uint NoSize = 1, NoMove = 2, NoZOrder = 4, NoActivate = 0x10;
    const int ExStyle = -20, ToolWindow = 0x80, ClickThrough = 0x20;
    delegate void WinEventProc(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time);
    static nint _fullscreen;        // last full-screen window on the widget's monitor
    static WinEventProc? _proc;     // keep a reference, or the GC collects the delegate

    public static void DarkTitleBar(nint h, bool on) { var v = on ? 1 : 0; DwmSetWindowAttribute(h, 20, ref v, 4); }
    public static void HideFromAltTab(nint h) => SetWindowLong(h, ExStyle, GetWindowLong(h, ExStyle) | ToolWindow);
    public static void SetClickThrough(nint h, bool on)
    {
        var s = GetWindowLong(h, ExStyle);
        SetWindowLong(h, ExStyle, on ? s | ClickThrough : s & ~ClickThrough);
    }
    public static void OnForegroundChanged(Action a)
    {
        _proc = (_, _, _, _, _, _, _) => a();
        SetWinEventHook(3, 3, 0, _proc, 0, 0, 0);
    }

    public static bool OwnsForeground() { GetWindowThreadProcessId(GetForegroundWindow(), out var pid); return pid == Environment.ProcessId; }

    /// Is there a full-screen window on the same monitor as the widget.
    public static bool FullscreenOver(nint me)
    {
        var fg = GetForegroundWindow();
        if (Covers(fg, me)) { _fullscreen = fg; return true; }
        // focus moved to another monitor while the film or game is still full screen
        if (_fullscreen != 0 && fg != me && MonitorFromWindow(fg, 2) != MonitorFromWindow(me, 2)
            && IsWindowVisible(_fullscreen) && !IsIconic(_fullscreen) && Covers(_fullscreen, me)) return true;
        _fullscreen = 0;
        return false;
    }

    static bool Covers(nint fg, nint me)
    {
        // a maximised ordinary window (with a frame) is not full screen
        if (fg == 0 || fg == me || IsZoomed(fg) && (GetWindowLong(fg, -16) & 0x40000) != 0) return false;
        var cls = new StringBuilder(64);
        GetClassName(fg, cls, 64);
        if (cls.ToString() is "Progman" or "WorkerW") return false;     // the desktop
        var mon = MonitorFromWindow(fg, 2);
        var mi = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        return mon == MonitorFromWindow(me, 2) && GetWindowRect(fg, out var r) && GetMonitorInfo(mon, ref mi)
            && r.L <= mi.Mon.L && r.T <= mi.Mon.T && r.R >= mi.Mon.R && r.B >= mi.Mon.B;
    }

    /// Snaps to the edges and brings the window back on screen. Dropped on the taskbar and small enough, it is
    /// centred there. dock forces it onto the taskbar. Returns true when it sits on the taskbar.
    public static bool Snap(nint h, int distance, bool dock)
    {
        var mi = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetWindowRect(h, out var r) || !GetMonitorInfo(MonitorFromWindow(h, 2), ref mi)) return false;
        int w = r.R - r.L, height = r.B - r.T, bar = mi.Mon.B - mi.Work.B;
        var docked = bar > 0 && height <= bar + 12 && (dock || r.T + height / 2 >= mi.Work.B);
        int x = docked ? Math.Clamp(r.L, mi.Mon.L, Math.Max(mi.Mon.L, ClockLeft(mi.Mon) - w)) : Edge(r.L, w, mi.Work.L, mi.Work.R),
            y = docked ? Math.Min(mi.Work.B + (bar - height) / 2, mi.Mon.B - height) : Edge(r.T, height, mi.Work.T, mi.Work.B);
        if (x != r.L || y != r.T) SetWindowPos(h, 0, x, y, 0, 0, NoSize | NoZOrder | NoActivate);
        return docked;

        int Edge(int pos, int size, int lo, int hi) =>
            pos < lo + distance ? lo + distance / 2 : pos + size > hi - distance ? hi - size - distance / 2 : pos;
    }

    /// Left edge of the clock and tray icons on this monitor's taskbar: the widget never covers them.
    static int ClockLeft(Rect4 mon)
    {
        foreach (var (bar, clock) in new[] { ("Shell_TrayWnd", "TrayNotifyWnd"), ("Shell_SecondaryTrayWnd", "ClockButton") })
            for (nint b = 0; (b = FindWindowEx(0, b, bar, null)) != 0;)
                if (FindWindowEx(b, 0, clock, null) is var c and not 0 && GetWindowRect(c, out var r) && r.L > mon.L && r.R <= mon.R) return r.L;
        return mon.R;
    }

    /// The taskbar is topmost too and covers the widget after a click: climb back.
    public static void Raise(nint h) => SetWindowPos(h, -1, 0, 0, 0, 0, NoSize | NoMove | NoActivate);

    [StructLayout(LayoutKind.Sequential)] struct Rect4 { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo { public int Size; public Rect4 Mon, Work; public uint Flags; }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint h, int attr, ref int v, int size);
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindowEx(nint parent, nint after, string cls, string? title);
    [DllImport("user32.dll")] static extern bool IsZoomed(nint h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32.dll")] static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(nint h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(nint h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern nint MonitorFromWindow(nint h, uint f);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint h, out Rect4 r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(nint m, ref MonitorInfo i);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int hgt, uint flags);
    [DllImport("user32.dll")] static extern int GetWindowLong(nint h, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(nint h, int i, int v);
    [DllImport("user32.dll")] static extern nint SetWinEventHook(uint min, uint max, nint mod, WinEventProc p, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(nint h);
}
