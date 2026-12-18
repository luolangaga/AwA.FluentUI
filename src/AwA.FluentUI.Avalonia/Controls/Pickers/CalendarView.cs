using System;
using System.Collections.Generic;
using System.Linq;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using NativeCalendar = global::Avalonia.Controls.Calendar;

namespace AwA.FluentUI.Avalonia;

/// <summary>Native calendar with month/year/decade navigation and bounded date selection.</summary>
public sealed class CalendarView : NativeCalendar
{
    private const int MaxProgrammaticSelectionDays = 3660;

    public static readonly StyledProperty<IReadOnlyList<DateTime>> DefaultSelectedDatesProperty =
        AvaloniaProperty.Register<CalendarView, IReadOnlyList<DateTime>>(nameof(DefaultSelectedDates),
            Array.Empty<DateTime>(), validate: dates => dates is not null);

    protected override Type StyleKeyOverride => typeof(NativeCalendar);

    /// <summary>A one-time selection used only if the native selection was not explicitly set or bound.</summary>
    public IReadOnlyList<DateTime> DefaultSelectedDates
    {
        get => GetValue(DefaultSelectedDatesProperty);
        set => SetValue(DefaultSelectedDatesProperty, value);
    }

    public CalendarView()
    {
        SetDateRange(new DateTime(1900, 1, 1), new DateTime(2100, 12, 31));
        Initialized += (_, _) =>
        {
            if (SelectedDates.Count == 0 && !IsSet(SelectedDateProperty) && DefaultSelectedDates.Count > 0)
                TrySetSelectedDates(DefaultSelectedDates);
        };
    }

    /// <summary>Displays the specified day, clamped to the currently configured date bounds.</summary>
    public void SetDisplayDate(DateTime date)
    {
        date = date.Date;
        if (DisplayDateStart is { } minimum && date < minimum.Date) date = minimum.Date;
        if (DisplayDateEnd is { } maximum && date > maximum.Date) date = maximum.Date;
        SetCurrentValue(DisplayDateProperty, date);
    }

    /// <summary>Sets calendar bounds and removes selected dates that would sit outside them.</summary>
    public void SetDateRange(DateTime first, DateTime last)
    {
        first = first.Date;
        last = last.Date;
        if (last < first) throw new ArgumentOutOfRangeException(nameof(last));

        var display = DisplayDate.Date;
        foreach (var date in SelectedDates.Where(date => date.Date < first || date.Date > last).ToArray())
            SelectedDates.Remove(date);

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

        // The native bound setter clamps by month; also clamp the day when it stays in that month.
        SetDisplayDate(display);
    }

    /// <summary>
    /// Replaces selection with unique calendar days. Invalid dates or combinations leave selection unchanged.
    /// This convenience method accepts at most 3660 input days; the native collection remains available.
    /// </summary>
    public bool TrySetSelectedDates(IEnumerable<DateTime> dates)
    {
        ArgumentNullException.ThrowIfNull(dates);
        var unique = new HashSet<DateTime>();
        var requested = new List<DateTime>();
        int inspected = 0;
        foreach (var dateTime in dates)
        {
            var date = dateTime.Date;
            if (++inspected > MaxProgrammaticSelectionDays || !CanSelectDate(date)) return false;
            if (unique.Add(date)) requested.Add(date);
        }

        if (SelectedDates.SequenceEqual(requested)) return true;
        if (requested.Count == 0)
        {
            SelectedDates.Clear();
            return true;
        }

        switch (SelectionMode)
        {
            case CalendarSelectionMode.SingleDate:
                if (requested.Count != 1) return false;
                SetCurrentValue(SelectedDateProperty, (DateTime?)requested[0]);
                return true;
            case CalendarSelectionMode.SingleRange:
                var first = requested.Min();
                var last = requested.Max();
                if ((last - first).Days + 1 != requested.Count) return false;
                SelectedDates.AddRange(first, last);
                return true;
            case CalendarSelectionMode.MultipleRange:
                SelectedDates.Clear();
                foreach (var date in requested) SelectedDates.Add(date);
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Selects an inclusive range of up to 3660 days, preserving the starting endpoint as the primary date
    /// for a replacement. Additive selection is supported in MultipleRange mode only.
    /// </summary>
    public bool TrySelectRange(DateTime start, DateTime end, bool additive = false)
    {
        start = start.Date;
        end = end.Date;
        var first = start <= end ? start : end;
        var last = start <= end ? end : start;
        if (!CanSelectDate(first) || !CanSelectDate(last) ||
            (last - first).Days + 1 > MaxProgrammaticSelectionDays ||
            BlackoutDates.ContainsAny(new CalendarDateRange(first, last)) ||
            (additive && SelectionMode != CalendarSelectionMode.MultipleRange)) return false;

        if (SelectionMode == CalendarSelectionMode.SingleDate)
        {
            if (first != last) return false;
            SetCurrentValue(SelectedDateProperty, (DateTime?)first);
            return true;
        }

        if (SelectionMode == CalendarSelectionMode.MultipleRange && !additive) SelectedDates.Clear();
        SelectedDates.AddRange(start, end);
        return true;
    }

    /// <summary>Toggles one day; a change that would split a SingleRange is rejected.</summary>
    public bool TryToggleDate(DateTime date)
    {
        date = date.Date;
        if (!CanSelectDate(date)) return false;
        if (SelectionMode == CalendarSelectionMode.SingleRange)
        {
            var days = SelectedDates.Select(item => item.Date).ToHashSet();
            if (!days.Remove(date)) days.Add(date);
            if (days.Count != 0 && (days.Max() - days.Min()).Days + 1 != days.Count) return false;
            return TrySetSelectedDates(days.OrderBy(item => item));
        }

        for (var index = 0; index < SelectedDates.Count; index++)
        {
            if (SelectedDates[index].Date != date) continue;
            SelectedDates.RemoveAt(index);
            return true;
        }

        if (SelectionMode == CalendarSelectionMode.SingleDate)
            SetCurrentValue(SelectedDateProperty, (DateTime?)date);
        else
            SelectedDates.Add(date);
        return true;
    }

    /// <summary>Adds a native blackout interval without changing selection; returns false on selection conflict.</summary>
    public bool TryAddBlackoutRange(DateTime first, DateTime last)
    {
        first = first.Date;
        last = last.Date;
        if (last < first || SelectedDates.Any(day => day.Date >= first && day.Date <= last)) return false;
        BlackoutDates.Add(new CalendarDateRange(first, last));
        return true;
    }

    /// <summary>Checks the date range, selection mode, and native blackout dates.</summary>
    public bool CanSelectDate(DateTime date)
    {
        date = date.Date;
        return SelectionMode != CalendarSelectionMode.None &&
            (DisplayDateStart is not { } minimum || date >= minimum.Date) &&
            (DisplayDateEnd is not { } maximum || date <= maximum.Date) &&
            !BlackoutDates.Contains(date);
    }
}

