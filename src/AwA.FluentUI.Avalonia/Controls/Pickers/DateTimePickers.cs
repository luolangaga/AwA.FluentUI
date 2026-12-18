using System;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using NativeCalendarDatePicker = global::Avalonia.Controls.CalendarDatePicker;
using NativeDatePicker = global::Avalonia.Controls.DatePicker;

namespace AwA.FluentUI.Avalonia;

/// <summary>Native wheel-based date picker with one-time default selection and a year-range helper.</summary>
public sealed class DatePicker : NativeDatePicker
{
    public static readonly StyledProperty<DateTimeOffset?> DefaultSelectedDateProperty =
        AvaloniaProperty.Register<DatePicker, DateTimeOffset?>(nameof(DefaultSelectedDate));

    protected override Type StyleKeyOverride => typeof(NativeDatePicker);

    public DateTimeOffset? DefaultSelectedDate
    {
        get => GetValue(DefaultSelectedDateProperty);
        set => SetValue(DefaultSelectedDateProperty, value);
    }

    public DatePicker()
    {
        SetYearRange(1900, 2100);
        Initialized += (_, _) =>
        {
            if (!IsSet(SelectedDateProperty) && DefaultSelectedDate is { } value)
                SetCurrentValue(SelectedDateProperty, Clamp(value));
        };
    }

    /// <summary>Sets whole-year bounds in UTC; bind directly to MinYear/MaxYear for exact native date bounds.</summary>
    public void SetYearRange(int firstYear, int lastYear)
    {
        if (firstYear is < 1 or > 9999) throw new ArgumentOutOfRangeException(nameof(firstYear));
        if (lastYear < firstYear || lastYear > 9999) throw new ArgumentOutOfRangeException(nameof(lastYear));
        var minimum = new DateTimeOffset(firstYear, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var maximum = lastYear == 9999
            ? DateTimeOffset.MaxValue
            : new DateTimeOffset(lastYear + 1, 1, 1, 0, 0, 0, TimeSpan.Zero).AddTicks(-1);
        if (minimum > MaxYear)
        {
            SetCurrentValue(MaxYearProperty, maximum);
            SetCurrentValue(MinYearProperty, minimum);
        }
        else
        {
            SetCurrentValue(MinYearProperty, minimum);
            SetCurrentValue(MaxYearProperty, maximum);
        }
    }

    private DateTimeOffset Clamp(DateTimeOffset value) => value < MinYear ? MinYear : value > MaxYear ? MaxYear : value;
}

/// <summary>Native editable date picker with binding-compatible Date and calendar range support.</summary>
public sealed class CalendarDatePicker : NativeCalendarDatePicker
{
    public static readonly DirectProperty<CalendarDatePicker, DateTime?> DateProperty =
        AvaloniaProperty.RegisterDirect<CalendarDatePicker, DateTime?>(nameof(Date),
            picker => picker.Date, (picker, value) => picker.Date = value, defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<DateTime?> DefaultDateProperty =
        AvaloniaProperty.Register<CalendarDatePicker, DateTime?>(nameof(DefaultDate));

    public static readonly StyledProperty<string> DateFormatProperty =
        AvaloniaProperty.Register<CalendarDatePicker, string>(nameof(DateFormat), "d",
            validate: value => !string.IsNullOrWhiteSpace(value));

    protected override Type StyleKeyOverride => typeof(NativeCalendarDatePicker);

    public DateTime? Date
    {
        get => SelectedDate;
        set => SetCurrentValue(SelectedDateProperty, value?.Date);
    }

    public DateTime? DefaultDate { get => GetValue(DefaultDateProperty); set => SetValue(DefaultDateProperty, value); }
    public string DateFormat { get => GetValue(DateFormatProperty); set => SetValue(DateFormatProperty, value); }

    public CalendarDatePicker()
    {
        SetDateRange(new DateTime(1900, 1, 1), new DateTime(2100, 12, 31));
        SetCurrentValue(SelectedDateFormatProperty, CalendarDatePickerFormat.Short);
        Initialized += (_, _) =>
        {
            if (!IsSet(SelectedDateProperty) && DefaultDate is { } value &&
                (!DisplayDateStart.HasValue || value.Date >= DisplayDateStart.Value) &&
                (!DisplayDateEnd.HasValue || value.Date <= DisplayDateEnd.Value) &&
                BlackoutDates?.Contains(value.Date) != true)
                Date = value;
        };
    }

    /// <summary>Sets calendar bounds and clears any selection that would sit outside them.</summary>
    public void SetDateRange(DateTime first, DateTime last)
    {
        first = first.Date;
        last = last.Date;
        if (last < first) throw new ArgumentOutOfRangeException(nameof(last));
        if (Date is { } value && (value < first || value > last)) Date = null;

        if (DisplayDateEnd is { } currentEnd && first > currentEnd)
        {
            SetCurrentValue(DisplayDateEndProperty, (DateTime?)last);
            SetCurrentValue(DisplayDateStartProperty, (DateTime?)first);
        }
        else
        {
            SetCurrentValue(DisplayDateStartProperty, (DateTime?)first);
            SetCurrentValue(DisplayDateEndProperty, (DateTime?)last);
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedDateProperty)
        {
            RaisePropertyChanged(DateProperty, change.GetOldValue<DateTime?>(), change.GetNewValue<DateTime?>());
        }
        else if (change.Property == DateFormatProperty)
        {
            if (DateFormat == "d")
                SetCurrentValue(SelectedDateFormatProperty, CalendarDatePickerFormat.Short);
            else if (DateFormat == "D")
                SetCurrentValue(SelectedDateFormatProperty, CalendarDatePickerFormat.Long);
            else
            {
                SetCurrentValue(CustomDateFormatStringProperty, DateFormat);
                SetCurrentValue(SelectedDateFormatProperty, CalendarDatePickerFormat.Custom);
            }
        }
    }
}
