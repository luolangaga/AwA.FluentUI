using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia;

public sealed partial class FlipView
{
    private static readonly FuncTemplate<Panel?> RetainedPages = new(() => new FlipPagePanel());
    private static readonly FuncTemplate<Panel?> NativePages = new(() => new VirtualizingCarouselPanel());
    // Once the caller opts into upstream swipe/peek, let that same panel
    // also handle their later full-page setting; do not remount pages again.
    private bool _nativePanelOptedIn;
    private sealed class FlipPagePanel : VirtualizingPanel, ILogicalScrollable
    {
        private readonly Dictionary<int, Page> _pages = [];
        private Page? _current, _outgoing;
        private CancellationTokenSource? _transition;
        private IPageTransition? _pendingTransition;
        private int _currentIndex = -1, _previewIndex = -1, _previewSlot;
        private bool _forward;
        private int _suppressTransitionTo = -1;

        internal void InvalidatePages(bool stopTransition = false)
        {
            if (stopTransition) StopTransition();
            InvalidateMeasure();
        }

        internal void RebuildGeneratedPages()
        {
            (ItemsControl as FlipView)?.CancelPageInteraction();
            StopTransition();
            foreach (var (index, page) in _pages.ToArray())
            {
                if (page.OwnContainer) continue;
                if (page == _current) _current = null;
                RemovePage(index, page);
            }
            InvalidateMeasure();
        }

        internal void SuppressGestureTransition(int destination) => _suppressTransitionTo = destination;

        internal void PrepareGestureCommit(int previous, int slot, int destination)
        {
            _suppressTransitionTo = destination;
            Preview(previous, slot);
        }

        internal void Preview(int index, int slot)
        {
            if (_previewIndex == index && _previewSlot == slot) return;
            StopTransition();
            _previewIndex = index;
            _previewSlot = slot;
            InvalidateMeasure();
        }

