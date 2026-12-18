using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.Platform;
using AwAUI.UI;
using Native = AwAUI.Controls;
using UiButton = AwAUI.UI.Button;
using UiText = AwAUI.UI.Text;

namespace AwA.FluentUI;

public abstract partial class EditorField : Native.Control
{
    public string? Header { get; set; }
    public Node? HeaderTemplate { get; set; }
    public string? Description { get; set; }
    public string? PlaceholderText { get; set; }
    public bool IsEnabled { get; set; } = true;

    /// <summary>Show the WinUI text command menu on right click (cut/copy/paste/select all/undo/redo).</summary>
    public bool IsTextContextMenuEnabled { get; set; } = true;

    bool _menuOpen;
    float _menuX;
    float _menuY;
    readonly Ref<Element> _menuRef = new();
    bool _menuCanEdit;
    bool _menuCanCopy = true;
    bool _menuHasSelection;

    /// <summary>
    /// Wraps the editable surface with the right-click command menu. Commands are dispatched as the
    /// standard editing shortcuts so they reuse the input manager's clipboard and undo history.
    /// </summary>
    protected Div Field(Node body)
    {
        var root = Apply(new Div(), "afu-field");
        root.Attributes["aria-disabled"] = IsEnabled ? null : "true";
        if (HeaderTemplate is { } template) root.Children.Add(template);
        else if (!string.IsNullOrEmpty(Header)) root.Children.Add(new UiText(Header));
        root.Children.Add(body);
        if (!string.IsNullOrEmpty(Description)) root.Children.Add(new UiText(Description) { Class = "afu-note" });
        return root;
    }
    protected Node WithTextMenu(Div body, ElementNode? input, Func<InputElement?> editor, bool canEdit = true, bool isReadOnly = false, bool canCopy = true)
    {
        if (!IsTextContextMenuEnabled) return body;
        // Listen on the editable element itself: pointer events on the inner input do not reach the wrapper.
        if (input is not null)
            input.OnPointerDown = e =>
            {
                if (!IsEnabled || e.Button != PointerButtons.Right) return;
                e.PreventDefault();
                if (editor() is not { } target) return;
                // Focus first: the commands are dispatched as editing shortcuts and need the caret target.
                target.Focus(new FocusOptions { Origin = FocusOrigin.Pointer, PreventScroll = true });
                OpenMenu(e.Position.X, e.Position.Y, target, canEdit && !isReadOnly, canCopy);
            };
        // The menu is always in the tree; opening only rebuilds once (to show it), closing just hides it so
        // the editor keeps its caret, selection and undo history.
        return new Div { Class = "afu-menu-host", Children = [body, Menu(editor)] };
    }

    void OpenMenu(float x, float y, InputElement target, bool canEdit, bool canCopy)
    {
        _menuOpen = true;
        _menuX = x;
        _menuY = y;
        _menuCanEdit = canEdit && IsEnabled;
        _menuCanCopy = canCopy;
        _menuHasSelection = canCopy && target.SelectionEnd > target.SelectionStart;
        Invalidate();
    }

    void CloseMenu()
    {
        if (!_menuOpen) return;
        _menuOpen = false;
        _menuRef.Current?.SetStyleOverride("display", "none");
    }

    Node Menu(Func<InputElement?> editor)
    {
        NodeList items = [
            Item("剪切", "剪切 (Ctrl+X)", PhysicalKey.KeyX, editor, enabled: _menuCanEdit && _menuHasSelection),
            Item("复制", "复制 (Ctrl+C)", PhysicalKey.KeyC, editor, enabled: _menuHasSelection),
            Item("粘贴", "粘贴 (Ctrl+V)", PhysicalKey.KeyV, editor, enabled: _menuCanEdit),
            new Div { Class = "afu-menu-sep" },
            Item("全选", "全选 (Ctrl+A)", PhysicalKey.KeyA, editor, enabled: true),
            Item("撤销", "撤销 (Ctrl+Z)", PhysicalKey.KeyZ, editor, enabled: _menuCanEdit),
            Item("重做", "重做 (Ctrl+Y)", PhysicalKey.KeyY, editor, enabled: _menuCanEdit),
        ];
        return new Div
        {
            Ref = _menuRef,
            Class = "afu-menu",
            Style = _menuOpen
                ? FormattableString.Invariant($"left:{_menuX:0.#}px;top:{_menuY:0.#}px;")
                : "display:none",
            Role = Role.Menu,
            Children = items
        };
    }

