using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using Native = AwAUI.Controls;
using UiText = AwAUI.UI.Text;
using UiButton = AwAUI.UI.Button;
using static System.FormattableString;

namespace AwA.FluentUI;

public sealed partial class SemanticZoom : Native.Control
{
    private readonly ControllableState<bool> _out = new();
    private readonly Ref<Element>[] _slots = [new(), new()];
    private readonly Node?[] _slotNodes = new Node?[2];
    private int _activeSlot = -1, _animateSlot = -1;
    private bool _initialized;
    public Node? ZoomedInView { get; set; }
    public Node? ZoomedOutView { get; set; }
    public bool IsZoomOutButtonEnabled { get; set; } = true;
    public bool IsZoomedInViewActive => !_out.Value;
    public bool? IsZoomedOut { get; set; }
    public bool DefaultZoomedOut { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool CanChangeViews { get; set; } = true;
    public Action<bool>? ViewChangeStarted { get; set; }
    public Action<bool>? IsZoomedOutChanged { get; set; }
    public void ChangeView(bool zoomOut) => TryChangeView(zoomOut);

    private bool TryChangeView(bool zoomOut)
    {
        if (!IsEnabled || !CanChangeViews || _out.Value == zoomOut) return false;
        if ((zoomOut ? ZoomedOutView : ZoomedInView) is null) return false;
        ViewChangeStarted?.Invoke(zoomOut);
        _out.Set(zoomOut);
        return true;
    }

    // Nodes retain the same parent on view changes, including when both properties reference one node.
    private void KeepViewSlots(Node? detail, Node? overview)
    {
        for (int i = 0; i < _slotNodes.Length; i++)
            if (!ReferenceEquals(_slotNodes[i], detail) && !ReferenceEquals(_slotNodes[i], overview))
                _slotNodes[i] = null;
        Keep(detail);
        Keep(overview);

        void Keep(Node? view)
        {
            if (view is null || ReferenceEquals(view, _slotNodes[0]) || ReferenceEquals(view, _slotNodes[1])) return;
            _slotNodes[_slotNodes[0] is null ? 0 : 1] = view;
        }
    }

    private Div BuildViewSlot(int index, bool overview)
    {
        bool active = _activeSlot == index;
        var presenter = new Div { Class = "fl-semantic-content",
            Children = _slotNodes[index] is { } view ? [view] : [] };
        presenter.Attributes["data-entering"] = active && _animateSlot == index ? "" : null;
        var slot = new Div
        {
            Class = overview && active ? "fl-zoom-out" : "fl-zoom-in",
            Ref = _slots[index],
            Style = active ? "position:relative;" : "display:none;pointer-events:none;",
            Children = [presenter],
        };
        slot.Attributes["aria-hidden"] = active ? null : "true";
        slot.Attributes["inert"] = active ? null : "";
        return slot;
    }

    private static bool PreserveEditorInput(Element? target, Element? zoom)
    {
        for (var element = target; element is not null && !ReferenceEquals(element, zoom); element = element.Parent)
            if (element is InputElement || element.Tag is "input" or "textarea" or "select" ||
                element.GetAttribute("contenteditable") is { } editable && editable != "false")
                return true;
        return false;
    }

    protected override void OnUnmount()
    {
        Array.Clear(_slotNodes);
        _activeSlot = _animateSlot = -1;
        _initialized = false;
    }

    protected override Node Build()
    {
        bool overview = _out.Sync(IsZoomedOut, DefaultZoomedOut, IsZoomedOutChanged);
        var host = Root?.Host;
        bool reduce = host?.Window.GetFeature<IReducedMotionPreference>()?.PrefersReducedMotion == true
            || host?.Pipeline.StyleEngine.Environment.Media.PrefersReducedMotion == true;
        var detail = ZoomedInView;
        var summary = ZoomedOutView;
        KeepViewSlots(detail, summary);
        var selected = overview ? summary : detail;
        int activeSlot = selected is null ? -1 : ReferenceEquals(selected, _slotNodes[0]) ? 0 : 1;
        if (_activeSlot != activeSlot)
        {
            var ui = Root;
            if (_activeSlot >= 0 && ui?.FocusManager.FocusedElement is { } focused &&
                _slots[_activeSlot].Current?.IsInclusiveAncestorOf(focused) == true)
            {
                ui.RequestAfterLayout(() =>
                {
                    if ((ui.FocusManager.FocusedElement is null || ReferenceEquals(ui.FocusManager.FocusedElement, focused)) &&
                        _slots[0].Current?.Parent is { IsVisible: true } container && ReferenceEquals(container.Root, ui) &&
                        !ui.IsPointerBlocked(container))
                        container.Focus(new FocusOptions { PreventScroll = true });
                });
            }
            _animateSlot = _initialized && !reduce ? activeSlot : -1;
            _activeSlot = activeSlot;
        }
        if (reduce) _animateSlot = -1;
        _initialized = true;
        var root = Apply(new Div
        {
            Children = [BuildViewSlot(0, overview), BuildViewSlot(1, overview)], TabIndex = IsEnabled ? 0 : null,
            OnKeyDown = e =>
            {
                if (e.DefaultPrevented || PreserveEditorInput(e.Target, e.CurrentTarget)) return;
                if (e.Key == "Escape" && overview && TryChangeView(false)) e.PreventDefault();
                else if (e.Modifiers.HasFlag(KeyModifiers.Control) && e.Key is "-" or "+" or "=" &&
                    TryChangeView(e.Key == "-")) e.PreventDefault();
            },
            OnWheel = e =>
            {
                if (!e.DefaultPrevented && !PreserveEditorInput(e.Target, e.CurrentTarget) && e.DeltaY != 0 && e.Modifiers.HasFlag(KeyModifiers.Control) &&
                    TryChangeView(e.DeltaY > 0)) e.PreventDefault();
            },
            OnPinch = e =>
            {
                if (!e.DefaultPrevented && (e.Scale < .85 || e.Scale > 1.15))
                    TryChangeView(e.Scale < 1);
            }
        }, reduce ? "fl-semantic fl-semantic-no-motion" : "fl-semantic");
        if (IsZoomOutButtonEnabled && CanChangeViews)
            root.Children.Add(new UiButton { Class = "fl-semantic-switch", AriaLabel = overview ? "放大" : "缩小", Disabled = !IsEnabled,
                Children = [new UiText(overview ? "+" : "−")], OnClick = _ => ChangeView(!overview) });
        return root;
    }
}

public enum RefreshPullDirection { TopToBottom, BottomToTop, LeftToRight, RightToLeft }
public enum RefreshVisualizerState { Idle, Peeking, Interacting, Pending, Refreshing }

public sealed partial class RefreshVisualizer : Native.Control
{
    public RefreshVisualizerState State { get; set; }
    public double InteractionRatio { get; set; }
    public Node? Content { get; set; }
    public Action? RefreshRequested { get; set; }
    protected override Node Build()
    {
        bool busy = State == RefreshVisualizerState.Refreshing;
        var button = Apply(new UiButton
        {
            Disabled = busy, OnClick = _ => RefreshRequested?.Invoke(),
            Children = [Content ?? (State is RefreshVisualizerState.Idle or RefreshVisualizerState.Pending
                ? new UiText("↻") : new Native.ProgressRing { IsIndeterminate = busy, Value = Math.Clamp(InteractionRatio, 0, 1) * 100, Diameter = 20, Thickness = 2 })]
        }, "fl-refresh-visual");
        button.AriaLabel = AriaLabel ?? (busy ? "正在刷新" : "刷新");
        button.Attributes["aria-busy"] = busy ? "true" : null;
        return button;
    }
}

public sealed partial class RefreshContainer : Native.Control
{
    private PointerDragSession<double> _drag;
    private long? _candidate, _suppressClick;
    private AwAUI.Point _origin;
    private CancellationTokenSource? _pending;
    private double _ratio;
    public Node? Content { get; set; }
    public ScrollController? Source { get; set; }
    public RefreshPullDirection PullDirection { get; set; }
    public bool IsEnabled { get; set; } = true;
    public double Threshold { get; set; } = 72;
    public Func<CancellationToken, Task>? RefreshRequested { get; set; }
    public Action<Exception>? RefreshFailed { get; set; }
    public Action<RefreshVisualizerState>? StateChanged { get; set; }
    public RefreshVisualizerState CurrentState { get; private set; }
    public Func<RefreshVisualizerState, double, Node>? Visualizer { get; set; }
    private bool Vertical => PullDirection is RefreshPullDirection.TopToBottom or RefreshPullDirection.BottomToTop;
    private int Direction => PullDirection is RefreshPullDirection.TopToBottom or RefreshPullDirection.LeftToRight ? 1 : -1;
    private bool AtBoundary()
    {
        var source = Source ?? (Content as ScrollView)?.Viewport;
        if (source == null) return true;
        double offset = Vertical ? source.OffsetY : source.OffsetX;
        double maximum = Vertical ? source.MaxOffset.Y : source.MaxOffset.X;
        return Direction > 0 ? offset <= .5 : offset >= maximum - .5;
    }
    private void Update(RefreshVisualizerState state, double ratio)
    {
        bool changed = CurrentState != state;
        CurrentState = state;
        _ratio = ratio;
        if (changed) StateChanged?.Invoke(state);
        Invalidate();
    }
    public async Task RequestRefreshAsync()
    {
        if (!IsEnabled || _pending != null) return;
        var dispatcher = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        var request = _pending = new CancellationTokenSource();
        Update(RefreshVisualizerState.Refreshing, 1);
        Exception? failure = null;
        try { if (RefreshRequested != null) await RefreshRequested(request.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception ex) { failure = ex; }
        void Complete()
        {
            request.Dispose();
            if (_pending != request) return;
            _pending = null;
            Update(RefreshVisualizerState.Idle, 0);
            if (failure != null) RefreshFailed?.Invoke(failure);
        }
        if (dispatcher == null || dispatcher.CheckAccess()) Complete();
        else
        {
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            dispatcher.Post(() => { try { Complete(); completion.SetResult(); } catch (Exception ex) { completion.SetException(ex); } });
            await completion.Task.ConfigureAwait(false);
        }
    }
    protected override void OnUnmount()
    {
        _drag.End();
        _candidate = _suppressClick = null;
        var request = _pending;
        _pending = null;
        request?.Cancel();
        CurrentState = RefreshVisualizerState.Idle;
        _ratio = 0;
    }
    protected override Node Build()
    {
        bool vertical = Vertical;
        double distance = Direction * _ratio * 48;
        var face = new Div { Class = "fl-refresh-face", Style = Invariant($"transform:translate{(vertical ? 'Y' : 'X')}({distance}px);") };
        if (Content != null) face.Children.Add(Content);
        var root = Apply(new Div
        {
            TabIndex = IsEnabled ? 0 : null, Children = [face],
            OnKeyDown = e => { if (e.Key == "F5" && IsEnabled) { e.PreventDefault(); _ = RequestRefreshAsync(); } },
            OnPointerDown = e =>
            {
                if (_suppressClick == e.PointerId) _suppressClick = null;
                if (_candidate == e.PointerId) _candidate = null;
                if (!IsEnabled || _pending != null || _drag.IsActive || !e.IsPrimary || e.DefaultPrevented ||
                    (e.PointerType != PointerType.Touch && e.Button != PointerButtons.Left) || !AtBoundary() ||
                    e.CurrentTarget is not { } rootElement)
                    return;
                // Keep taps and text editing in the child before a qualifying pull.
                for (var element = e.Target; element is not null && !ReferenceEquals(element, rootElement); element = element.Parent)
                    if (element.IsFocusable || element.Tag is "button" or "a" or "input" or "select" or "textarea" ||
                        (element.GetAttribute("contenteditable") is { } editable && editable != "false"))
                        return;
                _candidate = e.PointerId;
                _origin = e.Position;
            },
            OnPointerMove = e =>
            {
                if (!IsEnabled || _pending != null || e.DefaultPrevented || e.CurrentTarget is not { } rootElement)
                    return;
                var x = e.Position.X - _origin.X;
                var y = e.Position.Y - _origin.Y;
                double delta = Direction * (vertical ? y : x);
                var perpendicular = Math.Abs(vertical ? x : y);
                if (!_drag.IsActiveFor(e))
                {
                    if (_candidate != e.PointerId || Math.Max(Math.Abs(delta), perpendicular) < 6) return;
                    _candidate = null;
                    if (delta <= perpendicular || !AtBoundary()) return;
                    _drag.Begin(rootElement, e, 0);
                    _suppressClick = e.PointerId;
                }
                if (!AtBoundary()) { _drag.End(); Update(RefreshVisualizerState.Idle, 0); return; }
                e.PreventDefault();
                double ratio = Math.Clamp(delta / Math.Max(1, Threshold), 0, 1.25);
                Update(ratio >= 1 ? RefreshVisualizerState.Pending : ratio > .2 ? RefreshVisualizerState.Interacting
                    : ratio > 0 ? RefreshVisualizerState.Peeking : RefreshVisualizerState.Idle, ratio);
            },
            OnPointerUp = e =>
            {
                if (_candidate == e.PointerId) _candidate = null;
                if (!_drag.EndIfMatches(e) || _pending != null) return;
                if (!e.DefaultPrevented && IsEnabled && AtBoundary() &&
                    Direction * (vertical ? e.Position.Y - _origin.Y : e.Position.X - _origin.X) >= Math.Max(1, Threshold))
                {
                    e.PreventDefault();
                    _ = RequestRefreshAsync();
                }
                else Update(RefreshVisualizerState.Idle, 0);
            },
            OnPointerCancel = e =>
            {
                if (_candidate == e.PointerId) _candidate = null;
                if (_drag.EndIfMatches(e) && _pending == null) Update(RefreshVisualizerState.Idle, 0);
            },
            OnClick = e =>
            {
                if (_suppressClick != e.PointerId) return;
                _suppressClick = null;
                e.PreventDefault();
            }
        }, "fl-refresh");
        if (_ratio > 0)
        {
            string side = PullDirection switch { RefreshPullDirection.BottomToTop => "bottom", RefreshPullDirection.RightToLeft => "right", RefreshPullDirection.LeftToRight => "left", _ => "top" };
            root.Children.Add(new Div { Class = "fl-refresh-slot", Style = Invariant($"{side}:4px;opacity:{Math.Min(1, _ratio * 1.5)};{(vertical ? "left:0;right:0;" : "top:0;bottom:0;")}"),
                Children = [Visualizer?.Invoke(CurrentState, _ratio) ?? new RefreshVisualizer { State = CurrentState, InteractionRatio = _ratio }] });
        }
        return root;
    }
}

public enum SwipeMode { Reveal, Execute }
public enum SwipeSide { None, Left, Right, Top, Bottom }
public sealed record SwipeItem(string Text, Action Invoked, string? Background = null, string? Foreground = null, bool RemainOpen = false)
{
    /// <summary>Optional action glyph; the text remains the accessible name.</summary>
    public IconSource? IconSource { get; init; }
}

public sealed partial class SwipeControl : Native.Control
{
    readonly Ref<Element> _face = new();
    InputManager? _dismissInput;
    readonly Ref<Element>[] _trays = [new(), new(), new(), new()];
    SwipeSide _shownTray;
    bool _trayInteractive;
    int _buildCount;
    internal int BuildCount => _buildCount;

