using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using NativeButton = global::Avalonia.Controls.Button;
using NativeRadioButton = global::Avalonia.Controls.RadioButton;

namespace AwA.FluentUI.Avalonia;

public enum PagerButtonVisibility
{
    Visible,
    Hidden,
    HiddenOnEdge,
    VisibleOnPointerOver,
}

public sealed class PipsPagerSelectionChangedEventArgs(int previousPageIndex, int selectedPageIndex) : EventArgs
{
    public int PreviousPageIndex { get; } = previousPageIndex;
    public int SelectedPageIndex { get; } = selectedPageIndex;
}

/// <summary>A zero-based page selector with a bounded window of native radio-style page buttons.</summary>
public class PipsPager : TemplatedControl
{
    public static readonly StyledProperty<int> NumberOfPagesProperty =
        AvaloniaProperty.Register<PipsPager, int>(nameof(NumberOfPages), -1, coerce: (_, value) => Math.Max(-1, value));
    public static readonly StyledProperty<int> SelectedPageIndexProperty =
        AvaloniaProperty.Register<PipsPager, int>(nameof(SelectedPageIndex), defaultBindingMode: BindingMode.TwoWay,
            coerce: (owner, index) => Math.Clamp(index, 0, ((PipsPager)owner).LastPageIndex));
    public static readonly StyledProperty<int> MaxVisiblePipsProperty =
        AvaloniaProperty.Register<PipsPager, int>(nameof(MaxVisiblePips), 5, coerce: (_, value) => Math.Clamp(value, 0, 1000));
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<PipsPager, Orientation>(nameof(Orientation), Orientation.Horizontal);
    public static readonly StyledProperty<bool> WrapModeProperty =
        AvaloniaProperty.Register<PipsPager, bool>(nameof(WrapMode));
    public static readonly StyledProperty<PagerButtonVisibility> PreviousButtonVisibilityProperty =
        AvaloniaProperty.Register<PipsPager, PagerButtonVisibility>(nameof(PreviousButtonVisibility), PagerButtonVisibility.Hidden);
    public static readonly StyledProperty<PagerButtonVisibility> NextButtonVisibilityProperty =
        AvaloniaProperty.Register<PipsPager, PagerButtonVisibility>(nameof(NextButtonVisibility), PagerButtonVisibility.Hidden);
    public static readonly StyledProperty<string> PreviousButtonLabelProperty =
        AvaloniaProperty.Register<PipsPager, string>(nameof(PreviousButtonLabel), "Previous page");
    public static readonly StyledProperty<string> NextButtonLabelProperty =
        AvaloniaProperty.Register<PipsPager, string>(nameof(NextButtonLabel), "Next page");
    public static readonly StyledProperty<string> PageLabelFormatProperty =
        AvaloniaProperty.Register<PipsPager, string>(nameof(PageLabelFormat), "Page {0}");
    public static readonly StyledProperty<IBrush?> PipBrushProperty =
        AvaloniaProperty.Register<PipsPager, IBrush?>(nameof(PipBrush));
    public static readonly StyledProperty<IBrush?> SelectedPipBrushProperty =
        AvaloniaProperty.Register<PipsPager, IBrush?>(nameof(SelectedPipBrush));
    public static readonly DirectProperty<PipsPager, IReadOnlyList<int>> VisiblePageIndicesProperty =
        AvaloniaProperty.RegisterDirect<PipsPager, IReadOnlyList<int>>(nameof(VisiblePageIndices), pager => pager.VisiblePageIndices);

