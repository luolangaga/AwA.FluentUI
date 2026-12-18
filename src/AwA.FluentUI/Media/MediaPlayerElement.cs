using AwAUI;
using AwAUI.Graphics;
using AwAUI.Media;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;
using UIButton = AwAUI.UI.Button;
using UISlider = AwAUI.Controls.Slider;

namespace AwA.FluentUI;

/// <summary>Media player with a floating transport over composited video and a docked fallback for native-only surfaces.</summary>
public sealed partial class MediaPlayerElement : Component
{
    MediaController? _owned;
    readonly State<bool> _full = new(false);
    readonly State<bool> _hidden = new(false);
    readonly State<bool> _fading = new(false);
    readonly MediaTransportControls _defaultControls = new();
    CancellationTokenSource? _idle;
    readonly Ref<Element> _root = new();
    readonly Ref<Element> _transport = new();
    readonly Ref<Element> _videoFrame = new();
    MediaBackend? _compositorFallback;
    WindowsCompositedMediaBackend? _compositorBackend;
    Bitmap? _decodedFrame;
    Bitmap? _recordedFrame;
    Bitmap? _presentedFrame;
    bool _hoveringPanel;
    internal int BuildCount { get; private set; }

    public MediaSource? Source { get; set; }
    public MediaController? Controller { get; set; }
    public MediaController MediaPlayer => Controller ?? (_owned ??= new MediaController());
    public MediaBackend? Backend { get; set; }
    public Bitmap? PosterSource { get; set; }
    public VideoStretch Stretch { get; set; } = VideoStretch.Uniform;
    public bool AutoPlay { get; set; }
    public float Height { get; set; } = 340;
    public bool AreTransportControlsEnabled { get; set; }
    public MediaTransportControls? TransportControls { get; set; }
    public Action<MediaErrorEventArgs>? MediaFailed { get; set; }
    public Action<MediaStateChangedEventArgs>? PlaybackStateChanged { get; set; }
    public Action? MediaEnded { get; set; }
    public Action<bool>? IsFullWindowChanged { get; set; }
    public bool IsFullWindow
    {
        get => _full.Value;
        set => SetFull(value);
    }

    void SetFull(bool value)
    {
        if (_full.Peek() == value) return;
        _full.Value = value;
        IsFullWindowChanged?.Invoke(value);
    }

    public void Play() => MediaPlayer.Play();
    public void Pause() => MediaPlayer.Pause();
    public void Stop() => MediaPlayer.Stop();
    public void Seek(TimeSpan position) => MediaPlayer.Seek(position);
    public void Open(MediaSource source, bool play = true)
    {
        MediaPlayer.Open(source);
        if (play) Play();
    }

