using System;
using System.Diagnostics;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using GlyphPath = global::Avalonia.Controls.Shapes.Path;
using NativeCheckBox = global::Avalonia.Controls.CheckBox;

namespace AwA.FluentUI.Avalonia;

/// <summary>Avalonia's native check box with the three-state AwA plate and AnimatedAccept vector.</summary>
public sealed class CheckBox : NativeCheckBox
{
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<CheckBox, bool>(nameof(ReduceMotion));
    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<CheckBox, bool>(nameof(IsReadOnly));

    private static readonly IControlTemplate AwATemplate = new FuncControlTemplate((owner, scope) =>
    {
        var chrome = new CheckChrome((CheckBox)owner) { Name = "PART_AwACheckBoxRoot" };
        scope.Register("PART_AwACheckBoxRoot", chrome);
        scope.Register("PART_AwACheckBoxPlate", chrome.Plate);
        scope.Register("PART_AwACheckBoxGlyph", chrome.Glyph);
        scope.Register("PART_ContentPresenter", chrome.Presenter);
        return chrome;
    });

    private static readonly ITemplate<Control> FocusTemplate =
        new FuncTemplate<Control>(() => new CheckBoxFocusRing());

    private CheckChrome? _chrome;

    static CheckBox()
    {
        TemplateProperty.OverrideDefaultValue<CheckBox>(AwATemplate);
        MinHeightProperty.OverrideDefaultValue<CheckBox>(32);
        MinWidthProperty.OverrideDefaultValue<CheckBox>(120);
        FontSizeProperty.OverrideDefaultValue<CheckBox>(14);
        HorizontalAlignmentProperty.OverrideDefaultValue<CheckBox>(HorizontalAlignment.Left);
        HorizontalContentAlignmentProperty.OverrideDefaultValue<CheckBox>(HorizontalAlignment.Left);
        VerticalContentAlignmentProperty.OverrideDefaultValue<CheckBox>(VerticalAlignment.Center);
    }

    public CheckBox()
    {
        Classes.Add("aw-fluent-check-box");
        SetValue(FocusAdornerProperty, FocusTemplate, BindingPriority.Style);
        ActualThemeVariantChanged += (_, _) => _chrome?.Refresh();
        ResourcesChanged += (_, _) => _chrome?.Refresh();
    }

    public CheckBox(object? content, bool? isChecked = false) : this() => (Content, IsChecked) = (content, isChecked);

