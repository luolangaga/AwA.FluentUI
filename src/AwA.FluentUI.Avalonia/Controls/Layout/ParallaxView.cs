using System;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;

namespace AwA.FluentUI.Avalonia.Layout;

/// <summary>Moves one clipped layer at a configurable rate relative to a native ScrollViewer.</summary>
public sealed class ParallaxView : Control
{
    public static readonly StyledProperty<NativeScrollViewer?> SourceProperty =
        AvaloniaProperty.Register<ParallaxView, NativeScrollViewer?>(nameof(Source));
    public static readonly StyledProperty<Control?> ChildProperty =
        AvaloniaProperty.Register<ParallaxView, Control?>(nameof(Child));
    public static readonly StyledProperty<double> HorizontalShiftProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(HorizontalShift), validate: double.IsFinite);
    public static readonly StyledProperty<double> VerticalShiftProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(VerticalShift), validate: double.IsFinite);
    public static readonly StyledProperty<double> HorizontalSourceStartOffsetProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(HorizontalSourceStartOffset), validate: double.IsFinite);
    public static readonly StyledProperty<double> VerticalSourceStartOffsetProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(VerticalSourceStartOffset), validate: double.IsFinite);
    public static readonly StyledProperty<double?> HorizontalSourceEndOffsetProperty =
        AvaloniaProperty.Register<ParallaxView, double?>(nameof(HorizontalSourceEndOffset), validate: IsFiniteOrNull);
    public static readonly StyledProperty<double?> VerticalSourceEndOffsetProperty =
        AvaloniaProperty.Register<ParallaxView, double?>(nameof(VerticalSourceEndOffset), validate: IsFiniteOrNull);
    public static readonly StyledProperty<bool> IsHorizontalShiftClampedProperty =
        AvaloniaProperty.Register<ParallaxView, bool>(nameof(IsHorizontalShiftClamped), true);
    public static readonly StyledProperty<bool> IsVerticalShiftClampedProperty =
        AvaloniaProperty.Register<ParallaxView, bool>(nameof(IsVerticalShiftClamped), true);
    public static readonly StyledProperty<double> MaxHorizontalShiftRatioProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(MaxHorizontalShiftRatio), 1, validate: double.IsFinite);
    public static readonly StyledProperty<double> MaxVerticalShiftRatioProperty =
        AvaloniaProperty.Register<ParallaxView, double>(nameof(MaxVerticalShiftRatio), 1, validate: double.IsFinite);

    private readonly TranslateTransform _translation = new();
    private readonly Decorator _layer;
    private NativeScrollViewer? _observedSource;

    static ParallaxView()
    {
        ClipToBoundsProperty.OverrideDefaultValue<ParallaxView>(true);
        AffectsMeasure<ParallaxView>(ChildProperty, HorizontalShiftProperty, VerticalShiftProperty);
    }

    public ParallaxView()
    {
        // Keep Child's own transforms, input and bindings. Only this internal layer moves.
        _layer = new Decorator { RenderTransform = _translation };
        LogicalChildren.Add(_layer);
        VisualChildren.Add(_layer);
    }

    public ParallaxView(Control child) : this() => Child = child;

    /// <summary>The native scroll port providing current offsets and default source end offsets.</summary>
    public NativeScrollViewer? Source { get => GetValue(SourceProperty); set => SetValue(SourceProperty, value); }
    public Control? Child { get => GetValue(ChildProperty); set => SetValue(ChildProperty, value); }
    public double HorizontalShift { get => GetValue(HorizontalShiftProperty); set => SetValue(HorizontalShiftProperty, value); }
    public double VerticalShift { get => GetValue(VerticalShiftProperty); set => SetValue(VerticalShiftProperty, value); }
    public double HorizontalSourceStartOffset { get => GetValue(HorizontalSourceStartOffsetProperty); set => SetValue(HorizontalSourceStartOffsetProperty, value); }
    public double VerticalSourceStartOffset { get => GetValue(VerticalSourceStartOffsetProperty); set => SetValue(VerticalSourceStartOffsetProperty, value); }
    public double? HorizontalSourceEndOffset { get => GetValue(HorizontalSourceEndOffsetProperty); set => SetValue(HorizontalSourceEndOffsetProperty, value); }
    public double? VerticalSourceEndOffset { get => GetValue(VerticalSourceEndOffsetProperty); set => SetValue(VerticalSourceEndOffsetProperty, value); }
    public bool IsHorizontalShiftClamped { get => GetValue(IsHorizontalShiftClampedProperty); set => SetValue(IsHorizontalShiftClampedProperty, value); }
    public bool IsVerticalShiftClamped { get => GetValue(IsVerticalShiftClampedProperty); set => SetValue(IsVerticalShiftClampedProperty, value); }
    public double MaxHorizontalShiftRatio { get => GetValue(MaxHorizontalShiftRatioProperty); set => SetValue(MaxHorizontalShiftRatioProperty, value); }
    public double MaxVerticalShiftRatio { get => GetValue(MaxVerticalShiftRatioProperty); set => SetValue(MaxVerticalShiftRatioProperty, value); }

    protected override Size MeasureOverride(Size availableSize)
    {
        var reserve = new Size(Math.Abs(HorizontalShift), Math.Abs(VerticalShift));
        _layer.Measure(Expand(availableSize, reserve));
        return new Size(Math.Max(0, _layer.DesiredSize.Width - reserve.Width),
            Math.Max(0, _layer.DesiredSize.Height - reserve.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        _layer.Arrange(new Rect(Expand(finalSize, new Size(Math.Abs(HorizontalShift), Math.Abs(VerticalShift)))));
        return finalSize;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Observe(Source);
        UpdateTranslation();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Observe(null);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ChildProperty)
        {
            _layer.Child = Child;
        }
        else if (change.Property == SourceProperty)
        {
            if (this.IsAttachedToVisualTree()) Observe(Source);
            UpdateTranslation();
        }
        else if (change.Property == HorizontalShiftProperty || change.Property == VerticalShiftProperty ||
                 change.Property == HorizontalSourceStartOffsetProperty || change.Property == VerticalSourceStartOffsetProperty ||
                 change.Property == HorizontalSourceEndOffsetProperty || change.Property == VerticalSourceEndOffsetProperty ||
                 change.Property == IsHorizontalShiftClampedProperty || change.Property == IsVerticalShiftClampedProperty ||
                 change.Property == MaxHorizontalShiftRatioProperty || change.Property == MaxVerticalShiftRatioProperty)
        {
            UpdateTranslation();
        }
    }

    private void Observe(NativeScrollViewer? source)
    {
        if (ReferenceEquals(source, _observedSource)) return;
        if (_observedSource is not null) _observedSource.PropertyChanged -= OnSourcePropertyChanged;
        _observedSource = source;
        if (source is not null) source.PropertyChanged += OnSourcePropertyChanged;
    }

    private void OnSourcePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == NativeScrollViewer.OffsetProperty || e.Property == NativeScrollViewer.ExtentProperty ||
            e.Property == NativeScrollViewer.ViewportProperty)
            UpdateTranslation();
    }

    private void UpdateTranslation()
    {
        var offset = Source?.Offset ?? default;
        var max = Source?.ScrollBarMaximum ?? default;
        _translation.X = Shift(HorizontalShift, offset.X, HorizontalSourceStartOffset,
            HorizontalSourceEndOffset ?? max.X, IsHorizontalShiftClamped, MaxHorizontalShiftRatio);
        _translation.Y = Shift(VerticalShift, offset.Y, VerticalSourceStartOffset,
            VerticalSourceEndOffset ?? max.Y, IsVerticalShiftClamped, MaxVerticalShiftRatio);
    }

    private static bool IsFiniteOrNull(double? value) => value is null || double.IsFinite(value.Value);

    private static Size Expand(Size size, Size extra) => new(size.Width + extra.Width, size.Height + extra.Height);

    private static double Shift(double shift, double offset, double start, double end, bool clamp, double ratio)
    {
        if (end <= start || shift == 0 || ratio <= 0) return 0;
        var length = end - start;
        var progress = (offset - start) / length;
        if (clamp) progress = Math.Clamp(progress, 0, 1);
        var translation = -Math.Min(Math.Abs(shift), ratio * length) * (shift < 0 ? 1 - progress : progress);
        return double.IsFinite(translation) ? translation : 0;
    }
}
