using System;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Threading;
using NativeToolTip = global::Avalonia.Controls.ToolTip;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// Attaches a native Avalonia tooltip to an existing owner, without wrapping it or replacing its input handling.
/// </summary>
public sealed class ToolTipService : AvaloniaObject
{
    public static readonly AttachedProperty<object?> TipProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, object?>("Tip");
    public static readonly AttachedProperty<IDataTemplate?> ContentTemplateProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, IDataTemplate?>("ContentTemplate");
    public static readonly AttachedProperty<PlacementMode> PlacementProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, PlacementMode>("Placement", PlacementMode.Top);
    public static readonly AttachedProperty<Control?> PlacementTargetProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, Control?>("PlacementTarget");
    public static readonly AttachedProperty<Rect?> PlacementRectProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, Rect?>("PlacementRect");
    public static readonly AttachedProperty<double> SideOffsetProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, double>("SideOffset", 6, validate: double.IsFinite);
    public static readonly AttachedProperty<double> HorizontalOffsetProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, double>("HorizontalOffset");
    public static readonly AttachedProperty<double> VerticalOffsetProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, double>("VerticalOffset");
    public static readonly AttachedProperty<int> ShowDelayProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, int>("ShowDelay", 800, validate: delay => delay >= 0);
    public static readonly AttachedProperty<int> ShowDurationProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, int>("ShowDuration", 5000, validate: duration => duration >= 0);
    public static readonly AttachedProperty<bool> ShowOnKeyboardFocusProperty =
        AvaloniaProperty.RegisterAttached<ToolTipService, Control, bool>("ShowOnKeyboardFocus", true);

    private static readonly ConditionalWeakTable<Control, OwnerState> Owners = new();

    static ToolTipService()
    {
        TipProperty.Changed.AddClassHandler<Control>(OnTipChanged);
        ContentTemplateProperty.Changed.AddClassHandler<Control>((owner, _) =>
        {
            if (Owners.TryGetValue(owner, out var state))
                state.UpdateTip();
        });
        ShowDurationProperty.Changed.AddClassHandler<Control>((owner, _) =>
        {
            if (Owners.TryGetValue(owner, out var state))
                state.RefreshTimeout();
        });
        ShowOnKeyboardFocusProperty.Changed.AddClassHandler<Control>((owner, _) =>
        {
            if (!GetShowOnKeyboardFocus(owner) && Owners.TryGetValue(owner, out var state))
                state.ReleaseKeyboardTip();
        });
    }

    private ToolTipService() { }