    Node Item(string text, string label, PhysicalKey key, Func<InputElement?> editor, bool enabled)
    {
        var button = new UiButton
        {
            Class = "afu-menu-item", Disabled = !enabled, AriaLabel = label,
            Children = [new UiText(text)],
            // Rebuilds while the menu opens can drop focus, so the target is focused again before the
            // command is dispatched as the standard editing shortcut.
            OnClick = _ => { editor()?.Focus(); SendShortcut(key); CloseMenu(); }
        };
        button.Attributes["type"] = "button";
        // Keep the caret and selection in the field: taking focus would lose the editing target.
        button.OnPointerDown = e => e.PreventDefault();
        return button;
    }

    void SendShortcut(PhysicalKey key)
    {
        if (Root?.Input is not { } input) return;
        string logical = KeyLogical(key);
        input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, KeyModifiers.Control, false, 0, TimeSpan.Zero, logical));
        input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, KeyModifiers.Control, false, 0, TimeSpan.Zero, logical));
    }

    static string KeyLogical(PhysicalKey key) => key switch
    {
        PhysicalKey.KeyA => "a", PhysicalKey.KeyC => "c", PhysicalKey.KeyV => "v",
        PhysicalKey.KeyX => "x", PhysicalKey.KeyY => "y", PhysicalKey.KeyZ => "z",
        _ => ""
    };
    internal static UiButton ActionButton(string text, string label, Action click, bool disabled = false) => new()
    {
        Class = "afu-action", AriaLabel = label, Disabled = disabled,
        Children = [new UiText(text)], OnClick = e => { if (!disabled && !e.DefaultPrevented) click(); },
        Attributes = { ["type"] = "button" }
    };
}

/// <summary>Seven visible rows regardless of source size. Looping is optional for bounded fields.</summary>
public sealed partial class PickerColumn : Native.Control
{
    private int? _index;
    private long? _drag;
    private float _startY, _wheel;
    private bool _moved;
    private int _direction, _revision;
    public IReadOnlyList<string> Items { get; set; } = [];
    public int? SelectedIndex { get; set; }
    public int DefaultSelectedIndex { get; set; }
    public bool ShouldLoop { get; set; } = true;
    internal int VisibleNeighbors { get; set; } = 3;
    public bool IsEnabled { get; set; } = true;
    public string? AutomationName { get; set; }
    public Action<int>? SelectionChanged { get; set; }
    public Action<int>? MoveFocus { get; set; }
    private int Normalize(int index) => Items.Count == 0 ? -1 : ShouldLoop
        ? ((index % Items.Count) + Items.Count) % Items.Count : Math.Clamp(index, 0, Items.Count - 1);
    public int GetSelectedIndex() => Normalize(SelectedIndex ?? _index ?? DefaultSelectedIndex);
    public void Step(int delta)
    {
        if (!IsEnabled || Items.Count == 0) return;
        int next = Normalize(GetSelectedIndex() + delta);
        if (GetSelectedIndex() == next) return;
        _direction = Math.Sign(delta);
        _revision++;
        _index = next;
        SelectionChanged?.Invoke(next);
        Invalidate();
    }

