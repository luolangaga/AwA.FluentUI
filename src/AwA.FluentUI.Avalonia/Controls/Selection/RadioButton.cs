using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using NativeRadioButton = global::Avalonia.Controls.RadioButton;

namespace AwA.FluentUI.Avalonia;

/// <summary>Avalonia's retained radio button with the AwA outer plate, checked dot and press preview.</summary>
public sealed class RadioButton : NativeRadioButton
{
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<RadioButton, bool>(nameof(ReduceMotion));

    private static readonly IControlTemplate AwATemplate = new FuncControlTemplate((owner, scope) =>
    {
        var chrome = new RadioChrome((RadioButton)owner) { Name = "PART_AwARadioRoot" };
        scope.Register("PART_AwARadioRoot", chrome);
        scope.Register("PART_AwARadioPlate", chrome.Plate);
        scope.Register("PART_AwARadioDot", chrome.Dot);
        scope.Register("PART_AwARadioPressPreview", chrome.Preview);
        scope.Register("PART_ContentPresenter", chrome.Presenter);
        return chrome;
    });

    private static readonly ITemplate<Control> FocusTemplate = new FuncTemplate<Control>(() => new RadioFocusRing());
    private RadioChrome? _chrome;

    static RadioButton()
    {
        TemplateProperty.OverrideDefaultValue<RadioButton>(AwATemplate);
        MinHeightProperty.OverrideDefaultValue<RadioButton>(32);
        MinWidthProperty.OverrideDefaultValue<RadioButton>(120);
        FontSizeProperty.OverrideDefaultValue<RadioButton>(14);
        HorizontalAlignmentProperty.OverrideDefaultValue<RadioButton>(HorizontalAlignment.Left);
        HorizontalContentAlignmentProperty.OverrideDefaultValue<RadioButton>(HorizontalAlignment.Left);
        VerticalContentAlignmentProperty.OverrideDefaultValue<RadioButton>(VerticalAlignment.Center);
    }

    public RadioButton()
    {
        Classes.Add("aw-fluent-radio-button");
        SetValue(FocusAdornerProperty, FocusTemplate, BindingPriority.Style);
        ActualThemeVariantChanged += (_, _) => _chrome?.Refresh();
        ResourcesChanged += (_, _) => _chrome?.Refresh();
    }

    public RadioButton(object? content, string? groupName = null, bool isChecked = false) : this()
    {
        Content = content;
        if (groupName is not null)
            GroupName = groupName;
        IsChecked = isChecked;
    }

