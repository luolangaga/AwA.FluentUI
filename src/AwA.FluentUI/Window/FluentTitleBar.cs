using AwAUI;
using AwAUI.Controls;
using AwAUI.Platform;
using AwAUI.UI;
using WindowHost = AwAUI.UI.Window;

namespace AwA.FluentUI;

/// <summary>
/// The WinUI Gallery title bar: pane toggle, 16px app icon, 12px title, a wide search lane and the three
/// caption buttons. Drawn by the app for a borderless window; the row drags and double-click maximizes.
/// </summary>
public sealed partial class FluentTitleBar : Component
{
    public double Height { get; set; } = 48;
    public string Title { get; set; } = "";
    public ImageSource? IconSource { get; set; }

    /// <summary>Lane between the title and the caption buttons; the search box lives here.</summary>
    public Node? Content { get; set; }

    public Node? RightHeader { get; set; }
    public bool ShowCaptionButtons { get; set; } = true;
    internal bool UsePlatformChrome { get; set; }
    internal bool SystemCaptionInput { get; set; }
    public bool IsPaneToggleVisible { get; set; } = true;
    public Action? PaneToggleInvoked { get; set; }
    public string PaneToggleLabel { get; set; } = "导航";
    public bool IsBackButtonVisible { get; set; }
    public Action? BackButtonInvoked { get; set; }
    public bool IsActive { get; set; } = true;
    internal const int DefaultCaptionButtonWidth = 48;
    public double CaptionButtonWidth { get; set; } = DefaultCaptionButtonWidth;

    /// <summary>Row background. Transparent lets the window backdrop show through; opaque matches the app layer.</summary>
    public string Background { get; set; } = "transparent";

    /// <summary>Window operations; defaults to the hosting window and can be replaced by a custom host.</summary>
    public IWindowActions? WindowActions { get; set; }

    protected override string ScopedStyleSheet => Styles;

    WindowHost? _window;

    protected override void OnMount()
    {
        _window = HostWindow;
        if (_window is not null) _window.StateChanged += OnWindowStateChanged;
    }

    protected override void OnUnmount()
    {
        if (_window is not null) _window.StateChanged -= OnWindowStateChanged;
        _window = null;
    }

    // The maximize glyph tracks the real window state instead of the last click.
    void OnWindowStateChanged(WindowHost window) => Invalidate();

    IWindowActions Actions => WindowActions ?? HostWindow.AsWindowActions();

    DateTime _lastPress;
    Point _lastPressPoint;
    const int DoublePressMs = 500;
    const float DoublePressSlop = 6;

    /// <summary>
    /// Starts a window move from empty bar areas. Only the drag zone, the title text and the spacer use
    /// this; caption and toolbar buttons keep their own press handling. A second press inside the
    /// double-click window toggles maximize instead of starting another move.
    /// </summary>
    void Drag(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        // Presses on the toolbar lane, the caption buttons or a text field belong to those controls.
        if (IsInteractiveTarget(e.Target)) return;
        var now = DateTime.UtcNow;
        var isDouble = (now - _lastPress).TotalMilliseconds is > 0 and < DoublePressMs &&
            Math.Abs(e.Position.X - _lastPressPoint.X) < DoublePressSlop &&
            Math.Abs(e.Position.Y - _lastPressPoint.Y) < DoublePressSlop;
        _lastPress = isDouble ? default : now;
        _lastPressPoint = e.Position;
        if (isDouble)
        {
            ToggleMaximize();
            return;
        }
        Actions.BeginDragMove();
    }

    static bool IsInteractiveTarget(Element? target)
    {
        for (var element = target; element is not null; element = element.Parent)
        {
            var classes = element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (classes.Contains("fwtb-button") || classes.Contains("fwtb-caption") || classes.Contains("fwtb-lane")) return true;
            if (classes.Contains("fwtb")) return false;
        }
        return false;
    }

    void ToggleMaximize()
    {
        Actions.ToggleMaximize();
        // Update the glyph immediately; a real window also raises StateChanged, a custom host may not.
        Invalidate();
    }

    Node Glyph(string glyph, string css) => new Text(glyph) { Class = css };

    // Caption controls use the built-in button element, not the themed Button control: the Fluent
    // control chrome (fill, border, radius, elevation) must not appear in the window frame.
    Node IconButton(string label, AnimatedVisualSource source, Action invoke)
        => AnimatedIcon.FollowButtonState(new AwAUI.UI.Button
        {
            Key = source,
            Class = "fwtb-button",
            AriaLabel = label,
            OnClick = _ => invoke(),
            Children = [new AnimatedIcon(source) { Size = 16, Class = "fwtb-animated-glyph" }],
        });

