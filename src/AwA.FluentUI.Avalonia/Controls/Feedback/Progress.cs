using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Automation.Peers;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia;

/// <summary>Native Avalonia range and animation lifecycle shared by the progress visuals.</summary>
public abstract class ProgressIndicator : RangeBase
{
    public static readonly StyledProperty<bool> IsIndeterminateProperty =
        AvaloniaProperty.Register<ProgressIndicator, bool>(nameof(IsIndeterminate));
    public static readonly StyledProperty<bool> AnimateProperty =
        AvaloniaProperty.Register<ProgressIndicator, bool>(nameof(Animate), true);
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<ProgressIndicator, bool>(nameof(ReduceMotion));

    private static readonly IBrush LightAccent = new SolidColorBrush(Color.Parse("#0067C0"));
    private static readonly IBrush DarkAccent = new SolidColorBrush(Color.Parse("#4CC2FF"));
    private TopLevel? _topLevel;
    private bool _pending;
    private int _attachmentGeneration;
    private long _startedAt;

    protected ProgressIndicator()
    {
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    public bool IsIndeterminate { get => GetValue(IsIndeterminateProperty); set => SetValue(IsIndeterminateProperty, value); }
    public bool Animate { get => GetValue(AnimateProperty); set => SetValue(AnimateProperty, value); }

    /// <summary>Use a stable indication instead of continuous movement; bind this to the application's motion preference.</summary>
    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }

    protected bool DarkTheme => ActualThemeVariant == ThemeVariant.Dark;
    protected IBrush AccentBrush => Foreground ?? (DarkTheme ? DarkAccent : LightAccent);

    protected double Fraction
    {
        get
        {
            if (Maximum <= Minimum) return 1;
            // A valid finite RangeBase interval may still overflow when its endpoints have opposite signs.
            double scale = Math.Max(Math.Abs(Minimum), Math.Abs(Maximum));
            if (scale <= 0) return 0;
            var range = Maximum - Minimum;
            var fraction = double.IsFinite(range)
                ? (Value - Minimum) / range
                : (Value / scale - Minimum / scale) / (Maximum / scale - Minimum / scale);
            return Math.Clamp(fraction, 0, 1);
        }
    }

    protected virtual bool VisualIsActive => true;
    protected virtual bool MotionIsAllowed => true;
    protected bool IsMoving => _topLevel is not null && IsEffectivelyVisible && IsIndeterminate &&
                               VisualIsActive && MotionIsAllowed && Animate && !ReduceMotion;
    protected double Seconds => _startedAt == 0 ? 0 : Stopwatch.GetElapsedTime(_startedAt).TotalSeconds;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        RefreshMotion();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _topLevel = null;
        _startedAt = 0;
        _pending = false;
        _attachmentGeneration++;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsIndeterminateProperty || change.Property == AnimateProperty ||
            change.Property == ReduceMotionProperty || change.Property == IsVisibleProperty)
            RefreshMotion();
        else if (change.Property == ValueProperty || change.Property == MinimumProperty ||
                 change.Property == MaximumProperty || change.Property == ForegroundProperty ||
                 change.Property == BackgroundProperty || change.Property == CornerRadiusProperty)
            InvalidateVisual();
    }

    protected void RefreshMotion()
    {
        if (!IsMoving)
        {
            _startedAt = 0;
        }
        else
        {
            if (_startedAt == 0)
                _startedAt = Stopwatch.GetTimestamp();
            QueueFrame();
        }

        InvalidateVisual();
    }

    protected void EnsureMotionFrame()
    {
        if (!IsMoving) return;
        if (_startedAt == 0) _startedAt = Stopwatch.GetTimestamp();
        QueueFrame();
    }

    private void QueueFrame()
    {
        if (_pending || !IsMoving || _topLevel is not { } topLevel)
            return;

        _pending = true;
        int generation = _attachmentGeneration;
        topLevel.RequestAnimationFrame(_ =>
        {
            if (generation != _attachmentGeneration) return;

            _pending = false;
            if (!IsMoving) { _startedAt = 0; return; }

            InvalidateVisual();
            QueueFrame();
        });
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ProgressBarAutomationPeer(this);
}

/// <summary>A native Avalonia progress bar with Fluent range, busy, pause and error states.</summary>
public sealed class ProgressBar : ProgressIndicator
{
    public static readonly StyledProperty<bool> ShowPausedProperty =
        AvaloniaProperty.Register<ProgressBar, bool>(nameof(ShowPaused));
    public static readonly StyledProperty<bool> ShowErrorProperty =
        AvaloniaProperty.Register<ProgressBar, bool>(nameof(ShowError));

    private static readonly IBrush LightTrack = new SolidColorBrush(Color.Parse("#868686"));
    private static readonly IBrush DarkTrack = new SolidColorBrush(Color.Parse("#A3A3A3"));
    private static readonly IBrush LightPause = new SolidColorBrush(Color.Parse("#9D5D00"));
    private static readonly IBrush DarkPause = new SolidColorBrush(Color.Parse("#FCE100"));
    private static readonly IBrush LightError = new SolidColorBrush(Color.Parse("#C42B1C"));
    private static readonly IBrush DarkError = new SolidColorBrush(Color.Parse("#FF99A4"));

