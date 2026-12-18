using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;
using NativeCarouselPanel = global::Avalonia.Controls.VirtualizingCarouselPanel;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class VerticalFlipViewGestureTests
{
    private const RawInputModifiers None = RawInputModifiers.None;

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void ActualPointerMovesTheCurrentPageAndCommitsOnlyAtRelease(bool touch)
    {
        var first = Page(Brushes.DarkRed);
        var second = Page(Brushes.DarkGreen);
        var changes = new List<int>();
        var flip = NewFlip(first, second);
        flip.SelectedIndexChanged += (_, e) => changes.Add(e.SelectedIndex);
        var window = Show(flip);
        try
        {
            changes.Clear();
            var start = InWindow(flip, new Point(150, 125), window);
            var initial = first.TranslatePoint(default, flip)!.Value;
            var bottom = InWindow(flip, new Point(150, 185), window);
            Assert.Equal(Colors.DarkRed, Sample(window, bottom));
            using var contact = Begin(window, start, touch);
            Move(window, contact, start + new Vector(0, -5));
            Assert.Equal(initial, first.TranslatePoint(default, flip));
            Move(window, contact, start + new Vector(3, -40));
            Assert.Equal(initial.Y - 40, first.TranslatePoint(default, flip)!.Value.Y, 1);
            Assert.Equal(Colors.DarkGreen, Sample(window, bottom));
            Assert.Same(second, flip.ContainerFromIndex(1));
            Assert.False(second.IsHitTestVisible);
            Assert.Same(first, flip.SelectedItem);
            Assert.Empty(changes);
            End(window, contact, start + new Vector(3, -40)); // 20% of a 200 DIP viewport.
            Assert.Equal(1, Assert.Single(changes));
            Assert.Same(second, flip.SelectedItem);
            Assert.Equal(0, second.TranslatePoint(default, flip)!.Value.Y, 1);
            Assert.Equal(Colors.DarkGreen, Sample(window, bottom));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ActualTouchCancelShortReleaseAndWrongAxisRestoreWithoutSelecting()
    {
        var first = Page(Brushes.DarkRed);
        var flip = NewFlip(first, Page(Brushes.DarkGreen), Page(Brushes.DarkBlue));
        var changes = new List<int>();
        flip.SelectedIndexChanged += (_, e) => changes.Add(e.SelectedIndex);
        var window = Show(flip);
        try
        {
            changes.Clear();
            var start = InWindow(flip, new Point(110, 100), window);
            var initial = first.TranslatePoint(default, flip)!.Value;

            using (var touch = Begin(window, start, true))
            {
                Move(window, touch, start + new Vector(24, -3));
                Move(window, touch, start + new Vector(26, -80));
                Assert.Equal(initial, first.TranslatePoint(default, flip));
                End(window, touch, start + new Vector(26, -80));
            }
            using (var touch = Begin(window, start, true))
            {
                Move(window, touch, start + new Vector(0, -78));
                Assert.Equal(initial.Y - 78, first.TranslatePoint(default, flip)!.Value.Y, 1);
                End(window, touch, start + new Vector(0, -39)); // Release, not previous move, is authoritative.
            }
            using (var touch = Begin(window, start, true))
            {
                Move(window, touch, start + new Vector(0, -80));
                Assert.Equal(initial.Y - 80, first.TranslatePoint(default, flip)!.Value.Y, 1);
            }
            Flush(window); // Real TouchCancel, not a call to the control.
            Assert.Empty(changes);
            Assert.Equal(initial, first.TranslatePoint(default, flip));
            using (var touch = Begin(window, start, true))
            {
                Move(window, touch, start + new Vector(0, 60));
                Assert.Equal(initial.Y + 15, first.TranslatePoint(default, flip)!.Value.Y, 1);
                End(window, touch, start + new Vector(0, 60));
            }
            Assert.Empty(changes);
            flip.IsLooping = true;
            using (var touch = Begin(window, start, true))
            {
                Move(window, touch, start + new Vector(0, 70));
                Assert.Equal(initial, first.TranslatePoint(default, flip));
                End(window, touch, start + new Vector(0, 70));
            }
            Assert.Equal(2, Assert.Single(changes));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TouchInsideAButtonOrNestedScrollViewerStaysWithTheNativeChild()
    {
        int clicks = 0;
        var button = new NativeButton { Content = "Actual child", Width = 125, Height = 42 };
        button.Click += (_, _) => clicks++;
        var scroll = new NativeScrollViewer
        {
            Width = 125, Height = 128, VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Content = new Border { Height = 300, Background = Brushes.DarkGreen },
            IsScrollInertiaEnabled = false,
        };
        var first = Page(Brushes.DarkRed);
        first.Child = new StackPanel { Children = { button, scroll } };
        var flip = NewFlip(first, Page(Brushes.DarkBlue));
        var window = Show(flip);
        try
        {
            var buttonAt = InWindow(button, new Point(40, 20), window);
            using (var touch = Begin(window, buttonAt, true))
                End(window, touch, buttonAt);
            Assert.Equal(1, clicks);
            using (var touch = Begin(window, buttonAt, true))
            {
                Move(window, touch, buttonAt + new Vector(0, 65));
                End(window, touch, buttonAt + new Vector(0, 65));
            }
            var scrollAt = InWindow(scroll, new Point(50, 100), window);
            using (var touch = Begin(window, scrollAt, true))
            {
                Move(window, touch, scrollAt + new Vector(0, -22));
                Move(window, touch, scrollAt + new Vector(0, -75));
                End(window, touch, scrollAt + new Vector(0, -75));
            }
            Assert.True(scroll.Offset.Y > 30, $"Nested native viewer did not scroll: {scroll.Offset}.");
            Assert.Same(first, flip.SelectedItem);
            Assert.Equal(0, first.TranslatePoint(default, flip)!.Value.Y, 1);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ChangeOfAxisCancelsActiveTouchWithoutCommittingOrLeavingAStaleTransform()
    {
        var first = Page(Brushes.DarkRed);
        var flip = NewFlip(first, Page(Brushes.DarkBlue));
        var window = Show(flip);
        try
        {
            var start = InWindow(flip, new Point(110, 100), window);
            using (var touch = Begin(window, start, true))
            {
                Move(window, touch, start + new Vector(0, -70));
                Assert.Equal(-70, first.TranslatePoint(default, flip)!.Value.Y, 1);
                flip.Orientation = Orientation.Horizontal;
                Flush(window);
                Assert.Equal(0, first.TranslatePoint(default, flip)!.Value.Y, 1);
                End(window, touch, start + new Vector(0, -70));
                Assert.Same(first, flip.SelectedItem);
            }

            flip.Orientation = Orientation.Vertical;
            Flush(window);
            using var next = Begin(window, start, true);
            Move(window, next, start + new Vector(0, -65));
            End(window, next, start + new Vector(0, -65));
            Assert.Equal(1, flip.SelectedIndex);
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void HorizontalDragRevealsTheActualGeneratedNeighborWithoutRecreatingIt(bool rtl)
    {
        int builds = 0, attachments = 0;
        var template = new FuncDataTemplate<string>((label, _) =>
        {
            builds++;
            var page = Page(label == "A" ? Brushes.DarkRed : Brushes.DarkGreen);
            var action = new NativeButton { Content = label, HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(action, "Action " + label);
            page.Child = action;
            page.AttachedToVisualTree += (_, _) => attachments++;
            return page;
        });
        var flip = new FlipView(new[] { "A", "B" }, template)
        {
            Orientation = Orientation.Horizontal, Width = 300, Height = 200,
            ShowNavigation = false, ReduceMotion = true,
            FlowDirection = rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
        };
        var window = Show(flip);
        try
        {
            Assert.Equal(1, builds);
            var peer = ControlAutomationPeer.CreatePeerForElement(flip);
            Assert.Contains(Peers(peer), child => child.IsControlElement() && child.GetName() == "Action A");
            var center = InWindow(flip, new Point(150, 125), window);
            var exposed = center + new Vector(rtl ? -135 : 135, 0);
            Assert.Equal(Colors.DarkRed, Sample(window, exposed));
            var moved = center + new Vector(rtl ? 65 : -65, 0);
            using var contact = Begin(window, center, true);
            Move(window, contact, moved);
            Assert.Equal(0, flip.SelectedIndex);
            var preview = Assert.IsAssignableFrom<Control>(flip.ContainerFromIndex(1));
            Assert.True(preview.IsEffectivelyVisible);
            Assert.False(preview.IsHitTestVisible);
            Assert.DoesNotContain(Peers(peer), child => child.IsControlElement() && child.GetName() == "Action B");
            Assert.Equal(KeyboardNavigationMode.None, KeyboardNavigation.GetTabNavigation(preview));
            Assert.Equal(Color.FromRgb(0, 100, 0), Sample(window, exposed));
            Assert.Equal(2, builds);
            Assert.Equal(2, attachments);
            End(window, contact, moved);
            Assert.Equal(1, flip.SelectedIndex);
            Assert.Same(preview, flip.ContainerFromIndex(1));
            Assert.True(preview.IsHitTestVisible);
            Assert.DoesNotContain(Peers(peer), child => child.IsControlElement() && child.GetName() == "Action A");
            Assert.Contains(Peers(peer), child => child.IsControlElement() && child.GetName() == "Action B");
            Assert.Equal(2, builds);
            Assert.Equal(2, attachments);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void CollectionEditDuringPreviewRetainsCurrentControlAndAbortsThePointer()
    {
        var first = Page(Brushes.DarkRed);
        var second = Page(Brushes.DarkGreen);
        int firstAttaches = 0, secondAttaches = 0;
        first.AttachedToVisualTree += (_, _) => firstAttaches++;
        second.AttachedToVisualTree += (_, _) => secondAttaches++;
        var collection = new ObservableCollection<Control> { first, second, Page(Brushes.DarkBlue) };
        var flip = NewFlip();
        flip.ItemsSource = collection;
        var window = Show(flip);
        try
        {
            var start = InWindow(flip, new Point(150, 125), window);
            using (var pointer = Begin(window, start, true))
            {
                var moved = start + new Vector(0, -65);
                Move(window, pointer, moved);
                Assert.Same(second, flip.ContainerFromIndex(1));
                Assert.True(second.IsEffectivelyVisible);
                collection.Insert(0, Page(Brushes.DarkGray));
                Flush(window);
                Assert.Same(first, flip.SelectedItem);
                Assert.Same(first, flip.ContainerFromIndex(1));
                Assert.False(second.IsEffectivelyVisible);
                Assert.Equal(0, first.TranslatePoint(default, flip)!.Value.Y);
                End(window, pointer, moved);
            }
            Assert.Same(first, flip.SelectedItem);
            flip.Next();
            Flush(window);
            Assert.Same(second, flip.SelectedItem);
            Assert.Equal(1, firstAttaches);
            Assert.Equal(1, secondAttaches);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ACallerItemsPanelAndOptInNativeFractionStillUseTheirOwnLayout()
    {
        var custom = new FuncTemplate<Panel?>(() => new NativeCarouselPanel());
        var flip = NewFlip(Page(Brushes.DarkRed), Page(Brushes.DarkGreen));
        flip.ItemsPanel = custom;
        var window = Show(flip);
        try
        {
            Assert.Same(custom, flip.ItemsPanel);
            Assert.IsType<NativeCarouselPanel>(flip.ItemsPanelRoot);
        }
        finally { window.Close(); }
        var peeking = NewFlip(Page(Brushes.DarkRed), Page(Brushes.DarkGreen));
        peeking.ViewportFraction = .8;
        var secondWindow = Show(peeking);
        try
        {
            var native = Assert.IsType<NativeCarouselPanel>(peeking.ItemsPanelRoot);
            peeking.ViewportFraction = 1;
            Flush(secondWindow);
            Assert.Same(native, peeking.ItemsPanelRoot);
            Assert.Same(peeking.SelectedItem, peeking.ContainerFromIndex(0));
        }
        finally { secondWindow.Close(); }
    }

    [AvaloniaFact]
    public void ChangingItemTemplateRefreshesTheSelectedGeneratedPageAndKeepsItsSelection()
    {
        var flip = new FlipView(new[] { "A", "B" }, new FuncDataTemplate<string>((item, _) => Page(Brushes.DarkRed)))
        {
            Orientation = Orientation.Vertical, Width = 300, Height = 200, ReduceMotion = true,
        };
        var window = Show(flip);
        try
        {
            var at = InWindow(flip, new Point(50, 120), window);
            Assert.Equal(Colors.DarkRed, Sample(window, at));
            var old = Assert.IsAssignableFrom<Control>(flip.ContainerFromIndex(0));
            flip.ItemTemplate = new FuncDataTemplate<string>((item, _) => Page(Brushes.DarkGreen));
            Flush(window);
            Assert.Equal("A", flip.SelectedItem);
            Assert.NotSame(old, flip.ContainerFromIndex(0));
            Assert.Null(old.Parent);
            Assert.Equal(Colors.DarkGreen, Sample(window, at));
        }
        finally { window.Close(); }
    }

    private static IEnumerable<AutomationPeer> Peers(AutomationPeer owner)
    {
        foreach (var child in owner.GetChildren() ?? Array.Empty<AutomationPeer>())
        {
            yield return child;
            foreach (var peer in Peers(child))
                yield return peer;
        }
    }

    private static Border Page(IBrush fill) => new() { Background = fill };
    private static FlipView NewFlip(params Control[] pages) => new(pages)
    {
        Orientation = Orientation.Vertical, Width = 300, Height = 200,
        ReduceMotion = true, ShowNavigation = false,
    };

    private static Window Show(FlipView flip)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window { Width = 460, Height = 320, Content = flip };
        window.Show();
        Flush(window);
        return window;
    }

    private static Color Sample(Window window, Point point)
    {
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var pixels = frame.Lock();
        var bytes = new byte[4];
        Marshal.Copy(IntPtr.Add(pixels.Address, (int)point.Y * pixels.RowBytes + (int)point.X * 4), bytes, 0, 4);
        return pixels.Format == PixelFormat.Bgra8888
            ? Color.FromRgb(bytes[2], bytes[1], bytes[0])
            : Color.FromRgb(bytes[0], bytes[1], bytes[2]);
    }

    private static Point InWindow(Control child, Point local, Window window) => child.TranslatePoint(local, window)!.Value;

    private static IHeadlessTouchPointer? Begin(Window window, Point start, bool touch)
    {
        if (touch) return window.TouchBegin(start, None);
        window.MouseMove(start, None);
        window.MouseDown(start, MouseButton.Left, None);
        return null;
    }

    private static void Move(Window window, IHeadlessTouchPointer? pointer, Point at)
    {
        if (pointer is null) window.MouseMove(at, RawInputModifiers.LeftMouseButton);
        else window.TouchMove(pointer, at, None);
        Flush(window);
    }

    private static void End(Window window, IHeadlessTouchPointer? pointer, Point at)
    {
        if (pointer is null) window.MouseUp(at, MouseButton.Left, None);
        else window.TouchEnd(pointer, at, None);
        Flush(window);
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
