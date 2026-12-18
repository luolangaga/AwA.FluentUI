using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia;

public enum PagerControlDisplayMode { Auto, ComboBox, NumberBox, ButtonPanel }

/// <summary>An AwA page navigator with a real picker, numeric editor or bounded row of native page buttons.</summary>
public sealed class PagerControl : TemplatedControl
{
    public static readonly StyledProperty<int> NumberOfPagesProperty = AvaloniaProperty.Register<PagerControl, int>(
        nameof(NumberOfPages), coerce: (_, count) => Math.Max(-1, count));
    public static readonly StyledProperty<int> SelectedPageIndexProperty = AvaloniaProperty.Register<PagerControl, int>(
        nameof(SelectedPageIndex), defaultBindingMode: BindingMode.TwoWay,
        coerce: (owner, page) => Math.Clamp(page, 0, ((PagerControl)owner).Last));
    public static readonly StyledProperty<int> DefaultSelectedPageIndexProperty =
        AvaloniaProperty.Register<PagerControl, int>(nameof(DefaultSelectedPageIndex));
    public static readonly StyledProperty<PagerControlDisplayMode> DisplayModeProperty =
        AvaloniaProperty.Register<PagerControl, PagerControlDisplayMode>(nameof(DisplayMode), validate: m => Enum.IsDefined(m));
    public static readonly StyledProperty<PagerButtonVisibility> FirstButtonVisibilityProperty =
        AvaloniaProperty.Register<PagerControl, PagerButtonVisibility>(nameof(FirstButtonVisibility));
    public static readonly StyledProperty<PagerButtonVisibility> PreviousButtonVisibilityProperty =
        AvaloniaProperty.Register<PagerControl, PagerButtonVisibility>(nameof(PreviousButtonVisibility));
    public static readonly StyledProperty<PagerButtonVisibility> NextButtonVisibilityProperty =
        AvaloniaProperty.Register<PagerControl, PagerButtonVisibility>(nameof(NextButtonVisibility));
    public static readonly StyledProperty<PagerButtonVisibility> LastButtonVisibilityProperty =
        AvaloniaProperty.Register<PagerControl, PagerButtonVisibility>(nameof(LastButtonVisibility));
    public static readonly StyledProperty<bool> ButtonPanelAlwaysShowFirstLastPageIndexProperty =
        AvaloniaProperty.Register<PagerControl, bool>(nameof(ButtonPanelAlwaysShowFirstLastPageIndex), true);
    public static readonly StyledProperty<string?> PrefixTextProperty =
        AvaloniaProperty.Register<PagerControl, string?>(nameof(PrefixText));
    public static readonly StyledProperty<string?> SuffixTextProperty =
        AvaloniaProperty.Register<PagerControl, string?>(nameof(SuffixText));

    private static readonly IControlTemplate PagerTemplate = new FuncControlTemplate<PagerControl>((owner, scope) =>
        owner.CreatePager(scope));

    private StackPanel? _pages;
    private Button? _first, _previous, _next, _last;
    private TextBlock? _prefix, _suffix;
    private ComboBox? _combo;
    private NumericUpDown? _number;
    private int _comboCount = -1;
    private bool _synchronizing;
    private IReadOnlyList<int?> _slots = Array.Empty<int?>();
    private readonly Dictionary<int, (Button Button, Border Line)> _pageButtons = new();

    static PagerControl()
    {
        TemplateProperty.OverrideDefaultValue<PagerControl>(PagerTemplate);
        FocusableProperty.OverrideDefaultValue<PagerControl>(true);
    }

    public PagerControl()
    {
        Classes.Add("aw-fluent-pager");
        Initialized += (_, _) =>
        {
            if (!IsSet(SelectedPageIndexProperty)) SetCurrentValue(SelectedPageIndexProperty, DefaultSelectedPageIndex);
        };
    }