    public static object? GetTip(Control owner) => owner.GetValue(TipProperty);
    public static void SetTip(Control owner, object? value) => owner.SetValue(TipProperty, value);
    public static IDataTemplate? GetContentTemplate(Control owner) => owner.GetValue(ContentTemplateProperty);
    public static void SetContentTemplate(Control owner, IDataTemplate? value) => owner.SetValue(ContentTemplateProperty, value);
    public static PlacementMode GetPlacement(Control owner) => owner.GetValue(PlacementProperty);
    public static void SetPlacement(Control owner, PlacementMode value) => owner.SetValue(PlacementProperty, value);
    /// <summary>A visible control in the owner's TopLevel; otherwise placement uses the owner.</summary>
    /// <remarks>For an explicit native ToolTip or service-templated content, an independent target's layout changes also reposition the existing popup. Bare string hints use native stock lifecycle, so their anchor is read on open or native repositioning.</remarks>
    public static Control? GetPlacementTarget(Control owner) => owner.GetValue(PlacementTargetProperty);
    public static void SetPlacementTarget(Control owner, Control? value) => owner.SetValue(PlacementTargetProperty, value);
    /// <summary>A rectangle in the effective target's local coordinates, transformed to a TopLevel-relative AABB.</summary>
    public static Rect? GetPlacementRect(Control owner) => owner.GetValue(PlacementRectProperty);
    public static void SetPlacementRect(Control owner, Rect? value) => owner.SetValue(PlacementRectProperty, value);
    /// <summary>The fallback outward gap in DIP when the offset on the chosen side's axis is unspecified.</summary>
    public static double GetSideOffset(Control owner) => owner.GetValue(SideOffsetProperty);
    public static void SetSideOffset(Control owner, double value) => owner.SetValue(SideOffsetProperty, value);
    /// <summary>The outward gap for left/right placement; ignored for top/bottom placement.</summary>
    public static double GetHorizontalOffset(Control owner) => owner.GetValue(HorizontalOffsetProperty);
    public static void SetHorizontalOffset(Control owner, double value) => owner.SetValue(HorizontalOffsetProperty, value);
    /// <summary>The outward gap for top/bottom placement; ignored for left/right placement.</summary>
    public static double GetVerticalOffset(Control owner) => owner.GetValue(VerticalOffsetProperty);
    public static void SetVerticalOffset(Control owner, double value) => owner.SetValue(VerticalOffsetProperty, value);
    public static int GetShowDelay(Control owner) => owner.GetValue(ShowDelayProperty);
    public static void SetShowDelay(Control owner, int value) => owner.SetValue(ShowDelayProperty, value);
    /// <summary>Maximum open duration in milliseconds; zero keeps the tooltip open until normal dismissal.</summary>
    public static int GetShowDuration(Control owner) => owner.GetValue(ShowDurationProperty);
    public static void SetShowDuration(Control owner, int value) => owner.SetValue(ShowDurationProperty, value);
    public static bool GetShowOnKeyboardFocus(Control owner) => owner.GetValue(ShowOnKeyboardFocusProperty);
    public static void SetShowOnKeyboardFocus(Control owner, bool value) => owner.SetValue(ShowOnKeyboardFocusProperty, value);

    /// <summary>Configures the hint and returns the original owner for composition.</summary>
    public static T SetToolTip<T>(T owner, object? tip, PlacementMode placement = PlacementMode.Top, int showDelay = 800) where T : Control
    {
        ArgumentNullException.ThrowIfNull(owner);
        SetPlacement(owner, placement);
        SetShowDelay(owner, showDelay);
        SetTip(owner, tip);
        return owner;
    }

    public static bool GetIsOpen(Control owner) => NativeToolTip.GetIsOpen(owner);

    /// <summary>Opens immediately at a mounted owner. Returns false if native opening was vetoed.</summary>
    public static bool Show(Control owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (TopLevel.GetTopLevel(owner) is null || !owner.IsEffectivelyVisible ||
            (!owner.IsEffectivelyEnabled && !NativeToolTip.GetShowOnDisabled(owner)) || NativeToolTip.GetTip(owner) is null)
            return false;
        owner.SetCurrentValue(NativeToolTip.IsOpenProperty, true);
        return GetIsOpen(owner);
    }

    public static void Hide(Control owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        owner.SetCurrentValue(NativeToolTip.IsOpenProperty, false);
    }

    private static void OnTipChanged(Control owner, AvaloniaPropertyChangedEventArgs change)
    {
        if (GetTip(owner) is null)
        {
            if (Owners.TryGetValue(owner, out var old))
            {
                Owners.Remove(owner);
                old.Dispose();
            }
            return;
        }

        Owners.GetValue(owner, static control => new OwnerState(control)).UpdateTip();
    }

    // The owner still controls the native Popup; these values are lower-priority style defaults only.
    private sealed class NativeOptions : AvaloniaObject
    {
        public static readonly StyledProperty<double> XProperty = AvaloniaProperty.Register<NativeOptions, double>("X");
        public static readonly StyledProperty<double> YProperty = AvaloniaProperty.Register<NativeOptions, double>("Y");
        public static readonly StyledProperty<PlacementMode> PlacementProperty =
            AvaloniaProperty.Register<NativeOptions, PlacementMode>("Placement");
        public static readonly StyledProperty<CustomPopupPlacementCallback?> CallbackProperty =
            AvaloniaProperty.Register<NativeOptions, CustomPopupPlacementCallback?>("Callback");
    }

    private sealed class LiveBounds : AvaloniaObject
    {
        public static readonly StyledProperty<Rect?> LocalRectProperty =
            AvaloniaProperty.Register<LiveBounds, Rect?>("LocalRect");
    }

