using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace AwA.FluentUI;

/// <summary>
/// Makes the self-drawn maximize button participate in the Windows snap layout flyout.
/// <para>
/// Windows only offers the layout picker when the pointer hovers a window part that hit-tests as
/// <c>HTMAXBUTTON</c>. A borderless (client-area-only) window that paints its own caption buttons never
/// reports that, so the flyout appears but the chosen layout does nothing. This helper subclasses the
/// window, reports the maximize button rectangle as <c>HTMAXBUTTON</c> and forwards the resulting
/// non-client click to the app's own maximize command.
/// </para>
/// </summary>
[SupportedOSPlatform("windows")]
public static class WindowSnapLayouts
{
    const int WM_NCCALCSIZE = 0x0083;
    const int WM_NCHITTEST = 0x0084;
    const int WM_NCLBUTTONDOWN = 0x00A1;
    const int WM_NCLBUTTONUP = 0x00A2;
    const int WM_LBUTTONUP = 0x0202;
    const int WM_CAPTURECHANGED = 0x0215;
    const int WM_CANCELMODE = 0x001F;
    const int WM_NCDESTROY = 0x0082;
    const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14;
    const int HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;
    const int HTMAXBUTTON = 9;
    const int HTCLIENT = 1;
    const int GWL_EXSTYLE = -20;
    const int WS_EX_TOOLWINDOW = 0x00000080;
    const long WS_EX_NOREDIRECTIONBITMAP = 0x00200000;
    const uint GA_ROOT = 2;

    static readonly SubclassProc s_proc = Handler;
    static readonly System.Collections.Generic.Dictionary<IntPtr, Entry> s_entries = [];
    static int s_nextId = 1;

    sealed class Entry
    {
        public required Action Maximize;
        public required Func<Rect> ButtonRect;
        public Func<bool>? ResizeEnabled;
        public int Id;
        public IntPtr OriginalStyle;
        public bool Pressed;

    }

    /// <summary>Maximize button rectangle in client pixels.</summary>
    public readonly record struct Rect(int Left, int Top, int Right, int Bottom)
    {
        public bool Contains(int x, int y) => x >= Left && x < Right && y >= Top && y < Bottom;
    }

    /// <summary>
    /// The caption strip uses WinUI metrics: 46 DIP per button, maximum is the middle of the three
    /// (minimize / maximize / close).
    /// </summary>
    public static Rect ComputeMaximizeRect(int clientWidth, int titleBarHeight, double scale, double buttonWidth = FluentTitleBar.DefaultCaptionButtonWidth)
    {
        int button = Math.Max(1, (int)Math.Round(buttonWidth * scale));
        int strip = button * 3;
        int left = Math.Max(0, clientWidth - strip) + button;
        return new Rect(left, 0, left + button, Math.Max(1, (int)Math.Round(titleBarHeight * scale)));
    }

    /// <summary>Subclasses the window so the maximize button hit-tests as the system caption button.</summary>
    public static bool Attach(IntPtr hwnd, Action maximize, Func<Rect> buttonRect)
        => Attach(hwnd, maximize, buttonRect, null);

    internal static bool Attach(IntPtr hwnd, Action maximize, Func<Rect> buttonRect, Func<bool>? resizeEnabled, bool drawsCaptionButtons = false)
    {
        if (hwnd == IntPtr.Zero || !OperatingSystem.IsWindows()) return false;
        if (s_entries.ContainsKey(hwnd)) return true;
        var entry = new Entry
        {
            Maximize = maximize, ButtonRect = buttonRect, ResizeEnabled = resizeEnabled, Id = s_nextId++,
            OriginalStyle = GetWindowLongPtr(hwnd, StyleIndex),
        };
        if (!SetWindowSubclass(hwnd, s_proc, (IntPtr)entry.Id, IntPtr.Zero)) return false;
        s_entries[hwnd] = entry;
        EnsureCaptionStyles(hwnd, drawsCaptionButtons);
        return true;
    }

    /// <summary>
    /// Asks the window what the given client point hit-tests as. Used to verify that subclassing took
    /// effect without needing a real pointer.
    /// </summary>
    public static int HitTest(IntPtr hwnd, int clientX, int clientY)
    {
        if (hwnd == IntPtr.Zero || !OperatingSystem.IsWindows()) return 0;
        var point = new POINT { x = clientX, y = clientY };
        if (!ClientToScreen(hwnd, ref point)) return 0;
        long packed = ((long)(point.y & 0xFFFF) << 16) | (uint)(point.x & 0xFFFF);
        var result = SendMessage(hwnd, WM_NCHITTEST, IntPtr.Zero, (IntPtr)packed);
        return (int)(long)result;
    }

