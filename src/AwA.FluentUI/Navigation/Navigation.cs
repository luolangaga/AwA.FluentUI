using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.Platform;
using AwAUI.UI;
using Native = AwAUI.Controls;
using Trigger = AwAUI.UI.Button;

namespace AwA.FluentUI;

internal static class NavParts
{
    public static Trigger Button(string name, string glyph, Action invoke, string css = "fl-nav-icon") =>
        new(glyph) { AriaLabel = name, Class = css, OnClick = e => { if (!e.DefaultPrevented) invoke(); } };

    public static Node Glyph(string text) => new AwAUI.UI.Span { Class = "fl-nav-glyph", Children = [new Text(text)] };

    public static int Move(string key, int index, int count, Func<int, bool> enabled, bool vertical = false)
    {
        int step = key switch
        {
            "Home" => 1, "End" => -1,
            "ArrowDown" when vertical => 1, "ArrowUp" when vertical => -1,
            "ArrowRight" when !vertical => 1, "ArrowLeft" when !vertical => -1,
            _ => 0
        };
        if (step == 0) return -1;
        if (key == "Home") index = -1;
        if (key == "End") index = count;
        for (int n = 0; n < count; n++)
        {
            index = (index + step + count) % count;
            if (enabled(index)) return index;
        }
        return -1;
    }

    public static Node Page(Node? content, object key, string effect) => new Div
    {
        Key = key, Class = "fl-nav-page fl-nav-" + effect, Children = content == null ? [] : [content]
    };
}

public enum NavigationTransition { Entrance, DrillIn, SlideLeft, SlideRight, Suppress, SlideUp, Common, Continuum }

/// <summary>Frame history remembers the transition used to enter each page.</summary>
public sealed partial class Frame : Component
{
    private readonly record struct Visit(Node Page, NavigationTransition Arrival);
    private readonly Stack<Visit> _back = new(), _forward = new();
    private Node? _current;
    private NavigationTransition _arrival = NavigationTransition.Suppress;
    private NavigationTransition _effect = NavigationTransition.Suppress;
    private bool _backward;

    public Frame() { }
    public Frame(Node page) => _current = page;
    public Node? Content
    {
        get => _current;
        set
        {
            if (ReferenceEquals(value, _current)) return;
            _current = value;
            _arrival = _effect = NavigationTransition.Suppress;
            _backward = false;
            Invalidate();
        }
    }
    public bool CanGoBack => _back.Count > 0;
    public bool CanGoForward => _forward.Count > 0;
    public int BackStackDepth => _back.Count;
    public Func<Node, bool>? Navigating { get; set; }
    public Action<Node>? Navigated { get; set; }
    public NavigationTransition Transition { get; set; } = NavigationTransition.Entrance;
    public bool IsNavigationStackEnabled { get; set; } = true;
    public void ClearHistory() { _back.Clear(); _forward.Clear(); }
    public bool Navigate(Node page, NavigationTransition? transition = null)
        => Commit(new(page, transition ?? Transition), null, _back, backward: false);
    public bool GoBack() => CanGoBack && Commit(_back.Peek(), _back, _forward, backward: true);
    public bool GoForward() => CanGoForward && Commit(_forward.Peek(), _forward, _back, backward: false);

    private bool Commit(Visit target, Stack<Visit>? from, Stack<Visit> to, bool backward)
    {
        ArgumentNullException.ThrowIfNull(target.Page);
        if (ReferenceEquals(_current, target.Page) || Navigating?.Invoke(target.Page) == false) return false;
        if (from is not null) from.Pop(); else _forward.Clear();
        if (_current is not null && IsNavigationStackEnabled) to.Push(new(_current, _arrival));
        _effect = backward ? _arrival : target.Arrival;
        _arrival = target.Arrival;
        _backward = backward;
        _current = target.Page;
        Invalidate();
        Navigated?.Invoke(target.Page);
        return true;
    }