        protected override Size MeasureOverride(Size available)
        {
            if (ItemsControl is not FlipView owner) return default;
            var index = owner.SelectedIndex;
            var now = GetOrCreate(index);
            bool gestureCommit = _suppressTransitionTo == index;
            _suppressTransitionTo = -1;
            bool selectionChanged = !ReferenceEquals(_current, now);
            if (selectionChanged)
            {
                var previous = _current;
                int previousIndex = _currentIndex;
                StopTransition();
                _current = now;
                if (previous is not null && now is not null && _pages.ContainsValue(previous) &&
                    !gestureCommit && !owner.ReduceMotion && owner.PageTransition is { } transition)
                {
                    _outgoing = previous;
                    _pendingTransition = transition;
                    _forward = index > previousIndex;
                }
            }
            _currentIndex = index;
            var preview = GetOrCreate(_previewIndex);

            // Realize at most the active/preview/outgoing data pages; direct
            // Control items are kept in their original native container after
            // first realization until actually removed from the collection.
            foreach (var (slot, page) in _pages.ToArray())
            {
                var visible = page == now || page == _outgoing || page == preview;
                if (!visible && !page.OwnContainer && Math.Abs(slot - index) > 1)
                    RemovePage(slot, page);
                else
                {
                    page.SetState(visible, page == now);
                    if (visible) page.Control.Measure(available);
                }
            }

            if (selectionChanged && ControlAutomationPeer.FromElement(this) is CurrentPagePeer peer)
                peer.UpdateCurrent();

            var desired = now?.Control.DesiredSize ?? default;
            return new Size(double.IsFinite(available.Width) ? available.Width : desired.Width,
                double.IsFinite(available.Height) ? available.Height : desired.Height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var rect = new Rect(finalSize);
            _outgoing?.Control.Arrange(rect);
            _current?.Control.Arrange(rect);
            if (_pages.TryGetValue(_previewIndex, out var preview) && preview != _current && preview != _outgoing)
            {
                var shift = (ItemsControl as FlipView)?.Orientation == global::Avalonia.Layout.Orientation.Vertical
                    ? new Point(0, finalSize.Height * _previewSlot)
                    : new Point(finalSize.Width * _previewSlot, 0);
                preview.Control.Arrange(new Rect(shift, finalSize));
            }

            if (_pendingTransition is { } transition && _outgoing is { } from && _current is { } to)
            {
                _pendingTransition = null;
                var cancellation = new CancellationTokenSource();
                _transition = cancellation;
                _ = RunTransition(transition, from.Control, to.Control, _forward, cancellation);
            }
            return finalSize;
        }

        private async Task RunTransition(IPageTransition transition, Control from, Control to, bool forward, CancellationTokenSource cancellation)
        {
            try { await transition.Start(from, to, forward, cancellation.Token); }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
            catch (Exception e)
            {
                global::Avalonia.Logging.Logger.TryGet(global::Avalonia.Logging.LogEventLevel.Error, global::Avalonia.Logging.LogArea.Control)
                    ?.Log(this, "FlipView page transition failed: {Error}", e);
            }
            finally
            {
                if (ReferenceEquals(_transition, cancellation))
                {
                    _transition = null;
                    _outgoing = null;
                    InvalidateMeasure();
                }
                cancellation.Dispose();
            }
        }

        private void StopTransition()
        {
            var previous = _transition;
            _transition = null;
            _pendingTransition = null;
            _outgoing = null;
            previous?.Cancel();
        }

        private Page? GetOrCreate(int index)
        {
            if ((uint)index >= (uint)Items.Count || ItemContainerGenerator is not { } generator) return null;
            if (_pages.TryGetValue(index, out var found)) return found;
            var item = Items[index];
            bool needs = generator.NeedsContainer(item, index, out var key);
            var control = needs ? generator.CreateContainer(item, index, key) : (Control)item!;
            if (control.GetVisualParent() is not null)
            {
                // Do not steal a control from another visual parent, or make
                // two copies if it appears twice in a consumer's ItemsSource.
                return (ItemsControl as FlipView)?.SelectedIndex == index
                    ? _pages.Values.FirstOrDefault(x => x.Control == control)
                    : null;
            }

            var page = new Page(control, item, !needs);
            _pages.Add(index, page);
            generator.PrepareItemContainer(control, item, index);
            AddInternalChild(control);
            generator.ItemContainerPrepared(control, item, index);
            return page;
        }

        private void RemovePage(int index, Page page)
        {
            _pages.Remove(index);
            RemoveInternalChild(page.Control);
            page.Dispose();
            if (!page.OwnContainer) ItemContainerGenerator?.ClearItemContainer(page.Control);
        }

        protected override void OnItemsChanged(IReadOnlyList<object?> items, NotifyCollectionChangedEventArgs e)
        {
            // Collection changes can invalidate a pending neighbor. Match
            // cached containers to the same source object before notifying
            // Avalonia, rather than clearing/reparenting still-valid pages.
            (ItemsControl as FlipView)?.CancelPageInteraction();
            StopTransition();
            _previewIndex = -1;

            var old = _pages.ToArray();
            _pages.Clear();
            var removed = new List<Page>();
            var changed = new List<(Page Page, int OldIndex, int NewIndex)>();
            foreach (var (index, page) in old)
            {
                int at = MapIndex(items, index, page.Item, e);
                if (at < 0)
                    removed.Add(page);
                else
                {
                    _pages.Add(at, page);
                    if (index != at) changed.Add((page, index, at));
                }
            }
            foreach (var page in removed)
            {
                if (ReferenceEquals(_current, page)) _current = null;
                RemoveInternalChild(page.Control);
                page.Dispose();
                if (!page.OwnContainer) ItemContainerGenerator?.ClearItemContainer(page.Control);
            }
            foreach (var (page, oldIndex, newIndex) in changed)
                ItemContainerGenerator?.ItemContainerIndexChanged(page.Control, oldIndex, newIndex);
            _currentIndex = (ItemsControl as FlipView)?.SelectedIndex ?? -1;
            InvalidateMeasure();
        }

        private int MapIndex(IReadOnlyList<object?> items, int index, object? item, NotifyCollectionChangedEventArgs e)
        {
            int added = e.NewItems?.Count ?? 0;
            int removed = e.OldItems?.Count ?? 0;
            int start = e.OldStartingIndex;
            int destination = e.NewStartingIndex;
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add when destination >= 0:
                    return index >= destination ? index + added : index;
                case NotifyCollectionChangedAction.Remove when start >= 0:
                    return index < start ? index : index < start + removed ? -1 : index - removed;
                case NotifyCollectionChangedAction.Replace when start >= 0 && start == destination:
                    if (index < start) return index;
                    if (index >= start + removed) return index + added - removed;
                    return index < start + added && ReferenceEquals(items[index], item) ? index : -1;
                case NotifyCollectionChangedAction.Move when start >= 0 && destination >= 0:
                    if (index >= start && index < start + removed) return destination + index - start;
                    var shifted = index < start ? index : index - removed;
                    return shifted < destination ? shifted : shifted + added;
                default:
                    return FindIndex(items, index, item);
            }
        }

        private int FindIndex(IReadOnlyList<object?> items, int oldIndex, object? item)
        {
            if ((uint)oldIndex < (uint)items.Count && !_pages.ContainsKey(oldIndex) && ReferenceEquals(items[oldIndex], item))
                return oldIndex;
            for (int i = 0; i < items.Count; i++)
                if (!_pages.ContainsKey(i) && ReferenceEquals(items[i], item)) return i;
            return -1;
        }

