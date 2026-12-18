using System.Collections;
using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.Platform;
using AwAUI.UI;
using Trigger = AwAUI.UI.Button;

namespace AwA.FluentUI;

public enum TabViewWidthMode { Equal, SizeToContent, Compact }
public enum TabViewCloseButtonOverlayMode { Auto, OnPointerOver, Always }

public sealed class TabViewItem(string header = "", Node? content = null, string? icon = null)
{
    public string Header { get; set; } = header;
    public string? IconSource { get; set; } = icon;
    public Node? Content { get; set; } = content;
    public bool IsClosable { get; set; } = true;
    public bool IsEnabled { get; set; } = true;
    public object? Tag { get; set; }
    public Action? CloseRequested { get; set; }
    internal Ref<Element> Trigger { get; } = new();
    internal Ref<Element> HeaderElement { get; } = new();
}

public sealed partial class TabView : Component
{
    private readonly Ref<Element> _addButton = new(), _panel = new();
    private HashSet<TabViewItem>? _knownTabs;
    private readonly HashSet<TabViewItem> _incomingTabs = new();
    private int _selected;
    private int _drag = -1, _target = -1;
    private float _startX;
    private int _number;
    public TabView(params TabViewItem[] items) { TabItems = new List<TabViewItem>(items); _number = items.Length; }
    public IList<TabViewItem> TabItems { get; set; }
    public int SelectedIndex
    {
        get => Enabled(_selected) ? _selected : NavParts.Move("Home", -1, TabItems.Count, Enabled);
        set { _selected = value; Invalidate(); }
    }
    public TabViewItem? SelectedItem => SelectedIndex < 0 ? null : TabItems[SelectedIndex];
    public bool IsAddTabButtonVisible { get; set; } = true;
    public bool CanReorderTabs { get; set; } = true;
    public bool CanDragTabs { get; set; } = true;
    public TabViewWidthMode TabWidthMode { get; set; }
    public TabViewCloseButtonOverlayMode CloseButtonOverlayMode { get; set; }
    public Node? TabStripHeader { get; set; }
    public Node? TabStripFooter { get; set; }
    public Action<int>? SelectionChanged { get; set; }
    public Action? AddTabButtonClick { get; set; }
    public Func<TabViewItem, bool>? TabCloseRequested { get; set; }
    public Action<int, int>? TabReordered { get; set; }
    public Action<TabViewItem>? TabDroppedOutside { get; set; }
    private bool Enabled(int index) => (uint)index < (uint)TabItems.Count && TabItems[index].IsEnabled;

    public void AddTab(TabViewItem tab)
    {
        TabItems.Add(tab);
        if (tab.IsEnabled) _selected = TabItems.Count - 1;
        Invalidate();
        if (tab.IsEnabled) SelectionChanged?.Invoke(_selected);
    }

    public bool CloseTab(int index)
    {
        if (!Enabled(index)) return false;
        var item = TabItems[index];
        if (!item.IsClosable || TabCloseRequested?.Invoke(item) == false) return false;
        var current = SelectedItem;
        var focused = Root?.FocusManager.FocusedElement;
        bool restoreFocus = focused is not null && (item.HeaderElement.Current?.IsInclusiveAncestorOf(focused) == true
            || (current == item && _panel.Current?.IsInclusiveAncestorOf(focused) == true));
        item.CloseRequested?.Invoke();
        TabItems.Remove(item);
        _selected = current == null || current == item ? Math.Min(index, TabItems.Count - 1) : TabItems.IndexOf(current);
        Invalidate();
        if (current == item) SelectionChanged?.Invoke(SelectedIndex);
        if (restoreFocus) (SelectedItem?.Trigger.Current ?? _addButton.Current)?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
        return true;
    }

    public void MoveTab(int from, int to)
    {
        if (!CanReorderTabs || from == to || !Enabled(from) || (uint)to >= (uint)TabItems.Count) return;
        var current = SelectedItem;
        var item = TabItems[from];
        TabItems.RemoveAt(from);
        TabItems.Insert(to, item);
        _selected = current == null ? -1 : TabItems.IndexOf(current);
        Invalidate();
        TabReordered?.Invoke(from, to);
    }