    // Keep the action trays behind the face; conceal unused sides without remounting them.
    void ApplyOffset(bool animate)
    {
        if (_face.Current is not { } face) return;
        face.SetStyleOverride("transform", Invariant($"translate{(_vertical ? 'Y' : 'X')}({_offset:0.##}px)"));
        face.SetStyleOverride("transition", animate ? null : "none");
        UpdateTray();
    }
    private PointerDragSession<double> _drag;
    private double _offset;
    private bool _vertical;
    private const double SwipeSlop = 5;
    private long? _candidate, _suppressClick;
    private AwAUI.Point _origin;
    public Node? Content { get; set; }
    /// <summary>Optional face color, using the local Fluent page background by default.</summary>
    public string? Background { get; set; }
    public IReadOnlyList<SwipeItem> LeftItems { get; set; } = [];
    public IReadOnlyList<SwipeItem> RightItems { get; set; } = [];
    public IReadOnlyList<SwipeItem> TopItems { get; set; } = [];
    public IReadOnlyList<SwipeItem> BottomItems { get; set; } = [];
    public SwipeMode Mode { get; set; }
    public bool IsEnabled { get; set; } = true;
    public double ActionSize { get; set; } = 80;
    public SwipeSide OpenSide { get; private set; }
    public Action<SwipeSide>? OpenSideChanged { get; set; }
    private SwipeSide Side(double offset) => _vertical ? offset > 0 ? SwipeSide.Top : SwipeSide.Bottom : offset > 0 ? SwipeSide.Left : SwipeSide.Right;
    private IReadOnlyList<SwipeItem> Items(SwipeSide side) => side switch
    {
        SwipeSide.Left => LeftItems, SwipeSide.Right => RightItems, SwipeSide.Top => TopItems, SwipeSide.Bottom => BottomItems, _ => []
    };
    private double Extent(SwipeSide side) => Math.Max(1, ActionSize) * Items(side).Count;
    public void Close() => Open(SwipeSide.None);
    public void Open(SwipeSide side)
    {
        if (side != SwipeSide.None && (!IsEnabled || Items(side).Count == 0)) return;
        _drag.End();
        _candidate = null;
        SetOpenSide(side);
    }
    private double OffsetFor(SwipeSide side) => Extent(side) * (side is SwipeSide.Top or SwipeSide.Left ? 1 : -1);
    private void SetOpenSide(SwipeSide side)
    {
        _vertical = side is SwipeSide.Top or SwipeSide.Bottom;
        _offset = OffsetFor(side);
        bool changed = OpenSide != side;
        OpenSide = side;
        UpdateOutsideDismissal();
        ApplyOffset(animate: true);
        if (changed) OpenSideChanged?.Invoke(side);
        Invalidate();
    }
    private void Invoke(SwipeItem item)
    {
        if (!IsEnabled) return;
        if (!item.RemainOpen) Close();
        item.Invoked();
    }
    private void BeginSwipe(PointerEvent e)
    {
        if (_suppressClick == e.PointerId) _suppressClick = null;
        if (_candidate == e.PointerId) _candidate = null;
        if (!IsEnabled || _drag.IsActive || _candidate.HasValue || !e.IsPrimary || e.DefaultPrevented ||
            e.PointerType is not (PointerType.Mouse or PointerType.Touch) ||
            (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) ||
            e.CurrentTarget is not { } face)
            return;

        // Do not arm on editable, focusable or scrolling children. Never prevent a tap on press.
        for (var target = e.Target; target is not null && !ReferenceEquals(target, face); target = target.Parent)
        {
            if (target.IsFocusable || target.Tag is "button" or "a" or "input" or "textarea" or "select" ||
                target.GetAttribute("contenteditable") is { } editable && editable != "false" ||
                target.ComputedStyle?.OverflowY is AwAUI.Css.Values.CssOverflow.Auto or AwAUI.Css.Values.CssOverflow.Scroll ||
                target.ComputedStyle?.OverflowX is AwAUI.Css.Values.CssOverflow.Auto or AwAUI.Css.Values.CssOverflow.Scroll)
                return;
        }
        _candidate = e.PointerId;
        _origin = e.Position;
    }

