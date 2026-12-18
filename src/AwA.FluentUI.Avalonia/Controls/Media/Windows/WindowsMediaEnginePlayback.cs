using System.Diagnostics;
using System.Runtime.Versioning;

#if AWA_ORIGINAL_MEDIA
namespace AwA.FluentUI.WindowsMedia;
#else
namespace AwA.FluentUI.Avalonia;
#endif

/// <summary>
/// Windows audio/video playback from one system Media Engine and one shared media clock.
/// The renderer is supplied by the caller. Playback is muted until explicitly unmuted.
/// </summary>
[SupportedOSPlatform("windows")]
#if AWA_ORIGINAL_MEDIA
internal sealed class WindowsMediaEnginePlayback : IAsyncDisposable
#else
public sealed class WindowsMediaEnginePlayback : IAsyncDisposable
#endif
{
    private readonly object _gate = new();
    private readonly string _path;
    private readonly Func<DecodedVideoFrame, CancellationToken, ValueTask> _presentFrame;
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TimeSpan? _duration, _position;
    private TimeSpan _seekTarget;
    private bool _playing, _ended, _stopping, _hasAudio, _hasVideo, _muted = true;
    private double _volume = 1, _rate = 1;
    private bool _loop;
    private long _playVersion, _seekVersion, _mixVersion, _frameVersion;
    private Delivery? _delivery;

    /// <summary>
    /// Opens on a dedicated MTA thread, initially paused and muted. There is at most one
    /// asynchronous frame callback in flight. The callback must return promptly and check
    /// its token immediately before applying a frame to the UI.
    /// </summary>
    public WindowsMediaEnginePlayback(string path, Func<DecodedVideoFrame, CancellationToken, ValueTask> presentFrame)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Media Engine is available only on Windows.");
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(presentFrame);
        _path = Path.GetFullPath(path);
        _presentFrame = presentFrame;
        var thread = new Thread(Work) { IsBackground = true, Name = "AwA Media Engine playback" };
        thread.SetApartmentState(ApartmentState.MTA);
        thread.Start();
    }

    public Task Ready => _ready.Task;
    public Task Completion => _completion.Task;
    public TimeSpan? Duration { get { lock (_gate) return _duration; } }
    /// <summary>The last observed position of the shared native playback clock.</summary>
    public TimeSpan? Position { get { lock (_gate) return _position; } }
    public bool HasAudio { get { lock (_gate) return _hasAudio; } }
    public bool HasVideo { get { lock (_gate) return _hasVideo; } }
    public bool IsPlaying { get { lock (_gate) return _playing; } }
    public bool HasEnded { get { lock (_gate) return _ended; } }
    public bool IsMuted { get { lock (_gate) return _muted; } set => SetMuted(value); }
    /// <summary>Player volume (0–1). Setting it does not unmute or change system volume.</summary>
    public double Volume { get { lock (_gate) return _volume; } set => SetVolume(value); }

    public void Play()
    {
        lock (_gate)
        {
            ThrowIfStopped();
            if (_playing)
                return;
            if (_ended)
                RequestSeek(TimeSpan.Zero);
            _playing = true;
            _playVersion++;
            Monitor.PulseAll(_gate);
        }
    }

    public void Pause()
    {
        lock (_gate)
        {
            ThrowIfStopped();
            if (!_playing)
                return;
            _playing = false;
            _playVersion++;
            InvalidateFrame();
            Monitor.PulseAll(_gate);
        }
    }

    public void Seek(TimeSpan position)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(position, TimeSpan.Zero);
        lock (_gate)
        {
            ThrowIfStopped();
            RequestSeek(position);
            Monitor.PulseAll(_gate);
        }
    }

    public void SetMuted(bool muted)
    {
        lock (_gate)
        {
            ThrowIfStopped();
            if (_muted == muted)
                return;
            _muted = muted;
            _mixVersion++;
            Monitor.PulseAll(_gate);
        }
    }

    public void SetVolume(double volume)
    {
        if (!double.IsFinite(volume) || volume < 0 || volume > 1)
            throw new ArgumentOutOfRangeException(nameof(volume), "Volume must be between zero and one.");
        lock (_gate)
        {
            ThrowIfStopped();
            if (_volume == volume)
                return;
            _volume = volume;
            _mixVersion++;
            Monitor.PulseAll(_gate);
        }
    }

    internal void SetPlaybackRate(double rate)
    {
        if (!double.IsFinite(rate) || rate is < .25 or > 4)
            throw new ArgumentOutOfRangeException(nameof(rate));
        lock (_gate)
        {
            ThrowIfStopped();
            if (_rate == rate) return;
            _rate = rate;
            _mixVersion++;
            Monitor.PulseAll(_gate);
        }
    }

    internal void SetLooping(bool loop)
    {
        lock (_gate)
        {
            ThrowIfStopped();
            if (_loop == loop) return;
            _loop = loop;
            _mixVersion++;
            Monitor.PulseAll(_gate);
        }
    }

    public ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            if (!_stopping)
            {
                _stopping = true;
                _playing = false;
                InvalidateFrame();
                Monitor.PulseAll(_gate);
            }
        }
        return new ValueTask(_completion.Task);
    }

    private void ThrowIfStopped() => ObjectDisposedException.ThrowIf(_stopping, this);

    private void RequestSeek(TimeSpan target)
    {
        _seekTarget = target;
        _seekVersion++;
        _ended = false;
        InvalidateFrame();
    }

    private void InvalidateFrame()
    {
        _frameVersion++;
        _delivery?.Cancel();
    }

    private void Work()
    {
        Exception? error = null;
        try
        {
            if (IsStopping())
                return;
            using var engine = WindowsMediaEngineSession.OpenFile(_path);
            var opening = Stopwatch.StartNew();
            while (engine.ReadyState < 1)
            {
                engine.CheckEvents();
                if (opening.Elapsed >= TimeSpan.FromSeconds(8))
                    throw new TimeoutException("Media Engine did not publish metadata within eight seconds.");
                lock (_gate)
                {
                    if (_stopping)
                        return;
                    Monitor.Wait(_gate, 25);
                }
            }
            engine.CheckEvents();
            lock (_gate)
            {
                if (_stopping)
                    return;
                _duration = engine.Duration;
                _position = engine.Position;
                _hasAudio = engine.HasAudio;
                _hasVideo = engine.HasVideo;
                if (!_hasAudio && !_hasVideo)
                    throw new NotSupportedException("Media Engine did not find playable audio or video.");
                _ready.TrySetResult();
            }

            Run(engine, engine.HasVideo);
        }
        catch (Exception failure)
        {
            error = failure;
            _ready.TrySetException(failure);
        }
        finally
        {
            Delivery? abandoned;
            lock (_gate)
            {
                _stopping = true;
                _playing = false;
                abandoned = _delivery;
                _delivery = null;
                abandoned?.Cancel();
            }

            // The detached frame holds only managed pixels. A UI callback is never allowed
            // to prolong Media Engine shutdown and must respect its now-canceled token.
            abandoned?.ReleaseWhenDone();
            if (error is not null)
                _completion.TrySetException(error);
            else
            {
                _ready.TrySetCanceled();
                _completion.TrySetResult();
            }
        }
    }

    private void Run(WindowsMediaEngineSession engine, bool video)
    {
        long appliedPlay = 0, appliedMix = -1, issuedSeek = 0, settledSeek = 0;
        long seekAcknowledgement = 0, seekStarted = 0;
        TimeSpan issuedTarget = default;
        bool preview = video, verifyEndAfterSeek = false, appliedLoop = false;
        double appliedRate = 1;
        while (true)
        {
            engine.CheckEvents();
            ReapDelivery();

            Request request;
            lock (_gate)
            {
                if (_stopping)
                    return;
                request = new(_playing, _muted, _volume, _rate, _loop, _playVersion, _seekVersion, _mixVersion, _frameVersion, _seekTarget);
            }

            if (request.MixVersion != appliedMix)
            {
                engine.SetMix(request.Muted, request.Volume);
                if (request.Rate != appliedRate) { engine.SetPlaybackRate(request.Rate); appliedRate = request.Rate; }
                if (request.Loop != appliedLoop) { engine.SetLooping(request.Loop); appliedLoop = request.Loop; }
                appliedMix = request.MixVersion;
            }

            // SetCurrentTime is asynchronous. Allow only one native seek at a time, so
            // SEEKED can acknowledge that seek, while the mailbox retains the latest target.
            if (issuedSeek != settledSeek)
            {
                if (video && engine.IsSeeking)
                    engine.PumpSeekVideo();

                if (!engine.IsSeeking && engine.SeekCompletions != seekAcknowledgement)
                    settledSeek = issuedSeek;
                else if (Stopwatch.GetElapsedTime(seekStarted) >= TimeSpan.FromSeconds(5))
                    throw new TimeoutException("Media Engine did not acknowledge the media seek.");
            }

            var duration = engine.Duration;
            if (issuedSeek == settledSeek && request.SeekVersion != settledSeek)
            {
                issuedTarget = duration is { } known && request.SeekTarget > known ? known : request.SeekTarget;
                issuedSeek = request.SeekVersion;
                preview = video;
                if (!engine.HasEnded && !engine.IsSeeking && NearPosition(engine.Position, issuedTarget, 1))
                    settledSeek = issuedSeek; // No asynchronous operation for a no-op seek.
                else
                {
                    seekAcknowledgement = engine.SeekCompletions;
                    seekStarted = Stopwatch.GetTimestamp();
                    engine.Seek(issuedTarget);
                    verifyEndAfterSeek = true;
                }
            }

            bool seeking = request.SeekVersion != settledSeek || engine.IsSeeking;
            // A requested resume may be necessary for native codecs to acknowledge SEEKED.
            // Stale pictures are gated independently of the play transition.
            if (request.PlayVersion != appliedPlay)
            {
                if (request.Playing)
                    engine.Play();
                else
                    engine.Pause();
                appliedPlay = request.PlayVersion;
            }

            TimeSpan? position = engine.Position;
            bool nativeEnded = engine.HasEnded;
            if (!seeking && !nativeEnded)
                verifyEndAfterSeek = false;
            bool ended = !seeking && nativeEnded && (!verifyEndAfterSeek ||
                duration is not { } end || position is not { } actual ||
                actual.TotalMilliseconds >= end.TotalMilliseconds - Math.Min(100, end.TotalMilliseconds / 8));
            lock (_gate)
            {
                if (_stopping)
                    return;
                _position = position;
                if (ended && request.PlayVersion == _playVersion && request.SeekVersion == _seekVersion)
                {
                    _ended = true;
                    _playing = false;
                    preview = false;
                }
            }

            if (video && !ended && !seeking && (request.Playing || preview) && CanDeliver(request.FrameVersion))
            {
                if (engine.TryGetFrame() is { } frame && StartDelivery(frame, request.FrameVersion))
                    preview = false;
            }

            lock (_gate)
            {
                if (_stopping)
                    return;
                // Don't miss a control update issued while calling native code, before we parked.
                if (request.PlayVersion != _playVersion || request.SeekVersion != _seekVersion || request.MixVersion != _mixVersion)
                    continue;
                Monitor.Wait(_gate, _playing || seeking || _delivery is not null ? 15 : 60);
            }
        }
    }

    private static bool NearPosition(TimeSpan? actual, TimeSpan target, double milliseconds) =>
        actual is { } position && Math.Abs(position.TotalMilliseconds - target.TotalMilliseconds) <= milliseconds;

    private bool IsStopping() { lock (_gate) return _stopping; }

    private bool CanDeliver(long version)
    {
        lock (_gate) return !_stopping && _frameVersion == version && _delivery is null;
    }

    private bool StartDelivery(DecodedVideoFrame frame, long version)
    {
        Delivery delivery;
        lock (_gate)
        {
            if (_stopping || _frameVersion != version || _delivery is not null)
                return false;
            _delivery = delivery = new Delivery();
        }

        // A caller can enqueue one UI presentation, but cannot block the native clock by
        // holding that task pending. Transport is polled independently of its completion.
        try
        {
            delivery.Token.ThrowIfCancellationRequested();
            delivery.Work = _presentFrame(frame, delivery.Token).AsTask();
        }
        catch (Exception error) { delivery.Work = Task.FromException(error); }
        return true;
    }

    private void ReapDelivery()
    {
        Delivery? delivery;
        lock (_gate)
        {
            delivery = _delivery;
            if (delivery is null || !delivery.Work.IsCompleted)
                return;
            _delivery = null;
        }

        try { delivery.Work.GetAwaiter().GetResult(); }
        catch (OperationCanceledException) when (delivery.Token.IsCancellationRequested) { }
        finally { delivery.ReleaseWhenDone(); }
    }

    private readonly record struct Request(bool Playing, bool Muted, double Volume, double Rate, bool Loop,
        long PlayVersion, long SeekVersion, long MixVersion, long FrameVersion, TimeSpan SeekTarget);

    private sealed class Delivery
    {
        private readonly CancellationTokenSource _cancel = new();
        private Task? _cancelCallbacks;
        public Task Work { get; set; } = Task.CompletedTask;
        public CancellationToken Token => _cancel.Token;

        // Serialized by _gate while this delivery is installed.
        public void Cancel() => _cancelCallbacks ??= _cancel.CancelAsync();

        public void ReleaseWhenDone() => _ = Cleanup(Work, _cancelCallbacks, _cancel);

        private static async Task Cleanup(Task work, Task? callbacks, CancellationTokenSource source)
        {
            try { await work.ConfigureAwait(false); }
            catch { /* Active deliveries were observed by ReapDelivery; abandoned ones are canceled. */ }
            try { if (callbacks is not null) await callbacks.ConfigureAwait(false); }
            catch { /* Consumer cancellation callbacks cannot fault the transport while it is stopping. */ }
            finally { source.Dispose(); }
        }
    }
}
