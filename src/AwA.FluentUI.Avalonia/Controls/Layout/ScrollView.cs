using System;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;

namespace AwA.FluentUI.Avalonia.Layout;

/// <summary>Native scroll port with bindable axis metrics, navigation commands and opt-in layout zoom.</summary>
public class ScrollView : NativeScrollViewer
{
    public static readonly DirectProperty<ScrollView, double> HorizontalOffsetProperty =
        AvaloniaProperty.RegisterDirect<ScrollView, double>(nameof(HorizontalOffset), view => view.HorizontalOffset);
    public static readonly DirectProperty<ScrollView, double> VerticalOffsetProperty =
        AvaloniaProperty.RegisterDirect<ScrollView, double>(nameof(VerticalOffset), view => view.VerticalOffset);
    public static readonly DirectProperty<ScrollView, double> ScrollableWidthProperty =
        AvaloniaProperty.RegisterDirect<ScrollView, double>(nameof(ScrollableWidth), view => view.ScrollableWidth);
    public static readonly DirectProperty<ScrollView, double> ScrollableHeightProperty =
        AvaloniaProperty.RegisterDirect<ScrollView, double>(nameof(ScrollableHeight), view => view.ScrollableHeight);

    public static readonly StyledProperty<bool> ZoomModeProperty =
        AvaloniaProperty.Register<ScrollView, bool>(nameof(ZoomMode));

    public static readonly StyledProperty<double> MinZoomFactorProperty =
        AvaloniaProperty.Register<ScrollView, double>(nameof(MinZoomFactor), 0.1, validate: IsValidZoom);

    public static readonly StyledProperty<double> MaxZoomFactorProperty =
        AvaloniaProperty.Register<ScrollView, double>(nameof(MaxZoomFactor), 10, validate: IsValidZoom);

    public static readonly StyledProperty<double> ZoomFactorProperty =
        AvaloniaProperty.Register<ScrollView, double>(nameof(ZoomFactor), 1, defaultBindingMode: BindingMode.TwoWay,
            validate: IsValidZoom,
            coerce: (owner, factor) =>
            {
                var view = (ScrollView)owner;
                return Math.Clamp(factor, view.MinZoomFactor, Math.Max(view.MinZoomFactor, view.MaxZoomFactor));
            });

    private Vector? _pendingOffset;
    private ScrollZoomPresenter? _zoomHost;

    protected override Type StyleKeyOverride => typeof(NativeScrollViewer);

    public double HorizontalOffset => Offset.X;
    public double VerticalOffset => Offset.Y;
    public double ScrollableWidth => ScrollBarMaximum.X;
    public double ScrollableHeight => ScrollBarMaximum.Y;

    /// <summary>Allows layout zoom when Content is a ScrollZoomPresenter.</summary>
    public bool ZoomMode { get => GetValue(ZoomModeProperty); set => SetValue(ZoomModeProperty, value); }
    public double MinZoomFactor { get => GetValue(MinZoomFactorProperty); set => SetValue(MinZoomFactorProperty, value); }
    public double MaxZoomFactor { get => GetValue(MaxZoomFactorProperty); set => SetValue(MaxZoomFactorProperty, value); }
    public double ZoomFactor { get => GetValue(ZoomFactorProperty); set => SetValue(ZoomFactorProperty, value); }

    /// <summary>Reports native changes to viewport, extent, or offset after layout.</summary>
    public event EventHandler<ScrollChangedEventArgs>? ViewChanged;

    public ScrollView()
    {
        LayoutUpdated += (_, _) => ApplyPendingOffset();
        DetachedFromVisualTree += (_, _) => _pendingOffset = null;
        AddHandler(PointerWheelChangedEvent, ZoomOnWheel, RoutingStrategies.Tunnel);
    }

    public ScrollView(object? content) : this() => Content = content;

    /// <summary>Sets the offset without animation. Native bounds clamp the resulting offset.</summary>
    public void ScrollTo(double x, double y)
    {
        ValidateOffsets(x, y);
        var target = new Vector(x, y);
        if (_pendingOffset.HasValue || Viewport.Width <= 0 || Viewport.Height <= 0)
            _pendingOffset = target;
        else
            SetCurrentValue(OffsetProperty, target);
    }

    /// <summary>Scrolls from the current (or already requested) offset by the specified amounts.</summary>
    public void ScrollBy(double x, double y)
    {
        var offset = _pendingOffset ?? Offset;
        ScrollTo(offset.X + x, offset.Y + y);
    }

    /// <summary>Requests the nearest visible position for a control in this viewer's visual tree.</summary>
    public void BringIntoView(Control child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (!this.IsVisualAncestorOf(child))
            throw new ArgumentException("The control must be a visual descendant of this ScrollView.", nameof(child));
        ControlExtensions.BringIntoView(child);
    }

