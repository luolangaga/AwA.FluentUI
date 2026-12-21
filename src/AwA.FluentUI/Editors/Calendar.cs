using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.Platform;
using AwAUI.UI;
using UiText = AwAUI.UI.Text;

namespace AwA.FluentUI;

public enum CalendarViewSelectionMode { None, Single, Multiple }
public enum CalendarViewDisplayMode { Month, Year, Decade }

public sealed partial class CalendarView : AwAUI.Controls.Control
{
    private DateTime? _cursor;
    private CalendarViewDisplayMode? _mode;
    private IReadOnlyList<DateTime>? _selected;
    private readonly Ref<Element> _active = new();
    private bool _focus;
    // Roughly two day rows of intentional movement instead of one page per pixel packet.
    private const double PreciseWheelPageDistance = 80;
    private static readonly TimeSpan PreciseWheelQuietTime = TimeSpan.FromMilliseconds(180);
    private TimeSpan? _lastPreciseWheel;
    private double _preciseWheelDistance;
    private bool _preciseWheelPaged;
    public CalendarViewSelectionMode SelectionMode { get; set; } = CalendarViewSelectionMode.Single;
    public CalendarViewDisplayMode DisplayMode { get; set; }
    public Action<CalendarViewDisplayMode>? DisplayModeChanged { get; set; }
    public DateTime MinDate { get; set; } = new(1900, 1, 1);
    public DateTime MaxDate { get; set; } = new(2100, 12, 31);
    public DateTime? DisplayDate { get; set; }
    public Action<DateTime>? DisplayDateChanged { get; set; }
    public IReadOnlyList<DateTime>? SelectedDates { get; set; }
    public IReadOnlyList<DateTime> DefaultSelectedDates { get; set; } = [];
    public Action<IReadOnlyList<DateTime>>? SelectedDatesChanged { get; set; }
    public Func<DateTime, bool>? IsBlackout { get; set; }
    public Func<DateTime, string?>? DensityColor { get; set; }
    public DayOfWeek FirstDayOfWeek { get; set; }
    public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;
    public int NumberOfWeeksInView { get; set; } = 6;
    public bool IsTodayHighlighted { get; set; } = true;
    public bool IsOutOfScopeEnabled { get; set; } = true;
    public bool IsGroupLabelVisible { get; set; }
    public bool IsEnabled { get; set; } = true;
    private IReadOnlyList<DateTime> Selection => SelectedDates ?? _selected ?? DefaultSelectedDates;
    private DateTime Lower => (MinDate < MaxDate ? MinDate : MaxDate).Date;
    private DateTime Upper => (MinDate < MaxDate ? MaxDate : MinDate).Date;
    private DateTime Clamp(DateTime date) => date < Lower ? Lower : date > Upper ? Upper : date.Date;
    private CalendarViewDisplayMode Mode => _mode ?? DisplayMode;
    public void SetDisplayDate(DateTime value)
    {
        _cursor = Clamp(value);
        DisplayDateChanged?.Invoke(_cursor.Value);
        Invalidate();
    }
    private void ChangeMode(CalendarViewDisplayMode mode)
    {
        ResetPreciseWheel();
        _mode = mode;
        DisplayModeChanged?.Invoke(mode);
        Invalidate();
    }
    private void Choose(DateTime date)
    {
        SetDisplayDate(date);
        if (Mode != CalendarViewDisplayMode.Month) { ChangeMode(Mode - 1); return; }
        if (SelectionMode == CalendarViewSelectionMode.None || IsBlackout?.Invoke(date) == true) return;
        var dates = Selection.Select(d => d.Date).Distinct().ToList();
        if (!dates.Remove(date))
        {
            if (SelectionMode == CalendarViewSelectionMode.Single) dates.Clear();
            dates.Add(date);
        }
        _selected = dates;
        SelectedDatesChanged?.Invoke(dates);
        Invalidate();
    }
    private static DateTime Shift(DateTime source, int months)
    {
        int index = (source.Year - 1) * 12 + source.Month - 1;
        return source.AddMonths(Math.Clamp(months, -index, 9999 * 12 - index - 1));
    }
    private void ResetPreciseWheel()
    {
        _lastPreciseWheel = null;
        _preciseWheelDistance = 0;
        _preciseWheelPaged = false;
    }

