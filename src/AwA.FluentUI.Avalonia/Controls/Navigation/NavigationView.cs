using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeSplitView = global::Avalonia.Controls.SplitView;

namespace AwA.FluentUI.Avalonia;

/// <summary>Layout policy for the navigation pane. Manual keeps the inherited SplitView properties.</summary>
public enum NavigationViewPaneDisplayMode { Manual, Auto, Left, LeftCompact, LeftMinimal, Top }

/// <summary>A retained navigation pane with native Avalonia main and footer lists that share one selection.</summary>
/// <remarks>
/// Add the original items to <see cref="MenuItems"/> or <see cref="FooterMenuItems"/>. Both sections
/// report those same objects in selection and invocation. The initial layout is a collapsed
/// 48-DIP left rail; give each item an icon for that
/// rail. A node's observable child list expands into the same native menu without cloning rows.
/// Manual is the default layout policy. Use Auto for width-based Left, LeftCompact and LeftMinimal modes,
/// or select a fixed mode. Managed LeftMinimal keeps a small toggle rail while the menu is hidden.
/// </remarks>
public sealed class NavigationView : NativeSplitView
{
    public static readonly StyledProperty<NavigationViewItem?> SelectedItemProperty =
        AvaloniaProperty.Register<NavigationView, NavigationViewItem?>(
            nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<NavigationViewPaneDisplayMode> PaneDisplayModeProperty =
        AvaloniaProperty.Register<NavigationView, NavigationViewPaneDisplayMode>(
            nameof(PaneDisplayMode), validate: static mode => Enum.IsDefined(mode));
    public static readonly DirectProperty<NavigationView, NavigationViewPaneDisplayMode> EffectivePaneDisplayModeProperty =
        AvaloniaProperty.RegisterDirect<NavigationView, NavigationViewPaneDisplayMode>(
            nameof(EffectivePaneDisplayMode), static view => view.EffectivePaneDisplayMode);
    public static readonly StyledProperty<double> CompactModeThresholdWidthProperty =
        AvaloniaProperty.Register<NavigationView, double>(nameof(CompactModeThresholdWidth), 641, validate: IsNonNegativeFinite);
    public static readonly StyledProperty<double> ExpandedModeThresholdWidthProperty =
        AvaloniaProperty.Register<NavigationView, double>(nameof(ExpandedModeThresholdWidth), 1008, validate: IsNonNegativeFinite);
    public static readonly StyledProperty<double> PaneModeHysteresisProperty =
        AvaloniaProperty.Register<NavigationView, double>(nameof(PaneModeHysteresis), 16, validate: IsNonNegativeFinite);
    public static readonly StyledProperty<double> TopPaneLengthProperty =
        AvaloniaProperty.Register<NavigationView, double>(nameof(TopPaneLength), 48, validate: static value => double.IsFinite(value) && value > 0);
    public static readonly StyledProperty<bool?> PaneOpenOverrideProperty =
        AvaloniaProperty.Register<NavigationView, bool?>(nameof(PaneOpenOverride), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<bool> IsPaneToggleButtonVisibleProperty =
        AvaloniaProperty.Register<NavigationView, bool>(nameof(IsPaneToggleButtonVisible), true);

    private static bool IsNonNegativeFinite(double value) => double.IsFinite(value) && value >= 0;

    private readonly ListBox _menu;
    private readonly ListBox _footer;
    private readonly DockPanel _pane;
    private readonly NativeButton _toggle;
    private readonly ObservableCollection<NavigationViewItem> _visibleItems = new();
    private readonly ObservableCollection<NavigationViewItem> _visibleFooterItems = new();
    private readonly EventHandler<AvaloniaPropertyChangedEventArgs> _nodeChanged;
    private readonly NotifyCollectionChangedEventHandler _childrenChanged;
    private Dictionary<NavigationViewItem, NavigationViewItem?> _parents = new(ReferenceEqualityComparer.Instance);
    private bool _reconciling;
    private bool _reconcileAgain;
    private object? _previousContent;
    private object? _displayedPage;
    private bool _syncSelection;
    private bool _selectedInitialItem;
    private bool _applyingManagedMode;
    private bool _managedRefreshPending;
    private double _layoutWidth;
    private double? _sidePaneLengthBeforeTop;
    private NavigationViewPaneDisplayMode? _autoMode;
    private NavigationViewPaneDisplayMode _effectiveMode;
    private NativePaneState? _manualPaneState;

    public NavigationView()
    {
        Classes.Add("aw-fluent-navigation-view");
        _menu = CreateList(_visibleItems, "aw-fluent-navigation-menu", "Navigation");
        _menu.TabIndex = 1;
        _footer = CreateList(_visibleFooterItems, "aw-fluent-navigation-footer", "Footer navigation");
        _footer.TabIndex = 2;
        _footer.IsVisible = false;

        // Callers may keep node objects after this view is gone; do not let their events root the view.
        var weakView = new WeakReference<NavigationView>(this);
        _nodeChanged = (_, change) =>
        {
            if (change.Property == NavigationViewItem.IsExpandedProperty && weakView.TryGetTarget(out var view))
                view.ReconcileHierarchy();
        };
        _childrenChanged = (_, _) =>
        {
            if (weakView.TryGetTarget(out var view))
                view.ReconcileHierarchy();
        };
        MenuItems.CollectionChanged += _childrenChanged;
        FooterMenuItems.CollectionChanged += _childrenChanged;

        _toggle = new NativeButton
        {
            Content = "\u2630",
            TabIndex = 0,
            Width = 40,
            Height = 40,
            Margin = new Thickness(4),
            HorizontalAlignment = HorizontalAlignment.Left,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        AutomationProperties.SetName(_toggle, "Toggle navigation pane");
        ToolTip.SetTip(_toggle, "Toggle navigation pane");
        _toggle.Click += (_, _) => TogglePane();

        _pane = new DockPanel();
        _pane.Children.Add(_toggle);
        _pane.Children.Add(_footer);
        _pane.Children.Add(_menu);
        _pane.SizeChanged += (_, _) => UpdateFooterLimit(_pane.Bounds.Size);
        SizeChanged += (_, e) => UpdateAdaptiveWidth(e.NewSize.Width);
        Pane = _pane;
        DisplayMode = SplitViewDisplayMode.CompactInline;
        UpdatePaneOrientation();
        UpdatePaneChrome();
    }

    public NavigationView(params NavigationViewItem[] items) : this()
    {
        ArgumentNullException.ThrowIfNull(items);
        foreach (var item in items)
            MenuItems.Add(item);
    }

    public ObservableCollection<NavigationViewItem> MenuItems { get; } = new();

    /// <summary>Navigation items anchored at the pane's bottom, or trailing edge for horizontal panes.</summary>
    public ObservableCollection<NavigationViewItem> FooterMenuItems { get; } = new();

    public NavigationViewItem? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public NavigationViewPaneDisplayMode PaneDisplayMode
    {
        get => GetValue(PaneDisplayModeProperty);
        set => SetValue(PaneDisplayModeProperty, value);
    }

    public NavigationViewPaneDisplayMode EffectivePaneDisplayMode => _effectiveMode;

    /// <summary>Lower DIP threshold: Auto uses a toggle-only pane below it.</summary>
    public double CompactModeThresholdWidth
    {
        get => GetValue(CompactModeThresholdWidthProperty);
        set => SetValue(CompactModeThresholdWidthProperty, value);
    }

    /// <summary>Upper DIP threshold: Auto uses the expanded inline pane above it.</summary>
    public double ExpandedModeThresholdWidth
    {
        get => GetValue(ExpandedModeThresholdWidthProperty);
        set => SetValue(ExpandedModeThresholdWidthProperty, value);
    }

    /// <summary>Extra DIP margin per threshold after Auto has resolved its first layout.</summary>
    public double PaneModeHysteresis
    {
        get => GetValue(PaneModeHysteresisProperty);
        set => SetValue(PaneModeHysteresisProperty, value);
    }

    public double TopPaneLength
    {
        get => GetValue(TopPaneLengthProperty);
        set => SetValue(TopPaneLengthProperty, value);
    }

    /// <summary>Set true or false to retain the side pane state across managed layouts; null restores defaults. Top stays open.</summary>
    public bool? PaneOpenOverride
    {
        get => GetValue(PaneOpenOverrideProperty);
        set => SetValue(PaneOpenOverrideProperty, value);
    }

    public bool IsPaneToggleButtonVisible
    {
        get => GetValue(IsPaneToggleButtonVisibleProperty);
        set => SetValue(IsPaneToggleButtonVisibleProperty, value);
    }

    public event EventHandler<NavigationViewSelectionChangedEventArgs>? SelectionChanged;
    public event EventHandler<NavigationViewItemInvokedEventArgs>? ItemInvoked;

    public void TogglePane() => SetCurrentValue(IsPaneOpenProperty, !IsPaneOpen);

    protected override Type StyleKeyOverride => typeof(NativeSplitView);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_pane is not null)
        {
            if (change.Property == PanePlacementProperty)
            {
                UpdatePaneOrientation();
                return;
            }

            if (change.Property == PaneDisplayModeProperty || change.Property == PaneOpenOverrideProperty
                || change.Property == CompactModeThresholdWidthProperty || change.Property == ExpandedModeThresholdWidthProperty
                || change.Property == PaneModeHysteresisProperty || change.Property == TopPaneLengthProperty)
            {
                ApplyManagedMode();
                return;
            }

            if (change.Property == IsPaneOpenProperty || change.Property == IsPaneToggleButtonVisibleProperty)
            {
                if (change.Property == IsPaneOpenProperty && !_applyingManagedMode
                    && PaneDisplayMode != NavigationViewPaneDisplayMode.Manual)
                {
                    if (EffectivePaneDisplayMode == NavigationViewPaneDisplayMode.Top)
                    {
                        if (!IsPaneOpen)
                            ApplyManagedMode();
                    }
                    else
                        SetCurrentValue(PaneOpenOverrideProperty, change.GetNewValue<bool>());
                }
                UpdatePaneChrome();
                return;
            }
        }

        if (change.Property != SelectedItemProperty || _menu is null)
            return;

        var previous = change.GetOldValue<NavigationViewItem?>();
        var selected = change.GetNewValue<NavigationViewItem?>();
        if (selected is not null)
        {
            _selectedInitialItem = true;
            if (!_reconciling && FindList(selected) is null)
                Reveal(selected);
        }

        var visibleSelection = FindList(selected) is not null ? selected : null;
        SetNativeSelection(visibleSelection);
        DisplayPage(visibleSelection?.Page);
        SelectionChanged?.Invoke(this, new(previous, selected));
    }

    private void UpdateAdaptiveWidth(double width)
    {
        if (width <= 0 || !double.IsFinite(width) || _layoutWidth == width)
            return;
        _layoutWidth = width;
        if (PaneDisplayMode == NavigationViewPaneDisplayMode.Auto && ResolveAutoMode() != _autoMode)
            ApplyManagedMode();
    }

    private NavigationViewPaneDisplayMode ResolveAutoMode()
    {
        if (_layoutWidth <= 0)
            return NavigationViewPaneDisplayMode.LeftCompact;
        var compact = CompactModeThresholdWidth;
        var expanded = Math.Max(compact, ExpandedModeThresholdWidth);
        var hysteresis = Math.Min(PaneModeHysteresis, Math.Min(compact, (expanded - compact) / 2));
        var compactBoundary = compact;
        var expandedBoundary = expanded;
        if (_autoMode is { } previous)
        {
            compactBoundary += previous == NavigationViewPaneDisplayMode.LeftMinimal ? hysteresis : -hysteresis;
            expandedBoundary += previous == NavigationViewPaneDisplayMode.Left ? -hysteresis : hysteresis;
        }
        return _layoutWidth >= expandedBoundary ? NavigationViewPaneDisplayMode.Left
            : _layoutWidth >= compactBoundary ? NavigationViewPaneDisplayMode.LeftCompact
            : NavigationViewPaneDisplayMode.LeftMinimal;
    }

    private void ApplyManagedMode()
    {
        if (_applyingManagedMode)
        {
            _managedRefreshPending = true;
            return;
        }

        do
        {
            _applyingManagedMode = true;
            _managedRefreshPending = false;
            try
            {
                ApplyModeCore();
            }
            finally
            {
                _applyingManagedMode = false;
            }
        } while (_managedRefreshPending);
    }

    private void ApplyModeCore()
    {
        var requested = PaneDisplayMode;
        if (requested != NavigationViewPaneDisplayMode.Auto)
            _autoMode = null;

        if (requested == NavigationViewPaneDisplayMode.Manual)
        {
            if (_manualPaneState is { } prior)
            {
                _manualPaneState = null;
                _sidePaneLengthBeforeTop = null;
                SetCurrentValue(PanePlacementProperty, prior.Placement);
                SetCurrentValue(DisplayModeProperty, prior.DisplayMode);
                SetCurrentValue(OpenPaneLengthProperty, prior.OpenLength);
                SetCurrentValue(IsPaneOpenProperty, prior.IsOpen);
            }
            SetAndRaise(EffectivePaneDisplayModeProperty, ref _effectiveMode, requested);
            UpdatePaneChrome();
            return;
        }

        _manualPaneState ??= new(PanePlacement, DisplayMode, OpenPaneLength, IsPaneOpen);
        var mode = requested == NavigationViewPaneDisplayMode.Auto ? ResolveAutoMode() : requested;
        if (requested == NavigationViewPaneDisplayMode.Auto && _layoutWidth > 0)
            _autoMode = mode;

        if (mode == NavigationViewPaneDisplayMode.Top)
        {
            _sidePaneLengthBeforeTop ??= OpenPaneLength;
            SetCurrentValue(OpenPaneLengthProperty, TopPaneLength);
            SetCurrentValue(PanePlacementProperty, SplitViewPanePlacement.Top);
            SetCurrentValue(DisplayModeProperty, SplitViewDisplayMode.Inline);
        }
        else
        {
            if (_sidePaneLengthBeforeTop is { } sideLength)
            {
                _sidePaneLengthBeforeTop = null;
                SetCurrentValue(OpenPaneLengthProperty, sideLength);
            }
            SetCurrentValue(PanePlacementProperty, SplitViewPanePlacement.Left);
            SetCurrentValue(DisplayModeProperty, mode == NavigationViewPaneDisplayMode.Left
                ? SplitViewDisplayMode.CompactInline : SplitViewDisplayMode.CompactOverlay);
        }
        SetAndRaise(EffectivePaneDisplayModeProperty, ref _effectiveMode, mode);
        SetCurrentValue(IsPaneOpenProperty, mode == NavigationViewPaneDisplayMode.Top
            || (PaneOpenOverride ?? mode == NavigationViewPaneDisplayMode.Left));
        UpdatePaneChrome();
    }

    private void UpdatePaneChrome()
    {
        var showMenu = EffectivePaneDisplayMode != NavigationViewPaneDisplayMode.LeftMinimal || IsPaneOpen;
        _toggle.IsVisible = IsPaneToggleButtonVisible && EffectivePaneDisplayMode != NavigationViewPaneDisplayMode.Top;
        if (!showMenu && _toggle.IsVisible && (_menu.IsKeyboardFocusWithin || _footer.IsKeyboardFocusWithin))
            _toggle.Focus(NavigationMethod.Directional);
        _menu.IsVisible = showMenu;
        _footer.IsVisible = showMenu && _visibleFooterItems.Count > 0;
    }

    private readonly record struct NativePaneState(
        SplitViewPanePlacement Placement, SplitViewDisplayMode DisplayMode, double OpenLength, bool IsOpen);

    private ListBox CreateList(
        ObservableCollection<NavigationViewItem> items, string styleClass, string accessibleName)
    {
        var list = new ListBox { SelectionMode = SelectionMode.Single, ItemsSource = items };
        list.Classes.Add(styleClass);
        AutomationProperties.SetName(list, accessibleName);
        list.SelectionChanged += MenuSelectionChanged;
        list.AddHandler(TappedEvent, OnItemTapped, RoutingStrategies.Bubble, handledEventsToo: true);
        list.AddHandler(KeyDownEvent, OnItemKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
        return list;
    }

    private ListBox? FindList(NavigationViewItem? item) => item is null ? null
        : _visibleItems.Contains(item) ? _menu
        : _visibleFooterItems.Contains(item) ? _footer : null;

    private void MenuSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_syncSelection || sender is not ListBox list || !ReferenceEquals(e.Source, list))
            return;
        var selected = list.SelectedItem as NavigationViewItem;
        if (selected is not null || ReferenceEquals(FindList(SelectedItem), list))
            SetCurrentValue(SelectedItemProperty, selected);
    }