    private static readonly IBrush LightStrong = Brush.Parse("#72000000");
    private static readonly IBrush DarkStrong = Brush.Parse("#8BFFFFFF");
    private static readonly IBrush LightSecondary = Brush.Parse("#9E000000");
    private static readonly IBrush DarkSecondary = Brush.Parse("#C5FFFFFF");
    private static readonly IBrush LightDisabled = Brush.Parse("#51000000");
    private static readonly IBrush DarkDisabled = Brush.Parse("#3FFFFFFF");
    private static readonly IBrush LightFocus = Brush.Parse("#E4000000");
    private static readonly FontFamily IconFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    private static readonly IControlTemplate DefaultTemplate = new FuncControlTemplate((_, scope) =>
    {
        var previous = new PipNavigationButton(previous: true) { Name = "PART_PreviousButton" };
        var next = new PipNavigationButton(previous: false) { Name = "PART_NextButton" };
        var pips = new StackPanel { Name = "PART_PipPanel", Spacing = 0 };
        var layout = new StackPanel { Name = "PART_PagerLayout", Spacing = 0, Children = { previous, pips, next } };
        scope.Register("PART_PagerLayout", layout);
        scope.Register("PART_PipPanel", pips);
        scope.Register("PART_PreviousButton", previous);
        scope.Register("PART_NextButton", next);
        return layout;
    });

    private readonly string _group = "aw-pips-" + Guid.NewGuid().ToString("N");
    private readonly Dictionary<int, PipButton> _pageButtons = new();
    private IReadOnlyList<int> _visiblePages = Array.Empty<int>();
    private int? _keyboardPage;
    private bool _updatingPipChecks;
    private StackPanel? _layout;
    private StackPanel? _pipPanel;
    private NativeButton? _previousButton;
    private NativeButton? _nextButton;

    static PipsPager()
    {
        TemplateProperty.OverrideDefaultValue<PipsPager>(DefaultTemplate);
        FocusableProperty.OverrideDefaultValue<PipsPager>(true);
        HorizontalAlignmentProperty.OverrideDefaultValue<PipsPager>(HorizontalAlignment.Left);
        VerticalAlignmentProperty.OverrideDefaultValue<PipsPager>(VerticalAlignment.Center);
    }

    public PipsPager()
    {
        Classes.Add("aw-fluent-pips-pager");
        AddHandler(KeyDownEvent, OnPagingKey, RoutingStrategies.Tunnel);
        ActualThemeVariantChanged += (_, _) => UpdateNavigation();
        ResourcesChanged += (_, _) => UpdateNavigation();
        UpdatePages();
    }

    public PipsPager(int numberOfPages, int selectedPageIndex = 0) : this() =>
        (NumberOfPages, SelectedPageIndex) = (numberOfPages, selectedPageIndex);

    /// <summary>-1 represents an unbounded sequence. Zero shows no pips.</summary>
    public int NumberOfPages { get => GetValue(NumberOfPagesProperty); set => SetValue(NumberOfPagesProperty, value); }
    public int SelectedPageIndex { get => GetValue(SelectedPageIndexProperty); set => SetValue(SelectedPageIndexProperty, value); }
    /// <summary>Maximum realized pips in the centered window (0-1000).</summary>
    public int MaxVisiblePips { get => GetValue(MaxVisiblePipsProperty); set => SetValue(MaxVisiblePipsProperty, value); }
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    public bool WrapMode { get => GetValue(WrapModeProperty); set => SetValue(WrapModeProperty, value); }
    public PagerButtonVisibility PreviousButtonVisibility { get => GetValue(PreviousButtonVisibilityProperty); set => SetValue(PreviousButtonVisibilityProperty, value); }
    public PagerButtonVisibility NextButtonVisibility { get => GetValue(NextButtonVisibilityProperty); set => SetValue(NextButtonVisibilityProperty, value); }
    public string PreviousButtonLabel { get => GetValue(PreviousButtonLabelProperty); set => SetValue(PreviousButtonLabelProperty, value); }
    public string NextButtonLabel { get => GetValue(NextButtonLabelProperty); set => SetValue(NextButtonLabelProperty, value); }
    /// <summary>Accessible page label; {0} is the one-based page number.</summary>
    public string PageLabelFormat { get => GetValue(PageLabelFormatProperty); set => SetValue(PageLabelFormatProperty, value); }
    public IBrush? PipBrush { get => GetValue(PipBrushProperty); set => SetValue(PipBrushProperty, value); }
    public IBrush? SelectedPipBrush { get => GetValue(SelectedPipBrushProperty); set => SetValue(SelectedPipBrushProperty, value); }
    public IReadOnlyList<int> VisiblePageIndices => _visiblePages;