    private enum AnchorSide { Top, Bottom, Left, Right }

    private static (AnchorSide Side, PopupAnchor Anchor, PopupGravity Gravity)? GetStandardPlacement(PlacementMode mode) => mode switch
    {
        PlacementMode.Top => (AnchorSide.Top, PopupAnchor.Top, PopupGravity.Top),
        PlacementMode.Bottom => (AnchorSide.Bottom, PopupAnchor.Bottom, PopupGravity.Bottom),
        PlacementMode.Left => (AnchorSide.Left, PopupAnchor.Left, PopupGravity.Left),
        PlacementMode.Right => (AnchorSide.Right, PopupAnchor.Right, PopupGravity.Right),
        PlacementMode.TopEdgeAlignedLeft => (AnchorSide.Top, PopupAnchor.TopLeft, PopupGravity.TopRight),
        PlacementMode.TopEdgeAlignedRight => (AnchorSide.Top, PopupAnchor.TopRight, PopupGravity.TopLeft),
        PlacementMode.BottomEdgeAlignedLeft => (AnchorSide.Bottom, PopupAnchor.BottomLeft, PopupGravity.BottomRight),
        PlacementMode.BottomEdgeAlignedRight => (AnchorSide.Bottom, PopupAnchor.BottomRight, PopupGravity.BottomLeft),
        PlacementMode.LeftEdgeAlignedTop => (AnchorSide.Left, PopupAnchor.TopLeft, PopupGravity.BottomLeft),
        PlacementMode.LeftEdgeAlignedBottom => (AnchorSide.Left, PopupAnchor.BottomLeft, PopupGravity.TopLeft),
        PlacementMode.RightEdgeAlignedTop => (AnchorSide.Right, PopupAnchor.TopRight, PopupGravity.BottomRight),
        PlacementMode.RightEdgeAlignedBottom => (AnchorSide.Right, PopupAnchor.BottomRight, PopupGravity.TopRight),
        _ => null,
    };

    private static bool IsValidRect(Rect rect) =>
        double.IsFinite(rect.X) && double.IsFinite(rect.Y) && double.IsFinite(rect.Right) && double.IsFinite(rect.Bottom) &&
        rect.Width >= 0 && rect.Height >= 0;

    private static double FiniteOrZero(double value) => double.IsFinite(value) ? value : 0;

    private sealed class OwnerState : IDisposable
    {
        private readonly Control _owner;
        private readonly IDisposable[] _nativeOptions;
        private readonly NativeOptions _placementOptions = new();
        private readonly CustomPopupPlacementCallback _placeTip;
        private readonly object? _previousNativeTip;
        private object? _appliedTip;
        private NativeToolTip? _templatedTip;
        private IDisposable? _timeout;
        private bool _openedForKeyboard;
        private bool _disposed;
        private bool _refreshingPlacement;
        private bool _trackingLayout;
        private bool _updatingLiveBounds;
        private Popup? _livePopup;
        private LiveBounds? _liveBounds;
        private IDisposable? _livePlacementLease;

        public OwnerState(Control owner)
        {
            _owner = owner;
            _previousNativeTip = NativeToolTip.GetTip(owner);
            _placeTip = PlaceTip;
            _placementOptions.SetValue(NativeOptions.CallbackProperty, _placeTip);
            var requested = GetPlacement(owner);
            _placementOptions.SetValue(NativeOptions.PlacementProperty,
                GetStandardPlacement(requested) is not null ? PlacementMode.Custom : requested);
            // Install the callback before Custom becomes visible to Avalonia's native tooltip.
            _nativeOptions =
            [
                owner.Bind(NativeToolTip.CustomPopupPlacementCallbackProperty,
                    _placementOptions.GetObservable(NativeOptions.CallbackProperty), BindingPriority.Style),
                owner.Bind(NativeToolTip.PlacementProperty, _placementOptions.GetObservable(NativeOptions.PlacementProperty), BindingPriority.Style),
                owner.Bind(NativeToolTip.HorizontalOffsetProperty, _placementOptions.GetObservable(NativeOptions.XProperty), BindingPriority.Style),
                owner.Bind(NativeToolTip.VerticalOffsetProperty, _placementOptions.GetObservable(NativeOptions.YProperty), BindingPriority.Style),
                owner.Bind(NativeToolTip.ShowDelayProperty, owner.GetObservable(ShowDelayProperty), BindingPriority.Style),
            ];
            RefreshNativeOffsets();
            owner.GotFocus += OnGotFocus;
            owner.LostFocus += OnLostFocus;
            owner.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
            owner.DetachedFromVisualTree += OnDetached;
            owner.PropertyChanged += OnOwnerPropertyChanged;
        }

