using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using Native = AwAUI.Controls;
using UiButton = AwAUI.UI.Button;
using UiText = AwAUI.UI.Text;
using Axis = AwAUI.Controls.Primitives.Orientation;

namespace AwA.FluentUI;

public enum PagerControlDisplayMode { Auto, ComboBox, NumberBox, ButtonPanel }
public enum PagerButtonVisibility { Visible, Hidden, HiddenOnEdge, VisibleOnPointerOver }

public abstract partial class PageSelector : Native.Control
{
    private readonly ControllableState<int> _page = new();
    public int NumberOfPages { get; set; }
    public int? SelectedPageIndex { get; set; }
    public int DefaultSelectedPageIndex { get; set; }
    public Action<int>? SelectedIndexChanged { get; set; }
    public bool IsEnabled { get; set; } = true;
    public PagerButtonVisibility PreviousButtonVisibility { get; set; }
    public PagerButtonVisibility NextButtonVisibility { get; set; }
    protected int Last => NumberOfPages < 0 ? int.MaxValue - 1 : Math.Max(0, NumberOfPages - 1);
    public int CurrentPageIndex => Math.Clamp(_page.Value, 0, Last);
    protected int Sync() => Math.Clamp(_page.Sync(SelectedPageIndex, DefaultSelectedPageIndex, SelectedIndexChanged), 0, Last);
    public void SelectPage(int page)
    {
        if (IsEnabled && NumberOfPages != 0) _page.Set(Math.Clamp(page, 0, Last));
    }
    protected void Navigation(Div root, PagerButtonVisibility visibility, string label, string glyph, int target, bool edge, bool pip = false)
    {
        if (visibility == PagerButtonVisibility.Hidden) return;
        var button = new UiButton
        {
            Class = visibility == PagerButtonVisibility.VisibleOnPointerOver ? "fl-page-button fl-page-hover" : "fl-page-button",
            Disabled = !IsEnabled || edge || NumberOfPages == 0, AriaLabel = label,
            OnClick = _ => SelectPage(target), Children = [new UiText(glyph) { Class = pip ? "fl-pip-chevron" : null }]
        };
        if (edge && visibility == PagerButtonVisibility.HiddenOnEdge) button.Style = "opacity:0;";
        root.Children.Add(button);
    }
    protected void NavigateKey(KeyEvent e, bool vertical = false, bool wrap = false)
    {
        if (e.DefaultPrevented || !IsEnabled || NumberOfPages == 0) return;
        int current = CurrentPageIndex;
        int? index = e.Key switch
        {
            "ArrowLeft" when !vertical => current - 1,
            "ArrowUp" when vertical => current - 1,
            "ArrowRight" when !vertical => current + 1,
            "ArrowDown" when vertical => current + 1,
            "Home" => 0,
            "End" when NumberOfPages > 0 => Last,
            _ => null
        };
        if (index is not int value) return;
        e.PreventDefault();
        SelectPage(wrap && NumberOfPages > 1 ? (value < 0 ? Last : value > Last ? 0 : value) : value);
    }
}

public sealed partial class PagerControl : PageSelector
{
    public PagerControlDisplayMode DisplayMode { get; set; }
    public PagerButtonVisibility FirstButtonVisibility { get; set; }
    public PagerButtonVisibility LastButtonVisibility { get; set; }
    public bool ButtonPanelAlwaysShowFirstLastPageIndex { get; set; } = true;
    public string? PrefixText { get; set; }
    public string? SuffixText { get; set; }

    // WinUIonWeb pagerControlRuntime: null represents the non-interactive ellipsis.
    public static IReadOnlyList<int?> PanelItems(int count, int index, bool showEnds = true)
    {
        index = Math.Clamp(index, 0, count < 0 ? int.MaxValue - 2 : Math.Max(0, count - 1));
        if (count < 0) return index < 3 ? [1, 2, 3, 4, 5] : [1, null, index, index + 1, index + 2];
        if (count < 8) return Enumerable.Range(1, count).Select(n => (int?)n).ToArray();
        if (index < 4) return showEnds ? [1, 2, 3, 4, 5, null, count] : [1, 2, 3, 4, 5];
        if (index >= count - 4) return showEnds
            ? [1, null, count - 4, count - 3, count - 2, count - 1, count]
            : [count - 4, count - 3, count - 2, count - 1, count];
        return showEnds ? [1, null, index, index + 1, index + 2, null, count] : [index, index + 1, index + 2];
    }
    protected override Node Build()
    {
        int index = Sync();
        var mode = DisplayMode == PagerControlDisplayMode.Auto
            ? NumberOfPages is >= 0 and < 10 ? PagerControlDisplayMode.ComboBox : PagerControlDisplayMode.NumberBox : DisplayMode;
        bool enabled = IsEnabled && NumberOfPages != 0;
        var root = Apply(new Div(), "fl-pager");
        if (mode == PagerControlDisplayMode.ButtonPanel) root.OnKeyDown = e => NavigateKey(e);
        Navigation(root, FirstButtonVisibility, "第一页", "|‹", 0, index == 0);
        Navigation(root, PreviousButtonVisibility, "上一页", "‹", index - 1, index == 0);
        if (PrefixText != null) root.Children.Add(new UiText(PrefixText));
        if (mode == PagerControlDisplayMode.ButtonPanel)
        {
            foreach (var page in PanelItems(NumberOfPages, index, ButtonPanelAlwaysShowFirstLastPageIndex))
            {
                if (page is not int n) { root.Children.Add(new Div { Class = "fl-ellipsis", Children = [new UiText("…")] }); continue; }
                var button = new UiButton { AriaLabel = $"第 {n} 页", Disabled = !enabled, Class = "fl-page-button",
                    OnClick = _ => SelectPage(n - 1), Children = [new UiText(n.ToString()), new Div { Class = "fl-page-line" }] };
                button.Attributes["aria-current"] = n == index + 1 ? "page" : null;
                root.Children.Add(button);
            }
        }
        else if (mode == PagerControlDisplayMode.ComboBox)
        {
            var count = NumberOfPages < 0 ? Math.Min(10000, index / 100 * 100 + 100L) : Math.Min(10000, NumberOfPages);
            root.Children.Add(new Native.ComboBox { AriaLabel = "页码", Style = "width:86px;", ItemsSource = Enumerable.Range(1, (int)count),
                SelectedIndex = index, IsEnabled = enabled, SelectedIndexChanged = SelectPage });
        }
        else root.Children.Add(new Native.NumericUpDown { AriaLabel = "页码", Style = "width:96px;", Minimum = 1, Maximum = Last + 1,
            Value = index + 1, FormatString = "0", ClipValueToMinMax = true, IsEnabled = enabled,
            ValueChanged = value => { if (value.HasValue) SelectPage((int)value.Value - 1); } });
        if (SuffixText != null) root.Children.Add(new UiText(SuffixText));
        Navigation(root, NextButtonVisibility, "下一页", "›", index + 1, index == Last);
        if (NumberOfPages >= 0) Navigation(root, LastButtonVisibility, "最后一页", "›|", Last, index == Last);
        return root;
    }
}