    protected override Node Build()
    {
        BuildCount++;
        var player = MediaPlayer;
        var controls = TransportControls ?? _defaultControls;
        var backend = ResolvePresentationBackend();
        bool composited = (backend is null || backend.PresentationMode == MediaPresentationMode.HeadlessOrSoftware)
            && player.CurrentHandle.IsEmpty;
        var root = new Div
        {
            Ref = _root, Class = composited ? "fl-media-player composited" : "fl-media-player", AriaLabel = "媒体播放器", Role = Role.Region, TabIndex = 0,
            Style = IsFullWindow ? "position:fixed;left:0;top:0;right:0;bottom:0;z-index:9999;" : FormattableString.Invariant($"height:{Height}px;"),
            OnPointerMove = _ => Show(), OnFocus = _ => Show(), OnKeyDown = KeyDown,
            Children = [new Video
            {
                Controller = player, Source = Source, AutoPlay = AutoPlay, Stretch = Stretch, Poster = PosterSource, Backend = backend,
                Class = "fl-media-video-surface",
                TabIndex = composited ? -1 : null,
                Style = "flex:1;min-height:0;width:100%;background:#000;", OnCompleted = MediaEnded, OnError = MediaFailed,
                OnStateChanged = e =>
                {
                    if (composited == !player.CurrentHandle.IsEmpty) Invalidate();
                    Show();
                    PlaybackStateChanged?.Invoke(e);
                }
            }]
        };
        if (composited)
        {
            var frame = new DrawingSurface(PaintVideoFrame) { Ref = _videoFrame, Class = "fl-media-video-frame", ClipToBounds = true };
            frame.Attributes["aria-hidden"] = "true";
            root.Children.Add(frame);
        }
        if (AreTransportControlsEnabled)
        {
            controls.Controller = player;
            controls.StretchChanged = RepaintVideo;
            controls.IsFullWindow = IsFullWindow;
            controls.FullWindowRequested = () => SetFull(!IsFullWindow);
            root.Children.Add(new Div
            {
                // Never auto-hide while full window: the exit button lives in this strip.
                Ref = _transport,
                Class = controls.ShowAndHideAutomatically && !IsFullWindow
                    ? _hidden.Value ? "fl-transport-slot hidden" : _fading.Value ? "fl-transport-slot fading" : "fl-transport-slot"
                    : "fl-transport-slot",
                OnPointerEnter = _ => { _hoveringPanel = true; Show(); }, OnPointerLeave = _ => { _hoveringPanel = false; Show(); },
                Children = [controls]
            });
        }
        // A click on the fullscreen video takes focus for Escape, but a click
        // within the transport must be allowed to focus and operate its control.
        root.OnPointerDown = e =>
        {
            if (IsFullWindow && _transport.Current?.IsInclusiveAncestorOf(e.Target) != true)
                _root.Current?.Focus();
        };
        UseEffect(() =>
        {
            if (IsFullWindow) Root?.RequestAfterLayout(() => _root.Current?.Focus());
            return null;
        }, IsFullWindow);
        UseEffect(() =>
        {
            if (Root?.Host is not { } host) return null;
            host.FrameCompleted += RememberPresentedFrame;
            return () => host.FrameCompleted -= RememberPresentedFrame;
        });
        return root;
    }

    MediaBackend? ResolvePresentationBackend()
    {
        if (Backend is { } explicitBackend) return explicitBackend;
        if (Root?.Host is not { } host) return MediaRegistry.DefaultBackend;
        var platformBackend = host.Window.GetFeature<MediaBackend>() ?? MediaRegistry.DefaultBackend;
        // Keep custom platform and explicit backends unmodified. Detect the stock
        // Windows implementation without adding a platform assembly dependency.
        if (!OperatingSystem.IsWindows() || platformBackend is null || host.Dispatcher is not { } dispatcher ||
            platformBackend.GetType().FullName != "AwAUI.Media.Win32.Win32MediaBackend")
            return platformBackend;
        if (!ReferenceEquals(_compositorFallback, platformBackend))
        {
            _compositorFallback = platformBackend;
            _compositorBackend = new WindowsCompositedMediaBackend(platformBackend, dispatcher,
                PresentCompositedFrame);
        }
        return _compositorBackend;
    }

    // The compositor callback runs on the UI dispatcher. A fresh frame paints the
    // retained node without rebuilding the player/controls or issuing layout.
    internal void PresentCompositedFrame(Bitmap? frame)
    {
        if (!IsMounted)
        {
            frame?.Dispose();
            return;
        }
        var previous = _decodedFrame;
        _decodedFrame = frame;
        DisposeReleasedFrame(previous);
        if (frame is null)
        {
            // The controller exposes the latest native handle, but when a backend
            // falls back inside the same instance its original attachment is unchanged.
            if (_root.Current?.FirstChild is NativeViewHostElement video)
                video.SetHandle(MediaPlayer.CurrentHandle);
            Invalidate();
        }
        else if (_videoFrame.Current is null) Invalidate();
        RepaintVideo();
    }

    void RepaintVideo()
    {
        (_videoFrame.Current as DrawingSurfaceElement)?.InvalidatePaint();
        Root?.Host?.RequestFrame();
    }

    void PaintVideoFrame(DrawingSurfacePaintContext context)
    {
        var previous = _recordedFrame;
        _recordedFrame = _decodedFrame;
        DisposeReleasedFrame(previous);
        var bitmap = _recordedFrame ?? PosterSource;
        if (bitmap is null || bitmap.IsDisposed) return;
        var bounds = context.ContentBox;
        var stretch = MediaPlayer.Stretch;
        float sx = bounds.Width / bitmap.Width, sy = bounds.Height / bitmap.Height;
        float scale = stretch switch
        {
            VideoStretch.None => 1f,
            VideoStretch.UniformToFill => Math.Max(sx, sy),
            _ => Math.Min(sx, sy),
        };
        var w = bitmap.Width * scale;
        var h = bitmap.Height * scale;
        context.DrawingContext.DrawImage(bitmap, stretch == VideoStretch.Fill ? bounds :
            new Rect(bounds.Left + (bounds.Width - w) / 2, bounds.Top + (bounds.Height - h) / 2, w, h));
    }

