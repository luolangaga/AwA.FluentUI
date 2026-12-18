using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia;

// Uses the native ComboBox ItemContainerGenerator and original source indices,
// and bounds container realization to the filtered physical viewport plus one row each way.
internal sealed class ComboBoxFilteredItemsPanel : VirtualizingPanel
{
    private sealed record Entry(int Ordinal, int SourceIndex, bool Own);
    private sealed class OwnItem { public int Index = -1; }

    private readonly Dictionary<Control, Entry> _entries = [];
    private readonly SortedDictionary<int, Control> _realized = [];
    private readonly ConditionalWeakTable<Control, OwnItem> _ownPrepared = new();
    private readonly List<int> _map = [];
    private readonly Func<IReadOnlyList<int>> _sourceIndices;
    private double[] _measured = [];
    private bool _mapDirty = true;
    private Rect? _lastViewport;
    private readonly double _estimate;
    private int _scrollRequest = -1;
    private int _projectionGeneration;

    public ComboBoxFilteredItemsPanel(Func<IReadOnlyList<int>> sourceIndices, double estimatedHeight = 37)
    {
        _sourceIndices = sourceIndices;
        _estimate = estimatedHeight;
        EffectiveViewportChanged += UpdateViewport;
    }

    private double HeightAt(int ordinal) => _measured[ordinal] > 0 ? _measured[ordinal] : _estimate;

    private void UpdateViewport(object? sender, EffectiveViewportChangedEventArgs e)
    {
        var current = e.EffectiveViewport;
        if (!double.IsFinite(current.Y) || !double.IsFinite(current.Height) || current.Height <= 0) return;
        if (_lastViewport is { } existing && Math.Abs(existing.Y-current.Y)<.5 &&
            Math.Abs(existing.Height-current.Height)<.5) return;
        _lastViewport = current;
        InvalidateMeasure();
    }

    public void InvalidateProjection()
    {
        _projectionGeneration++;
        _mapDirty = true;
        _scrollRequest = -1;
        InvalidateMeasure();
    }

    protected override void OnItemsChanged(IReadOnlyList<object?> items, NotifyCollectionChangedEventArgs e)
    {
        InvalidateProjection();
    }

