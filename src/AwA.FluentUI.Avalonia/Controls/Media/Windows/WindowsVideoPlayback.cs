using System.Diagnostics;
using System.Runtime.Versioning;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// Schedules real Media Foundation frames by presentation timestamp on a dedicated MTA thread.
/// This is video-only: it does not render audio, provide audio synchronization, or own UI.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsVideoPlayback : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly string _path;
    private readonly Func<DecodedVideoFrame, CancellationToken, ValueTask> _presentFrame;
    private readonly CancellationTokenSource _stop = new();
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TimeSpan? _position;
    private TimeSpan? _duration;
    private TimeSpan _seekTarget;
    private long _seekVersion, _clockVersion;
    private bool _playing, _ended, _stopping;
    private Presentation? _presentation;

    /// <summary>
    /// Opens a file in the background, initially paused. The caller owns rendering and must
    /// check the frame token before mutating the UI. The sink must not await this worker's
    /// completion or disposal. The next frame is never delivered until the sink completes.
    /// </summary>
    public WindowsVideoPlayback(string path, Func<DecodedVideoFrame, CancellationToken, ValueTask> presentFrame)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Media Foundation is available only on Windows.");
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(presentFrame);
        _path = Path.GetFullPath(path);
        _presentFrame = presentFrame;

        var thread = new Thread(Work) { IsBackground = true, Name = "AwA video playback" };
        thread.SetApartmentState(ApartmentState.MTA);
        thread.Start();
    }

    /// <summary>Completes when the decoder opens successfully.</summary>
    public Task Ready => _ready.Task;

    /// <summary>Completes after disposal or faults on a decoder/sink error. EOF is not disposal.</summary>
    public Task Completion => _completion.Task;

    /// <summary>Actual source duration, available by Ready when reported by Media Foundation.</summary>
    public TimeSpan? Duration { get { lock (_gate) return _duration; } }

    /// <summary>Timestamp of the last successfully presented frame, or null before presentation.</summary>
    public TimeSpan? Position { get { lock (_gate) return _position; } }

    public bool IsPlaying { get { lock (_gate) return _playing; } }

    public bool HasEnded { get { lock (_gate) return _ended; } }

    /// <summary>Begins or resumes playback. Starts from zero if the previous run reached EOF.</summary>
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
            _clockVersion++;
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
            _clockVersion++;
            _presentation?.Cancel();
            Monitor.PulseAll(_gate);
        }
    }

    /// <summary>
    /// Requests the first frame at or after a timestamp, including when paused.
    /// Later requests supersede earlier ones. A seek at or past a known duration enters EOF
    /// without presenting a synthetic frame; Position stays at the last real frame.
    /// </summary>
    public void Seek(TimeSpan position)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(position, TimeSpan.Zero);
        lock (_gate)
        {
            ThrowIfStopped();
            RequestSeek(position);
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
                _presentation?.Cancel();
                _stop.Cancel();
                Monitor.PulseAll(_gate);
            }
        }

        return new ValueTask(_completion.Task);
    }

    private void RequestSeek(TimeSpan position)
    {
        _seekTarget = position;
        _seekVersion++;
        _clockVersion++;
        _ended = false;
        _presentation?.Cancel();
        Monitor.PulseAll(_gate);
    }

    private void ThrowIfStopped() => ObjectDisposedException.ThrowIf(_stopping, this);

    private void Work()
    {
        Exception? failure = null;
        var stop = _stop.Token;
        try
        {
            stop.ThrowIfCancellationRequested();
            using var reader = WindowsVideoFrameReader.OpenFile(_path);
            lock (_gate)
            {
                if (_stopping)
                {
                    _ready.TrySetCanceled(stop);
                    return;
                }

                _duration = reader.Duration;
                _ready.TrySetResult();
            }
            Run(reader, stop);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            _ready.TrySetCanceled(stop);
        }
        catch (Exception error)
        {
            failure = error;
            _ready.TrySetException(error);
        }
        finally
        {
            lock (_gate)
            {
                _stopping = true;
                _playing = false;
            }
            _stop.Dispose();
            if (failure is null)
                _completion.TrySetResult();
            else
                _completion.TrySetException(failure);
        }
    }

    private void Run(WindowsVideoFrameReader reader, CancellationToken stop)
    {
        long seekVersion = 0, clockVersion = -1, clockOrigin = 0;
        TimeSpan mediaOrigin = default;
        TimeSpan? seekFloor = null;
        DecodedVideoFrame? pending = null;
        var preview = false;

        while (true)
        {
            TimeSpan? seek = null;
            lock (_gate)
            {
                if (_stopping)
                    return;
                if (seekVersion != _seekVersion)
                {
                    seekVersion = _seekVersion;
                    seek = _seekTarget;
                }
                else if (!_playing && !preview)
                {
                    Monitor.Wait(_gate);
                    continue;
                }
            }

            if (seek is { } target)
            {
                pending = null;
                clockVersion = -1;
                if (reader.Duration is { } duration && target >= duration)
                {
                    preview = false;
                    seekFloor = null;
                    MarkEndOfStream(seekVersion);
                    continue;
                }

                reader.Seek(target);
                preview = true;
                seekFloor = target;
            }

            if (pending is null)
            {
                pending = reader.ReadFrame(stop);
                if (pending is null)
                {
                    MarkEndOfStream(seekVersion);
                    preview = false;
                    continue;
                }
                if (seekFloor is { } floor && pending.Timestamp < floor)
                {
                    pending = null;
                    continue;
                }
                seekFloor = null;
            }

            Presentation presentation;
            lock (_gate)
            {
                if (_stopping)
                    return;
                if (_seekVersion != seekVersion)
                    continue;
                if (!_playing && !preview)
                    continue;

                if (_playing)
                {
                    if (clockVersion != _clockVersion)
                    {
                        clockVersion = _clockVersion;
                        clockOrigin = Stopwatch.GetTimestamp();
                        mediaOrigin = preview ? pending.Timestamp : _position ?? pending.Timestamp;
                    }

                    var remainingMs = pending.Timestamp.TotalMilliseconds - mediaOrigin.TotalMilliseconds
                        - Stopwatch.GetElapsedTime(clockOrigin).TotalMilliseconds;
                    if (remainingMs > 0)
                    {
                        Monitor.Wait(_gate, (int)Math.Clamp(Math.Ceiling(remainingMs), 1, 1000));
                        continue;
                    }
                }

                presentation = new Presentation();
                _presentation = presentation;
            }

            if (Present(pending, seekVersion, presentation))
            {
                // If the preview was shown while paused, keep it as the resume clock's
                // starting timestamp; -1 also resets the clock after any newly sought frame.
                pending = null;
                if (preview)
                    clockVersion = -1;
                preview = false;
            }
        }
    }

    private void MarkEndOfStream(long seekVersion)
    {
        lock (_gate)
        {
            if (seekVersion != _seekVersion || _stopping)
                return;
            _ended = true;
            _playing = false;
        }
    }

    private bool Present(DecodedVideoFrame frame, long seekVersion, Presentation presentation)
    {
        var sent = false;
        try
        {
            var token = presentation.Token;
            token.ThrowIfCancellationRequested();
            // AsTask is required for a sink returning an incomplete, source-backed ValueTask.
            _presentFrame(frame, token).AsTask().GetAwaiter().GetResult();
            lock (_gate)
            {
                if (!_stopping && _seekVersion == seekVersion && !token.IsCancellationRequested)
                {
                    _position = frame.Timestamp;
                    sent = true;
                }
            }
        }
        catch (OperationCanceledException) when (presentation.Token.IsCancellationRequested)
        {
            // Seek, pause, or disposal invalidated this frame before the sink could commit it.
        }
        finally
        {
            lock (_gate)
                _presentation = null;

            presentation.Finish();
        }
        return sent;
    }

    private sealed class Presentation
    {
        private readonly CancellationTokenSource _source = new();
        private Task? _cancellation;
        public CancellationToken Token => _source.Token;

        // Both Cancel calls and publication/removal of this object are serialized by _gate.
        public void Cancel() => _cancellation ??= _source.CancelAsync();

        public void Finish()
        {
            try { _cancellation?.GetAwaiter().GetResult(); }
            finally { _source.Dispose(); }
        }
    }
}
