// WindowFinder: a tray app to find lost windows and move them between monitors.
// Build with build.cmd (uses the C# compiler that ships with .NET Framework 4.x).
// MIT License, see LICENSE.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    public delegate bool EnumProc(IntPtr h, IntPtr l);

    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint f);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);
    [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint a, uint b, bool attach);
    [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] public static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc proc, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int val, int size);
    [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder s, ref int n);
    [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);

    public const int SW_MAXIMIZE = 3, SW_MINIMIZE = 6, SW_RESTORE = 9;
    public const uint SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10;
    public const int GWL_EXSTYLE = -20, WS_EX_TOOLWINDOW = 0x80;
    public const uint GW_OWNER = 4;
    public const int DWMWA_CLOAKED = 14;
    public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
    public const byte VK_MENU = 0x12;
    public const uint KEYEVENTF_KEYUP = 2;
    public const int WM_HOTKEY = 0x0312;
    public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_NOREPEAT = 0x4000;
    public const uint EVENT_SYSTEM_FOREGROUND = 3, WINEVENT_OUTOFCONTEXT = 0;
    public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);
}

class WinInfo
{
    public IntPtr Handle;
    public string Title;
    public string ExePath;
    public string ProcessName;
}

static class Wins
{
    public static List<WinInfo> List()
    {
        var list = new List<WinInfo>();
        IntPtr shell = Native.GetShellWindow();
        uint myPid = (uint)Process.GetCurrentProcess().Id;
        // Keep only what the taskbar would show: visible, titled, unowned, not a tool window,
        // and not cloaked (cloaked windows live on another virtual desktop or are suspended UWP apps).
        Native.EnumWindows(delegate (IntPtr h, IntPtr l)
        {
            if (h == shell || !Native.IsWindowVisible(h)) return true;
            if (Native.GetWindow(h, Native.GW_OWNER) != IntPtr.Zero) return true;
            if ((Native.GetWindowLong(h, Native.GWL_EXSTYLE) & Native.WS_EX_TOOLWINDOW) != 0) return true;
            int cloaked;
            if (Native.DwmGetWindowAttribute(h, Native.DWMWA_CLOAKED, out cloaked, sizeof(int)) == 0 && cloaked != 0) return true;
            int len = Native.GetWindowTextLength(h);
            if (len == 0) return true;
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            if (pid == myPid) return true;
            var sb = new StringBuilder(len + 1);
            Native.GetWindowText(h, sb, sb.Capacity);
            var w = new WinInfo { Handle = h, Title = sb.ToString(), ExePath = ExePath(pid) };
            w.ProcessName = w.ExePath != null ? System.IO.Path.GetFileNameWithoutExtension(w.ExePath) : "";
            list.Add(w);
            return true;
        }, IntPtr.Zero);
        return list;
    }