        protected override void OnItemsControlChanged(ItemsControl? oldValue)
        {
            base.OnItemsControlChanged(oldValue);
            if (oldValue is null) return;
            StopTransition();
            foreach (var page in _pages.Values)
            {
                page.Dispose();
                if (!page.OwnContainer && oldValue is FlipView previousOwner)
                {
                    previousOwner.LogicalChildren.Remove(page.Control);
                    previousOwner.ItemContainerGenerator.ClearItemContainer(page.Control);
                }
            }
            _pages.Clear();
            _current = null;
            _currentIndex = _previewIndex = -1;
        }

        protected override AutomationPeer OnCreateAutomationPeer() => new CurrentPagePeer(this);

        // Base Panel automation enumerates every visible visual, including a
        // preview's interactive descendants. Keep the full native peer tree
        // for the selected page only; preview/outgoing pages are paint.
        private sealed class CurrentPagePeer(FlipPagePanel panel) : ControlAutomationPeer(panel)
        {
            protected override IReadOnlyList<AutomationPeer>? GetChildrenCore() =>
                panel._current?.Control is { IsVisible: true } active ? [GetOrCreate(active)] : null;

            internal void UpdateCurrent() => InvalidateChildren();
        }

        protected override Control? ContainerFromIndex(int index) =>
            _pages.TryGetValue(index, out var entry) ? entry.Control :
                index == _currentIndex ? _current?.Control : null;
        protected override int IndexFromContainer(Control container) =>
            ReferenceEquals(container, _current?.Control) ? _currentIndex :
                _pages.FirstOrDefault(x => x.Value.Control == container, new KeyValuePair<int, Page>(-1, null!)).Key;
        protected override IEnumerable<Control> GetRealizedContainers() =>
            _current is null ? Array.Empty<Control>() : [_current.Control];
        protected override Control? ScrollIntoView(int index) => index == _currentIndex ? _current?.Control : null;
        protected override IInputElement? GetControl(NavigationDirection direction, IInputElement? from, bool wrap) => null;

        // The viewport is a single native logical unit. FlipView's selector
        // owns page changes, not an extra scroller fighting the pointer.
        bool ILogicalScrollable.CanHorizontallyScroll { get; set; }
        bool ILogicalScrollable.CanVerticallyScroll { get; set; }
        bool IScrollable.CanHorizontallyScroll => ((ILogicalScrollable)this).CanHorizontallyScroll;
        bool IScrollable.CanVerticallyScroll => ((ILogicalScrollable)this).CanVerticallyScroll;
        bool ILogicalScrollable.IsLogicalScrollEnabled => true;
        Size ILogicalScrollable.ScrollSize => new(1, 1);
        Size ILogicalScrollable.PageScrollSize => new(1, 1);
        Size IScrollable.Extent => new(1, 1);
        Size IScrollable.Viewport => new(1, 1);
        Vector IScrollable.Offset { get => default; set { } }
        private event EventHandler? ScrollInvalidated;
        event EventHandler? ILogicalScrollable.ScrollInvalidated
        {
            add => ScrollInvalidated += value;
            remove => ScrollInvalidated -= value;
        }
        void ILogicalScrollable.RaiseScrollInvalidated(EventArgs e) => ScrollInvalidated?.Invoke(this, e);
        bool ILogicalScrollable.BringIntoView(Control target, Rect targetRect) => false;
        Control? ILogicalScrollable.GetControlInDirection(NavigationDirection direction, Control? from) => null;

        private sealed class Page(Control control, object? item, bool ownContainer)
        {
            public Control Control { get; } = control;
            public object? Item { get; } = item;
            public bool OwnContainer { get; } = ownContainer;
            private IDisposable? _visibility, _hitTest, _tabNavigation;

            public void SetState(bool visible, bool active)
            {
                if (visible) Clear(ref _visibility);
                else _visibility ??= Control.SetValue(IsVisibleProperty, false, BindingPriority.Animation);
                if (active)
                {
                    Clear(ref _hitTest);
                    Clear(ref _tabNavigation);
                }
                else
                {
                    _hitTest ??= Control.SetValue(IsHitTestVisibleProperty, false, BindingPriority.Animation);
                    _tabNavigation ??= Control.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None, BindingPriority.Animation);
                }
            }

            public void Dispose()
            {
                Clear(ref _visibility);
                Clear(ref _hitTest);
                Clear(ref _tabNavigation);
            }

            private static void Clear(ref IDisposable? lease)
            {
                lease?.Dispose();
                lease = null;
            }
        }
    }
}