    Node CaptionButton(string label, string glyph, Action invoke, string region, string extra = "")
        => SystemCaptionInput
            ? new Div
            {
                Class = "fwtb-caption fwtb-system-caption",
                Style = $"width:{CaptionButtonWidth}px;pointer-events:none",
                Attributes = { ["aria-hidden"] = "true" },
                Children = [Glyph(glyph, "fwtb-caption-glyph")],
            }
            : new AwAUI.UI.Button
        {
            Class = "fwtb-caption " + extra,
            AriaLabel = label,
            OnClick = _ => invoke(),
            Style = $"width:{CaptionButtonWidth}px",
            Attributes = { ["data-window-region"] = UsePlatformChrome ? region : null },
            Children = [Glyph(glyph, "fwtb-caption-glyph")],
        };

    protected override Node Build()
    {
        var window = HostWindow;
        var maximized = Actions.IsMaximized;
        var left = new NodeList();
        if (IsBackButtonVisible) left.Add(IconButton("返回", AnimatedVisualSource.AnimatedBackVisualSource, () => BackButtonInvoked?.Invoke()));
        if (IsPaneToggleVisible) left.Add(IconButton(PaneToggleLabel, AnimatedVisualSource.AnimatedGlobalNavigationButtonVisualSource, () => PaneToggleInvoked?.Invoke()));
        if (IconSource is not null) left.Add(new Image(IconSource)
        {
            Width = 16, Height = 16, Alt = "", Class = "fwtb-icon",
            Attributes = UsePlatformChrome ? new AttributeDictionary { ["data-window-region"] = "sysmenu" } : null,
        });
        if (!string.IsNullOrEmpty(Title)) left.Add(new Text(Title) { Class = "fwtb-title" });

        var nodes = new NodeList();
        nodes.AddRange(left);
        if (Content is not null) nodes.Add(new Div { Class = "fwtb-lane", Attributes = { ["data-window-region"] = UsePlatformChrome ? "client" : null }, Children = [Content] });
        if (RightHeader is not null) nodes.Add(new Div { Class = "fwtb-right", Children = [RightHeader] });
        nodes.Add(new Div { Class = "fwtb-spacer" });
        bool hasCaptions = ShowCaptionButtons && (WindowActions is not null || window is not null);
        if (hasCaptions)
            nodes.Add(new Div
            {
                Class = "fwtb-captions",
                Children = [
                    CaptionButton("最小化", "\uE921", () => Actions.Minimize(), "minimize"),
                    CaptionButton(maximized ? "还原" : "最大化", maximized ? "\uE923" : "\uE922", ToggleMaximize, "maximize"),
                    CaptionButton("关闭", "\uE8BB", () => Actions.Close(), "close", "fwtb-close"),
                ],
            });

        return new Div
        {
            Class = "fwtb" + (IsActive ? "" : " fwtb-inactive") + (IsBackButtonVisible ? " fwtb-has-back" : ""),
            Style = FormattableString.Invariant($"height:{Height}px;background-color:{Background};padding-right:{(hasCaptions ? CaptionButtonWidth * 3 + 8 : 0)}px"),
            Attributes = { ["data-window-region"] = UsePlatformChrome ? "caption" : null },
            OnPointerDown = UsePlatformChrome ? null : Drag,
            Children = nodes,
        };
    }

