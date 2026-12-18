using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using Native = AwAUI.Controls;
using Axis = AwAUI.Controls.Primitives.Orientation;
using UiText = AwAUI.UI.Text;
using UiButton = AwAUI.UI.Button;
using static System.FormattableString;

namespace AwA.FluentUI;

public enum ScrollBarVisibility { Auto, Visible, Hidden, Disabled }

public partial class ScrollView : Native.Control
{
    private readonly ScrollController _owned = new();
    private readonly ControllableState<double> _zoom = new();
    public ScrollView() { }
    public ScrollView(Node content) => Content = content;
    public Node? Content { get; set; }
    public ScrollController? Controller { get; set; }
    public ScrollController Viewport => Controller ?? (Content as ScrollContentPresenter)?.Controller ?? _owned;
    public ScrollBarVisibility HorizontalScrollBarVisibility { get; set; } = ScrollBarVisibility.Disabled;
    public ScrollBarVisibility VerticalScrollBarVisibility { get; set; } = ScrollBarVisibility.Auto;
    public bool IsEnabled { get; set; } = true;
    public bool ZoomMode { get; set; }
    public double MinZoomFactor { get; set; } = 0.1;
    public double MaxZoomFactor { get; set; } = 10;
    public double? ZoomFactor { get; set; }
    public Action<double>? ZoomFactorChanged { get; set; }
    public Action<ScrollEvent>? ViewChanged { get; set; }
    public Action? ScrollCompleted { get; set; }
    public double HorizontalOffset => Viewport.OffsetX;
    public double VerticalOffset => Viewport.OffsetY;
    public double ScrollableWidth => Viewport.MaxOffset.X;
    public double ScrollableHeight => Viewport.MaxOffset.Y;
    public double CurrentZoomFactor => ClampZoom(_zoom.Value > 0 ? _zoom.Value : 1);
    private double ClampZoom(double value) => Math.Clamp(value, Math.Max(.01, MinZoomFactor), Math.Max(.01, Math.Max(MinZoomFactor, MaxZoomFactor)));
    public void ZoomTo(double factor) { if (ZoomMode && double.IsFinite(factor)) _zoom.Set(ClampZoom(factor)); }
    public Task ScrollTo(double x, double y, bool animated = true) => Viewport.ScrollTo(x, y, animated ? ScrollAnimation.Default : ScrollAnimation.Instant);
    public Task ScrollBy(double x, double y, bool animated = true) => ScrollTo(HorizontalOffset + x, VerticalOffset + y, animated);
    public Task BringIntoView(Element child, ScrollAlignment align = ScrollAlignment.Nearest) => Viewport.ScrollIntoView(child, align);
    protected override Node Build()
    {
        var controller = Viewport;
        UseEffect(() =>
        {
            void End() => ScrollCompleted?.Invoke();
            controller.ScrollEnd += End;
            return () => controller.ScrollEnd -= End;
        }, controller);
        string Overflow(ScrollBarVisibility value) => !IsEnabled || value == ScrollBarVisibility.Disabled ? "hidden" : value == ScrollBarVisibility.Visible ? "scroll" : "auto";
        bool bars = HorizontalScrollBarVisibility is ScrollBarVisibility.Visible or ScrollBarVisibility.Auto || VerticalScrollBarVisibility is ScrollBarVisibility.Visible or ScrollBarVisibility.Auto;
        var factor = ClampZoom(_zoom.Sync(ZoomFactor, 1, ZoomFactorChanged));
        var presenter = Content as ScrollContentPresenter;
        var horizontal = presenter?.CanHorizontallyScroll == true ? ScrollBarVisibility.Auto : HorizontalScrollBarVisibility;
        var vertical = presenter?.CanVerticallyScroll == false ? ScrollBarVisibility.Disabled : VerticalScrollBarVisibility;
        var view = Apply(new Div
        {
            ScrollController = controller, TabIndex = IsEnabled ? 0 : null,
            Style = $"overflow-x:{Overflow(horizontal)};overflow-y:{Overflow(vertical)};scrollbar-width:{(bars ? "thin" : "none")};",
            OnScroll = ViewChanged,
            OnWheel = e =>
            {
                if (!ZoomMode || !IsEnabled || !e.Modifiers.HasFlag(KeyModifiers.Control)) return;
                e.PreventDefault();
                ZoomTo(CurrentZoomFactor * Math.Exp(-e.DeltaY * .0025));
            },
            OnPinch = ZoomMode && IsEnabled ? e => { e.PreventDefault(); ZoomTo(CurrentZoomFactor * e.DeltaScale); } : null,
            OnKeyDown = e =>
            {
                if (!IsEnabled || e.DefaultPrevented || e.Target != e.CurrentTarget) return;
                double? target = e.Key switch
                {
                    "Home" => 0, "End" => ScrollableHeight,
                    "PageUp" => VerticalOffset - controller.ViewportSize.Height, "PageDown" => VerticalOffset + controller.ViewportSize.Height,
                    "ArrowUp" => VerticalOffset - 32, "ArrowDown" => VerticalOffset + 32, _ => null
                };
                if (target is not double y) return;
                e.PreventDefault();
                _ = ScrollTo(HorizontalOffset, y);
            }
        }, "fl-scroll");
        // An explicit presenter shares this view's scroll port. Its inner content still participates in zoom.
        Node? content = presenter == null ? Content : presenter.PresentContent();
        if (content != null) view.Children.Add(!ZoomMode ? content : new Div
        {
            Class = "fl-zoom-layer", Style = Invariant($"transform:scale({factor});transform-origin:0 0;"), Children = [content]
        });
        return view;
    }
}

