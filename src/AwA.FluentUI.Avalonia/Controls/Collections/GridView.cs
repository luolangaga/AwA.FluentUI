using System;
using System.Collections;
using System.Collections.Generic;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using NativeListBox = global::Avalonia.Controls.ListBox;
using NativeListBoxItem = global::Avalonia.Controls.ListBoxItem;

namespace AwA.FluentUI.Avalonia;

/// <summary>Selectable grid of original data items, with native item containers and a wrapping panel.</summary>
public sealed class GridView : NativeListBox
{
    public static readonly StyledProperty<int> ColumnsProperty =
        AvaloniaProperty.Register<GridView, int>(nameof(Columns), 3, validate: value => value is >= 1 and <= 512);

    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<GridView, double>(nameof(Spacing), 6, validate: IsSize);

    public static readonly StyledProperty<double> MinItemWidthProperty =
        AvaloniaProperty.Register<GridView, double>(nameof(MinItemWidth), 0, validate: IsSize);

    public static readonly StyledProperty<double> ItemHeightProperty =
        AvaloniaProperty.Register<GridView, double>(nameof(ItemHeight), double.NaN,
            validate: value => double.IsNaN(value) || IsSize(value));

    public static readonly StyledProperty<bool> IsItemClickEnabledProperty =
        AvaloniaProperty.Register<GridView, bool>(nameof(IsItemClickEnabled));

    protected override Type StyleKeyOverride => typeof(NativeListBox);

    public GridView()
    {
        Classes.Add("aw-fluent-grid-view");
        // Callers can replace the default with any Avalonia panel or virtualizing panel via ItemsPanel.
        SetValue(ItemsPanelProperty, new FuncTemplate<Panel?>(CreateGridPanel), BindingPriority.Style);
    }

    public GridView(IEnumerable items, IDataTemplate? itemTemplate = null) : this()
    {
        ArgumentNullException.ThrowIfNull(items);
        ItemTemplate = itemTemplate;
        ItemsSource = items;
    }

    public int Columns { get => GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
    public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }
    /// <summary>Reduces the effective column count at narrow widths; zero uses a fixed column count.</summary>
    public double MinItemWidth { get => GetValue(MinItemWidthProperty); set => SetValue(MinItemWidthProperty, value); }
    /// <summary>The row height, or NaN to size each row to its tallest item.</summary>
    public double ItemHeight { get => GetValue(ItemHeightProperty); set => SetValue(ItemHeightProperty, value); }
    public bool IsItemClickEnabled { get => GetValue(IsItemClickEnabledProperty); set => SetValue(IsItemClickEnabledProperty, value); }