    const string Styles = """
        .fwtb {
            position: relative; display: flex; align-items: center; flex-shrink: 0;
            padding: 0 0 0 4px; gap: 4px; height: 48px;
            background-color: transparent; color: var(--TextFillColorPrimaryBrush, #1b1b1b);
            font-family: "Segoe UI Variable Small", "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif;
            user-select: none;
        }
        .fwtb-inactive { color: var(--TextFillColorTertiaryBrush, #9a9a9a); }
        .fwtb > * { position: relative; z-index: 1; }
        .fwtb-icon { flex-shrink: 0; object-fit: contain; margin-left: 8px; margin-right: 8px; }
        .fwtb-title {
            font-size: 12px; line-height: 16px; white-space: nowrap; flex-shrink: 1; min-width: 0;
            overflow: hidden; text-overflow: ellipsis; max-width: 260px; margin-right: 12px;
        }
        .fwtb-button {
            width: 40px; height: 32px; flex-shrink: 0; margin: 0;
            border: 0; border-radius: 4px; padding: 0; box-shadow: none; outline-offset: -2px;
            background-color: transparent; background-image: none; color: inherit; cursor: default;
            display: flex; align-items: center; justify-content: center;
            transition: background-color 83ms cubic-bezier(0,0,0,1);
        }
        .fwtb-button:hover { background-color: var(--SubtleFillColorSecondaryBrush, rgba(0,0,0,.06)); }
        .fwtb-button:active { background-color: var(--SubtleFillColorTertiaryBrush, rgba(0,0,0,.04)); }
        .fwtb-button:focus-visible { outline: 2px solid var(--aw-text); outline-offset: -2px; }
        .fwtb-animated-glyph { flex-shrink: 0; pointer-events: none; }
        .fwtb-lane {
            flex: 1 1 320px; min-width: 0; max-width: 700px; overflow: hidden;
            display: flex; align-items: center;
        }
        .fwtb-right { display: flex; align-items: center; flex-shrink: 0; }
        .fwtb-spacer { flex: 1 1 0; min-width: 0; }
        .fwtb > .fwtb-captions { position: absolute; right: 0; top: 0; z-index: 2; display: flex; align-items: stretch; height: 100%; }
        .fwtb-caption {
            display: flex; align-items: center; justify-content: center; flex-shrink: 0;
            height: 100%; margin: 0; border: 0; border-radius: 0; padding: 0;
            background-color: transparent; background-image: none; box-shadow: none;
            color: inherit; cursor: default; outline-offset: -2px;
            transition: background-color 83ms cubic-bezier(0,0,0,1), color 83ms cubic-bezier(0,0,0,1);
        }
        .fwtb-caption:hover { background-color: var(--SubtleFillColorSecondaryBrush, rgba(0,0,0,.06)); }
        .fwtb-caption:active { background-color: var(--SubtleFillColorTertiaryBrush, rgba(0,0,0,.04)); }
        .fwtb-close:hover { background-color: #c42b1c; color: #ffffff; }
        .fwtb-close:active { background-color: #b22a1a; color: #ffffff; }
        .fwtb-caption-glyph { font-family: "Segoe Fluent Icons", "Segoe MDL2 Assets"; font-size: 10px; line-height: 10px; }
        .fwtb-caption:focus-visible { outline: 2px solid var(--aw-text); outline-offset: -2px; }
        """;
}

/// <summary>Eight resize grips for a borderless window. Place as the last child of the window root.</summary>
public sealed partial class WindowResizeGrips : Component
{
    public double GripSize { get; set; } = 5;

    /// <summary>Window operations; defaults to the hosting window and can be replaced by a custom host.</summary>
    public IWindowActions? WindowActions { get; set; }

    protected override string ScopedStyleSheet => """
        .fwgrips { position: absolute; left: 0; top: 0; width: 100%; height: 100%; pointer-events: none; z-index: 1000; }
        .fwgrip { position: absolute; pointer-events: auto; }
        .fwgrip-n  { left: 8px; top: 0; width: 100%; height: var(--fw-grip); cursor: n-resize; }
        .fwgrip-s  { left: 0; bottom: 0; width: 100%; height: var(--fw-grip); cursor: s-resize; }
        .fwgrip-w  { left: 0; top: 0; width: var(--fw-grip); height: 100%; cursor: w-resize; }
        .fwgrip-e  { right: 0; top: 0; width: var(--fw-grip); height: 100%; cursor: e-resize; }
        .fwgrip-nw { left: 0; top: 0; width: 8px; height: 8px; cursor: nw-resize; }
        .fwgrip-ne { right: 0; top: 0; width: 8px; height: 8px; cursor: ne-resize; }
        .fwgrip-sw { left: 0; bottom: 0; width: 8px; height: 8px; cursor: sw-resize; }
        .fwgrip-se { right: 0; bottom: 0; width: 8px; height: 8px; cursor: se-resize; }
        """;

    Node Grip(string suffix, WindowResizeEdge edge)
    {
        var actions = WindowActions ?? HostWindow.AsWindowActions();
        return new Div
        {
            Class = "fwgrip fwgrip-" + suffix,
            OnPointerDown = e =>
            {
                if (e.Button != PointerButtons.Left) return;
                e.PreventDefault();
                actions.BeginDragResize(edge);
            }
        };
    }

    protected override Node Build() => new Div
    {
        Class = "fwgrips",
        Style = $"--fw-grip:{GripSize}px",
        Children = [
            Grip("n", WindowResizeEdge.North), Grip("s", WindowResizeEdge.South),
            Grip("w", WindowResizeEdge.West), Grip("e", WindowResizeEdge.East),
            Grip("nw", WindowResizeEdge.NorthWest), Grip("ne", WindowResizeEdge.NorthEast),
            Grip("sw", WindowResizeEdge.SouthWest), Grip("se", WindowResizeEdge.SouthEast),
        ]
    };
}