    public int NumberOfPages { get => GetValue(NumberOfPagesProperty); set => SetValue(NumberOfPagesProperty, value); }
    public int SelectedPageIndex { get => GetValue(SelectedPageIndexProperty); set => SetValue(SelectedPageIndexProperty, value); }
    public int CurrentPageIndex => SelectedPageIndex;
    public int DefaultSelectedPageIndex { get => GetValue(DefaultSelectedPageIndexProperty); set => SetValue(DefaultSelectedPageIndexProperty, value); }
    public PagerControlDisplayMode DisplayMode { get => GetValue(DisplayModeProperty); set => SetValue(DisplayModeProperty, value); }
    public PagerButtonVisibility FirstButtonVisibility { get => GetValue(FirstButtonVisibilityProperty); set => SetValue(FirstButtonVisibilityProperty, value); }
    public PagerButtonVisibility PreviousButtonVisibility { get => GetValue(PreviousButtonVisibilityProperty); set => SetValue(PreviousButtonVisibilityProperty, value); }
    public PagerButtonVisibility NextButtonVisibility { get => GetValue(NextButtonVisibilityProperty); set => SetValue(NextButtonVisibilityProperty, value); }
    public PagerButtonVisibility LastButtonVisibility { get => GetValue(LastButtonVisibilityProperty); set => SetValue(LastButtonVisibilityProperty, value); }
    public bool ButtonPanelAlwaysShowFirstLastPageIndex { get => GetValue(ButtonPanelAlwaysShowFirstLastPageIndexProperty); set => SetValue(ButtonPanelAlwaysShowFirstLastPageIndexProperty, value); }
    public string? PrefixText { get => GetValue(PrefixTextProperty); set => SetValue(PrefixTextProperty, value); }
    public string? SuffixText { get => GetValue(SuffixTextProperty); set => SetValue(SuffixTextProperty, value); }
    public event EventHandler<PagerControlSelectionChangedEventArgs>? SelectedIndexChanged;

    private int Last => NumberOfPages < 0 ? int.MaxValue - 1 : Math.Max(0, NumberOfPages - 1);
    private PagerControlDisplayMode Mode => DisplayMode == PagerControlDisplayMode.Auto
        ? (NumberOfPages is >= 0 and < 10 ? PagerControlDisplayMode.ComboBox : PagerControlDisplayMode.NumberBox)
        : DisplayMode;

    public void SelectPage(int index)
    {
        if (IsEffectivelyEnabled && NumberOfPages != 0)
            SetCurrentValue(SelectedPageIndexProperty, Math.Clamp(index, 0, Last));
    }

    /// <summary>Gets one-based visible pages; a null slot is a noninteractive ellipsis.</summary>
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

