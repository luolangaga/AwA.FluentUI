using AwAUI;
using AwA.FluentUI.WindowsMedia;
using AwAUI.Graphics;
using AwAUI.Media;
using AwAUI.Platform;
using AwAUI.Threading;

namespace AwA.FluentUI;

/// <summary>Full-window local video frames without a child HWND. Other sources retain their platform backend.</summary>
internal sealed class WindowsCompositedMediaBackend(MediaBackend fallback, IDispatcher dispatcher, Action<Bitmap?> onFrame) : MediaBackend
{
    private long _sinkGeneration;

    public override string Name => "Windows Media Engine composited video / " + fallback.Name;
    public override MediaCapabilities Capabilities => fallback.Capabilities;
    public override MediaPresentationMode PresentationMode => MediaPresentationMode.HeadlessOrSoftware;

    public override Task<MediaPlayerInstance> CreatePlayerAsync(MediaKind kind, WindowImpl? hostWindow,
        MediaCreationOptions options, IMediaPlayerEvents events, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (kind != MediaKind.Video || !OperatingSystem.IsWindows())
            return fallback.CreatePlayerAsync(kind, hostWindow, options, events, ct);
        var generation = Interlocked.Increment(ref _sinkGeneration);
        return Task.FromResult<MediaPlayerInstance>(new Player(fallback, dispatcher, frame =>
        {
            if (generation == Interlocked.Read(ref _sinkGeneration)) onFrame(frame);
            else frame?.Dispose();
        }, hostWindow, options, events,
            static (path, send) => OperatingSystem.IsWindows() ? new Engine(path, send) :
                throw new PlatformNotSupportedException()));
    }

    internal interface ITransport : IAsyncDisposable
    {
        Task Ready { get; }
        Task Completion { get; }
        TimeSpan? Duration { get; }
        TimeSpan? Position { get; }
        bool HasVideo { get; }
        bool HasEnded { get; }
        void Play();
        void Pause();
        void Seek(TimeSpan at);
        void SetMuted(bool value);
        void SetVolume(double value);
        void SetPlaybackRate(double value);
        void SetLooping(bool value);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private sealed class Engine(string path, Func<DecodedVideoFrame, CancellationToken, ValueTask> send) : ITransport
    {
        private readonly WindowsMediaEnginePlayback _engine = new(path, send);
        public Task Ready => _engine.Ready;
        public Task Completion => _engine.Completion;
        public TimeSpan? Duration => _engine.Duration;
        public TimeSpan? Position => _engine.Position;
        public bool HasVideo => _engine.HasVideo;
        public bool HasEnded => _engine.HasEnded;
        public void Play() => _engine.Play();
        public void Pause() => _engine.Pause();
        public void Seek(TimeSpan at) => _engine.Seek(at);
        public void SetMuted(bool value) => _engine.SetMuted(value);
        public void SetVolume(double value) => _engine.SetVolume(value);
        public void SetPlaybackRate(double value) => _engine.SetPlaybackRate(value);
        public void SetLooping(bool value) => _engine.SetLooping(value);
        public ValueTask DisposeAsync() => _engine.DisposeAsync();
    }

    internal sealed class Player(MediaBackend fallback, IDispatcher dispatcher, Action<Bitmap?> onFrame,
        WindowImpl? window, MediaCreationOptions options, IMediaPlayerEvents events,
        Func<string, Func<DecodedVideoFrame, CancellationToken, ValueTask>, ITransport> openLocal) : MediaPlayerInstance
    {
        private readonly IMediaPlayerEvents _events = events;
        private MediaPlayerInstance? _native;
        private ITransport? _engine;
        private CancellationTokenSource? _epoch;
        private DecodedVideoFrame? _latest;
        private TimeSpan? _pendingSeek;
        private TimeSpan _duration;
        private MediaVideoSize _size;
        private bool _ready, _playing, _muted, _loop, _disposed, _stopped;
        private double _volume = 1, _rate = 1;
        private VideoStretch _stretch;
        private long _generation;

        public override NativeViewHandle NativeHandle => _native?.NativeHandle ?? NativeViewHandle.Empty;

        public override void Open(MediaSource source)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _playing = _stopped = false;
            Start(source, false, null);
        }

        private void Start(MediaSource source, bool forceFallback, TimeSpan? startAt)
        {
            ResetTransport();
            var generation = _generation;
            var epoch = _epoch = new CancellationTokenSource();
            var token = epoch.Token;
            _pendingSeek = startAt;
            _duration = TimeSpan.Zero;
            _size = default;
            onFrame(null);
            if (!Current(generation, token)) return;
            _events.OnStateChanged(MediaPlaybackState.Opening);
            if (!Current(generation, token)) return;

            if (forceFallback || source.FilePath is not { Length: > 0 } path || source.Headers.Count != 0 ||
                source.Kind == MediaSourceKind.Stream)
            {
                _ = OpenNative(source, generation, token);
                return;
            }

            try
            {
                var transport = _engine = openLocal(path, (frame, frameToken) => Send(frame, generation, token, frameToken));
                transport.SetMuted(_muted);
                transport.SetVolume(_volume);
                transport.SetPlaybackRate(_rate);
                transport.SetLooping(_loop);
                _ = ObserveEngine(transport, source, generation, token);
            }
            catch
            {
                if (Current(generation, token)) Start(source, true, startAt);
            }
        }