    private int WheelPage(WheelEvent e)
    {
        if (!IsEnabled || e.DefaultPrevented) return 0;

        // Windows Direct Manipulation provides explicit finger and inertia phases.
        // Momentum can outlast the swipe; it must not create additional page changes.
        if (e.MomentumPhase != ScrollPhase.None)
        {
            if (e.DeltaY != 0) e.PreventDefault();
            return 0;
        }

        var phase = e.ScrollPhase;
        if (phase is ScrollPhase.MayBegin or ScrollPhase.Began or ScrollPhase.Ended or ScrollPhase.Cancelled)
            ResetPreciseWheel();
        if (phase is ScrollPhase.MayBegin or ScrollPhase.Ended or ScrollPhase.Cancelled)
        {
            if (e.DeltaY != 0) e.PreventDefault();
            return 0;
        }

        var dy = e.DeltaY;
        if (!float.IsFinite(dy) || dy == 0) return 0;
        if (!e.IsPrecise && phase == ScrollPhase.None)
        {
            ResetPreciseWheel();
            e.PreventDefault();
            return Math.Sign(dy); // Preserve a normal wheel notch as one calendar page.
        }

        // Browser and legacy Win32 streams often lack phases, so group closely-spaced
        // packets as one gesture. Moving sideways should not count as a page swipe.
        if (phase == ScrollPhase.None && (_lastPreciseWheel is not { } last ||
            e.Timestamp < last || e.Timestamp - last >= PreciseWheelQuietTime))
            ResetPreciseWheel();
        _lastPreciseWheel = e.Timestamp;
        if (Math.Abs(dy) <= Math.Abs(e.DeltaX)) return 0;
        e.PreventDefault();
        if (_preciseWheelPaged) return 0;

        _preciseWheelDistance += dy;
        if (Math.Abs(_preciseWheelDistance) < PreciseWheelPageDistance) return 0;
        _preciseWheelPaged = true;
        return Math.Sign(_preciseWheelDistance);
    }

    protected override Node Build()
    {
        var cursor = Clamp(_cursor ?? DisplayDate ?? (Selection.Count == 0 ? DateTime.Today : Selection[0]));
        int decade = cursor.Year / 10 * 10;
        int span = Mode switch { CalendarViewDisplayMode.Month => 1, CalendarViewDisplayMode.Year => 12, _ => 120 };
        var title = Mode switch
        {
            CalendarViewDisplayMode.Month => cursor.ToString("Y", Culture),
            CalendarViewDisplayMode.Year => cursor.Year.ToString(Culture),
            _ => $"{Math.Max(1, decade)} – {decade + 9}"
        };
        var caption = EditorField.ActionButton(title, title, () => ChangeMode(Mode + 1), !IsEnabled || span == 120);
        caption.Class = "afu-action afu-caption";
        var first = span == 1 ? new DateTime(cursor.Year, cursor.Month, 1) : new DateTime(span == 12 ? cursor.Year : Math.Max(1, decade), 1, 1);
        var last = span == 1 ? new DateTime(cursor.Year, cursor.Month, DateTime.DaysInMonth(cursor.Year, cursor.Month)) : new DateTime(span == 12 ? cursor.Year : decade + 9, 12, 31);
        void Move(int direction) => SetDisplayDate(Shift(cursor, span * direction));
        var root = Apply(new Div { Role = Role.Group, Children = [new Div { Class = "afu-row afu-calendar-head", Children = [
            caption, EditorField.ActionButton("⌃", "上一页", () => Move(-1), !IsEnabled || first <= Lower),
            EditorField.ActionButton("⌄", "下一页", () => Move(1), !IsEnabled || last >= Upper)] }] }, "afu-calendar");
        root.AriaLabel = AriaLabel ?? title;
        var grid = new Div { Class = "afu-calendar-grid", Role = Role.Grid, Key = $"{first.Ticks}-{span}" };
        grid.OnWheel = e =>
        {
            var direction = WheelPage(e);
            if ((direction > 0 && last < Upper) || (direction < 0 && first > Lower)) Move(direction);
        };
        grid.OnKeyDown = e =>
        {
            if (!IsEnabled) return;
            int amount = e.Key switch { "ArrowLeft" => -1, "ArrowRight" => 1, "ArrowUp" => span == 1 ? -7 : -4,
                "ArrowDown" => span == 1 ? 7 : 4, _ => 0 };
            if (amount == 0 && e.Key is not ("Home" or "End" or "PageUp" or "PageDown")) return;
            e.PreventDefault();
            _focus = true;
            SetDisplayDate(e.Key switch
            {
                "Home" => first, "End" => last, "PageUp" => Shift(cursor, -span), "PageDown" => Shift(cursor, span),
                _ => span == 1 ? DateOnly.FromDayNumber(Math.Clamp(DateOnly.FromDateTime(cursor).DayNumber + amount, 0, DateOnly.MaxValue.DayNumber)).ToDateTime(default)
                    : Shift(cursor, amount * (span == 12 ? 1 : 12))
            });
        };
        void Cell(Div row, DateTime day, string value, bool outside, bool active, bool unavailable)
        {
            var blackout = span == 1 && IsBlackout?.Invoke(day) == true;
            var today = IsTodayHighlighted && span == 1 && day == DateTime.Today;
            bool selected = span == 1 ? Selection.Any(d => d.Date == day) : active;
            var button = EditorField.ActionButton(value, span == 1 ? day.ToString("D", Culture) : value,
                () => Choose(day), !IsEnabled || unavailable || blackout || outside && !IsOutOfScopeEnabled);
            button.Class = "afu-day" + (span == 1 ? "" : " afu-period");
            button.Role = Role.Cell;
            button.TabIndex = active ? 0 : -1;
            if (active) button.Ref = _active;
            button.Attributes["aria-selected"] = selected ? "true" : "false";
            button.Attributes["data-outside"] = outside ? "true" : null;
            button.Attributes["data-blackout"] = blackout ? "true" : null;
            button.Attributes["aria-current"] = today ? "date" : null;
            if (span == 1 && DensityColor?.Invoke(day) is { } color)
                button.Children.Add(new Div { Style = $"position:absolute; bottom:4px; height:3px; width:12px; border-radius:2px; background-color:{color};" });
            row.Children.Add(button);
        }
        if (span == 1)
        {
            var weekdays = new Div { Class = "afu-row" };
            for (int i = 0; i < 7; i++) weekdays.Children.Add(new UiText(Culture.DateTimeFormat.ShortestDayNames[((int)FirstDayOfWeek + i) % 7]) { Class = "afu-weekday" });
            grid.Children.Add(weekdays);
            int daysBefore = (7 + (int)first.DayOfWeek - (int)FirstDayOfWeek) % 7;
            int weeks = Math.Clamp(NumberOfWeeksInView, 2, 8);
            int offset = Math.Max(0, (cursor.Day - 1 + daysBefore) / 7 - weeks + 1) * 7 - daysBefore;
            for (int week = 0; week < weeks; week++)
            {
                var row = new Div { Class = "afu-row", Role = Role.Row };
                for (int i = 0; i < 7; i++, offset++)
                {
                    int number = DateOnly.FromDateTime(first).DayNumber + offset;
                    if (number < 0 || number > DateOnly.MaxValue.DayNumber) { row.Children.Add(new Div { Class = "afu-day" }); continue; }
                    var day = DateOnly.FromDayNumber(number).ToDateTime(default);
                    Cell(row, day, IsGroupLabelVisible && day.Day == 1 ? day.ToString("MMM", Culture) : day.Day.ToString(Culture),
                        day.Month != cursor.Month, cursor == day, day < Lower || day > Upper);
                }
                grid.Children.Add(row);
            }
        }
        else
        {
            for (int r = 0; r < 3; r++)
            {
                var row = new Div { Class = "afu-row", Role = Role.Row };
                for (int i = r * 4; i < r * 4 + 4; i++)
                {
                    int year = span == 12 ? cursor.Year : decade - 1 + i;
                    if (year < 1 || year > 9999) { row.Children.Add(new Div { Class = "afu-day" }); continue; }
                    int month = span == 12 ? i + 1 : cursor.Month;
                    var date = DatePicker.Adjust(year, month, cursor.Day);
                    bool disabled = span == 12 ? new DateTime(year, month, 1) > Upper || new DateTime(year, month, DateTime.DaysInMonth(year, month)) < Lower : year < Lower.Year || year > Upper.Year;
                    Cell(row, date, span == 12 ? date.ToString("MMM", Culture) : year.ToString(Culture),
                        span == 120 && i is 0 or 11, date == cursor, disabled);
                }
                grid.Children.Add(row);
            }
        }
        root.Children.Add(grid);
        UseEffect(() => { if (_focus) { _focus = false; _active.Current?.Focus(); } return null; }, cursor, Mode, _focus);
        return root;
    }
}