    void RememberPresentedFrame(UIHost host)
    {
        if (!host.LastFrame.Rendered) return;
        var previous = _presentedFrame;
        if (_videoFrame.Current is null)
        {
            var recorded = _recordedFrame;
            _recordedFrame = _presentedFrame = null;
            if (!ReferenceEquals(previous, recorded)) DisposeReleasedFrame(recorded);
        }
        else _presentedFrame = _recordedFrame;
        DisposeReleasedFrame(previous);
    }

    void DisposeReleasedFrame(Bitmap? frame)
    {
        if (frame is not null && !ReferenceEquals(frame, _decodedFrame) &&
            !ReferenceEquals(frame, _recordedFrame) && !ReferenceEquals(frame, _presentedFrame))
            frame.Dispose();
    }

    void KeyDown(KeyEvent e)
    {
        if (e.Key == "Escape" && IsFullWindow) SetFull(false);
        else if (!AreTransportControlsEnabled || e.Target != e.CurrentTarget) return;
        else switch (e.Key)
        {
            case " ": MediaPlayer.TogglePlayPause(); break;
            case "ArrowLeft" when (TransportControls ?? _defaultControls).IsSeekEnabled: Seek(MediaPlayer.Position - TimeSpan.FromSeconds(10)); break;
            case "ArrowRight" when (TransportControls ?? _defaultControls).IsSeekEnabled: Seek(MediaPlayer.Position + TimeSpan.FromSeconds(30)); break;
            case "f" when (TransportControls ?? _defaultControls).IsFullWindowEnabled: SetFull(!IsFullWindow); break;
            default: return;
        }
        e.PreventDefault(); Show();
    }

    void Show()
    {
        if (!IsMounted) return;
        SetTransportHidden(false);
        _idle?.Cancel(); _idle?.Dispose(); _idle = null;
        if (AreTransportControlsEnabled && !_hoveringPanel && (TransportControls ?? _defaultControls).ShowAndHideAutomatically && MediaPlayer.IsPlaying)
        {
            _idle = new();
            _ = HideAfterDelay(_idle.Token);
        }
    }

    internal void SetTransportHidden(bool hidden)
    {
        _fading.Value = false;
        _hidden.Value = hidden;
    }

    bool CanAutoHide(CancellationToken token)
    {
        if (token.IsCancellationRequested || !IsMounted || _hoveringPanel || IsFullWindow ||
            !MediaPlayer.IsPlaying || !(TransportControls ?? _defaultControls).ShowAndHideAutomatically) return false;
        var focused = Root?.FocusManager.FocusedElement;
        return focused == null || _transport.Current?.IsInclusiveAncestorOf(focused) != true;
    }

    async Task HideAfterDelay(CancellationToken token)
    {
        var dispatcher = Root?.Host?.Dispatcher;
        if (dispatcher == null) return;
        try
        {
            await Task.Delay(3000, token).ConfigureAwait(false);
            dispatcher.Post(() =>
            {
                if (CanAutoHide(token)) _fading.Value = true;
            });
            await Task.Delay(167, token).ConfigureAwait(false);
            dispatcher.Post(() =>
            {
                if (!token.IsCancellationRequested && IsMounted && _fading.Peek())
                    SetTransportHidden(CanAutoHide(token));
            });
        }
        catch (OperationCanceledException) { }
    }

    protected override void OnUnmount()
    {
        _idle?.Cancel(); _idle?.Dispose(); _idle = null;
        _owned?.Dispose(); _owned = null;
        var unrecorded = _decodedFrame;
        _decodedFrame = null;
        DisposeReleasedFrame(unrecorded);
        // The host may retain the last successful DisplayList until its next
        // frame; let that list retain any already-recorded bitmaps on unmount.
        _recordedFrame = _presentedFrame = null;
    }
}