public sealed partial class ScrollViewer : ScrollView
{
    public ScrollViewer() { }
    public ScrollViewer(Node content) : base(content) { }
    public Task ChangeView(double? horizontalOffset, double? verticalOffset, double? zoomFactor, bool disableAnimation = false)
    {
        if (zoomFactor is double factor) ZoomTo(factor);
        return ScrollTo(horizontalOffset ?? HorizontalOffset, verticalOffset ?? VerticalOffset, !disableAnimation);
    }
}

public sealed partial class ParallaxView : Native.Control
{
    public ScrollController? Source { get; set; }
    public Node? Child { get; set; }
    public double HorizontalShift { get; set; }
    public double VerticalShift { get; set; }
    public double HorizontalSourceStartOffset { get; set; }
    public double VerticalSourceStartOffset { get; set; }
    public double? HorizontalSourceEndOffset { get; set; }
    public double? VerticalSourceEndOffset { get; set; }
    public bool IsHorizontalShiftClamped { get; set; } = true;
    public bool IsVerticalShiftClamped { get; set; } = true;
    public double MaxHorizontalShiftRatio { get; set; } = 1;
    public double MaxVerticalShiftRatio { get; set; } = 1;
    private static double Shift(double shift, double offset, double start, double end, bool clamp, double ratio)
    {
        if (end <= start) return 0;
        double progress = (offset - start) / (end - start);
        if (clamp) progress = Math.Clamp(progress, 0, 1);
        double translation = Math.Min(Math.Abs(shift), Math.Max(0, ratio) * (end - start));
        return -translation * (shift < 0 ? 1 - progress : progress);
    }
    protected override Node Build()
    {
        double x = Shift(HorizontalShift, Source?.ReactiveOffsetX ?? 0, HorizontalSourceStartOffset,
            HorizontalSourceEndOffset ?? Source?.MaxOffset.X ?? 0, IsHorizontalShiftClamped, MaxHorizontalShiftRatio);
        double y = Shift(VerticalShift, Source?.ReactiveOffsetY ?? 0, VerticalSourceStartOffset,
            VerticalSourceEndOffset ?? Source?.MaxOffset.Y ?? 0, IsVerticalShiftClamped, MaxVerticalShiftRatio);
        var layer = new Div { Style = Invariant($"position:absolute;left:0;top:0;right:{-Math.Abs(HorizontalShift)}px;bottom:{-Math.Abs(VerticalShift)}px;transform:translate({x}px,{y}px);") };
        if (Child != null) layer.Children.Add(Child);
        return Apply(new Div { Children = [layer] }, "fl-parallax");
    }
}

public sealed record ScrollAnnotation(double Offset, string Label, string? Detail = null);