    private void Select(int index, bool focus)
    {
        if (!Enabled(index)) return;
        if (index != SelectedIndex)
        {
            _selected = index;
            Invalidate();
            SelectionChanged?.Invoke(index);
        }
        if (focus) TabItems[index].Trigger.Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
    }

    private void Add()
    {
        if (AddTabButtonClick != null) AddTabButtonClick();
        else AddTab(new TabViewItem($"新标签页 {++_number}", new Text("新标签页"), "\uE7C3"));
    }

    private void KeyPress(KeyEvent e)
    {
        if (e.DefaultPrevented) return;
        bool ctrl = e.Modifiers.HasFlag(KeyModifiers.Control);
        string key = e.Key.ToLowerInvariant();
        if (ctrl && key == "w") CloseTab(SelectedIndex);
        else if (ctrl && key == "t" && IsAddTabButtonVisible) Add();
        else if (ctrl && key == "tab")
            Select(NavParts.Move(e.Modifiers.HasFlag(KeyModifiers.Shift) ? "ArrowLeft" : "ArrowRight", SelectedIndex, TabItems.Count, Enabled), true);
        else if (ctrl && key is "pageup" or "pagedown") MoveTab(SelectedIndex, SelectedIndex + (key == "pageup" ? -1 : 1));
        else if (key == "escape" && _drag >= 0) EndDrag(null);
        else return;
        e.PreventDefault();
    }

    private void Drag(PointerEvent e)
    {
        if (_drag < 0 || !e.Buttons.HasFlag(PointerButtons.Left) || Math.Abs(e.Position.X - _startX) < 6) return;
        int next = -1;
        for (int i = 0; i < TabItems.Count; i++)
            if (TabItems[i].Trigger.Current?.BoundingRect is { } rect && e.Position.X >= rect.Left && e.Position.X <= rect.Right + 32)
                next = i;
        if (_target == next) return;
        _target = next;
        Invalidate();
    }

    private void EndDrag(PointerEvent? e)
    {
        int from = _drag, to = _target;
        _drag = _target = -1;
        if (e != null && Enabled(from))
        {
            if (to >= 0) MoveTab(from, to);
            else if (Math.Abs(e.Position.X - _startX) > 24) TabDroppedOutside?.Invoke(TabItems[from]);
        }
        Invalidate();
    }

    private void FocusStrip(KeyEvent e, int index)
    {
        if (e.Modifiers != KeyModifiers.None || e.Key is not ("ArrowLeft" or "ArrowRight" or "Home" or "End")) return;
        var rtl = e.CurrentTarget?.ComputedStyle?.Direction == AwAUI.Css.Values.CssDirection.Rtl;
        var step = e.Key switch
        {
            "ArrowLeft" => rtl ? 1 : -1,
            "ArrowRight" => rtl ? -1 : 1,
            "Home" => 1,
            _ => -1,
        };
        e.PreventDefault();
        var at = e.Key switch { "Home" => -1, "End" => TabItems.Count + 1, _ => index };
        for (int next = at + step; next >= 0 && next <= TabItems.Count; next += step)
        {
            var target = next == TabItems.Count ? _addButton.Current : Enabled(next) ? TabItems[next].Trigger.Current : null;
            if (target is null) continue;
            target.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
            return;
        }
    }

