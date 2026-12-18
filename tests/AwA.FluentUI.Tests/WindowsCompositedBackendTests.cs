using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using AwA.FluentUI.WindowsMedia;
using AwAUI.Graphics;
using AwAUI.Media;
using AwAUI.Platform;
using AwAUI.Threading;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class WindowsCompositedBackendTests
{
    [Fact]
    public async Task ReplacedAndDisposedPlayersRejectQueuedFramesAndNativeUriRemainsExplicit()
    {
        var dispatcher = new Pump();
        var fallback = new NativeFallback();
        var callbacks = new List<Func<DecodedVideoFrame, CancellationToken, ValueTask>>();
        var decoders = new List<FakeTransport>();
        var strokes = new List<byte>();
        using var player = new WindowsCompositedMediaBackend.Player(fallback, dispatcher, frame =>
        {
            if (frame is null) return;
            using (frame) strokes.Add(frame.GetRow(0)[0]);
        }, null, new MediaCreationOptions(), new Events(),
        (_, send) =>
        {
            callbacks.Add(send);
            var decoder = new FakeTransport();
            decoders.Add(decoder);
            return decoder;
        });
        player.SetMuted(true);
        player.SetVolume(0);
        player.Open(MediaSource.FromFile("first.mp4"));
        dispatcher.ForceQueue = true;
        var first = callbacks[0](Frame(11), CancellationToken.None).AsTask();
        dispatcher.ForceQueue = false;
        player.Open(MediaSource.FromFile("second.mp4"));
        dispatcher.Drain();
        Assert.True(first.IsCompletedSuccessfully);
        Assert.Empty(strokes);
        Assert.True(decoders[0].Disposed);
        Assert.True(decoders[1].Muted);
        Assert.Equal(0, decoders[1].Volume);

        await callbacks[1](Frame(22), CancellationToken.None);
        Assert.Equal(new byte[] { 22 }, strokes);
        player.SetPlaybackRate(1.5);
        player.SetLooping(true);
        Assert.Equal(1.5, decoders[1].Rate);
        Assert.True(decoders[1].Loop);
        Assert.Equal(0, fallback.Calls);

        player.Open(MediaSource.FromUri(new Uri("https://example.invalid/source.m3u8")));
        Assert.Equal(1, fallback.Calls);
        Assert.True(decoders[1].Disposed);
        await callbacks[1](Frame(33), CancellationToken.None);
        Assert.Equal(new byte[] { 22 }, strokes);

        player.Open(MediaSource.FromFile("third.mp4"));
        dispatcher.ForceQueue = true;
        var last = callbacks[2](Frame(44), CancellationToken.None).AsTask();
        dispatcher.ForceQueue = false;
        player.Dispose();
        dispatcher.Drain();
        Assert.True(last.IsCompletedSuccessfully);
        Assert.Equal(new byte[] { 22 }, strokes);
    }

    [Fact]
    public async Task PinnedWindowsFixtureCompositesActualDecodedFramesAtAnExplicitRateWhileMuted()
    {
        var path = Environment.GetEnvironmentVariable("AWA_COMPOSITED_MEDIA_TEST_FILE");
        if (!OperatingSystem.IsWindows() || string.IsNullOrEmpty(path)) return;
        using (var file = File.OpenRead(path))
            Assert.Equal("E11F335F56D6DF371F10DFDBADA6BB55BBEB80324F0800096C2F4BAE439BDDFD", Convert.ToHexString(SHA256.HashData(file)));
        var dispatcher = new Pump();
        var fallback = new NativeFallback();
        var events = new Events();
        int frames = 0;
        var backend = new WindowsCompositedMediaBackend(fallback, dispatcher, frame =>
        {
            if (frame is null) return;
            using (frame)
            {
                Assert.True(frame.Width > 0 && frame.Height > 0);
                Assert.Equal(PixelFormat.Bgra8888, frame.Format);
                frames++;
            }
        });
        using var player = await backend.CreatePlayerAsync(MediaKind.Video, null, new MediaCreationOptions(), events, CancellationToken.None);
        player.SetMuted(true);
        player.SetVolume(0);
        player.SetPlaybackRate(1.5);
        player.SetLooping(true);
        player.Open(MediaSource.FromFile(path));
        dispatcher.Until(() => events.State == MediaPlaybackState.Ready || fallback.Calls > 0);
        Assert.Equal(0, fallback.Calls);
        Assert.True(player.NativeHandle.IsEmpty);
        player.Play();
        dispatcher.Until(() => frames >= 3 && events.Position > TimeSpan.FromMilliseconds(300) || fallback.Calls > 0);
        Assert.Equal(0, fallback.Calls);
        player.Pause();
        Assert.Equal(MediaPlaybackState.Paused, events.State);
        player.Seek(TimeSpan.FromSeconds(2));
        dispatcher.Until(() => events.Position >= TimeSpan.FromSeconds(1.8) || fallback.Calls > 0);
        Assert.Equal(0, fallback.Calls);
        using var image = await player.CaptureSnapshotAsync(CancellationToken.None);
        Assert.NotNull(image);
        player.Stop();
        Assert.Equal(MediaPlaybackState.Stopped, events.State);
    }

    private static DecodedVideoFrame Frame(byte blue) => new(1, 1, TimeSpan.Zero, [blue, 0, 0, 255]);

    private sealed class Pump : IDispatcher
    {
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ConcurrentQueue<Action> _queue = new();
        public bool ForceQueue { get; set; }
        public bool CheckAccess() => !ForceQueue && Environment.CurrentManagedThreadId == _thread;
        public void Post(Action action) => _queue.Enqueue(action);
        public void Drain()
        {
            while (_queue.TryDequeue(out var callback)) callback();
        }
        public void Until(Func<bool> done)
        {
            var deadline = Stopwatch.StartNew();
            while (!done() && deadline.Elapsed < TimeSpan.FromSeconds(12))
            {
                Drain();
                Thread.Sleep(8);
            }
            Drain();
            Assert.True(done(), "The muted fixture did not deliver the expected playback state.");
        }
    }

    private sealed class FakeTransport : WindowsCompositedMediaBackend.ITransport
    {
        private readonly TaskCompletionSource _ready = new();
        private readonly TaskCompletionSource _done = new();
        public Task Ready => _ready.Task;
        public Task Completion => _done.Task;
        public TimeSpan? Duration => TimeSpan.FromMinutes(1);
        public TimeSpan? Position => TimeSpan.Zero;
        public bool HasVideo => true;
        public bool HasEnded => false;
        public bool Muted { get; private set; }
        public bool Disposed { get; private set; }
        public double Volume { get; private set; }
        public double Rate { get; private set; }
        public bool Loop { get; private set; }
        public void Play() { }
        public void Pause() { }
        public void Seek(TimeSpan at) { }
        public void SetMuted(bool value) => Muted = value;
        public void SetVolume(double value) => Volume = value;
        public void SetPlaybackRate(double value) => Rate = value;
        public void SetLooping(bool value) => Loop = value;
        public ValueTask DisposeAsync()
        {
            Disposed = true;
            _done.TrySetResult();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class NativeFallback : MediaBackend
    {
        public int Calls { get; private set; }
        public override string Name => "Fake only, no native output";
        public override MediaCapabilities Capabilities => MediaCapabilities.Video;
        public override Task<MediaPlayerInstance> CreatePlayerAsync(MediaKind kind, WindowImpl? hostWindow,
            MediaCreationOptions options, IMediaPlayerEvents events, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult<MediaPlayerInstance>(new NativePlayer(events));
        }
    }

    private sealed class NativePlayer(IMediaPlayerEvents events) : MediaPlayerInstance
    {
        public override void Open(MediaSource source) => events.OnStateChanged(MediaPlaybackState.Ready);
        public override void Play() { }
        public override void Pause() { }
        public override void Stop() { }
        public override void Seek(TimeSpan position) { }
        public override void SetVolume(double volume) { }
        public override void SetMuted(bool muted) { }
        public override void SetPlaybackRate(double rate) { }
        public override void SetLooping(bool looping) { }
        public override void Dispose() { }
    }

    private sealed class Events : IMediaPlayerEvents
    {
        public MediaPlaybackState State { get; private set; }
        public TimeSpan Position { get; private set; }
        public void OnStateChanged(MediaPlaybackState state) => State = state;
        public void OnPositionChanged(TimeSpan position, TimeSpan duration) => Position = position;
        public void OnDurationChanged(TimeSpan duration) { }
        public void OnBufferingChanged(bool isBuffering, double progress) { }
        public void OnVideoSizeChanged(MediaVideoSize size) { }
        public void OnTracksChanged(IReadOnlyList<MediaTrack> tracks) { }
        public void OnCompleted() { }
        public void OnError(MediaErrorCode code, string message, Exception? exception = null) => State = MediaPlaybackState.Error;
    }
}
