using System;
using System.Globalization;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Shapes;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using NativeButton = global::Avalonia.Controls.Button;
using NativeTimePicker = global::Avalonia.Controls.TimePicker;

namespace AwA.FluentUI.Avalonia;

/// <summary>AwA's segmented time field with native Avalonia rolling selection, bindings and automation.</summary>
public sealed class TimePicker : NativeTimePicker
{
    public const string TwelveHourClock = "12HourClock";
    public const string TwentyFourHourClock = "24HourClock";

    public static readonly StyledProperty<TimeSpan?> DefaultSelectedTimeProperty =
        AvaloniaProperty.Register<TimePicker, TimeSpan?>(nameof(DefaultSelectedTime),
            validate: value => value is null || (value.Value >= TimeSpan.Zero && value.Value < TimeSpan.FromDays(1)));

    private const double FaceWidth = 242;
    private const double FaceHeight = 30;
    private NativeButton? _button;
    private Border? _face;
    private TimePickerPresenter? _presenter;
    private IDisposable? _presenterWidth, _presenterMinWidth, _triggerName;
    private double _appliedPopupWidth;
    private TextBlock? _hour, _minute, _second, _period;
    private Rectangle? _firstDivider, _secondDivider, _thirdDivider, _footerDivider;

    protected override Type StyleKeyOverride => typeof(NativeTimePicker);

    public TimeSpan? DefaultSelectedTime
    {
        get => GetValue(DefaultSelectedTimeProperty);
        set => SetValue(DefaultSelectedTimeProperty, value);
    }

