using System.Collections.Generic;
using System.Linq;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ScrollBarTests
{
    [AvaloniaFact]
    public void StandaloneRangeReceivesRealKeyboardWheelAndNativeAutomation()
    {
        var bar = new ScrollBar { Minimum = 10, Maximum = 90, DefaultValue = 22, SmallChange = 3, LargeChange = 15 };
        var actions = new List<ScrollEventType>();
        bar.Scroll += (_, e) => actions.Add(e.ScrollEventType);
        var window = Show(new StackPanel { Children = { bar } });
        try
        {
            Assert.Equal(22, bar.CurrentValue);
            Assert.IsAssignableFrom<global::Avalonia.Controls.Primitives.ScrollBar>(bar);
            var peer = Assert.IsAssignableFrom<AutomationPeer>(ControlAutomationPeer.CreatePeerForElement(bar));
            var range = Assert.IsAssignableFrom<IRangeValueProvider>(peer);
            Assert.Equal(AutomationControlType.ScrollBar, peer.GetAutomationControlType());
            Assert.Equal(22, range.Value);
            Assert.Equal(10, range.Minimum);
            Assert.Equal(90, range.Maximum);
            Assert.True(bar.Focus(NavigationMethod.Tab));
            Press(window, PhysicalKey.ArrowDown);
            Assert.Equal(25, bar.CurrentValue);
            Press(window, PhysicalKey.PageDown);
            Assert.Equal(40, bar.CurrentValue);
            Press(window, PhysicalKey.End);
            Assert.Equal(90, bar.CurrentValue);
            Press(window, PhysicalKey.Home);
            Assert.Equal(10, bar.CurrentValue);

            var point = Translate(bar, new Point(bar.Bounds.Width / 2, 80), window);
            window.MouseWheel(point, new Vector(0, -1), RawInputModifiers.None);
            Flush(window);
            Assert.Equal(13, bar.CurrentValue);
            Assert.Equal(new[] { ScrollEventType.SmallIncrement, ScrollEventType.LargeIncrement,
                ScrollEventType.LargeIncrement, ScrollEventType.LargeDecrement, ScrollEventType.SmallIncrement }, actions);

            range.SetValue(54);
            Flush(window);
            Assert.Equal(54, bar.CurrentValue);
            bar.IsEnabled = false;
            window.MouseWheel(point, new Vector(0, -1), RawInputModifiers.None);
            Press(window, PhysicalKey.PageDown);
            Assert.Equal(54, bar.CurrentValue);
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(Orientation.Vertical)]
    [InlineData(Orientation.Horizontal)]
    public void BothAxesActuallyPageAndDragTheNativeThumb(Orientation orientation)
    {
        bool vertical = orientation == Orientation.Vertical;
        var bar = new ScrollBar
        {
            Orientation = orientation, HorizontalAlignment = HorizontalAlignment.Left,
            Minimum = 0, Maximum = 100, Value = 25, ViewportSize = 100, LargeChange = 15, ReduceMotion = true,
        };
        var actions = new List<ScrollEventType>();
        bar.Scroll += (_, e) => actions.Add(e.ScrollEventType);
        var window = Show(new StackPanel { Children = { bar } });
        try
        {
            Assert.Equal(vertical ? 14 : 220, bar.Bounds.Width, 3);
            Assert.Equal(vertical ? 160 : 14, bar.Bounds.Height, 3);
            var thumb = Part<Thumb>(bar, "PART_Thumb");
            var capsule = Part<Border>(bar, "PART_ThumbCapsule");
            var scale = Assert.IsType<ScaleTransform>(capsule.RenderTransform);
            Assert.Equal(vertical ? 6 : bar.Bounds.Width / 2, capsule.Bounds.Width, 3);
            Assert.Equal(vertical ? bar.Bounds.Height / 2 : 6, capsule.Bounds.Height, 3);
            Assert.Equal(.4, vertical ? scale.ScaleX : scale.ScaleY, 3);

            var pageButton = Part<global::Avalonia.Controls.RepeatButton>(bar, "PART_PageDownButton");
            Assert.True(pageButton.Bounds.Width > 0 && pageButton.Bounds.Height > 0, $"Page button bounds: {pageButton.Bounds}.");
            var endArea = Translate(pageButton, new Point(pageButton.Bounds.Width / 2, pageButton.Bounds.Height / 2), window);
            window.MouseMove(endArea, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(1, vertical ? scale.ScaleX : scale.ScaleY, 3);
            Assert.True(pageButton.IsPointerOver);
            window.MouseDown(endArea, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(endArea, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(40, bar.CurrentValue);
            Assert.Contains(ScrollEventType.LargeIncrement, actions);

            var start = Translate(thumb, new Point(thumb.Bounds.Width / 2, thumb.Bounds.Height / 2), window);
            var shifted = vertical ? new Point(start.X, start.Y + 20) : new Point(start.X + 20, start.Y);
            window.MouseMove(start, RawInputModifiers.None);
            window.MouseDown(start, MouseButton.Left, RawInputModifiers.None);
            window.MouseMove(shifted, RawInputModifiers.LeftMouseButton);
            Flush(window);
            Assert.True(bar.CurrentValue > 40);
            window.MouseUp(shifted, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Contains(ScrollEventType.ThumbTrack, actions);
            Assert.Equal(ScrollEventType.EndScroll, actions[^1]);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NativeSourceSynchronizesAxisMetricsAndDoesNotRetainDetachedOrReplacedSubscriptions()
    {
        var first = MakeViewer();
        var second = MakeViewer();
        var bar = new ScrollBar { Source = first, Minimum = 5, Maximum = 85, DefaultValue = 15, ViewportSize = 30 };
        var stack = new StackPanel { Children = { first, second, bar } };
        var window = Show(stack);
        try
        {
            Assert.True(first.ScrollBarMaximum.X > 50);
            Assert.True(first.ScrollBarMaximum.Y > 70);
            first.Offset = new Vector(25, 55);
            second.Offset = new Vector(45, 65);
            Flush(window);
            Assert.Equal(0, bar.Minimum);
            Assert.Equal(first.ScrollBarMaximum.Y, bar.Maximum);
            Assert.Equal(first.Viewport.Height, bar.ViewportSize);
            Assert.Equal(55, bar.CurrentValue);

            bar.Value = 78;
            Flush(window);
            Assert.Equal(new Vector(25, 78), first.Offset);
            bar.Orientation = Orientation.Horizontal;
            Assert.Equal(first.ScrollBarMaximum.X, bar.Maximum);
            Assert.Equal(first.Viewport.Width, bar.ViewportSize);
            Assert.Equal(25, bar.CurrentValue);
            bar.Value = 30;
            Assert.Equal(new Vector(30, 78), first.Offset);

            bar.Source = second;
            Assert.Equal(45, bar.CurrentValue);
            first.Offset = new Vector(65, 50);
            Assert.Equal(45, bar.CurrentValue);
            stack.Children.Remove(bar);
            Flush(window);
            second.Offset = new Vector(74, 90);
            Assert.Equal(45, bar.CurrentValue);
            stack.Children.Add(bar);
            Flush(window);
            Assert.Equal(74, bar.CurrentValue);
            bar.Source = null;
            Assert.Equal(5, bar.Minimum);
            Assert.Equal(85, bar.Maximum);
            Assert.Equal(30, bar.ViewportSize);
            Assert.Equal(15, bar.CurrentValue);

            bar.Value = 10;
            Assert.Equal(new Vector(74, 90), second.Offset);
        }
        finally { window.Close(); }
    }

    private static NativeScrollViewer MakeViewer() => new()
    {
        Width = 180, Height = 100, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        Content = new Border { Width = 600, Height = 500, Background = Brushes.Transparent },
    };

    private static T Part<T>(ScrollBar bar, string name) where T : Control =>
        Assert.Single(bar.GetVisualDescendants().OfType<T>(), p => p.Name == name);

    private static Point Translate(Control control, Point point, Window window) =>
        Assert.IsType<Point>(control.TranslatePoint(point, window));

    private static Window Show(Control content)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window { Width = 490, Height = 460, Content = content };
        window.Show();
        Flush(window);
        return window;
    }

    private static void Press(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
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
