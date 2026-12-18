using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwAUI.UI;
using AwAUI.Controls.Primitives;
using Native = AwAUI.Controls;
using DG = AwAUI.Controls.DataGrid;
using UiText = AwAUI.UI.Text;
using Axis = AwAUI.Controls.Primitives.Orientation;
using Modes = AwAUI.Controls.Primitives.SelectionMode;

namespace AwA.FluentUI;

public sealed partial class ItemsControl : Native.ItemsControl
{
    public ItemsControl() { Class = "fl-items"; }
    public ItemsControl(IEnumerable items) : this() => ItemsSource = items;
}

public sealed partial class ItemsRepeater : Native.Control
{
    public IList? ItemsSource { get; set; }
    public Func<object?, Node>? ItemTemplate { get; set; }
    public Func<object?, object>? ItemKey { get; set; }
    public int Columns { get; set; } = 1;
    public int Overscan { get; set; } = 2;
    public double? ItemHeight { get; set; } = 40;
    public double? ItemWidth { get; set; } = 112;
    public double RowSpacing { get; set; }
    public double ColumnSpacing { get; set; }
    public Axis Orientation { get; set; } = Axis.Vertical;
    public ScrollController? ScrollController { get; set; }
    public CollectionLayout? Layout { get; set; }
    public DataTemplateSelector? ItemTemplateSelector { get; set; }
    private Node Present(object? value) => ItemTemplateSelector?.SelectTemplate(value)?.LoadContent(value)
        ?? ItemTemplate?.Invoke(value) ?? value as Node ?? new UiText(value?.ToString() ?? "");
    protected override Node Build()
    {
        if (Layout is not (null or StackLayout or UniformGridLayout) || Layout is ItemsWrapGrid)
        {
            var body = new Native.ItemsControl { ItemsSource = ItemsSource, ItemTemplate = Present, ItemsPanel = Layout.Arrange };
            return Apply(new Div { Style = "overflow:auto;", ScrollController = ScrollController, Children = [body] }, "fl-repeater");
        }
        var grid = Layout as UniformGridLayout;
        var stack = Layout as StackLayout;
        var virtualized = Layout as VirtualizingStackPanel;
        return new Native.ItemsRepeater
        {
            Id = Id, Class = Class, Style = Style, AriaLabel = AriaLabel, Ref = Ref, Attributes = Attributes,
            ItemKey = ItemKey, ItemTemplate = ItemTemplateSelector == null ? ItemTemplate : Present,
            ItemsSource = ItemsSource, Overscan = virtualized?.Overscan ?? Overscan,
            ItemHeight = virtualized?.ItemSize ?? grid?.MinItemHeight ?? ItemHeight, ItemWidth = grid?.MinItemWidth ?? ItemWidth,
            RowGap = grid?.MinRowSpacing ?? stack?.Spacing ?? RowSpacing, ColumnGap = grid?.MinColumnSpacing ?? stack?.Spacing ?? ColumnSpacing,
            Orientation = stack?.Orientation ?? Orientation, Lanes = grid?.MaximumRowsOrColumns ?? Columns, ScrollController = ScrollController
        };
    }
}

