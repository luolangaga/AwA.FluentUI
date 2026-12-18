using System;
using global::Avalonia;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using LayoutOrientation = global::Avalonia.Layout.Orientation;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;

namespace AwA.FluentUI.Avalonia;

public sealed partial class FlipView
{
    private const double PageDragSlop = 6;

    // Recognize only our full-page viewport. A consumer's custom template or
    // explicit native Carousel swipe keeps its own input/realization policy.
    private sealed class FlipViewport : NativeScrollViewer
    {
        protected override Type StyleKeyOverride => typeof(NativeScrollViewer);
    }

    private FlipViewport? _dragViewport;
    private ItemsPresenter? _dragItems;
    private FlipPagePanel? _dragPages;
    private IPointer? _dragPointer;
    private Point _dragOrigin;
    private TranslateTransform? _dragTranslate;
    private IDisposable? _dragTransform;

    private bool CanTrackPageDrag =>
        (Orientation == LayoutOrientation.Vertical || ItemsPanelRoot is FlipPagePanel) &&
        IsEffectivelyEnabled && IsEffectivelyVisible && !IsSwipeEnabled &&
        ViewportFraction == 1 && ItemCount > 1 && SelectedIndex >= 0;

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (e.Handled || _dragPointer is not null || !CanTrackPageDrag ||
            !e.Pointer.IsPrimary || e.Pointer.Type is not (PointerType.Mouse or PointerType.Touch or PointerType.Pen) ||
            (e.Pointer.Type != PointerType.Touch &&
                e.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed) ||
            _dragViewport is not { } viewport || e.Source is not Visual target ||
            !IsPassiveViewportPoint(target, viewport))
            return;

        _dragPointer = e.Pointer;
        _dragOrigin = e.GetPosition(viewport);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!ReferenceEquals(e.Pointer, _dragPointer)) return;
        if (e.Handled || !CanTrackPageDrag || _dragViewport is not { } viewport ||
            _dragItems is not { } items ||
            (e.Pointer.Type != PointerType.Touch && !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed))
        {
            ClearPageGesture();
            return;
        }

        var delta = e.GetPosition(viewport) - _dragOrigin;
        if (_dragTranslate is null)
        {
            if (Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y)) < PageDragSlop) return;
            if ((Orientation == LayoutOrientation.Vertical ? Math.Abs(delta.Y) <= Math.Abs(delta.X) : Math.Abs(delta.X) <= Math.Abs(delta.Y)) ||
                e.Pointer.Captured is { } capture &&
                (capture is not Visual captured || !IsPassiveViewportPoint(captured, viewport)))
            {
                ClearPageGesture();
                return;
            }

            StopPageSettlement();

            // Capturing a mouse can synchronously raise PointerExited while hit
            // testing is transferred. Mark the gesture active before that route.
            var translate = new TranslateTransform();
            _dragTranslate = translate;
            e.Pointer.Capture(this);
            if (!ReferenceEquals(e.Pointer.Captured, this) || !ReferenceEquals(_dragPointer, e.Pointer))
            {
                ClearPageGesture();
                return;
            }

            // The one native panel owns the current and neighboring pages
            // together. Translate their common presenter, never the pages'
            // own caller-supplied RenderTransform.
            _dragPages = ItemsPanelRoot as FlipPagePanel;
            _dragTransform = items.SetValue(RenderTransformProperty, translate, BindingPriority.Animation);
        }

        bool vertical = Orientation == LayoutOrientation.Vertical;
        var length = vertical ? viewport.Bounds.Height : viewport.Bounds.Width;
        if (!(length > 0))
        {
            ClearPageGesture();
            return;
        }
        var drag = Math.Clamp(vertical ? delta.Y : delta.X, -length, length);
        int direction = drag < 0 ? 1 : -1;
        int neighbor = SelectedIndex + direction;
        bool atEdge = neighbor < 0 || neighbor >= ItemCount;
        _dragPages?.Preview(!atEdge && drag != 0 ? neighbor : -1, direction);
        double offset = !atEdge ? drag : IsLooping ? 0 : drag * .25;
        _dragTranslate.X = vertical ? 0 : offset;
        _dragTranslate.Y = vertical ? offset : 0;
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!ReferenceEquals(e.Pointer, _dragPointer) ||
            (e.Pointer.Type != PointerType.Touch && e.InitialPressMouseButton != MouseButton.Left))
            return;

        bool wasDragging = _dragTranslate is not null;
        var viewport = _dragViewport;
        bool vertical = Orientation == LayoutOrientation.Vertical;
        var delta = viewport is null ? default : e.GetPosition(viewport) - _dragOrigin;
        double primary = vertical ? delta.Y : delta.X;
        double length = viewport is null ? 0 : vertical ? viewport.Bounds.Height : viewport.Bounds.Width;
        bool completed = wasDragging && !e.Handled && CanTrackPageDrag && length > 0;
        int next = SelectedIndex;
        if (completed)
        {
            e.Handled = true;
            if (Math.Abs(primary) >= length / 5)
            {
                var requested = next + (primary < 0 ? 1 : -1);
                next = IsLooping ? (requested + ItemCount) % ItemCount : Math.Clamp(requested, 0, ItemCount - 1);
            }
        }

        if (wasDragging && CanTrackPageDrag && TrySettlePageGesture(next))
            return;

        ClearPageGesture();
        if (next != SelectedIndex)
            SetCurrentValue(SelectedIndexProperty, next);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (ReferenceEquals(e.Pointer, _dragPointer) && !ReferenceEquals(e.Pointer.Captured, this) &&
            !TrySettlePageGesture(SelectedIndex))
            ClearPageGesture();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (_dragTranslate is null && e.Pointer.Type == PointerType.Mouse &&
            ReferenceEquals(e.Pointer, _dragPointer) && !IsPointerOver)
            ClearPageGesture();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ClearPageGesture();
        StopPageSettlement();
        _pendingPageFrame = null;
        _pageFrameVersion++;
        base.OnDetachedFromVisualTree(e);
    }

    private static bool IsPassiveViewportPoint(Visual target, FlipViewport viewport)
    {
        for (Visual? part = target; part is not null; part = part.GetVisualParent())
        {
            if (ReferenceEquals(part, viewport)) return true;
            if (part is InputElement { Focusable: true } or NativeScrollViewer or FlipView)
                return false;
        }
        return false;
    }

    private void ClearPageGesture()
    {
        _dragTranslate = null;
        _dragPages?.Preview(-1, 0);
        _dragPages = null;
        _dragTransform?.Dispose();
        _dragTransform = null;
        ReleaseDragPointer();
    }

    private void ReleaseDragPointer()
    {
        var pointer = _dragPointer;
        _dragPointer = null;
        if (pointer is not null && ReferenceEquals(pointer.Captured, this))
            pointer.Capture(null);
    }
}
