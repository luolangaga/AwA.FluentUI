using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using NativeButton = global::Avalonia.Controls.Button;
using AwAButton = global::AwA.FluentUI.Avalonia.Button;
using NativeMenuItem = global::Avalonia.Controls.MenuItem;

namespace AwA.FluentUI.Avalonia;

/// <summary>A retained breadcrumb item with optional templating and activation.</summary>
public sealed class BreadcrumbBarItem : AvaloniaObject
{
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<BreadcrumbBarItem, object?>(nameof(Content));
    public static readonly StyledProperty<IDataTemplate?> ContentTemplateProperty =
        AvaloniaProperty.Register<BreadcrumbBarItem, IDataTemplate?>(nameof(ContentTemplate));
    public static readonly StyledProperty<string?> OverflowLabelProperty =
        AvaloniaProperty.Register<BreadcrumbBarItem, string?>(nameof(OverflowLabel));
    public static readonly StyledProperty<bool> IsEnabledProperty =
        AvaloniaProperty.Register<BreadcrumbBarItem, bool>(nameof(IsEnabled), true);

    public BreadcrumbBarItem() { }
    public BreadcrumbBarItem(object? content, Action? click = null) => (Content, Click) = (content, click);

    public object? Content { get => GetValue(ContentProperty); set => SetValue(ContentProperty, value); }
    public IDataTemplate? ContentTemplate { get => GetValue(ContentTemplateProperty); set => SetValue(ContentTemplateProperty, value); }
    public string? OverflowLabel { get => GetValue(OverflowLabelProperty); set => SetValue(OverflowLabelProperty, value); }
    public bool IsEnabled { get => GetValue(IsEnabledProperty); set => SetValue(IsEnabledProperty, value); }
    public Action? Click { get; set; }
    public object? Tag { get; set; }
}

public sealed class BreadcrumbBarItemClickedEventArgs(object? item, int index) : EventArgs
{
    public object? Item { get; } = item;
    public int Index { get; } = index;

    /// <summary>Cancel only the optional built-in truncation; the item activation has already happened.</summary>
    public bool CancelTruncation { get; set; }
}