    /// <summary>Changes zoom with a viewport-relative anchor. Returns false when zoom is unavailable.</summary>
    public bool ZoomTo(double factor, Point? viewportAnchor = null)
    {
        if (_zoomHost is null || !ZoomMode || !IsValidZoom(factor)) return false;
        var anchor = viewportAnchor ?? default;
        ValidateOffsets(anchor.X, anchor.Y);
        var before = ZoomFactor;
        var offset = _pendingOffset ?? Offset;
        SetCurrentValue(ZoomFactorProperty, factor);
        var ratio = ZoomFactor / before;
        if (ratio != 1)
        {
            // Do not set Offset until the newly scaled content has updated the native extent.
            var x = Math.Clamp(anchor.X, 0, Viewport.Width);
            var y = Math.Clamp(anchor.Y, 0, Viewport.Height);
            _pendingOffset = new((offset.X + x) * ratio - x, (offset.Y + y) * ratio - y);
        }

        return true;
    }

    /// <summary>Applies supplied axes and/or zoom without animation. Omitted values retain their current intent.</summary>
    public bool ChangeView(double? horizontalOffset, double? verticalOffset, double? zoomFactor = null)
    {
        var offset = _pendingOffset ?? Offset;
        ValidateOffsets(horizontalOffset ?? offset.X, verticalOffset ?? offset.Y);
        if (zoomFactor.HasValue && !ZoomTo(zoomFactor.Value)) return false;
        offset = _pendingOffset ?? offset;
        ScrollTo(horizontalOffset ?? offset.X, verticalOffset ?? offset.Y);
        return true;
    }

    protected override void OnScrollChanged(ScrollChangedEventArgs e)
    {
        base.OnScrollChanged(e);
        ViewChanged?.Invoke(this, e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OffsetProperty)
        {
            var (oldValue, newValue) = change.GetOldAndNewValue<Vector>();
            if (oldValue.X != newValue.X) RaisePropertyChanged(HorizontalOffsetProperty, oldValue.X, newValue.X);
            if (oldValue.Y != newValue.Y) RaisePropertyChanged(VerticalOffsetProperty, oldValue.Y, newValue.Y);
        }
        else if (change.Property == ScrollBarMaximumProperty)
        {
            var (oldValue, newValue) = change.GetOldAndNewValue<Vector>();
            if (oldValue.X != newValue.X) RaisePropertyChanged(ScrollableWidthProperty, oldValue.X, newValue.X);
            if (oldValue.Y != newValue.Y) RaisePropertyChanged(ScrollableHeightProperty, oldValue.Y, newValue.Y);
        }
        else if (change.Property == ContentProperty)
        {
            if (_zoomHost is { } oldHost) oldHost.ApplyZoom(1);
            _zoomHost = Content as ScrollZoomPresenter;
            ApplyZoom();
        }
        else if (change.Property == MinZoomFactorProperty || change.Property == MaxZoomFactorProperty)
        {
            CoerceValue(ZoomFactorProperty);
        }
        else if (change.Property == ZoomModeProperty || change.Property == ZoomFactorProperty)
        {
            ApplyZoom();
        }
    }

    private static bool IsValidZoom(double factor) => double.IsFinite(factor) && factor is >= 0.01 and <= 100;

    private static void ValidateOffsets(double x, double y)
    {
        if (!double.IsFinite(x)) throw new ArgumentOutOfRangeException(nameof(x));
        if (!double.IsFinite(y)) throw new ArgumentOutOfRangeException(nameof(y));
    }

    private void ApplyZoom() => _zoomHost?.ApplyZoom(ZoomMode ? ZoomFactor : 1);

    private void ApplyPendingOffset()
    {
        if (_pendingOffset is not { } offset || Viewport.Width <= 0 || Viewport.Height <= 0) return;
        _pendingOffset = null;
        SetCurrentValue(OffsetProperty, offset);
    }

    private void ZoomOnWheel(object? sender, PointerWheelEventArgs e)
    {
        if (!IsEffectivelyEnabled || !e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.Delta.Y == 0 ||
            _zoomHost is null || !ZoomMode) return;
        var factor = Math.Clamp(ZoomFactor * Math.Exp(Math.Clamp(e.Delta.Y, -10, 10) * 0.15), 0.01, 100);
        if (ZoomTo(factor, e.GetPosition(this))) e.Handled = true;
    }
}

/// <summary>Compatibility name for the AwA scrolling surface.</summary>
public sealed class ScrollViewer : ScrollView
{
    public ScrollViewer() { }
    public ScrollViewer(object? content) : base(content) { }
}

/// <summary>
/// An explicit native layout-transform host for non-virtualized scrolling content.
/// Place it directly in ScrollView.Content to participate in zoom and extent measurement.
/// </summary>
public sealed class ScrollZoomPresenter : LayoutTransformControl
{
    private double _factor = 1;

    public ScrollZoomPresenter() { }
    public ScrollZoomPresenter(Control? child) => Child = child;

    internal void ApplyZoom(double factor)
    {
        if (_factor == factor) return;
        _factor = factor;
        SetCurrentValue(LayoutTransformProperty, factor == 1 ? null : new ScaleTransform(factor, factor));
    }
}

