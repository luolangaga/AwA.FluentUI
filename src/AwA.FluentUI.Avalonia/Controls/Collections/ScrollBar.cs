using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using NativeBar = global::Avalonia.Controls.Primitives.ScrollBar;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;
using NativeRepeatButton = global::Avalonia.Controls.RepeatButton;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// AwA's standalone scrollbar on Avalonia's native range, Track and Thumb.
/// Source connects a native ScrollViewer (including AwA Layout.ScrollView);
/// the web ScrollController is not needed in Avalonia.
/// </summary>
public class ScrollBar : NativeBar
{
    public static readonly StyledProperty<NativeScrollViewer?> SourceProperty =
        AvaloniaProperty.Register<ScrollBar, NativeScrollViewer?>(nameof(Source));
    public static readonly StyledProperty<double> DefaultValueProperty =
        AvaloniaProperty.Register<ScrollBar, double>(nameof(DefaultValue), validate: double.IsFinite);
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<ScrollBar, bool>(nameof(ReduceMotion));
    public static readonly DirectProperty<ScrollBar, double> CurrentValueProperty =
        AvaloniaProperty.RegisterDirect<ScrollBar, double>(nameof(CurrentValue), bar => bar.CurrentValue);

    private NativeScrollViewer? _subscribedSource;
    private LocalRange? _standaloneRange;
    private Track? _track;
    private Border? _plate;
    private Border? _capsule;
    private ScaleTransform? _scale;
    private bool _visualAttached, _synchronizing, _initialized;

    static ScrollBar()
    {
        TemplateProperty.OverrideDefaultValue<ScrollBar>(new FuncControlTemplate<ScrollBar>((bar, scope) => bar.CreateView(scope)));
        FocusableProperty.OverrideDefaultValue<ScrollBar>(true);
        MaximumProperty.OverrideDefaultValue<ScrollBar>(1);
        SmallChangeProperty.OverrideDefaultValue<ScrollBar>(1);
        LargeChangeProperty.OverrideDefaultValue<ScrollBar>(10);
        ViewportSizeProperty.OverrideDefaultValue<ScrollBar>(0);
        ShowDelayProperty.OverrideDefaultValue<ScrollBar>(TimeSpan.FromMilliseconds(1));
        HideDelayProperty.OverrideDefaultValue<ScrollBar>(TimeSpan.FromMilliseconds(1));
    }

    public ScrollBar()
    {
        ActualThemeVariantChanged += (_, _) => UpdateChrome();
        ResourcesChanged += (_, _) => UpdateChrome();
        AddHandler(Thumb.DragStartedEvent, (_, _) => UpdateChrome(), handledEventsToo: true);
        AddHandler(Thumb.DragCompletedEvent, (_, _) => UpdateChrome(), handledEventsToo: true);
    }

    /// <summary>
    /// When attached, the source provides the range and viewport of the chosen axis.
    /// Setting Value moves that axis without changing the other axis.
    /// </summary>
    public NativeScrollViewer? Source { get => GetValue(SourceProperty); set => SetValue(SourceProperty, value); }