/// <summary>Keeps the viewport on the virtualizer itself to avoid nested, competing scroll ports.</summary>
public sealed partial class ItemsRepeaterScrollHost : Native.Control
{
    public double VerticalAnchorRatio { get; set; }
    private readonly ScrollController _controller = new();
    public ItemsRepeater? Repeater { get; set; }
    public ScrollController? Controller { get; set; }
    public ScrollController Viewport => Controller ?? _controller;
    public Task BringIntoView(int index)
    {
        if (Repeater is not { } r || r.ItemsSource == null || index < 0 || index >= r.ItemsSource.Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        var row = index / Math.Max(1, r.Columns);
        return r.Orientation == Axis.Vertical
            ? Viewport.ScrollTo(0, row * ((r.ItemHeight ?? 32) + r.RowSpacing))
            : Viewport.ScrollTo(row * ((r.ItemWidth ?? 32) + r.ColumnSpacing), 0);
    }
    protected override Node Build()
    {
        var host = Apply(new Div(), "fl-repeater-host");
        if (Repeater is { } r)
        {
            r.ScrollController = Viewport;
            host.Children.Add(r);
        }
        return host;
    }
}

public sealed partial class ItemContainer : Native.Control
{
    private readonly ControllableState<bool> _selected = new();
    public ItemContainer() { }
    public ItemContainer(Node child) => Child = child;
    public Node? Child { get; set; }
    public bool? IsSelected { get; set; }
    public bool DefaultSelected { get; set; }
    public bool CanUserSelect { get; set; } = true;
    public bool IsEnabled { get; set; } = true;
    public bool ShowSelectionCheckBox { get; set; }
    public Action<bool>? IsSelectedChanged { get; set; }
    public Action? ItemInvoked { get; set; }
    protected override Node Build()
    {
        bool selected = _selected.Sync(IsSelected, DefaultSelected, IsSelectedChanged);
        void Invoke()
        {
            if (!IsEnabled) return;
            if (CanUserSelect) _selected.Set(!_selected.Value);
            ItemInvoked?.Invoke();
        }
        var item = Apply(new Div
        {
            Role = Role.Option, TabIndex = IsEnabled ? 0 : null,
            OnClick = e => { if (!e.DefaultPrevented) Invoke(); },
            OnKeyDown = e => { if (e.Key is " " or "Enter" && !e.IsRepeat) { e.PreventDefault(); Invoke(); } }
        }, "fl-item");
        item.Attributes["aria-selected"] = selected ? "true" : "false";
        item.Attributes["aria-disabled"] = !IsEnabled ? "true" : null;
        if (ShowSelectionCheckBox) item.Children.Add(new Div { Class = "fl-item-check", Children = [new UiText(selected ? "✓" : "")] });
        if (Child != null) item.Children.Add(Child);
        return item;
    }
}

public enum ListViewSelectionMode { None, Single, Multiple, Extended }

/// <summary>Selection, focus traversal, incremental collection updates and row virtualization share AwAUI's list model.</summary>
public partial class ListView : Native.Control
{
    public ListView() { }
    public ListView(IEnumerable items) => ItemsSource = items;
    public IEnumerable? ItemsSource { get; set; }
    public NodeList? Children { get; set; }
    public Func<object?, Node>? ItemTemplate { get; set; }
    public int? SelectedIndex { get; set; }
    public int DefaultSelectedIndex { get; set; } = -1;
    public ListViewSelectionMode SelectionMode { get; set; } = ListViewSelectionMode.Single;
    public bool IsEnabled { get; set; } = true;
    public bool IsItemClickEnabled { get; set; }
    public bool IsVirtualized { get; set; }
    public bool CanReorderItems { get; set; }
    public double? ItemHeight { get; set; } = 40;
    public int Overscan { get; set; } = 2;
    public Action<int>? SelectedIndexChanged { get; set; }
    public Action<object?>? ItemClick { get; set; }
    public Action<int, int>? ItemsReordered { get; set; }
    public Action<SelectionModelSelectionChangedEventArgs<object?>>? SelectionChanged { get; set; }
    public DataTemplateSelector? ItemTemplateSelector { get; set; }
    public ItemsPanelTemplate? ItemsPanel { get; set; }
    public GroupStyle? GroupStyle { get; set; }
    protected virtual string ListClass => "fl-list fl-list-view";
    protected virtual Func<NodeList, Node>? Panel => ItemsPanel == null ? null : ItemsPanel.Create;
    private PointerDragSession<int> _drag;
    private int _dropIndex = -1;
    private bool _moved;
    private int _generation;

