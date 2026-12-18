using System;
using System.ComponentModel;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using Native = AwAUI.Controls;
using Label = AwAUI.UI.Text;

namespace AwA.FluentUI;

internal static class FeedbackParts
{
    public static Node Present(object value) => value is Node node ? node : new Label(value.ToString());

    public static Native.Button Close(Action click, string label) => new()
    {
        Class = "af-close", AriaLabel = label, Children = ["×"], OnClick = _ => click()
    };

    public static Node Header(object? icon, object? header, string? description)
    {
        var row = new Div { Class = "af-heading" };
        if (icon is not null) row.Children.Add(new Div { Class = "af-heading-icon", Children = [Present(icon)] });
        var text = new Div { Class = "af-heading-text" };
        if (header is not null) text.Children.Add(Present(header));
        if (!string.IsNullOrEmpty(description)) text.Children.Add(new Div { Class = "af-description", Children = [description] });
        row.Children.Add(text);
        return row;
    }
}

public enum InfoBarSeverity { Informational, Success, Warning, Error }
public enum InfoBarCloseReason { Programmatic, CloseButton }

public sealed class InfoBarClosingEventArgs(InfoBarCloseReason reason) : CancelEventArgs
{
    public InfoBarCloseReason Reason { get; } = reason;
}

public sealed partial class InfoBadge : Native.Control
{
    public InfoBadge() { }
    public InfoBadge(int value) => Value = value;
    public int Value { get; set; } = -1;
    public object? IconSource { get; set; }
    public string? Foreground { get; set; }
    public string? Background { get; set; }
    public int CornerRadius { get; set; } = 8;

    protected override Node Build()
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(Value, -1);
        bool dot = Value < 0 && IconSource is null;
        bool fontIcon = Value < 0 && IconSource is string { Length: 1 } glyph && glyph[0] is >= '\uE000' and <= '\uF8FF';
        var badge = Apply(new Div { Role = Role.Status }, dot ? "af-badge af-badge-dot" :
            fontIcon ? "af-badge af-badge-font-icon" : "af-badge");
        badge.Style = $"color:{Foreground ?? "var(--aw-accent-foreground, #fff)"};background-color:{Background ?? "var(--aw-accent, #0067c0)"};border-radius:{CornerRadius}px;{badge.Style.Text}";
        badge.AriaLabel = AriaLabel ?? (Value >= 0 ? Value.ToString() : "新通知");
        if (!dot) badge.Children.Add(FeedbackParts.Present(Value >= 0 ? Value : IconSource!));
        return badge;
    }
}

/// <summary>Wraps the title, message and optional action as the available width changes.</summary>
public sealed partial class InfoBarPanel : Native.ContentControl
{
    readonly Ref<Element> _panel = new();
    public double? VerticalOrientationPadding { get; set; }
    public bool Vertical { get; set; }
    public string? Title { get; set; }
    public string? Message { get; set; }
    public Node? ActionButton { get; set; }

    protected override Node BuildTemplate()
    {
        var panel = Apply(new Div(), Vertical ? "af-info-panel af-vertical" : "af-info-panel");
        panel.Ref = _panel;
        if (VerticalOrientationPadding is >= 0 and var padding && double.IsFinite(padding))
            panel.Style = FormattableString.Invariant($"--af-info-vertical-top:{padding}px;--af-info-vertical-bottom:{padding}px;{panel.Style.Text}");
        if (!string.IsNullOrEmpty(Title)) panel.Children.Add(new Label(Title) { Class = "af-info-title", Role = Role.Text });
        if (!string.IsNullOrEmpty(Message)) panel.Children.Add(new Label(Message) { Class = "af-info-message", Role = Role.Text });
        panel.Children.AddRange(BuildContent());
        if (ActionButton is not null) panel.Children.Add(new Div { Class = "af-info-action", Children = [ActionButton] });

        UseEffect(() =>
        {
            if (Root is not { } root) return null;
            void Update(UIRoot _)
            {
                if (_panel.Current is not { IsRendered: true } target) return;
                var width = target.GetBoundingClientRect().Width;
                if (width <= 0) return;
                var nonempty = 0;
                var requiredWidth = 0f;
                var stacked = Vertical;
                // Each child has its own max-content measurement bounded by the full
                // panel width, independent of the previous orientation. Do not let
                // flex wrap move just one child and strand an action on another row.
                foreach (var child in target.Children)
                {
                    if (!child.IsRendered) continue;
                    var bounds = child.GetBoundingClientRect();
                    if (bounds.Width <= 0 || bounds.Height <= 0) continue;
                    bool action = child.ClassName.Split(' ').Contains("af-info-action");
                    requiredWidth += bounds.Width + (nonempty++ == 0 ? 0 : action ? 16f : 14f);
                    stacked |= bounds.Height + (action ? 8 : 14) > 48;
                }
                stacked |= nonempty == 1 || requiredWidth > width + .25f;
                var next = stacked ? "vertical" : "horizontal";
                if (target.GetAttributeOverride("data-af-info-flow") != next)
                    target.SetAttributeOverride("data-af-info-flow", next);
            }
            root.LayoutCompleted += Update;
            return () => root.LayoutCompleted -= Update;
        }, Vertical);
        return panel;
    }
}

