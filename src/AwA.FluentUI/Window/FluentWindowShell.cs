using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>
/// The whole Windows 11 window frame in one component: an optional 48px title bar (pane toggle, icon,
/// title, content lane, caption buttons), the app content, the eight resize grips and the DWM material.
/// The shell follows activation and system personalization by itself; apps only supply content.
/// </summary>
/// <example>
/// <code>
/// window.Content = new FluentWindowShell
/// {
///     Title = "示例",
///     Icon = ImageSource.FromFile("Assets/AppIcon.png"),
///     TitleBarContent = searchBox,
///     PaneToggleInvoked = () => TogglePane(),
///     Content = body,
/// };
/// </code>
/// </example>
public sealed partial class FluentWindowShell : Component
{
    protected override string ScopedStyleSheet => """
        .fwshell { position: relative; width: 100%; height: 100%; display: flex; flex-direction: column;
            background-color: var(--aw-bg); color: var(--aw-text); overflow: hidden; }
        .fwshell-body { flex: 1; min-height: 0; display: flex; }
        .fwshell-content { flex: 1; min-width: 0; min-height: 0; display: flex; flex-direction: column; }
        """;

    public string? Title { get; set; }
    public ImageSource? Icon { get; set; }

    /// <summary>Title bar lane, normally the search box.</summary>
    public Node? TitleBarContent { get; set; }

    /// <summary>App content below the title bar.</summary>
    public Node? Content { get; set; }

    /// <summary>Optional pane placed left of <see cref="Content"/>; the caller keeps the layout simple.</summary>
    public Node? Pane { get; set; }

    public bool ShowTitleBar { get; set; } = true;
    public bool ShowCaptionButtons { get; set; } = true;
    public bool ShowResizeGrips { get; set; } = true;

    /// <summary>Use the host's ExtendClientArea frame, with AwAUI-native caption hit testing and resizing.
    /// The host owns its backdrop and theme in this mode.</summary>
    public bool UsePlatformChrome { get; set; }
    /// <summary>Only paint the caption glyphs; the host provides native input and accessibility.</summary>
    public bool SystemCaptionInput { get; set; }

    /// <summary>DWM material. <see cref="WindowBackdrop.Mica"/> matches WinUI's default window.</summary>
    public WindowBackdrop Backdrop { get; set; } = WindowBackdrop.Mica;
    public bool RoundedCorners { get; set; } = true;
    /// <summary>Last resolved appearance; the shell updates it from Windows personalization.</summary>
    public bool DarkMode => _appearance.IsDark;
    public string? TitleBarBackground { get; set; } = "transparent";

    public Action? PaneToggleInvoked { get; set; }
    public string PaneToggleLabel { get; set; } = "导航";
    public bool ShowBackButton { get; set; }
    public Action? BackButtonInvoked { get; set; }

    /// <summary>Window operations for the title bar and grips; defaults to the hosting window.</summary>
    public IWindowActions? WindowActions { get; set; }

    /// <summary>Whether the borderless window reports its maximize button to Windows (snap layouts).</summary>
    public static bool IsSnapLayoutsEnabled =>
        !OperatingSystem.IsWindows() || WindowSnapLayouts.IsAttached;

    Window? _window;
    SystemAppearance _appearance = SystemAppearance.Light;

    protected override void OnMount()
    {
        _window = HostWindow;
        if (_window is null) return;
        _window.Opened += OnWindowChanged;
        _window.Activated += OnWindowChanged;
        _window.StateChanged += OnWindowChanged;
        Apply();
        EnableSnapLayouts();
    }

    IntPtr _snapHwnd;