    protected override Node Build()
    {
        int index = GetSelectedIndex();
        var root = Apply(new Div
        {
            Role = Role.ListBox, TabIndex = IsEnabled ? 0 : -1,
            OnKeyDown = e =>
            {
                if (!IsEnabled) return;
                switch (e.Key)
                {
                    case "Home": Step(-index); break;
                    case "End": Step(Items.Count - 1 - index); break;
                    case "ArrowUp": Step(-1); break;
                    case "ArrowDown": Step(1); break;
                    case "PageUp": Step(-5); break;
                    case "PageDown": Step(5); break;
                    case "ArrowLeft": MoveFocus?.Invoke(-1); break;
                    case "ArrowRight": MoveFocus?.Invoke(1); break;
                    default: return;
                }
                e.PreventDefault();
            },
            OnWheel = e =>
            {
                if (!IsEnabled || e.DeltaY == 0) return;
                e.PreventDefault();
                _wheel += e.IsPrecise ? e.DeltaY : Math.Sign(e.DeltaY) * 40;
                int delta = (int)(_wheel / 40);
                _wheel -= 40 * delta;
                Step(delta);
            },
            OnPointerDown = e =>
            {
                if (!IsEnabled || !e.IsPrimary) return;
                _startY = e.Position.Y;
                _drag = e.PointerId;
                _moved = false;
                e.CurrentTarget?.Focus();
            },
            OnPointerMove = e =>
            {
                if (_drag != e.PointerId) return;
                int delta = (int)Math.Round((_startY - e.Position.Y) / 40);
                if (delta == 0) return;
                _moved = true;
                e.CurrentTarget?.SetPointerCapture(e.PointerId);
                _startY -= delta * 40;
                Step(delta);
            },
            OnPointerUp = e => { _drag = null; e.CurrentTarget?.ReleasePointerCapture(e.PointerId); },
            OnPointerLeave = _ => { if (!_moved) _drag = null; }, OnPointerCancel = _ => _drag = null
        }, "afu-wheel");
        root.AriaLabel = AriaLabel ?? AutomationName;
        root.Attributes["aria-disabled"] = IsEnabled ? null : "true";
        for (int row = -VisibleNeighbors; row <= VisibleNeighbors; row++)
        {
            int offset = row, position = index + row;
            bool empty = index < 0 || (!ShouldLoop && (position < 0 || position >= Items.Count));
            string value = empty ? "" : Items[Normalize(position)];
            var item = new Div
            {
                Class = "afu-wheel-item", Role = Role.Option, AriaLabel = value,
                Children = [new UiText(value) { Key = _revision, Class = _direction > 0 ? "afu-roll-up" : _direction < 0 ? "afu-roll-down" : "" }],
                OnClick = e => { if (!empty && !_moved && !e.DefaultPrevented) Step(offset); }
            };
            item.Attributes["aria-selected"] = row == 0 && !empty ? "true" : "false";
            root.Children.Add(item);
        }
        return root;
    }
}

public sealed partial class DateTimePickerFlyout : Native.Control
{
    public IReadOnlyList<PickerColumn> Columns { get; set; } = [];
    public Action? Accepted { get; set; }
    public Action? Dismissed { get; set; }
    public Action<bool>? Closed { get; set; }
    private void Close(bool accept)
    {
        if (accept) Accepted?.Invoke(); else Dismissed?.Invoke();
        Closed?.Invoke(accept);
    }
    protected override Node Build()
    {
        var list = new Div { Class = "afu-row" };
        foreach (var column in Columns)
        {
            int index = list.Children.Count;
            column.Ref ??= new Ref<Element>();
            column.MoveFocus = delta => Columns[Math.Clamp(index + delta, 0, Columns.Count - 1)].Ref?.Current?.Focus();
            list.Children.Add(column);
        }
        return Apply(new Div
        {
            Role = Role.Dialog, OnKeyDown = e =>
            {
                if (e.DefaultPrevented || e.Key is not ("Enter" or "Escape") || e.Target?.Role == Role.Button) return;
                e.PreventDefault();
                Close(e.Key == "Enter");
            },
            Children = [list, new Div { Class = "afu-commit", Children = [
                EditorField.ActionButton("✓", "确认", () => Close(true)),
                EditorField.ActionButton("×", "取消", () => Close(false))] }]
        }, "afu-flyout");
    }
}