    static ProgressBar()
    {
        HeightProperty.OverrideDefaultValue<ProgressBar>(3);
        CornerRadiusProperty.OverrideDefaultValue<ProgressBar>(new CornerRadius(2));
        VerticalAlignmentProperty.OverrideDefaultValue<ProgressBar>(VerticalAlignment.Center);
    }

    public bool ShowPaused { get => GetValue(ShowPausedProperty); set => SetValue(ShowPausedProperty, value); }
    public bool ShowError { get => GetValue(ShowErrorProperty); set => SetValue(ShowErrorProperty, value); }

    protected override bool MotionIsAllowed => !ShowPaused && !ShowError;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ShowPausedProperty || change.Property == ShowErrorProperty)
            RefreshMotion();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        EnsureMotionFrame();
        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width <= 0 || height <= 0) return;

        var fill = ShowError ? (DarkTheme ? DarkError : LightError)
            : ShowPaused ? (DarkTheme ? DarkPause : LightPause)
            : AccentBrush;
        var direction = FlowDirection == FlowDirection.RightToLeft;
        var radius = Math.Clamp(CornerRadius.TopLeft, 0, height / 2);
        using var clip = context.PushClip(new Rect(0, 0, width, height));

        if (!IsIndeterminate)
        {
            context.DrawRectangle(Background ?? (DarkTheme ? DarkTrack : LightTrack), null,
                new Rect(0, 0, width, height), radius, radius);
            Segment(0, Fraction);
        }
        else if (!IsMoving)
        {
            Segment(.19, .81);
        }
        else
        {
            var p = (Seconds % 1.8) / 1.8;
            Segment(-.35 + 1.65 * p, -.12 + 1.68 * p);
            var q = (p + .52) % 1;
            Segment(-.53 + 1.76 * q, -.40 + 1.78 * q);
        }

        void Segment(double start, double end)
        {
            if (direction) (start, end) = (1 - end, 1 - start);
            var length = (end - start) * width;
            if (length <= 0) return;
            var corner = Math.Min(radius, length / 2);
            context.DrawRectangle(fill, null, new Rect(width * start, 0, length, height), corner, corner);
        }
    }
}

/// <summary>A native Avalonia circular progress visual with busy and range modes.</summary>
public sealed class ProgressRing : ProgressIndicator
{
    public static readonly StyledProperty<bool> IsActiveProperty =
        AvaloniaProperty.Register<ProgressRing, bool>(nameof(IsActive), true);
    public static readonly StyledProperty<double> DiameterProperty =
        AvaloniaProperty.Register<ProgressRing, double>(nameof(Diameter), 32,
            validate: diameter => double.IsFinite(diameter) && diameter > 0);

    private static readonly IBrush LightTrack = new SolidColorBrush(Color.Parse("#25000000"));
    private static readonly IBrush DarkTrack = new SolidColorBrush(Color.Parse("#39FFFFFF"));

    static ProgressRing() => IsIndeterminateProperty.OverrideDefaultValue<ProgressRing>(true);

    public bool IsActive { get => GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }
    public double Diameter { get => GetValue(DiameterProperty); set => SetValue(DiameterProperty, value); }

    protected override bool VisualIsActive => IsActive;

    protected override Size MeasureOverride(Size availableSize) =>
        new(Math.Min(Diameter, availableSize.Width), Math.Min(Diameter, availableSize.Height));

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsActiveProperty)
            RefreshMotion();
        else if (change.Property == DiameterProperty)
        {
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        EnsureMotionFrame();
        if (!IsActive) return;

        double diameter = Math.Min(Diameter, Math.Min(Bounds.Width, Bounds.Height));
        if (diameter <= 0) return;

        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        double stroke = Math.Min(diameter * .5, Math.Max(1, diameter * .0925));
        double radius = (diameter - stroke) / 2;
        var pen = new Pen(AccentBrush, stroke, lineCap: PenLineCap.Round);
        if (!IsIndeterminate)
        {
            context.DrawEllipse(null, new Pen(Background ?? (DarkTheme ? DarkTrack : LightTrack), stroke),
                center, radius, radius);
            DrawArc(-90, 360 * Fraction);
        }
        else if (!IsMoving)
        {
            DrawArc(-90, 98);
        }
        else
        {
            var cycle = (Seconds % (125.0 / 60)) / (125.0 / 60);
            var sweep = 34 + 230 * (.5 - .5 * Math.Cos(2 * Math.PI * cycle));
            DrawArc(-90 + 360 * cycle, sweep);
        }

        void DrawArc(double start, double sweep)
        {
            if (sweep <= 0) return;
            if (sweep >= 359.999)
            {
                context.DrawEllipse(null, pen, center, radius, radius);
                return;
            }

            var geometry = new StreamGeometry();
            using (var stream = geometry.Open())
            {
                stream.BeginFigure(PointAt(start), false);
                stream.ArcTo(PointAt(start + sweep), new Size(radius, radius), 0,
                    sweep > 180, SweepDirection.Clockwise);
                stream.EndFigure(false);
            }

            context.DrawGeometry(null, pen, geometry);
        }

        Point PointAt(double degrees)
        {
            var angle = degrees * Math.PI / 180;
            return new Point(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));
        }
    }
}

