using System;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.UI;
using Native = AwAUI.Controls;

namespace AwA.FluentUI;

/// <summary>Keyboard, pointer and long-press tooltip. Children are the owner, Content is the hint.</summary>
public partial class ToolTip : Native.Control
{
    readonly ControllableState<bool> _open = new();
    readonly string _id = "af-tip-" + Guid.NewGuid().ToString("N");
    readonly Ref<Element> _owner = new();
    enum TipInput { Programmatic, Mouse, Touch, Keyboard }
    TipInput _input;
    Point _hoverPoint;
    Point? _pointerAnchor;
    float? _sideOffset;
    IDisposable? _delay;
    bool _wasOpen;
    bool _hasFocus;
    public NodeList? Children { get; set; }
    public object? Content { get; set; }
    public Placement Placement { get; set; } = Placement.Top;
    /// <summary>An Element or Ref&lt;Element&gt; in the same root. Otherwise uses the tooltip owner.</summary>
    public object? PlacementTarget { get; set; }
    /// <summary>An AwAUI.Rect in the placement target's local coordinate space.</summary>
    public object? PlacementRect { get; set; }
    double? _horizontalOffset, _verticalOffset;
    public double HorizontalOffset { get => _horizontalOffset ?? 0; set => _horizontalOffset = value; }
    public double VerticalOffset { get => _verticalOffset ?? 0; set => _verticalOffset = value; }
    public Func<object, Node>? ContentTemplate { get; set; }
    public float SideOffset { get => _sideOffset ?? 6; set => _sideOffset = value; }
    public bool IsEnabled { get; set; } = true;
    public int ShowDelay { get; set; } = 800;
    public int CloseDelay { get; set; } = 167;
    public int ShowDuration { get; set; } = 5000;
    public bool? IsOpen { get; set; }
    public Action<bool>? IsOpenChanged { get; set; }
    public Action? Opened { get; set; }
    public Action? Closed { get; set; }
    public ToolTip() { }
    public ToolTip(Node owner, object hint) { Children = [owner]; Content = hint; }

    public void Show() => OpenFrom(TipInput.Programmatic);

    void OpenFrom(TipInput input, Point? position = null)
    {
        CancelDelay();
        if (_open.Value || !IsEnabled || Content is null) return;
        _input = input;
        _pointerAnchor = position;
        _open.Set(true);
    }
    public void Hide() { CancelDelay(); _open.Set(false); }

    private void CancelDelay() { _delay?.Dispose(); _delay = null; }
    private void After(int delay, Action action)
    {
        CancelDelay();
        if (delay > 0 && Root?.Clock is { } clock) _delay = clock.Schedule(TimeSpan.FromMilliseconds(delay), action);
        else action();
    }
    protected override void OnUnmount() => CancelDelay();

    Rect PlacementBounds(Ref<Element> owner)
    {
        var explicitTarget = PlacementTarget switch
        {
            Element element => element,
            Ref<Element> reference => reference.Current,
            _ => null
        };
        bool useTarget = explicitTarget is { IsRendered: true } && ReferenceEquals(explicitTarget.Root, Root);
        if (PlacementRect is not Rect && !useTarget && _pointerAnchor is Point pointer)
            return new Rect(pointer.X, pointer.Y - (_input == TipInput.Touch ? 5 : 0), 0, 0);
        var anchor = explicitTarget is { IsRendered: true } && ReferenceEquals(explicitTarget.Root, Root)
            ? explicitTarget : owner.Current;
        if (anchor is null) return Rect.Empty;
        if (PlacementRect is not Rect local || !float.IsFinite(local.X) || !float.IsFinite(local.Y)
            || !float.IsFinite(local.Width) || !float.IsFinite(local.Height) || local.Width < 0 || local.Height < 0)
            return anchor.GetBoundingClientRect();
        var bounds = anchor.BoundingRect;
        var rect = new Rect(bounds.X + local.X, bounds.Y + local.Y, local.Width, local.Height);
        return Root?.Pipeline is RenderPipeline pipeline
            ? rect.TransformBounds(pipeline.GetElementTransform(anchor)) : rect;
    }