/// <summary>May also be bound directly to an external AwAUI audio or video controller.</summary>
public sealed partial class MediaTransportControls : Component
{
    public MediaController? Controller { get; set; }
    public bool IsCompact { get; set; }
    public bool IsSeekBarVisible { get; set; } = true;
    public bool IsSeekEnabled { get; set; } = true;
    public bool IsVolumeButtonVisible { get; set; } = true;
    public bool IsVolumeEnabled { get; set; } = true;
    public bool IsZoomButtonVisible { get; set; } = true;
    public bool IsZoomEnabled { get; set; } = true;
    public bool IsFullWindowButtonVisible { get; set; } = true;
    public bool IsFullWindowEnabled { get; set; } = true;
    public bool IsStopButtonVisible { get; set; }
    public bool IsStopEnabled { get; set; }
    public bool IsRepeatButtonVisible { get; set; }
    public bool IsRepeatEnabled { get; set; }
    public bool IsPlaybackRateButtonVisible { get; set; }
    public bool IsPlaybackRateEnabled { get; set; }
    public bool IsSkipBackwardButtonVisible { get; set; }
    public bool IsSkipBackwardEnabled { get; set; }
    public bool IsSkipForwardButtonVisible { get; set; }
    public bool IsSkipForwardEnabled { get; set; }
    public bool IsFastRewindButtonVisible { get; set; }
    public bool IsFastRewindEnabled { get; set; }
    public bool IsFastForwardButtonVisible { get; set; }
    public bool IsFastForwardEnabled { get; set; }
    public bool IsPreviousTrackButtonVisible { get; set; }
    public bool IsNextTrackButtonVisible { get; set; }
    public bool ShowAndHideAutomatically { get; set; } = true;
    bool _isFullWindow;
    public bool IsFullWindow { get => _isFullWindow; set { if (_isFullWindow == value) return; _isFullWindow = value; Invalidate(); } }
    public Action? FullWindowRequested { get; set; }
    internal Action? StretchChanged { get; set; }
    public Action? PreviousTrackRequested { get; set; }
    public Action? NextTrackRequested { get; set; }
    readonly State<bool> _volumeOpen = new(false);

