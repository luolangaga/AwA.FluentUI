using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using Native = AwAUI.Controls;

namespace AwA.FluentUI;

public enum CommandBarLabelPosition { Default, Bottom, Right, Collapsed }
public enum AppBarClosedDisplayMode { Compact, Minimal, Hidden }
public enum CommandBarOverflowButtonVisibility { Auto, Visible, Collapsed }

public partial class AppBarButton(string label = "", string? icon = null, Action? click = null) : Component
{
    public string Label { get; set; } = label;
    public string? Icon { get; set; } = icon;
    public Node? Content { get; set; }
    public Action? Click { get; set; } = click;
    public ICommand? Command { get; set; }
    public object? CommandParameter { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool? IsCompact { get; set; }
    public int DynamicOverflowOrder { get; set; }
    public string? KeyboardAcceleratorTextOverride { get; set; }
    public CommandBarLabelPosition LabelPosition { get; set; }
    internal Ref<Element> Trigger { get; } = new();
    internal bool CanInvoke => IsEnabled && this is not AppBarSeparator && (Command?.CanExecute(CommandParameter) ?? true);

    public void Invoke()
    {
        if (!CanInvoke) return;
        Activate();
        Command?.Execute(CommandParameter);
    }
    private void Activate()
    {
        if (this is AppBarToggleButton toggle) toggle.Toggle();
        Click?.Invoke();
    }
    protected override Node Build() => Render(CommandBarLabelPosition.Bottom, false, false, true, () => Invalidate());

    internal Node Render(CommandBarLabelPosition position, bool compact, bool overflow, bool enabled, Action invoked)
    {
        if (this is AppBarSeparator) return new Div { Key = this, Role = Role.Separator, Class = overflow ? "fl-menu-rule" : "fl-command-rule" };
        if (LabelPosition != CommandBarLabelPosition.Default) position = LabelPosition;
        var toggle = this as AppBarToggleButton;
        bool right = overflow || position == CommandBarLabelPosition.Right;
        bool showLabel = right || (Icon == null && Content == null) || (position != CommandBarLabelPosition.Collapsed && !(IsCompact ?? compact));
        var button = new Native.Button
        {
            Key = this, Ref = Trigger, AriaLabel = Label, IsEnabled = enabled && IsEnabled,
            Command = Command, CommandParameter = CommandParameter,
            Class = "fl-command" + (right ? " fl-inline" : showLabel ? " fl-caption" : " fl-compact") +
                    (overflow ? " fl-secondary" : "") + (toggle?.IsChecked == true ? " fl-checked" : ""),
            OnClick = e => { if (!e.DefaultPrevented && CanInvoke) { Activate(); invoked(); } },
            Children = []
        };
        if (toggle != null)
        {
            button.Attributes = new AttributeDictionary { ["aria-pressed"] = toggle.IsChecked ? "true" : "false" };
            if (overflow) button.Children.Add(NavParts.Glyph(toggle.IsChecked ? "\uE73E" : ""));
        }
        if (Content != null) button.Children.Add(Content);
        else if (Icon != null) button.Children.Add(NavParts.Glyph(Icon));
        if (showLabel && Label.Length != 0) button.Children.Add(new AwAUI.UI.Span { Class = "fl-command-text", Children = [new Text(Label)] });
        if (overflow && KeyboardAcceleratorTextOverride is { } gesture)
            button.Children.Add(new AwAUI.UI.Span { Class = "fl-menu-gesture", Children = [new Text(gesture)] });
        return button;
    }
}

public sealed partial class AppBarSeparator : AppBarButton;

public sealed partial class AppBarToggleButton(string label = "", string? icon = null, Action<bool>? changed = null) : AppBarButton(label, icon)
{
    private bool _checked;
    public bool IsChecked { get => _checked; set { if (_checked != value) { _checked = value; Invalidate(); } } }
    public Action<bool>? IsCheckedChanged { get; set; } = changed;
    internal void Toggle()
    {
        _checked = !_checked;
        Invalidate();
        IsCheckedChanged?.Invoke(_checked);
    }
}

public partial class CommandBar(params AppBarButton[] primary) : Component
{
    private bool _open;
    private readonly Ref<Element> _bar = new(), _more = new(), _content = new();
    private readonly Dictionary<AppBarButton, float> _widths = new();
    private HashSet<AppBarButton> _overflow = [];
    public IReadOnlyList<AppBarButton> PrimaryCommands { get; set; } = primary;
    public IReadOnlyList<AppBarButton> SecondaryCommands { get; set; } = [];
    public Node? Content { get; set; }
    public bool IsOpen { get => _open; set { if (_open != value) { _open = value; Invalidate(); } } }
    public bool IsEnabled { get; set; } = true;
    public bool IsSticky { get; set; }
    public bool IsDynamicOverflowEnabled { get; set; } = true;
    public CommandBarLabelPosition DefaultLabelPosition { get; set; } = CommandBarLabelPosition.Bottom;
    public AppBarClosedDisplayMode ClosedDisplayMode { get; set; }
    public CommandBarOverflowButtonVisibility OverflowButtonVisibility { get; set; }
    public Action<bool>? IsOpenChanged { get; set; }
    public Action? Opened { get; set; }
    public Action? Closed { get; set; }
    public string Style { get; set; } = "";
    protected virtual bool IsFlyout => false;
    protected virtual bool Expanded => IsOpen;
    public void Show() => SetOpen(true);
    public void Hide() => SetOpen(false);
    protected void SetOpen(bool value)
    {
        if (value == _open || (value && !IsEnabled)) return;
        _open = value;
        Invalidate();
        IsOpenChanged?.Invoke(value);
        (value ? Opened : Closed)?.Invoke();
    }