    private Node Present(object? value)
    {
        var child = ItemTemplateSelector?.SelectTemplate(value)?.LoadContent(value) ?? ItemTemplate?.Invoke(value) ?? value as Node ?? new UiText(value?.ToString() ?? "");
        if (!IsItemClickEnabled && !CanReorderItems) return child;
        var row = new Div { Class = "fl-list-face", Children = [child] };
        if (IsItemClickEnabled)
        {
            row.OnClick = e => { if (!_moved && IsEnabled && !e.DefaultPrevented) ItemClick?.Invoke(value); };
            row.OnKeyDown = e => { if (IsEnabled && e.Key == "Enter") ItemClick?.Invoke(value); };
        }
        if (CanReorderItems && ItemsSource is IList { IsReadOnly: false, IsFixedSize: false } items)
        {
            row.OnPointerDown = e =>
            {
                _moved = false;
                if (!IsEnabled || e.Button != AwAUI.Platform.PointerButtons.Left || e.CurrentTarget is not { } target) return;
                _dropIndex = items.IndexOf(value);
                if (_dropIndex >= 0) _drag.Begin(target, e, _dropIndex);
            };
            row.OnPointerMove = e =>
            {
                if (!_drag.IsActiveFor(e) || items.Count == 0 || e.CurrentTarget is not { } target) return;
                var distance = e.Position.Y - _drag.StartPosition.Y;
                if (Math.Abs(distance) < 5 && !_moved) return;
                _moved = true;
                _dropIndex = Math.Clamp(_drag.State + (int)Math.Round(distance / Math.Max(1, ItemHeight ?? target.BoundingRect.Height)), 0, items.Count - 1);
                target.SetStyleOverride("transform", FormattableString.Invariant($"translateY({distance}px)"));
                target.SetStyleOverride("opacity", "0.7");
            };
            void End(PointerEvent e, bool commit)
            {
                if (!_drag.EndIfMatches(e, out int old)) return;
                e.CurrentTarget?.SetStyleOverride("transform", null);
                e.CurrentTarget?.SetStyleOverride("opacity", null);
                if (!_moved || !commit || old == _dropIndex || old >= items.Count || _dropIndex >= items.Count || !Equals(items[old], value)) return;
                items.RemoveAt(old);
                items.Insert(_dropIndex, value);
                if (items is not System.Collections.Specialized.INotifyCollectionChanged) _generation++;
                ItemsReordered?.Invoke(old, _dropIndex);
                Invalidate();
            }
            row.OnPointerUp = e => End(e, true);
            row.OnPointerCancel = e => End(e, false);
        }
        return row;
    }

    protected override Node Build()
    {
        var mode = SelectionMode switch
        {
            ListViewSelectionMode.Multiple => Modes.Multiple | Modes.Toggle,
            ListViewSelectionMode.Extended => Modes.Multiple,
            _ => Modes.Single
        };
        bool selectable = SelectionMode != ListViewSelectionMode.None;
        IEnumerable? source = ItemsSource;
        var panel = Panel;
        var virtualized = ItemsPanel?.Panel as VirtualizingStackPanel;
        if (source is CollectionViewSource { IsSourceGrouped: true } grouped)
        {
            var style = GroupStyle ?? new GroupStyle();
            var groups = grouped.CollectionGroups;
            source = groups.SelectMany(group => group.GroupItems).ToArray();
            var inner = panel;
            panel = rows => style.Arrange(rows, groups, inner);
            virtualized = null;
        }
        var inlineChecks = SelectionMode == ListViewSelectionMode.Multiple && SelectedIndex is null
            && this is not (ListBox or ItemsView) ? "fl-list-view-inline-checks" : "";
        return new Native.ListBox
        {
            Key = _generation, Id = Id, Class = $"{ListClass} {inlineChecks} {Class}", Style = Style, Ref = Ref,
            AriaLabel = AriaLabel, Attributes = Attributes, ItemsSource = source, Children = Children,
            ItemTemplate = Present, ItemsPanel = panel, IsEnabled = IsEnabled, SelectionMode = mode,
            SelectedIndex = selectable ? SelectedIndex : -1, DefaultSelectedIndex = DefaultSelectedIndex,
            SelectedIndexChanged = selectable ? SelectedIndexChanged : null, SelectionChanged = selectable ? SelectionChanged : null,
            IsVirtualized = virtualized != null || (IsVirtualized && panel == null), ItemHeight = virtualized?.ItemSize ?? ItemHeight, Overscan = virtualized?.Overscan ?? Overscan
        };
    }
}

public sealed partial class ListBox : ListView
{
    public ListBox() { }
    public ListBox(IEnumerable items) : base(items) { }
    protected override string ListClass => "fl-list fl-listbox";
}

public partial class ItemsView : ListView
{
    public ItemsView() { }
    public ItemsView(IEnumerable items) : base(items) { }
    public int Columns { get; set; } = 1;
    public int Spacing { get; set; } = 6;
    public Func<NodeList, Node>? Layout { get; set; }
    protected override string ListClass => Columns > 1 ? "fl-list fl-grid-view" : "fl-list fl-items-view";
    protected override Func<NodeList, Node>? Panel => Layout ?? base.Panel ?? (Columns <= 1 ? null : GridPanel);
    private Node GridPanel(NodeList nodes) => new Div
    {
        Style = $"display:grid;grid-template-columns:repeat({Math.Max(1, Columns)},minmax(0,1fr));gap:{Math.Max(0, Spacing)}px;",
        Children = nodes
    };
}

public sealed partial class GridView : ItemsView
{
    public GridView() => Columns = 3;
    public GridView(IEnumerable items) : this() => ItemsSource = items;
}

public sealed partial class TreeView : Native.Control
{
    public IReadOnlyList<TreeViewNode>? RootNodes { get; set; }
    public IReadOnlyList<Native.TreeViewItem>? ItemsSource { get; set; }
    public Func<Native.TreeViewItem, Node>? ItemTemplate { get; set; }
    public Func<Native.TreeViewItem, Task<IReadOnlyList<Native.TreeViewItem>>>? LoadChildren { get; set; }
    public Action<Native.TreeViewItem, Exception>? ChildLoadFailed { get; set; }
    public bool IsVirtualized { get; set; }
    public bool IsEnabled { get; set; } = true;
    public double? ItemHeight { get; set; } = 32;
    public object? SelectedKey { get; set; }
    public object? DefaultSelectedKey { get; set; }
    public TreeViewSelectionMode SelectionMode { get; set; } = TreeViewSelectionMode.Single;
    /// <summary>Controls the checked items in Multiple mode. A checked parent includes its enabled children.</summary>
    public IReadOnlyCollection<object>? SelectedKeys { get; set; }
    public IReadOnlyCollection<object>? DefaultSelectedKeys { get; set; }
    public IReadOnlyList<object> CurrentSelectedKeys => _multi?.SelectedKeys ?? [];
    public Action<IReadOnlyList<object>>? SelectedKeysChanged { get; set; }
    public IReadOnlyCollection<object>? ExpandedKeys { get; set; }
    public IReadOnlyCollection<object>? DefaultExpandedKeys { get; set; }
    public Action<IReadOnlyCollection<object>>? ExpandedKeysChanged { get; set; }
    public Action<object?>? SelectedKeyChanged { get; set; }
    public Action<Native.TreeViewItem>? ItemInvoked { get; set; }