    protected override Node Build() => new Div
    {
        Class = "fl-frame", OnKeyDown = e =>
        {
            if (!e.DefaultPrevented && e.Modifiers == KeyModifiers.Alt &&
                ((e.Key == "ArrowLeft" && GoBack()) || (e.Key == "ArrowRight" && GoForward()))) e.PreventDefault();
        },
        Children = [new NavigationPageHost
        {
            PageKey = Content ?? (object)"empty", Content = Content, Effect = _effect, Backward = _backward,
        }]
    };
}

public enum SplitViewDisplayMode { Inline, Overlay, CompactInline, CompactOverlay }
public enum SplitViewPanePlacement { Left, Right }

public sealed partial class SplitView : Component
{
    private bool _open;
    public Node? Content { get; set; }
    public Node? Pane { get; set; }
    public Node? CompactPane { get; set; }
    public Node? Trigger { get; set; }
    public bool IsPaneOpen { get => _open; set { if (_open != value) { _open = value; Invalidate(); } } }
    public bool IsLightDismissEnabled { get; set; } = true;
    public Action<bool>? IsPaneOpenChanged { get; set; }
    public SplitViewDisplayMode DisplayMode { get; set; } = SplitViewDisplayMode.Overlay;
    public SplitViewPanePlacement PanePlacement { get; set; }
    public double OpenPaneLength { get; set; } = 320;
    public double CompactPaneLength { get; set; } = 48;
    /// <summary>Optional CSS brush for the pane, excluding main content and light-dismiss backdrop.</summary>
    public string? PaneBackground { get; set; }
    public string Style { get; set; } = "";
    internal bool IsNavigationPane { get; set; }
    public void TogglePane() => SetOpen(!IsPaneOpen);
    private void SetOpen(bool open) { _open = open; Invalidate(); IsPaneOpenChanged?.Invoke(open); }
    protected override Node Build() => new Native.SplitView
    {
        Class = "fl-split" + (IsNavigationPane ? "" : " fl-split-standalone") +
            (string.IsNullOrWhiteSpace(PaneBackground) ? "" : " fl-split-pane-brush"),
        Style = string.IsNullOrWhiteSpace(PaneBackground) ? Style : $"{Style};--fw-split-pane-background:{PaneBackground};",
        IsPaneOpen = IsPaneOpen,
        DisplayMode = (Native.SplitViewDisplayMode)DisplayMode,
        PanePlacement = (Native.SplitViewPanePlacement)PanePlacement,
        OpenPaneLength = OpenPaneLength, CompactPaneLength = CompactPaneLength,
        Pane = Pane == null ? [] : [Pane], CompactPane = CompactPane == null ? [] : [CompactPane],
        Content = Content, IsLightDismissEnabled = IsLightDismissEnabled, IsPaneOpenChanged = SetOpen,
        Trigger = Trigger, TriggerAriaLabel = "切换侧栏"
    };
}

public enum NavigationViewPaneDisplayMode { Auto, Left, LeftCompact, LeftMinimal, Top }
public class NavigationViewItem(string content = "", string? icon = null, Node? page = null)
{
    public string Content { get; set; } = content;
    public string? Icon { get; set; } = icon;
    public Node? Page { get; set; } = page;
    public Node? InfoBadge { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool SelectsOnInvoked { get; set; } = true;
    public bool IsExpanded { get; set; }
    public object? Tag { get; set; }
    public IReadOnlyList<NavigationViewItem> MenuItems { get; set; } = [];
    internal Ref<Element> Trigger { get; } = new();
}

public sealed class NavigationViewItemHeader(string text) : NavigationViewItem(text);
public sealed class NavigationViewItemSeparator : NavigationViewItem;

public sealed partial class NavigationView : Component
{
    private readonly Ref<Element> _root = new();
    private readonly Ref<Element> _menuRef = new();
    private Element? _positionedMenu;
    private NavigationViewItem? _positionedItem;
    private PillRow? _positionedRow, _previousRow;
    private int _pillEpoch;

    private readonly record struct PillRow(double X, double Top, double Height)
    {
        public double Inset => (Height - 16) / 2;
        public double PillTop => Top + Inset;
    }