    protected override Node Build()
    {
        bool open = _open.Sync(IsOpen, false, IsOpenChanged) && IsEnabled && Content is not null;
        UseEffect(() =>
        {
            if (_wasOpen != open)
            {
                _wasOpen = open;
                if (open) Opened?.Invoke(); else Closed?.Invoke();
            }
            if (!open || ShowDuration <= 0 || Root?.Clock is not { } clock) return null;
            var close = clock.Schedule(TimeSpan.FromMilliseconds(ShowDuration), Hide);
            return close.Dispose;
        }, open, ShowDuration);

        var owner = new Div
        {
            Class = "af-tip-target",
            OnPointerEnter = e =>
            {
                if (!_hasFocus && !_open.Value && e.PointerType != PointerType.Touch &&
                    e.Buttons == PointerButtons.None && e.Target?.IsDisabled != true)
                {
                    _hoverPoint = e.Position;
                    After(ShowDelay, () => OpenFrom(TipInput.Mouse, _hoverPoint));
                }
            },
            OnPointerMove = e =>
            {
                if (!_open.Value && e.PointerType != PointerType.Touch && e.Buttons == PointerButtons.None)
                    _hoverPoint = e.Position;
            },
            OnPointerLeave = _ => { if (!_hasFocus) After(CloseDelay, Hide); },
            OnPointerDown = e =>
            {
                if (e.PointerType == PointerType.Touch)
                {
                    if (e.Target?.IsDisabled == true || !e.IsPrimary) return;
                    var contact = e.Position;
                    After(400, () => OpenFrom(TipInput.Touch, contact));
                }
                else Hide();
            },
            OnPointerUp = e => { if (e.PointerType == PointerType.Touch) CancelDelay(); },
            OnPointerCancel = _ => Hide(),
            OnFocusIn = e => { if (e.Origin != FocusOrigin.Pointer) { _hasFocus = true; OpenFrom(TipInput.Keyboard); } },
            OnFocusOut = _ => { _hasFocus = false; Hide(); },
            OnKeyDown = e => { if (e.Key == "Escape") Hide(); }
        };
        if (open) owner.Attributes["aria-describedby"] = Id ?? _id;
        Node target = owner;
        if (Children is { Count: 1 } && Children[0] is ElementNode child && child is Div or AwAUI.UI.Button or AwAUI.UI.Span)
            target = Slot.Merge(owner, child);
        else owner.Children = Children ?? [];
        var ownerRef = ((ElementNode)target).Ref ??= _owner;
        var axisOffset = Placement.Side is Side.Top or Side.Bottom ? _verticalOffset : _horizontalOffset;
        var defaultGap = _sideOffset ?? (_input switch
        {
            TipInput.Mouse => 20, TipInput.Touch => 44, TipInput.Keyboard => 12, _ => 6
        });
        var tip = new PopperContent
        {
            Role = Role.Tooltip, Id = Id ?? _id, Ref = Ref, Class = $"af-tip {Class.Text}", Style = Style,
            Side = Placement.Side, Align = Placement.Align, SideOffset = axisOffset is double value && float.IsFinite((float)value) ? (float)value : defaultGap,
            HideWhenDetached = true, AvoidCollisions = true, CollisionPadding = 8,
            Attributes = new AttributeDictionary(Attributes)
            {
                ["data-state"] = open ? "open" : "closed", ["aria-label"] = AriaLabel, ["aria-hidden"] = open ? null : "true"
            },
            Children = Content is { } content ? [ContentTemplate?.Invoke(content) ?? FeedbackParts.Present(content)] : []
        };
        return new Popper
        {
            Children =
            [
                new PopperAnchor
                {
                    AsChild = true, Children = [target],
                    VirtualRect = _pointerAnchor is not null || PlacementRect is Rect || PlacementTarget is Element or Ref<Element>
                        ? () => PlacementBounds(ownerRef) : null
                },
                new PresenceGate
                {
                    Present = open, Children = [new Portal
                    {
                        ZOrder = OverlayZOrder.Tooltip,
                        Children = [new DismissableLayer { Active = open, OnDismiss = _ => Hide(), Children = [tip] }]
                    }]
                }
            ]
        };
    }
}

public sealed partial class ToolTipService : ToolTip
{
    public static ToolTipService SetToolTip(Node owner, object hint, Placement? placement = null) => new()
    {
        Children = [owner], Content = hint, Placement = placement ?? Placement.Top
    };
}
