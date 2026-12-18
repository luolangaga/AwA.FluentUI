using System;
using System.Runtime.InteropServices;
using global::Avalonia.Controls;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Media;
using LayoutOrientation = global::Avalonia.Layout.Orientation;

namespace AwA.FluentUI.Avalonia;

public sealed partial class FlipView
{
    // AwA Collections.css: the retained track resumes its CSS transform
    // transition from the pixel already presented at gesture release.
    private static readonly TimeSpan PageSettleDuration = TimeSpan.FromMilliseconds(333);
    private static readonly SplineEasing PageSettleEasing = new(.1, .9, .2, 1);
    private readonly Action<TopLevel, Action<TimeSpan>> _requestPageFrame =
        static (root, frame) => root.RequestAnimationFrame(frame);
    private readonly Func<bool> _allowsPageMotion = SystemAllowsPageMotion;
    private TopLevel? _pendingPageFrame;
    private long _pageFrameVersion;
    private PageSettlement? _pageSettlement;

    private FlipView(Action<TopLevel, Action<TimeSpan>> requestPageFrame, Func<bool> allowsPageMotion) : this()
    {
        _requestPageFrame = requestPageFrame;
        _allowsPageMotion = allowsPageMotion;
    }

    private sealed class PageSettlement(FlipPagePanel panel, TranslateTransform translate,
        IDisposable transform, bool vertical, double from, int selection)
    {
        public readonly FlipPagePanel Panel = panel;
        public readonly TranslateTransform Translate = translate;
        public readonly IDisposable Transform = transform;
        public readonly bool Vertical = vertical;
        public readonly double From = from;
        public readonly int Selection = selection;
        public TimeSpan? Begin;
    }

    private bool TrySettlePageGesture(int destination)
    {
        if (!CanTrackPageDrag || _dragPages is not { } pages || !ReferenceEquals(pages, ItemsPanelRoot) ||
            _dragTranslate is not { } translate || _dragTransform is not { } transform ||
            TopLevel.GetTopLevel(this) is not { } root ||
            (PageTransition is not VerticalPageSlide && (PageTransition is not null || IsSet(PageTransitionProperty))))
            return false;

        int current = SelectedIndex;
        if (ReduceMotion || !_allowsPageMotion())
        {
            // A default stock PageSlide must not replay the gesture we
            // intentionally settled without motion.
            if (destination != current) pages.SuppressGestureTransition(destination);
            return false;
        }

        int step = destination - current;
        bool vertical = Orientation == LayoutOrientation.Vertical;
        double from = vertical ? translate.Y : translate.X;
        var extent = vertical ? pages.Bounds.Height : pages.Bounds.Width;
        if (!(extent > 0) || Math.Abs(step) > 1 || (step == 0 && from == 0))
            return false;

        StopPageSettlement();
        // Keep the identical two controls at the identical pixel positions:
        // after selection the incoming page becomes local slot zero, and the
        // former selected page takes the opposite slot. Compensate the
        // shared presenter exactly once before the first layout/render.
        var settle = new PageSettlement(pages, translate, transform, vertical, from + step * extent, destination);
        _pageSettlement = settle;
        _dragTranslate = null;
        _dragTransform = null;
        _dragPages = null;
        ReleaseDragPointer();

        if (step != 0)
        {
            pages.PrepareGestureCommit(current, -step, destination);
            SetPageOffset(settle, settle.From);
            SetCurrentValue(SelectedIndexProperty, destination);
        }

        if (ReferenceEquals(_pageSettlement, settle))
            QueuePageFrame(root);
        return true;
    }

    private void QueuePageFrame(TopLevel root)
    {
        if (ReferenceEquals(_pendingPageFrame, root)) return;
        _pendingPageFrame = root;
        long version = ++_pageFrameVersion;
        _requestPageFrame(root, time =>
        {
            if (version != _pageFrameVersion || !ReferenceEquals(_pendingPageFrame, root)) return;
            _pendingPageFrame = null;
            if (_pageSettlement is not { } settle) return;
            if (!ReferenceEquals(TopLevel.GetTopLevel(this), root) ||
                !ReferenceEquals(ItemsPanelRoot, settle.Panel) || SelectedIndex != settle.Selection ||
                !IsEffectivelyVisible || !IsEffectivelyEnabled || ReduceMotion)
            {
                StopPageSettlement();
                return;
            }

            settle.Begin ??= time;
            double progress = Math.Clamp((time - settle.Begin.Value) / PageSettleDuration, 0, 1);
            if (progress >= 1)
            {
                StopPageSettlement();
                return;
            }

            SetPageOffset(settle, settle.From * (1 - PageSettleEasing.Ease(progress)));
            QueuePageFrame(root);
        });
    }

    private static void SetPageOffset(PageSettlement settle, double value)
    {
        if (settle.Vertical) settle.Translate.Y = value;
        else settle.Translate.X = value;
    }

    private void StopPageSettlement()
    {
        var previous = _pageSettlement;
        if (previous is null) return;
        _pageSettlement = null;
        previous.Panel.Preview(-1, 0);
        previous.Transform.Dispose();
    }

    private void CancelPageInteraction()
    {
        ClearPageGesture();
        StopPageSettlement();
    }

    private static bool SystemAllowsPageMotion() =>
        !OperatingSystem.IsWindows() || !ReadClientAreaAnimation(0x1042, 0, out int enabled, 0) || enabled != 0;

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", ExactSpelling = true)]
    private static extern bool ReadClientAreaAnimation(uint action, uint parameter, out int value, uint flags);
}