public partial class ScrollBar : Native.Control
{
    private readonly ControllableState<double> _value = new();
    private PointerDragSession<double> _drag;
    public ScrollController? Source { get; set; }
    public double? Value { get; set; }
    public double DefaultValue { get; set; }
    public double Minimum { get; set; }
    public double Maximum { get; set; } = 1;
    public double SmallChange { get; set; } = 1;
    public double LargeChange { get; set; } = 10;
    public double ViewportSize { get; set; }
    public Axis Orientation { get; set; } = Axis.Vertical;
    public bool IsEnabled { get; set; } = true;
    public Action<double>? ValueChanged { get; set; }
    public Action<double>? Scroll { get; set; }
    protected bool Vertical => Orientation == Axis.Vertical;
    protected double Min => Source == null ? Minimum : 0;
    protected double Max => Source == null ? Math.Max(Min, Maximum) : Vertical ? Source.MaxOffset.Y : Source.MaxOffset.X;
    public double CurrentValue => Source == null ? Math.Clamp(_value.Value, Min, Max) : Vertical ? Source.OffsetY : Source.OffsetX;
    protected void Move(double target)
    {
        if (!IsEnabled || !double.IsFinite(target)) return;
        target = Math.Clamp(target, Min, Max);
        if (Source is { } source)
        {
            if (Vertical) source.JumpTo(source.OffsetX, target); else source.JumpTo(target, source.OffsetY);
            ValueChanged?.Invoke(target);
        }
        else _value.Set(target);
        Scroll?.Invoke(target);
    }
    protected virtual void Annotate(Div root, double value) { }
    protected override Node Build()
    {
        double value = _value.Sync(Value, DefaultValue, ValueChanged);
        if (Source != null) value = Vertical ? Source.ReactiveOffsetY : Source.ReactiveOffsetX;
        value = Math.Clamp(value, Min, Max);
        double range = Max - Min;
        double viewport = Math.Max(0, Source == null ? ViewportSize : Vertical ? Source.ViewportSize.Height : Source.ViewportSize.Width);
        double extent = range == 0 ? 1 : Math.Clamp(viewport / (viewport + range), .08, .95);
        double start = range == 0 ? 0 : (value - Min) / range * (1 - extent);
        var thumb = new Div { Class = "fl-scroll-thumb", Style = Vertical ? Invariant($"height:{extent * 100}%;top:{start * 100}%;") : Invariant($"width:{extent * 100}%;left:{start * 100}%;") };
        var bar = Apply(new Div { TabIndex = IsEnabled ? 0 : null }, Vertical ? "fl-scrollbar fl-vertical" : "fl-scrollbar fl-horizontal");
        bar.Attributes["role"] = "scrollbar";
        bar.Attributes["aria-orientation"] = Vertical ? "vertical" : "horizontal";
        bar.Attributes["aria-valuenow"] = Invariant($"{value}");
        bar.Attributes["aria-valuemin"] = Invariant($"{Min}");
        bar.Attributes["aria-valuemax"] = Invariant($"{Max}");
        bar.OnKeyDown = e =>
        {
            double? target = e.Key switch { "ArrowLeft" or "ArrowUp" => value - SmallChange, "ArrowRight" or "ArrowDown" => value + SmallChange,
                "Home" => Min, "End" => Max, "PageUp" => value - LargeChange, "PageDown" => value + LargeChange, _ => null };
            if (target.HasValue && IsEnabled) { e.PreventDefault(); Move(target.Value); }
        };
        var track = new Div { Class = "fl-scroll-track", Children = [thumb] };
        track.OnPointerDown = e =>
        {
            if (!IsEnabled || e.Button != PointerButtons.Left || e.CurrentTarget is not { } el) return;
            var rect = el.BoundingRect;
            double pos = Vertical ? (e.Position.Y - rect.Y) / Math.Max(1, rect.Height) : (e.Position.X - rect.X) / Math.Max(1, rect.Width);
            e.PreventDefault();
            if (pos < start || pos > start + extent) Move(value + (pos < start ? -LargeChange : LargeChange));
            else _drag.Begin(el, e, value);
        };
        track.OnPointerMove = e =>
        {
            if (!_drag.IsActiveFor(e) || e.CurrentTarget is not { } el || range <= 0) return;
            double diff = Vertical ? e.Position.Y - _drag.StartPosition.Y : e.Position.X - _drag.StartPosition.X;
            double length = Vertical ? el.BoundingRect.Height : el.BoundingRect.Width;
            Move(_drag.State + range * diff / Math.Max(1, length * (1 - extent)));
        };
        track.OnPointerUp = e => _drag.EndIfMatches(e);
        track.OnPointerCancel = e => _drag.EndIfMatches(e);
        bar.OnWheel = e => { if (IsEnabled && e.DeltaY != 0) { e.PreventDefault(); Move(value + Math.Sign(e.DeltaY) * SmallChange); } };
        bar.Children.Add(track);
        Annotate(bar, value);
        return bar;
    }
}

public sealed partial class AnnotatedScrollBar : ScrollBar
{
    public IReadOnlyList<ScrollAnnotation> Labels { get; set; } = [];
    public Action<ScrollAnnotation>? DetailLabelRequested { get; set; }
    protected override void Annotate(Div root, double value)
    {
        var labels = new Div { Class = "fl-scroll-labels" };
        double position = -1;
        ScrollAnnotation? current = null;
        foreach (var label in Labels)
            if (label.Offset <= value && (current == null || current.Offset < label.Offset)) current = label;
        foreach (var label in Labels.OrderBy(x => x.Offset))
        {
            double ratio = Math.Clamp((label.Offset - Min) / Math.Max(1, Max - Min), 0, 1);
            if (ratio - position < .055) continue;
            position = ratio;
            var button = new UiButton
            {
                Class = label == current ? "fl-scroll-label fl-current" : "fl-scroll-label",
                AriaLabel = label.Detail ?? label.Label, Disabled = !IsEnabled,
                Style = Vertical ? Invariant($"top:{100 * ratio}%;transform:translateY({-100 * ratio}%);") : Invariant($"left:{100 * ratio}%;transform:translateX({-100 * ratio}%);"),
                OnPointerEnter = _ => DetailLabelRequested?.Invoke(label), OnClick = _ => Move(label.Offset), Children = [new UiText(label.Label)]
            };
            labels.Children.Add(button);
        }
        root.Children.Add(labels);
    }
}
