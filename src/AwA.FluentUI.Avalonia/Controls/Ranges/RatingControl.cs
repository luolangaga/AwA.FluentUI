using System;
using System.Globalization;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Media;

namespace AwA.FluentUI.Avalonia;

/// <summary>Retained star rating with fractional display, discrete editing, and an unset value of -1.</summary>
public class RatingControl : TemplatedControl
{
    private const double Inset = 3;
    private const double StarSize = 16;
    private const double StarGap = 4;
    private const double CaptionGap = 8;
    private static readonly Geometry Star = Geometry.Parse(
        "M8,0.8 L10.1,5.5 15.2,6 11.4,9.4 12.5,14.4 8,11.8 3.5,14.4 4.6,9.4 0.8,6 5.9,5.5 Z");

    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<RatingControl, double>(nameof(Value), -1,
            defaultBindingMode: BindingMode.TwoWay, coerce: CoerceRating);

    public static readonly StyledProperty<double> DefaultValueProperty =
        AvaloniaProperty.Register<RatingControl, double>(nameof(DefaultValue), -1);

    public static readonly StyledProperty<double> PlaceholderValueProperty =
        AvaloniaProperty.Register<RatingControl, double>(nameof(PlaceholderValue), -1, coerce: CoerceRating);

    public static readonly StyledProperty<int> InitialSetValueProperty =
        AvaloniaProperty.Register<RatingControl, int>(nameof(InitialSetValue), 1);

    public static readonly StyledProperty<int> MaxRatingProperty =
        AvaloniaProperty.Register<RatingControl, int>(nameof(MaxRating), 5,
            coerce: (_, maximum) => Math.Clamp(maximum, 1, 100));

    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<RatingControl, bool>(nameof(IsReadOnly));

    public static readonly StyledProperty<bool> IsClearEnabledProperty =
        AvaloniaProperty.Register<RatingControl, bool>(nameof(IsClearEnabled), true);

    public static readonly StyledProperty<string?> CaptionProperty =
        AvaloniaProperty.Register<RatingControl, string?>(nameof(Caption));

    public static readonly StyledProperty<IBrush?> StarFillProperty =
        AvaloniaProperty.Register<RatingControl, IBrush?>(nameof(StarFill), Brushes.DodgerBlue);

    public static readonly StyledProperty<IBrush?> StarOutlineProperty =
        AvaloniaProperty.Register<RatingControl, IBrush?>(nameof(StarOutline));

    private int? _preview;
    private IPointer? _pointer;
    private bool _keyboardFocus;

    static RatingControl()
    {
        FocusableProperty.OverrideDefaultValue<RatingControl>(true);
        ClipToBoundsProperty.OverrideDefaultValue<RatingControl>(true);
        AffectsMeasure<RatingControl>(MaxRatingProperty, CaptionProperty,
            FontFamilyProperty, FontSizeProperty, FontStyleProperty, FontWeightProperty, FontStretchProperty);
        AffectsRender<RatingControl>(ValueProperty, PlaceholderValueProperty, MaxRatingProperty,
            CaptionProperty, StarFillProperty, StarOutlineProperty, ForegroundProperty, IsEffectivelyEnabledProperty,
            FontFamilyProperty, FontSizeProperty, FontStyleProperty, FontWeightProperty, FontStretchProperty);
    }

    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double DefaultValue { get => GetValue(DefaultValueProperty); set => SetValue(DefaultValueProperty, value); }
    public double PlaceholderValue { get => GetValue(PlaceholderValueProperty); set => SetValue(PlaceholderValueProperty, value); }
    public int InitialSetValue { get => GetValue(InitialSetValueProperty); set => SetValue(InitialSetValueProperty, value); }
    public int MaxRating { get => GetValue(MaxRatingProperty); set => SetValue(MaxRatingProperty, value); }
    public bool IsReadOnly { get => GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }
    public bool IsClearEnabled { get => GetValue(IsClearEnabledProperty); set => SetValue(IsClearEnabledProperty, value); }
    public string? Caption { get => GetValue(CaptionProperty); set => SetValue(CaptionProperty, value); }
    public IBrush? StarFill { get => GetValue(StarFillProperty); set => SetValue(StarFillProperty, value); }
    public IBrush? StarOutline { get => GetValue(StarOutlineProperty); set => SetValue(StarOutlineProperty, value); }

    public event EventHandler<RatingValueChangedEventArgs>? ValueChanged;