    readonly Ref<Element> _nativeTree = new();
    readonly ConcurrentDictionary<object, IReadOnlyList<Native.TreeViewItem>> _checkedChildren = new();
    TreeCheckSelection? _multi;
    RowChrome? _rowChrome;

    async Task<IReadOnlyList<Native.TreeViewItem>> LoadCheckedChildren(Native.TreeViewItem item)
    {
        var root = Root;
        var children = await LoadChildren!(item).ConfigureAwait(false);
        if (root != null && ReferenceEquals(Root, root))
        {
            _checkedChildren[item.Key] = children ?? [];
            if (root.Host?.Dispatcher is { } dispatcher && !dispatcher.CheckAccess())
                dispatcher.Post(() => { if (ReferenceEquals(root, Root)) Invalidate(); });
            else Invalidate();
        }
        return children ?? [];
    }

    protected override void OnMount()
    {
        if (Root is not { } root) return;
        _rowChrome = new RowChrome(root, this);
        root.AddObserver(_rowChrome);
        _rowChrome.RefreshAll();
    }

    protected override void OnUnmount()
    {
        if (_rowChrome is { } chrome) chrome.Detach();
        _rowChrome = null;
        _checkedChildren.Clear();
    }

    // AwAUI indents the entire nested group (or the virtualized item), whereas WinUI
    // indents only its content. Extend each row back across that layout indent so its
    // selection background, focus rectangle, and hit target span the viewport.
    sealed class RowChrome(UIRoot root, TreeView owner) : ElementTreeObserver
    {
        readonly HashSet<Element> _subtrees = [];
        bool _all;
        bool _queued;
        bool _attached = true;
        bool _applying;

        Element? Tree => (owner.Ref ?? owner._nativeTree).Current;

        public void RefreshAll()
        {
            _all = true;
            Queue();
        }

        public void Detach()
        {
            _attached = false;
            _subtrees.Clear();
            root.RemoveObserver(this);
        }

        public override void OnChildInserted(Element parent, Element child)
        {
            if (Tree?.IsInclusiveAncestorOf(parent) != true) return;
            if (parent.GetAttribute("part") is not ("group" or "extent" or "item") && !ReferenceEquals(parent, Tree)) return;
            // A row may be inserted separately from its item by reconciliation.
            _subtrees.Add(parent.GetAttribute("part") == "item" ? parent : child);
            Queue();
        }