        private void RefreshNativeOffsets()
        {
            if (_refreshingPlacement) return;
            _refreshingPlacement = true;
            try
            {
                var requested = GetPlacement(_owner);
                bool standard = GetStandardPlacement(requested) is not null;
                _placementOptions.SetValue(NativeOptions.PlacementProperty, standard ? PlacementMode.Custom : requested);
                var managedGap = standard && NativeToolTip.GetPlacement(_owner) == PlacementMode.Custom &&
                    ReferenceEquals(NativeToolTip.GetCustomPopupPlacementCallback(_owner), _placeTip);
                _placementOptions.SetValue(NativeOptions.XProperty, managedGap ? 0 : FiniteOrZero(GetHorizontalOffset(_owner)));
                _placementOptions.SetValue(NativeOptions.YProperty, managedGap ? 0 : FiniteOrZero(GetVerticalOffset(_owner)));
            }
            finally { _refreshingPlacement = false; }
        }

        private void PlaceTip(CustomPopupPlacement placement)
        {
            if (GetStandardPlacement(GetPlacement(_owner)) is not { } side)
                return;
            var bounds = placement.AnchorRectangle;
            if (TopLevel.GetTopLevel(_owner) is { } root &&
                ResolveAnchor(root, root) is { } reference)
            {
                bounds = reference;
            }

            var vertical = side.Side is AnchorSide.Top or AnchorSide.Bottom;
            var axis = vertical ? VerticalOffsetProperty : HorizontalOffsetProperty;
            var customOffset = _owner.GetValue(axis);
            var gap = _owner.IsSet(axis) && double.IsFinite(customOffset) ? customOffset : GetSideOffset(_owner);

            // Native collision flipping keeps Offset unchanged. Expanding the chosen axis around the
            // original center gives either side the same gap, without shifting the orthogonal axis.
            var anchorGap = Math.Max(gap, -(vertical ? bounds.Height : bounds.Width) / 2);
            var expanded = vertical
                ? new Rect(bounds.X, bounds.Y - anchorGap, bounds.Width, bounds.Height + 2 * anchorGap)
                : new Rect(bounds.X - anchorGap, bounds.Y, bounds.Width + 2 * anchorGap, bounds.Height);
            if (IsValidRect(expanded)) bounds = expanded;
            // If a negative gap extends beyond the target's midpoint, represent its remainder as a
            // positional delta. Leave independently set native offsets intact on both axes.
            if (gap < anchorGap)
            {
                var reversed = side.Side is AnchorSide.Top or AnchorSide.Left;
                if (!vertical && _owner.FlowDirection == FlowDirection.RightToLeft)
                    reversed = !reversed;
                var delta = (gap - anchorGap) * (reversed ? -1 : 1);
                placement.Offset = vertical ? placement.Offset.WithY(placement.Offset.Y + delta)
                    : placement.Offset.WithX(placement.Offset.X + delta);
            }
            placement.AnchorRectangle = bounds;
            placement.Anchor = side.Anchor;
            placement.Gravity = side.Gravity;
        }

        private Rect? ResolveAnchor(TopLevel root, Visual relativeTo)
        {
            var target = GetPlacementTarget(_owner);
            if (target is null || !target.IsEffectivelyVisible || TopLevel.GetTopLevel(target) != root)
                target = _owner;
            var matrix = target.TransformToVisual(relativeTo);
            if (matrix is null && target != _owner)
            {
                target = _owner;
                matrix = target.TransformToVisual(relativeTo);
            }
            if (matrix is not { } transform)
                return null;

            var rectangle = GetPlacementRect(_owner);
            var local = rectangle is Rect requested && IsValidRect(requested) ? requested : new Rect(target.Bounds.Size);
            var transformed = local.TransformToAABB(transform);
            return IsValidRect(transformed) ? transformed : null;
        }

