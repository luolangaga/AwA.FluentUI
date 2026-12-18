using System;
using global::Avalonia.Threading;

namespace AwA.FluentUI.Avalonia;

public enum MediaPlaybackState
{
    Closed, Opening, Ready, Playing, Paused, Buffering, Stopped, Ended, Error, Disposed,
}

/// <summary>A coherent view of an already selected or opened media session.</summary>
public readonly record struct MediaPlaybackSnapshot(
    MediaPlaybackState State, TimeSpan Position, TimeSpan Duration, bool CanSeek = true, string? ErrorMessage = null)
{
    public bool HasSource => State is not (MediaPlaybackState.Closed or MediaPlaybackState.Disposed);
    public bool IsPlaying => State is MediaPlaybackState.Playing or MediaPlaybackState.Buffering;
}

/// <summary>
/// Adapter for a host-supplied playback session. Commands and snapshot reads are made on the Avalonia
/// UI thread. Implementations may publish PlaybackChanged from any thread; Snapshot must be coherent.
/// Frame presentation, opening a source, and format support are supplied by the host.
/// </summary>
public interface IMediaPlaybackBackend : IDisposable
{
    MediaPlaybackSnapshot Snapshot { get; }
    event EventHandler? PlaybackChanged;
    void Play();
    void Pause();
    void Stop();
    void Seek(TimeSpan position);
}

public sealed class MediaPlaybackChangedEventArgs(MediaPlaybackSnapshot previous, MediaPlaybackSnapshot current) : EventArgs
{
    public MediaPlaybackSnapshot Previous { get; } = previous;
    public MediaPlaybackSnapshot Current { get; } = current;
}

/// <summary>An Avalonia UI-thread controller for a replaceable, optional playback backend.</summary>
public sealed class MediaPlaybackController : IDisposable
{
    private IMediaPlaybackBackend? _backend;
    private EventHandler? _subscription;
    private bool _ownsBackend, _disposed;
    private long _generation;
    private MediaPlaybackSnapshot _snapshot;

    public MediaPlaybackController() { }
    public MediaPlaybackController(IMediaPlaybackBackend backend, bool ownsBackend = false) => SetBackend(backend, ownsBackend);

    public MediaPlaybackSnapshot Snapshot => _snapshot;
    public bool IsDisposed => _disposed;
    internal long SessionVersion => _generation;
    public event EventHandler<MediaPlaybackChangedEventArgs>? PlaybackChanged;
    public event EventHandler<MediaPlaybackChangedEventArgs>? PlaybackStateChanged;
    public event EventHandler<MediaPlaybackChangedEventArgs>? MediaFailed;
    public event EventHandler? MediaEnded;

    /// <summary>
    /// Replaces or clears the session. Only a backend supplied with ownsBackend set is disposed
    /// by replacement or controller disposal. Replacing the registration for the same backend
    /// updates its ownership without restarting it.
    /// </summary>
    public void SetBackend(IMediaPlaybackBackend? backend, bool ownsBackend = false)
    {
        Dispatcher.UIThread.VerifyAccess();
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (ReferenceEquals(backend, _backend))
        {
            _ownsBackend = backend is not null && ownsBackend;
            return;
        }

        var former = _backend;
        var disposeFormer = _ownsBackend;
        Disconnect();
        var generation = _generation;
        _backend = backend;
        _ownsBackend = backend is not null && ownsBackend;
        if (backend is not null)
        {
            _subscription = (_, _) =>
            {
                // Defer spontaneous notifications to the UI thread; a session may publish
                // after removal (or while its Dispose method shuts down a worker).
                if (Dispatcher.UIThread.CheckAccess())
                    ReadBackend(backend, generation);
                else
                    Dispatcher.UIThread.Post(() => ReadBackend(backend, generation));
            };
            backend.PlaybackChanged += _subscription;
        }

        try
        {
            if (disposeFormer) former!.Dispose();
        }
        finally
        {
            if (backend is not null) ReadBackend(backend, generation);
            else if (_generation == generation && !_disposed) Publish(default);
        }
    }

    public bool Play() => Run(static backend => backend.Play(), CanPlay);
    public bool Pause() => Run(static backend => backend.Pause(), CanPause);
    public bool Stop() => Run(static backend => backend.Stop(), CanStop);
    public bool TogglePlayPause() => _snapshot.IsPlaying ? Pause() : Play();