        public override void OnAttributeChanged(Element element, string name, string? oldValue)
        {
            if (_applying || name is not ("aria-level" or "aria-selected" or "data-fl-tree-index") ||
                Tree?.IsInclusiveAncestorOf(element) != true) return;
            if (name == "data-fl-tree-index")
            {
                if (element.Parent?.Parent?.Parent is not { } item) return;
                element = item;
            }
            if (element.GetAttribute("part") != "item") return;
            _subtrees.Add(element);
            Queue();
        }

        void Queue()
        {
            if (_queued) return;
            _queued = true;
            root.RequestAfterLayout(Apply);
        }

        void Apply()
        {
            _queued = false;
            if (!_attached || Tree is not { } tree) return;
            _applying = true;
            try
            {
                tree.SetAttributeOverride("aria-multiselectable", owner._multi != null ? "true" : null);
                if (_all) Update(tree, tree);
                else foreach (var element in _subtrees)
                    if (element.IsAttached && tree.IsInclusiveAncestorOf(element)) Update(element, tree);
            }
            finally
            {
                _applying = false;
                _all = false;
                _subtrees.Clear();
            }
        }

        void Update(Element element, Element tree)
        {
            // A user template may contain another tree; it manages its own chrome.
            if (!ReferenceEquals(element, tree) && element.Role == Role.Tree) return;

            if (element.GetAttribute("part") == "item" && element.Role == Role.TreeItem &&
                int.TryParse(element.GetAttribute("aria-level"), out int level))
            {
                int depth = Math.Max(0, level - 1);
                var row = element.Children.FirstOrDefault(child => child.GetAttribute("part") == "row");
                if (row != null)
                {
                    // The stock virtualized tree currently inserts an 18 DIP indent.
                    // The non-virtualized groups here use the native 16 DIP indent.
                    int inheritedIndent = depth * (owner.IsVirtualized ? 18 : 16);
                    row.SetStyleOverride("margin-inline-start", depth == 0 ? null : FormattableString.Invariant($"{-inheritedIndent}px"));
                    row.SetStyleOverride("--fw-tree-indent", depth == 0 ? null : FormattableString.Invariant($"{depth * 16}px"));
                    if (owner._multi is { } selection)
                    {
                        var label = row.Children.FirstOrDefault(child => child.GetAttribute("part") == "label");
                        var token = label?.Children.FirstOrDefault()?.GetAttribute("data-fl-tree-index");
                        var state = int.TryParse(token, out int index) ? selection.StateOf(index) : "off";
                        var previous = row.GetAttribute("data-tree-check");
                        if (previous != state)
                        {
                            var motion = (previous, state) switch
                            {
                                ("off", "on") => "draw",
                                ("on", "off") => "erase-mark",
                                ("mixed", "off") => "erase-dash",
                                _ => null
                            };
                            row.SetAttributeOverride("data-tree-check-motion", motion);
                            row.SetAttributeOverride("data-tree-check", state);
                        }
                        element.SetAttributeOverride("aria-checked", state == "mixed" ? "mixed" : state == "on" ? "true" : "false");
                        element.SetAttributeOverride("aria-selected", state == "on" ? "true" : "false");
                    }
                    else
                    {
                        row.SetAttributeOverride("data-tree-check", null);
                        row.SetAttributeOverride("data-tree-check-motion", null);
                        element.SetAttributeOverride("aria-checked", null);
                        element.SetAttributeOverride("aria-selected", null);
                    }
                }
            }

            foreach (var child in element.Children)
            {
                if (child.GetAttribute("part") == "row") continue;
                Update(child, tree);
            }
        }
    }