public abstract partial class PickerField : EditorField
{
    private readonly Ref<Element> _anchor = new();
    private bool _open;
    public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;
    public bool? IsOpen { get; set; }
    public Action<bool>? IsOpenChanged { get; set; }
    protected virtual void StartSelection() { }
    protected void Open(bool value)
    {
        if (value) StartSelection();
        _open = value;
        IsOpenChanged?.Invoke(value);
        Invalidate();
    }
    protected Div Picker(NodeList parts, string label, Func<Node> popup, string? popupClass = null, float sideOffset = 4, string? triggerClass = null)
    {
        bool open = IsEnabled && (IsOpen ?? _open);
        var trigger = new UiButton
        {
            Class = triggerClass is null ? "afu-picker" : "afu-picker " + triggerClass, Disabled = !IsEnabled, Ref = _anchor, AriaLabel = AriaLabel ?? Header ?? label,
            Children = parts, OnClick = _ => Open(!open),
            OnKeyDown = e => { if (IsEnabled && e.Key == "ArrowDown") { e.PreventDefault(); Open(true); } }
        };
        trigger.Attributes["aria-haspopup"] = "dialog";
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";
        return Field(new Fragment([trigger, new Native.Popup
        {
            Anchor = _anchor, IsOpen = open, AriaLabel = label, Class = popupClass is null ? "afu-popup" : "afu-popup " + popupClass, SideOffset = sideOffset,
            IsOpenChanged = Open, DismissOnFocusOutside = true, Content = popup()
        }]));
    }
    protected static Node Part(string text, int weight = 1) => new Div
    {
        Class = "afu-part", Style = $"flex: {weight};", Children = [new UiText(text)]
    };
}

public sealed partial class DatePicker : PickerField
{
    private DateTime? _selection, _draft;
    public int MinYear { get; set; } = 1900;
    public int MaxYear { get; set; } = 2100;
    public bool YearVisible { get; set; } = true;
    public bool MonthVisible { get; set; } = true;
    public bool DayVisible { get; set; } = true;
    public DateTime? SelectedDate { get; set; }
    public DateTime? DefaultSelectedDate { get; set; }
    public Action<DateTime?>? SelectedDateChanged { get; set; }
    public Action<DateTime>? DateChanged { get; set; }
    private DateTime? Current => SelectedDate ?? _selection ?? DefaultSelectedDate;
    private int First => Math.Clamp(Math.Min(MinYear, MaxYear), 1, 9999);
    private int Last => Math.Clamp(Math.Max(MinYear, MaxYear), 1, 9999);
    protected override void StartSelection() => _draft = Current ?? DateTime.Today;
    internal static DateTime Adjust(int year, int month, int day) => new(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));
    protected override Node Build()
    {
        var source = _draft ?? Current ?? DateTime.Today;
        var date = Adjust(Math.Clamp(source.Year, First, Last), source.Month, source.Day);
        var parts = new NodeList();
        var columns = new List<PickerColumn>();
        void Change(int y, int m, int d) { _draft = Adjust(y, m, d); Invalidate(); }
        string pattern = Culture.DateTimeFormat.ShortDatePattern;
        foreach (char field in "yMd".OrderBy(c => pattern.IndexOf(c)))
        {
            switch (field)
            {
                case 'y' when YearVisible:
                    parts.Add(Part(Current?.ToString("yyyy", Culture) ?? "年"));
                    columns.Add(new PickerColumn { Key = "year", Items = Enumerable.Range(First, Last - First + 1).Select(i => i.ToString(Culture)).ToArray(),
                        ShouldLoop = false, SelectedIndex = date.Year - First, AutomationName = "年", SelectionChanged = i => Change(i + First, date.Month, date.Day) });
                    break;
                case 'M' when MonthVisible:
                    parts.Add(Part(Current?.ToString("MMMM", Culture) ?? "月", 2));
                    columns.Add(new PickerColumn { Key = "month", Items = Culture.DateTimeFormat.MonthNames.Take(12).ToArray(), Style = "flex: 2;",
                        SelectedIndex = date.Month - 1, AutomationName = "月", SelectionChanged = i => Change(date.Year, i + 1, date.Day) });
                    break;
                case 'd' when DayVisible:
                    parts.Add(Part(Current?.Day.ToString(Culture) ?? "日"));
                    columns.Add(new PickerColumn { Key = "day", Items = Enumerable.Range(1, DateTime.DaysInMonth(date.Year, date.Month)).Select(i => i.ToString(Culture)).ToArray(),
                        SelectedIndex = date.Day - 1, AutomationName = "日", SelectionChanged = i => Change(date.Year, date.Month, i + 1) });
                    break;
            }
        }
        return Picker(parts, "选择日期", () => new DateTimePickerFlyout
        {
            Columns = columns, Accepted = () =>
            {
                if (Current?.Date == date) return;
                _selection = date;
                SelectedDateChanged?.Invoke(date);
                DateChanged?.Invoke(date);
            }, Closed = _ => Open(false)
        });
    }
}