public sealed partial class PipsPager : PageSelector
{
    private readonly Ref<Element> _focusPip = new();
    private int? _keyboardPage;
    private int _visibleStart;
    private int _renderedSelection = -1;
    public PipsPager()
    {
        NumberOfPages = -1;
        PreviousButtonVisibility = NextButtonVisibility = PagerButtonVisibility.Hidden;
    }
    public int MaxVisiblePips { get; set; } = 5;
    public bool WrapMode { get; set; }
    public Axis Orientation { get; set; } = Axis.Horizontal;
    private void MoveFocus(KeyEvent e, int from, bool vertical)
    {
        if (e.DefaultPrevented || !IsEnabled || e.Modifiers != AwAUI.Platform.KeyModifiers.None || Root is not { } owner) return;
        bool rtl = !vertical && e.CurrentTarget is Element pip && pip.ComputedStyle?.Direction == AwAUI.Css.Values.CssDirection.Rtl;
        int? next = e.Key switch
        {
            "ArrowLeft" or "ArrowUp" => from + (rtl ? 1 : -1),
            "ArrowRight" or "ArrowDown" => from + (rtl ? -1 : 1),
            "Home" => 0,
            "End" when NumberOfPages > 0 => Last,
            _ => null,
        };
        if (next is not int page || page < 0 || page > Last || page == from) return;
        e.PreventDefault();
        _keyboardPage = page;
        Invalidate();
        owner.RequestAfterLayout(() =>
        {
            if (_keyboardPage == page && ReferenceEquals(Root, owner))
                _focusPip.Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard, PreventScroll = true });
        });
    }

    protected override Node Build()
    {
        int index = Sync();
        bool vertical = Orientation == Axis.Vertical;
        bool wrap = WrapMode && NumberOfPages > 1;
        int count = Math.Clamp(MaxVisiblePips, 0, NumberOfPages < 0 ? int.MaxValue : NumberOfPages);
        if (_renderedSelection != index || _keyboardPage > Last) _keyboardPage = null;
        _renderedSelection = index;
        int start = Math.Clamp(index - count / 2, 0, Last + 1 - count);
        if (_keyboardPage is int navigating && count > 0)
        {
            start = Math.Clamp(_visibleStart, 0, Last + 1 - count);
            if (navigating < start) start = navigating;
            else if (navigating >= start + count) start = navigating - count + 1;
        }
        _visibleStart = start;
        int tabStop = _keyboardPage ?? index;
        var root = Apply(new Div
        {
            OnFocusOut = e =>
            {
                if (e.CurrentTarget is Element container && e.RelatedTarget is Element other && container.IsInclusiveAncestorOf(other)) return;
                if (_keyboardPage is null) return;
                _keyboardPage = null;
                Invalidate();
            },
        }, vertical ? "fl-pips fl-vertical" : "fl-pips");
        Navigation(root, PreviousButtonVisibility, "上一页", "\uEDDB", index == 0 && wrap ? Last : index - 1, !wrap && index == 0, pip: true);
        for (int slot = 0; slot < count; slot++)
        {
            int page = start + slot;
            var dot = new UiButton { Class = "fl-pip", AriaLabel = $"第 {page + 1} 页", Disabled = !IsEnabled,
                Key = page, Ref = tabStop == page ? _focusPip : null, TabIndex = tabStop == page ? 0 : -1,
                OnKeyDown = e => MoveFocus(e, page, vertical), OnClick = _ => SelectPage(page), Children = [new UiText("\uEA3B") { Class = "fl-pip-dot" }] };
            dot.Attributes["aria-current"] = page == index ? "page" : null;
            root.Children.Add(dot);
        }
        Navigation(root, NextButtonVisibility, "下一页", "\uEDDC", index == Last && wrap ? 0 : index + 1, !wrap && index == Last, pip: true);
        return root;
    }
}
