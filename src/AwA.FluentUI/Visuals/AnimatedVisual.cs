using System.Collections.Concurrent;
using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using AwAUI.Controls;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;

namespace AwA.FluentUI;

public enum AnimatedVisualSource
{
    AnimatedAcceptVisualSource, AnimatedBackVisualSource, AnimatedCopyVisualSource,
    AnimatedChevronDownSmallVisualSource, AnimatedChevronRightDownSmallVisualSource,
    AnimatedChevronUpDownSmallVisualSource, AnimatedFindVisualSource,
    AnimatedGlobalNavigationButtonVisualSource, AnimatedSettingsVisualSource, LottieLogo1
}

/// <summary>Immutable upstream composition sampled at its original frame rate.</summary>
public sealed class AnimatedVisual
{
    static readonly ConcurrentDictionary<AnimatedVisualSource, AnimatedVisual> Sources = new();
    readonly string[] _frames;
    readonly ConcurrentDictionary<int, SvgDocument> _parsed = new();
    public int FrameCount => _frames.Length - 1;
    public TimeSpan Duration { get; }
    public IReadOnlyDictionary<string, double> Markers { get; }
    public static AnimatedVisual Load(AnimatedVisualSource source) => Sources.GetOrAdd(source, s => new(s));

    AnimatedVisual(AnimatedVisualSource source)
    {
        var name = $"AwA.FluentUI.Visuals.Resources.{source}.gz";
        using var resource = typeof(AnimatedVisual).Assembly.GetManifestResourceStream(name)
            ?? throw new ArgumentOutOfRangeException(nameof(source));
        using var reader = new StreamReader(new GZipStream(resource, CompressionMode.Decompress));
        Duration = TimeSpan.FromSeconds(double.Parse(reader.ReadLine()!, CultureInfo.InvariantCulture));
        using var markers = JsonDocument.Parse(reader.ReadLine()!);
        Markers = markers.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetDouble());
        _frames = reader.ReadToEnd().Split('\n');
    }

    public SvgDocument Frame(double progress)
    {
        var index = (int)Math.Round(Math.Clamp(progress, 0, 1) * FrameCount);
        return _parsed.GetOrAdd(index, i => SvgDocument.Parse(_frames[i]));
    }

    /// <summary>The original vector markup for a frame. Useful for diagnostics and fidelity tests.</summary>
    public string FrameMarkup(double progress)
        => _frames[(int)Math.Round(Math.Clamp(progress, 0, 1) * FrameCount)];
}

public partial class AnimatedVisualPlayer : Control
{
    public AnimatedVisualSource Source { get; set; } = AnimatedVisualSource.LottieLogo1;
    public float Size { get; set; } = 120;
    public bool AutoPlay { get; set; } = true;
    public bool IsLooping { get; set; } = true;
    public double PlaybackRate { get; set; } = 1;
    public Action? Completed { get; set; }
    public double Progress => _progress;
    public bool IsPlaying => _timer != null;
    IDisposable? _timer;
    double _progress, _from, _to;
    bool _loop;
    TimeSpan _started;
    int _generation;
    UIClock? _clock;
    int _lastFrame = -1;
    protected virtual double FrameIntervalMs => 1000d / 30;

    /// <summary>
    /// The desktop host leaves <see cref="UIRoot.Clock"/> unset, so a player falls back to a system clock on the
    /// UI dispatcher. Without this, scheduled playback silently never advances outside tests and previews.
    /// </summary>
    UIClock? Clock
    {
        get
        {
            if (Root?.Clock is { } clock) return clock;
            if (_clock is not null) return _clock;
            if (Root?.Host?.Dispatcher is not { } dispatcher) return null;
            return _clock = UIClock.CreateSystem(dispatcher);
        }
    }

    public void SetProgress(double progress)
    {
        Pause();
        _progress = Math.Clamp(progress, 0, 1);
        Invalidate();
    }

    public void Pause()
    {
        _generation++;
        _timer?.Dispose();
        _timer = null;
    }

    public void Stop() => SetProgress(0);
    public void Resume()
    {
        if (IsPlaying || _from == _to || Clock is not { } clock) return;
        _started = clock.Now - TimeSpan.FromSeconds(Math.Abs(_progress - _from) * Seconds);
        Tick(_generation);
    }

    double Seconds => AnimatedVisual.Load(Source).Duration.TotalSeconds / Math.Max(.001, Math.Abs(PlaybackRate));

    public void Play(double from = 0, double to = 1, bool loop = false)
    {
        Pause();
        _from = Math.Clamp(from, 0, 1);
        _to = Math.Clamp(to, 0, 1);
        if (PlaybackRate < 0) (_from, _to) = (_to, _from);
        _loop = loop;
        _progress = _from;
        if (Clock is not { } clock || _from == _to || PlaybackRate == 0) { Invalidate(); return; }
        _started = clock.Now;
        Tick(_generation);
    }

