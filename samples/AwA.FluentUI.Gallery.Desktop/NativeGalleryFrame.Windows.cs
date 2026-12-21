#if AWAUI_GALLERY_APPWINDOW
using AwAUI.UI;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Windows.Graphics;

namespace AwA.FluentUI.Gallery;

// The Windows compositor owns non-client hit testing and the Snap flyout. The
// Gallery only draws caption glyphs; it does not subclass the HWND in this mode.
internal sealed class NativeGalleryFrame
{
    static DispatcherQueueController? s_dispatcher;
    readonly Window _window;
    readonly UIRoot _root;
    readonly AppWindow _app;
    readonly InputNonClientPointerSource _regions;
    readonly IntPtr _hwnd;
    RectInt32 _drag;
    RectInt32[] _pass = [];
    bool _set;

    internal static void InitializeThread()
    {
        if (DispatcherQueue.GetForCurrentThread() is null)
            s_dispatcher = DispatcherQueueController.CreateOnCurrentThread();
    }

    internal static void Attach(Window window)
    {
        var platform = window.Host?.Window;
        if (window.Host is not { } host ||
            platform?.GetType().GetProperty("Handle")?.GetValue(platform) is not IntPtr hwnd ||
            hwnd == IntPtr.Zero || !AppWindowTitleBar.IsCustomizationSupported())
            throw new InvalidOperationException("The Windows AppWindow title bar is unavailable.");
        _ = new NativeGalleryFrame(window, host.Root, hwnd);
    }

    NativeGalleryFrame(Window window, UIRoot root, IntPtr hwnd)
    {
        _window = window;
        _root = root;
        _hwnd = hwnd;
        var id = Win32Interop.GetWindowIdFromWindow(hwnd);
        _app = AppWindow.GetFromWindowId(id);
        var title = _app.TitleBar;
        title.ExtendsContentIntoTitleBar = true;
        title.PreferredHeightOption = TitleBarHeightOption.Tall;

        // Native buttons remain hit-testable and accessible. Explicitly suppress
        // the native foreground because the Gallery already paints these icons.
        var transparent = new Windows.UI.Color();
        title.ButtonBackgroundColor = transparent;
        title.ButtonInactiveBackgroundColor = transparent;
        title.ButtonForegroundColor = transparent;
        title.ButtonInactiveForegroundColor = transparent;
        title.ButtonHoverForegroundColor = transparent;
        title.ButtonPressedForegroundColor = transparent;

        _regions = InputNonClientPointerSource.GetForWindowId(id);
        _root.LayoutCompleted += UpdateRegions;
        _app.Changed += AppWindowChanged;
        _window.Closed += Closed;
        UpdateRegions(root);
    }

    void AppWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (args.DidSizeChange || args.DidPresenterChange) UpdateRegions(_root);
    }

    void UpdateRegions(UIRoot root)
    {
        var title = _app.TitleBar;
        var drag = new RectInt32(0, 0, Math.Max(0, _app.ClientSize.Width - title.RightInset), title.Height);
        double scale = OperatingSystem.IsWindows() ? AwA.FluentUI.WindowSnapLayouts.ScaleFor(_hwnd) : 1;
        var pass = new List<RectInt32>(3);
        Collect(root.RootElement);
        var next = pass.ToArray();
        if (_set && _drag.Equals(drag) && _pass.AsSpan().SequenceEqual(next)) return;
        _set = true;
        _drag = drag;
        _pass = next;
        // The system caption does not overlap any interactive column. Do not
        // depend on Windows choosing Passthrough over an overlapping Caption.
        var caption = new List<RectInt32>();
        int cursor = 0;
        foreach (var region in next.OrderBy(item => item.X))
        {
            if (cursor < region.X) caption.Add(new RectInt32(cursor, 0, region.X - cursor, drag.Height));
            cursor = Math.Max(cursor, region.X + region.Width);
        }
        if (cursor < drag.Width) caption.Add(new RectInt32(cursor, 0, drag.Width - cursor, drag.Height));
        _regions.SetRegionRects(NonClientRegionKind.Caption, caption.ToArray());
        _regions.SetRegionRects(NonClientRegionKind.Passthrough, next);

        if (Environment.GetCommandLineArgs().Contains("--parity-shell-settings"))
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "appwindow-regions.txt"),
                $"caption={string.Join(";", caption.Select(Format))}; client={string.Join(";", next.Select(Format))}");
        static string Format(RectInt32 r) => $"{r.X},{r.Y},{r.Width},{r.Height}";

        void Collect(Element e)
        {
            var rect = e.BoundingRect;
            int top = (int)Math.Round(rect.Y * scale);
            if (top >= drag.Height && e.Parent is not null) return;
            foreach (string name in e.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (name is not ("fwtb-button" or "fwtb-lane" or "fwtb-right")) continue;
                int l = Math.Clamp((int)Math.Round(rect.X * scale), 0, drag.Width);
                int t = Math.Clamp(top, 0, drag.Height);
                int r = Math.Clamp((int)Math.Round((rect.X + rect.Width) * scale), 0, drag.Width);
                int b = Math.Clamp((int)Math.Round((rect.Y + rect.Height) * scale), 0, drag.Height);
                if (r > l && b > t) pass.Add(new RectInt32(l, t, r - l, b - t));
                return;
            }

            foreach (Element child in e.Children) Collect(child);
        }
    }

    void Closed(Window window)
    {
        _root.LayoutCompleted -= UpdateRegions;
        _app.Changed -= AppWindowChanged;
        _window.Closed -= Closed;
    }
}
#endif
