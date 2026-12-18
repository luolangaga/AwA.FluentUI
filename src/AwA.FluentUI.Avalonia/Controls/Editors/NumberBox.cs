using System;
using System.Globalization;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data.Converters;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia;

public enum NumberBoxSpinButtonPlacementMode { Hidden, Compact, Inline }
public enum NumberBoxValidationMode { InvalidInputOverwritten, Disabled }

/// <summary>Native Avalonia numeric editor with configurable steps, wrapping and expressions.</summary>
public sealed class NumberBox : NumericUpDown
{
    public static readonly StyledProperty<decimal> LargeChangeProperty =
        AvaloniaProperty.Register<NumberBox, decimal>(nameof(LargeChange), 10, validate: n => n >= 0);
    public static readonly StyledProperty<bool> AcceptsExpressionProperty =
        AvaloniaProperty.Register<NumberBox, bool>(nameof(AcceptsExpression));
    public static readonly StyledProperty<bool> IsWrapEnabledProperty =
        AvaloniaProperty.Register<NumberBox, bool>(nameof(IsWrapEnabled));
    public static readonly StyledProperty<NumberBoxSpinButtonPlacementMode> SpinButtonPlacementModeProperty =
        AvaloniaProperty.Register<NumberBox, NumberBoxSpinButtonPlacementMode>(nameof(SpinButtonPlacementMode));
    public static readonly StyledProperty<NumberBoxValidationMode> ValidationModeProperty =
        AvaloniaProperty.Register<NumberBox, NumberBoxValidationMode>(nameof(ValidationMode));
    public static readonly StyledProperty<CultureInfo?> CultureProperty =
        AvaloniaProperty.Register<NumberBox, CultureInfo?>(nameof(Culture));
    public static readonly StyledProperty<Func<decimal, string>?> NumberFormatterProperty =
        AvaloniaProperty.Register<NumberBox, Func<decimal, string>?>(nameof(NumberFormatter));
    public static readonly StyledProperty<decimal?> DefaultValueProperty =
        AvaloniaProperty.Register<NumberBox, decimal?>(nameof(DefaultValue));

    public static readonly DirectProperty<NumberBox, bool> IsCompactPopupOpenProperty =
        AvaloniaProperty.RegisterDirect<NumberBox, bool>(nameof(IsCompactPopupOpen), box => box.IsCompactPopupOpen);

    private Spinner? _spinner;
    private Popup? _compactPopup;
    private Border? _compactChrome;
    private NativeButton? _compactIncrease;
    private NativeButton? _compactDecrease;
    private bool _isCompactPopupOpen;
    private bool _ready;
    protected override Type StyleKeyOverride => typeof(NumericUpDown);

    public decimal SmallChange
    {
        get => Increment;
        set => SetCurrentValue(IncrementProperty, Math.Max(0, value));
    }

    public decimal LargeChange { get => GetValue(LargeChangeProperty); set => SetValue(LargeChangeProperty, value); }
    public bool AcceptsExpression { get => GetValue(AcceptsExpressionProperty); set => SetValue(AcceptsExpressionProperty, value); }
    public bool IsWrapEnabled { get => GetValue(IsWrapEnabledProperty); set => SetValue(IsWrapEnabledProperty, value); }
    public NumberBoxSpinButtonPlacementMode SpinButtonPlacementMode { get => GetValue(SpinButtonPlacementModeProperty); set => SetValue(SpinButtonPlacementModeProperty, value); }
    public NumberBoxValidationMode ValidationMode { get => GetValue(ValidationModeProperty); set => SetValue(ValidationModeProperty, value); }
    public CultureInfo? Culture { get => GetValue(CultureProperty); set => SetValue(CultureProperty, value); }
    public Func<decimal, string>? NumberFormatter { get => GetValue(NumberFormatterProperty); set => SetValue(NumberFormatterProperty, value); }
    public decimal? DefaultValue { get => GetValue(DefaultValueProperty); set => SetValue(DefaultValueProperty, value); }

    /// <summary>Reports whether the actual Compact overlay is open.</summary>
    public bool IsCompactPopupOpen => _isCompactPopupOpen;