    protected override void OnMount() { if (Root != null) Root.LayoutCompleted += Measure; }
    protected override void OnUnmount() { if (Root != null) Root.LayoutCompleted -= Measure; }
    private void Measure(UIRoot root)
    {
        if (_bar.Current is not { } bar || bar.BoundingRect.Width <= 0) return;
        var next = new HashSet<AppBarButton>();
        if (IsDynamicOverflowEnabled && OverflowButtonVisibility != CommandBarOverflowButtonVisibility.Collapsed)
        {
            float space = bar.BoundingRect.Width - (IsFlyout ? 0 : 8) - (_content.Current?.BoundingRect.Width ?? 0);
            foreach (var item in PrimaryCommands)
            {
                // Overflow entries share the same command object but are wider than the icon on the strip.
                if (!_overflow.Contains(item) && item.Trigger.Current?.BoundingRect.Width is > 0 and var width)
                    _widths[item] = width;
                space -= _widths.GetValueOrDefault(item, item is AppBarSeparator ? 12 : 48);
            }
            if (SecondaryCommands.Count > 0 || OverflowButtonVisibility == CommandBarOverflowButtonVisibility.Visible || space < 0) space -= 40;
            if (space < 0)
            {
                // WinUI moves positive order groups together, then unranked commands from right to left.
                foreach (var candidate in PrimaryCommands.Reverse().OrderBy(c => c.DynamicOverflowOrder > 0 ? c.DynamicOverflowOrder : int.MaxValue))
                {
                    if (next.Contains(candidate)) continue;
                    foreach (var item in PrimaryCommands)
                        if (item == candidate || (candidate.DynamicOverflowOrder > 0 && item.DynamicOverflowOrder == candidate.DynamicOverflowOrder))
                        {
                            next.Add(item);
                            space += _widths.GetValueOrDefault(item, item is AppBarSeparator ? 12 : 48);
                        }
                    if (space >= 0) break;
                }
            }
        }
        if (next.SetEquals(_overflow)) return;
        _overflow = next;
        InvalidateFromLayout();
    }