    public TimePicker()
    {
        SetCurrentValue(ClockIdentifierProperty, TwentyFourHourClock);
        // Fluent's native 242 DIP minimum prevents the field from shrinking in a narrower column.
        SetValue(MinWidthProperty, 0d, BindingPriority.Style);
        SetValue(CornerRadiusProperty, new CornerRadius(4), BindingPriority.Style);
        Initialized += (_, _) =>
        {
            if (!IsSet(SelectedTimeProperty) && DefaultSelectedTime is { } value)
                SetCurrentValue(SelectedTimeProperty, value);
        };
        ActualThemeVariantChanged += (_, _) => RefreshFace();
        ResourcesChanged += (_, _) =>
        {
            RefreshFace();
            RefreshTriggerName();
        };
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_button is null || !double.IsNaN(Width))
            return base.MeasureOverride(availableSize);
        var width = Math.Max(MinWidth, Math.Min(FaceWidth, availableSize.Width));
        var result = base.MeasureOverride(new Size(width, availableSize.Height));
        return new Size(width, result.Height);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_button is not null)
            _button.PropertyChanged -= OnButtonPropertyChanged;
        if (_presenter is not null)
            _presenter.TemplateApplied -= OnPresenterTemplateApplied;
        _presenter = null;
        _presenterWidth?.Dispose();
        _presenterMinWidth?.Dispose();
        _triggerName?.Dispose();
        _presenterWidth = _presenterMinWidth = _triggerName = null;
        _appliedPopupWidth = 0;
        _footerDivider = null;
        _face = null;
        base.OnApplyTemplate(e);
        _button = e.NameScope.Find<NativeButton>("PART_FlyoutButton");
        _hour = e.NameScope.Find<TextBlock>("PART_HourTextBlock");
        _minute = e.NameScope.Find<TextBlock>("PART_MinuteTextBlock");
        _second = e.NameScope.Find<TextBlock>("PART_SecondTextBlock");
        _period = e.NameScope.Find<TextBlock>("PART_PeriodTextBlock");
        _firstDivider = e.NameScope.Find<Rectangle>("PART_FirstColumnDivider");
        _secondDivider = e.NameScope.Find<Rectangle>("PART_SecondColumnDivider");
        _thirdDivider = e.NameScope.Find<Rectangle>("PART_ThirdColumnDivider");

        // Leave selection, wheel selectors, visibility, popup positioning/focus and the automation peer
        // owned by the native TimePicker. Only its stock trigger's chrome and text are restyled.
        if (_button is not { Content: Grid { Name: "PART_FlyoutButtonContentGrid" } } button)
        {
            _button = null;
            return;
        }

        button.SetValue(MinHeightProperty, FaceHeight, BindingPriority.Style);
        button.SetValue(HeightProperty, FaceHeight, BindingPriority.Style);
        button.SetValue(FontSizeProperty, 14d, BindingPriority.Style);
        button.SetValue(RenderTransformProperty, null, BindingPriority.LocalValue);
        button.Template = new FuncControlTemplate<NativeButton>((owner, scope) =>
        {
            var presenter = new ContentPresenter
            {
                Name = "PART_ContentPresenter",
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch,
                [!ContentPresenter.ContentProperty] = owner[!ContentControl.ContentProperty],
                [!ContentPresenter.ContentTemplateProperty] = owner[!ContentControl.ContentTemplateProperty],
            };
            scope.Register(presenter.Name, presenter);
            var plate = new Border
            {
                Name = "PART_AwATimePickerFace", Child = presenter,
                BackgroundSizing = BackgroundSizing.InnerBorderEdge,
            };
            scope.Register(plate.Name, plate);
            if (ReferenceEquals(_button, owner))
            {
                _face = plate;
                RefreshFace();
            }
            return plate;
        });
        InitializePart(_hour);
        InitializePart(_minute);
        InitializePart(_second);
        InitializePart(_period);
        _presenter = e.NameScope.Find<TimePickerPresenter>("PART_PickerPresenter");
        if (_presenter is not null)
        {
            _presenter.TemplateApplied += OnPresenterTemplateApplied;
            RefreshPopupWidth();
        }
        RefreshTriggerName();
        button.PropertyChanged += OnButtonPropertyChanged;
        RefreshFace();
    }

    private void RefreshPopupWidth()
    {
        if (_presenter is not { } presenter) return;
        // The captured AwA Arrival has 239 physical pixels per wheel at 200% and an
        // overall 242 DIP flyout. Leave more space when AM/PM or seconds add columns.
        var width = ClockIdentifier == TwentyFourHourClock && !UseSeconds ? FaceWidth : 296d;
        if (_appliedPopupWidth == width) return;
        _appliedPopupWidth = width;
        _presenterWidth?.Dispose();
        _presenterMinWidth?.Dispose();
        _presenterWidth = presenter.SetValue(WidthProperty, width, BindingPriority.Style);
        _presenterMinWidth = presenter.SetValue(MinWidthProperty, width, BindingPriority.Style);
    }

    private void RefreshTriggerName()
    {
        if (_button is not { } button) return;
        _triggerName?.Dispose();
        _triggerName = null;
        if (!string.IsNullOrWhiteSpace(AutomationProperties.GetName(button)) ||
            AutomationProperties.GetLabeledBy(button) is not null)
            return;
        var name = AutomationProperties.GetName(this);
        if (string.IsNullOrWhiteSpace(name) && AutomationProperties.GetLabeledBy(this) is Control label)
            name = ControlAutomationPeer.CreatePeerForElement(label)?.GetName();
        _triggerName = button.SetValue(AutomationProperties.NameProperty, string.IsNullOrWhiteSpace(name)
            ? LocalizedLabel("SelectTime", "Select time", "选择时间") : name, BindingPriority.Style);
    }

    private void OnPresenterTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        if (!ReferenceEquals(e.Source, _presenter)) return;
        var accept = e.NameScope.Find<NativeButton>("PART_AcceptButton");
        var cancel = e.NameScope.Find<NativeButton>("PART_DismissButton");
        NamePart(accept, LocalizedLabel("Confirm", "Confirm", "确定"));
        NamePart(cancel, LocalizedLabel("Cancel", "Cancel", "取消"));
        _footerDivider = null;

        // Scope the AwA footer to the native Fluent grid, without replacing its buttons,
        // paths, focus adorners or command routing. 41 = separator (1) + inset (4+4) + action (32).
        if (accept is null || cancel is null || e.NameScope.Find<Grid>("AcceptDismissGrid") is not { } footer ||
            !footer.Children.Contains(accept) || !footer.Children.Contains(cancel))
            return;
        footer.MinHeight = 41;
        accept.Height = cancel.Height = 32;
        accept.Margin = new Thickness(4, 5, 2, 4);
        cancel.Margin = new Thickness(2, 5, 4, 4);
        foreach (var child in footer.Children)
            if (child is Rectangle { VerticalAlignment: VerticalAlignment.Top } rule && Grid.GetColumnSpan(rule) == 2)
            {
                _footerDivider = rule;
                rule.IsHitTestVisible = false;
                break;
            }
        RefreshFace();
    }

    private static void NamePart(NativeButton? button, string name)
    {
        if (button is not null && string.IsNullOrWhiteSpace(AutomationProperties.GetName(button)) &&
            AutomationProperties.GetLabeledBy(button) is null)
            button.SetValue(AutomationProperties.NameProperty, name, BindingPriority.Style);
    }

    private string LocalizedLabel(string key, string english, string chinese) =>
        this.TryFindResource("AwA.TimePicker." + key, ActualThemeVariant, out var value) &&
        value is string label && !string.IsNullOrWhiteSpace(label)
            ? label : CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "zh" ? chinese : english;

    private static void InitializePart(TextBlock? part)
    {
        if (part is null) return;
        part.Padding = default;
        part.VerticalAlignment = VerticalAlignment.Center;
        part.HorizontalAlignment = HorizontalAlignment.Stretch;
        part.TextAlignment = TextAlignment.Center;
        part.TextTrimming = TextTrimming.CharacterEllipsis;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ClockIdentifierProperty || change.Property == UseSecondsProperty)
            RefreshPopupWidth();
        if (change.Property == AutomationProperties.NameProperty || change.Property == AutomationProperties.LabeledByProperty)
            RefreshTriggerName();
        if (change.Property == SelectedTimeProperty || change.Property == ClockIdentifierProperty ||
            change.Property == UseSecondsProperty || change.Property == MinuteIncrementProperty ||
            change.Property == SecondIncrementProperty || change.Property == IsEffectivelyEnabledProperty ||
            change.Property == DataValidationErrors.HasErrorsProperty)
            RefreshFace();
    }

    private void OnButtonPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == NativeButton.IsPressedProperty || change.Property == IsPointerOverProperty ||
            change.Property == IsEffectivelyEnabledProperty || change.Property == BorderBrushProperty ||
            change.Property == BorderThicknessProperty || change.Property == CornerRadiusProperty)
            RefreshFace();
    }

    private void RefreshFace()
    {
        if (_button is not { } button) return;
        var culture = CultureInfo.CurrentCulture;
        var chinese = culture.TwoLetterISOLanguageName == "zh";
        if (_hour is not null)
        {
            var hour = SelectedTime?.Hours;
            if (hour is not null && ClockIdentifier == TwelveHourClock)
                hour = hour % 12 == 0 ? 12 : hour % 12;
            _hour.Text = hour?.ToString("00", culture) ?? (chinese ? "时" : "hour");
        }
        if (_minute is not null)
            _minute.Text = SelectedTime?.Minutes.ToString("00", culture) ?? (chinese ? "分" : "minute");
        if (_second is not null)
            _second.Text = SelectedTime?.Seconds.ToString("00", culture) ?? (chinese ? "秒" : "second");
        if (_period is not null)
        {
            var format = culture.DateTimeFormat;
            _period.Text = SelectedTime is not { } time ? "AM/PM" :
                string.IsNullOrEmpty(format.AMDesignator) ? time.Hours >= 12 ? "PM" : "AM" :
                time.Hours >= 12 ? format.PMDesignator : format.AMDesignator;
        }

        var theme = ActualThemeVariant;
        var dark = theme == ThemeVariant.Dark || theme.InheritVariant == ThemeVariant.Dark;
        var highContrast = theme.Key.ToString()?.Contains("contrast", StringComparison.OrdinalIgnoreCase) == true;
        bool disabled = !button.IsEffectivelyEnabled;
        bool pressed = !disabled && button.IsPressed;
        bool hover = !disabled && !pressed && button.IsPointerOver;
        var fill = disabled ? (dark ? 0x0BFFFFFFu : 0x4DF9F9F9u) :
            pressed ? (dark ? 0x08FFFFFFu : 0x4DF9F9F9u) :
            hover ? (dark ? 0x15FFFFFFu : 0x80F9F9F9u) : (dark ? 0x0FFFFFFFu : 0xB3FFFFFFu);
        var foreground = disabled ? (dark ? 0x5DFFFFFFu : 0x5C000000u) :
            SelectedTime is null ? (dark ? 0xC5FFFFFFu : 0x9E000000u) : (dark ? 0xFFFFFFFFu : 0xE4000000u);
        var text = highContrast ? button.Foreground :
            BrushFor(disabled ? "TextFillColorDisabledBrush" : SelectedTime is null ?
                "TextFillColorSecondaryBrush" : "TextFillColorPrimaryBrush", foreground);
        if (_hour is not null) _hour.Foreground = text;
        if (_minute is not null) _minute.Foreground = text;
        if (_second is not null) _second.Foreground = text;
        if (_period is not null) _period.Foreground = text;
        var divider = highContrast ? button.BorderBrush :
            BrushFor("ControlStrokeColorDefaultBrush", dark ? 0x12FFFFFFu : 0x0F000000u);
        if (_firstDivider is not null) _firstDivider.Fill = divider;
        if (_secondDivider is not null) _secondDivider.Fill = divider;
        if (_thirdDivider is not null) _thirdDivider.Fill = divider;
        if (_footerDivider is not null)
            _footerDivider.Fill = highContrast ? button.BorderBrush :
                BrushFor("AwA.TimePicker.FooterDividerBrush", dark ? 0x33FFFFFFu : 0xFFD1D1D1u);
        if (_face is not { } face) return;
        face.CornerRadius = button.CornerRadius;
        face.BorderThickness = button.BorderThickness;
        face.Background = highContrast ? button.Background : BrushFor(disabled ? "ControlFillColorDisabledBrush" :
            pressed ? "ControlFillColorTertiaryBrush" : hover ? "ControlFillColorSecondaryBrush" :
            "ControlFillColorDefaultBrush", fill);
        if (highContrast || GetValue(DataValidationErrors.HasErrorsProperty))
            face.BorderBrush = button.BorderBrush;
        else
        {
            var side = ColorFor("ButtonControlElevationBorderBrushSide", dark ? 0x12FFFFFFu : 0x0F000000u);
            var top = ColorFor("ButtonControlElevationBorderBrushTop", dark ? 0x18FFFFFFu : 0x0F000000u);
            var bottom = ColorFor("ButtonControlElevationBorderBrushBottom", dark ? 0x12FFFFFFu : 0x29000000u);
            face.BorderBrush = new LinearGradientBrush
            {
                StartPoint = RelativePoint.TopLeft, EndPoint = new RelativePoint(new Point(0, 1), RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new(top, 0), new(top, 1 / FaceHeight), new(side, 1 / FaceHeight),
                    new(side, 1 - 1 / FaceHeight), new(bottom, 1 - 1 / FaceHeight), new(bottom, 1),
                },
            };
        }
    }

    private IBrush BrushFor(string key, uint fallback) =>
        this.TryFindResource(key, ActualThemeVariant, out var resource) && resource is IBrush brush
            ? brush : new SolidColorBrush(ColorFor(key, fallback));

    private Color ColorFor(string key, uint fallback)
    {
        if (this.TryFindResource(key, ActualThemeVariant, out var resource))
        {
            if (resource is Color color) return color;
            if (resource is ISolidColorBrush brush) return brush.Color;
        }
        return Color.FromUInt32(fallback);
    }
}