public sealed partial class CalendarDatePicker : PickerField
{
    private DateTime? _selection;
    private bool _changed;
    public DateTime? Date { get; set; }
    public DateTime? DefaultDate { get; set; }
    public DateTime MinDate { get; set; } = new(1900, 1, 1);
    public DateTime MaxDate { get; set; } = new(2100, 12, 31);
    public DayOfWeek FirstDayOfWeek { get; set; }
    public string DateFormat { get; set; } = "d";
    public Action<DateTime?>? DateChanged { get; set; }
    public Func<DateTime, bool>? IsBlackout { get; set; }
    public bool IsTodayHighlighted { get; set; } = true;
    public bool IsOutOfScopeEnabled { get; set; } = true;
    protected override Node Build()
    {
        DateTime? current = Date ?? (_changed ? _selection : DefaultDate);
        var text = current?.ToString(DateFormat, Culture) ?? PlaceholderText ?? "选择日期";
        var field = Picker([new UiText(text) { Style = "flex:1; padding-left:10px; text-align:left;" },
            new UiText("\uE787") { Class = "afu-glyph" }], text, () => new CalendarView
        {
            Culture = Culture, MinDate = MinDate, MaxDate = MaxDate, FirstDayOfWeek = FirstDayOfWeek,
            IsTodayHighlighted = IsTodayHighlighted, IsOutOfScopeEnabled = IsOutOfScopeEnabled,
            IsBlackout = IsBlackout, SelectedDates = current.HasValue ? [current.Value] : [],
            SelectedDatesChanged = dates =>
            {
                _changed = true;
                _selection = dates.Count == 0 ? null : dates[0];
                DateChanged?.Invoke(_selection);
                Open(false);
            }
        }, popupClass: "afu-calendar-picker-popup", sideOffset: 7);
        field.Class += " afu-calendar-date-field";
        return field;
    }
}