    public NumberBox()
    {
        _ready = true;
        SetCurrentValue(ShowButtonSpinnerProperty, false);
        SetCurrentValue(ClipValueToMinMaxProperty, true);
        AttachedToVisualTree += (_, _) => UpdateCompactPopup();
        DetachedFromVisualTree += (_, _) => CloseCompactPopup();
        ActualThemeVariantChanged += (_, _) => UpdateCompactTheme();
        AddHandler(PointerPressedEvent, OnCompactAnchorPressed, RoutingStrategies.Tunnel);
        Initialized += (_, _) =>
        {
            if (!IsSet(ValueProperty) && DefaultValue is { } value)
                SetCurrentValue(ValueProperty, Math.Clamp(value, Minimum, Maximum));
        };
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        CloseCompactPopup();
        base.OnApplyTemplate(e);
        _spinner = e.NameScope.Find<Spinner>("PART_Spinner");
        RefreshSpinDirections();
        UpdateCompactPopup();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (!_ready)
            return;

        if (change.Property == SpinButtonPlacementModeProperty)
            SetCurrentValue(ShowButtonSpinnerProperty, SpinButtonPlacementMode == NumberBoxSpinButtonPlacementMode.Inline);

        if (change.Property == SpinButtonPlacementModeProperty || change.Property == IsKeyboardFocusWithinProperty ||
            change.Property == IsReadOnlyProperty || change.Property == IsEffectivelyEnabledProperty ||
            change.Property == AllowSpinProperty)
            UpdateCompactPopup();

        if (change.Property == ValidationModeProperty)
            SetCurrentValue(ClipValueToMinMaxProperty, ValidationMode == NumberBoxValidationMode.InvalidInputOverwritten);

        if (change.Property == CultureProperty)
            SetCurrentValue(NumberFormatProperty, (Culture ?? CultureInfo.CurrentCulture).NumberFormat);

        if (change.Property == AcceptsExpressionProperty || change.Property == NumberFormatterProperty ||
            change.Property == CultureProperty)
            SetCurrentValue(TextConverterProperty,
                AcceptsExpression || NumberFormatter is not null ? new NumericTextConverter(this) : null);

        if (change.Property == IsWrapEnabledProperty || change.Property == ValueProperty ||
            change.Property == IncrementProperty || change.Property == MinimumProperty || change.Property == MaximumProperty ||
            change.Property == IsReadOnlyProperty || change.Property == IsEffectivelyEnabledProperty ||
            change.Property == AllowSpinProperty)
            RefreshSpinDirections();
    }