    protected override AutomationPeer OnCreateAutomationPeer() => new PagerPeer(this);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _first = e.NameScope.Find<Button>("PART_FirstButton");
        _previous = e.NameScope.Find<Button>("PART_PreviousButton");
        _next = e.NameScope.Find<Button>("PART_NextButton");
        _last = e.NameScope.Find<Button>("PART_LastButton");
        _prefix = e.NameScope.Find<TextBlock>("PART_Prefix");
        _suffix = e.NameScope.Find<TextBlock>("PART_Suffix");
        _pages = e.NameScope.Find<StackPanel>("PART_PagePanel");
        _combo = e.NameScope.Find<ComboBox>("PART_PagePicker");
        _number = e.NameScope.Find<NumericUpDown>("PART_PageNumber");
        _pageButtons.Clear();
        _slots = Array.Empty<int?>();
        _comboCount = -1;
        Refresh();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == NumberOfPagesProperty) CoerceValue(SelectedPageIndexProperty);
        if (e.Property == SelectedPageIndexProperty)
            SelectedIndexChanged?.Invoke(this, new(e.GetOldValue<int>(), SelectedPageIndex));
        Refresh();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEffectivelyEnabled || NumberOfPages == 0 || Mode != PagerControlDisplayMode.ButtonPanel ||
            e.KeyModifiers != KeyModifiers.None || (e.Source != this &&
                (e.Source is not Visual origin || _pages?.IsVisualAncestorOf(origin) != true)))
            return;
        bool rtl = FlowDirection == global::Avalonia.Media.FlowDirection.RightToLeft;
        int? next = e.Key switch
        {
            Key.Left => CurrentPageIndex + (rtl ? 1 : -1), Key.Right => CurrentPageIndex + (rtl ? -1 : 1),
            Key.Home => 0, Key.End when NumberOfPages > 0 => Last, _ => null,
        };
        if (next is not { } index) return;
        SelectPage(index);
        if (_pageButtons.TryGetValue(CurrentPageIndex + 1, out var active)) active.Button.Focus(NavigationMethod.Directional);
        e.Handled = true;
    }

    private Control CreatePager(INameScope scope)
    {
        var first = Nav("PART_FirstButton", "«", "First page", "第一页", () => SelectPage(0));
        var previous = Nav("PART_PreviousButton", "‹", "Previous page", "上一页", () => SelectPage(CurrentPageIndex - 1));
        var next = Nav("PART_NextButton", "›", "Next page", "下一页", () => SelectPage(CurrentPageIndex + 1));
        var last = Nav("PART_LastButton", "»", "Last page", "最后一页", () => SelectPage(Last));
        var prefix = new TextBlock { Name = "PART_Prefix", VerticalAlignment = VerticalAlignment.Center };
        var suffix = new TextBlock { Name = "PART_Suffix", VerticalAlignment = VerticalAlignment.Center };
        var pages = new StackPanel { Name = "PART_PagePanel", Orientation = Orientation.Horizontal, Spacing = 4 };
        var combo = new ComboBox { Name = "PART_PagePicker", Width = 86 };
        var number = new NumericUpDown { Name = "PART_PageNumber", Width = 96, Minimum = 1, Maximum = 1,
            Increment = 1, FormatString = "0", ClipValueToMinMax = true };
        AutomationProperties.SetName(combo, Chinese ? "页码" : "Page number");
        AutomationProperties.SetName(number, Chinese ? "页码" : "Page number");
        combo.SelectionChanged += (_, _) =>
        {
            if (!_synchronizing && ReferenceEquals(_combo, combo) && combo.IsVisible && combo.SelectedItem is int page)
                SelectPage(page - 1);
        };
        number.PropertyChanged += (_, e) =>
        {
            if (e.Property == NumericUpDown.ValueProperty && !_synchronizing && ReferenceEquals(_number, number) &&
                number.IsVisible && number.Value is { } page)
                SelectPage((int)decimal.Clamp(page, 1, int.MaxValue) - 1);
        };
        foreach (var part in new Control[] { first, previous, prefix, pages, combo, number, suffix, next, last })
            scope.Register(part.Name!, part);
        return new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 4,
            Children = { first, previous, prefix, pages, combo, number, suffix, next, last },
        };
    }

    private void Refresh()
    {
        if (_synchronizing || _pages is not { } pages || _combo is not { } combo || _number is not { } number) return;
        _synchronizing = true;
        try
        {
            var mode = Mode;
            bool enabled = IsEffectivelyEnabled && NumberOfPages != 0;
            int index = CurrentPageIndex;
            UpdateNav(_first, FirstButtonVisibility, index == 0, enabled);
            UpdateNav(_previous, PreviousButtonVisibility, index == 0, enabled);
            UpdateNav(_next, NextButtonVisibility, index == Last, enabled);
            UpdateNav(_last, LastButtonVisibility, index == Last, enabled && NumberOfPages >= 0, NumberOfPages >= 0);
            SetLabel(_prefix, PrefixText);
            SetLabel(_suffix, SuffixText);
            pages.IsVisible = mode == PagerControlDisplayMode.ButtonPanel;
            combo.IsVisible = mode == PagerControlDisplayMode.ComboBox;
            number.IsVisible = mode == PagerControlDisplayMode.NumberBox;
            if (pages.IsVisible) UpdatePanel(enabled);
            else if (combo.IsVisible)
            {
                int count = NumberOfPages < 0 ? (int)Math.Min(10000, index / 100 * 100L + 100) : Math.Min(NumberOfPages, 10000);
                if (_comboCount != count)
                {
                    combo.ItemsSource = Enumerable.Range(1, count).ToArray();
                    _comboCount = count;
                }
                combo.IsEnabled = enabled;
                combo.SelectedIndex = index < count ? index : -1;
            }
            else
            {
                number.IsEnabled = enabled;
                number.Maximum = Last + 1;
                number.Value = index + 1;
            }
        }
        finally { _synchronizing = false; }
    }

    private void UpdatePanel(bool enabled)
    {
        if (_pages is not { } panel) return;
        var slots = PanelItems(NumberOfPages, CurrentPageIndex, ButtonPanelAlwaysShowFirstLastPageIndex);
        int selected = CurrentPageIndex + 1;
        if (!_slots.SequenceEqual(slots))
        {
            bool restoreFocus = panel.IsKeyboardFocusWithin;
            _slots = slots;
            _pageButtons.Clear();
            panel.Children.Clear();
            foreach (var slot in slots)
            {
                if (slot is not int page)
                {
                    var gap = new TextBlock { Text = "…", MinWidth = 32, Height = 32, TextAlignment = TextAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center, Focusable = false };
                    AutomationProperties.SetAccessibilityView(gap, AccessibilityView.Raw);
                    panel.Children.Add(gap);
                    continue;
                }
                var label = new TextBlock { Text = page.ToString(CultureInfo.CurrentCulture), HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center };
                AutomationProperties.SetAccessibilityView(label, AccessibilityView.Raw);
                var line = new Border { Name = "PART_CurrentPageLine", Height = 3, Width = 16, CornerRadius = new CornerRadius(2),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false };
                ComboPalette.Bind(line, Border.BackgroundProperty, "AccentFillColorDefaultBrush", ComboPalette.Role.Indicator);
                var button = new Button(new Grid { Children = { label, line } })
                {
                    Name = "PART_PageButton", MinWidth = 32, MinHeight = 32, Height = 32, Padding = new Thickness(3, 0),
                    IsSubtle = true, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch,
                };
                AutomationProperties.SetName(button, Chinese ? $"第 {page} 页" : $"Page {page}");
                button.Click += (_, _) => SelectPage(page - 1);
                _pageButtons.Add(page, (button, line));
                panel.Children.Add(button);
            }
            if (restoreFocus && _pageButtons.TryGetValue(selected, out var current)) current.Button.Focus();
        }

        foreach (var (page, parts) in _pageButtons)
        {
            bool active = page == selected;
            parts.Button.IsEnabled = enabled;
            parts.Button.IsTabStop = active;
            parts.Line.IsVisible = active;
            AutomationProperties.SetHelpText(parts.Button, active ? (Chinese ? "当前页" : "Current page") : null);
        }
    }

    private void UpdateNav(Button? button, PagerButtonVisibility visibility, bool edge, bool enabled, bool available = true)
    {
        if (button is null) return;
        button.IsVisible = available && visibility != PagerButtonVisibility.Hidden;
        button.IsEnabled = enabled && !edge;
        bool shown = !(edge && visibility == PagerButtonVisibility.HiddenOnEdge) &&
            (visibility != PagerButtonVisibility.VisibleOnPointerOver || IsPointerOver || IsKeyboardFocusWithin);
        button.Opacity = shown ? 1 : 0;
        button.IsHitTestVisible = shown;
        AutomationProperties.SetAccessibilityView(button, !button.IsVisible || !shown && edge
            ? AccessibilityView.Raw : AccessibilityView.Default);
    }

    private static void SetLabel(TextBlock? label, string? text)
    {
        if (label is null) return;
        label.Text = text;
        label.IsVisible = text is not null;
    }

    private static bool Chinese => CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "zh";

    private static Button Nav(string name, string glyph, string label, string chinese, Action action)
    {
        var text = new TextBlock { Text = glyph };
        AutomationProperties.SetAccessibilityView(text, AccessibilityView.Raw);
        var button = new Button(text, (_, _) => action())
        {
            Name = name, Width = 32, Height = 32, MinHeight = 32, Padding = default, IsSubtle = true,
        };
        AutomationProperties.SetName(button, Chinese ? chinese : label);
        return button;
    }

    private sealed class PagerPeer(PagerControl owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string? GetNameCore() => base.GetNameCore() ?? (Chinese ? "分页" : "Pagination");
    }
}

public sealed class PagerControlSelectionChangedEventArgs(int previousPageIndex, int selectedPageIndex) : EventArgs
{
    public int PreviousPageIndex { get; } = previousPageIndex;
    public int SelectedPageIndex { get; } = selectedPageIndex;
}