    protected override Node Build()
    {
        _rowChrome?.RefreshAll();
        var nodes = RootNodes?.SelectMany(item => item.Walk()).ToDictionary(item => item.Key);
        var items = RootNodes?.Select(x => x.Snapshot()).ToArray() ?? ItemsSource;
        if (SelectionMode == TreeViewSelectionMode.Multiple)
            _multi = new TreeCheckSelection(items, _checkedChildren,
                SelectedKeys ?? _multi?.SelectedKeys ?? DefaultSelectedKeys ??
                nodes?.Values.Where(item => item.IsSelected).Select(item => item.Key).ToArray() ?? []);
        else
            _multi = null;
        var selection = _multi;

        Node Label(Native.TreeViewItem item) =>
            ItemTemplate?.Invoke(item) ?? (nodes?.GetValueOrDefault(item.Key) as TreeViewItem)?.HeaderContent ?? new UiText(item.Header);

        Node SelectionLabel(Native.TreeViewItem item)
        {
            var label = new Div { Style = "display:flex;align-items:center", Children = [Label(item)] };
            label.Attributes["data-fl-tree-index"] = selection!.IndexOf(item.Key).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return label;
        }

        var tree = new Native.TreeView
        {
            Id = Id, Class = $"fl-tree {(selection != null ? "fl-tree-multiple" : "")} {Class}", Style = Style,
            Ref = Ref ?? _nativeTree, AriaLabel = AriaLabel, Attributes = Attributes, Items = items,
            ItemTemplate = selection == null ? Label : SelectionLabel,
            IsSelectionControlled = SelectionMode != TreeViewSelectionMode.Single,
            SelectedKey = SelectionMode == TreeViewSelectionMode.Single ? SelectedKey : null,
            DefaultSelectedKey = SelectionMode == TreeViewSelectionMode.Single
                ? DefaultSelectedKey ?? nodes?.Values.FirstOrDefault(item => item.IsSelected)?.Key : null,
            SelectedKeyChanged = SelectionMode == TreeViewSelectionMode.Single ? SelectedKeyChanged : selection == null ? null : key =>
            {
                if (key == null || !selection.Toggle(key)) return;
                if (nodes != null && SelectedKeys == null)
                    foreach (var node in nodes.Values) node.IsSelected = selection.SelectedKeys.Contains(node.Key);
                SelectedKeysChanged?.Invoke(selection.SelectedKeys);
                Invalidate();
            },
            ExpandedKeys = ExpandedKeys,
            DefaultExpandedKeys = DefaultExpandedKeys ?? nodes?.Values.Where(x => x.IsExpanded).Select(x => x.Key).ToArray(),
            ExpandedKeysChanged = ExpandedKeysChanged, ItemActivated = ItemInvoked, IsEnabled = IsEnabled,
            LoadChildren = selection != null && LoadChildren != null ? LoadCheckedChildren : LoadChildren,
            ChildLoadFailed = ChildLoadFailed, ItemHeight = ItemHeight, IsVirtualized = IsVirtualized
        };
        if (nodes != null)
        {
            if (SelectionMode == TreeViewSelectionMode.Single)
                tree.SelectedKeyChanged = key => { foreach (var node in nodes.Values) node.IsSelected = Equals(node.Key, key); SelectedKeyChanged?.Invoke(key); };
            tree.ExpandedKeysChanged = keys => { foreach (var node in nodes.Values) node.IsExpanded = keys.Contains(node.Key); ExpandedKeysChanged?.Invoke(keys); };
        }
        return tree;
    }
}

public sealed partial class TableView : Native.Control
{
    public IEnumerable? ItemsSource { get; set; }
    public IList<DG.DataGridColumn>? Columns { get; set; }
    public bool IsReadOnly { get; set; } = true;
    public bool CanSortColumns { get; set; } = true;
    public bool IsVirtualized { get; set; } = true;
    public bool IsEnabled { get; set; } = true;
    public double RowHeight { get; set; } = 40;
    public double HeaderHeight { get; set; } = 40;
    public Func<object?, object?>? RowKey { get; set; }
    public DG.SelectionMode SelectionMode { get; set; } = DG.SelectionMode.Extended;
    public DG.DataGridGridLines GridLines { get; set; } = DG.DataGridGridLines.Horizontal;
    public DG.DataGridHeadersVisibility HeadersVisibility { get; set; } = DG.DataGridHeadersVisibility.Column;
    public Action<DG.DataGridSelectionChangedEventArgs>? SelectionChanged { get; set; }
    public int? SelectedIndex { get; set; }
    public Action<int>? SelectedIndexChanged { get; set; }
    protected override Node Build()
    {
        var table = new DG.DataGrid
        {
            Id = Id, Class = $"fl-table {Class}", Style = Style, Ref = Ref, AriaLabel = AriaLabel, Attributes = Attributes,
            IsEnabled = IsEnabled, ItemsSource = ItemsSource, AutoGenerateColumns = Columns == null,
            RowHeight = RowHeight, HeaderHeight = HeaderHeight, ColumnWidth = DG.DataGridLength.Star(),
            GridLines = GridLines, HeadersVisibility = HeadersVisibility, RowKey = RowKey,
            IsReadOnly = IsReadOnly, CanUserSortColumns = CanSortColumns, IsVirtualized = IsVirtualized,
            SelectionMode = SelectionMode, SelectionChanged = SelectionChanged, SelectedIndexChanged = SelectedIndexChanged,
            IsSelectionControlled = SelectedIndex.HasValue
        };
        if (SelectedIndex is int selected) table.SelectedIndex = selected;
        if (Columns != null) table.Columns = Columns;
        return table;
    }
}

public sealed partial class FlipView : Native.Control
{
    private readonly ControllableState<int> _selected = new();
    public NodeList? Children { get; set; }
    public IEnumerable? ItemsSource { get; set; }
    public Func<object?, Node>? ItemTemplate { get; set; }
    public int? SelectedIndex { get; set; }
    public int DefaultSelectedIndex { get; set; }
    public Action<int>? SelectedIndexChanged { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsLooping { get; set; }
    public bool ShowIndicators { get; set; }
    public bool ShowNavigation { get; set; } = true;
    /// <summary>The direction in which pages move. Horizontal is the default.</summary>
    public Axis Orientation { get; set; } = Axis.Horizontal;
    protected override Node Build()
    {
        NodeList slides = ItemsSource == null ? Children ?? [] : [];
        if (ItemsSource != null)
            foreach (var item in ItemsSource) slides.Add(ItemTemplate?.Invoke(item) ?? item as Node ?? new UiText(item?.ToString() ?? ""));
        var count = slides.Count;
        int index = Math.Clamp(_selected.Sync(SelectedIndex.HasValue, SelectedIndex.GetValueOrDefault(),
            DefaultSelectedIndex, SelectedIndexChanged), 0, Math.Max(0, count - 1));
        var attributes = new AttributeDictionary(Attributes);
        var caller = attributes.TryGetValue("onkeydown", out var key) ? key as Action<KeyEvent> : null;
        attributes["onkeydown"] = (Action<KeyEvent>)(e =>
        {
            caller?.Invoke(e);
            SelectFromKeyboard(e, index, count);
        });
        if (IsEnabled && count > 1 && !ShowNavigation && !ShowIndicators && !attributes.ContainsKey("tabindex"))
            attributes["tabindex"] = "0";
        if (Orientation == Axis.Vertical) return BuildVertical(slides, index, attributes);
        return new Native.Carousel
        {
            Id = Id, Class = $"fl-flip {Class}", Style = Style, Ref = Ref, AriaLabel = AriaLabel, Attributes = attributes,
            Children = slides, SelectedIndex = index,
            SelectedIndexChanged = value => _selected.Set(value), ShowIndicators = ShowIndicators, ShowNavigation = ShowNavigation,
            IsLooping = IsLooping, IsEnabled = IsEnabled, PreviousLabel = "上一项", NextLabel = "下一项"
        };
    }

    private void SelectFromKeyboard(KeyEvent e, int index, int count)
    {
        if (!IsEnabled || count <= 1 || e.DefaultPrevented || e.Modifiers != AwAUI.Platform.KeyModifiers.None ||
            e.Target is not { } target || e.CurrentTarget is not { } region)
            return;
        // Nav buttons are siblings of the viewport. Ignore slide contents and indicator tabs.
        if (!ReferenceEquals(target, region) &&
            (!ReferenceEquals(target.Parent, region) || target.GetAttribute("part") is not ("previous" or "next")))
            return;
        bool rtl = region.ComputedStyle?.Direction == AwAUI.Css.Values.CssDirection.Rtl;
        bool vertical = Orientation == Axis.Vertical;
        int? destination = e.Key switch
        {
            "ArrowLeft" when !vertical => index + (rtl ? 1 : -1),
            "ArrowRight" when !vertical => index + (rtl ? -1 : 1),
            "ArrowUp" when vertical => index - 1,
            "ArrowDown" when vertical => index + 1,
            "Home" => 0,
            "End" => count - 1,
            _ => null,
        };
        if (destination is not int next) return;
        e.PreventDefault();
        next = IsLooping ? (next + count) % count : Math.Clamp(next, 0, count - 1);
        if (next != index) _selected.Set(next);
    }
}