        private async Task OpenNative(MediaSource source, long generation, CancellationToken token)
        {
            MediaPlayerInstance? native = null;
            try
            {
                native = await fallback.CreatePlayerAsync(MediaKind.Video, window, options,
                    new NativeEvents(this, generation, token), token).ConfigureAwait(false);
                if (native is not { } player) throw new InvalidOperationException("No native media player returned.");
                await OnUi(() =>
                {
                    if (!Current(generation, token)) { player.Dispose(); return; }
                    _native = player;
                    player.SetMuted(_muted);
                    player.SetVolume(_volume);
                    player.SetPlaybackRate(_rate);
                    player.SetLooping(_loop);
                    player.SetVideoStretch(_stretch);
                    // Signal a renderer invalidation after the handle first exists,
                    // even if the previous filtered state was already Opening.
                    onFrame(null);
                    player.Open(source);
                }).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception error)
            {
                await OnUi(() =>
                {
                    if (!Current(generation, token)) return;
                    if (ReferenceEquals(_native, native)) _native = null;
                    native?.Dispose();
                    onFrame(null);
                    _events.OnError(MediaErrorCode.DecodeError, error.Message, error);
                }).ConfigureAwait(false);
            }
        }

        private async Task ObserveEngine(ITransport engine, MediaSource source, long generation, CancellationToken token)
        {
            try
            {
                await engine.Ready.WaitAsync(token).ConfigureAwait(false);
                if (!engine.HasVideo) throw new NotSupportedException("No compositable video track.");
                await OnUi(() =>
                {
                    if (!Current(generation, token)) return;
                    _duration = engine.Duration ?? TimeSpan.Zero;
                    _ready = true;
                    _events.OnDurationChanged(_duration);
                    if (!Current(generation, token)) return;
                    FlushPending();
                    if (Current(generation, token)) _events.OnStateChanged(_stopped ? MediaPlaybackState.Stopped :
                        _playing ? MediaPlaybackState.Playing : MediaPlaybackState.Ready);
                }).ConfigureAwait(false);
                while (!token.IsCancellationRequested)
                {
                    await Task.WhenAny(engine.Completion, Task.Delay(100, token)).ConfigureAwait(false);
                    if (engine.Completion.IsCompleted)
                    {
                        await engine.Completion.ConfigureAwait(false);
                        return;
                    }
                    if (token.IsCancellationRequested) break;
                    await OnUi(() =>
                    {
                        if (!Current(generation, token)) return;
                        if (engine.Position is { } position)
                            _events.OnPositionChanged(position, _duration);
                        if (Current(generation, token) && engine.HasEnded && _playing)
                        {
                            if (_loop) { engine.Seek(TimeSpan.Zero); engine.Play(); }
                            else { _playing = false; _events.OnCompleted(); }
                        }
                    }).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch
            {
                await OnUi(() =>
                {
                    if (Current(generation, token))
                        Start(source, true, engine.Position ?? _pendingSeek);
                }).ConfigureAwait(false);
            }
        }

        private ValueTask Send(DecodedVideoFrame frame, long generation, CancellationToken epoch, CancellationToken delivery) =>
            new(OnUi(() =>
            {
                if (!Current(generation, epoch) || delivery.IsCancellationRequested) return;
                using var pending = new BitmapTransfer(Copy(frame));
                if (!Current(generation, epoch) || delivery.IsCancellationRequested) return;
                _latest = frame;
                var size = new MediaVideoSize(frame.Width, frame.Height);
                if (!size.Equals(_size))
                {
                    _size = size;
                    _events.OnVideoSizeChanged(size);
                }
                if (Current(generation, epoch) && !delivery.IsCancellationRequested)
                    onFrame(pending.Take());
            }));

        private static Bitmap Copy(DecodedVideoFrame frame)
        {
            var bitmap = new Bitmap(new PixelSize(frame.Width, frame.Height), PixelFormat.Bgra8888);
            try
            {
                for (int y = 0; y < frame.Height; y++)
                    frame.Pixels.AsSpan(y * frame.Stride, frame.Stride).CopyTo(bitmap.GetRow(y));
                return bitmap;
            }
            catch { bitmap.Dispose(); throw; }
        }

        private bool Current(long generation, CancellationToken token) =>
            !_disposed && generation == _generation && !token.IsCancellationRequested;

        private Task OnUi(Action action)
        {
            if (dispatcher.CheckAccess()) { action(); return Task.CompletedTask; }
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            dispatcher.Post(() =>
            {
                try { action(); completion.TrySetResult(); }
                catch (Exception error) { completion.TrySetException(error); }
            });
            return completion.Task;
        }

        private void ResetTransport()
        {
            _generation++;
            _epoch?.Cancel();
            _epoch?.Dispose();
            _epoch = null;
            var native = _native;
            _native = null;
            native?.Dispose();
            var engine = _engine;
            _engine = null;
            if (engine is not null) _ = DisposeEngine(engine);
            _ready = false;
            _latest = null;
        }

        private static async Task DisposeEngine(ITransport engine)
        {
            try { await engine.DisposeAsync().ConfigureAwait(false); }
            catch { /* Worker faults are consumed by its own generation observer. */ }
        }

        private void FlushPending()
        {
            if (_pendingSeek is { } at)
            {
                _pendingSeek = null;
                if (_native is { } native) native.Seek(at);
                else _engine?.Seek(at);
            }
            if (_stopped) _native?.Stop();
            else if (_playing)
            {
                _native?.Play();
                _engine?.Play();
            }
        }

        public override void Play()
        {
            _playing = true;
            _stopped = false;
            if (!_ready) return;
            if (_native is { } native) native.Play();
            else if (_engine is { } engine) { engine.Play(); _events.OnStateChanged(MediaPlaybackState.Playing); }
        }

        public override void Pause()
        {
            _playing = _stopped = false;
            if (!_ready) return;
            if (_native is { } native) native.Pause();
            else if (_engine is { } engine) { engine.Pause(); _events.OnStateChanged(MediaPlaybackState.Paused); }
        }

        public override void Stop()
        {
            _playing = false;
            _stopped = true;
            if (_native is { } native) { native.Stop(); return; }
            _engine?.Pause();
            Seek(TimeSpan.Zero);
            _events.OnStateChanged(MediaPlaybackState.Stopped);
        }

        public override void Seek(TimeSpan position)
        {
            if (!_ready) { _pendingSeek = position; return; }
            if (_native is { } native) native.Seek(position);
            else _engine?.Seek(position < TimeSpan.Zero ? TimeSpan.Zero : position);
        }

        public override void SetMuted(bool value) { _muted = value; _native?.SetMuted(value); _engine?.SetMuted(value); }
        public override void SetVolume(double value) { _volume = value; _native?.SetVolume(value); _engine?.SetVolume(value); }
        public override void SetLooping(bool value) { _loop = value; _native?.SetLooping(value); _engine?.SetLooping(value); }
        public override void SetVideoStretch(VideoStretch value) { _stretch = value; _native?.SetVideoStretch(value); }
        public override void SelectTrack(MediaTrack track) => _native?.SelectTrack(track);
        public override void SetPlaybackRate(double value)
        {
            _rate = value;
            if (_native is { } native) native.SetPlaybackRate(value);
            else _engine?.SetPlaybackRate(value);
        }

        public override Task<Bitmap?> CaptureSnapshotAsync(CancellationToken ct)
        {
            if (_native is { } native) return native.CaptureSnapshotAsync(ct);
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(_latest is { } frame ? Copy(frame) : null);
        }

        public override void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            ResetTransport();
            onFrame(null);
        }

        private sealed class BitmapTransfer(Bitmap bitmap) : IDisposable
        {
            private Bitmap? _value = bitmap;
            public Bitmap Take() { var value = _value!; _value = null; return value; }
            public void Dispose() => _value?.Dispose();
        }

        private sealed class NativeEvents(Player owner, long generation, CancellationToken token) : IMediaPlayerEvents
        {
            private void Emit(Action action) => _ = owner.OnUi(() =>
            {
                if (owner.Current(generation, token)) action();
            });
            public void OnStateChanged(MediaPlaybackState state) => Emit(() =>
            {
                if (state == MediaPlaybackState.Ready)
                {
                    owner._ready = true;
                    owner.FlushPending();
                }
                if (owner.Current(generation, token)) owner._events.OnStateChanged(state);
            });
            public void OnPositionChanged(TimeSpan position, TimeSpan duration) => Emit(() => owner._events.OnPositionChanged(position, duration));
            public void OnDurationChanged(TimeSpan duration) => Emit(() => owner._events.OnDurationChanged(duration));
            public void OnBufferingChanged(bool isBuffering, double progress) => Emit(() => owner._events.OnBufferingChanged(isBuffering, progress));
            public void OnVideoSizeChanged(MediaVideoSize size) => Emit(() => owner._events.OnVideoSizeChanged(size));
            public void OnTracksChanged(IReadOnlyList<MediaTrack> tracks) => Emit(() => owner._events.OnTracksChanged(tracks));
            public void OnCompleted() => Emit(() => owner._events.OnCompleted());
            public void OnError(MediaErrorCode code, string message, Exception? exception = null) =>
                Emit(() => owner._events.OnError(code, message, exception));
        }
    }
}
