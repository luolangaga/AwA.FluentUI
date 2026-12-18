using System;
using AwAUI;
using AwAUI.Css.Values;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.FluentUI;

public sealed partial class FlipView
{
    private const float VerticalDragSlop = 6;
    private readonly Ref<Element> _verticalTrack = new();
    private long? _verticalCandidate;
    private Point _verticalOrigin;
    private long? _verticalSuppressClick;
    private PointerDragSession<bool> _verticalDrag;

    private void BeginVerticalDrag(PointerEvent e, int count)
    {
        if (_verticalSuppressClick == e.PointerId) _verticalSuppressClick = null;
        if (_verticalCandidate == e.PointerId) _verticalCandidate = null;
        if (!IsEnabled || count <= 1 || e.DefaultPrevented || !e.IsPrimary ||
            (e.PointerType != PointerType.Touch && e.Button != PointerButtons.Left) ||
            _verticalDrag.IsActive || e.CurrentTarget is not { } viewport)
            return;

        // Let descendant controls handle taps, selection and scrolling without ever
        // arming a pager drag. In particular, no touch-action is imposed on descendants.
        for (var element = e.Target; element is not null && !ReferenceEquals(element, viewport); element = element.Parent)
        {
            if (element.IsFocusable || element.Tag is "button" or "input" or "textarea" or "select" or "a" ||
                element.GetAttribute("contenteditable") is { } editable && editable != "false" ||
                element.ComputedStyle?.OverflowY is CssOverflow.Auto or CssOverflow.Scroll ||
                element.ComputedStyle?.OverflowX is CssOverflow.Auto or CssOverflow.Scroll)
                return;
        }
        _verticalCandidate = e.PointerId;
        _verticalOrigin = e.Position;
    }

    private void MoveVerticalDrag(PointerEvent e, int index, int count)
    {
        if (!IsEnabled || e.DefaultPrevented || e.CurrentTarget is not { } viewport ||
            _verticalTrack.Current is not { } track)
            return;
        var dy = e.Position.Y - _verticalOrigin.Y;
        if (!_verticalDrag.IsActiveFor(e))
        {
            if (_verticalCandidate != e.PointerId) return;
            var dx = e.Position.X - _verticalOrigin.X;
            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) < VerticalDragSlop) return;
            _verticalCandidate = null;
            if (Math.Abs(dy) <= Math.Abs(dx)) return;
            _verticalDrag.Begin(viewport, e, true);
            _verticalSuppressClick = e.PointerId;
        }
        var height = viewport.BoundingRect.Height;
        if (height <= 0) return;
        e.PreventDefault();
        var displayDelta = Math.Clamp(dy, -height, height);
        if (!IsLooping && (index == 0 && dy > 0 || index == count - 1 && dy < 0))
            displayDelta *= 0.25f;
        // The retained track only has real neighbors. At a wrapping edge, do not
        // uncover a blank page while dragging; the release performs the wrap.
        if (IsLooping && (index == 0 && dy > 0 || index == count - 1 && dy < 0))
            displayDelta = 0;
        track.SetStyleOverride("transition", "none");
        track.SetStyleOverride("transform",
            FormattableString.Invariant($"translateY({-index * height + displayDelta}px)"));
    }

    private void EndVerticalDrag(PointerEvent e, int index, int count, bool cancelled)
    {
        if (_verticalCandidate == e.PointerId) _verticalCandidate = null;
        if (!_verticalDrag.EndIfMatches(e)) return;
        var delta = e.Position.Y - _verticalOrigin.Y;
        RestoreVerticalTrack();
        if (cancelled || e.DefaultPrevented || !IsEnabled || count <= 1) return;
        e.PreventDefault();
        if (e.CurrentTarget is not { } viewport || !(viewport.BoundingRect.Height > 0) ||
            Math.Abs(delta) < viewport.BoundingRect.Height / 5)
            return;
        int next = index + (delta < 0 ? 1 : -1);
        next = IsLooping ? (next + count) % count : Math.Clamp(next, 0, count - 1);
        if (next != index) _selected.Set(next);
    }

    private void RestoreVerticalTrack()
    {
        _verticalTrack.Current?.SetStyleOverride("transition", null);
        _verticalTrack.Current?.SetStyleOverride("transform", null);
    }

    private void ClearVerticalDrag()
    {
        _verticalDrag.End();
        _verticalCandidate = null;
        _verticalSuppressClick = null;
        RestoreVerticalTrack();
    }
}