    private void MeasurePill()
    {
        if (_menuRef.Current is not { } menu) return;
        var selected = SelectedItem;
        var row = menu.Children.FirstOrDefault(child => child.GetAttribute("aria-current") == "page");
        if (row is null || selected is null)
        {
            if (_positionedRow is null) return;
            _positionedItem = null;
            _positionedRow = _previousRow = null;
            Invalidate();
            return;
        }
        var box = row.BoundingRect;
        var parent = menu.BoundingRect;
        if (box.Height <= 0 || parent.Height <= 0) return;
        int.TryParse(row.GetAttribute("data-fw-nav-depth"), out int depth);
        bool rtl = menu.ComputedStyle?.Direction == AwAUI.Css.Values.CssDirection.Rtl;
        double x = rtl ? box.Right - parent.X - 3 - depth * 20 : box.X - parent.X + depth * 20;
        var next = new PillRow(x, box.Y - parent.Y, box.Height);
        if (_positionedMenu == menu && _positionedRow == next && ReferenceEquals(_positionedItem, selected)) return;
        _previousRow = _positionedMenu == menu && !ReferenceEquals(_positionedItem, selected) && _positionedRow != next
            ? _positionedRow : null;
        _positionedMenu = menu;
        _positionedRow = next;
        _positionedItem = selected;
        _pillEpoch++;
        Invalidate();
    }

    private void UpdatePill(UIRoot root) => MeasurePill();

    private readonly NavigationViewItem _settings = new("设置", "\uE713");
    private NavigationViewItem? _selected;
    private bool? _open;
    private NavigationViewPaneDisplayMode _automatic = NavigationViewPaneDisplayMode.Left;
    private NavigationViewPaneDisplayMode Mode => PaneDisplayMode == NavigationViewPaneDisplayMode.Auto ? _automatic : PaneDisplayMode;
    private bool Top => Mode == NavigationViewPaneDisplayMode.Top;
    public NavigationView(params NavigationViewItem[] items) => MenuItems = items;
    public IReadOnlyList<NavigationViewItem> MenuItems { get; set; }
    public IReadOnlyList<NavigationViewItem> FooterMenuItems { get; set; } = [];
    public string PaneTitle { get; set; } = "";
    public string Style { get; set; } = "";
    public NavigationViewPaneDisplayMode PaneDisplayMode { get; set; }
    public bool IsPaneOpen { get => _open ?? Mode == NavigationViewPaneDisplayMode.Left; set { _open = value; Invalidate(); } }
    public bool IsPaneToggleButtonVisible { get; set; } = true;
    public bool IsSettingsVisible { get; set; } = true;
    public bool IsBackButtonVisible { get; set; }
    public bool IsBackEnabled { get; set; } = true;
    public double CompactModeThresholdWidth { get; set; } = 641;
    public double ExpandedModeThresholdWidth { get; set; } = 1008;
    public double OpenPaneLength { get; set; } = 320;
    public double CompactPaneLength { get; set; } = 48;
    public Node? Header { get; set; }
    public Node? PaneHeader { get; set; }
    public Node? PaneFooter { get; set; }
    public Node? AutoSuggestBox { get; set; }
    public Node? Content { get; set; }
    public NavigationViewItem SettingsItem => _settings;
    public NavigationViewItem? SelectedItem { get => _selected ?? MenuItems.FirstOrDefault(i => CanSelect(i) && i.SelectsOnInvoked); set { _selected = value; Invalidate(); } }
    public Action<NavigationViewItem>? SelectionChanged { get; set; }
    public Action<NavigationViewItem>? ItemInvoked { get; set; }
    public Action<bool>? IsPaneOpenChanged { get; set; }
    public Action? BackRequested { get; set; }
    private static bool CanSelect(NavigationViewItem item) => item.IsEnabled && item is not (NavigationViewItemHeader or NavigationViewItemSeparator);
    private void Open(bool value)
    {
        if (IsPaneOpen == value) return;
        _open = value;
        Invalidate();
        IsPaneOpenChanged?.Invoke(value);
    }

