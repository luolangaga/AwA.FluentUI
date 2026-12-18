using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// Avalonia rendering of AwA Input/Buttons.css and Theme/Brushes.css + Metrics.css.
/// Content and interaction still use Avalonia's native button controls.
/// </summary>
internal static class AwAButtonTheme
{
    internal static readonly IControlTemplate Template = new FuncControlTemplate((owner, scope) =>
    {
        var plate = new ButtonPlate((NativeButton)owner) { Name = "PART_AwAButtonPlate" };
        scope.Register("PART_AwAButtonPlate", plate);
        scope.Register("PART_ContentPresenter", plate.Presenter);
        return plate;
    });

    internal static readonly ITemplate<Control> FocusTemplate = new FuncTemplate<Control>(() =>
        new ButtonFocusRing { Name = "PART_AwAButtonFocusRing" });

    internal static bool AffectsChrome(AvaloniaProperty property) =>
        property == NativeButton.IsPressedProperty || property == InputElement.IsPointerOverProperty ||
        property == InputElement.IsEffectivelyEnabledProperty || property == TemplatedControl.BackgroundProperty ||
        property == TemplatedControl.ForegroundProperty || property == TemplatedControl.BorderBrushProperty ||
        property == TemplatedControl.BorderThicknessProperty || property == TemplatedControl.CornerRadiusProperty ||
        property == TemplatedControl.PaddingProperty || property == ContentControl.HorizontalContentAlignmentProperty ||
        property == ContentControl.VerticalContentAlignmentProperty;

    private static readonly IBrush Transparent = Brushes.Transparent;
    private static readonly Palette Light = new(
        Rgba(0xFFFFFFB3), Rgba(0xF9F9F980), Rgba(0xF9F9F94D), Rgba(0xF9F9F94D),
        Rgba(0x000000E4), Rgba(0x0000009E), Rgba(0x0000005C),
        Rgba(0x0000000F), Rgba(0x0000000F), Rgba(0x00000029),
        Rgba(0xFFFFFF14), Rgba(0x00000066),
        Rgba(0x00000009), Rgba(0x00000006),
        Rgba(0x00000037), Rgba(0xFFFFFFFF), Rgba(0xFFFFFFB3), Rgba(0xFFFFFFFF),
        Rgba(0xFFFFFFB3), Rgba(0x000000E4));

    private static readonly Palette Dark = new(
        Rgba(0xFFFFFF0F), Rgba(0xFFFFFF15), Rgba(0xFFFFFF08), Rgba(0xFFFFFF0B),
        Rgba(0xFFFFFFFF), Rgba(0xFFFFFFC5), Rgba(0xFFFFFF5D),
        Rgba(0xFFFFFF18), Rgba(0xFFFFFF12), Rgba(0xFFFFFF12),
        Rgba(0xFFFFFF14), Rgba(0x00000023),
        Rgba(0xFFFFFF0F), Rgba(0xFFFFFF0A),
        Rgba(0xFFFFFF28), Rgba(0x000000FF), Rgba(0x00000080), Rgba(0xFFFFFF87),
        Rgba(0x000000B3), Rgba(0xFFFFFFFF));

    // CSS uses #RRGGBBAA. Avalonia Color.FromArgb is #AARRGGBB.
    private static Color Rgba(uint color) => Color.FromArgb((byte)color, (byte)(color >> 24), (byte)(color >> 16), (byte)(color >> 8));
    private static IBrush BrushOf(Color color) => new ImmutableSolidColorBrush(color);
    private static Palette GetPalette(NativeButton button) => button.ActualThemeVariant == ThemeVariant.Dark ? Dark : Light;