        private bool CanTrackNativePlacement() => !_disposed && GetIsOpen(_owner) &&
            _appliedTip is NativeToolTip && ReferenceEquals(_appliedTip, NativeToolTip.GetTip(_owner)) &&
            NativeToolTip.GetPlacement(_owner) == PlacementMode.Custom &&
            ReferenceEquals(NativeToolTip.GetCustomPopupPlacementCallback(_owner), _placeTip) &&
            GetStandardPlacement(GetPlacement(_owner)) is not null &&
            (GetPlacementTarget(_owner) is not null || GetPlacementRect(_owner) is not null);

        private void ReconcileLivePlacement()
        {
            if (_updatingLiveBounds) return;
            _updatingLiveBounds = true;
            try
            {
                if (!CanTrackNativePlacement() || TopLevel.GetTopLevel(_owner) is not { } root)
                {
                    StopLivePlacement();
                    return;
                }
                if (!_trackingLayout)
                {
                    // LayoutUpdated follows this owner's TopLevel layout manager; this sees layout of
                    // an independent sibling or ancestor without retaining a listener on that target.
                    _owner.LayoutUpdated += OnOwnerLayoutUpdated;
                    _trackingLayout = true;
                }
                if (_appliedTip is not NativeToolTip tip || tip.Parent is not Popup popup ||
                    !popup.IsOpen || !ReferenceEquals(popup.Child, tip) ||
                    !ReferenceEquals(popup.PlacementTarget, _owner) ||
                    popup.Placement != PlacementMode.Custom ||
                    !ReferenceEquals(popup.CustomPopupPlacementCallback, _placeTip))
                {
                    ReleaseLiveBounds();
                    return;
                }

                var rectangle = ResolveAnchor(root, _owner);
                if (rectangle is null) return;
                if (!ReferenceEquals(_livePopup, popup))
                {
                    ReleaseLiveBounds();
                    if (popup.IsSet(Popup.PlacementRectProperty)) return;
                    _livePopup = popup;
                    _liveBounds = new LiveBounds();
                    _liveBounds.SetValue(LiveBounds.LocalRectProperty, rectangle);
                    // The existing popup stays rooted at its native owner for dismissal and focus.
                    // Its public PlacementRect invalidates position; our native Custom callback
                    // evaluates the actual (possibly out-of-owner) rectangle in TopLevel DIPs.
                    _livePlacementLease = popup.Bind(Popup.PlacementRectProperty,
                        _liveBounds.GetObservable(LiveBounds.LocalRectProperty), BindingPriority.Style);
                }
                else
                {
                    _liveBounds?.SetValue(LiveBounds.LocalRectProperty, rectangle);
                }
            }
            finally { _updatingLiveBounds = false; }
        }

        private void OnOwnerLayoutUpdated(object? sender, EventArgs e) => ReconcileLivePlacement();

        private void ReleaseLiveBounds()
        {
            var lease = _livePlacementLease;
            _livePlacementLease = null;
            _livePopup = null;
            _liveBounds = null;
            lease?.Dispose();
        }

        private void StopLivePlacement()
        {
            if (_trackingLayout)
            {
                _owner.LayoutUpdated -= OnOwnerLayoutUpdated;
                _trackingLayout = false;
            }
            ReleaseLiveBounds();
        }

        public void UpdateTip()
        {
            var content = GetTip(_owner);
            var template = GetContentTemplate(_owner);
            object? replacement;
            if (content is NativeToolTip || template is null)
            {
                replacement = content;
            }
            else
            {
                _templatedTip ??= new NativeToolTip();
                _templatedTip.ContentTemplate = template;
                _templatedTip.Content = content;
                replacement = _templatedTip;
            }

            if (ReferenceEquals(replacement, _appliedTip) && ReferenceEquals(replacement, NativeToolTip.GetTip(_owner)))
                return;

            var wasOpen = GetIsOpen(_owner);
            var wasKeyboard = _openedForKeyboard;
            if (wasOpen)
                Hide(_owner);
            _appliedTip = replacement;
            _owner.SetCurrentValue(NativeToolTip.TipProperty, replacement);
            if (wasOpen && Show(_owner))
                _openedForKeyboard = wasKeyboard;
        }

