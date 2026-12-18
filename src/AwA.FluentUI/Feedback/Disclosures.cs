using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using Native = AwAUI.Controls;
using UIButton = AwAUI.UI.Button;

namespace AwA.FluentUI;

public enum ExpandDirection { Down, Up }
public enum SettingsCardContentAlignment { Right, Left, Vertical }

public partial class ExpanderBase : Native.ContentControl
{
    readonly ControllableState<bool> _expanded = new();
    readonly Ref<Element> _header = new();
    readonly Ref<Element> _body = new();
    readonly string _bodyId = "af-expand-" + Guid.NewGuid().ToString("N");
    bool _wasExpanded;
    public object? Header { get; set; }
    public Func<object, Node>? HeaderTemplate { get; set; }
    public string? Description { get; set; }
    public object? HeaderIcon { get; set; }
    public Node? HeaderControls { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool? IsExpanded { get; set; }
    public bool DefaultIsExpanded { get; set; }
    public Action<bool>? IsExpandedChanged { get; set; }
    public Action? Expanding { get; set; }
    public Action? Collapsed { get; set; }
    public ExpandDirection ExpandDirection { get; set; }
    public int Padding { get; set; } = 16;

    public void Expand() => _expanded.Set(true);
    public void Collapse() => _expanded.Set(false);
    public void Toggle() { if (IsEnabled) _expanded.Update(value => !value); }

    protected override Node BuildTemplate()
    {
        bool expanded = _expanded.Sync(IsExpanded, DefaultIsExpanded, IsExpandedChanged);
        bool up = ExpandDirection == ExpandDirection.Up;
        // Detect focus before reconciliation can detach the body in reduced motion.
        var focusBeforeClose = !expanded && _wasExpanded ? Root?.FocusManager.FocusedElement : null;
        bool restoreHeaderFocus = focusBeforeClose is not null && _body.Current?.IsInclusiveAncestorOf(focusBeforeClose) == true;
        UseEffect(() =>
        {
            if (_wasExpanded != expanded)
            {
                _wasExpanded = expanded;
                if (expanded) Expanding?.Invoke();
                else
                {
                    var currentFocus = Root?.FocusManager.FocusedElement;
                    if (restoreHeaderFocus && (currentFocus is null || currentFocus == focusBeforeClose))
                        _header.Current?.Focus();
                    Collapsed?.Invoke();
                }
            }
            return null;
        }, expanded);
        var host = Root?.Host;
        bool reduce = host?.Window.GetFeature<AwAUI.Platform.IReducedMotionPreference>()?.PrefersReducedMotion == true
            || host?.Pipeline.StyleEngine.Environment.Media.PrefersReducedMotion == true;
        var root = Apply(new Div(), (up ? "af-expander af-expand-up" : "af-expander") + (reduce ? " af-no-motion" : ""));
        root.Attributes["data-expanded"] = expanded ? "true" : "false";
        root.Attributes["data-disabled"] = IsEnabled ? null : "true";
        var header = new Div { Class = "af-expand-header" };
        var title = Header is { } value && HeaderTemplate is not null ? HeaderTemplate(value) : Header;
        var toggle = new UIButton
        {
            Ref = _header, Class = "af-expand-toggle", Disabled = !IsEnabled,
            AriaLabel = AriaLabel ?? Header as string ?? "展开详细信息",
            OnClick = _ => Toggle(),
        };
        toggle.Attributes["aria-expanded"] = expanded ? "true" : "false";
        toggle.Attributes["aria-controls"] = _bodyId;

        // A single full-width button owns the header and the chevron. The
        // controls supplied by the caller are still independent siblings.
        var presentation = new Div
        {
            Class = "af-expand-layout",
            Children = [FeedbackParts.Header(HeaderIcon, title, Description)]
        };
        if (HeaderControls is not null)
            presentation.Children.Add(new Div { Class = "af-expand-tools", Children = [HeaderControls] });
        var chevron = new Div
        {
            Class = "af-expand-arrow",
            Children = [new Div { Class = expanded != up ? "af-chevron af-chevron-up" : "af-chevron" }]
        };
        chevron.Attributes["aria-hidden"] = "true";
        presentation.Children.Add(chevron);
        header.Children = [toggle, presentation];

        var body = new Div
        {
            Ref = _body, Id = _bodyId, Class = "af-expand-body",
            Style = $"padding:{Math.Max(Padding, 0)}px;", Children = BuildContent()
        };
        body.Attributes["aria-hidden"] = expanded ? null : "true";
        body.Attributes["data-state"] = expanded ? "open" : "closed";
        var clip = new Div { Class = "af-expand-clip" };
        if (reduce)
        {
            if (expanded) clip.Children.Add(body);
        }
        else clip.Children.Add(new PresenceGate { Present = expanded, Children = [body] });
        root.Children = up ? [clip, header] : [header, clip];
        return root;
    }
}

public sealed partial class Expander : ExpanderBase
{
    public Expander() { }
    public Expander(string header, object content) => (Header, Content) = (header, content);
}

public sealed partial class SettingsCard : Native.ContentControl
{
    public object? Header { get; set; }
    public object? HeaderIcon { get; set; }
    public string? Description { get; set; }
    public bool IsClickEnabled { get; set; }
    public bool IsEnabled { get; set; } = true;
    public object? ActionIcon { get; set; }
    public string? ActionIconToolTip { get; set; }
    public bool IsActionIconVisible { get; set; } = true;
    public SettingsCardContentAlignment ContentAlignment { get; set; }
    public Action<PointerEvent>? Click { get; set; }

    protected override Node BuildTemplate()
    {
        var card = Apply(new Div(), "af-settings af-settings-" + ContentAlignment.ToString().ToLowerInvariant());
        if (IsClickEnabled)
        {
            // The action is a sibling so nested switches and text inputs keep their own keyboard handling.
            card.Children.Add(new UIButton
            {
                Class = "af-settings-hit", AriaLabel = AriaLabel ?? Header as string ?? "打开设置",
                Disabled = !IsEnabled, OnClick = Click
            });
        }
        card.Children.Add(FeedbackParts.Header(HeaderIcon, Header, Description));
        var content = BuildContent();
        if (content.Count > 0) card.Children.Add(new Div { Class = "af-settings-content", Children = content });
        if (IsClickEnabled && IsActionIconVisible)
        {
            var action = new Div { Class = "af-settings-action", Children = [FeedbackParts.Present(ActionIcon ?? "›")] };
            if (string.IsNullOrEmpty(ActionIconToolTip)) card.Children.Add(action);
            else card.Children.Add(new Native.ToolTip { Content = ActionIconToolTip, Children = [action] });
        }
        return card;
    }
}