    private static Color AccentFor(NativeButton button)
    {
        var theme = button.ActualThemeVariant;
        // The scoped key is the resolved AwA accent; normal Fluent/SystemAccentColor
        // remains the seed for the same light/dark mixes used by AwA's CSS token chain.
        if (button.TryFindResource("AwA.ButtonAccentColor", theme, out var accent) && TryColor(accent, out var styled))
            return styled;
        var source = button.TryFindResource("SystemAccentColor", theme, out var system) && TryColor(system, out var mapped)
            ? mapped : Color.FromRgb(0, 120, 212);
        var dark = theme == ThemeVariant.Dark;
        // The out-of-box Windows blue uses generated Dark1/Light2 shades, not
        // a linear blend. The host's explicit AwA.ButtonAccentColor still wins.
        if (source == Color.FromRgb(0, 120, 212))
            return dark ? Color.FromRgb(76, 194, 255) : Color.FromRgb(0, 103, 192);
        var mix = dark ? 0.60 : 0.86;
        var into = dark ? 255 : 0;
        byte Channel(byte value) => (byte)Math.Round(value * mix + into * (1 - mix));
        return Color.FromRgb(Channel(source.R), Channel(source.G), Channel(source.B));
    }

    private static bool TryColor(object? value, out Color color)
    {
        if (value is Color raw) { color = raw; return true; }
        if (value is ISolidColorBrush brush) { color = brush.Color; return true; }
        color = default;
        return false;
    }

    internal sealed class ButtonPlate : Border
    {
        private readonly NativeButton _owner;
        private readonly BrushTransition _hoverTransition = new()
        {
            Property = BackgroundProperty,
            Duration = TimeSpan.FromMilliseconds(83),
            Easing = new LinearEasing(),
        };
        private static readonly Easing ToggleEnter = new SplineEasing(.38, .26, .69, .59);
        private static readonly Easing ToggleExit = new SplineEasing(.2, .31, .76, .89);
        private readonly Transitions _transitions;
        private bool _first = true;
        private bool? _previousChecked;
        private Color? _fill;

        public ButtonPlate(NativeButton owner)
        {
            _owner = owner;
            _transitions = new Transitions { _hoverTransition };
            Presenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                [!ContentPresenter.ContentProperty] = owner[!ContentControl.ContentProperty],
                [!ContentPresenter.ContentTemplateProperty] = owner[!ContentControl.ContentTemplateProperty],
            };
            Child = Presenter; // transparent input is handled by the native owner
        }

        public ContentPresenter Presenter { get; }