/// <summary>A breadcrumb path with native buttons and a native menu for hidden ancestors.</summary>
/// <remarks>Measure actual item widths and retain the visible suffix, including the current item.</remarks>
public sealed class BreadcrumbBar : Panel
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<BreadcrumbBar, IEnumerable?>(nameof(ItemsSource));
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<BreadcrumbBar, IDataTemplate?>(nameof(ItemTemplate));
    public static readonly StyledProperty<int> MaxVisibleItemsProperty =
        AvaloniaProperty.Register<BreadcrumbBar, int>(nameof(MaxVisibleItems), int.MaxValue, coerce: (_, value) => Math.Max(1, value));
    public static readonly StyledProperty<string> OverflowButtonLabelProperty =
        AvaloniaProperty.Register<BreadcrumbBar, string>(nameof(OverflowButtonLabel), "Show parent locations");

    public static readonly StyledProperty<Func<object?, string?>?> ItemLabelSelectorProperty =
        AvaloniaProperty.Register<BreadcrumbBar, Func<object?, string?>?>(nameof(ItemLabelSelector));
    public static readonly StyledProperty<bool> TruncateOnItemClickProperty =
        AvaloniaProperty.Register<BreadcrumbBar, bool>(nameof(TruncateOnItemClick));
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<BreadcrumbBar, bool>(nameof(ReduceMotion));

    private static readonly FuncDataTemplate<string> PlainCrumbTemplate = new((text, _) =>
        new TextBlock
        {
            Text = text,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.NoWrap,
            LineHeight = 19,
            VerticalAlignment = VerticalAlignment.Center,
        });

    private readonly AwAButton _overflow;
    private readonly MenuFlyout _flyout;
    private readonly List<Row> _rows = new();
    private readonly EventHandler<AvaloniaPropertyChangedEventArgs> _itemChanged;
    private readonly NotifyCollectionChangedEventHandler _sourceChanged;
    private INotifyCollectionChanged? _observedSource;
    private int _first;
    private int _overflowCount = -1;
    private Row? _focusToRestore;
    private bool _initialized;
    private bool _batchingSource;

    public BreadcrumbBar()
    {
        Classes.Add("aw-fluent-breadcrumb");
        ClipToBounds = true;
        AutomationProperties.SetName(this, "Breadcrumb");
        _flyout = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedLeft };
        _overflow = CreatePathButton();
        _overflow.Content = "\u2026";
        _overflow.ContentTemplate = PlainCrumbTemplate;
        _overflow.MinWidth = 24;
        _overflow.Flyout = _flyout;
        _overflow.Classes.Add("aw-fluent-breadcrumb-overflow");
        Children.Add(_overflow);
        ApplyVisibility(_overflow, false);

        var weakBar = new WeakReference<BreadcrumbBar>(this);
        _itemChanged = (_, _) =>
        {
            if (weakBar.TryGetTarget(out var bar))
                bar.RefreshRows();
        };
        _sourceChanged = (sender, _) =>
        {
            if (Dispatcher.UIThread.CheckAccess())
            {
                if (weakBar.TryGetTarget(out var bar)) bar.RefreshObservedSource(sender);
            }
            else
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (weakBar.TryGetTarget(out var bar)) bar.RefreshObservedSource(sender);
                });
            }
        };
        Items.CollectionChanged += _sourceChanged;
        AddHandler(KeyDownEvent, OnBreadcrumbKeyDown, RoutingStrategies.Bubble);
        _initialized = true;
        ApplyOverflowLabel();
    }

    public BreadcrumbBar(params BreadcrumbBarItem[] items) : this()
    {
        ArgumentNullException.ThrowIfNull(items);
        foreach (var item in items)
            Items.Add(item);
    }

    public ObservableCollection<BreadcrumbBarItem> Items { get; } = new();
    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public IDataTemplate? ItemTemplate { get => GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public int MaxVisibleItems { get => GetValue(MaxVisibleItemsProperty); set => SetValue(MaxVisibleItemsProperty, value); }
    public string OverflowButtonLabel { get => GetValue(OverflowButtonLabelProperty); set => SetValue(OverflowButtonLabelProperty, value); }

    /// <summary>Label used when an item has no configured text template, and in overflow when no item label is supplied.</summary>
    public Func<object?, string?>? ItemLabelSelector
    {
        get => GetValue(ItemLabelSelectorProperty);
        set => SetValue(ItemLabelSelectorProperty, value);
    }

    /// <summary>
    /// When enabled, activation removes later entries from the current writable IList.
    /// The default is controlled mode: ItemClicked raises the original item and index without editing its source.
    /// </summary>
    public bool TruncateOnItemClick
    {
        get => GetValue(TruncateOnItemClickProperty);
        set => SetValue(TruncateOnItemClickProperty, value);
    }

    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }

    public event EventHandler<BreadcrumbBarItemClickedEventArgs>? ItemClicked;

    /// <summary>Activates a path item by its original index, including an item in overflow.</summary>
    public void Invoke(int index)
    {
        if ((uint)index >= (uint)_rows.Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        Invoke(_rows[index]);
    }

    /// <summary>Removes all descendants after the supplied original index, without changing a read-only source.</summary>
    public bool TryTruncateAfter(int index)
    {
        if ((uint)index >= (uint)_rows.Count) throw new ArgumentOutOfRangeException(nameof(index));
        if ((ItemsSource ?? Items) is not IList { IsReadOnly: false, IsFixedSize: false } list ||
            list.Count != _rows.Count) return false;
        if (index == list.Count - 1) return true;
        _batchingSource = true;
        try
        {
            for (var i = list.Count - 1; i > index; i--) list.RemoveAt(i);
        }
        finally
        {
            _batchingSource = false;
            RebuildRows();
        }
        return true;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (!_initialized)
            return;
        if (change.Property == ItemsSourceProperty)
        {
            if (_observedSource is not null && !ReferenceEquals(_observedSource, Items))
                _observedSource.CollectionChanged -= _sourceChanged;
            _observedSource = ItemsSource as INotifyCollectionChanged;
            if (_observedSource is not null && !ReferenceEquals(_observedSource, Items))
                _observedSource.CollectionChanged += _sourceChanged;
            RebuildRows();
        }
        else if (change.Property == ItemTemplateProperty || change.Property == ItemLabelSelectorProperty ||
                 change.Property == ReduceMotionProperty)
            RefreshRows();
        else if (change.Property == MaxVisibleItemsProperty)
            InvalidateMeasure();
        else if (change.Property == OverflowButtonLabelProperty)
            ApplyOverflowLabel();
        else if (change.Property == FlowDirectionProperty)
        {
            _flyout.Placement = FlowDirection == global::Avalonia.Media.FlowDirection.RightToLeft
                ? PlacementMode.BottomEdgeAlignedRight : PlacementMode.BottomEdgeAlignedLeft;
            RefreshRows();
        }
    }

    private void ApplyOverflowLabel()
    {
        AutomationProperties.SetName(_overflow, OverflowButtonLabel);
        ToolTip.SetTip(_overflow, OverflowButtonLabel);
    }

    private void RefreshObservedSource(object? sender)
    {
        if (!_batchingSource && (sender is null || ReferenceEquals(sender, ItemsSource ?? Items)))
            RebuildRows();
    }

    private void RebuildRows()
    {
        // Snapshot before editing the visual tree. Match by occurrence and reference,
        // not a projected label (different ancestors can have the same name).
        var source = ItemsSource ?? Items;
        var old = _rows.ToArray();
        var next = new List<Row>();
        var used = new HashSet<Row>();
        var byIdentity = new Dictionary<object, Queue<Row>>(ReferenceEqualityComparer.Instance);
        var nullRows = new Queue<Row>();
        foreach (var row in old)
        {
            if (row.Item is not { } key)
            {
                nullRows.Enqueue(row);
                continue;
            }
            if (!byIdentity.TryGetValue(key, out var occurrences))
                byIdentity[key] = occurrences = new Queue<Row>();
            occurrences.Enqueue(row);
        }
        // A string is a single supplied location, not a sequence of characters.
        IEnumerable entries = source is string text ? new[] { text } : source;
        foreach (var item in entries)
        {
            Queue<Row>? occurrences = item is null ? nullRows : byIdentity.GetValueOrDefault(item);
            var selected = occurrences is { Count: > 0 } ? occurrences.Dequeue() : CreateRow(item);
            used.Add(selected);
            next.Add(selected);
        }

        var focusRemoved = false;
        foreach (var row in old)
        {
            if (used.Contains(row))
                continue;
            focusRemoved |= row.Button.IsFocused;
            if (ReferenceEquals(row, _focusToRestore))
                _focusToRestore = null;
            if (row.Item is BreadcrumbBarItem model)
                model.PropertyChanged -= _itemChanged;
            Children.Remove(row.Button);
            Children.Remove(row.Separator);
        }
        _rows.Clear();
        _rows.AddRange(next);
        RefreshRows();
        if (focusRemoved)
            Dispatcher.UIThread.Post(() => FocusVisibleEdge(last: true), DispatcherPriority.Input);
    }

    private Row CreateRow(object? item)
    {
        var button = CreatePathButton();
        button.Classes.Add("aw-fluent-breadcrumb-item");
        var separator = new CrumbChevron
        {
            Width = 16,
            Height = 16,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false,
        };
        AutomationProperties.SetAccessibilityView(separator, AccessibilityView.Raw);
        var row = new Row(item, button, separator);
        button.Click += (_, _) => Invoke(row);
        ApplyVisibility(button, false);
        separator.Opacity = 0;
        Children.Add(separator);
        Children.Add(button);
        if (item is BreadcrumbBarItem model)
            model.PropertyChanged += _itemChanged;
        return row;
    }

    private static AwAButton CreatePathButton() => new()
    {
        IsSubtle = true,
        Height = 26,
        MinHeight = 0,
        MinWidth = 0,
        Padding = new Thickness(1, 0),
        BorderThickness = new Thickness(0),
        ClipToBounds = true,
    };

    private void RefreshRows()
    {
        _overflow.Height = ItemTemplate is null ? 26 : 25;
        _overflow.ReduceMotion = ReduceMotion;
        for (var i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            var model = row.Item as BreadcrumbBarItem;
            var isCurrent = i == _rows.Count - 1;
            row.Button.IsEnabled = model?.IsEnabled != false;
            var template = model?.ContentTemplate ?? ItemTemplate;
            var content = model is null ? row.Item : model.Content;
            if (model?.ContentTemplate is not null)
                content = model.Tag ?? model.Content;
            else if (template is not null)
                content = row.Item;
            else if (content is not Control)
                content = ItemLabelSelector?.Invoke(row.Item) ?? content?.ToString() ?? string.Empty;

            row.Button.Content = content;
            row.Button.ContentTemplate = template ?? (content is string ? PlainCrumbTemplate : null);
            row.Button.Height = ItemTemplate is null ? 26 : 25;
            row.Button.ReduceMotion = ReduceMotion;
            row.Button.Classes.Set("current", isCurrent);
            row.Button.TabIndex = i + 1;
            AutomationProperties.SetName(row.Button, GetLabel(row, overflow: false));
            AutomationProperties.SetHelpText(row.Button, isCurrent ? "Current location" : "");
        }
        _overflowCount = -1;
        InvalidateMeasure();
    }

    private string GetLabel(Row row, bool overflow)
    {
        var model = row.Item as BreadcrumbBarItem;
        if (overflow && model?.OverflowLabel is { Length: > 0 } label)
            return label;
        if (ItemLabelSelector?.Invoke(row.Item) is { Length: > 0 } text)
            return text;
        var content = model is null ? row.Item : model.Content;
        if (content is Control control)
        {
            var name = AutomationProperties.GetName(control);
            return !string.IsNullOrWhiteSpace(name) ? name :
                control is TextBlock { Text.Length: > 0 } textBlock ? textBlock.Text! : "Location";
        }
        return content?.ToString() ?? "Location";
    }

    private void Invoke(Row row)
    {
        var index = _rows.IndexOf(row);
        if (index < 0 || !IsEffectivelyEnabled || row.Item is BreadcrumbBarItem { IsEnabled: false })
            return;
        var args = new BreadcrumbBarItemClickedEventArgs(row.Item, index);
        var source = ItemsSource ?? Items;
        bool fromOverflow = index < _first;
        (row.Item as BreadcrumbBarItem)?.Click?.Invoke();
        ItemClicked?.Invoke(this, args);

        // Event handlers may navigate, replace, or already edit the source. Never
        // truncate a different path as a side effect of the original activation.
        if (!TruncateOnItemClick || args.CancelTruncation ||
            !ReferenceEquals(source, ItemsSource ?? Items) || _rows.IndexOf(row) != index ||
            !TryTruncateAfter(index)) return;
        if (fromOverflow)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (_rows.Count > 0 && ReferenceEquals(_rows[^1], row) && row.Button.IsTabStop)
                    row.Button.Focus(NavigationMethod.Directional);
            }, DispatcherPriority.Input);
        }
    }

    protected override Size MeasureOverride(Size available)
    {
        var natural = new Size(double.PositiveInfinity, available.Height);
        _overflow.Measure(natural);
        foreach (var row in _rows)
        {
            row.Button.Measure(natural);
            row.Separator.Measure(natural);
        }

        var (first, width) = GetLayout(available.Width);
        var height = first > 0 ? _overflow.DesiredSize.Height : 0d;
        for (var i = first; i < _rows.Count; i++)
            height = Math.Max(height, Math.Max(_rows[i].Button.DesiredSize.Height, _rows[i].Separator.DesiredSize.Height));
        return new Size(Math.Min(available.Width, width), height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var (first, _) = GetLayout(finalSize.Width);
        _first = first;
        UpdateOverflow(first);

        var x = 0d;
        if (first > 0)
        {
            // Keep some room for the current item even if its label is unusually long.
            var minimumCurrent = Math.Min(36, finalSize.Width / 2);
            Put(_overflow, Math.Min(_overflow.DesiredSize.Width, Math.Max(0, finalSize.Width - minimumCurrent)));
        }
        else
            _overflow.Arrange(default);
        for (var i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            if (i < first)
            {
                if (row.Button.IsFocused)
                    MoveFocusToOverflow(row);
                ApplyVisibility(row.Button, false);
                row.Button.Arrange(default);
                row.Separator.Opacity = 0;
                row.Separator.Arrange(default);
                continue;
            }
            ApplyVisibility(row.Button, true);
            var separatorWidth = i > 0 ? row.Separator.DesiredSize.Width : 0;
            if (i == _rows.Count - 1 && finalSize.Width - x < separatorWidth + Math.Min(24, row.Button.DesiredSize.Width))
                separatorWidth = 0;
            if (separatorWidth > 0)
            {
                row.Separator.Opacity = 1;
                Put(row.Separator, separatorWidth);
            }
            else
            {
                row.Separator.Opacity = 0;
                row.Separator.Arrange(default);
            }
            Put(row.Button, row.Button.DesiredSize.Width);
        }

        if (_focusToRestore is { } restore && _rows.IndexOf(restore) >= first && _overflow.IsFocused)
        {
            _focusToRestore = null;
            Dispatcher.UIThread.Post(() =>
            {
                if (_overflow.IsFocused && restore.Button.IsTabStop)
                    restore.Button.Focus(NavigationMethod.Directional);
            }, DispatcherPriority.Input);
        }
        ApplyVisibility(_overflow, first > 0);
        return finalSize;

        void Put(Control control, double width)
        {
            var actual = Math.Min(width, Math.Max(0, finalSize.Width - x));
            control.Arrange(new Rect(x, 0, actual, finalSize.Height));
            x += actual;
        }
    }

    private (int First, double Width) GetLayout(double available)
    {
        var width = 0d;
        var first = Math.Max(0, _rows.Count - MaxVisibleItems);
        for (var i = first; i < _rows.Count; i++)
            width += ItemWidth(i);
        while (first < _rows.Count - 1 && width + (first > 0 ? _overflow.DesiredSize.Width : 0) > available)
            width -= ItemWidth(first++);
        return (first, width + (first > 0 ? _overflow.DesiredSize.Width : 0));

        double ItemWidth(int i) => _rows[i].Button.DesiredSize.Width + (i > 0 ? _rows[i].Separator.DesiredSize.Width : 0);
    }

    private void UpdateOverflow(int first)
    {
        if (first == _overflowCount)
            return;
        if (_flyout.IsOpen)
            _flyout.Hide();
        var menu = new List<NativeMenuItem>();
        for (var i = first - 1; i >= 0; i--)
        {
            var row = _rows[i];
            var item = new NativeMenuItem
            {
                Header = GetLabel(row, overflow: true),
                IsEnabled = row.Button.IsEnabled,
                FlowDirection = FlowDirection,
            };
            item.Click += (_, _) => Invoke(row);
            menu.Add(item);
        }
        _flyout.ItemsSource = menu;
        _overflowCount = first;
    }

    private static void ApplyVisibility(NativeButton button, bool visible)
    {
        if (button.IsTabStop == visible && button.IsHitTestVisible == visible && button.Opacity == (visible ? 1 : 0))
            return;
        button.IsHitTestVisible = visible;
        button.IsTabStop = visible;
        button.Opacity = visible ? 1 : 0;
        AutomationProperties.SetAccessibilityView(button, visible ? AccessibilityView.Content : AccessibilityView.Raw);
    }

    private void MoveFocusToOverflow(Row row)
    {
        _focusToRestore = row;
        Dispatcher.UIThread.Post(() =>
        {
            if (row.Button.IsFocused && _first > 0 && _rows.IndexOf(row) < _first)
                _overflow.Focus(NavigationMethod.Directional);
        }, DispatcherPriority.Input);
    }

    private bool FocusVisibleEdge(bool last)
    {
        if (!last && _first > 0 && _overflow.Focus(NavigationMethod.Directional))
            return true;
        for (var i = last ? _rows.Count - 1 : _first; i >= _first && i < _rows.Count; i += last ? -1 : 1)
        {
            if (_rows[i].Button.Focus(NavigationMethod.Directional))
                return true;
        }
        return last && _first > 0 && _overflow.Focus(NavigationMethod.Directional);
    }

    private void OnBreadcrumbKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None)
            return;
        var from = _overflow.IsFocused && _first > 0 ? _first - 1 : _rows.FindIndex(row => row.Button.IsFocused);
        if (from < 0)
            return;
        if (e.Key == Key.Home || e.Key == Key.End)
        {
            e.Handled = FocusVisibleEdge(last: e.Key == Key.End);
            return;
        }
        if (e.Key is not (Key.Left or Key.Right))
            return;

        var forward = e.Key == Key.Right;
        if (FlowDirection == global::Avalonia.Media.FlowDirection.RightToLeft)
            forward = !forward;
        for (var i = from + (forward ? 1 : -1); i >= _first && i < _rows.Count; i += forward ? 1 : -1)
        {
            if (_rows[i].Button.Focus(NavigationMethod.Directional))
            {
                e.Handled = true;
                return;
            }
        }
        if (!forward && _first > 0)
            e.Handled = _overflow.Focus(NavigationMethod.Directional);
    }

    private sealed record Row(object? Item, AwAButton Button, CrumbChevron Separator);

    private sealed class CrumbChevron : Control
    {
        // Match the 16 DIP AwA glyph slot with a small open chevron, independent
        // of platform icon-font availability. Avalonia mirrors it with its RTL parent.
        private static readonly Geometry Chevron = Geometry.Parse("M -2 -4.25 L 2.25 0 L -2 4.25");
        private static readonly IBrush Light = Brush.Parse("#9E000000");
        private static readonly IBrush Dark = Brush.Parse("#C5FFFFFF");

        public CrumbChevron()
        {
            ActualThemeVariantChanged += (_, _) => InvalidateVisual();
            ResourcesChanged += (_, _) => InvalidateVisual();
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);
            var stroke = this.TryFindResource("TextFillColorSecondaryBrush", ActualThemeVariant, out var resource) &&
                         resource is IBrush brush ? brush : ActualThemeVariant == ThemeVariant.Dark ? Dark : Light;
            using var translation = context.PushTransform(Matrix.CreateTranslation(Bounds.Width / 2, Bounds.Height / 2));
            context.DrawGeometry(null, new Pen(stroke, 1), Chevron);
        }
    }
}
