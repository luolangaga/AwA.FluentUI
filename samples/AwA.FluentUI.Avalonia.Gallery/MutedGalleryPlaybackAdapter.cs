using AwA.FluentUI.Avalonia;

namespace AwA.FluentUI.Avalonia.Gallery;

/// <summary>
/// Adapter for the approved, permanently muted Gallery route. Calls and frame acknowledgements
/// are serialized by the Avalonia dispatcher. The underlying Transport owns cancellation,
/// decoder shutdown and the file lease; this adapter only owns its observation lifetime.
/// </summary>
internal sealed class MutedGalleryPlaybackAdapter(
    Func<TimeSpan?> duration, Func<bool> isPlaying, Func<bool> hasEnded,
    Action play, Action pause, Action<TimeSpan> seek) : IMediaPlaybackBackend
{
    private MediaPlaybackSnapshot _snapshot = new(MediaPlaybackState.Ready, TimeSpan.Zero, duration() ?? TimeSpan.Zero);
    private bool _disposed;
    private PendingFrame _pending;

    public MediaPlaybackSnapshot Snapshot => _snapshot;
    public event EventHandler? PlaybackChanged;

    public void Play()
    {
        ThrowIfDisposed();
        play();
        _pending = PendingFrame.Play;
        // The native mailbox may say Playing before the decoder delivers a picture.
        // Leave the previous public state until a frame confirms the transition.
    }

    public void Pause()
    {
        ThrowIfDisposed();
        pause();
        _pending = PendingFrame.None;
        Publish(MediaPlaybackState.Paused, _snapshot.Position);
    }

    public void Stop()
    {
        ThrowIfDisposed();
        pause();
        seek(TimeSpan.Zero);
        _pending = PendingFrame.Stop;
        Publish(MediaPlaybackState.Paused, _snapshot.Position);
    }

    public void Seek(TimeSpan position)
    {
        ThrowIfDisposed();
        seek(position);
        if (_pending != PendingFrame.Play)
            _pending = PendingFrame.Seek;
        // A seek acknowledgement is a delivered frame, never the requested position.
    }

    public void Presented(TimeSpan actualPosition)
    {
        if (_disposed || _snapshot.State == MediaPlaybackState.Error) return;
        var state = _pending == PendingFrame.Stop ? MediaPlaybackState.Stopped
            : isPlaying() ? MediaPlaybackState.Playing
            : _snapshot.State is MediaPlaybackState.Ready or MediaPlaybackState.Stopped ? _snapshot.State
            : MediaPlaybackState.Paused;
        _pending = PendingFrame.None;
        Publish(state, actualPosition);
    }

    public void Poll()
    {
        if (_disposed || _snapshot.State is MediaPlaybackState.Error or MediaPlaybackState.Closed)
            return;
        if (hasEnded())
        {
            _pending = PendingFrame.None;
            Publish(MediaPlaybackState.Ended, _snapshot.Position);
        }
    }

    public void Fail(Exception error)
    {
        if (_disposed) return;
        _pending = PendingFrame.None;
        Publish(MediaPlaybackState.Error, _snapshot.Position, error.Message);
    }

    private void Publish(MediaPlaybackState state, TimeSpan position, string? error = null)
    {
        var next = new MediaPlaybackSnapshot(state, position, duration() ?? _snapshot.Duration,
            CanSeek: state != MediaPlaybackState.Error, ErrorMessage: error);
        if (_snapshot == next) return;
        _snapshot = next;
        PlaybackChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _pending = PendingFrame.None;
        PlaybackChanged = null;
    }

    private enum PendingFrame { None, Play, Seek, Stop }
}