    /// <summary>
    /// Window styles that decide whether Windows offers snapping at all. A borderless window created as a
    /// popup is missing WS_MAXIMIZEBOX/WS_THICKFRAME, and then the flyout shows but picks do nothing.
    /// </summary>
    public static string DescribeStyles(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !OperatingSystem.IsWindows()) return "n/a";
        long style = GetWindowLongPtr(hwnd, StyleIndex).ToInt64();
        long exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        static string Flag(long value, long mask, string name) => (value & mask) != 0 ? name : "";
        var styles = string.Join(" ", new[]
        {
            ((style & 0x00C00000) == 0x00C00000 ? "WS_CAPTION" : ""), Flag(style, 0x00040000, "WS_THICKFRAME"),
            Flag(style, 0x00010000, "WS_MAXIMIZEBOX"), Flag(style, 0x00020000, "WS_MINIMIZEBOX"),
            Flag(style, 0x00080000, "WS_SYSMENU"), Flag(style, 0x80000000, "WS_POPUP"),
            Flag(exStyle, WS_EX_TOOLWINDOW, "WS_EX_TOOLWINDOW"),
        }.Where(s => s.Length > 0));
        return $"style=0x{style:X8} ex=0x{exStyle:X8} [{styles}]";
    }

    /// <summary>
    /// Adds the caption frame styles needed for snapping while the app keeps drawing the whole client area.
    /// Safe to call repeatedly.
    /// </summary>
    public static bool EnsureCaptionStyles(IntPtr hwnd) => EnsureCaptionStyles(hwnd, false);

    static bool EnsureCaptionStyles(IntPtr hwnd, bool drawsCaptionButtons)
    {
        if (hwnd == IntPtr.Zero || !OperatingSystem.IsWindows()) return false;
        long style = GetWindowLongPtr(hwnd, StyleIndex).ToInt64();
        const long ThickFrame = 0x00040000, MaximizeBox = 0x00010000, MinimizeBox = 0x00020000, SysMenu = 0x00080000;
        const long Popup = 0x80000000L;
        // The subclass supplies geometry and HTMAXBUTTON. Keep resizing and system-menu
        // styles, but do not ask DWM to draw a second set of buttons behind ours.
        const long Caption = 0x00C00000;
        long wanted = (style & ~(Popup | Caption)) | ThickFrame | MaximizeBox | MinimizeBox | SysMenu;
        if (!drawsCaptionButtons) wanted |= Caption;
        if (wanted == style) return true;
        SetWindowLongPtr(hwnd, StyleIndex, (IntPtr)wanted);
        SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0027 /*NOMOVE|NOSIZE|NOZORDER|NOACTIVATE|FRAMECHANGED*/);
        return true;
    }

    /// <summary>Maximize button hit test value Windows uses for the snap layout flyout.</summary>
    public const int MaxButtonHitTest = HTMAXBUTTON;

    /// <summary>How many WM_NCCALCSIZE messages the subclass has intercepted (diagnostics).</summary>
    public static int NcCalcCount { get; private set; }

    /// <summary>How many window messages the subclass has seen at all (diagnostics).</summary>
    public static int MessageCount { get; private set; }

    /// <summary>Whether the window reports a system backdrop (WS_EX_NOREDIRECTIONBITMAP).</summary>
    public static bool HasBackdrop(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !OperatingSystem.IsWindows()) return false;
        long ex = GetWindowLongPtr(hwnd, -20).ToInt64();
        return (ex & WS_EX_NOREDIRECTIONBITMAP) != 0;
    }

    /// <summary>True when the running window has been subclassed for snap layouts.</summary>
    public static bool IsAttached => s_entries.Count > 0;

    public static void Detach(IntPtr hwnd) => Detach(hwnd, restoreStyle: true);

    static void Detach(IntPtr hwnd, bool restoreStyle)
    {
        if (hwnd == IntPtr.Zero || !s_entries.Remove(hwnd, out var entry)) return;
        RemoveWindowSubclass(hwnd, s_proc, (IntPtr)entry.Id);
        if (!restoreStyle || !IsWindow(hwnd) || GetWindowLongPtr(hwnd, StyleIndex) == entry.OriginalStyle) return;
        SetWindowLongPtr(hwnd, StyleIndex, entry.OriginalStyle);
        SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0027 /*NOMOVE|NOSIZE|NOZORDER|NOACTIVATE|FRAMECHANGED*/);
    }

    static IntPtr Handler(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam, IntPtr id, IntPtr data)
    {
        if (!s_entries.TryGetValue(hwnd, out var entry)) return DefSubclassProc(hwnd, msg, wParam, lParam);
        MessageCount++;
        switch (msg)
        {

            case WM_NCCALCSIZE when lParam != IntPtr.Zero:
            {
                NcCalcCount++;
                // Return the whole client rectangle for a restored window.
                // For a maximized window, the system rectangle can be larger
                // than the monitor; keep all custom content inside its work area.
                if (IsZoomed(hwnd))
                {
                    var monitor = MonitorFromWindow(hwnd, 2);
                    var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
                    if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
                    {
                        var rect = Marshal.PtrToStructure<RECT>(lParam);
                        rect.left = Math.Max(rect.left, info.Work.left);
                        rect.top = Math.Max(rect.top, info.Work.top);
                        rect.right = Math.Min(rect.right, info.Work.right);
                        rect.bottom = Math.Min(rect.bottom, info.Work.bottom);
                        Marshal.StructureToPtr(rect, lParam, false);
                    }
                }
                return IntPtr.Zero;
            }
            case WM_NCHITTEST:
            {
                var screen = new System.Drawing.Point((short)((long)lParam & 0xFFFF), (short)(((long)lParam >> 16) & 0xFFFF));
                if (!GetClientPoint(hwnd, screen, out int x, out int y) || !GetClientRect(hwnd, out var bounds))
                    return DefSubclassProc(hwnd, msg, wParam, lParam);
                int edge = IsZoomed(hwnd) || entry.ResizeEnabled?.Invoke() == false
                    ? HTCLIENT : ResizeHitTest(x, y, bounds.right, bounds.bottom, ScaleFor(hwnd));
                if (edge != HTCLIENT) return (IntPtr)edge;
                return entry.ButtonRect().Contains(x, y) ? (IntPtr)HTMAXBUTTON : (IntPtr)HTCLIENT;
            }
            case WM_NCLBUTTONDOWN when ((long)wParam) == HTMAXBUTTON:
                entry.Pressed = true;
                SetCapture(hwnd);
                return IntPtr.Zero;
            case WM_NCLBUTTONDOWN when (long)wParam is >= HTLEFT and <= HTBOTTOMRIGHT:
                // Enter the real Windows sizing loop so cursor, live resize
                // and keyboard cancellation work at every DPI.
                return DefWindowProc(hwnd, msg, wParam, lParam);
            case WM_NCLBUTTONUP when ((long)wParam) == HTMAXBUTTON:
            case WM_LBUTTONUP when entry.Pressed:
            {
                bool wasPressed = entry.Pressed;
                entry.Pressed = false;
                if (GetCapture() == hwnd) ReleaseCapture();
                if (wasPressed && GetCursorPos(out var point) && ScreenToClient(hwnd, ref point)
                    && entry.ButtonRect().Contains(point.x, point.y))
                    entry.Maximize();
                return IntPtr.Zero;
            }
            case WM_CANCELMODE:
                entry.Pressed = false;
                if (GetCapture() == hwnd) ReleaseCapture();
                break;
            case WM_CAPTURECHANGED:
                entry.Pressed = false;
                break;
            case WM_NCDESTROY:
                Detach(hwnd, restoreStyle: false);
                break;
        }
        return DefSubclassProc(hwnd, msg, wParam, lParam);
    }

    internal static int ResizeHitTest(int x, int y, int width, int height, double scale)
    {
        if (width <= 0 || height <= 0) return HTCLIENT;
        int grip = Math.Max(1, (int)Math.Round(6 * scale));
        int corner = Math.Max(grip, (int)Math.Round(12 * scale));
        if (x < -grip || y < -grip || x >= width + grip || y >= height + grip) return HTCLIENT;
        bool left = x < grip, right = x >= width - grip, top = y < grip, bottom = y >= height - grip;
        if ((left && y < corner) || (top && x < corner)) return HTTOPLEFT;
        if ((right && y < corner) || (top && x >= width - corner)) return HTTOPRIGHT;
        if ((left && y >= height - corner) || (bottom && x < corner)) return HTBOTTOMLEFT;
        if ((right && y >= height - corner) || (bottom && x >= width - corner)) return HTBOTTOMRIGHT;
        return left ? HTLEFT : right ? HTRIGHT : top ? HTTOP : bottom ? HTBOTTOM : HTCLIENT;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MonitorInfo { public int Size; public RECT Bounds, Work; public uint Flags; }
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll", EntryPoint = "DefWindowProcW")] static extern IntPtr DefWindowProc(IntPtr hwnd, uint msg, IntPtr wp, IntPtr lp);
    [DllImport("user32.dll")] static extern IntPtr SetCapture(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr GetCapture();
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT point);

    static bool GetClientPoint(IntPtr hwnd, System.Drawing.Point screen, out int x, out int y)
    {
        var point = new POINT { x = screen.X, y = screen.Y };
        if (!ScreenToClient(hwnd, ref point)) { x = y = 0; return false; }
        x = point.x;
        y = point.y;
        return true;
    }

    // The DPI scale for the caption strip: WinUI sizes the title bar in DIPs.
    public static double ScaleFor(IntPtr hwnd)
    {
        try { return GetDpiForWindow(hwnd) / 96.0; } catch (EntryPointNotFoundException) { return 1; }
    }

    public static int ClientWidth(IntPtr hwnd)
    {
        if (!GetClientRect(hwnd, out var rect)) return 0;
        return rect.right - rect.left;
    }

    /// <summary>Client vs window rectangle; equal values mean no system non-client area (no second title bar).</summary>
    public static string DescribeClientArea(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !OperatingSystem.IsWindows()) return "n/a";
        if (!GetClientRect(hwnd, out var client) || !GetWindowRect(hwnd, out var window)) return "n/a";
        int cw = client.right - client.left, ch = client.bottom - client.top;
        int ww = window.right - window.left, wh = window.bottom - window.top;
        return $"client={cw}x{ch} window={ww}x{wh} ncHeight={wh - ch}";
    }

    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int x, y; }

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int left, top, right, bottom; }

    delegate IntPtr SubclassProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam, IntPtr id, IntPtr data);

    [DllImport("comctl32.dll", SetLastError = true)]
    static extern bool SetWindowSubclass(IntPtr hwnd, SubclassProc proc, IntPtr id, IntPtr data);

    [DllImport("comctl32.dll", SetLastError = true)]
    static extern bool RemoveWindowSubclass(IntPtr hwnd, SubclassProc proc, IntPtr id);

    [DllImport("comctl32.dll")]
    static extern IntPtr DefSubclassProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    static extern bool ScreenToClient(IntPtr hwnd, ref POINT point);

    [DllImport("user32.dll")]
    static extern bool GetClientRect(IntPtr hwnd, out RECT rect);

    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

    [DllImport("user32.dll")]
    static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    static extern bool ClientToScreen(IntPtr hwnd, ref POINT point);

    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    const int StyleIndex = -16;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();

    /// <summary>
    /// The window this process owns. Preferred over the foreground window, which may belong to whatever
    /// window had focus when the shell mounted (usually the terminal that launched the app).
    /// </summary>
    public static IntPtr CurrentProcessWindow()
    {
        if (!OperatingSystem.IsWindows()) return IntPtr.Zero;
        try
        {
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            if (process.MainWindowHandle != IntPtr.Zero) return process.MainWindowHandle;
            // Fall back to the largest visible top-level window of this process.
            IntPtr found = IntPtr.Zero;
            long best = 0;
            EnumWindows((hwnd, _) =>
            {
                GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid != (uint)process.Id || !IsWindowVisible(hwnd)) return true;
                if (!GetClientRect(hwnd, out var rect)) return true;
                long area = (long)(rect.right - rect.left) * (rect.bottom - rect.top);
                if (area <= best) return true;
                best = area;
                found = hwnd;
                return true;
            }, IntPtr.Zero);
            return found;
        }
        catch (Exception) { return IntPtr.Zero; }
    }

    delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr data);

    [DllImport("user32.dll")]
    static extern bool EnumWindows(EnumWindowsProc callback, IntPtr data);

    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr hwnd);

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
}