    public bool Seek(TimeSpan position) => Run(backend => backend.Seek(Clamp(position, _snapshot.Duration)), CanSeek);

    internal static bool CanPlay(MediaPlaybackSnapshot s) =>
        s.State is MediaPlaybackState.Ready or MediaPlaybackState.Paused or MediaPlaybackState.Stopped or MediaPlaybackState.Ended;
    internal static bool CanPause(MediaPlaybackSnapshot s) => s.IsPlaying;
    internal static bool CanStop(MediaPlaybackSnapshot s) =>
        s.State is MediaPlaybackState.Playing or MediaPlaybackState.Buffering or MediaPlaybackState.Paused or MediaPlaybackState.Ended;
    internal static bool CanSeek(MediaPlaybackSnapshot s) => s.CanSeek && s.Duration > TimeSpan.Zero &&
        s.State is MediaPlaybackState.Ready or MediaPlaybackState.Playing or MediaPlaybackState.Buffering or
            MediaPlaybackState.Paused or MediaPlaybackState.Stopped or MediaPlaybackState.Ended;

    private bool Run(Action<IMediaPlaybackBackend> command, Func<MediaPlaybackSnapshot, bool> allowed)
    {
        Dispatcher.UIThread.VerifyAccess();
        if (_disposed || _backend is not { } backend || !allowed(_snapshot))
            return false;
        var generation = _generation;
        try { command(backend); }
        catch (Exception error)
        {
            if (IsCurrent(backend, generation))
                Publish(_snapshot with { State = MediaPlaybackState.Error, ErrorMessage = error.Message });
            return false;
        }
        ReadBackend(backend, generation);
        return true;
    }

    private bool IsCurrent(IMediaPlaybackBackend backend, long generation) =>
        !_disposed && ReferenceEquals(backend, _backend) && generation == _generation;

    private void ReadBackend(IMediaPlaybackBackend backend, long generation)
    {
        if (!IsCurrent(backend, generation)) return;
        MediaPlaybackSnapshot next;
        try { next = backend.Snapshot; }
        catch (Exception error)
        {
            next = new(MediaPlaybackState.Error, TimeSpan.Zero, TimeSpan.Zero, false, error.Message);
        }
        if (!IsCurrent(backend, generation)) return;
        var duration = next.Duration < TimeSpan.Zero ? TimeSpan.Zero : next.Duration;
        var position = next.Position < TimeSpan.Zero ? TimeSpan.Zero : next.Position;
        if (duration > TimeSpan.Zero) position = Clamp(position, duration);
        Publish(next with { Position = position, Duration = duration });
    }

    private void Publish(MediaPlaybackSnapshot next)
    {
        if (next == _snapshot) return;
        var args = new MediaPlaybackChangedEventArgs(_snapshot, next);
        _snapshot = next;
        var generation = _generation;
        PlaybackChanged?.Invoke(this, args);
        if (_generation != generation || _snapshot != next) return;
        if (args.Previous.State != next.State)
            PlaybackStateChanged?.Invoke(this, args);
        if (_generation != generation || _snapshot != next) return;
        if (next.State == MediaPlaybackState.Ended && args.Previous.State != next.State)
            MediaEnded?.Invoke(this, EventArgs.Empty);
        if (next.State == MediaPlaybackState.Error &&
            (args.Previous.State != next.State || args.Previous.ErrorMessage != next.ErrorMessage))
            MediaFailed?.Invoke(this, args);
    }

    private void Disconnect()
    {
        ++_generation;
        var backend = _backend;
        var handler = _subscription;
        _subscription = null;
        _backend = null;
        _ownsBackend = false;
        if (backend is not null && handler is not null)
            backend.PlaybackChanged -= handler;
    }

    public void Dispose()
    {
        Dispatcher.UIThread.VerifyAccess();
        if (_disposed) return;
        _disposed = true;
        var former = _backend;
        var owned = _ownsBackend;
        Disconnect();
        try { if (owned) former!.Dispose(); }
        finally
        {
            try { Publish(new(MediaPlaybackState.Disposed, TimeSpan.Zero, TimeSpan.Zero, false)); }
            finally
            {
                PlaybackChanged = null;
                PlaybackStateChanged = null;
                MediaFailed = null;
                MediaEnded = null;
            }
        }
    }

    private static TimeSpan Clamp(TimeSpan position, TimeSpan duration) =>
        position < TimeSpan.Zero ? TimeSpan.Zero : position > duration ? duration : position;
}