    private double GestureOffset(double initial, double delta)
    {
        double next = initial + delta;
        // A swipe begun on an open tray can close it, but a new gesture is required to open the other side.
        if ((initial > 0 && next <= 0) || (initial < 0 && next >= 0)) return 0;
        double limit = Extent(Side(next));
        return Math.Clamp(next, -limit, limit);
    }

    private void Move(PointerEvent e)
    {
        if (!IsEnabled || e.DefaultPrevented || e.CurrentTarget is not { } face) return;
        double x = e.Position.X - _origin.X, y = e.Position.Y - _origin.Y;
        if (!_drag.IsActiveFor(e))
        {
            if (_candidate != e.PointerId) return;
            if (e.PointerType == PointerType.Mouse && !e.Buttons.HasFlag(PointerButtons.Left))
            {
                _candidate = null;
                return;
            }
            if (Math.Max(Math.Abs(x), Math.Abs(y)) < SwipeSlop) return;
            _candidate = null;
            bool vertical = Math.Abs(y) > Math.Abs(x);
            bool hasOpenSide = OpenSide != SwipeSide.None;
            if (hasOpenSide && vertical != _vertical) return;
            bool previousAxis = _vertical;
            _vertical = vertical;
            double initial = _offset;
            double next = GestureOffset(initial, vertical ? y : x);
            if (Math.Abs(next - initial) < .001)
            {
                _vertical = previousAxis;
                return; // No usable actions in this direction (or already open at its limit).
            }
            _drag.Begin(face, e, initial);
            _suppressClick = e.PointerId;
        }

        _offset = GestureOffset(_drag.State, _vertical ? y : x);
        e.PreventDefault();
        ApplyOffset(animate: false);
    }