    private Node Header(int index, bool reducedMotion)
    {
        var item = TabItems[index];
        bool active = index == SelectedIndex;
        var head = new Div
        {
            Key = item, Ref = item.HeaderElement, Class = "fl-tab" + (active ? " fl-active" : "") + (!item.IsEnabled ? " fl-tab-disabled" : "") + (_target == index ? " fl-drop" : "") +
                (TabWidthMode == TabViewWidthMode.Equal ? " fl-equal" : "") +
                (!reducedMotion && _incomingTabs.Contains(item) ? " fl-tab-inserted" : "") +
                (CloseButtonOverlayMode == TabViewCloseButtonOverlayMode.OnPointerOver && !active ? " fl-overlay" : "")
        };
        if (!active && index + 1 != SelectedIndex && (index + 1 < TabItems.Count || IsAddTabButtonVisible))
            head.Attributes["data-divider"] = "true";
        if (active)
        {
            var shape = new Div { Class = "fl-tab-shape" };
            shape.Attributes["aria-hidden"] = "true";
            head.Children.Add(shape);
        }
        var button = new Trigger
        {
            Role = Role.Tab, Class = "fl-tab-header", AriaLabel = item.Header, Disabled = !item.IsEnabled,
            TabIndex = active ? 0 : -1, Ref = item.Trigger,
            OnClick = _ => Select(TabItems.IndexOf(item), false),
            OnPointerDown = e =>
            {
                if (e.Button == PointerButtons.Middle) { e.PreventDefault(); CloseTab(index); }
                else if (e.Button == PointerButtons.Left && CanDragTabs)
                {
                    _startX = e.Position.X;
                    _drag = index;
                    e.CurrentTarget?.SetPointerCapture(e.PointerId);
                }
            },
            OnPointerMove = Drag, OnPointerUp = EndDrag, OnPointerCancel = _ => EndDrag(null),
            OnKeyDown = e =>
            {
                if (e.Modifiers != KeyModifiers.None) return;
                if (e.Key == "Delete") { CloseTab(index); e.PreventDefault(); return; }
                FocusStrip(e, TabItems.IndexOf(item));

            }
        };
        button.Attributes["aria-selected"] = active ? "true" : "false";
        if (item.IconSource != null) button.Children.Add(NavParts.Glyph(item.IconSource));
        if (TabWidthMode != TabViewWidthMode.Compact || active || item.IconSource == null)
            button.Children.Add(new AwAUI.UI.Span { Class = "fl-nav-label", Children = [new Text(item.Header)] });
        head.Children.Add(button);
        if (item.IsClosable && (TabWidthMode != TabViewWidthMode.Compact || active))
        {
            var close = NavParts.Button("关闭 " + item.Header, "\uE711", () => CloseTab(index), "fl-nav-icon fl-tab-close");
            close.Disabled = !item.IsEnabled;
            close.TabIndex = -1;
            head.Children.Add(close);
        }
        return head;
    }

    protected override void OnUnmount()
    {
        _knownTabs = null;
        _incomingTabs.Clear();
    }

    protected override Node Build()
    {
        // Initial and reordered existing tabs should never replay the add
        // transition. Compare identities so replacing a collection works too.
        var current = new HashSet<TabViewItem>(TabItems);
        if (_knownTabs is not null)
        {
            _incomingTabs.IntersectWith(current);
            foreach (var tab in current)
                if (!_knownTabs.Contains(tab)) _incomingTabs.Add(tab);
        }
        _knownTabs = current;
        var host = Root?.Host;
        var reduced = host?.Window.GetFeature<IReducedMotionPreference>()?.PrefersReducedMotion == true
            || host?.Pipeline.StyleEngine.Environment.Media.PrefersReducedMotion == true;
        var strip = new Div { Class = "fl-tabs-list", Role = Role.TabList, AriaLabel = "标签页" };
        for (int i = 0; i < TabItems.Count; i++) strip.Children.Add(Header(i, reduced));
        var row = new Div { Class = "fl-tabs-row" };
        if (TabStripHeader != null) row.Children.Add(TabStripHeader);
        row.Children.Add(strip);
        if (IsAddTabButtonVisible)
        {
            var add = NavParts.Button("新建标签页", "\uE710", Add, "fl-nav-icon fl-tab-add");
            add.Ref = _addButton;
            add.TabIndex = SelectedIndex < 0 ? 0 : -1;
            add.OnKeyDown = e => FocusStrip(e, TabItems.Count);
            row.Children.Add(add);
        }
        if (TabStripFooter != null) row.Children.Add(TabStripFooter);
        var panel = new Div { Role = Role.TabPanel, Class = "fl-tabs-panel", Ref = _panel, AriaLabel = SelectedItem?.Header };
        if (SelectedItem is { Content: { } content } active) panel.Children.Add(new Div { Key = active, Class = "fl-nav-page", Children = [content] });
        return new Div { Class = "fl-tabs", Children = [row, panel], OnKeyDown = KeyPress };
    }
}

public class SelectorBarItem(string text = "", string? icon = null)
{
    public string Text { get; set; } = text;
    public string? Icon { get; set; } = icon;
    public bool IsEnabled { get; set; } = true;
    public Node? Content { get; set; }
    internal Ref<Element> Trigger { get; } = new();
}