        public void Refresh()
        {
            var palette = GetPalette(_owner);
            var toggle = _owner as ToggleButton;
            var button = _owner as Button;
            var repeat = _owner as RepeatButton;
            var isChecked = toggle?.IsChecked == true;
            var accent = (button?.IsAccent == true || repeat?.IsAccent == true || isChecked) && button?.IsSubtle != true;
            var subtle = button?.IsSubtle == true;
            var noMotion = button?.ReduceMotion == true || toggle?.ReduceMotion == true || repeat?.ReduceMotion == true;
            var disabled = !_owner.IsEffectivelyEnabled;
            var pressed = !disabled && _owner.IsPressed;
            var hovered = !disabled && !pressed && _owner.IsPointerOver;

            if (toggle is not null && (_first || _previousChecked != toggle.IsChecked))
            {
                _hoverTransition.Duration = TimeSpan.FromMilliseconds(100);
                _hoverTransition.Easing = isChecked ? ToggleEnter : ToggleExit;
                _previousChecked = toggle.IsChecked;
            }
            if (noMotion && Transitions is not null)
                Transitions = null;
            else if (!_first && !noMotion && Transitions is null)
                Transitions = _transitions;

            Color fill, text;
            IBrush stroke;
            if (accent)
            {
                var tone = AccentFor(_owner);
                fill = disabled ? palette.AccentDisabled :
                    hovered ? Color.FromArgb(230, tone.R, tone.G, tone.B) :
                    pressed ? Color.FromArgb(204, tone.R, tone.G, tone.B) : tone;
                text = disabled ? palette.AccentTextDisabled : pressed ? palette.AccentTextPressed : palette.AccentText;
                stroke = disabled || pressed ? Transparent : palette.AccentStroke;
            }
            else
            {
                fill = subtle
                    ? disabled ? default : pressed ? palette.SubtlePressed : hovered ? palette.SubtleHovered : default
                    : disabled ? palette.FillDisabled : pressed ? palette.FillPressed : hovered ? palette.FillHovered : palette.Fill;
                text = disabled ? palette.TextDisabled : pressed ? palette.TextPressed : palette.Text;
                stroke = subtle ? Transparent : disabled || pressed ? palette.FlatStroke : palette.ElevatedStroke;
            }

            var background = _owner.Background;
            if (background is not null)
            {
                if (!ReferenceEquals(Background, background))
                    Background = background;
                _fill = null;
            }
            else if (_fill != fill)
            {
                Background = BrushOf(fill);
                _fill = fill;
            }

            BorderBrush = _owner.BorderBrush ?? stroke;
            BorderThickness = _owner.BorderThickness;
            CornerRadius = _owner.CornerRadius;
            BackgroundSizing = accent ? BackgroundSizing.OuterBorderEdge : BackgroundSizing.InnerBorderEdge;
            Padding = _owner.Padding;
            Presenter.Foreground = (_owner.IsSet(TemplatedControl.ForegroundProperty) ? _owner.Foreground : null) ?? BrushOf(text);
            Presenter.HorizontalContentAlignment = _owner.HorizontalContentAlignment;
            Presenter.VerticalContentAlignment = _owner.VerticalContentAlignment;

            if (_first)
            {
                _first = false;
                if (!noMotion)
                    Transitions = _transitions;
            }
        }
    }

    private sealed class ButtonFocusRing : Control
    {
        public ButtonFocusRing()
        {
            IsHitTestVisible = false;
            AdornerLayer.SetIsClipEnabled(this, false);
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            if (AdornerLayer.GetAdornedElement(this) is not NativeButton target)
                return;
            var palette = GetPalette(target);
            var rect = new Rect(Bounds.Size);
            var radius = target.CornerRadius.TopLeft;
            // The pens are centered on rings 0.5/2 DIP outside the target, yielding
            // a 1 DIP inner stroke and a 2 DIP outer stroke without resizing the button.
            context.DrawRectangle(null, palette.InnerFocus, rect.Inflate(.5), radius + .5, radius + .5);
            context.DrawRectangle(null, palette.OuterFocus, rect.Inflate(2), radius + 2, radius + 2);
        }
    }

    private sealed class Palette(
        Color fill, Color hovered, Color pressed, Color disabled,
        Color text, Color textPressed, Color textDisabled,
        Color strokeTop, Color strokeSide, Color strokeBottom,
        Color accentStrokeSide, Color accentStrokeBottom,
        Color subtleHovered, Color subtlePressed,
        Color accentDisabled, Color accentText, Color accentTextPressed, Color accentTextDisabled,
        Color focusInner, Color focusOuter)
    {
        public Color Fill { get; } = fill;
        public Color FillHovered { get; } = hovered;
        public Color FillPressed { get; } = pressed;
        public Color FillDisabled { get; } = disabled;
        public Color Text { get; } = text;
        public Color TextPressed { get; } = textPressed;
        public Color TextDisabled { get; } = textDisabled;
        public Color SubtleHovered { get; } = subtleHovered;
        public Color SubtlePressed { get; } = subtlePressed;
        public Color AccentDisabled { get; } = accentDisabled;
        public Color AccentText { get; } = accentText;
        public Color AccentTextPressed { get; } = accentTextPressed;
        public Color AccentTextDisabled { get; } = accentTextDisabled;
        public IBrush FlatStroke { get; } = BrushOf(strokeSide);
        public IBrush ElevatedStroke { get; } = Elevation(strokeTop, strokeSide, strokeBottom);
        public IBrush AccentStroke { get; } = Elevation(accentStrokeSide, accentStrokeSide, accentStrokeBottom);
        public Pen InnerFocus { get; } = new(BrushOf(focusInner), 1);
        public Pen OuterFocus { get; } = new(BrushOf(focusOuter), 2);

        private static IBrush Elevation(Color top, Color side, Color bottom) => new LinearGradientBrush
        {
            StartPoint = RelativePoint.TopLeft,
            EndPoint = new RelativePoint(new Point(0, 1), RelativeUnit.Relative),
            GradientStops = new GradientStops
            {
                new(top, 0), new(top, 1d / 32), new(side, 1d / 32),
                new(side, 31d / 32), new(bottom, 31d / 32), new(bottom, 1),
            },
        };
    }
}