    /// <summary>Paint the final dot and press preview immediately; native selection is unchanged.</summary>
    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _chrome = e.NameScope.Find("PART_AwARadioRoot") as RadioChrome;
        _chrome?.Refresh();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsCheckedProperty || change.Property == IsPressedProperty ||
            change.Property == IsEffectivelyEnabledProperty || change.Property == IsPointerOverProperty ||
            change.Property == ReduceMotionProperty || change.Property == BackgroundProperty ||
            change.Property == ForegroundProperty || change.Property == PaddingProperty ||
            change.Property == HorizontalContentAlignmentProperty || change.Property == VerticalContentAlignmentProperty)
            _chrome?.Refresh();
    }

    private sealed class RadioChrome : Grid
    {
        private static readonly TimeSpan SizeDuration = TimeSpan.FromMilliseconds(167);
        private static readonly TimeSpan AlphaDuration = TimeSpan.FromMilliseconds(83);

        private readonly RadioButton _owner;
        private readonly Transitions _selectedMotion = new()
        {
            SizeTransition(WidthProperty), SizeTransition(HeightProperty),
            new DoubleTransition { Property = OpacityProperty, Duration = AlphaDuration, Easing = new LinearEasing() },
        };
        private readonly Transitions _previewMotion = new()
        {
            SizeTransition(WidthProperty), SizeTransition(HeightProperty),
        };

        private bool _initialized;

        public RadioChrome(RadioButton owner)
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
                Name = "PART_AwARadioPlate", BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10), BackgroundSizing = BackgroundSizing.InnerBorderEdge,
            };
            Dot = CreateDot("PART_AwARadioDot", 0);
            Preview = CreateDot("PART_AwARadioPressPreview", 4);
            Preview.IsVisible = false;
            symbol.Children.Add(Plate);
            symbol.Children.Add(Preview);
            symbol.Children.Add(Dot);
            Presenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter", RecognizesAccessKey = true,
                [!ContentPresenter.ContentProperty] = owner[!ContentProperty],
                [!ContentPresenter.ContentTemplateProperty] = owner[!ContentTemplateProperty],
            };
            SetColumn(Presenter, 2);
            Children.Add(symbol);
            Children.Add(Presenter);
        }

        public Border Plate { get; }
        public Border Dot { get; }
        public Border Preview { get; }
        public ContentPresenter Presenter { get; }

        public void Refresh()
        {
            var selected = _owner.IsChecked == true;
            var active = _owner.IsEffectivelyEnabled;
            var pressed = active && _owner.IsPressed;
            var hovered = active && !pressed && _owner.IsPointerOver;
            var motion = !_owner.ReduceMotion && _initialized;
            var dark = _owner.ActualThemeVariant == ThemeVariant.Dark;
            var colors = dark ? Dark : Light;
            var accent = AccentFor(_owner, dark);
            var fill = selected
                ? !active ? colors.SelectedDisabled : pressed ? Alpha(accent, 204) : hovered ? Alpha(accent, 230) : accent
                : !active ? default : pressed ? colors.OffPressed : hovered ? colors.OffHovered : colors.Off;
            var stroke = selected
                ? fill
                : !active || pressed ? colors.OffStrokeDisabled : colors.OffStroke;

            // The plate itself switches brushes without a color animation in the AwA source.
            Plate.Background = WithColor(Plate.Background, fill);
            Plate.BorderBrush = WithColor(Plate.BorderBrush, stroke);
            Dot.Background = WithColor(Dot.Background, colors.Ink);
            Preview.Background = WithColor(Preview.Background, colors.Ink);
            Presenter.Foreground = (_owner.IsSet(ForegroundProperty) ? _owner.Foreground : null) ??
                WithColor(Presenter.Foreground, active ? colors.Label : colors.LabelDisabled);
            Presenter.HorizontalContentAlignment = _owner.HorizontalContentAlignment;
            Presenter.VerticalContentAlignment = _owner.VerticalContentAlignment;
            Presenter.Padding = _owner.Padding;
            Background = _owner.Background ?? Brushes.Transparent;

            // Advancing the indicator never writes IsChecked. Avalonia owns native
            // capture, GroupName selection, Space and the SelectionItem provider.
            var diameter = !selected ? 0 : !active || hovered ? 14 : pressed ? 10 : 12;
            Dot.Transitions = motion ? _selectedMotion : null;
            Dot.Width = Dot.Height = diameter;
            Dot.Opacity = selected ? 1 : 0;

            var preview = pressed && !selected;
            Preview.Transitions = motion && preview ? _previewMotion : null;
            Preview.IsVisible = preview;
            Preview.Width = Preview.Height = preview ? 10 : 4;

            if (!_initialized)
            {
                _initialized = true;
                if (!_owner.ReduceMotion)
                    Dot.Transitions = _selectedMotion;
            }
        }

        private static Border CreateDot(string name, double diameter) => new()
        {
            Name = name, Width = diameter, Height = diameter, Opacity = name == "PART_AwARadioDot" ? 0 : 1,
            CornerRadius = new CornerRadius(10),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };

        private static DoubleTransition SizeTransition(AvaloniaProperty property) => new()
        {
            Property = property, Duration = SizeDuration, Easing = new SplineEasing(0, 0, 0, 1),
        };
    }

    private sealed class RadioFocusRing : Control
    {
        public RadioFocusRing()
        {
            Name = "PART_AwARadioFocusRing";
            IsHitTestVisible = false;
            AdornerLayer.SetIsClipEnabled(this, false);
        }

        public override void Render(DrawingContext context)
        {
            if (AdornerLayer.GetAdornedElement(this) is not Control owner)
                return;
            var color = owner.ActualThemeVariant == ThemeVariant.Dark ? Colors.White : Rgba(0x000000E4);
            context.DrawRectangle(null, new Pen(BrushOf(color), 2), new Rect(Bounds.Size).Inflate(3), 5, 5);
        }
    }

    private sealed record Palette(Color Off, Color OffHovered, Color OffPressed, Color OffStroke, Color OffStrokeDisabled,
        Color SelectedDisabled, Color Ink, Color Label, Color LabelDisabled);
    private static readonly Palette Light = new(
        Rgba(0x00000006), Rgba(0x0000000F), Rgba(0x00000018), Rgba(0x00000072), Rgba(0x00000037),
        Rgba(0x00000037), Rgba(0xFFFFFFFF), Rgba(0x000000E4), Rgba(0x0000005C));
    private static readonly Palette Dark = new(
        Rgba(0x00000019), Rgba(0xFFFFFF0B), Rgba(0xFFFFFF12), Rgba(0xFFFFFF8B), Rgba(0xFFFFFF28),
        Rgba(0xFFFFFF28), Rgba(0x000000FF), Rgba(0xFFFFFFFF), Rgba(0xFFFFFF5D));

    private static Color AccentFor(RadioButton owner, bool dark)
    {
        if (owner.TryFindResource("AwA.RadioButtonAccentColor", owner.ActualThemeVariant, out var token))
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