public sealed class PivotItem : SelectorBarItem
{
    public Func<object, Node>? ContentTemplate { get; set; }
    public PivotItem(string header = "", Node? content = null) : base(header) => Content = content;
    public string Header { get => Text; set => Text = value; }
}

public partial class SelectorBar : Component
{
    private int _selected;
    private bool _back;
    private bool _animatePill;
    private SelectorBarItem? _pivotLeaving;
    private IDisposable? _pivotDelay;
    private int _pivotFlight;
    private bool _pivotExitBack;
    private bool _pivotAnimateIn;
    public SelectorBar(params SelectorBarItem[] items) => Items = items;
    public IReadOnlyList<SelectorBarItem> Items { get; set; }
    public int SelectedIndex
    {
        get => Enabled(_selected) ? _selected : NavParts.Move("Home", -1, Items.Count, Enabled);
        set
        {
            int previous = SelectedIndex;
            _selected = value;
            int current = SelectedIndex;
            if (current != previous)
            {
                _animatePill = Root != null;
                if (IsPivot && Root != null && previous >= 0 && current >= 0)
                    StartPivotSwap(previous, current);
            }
            Invalidate();
        }
    }
    public SelectorBarItem? SelectedItem => SelectedIndex < 0 ? null : Items[SelectedIndex];
    public Action<int>? SelectionChanged { get; set; }
    protected virtual bool IsPivot => false;
    protected virtual bool Locked => false;
    private bool Enabled(int i) => (uint)i < (uint)Items.Count && Items[i].IsEnabled;
    public void Select(int i)
    {
        if (Locked || !Enabled(i) || i == SelectedIndex) return;
        int previous = SelectedIndex;
        _back = i < previous;
        _animatePill = Root != null;
        _selected = i;
        if (IsPivot && Root != null && previous >= 0) StartPivotSwap(previous, i);
        Invalidate();
        SelectionChanged?.Invoke(i);
    }
    private bool PivotMotionReduced()
    {
        var host = Root?.Host;
        return host?.Window.GetFeature<IReducedMotionPreference>()?.PrefersReducedMotion == true
            || host?.Pipeline.StyleEngine.Environment.Media.PrefersReducedMotion == true;
    }
    private void StartPivotSwap(int previous, int current)
    {
        var source = _pivotLeaving ?? Items[previous];
        var target = Items[current];
        int visibleIndex = -1;
        for (int i = 0; i < Items.Count && visibleIndex < 0; i++)
            if (ReferenceEquals(Items[i], source)) visibleIndex = i;
        _back = current < (visibleIndex >= 0 ? visibleIndex : previous);
        if (ReferenceEquals(source, target) || PivotMotionReduced() || Root?.Clock is not { } clock || source.Content is null)
        {
            StopPivotExit();
            _pivotAnimateIn = !ReferenceEquals(source, target) && !PivotMotionReduced();
            return;
        }
        if (_pivotLeaving != null) return; // A later requested tab wins at the current exit boundary.
        _pivotLeaving = source;
        _pivotExitBack = _back;
        var version = ++_pivotFlight;
        _pivotDelay = clock.Schedule(TimeSpan.FromMilliseconds(83), () =>
        {
            if (version != _pivotFlight || Root == null) return;
            StopPivotExit();
            _pivotAnimateIn = !PivotMotionReduced();
            Invalidate();
        });
    }
    private void StopPivotExit()
    {
        _pivotFlight++;
        _pivotDelay?.Dispose();
        _pivotDelay = null;
        _pivotLeaving = null;
    }
    protected override void OnUnmount()
    {
        _animatePill = _pivotAnimateIn = false;
        StopPivotExit();
    }
    protected override Node Build()
    {
        if (IsPivot && _pivotLeaving != null && PivotMotionReduced()) StopPivotExit();
        var displayed = _pivotLeaving ?? SelectedItem;
        var bar = new Div { Role = Role.TabList, Class = IsPivot ? "fl-selector fl-pivot" : "fl-selector fl-selector-standard" };
        for (int i = 0; i < Items.Count; i++)
        {
            int index = i;
            var item = Items[i];
            bool selected = ReferenceEquals(item, displayed);
            var tab = new Trigger
            {
                Ref = item.Trigger, Role = Role.Tab, Key = item, TabIndex = selected ? 0 : -1,
                AriaLabel = string.IsNullOrEmpty(item.Text) ? null : item.Text,
                Class = selected ? "fl-selector-item fl-active" : "fl-selector-item", Disabled = !item.IsEnabled || (Locked && !selected),
                OnClick = _ => Select(index), OnKeyDown = e =>
                {
                    int next = NavParts.Move(e.Key, index, Items.Count, Enabled);
                    if (next < 0 || Locked) return;
                    e.PreventDefault();
                    Select(next);
                    Items[next].Trigger.Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
                }
            };
            tab.Attributes["aria-selected"] = selected ? "true" : "false";
            if (!string.IsNullOrEmpty(item.Icon)) tab.Children.Add(NavParts.Glyph(item.Icon));
            if (!string.IsNullOrEmpty(item.Text)) tab.Children.Add(new Text(item.Text));
            if (IsPivot && selected)
            {
                // WinUI attaches the pipe to the selected header; it does not travel between headers.
                var pipe = new AwAUI.UI.Span { Class = "fl-selector-line", Key = "line" };
                pipe.Attributes["aria-hidden"] = "true";
                tab.Children.Add(pipe);
            }
            else if (selected)
            {
                // The native indicator belongs to the selected item, not the track.
                // A change removes the previous rectangle instead of sweeping it across the bar.
                var pill = new AwAUI.UI.Span
                {
                    Class = _animatePill ? "fl-selector-pill fl-selector-pill-enter" : "fl-selector-pill",
                    Key = "selection"
                };
                pill.Attributes["aria-hidden"] = "true";
                tab.Children.Add(pill);
            }
            bar.Children.Add(tab);
        }
        var root = new Div { Class = IsPivot ? "fl-selector-root fl-pivot-root" : "fl-selector-root" };
        if (this is Pivot pivot)
        {
            if (pivot.Title != null) root.Children.Add(new Div { Class = "fl-pivot-title", Children = [pivot.Title] });
            var headers = new Div { Class = "fl-pivot-headers" };
            if (pivot.LeftHeader != null) headers.Children.Add(pivot.LeftHeader);
            headers.Children.Add(bar);
            if (pivot.RightHeader != null) headers.Children.Add(pivot.RightHeader);
            root.Children.Add(headers);
        }
        else root.Children.Add(bar);
        if (displayed is { Content: { } content } selectedItem)
        {
            string direction = _back ? "right" : "left";
            if (!IsPivot) root.Children.Add(NavParts.Page(content, selectedItem, direction));
            else
            {
                bool leaving = _pivotLeaving != null;
                var page = new Div { Key = selectedItem, Class = "fl-nav-page", Children = [content] };
                if (leaving)
                {
                    page.Class += _pivotExitBack ? " fl-pivot-exit fl-pivot-exit-back" : " fl-pivot-exit";
                    page.Attributes["inert"] = "";
                    page.Attributes["aria-hidden"] = "true";
                }
                else if (_pivotAnimateIn)
                    page.Class += " fl-nav-" + direction + " fl-pivot-enter" + (_back ? " fl-pivot-enter-back" : "");
                root.Children.Add(page);
            }
        }
        return root;
    }
}

