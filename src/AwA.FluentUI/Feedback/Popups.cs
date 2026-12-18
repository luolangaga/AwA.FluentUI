using System;
using System.ComponentModel;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using Native = AwAUI.Controls;
using AnchorPlacement = AwAUI.Controls.Primitives.Placement;

namespace AwA.FluentUI;

/// <summary>Anchored overlay with an optional local trigger, outside dismissal and collision handling.</summary>
public partial class Popup : Native.ContentControl
{
    readonly ControllableState<bool> _open = new();
    readonly Ref<Element> _local = new();
    readonly string _panelId = "af-popup-" + Guid.NewGuid().ToString("N");
    Ref<Element>? _overrideTarget;
    bool _wasOpen;
    public object? Trigger { get; set; }
    public Ref<Element>? Target { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool? IsOpen { get; set; }
    public bool DefaultIsOpen { get; set; }
    public Action<bool>? IsOpenChanged { get; set; }
    public bool IsLightDismissEnabled { get; set; }
    public bool ShouldConstrainToRootBounds { get; set; } = true;
    bool? _allowFocusOnInteraction;
    public bool AllowFocusOnInteraction
    {
        get => _allowFocusOnInteraction ?? DefaultAllowFocusOnInteraction;
        set => _allowFocusOnInteraction = value;
    }
    protected virtual bool DefaultAllowFocusOnInteraction => true;
    public bool DismissOnEscape { get; set; } = true;
    public bool AreOpenCloseAnimationsEnabled { get; set; } = true;
    public AnchorPlacement Placement { get; set; } = AnchorPlacement.Bottom;
    public float SideOffset { get; set; } = 6;
    public float HorizontalOffset { get; set; }
    public float VerticalOffset { get; set; }
    public Action? Opening { get; set; }
    public Action? Opened { get; set; }
    public Action<CancelEventArgs>? Closing { get; set; }
    public Action? Closed { get; set; }

    public void ShowAt(Ref<Element> target)
    {
        _overrideTarget = target;
        if (_open.Value) Invalidate();
        else Show();
    }

    public void Show()
    {
        if (!IsEnabled || _open.Value) return;
        Opening?.Invoke();
        _open.Set(true);
    }

    public void Hide()
    {
        if (!_open.Value) return;
        var args = new CancelEventArgs();
        Closing?.Invoke(args);
        if (!args.Cancel) _open.Set(false);
    }

    protected virtual string SurfaceClass => "af-popup";
    protected virtual string AnchorClass => "";
    protected virtual float PresenterCollisionPadding => 8;
    protected virtual NodeList BuildSurface() => BuildContent();

    protected override Node BuildTemplate()
    {
        bool open = _open.Sync(IsOpen, DefaultIsOpen, IsOpenChanged);
        UseEffect(() =>
        {
            if (_wasOpen != open)
            {
                _wasOpen = open;
                if (open) Opened?.Invoke();
                else { _overrideTarget = null; Closed?.Invoke(); }
            }
            return null;
        }, open);
        bool vertical = Placement.Side is Side.Top or Side.Bottom;
        float sign = Placement.Side is Side.Top or Side.Left ? -1 : 1;
        var panel = new Native.Popup
        {
            Id = Id ?? _panelId, Ref = Ref, Anchor = _overrideTarget ?? Target ?? _local,
            Class = $"{SurfaceClass} {Class.Text} {(AreOpenCloseAnimationsEnabled ? "" : "af-no-motion")}",
            Style = Style, Attributes = Attributes, AriaLabel = AriaLabel ?? Trigger as string ?? "弹出内容",
            Side = Placement.Side, Align = Placement.Align, AvoidCollisions = ShouldConstrainToRootBounds,
            CollisionPadding = PresenterCollisionPadding,
            SideOffset = SideOffset + sign * (vertical ? VerticalOffset : HorizontalOffset),
            AlignOffset = vertical ? HorizontalOffset : VerticalOffset,
            IsOpen = open, AutoFocus = AllowFocusOnInteraction, DismissOnEscape = DismissOnEscape,
            DismissOnPointerDownOutside = IsLightDismissEnabled, IsOpenChanged = _ => Hide(), Children = BuildSurface()
        };
        if (Trigger is null && (Target is not null || _overrideTarget is not null)) return panel;
        Node anchor = Trigger is { } trigger ? new Native.Button
        {
            Ref = _local, Class = AnchorClass, IsEnabled = IsEnabled, AriaLabel = trigger as string ?? AriaLabel,
            Attributes = new AttributeDictionary
            {
                ["aria-haspopup"] = "dialog", ["aria-expanded"] = open ? "true" : "false", ["aria-controls"] = Id ?? _panelId
            },
            Children = [FeedbackParts.Present(trigger)], OnClick = _ => { if (open) Hide(); else Show(); }
        } : new Div { Ref = _local, Style = "width:1px;height:1px;" };
        return new Fragment { Children = [anchor, panel] };
    }
}

public sealed partial class Flyout : Popup
{
    public Flyout()
    {
        Placement = AnchorPlacement.Top;
        SideOffset = 4;
        IsLightDismissEnabled = true;
    }
    public Flyout(string trigger, object content) : this() => (Trigger, Content) = (trigger, content);
    public bool ShowCloseButton { get; set; }
    public string CloseButtonText { get; set; } = "关闭";
    protected override string SurfaceClass => "af-flyout";
    protected override string AnchorClass => "fw-input-button af-flyout-trigger";
    protected override float PresenterCollisionPadding => 2;
    protected override NodeList BuildSurface()
    {
        var list = new NodeList(BuildContent());
        if (ShowCloseButton) list.Add(new Native.Button { AriaLabel = CloseButtonText, Children = [CloseButtonText], OnClick = _ => Hide() });
        return list;
    }
}

public enum TeachingTipHeroContentPlacement { Auto, Top, Bottom }

public sealed partial class TeachingTip : Popup
{
    public TeachingTip() { Placement = AnchorPlacement.Top; SideOffset = 14; }
    public string? Title { get; set; }
    public string? Subtitle { get; set; }
    public object? IconSource { get; set; }
    public object? HeroContent { get; set; }
    public TeachingTipHeroContentPlacement HeroContentPlacement { get; set; }
    public object? ActionButtonContent { get; set; }
    public object? CloseButtonContent { get; set; }
    public bool IsTailVisible { get; set; } = true;
    public Action? ActionButtonClick { get; set; }
    public Action? CloseButtonClick { get; set; }
    protected override string SurfaceClass => IsLightDismissEnabled ? "af-teaching" : "af-teaching af-teaching-persistent";
    protected override bool DefaultAllowFocusOnInteraction => IsLightDismissEnabled;