    public void Invoke(NavigationViewItem item)
    {
        if (!CanSelect(item)) return;
        ItemInvoked?.Invoke(item);
        if (item.MenuItems.Count != 0)
        {
            item.IsExpanded = !item.IsExpanded;
            if (item.IsExpanded && !Top) Open(true);
            Invalidate();
        }
        else if (Mode is NavigationViewPaneDisplayMode.LeftCompact or NavigationViewPaneDisplayMode.LeftMinimal) Open(false);
        if (item.SelectsOnInvoked && SelectedItem != item)
        {
            _selected = item;
            Invalidate();
            SelectionChanged?.Invoke(item);
        }
    }

    protected override void OnMount()
    {
        if (Root is not { } root) return;
        root.LayoutCompleted += Resize;
        root.LayoutCompleted += UpdatePill;
        root.RequestAfterLayout(MeasurePill);
    }

    protected override void OnUnmount()
    {
        if (Root is not { } root) return;
        root.LayoutCompleted -= Resize;
        root.LayoutCompleted -= UpdatePill;
    }
    private void Resize(UIRoot root)
    {
        if (PaneDisplayMode != NavigationViewPaneDisplayMode.Auto || _root.Current is not { } element) return;
        var width = element.BoundingRect.Width;
        if (width <= 0) return;
        var next = width >= ExpandedModeThresholdWidth ? NavigationViewPaneDisplayMode.Left :
            width >= CompactModeThresholdWidth ? NavigationViewPaneDisplayMode.LeftCompact : NavigationViewPaneDisplayMode.LeftMinimal;
        if (next == _automatic) return;
        _automatic = next;
        _open = null;
        InvalidateFromLayout();
    }

    /// <summary>
    /// <paramref name="primary"/> marks the menu that is actually shown. SplitView keeps both a pane and a
    /// compact pane, so binding the pill refs twice would leave them pointing at the hidden one.
    /// </summary>
    private Node BuildMenu(bool compact, bool primary)
    {
        var menu = new Div { Ref = primary ? _menuRef : null, Class = Top ? "fl-nav-top" : compact ? "fl-nav-side fl-rail" : "fl-nav-side", Role = Role.Navigation, AriaLabel = PaneTitle };
        var visible = new List<NavigationViewItem>();
        if (Top && IsBackButtonVisible) menu.Children.Add(Back());
        if (!Top && Mode != NavigationViewPaneDisplayMode.LeftMinimal && IsPaneToggleButtonVisible)
        {
            var toggle = NavParts.Button("切换导航", "", () => Open(!IsPaneOpen), "fl-nav-row");
            toggle.Children = [NavParts.Glyph("\uE700")];
            if (!compact) toggle.Children.Add(new Text(PaneTitle));
            toggle.Attributes["aria-expanded"] = IsPaneOpen ? "true" : "false";
            menu.Children.Add(toggle);
        }
        else if (!compact && PaneTitle.Length != 0) menu.Children.Add(new Div { Class = "fl-nav-heading", Children = [new Text(PaneTitle)] });
        if (!compact && PaneHeader != null) menu.Children.Add(PaneHeader);
        if (!compact && AutoSuggestBox != null) menu.Children.Add(AutoSuggestBox);
        void Append(IEnumerable<NavigationViewItem> items, int depth)
        {
            foreach (var item in items)
            {
                if (item is NavigationViewItemSeparator) { menu.Children.Add(new Div { Role = Role.Separator, Class = "fl-nav-rule" }); continue; }
                if (item is NavigationViewItemHeader)
                {
                    if (!compact) menu.Children.Add(new Div { Class = "fl-nav-heading", Children = [new Text(item.Content)] });
                    continue;
                }
                int index = visible.Count;
                visible.Add(item);
                bool selected = item == SelectedItem;
                var button = new Trigger
                {
                    Class = "fl-nav-row" + (selected ? " fl-active" : ""), Disabled = !item.IsEnabled,
                    AriaLabel = item.Content, Key = item, Ref = item.Trigger,
                    // Nested rows fly down into place so an expanded group reads as motion, not a jump.
                    Style = depth > 0
                        ? $"padding-left:{12 + depth * 20}px;animation-delay:{Math.Min(index * 18, 180)}ms;"
                        : $"padding-left:{12 + depth * 20}px;",
                    OnClick = _ => Invoke(item),
                    OnKeyDown = e =>
                    {
                        if (e.DefaultPrevented) return;
                        int next = NavParts.Move(e.Key, index, visible.Count, i => visible[i].IsEnabled, !Top);
                        if (next < 0) return;
                        e.PreventDefault();
                        visible[next].Trigger.Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
                    }
                };
                if (item.Icon != null) button.Children.Add(NavParts.Glyph(item.Icon));
                else if (compact) button.Children.Add(new Text(item.Content.Length == 0 ? "" : System.Globalization.StringInfo.GetNextTextElement(item.Content)));
                if (!compact)
                {
                    button.Children.Add(new AwAUI.UI.Span { Class = "fl-nav-label", Children = [new Text(item.Content)] });
                    if (item.InfoBadge != null) button.Children.Add(item.InfoBadge);
                    if (item.MenuItems.Count > 0)
                    {
                        button.Children.Add(NavParts.Glyph(item.IsExpanded ? "\uE70D" : "\uE76C"));
                        button.Attributes["aria-expanded"] = item.IsExpanded ? "true" : "false";
                    }
                }
                if (selected)
                {
                    button.Attributes["aria-current"] = "page";
                    if (Top) button.Children.Add(new AwAUI.UI.Span { Class = "fl-nav-underline" });

                }
                button.Attributes["data-fw-nav-depth"] = FormattableString.Invariant($"{depth}");
                menu.Children.Add(button);
                if (item.IsExpanded && !compact) Append(item.MenuItems, depth + 1);
            }
        }
        Append(MenuItems, 0);
        menu.Children.Add(new Div { Style = "flex:1;" });
        if (!compact && PaneFooter != null) menu.Children.Add(PaneFooter);
        Append(FooterMenuItems, 0);
        if (IsSettingsVisible) Append([_settings], 0);
        // Each layer is clipped to its own row; never paint the gap between rows.
        if (!Top && primary)
        {
            menu.Children.Add(PillLayer(outgoing: true));
            menu.Children.Add(PillLayer(outgoing: false));
        }
        return menu;
    }

