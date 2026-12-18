using System;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class MediaFullWindowTests
{
    [AvaloniaFact]
    public void RealFAndEscapeFromTransportMirrorFramesAndRestoreFocusWithoutMovingOwnedContent()
    {
        using var backend = new FakeBackend();
        using var controller = new MediaPlaybackController(backend);
        var presenter = new VideoFramePresenter();
        var player = CreatePlayer(presenter, controller);
        var window = Show(new StackPanel { Children = { player, new NativeButton { Content = "Outside" } } });
        try
        {
            var originalParent = presenter.GetVisualParent();
            presenter.Present(Frame(255, 0));
            var bitmap = presenter.Source;
            Assert.True(player.Focus(NavigationMethod.Tab));
            Press(window, PhysicalKey.F);
            var host = Part<Control>(window, "PART_MediaFullWindow");
            var mirror = Part<Image>(host, "PART_MediaFullWindowFrame");
            Assert.True(player.IsFullWindow);
            Assert.True(host.IsFocused);
            Assert.Equal(WindowState.Normal, window.WindowState);
            Assert.Equal(window.ClientSize, host.Bounds.Size);
            Assert.Same(originalParent, presenter.GetVisualParent());
            Assert.Same(bitmap, mirror.Source);
            Assert.False(presenter.IsEffectivelyVisible);
            Assert.False(Part<Control>(player, "PART_TransportScrollViewer").IsVisible);
            Assert.Equal(Colors.Red, CenterVideoPixel(window));

            presenter.Present(Frame(0, 255));
            Assert.Same(bitmap, mirror.Source);
            Flush(window);
            Assert.Equal(Colors.Blue, CenterVideoPixel(window));

            var overlayCommands = Assert.Single(host.GetVisualDescendants().OfType<MediaTransportControls>());
            Assert.Same(controller, overlayCommands.Controller);
            var play = Part<NativeButton>(overlayCommands, "PART_PlayPause");
            Assert.True(play.Focus(NavigationMethod.Tab));
            Press(window, PhysicalKey.Space);
            Assert.Equal(MediaPlaybackState.Playing, controller.Snapshot.State);
            var exit = Part<NativeButton>(overlayCommands, "PART_FullWindow");
            var peer = ControlAutomationPeer.CreatePeerForElement(exit)!;
            Assert.True(peer.IsControlElement());
            Assert.Matches("Exit full window|\u9000\u51fa\u5168\u7a97\u53e3", peer.GetName()!);
            Assert.True(exit.Focus(NavigationMethod.Tab));
            Press(window, PhysicalKey.Escape);
            Assert.False(player.IsFullWindow);
            Assert.True(player.IsFocused);
            Assert.DoesNotContain(window.GetVisualDescendants(), c => c is Control { Name: "PART_MediaFullWindow" });
            Assert.Null(overlayCommands.Controller);
            Assert.Same(originalParent, presenter.GetVisualParent());
            Assert.Same(bitmap, presenter.Source);
            Assert.True(presenter.IsEffectivelyVisible);
            Assert.Equal(0, backend.Disposals);
            Assert.Equal(MediaPlaybackState.Playing, controller.Snapshot.State);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void OptInRefusesCustomTransportAndUnavailableLayerAndClosesWhenOwnerIsHidden()
    {
        var presenter = new VideoFramePresenter();
        var custom = new TextBox { Text = "Keep my tree" };
        var player = CreatePlayer(presenter, null);
        Assert.False(player.TryEnterFullWindow()); // No attached overlay layer yet.
        player.TransportControls = custom;
        Assert.False(player.TryEnterFullWindow());
        var box = new Border { Child = player };
        var window = Show(box);
        try
        {
            var customParent = custom.GetVisualParent();
            Assert.False(player.TryEnterFullWindow());
            Assert.True(custom.Focus(NavigationMethod.Tab));
            Press(window, PhysicalKey.F);
            Assert.False(player.IsFullWindow);
            Assert.Same(customParent, custom.GetVisualParent());

            player.TransportControls = null;
            player.AreTransportControlsEnabled = false;
            Assert.True(player.TryEnterFullWindow());
            Flush(window);
            var host = Part<Control>(window, "PART_MediaFullWindow");
            var exit = Part<NativeButton>(host, "PART_MediaFullWindowExit");
            Assert.True(exit.IsEffectivelyVisible);
            Assert.False(Part<Control>(host, "PART_MediaFullWindowTransport").IsVisible);
            box.IsVisible = false;
            Flush(window);
            Assert.False(player.IsFullWindow);
            Assert.DoesNotContain(window.GetVisualDescendants(), c => c is Control { Name: "PART_MediaFullWindow" });
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void OwnedWindowOverlayNeverSpillsIntoOwnerAndDoesNotTakeFocusBackFromOutside()
    {
        var ownerPlayer = CreatePlayer(new VideoFramePresenter(), null);
        var owner = Show(ownerPlayer);
        var inner = CreatePlayer(new VideoFramePresenter(), null);
        var outside = new NativeButton { Content = "Keep focus" };
        var child = new Window { Width = 420, Height = 300, Content = new StackPanel { Children = { inner, outside } } };
        child.Show(owner);
        try
        {
            Flush(child);
            Assert.True(inner.Focus(NavigationMethod.Tab));
            Press(child, PhysicalKey.F);
            Assert.True(inner.IsFullWindow);
            Assert.False(ownerPlayer.IsFullWindow);
            Assert.Equal(child.ClientSize, Part<Control>(child, "PART_MediaFullWindow").Bounds.Size);
            Assert.DoesNotContain(owner.GetVisualDescendants(), c => c is Control { Name: "PART_MediaFullWindow" });
            Assert.Equal(WindowState.Normal, child.WindowState);
            Assert.Equal(WindowState.Normal, owner.WindowState);

            Assert.True(outside.Focus(NavigationMethod.Tab));
            Assert.True(inner.ExitFullWindow());
            Flush(child);
            Assert.True(outside.IsFocused);
            Assert.True(inner.TryEnterFullWindow());
            Flush(child);
            child.Content = null;
            Flush(child);
            Assert.False(inner.IsFullWindow);
            Assert.DoesNotContain(child.GetVisualDescendants(), c => c is Control { Name: "PART_MediaFullWindow" });
        }
        finally { child.Close(); owner.Close(); }
    }

    private static MediaPlayerElement CreatePlayer(VideoFramePresenter presenter, MediaPlaybackController? controller) => new(presenter)
    {
        IsFullWindowEnabled = true, AreTransportControlsEnabled = true, UseDefaultTransportControls = true,
        Controller = controller, PreferredHeight = 140,
    };

    private static DecodedVideoFrame Frame(byte red, byte blue)
    {
        var pixels = new byte[4 * 4 * 4];
        for (int i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = blue;
            pixels[i + 2] = red;
            pixels[i + 3] = 255;
        }
        return new DecodedVideoFrame(4, 4, TimeSpan.Zero, pixels);
    }

    private static Color CenterVideoPixel(Window window)
    {
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var pixels = frame.Lock();
        int x = pixels.Size.Width / 2, y = pixels.Size.Height / 3;
        int index = y * pixels.RowBytes + x * 4;
        var r = Marshal.ReadByte(pixels.Address, index + 2);
        var b = Marshal.ReadByte(pixels.Address, index);
        var g = Marshal.ReadByte(pixels.Address, index + 1);
        return pixels.Format == PixelFormat.Bgra8888 ? Color.FromRgb(r, g, b) : Color.FromRgb(b, g, r);
    }

    private static Window Show(Control content)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window { Width = 510, Height = 365, Content = content };
        window.Show(); Flush(window);
        return window;
    }

    private static T Part<T>(Control owner, string name) where T : Control =>
        Assert.Single(owner.GetVisualDescendants().OfType<T>(), p => p.Name == name);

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

    private sealed class FakeBackend : IMediaPlaybackBackend
    {
        public MediaPlaybackSnapshot Snapshot { get; private set; } = new(MediaPlaybackState.Ready, TimeSpan.Zero, TimeSpan.FromSeconds(20));
        public event EventHandler? PlaybackChanged;
        public int Disposals { get; private set; }
        public void Play() => Update(MediaPlaybackState.Playing);
        public void Pause() => Update(MediaPlaybackState.Paused);
        public void Stop() => Update(MediaPlaybackState.Stopped);
        public void Seek(TimeSpan position) { Snapshot = Snapshot with { Position = position }; PlaybackChanged?.Invoke(this, EventArgs.Empty); }
        public void Dispose() => Disposals++;
        private void Update(MediaPlaybackState state)
        {
            Snapshot = Snapshot with { State = state };
            PlaybackChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