    static string ExePath(uint pid)
    {
        IntPtr p = Native.OpenProcess(Native.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (p == IntPtr.Zero) return null;
        try
        {
            var sb = new StringBuilder(1024);
            int n = sb.Capacity;
            return Native.QueryFullProcessImageName(p, 0, sb, ref n) ? sb.ToString() : null;
        }
        finally { Native.CloseHandle(p); }
    }

    public static Rectangle Rect(IntPtr h)
    {
        Native.RECT r;
        Native.GetWindowRect(h, out r);
        return Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
    }

    // Screens ordered left to right, so "Left / Middle / Right" matches the desk.
    public static Screen[] Screens()
    {
        return Screen.AllScreens.OrderBy(s => s.Bounds.X).ThenBy(s => s.Bounds.Y).ToArray();
    }

    public static string ScreenName(Screen[] all, int i)
    {
        string pos;
        if (all.Length == 3) pos = new[] { "Left", "Middle", "Right" }[i];
        else if (all.Length == 2) pos = new[] { "Left", "Right" }[i];
        else pos = "Monitor " + (i + 1);
        var b = all[i].Bounds;
        return pos + " (" + b.Width + "x" + b.Height + (all[i].Primary ? ", main" : "") + ")";
    }

    public static bool IsOffScreen(IntPtr h)
    {
        if (Native.IsIconic(h)) return false;
        var r = Rect(h);
        foreach (var s in Screen.AllScreens)
        {
            var i = Rectangle.Intersect(r, s.WorkingArea);
            if (i.Width >= 100 && i.Height >= 50) return false;
        }
        return true;
    }

    public static void MoveTo(IntPtr h, Screen target)
    {
        bool wasMax = Native.IsZoomed(h);
        if (wasMax || Native.IsIconic(h)) Native.ShowWindow(h, Native.SW_RESTORE);

        var r = Rect(h);
        var src = Screen.FromRectangle(r).WorkingArea;
        var t = target.WorkingArea;
        int w = Math.Min(r.Width, t.Width), ht = Math.Min(r.Height, t.Height);
        // Keep the same relative spot on the new monitor (clamped, so lost windows land inside).
        double fx = src.Width > w ? Clamp01((double)(r.X - src.X) / (src.Width - w)) : 0.5;
        double fy = src.Height > ht ? Clamp01((double)(r.Y - src.Y) / (src.Height - ht)) : 0.5;
        int x = t.X + (int)((t.Width - w) * fx), y = t.Y + (int)((t.Height - ht) * fy);

        Native.SetWindowPos(h, IntPtr.Zero, x, y, w, ht, Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        if (wasMax) Native.ShowWindow(h, Native.SW_MAXIMIZE);
        Activate(h);
    }

    public static void Center(IntPtr h)
    {
        if (Native.IsZoomed(h) || Native.IsIconic(h)) Native.ShowWindow(h, Native.SW_RESTORE);
        var r = Rect(h);
        var t = Screen.FromRectangle(r).WorkingArea;
        int w = Math.Min(r.Width, t.Width), ht = Math.Min(r.Height, t.Height);
        Native.SetWindowPos(h, IntPtr.Zero, t.X + (t.Width - w) / 2, t.Y + (t.Height - ht) / 2, w, ht, Native.SWP_NOZORDER);
        Activate(h);
    }

    public static void Show(IntPtr h, int cmd)
    {
        Native.ShowWindow(h, cmd);
        if (cmd != Native.SW_MINIMIZE) Activate(h);
    }

    // Focus a window: un-minimize it, pull it back if it is lost off screen, then activate it.
    public static void Focus(IntPtr h)
    {
        if (Native.IsIconic(h)) Native.ShowWindow(h, Native.SW_RESTORE);
        if (IsOffScreen(h)) { BringHere(h); return; }
        Activate(h);
    }

    // Windows often refuses SetForegroundWindow from a background app (the taskbar button just
    // flashes). Borrowing the foreground thread's input state, plus an Alt tap as a fallback,
    // gets past that.
    public static void Activate(IntPtr h)
    {
        IntPtr fg = Native.GetForegroundWindow();
        if (fg == h) return;
        uint pid;
        uint fgThread = Native.GetWindowThreadProcessId(fg, out pid);
        uint me = Native.GetCurrentThreadId();
        bool attached = fgThread != 0 && fgThread != me && Native.AttachThreadInput(me, fgThread, true);
        try
        {
            Native.BringWindowToTop(h);
            if (!Native.SetForegroundWindow(h))
            {
                Native.keybd_event(Native.VK_MENU, 0, 0, UIntPtr.Zero);
                Native.keybd_event(Native.VK_MENU, 0, Native.KEYEVENTF_KEYUP, UIntPtr.Zero);
                Native.SetForegroundWindow(h);
            }
        }
        finally { if (attached) Native.AttachThreadInput(me, fgThread, false); }
    }

    // Shift the window by `step` monitors (left to right, wrapping).
    public static void Shift(IntPtr h, int step)
    {
        var all = Screens();
        var cur = Screen.FromRectangle(Rect(h));
        int i = Array.FindIndex(all, s => s.DeviceName == cur.DeviceName);
        MoveTo(h, all[((i + step) % all.Length + all.Length) % all.Length]);
    }

    // The last real window you used. Opening the tray menu activates the taskbar, so this is
    // how "the monitor you're working on" is known when a menu item is clicked.
    public static IntPtr LastActive;

    public static void NoteForeground(IntPtr h)
    {
        if (h == IntPtr.Zero || !Native.IsWindowVisible(h)) return;
        uint pid;
        Native.GetWindowThreadProcessId(h, out pid);
        if (pid == (uint)Process.GetCurrentProcess().Id) return;
        var sb = new StringBuilder(64);
        Native.GetClassName(h, sb, sb.Capacity);
        string cls = sb.ToString();
        if (cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" || cls == "NotifyIconOverflowWindow"
            || cls == "TopLevelWindowForOverflowXamlIsland" || cls == "Progman" || cls == "WorkerW") return;
        LastActive = h;
    }

    // Monitor of the window you were last using; falls back to the mouse position.
    public static Screen CurrentScreen()
    {
        IntPtr h = LastActive;
        if (h != IntPtr.Zero && Native.IsWindow(h) && !Native.IsIconic(h) && !IsOffScreen(h))
            return Screen.FromRectangle(Rect(h));
        return Screen.FromPoint(Cursor.Position);
    }

    public static void BringHere(IntPtr h) { MoveTo(h, CurrentScreen()); }

    public static int RescueOffScreen()
    {
        var here = CurrentScreen();
        int n = 0;
        foreach (var w in List())
            if (IsOffScreen(w.Handle)) { MoveTo(w.Handle, here); n++; }
        return n;
    }

    static double Clamp01(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
}

class Shortcut
{
    public readonly Keys Key;
    public readonly string Description;
    public readonly Action Run;
    public Shortcut(Keys key, string description, Action run) { Key = key; Description = description; Run = run; }
    public string KeysText { get { return "Ctrl+Alt+" + Key; } }
}

// A hidden message-only window that receives WM_HOTKEY for a list of global shortcuts.
class HotkeyWindow : NativeWindow, IDisposable
{
    readonly List<Shortcut> registered = new List<Shortcut>();

    public HotkeyWindow() { CreateHandle(new CreateParams()); }

    // Returns false if another app already owns the combination.
    public bool Register(Shortcut s)
    {
        int id = registered.Count + 1;
        if (!Native.RegisterHotKey(Handle, id, Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_NOREPEAT, (uint)s.Key)) return false;
        registered.Add(s);
        return true;
    }

    protected override void WndProc(ref Message m)
    {
        int i = m.WParam.ToInt32() - 1;
        if (m.Msg == Native.WM_HOTKEY && i >= 0 && i < registered.Count) registered[i].Run();
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        for (int id = 1; id <= registered.Count; id++) Native.UnregisterHotKey(Handle, id);
        DestroyHandle();
    }
}

class TrayApp : ApplicationContext
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string AppName = "WindowFinder";
    const string DisplayName = "Window Finder";

    readonly NotifyIcon tray;
    readonly Icon trayIcon = MakeIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly HotkeyWindow hotkeys = new HotkeyWindow();
    readonly Shortcut[] shortcuts;
    readonly Native.WinEventProc winEvent; // kept in a field so the GC does not collect the callback
    readonly IntPtr foregroundHook;
    readonly Dictionary<string, Image> iconCache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
    Font boldFont;

    public TrayApp()
    {
        tray = new NotifyIcon { Icon = trayIcon, Text = DisplayName, ContextMenuStrip = menu, Visible = true };
        // The menu is built on demand so the window list and monitor layout are always current.
        // An empty ContextMenuStrip cancels its own Opening, so un-cancel it once items exist.
        menu.Opening += (s, e) => { BuildMenu(); e.Cancel = false; };
        tray.MouseUp += (s, e) =>
        {
            // Left click opens the same menu as right click. NotifyIcon only exposes this privately.
            if (e.Button == MouseButtons.Left)
                typeof(NotifyIcon).GetMethod("ShowContextMenu", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(tray, null);
        };

        // Remember the last window you used, to know which monitor you are working on.
        Wins.NoteForeground(Native.GetForegroundWindow());
        winEvent = delegate (IntPtr hk, uint ev, IntPtr h, int obj, int child, uint thr, uint time) { if (obj == 0) Wins.NoteForeground(h); };
        foregroundHook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero, winEvent, 0, 0, Native.WINEVENT_OUTOFCONTEXT);

        shortcuts = new[] {
            new Shortcut(Keys.Left, "move the active window one monitor left", () => OnActive(h => Wins.Shift(h, -1))),
            new Shortcut(Keys.Right, "move the active window one monitor right", () => OnActive(h => Wins.Shift(h, +1))),
            new Shortcut(Keys.Up, "maximize / restore", () => OnActive(h => Wins.Show(h, Native.IsZoomed(h) ? Native.SW_RESTORE : Native.SW_MAXIMIZE))),
            new Shortcut(Keys.Down, "minimize", () => OnActive(h => Wins.Show(h, Native.SW_MINIMIZE))),
            new Shortcut(Keys.Home, "rescue lost windows to this monitor", () => Notify(Wins.RescueOffScreen())),
        };
        var failed = shortcuts.Where(s => !hotkeys.Register(s)).Select(s => s.KeysText).ToList();
        if (failed.Count > 0)
            tray.ShowBalloonTip(5000, DisplayName, "Another app already uses: " + string.Join(", ", failed), ToolTipIcon.Warning);
    }

    static void OnActive(Action<IntPtr> act)
    {
        IntPtr h = Native.GetForegroundWindow();
        if (h != IntPtr.Zero) act(h);
    }

    void Notify(int rescued)
    {
        tray.ShowBalloonTip(2500, DisplayName,
            rescued == 0 ? "No lost windows found." : "Moved " + rescued + " lost window(s) to the monitor you are using.", ToolTipIcon.Info);
    }

    void BuildMenu()
    {
        // Dispose last time's items (and their submenus) rather than just dropping them.
        foreach (var old in menu.Items.Cast<ToolStripItem>().ToList()) old.Dispose();
        menu.Items.Clear();
        if (boldFont == null) boldFont = new Font(menu.Font, FontStyle.Bold);
        var screens = Wins.Screens();
        var here = Wins.CurrentScreen();
        int hereIdx = Array.FindIndex(screens, s => s.DeviceName == here.DeviceName);
        string hereName = hereIdx >= 0 ? Wins.ScreenName(screens, hereIdx) : "this monitor";

        foreach (var w in Wins.List().OrderBy(x => x.ProcessName, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.Title))
        {
            IntPtr h = w.Handle;
            string label = w.Title.Length > 60 ? w.Title.Substring(0, 57) + "..." : w.Title;
            if (Wins.IsOffScreen(h)) label += "   [lost, off screen]";
            else if (Native.IsIconic(h)) label += "   [minimized]";
            var item = new ToolStripMenuItem(label.Replace("&", "&&"), IconFor(w.ExePath));
            item.ToolTipText = "Click to focus this window, or hover for more options";
            // Clicking the window itself (not a submenu entry) focuses it.
            item.Click += delegate { menu.Close(); Wins.Focus(h); };

            var bring = new ToolStripMenuItem("Bring here: " + hereName, null, delegate { Wins.BringHere(h); });
            bring.Font = boldFont;
            item.DropDownItems.Add(bring);
            item.DropDownItems.Add(new ToolStripSeparator());

            var onScreen = Screen.FromRectangle(Wins.Rect(h));
            for (int i = 0; i < screens.Length; i++)
            {
                var target = screens[i];
                var mi = new ToolStripMenuItem("Move to " + Wins.ScreenName(screens, i), null, delegate { Wins.MoveTo(h, target); });
                mi.Checked = !Wins.IsOffScreen(h) && target.DeviceName == onScreen.DeviceName;
                item.DropDownItems.Add(mi);
            }
            item.DropDownItems.Add(new ToolStripSeparator());
            item.DropDownItems.Add("Focus (bring to front)", null, delegate { Wins.Focus(h); });
            item.DropDownItems.Add("Maximize", null, delegate { Wins.Show(h, Native.SW_MAXIMIZE); });
            item.DropDownItems.Add("Minimize", null, delegate { Wins.Show(h, Native.SW_MINIMIZE); });
            item.DropDownItems.Add("Restore", null, delegate { Wins.Show(h, Native.SW_RESTORE); });
            item.DropDownItems.Add("Center on its monitor", null, delegate { Wins.Center(h); });
            menu.Items.Add(item);
        }

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Rescue lost windows (bring here: " + hereName + ")", null, delegate { Notify(Wins.RescueOffScreen()); }));
        var keys = new ToolStripMenuItem("Shortcuts");
        foreach (var s in shortcuts)
            keys.DropDownItems.Add(new ToolStripMenuItem(s.KeysText + ":  " + s.Description) { Enabled = false });
        menu.Items.Add(keys);
        var startup = new ToolStripMenuItem("Start with Windows") { Checked = StartsWithWindows() };
        startup.Click += delegate { SetStartWithWindows(!startup.Checked); };
        menu.Items.Add(startup);
        menu.Items.Add("Exit", null, delegate { ExitThread(); });
    }

    Image IconFor(string exe)
    {
        if (string.IsNullOrEmpty(exe)) return null;
        Image img;
        if (iconCache.TryGetValue(exe, out img)) return img;
        try
        {
            using (var ico = Icon.ExtractAssociatedIcon(exe))
                img = new Icon(ico, 16, 16).ToBitmap();
        }
        catch { img = null; }
        iconCache[exe] = img;
        return img;
    }

    static bool StartsWithWindows()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
            return k != null && k.GetValue(AppName) != null;
    }

    static void SetStartWithWindows(bool on)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (on) k.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
            else k.DeleteValue(AppName, false);
        }
    }

    // Three small monitors, the middle one highlighted.
    static Icon MakeIcon()
    {
        var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            using (var side = new SolidBrush(Color.FromArgb(160, 170, 185)))
            using (var mid = new SolidBrush(Color.FromArgb(70, 150, 255)))
            using (var stand = new SolidBrush(Color.FromArgb(200, 200, 200)))
            {
                g.FillRectangle(side, 0, 10, 9, 12);
                g.FillRectangle(mid, 10, 6, 12, 16);
                g.FillRectangle(side, 23, 10, 9, 12);
                g.FillRectangle(stand, 14, 23, 4, 4);
                g.FillRectangle(stand, 10, 27, 12, 3);
            }
        }
        // Icon.FromHandle does not own the HICON, so clone it and free the original.
        IntPtr hIcon = bmp.GetHicon();
        try { using (var tmp = Icon.FromHandle(hIcon)) return (Icon)tmp.Clone(); }
        finally { Native.DestroyIcon(hIcon); bmp.Dispose(); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (foregroundHook != IntPtr.Zero) Native.UnhookWinEvent(foregroundHook);
            hotkeys.Dispose();
            tray.Visible = false;
            tray.Dispose();
            trayIcon.Dispose();
            menu.Dispose();
            if (boldFont != null) boldFont.Dispose();
            foreach (var img in iconCache.Values) if (img != null) img.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void ExitThreadCore()
    {
        tray.Visible = false;
        base.ExitThreadCore();
    }
}

static class Program
{
    [STAThread]
    static void Main()
    {
        bool fresh;
        using (new Mutex(true, "WindowFinder_SingleInstance", out fresh))
        {
            if (!fresh) return;
            // Per-monitor DPI awareness, so window and screen coordinates are real pixels on
            // mixed-DPI setups. The call does not exist before Windows 10 1703; ignore that.
            try { Native.SetProcessDpiAwarenessContext(Native.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2); } catch (EntryPointNotFoundException) { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var app = new TrayApp()) Application.Run(app);
        }
    }
}