    protected override Node Build()
    {
        var player = Controller;
        UseEffect(() =>
        {
            if (player is null) return null;
            void Update<T>(T _) { if (IsMounted) Invalidate(); }
            player.PositionChanged += Update;
            player.DurationChanged += Update;
            player.StateChanged += Update;
            player.BufferingChanged += Update;
            return () =>
            {
                player.PositionChanged -= Update;
                player.DurationChanged -= Update;
                player.StateChanged -= Update;
                player.BufferingChanged -= Update;
            };
        }, player);
        var panel = new Div { Class = "fl-transport", Role = Role.Group, AriaLabel = "媒体播放控件" };
        if (player is null) return panel;
        bool ready = player.Source != null && player.State is not (MediaPlaybackState.Error or MediaPlaybackState.Disposed);
        bool seek = ready && player.Duration > TimeSpan.Zero;
        bool playing = player.IsPlaying || player.IsBuffering;
        if (player.State == MediaPlaybackState.Error) panel.Children.Add(new UIText(player.LastErrorMessage) { Style = "font-size:12px;padding:8px;" });
        else if (player.IsBuffering || player.State == MediaPlaybackState.Opening)
            panel.Children.Add(new Div { Class = "fl-media-buffer", AriaLabel = "正在缓冲" });
        var commands = new Div { Class = "fl-transport-row" };
        var timeline = new UISlider
        {
            Minimum = 0, Maximum = Math.Max(.01, player.Duration.TotalSeconds), SmallChange = .01,
            Value = player.Position.TotalSeconds, ValueChanged = v => player.Seek(TimeSpan.FromSeconds(v)),
            AriaLabel = "播放进度", IsEnabled = IsSeekEnabled && seek, Style = "flex:1;min-width:80px;"
        };
        if (IsSeekBarVisible && !IsCompact)
        {
            panel.Children.Add(new Div { Class = "fl-transport-row", Children = [timeline] });
            panel.Children.Add(new Div { Class = "fl-transport-times", Children = [new UIText(Time(player.Position)), new UIText(seek ? Time(player.Duration - player.Position) : "")] });
        }
        void Add(string glyph, string label, bool enabled, Action action, bool active = false, bool text = false)
        {
            commands.Children.Add(new UIButton
            {
                Class = active ? "fl-media-tool selected" : "fl-media-tool", AriaLabel = label, Disabled = !enabled,
                Children = [new UIText(glyph) { Style = text ? "font-size:12px;" : "font-family:'Segoe Fluent Icons','Segoe MDL2 Assets';font-size:16px;" }],
                OnClick = _ => { action(); Invalidate(); }
            });
        }
        void Skip(int seconds) => player.Seek(player.Position + TimeSpan.FromSeconds(seconds));
        if (IsPreviousTrackButtonVisible) Add("\uE892", "上一首", PreviousTrackRequested != null, () => PreviousTrackRequested?.Invoke());
        if (IsFastRewindButtonVisible) Add("\uEB9E", "快退", seek && IsFastRewindEnabled, () => Skip(-5));
        if (IsSkipBackwardButtonVisible) Add("\uED3C", "后退 10 秒", seek && IsSkipBackwardEnabled, () => Skip(-10));
        Add(playing ? "\uE769" : "\uE768", playing ? "暂停" : "播放", ready, () =>
        {
            if (player.State == MediaPlaybackState.Completed) player.Seek(TimeSpan.Zero);
            player.TogglePlayPause();
        });
        if (IsCompact && IsSeekBarVisible) commands.Children.Add(timeline);
        if (IsStopButtonVisible) Add("\uE71A", "停止", ready && IsStopEnabled, player.Stop);
        if (IsSkipForwardButtonVisible) Add("\uED3D", "前进 30 秒", seek && IsSkipForwardEnabled, () => Skip(30));
        if (IsFastForwardButtonVisible) Add("\uEB9D", "快进", seek && IsFastForwardEnabled, () => Skip(5));
        if (IsNextTrackButtonVisible) Add("\uE893", "下一首", NextTrackRequested != null, () => NextTrackRequested?.Invoke());
        if (IsRepeatButtonVisible) Add("\uE8EE", "循环", IsRepeatEnabled, () => player.IsLooping = !player.IsLooping, player.IsLooping);
        if (IsVolumeButtonVisible) Add(player.IsMuted || player.Volume == 0 ? "\uE74F" : "\uE767", "音量", IsVolumeEnabled, () => _volumeOpen.Value = !_volumeOpen.Peek(), _volumeOpen.Value);
        if (IsPlaybackRateButtonVisible) Add($"{player.PlaybackRate:0.##}×", "切换播放速度", IsPlaybackRateEnabled,
            () => player.PlaybackRate = player.PlaybackRate switch { < 1 => 1, < 1.25 => 1.25, < 1.5 => 1.5, < 2 => 2, _ => .5 }, text: true);
        if (IsZoomButtonVisible) Add("\uE71E", "缩放", IsZoomEnabled, () =>
        {
            player.Stretch = player.Stretch == VideoStretch.Uniform ? VideoStretch.UniformToFill : VideoStretch.Uniform;
            StretchChanged?.Invoke();
        }, player.Stretch == VideoStretch.UniformToFill);
        if (IsFullWindowButtonVisible) Add(IsFullWindow ? "\uE73F" : "\uE740", IsFullWindow ? "退出全窗口" : "全窗口", IsFullWindowEnabled && FullWindowRequested != null, () => FullWindowRequested?.Invoke());
        panel.Children.Add(commands);
        if (IsVolumeButtonVisible && IsVolumeEnabled && _volumeOpen.Value)
        {
            commands = new Div { Class = "fl-transport-row" };
            Add(player.IsMuted ? "\uE74F" : "\uE767", "切换静音", true, () => player.IsMuted = !player.IsMuted);
            commands.Children.Add(new UISlider { AriaLabel = "音量", Style = "width:160px;", Value = player.Volume * 100,
                ValueChanged = v => { player.Volume = v / 100; player.IsMuted = false; Invalidate(); } });
            commands.Children.Add(new UIText($"{player.Volume:P0}"));
            panel.Children.Add(commands);
        }
        return panel;
    }

    static string Time(TimeSpan value) => value <= TimeSpan.Zero ? "0:00" : value.TotalHours >= 1 ? $"{(int)value.TotalHours}:{value.Minutes:00}:{value.Seconds:00}" : $"{value.Minutes}:{value.Seconds:00}";
}