    private void SetNativeSelection(NavigationViewItem? selected)
    {
        var target = FindList(selected);
        var wasSyncing = _syncSelection;
        _syncSelection = true;
        try
        {
            if (!ReferenceEquals(target, _menu) && _menu.SelectedItem is not null)
                _menu.SelectedItem = null;
            if (!ReferenceEquals(target, _footer) && _footer.SelectedItem is not null)
                _footer.SelectedItem = null;
            if (target is not null && !ReferenceEquals(target.SelectedItem, selected))
                target.SelectedItem = selected;
        }
        finally
        {
            _syncSelection = wasSyncing;
        }
    }

    private void Reveal(NavigationViewItem item)
    {
        for (var node = item; _parents.TryGetValue(node, out var parent) && parent is not null; node = parent)
            parent.SetCurrentValue(NavigationViewItem.IsExpandedProperty, true);
    }

    private void ReconcileHierarchy()
    {
        if (_reconciling)
        {
            _reconcileAgain = true;
            return;
        }

        do
        {
            _reconcileAgain = false;
            _reconciling = true;
            try
            {
                RebuildVisibleItems();
            }
            finally
            {
                _reconciling = false;
            }
        } while (_reconcileAgain);
    }

    private void RebuildVisibleItems()
    {
        var previousParents = _parents;
        var parents = new Dictionary<NavigationViewItem, NavigationViewItem?>(ReferenceEqualityComparer.Instance);
        var visible = new List<NavigationViewItem>();
        var footer = new List<NavigationViewItem>();
        var visibleSet = new HashSet<NavigationViewItem>(ReferenceEqualityComparer.Instance);
        var footerSet = new HashSet<NavigationViewItem>(ReferenceEqualityComparer.Instance);
        var pending = new Stack<(NavigationViewItem Item, NavigationViewItem? Parent, int Depth, bool Visible, bool Footer)>();
        // Main rows win if the same original control is supplied in both sections.
        for (var i = FooterMenuItems.Count - 1; i >= 0; i--)
            pending.Push((FooterMenuItems[i], null, 0, true, true));
        for (var i = MenuItems.Count - 1; i >= 0; i--)
            pending.Push((MenuItems[i], null, 0, true, false));

        while (pending.TryPop(out var entry))
        {
            var (item, parent, depth, isVisible, isFooter) = entry;
            // One original control can only occupy one native row. Ignore repeated references/cycles.
            if (item is null || !parents.TryAdd(item, parent))
                continue;

            if (isVisible)
            {
                item.SetHierarchyDepth(depth);
                (isFooter ? footer : visible).Add(item);
                (isFooter ? footerSet : visibleSet).Add(item);
            }

            var childrenVisible = isVisible && item.IsExpanded;
            for (var i = item.MenuItems.Count - 1; i >= 0; i--)
                pending.Push((item.MenuItems[i], item, depth + 1, childrenVisible, isFooter));
        }

        foreach (var item in previousParents.Keys)
        {
            if (parents.ContainsKey(item))
                continue;
            item.PropertyChanged -= _nodeChanged;
            item.MenuItems.CollectionChanged -= _childrenChanged;
        }
        foreach (var item in parents.Keys)
        {
            if (previousParents.ContainsKey(item))
                continue;
            item.PropertyChanged += _nodeChanged;
            item.MenuItems.CollectionChanged += _childrenChanged;
        }
        _parents = parents;

        var selected = SelectedItem;
        var wasVisible = FindList(selected) is not null;
        var wasSyncing = _syncSelection;
        _syncSelection = true;
        try
        {
            // Detach both sections before inserting a row that moved to the other list.
            RemoveMissing(_visibleItems, visibleSet);
            RemoveMissing(_visibleFooterItems, footerSet);
            MatchOrder(_visibleItems, visible);
            MatchOrder(_visibleFooterItems, footer);
            UpdatePaneChrome();
        }
        finally
        {
            _syncSelection = wasSyncing;
        }

        if (selected is not null && wasVisible && FindList(selected) is null)
        {
            // If a selected subtree collapses or is removed, prefer its nearest visible ancestor.
            var sourceParents = parents.ContainsKey(selected) ? parents : previousParents;
            while (selected is not null && (FindList(selected) is null || !selected.IsEnabled))
            {
                sourceParents.TryGetValue(selected, out var parent);
                selected = parent;
            }
        }
        if (selected is null && !_selectedInitialItem)
            selected = visible.Find(static item => item.IsEnabled) ?? footer.Find(static item => item.IsEnabled);

        if (!ReferenceEquals(SelectedItem, selected))
            SetCurrentValue(SelectedItemProperty, selected);
        else
        {
            var visibleSelection = FindList(selected) is not null ? selected : null;
            SetNativeSelection(visibleSelection);
            DisplayPage(visibleSelection?.Page);
        }
    }