    protected void PlayAfter(TimeSpan delay, double from, double to)
    {
        SetProgress(from);
        if (Clock is not { } clock || delay <= TimeSpan.Zero)
        {
            Play(from, to);
            return;
        }

        int generation = _generation;
        _timer = clock.Schedule(delay, () =>
        {
            if (generation != _generation) return;
            _timer = null;
            Play(from, to);
        });
    }

    void Tick(int generation)
    {
        if (generation != _generation || Clock is not { } clock) return;
        var t = (clock.Now - _started).TotalSeconds / (Seconds * Math.Abs(_to - _from));
        if (_loop) t %= 1;
        _progress = _from + (_to - _from) * Math.Min(1, t);
        // The composition has far fewer frames than the tick rate; rebuilding the component for an
        // unchanged frame is pure CPU cost (very visible on WebAssembly).
        var frame = (int)Math.Round(AnimatedVisual.Load(Source).FrameCount * _progress);
        if (frame != _lastFrame)
        {
            _lastFrame = frame;
            Invalidate();
        }
        if (t >= 1) { _timer = null; Completed?.Invoke(); }
        else _timer = clock.Schedule(TimeSpan.FromMilliseconds(FrameIntervalMs), () => Tick(generation));
    }

    protected override void OnUnmount()
    {
        Pause();
        _clock = null;
    }

    protected virtual void ConfigurePlayback()
    {
        UseEffect(() => { if (AutoPlay) Play(loop: IsLooping); return Pause; }, Source, AutoPlay, IsLooping, PlaybackRate);
    }

    protected virtual SvgDocument RenderFrame(double progress) => AnimatedVisual.Load(Source).Frame(progress);

    protected override Node Build()
    {
        ConfigurePlayback();
        return Apply(new Svg(RenderFrame(_progress)) { Width = Size, Height = Size }, "fw-visual");
    }
}

public partial class AnimatedIcon : AnimatedVisualPlayer
{
    public IconSource? FallbackIconSource { get; set; }
    public AnimatedIcon(AnimatedVisualSource source = AnimatedVisualSource.AnimatedSettingsVisualSource)
    {
        Source = source;
        Size = 20;
        AutoPlay = IsLooping = false;
    }

    public string? State { get; set; }
    string _current = "Normal";
    public string CurrentState => _current;

    public void SetState(string next)
    {
        var markers = AnimatedVisual.Load(Source).Markers;
        var transition = _current + "To" + next;
        if (markers.TryGetValue(transition + "_Start", out var start) && markers.TryGetValue(transition + "_End", out var end))
            Play(start, end);
        else if (markers.TryGetValue(next, out var target)) SetProgress(target);
        else if (markers.TryGetValue(next + "To" + _current + "_Start", out target)) SetProgress(target);
        else return;
        _current = next;
    }

    // Resolve the mounted icon from the event target. Capturing a freshly built icon
    // in these handlers targets a discarded props carrier after reconciliation.
    internal static AwAUI.UI.Button FollowButtonState(AwAUI.UI.Button button)
    {
        button.OnPointerEnter = e => StateFor(e.CurrentTarget, "PointerOver");
        button.OnPointerLeave = e => StateFor(e.CurrentTarget, "Normal");
        button.OnPointerDown = e =>
        {
            if (e.Button == PointerButtons.Left) StateFor(e.CurrentTarget, "Pressed");
        };
        button.OnPointerUp = e => StateFor(e.CurrentTarget,
            e.PointerType == PointerType.Mouse ? "PointerOver" : "Normal");
        button.OnPointerCancel = e => StateFor(e.CurrentTarget, "Normal");
        button.OnKeyDown = e =>
        {
            if (e.Key is " " or "Enter") StateFor(e.CurrentTarget, "Pressed");
        };
        button.OnKeyUp = e =>
        {
            if (e.Key is " " or "Enter") StateFor(e.CurrentTarget, "Normal");
        };
        button.OnBlur = e => StateFor(e.CurrentTarget, "Normal");
        return button;
    }

    static void StateFor(Element? button, string state)
    {
        if (button?.FirstChild?.Owner is not AnimatedIcon icon || icon.CurrentState == state)
            return;

        var host = icon.Root?.Host;
        if (host?.Window.GetFeature<IReducedMotionPreference>()?.PrefersReducedMotion == true
            || host?.Pipeline.StyleEngine.Environment.Media.PrefersReducedMotion == true)
        {
            icon.Pause();
            return;
        }

        icon.SetState(state);
    }

    protected override void ConfigurePlayback()
    {
        UseEffect(() =>
        {
            _current = AnimatedVisual.Load(Source).Markers.Keys.Any(k => k.StartsWith("NormalOffTo")) ? "NormalOff" : "Normal";
            if (State is null) SetProgress(0);
            return Pause;
        }, Source);
        UseEffect(() => { if (State != null) SetState(State); return null; }, Source, State);
    }
}

public sealed partial class CopyFeedbackIcon : AnimatedIcon
{
    public CopyFeedbackIcon() : base(AnimatedVisualSource.AnimatedCopyVisualSource) { }
    public void ShowCopied() => SetState("Copied");
}
