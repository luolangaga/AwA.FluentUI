using System;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class MediaPlayerLayoutTests
{
    [AvaloniaTheory]
    [InlineData(156)]
    [InlineData(78)]
    public void MediumAndVeryShortWindowsKeepBothVideoColorsAndEveryTransportActionReachable(int height)
    {
        AwATheme.Install(Application.Current!);
        var controls = new WrapPanel { ItemWidth = 45, ItemHeight = 30 };
        string[] names = ["Open", "Play", "Pause", "Stop", "Back", "Next", "Skip back", "Skip ahead",
                          "Rewind", "Fast forward", "Repeat", "Rate", "Zoom", "Full screen"];
        var buttons = names.Select(name => new NativeButton
        {
            Content = name, MinWidth = 0, MinHeight = 0, Padding = new Thickness(0),
        }).ToArray();
        controls.Children.AddRange(buttons);
        int executed = 0;
        buttons[^1].Click += (_, _) => executed++;
        var presenter = new VideoFramePresenter();
        var player = new MediaPlayerElement(presenter) { TransportControls = controls, AreTransportControlsEnabled = true };
        AutomationProperties.SetName(player, "Narrow player");
        var window = new Window { Width = 168, Height = height, Content = player };
        window.Show();
        try
        {
            Flush(window);
            presenter.Present(TwoColorFrame());
            Flush(window);
            var surface = Assert.Single(player.GetVisualDescendants().OfType<Border>(), e => e.Name == "PART_VideoSurface");
            var transport = Assert.Single(player.GetVisualDescendants().OfType<NativeScrollViewer>(), e => e.Name == "PART_TransportScrollViewer");
            Assert.Equal(new Rect(0, 0, 168, height / 2.0), surface.Bounds);
            Assert.Equal(new Rect(0, height / 2.0, 168, height / 2.0), transport.Bounds);
            Assert.False(presenter.Bounds.Size == default);
            AssertVideoColors(window, height / 2);

            var playerPeer = ControlAutomationPeer.CreatePeerForElement(player)!;
            Assert.Equal("Narrow player", playerPeer.GetName());
            var scrollPeer = Assert.IsAssignableFrom<IScrollProvider>(ControlAutomationPeer.CreatePeerForElement(transport));
            Assert.True(scrollPeer.VerticallyScrollable);
            scrollPeer.SetScrollPercent(-1, 100);
            Flush(window);
            Assert.Equal(100, scrollPeer.VerticalScrollPercent, 2);
            var location = Assert.IsType<Point>(buttons[^1].TranslatePoint(new Point(10, 10), window));
            Assert.InRange(location.Y, height / 2.0, height - 1.0);
            window.MouseDown(location, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(location, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(1, executed);

            scrollPeer.SetScrollPercent(-1, 0);
            Assert.True(buttons[0].Focus(NavigationMethod.Tab));
            var visited = new System.Collections.Generic.HashSet<NativeButton>();
            for (int i = 0; i < buttons.Length; i++)
            {
                var focused = buttons.SingleOrDefault(button => button.IsFocused);
                Assert.NotNull(focused);
                visited.Add(focused);
                if (i + 1 < buttons.Length) Press(window, PhysicalKey.Tab);
            }
            Assert.Equal(buttons.Length, visited.Count);
            Assert.True(buttons[^1].IsFocused);
            Assert.True(transport.Offset.Y > 0);
            Press(window, PhysicalKey.Space);
            Assert.Equal(2, executed);

            player.AreTransportControlsEnabled = false;
            Flush(window);
            Assert.False(transport.IsVisible);
            Assert.Equal(new Rect(0, 0, 168, height), surface.Bounds);
            Assert.Same(presenter, player.Presenter);
            Assert.NotNull(presenter.Source);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NaturalHeightWorksInScrollingPageAndShortTransportDoesNotConsumeHalf()
    {
        AwATheme.Install(Application.Current!);
        var player = new MediaPlayerElement
        {
            AreTransportControlsEnabled = true, PreferredHeight = 190,
            TransportControls = new NativeButton { Content = "Play", Height = 28 },
        };
        var window = new Window { Width = 460, Height = 300, Content = new StackPanel { Children = { player } } };
        window.Show();
        try
        {
            Flush(window);
            Assert.Equal(190, player.Bounds.Height);
            var surface = Assert.Single(player.GetVisualDescendants().OfType<Border>(), e => e.Name == "PART_VideoSurface");
            Assert.Equal(162, surface.Bounds.Height);
            player.TransportControls = null;
            Flush(window);
            Assert.Equal(190, surface.Bounds.Height);
        }
        finally { window.Close(); }
    }

    private static DecodedVideoFrame TwoColorFrame()
    {
        const int width = 160, height = 90;
        var bgra = new byte[width * height * 4];
        for (int i = 0; i < bgra.Length; i += 4)
        {
            bgra[i + (i / (width * 4) < height / 2 ? 2 : 0)] = 255;
            bgra[i + 3] = 255;
        }
        return new DecodedVideoFrame(width, height, TimeSpan.Zero, bgra);
    }

    private static void AssertVideoColors(Window window, int surfaceHeight)
    {
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var pixels = frame.Lock();
        Assert.Equal(Colors.Red, At(surfaceHeight / 4));
        Assert.Equal(Colors.Blue, At(surfaceHeight * 3 / 4));

        Color At(int y)
        {
            var bytes = new byte[4];
            Marshal.Copy(IntPtr.Add(pixels.Address, y * pixels.RowBytes + 84 * 4), bytes, 0, 4);
            return pixels.Format == PixelFormat.Bgra8888
                ? Color.FromRgb(bytes[2], bytes[1], bytes[0])
                : Color.FromRgb(bytes[0], bytes[1], bytes[2]);
        }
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