    public RatingControl()
    {
        Initialized += (_, _) =>
        {
            if (!IsSet(ValueProperty)) SetCurrentValue(ValueProperty, DefaultValue);
        };
        DetachedFromVisualTree += (_, _) => CancelPointer();
    }

    public bool Clear()
    {
        if (!CanEdit || !IsClearEnabled || Value < 0) return false;
        SetPreview(null);
        SetCurrentValue(ValueProperty, -1d);
        return true;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var caption = CreateCaption();
        return new Size(Inset * 2 + StarsWidth + (caption is null ? 0 : CaptionGap + caption.Width),
            Inset * 2 + Math.Max(StarSize, caption?.Height ?? 0));
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        // An invisible hit surface also includes the gaps between the vector glyphs.
        context.DrawRectangle(Brushes.Transparent, null, new Rect(Bounds.Size));
        using var opacity = context.PushOpacity(IsEffectivelyEnabled ? 1 : 0.45);
        var row = StarRow;
        var outline = new Pen(StarOutline ?? Foreground ?? Brushes.Gray, 1);
        var display = _preview ?? (Value < 0 ? PlaceholderValue : Value);
        var placeholder = _preview is null && Value < 0 && PlaceholderValue >= 0;
        for (var i = 0; i < MaxRating; i++)
        {
            using var translate = context.PushTransform(Matrix.CreateTranslation(row.X + i * (StarSize + StarGap), row.Y));
            context.DrawGeometry(null, outline, Star);
            var fraction = Math.Clamp(display - i, 0, 1);
            if (fraction > 0 && StarFill is { } fill)
            {
                using var dim = context.PushOpacity(placeholder ? 0.4 : 1);
                using var clip = context.PushClip(new Rect(0, 0, fraction * StarSize, StarSize));
                context.DrawGeometry(fill, null, Star);
            }
        }

        if (CreateCaption() is { } caption)
            context.DrawText(caption, new Point(row.Right + CaptionGap, (Bounds.Height - caption.Height) / 2));

        if (_keyboardFocus && IsFocused && Bounds.Width > 2 && Bounds.Height > 2)
            context.DrawRectangle(null, new Pen(StarFill ?? outline.Brush, 1),
                new Rect(1, 1, Math.Min(Bounds.Width - 2, StarsWidth + Inset * 2 - 2), Bounds.Height - 2), 2, 2);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MaxRatingProperty)
        {
            CoerceValue(ValueProperty);
            CoerceValue(PlaceholderValueProperty);
            SetPreview(null);
        }
        else if (change.Property == ValueProperty)
        {
            var (oldValue, newValue) = change.GetOldAndNewValue<double>();
            ValueChanged?.Invoke(this, new(oldValue, newValue));
        }
        else if ((change.Property == IsReadOnlyProperty || change.Property == IsEffectivelyEnabledProperty) && !CanEdit)
        {
            CancelPointer();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !CanEdit || e.KeyModifiers != KeyModifiers.None) return;
        var initial = Math.Clamp(InitialSetValue, 1, MaxRating);
        double? next = e.Key switch
        {
            Key.Home => 0,
            Key.End => MaxRating,
            Key.Down or Key.Left => Value < 0 ? initial : Math.Ceiling(Value) - 1,
            Key.Up or Key.Right => Value < 0 ? initial : Math.Floor(Value) + 1,
            _ => null,
        };
        if (next is null) return;
        e.Handled = true;
        SetPreview(null);
        Commit(next.Value, false);
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        _keyboardFocus = e.NavigationMethod != NavigationMethod.Pointer;
        InvalidateVisual();
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        _keyboardFocus = false;
        CancelPointer();
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var position = e.GetPosition(this);
        if (e.Handled || !CanEdit || _pointer is not null || !e.Pointer.IsPrimary ||
            !StarRow.Contains(position) ||
            (e.Pointer.Type != PointerType.Touch && !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed))
            return;

