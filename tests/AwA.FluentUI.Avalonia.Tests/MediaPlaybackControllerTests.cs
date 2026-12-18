using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeBorder = global::Avalonia.Controls.Border;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class MediaPlaybackControllerTests
{
    [AvaloniaFact]
    public void ControllerDispatchesOneCoherentSnapshotAndSuppressesStaleWorkerCallbacksAfterReplacement()
    {
        var old = new FakeBackend(Ready(70));
        var next = new FakeBackend(Ready(30));
        var controller = new MediaPlaybackController(old, ownsBackend: true);
        var changes = new List<MediaPlaybackSnapshot>();
        var failed = new List<string?>();
        int ended = 0;
        controller.PlaybackChanged += (_, e) => changes.Add(e.Current);
        controller.MediaFailed += (_, e) => failed.Add(e.Current.ErrorMessage);
        controller.MediaEnded += (_, _) => ended++;

        Assert.True(controller.Play());
        Assert.True(controller.Pause());
        Assert.True(controller.Seek(TimeSpan.FromMinutes(10)));
        Assert.Equal(new[] { "Play", "Pause", "Seek:70" }, old.Actions);
        Assert.Equal(TimeSpan.FromSeconds(70), controller.Snapshot.Position);

        // The worker only posts to the UI dispatcher; it neither invokes tests nor starts playback.
        bool workerWasUi = true;
        var worker = new Thread(() =>
        {
            workerWasUi = Dispatcher.UIThread.CheckAccess();
            old.Update(old.Snapshot with { State = MediaPlaybackState.Ended });
        });
        worker.Start();
        Assert.True(worker.Join(TimeSpan.FromSeconds(3)));
        Assert.False(workerWasUi);
        Assert.Equal(0, ended);
        controller.SetBackend(next);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, old.Subscribers);
        Assert.Equal(1, old.Disposals);
        Assert.Equal(1, next.Subscribers);
        Assert.Equal(0, ended);
        Assert.Equal(TimeSpan.FromSeconds(30), controller.Snapshot.Duration);

        next.Update(next.Snapshot with { State = MediaPlaybackState.Ended });
        next.Update(next.Snapshot with { Position = TimeSpan.FromSeconds(30) });
        Assert.Equal(1, ended);
        next.ThrowOnPlay = true;
        Assert.False(controller.Play());
        Assert.Equal("broken test backend", Assert.Single(failed));
        Assert.Equal(MediaPlaybackState.Error, controller.Snapshot.State);
        Assert.Contains(changes, x => x.State == MediaPlaybackState.Paused);
        controller.Dispose();
        controller.Dispose();
        Assert.Equal(MediaPlaybackState.Disposed, controller.Snapshot.State);
        Assert.Equal(0, next.Subscribers);
        Assert.Equal(0, next.Disposals);
        Assert.False(controller.Seek(TimeSpan.Zero));
    }

    [AvaloniaFact]
    public void DefaultTransportOperatesNativeControlsAndCustomControlsAlwaysWin()
    {
        var backend = new FakeBackend(Ready(70));
        using var controller = new MediaPlaybackController(backend);
        var presenter = new VideoFramePresenter();
        var player = new MediaPlayerElement(presenter)
        {
            Controller = controller, AreTransportControlsEnabled = true,
        };
        var window = Show(player);
        try
        {
            Assert.Same(presenter, player.Presenter);
            Assert.Empty(player.GetVisualDescendants().OfType<MediaTransportControls>());
            player.UseDefaultTransportControls = true;
            Flush(window);
            var transport = Assert.Single(player.GetVisualDescendants().OfType<MediaTransportControls>());
            var play = Part<NativeButton>(transport, "PART_PlayPause");
            var stop = Part<NativeButton>(transport, "PART_Stop");
            var slider = Part<Slider>(transport, "PART_Seek");
            Assert.Equal(Text("Play", "\u64ad\u653e"), AutomationProperties.GetName(play));
            Assert.False(stop.IsEnabled);
            Click(window, play);
            Assert.Equal(Text("Pause", "\u6682\u505c"), AutomationProperties.GetName(play));
            Assert.True(stop.IsEnabled);
            Click(window, play);
            Assert.Equal(Text("Play", "\u64ad\u653e"), AutomationProperties.GetName(play));
            Assert.Same(controller, transport.Controller);

            backend.Update(backend.Snapshot with { Position = TimeSpan.FromSeconds(4) });
            Assert.Equal(4, slider.Value);
            Assert.DoesNotContain(backend.Actions, action => action.StartsWith("Seek", StringComparison.Ordinal));
            Assert.True(slider.Focus(NavigationMethod.Tab));
            window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
            Flush(window);
            Assert.Equal("Seek:5", backend.Actions[^1]);
            Click(window, stop);
            Assert.Equal("Stop", backend.Actions[^1]);
            Assert.False(stop.IsEnabled);

            var custom = new NativeButton { Content = "Custom" };
            player.TransportControls = custom;
            Flush(window);
            Assert.Contains(custom, player.GetVisualDescendants());
            Assert.Empty(player.GetVisualDescendants().OfType<MediaTransportControls>());
            Assert.Null(transport.Controller);
            backend.Update(backend.Snapshot with { State = MediaPlaybackState.Error, ErrorMessage = "fixture failure" });
            Assert.Equal("--:--", Part<TextBlock>(transport, "PART_Duration").Text);
            player.TransportControls = null;
            Flush(window);
            Assert.Equal("fixture failure", Part<TextBlock>(transport, "PART_MediaError").Text);
            Assert.False(play.IsEnabled);
            player.AreTransportControlsEnabled = false;
            Flush(window);
            Assert.Null(transport.Controller);
            Assert.Empty(player.GetVisualDescendants().OfType<MediaTransportControls>());
            var surface = Part<NativeBorder>(player, "PART_VideoSurface");
            Assert.Equal(player.Bounds.Height, surface.Bounds.Height);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void StandaloneTransportDetachesAndReloadsLatestSnapshotWithoutOwningController()
    {
        var first = new FakeBackend(Ready(20));
        var second = new FakeBackend(Ready(40));
        using var firstController = new MediaPlaybackController(first);
        using var secondController = new MediaPlaybackController(second);
        var control = new MediaTransportControls { Controller = firstController };
        var window = Show(control);
        try
        {
            var slider = Part<Slider>(control, "PART_Seek");
            Assert.Equal(20, slider.Maximum);
            window.Content = null;
            Flush(window);
            first.Update(first.Snapshot with { Duration = TimeSpan.FromSeconds(26) });
            Assert.Equal(20, slider.Maximum);
            window.Content = control;
            Flush(window);
            Assert.Equal(26, slider.Maximum);
            control.Controller = secondController;
            first.Update(first.Snapshot with { Duration = TimeSpan.FromSeconds(50) });
            Assert.Equal(40, slider.Maximum);
            secondController.Dispose();
            Assert.False(slider.IsEnabled);
            Assert.Equal(0, second.Subscribers);
            Assert.Equal(0, first.Disposals + second.Disposals);
        }
        finally { window.Close(); }
    }

    private static string Text(string english, string chinese) =>
        System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? chinese : english;

    private static MediaPlaybackSnapshot Ready(int seconds) =>
        new(MediaPlaybackState.Ready, TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

    private static T Part<T>(Control owner, string name) where T : Control =>
        Assert.Single(owner.GetVisualDescendants().OfType<T>(), p => p.Name == name);

    private static Window Show(Control control)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window { Width = 460, Height = 330, Content = control };
        window.Show(); Flush(window);
        return window;
    }

    private static void Click(Window window, Control target)
    {
        var point = Assert.IsType<Point>(target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window));
        window.MouseMove(point, RawInputModifiers.None);
        window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
        Flush(window);
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private sealed class FakeBackend(MediaPlaybackSnapshot snapshot) : IMediaPlaybackBackend
    {
        private EventHandler? _changed;
        public MediaPlaybackSnapshot Snapshot { get; private set; } = snapshot;
        public List<string> Actions { get; } = [];
        public int Subscribers => _changed?.GetInvocationList().Length ?? 0;
        public int Disposals { get; private set; }
        public bool ThrowOnPlay { get; set; }

        public event EventHandler? PlaybackChanged { add => _changed += value; remove => _changed -= value; }

        public void Update(MediaPlaybackSnapshot next)
        {
            Snapshot = next;
            _changed?.Invoke(this, EventArgs.Empty);
        }

        public void Play()
        {
            if (ThrowOnPlay) throw new InvalidOperationException("broken test backend");
            Actions.Add("Play");
            Update(Snapshot with { State = MediaPlaybackState.Playing });
        }

        public void Pause()
        {
            Actions.Add("Pause");
            Update(Snapshot with { State = MediaPlaybackState.Paused });
        }

        public void Stop()
        {
            Actions.Add("Stop");
            Update(Snapshot with { State = MediaPlaybackState.Stopped, Position = TimeSpan.Zero });
        }

        public void Seek(TimeSpan time)
        {
            Actions.Add("Seek:" + time.TotalSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Update(Snapshot with { Position = time });
        }

        public void Dispose() => Disposals++;
    }
}