    private static void RemoveMissing(
        ObservableCollection<NavigationViewItem> current, HashSet<NavigationViewItem> desired)
    {
        for (var i = current.Count - 1; i >= 0; i--)
        {
            if (!desired.Contains(current[i]))
                current.RemoveAt(i);
        }
    }

    private static void MatchOrder(
        ObservableCollection<NavigationViewItem> current, List<NavigationViewItem> desired)
    {
        for (var i = 0; i < desired.Count; i++)
        {
            var item = desired[i];
            if (i < current.Count && ReferenceEquals(current[i], item))
                continue;
            var oldIndex = current.IndexOf(item);
            if (oldIndex >= 0)
                current.Move(oldIndex, i);
            else
                current.Insert(i, item);
        }
    }

    private void DisplayPage(object? page)
    {
        if (page is not null && ReferenceEquals(page, _displayedPage) && ReferenceEquals(Content, page))
            return;
        if (page is not null)
        {
            if (_displayedPage is null || !ReferenceEquals(Content, _displayedPage))
                _previousContent = Content;
            _displayedPage = page;
            SetCurrentValue(ContentProperty, page);
        }
        else if (_displayedPage is not null)
        {
            if (ReferenceEquals(Content, _displayedPage))
                SetCurrentValue(ContentProperty, _previousContent);
            _displayedPage = null;
            _previousContent = null;
        }
    }