        Focus(NavigationMethod.Pointer);
        _pointer = e.Pointer;
        e.Pointer.Capture(this);
        SetPreview(StarAt(position.X, allowBeforeFirst: false));
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!CanEdit || !e.Pointer.IsPrimary) return;
        var position = e.GetPosition(this);
        if (ReferenceEquals(e.Pointer, _pointer))
        {
            SetPreview(StarAt(position.X, allowBeforeFirst: true));
            e.Handled = true;
        }
        else if (_pointer is null && e.Pointer.Type != PointerType.Touch)
        {
            SetPreview(StarRow.Contains(position) ? StarAt(position.X, allowBeforeFirst: false) : null);
        }
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (_pointer is null) SetPreview(null);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!ReferenceEquals(_pointer, e.Pointer) || (e.Pointer.Type != PointerType.Touch && e.InitialPressMouseButton != MouseButton.Left)) return;
        var next = StarAt(e.GetPosition(this).X, allowBeforeFirst: true);
        CancelPointer();
        if (CanEdit) Commit(next, true);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (ReferenceEquals(_pointer, e.Pointer)) CancelPointer();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new RatingPeer(this);

    private bool CanEdit => IsEffectivelyEnabled && !IsReadOnly;
    private double StarsWidth => MaxRating * StarSize + (MaxRating - 1) * StarGap;
    private Rect StarRow => new(Inset, Math.Max(0, (Bounds.Height - StarSize) / 2), StarsWidth, StarSize);

    private static double CoerceRating(AvaloniaObject owner, double value) =>
        value < 0 || !double.IsFinite(value) ? -1 : Math.Clamp(value, 1, ((RatingControl)owner).MaxRating);

    private FormattedText? CreateCaption() => Caption is not { Length: > 0 } caption ? null :
        new FormattedText(caption, CultureInfo.CurrentCulture, FlowDirection,
            new Typeface(FontFamily, FontStyle, FontWeight, FontStretch), FontSize, Foreground ?? Brushes.Gray);

    private int StarAt(double x, bool allowBeforeFirst) => x < Inset && allowBeforeFirst ? 0 :
        1 + (int)Math.Clamp(Math.Floor((x - Inset) / (StarSize + StarGap)), 0, MaxRating - 1);

    private void SetPreview(int? value)
    {
        if (_preview == value) return;
        _preview = value;
        InvalidateVisual();
    }

    private void CancelPointer()
    {
        var pointer = _pointer;
        _pointer = null;
        if (pointer is not null && ReferenceEquals(pointer.Captured, this)) pointer.Capture(null);
        SetPreview(null);
    }

    private void Commit(double next, bool allowRepeatClear)
    {
        if (next <= 0 && Value < 0) return;
        if (next <= 0 || (allowRepeatClear && IsClearEnabled && next == Value))
            next = IsClearEnabled ? -1 : 1;
        SetCurrentValue(ValueProperty, next);
    }

    private sealed class RatingPeer : ControlAutomationPeer, IRangeValueProvider
    {
        private readonly RatingControl _owner;

        public RatingPeer(RatingControl owner) : base(owner)
        {
            _owner = owner;
            _owner.PropertyChanged += (_, change) =>
            {
                if (change.Property == ValueProperty)
                {
                    var (oldValue, newValue) = change.GetOldAndNewValue<double>();
                    RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty,
                        Math.Max(0, oldValue), Math.Max(0, newValue));
                }
                else if (change.Property == MaxRatingProperty)
                {
                    var (oldValue, newValue) = change.GetOldAndNewValue<int>();
                    RaisePropertyChangedEvent(RangeValuePatternIdentifiers.MaximumProperty, (double)oldValue, (double)newValue);
                }
            };
        }

        protected override string GetClassNameCore() => nameof(RatingControl);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;
        protected override string? GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrEmpty(name) ? _owner.Caption : name;
        }

        public bool IsReadOnly => !_owner.CanEdit;
        public double Minimum => 0;
        public double Maximum => _owner.MaxRating;
        public double SmallChange => 1;
        public double LargeChange => 1;
        public double Value => Math.Max(0, _owner.Value);

        public void SetValue(double value)
        {
            if (!_owner.CanEdit || (value == 0 && !_owner.IsClearEnabled))
                throw new InvalidOperationException("The requested rating is not editable.");
            if (!double.IsFinite(value) || value < Minimum || value > Maximum || value is > 0 and < 1)
                throw new ArgumentOutOfRangeException(nameof(value));
            _owner.SetCurrentValue(ValueProperty, value == 0 ? -1d : value);
        }
    }
}

/// <summary>Compatibility name matching the original AwA FluentUI input control.</summary>
public sealed class Rating : RatingControl { }

public sealed class RatingValueChangedEventArgs(double oldValue, double newValue) : EventArgs
{
    public double OldValue { get; } = oldValue;
    public double NewValue { get; } = newValue;
}