    /// <summary>Shows the settled vector immediately, while retaining all three native states.</summary>
    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }
    /// <summary>Allows a bound value to change, but prevents input from toggling it.</summary>
    public bool IsReadOnly { get => GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _chrome = e.NameScope.Find("PART_AwACheckBoxRoot") as CheckChrome;
        _chrome?.Refresh();
    }

    protected override void OnClick()
    {
        if (!IsReadOnly)
            base.OnClick();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsCheckedProperty || change.Property == IsPressedProperty ||
            change.Property == IsPointerOverProperty || change.Property == IsEffectivelyEnabledProperty ||
            change.Property == ReduceMotionProperty || change.Property == IsReadOnlyProperty ||
            change.Property == BackgroundProperty || change.Property == ForegroundProperty ||
            change.Property == PaddingProperty || change.Property == HorizontalContentAlignmentProperty ||
            change.Property == VerticalContentAlignmentProperty)
            _chrome?.Refresh();
    }

    private sealed class CheckChrome : Grid
    {
        private readonly CheckBox _owner;
        private bool? _previousState;
        private bool _initialized;
        private int _generation;
        private bool _reversing;
        private GlyphMotion? _motion;

        public CheckChrome(CheckBox owner)
        {
            _owner = owner;
            ColumnDefinitions = new ColumnDefinitions("20,8,*");
            var symbol = new Grid
            {
                Width = 20, Height = 20, HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false,
            };
            Plate = new Border
            {
                Name = "PART_AwACheckBoxPlate", BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4), BackgroundSizing = BackgroundSizing.InnerBorderEdge,
            };
            Glyph = new GlyphPath
            {
                Name = "PART_AwACheckBoxGlyph", Stretch = Stretch.None,
                StrokeThickness = AcceptFrames.StrokeWidth, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
            };
            symbol.Children.Add(Plate);
            symbol.Children.Add(Glyph);

            Presenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                RecognizesAccessKey = true,
                [!ContentPresenter.ContentProperty] = owner[!ContentProperty],
                [!ContentPresenter.ContentTemplateProperty] = owner[!ContentTemplateProperty],
            };
            SetColumn(Presenter, 2);
            Children.Add(symbol);
            Children.Add(Presenter);
        }

        public Border Plate { get; }
        public GlyphPath Glyph { get; }
        public ContentPresenter Presenter { get; }

        public void Refresh()
        {
            bool? next = _owner.IsChecked;
            var canAnimate = !_owner.ReduceMotion && _owner.IsEffectivelyEnabled && _owner.IsEffectivelyVisible &&
                TopLevel.GetTopLevel(this) is not null;

            if (!_initialized || next != _previousState)
            {
                var old = _previousState;
                ++_generation;
                _motion = null;
                if (_initialized && canAnimate && old.HasValue && next.HasValue)
                    StartMotion(next.Value);
                else
                    SetSettled(next);

                _previousState = next;
                _initialized = true;
            }
            else if (_motion is not null && !canAnimate)
            {
                ++_generation;
                _motion = null;
                SetSettled(next);
            }

            RefreshPalette(next);
        }

        private void RefreshPalette(bool? state)
        {
            var dark = _owner.ActualThemeVariant == ThemeVariant.Dark;
            var colors = dark ? Dark : Light;
            var selected = state != false;
            var active = _owner.IsEffectivelyEnabled;
            var pressed = active && !_owner.IsReadOnly && _owner.IsPressed;
            var hovered = active && _owner.IsPointerOver && !pressed;
            var accent = AccentFor(_owner, dark);
            var fill = selected
                ? !active ? colors.SelectedDisabled : pressed ? Alpha(accent, 204) : hovered ? Alpha(accent, 230) : accent
                : !active ? default : pressed ? colors.EmptyPressed : hovered ? colors.EmptyHovered : colors.Empty;
            var stroke = selected
                ? active ? fill : colors.StrokeDisabled
                : !active || pressed ? colors.StrokeDisabled : colors.Stroke;
            var ink = !active ? colors.InkDisabled : selected && pressed ? colors.InkPressed : colors.Ink;

            Plate.Background = WithColor(Plate.Background, fill);
            Plate.BorderBrush = WithColor(Plate.BorderBrush, stroke);
            Glyph.Stroke = WithColor(Glyph.Stroke, ink);
            Glyph.IsVisible = selected || _reversing;
            var label = active ? colors.Label : colors.LabelDisabled;
            Presenter.Foreground = (_owner.IsSet(ForegroundProperty) ? _owner.Foreground : null) ?? WithColor(Presenter.Foreground, label);
            Presenter.HorizontalContentAlignment = _owner.HorizontalContentAlignment;
            Presenter.VerticalContentAlignment = _owner.VerticalContentAlignment;
            Presenter.Padding = _owner.Padding;
            Background = _owner.Background ?? Brushes.Transparent;
        }

        private void StartMotion(bool checking)
        {
            var top = TopLevel.GetTopLevel(this)!;
            var frames = checking ? AcceptFrames.Checking : AcceptFrames.Unchecking;
            var lead = checking ? 40d : 0d;
            var generation = _generation;
            _reversing = !checking;
            Glyph.Data = frames[0];
            var motion = new GlyphMotion(Stopwatch.GetTimestamp(), lead, frames);
            _motion = motion;

            top.RequestAnimationFrame(Step);
            void Step(TimeSpan _)
            {
                if (_generation != generation || !ReferenceEquals(_owner._chrome, this))
                    return;
                if (TopLevel.GetTopLevel(this) != top || !IsEffectivelyVisible ||
                    !_owner.IsEffectivelyEnabled || _owner.ReduceMotion)
                {
                    _motion = null;
                    SetSettled(_owner.IsChecked);
                    RefreshPalette(_owner.IsChecked);
                    return;
                }
                var frame = motion.Sample();
                if (!ReferenceEquals(Glyph.Data, frames[frame]))
                    Glyph.Data = frames[frame];
                if (frame == frames.Length - 1)
                {
                    _motion = null;
                    SetSettled(_owner.IsChecked);
                    RefreshPalette(_owner.IsChecked);
                    return;
                }
                top.RequestAnimationFrame(Step);
            }
        }

        private void SetSettled(bool? state)
        {
            _reversing = false;
            Glyph.Data = state switch { true => AcceptFrames.Checking[^1], false => null, _ => AcceptFrames.Mixed };
        }

        private sealed record GlyphMotion(long Started, double LeadMilliseconds, Geometry?[] Frames)
        {
            public int Sample()
            {
                var milliseconds = Math.Max(0, Stopwatch.GetElapsedTime(Started).TotalMilliseconds - LeadMilliseconds);
                return Math.Clamp((int)Math.Round(milliseconds * .060), 0, Frames.Length - 1);
            }
        }
    }

    private static class AcceptFrames
    {
        // Sample values come from the local AwA AnimatedAcceptVisualSource.gz:
        // 60 Hz NormalOffToNormalOn frames 15–34, NormalOnToNormalOff frames 0–4,
        // NormalIndeterminate 155. Normalize the upstream pathLength=1 dash into a real
        // partial path, retaining the exact source endpoints and transformed width.
        internal const double StrokeWidth = 4 * .7 * 1.0499999 * 20 / 48;
        private static readonly Point A = PointOf(-15.1719999, .016, 23, 1);
        private static readonly Point B = PointOf(-5, 10.1879997, 23, 1);
        private static readonly Point C = PointOf(15.3369999, -10.3369999, 23, 1);
        private static readonly double Short = Distance(A, B);
        private static readonly double Total = Short + Distance(B, C);

        private static readonly double[] RevealEnd =
        [
            0, .0034228, .0156722, .0416242, .0918879, .1962168, .4255481, .6318631,
            .7450085, .8171537, .8677518, .9049668, .932973, .9542022, .9702033,
            .9820282, .9904268, .9959545, .9990351, 1,
        ];

        internal static readonly Geometry?[] Checking = RevealEnd.Select(to => Trim(0, to)).ToArray();
        internal static readonly Geometry?[] Unchecking =
            new double[] { 0, .25, .5, .75, 1 }.Select(from => Trim(from, 1)).ToArray();
        internal static readonly Geometry Mixed = Line(
            PointOf(-11.75, -.125, 24, 0), null, PointOf(11.875, -.125, 24, 0));

        private static Point PointOf(double x, double y, double translateY, double margin) =>
            new((24 + .7 * 1.0499999 * x) * 20 / 48,
                (24 + 1.0499999 * (translateY + .7 * y - 24)) * 20 / 48 + margin);

        private static Geometry? Trim(double start, double end)
        {
            if (end <= start)
                return null;
            var from = start * Total;
            var to = end * Total;
            return Line(At(from), from < Short && to > Short ? B : null, At(to));
        }

        private static Point At(double length) => length <= Short
            ? Lerp(A, B, length / Short)
            : Lerp(B, C, (length - Short) / (Total - Short));

        private static double Distance(Point a, Point b)
        {
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private static Point Lerp(Point a, Point b, double t) =>
            new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

        private static Geometry Line(Point first, Point? corner, Point last)
        {
            var geometry = new StreamGeometry();
            using var path = geometry.Open();
            path.BeginFigure(first, false);
            if (corner is { } bend)
                path.LineTo(bend);
            path.LineTo(last);
            path.EndFigure(false);
            return geometry;
        }
    }

    private sealed class CheckBoxFocusRing : Control
    {
        public CheckBoxFocusRing()
        {
            Name = "PART_AwACheckBoxFocusRing";
            IsHitTestVisible = false;
            AdornerLayer.SetIsClipEnabled(this, false);
        }

        public override void Render(DrawingContext context)
        {
            if (AdornerLayer.GetAdornedElement(this) is not Control owner)
                return;
            var outer = owner.ActualThemeVariant == ThemeVariant.Dark ? Colors.White : Rgba(0x000000E4);
            context.DrawRectangle(null, new Pen(BrushOf(outer), 2), new Rect(Bounds.Size).Inflate(3), 5, 5);
        }
    }

    private sealed record Palette(Color Empty, Color EmptyHovered, Color EmptyPressed, Color Stroke, Color StrokeDisabled,
        Color SelectedDisabled, Color Ink, Color InkPressed, Color InkDisabled, Color Label, Color LabelDisabled);

    private static readonly Palette Light = new(
        Rgba(0x00000006), Rgba(0x0000000F), Rgba(0x00000018), Rgba(0x00000072), Rgba(0x00000037),
        Rgba(0x00000037), Rgba(0xFFFFFFFF), Rgba(0xFFFFFFB3), Rgba(0xFFFFFFFF), Rgba(0x000000E4), Rgba(0x0000005C));

    private static readonly Palette Dark = new(
        Rgba(0x00000019), Rgba(0xFFFFFF0B), Rgba(0xFFFFFF12), Rgba(0xFFFFFF8B), Rgba(0xFFFFFF28),
        Rgba(0xFFFFFF28), Rgba(0x000000FF), Rgba(0x00000080), Rgba(0xFFFFFF87), Rgba(0xFFFFFFFF), Rgba(0xFFFFFF5D));

    private static Color AccentFor(CheckBox owner, bool dark)
    {
        if (owner.TryFindResource("AwA.CheckBoxAccentColor", owner.ActualThemeVariant, out var token))
        {
            if (token is Color color) return color;
            if (token is ISolidColorBrush brush) return brush.Color;
        }
        if (owner.TryFindResource("SystemAccentColor", owner.ActualThemeVariant, out var system) && system is Color source)
        {
            var mix = dark ? .60 : .86;
            var into = dark ? 255 : 0;
            byte Channel(byte key) => (byte)Math.Round(key * mix + into * (1 - mix));
            return Color.FromRgb(Channel(source.R), Channel(source.G), Channel(source.B));
        }
        return dark ? Color.FromRgb(102, 174, 229) : Color.FromRgb(0, 103, 192);
    }

    private static Color Rgba(uint color) => Color.FromArgb((byte)color, (byte)(color >> 24), (byte)(color >> 16), (byte)(color >> 8));
    private static Color Alpha(Color color, byte alpha) => Color.FromArgb(alpha, color.R, color.G, color.B);
    private static IBrush BrushOf(Color color) => new ImmutableSolidColorBrush(color);
    private static IBrush WithColor(IBrush? old, Color color) =>
        old is ISolidColorBrush solid && solid.Color == color ? old : BrushOf(color);
}