    private void UpdatePaneOrientation()
    {
        var horizontal = PanePlacement is SplitViewPanePlacement.Top or SplitViewPanePlacement.Bottom;
        DockPanel.SetDock(_toggle, horizontal ? Dock.Left : Dock.Top);
        DockPanel.SetDock(_footer, horizontal ? Dock.Right : Dock.Bottom);
        ConfigureListOrientation(_menu, horizontal);
        ConfigureListOrientation(_footer, horizontal);
        UpdateFooterLimit(_pane.Bounds.Size);
    }

    private static void ConfigureListOrientation(ListBox list, bool horizontal)
    {
        list.ItemsPanel = new FuncTemplate<Panel?>(() => new VirtualizingStackPanel
        {
            Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical,
        });
        ScrollViewer.SetHorizontalScrollBarVisibility(list, horizontal ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(list, horizontal ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto);
    }

    private void UpdateFooterLimit(Size size)
    {
        var horizontal = PanePlacement is SplitViewPanePlacement.Top or SplitViewPanePlacement.Bottom;
        _footer.MaxWidth = horizontal ? Math.Min(320, size.Width > 0 ? size.Width * 0.45 : 320) : double.PositiveInfinity;
        _footer.MaxHeight = horizontal ? double.PositiveInfinity : Math.Min(180, size.Height > 0 ? size.Height * 0.45 : 180);
    }

    private void OnItemTapped(object? sender, TappedEventArgs e)
    {
        if (FindItem(e.Source) is { } item)
            InvokeItem(item);
    }

    private void OnItemKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || FindItem(e.Source) is not { } item || !item.IsEffectivelyEnabled)
            return;
        if (e.Key is Key.Enter or Key.Space)
        {
            InvokeItem(item);
            e.Handled = true;
            return;
        }
        if (PanePlacement is SplitViewPanePlacement.Top or SplitViewPanePlacement.Bottom)
            return;

