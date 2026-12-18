using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using NativeToggleSwitch = global::Avalonia.Controls.ToggleSwitch;

namespace AwA.FluentUI.Avalonia;

/// <summary>Native Avalonia ToggleSwitch behavior with the AwA track, thumb and labels.</summary>
public sealed class ToggleSwitch : NativeToggleSwitch
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<ToggleSwitch, object?>(nameof(Header));
    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<ToggleSwitch, IDataTemplate?>(nameof(HeaderTemplate));
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<ToggleSwitch, bool>(nameof(ReduceMotion));
    public static readonly DirectProperty<ToggleSwitch, bool> IsOnProperty =
        AvaloniaProperty.RegisterDirect<ToggleSwitch, bool>(nameof(IsOn), owner => owner.IsOn, (owner, enabled) => owner.IsOn = enabled,
            defaultBindingMode: BindingMode.TwoWay);

    private static readonly IControlTemplate AwATemplate = new FuncControlTemplate((control, scope) =>
    {
        var view = new SwitchView((ToggleSwitch)control) { Name = "PART_AwASwitchSurface" };
        scope.Register("PART_AwASwitchSurface", view);
        scope.Register("PART_AwASwitchArea", view.Area);
        scope.Register("PART_AwASwitchTrack", view.Track);
        scope.Register("PART_AwAThumb", view.Thumb);
        scope.Register("PART_SwitchKnob", view.KnobCanvas);
        scope.Register("PART_MovingKnobs", view.MovingKnobs);
        scope.Register("PART_ContentPresenter", view.CustomContent);
        scope.Register("PART_OffContentPresenter", view.OffContent);
        scope.Register("PART_OnContentPresenter", view.OnContent);
        return view;
    });

    private static readonly ITemplate<Control> SwitchFocusTemplate = new FuncTemplate<Control>(() => new SwitchFocusRing());
    private SwitchView? _view;
    private IPointer? _pressedPointer;
    private double _startX;
    private bool _startOn;
    private double? _dragOffset;
    private bool _blockReleaseClick;
    private bool _isOn;

    static ToggleSwitch()
    {
        TemplateProperty.OverrideDefaultValue<ToggleSwitch>(AwATemplate);
        FontSizeProperty.OverrideDefaultValue<ToggleSwitch>(14);
        HorizontalAlignmentProperty.OverrideDefaultValue<ToggleSwitch>(HorizontalAlignment.Left);
        VerticalAlignmentProperty.OverrideDefaultValue<ToggleSwitch>(VerticalAlignment.Center);
        HorizontalContentAlignmentProperty.OverrideDefaultValue<ToggleSwitch>(HorizontalAlignment.Left);
        VerticalContentAlignmentProperty.OverrideDefaultValue<ToggleSwitch>(VerticalAlignment.Center);
    }

    public ToggleSwitch()
    {
        Classes.Add("aw-fluent-toggle-switch");
        SetValue(FocusAdornerProperty, SwitchFocusTemplate, BindingPriority.Style);
        SetValue(KnobTransitionsProperty, new Transitions
        {
            new DoubleTransition { Property = Canvas.LeftProperty, Easing = new SplineEasing(.1, .9, .2, 1), Duration = TimeSpan.FromMilliseconds(383) },
        }, BindingPriority.Style);
        ActualThemeVariantChanged += (_, _) => _view?.Refresh();
        ResourcesChanged += (_, _) => _view?.Refresh();
    }

    public ToggleSwitch(object? header) : this() => Header = header;

    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public IDataTemplate? HeaderTemplate { get => GetValue(HeaderTemplateProperty); set => SetValue(HeaderTemplateProperty, value); }
    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }
    /// <summary>AwA synonym for the native two-way checked state.</summary>
    public bool IsOn { get => _isOn; set => SetCurrentValue(IsCheckedProperty, value); }

    public event EventHandler? Toggled;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _view = e.NameScope.Find("PART_AwASwitchSurface") as SwitchView;
        if (_view is { } view)
            view.Initialize();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        _view?.Refresh(); // Avalonia wires native KnobTransitions here.
    }

    protected override void OnIsCheckedChanged(RoutedEventArgs e)
    {
        base.OnIsCheckedChanged(e);
        if (SetAndRaise(IsOnProperty, ref _isOn, IsChecked == true))
            Toggled?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsEffectivelyEnabledProperty && !IsEffectivelyEnabled)
        {
            ClearPointer(release: true);
            _view?.SetRestingOffset();
        }

        if (change.Property == IsCheckedProperty || change.Property == IsPressedProperty ||
            change.Property == IsPointerOverProperty || change.Property == IsEffectivelyEnabledProperty ||
            change.Property == HeaderProperty || change.Property == HeaderTemplateProperty ||
            change.Property == OffContentProperty || change.Property == OffContentTemplateProperty ||
            change.Property == OnContentProperty || change.Property == OnContentTemplateProperty ||
            change.Property == ContentProperty || change.Property == ContentTemplateProperty ||
            change.Property == ReduceMotionProperty || change.Property == KnobTransitionsProperty ||
            change.Property == ForegroundProperty || change.Property == BackgroundProperty)
            _view?.Refresh();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (IsEffectivelyEnabled && e.KeyModifiers == KeyModifiers.None)
        {
            var rtl = FlowDirection == FlowDirection.RightToLeft;
            bool? requested = e.Key switch
            {
                Key.Up or Key.End => true,
                Key.Down or Key.Home => false,
                Key.Right => !rtl,
                Key.Left => rtl,
                _ => null,
            };
            if (requested is { } value)
            {
                SetCurrentValue(IsCheckedProperty, value);
                e.Handled = true;
                return;
            }
        }
        base.OnKeyDown(e);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        var accepts = _view is not null && _pressedPointer is null && IsEffectivelyEnabled &&
            ClickMode == ClickMode.Release && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed;
        if (accepts)
        {
            _pressedPointer = e.Pointer;
            _startX = e.GetPosition(this).X;
            _startOn = IsOn;
        }
        base.OnPointerPressed(e);
        if (accepts && _pressedPointer == e.Pointer)
            e.Pointer.Capture(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_pressedPointer != e.Pointer || _view is not { } view)
            return;
        var distance = e.GetPosition(this).X - _startX;
        if (!_dragOffset.HasValue && Math.Abs(distance) <= 3)
            return;
        var isNewDrag = !_dragOffset.HasValue;
        _dragOffset = Math.Clamp((_startOn ? SwitchView.Travel : 0) + distance, 0, SwitchView.Travel);
        view.SetDragOffset(_dragOffset.Value);
        if (isNewDrag)
            view.Refresh();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (_pressedPointer != e.Pointer)
        {
            base.OnPointerReleased(e);
            return;
        }

        var offset = _dragOffset;
        _blockReleaseClick = offset.HasValue;
        try { base.OnPointerReleased(e); }
        finally { _blockReleaseClick = false; }

        ClearPointer(release: true);
        if (offset is { } final && IsEffectivelyEnabled)
        {
            var midpoint = SwitchView.Travel / 2;
            SetCurrentValue(IsCheckedProperty, final > midpoint || (final == midpoint && !_startOn));
            e.Handled = true;
        }
        _view?.SetRestingOffset();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_pressedPointer == e.Pointer)
        {
            ClearPointer(release: false);
            _view?.SetRestingOffset();
        }
    }

    protected override void OnClick()
    {
        if (!_blockReleaseClick)
            base.OnClick();
    }

    private void ClearPointer(bool release)
    {
        var pointer = _pressedPointer;
        _pressedPointer = null;
        _dragOffset = null;
        if (release && pointer?.Captured == this)
            pointer.Capture(null);
        _view?.Refresh();
    }

    private sealed class SwitchView : StackPanel
    {
        internal const double Travel = 20;
        private static readonly TimeSpan ShortDuration = TimeSpan.FromMilliseconds(83);
        private static readonly Palette Light = new(
            Rgba(0x00000006), Rgba(0x0000000F), Rgba(0x00000018), default,
            Rgba(0x00000072), Rgba(0x00000037), Rgba(0x0000009E), Rgba(0x0000005C),
            Rgba(0xFFFFFFFF), Rgba(0xFFFFFFFF), Rgba(0x00000037), Rgba(0x000000E4));
        private static readonly Palette Dark = new(
            Rgba(0x00000019), Rgba(0xFFFFFF0B), Rgba(0xFFFFFF12), default,
            Rgba(0xFFFFFF8B), Rgba(0xFFFFFF28), Rgba(0xFFFFFFC5), Rgba(0xFFFFFF5D),
            Rgba(0x000000FF), Rgba(0xFFFFFF87), Rgba(0xFFFFFF28), Rgba(0xFFFFFFFF));

        private readonly ToggleSwitch _owner;
        private readonly ContentPresenter _header;
        private readonly Border _fill;
        private readonly Border _stroke;
        private readonly Border _onThumb;
        private readonly Transitions _trackTransitions = new()
        {
            new BrushTransition { Property = Border.BackgroundProperty, Duration = ShortDuration, Easing = new LinearEasing() },
        };
        private readonly Transitions _onThumbTransitions = new()
        {
            new DoubleTransition { Property = OpacityProperty, Duration = ShortDuration, Easing = new LinearEasing() },
        };
        private readonly Transitions _shapeTransitions = new()
        {
            ThumbTransition(WidthProperty), ThumbTransition(HeightProperty),
            ThumbTransition(Canvas.LeftProperty), ThumbTransition(Canvas.TopProperty),
        };

        public SwitchView(ToggleSwitch owner)
        {
            _owner = owner;
            Spacing = 4;
            _header = new ContentPresenter { IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left };
            CustomContent = new ContentPresenter { Name = "PART_ContentPresenter", VerticalAlignment = VerticalAlignment.Center };
            OffContent = new ContentPresenter { Name = "PART_OffContentPresenter", VerticalAlignment = VerticalAlignment.Center };
            OnContent = new ContentPresenter { Name = "PART_OnContentPresenter", VerticalAlignment = VerticalAlignment.Center };
            Track = new Grid
            {
                Name = "PART_AwASwitchTrack", Width = 40, Height = 20,
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
            };
            _fill = new Border { Name = "PART_AwATrackFill", CornerRadius = new CornerRadius(10) };
            _stroke = new Border { Name = "PART_AwATrackStroke", BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10) };
            KnobCanvas = new Canvas { Name = "PART_SwitchKnob", Width = Travel, Height = 20, HorizontalAlignment = HorizontalAlignment.Left };
            MovingKnobs = new Canvas { Name = "PART_MovingKnobs", Width = Travel, Height = 20 };
            _onThumb = new Border { Name = "PART_AwAThumbOnFace", CornerRadius = new CornerRadius(7), Opacity = 0 };
            Thumb = new Border { Name = "PART_AwAThumb", Width = 12, Height = 12, CornerRadius = new CornerRadius(7), Child = _onThumb };
            Canvas.SetLeft(Thumb, 3.5);
            Canvas.SetTop(Thumb, 4);
            MovingKnobs.Children.Add(Thumb);
            KnobCanvas.Children.Add(MovingKnobs);
            Track.Children.Add(_fill);
            Track.Children.Add(_stroke);
            Track.Children.Add(KnobCanvas);

            var label = new Grid { Children = { CustomContent, OffContent, OnContent } };
            Grid.SetColumn(label, 2);
            Area = new Grid
            {
                Name = "PART_AwASwitchArea",
                MinHeight = 40, MinWidth = 154,
                ColumnDefinitions = new ColumnDefinitions("40,12,*"),
                Background = Brushes.Transparent,
                Children = { Track, label },
            };
            TemplatedControl.SetIsTemplateFocusTarget(Area, true);
            Children.Add(_header);
            Children.Add(Area);
        }

        public Grid Area { get; }
        public Grid Track { get; }
        public Border Thumb { get; }
        public Canvas KnobCanvas { get; }
        public Canvas MovingKnobs { get; }
        public ContentPresenter CustomContent { get; }
        public ContentPresenter OffContent { get; }
        public ContentPresenter OnContent { get; }

        public void Initialize()
        {
            Refresh(useMotion: false);
            SetRestingOffset();
            Refresh();
        }

        public void SetDragOffset(double offset)
        {
            MovingKnobs.Transitions = null;
            Canvas.SetLeft(MovingKnobs, offset);
        }

        public void SetRestingOffset()
        {
            if (!_owner._dragOffset.HasValue)
                Canvas.SetLeft(MovingKnobs, _owner.IsChecked == true ? Travel : 0);
        }

        public void Refresh(bool useMotion = true)
        {
            var on = _owner.IsChecked == true;
            var active = _owner.IsEffectivelyEnabled;
            var dragging = _owner._dragOffset.HasValue;
            var pressed = active && _owner._pressedPointer is not null && _owner.IsPressed;
            var hover = active && _owner.IsPointerOver;
            var animated = useMotion && !_owner.ReduceMotion;
            var dark = _owner.ActualThemeVariant == ThemeVariant.Dark;
            var colors = dark ? Dark : Light;
            var tone = AccentFor(_owner, dark);
            var trackColor = on
                ? !active ? colors.OnDisabled : pressed ? Alpha(tone, 204) : hover ? Alpha(tone, 230) : tone
                : !active ? colors.OffDisabled : pressed ? colors.OffPressed : hover ? colors.OffHovered : colors.Off;

            _fill.Transitions = on && animated ? _trackTransitions : null;
            _fill.Margin = on ? default : new Thickness(.5);
            _fill.CornerRadius = new CornerRadius(on ? 10 : 9.5);
            SetFill(_fill, trackColor);
            SetStroke(_stroke, on ? default : active ? colors.Stroke : colors.StrokeDisabled);
            SetFill(Thumb, active ? colors.OffKnob : colors.OffKnobDisabled);
            SetFill(_onThumb, active ? colors.OnKnob : colors.OnKnobDisabled);
            _onThumb.Transitions = on && animated ? _onThumbTransitions : null;
            _onThumb.Opacity = on ? 1 : 0;

            var width = dragging || pressed ? 17 : hover ? 14 : 12;
            var height = dragging || pressed || hover ? 14 : 12;
            var pressOffset = !dragging && pressed ? on ? -1 : 2 : 0;
            Thumb.Transitions = animated && !dragging ? _shapeTransitions : null;
            Thumb.Width = width;
            Thumb.Height = height;
            Canvas.SetLeft(Thumb, 9.5 - width / 2d + pressOffset);
            Canvas.SetTop(Thumb, 10 - height / 2d);
            MovingKnobs.Transitions = animated && !dragging ? _owner.KnobTransitions : null;

            _header.ContentTemplate = _owner.HeaderTemplate;
            _header.Content = _owner.Header;
            _header.IsVisible = _owner.Header is not null;
            CustomContent.Content = _owner.Content;
            CustomContent.ContentTemplate = _owner.ContentTemplate;
            CustomContent.IsVisible = _owner.Content is not null;
            OffContent.Content = _owner.OffContent;
            OffContent.ContentTemplate = _owner.OffContentTemplate;
            OffContent.IsVisible = _owner.Content is null && !on && _owner.OffContent is not null;
            OnContent.Content = _owner.OnContent;
            OnContent.ContentTemplate = _owner.OnContentTemplate;
            OnContent.IsVisible = _owner.Content is null && on && _owner.OnContent is not null;
            var text = _owner.IsSet(ForegroundProperty) && _owner.Foreground is { } custom
                ? custom : BrushOf(active ? colors.Label : colors.OffKnobDisabled);
            _header.Foreground = CustomContent.Foreground = OffContent.Foreground = OnContent.Foreground = text;
            Area.Background = _owner.Background ?? Brushes.Transparent;
        }

        private static DoubleTransition ThumbTransition(AvaloniaProperty property) => new()
        {
            Property = property, Easing = new SplineEasing(0, 0, 0, 1), Duration = ShortDuration,
        };

        private static void SetFill(Border border, Color color)
        {
            if (border.Background is not ISolidColorBrush brush || brush.Color != color)
                border.Background = BrushOf(color);
        }

        private static void SetStroke(Border border, Color color)
        {
            if (border.BorderBrush is not ISolidColorBrush brush || brush.Color != color)
                border.BorderBrush = BrushOf(color);
        }

        private sealed record Palette(Color Off, Color OffHovered, Color OffPressed, Color OffDisabled,
            Color Stroke, Color StrokeDisabled, Color OffKnob, Color OffKnobDisabled, Color OnKnob,
            Color OnKnobDisabled, Color OnDisabled, Color Label);
    }

    private sealed class SwitchFocusRing : Control
    {
        public SwitchFocusRing()
        {
            Name = "PART_AwASwitchFocusRing";
            IsHitTestVisible = false;
            AdornerLayer.SetIsClipEnabled(this, false);
        }

        public override void Render(DrawingContext context)
        {
            if (AdornerLayer.GetAdornedElement(this) is not Control adorned)
                return;
            var dark = adorned.ActualThemeVariant == ThemeVariant.Dark;
            context.DrawRectangle(null, new Pen(BrushOf(dark ? Colors.White : Rgba(0x000000E4)), 2),
                new Rect(Bounds.Size).Inflate(3), 5, 5);
        }
    }

    private static Color AccentFor(ToggleSwitch owner, bool dark)
    {
        if (owner.TryFindResource("AwA.ToggleSwitchAccentColor", owner.ActualThemeVariant, out var token))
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
}