public sealed partial class Pivot(params PivotItem[] items) : SelectorBar(items)
{
    public Node? Title { get; set; }
    public Node? LeftHeader { get; set; }
    public Node? RightHeader { get; set; }
    public bool IsLocked { get; set; }
    protected override bool IsPivot => true;
    protected override bool Locked => IsLocked;
}

public sealed class BreadcrumbBarItem(string content = "", Action? click = null)
{
    public string Content { get; set; } = content;
    public Action? Click { get; set; } = click;
    public object? Tag { get; set; }
    public Func<object, Node>? ContentTemplate { get; set; }
    internal Ref<Element> Trigger { get; } = new();
}

public sealed partial class BreadcrumbBar(params BreadcrumbBarItem[] items) : Component
{
    private readonly Ref<Element> _bar = new();
    private int _capacity = int.MaxValue;
    private Crumb[] _renderedItems = [];

    private sealed record Crumb(object? Source, BreadcrumbBarItem Item);

    public IReadOnlyList<BreadcrumbBarItem> Items { get; set; } = items;
    public int MaxVisibleItems { get; set; } = int.MaxValue;
    public IEnumerable? ItemsSource { get; set; }
    public Func<object?, Node>? ItemTemplate { get; set; }
    public Func<object?, Node>? HeaderTemplate { get; set; }
    public Func<object?, Node>? TitleTemplate { get; set; }
    public Func<object?, Node>? LeftHeaderTemplate { get; set; }
    public Func<object?, Node>? RightHeaderTemplate { get; set; }
    public bool IsHeaderItemsCarouselEnabled { get; set; }
    public string? HeaderFocusVisualPlacement { get; set; }
    public IReadOnlyList<object?>? ItemsPanel { get; set; }
    public Action<int>? ItemClicked { get; set; }