        var expandKey = FlowDirection == global::Avalonia.Media.FlowDirection.RightToLeft ? Key.Left : Key.Right;
        var collapseKey = expandKey == Key.Right ? Key.Left : Key.Right;
        if (e.Key == expandKey && item.MenuItems.Count > 0)
        {
            if (!item.IsExpanded)
                item.ToggleExpanded();
            else
            {
                foreach (var child in item.MenuItems)
                {
                    if (child is not null && child.IsEnabled && FindList(child) is not null
                        && _parents.TryGetValue(child, out var parent) && ReferenceEquals(parent, item))
                    {
                        MoveSelection(child);
                        break;
                    }
                }
            }
            e.Handled = true;
        }
        else if (e.Key == collapseKey)
        {
            if (item.IsExpanded && item.MenuItems.Count > 0)
            {
                item.ToggleExpanded();
                e.Handled = true;
            }
            else if (_parents.TryGetValue(item, out var parent) && parent is { IsEnabled: true })
            {
                MoveSelection(parent);
                e.Handled = true;
            }
        }
    }

    private static NavigationViewItem? FindItem(object? source)
    {
        for (var visual = source as Visual; visual is not null; visual = visual.GetVisualParent())
        {
            if (visual is NavigationViewItem item)
                return item;
            // Interactive header content keeps its own pointer and keyboard behavior.
            if (visual is InputElement { Focusable: true })
                return null;
        }
        return null;
    }

    private void MoveSelection(NavigationViewItem item)
    {
        SetCurrentValue(SelectedItemProperty, item);
        FindList(item)?.ScrollIntoView(item);
        item.Focus();
    }

    private void InvokeItem(NavigationViewItem item)
    {
        if (!item.IsEffectivelyEnabled || FindList(item) is null)
            return;
        SetCurrentValue(SelectedItemProperty, item);
        ItemInvoked?.Invoke(this, new(item));
    }
}