    protected override void OnItemsControlChanged(ItemsControl? oldValue)
    {
        // VirtualizingPanel owns final visual detachment; our index map must not
        // survive a new collection or a new owner. Preserve
        // prepared user-owned containers while live but release detach references.
        _projectionGeneration++;
        _mapDirty = true;
        _scrollRequest = -1;
        _lastViewport = null;
        if (ItemsControl is null)
        {
            _entries.Clear();
            _realized.Clear();
            _ownPrepared.Clear();
            _map.Clear();
            _measured = [];
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        InvalidateMeasure();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        // ItemsPresenter removes the panel from the visual tree before disconnecting
        // its generator. Release logical children while that generator still owns them.
        if (ItemContainerGenerator is not null)
            foreach (var ordinal in _realized.Keys.ToArray()) Remove(ordinal);
        InvalidateProjection();
        base.OnDetachedFromVisualTree(e);
    }

    protected override Size MeasureOverride(Size available)
    {
        if (!this.IsAttachedToVisualTree() || ItemContainerGenerator is not { } generator) return default;
        if (_mapDirty)
        {
            foreach (var ordinal in _realized.Keys.ToArray()) Remove(ordinal);
            _map.Clear();
            foreach (int index in _sourceIndices())
                if ((uint)index < (uint)Items.Count) _map.Add(index);
            _measured = new double[_map.Count];
            _mapDirty = false;
        }
        if (_map.Count == 0) return default;

        // Popup's ScrollViewer uses infinite measure in its scrolling axis. Use a
        // small budget until it delivers its actual physical effective viewport.
        var start = Math.Max(0, _lastViewport?.Y ?? 0);
        var viewport = _lastViewport?.Height ?? (double.IsFinite(available.Height) ? Math.Max(_estimate, available.Height) : 504);
        double extentBefore = 0;
        for (int i = 0; i < _map.Count; i++) extentBefore += HeightAt(i);
        var top = Math.Min(start, Math.Max(0, extentBefore - viewport));
        var min = Math.Max(0, top - _estimate);
        var max = top + viewport + _estimate;
        int anchor = 0;
        double y = 0;
        while (anchor+1 < _map.Count && y + HeightAt(anchor) <= min)
            y += HeightAt(anchor++);

        int last = anchor;
        double width = 0;
        for (; last < _map.Count && (y < max || last==anchor); last++)
        {
            var child = Realize(last, generator);
            child.Measure(new Size(available.Width, double.PositiveInfinity));
            _measured[last] = Math.Max(1, child.DesiredSize.Height);
            y += _measured[last];
            width = Math.Max(width, child.DesiredSize.Width);
        }
        if (_scrollRequest >= 0)
        {
            int target = _map.BinarySearch(_scrollRequest);
            if (target >= 0)
            {
                var child = Realize(target, generator);
                child.Measure(new Size(available.Width, double.PositiveInfinity));
                _measured[target] = Math.Max(1, child.DesiredSize.Height);
                width = Math.Max(width, child.DesiredSize.Width);
            }
            else _scrollRequest = -1;
        }
        foreach (var ordinal in _realized.Keys.ToArray())
            if ((ordinal < anchor || ordinal >= last) && _map[ordinal] != _scrollRequest)
                Remove(ordinal);

        var height = 0d;
        for (int i = 0; i < _map.Count; i++) height += HeightAt(i);
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        int ordinal = 0;
        double top = 0;
        Control? request = null;
        foreach (var pair in _realized)
        {
            while (ordinal < pair.Key) top += HeightAt(ordinal++);
            pair.Value.Arrange(new Rect(0,top,finalSize.Width,HeightAt(ordinal)));
            if (_map[ordinal] == _scrollRequest) request = pair.Value;
        }
        if (request != null)
        {
            _scrollRequest = -1;
            int generation = _projectionGeneration;
            // BringIntoView must see arranged bounds; do not stage repeated layout
            // requests for the same index.
            global::Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (generation == _projectionGeneration && request.IsAttachedToVisualTree()) request.BringIntoView();
            }, global::Avalonia.Threading.DispatcherPriority.Loaded);
        }
        return finalSize;
    }

    private Control Realize(int ordinal, global::Avalonia.Controls.Generators.ItemContainerGenerator generator)
    {
        if (_realized.TryGetValue(ordinal,out var old)) return old;
        var index = _map[ordinal];
        var item = Items[index];
        bool needs = generator.NeedsContainer(item,index,out var key);
        Control control = needs ? generator.CreateContainer(item,index,key) : (Control)item!;
        var info = needs ? null : _ownPrepared.GetValue(control, _ => new OwnItem());
        var firstUse = info is null || info.Index < 0;
        if (firstUse) generator.PrepareItemContainer(control,item,index);
        int insertion = _realized.Keys.TakeWhile(o => o < ordinal).Count();
        _realized.Add(ordinal,control);
        _entries.Add(control,new Entry(ordinal,index,!needs));
        InsertInternalChild(insertion,control);
        if (firstUse) generator.ItemContainerPrepared(control,item,index);
        else if (info!.Index != index) generator.ItemContainerIndexChanged(control,info.Index,index);
        if (info is not null) info.Index = index;
        return control;
    }

    private void Remove(int ordinal)
    {
        var control = _realized[ordinal];
        _realized.Remove(ordinal);
        var entry = _entries[control];
        _entries.Remove(control);
        if (!entry.Own) ItemContainerGenerator!.ClearItemContainer(control);
        RemoveInternalChild(control);
    }

    protected override Control? ContainerFromIndex(int index)
    {
        if (_mapDirty || index < 0) return null;
        var ordinal = _map.BinarySearch(index);
        if (_realized.TryGetValue(ordinal,out var control)) return control;
        return ordinal >= 0 && Items[index] is Control item && _ownPrepared.TryGetValue(item,out _) ? item : null;
    }

    protected override int IndexFromContainer(Control control) =>
        !_mapDirty && _entries.TryGetValue(control,out var entry) ? entry.SourceIndex : -1;
    protected override IEnumerable<Control>? GetRealizedContainers() => Children;

    protected override Control? ScrollIntoView(int index)
    {
        if (_mapDirty || _map.BinarySearch(index)<0) return null;
        if (ContainerFromIndex(index) is { } control && _entries.ContainsKey(control))
        {
            control.BringIntoView();
            return control;
        }
        _scrollRequest = index;
        InvalidateMeasure();
        return null;
    }

    protected override IInputElement? GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
    {
        if (_mapDirty || _map.Count == 0) return null;
        int fromOrdinal = from is Control c && _entries.TryGetValue(c, out var entry) ? entry.Ordinal : -1;
        int next = direction switch
        {
            NavigationDirection.First => 0,
            NavigationDirection.Last => _map.Count-1,
            NavigationDirection.Down => fromOrdinal+1,
            NavigationDirection.Up => fromOrdinal < 0 ? _map.Count-1 : fromOrdinal-1,
            _ => -1
        };
        if (wrap && direction is NavigationDirection.Down or NavigationDirection.Up)
            next = (next + _map.Count) % _map.Count;
        return next >= 0 && next < _map.Count ? ScrollIntoView(_map[next]) : null;
    }
}