        public void RefreshTimeout()
        {
            _timeout?.Dispose();
            _timeout = null;
            var duration = GetShowDuration(_owner);
            if (!_disposed && duration > 0 && GetIsOpen(_owner) && ReferenceEquals(_appliedTip, NativeToolTip.GetTip(_owner)))
                _timeout = DispatcherTimer.RunOnce(() => Hide(_owner), TimeSpan.FromMilliseconds(duration));
        }

        public void ReleaseKeyboardTip()
        {
            if (!_openedForKeyboard)
                return;
            _openedForKeyboard = false;
            if (ReferenceEquals(_appliedTip, NativeToolTip.GetTip(_owner)))
                Hide(_owner);
        }

        private void OnGotFocus(object? sender, FocusChangedEventArgs e)
        {
            if (e.NavigationMethod != NavigationMethod.Pointer && GetShowOnKeyboardFocus(_owner) &&
                ReferenceEquals(_appliedTip, NativeToolTip.GetTip(_owner)) && !GetIsOpen(_owner))
                _openedForKeyboard = Show(_owner);
        }

        private void OnLostFocus(object? sender, FocusChangedEventArgs e)
        {
            if (_openedForKeyboard)
                Dispatcher.UIThread.Post(() =>
                {
                    if (!_disposed && !_owner.IsKeyboardFocusWithin)
                        ReleaseKeyboardTip();
                });
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && GetIsOpen(_owner) && ReferenceEquals(_appliedTip, NativeToolTip.GetTip(_owner)))
                Hide(_owner);
        }

        private void OnOwnerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == PlacementProperty || e.Property == HorizontalOffsetProperty || e.Property == VerticalOffsetProperty ||
                e.Property == NativeToolTip.PlacementProperty || e.Property == NativeToolTip.CustomPopupPlacementCallbackProperty)
            {
                RefreshNativeOffsets();
                ReconcileLivePlacement();
            }
            else if (e.Property == PlacementTargetProperty || e.Property == PlacementRectProperty)
            {
                // An attached rectangle/target change may not itself schedule a layout pass.
                ReconcileLivePlacement();
            }
            else if (e.Property == NativeToolTip.IsOpenProperty || e.Property == NativeToolTip.TipProperty)
            {
                if (!GetIsOpen(_owner))
                    _openedForKeyboard = false;
                RefreshTimeout();
                ReconcileLivePlacement();
            }
            else if (e.Property == InputElement.IsEffectivelyEnabledProperty &&
                     !_owner.IsEffectivelyEnabled && !NativeToolTip.GetShowOnDisabled(_owner) &&
                     ReferenceEquals(_appliedTip, NativeToolTip.GetTip(_owner)))
            {
                Hide(_owner);
            }
        }

        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
        {
            if (ReferenceEquals(_appliedTip, NativeToolTip.GetTip(_owner)))
                Hide(_owner);
            _openedForKeyboard = false;
            StopLivePlacement();
            RefreshTimeout();
        }

        public void Dispose()
        {
            _disposed = true;
            _timeout?.Dispose();
            _timeout = null;
            _owner.GotFocus -= OnGotFocus;
            _owner.LostFocus -= OnLostFocus;
            _owner.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
            _owner.DetachedFromVisualTree -= OnDetached;
            _owner.PropertyChanged -= OnOwnerPropertyChanged;
            if (ReferenceEquals(_appliedTip, NativeToolTip.GetTip(_owner)))
            {
                Hide(_owner);
                _owner.SetCurrentValue(NativeToolTip.TipProperty, _previousNativeTip);
            }
            StopLivePlacement();
            foreach (var binding in _nativeOptions)
                binding.Dispose();
        }
    }
}