    protected virtual void More() => SetOpen(!IsOpen);
    private void Invoked()
    {
        if (!IsSticky) Hide();
        Invalidate();
    }
    private static void Navigate(KeyEvent e, IReadOnlyList<AppBarButton> commands, bool vertical, Ref<Element>? more = null)
    {
        if (e.DefaultPrevented) return;
        var choices = commands.Where(c => c.CanInvoke).Select(c => c.Trigger.Current).ToList();
        if (more != null) choices.Add(more.Current);
        int current = choices.FindIndex(c => c != null && c == e.Target);
        int next = NavParts.Move(e.Key, current, choices.Count, i => choices[i] != null, vertical);
        if (next < 0) return;
        e.PreventDefault();
        choices[next]?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
    }
    private static List<AppBarButton> TrimRules(IEnumerable<AppBarButton> commands)
    {
        var result = new List<AppBarButton>();
        foreach (var item in commands)
            if (item is not AppBarSeparator || result.Count > 0 && result[^1] is not AppBarSeparator) result.Add(item);
        if (result.Count > 0 && result[^1] is AppBarSeparator) result.RemoveAt(result.Count - 1);
        return result;
    }
    protected Node BuildBar()
    {
        var primary = TrimRules(PrimaryCommands.Where(c => !_overflow.Contains(c)));
        var extra = TrimRules(PrimaryCommands.Where(_overflow.Contains).Concat(SecondaryCommands));
        bool more = OverflowButtonVisibility == CommandBarOverflowButtonVisibility.Visible ||
            (OverflowButtonVisibility == CommandBarOverflowButtonVisibility.Auto && (extra.Count > 0 || !IsFlyout && DefaultLabelPosition == CommandBarLabelPosition.Bottom));
        var bar = new Div
        {
            Ref = _bar, Role = Role.Toolbar, AriaLabel = "命令栏", Class = "fl-commandbar", Style = Style,
            OnKeyDown = e => { if (e.Key == "Escape" && IsOpen) Hide(); else Navigate(e, primary, false, more ? _more : null); }
        };
        if (!IsFlyout && !IsOpen && ClosedDisplayMode == AppBarClosedDisplayMode.Hidden) return new Fragment();
        if (Content != null) bar.Children.Add(new Div { Ref = _content, Class = "fl-command-content", Children = [Content] });
        if (!IsFlyout) bar.Children.Add(new Div { Style = "flex:1;" });
        if (IsFlyout || IsOpen || ClosedDisplayMode != AppBarClosedDisplayMode.Minimal)
            foreach (var item in primary) bar.Children.Add(item.Render(DefaultLabelPosition, IsFlyout || !Expanded, false, IsEnabled, Invoked));
        if (more)
        {
            var button = NavParts.Button("更多命令", "\uE712", More, "fl-nav-icon fl-command-more");
            button.Ref = _more;
            button.Disabled = !IsEnabled;
            button.Attributes["aria-expanded"] = Expanded ? "true" : "false";
            button.OnKeyDown = e => { if (e.Key == "ArrowDown" && !Expanded) { e.PreventDefault(); More(); } };
            bar.Children.Add(button);
        }
        if (extra.Count == 0 || !more) return bar;
        var panel = new Div { Class = "fl-commands-panel", Role = Role.Toolbar, AriaLabel = "更多命令", OnKeyDown = e => Navigate(e, extra, true) };
        foreach (var item in extra) panel.Children.Add(item.Render(DefaultLabelPosition, false, true, IsEnabled, Invoked));
        if (IsFlyout) return new Div { Class = "fl-command-stack", Children = Expanded ? [bar, panel] : [bar] };
        bar.Children.Add(new Native.Popup
        {
            Anchor = _more, Align = PopperAlign.End, Side = Side.Bottom, IsOpen = IsOpen, Class = "fl-commands-popup",
            IsOpenChanged = SetOpen, DismissOnPointerDownOutside = !IsSticky, DismissOnFocusOutside = !IsSticky,
            Children = [panel], AriaLabel = "更多命令"
        });
        return bar;
    }
    protected override Node Build() => BuildBar();
}

public sealed partial class CommandBarFlyout(string trigger = "命令", params AppBarButton[] primary) : CommandBar(primary)
{
    private readonly Ref<Element> _local = new();
    private Ref<Element>? _target;
    private bool _expanded;
    public object Trigger { get; set; } = trigger;
    public Ref<Element>? Target { get; set; }
    public Placement Placement { get; set; } = Placement.Top;
    public bool AlwaysExpanded { get; set; }
    public bool AreOpenCloseAnimationsEnabled { get; set; } = true;
    protected override bool IsFlyout => true;
    protected override bool Expanded => AlwaysExpanded || _expanded || PrimaryCommands.Count == 0;
    protected override void More() { if (!AlwaysExpanded) { _expanded = !_expanded; Invalidate(); } }
    public void ShowAt(Ref<Element> target) { _target = target; Show(); Invalidate(); }
    protected override Node Build()
    {
        if (!IsOpen) _expanded = false;
        var popup = new Native.Popup
        {
            Anchor = _target ?? Target ?? _local, IsOpen = IsOpen, IsOpenChanged = SetOpen, AriaLabel = "命令",
            Class = AreOpenCloseAnimationsEnabled ? "fl-commands-popup" : "fl-commands-popup fl-no-motion",
            Side = Placement.Side, Align = Placement.Align, SideOffset = 6,
            DismissOnPointerDownOutside = !IsSticky, DismissOnFocusOutside = !IsSticky, Children = [BuildBar()]
        };
        if (Target != null) return popup;
        var anchor = new Native.Button
        {
            Ref = _local, Children = [Trigger as Node ?? new Text(Trigger.ToString() ?? "")], IsEnabled = IsEnabled, Class = "fl-menu-button",
            Attributes = new AttributeDictionary { ["aria-haspopup"] = "dialog", ["aria-expanded"] = IsOpen ? "true" : "false" },
            OnClick = _ => { _target = null; SetOpen(!IsOpen); }
        };
        return new Fragment { Children = [anchor, popup] };
    }
}