    private Div PillLayer(bool outgoing)
    {
        var state = outgoing ? "fl-nav-pill-outgoing" : "fl-nav-pill-incoming";
        var clip = new Div { Key = (_pillEpoch, outgoing), Class = "fl-nav-pill-clip" };
        clip.Attributes["aria-hidden"] = "true";
        if ((outgoing ? _previousRow : _positionedRow) is not { } row)
        {
            clip.Children.Add(new Div { Class = "fl-nav-pill " + state });
            return clip;
        }
        clip.Style = FormattableString.Invariant($"top:{row.Top:0.###}px;left:{row.X:0.###}px;height:{row.Height:0.###}px;");
        string style = FormattableString.Invariant($"top:{row.Inset:0.###}px;");
        if (_previousRow is { } from && _positionedRow is { } next)
        {
            if (Math.Abs(from.X - next.X) > .5)
            {
                bool down = next.Top >= from.Top;
                var origin = down != outgoing ? "top" : "bottom";
                var phase = outgoing ? "disappear" : "appear";
                style += $"transform-origin:center {origin};--fl-nav-pill-motion:fl-nav-pill-{phase};";
            }
            else
            {
                double stretchTop = Math.Min(from.PillTop, next.PillTop);
                double scale = 1 + Math.Abs(from.PillTop - next.PillTop) / 16;
                style += FormattableString.Invariant($"--fl-nav-pill-from:{from.PillTop - row.PillTop:0.###}px;--fl-nav-pill-to:{next.PillTop - row.PillTop:0.###}px;--fl-nav-pill-stretch-top:{stretchTop - row.PillTop:0.###}px;--fl-nav-pill-stretch-scale:{scale:0.####};--fl-nav-pill-tail:{(outgoing ? 0 : 1)};--fl-nav-pill-motion:fl-nav-pill-stretch;");
            }
        }
        clip.Children.Add(new Div { Class = "fl-nav-pill " + state, Style = style });
        return clip;
    }