    protected override NodeList BuildSurface()
    {
        var list = new NodeList();
        if (IsTailVisible) list.Add(new Div
        {
            Class = "af-teaching-tail",
            Attributes = { ["aria-hidden"] = "true" },
            Children = [new Div { Class = "af-teaching-tail-fill" }]
        });
        var body = new Div { Class = "af-teaching-body" };
        bool bottom = HeroContentPlacement == TeachingTipHeroContentPlacement.Bottom ||
            (HeroContentPlacement == TeachingTipHeroContentPlacement.Auto && Placement.Side == Side.Bottom);
        var hero = HeroContent is null ? null : new Div { Class = "af-teaching-hero", Children = [FeedbackParts.Present(HeroContent)] };
        if (!bottom && hero is not null) list.Add(hero);
        var head = new Div { Class = "af-teaching-head" };
        if (IconSource is { } icon) head.Children.Add(new Div { Class = "af-teaching-icon", Children = [FeedbackParts.Present(icon)] });
        var titles = new Div { Class = "af-teaching-titles" };
        if (!string.IsNullOrEmpty(Title)) titles.Children.Add(new Div { Class = "af-teaching-title", Children = [Title] });
        if (!string.IsNullOrEmpty(Subtitle)) titles.Children.Add(new Div { Class = "af-teaching-subtitle", Children = [Subtitle] });
        head.Children.Add(titles);
        void CloseTip() { CloseButtonClick?.Invoke(); Hide(); }
        if (CloseButtonContent is null && !IsLightDismissEnabled)
        {
            var closeButton = FeedbackParts.Close(CloseTip, "\u5173\u95ed\u63d0\u793a");
            closeButton.Children = [new SymbolIcon(Symbol.Cancel) { Size = 16 }];
            head.Children.Add(closeButton);
        }
        if (titles.Children.Count > 0 || head.Children.Count > 1) body.Children.Add(head);
        var content = BuildContent();
        if (content.Count > 0) body.Children.Add(new Div { Class = "af-teaching-content", Children = content });
        var actions = new Div { Class = "af-teaching-actions" };
        if (ActionButtonContent is { } action) actions.Children.Add(new Native.Button
        {
            Class = "af-teaching-action", AriaLabel = action as string ?? "执行操作", Children = [FeedbackParts.Present(action)], OnClick = _ => ActionButtonClick?.Invoke()
        });
        if (CloseButtonContent is { } close) actions.Children.Add(new Native.Button
        {
            Class = "af-teaching-action", AriaLabel = close as string ?? "关闭提示", Children = [FeedbackParts.Present(close)], OnClick = _ => CloseTip()
        });
        if (actions.Children.Count > 0) body.Children.Add(actions);
        list.Add(body);
        if (bottom && hero is not null) list.Add(hero);
        return list;
    }
}

/// <summary>Replayable edge reveal for custom flyout content. Duration is in milliseconds.</summary>
public sealed partial class FlyoutAnimation : Native.ContentControl
{
    readonly State<int> _replay = new(0);
    readonly State<bool?> _play = new((bool?)null);
    public bool Autoplay { get; set; } = true;
    public bool? Open { get; set; }
    public Side Direction { get; set; } = Side.Top;
    public int Duration { get; set; } = 750;
    public string Easing { get; set; } = "cubic-bezier(0.102,0.700,0.000,1.007)";
    public string? Origin { get; set; }
    public object? OriginElement { get; set; }
    public object? StartRect { get; set; }
    public double? StripSize { get; set; }
    public bool RespectReducedMotion { get; set; } = true;
    public void Play() { _play.Value = true; _replay.Value++; }
    public void Cancel() => _play.Value = false;

    protected override Node BuildTemplate()
    {
        var node = Apply(new Div { Key = _replay.Value.ToString(), Children = BuildContent() }, "af-reveal");
        if ((_play.Value ?? Open ?? Autoplay) && Duration > 0)
        {
            string direction = Direction switch { Side.Bottom => "bottom", Side.Left => "left", Side.Right => "right", _ => "top" };
            node.Style = $"animation:af-reveal-{direction} {Duration}ms {Easing} both;{node.Style.Text}";
        }
        return node;
    }
}