    private int LastPageIndex => NumberOfPages < 0 ? int.MaxValue - 1 : Math.Max(0, NumberOfPages - 1);
    private bool CanWrap => WrapMode && NumberOfPages > 1;

    public event EventHandler<PipsPagerSelectionChangedEventArgs>? SelectedIndexChanged;

    public void SelectPage(int pageIndex)
    {
        if (NumberOfPages != 0 && IsEffectivelyEnabled)
            SetCurrentValue(SelectedPageIndexProperty, Math.Clamp(pageIndex, 0, LastPageIndex));
    }

    public void PreviousPage() => MoveBy(-1);
    public void NextPage() => MoveBy(1);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_previousButton is { } previous)
            previous.Click -= OnPreviousClick;
        if (_nextButton is { } next)
            next.Click -= OnNextClick;
        foreach (var button in _pageButtons.Values)
        {
            button.Click -= OnPipClick;
            button.IsCheckedChanged -= OnPipChecked;
        }
        _pageButtons.Clear();

        base.OnApplyTemplate(e);
        _layout = e.NameScope.Find("PART_PagerLayout") as StackPanel;
        _pipPanel = e.NameScope.Find("PART_PipPanel") as StackPanel;
        _previousButton = e.NameScope.Find("PART_PreviousButton") as NativeButton;
        _nextButton = e.NameScope.Find("PART_NextButton") as NativeButton;

        if (_previousButton is { } newPrevious)
            newPrevious.Click += OnPreviousClick;
        if (_nextButton is { } newNext)
            newNext.Click += OnNextClick;

        UpdatePages();
        UpdateNavigation();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == NumberOfPagesProperty)
        {
            CoerceValue(SelectedPageIndexProperty);
            UpdatePages();
            UpdateNavigation();
        }
        else if (change.Property == SelectedPageIndexProperty)
        {
            var oldIndex = change.GetOldValue<int>();
            _keyboardPage = null;
            UpdatePages();
            UpdateNavigation();
            SelectedIndexChanged?.Invoke(this, new PipsPagerSelectionChangedEventArgs(oldIndex, SelectedPageIndex));
        }
        else if (change.Property == MaxVisiblePipsProperty)
        {
            UpdatePages();
        }
        else if (change.Property == PageLabelFormatProperty || change.Property == PipBrushProperty || change.Property == SelectedPipBrushProperty)
        {
            UpdatePipStates();
        }
        else if (change.Property == IsKeyboardFocusWithinProperty)
        {
            if (!IsKeyboardFocusWithin && _keyboardPage.HasValue)
            {
                _keyboardPage = null;
                UpdatePages();
            }
            UpdateNavigation();
        }
        else if (change.Property == OrientationProperty || change.Property == FlowDirectionProperty ||
                 change.Property == WrapModeProperty || change.Property == PreviousButtonVisibilityProperty ||
                 change.Property == NextButtonVisibilityProperty || change.Property == PreviousButtonLabelProperty ||
                 change.Property == NextButtonLabelProperty || change.Property == IsPointerOverProperty ||
                 change.Property == IsEffectivelyEnabledProperty)
        {
            UpdateNavigation();
        }
    }

    private void UpdateNavigation()
    {
        var vertical = Orientation == Orientation.Vertical;
        if (_layout is not null)
            _layout.Orientation = Orientation;
        UpdatePipStates();
        if (_pipPanel is not null)
            _pipPanel.Orientation = Orientation;
        UpdateNavigationButton(_previousButton, PreviousButtonVisibility, PreviousButtonLabel,
            vertical ? "\u2303" : "\u2039", NumberOfPages == 0 || (!CanWrap && SelectedPageIndex == 0));
        UpdateNavigationButton(_nextButton, NextButtonVisibility, NextButtonLabel,
            vertical ? "\u2304" : "\u203A", NumberOfPages == 0 || (!CanWrap && SelectedPageIndex == LastPageIndex));
    }

    private void UpdateNavigationButton(NativeButton? button, PagerButtonVisibility visibility, string label, string glyph, bool edge)
    {
        if (button is null)
            return;
        if (button is PipNavigationButton themed)
            themed.SetChrome(Orientation == Orientation.Vertical, GetPalette(indicator: false));
        else
            button.Content = glyph;
        AutomationProperties.SetName(button, label);
        button.IsVisible = visibility != PagerButtonVisibility.Hidden;
        var present = visibility switch
        {
            PagerButtonVisibility.Hidden => false,
            PagerButtonVisibility.HiddenOnEdge => !edge,
            PagerButtonVisibility.VisibleOnPointerOver => IsPointerOver || IsKeyboardFocusWithin,
            _ => true,
        };
        var transferFocus = button.IsFocused && (!present || edge);
        button.Opacity = present ? 1 : 0;
        button.IsEnabled = !edge;
        button.IsTabStop = present && !edge;
        button.IsHitTestVisible = present;
        AutomationProperties.SetAccessibilityView(button, present ? AccessibilityView.Default : AccessibilityView.Raw);
        if (transferFocus)
            FocusSelectedPip();
    }

    private void UpdatePages(int? requestedFocus = null)
    {
        var count = NumberOfPages < 0 ? MaxVisiblePips : Math.Min(MaxVisiblePips, NumberOfPages);
        if (count == 0 || _keyboardPage > LastPageIndex)
            _keyboardPage = null;
        var lastStart = Math.Max(0, LastPageIndex + 1 - count);
        var start = Math.Clamp(SelectedPageIndex - count / 2, 0, lastStart);
        if (_keyboardPage is int keyboardPage)
        {
            // Keep the viewport steady until directional focus reaches an edge.
            if (_visiblePages.Count > 0) start = Math.Clamp(_visiblePages[0], 0, lastStart);
            if (keyboardPage < start) start = keyboardPage;
            else if (keyboardPage >= (long)start + count) start = keyboardPage - count + 1;
        }

        if (count != _visiblePages.Count || (count > 0 && _visiblePages[0] != start))
            SetAndRaise(VisiblePageIndicesProperty, ref _visiblePages, Array.AsReadOnly(Enumerable.Range(start, count).ToArray()));

        IsTabStop = count == 0 && NumberOfPages != 0;
        if (_pipPanel is not { } panel)
            return;

        var obsolete = _pageButtons.Keys.Where(index => index < start || index >= (long)start + count).ToArray();
        // Realize the replacement first. Removing the focused element before focusing the new one
        // would clear focus on single-pip windows and could steal a user's subsequent Tab.
        int childSlot = 0;
        for (var slot = 0; slot < count; slot++)
        {
            var page = start + slot;
            while (childSlot < panel.Children.Count &&
                panel.Children[childSlot] is PipButton { Tag: int present } && present < page)
                childSlot++;

            if (!_pageButtons.ContainsKey(page))
            {
                var button = new PipButton { Tag = page, GroupName = _group, Name = "Pip" + page.ToString(CultureInfo.InvariantCulture) };
                button.Click += OnPipClick;
                button.IsCheckedChanged += OnPipChecked;
                _pageButtons.Add(page, button);
                panel.Children.Insert(childSlot, button);
            }
            childSlot++;
        }

        UpdatePipStates();
        if (requestedFocus is int target && _pageButtons.TryGetValue(target, out var focus))
            focus.Focus(NavigationMethod.Directional);
        else if (IsKeyboardFocusWithin && obsolete.Any(index => _pageButtons[index].IsFocused))
            FocusSelectedPip();

        foreach (var index in obsolete)
        {
            var button = _pageButtons[index];
            button.Click -= OnPipClick;
            button.IsCheckedChanged -= OnPipChecked;
            _pageButtons.Remove(index);
            panel.Children.Remove(button);
        }
    }

    private void UpdatePipStates()
    {
        var palette = GetPalette(indicator: true);
        var vertical = Orientation == Orientation.Vertical;
        var previousSync = _updatingPipChecks;
        _updatingPipChecks = true;
        try
        {
            foreach (var pair in _pageButtons)
            {
                var page = pair.Key;
                var pip = pair.Value;
                pip.Width = vertical ? 24 : 12;
                pip.Height = vertical ? 12 : 24;
                pip.IsChecked = page == SelectedPageIndex;
                pip.IsTabStop = page == (_keyboardPage ?? SelectedPageIndex);
                pip.SetPalette(palette);
                AutomationProperties.SetName(pip, FormatPageName(page));
            }
        }
        finally { _updatingPipChecks = previousSync; }
    }

    private string FormatPageName(int page)
    {
        try { return string.Format(CultureInfo.CurrentCulture, PageLabelFormat, page + 1); }
        catch (FormatException) { return (page + 1).ToString(CultureInfo.CurrentCulture); }
        catch (ArgumentNullException) { return (page + 1).ToString(CultureInfo.CurrentCulture); }
    }

    private void MoveBy(int direction)
    {
        var target = SelectedPageIndex + direction;
        if (CanWrap)
            target = target < 0 ? LastPageIndex : target > LastPageIndex ? 0 : target;
        SelectPage(target);
    }

    private void OnPreviousClick(object? sender, RoutedEventArgs e) => PreviousPage();
    private void OnNextClick(object? sender, RoutedEventArgs e) => NextPage();

    private void OnPipChecked(object? sender, RoutedEventArgs e)
    {
        // Native SelectionItem.Select sets the radio state without raising Click.
        if (!_updatingPipChecks && sender is PipButton { IsChecked: true, IsEffectivelyEnabled: true, Tag: int page })
            SelectPage(page);
    }

    private void OnPipClick(object? sender, RoutedEventArgs e)
    {
        if (sender is PipButton { Tag: int page })
            SelectPage(page);
    }

    private void OnPagingKey(object? sender, KeyEventArgs e)
    {
        if (e.Handled || NumberOfPages == 0 || !IsEffectivelyEnabled || e.KeyModifiers != KeyModifiers.None ||
            e.Source is not PipButton { Tag: int from, IsFocused: true })
            return;

        var direction = Orientation == Orientation.Horizontal && FlowDirection == FlowDirection.RightToLeft ? -1 : 1;
        var destination = e.Key switch
        {
            Key.Left or Key.Up => from - direction,
            Key.Right or Key.Down => from + direction,
            Key.Home => 0,
            Key.End when NumberOfPages > 0 => LastPageIndex,
            _ => from,
        };
        if (destination < 0 || destination > LastPageIndex || destination == from)
            return;

        e.Handled = true;
        _keyboardPage = destination;
        UpdatePages(destination);
        // Enter and Space still reach the native focused button and commit through Click.
    }

    private void FocusSelectedPip()
    {
        if (_pageButtons.TryGetValue(SelectedPageIndex, out var pip))
            pip.Focus(NavigationMethod.Directional);
        else if (NumberOfPages != 0)
            Focus(NavigationMethod.Directional);
    }

    private PipPalette GetPalette(bool indicator)
    {
        var theme = ActualThemeVariant;
        var dark = theme == ThemeVariant.Dark || theme?.InheritVariant == ThemeVariant.Dark;
        var prefix = indicator ? "PipsPagerSelectionIndicatorForeground" : "PipsPagerNavigationButtonForeground";
        IBrush Lookup(string key, string core, IBrush fallback) =>
            this.TryFindResource(key, theme, out var value) && value is IBrush brush ? brush
                : this.TryFindResource(core, theme, out value) && value is IBrush coreBrush ? coreBrush : fallback;
        var normal = Lookup(prefix, "ControlStrongFillColorDefaultBrush", dark ? DarkStrong : LightStrong);
        // Avalonia's stock selected pip uses a different (black in light mode) resource; AwA uses the resting tone.
        var selected = this.TryFindResource("AwA.PipsPagerSelectionIndicatorForegroundSelected", theme, out var selectedValue) &&
            selectedValue is IBrush selectedBrush ? selectedBrush : normal;
        var disabled = Lookup(prefix + "Disabled", "ControlStrongFillColorDisabledBrush", dark ? DarkDisabled : LightDisabled);
        var hover = Lookup(prefix + "PointerOver", "TextFillColorSecondaryBrush", dark ? DarkSecondary : LightSecondary);
        var pressed = Lookup(prefix + "Pressed", "TextFillColorSecondaryBrush", dark ? DarkSecondary : LightSecondary);
        var focus = Lookup("PipsPagerFocusStrokeBrush", "FocusStrokeColorOuterBrush", dark ? Brushes.White : LightFocus);
        return new PipPalette(indicator ? PipBrush ?? normal : normal, indicator ? SelectedPipBrush ?? selected : selected,
            hover, pressed, disabled, focus);
    }

    private readonly record struct PipPalette(IBrush Normal, IBrush Selected, IBrush Hover, IBrush Pressed, IBrush Disabled, IBrush Focus);

    private sealed class PipNavigationButton : NativeButton
    {
        private readonly RotateTransform _rotation = new();
        private readonly ScaleTransform _scale = new(1, 1);
        private Border? _face;
        private Control? _glyph;
        private PipPalette _palette;
        private bool _keyboardFocus;
        private bool _vertical;

        public PipNavigationButton(bool previous)
        {
            Width = Height = 24;
            MinWidth = MinHeight = 0;
            Padding = default;
            FocusAdorner = null;
            Template = new FuncControlTemplate((_, _) =>
            {
                var transforms = new TransformGroup { Children = { _rotation, _scale } };
                // Keep the original Windows glyph where it exists, without producing a PUA tofu box on other platforms.
                _glyph = OperatingSystem.IsWindows()
                    ? new TextBlock
                    {
                        Text = previous ? "\uEDDB" : "\uEDDC", FontFamily = IconFont,
                        FontSize = 8, LineHeight = 8, TextAlignment = TextAlignment.Center,
                    }
                    : new global::Avalonia.Controls.Shapes.Path
                    {
                        Width = 8, Height = 6, Stretch = Stretch.Fill,
                        Data = Geometry.Parse(previous
                            ? "M.55,6 Q-.5,5.4 .3,4.2 L2.8,.6 Q4,-.6 5.2,.6 L7.7,4.2 Q8.5,5.4 7.45,6 Z"
                            : "M.55,0 Q-.5,.6 .3,1.8 L2.8,5.4 Q4,6.6 5.2,5.4 L7.7,1.8 Q8.5,.6 7.45,0 Z"),
                    };
                _glyph.Name = "PART_PipsChevron";
                _glyph.HorizontalAlignment = HorizontalAlignment.Center;
                _glyph.VerticalAlignment = VerticalAlignment.Center;
                _glyph.RenderTransform = transforms;
                _glyph.RenderTransformOrigin = RelativePoint.Center;
                AutomationProperties.SetAccessibilityView(_glyph, AccessibilityView.Raw);
                _face = new Border { CornerRadius = new CornerRadius(4), Background = Brushes.Transparent, Child = _glyph };
                UpdateFace();
                return _face;
            });
        }

        protected override Type StyleKeyOverride => typeof(NativeButton);

        public void SetChrome(bool vertical, PipPalette palette)
        {
            (_vertical, _palette) = (vertical, palette);
            UpdateFace();
        }

        protected override void OnGotFocus(FocusChangedEventArgs e)
        {
            base.OnGotFocus(e);
            _keyboardFocus = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional;
            UpdateFace();
        }

        protected override void OnLostFocus(FocusChangedEventArgs e)
        {
            base.OnLostFocus(e);
            _keyboardFocus = false;
            UpdateFace();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsPressedProperty || change.Property == IsPointerOverProperty ||
                change.Property == IsEffectivelyEnabledProperty)
                UpdateFace();
        }

        private void UpdateFace()
        {
            if (_face is not { } face || _glyph is not { } glyph || _palette.Normal is null) return;
            _rotation.Angle = _vertical ? 0 : -90;
            _scale.ScaleX = _scale.ScaleY = IsPressed && IsEffectivelyEnabled ? .875 : 1;
            var foreground = IsEffectivelyEnabled
                ? IsPressed ? _palette.Pressed : IsPointerOver ? _palette.Hover : _palette.Normal
                : _palette.Disabled;
            if (glyph is TextBlock text) text.Foreground = foreground;
            else if (glyph is global::Avalonia.Controls.Shapes.Path path) path.Fill = foreground;
            face.BorderBrush = _keyboardFocus ? _palette.Focus : Brushes.Transparent;
            face.BorderThickness = _keyboardFocus ? new Thickness(2) : default;
        }
    }

    private sealed class PipButton : NativeRadioButton
    {
        private Border? _face;
        private Border? _mark;
        private PipPalette _palette;
        private bool _keyboardFocus;

        public PipButton()
        {
            Width = 12;
            Height = 24;
            MinWidth = MinHeight = 0;
            Padding = default;
            FocusAdorner = null;
            Template = new FuncControlTemplate((_, _) =>
            {
                var dot = new Border
                {
                    Name = "PART_PipMark", HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false,
                };
                var face = new Border { Name = "PART_PipFace", CornerRadius = new CornerRadius(4), Background = Brushes.Transparent, Child = dot };
                _face = face;
                _mark = dot;
                UpdateFace();
                return face;
            });
        }

        public void SetPalette(PipPalette palette)
        {
            _palette = palette;
            UpdateFace();
        }

        protected override Type StyleKeyOverride => typeof(NativeRadioButton);

        protected override void OnGotFocus(FocusChangedEventArgs e)
        {
            base.OnGotFocus(e);
            _keyboardFocus = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional;
            UpdateFace();
        }

        protected override void OnLostFocus(FocusChangedEventArgs e)
        {
            base.OnLostFocus(e);
            _keyboardFocus = false;
            UpdateFace();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsCheckedProperty || change.Property == IsPressedProperty ||
                change.Property == IsPointerOverProperty || change.Property == IsEffectivelyEnabledProperty)
                UpdateFace();
        }

        private void UpdateFace()
        {
            if (_face is not { } face || _mark is not { } dot || _palette.Normal is null)
                return;
            var selected = IsChecked == true;
            var pressed = IsEffectivelyEnabled && IsPressed;
            var hovered = IsEffectivelyEnabled && IsPointerOver;
            var diameter = !pressed && (hovered || selected) ? 6d : 4d;
            dot.Width = diameter;
            dot.Height = diameter;
            dot.CornerRadius = new CornerRadius(diameter / 2);
            dot.Background = !IsEffectivelyEnabled ? _palette.Disabled : pressed ? _palette.Pressed
                : hovered ? _palette.Hover : selected ? _palette.Selected : _palette.Normal;
            face.BorderBrush = _keyboardFocus ? _palette.Focus : Brushes.Transparent;
            face.BorderThickness = _keyboardFocus ? new Thickness(2) : default;
        }
    }
}