public sealed partial class TimePicker : PickerField
{
    private TimeSpan? _selection, _draft;
    public TimeSpan? SelectedTime { get; set; }
    public TimeSpan? DefaultSelectedTime { get; set; }
    public Action<TimeSpan?>? SelectedTimeChanged { get; set; }
    public Action<TimeSpan>? TimeChanged { get; set; }
    public int MinuteIncrement { get; set; } = 1;
    public string ClockIdentifier { get; set; } = Native.ClockIdentifiers.TwentyFourHourClock;
    private TimeSpan? Current => SelectedTime ?? _selection ?? DefaultSelectedTime;
    protected override void StartSelection() => _draft = Current ?? DateTime.Now.TimeOfDay;
    protected override Node Build()
    {
        bool half = ClockIdentifier == Native.ClockIdentifiers.TwelveHourClock;
        int step = Math.Clamp(MinuteIncrement, 1, 60);
        var source = _draft ?? Current ?? DateTime.Now.TimeOfDay;
        int hour = (source.Hours + 24) % 24, minute = (source.Minutes + 60) % 60 / step * step;
        string Hour(int h) => (half ? (h % 12 == 0 ? 12 : h % 12) : h).ToString("00", Culture);
        string[] periods = [Culture.DateTimeFormat.AMDesignator, Culture.DateTimeFormat.PMDesignator];
        if (string.IsNullOrEmpty(periods[0])) periods = ["AM", "PM"];
        void Change(int h, int m) { _draft = new TimeSpan(h, m, 0); Invalidate(); }
        bool chinese = Culture.TwoLetterISOLanguageName == "zh";
        var hourLabel = chinese ? "时" : "hour";
        var minuteLabel = chinese ? "分" : "minute";
        var parts = new NodeList
        {
            Part(Current is { } t ? Hour(t.Hours) : hourLabel),
            Part(Current?.Minutes.ToString("00", Culture) ?? minuteLabel),
        };
        var columns = new List<PickerColumn>
        {
            new() { Items = Enumerable.Range(0, half ? 12 : 24).Select(h => (half && h == 0 ? 12 : h).ToString(Culture)).ToArray(), SelectedIndex = half ? hour % 12 : hour, VisibleNeighbors = 4,
                AutomationName = "时", SelectionChanged = i => Change(half ? i + hour / 12 * 12 : i, minute) },
            new() { Items = Enumerable.Range(0, 59 / step + 1).Select(i => (i * step).ToString("00", Culture)).ToArray(), SelectedIndex = minute / step, VisibleNeighbors = 4,
                AutomationName = "分", SelectionChanged = i => Change(hour, i * step) }
        };
        if (half)
        {
            parts.Add(Part(Current is { } selected ? periods[selected.Hours >= 12 ? 1 : 0] : "AM/PM"));
            columns.Add(new PickerColumn { Items = periods, ShouldLoop = false, SelectedIndex = hour / 12, VisibleNeighbors = 4,
                AutomationName = "上下午", SelectionChanged = i => Change(hour % 12 + i * 12, minute) });
        }
        return Picker(parts, "选择时间", () => new DateTimePickerFlyout
        {
            Columns = columns, Accepted = () =>
            {
                var next = new TimeSpan(hour, minute, 0);
                if (Current == next) return;
                _selection = next;
                SelectedTimeChanged?.Invoke(next);
                TimeChanged?.Invoke(next);
            }, Closed = _ => Open(false)
        }, popupClass: "afu-time-popup", triggerClass: Current.HasValue ? "afu-time-picker" : "afu-time-picker afu-time-empty");
    }
}