/// <summary>An original, directly selectable navigation item; no display-text projection is used.</summary>
public sealed class NavigationViewItem : ListBoxItem
{
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<NavigationViewItem, object?>(nameof(Header));
    public static readonly StyledProperty<string?> IconProperty =
        AvaloniaProperty.Register<NavigationViewItem, string?>(nameof(Icon));
    public static readonly StyledProperty<object?> PageProperty =
        AvaloniaProperty.Register<NavigationViewItem, object?>(nameof(Page));
    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<NavigationViewItem, bool>(nameof(IsExpanded), defaultBindingMode: BindingMode.TwoWay);

    private readonly NativeButton _expander;
    private readonly StackPanel _row;

    public NavigationViewItem()
    {
        Classes.Add("aw-fluent-navigation-item");
        var icon = new TextBlock
        {
            Width = 28,
            TextAlignment = global::Avalonia.Media.TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        icon.Bind(TextBlock.TextProperty, this.GetObservable(IconProperty));
        var header = new ContentPresenter { VerticalAlignment = VerticalAlignment.Center };
        header.Bind(ContentPresenter.ContentProperty, this.GetObservable(HeaderProperty));
        _expander = new NativeButton
        {
            Width = 24,
            Height = 24,
            MinWidth = 24,
            MinHeight = 24,
            Padding = new Thickness(0),
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        _expander.Click += (_, e) =>
        {
            ToggleExpanded();
            e.Handled = true;
        };
        _row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children = { icon, header, _expander },
        };
        Content = _row;
        MenuItems.CollectionChanged += (_, _) => UpdateExpander();
        UpdateExpander();
    }

    public NavigationViewItem(object? header, string? icon = null, object? page = null) : this()
    {
        Header = header;
        Icon = icon;
        Page = page;
        if (header is string label)
            AutomationProperties.SetName(this, label);
    }

    /// <summary>Child nodes, retained by reference and shown when this node expands.</summary>
    public ObservableCollection<NavigationViewItem> MenuItems { get; } = new();

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public void ToggleExpanded()
    {
        if (MenuItems.Count > 0)
            SetCurrentValue(IsExpandedProperty, !IsExpanded);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public string? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>Optional retained page content, read when this item is selected.</summary>
    public object? Page
    {
        get => GetValue(PageProperty);
        set => SetValue(PageProperty, value);
    }

    internal void SetHierarchyDepth(int depth) =>
        _row.Margin = new Thickness(Math.Min(depth, 8) * 12, 0, 0, 0);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsExpandedProperty && _expander is not null)
            UpdateExpander();
    }

    private void UpdateExpander()
    {
        _expander.IsVisible = MenuItems.Count > 0;
        _expander.Content = IsExpanded ? "\u2304" : "\u203a";
        var label = IsExpanded ? "Collapse submenu" : "Expand submenu";
        AutomationProperties.SetName(_expander, label);
        ToolTip.SetTip(_expander, label);
    }

    protected override Type StyleKeyOverride => typeof(ListBoxItem);
}

public sealed class NavigationViewItemInvokedEventArgs(NavigationViewItem invokedItem) : EventArgs
{
    public NavigationViewItem InvokedItem { get; } = invokedItem;
}

public sealed class NavigationViewSelectionChangedEventArgs(
    NavigationViewItem? previousItem, NavigationViewItem? selectedItem) : EventArgs
{
    public NavigationViewItem? PreviousItem { get; } = previousItem;
    public NavigationViewItem? SelectedItem { get; } = selectedItem;
}
