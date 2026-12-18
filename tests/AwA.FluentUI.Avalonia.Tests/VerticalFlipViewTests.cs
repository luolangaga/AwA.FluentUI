using System;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class VerticalFlipViewTests
{
    [AvaloniaFact]
    public void VerticalLayoutUsesWholeUprightPagesAndTheNativeActionsRespectEndpoints()
    {
        AwATheme.Install(Application.Current!);
        var first = new Border { Name = "First", Child = new TextBlock { Text = "one" } };
        var second = new Border { Name = "Second", Child = new TextBlock { Text = "two" } };
        var third = new Border { Name = "Third", Child = new TextBlock { Text = "three" } };
        var flip = new FlipView(new Control[] { first, second, third })
        {
            Width = 300, Height = 150, Orientation = Orientation.Vertical, ReduceMotion = true,
        };
        var window = new Window { Width = 460, Height = 320, Content = flip };
        window.Show();
        try
        {
            Flush(window);
            Assert.True(flip.Focus(NavigationMethod.Tab));
            Flush(window);
            var up = FindArrow(flip, "PART_PreviousButton");
            var down = FindArrow(flip, "PART_NextButton");
            Assert.Equal(38, up.Bounds.Width, .01);
            Assert.Equal(16, up.Bounds.Height, .01);
            Assert.Equal(38, down.Bounds.Width, .01);
            Assert.Equal(16, down.Bounds.Height, .01);
            Assert.Equal((flip.Bounds.Width - 38) / 2, up.Bounds.X, .01);
            Assert.Equal(up.Bounds.X, down.Bounds.X, .01);
            Assert.Equal(1, up.Bounds.Top, .01);
            Assert.Equal(1, flip.Bounds.Height - down.Bounds.Bottom, .01);

            CheckPage(first);
            Assert.False(up.IsEnabled);
            Assert.True(down.IsEnabled);
            Invoke(down, window);
            CheckPage(second);
            Assert.True(up.IsEnabled);
            Invoke(down, window);
            CheckPage(third);
            Assert.False(down.IsEnabled);
            Invoke(up, window);
            CheckPage(second);
            Invoke(up, window);
            CheckPage(first);
            Assert.False(up.IsEnabled);

            flip.Orientation = Orientation.Horizontal;
            Flush(window);
            Assert.Same(up, FindArrow(flip, "PART_PreviousButton"));
            Assert.Equal(16, up.Bounds.Width, .01);
            Assert.Equal(38, up.Bounds.Height, .01);
            Assert.Equal(1, up.Bounds.Left, .01);
            CheckPage(first);

            void CheckPage(Border expected)
            {
                Assert.Same(expected, flip.SelectedItem);
                Assert.Contains(expected, flip.GetVisualDescendants());
                Assert.Equal(300, expected.Bounds.Width, .01);
                Assert.Equal(150, expected.Bounds.Height, .01);
                var origin = expected.TranslatePoint(default, flip);
                var twelveDown = expected.TranslatePoint(new Point(0, 12), flip);
                Assert.NotNull(origin);
                Assert.NotNull(twelveDown);
                Assert.Equal(origin.Value.X, twelveDown.Value.X, .01);
                Assert.Equal(12, twelveDown.Value.Y - origin.Value.Y, .01);
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void VerticalKeysIgnoreRtlAndDoNotTakeKeysFromAPageEditor()
    {
        AwATheme.Install(Application.Current!);
        var editor = new NativeTextBox { Text = "a\nb\nc", AcceptsReturn = true };
        var flip = new FlipView(new Control[] { editor, new TextBlock { Text = "two" }, new TextBlock { Text = "three" } })
        {
            Orientation = Orientation.Vertical, Width = 300, Height = 150,
            ReduceMotion = true, FlowDirection = FlowDirection.RightToLeft,
            ShowNavigation = false,
        };
        var window = new Window { Width = 440, Height = 260, Content = flip };
        window.Show();
        try
        {
            Flush(window);
            Assert.True(editor.Focus(NavigationMethod.Tab));
            Send(editor, Key.Down);
            Send(editor, Key.End);
            Assert.Equal(0, flip.SelectedIndex);

            Assert.True(flip.Focus(NavigationMethod.Tab));
            Assert.False(Send(flip, Key.Left));
            Assert.False(Send(flip, Key.Right));
            Assert.False(Send(flip, Key.Down, KeyModifiers.Control));
            Assert.True(Send(flip, Key.Down));
            Assert.Equal(1, flip.SelectedIndex);
            Assert.True(Send(flip, Key.Up));
            Assert.Equal(0, flip.SelectedIndex);
            Assert.True(Send(flip, Key.End));
            Assert.Equal(2, flip.SelectedIndex);
            Assert.True(Send(flip, Key.Home));
            Assert.Equal(0, flip.SelectedIndex);
            flip.IsLooping = true;
            Assert.True(Send(flip, Key.Up));
            Assert.Equal(2, flip.SelectedIndex);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void OrientationDefaultsNativeYSlideAndHeightWithoutReplacingAnExplicitTransition()
    {
        var flip = new FlipView { Orientation = Orientation.Vertical };
        Assert.Equal(270, flip.Height);
        var slide = Assert.IsAssignableFrom<PageSlide>(flip.PageTransition);
        Assert.Equal(PageSlide.SlideAxis.Vertical, slide.Orientation);
        Assert.Equal(TimeSpan.FromMilliseconds(333), slide.Duration);
        flip.ReduceMotion = true;
        Assert.Null(flip.PageTransition);
        flip.Orientation = Orientation.Horizontal;
        Assert.True(double.IsNaN(flip.Height));

        var custom = new CrossFade(TimeSpan.FromMilliseconds(60));
        flip.PageTransition = custom;
        flip.Height = 188;
        flip.ReduceMotion = false;
        flip.Orientation = Orientation.Vertical;
        Assert.Same(custom, flip.PageTransition);
        Assert.Equal(188, flip.Height);
    }

    private static NativeButton FindArrow(FlipView flip, string name) =>
        Assert.Single(flip.GetVisualDescendants().OfType<NativeButton>(), b => b.Name == name);

    private static bool Send(InputElement sender, Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        var args = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyModifiers = modifiers };
        sender.RaiseEvent(args);
        return args.Handled;
    }

    private static void Invoke(NativeButton button, Window window)
    {
        Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(button)).Invoke();
        Flush(window);
    }

    private static void Flush(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