    /// <summary>Raised for an unhandled tap or Enter on a native grid item.</summary>
    public event EventHandler<GridViewItemClickEventArgs>? ItemClick;

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) => new GridViewItem();

    protected override void OnTapped(TappedEventArgs e)
    {
        base.OnTapped(e);
        if (!e.Handled && IsItemClickEnabled && IsEffectivelyEnabled && FindContainer(e.Source) is { } container)
            Invoke(container);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None && IsEffectivelyEnabled &&
            IsItemClickEnabled && e.Source is NativeListBoxItem item && Invoke(item))
            e.Handled = true;
    }

    private NativeListBoxItem? FindContainer(object? source)
    {
        for (var element = source as Visual; element is not null && !ReferenceEquals(element, this);
            element = element.GetVisualParent())
        {
            if (element is NativeListBoxItem item) return item;
        }
        return null;
    }

    private bool Invoke(NativeListBoxItem container)
    {
        var index = IndexFromContainer(container);
        if (!container.IsEffectivelyEnabled || index < 0) return false;
        ItemClick?.Invoke(this, new(ItemFromContainer(container), index));
        return true;
    }

    private Panel CreateGridPanel()
    {
        var panel = new GridPanel();
        panel.Bind(GridPanel.ColumnsProperty, this.GetObservable(ColumnsProperty));
        panel.Bind(GridPanel.SpacingProperty, this.GetObservable(SpacingProperty));
        panel.Bind(GridPanel.MinItemWidthProperty, this.GetObservable(MinItemWidthProperty));
        panel.Bind(GridPanel.ItemHeightProperty, this.GetObservable(ItemHeightProperty));
        return panel;
    }

    private static bool IsSize(double value) => double.IsFinite(value) && value >= 0;

    private sealed class GridPanel : Panel, INavigableContainer
    {
        public static readonly StyledProperty<int> ColumnsProperty =
            AvaloniaProperty.Register<GridPanel, int>("Columns", 3);
        public static readonly StyledProperty<double> SpacingProperty =
            AvaloniaProperty.Register<GridPanel, double>("Spacing", 6);
        public static readonly StyledProperty<double> MinItemWidthProperty =
            AvaloniaProperty.Register<GridPanel, double>("MinItemWidth");
        public static readonly StyledProperty<double> ItemHeightProperty =
            AvaloniaProperty.Register<GridPanel, double>("ItemHeight", double.NaN);

        private readonly List<Control> _items = new();
        private readonly List<double> _rowHeights = new();
        private int _columns = 1;

        static GridPanel() => AffectsMeasure<GridPanel>(ColumnsProperty, SpacingProperty, MinItemWidthProperty, ItemHeightProperty);

        protected override Size MeasureOverride(Size availableSize)
        {
            _items.Clear();
            _rowHeights.Clear();
            foreach (var child in Children)
                if (child.IsVisible) _items.Add(child);
            if (_items.Count == 0) return default;

            var spacing = GetValue(SpacingProperty);
            var itemHeight = GetValue(ItemHeightProperty);
            _columns = GetColumnCount(availableSize.Width, spacing);
            var horizontalGap = HorizontalGap(availableSize.Width, spacing);
            var availableItemWidth = ColumnWidth(availableSize.Width, horizontalGap);
            var itemConstraint = new Size(availableItemWidth, double.IsNaN(itemHeight) ? double.PositiveInfinity : itemHeight);
            double widest = 0;
            double rowHeight = 0;
            double totalHeight = 0;

            for (var index = 0; index < _items.Count; index++)
            {
                var child = _items[index];
                child.Measure(itemConstraint);
                widest = Math.Max(widest, child.DesiredSize.Width);
                rowHeight = double.IsNaN(itemHeight) ? Math.Max(rowHeight, child.DesiredSize.Height) : itemHeight;
                if ((index + 1) % _columns != 0 && index + 1 != _items.Count) continue;
                _rowHeights.Add(rowHeight);
                totalHeight += rowHeight;
                rowHeight = 0;
            }

            var width = double.IsFinite(availableItemWidth) ? availableSize.Width :
                widest * _columns + horizontalGap * (_columns - 1);
            return new(width, totalHeight + spacing * (_rowHeights.Count - 1));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var spacing = GetValue(SpacingProperty);
            var horizontalGap = HorizontalGap(finalSize.Width, spacing);
            var width = ColumnWidth(finalSize.Width, horizontalGap);
            double y = 0;

            for (var row = 0; row < _rowHeights.Count; row++)
            {
                var height = _rowHeights[row];
                for (var column = 0; column < _columns; column++)
                {
                    var index = row * _columns + column;
                    if (index >= _items.Count) break;
                    _items[index].Arrange(new Rect(column * (width + horizontalGap), y, width, height));
                }
                y += height + spacing;
            }

            return finalSize;
        }

        private int GetColumnCount(double width, double spacing)
        {
            var columns = GetValue(ColumnsProperty);
            var minimumWidth = GetValue(MinItemWidthProperty);
            if (minimumWidth == 0 || !double.IsFinite(width)) return columns;
            return (int)Math.Clamp(Math.Floor((width + spacing) / (minimumWidth + spacing)), 1, columns);
        }

        private double HorizontalGap(double width, double requested) =>
            _columns <= 1 ? 0 : double.IsFinite(width) ? Math.Min(requested, width / (_columns - 1)) : requested;

        private double ColumnWidth(double availableWidth, double gap) =>
            Math.Max(0, (availableWidth - gap * (_columns - 1)) / _columns);

        IInputElement? INavigableContainer.GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
        {
            if (_items.Count == 0) return null;
            var origin = from is Control child ? _items.IndexOf(child) : -1;
            if (direction == NavigationDirection.First) return SearchLinear(0, 1, wrap: false, except: -1);
            if (direction == NavigationDirection.Last) return SearchLinear(_items.Count - 1, -1, wrap: false, except: -1);

            if (direction is NavigationDirection.Down or NavigationDirection.Up && origin >= 0)
            {
                var directionStep = direction == NavigationDirection.Down ? 1 : -1;
                return SearchRows(origin, directionStep, wrap);
            }

            int increment = direction switch
            {
                NavigationDirection.Right or NavigationDirection.Down or NavigationDirection.Next => 1,
                NavigationDirection.Left or NavigationDirection.Up or NavigationDirection.Previous => -1,
                _ => 0,
            };
            if (increment == 0) return null;
            var start = origin >= 0 ? origin + increment : increment > 0 ? 0 : _items.Count - 1;
            return SearchLinear(start, increment, wrap, origin);
        }

        private Control? SearchLinear(int start, int increment, bool wrap, int except)
        {
            for (var distance = 0; distance < _items.Count; distance++)
            {
                var current = start + distance * increment;
                if (wrap) current = (current % _items.Count + _items.Count) % _items.Count;
                if (current < 0 || current >= _items.Count) break;
                if (current != except && IsFocusableItem(_items[current])) return _items[current];
            }
            return null;
        }

        private Control? SearchRows(int origin, int step, bool wrap)
        {
            var column = origin % _columns;
            var row = origin / _columns;
            var rows = (_items.Count - 1) / _columns + 1;
            for (var distance = 1; distance < rows; distance++)
            {
                var current = row + step * distance;
                if (wrap) current = (current % rows + rows) % rows;
                if (current < 0 || current >= rows) break;
                var first = current * _columns;
                var last = Math.Min(first + _columns - 1, _items.Count - 1);
                var nearest = Math.Min(last, first + column);
                for (var offset = 0; offset <= last - first; offset++)
                {
                    var before = nearest - offset;
                    var after = nearest + offset;
                    if (before >= first && IsFocusableItem(_items[before])) return _items[before];
                    if (offset != 0 && after <= last && IsFocusableItem(_items[after])) return _items[after];
                }
            }
            return null;
        }

        private static bool IsFocusableItem(Control element) => element.IsVisible && element.IsEffectivelyEnabled && element.Focusable;
    }
}

/// <summary>Native item container suitable for declarative GridView tiles.</summary>
public sealed class GridViewItem : NativeListBoxItem
{
    protected override Type StyleKeyOverride => typeof(NativeListBoxItem);

    public GridViewItem() => Classes.Add("aw-fluent-grid-view-item");
    public GridViewItem(object? content) : this() => Content = content;
}

public sealed class GridViewItemClickEventArgs(object? item, int index) : EventArgs
{
    public object? Item { get; } = item;
    public int Index { get; } = index;
}