    protected override void OnSpin(SpinEventArgs e)
    {
        if (Value is null || SmallChange <= 0 || IsReadOnly || !IsEnabled)
            return;
        if (IsWrapEnabled || (e.Direction == SpinDirection.Increase ?
            Value > decimal.MaxValue - SmallChange : Value < decimal.MinValue + SmallChange))
            Step(e.Direction == SpinDirection.Increase ? SmallChange : -SmallChange);
        else
            base.OnSpin(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Handled && e.Key == Key.Escape && IsCompactPopupOpen)
        {
            CloseCompactPopup();
            e.Handled = true;
            return;
        }
        if (!e.Handled && e.KeyModifiers == KeyModifiers.None && e.Key is Key.PageUp or Key.PageDown)
        {
            Step(e.Key == Key.PageUp ? LargeChange : -LargeChange);
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }

    private void Step(decimal delta)
    {
        if (Value is not { } value || delta == 0 || IsReadOnly || !IsEffectivelyEnabled)
            return;
        decimal next;
        try { next = value + delta; }
        catch (OverflowException)
        {
            next = delta > 0 ? (IsWrapEnabled ? Minimum : Maximum) : (IsWrapEnabled ? Maximum : Minimum);
        }
        if (next > Maximum) next = IsWrapEnabled ? Minimum : Maximum;
        else if (next < Minimum) next = IsWrapEnabled ? Maximum : Minimum;
        SetCurrentValue(ValueProperty, next);
    }


    private void RefreshSpinDirections()
    {
        var allowed = ValidSpinDirections.None;
        if (Value is { } value && !IsReadOnly && IsEffectivelyEnabled && AllowSpin && SmallChange > 0)
        {
            if (IsWrapEnabled || value < Maximum) allowed |= ValidSpinDirections.Increase;
            if (IsWrapEnabled || value > Minimum) allowed |= ValidSpinDirections.Decrease;
        }
        if (_spinner is { } spinner) spinner.ValidSpinDirection = allowed;
        if (_compactIncrease is { } increase) increase.IsEnabled = allowed.HasFlag(ValidSpinDirections.Increase);
        if (_compactDecrease is { } decrease) decrease.IsEnabled = allowed.HasFlag(ValidSpinDirections.Decrease);
    }

    private void UpdateCompactPopup()
    {
        if (SpinButtonPlacementMode != NumberBoxSpinButtonPlacementMode.Compact ||
            !IsKeyboardFocusWithin || !IsEffectivelyEnabled || IsReadOnly || !AllowSpin ||
            TopLevel.GetTopLevel(this) is null)
        {
            CloseCompactPopup();
            return;
        }

        var popup = _compactPopup ??= CreateCompactPopup();
        RefreshSpinDirections();
        popup.IsOpen = true;
    }

    private Popup CreateCompactPopup()
    {
        _compactIncrease = MakeCompactButton("\u2303", "Increase value", true);
        _compactDecrease = MakeCompactButton("\u2304", "Decrease value", false);
        _compactChrome = new Border
        {
            CornerRadius = new CornerRadius(5),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(2),
            Child = new StackPanel { Spacing = 1, Children = { _compactIncrease, _compactDecrease } },
        };
        UpdateCompactTheme();

        var popup = new Popup
        {
            Child = _compactChrome,
            PlacementTarget = this,
            Placement = PlacementMode.RightEdgeAlignedTop,
            HorizontalOffset = 3,
            ShouldUseOverlayLayer = true,
            TakesFocusFromNativeControl = false,
            IsLightDismissEnabled = false,
        };
        popup.Opened += (_, _) => SetAndRaise(IsCompactPopupOpenProperty, ref _isCompactPopupOpen, true);
        popup.Closed += (_, _) => SetAndRaise(IsCompactPopupOpenProperty, ref _isCompactPopupOpen, false);
        LogicalChildren.Add(popup);
        return popup;
    }

    private NativeButton MakeCompactButton(string glyph, string label, bool increase)
    {
        var button = new NativeButton
        {
            Content = glyph,
            Focusable = false,
            IsTabStop = false,
            MinWidth = 30,
            MinHeight = 20,
            Padding = new Thickness(2, 0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetName(button, label);
        button.Click += (_, _) =>
        {
            if (AllowSpin) Step(increase ? SmallChange : -SmallChange);
        };
        return button;
    }

    private void OnCompactAnchorPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!IsCompactPopupOpen) UpdateCompactPopup();
    }

    private void CloseCompactPopup()
    {
        if (_compactPopup is { } popup) popup.IsOpen = false;
    }

    private void UpdateCompactTheme()
    {
        if (_compactChrome is not { } chrome) return;
        bool dark = ActualThemeVariant == ThemeVariant.Dark;
        chrome.Background = Brush.Parse(dark ? "#2C2C2C" : "#F9F9F9");
        chrome.BorderBrush = Brush.Parse(dark ? "#575757" : "#D6D6D6");
    }

    private sealed class NumericTextConverter(NumberBox owner) : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not string text || string.IsNullOrWhiteSpace(text))
                return null;
            var chosen = owner.Culture ?? culture;
            if (decimal.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, chosen, out var number))
                return number;
            if (owner.AcceptsExpression && TryEvaluate(text, chosen, out number))
                return number;
            throw new FormatException("Enter a valid number or arithmetic expression.");
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is decimal number ? owner.NumberFormatter?.Invoke(number) ?? number.ToString(owner.Culture ?? culture) : null;
    }

    public static bool TryEvaluate(string source, CultureInfo culture, out decimal result)
    {
        result = 0;
        if (string.IsNullOrWhiteSpace(source) || source.Length > 4096)
            return false;
        try
        {
            var parser = new ExpressionParser(source, culture);
            var number = parser.Expression(0);
            if (parser.Peek() != '\0')
                return false;
            result = number;
            return true;
        }
        catch (Exception exception) when (exception is FormatException or OverflowException or DivideByZeroException)
        {
            return false;
        }
    }

    private sealed class ExpressionParser(string source, CultureInfo culture)
    {
        private int _offset;

        public char Peek()
        {
            while (_offset < source.Length && char.IsWhiteSpace(source[_offset])) _offset++;
            return _offset == source.Length ? '\0' : source[_offset];
        }

        private bool Eat(char c)
        {
            if (Peek() != c || _offset == source.Length) return false;
            _offset++;
            return true;
        }

        public decimal Expression(int depth)
        {
            if (depth > 64) throw new FormatException();
            decimal value = Product(depth);
            for (;;) {
                if (Eat('+')) value += Product(depth);
                else if (Eat('-')) value -= Product(depth);
                else return value;
            }
        }

        private decimal Product(int depth)
        {
            decimal value = Power(depth);
            for (;;) {
                if (Eat('*')) value *= Power(depth);
                else if (Eat('/')) value /= Power(depth);
                else return value;
            }
        }

        private decimal Power(int depth)
        {
            decimal value = Item(depth);
            while (Eat('^'))
                value = checked((decimal)Math.Pow((double)value, (double)Item(depth)));
            return value;
        }

        private decimal Item(int depth)
        {
            if (depth > 64) throw new FormatException();
            if (Eat('+')) return Item(depth + 1);
            if (Eat('-')) return -Item(depth + 1);
            if (Eat('('))
            {
                decimal value = Expression(depth + 1);
                if (!Eat(')')) throw new FormatException();
                return value;
            }
            Peek();
            int start = _offset;
            while (_offset < source.Length)
            {
                char c = source[_offset];
                if (char.IsWhiteSpace(c) || c is '(' or ')' or '*' or '/' or '^') break;
                if ((c is '+' or '-') && (_offset == start || source[_offset - 1] is not ('e' or 'E'))) break;
                _offset++;
            }
            if (!decimal.TryParse(source.AsSpan(start, _offset - start), NumberStyles.Float | NumberStyles.AllowThousands, culture, out var parsed))
                throw new FormatException();
            return parsed;
        }
    }
}