    public void Invoke(int index)
    {
        var path = ResolveItems();
        Activate(path[index], index);
    }

    private void Activate(Crumb crumb, int index)
    {
        crumb.Item.Click?.Invoke();
        ItemClicked?.Invoke(index);
    }

    private Crumb[] ResolveItems()
    {
        if (ItemsSource is null)
            return Items.Select(item => new Crumb(item, item)).ToArray();

        IEnumerable<object?> source = ItemsSource is string text ? [text] : ItemsSource.Cast<object?>();
        return source.Select(value => new Crumb(value,
            value as BreadcrumbBarItem ?? new BreadcrumbBarItem(value?.ToString() ?? "") { Tag = value })).ToArray();
    }

    protected override void OnMount() { if (Root != null) Root.LayoutCompleted += Measure; }
    protected override void OnUnmount() { if (Root != null) Root.LayoutCompleted -= Measure; }

    private void Measure(UIRoot root)
    {
        if (_bar.Current is not { } bar || bar.BoundingRect.Width <= 0) return;
        float available = bar.BoundingRect.Width;
        var path = _renderedItems;
        int n = 0;
        for (int i = path.Length - 1; i >= 0; i--)
        {
            available -= 36 + path[i].Item.Content.Sum(c => c < 128 ? 8 : 14);
            if (available < (i > 0 ? 44 : 0)) break;
            n++;
        }
        n = Math.Max(1, n);
        if (_capacity == n) return;
        _capacity = n;
        InvalidateFromLayout();
    }

    protected override Node Build()
    {
        var notifyingSource = (ItemsSource ?? Items) as System.Collections.Specialized.INotifyCollectionChanged;
        UseEffect(() =>
        {
            if (notifyingSource is null) return null;
            void Changed(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs args) => Invalidate();
            notifyingSource.CollectionChanged += Changed;
            return () => notifyingSource.CollectionChanged -= Changed;
        }, notifyingSource);

        var path = _renderedItems = ResolveItems();
        var bar = new Div { Ref = _bar, Role = Role.Navigation, Class = ItemTemplate is null ? "fl-crumbs" : "fl-crumbs fl-crumbs-templated", AriaLabel = "路径" };
        int first = Math.Max(0, path.Length - Math.Max(1, Math.Min(_capacity, MaxVisibleItems)));
        if (first > 0) bar.Children.Add(new MenuFlyout("…", Enumerable.Range(0, first).Reverse().Select(i => new MenuFlyoutItem(path[i].Item.Content, () => Activate(path[i], i))).ToArray())
        {
            TriggerClass = "fl-crumb", TriggerAriaLabel = "显示上级路径"
        });
        for (int i = first; i < path.Length; i++)
        {
            int index = i;
            if (i > 0) bar.Children.Add(NavParts.Glyph(""));
            bool last = i == path.Length - 1;
            var crumb = path[i];
            var item = crumb.Item;
            var trigger = NavParts.Button(item.Content, item.Content, () => Activate(crumb, index), last ? "fl-crumb fl-active" : "fl-crumb");
            var presented = item.ContentTemplate?.Invoke(item.Tag ?? item.Content) ?? ItemTemplate?.Invoke(crumb.Source);
            if (presented is not null)
                trigger.Children = [presented];
            trigger.Ref = item.Trigger;
            if (last) trigger.Attributes["aria-current"] = "page";
            trigger.OnKeyDown = e =>
            {
                int next = NavParts.Move(e.Key, index, path.Length, n => n >= first);
                if (next < 0) return;
                e.PreventDefault();
                path[next].Item.Trigger.Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
            };
            bar.Children.Add(trigger);
        }
        return bar;
    }
}