public sealed partial class InfoBar : Native.ContentControl
{
    private readonly ControllableState<bool> _open = new();
    private bool _wasOpen;
    private InfoBarCloseReason _reason;
    public InfoBar() { }
    public InfoBar(string title, string message = "") => (Title, Message) = (title, message);
    public string? Title { get; set; }
    public string? Message { get; set; }
    public InfoBarSeverity Severity { get; set; }
    public object? IconSource { get; set; }
    public bool IsIconVisible { get; set; } = true;
    public Node? ActionButton { get; set; }
    public bool? IsOpen { get; set; }
    public bool DefaultIsOpen { get; set; } = true;
    public bool IsClosable { get; set; } = true;
    public string CloseButtonLabel { get; set; } = "关闭";
    public Action<bool>? IsOpenChanged { get; set; }
    public Action? CloseButtonClick { get; set; }
    public Action<InfoBarClosingEventArgs>? Closing { get; set; }
    public Action<InfoBarCloseReason>? Closed { get; set; }

    public void Open() => _open.Set(true);
    public void Close() => RequestClose(InfoBarCloseReason.Programmatic);

    private void RequestClose(InfoBarCloseReason reason)
    {
        if (!_open.Value) return;
        if (reason == InfoBarCloseReason.CloseButton) CloseButtonClick?.Invoke();
        var args = new InfoBarClosingEventArgs(reason);
        Closing?.Invoke(args);
        if (args.Cancel) return;
        _reason = reason;
        _open.Set(false);
    }

    protected override Node BuildTemplate()
    {
        bool open = _open.Sync(IsOpen, DefaultIsOpen, IsOpenChanged);
        UseEffect(() =>
        {
            if (_wasOpen && !open) Closed?.Invoke(_reason);
            _reason = InfoBarCloseReason.Programmatic;
            _wasOpen = open;
            return null;
        }, open);
        if (!open) return new Fragment();
        bool error = Severity == InfoBarSeverity.Error;
        var bar = Apply(new Div { Role = error ? Role.Alert : Role.Status }, "af-info af-info-" + Severity.ToString().ToLowerInvariant());
        bar.Attributes["aria-live"] = error ? "assertive" : "polite";
        bar.Attributes["aria-atomic"] = "true";
        if (IsIconVisible)
        {
            var icon = new Div { Class = IconSource is null ? "af-info-glyph" : "af-info-icon" };
            icon.Attributes["aria-hidden"] = "true";
            if (IconSource is { } custom) icon.Children.Add(FeedbackParts.Present(custom));
            else
            {
                icon.Children.Add(new Label("") { Class = "af-info-symbol-back" });
                icon.Children.Add(new Label(Severity switch
                {
                    InfoBarSeverity.Error => "",
                    InfoBarSeverity.Success => "",
                    InfoBarSeverity.Warning => "",
                    _ => "",
                }) { Class = "af-info-symbol-front" });
            }
            bar.Children.Add(icon);
        }
        var details = new Div { Class = "af-info-details", Children = [new InfoBarPanel { Title = Title, Message = Message, ActionButton = ActionButton }] };
        var body = BuildContent();
        if (body.Count > 0) details.Children.Add(new Div { Class = "af-info-extra", Children = body });
        bar.Children.Add(details);
        if (IsClosable)
        {
            bar.Children.Add(new Native.Button
            {
                Class = "af-close af-info-close",
                AriaLabel = CloseButtonLabel,
                Children = [new Label("") { Class = "af-info-close-symbol" }],
                OnClick = _ => RequestClose(InfoBarCloseReason.CloseButton),
            });
        }
        return bar;
    }
}

public sealed partial class FocusVisual : Native.Control
{
    public int Margin { get; set; } = -3;
    public int CornerRadius { get; set; } = 4;
    public int TargetBorderThickness { get; set; } = 1;
    public int PrimaryThickness { get; set; } = 2;
    public int SecondaryThickness { get; set; } = 1;
    public bool AlwaysVisible { get; set; }

    protected override Node Build()
    {
        var outer = Apply(new Div(), AlwaysVisible ? "af-focus af-focus-on" : "af-focus");
        outer.Attributes["aria-hidden"] = "true";
        outer.Style = $"inset:{Margin - TargetBorderThickness}px;border-width:{PrimaryThickness}px;border-radius:{Math.Max(0, CornerRadius - Margin)}px;{outer.Style.Text}";
        outer.Children.Add(new Div
        {
            Class = "af-focus-inner", Style = $"inset:{-Margin - PrimaryThickness}px;border-width:{SecondaryThickness}px;border-radius:{CornerRadius}px;"
        });
        return outer;
    }
}