    private Trigger Back()
    {
        var button = NavParts.Button("返回", "\uE72B", () => BackRequested?.Invoke());
        button.Disabled = !IsBackEnabled;
        return button;
    }

    protected override Node Build()
    {
        var root = new Div { Ref = _root, Class = "fl-navigation", Style = Style };
        var body = new Div { Class = "fl-nav-body" };
        if (Header != null) body.Children.Add(Header);
        if (Content != null) body.Children.Add(Content);
        else if (SelectedItem is { } selected) body.Children.Add(NavParts.Page(selected.Page ?? new Text(selected.Content), selected, "enter"));
        if (Top) { root.Children.Add(BuildMenu(false, primary: true)); root.Children.Add(body); return root; }
        bool minimal = Mode == NavigationViewPaneDisplayMode.LeftMinimal;
        var commands = new Div { Class = "fl-nav-commands" };
        if (IsBackButtonVisible) commands.Children.Add(Back());
        if (minimal && IsPaneToggleButtonVisible) commands.Children.Add(NavParts.Button("切换导航", "\uE700", () => Open(!IsPaneOpen)));
        if (commands.Children.Count > 0) root.Children.Add(commands);
        root.Children.Add(new SplitView
        {
            IsNavigationPane = true,
            DisplayMode = minimal ? SplitViewDisplayMode.Overlay : Mode == NavigationViewPaneDisplayMode.LeftCompact ? SplitViewDisplayMode.CompactOverlay : SplitViewDisplayMode.CompactInline,
            OpenPaneLength = OpenPaneLength, CompactPaneLength = CompactPaneLength, IsPaneOpen = IsPaneOpen,
            IsPaneOpenChanged = Open, Pane = BuildMenu(false, primary: IsPaneOpen), CompactPane = minimal ? null : BuildMenu(true, primary: !IsPaneOpen), Content = body
        });
        return root;
    }
}

public sealed partial class TitleBar(string title = "") : Component
{
    public string Title { get; set; } = title;
    public string? Subtitle { get; set; }
    public Node? IconSource { get; set; }
    public Node? LeftHeader { get; set; }
    public Node? Content { get; set; }
    public Node? RightHeader { get; set; }
    public bool IsBackButtonVisible { get; set; }
    public bool IsBackButtonEnabled { get; set; } = true;
    public bool IsPaneToggleButtonVisible { get; set; }
    public Action? BackRequested { get; set; }
    public Action? PaneToggleRequested { get; set; }
    public Action<PointerEvent>? DragRequested { get; set; }
    protected override Node Build()
    {
        var row = new Div { Class = Content == null ? "fl-titlebar" : "fl-titlebar fl-expanded", Role = Role.Toolbar, AriaLabel = Title,
            OnPointerDown = e => { if (e.Button == PointerButtons.Left && e.Target == e.CurrentTarget) DragRequested?.Invoke(e); } };
        if (IsBackButtonVisible)
        {
            var back = NavParts.Button("返回", "\uE72B", () => BackRequested?.Invoke());
            back.Disabled = !IsBackButtonEnabled;
            row.Children.Add(back);
        }
        if (IsPaneToggleButtonVisible) row.Children.Add(NavParts.Button("切换侧栏", "\uE700", () => PaneToggleRequested?.Invoke()));
        if (IconSource != null) row.Children.Add(IconSource);
        row.Children.Add(new Text(Title));
        if (Subtitle != null) row.Children.Add(new AwAUI.UI.Span { Class = "fl-nav-muted", Children = [new Text(Subtitle)] });
        if (LeftHeader != null) row.Children.Add(LeftHeader);
        row.Children.Add(new Div { Style = "flex:1;display:flex;justify-content:center;min-width:0;", Children = Content == null ? [] : [Content] });
        if (RightHeader != null) row.Children.Add(RightHeader);
        return row;
    }
}
