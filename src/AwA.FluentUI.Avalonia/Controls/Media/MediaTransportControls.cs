using System;
using System.Globalization;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia;

/// <summary>Native AwA playback controls for an external Avalonia MediaPlaybackController.</summary>
public sealed class MediaTransportControls : ContentControl
{
    public static readonly StyledProperty<MediaPlaybackController?> ControllerProperty =
        AvaloniaProperty.Register<MediaTransportControls, MediaPlaybackController?>(nameof(Controller));
    public static readonly StyledProperty<bool> IsSeekEnabledProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsSeekEnabled), true);
    public static readonly StyledProperty<bool> IsStopButtonVisibleProperty =
        AvaloniaProperty.Register<MediaTransportControls, bool>(nameof(IsStopButtonVisible), true);

    private static readonly Geometry PlayGlyph = Geometry.Parse("M4,2 L14,8 L4,14 Z");
    private static readonly Geometry PauseGlyph = Geometry.Parse("M3,2 H6 V14 H3 Z M10,2 H13 V14 H10 Z");
    private static readonly Geometry StopGlyph = Geometry.Parse("M3,3 H13 V13 H3 Z");

    private readonly Border _plate;
    private readonly Button _playPause, _stop, _fullWindow;
    private readonly PathIcon _fullWindowIcon;
    private Action? _fullWindowAction;
    private readonly PathIcon _playPauseIcon;
    private readonly Slider _seek;
    private readonly TextBlock _elapsed, _duration, _error;
    private MediaPlaybackController? _subscribed;
    private IPointer? _editingPointer;
    private MediaPlaybackController? _editingController;
    private long _editingSession;
    private bool _attached, _pauseAction;
    private string? _lastPlayLabel;

    static MediaTransportControls()
    {
        TemplateProperty.OverrideDefaultValue<MediaTransportControls>(new FuncControlTemplate<MediaTransportControls>((owner, scope) =>
        {
            var presenter = new ContentPresenter { Name = "PART_ContentPresenter" };
            presenter.Bind(ContentPresenter.ContentProperty, new Binding(nameof(Content)) { Source = owner });
            scope.Register(presenter.Name!, presenter);
            return presenter;
        }));
    }

    public MediaTransportControls()
    {
        _playPauseIcon = new PathIcon { Width = 16, Height = 16, Data = PlayGlyph };
        _playPause = CreateButton("PART_PlayPause", _playPauseIcon);
        _stop = CreateButton("PART_Stop", new PathIcon { Width = 16, Height = 16, Data = StopGlyph });
        _fullWindowIcon = new PathIcon { Width = 16, Height = 16 };
        _fullWindow = CreateButton("PART_FullWindow", _fullWindowIcon);
        _fullWindow.IsVisible = false;
        _fullWindow.Click += (_, _) => _fullWindowAction?.Invoke();
        AutomationProperties.SetName(_stop, Label("Stop", "\u505c\u6b62"));
        AutomationProperties.SetName(this, Label("Media transport controls", "\u5a92\u4f53\u64ad\u653e\u63a7\u4ef6"));
        _seek = new Slider { Name = "PART_Seek", Minimum = 0, Maximum = 1, SmallChange = 1, LargeChange = 10 };
        AutomationProperties.SetName(_seek, Label("Playback position", "\u64ad\u653e\u4f4d\u7f6e"));
        _seek.ValueCommitted += (_, change) =>
        {
            if (_editingPointer is not null && (!ReferenceEquals(Controller, _editingController) ||
                    Controller?.SessionVersion != _editingSession))
                return;
            Controller?.Seek(TimeSpan.FromSeconds(change.NewValue));
        };
        _seek.AddHandler(PointerPressedEvent, BeginSeek, RoutingStrategies.Tunnel);
        _seek.AddHandler(PointerReleasedEvent, FinishSeek, RoutingStrategies.Tunnel, handledEventsToo: true);
        _seek.AddHandler(PointerCaptureLostEvent, LoseSeek, RoutingStrategies.Direct | RoutingStrategies.Bubble,
            handledEventsToo: true);
        _playPause.Click += (_, _) => { if (_pauseAction) Controller?.Pause(); else Controller?.Play(); };
        _stop.Click += (_, _) => Controller?.Stop();

        _elapsed = new TextBlock { Name = "PART_Elapsed", FontSize = 12 };
        _duration = new TextBlock { Name = "PART_Duration", FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right };
        _error = new TextBlock { Name = "PART_MediaError", IsVisible = false, TextWrapping = TextWrapping.Wrap, FontSize = 12 };
        var timeRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), Margin = new Thickness(7, 0, 7, 2) };
        Grid.SetColumn(_duration, 1);
        timeRow.Children.Add(_elapsed);
        timeRow.Children.Add(_duration);
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 4,
            Children = { _playPause, _stop, _fullWindow },
        };
        _plate = new Border
        {
            Padding = new Thickness(8, 3), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
            Child = new StackPanel { Spacing = 2, Children = { _seek, timeRow, buttons, _error } },
        };
        Content = _plate;
        ActualThemeVariantChanged += (_, _) => Paint();
        ResourcesChanged += (_, _) => Paint();
        Paint();
        RefreshTransport();
    }

    internal void ConfigureFullWindowAction(Action? action, bool isFullWindow)
    {
        _fullWindowAction = action;
        _fullWindow.IsVisible = action is not null;
        if (action is null) return;
        _fullWindowIcon.Data = Geometry.Parse(isFullWindow
            ? "M1,6 H6 V1 H5 V5 H1 Z M10,1 H11 V5 H15 V6 H10 Z M1,10 H6 V15 H5 V11 H1 Z M10,10 H15 V11 H11 V15 H10 Z"
            : "M1,1 H6 V2 H2 V6 H1 Z M10,1 H15 V6 H14 V2 H10 Z M1,10 H2 V14 H6 V15 H1 Z M14,10 H15 V15 H10 V14 H14 Z");
        AutomationProperties.SetName(_fullWindow, isFullWindow
            ? Label("Exit full window", "\u9000\u51fa\u5168\u7a97\u53e3")
            : Label("Enter full window", "\u8fdb\u5165\u5168\u7a97\u53e3"));
    }

    public MediaPlaybackController? Controller { get => GetValue(ControllerProperty); set => SetValue(ControllerProperty, value); }
    public bool IsSeekEnabled { get => GetValue(IsSeekEnabledProperty); set => SetValue(IsSeekEnabledProperty, value); }
    public bool IsStopButtonVisible { get => GetValue(IsStopButtonVisibleProperty); set => SetValue(IsStopButtonVisibleProperty, value); }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        ChangeSubscription();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        _editingPointer = null;
        _editingController = null;
        ChangeSubscription();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_plate is null) return;
        if (change.Property == ControllerProperty)
        {
            ChangeSubscription();
        }
        else if (change.Property == IsSeekEnabledProperty || change.Property == IsStopButtonVisibleProperty)
            RefreshTransport();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new TransportPeer(this);

    private sealed class TransportPeer(MediaTransportControls owner) : ContentControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetClassNameCore() => nameof(MediaTransportControls);
        protected override bool IsControlElementCore() => true;
        protected override bool IsContentElementCore() => true;
    }

    private void ChangeSubscription()
    {
        var wanted = _attached && Controller is { IsDisposed: false } ? Controller : null;
        if (!ReferenceEquals(wanted, _subscribed))
        {
            if (_subscribed is { } old) old.PlaybackChanged -= OnPlaybackChanged;
            _subscribed = wanted;
            if (_subscribed is { } current) current.PlaybackChanged += OnPlaybackChanged;
        }
        RefreshTransport();
    }

    private void OnPlaybackChanged(object? sender, MediaPlaybackChangedEventArgs e)
    {
        if (!ReferenceEquals(sender, _subscribed)) return;
        if (e.Current.State == MediaPlaybackState.Disposed) ChangeSubscription();
        else RefreshTransport();
    }

    private void BeginSeek(object? sender, PointerPressedEventArgs e)
    {
        if (_editingPointer is null && _seek.IsEffectivelyEnabled &&
            e.GetCurrentPoint(_seek).Properties.IsLeftButtonPressed && Controller is { } owner)
        {
            _editingPointer = e.Pointer;
            _editingController = owner;
            _editingSession = owner.SessionVersion;
        }
    }

    private void FinishSeek(object? sender, PointerReleasedEventArgs e)
    {
        if (ReferenceEquals(_editingPointer, e.Pointer) && e.InitialPressMouseButton == MouseButton.Left)
            FinishSeek();
    }

    private void LoseSeek(object? sender, PointerCaptureLostEventArgs e)
    {
        if (ReferenceEquals(_editingPointer, e.Pointer)) FinishSeek();
    }

    private void FinishSeek()
    {
        var ended = _editingPointer;
        // Let the slider's native committed-pointer event run before release/repaint.
        Dispatcher.UIThread.Post(() =>
        {
            if (!ReferenceEquals(_editingPointer, ended)) return;
            _editingPointer = null;
            _editingController = null;
            if (_attached) RefreshTransport();
        });
    }

    private void RefreshTransport()
    {
        var s = Controller?.Snapshot ?? default;
        _playPause.IsEnabled = MediaPlaybackController.CanPlay(s) || MediaPlaybackController.CanPause(s);
        _stop.IsVisible = IsStopButtonVisible;
        _stop.IsEnabled = MediaPlaybackController.CanStop(s);
        _pauseAction = s.IsPlaying;
        var playLabel = _pauseAction ? Label("Pause", "\u6682\u505c") : Label("Play", "\u64ad\u653e");
        if (_lastPlayLabel != playLabel)
        {
            _lastPlayLabel = playLabel;
            _playPauseIcon.Data = _pauseAction ? PauseGlyph : PlayGlyph;
            AutomationProperties.SetName(_playPause, playLabel);
        }
        _seek.IsEnabled = IsSeekEnabled && MediaPlaybackController.CanSeek(s);
        if (_editingPointer is null || !_seek.IsEnabled)
        {
            _seek.Maximum = s.Duration > TimeSpan.Zero ? s.Duration.TotalSeconds : 1;
            _seek.SetCurrentValue(RangeBase.ValueProperty, Math.Min(_seek.Maximum, s.Position.TotalSeconds));
        }
        _elapsed.Text = FormatTime(s.Position);
        _duration.Text = s.Duration > TimeSpan.Zero ? FormatTime(s.Duration) : "--:--";
        _error.Text = s.State == MediaPlaybackState.Error ? s.ErrorMessage ?? Label("Playback failed", "\u64ad\u653e\u5931\u8d25") : null;
        _error.IsVisible = _error.Text is not null;
    }

    private void Paint()
    {
        var dark = ActualThemeVariant == ThemeVariant.Dark || ActualThemeVariant?.InheritVariant == ThemeVariant.Dark;
        _plate.Background = FindBrush("SolidBackgroundFillColorSecondaryBrush", dark ? "#2C2C2C" : "#F3F3F3");
        _plate.BorderBrush = FindBrush("CardStrokeColorDefaultBrush", dark ? "#1AFFFFFF" : "#16000000");
    }

    private IBrush FindBrush(string key, string fallback) =>
        this.TryFindResource(key, ActualThemeVariant, out var value) && value is IBrush brush ? brush : Brush.Parse(fallback);

    private static Button CreateButton(string name, PathIcon icon) =>
        new(icon) { Name = name, Width = 40, Height = 40, MinWidth = 0, Padding = default, IsSubtle = true };
    private static string Label(string english, string chinese) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? chinese : english;
    private static string FormatTime(TimeSpan time) => time.TotalHours >= 1
        ? FormattableString.Invariant($"{(long)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}") : time.ToString(@"m\:ss", CultureInfo.InvariantCulture);
}