    void EnableSnapLayouts()
    {
        if (UsePlatformChrome || _snapHwnd != IntPtr.Zero || _window is null || !ShowTitleBar || !ShowCaptionButtons ||
            !OperatingSystem.IsWindows() || !FluentWindowChrome.TryGetHandle(_window, out var hwnd)) return;
        AttachSnap(hwnd);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    void AttachSnap(IntPtr hwnd)
    {
        var actions = WindowActions ?? _window!.AsWindowActions();
        if (WindowSnapLayouts.Attach(hwnd, () => actions.ToggleMaximize(),
            () => WindowSnapLayouts.ComputeMaximizeRect(WindowSnapLayouts.ClientWidth(hwnd), 48,
                WindowSnapLayouts.ScaleFor(hwnd)), () => ShowResizeGrips, drawsCaptionButtons: true))
            _snapHwnd = hwnd;
    }

    protected override void OnUnmount()
    {
        if (_snapHwnd != IntPtr.Zero && OperatingSystem.IsWindows())
        {
            WindowSnapLayouts.Detach(_snapHwnd);
            _snapHwnd = IntPtr.Zero;
        }
        if (_window is null) return;
        _window.Opened -= OnWindowChanged;
        _window.Activated -= OnWindowChanged;
        _window.StateChanged -= OnWindowChanged;
        _window = null;
    }

    void OnWindowChanged(Window window)
    {
        Apply();
        EnableSnapLayouts();
        Invalidate();
    }

    /// <summary>Applies the DWM material for the current system appearance.</summary>
    public void Apply()
    {
        if (_window is null) return;
        _appearance = SystemAppearance.Current();
        if (UsePlatformChrome) return;
        FluentWindowChrome.TryApply(_window, new FluentWindowOptions
        {
            DarkMode = _appearance.IsDark,
            Backdrop = Backdrop,
            ResetCaptionColors = Backdrop is WindowBackdrop.Mica or WindowBackdrop.Acrylic or WindowBackdrop.Tabbed,
            RoundedCorners = RoundedCorners,
            CaptionColor = _appearance.IsDark ? "#202020" : "#f3f3f3",
            BorderColor = _appearance.IsDark ? "#3a3a3a" : "#dadada",
            TextColor = _appearance.IsDark ? "#f5f5f5" : "#1b1b1b",
        });
    }

    protected override Node Build()
    {
        var nodes = new NodeList();
        if (ShowTitleBar)
            nodes.Add(new FluentTitleBar
            {
                Title = Title ?? "",
                IconSource = Icon,
                Content = TitleBarContent,
                IsPaneToggleVisible = PaneToggleInvoked is not null,
                PaneToggleInvoked = PaneToggleInvoked,
                PaneToggleLabel = PaneToggleLabel,
                IsBackButtonVisible = ShowBackButton,
                BackButtonInvoked = BackButtonInvoked,
                WindowActions = WindowActions,
                ShowCaptionButtons = ShowCaptionButtons,
                UsePlatformChrome = UsePlatformChrome,
                SystemCaptionInput = SystemCaptionInput,
                IsActive = _window?.IsActive ?? true,
                Background = TitleBarBackground ?? "transparent",
            });
        nodes.Add(new Div
        {
            Class = "fwshell-body",
            Children = Pane is null ? [new Div { Class = "fwshell-content", Children = Content is null ? [] : [Content] }]
                : [Pane, new Div { Class = "fwshell-content", Children = Content is null ? [] : [Content] }]
        });
        if (ShowResizeGrips && !UsePlatformChrome) nodes.Add(new WindowResizeGrips { WindowActions = WindowActions });
        return new Div { Class = "fwshell", Children = nodes };
    }
}

public static class FluentWindowExtensions
{
    /// <summary>
    /// Wires a window to the Fluent chrome: applies DWM material on open, re-applies it when the window is
    /// activated, and follows Windows light/dark mode. Safe to call for windows that draw their own title bar.
    /// </summary>
    public static Window UseFluentChrome(this Window window, Action<FluentWindowOptions>? configure = null)
    {
        void Apply(Window _)
        {
            var appearance = SystemAppearance.Current();
            var options = FluentWindowOptions.FromAppearance(appearance);
            configure?.Invoke(options);
            FluentWindowChrome.TryApply(window, options);
        }
        window.Opened += Apply;
        window.Activated += Apply;
        return window;
    }
}
