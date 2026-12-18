using System;
using System.Globalization;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Media;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// Lays out a retained video surface above custom or opt-in native AwA transport controls.
/// The host supplies the playback session and presents decoded frames; this control never owns that session.
/// </summary>
public sealed partial class MediaPlayerElement : Control
{
    public static readonly StyledProperty<Control?> TransportControlsProperty =
        AvaloniaProperty.Register<MediaPlayerElement, Control?>(nameof(TransportControls));
    public static readonly StyledProperty<bool> AreTransportControlsEnabledProperty =
        AvaloniaProperty.Register<MediaPlayerElement, bool>(nameof(AreTransportControlsEnabled));
    public static readonly StyledProperty<double> PreferredHeightProperty =
        AvaloniaProperty.Register<MediaPlayerElement, double>(nameof(PreferredHeight), 340,
            validate: height => height > 0 && double.IsFinite(height));

    public static readonly StyledProperty<MediaPlaybackController?> ControllerProperty =
        AvaloniaProperty.Register<MediaPlayerElement, MediaPlaybackController?>(nameof(Controller));
    public static readonly StyledProperty<bool> UseDefaultTransportControlsProperty =
        AvaloniaProperty.Register<MediaPlayerElement, bool>(nameof(UseDefaultTransportControls));

    private const double MaxTransportFraction = .5;
    private MediaTransportControls? _defaultTransport;
    private readonly global::Avalonia.Controls.Border _surface;
    private readonly NativeScrollViewer _transport;

    static MediaPlayerElement()
    {
        AffectsMeasure<MediaPlayerElement>(TransportControlsProperty, AreTransportControlsEnabledProperty, PreferredHeightProperty, UseDefaultTransportControlsProperty);
        ClipToBoundsProperty.OverrideDefaultValue<MediaPlayerElement>(true);
    }

    public MediaPlayerElement() : this(new VideoFramePresenter()) { }

    /// <summary>Uses an existing frame presenter. It must not be parented or have a fixed pixel budget.</summary>
    public MediaPlayerElement(VideoFramePresenter presenter)
    {
        ArgumentNullException.ThrowIfNull(presenter);
        Presenter = presenter;
        _surface = new global::Avalonia.Controls.Border
        {
            Name = "PART_VideoSurface", ClipToBounds = true, Background = Brushes.Black, Child = presenter,
        };
        _transport = new NativeScrollViewer
        {
            Name = "PART_TransportScrollViewer", ClipToBounds = true, IsVisible = false,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        };
        var chinese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
        AutomationProperties.SetName(_transport, chinese ? "媒体播放控件" : "Media transport controls");
        foreach (var control in new Control[] { _surface, _transport })
        {
            LogicalChildren.Add(control);
            VisualChildren.Add(control);
        }
    }

    /// <summary>Send decoded frames here on the UI thread, independently of transport layout.</summary>
    public VideoFramePresenter Presenter { get; }

    /// <summary>Supply wrapping or vertically stacked controls so all commands are reachable by scrolling.</summary>
    public Control? TransportControls { get => GetValue(TransportControlsProperty); set => SetValue(TransportControlsProperty, value); }

    /// <summary>When false, transport controls are hidden and video may use the complete height.</summary>
    public bool AreTransportControlsEnabled { get => GetValue(AreTransportControlsEnabledProperty); set => SetValue(AreTransportControlsEnabledProperty, value); }

    /// <summary>Natural height when the parent supplies no vertical limit, such as inside a scrolling page.</summary>
    public double PreferredHeight { get => GetValue(PreferredHeightProperty); set => SetValue(PreferredHeightProperty, value); }

    /// <summary>A caller-owned controller. Removing or unloading this element does not dispose it.</summary>
    public MediaPlaybackController? Controller { get => GetValue(ControllerProperty); set => SetValue(ControllerProperty, value); }

    /// <summary>Uses the built-in transport when enabled and no caller-supplied TransportControls are present.</summary>
    public bool UseDefaultTransportControls { get => GetValue(UseDefaultTransportControlsProperty); set => SetValue(UseDefaultTransportControlsProperty, value); }

    public bool Play() => Controller?.Play() ?? false;
    public bool Pause() => Controller?.Pause() ?? false;
    public bool Stop() => Controller?.Stop() ?? false;
    public bool Seek(TimeSpan position) => Controller?.Seek(position) ?? false;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        OnFullWindowPropertyChanged(change);
        if (change.Property == TransportControlsProperty || change.Property == AreTransportControlsEnabledProperty ||
            change.Property == UseDefaultTransportControlsProperty || change.Property == ControllerProperty)
            ApplyTransport();
    }

    private void ApplyTransport()
    {
        var controls = TransportControls;
        var useDefault = controls is null && AreTransportControlsEnabled && UseDefaultTransportControls;
        if (useDefault)
        {
            _defaultTransport ??= new MediaTransportControls();
            _defaultTransport.Controller = IsFullWindow ? null : Controller;
            _defaultTransport.ConfigureFullWindowAction(IsFullWindowEnabled ? () => TryEnterFullWindow() : null, isFullWindow: false);
            controls = _defaultTransport;
        }
        else if (_defaultTransport is not null)
        {
            _defaultTransport.Controller = null;
        }
        _transport.Content = controls;
        _transport.IsVisible = !IsFullWindow && AreTransportControlsEnabled && controls is not null;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var height = double.IsFinite(availableSize.Height) ? availableSize.Height : PreferredHeight;
        var transportHeight = MeasureTransport(availableSize.Width, height);
        _surface.Measure(new Size(availableSize.Width, height - transportHeight));
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width
            : Math.Max(_surface.DesiredSize.Width, _transport.IsVisible ? _transport.DesiredSize.Width : 0);
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var transportHeight = MeasureTransport(finalSize.Width, finalSize.Height);
        var videoHeight = finalSize.Height - transportHeight;
        var video = new Size(finalSize.Width, videoHeight);
        _surface.Measure(video);
        _surface.Arrange(new Rect(video));
        if (_transport.IsVisible)
            _transport.Arrange(new Rect(0, videoHeight, finalSize.Width, transportHeight));
        return finalSize;
    }

    private double MeasureTransport(double width, double height)
    {
        if (!_transport.IsVisible) return 0;
        var maximum = height * MaxTransportFraction;
        _transport.Measure(new Size(width, maximum));
        return Math.Min(maximum, _transport.DesiredSize.Height);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new PlayerPeer(this);

    private sealed class PlayerPeer(MediaPlayerElement owner) : ControlAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(MediaPlayerElement);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string? GetNameCore() => base.GetNameCore() ??
            (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? "媒体播放器" : "Media player");
    }
}