    /// <summary>Initial standalone value when the native Value property is not locally set or bound.</summary>
    public double DefaultValue { get => GetValue(DefaultValueProperty); set => SetValue(DefaultValueProperty, value); }
    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }
    public double CurrentValue => Value;

    private bool IsVertical => Orientation == Orientation.Vertical;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        InitializeValue();
        _track = e.NameScope.Find("PART_Track") as Track;
        _plate = e.NameScope.Find("PART_TrackPlate") as Border;
        _capsule = null;
        _scale = null;
        UpdateTrack();
        UpdateMotion();
        UpdateChrome();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _visualAttached = true;
        InitializeValue();
        UpdateSource();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _visualAttached = false;
        UnsubscribeSource();
        base.OnDetachedFromVisualTree(e);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var natural = base.MeasureOverride(availableSize);
        return IsVertical
            ? new Size(Math.Max(14, natural.Width), Math.Max(160, natural.Height))
            : new Size(Math.Max(220, natural.Width), Math.Max(14, natural.Height));
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SourceProperty)
            UpdateSource();
        else if (change.Property == OrientationProperty)
        {
            InvalidateMeasure();
            UpdateTrack();
            PullFromSource();
            UpdateChrome();
        }
        else if (change.Property == ValueProperty)
        {
            var (before, after) = change.GetOldAndNewValue<double>();
            RaisePropertyChanged(CurrentValueProperty, before, after);
            if (!_synchronizing)
                PushToSource(after);
        }
        else if (change.Property == MinimumProperty || change.Property == MaximumProperty || change.Property == ViewportSizeProperty)
        {
            UpdateTrack();
            if (!_synchronizing)
                PullFromSource();
        }
        else if (change.Property == ReduceMotionProperty)
        {
            UpdateMotion();
            UpdateChrome();
        }
        else if (change.Property == IsFocusedProperty || change.Property == IsPointerOverProperty ||
            change.Property == IsEffectivelyEnabledProperty || change.Property == IsExpandedProperty ||
            change.Property == BackgroundProperty || change.Property == ForegroundProperty)
        {
            UpdateChrome();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Handled && IsEffectivelyEnabled && IsFocused && e.KeyModifiers == KeyModifiers.None)
        {
            (double value, ScrollEventType type)? move = e.Key switch
            {
                Key.Up or Key.Left => (Value - SmallChange, ScrollEventType.SmallDecrement),
                Key.Down or Key.Right => (Value + SmallChange, ScrollEventType.SmallIncrement),
                Key.PageUp => (Value - LargeChange, ScrollEventType.LargeDecrement),
                Key.PageDown => (Value + LargeChange, ScrollEventType.LargeIncrement),
                Key.Home => (Minimum, ScrollEventType.LargeDecrement),
                Key.End => (Maximum, ScrollEventType.LargeIncrement),
                _ => null,
            };
            if (move is { } action)
            {
                Move(action.value, action.type);
                e.Handled = true;
                return;
            }
        }
        if (!e.Handled && IsEffectivelyEnabled)
            base.OnKeyDown(e);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Handled || !IsEffectivelyEnabled || e.KeyModifiers != KeyModifiers.None) return;
        var delta = !IsVertical && e.Delta.X != 0 ? e.Delta.X : e.Delta.Y;
        if (delta == 0) return;
        var forward = delta < 0;
        Move(Value + (forward ? SmallChange : -SmallChange),
            forward ? ScrollEventType.SmallIncrement : ScrollEventType.SmallDecrement);
        e.Handled = true;
    }

    private void Move(double target, ScrollEventType type)
    {
        if (!double.IsFinite(target)) return;
        SetCurrentValue(ValueProperty, Math.Clamp(target, Minimum, Maximum));
        OnScroll(type);
    }

    private void InitializeValue()
    {
        if (_initialized) return;
        _initialized = true;
        if (!IsSet(ValueProperty) && DefaultValue != 0)
            SetCurrentValue(ValueProperty, DefaultValue);
    }

    private void UpdateSource()
    {
        if (!ReferenceEquals(_subscribedSource, Source))
            UnsubscribeSource();
        if (Source is not { } viewer)
        {
            if (_standaloneRange is { } saved)
            {
                _standaloneRange = null;
                SetRange(saved.Minimum, saved.Maximum, saved.Viewport, saved.Value);
            }
            return;
        }
        if (!_visualAttached) return;
        _standaloneRange ??= new LocalRange(Minimum, Maximum, ViewportSize, Value);
        if (_subscribedSource is null)
        {
            _subscribedSource = viewer;
            viewer.PropertyChanged += OnSourceChanged;
        }
        PullFromSource();
    }

    private void UnsubscribeSource()
    {
        if (_subscribedSource is not { } viewer) return;
        _subscribedSource = null;
        viewer.PropertyChanged -= OnSourceChanged;
    }

    private void OnSourceChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (!_synchronizing && ReferenceEquals(sender, _subscribedSource) &&
            (e.Property == NativeScrollViewer.OffsetProperty || e.Property == NativeScrollViewer.ViewportProperty ||
                e.Property == NativeScrollViewer.ScrollBarMaximumProperty))
            PullFromSource();
    }

    private void PullFromSource()
    {
        if (_synchronizing || _subscribedSource is not { } viewer) return;
        var upper = viewer.ScrollBarMaximum;
        var page = viewer.Viewport;
        var offset = viewer.Offset;
        SetRange(0, IsVertical ? upper.Y : upper.X, IsVertical ? page.Height : page.Width,
            IsVertical ? offset.Y : offset.X);
    }

    private void SetRange(double low, double high, double page, double target)
    {
        _synchronizing = true;
        try
        {
            if (low > Maximum) SetCurrentValue(MaximumProperty, high);
            SetCurrentValue(MinimumProperty, low);
            SetCurrentValue(MaximumProperty, high);
            SetCurrentValue(ViewportSizeProperty, page);
            SetCurrentValue(ValueProperty, target);
        }
        finally { _synchronizing = false; }
    }

    private void PushToSource(double value)
    {
        if (_subscribedSource is not { } viewer) return;
        _synchronizing = true;
        try
        {
            var old = viewer.Offset;
            viewer.SetCurrentValue(NativeScrollViewer.OffsetProperty,
                IsVertical ? new Vector(old.X, value) : new Vector(value, old.Y));
        }
        finally { _synchronizing = false; }
        PullFromSource();
    }

    private Border CreateView(INameScope scope)
    {
        static NativeRepeatButton PagingButton(string name)
        {
            var result = new NativeRepeatButton
            {
                                Name = name, Focusable = false, ClickMode = ClickMode.Press,
                HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
                Template = new FuncControlTemplate<NativeRepeatButton>((_, _) => new Border { Background = Brushes.Transparent }),
            };
            AutomationProperties.SetAccessibilityView(result, AccessibilityView.Raw);
            return result;
        }

        var thumb = new Thumb
        {
            Name = "PART_Thumb", Focusable = false,
            Template = new FuncControlTemplate<Thumb>((_, _) =>
            {
                _scale = new ScaleTransform(1, 1);
                _capsule = new Border
                {
                    Name = "PART_ThumbCapsule", CornerRadius = new CornerRadius(4), IsHitTestVisible = false,
                    RenderTransform = _scale, RenderTransformOrigin = RelativePoint.Center,
                };
                var target = new Border { Background = Brushes.Transparent, Child = _capsule };
                UpdateMotion();
                UpdateChrome();
                return target;
            }),
        };
        AutomationProperties.SetAccessibilityView(thumb, AccessibilityView.Raw);
        var before = PagingButton("PART_PageUpButton");
        var after = PagingButton("PART_PageDownButton");
        var track = new Track
        {
            Name = "PART_Track", DecreaseButton = before, IncreaseButton = after, Thumb = thumb,
        };
        track.Bind(Track.MinimumProperty, new TemplateBinding { Property = MinimumProperty });
        track.Bind(Track.MaximumProperty, new TemplateBinding { Property = MaximumProperty });
        track.Bind(Track.ValueProperty, new TemplateBinding { Property = ValueProperty, Mode = BindingMode.TwoWay });
        var plate = new Border
        {
            Name = "PART_TrackPlate", Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(7), Child = track,
        };
        foreach (var control in new Control[] { plate, track, thumb, before, after })
            scope.Register(control.Name!, control);
        return plate;
    }

    private void UpdateTrack()
    {
        if (_track is not { } track) return;
        track.Orientation = Orientation;
        track.IsDirectionReversed = IsVertical;
        double range = Maximum - Minimum;
        double viewport = Math.Max(0, double.IsFinite(ViewportSize) ? ViewportSize : 0);
        // Match the web size bounds but let the native Track do layout and dragging.
        double ratio = range > 0 ? Math.Clamp(viewport / (viewport + range), .08, .95) : 1;
        track.ViewportSize = range == 0 ? viewport : range * ratio / (1 - ratio);
        track.InvalidateArrange();
    }

    private void UpdateMotion()
    {
        var ease = new SplineEasing(0, 0, .58, 1);
        if (_plate is { } plate)
            plate.Transitions = ReduceMotion ? null : new Transitions
            {
                new BrushTransition { Property = Border.BackgroundProperty, Duration = TimeSpan.FromMilliseconds(167), Easing = ease },
            };
        if (_scale is { } scale)
            scale.Transitions = ReduceMotion ? null : new Transitions
            {
                new DoubleTransition { Property = ScaleTransform.ScaleXProperty, Duration = TimeSpan.FromMilliseconds(167), Easing = ease },
                new DoubleTransition { Property = ScaleTransform.ScaleYProperty, Duration = TimeSpan.FromMilliseconds(167), Easing = ease },
            };
    }

    private void UpdateChrome()
    {
        bool hovered = IsEffectivelyEnabled && IsPointerOver;
        bool expanded = IsEffectivelyEnabled && (hovered || IsFocused || IsExpanded);
        if (_plate is { } plate)
            plate.Background = hovered ? Paint("SubtleFillColorSecondaryBrush", "#09000000", "#0FFFFFFF") : Background ?? Brushes.Transparent;
        if (_capsule is { } capsule)
        {
            capsule.Width = IsVertical ? 6 : double.NaN;
            capsule.Height = IsVertical ? double.NaN : 6;
            capsule.HorizontalAlignment = IsVertical ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
            capsule.VerticalAlignment = IsVertical ? VerticalAlignment.Stretch : VerticalAlignment.Center;
            capsule.Background = Foreground ?? (IsEffectivelyEnabled
                ? Paint("TextFillColorSecondaryBrush", "#9E000000", "#C5FFFFFF")
                : Paint("TextFillColorDisabledBrush", "#5C000000", "#5DFFFFFF"));
        }
        if (_scale is { } scale)
        {
            scale.ScaleX = IsVertical && !expanded ? .4 : 1;
            scale.ScaleY = !IsVertical && !expanded ? .4 : 1;
        }
    }

    private IBrush Paint(string resource, string light, string dark)
    {
        var theme = ActualThemeVariant;
        if (this.TryFindResource(resource, theme, out var value) && value is IBrush brush)
            return brush;
        return Brush.Parse(theme == ThemeVariant.Dark || theme?.InheritVariant == ThemeVariant.Dark ? dark : light);
    }

    private readonly record struct LocalRange(double Minimum, double Maximum, double Viewport, double Value);
}