    private void EndSwipe(PointerEvent e, bool cancelled)
    {
        if (!cancelled && e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        bool candidate = _candidate == e.PointerId;
        if (candidate) _candidate = null;
        if (!_drag.IsActiveFor(e))
        {
            // A plain tap on the noninteractive face can dismiss an open tray, as before.
            if (candidate && !cancelled && !e.DefaultPrevented && IsEnabled && OpenSide != SwipeSide.None &&
                Math.Max(Math.Abs(e.Position.X - _origin.X), Math.Abs(e.Position.Y - _origin.Y)) < SwipeSlop)
                Close();
            return;
        }

        double delta = _vertical ? e.Position.Y - _origin.Y : e.Position.X - _origin.X;
        double finalOffset = GestureOffset(_drag.State, delta);
        _drag.EndIfMatches(e);
        if (cancelled || e.DefaultPrevented || !IsEnabled)
        {
            SetOpenSide(OpenSide);
            return;
        }

        e.PreventDefault();
        var side = Side(finalOffset);
        var items = Items(side);
        var extent = Extent(side);
        var mode = (items as SwipeItems)?.Mode ?? Mode;
        if (!(extent > 0) || Math.Abs(finalOffset) < extent * (mode == SwipeMode.Execute ? .8 : .4))
            Close();
        else if (mode == SwipeMode.Execute && side != OpenSide)
        {
            var item = items[0];
            if (item.RemainOpen) Open(side);
            Invoke(item);
        }
        else Open(side);
    }

    private void OnSwipeKey(KeyEvent e)
    {
        if (!IsEnabled || e.DefaultPrevented || e.Modifiers != KeyModifiers.None ||
            e.CurrentTarget is not { } root || e.Target is not { } target) return;
        bool ownedAction = target.Parent?.Parent == root && target.ClassName.Split(' ').Contains("fl-swipe-action");
        if (!ReferenceEquals(target, root) && !ownedAction) return;
        if (e.Key == "Escape" && OpenSide != SwipeSide.None)
        {
            Close();
            if (ownedAction) root.Focus();
            e.PreventDefault();
            return;
        }
        if (ownedAction) return;
        var side = e.Key switch { "ArrowRight" => SwipeSide.Left, "ArrowLeft" => SwipeSide.Right,
            "ArrowDown" => SwipeSide.Top, "ArrowUp" => SwipeSide.Bottom, _ => SwipeSide.None };
        if (side != SwipeSide.None && Items(side).Count > 0)
        {
            Open(side);
            e.PreventDefault();
        }
    }


    protected override void OnMount() => UpdateOutsideDismissal();

    private void UpdateOutsideDismissal()
    {
        var next = OpenSide != SwipeSide.None ? Root?.Input : null;
        if (ReferenceEquals(next, _dismissInput)) return;
        StopOutsideDismissal();
        _dismissInput = next;
        if (_dismissInput is not null) _dismissInput.PreviewPointerDown += DismissOnOutsidePress;
    }

    private void StopOutsideDismissal()
    {
        if (_dismissInput is not null) _dismissInput.PreviewPointerDown -= DismissOnOutsidePress;
        _dismissInput = null;
    }

    private void DismissOnOutsidePress(PointerEvent e)
    {
        if (OpenSide == SwipeSide.None || _drag.IsActive || _face.Current?.Parent is not { IsRendered: true } host)
            return;
        // WinUI treats the whole surface as inside, including the exposed actions.
        if (host.GetBoundingClientRect().Contains(e.Position)) return;
        var items = Items(OpenSide);
        if (((items as SwipeItems)?.Mode ?? Mode) == SwipeMode.Execute && items.Count > 0 && items[0].RemainOpen)
            return;
        // Closing the tray never prevents the sibling control from receiving its press.
        Close();
    }


    protected override void OnUnmount()
    {
        _drag.End();
        StopOutsideDismissal();
        _candidate = _suppressClick = null;
        _vertical = OpenSide is SwipeSide.Top or SwipeSide.Bottom;
        _offset = OffsetFor(OpenSide);
    }

    private Element? Tray(SwipeSide side) => side == SwipeSide.None ? null : _trays[(int)side - 1].Current;

    private void UpdateTray()
    {
        var next = _offset == 0 ? SwipeSide.None : Side(_offset);
        bool interactive = next != SwipeSide.None && !_drag.IsActive && OpenSide == next;
        if (_shownTray == next && _trayInteractive == interactive) return;

        if (_shownTray != next && Tray(_shownTray) is { } previous)
        {
            KeepFocusOutOf(previous);
            previous.SetStyleOverride("display", null);
            previous.SetStyleOverride("pointer-events", null);
            previous.SetAttributeOverride("aria-hidden", null);
            previous.SetAttributeOverride("inert", "");
        }

        _shownTray = next;
        _trayInteractive = interactive;
        if (Tray(next) is not { } tray) return;
        if (!interactive) KeepFocusOutOf(tray);
        tray.SetStyleOverride("display", "flex");
        // Case changes are retained updates; a move within the same side touches only the face transform.
        tray.SetStyleOverride("pointer-events", interactive ? "auto" : null);
        tray.SetAttributeOverride("aria-hidden", interactive ? "false" : null);
        tray.SetAttributeOverride("inert", interactive ? null : "");
        // Pointer-events is cached in rendered hit entries. Repaint only when the tray changes mode.
        foreach (var button in tray.Children) button.MarkDirty(ElementDirtyFlags.Paint);
    }

    private void KeepFocusOutOf(Element tray)
    {
        for (var e = Root?.FocusManager.FocusedElement; e is not null; e = e.Parent)
        {
            if (!ReferenceEquals(e, tray)) continue;
            tray.Parent?.Focus();
            return;
        }
    }

    private static NodeList ActionContent(SwipeItem item, bool reveal)
    {
        var label = new UiText(item.Text) { Class = reveal ? "fl-swipe-reveal-label" : "" };
        if (item.IconSource is not { } source) return [label];
        var glyph = source.Create();
        // These built-in sources have no sizing option and return a fresh font glyph.
        bool useNativeGlyphSize = reveal && source is (FontIconSource or SymbolIconSource);
        if (useNativeGlyphSize) glyph.Size = 16;
        var icon = new Div
        {
            Class = useNativeGlyphSize ? "fl-swipe-icon fl-swipe-reveal-glyph" : "fl-swipe-icon",
            Children = [glyph],
            Attributes = { ["aria-hidden"] = "true" }
        };
        return [new Div { Class = "fl-swipe-action-content", Children = [icon, label] }];
    }

    private Div BuildTray(SwipeSide side)
    {
        bool vertical = side is SwipeSide.Top or SwipeSide.Bottom;
        bool start = side is SwipeSide.Left or SwipeSide.Top;
        var tray = new Div
        {
            Class = "fl-swipe-tray",
            Ref = _trays[(int)side - 1],
            Style = $"display:none;pointer-events:none;flex-direction:{(vertical ? "column" : "row")};justify-content:{(start ? "flex-start" : "flex-end")};"
        };
        tray.Attributes["aria-hidden"] = "true";
        var items = Items(side);
        bool reveal = ((items as SwipeItems)?.Mode ?? Mode) == SwipeMode.Reveal;
        foreach (var item in items)
        {
            var background = reveal && item.Background is not null ? $"--fl-swipe-reveal-bg:{item.Background};" :
                reveal ? "" : $"background:{item.Background ?? "var(--aw-accent)"};";
            var foreground = item.Foreground ?? (reveal ? "var(--SwipeItemForeground,var(--aw-text))" : "var(--aw-accent-text)");
            tray.Children.Add(new UiButton
            {
                Class = reveal ? "fl-swipe-action fl-swipe-action-reveal" : "fl-swipe-action",
                AriaLabel = item.Text, Disabled = !IsEnabled,
                Style = Invariant($"flex:0 0 {Math.Max(1, ActionSize)}px;{background}color:{foreground};"),
                OnClick = _ => { if (OpenSide == side && !_drag.IsActive) Invoke(item); }, Children = ActionContent(item, reveal)
            });
        }
        return tray;
    }

    protected override Node Build()
    {
        _buildCount++;
        UseEffect(() =>
        {
            var vectors = new[] { LeftItems, RightItems, TopItems, BottomItems };
            void Changed(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs args)
            {
                if (OpenSide != SwipeSide.None && ReferenceEquals(sender, Items(OpenSide)))
                    Open(Items(OpenSide).Count == 0 ? SwipeSide.None : OpenSide);
                else Invalidate();
            }
            foreach (var vector in vectors) if (vector is SwipeItems actions) actions.CollectionChanged += Changed;
            return () => { foreach (var vector in vectors) if (vector is SwipeItems actions) actions.CollectionChanged -= Changed; };
        }, LeftItems, RightItems, TopItems, BottomItems);
        var face = new Div { Class = "fl-swipe-face", Ref = _face, Style = Background is null ? "" : $"background-color:{Background};",
            OnPointerDown = BeginSwipe, OnPointerMove = Move,
            OnPointerLeave = e => { if (_candidate == e.PointerId) _candidate = null; },
            OnPointerUp = e => EndSwipe(e, cancelled: false),
            OnPointerCancel = e => EndSwipe(e, cancelled: true),
            OnClickCapture = e =>
            {
                if (_suppressClick != e.PointerId) return;
                _suppressClick = null;
                e.PreventDefault();
                e.StopPropagation();
            }
        };
        UseEffect(() =>
        {
            foreach (var tray in _trays) tray.Current?.SetAttributeOverride("inert", "");
            _shownTray = SwipeSide.None;
            _trayInteractive = false;
            ApplyOffset(animate: !_drag.IsActive);
            return null;
        });
        if (Content != null) face.Children.Add(Content);
        return Apply(new Div
        {
            TabIndex = IsEnabled ? 0 : null,
            Children = [BuildTray(SwipeSide.Left), BuildTray(SwipeSide.Right), BuildTray(SwipeSide.Top), BuildTray(SwipeSide.Bottom), face],
            OnKeyDown = OnSwipeKey
        }, "fl-swipe");
    }
}
