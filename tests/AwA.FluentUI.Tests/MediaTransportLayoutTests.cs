using AwAUI;
using AwAUI.Headless;
using AwAUI.Graphics;
using AwAUI.Media;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class MediaTransportLayoutTests
{
    [Theory]
    [InlineData(168, 156, true)]
    [InlineData(680, 340, false)]
    public void TransportOverlaysTheActualVideoAndItsOverflowCanBeScrolled(int width, int height, bool overflow)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(width, height) });
        using var renderer = new SoftwareRenderBackend();
        using var host = new UIHost(window, renderer, new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        using var poster = new Bitmap(new PixelSize(4, 4));
        poster.Clear(Color.FromRgb(222, 72, 16));
        var media = new MediaPlayerElement
        {
            Height = height, AreTransportControlsEnabled = true, PosterSource = poster, Stretch = VideoStretch.Fill,
            TransportControls = new MediaTransportControls
            {
                ShowAndHideAutomatically = true, IsStopButtonVisible = true, IsPreviousTrackButtonVisible = true,
                IsNextTrackButtonVisible = true, IsRepeatButtonVisible = true, IsFastRewindButtonVisible = true,
                IsFastForwardButtonVisible = true, IsSkipBackwardButtonVisible = true, IsSkipForwardButtonVisible = true,
                IsPlaybackRateButtonVisible = true,
            },
        };
        host.Mount(media);
        for (int i = 0; i < 4; i++) host.RunFrame();

        var root = Assert.Single(host.Root.RootElement.Children);
        var slot = Assert.Single(root.Children, child => child.ClassName.Contains("fl-transport-slot", StringComparison.Ordinal));
        var video = Assert.Single(root.Children, child => child.ClassName.Split(' ').Contains("aw-video"));
        var view = video.GetBoundingClientRect();
        var panel = slot.GetBoundingClientRect();
        Assert.Equal(root.GetBoundingClientRect(), view);
        Assert.True(view.Top <= panel.Top && panel.Top < view.Bottom);
        Assert.InRange(panel.Bottom, view.Bottom - 1, view.Bottom + 1);

        // Pick a blank inset in the transport's body: its dark tint must blend with
        // the orange video, not mask it with a separate opaque bottom row.
        var tray = Assert.Single(slot.Children, child => child.ClassName == "fl-transport");
        var trayBounds = tray.GetBoundingClientRect();
        var underTray = new Point(trayBounds.X + 5, panel.Top + 8);
        Color Sample(Point at)
        {
            using var snapshot = host.CaptureSnapshot() ?? throw new InvalidOperationException("no render");
            return snapshot.GetPixel((int)at.X, (int)at.Y);
        }
        var builds = media.BuildCount;
        var green = new Bitmap(new PixelSize(4, 4));
        green.Clear(Color.FromRgb(16, 222, 72));
        media.PresentCompositedFrame(green);
        host.RunFrame();
        var changedTint = Sample(underTray);
        Assert.True(changedTint.G > changedTint.R + .04f);
        Assert.Equal(builds, media.BuildCount);
        var orange = new Bitmap(new PixelSize(4, 4));
        orange.Clear(Color.FromRgb(222, 72, 16));
        media.PresentCompositedFrame(orange);
        host.RunFrame();
        Assert.Equal(builds, media.BuildCount);
        var tint = Sample(underTray);
        Assert.InRange(tint.R, .14f, .55f);
        Assert.True(tint.R > tint.G + .04f);
        var hit = host.Pipeline.HitTest(underTray);
        Assert.True(tray.IsInclusiveAncestorOf(hit));
        media.SetTransportHidden(true);
        for (int i = 0; i < 4; i++) host.RunFrame();
        Assert.Equal(view, video.GetBoundingClientRect());
        Assert.True(Sample(underTray).R > .85f);
        Assert.False(slot.IsInclusiveAncestorOf(host.Pipeline.HitTest(underTray)));

        // Keyboard focus reveals the retained controls; no pointer movement is required.
        Assert.True(host.Root.FocusManager.Focus(root, FocusOrigin.Keyboard));
        for (int i = 0; i < 4; i++) host.RunFrame();
        Assert.Equal(view, video.GetBoundingClientRect());
        Assert.Equal(panel, slot.GetBoundingClientRect());
        Assert.True(tray.IsInclusiveAncestorOf(host.Pipeline.HitTest(underTray)));
        if (!overflow)
        {
            Assert.Equal(0, slot.ScrollController.MaxOffset.Y);
            return;
        }

        Assert.True(slot.ScrollController.MaxOffset.Y > 0);
        slot.ScrollController.JumpTo(0, slot.ScrollController.MaxOffset.Y);
        host.RunFrame();
        Assert.True(slot.ScrollController.OffsetY > 0);
        Assert.Equal(view, video.GetBoundingClientRect());
        Assert.Equal(panel, slot.GetBoundingClientRect());
    }

    [Fact]
    public void FullWindowKeepsOverlayInsideTheVideoAndAllowsEscapeFromAControl()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(520, 300) });
        using var renderer = new SoftwareRenderBackend();
        using var host = new UIHost(window, renderer, new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        var changes = new List<bool>();
        var media = new MediaPlayerElement
        {
            Height = 170, AreTransportControlsEnabled = true,
            IsFullWindowChanged = changes.Add,
        };
        host.Mount(media);
        Frames();
        var root = Assert.Single(host.Root.RootElement.Children);
        var video = Assert.Single(root.Children, e => e.ClassName.Contains("fl-media-video-surface", StringComparison.Ordinal));
        var frame = Assert.Single(root.Children, e => e.ClassName == "fl-media-video-frame");
        var slot = Assert.Single(root.Children, e => e.ClassName == "fl-transport-slot");
        Assert.Equal(170, video.GetBoundingClientRect().Height);
        Assert.True(host.Root.FocusManager.Focus(root, FocusOrigin.Keyboard));
        Key(PhysicalKey.KeyF, "f");
        Assert.Equal(300, video.GetBoundingClientRect().Height);
        Assert.Equal(video.GetBoundingClientRect(), frame.GetBoundingClientRect());
        Assert.Equal(video.GetBoundingClientRect().Bottom, slot.GetBoundingClientRect().Bottom);
        Assert.True(slot.GetBoundingClientRect().Top < video.GetBoundingClientRect().Bottom);
        var volume = Assert.Single(Walk(slot), e => e.GetAttribute("aria-label") == "\u97F3\u91CF");
        Assert.True(host.Root.FocusManager.Focus(volume, FocusOrigin.Keyboard));
        Assert.Same(volume, host.Root.FocusManager.FocusedElement);
        Key(PhysicalKey.Escape, "Escape");
        Assert.Equal(new[] { true, false }, changes);
        Assert.Equal(170, video.GetBoundingClientRect().Height);

        void Frames() { for (int i = 0; i < 5; i++) host.RunFrame(); }
        void Key(PhysicalKey key, string name)
        {
            host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, KeyModifiers.None,
                false, 0, TimeSpan.Zero, name));
            host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, KeyModifiers.None,
                false, 0, TimeSpan.Zero, name));
            Frames();
        }
    }

    [Fact]
    public void ExplicitNativeBackendRetainsItsDockedAirspaceFallback()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(420, 260) });
        using var renderer = new SoftwareRenderBackend();
        using var host = new UIHost(window, renderer, new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        var backend = new HeadlessMediaBackend();
        host.Mount(new MediaPlayerElement { Height = 260, Backend = backend, AreTransportControlsEnabled = true });
        for (int i = 0; i < 5; i++) host.RunFrame();
        var root = Assert.Single(host.Root.RootElement.Children);
        var slot = Assert.Single(root.Children, e => e.ClassName == "fl-transport-slot");
        var video = Assert.Single(root.Children, e => e.ClassName.Contains("fl-media-video-surface", StringComparison.Ordinal));
        Assert.DoesNotContain(root.Children, e => e.ClassName == "fl-media-video-frame");
        Assert.True(video.GetBoundingClientRect().Bottom <= slot.GetBoundingClientRect().Top + 1);
    }

    static IEnumerable<Element> Walk(Element element)
    {
        yield return element;
        foreach (var child in element.Children)
            foreach (var item in Walk(child))
                yield return item;
    }
}