using System;
using System.Globalization;
using System.Linq;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;

namespace AwA.FluentUI.Avalonia;

public sealed partial class MediaPlayerElement
{
    public static readonly StyledProperty<bool> IsFullWindowEnabledProperty =
        AvaloniaProperty.Register<MediaPlayerElement, bool>(nameof(IsFullWindowEnabled));
    public static readonly DirectProperty<MediaPlayerElement, bool> IsFullWindowProperty =
        AvaloniaProperty.RegisterDirect<MediaPlayerElement, bool>(nameof(IsFullWindow), owner => owner.IsFullWindow);

    private FullWindowHost? _fullWindowHost;
    private OverlayLayer? _fullWindowLayer;
    private InputElement? _returnFocus;
    private Visual[]? _observedAncestors;
    private IDisposable? _fullWindowFocusValue;
    private bool _isFullWindow;

    /// <summary>
    /// Enables the content-only overlay in this TopLevel. The overlay mirrors the retained bitmap
    /// and optionally provides a fresh built-in transport. Custom TransportControls cannot be
    /// presented in full window without reparenting and therefore prevent entering this mode.
    /// </summary>
    public bool IsFullWindowEnabled { get => GetValue(IsFullWindowEnabledProperty); set => SetValue(IsFullWindowEnabledProperty, value); }
    public bool IsFullWindow => _isFullWindow;

    /// <summary>Enters the native overlay without changing the operating system window state.</summary>
    public bool TryEnterFullWindow()
    {
        Dispatcher.UIThread.VerifyAccess();
        if (IsFullWindow) return true;
        if (!IsFullWindowEnabled || !IsEffectivelyEnabled || !IsEffectivelyVisible || TransportControls is not null ||
            TopLevel.GetTopLevel(this) is not { } owner ||
            OverlayLayer.GetOverlayLayer(this) is not { } layer ||
            !ReferenceEquals(TopLevel.GetTopLevel(layer), owner))
            return false;
        foreach (var item in layer.Children)
            if (item is FullWindowHost) return false;

        var host = new FullWindowHost(this);
        _returnFocus = owner.FocusManager?.GetFocusedElement() as InputElement;
        _fullWindowHost = host;
        _fullWindowLayer = layer;
        layer.Children.Add(host);
        _observedAncestors = this.GetVisualAncestors().ToArray();
        foreach (var ancestor in _observedAncestors)
            ancestor.PropertyChanged += OnFullWindowAncestorChanged;
        SetAndRaise(IsFullWindowProperty, ref _isFullWindow, true);
        _surface.IsVisible = false;
        ApplyTransport();
        host.Refresh();
        Dispatcher.UIThread.Post(() =>
        {
            var current = owner.FocusManager?.GetFocusedElement();
            if (ReferenceEquals(_fullWindowHost, host) && ReferenceEquals(TopLevel.GetTopLevel(host), owner) &&
                (current is null || ReferenceEquals(current, _returnFocus)) &&
                (current is not Visual focused || ReferenceEquals(TopLevel.GetTopLevel(focused), owner)))
                host.Focus(NavigationMethod.Unspecified);
        }, DispatcherPriority.Loaded);
        return true;
    }

    /// <summary>Returns to the original layout, restoring previous focus only in this TopLevel.</summary>
    public bool ExitFullWindow()
    {
        Dispatcher.UIThread.VerifyAccess();
        return ExitFullWindow(restoreFocus: true);
    }

    private bool ExitFullWindow(bool restoreFocus)
    {
        if (_fullWindowHost is not { } host || _fullWindowLayer is not { } layer) return false;
        var owner = TopLevel.GetTopLevel(host);
        var keyboardFocus = owner?.FocusManager?.GetFocusedElement() as Visual;
        bool restore = restoreFocus && keyboardFocus is not null &&
            (ReferenceEquals(keyboardFocus, host) || host.IsVisualAncestorOf(keyboardFocus));
        var target = _returnFocus;
        _fullWindowHost = null;
        _fullWindowLayer = null;
        _returnFocus = null;
        if (_observedAncestors is { } ancestors)
            foreach (var ancestor in ancestors)
                ancestor.PropertyChanged -= OnFullWindowAncestorChanged;
        _observedAncestors = null;
        host.Release();
        layer.Children.Remove(host);
        SetAndRaise(IsFullWindowProperty, ref _isFullWindow, false);
        _surface.IsVisible = true;
        ApplyTransport();
        if (restore && owner is not null)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (_fullWindowHost is not null || !ReferenceEquals(TopLevel.GetTopLevel(this), owner)) return;
                var current = owner.FocusManager?.GetFocusedElement();
                if (current is not null && !ReferenceEquals(current, this) &&
                    current is Visual visual && !host.IsVisualAncestorOf(visual) && !ReferenceEquals(current, host))
                    return; // Focus has deliberately moved to another control; do not take it back.
                if (target is { IsEffectivelyEnabled: true, IsEffectivelyVisible: true } &&
                    ReferenceEquals(TopLevel.GetTopLevel(target), owner))
                {
                    target.Focus(NavigationMethod.Unspecified);
                }
                else if (IsFullWindowEnabled && IsEffectivelyEnabled && IsEffectivelyVisible)
                {
                    Focus(NavigationMethod.Unspecified);
                }
            }, DispatcherPriority.Loaded);
        }
        return true;
    }

    private void OnFullWindowAncestorChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty && sender is Visual { IsVisible: false })
            ExitFullWindow(restoreFocus: false);
    }

    private void OnFullWindowPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (_surface is null) return; // Property callbacks may run during native construction.
        if (change.Property == IsFullWindowEnabledProperty)
        {
            if (IsFullWindowEnabled)
                _fullWindowFocusValue ??= SetValue(FocusableProperty, true, BindingPriority.Style);
            else
            {
                ExitFullWindow(restoreFocus: true);
                _fullWindowFocusValue?.Dispose();
                _fullWindowFocusValue = null;
            }
            ApplyTransport();
        }
        if (change.Property == TransportControlsProperty && TransportControls is not null)
            ExitFullWindow(restoreFocus: true);
        if ((change.Property == IsEffectivelyEnabledProperty && !IsEffectivelyEnabled) ||
            (change.Property == IsVisibleProperty && !IsVisible))
            ExitFullWindow(restoreFocus: false);
        if (change.Property == ControllerProperty || change.Property == AreTransportControlsEnabledProperty ||
            change.Property == UseDefaultTransportControlsProperty)
            _fullWindowHost?.Refresh();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        ExitFullWindow(restoreFocus: false);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && ReferenceEquals(e.Source, this) && e.Key == Key.F && e.KeyModifiers == KeyModifiers.None &&
            AreTransportControlsEnabled && TryEnterFullWindow())
            e.Handled = true;
    }

    private sealed class FullWindowHost : Control
    {
        private readonly MediaPlayerElement _owner;
        private readonly Image _mirror;
        private readonly global::Avalonia.Controls.Border _video;
        private readonly NativeScrollViewer _scroll;
        private readonly MediaTransportControls _commands;
        private readonly Button _cornerExit;
        private readonly IDisposable[] _bindings;

        public FullWindowHost(MediaPlayerElement owner)
        {
            _owner = owner;
            Name = "PART_MediaFullWindow";
            Focusable = true;
            ClipToBounds = true;
            KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
            var chinese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
            AutomationProperties.SetName(this, chinese ? "\u5a92\u4f53\u64ad\u653e\u5668\u5168\u7a97\u53e3" : "Media player full window");
            _mirror = new Image { Name = "PART_MediaFullWindowFrame", IsHitTestVisible = false };
            AutomationProperties.SetAccessibilityView(_mirror, AccessibilityView.Raw);
            _bindings = [
                _mirror.Bind(Image.SourceProperty, new Binding(nameof(VideoFramePresenter.Source)) { Source = owner.Presenter }),
                _mirror.Bind(Image.StretchProperty, new Binding(nameof(VideoFramePresenter.Stretch)) { Source = owner.Presenter }),
                _mirror.Bind(Image.StretchDirectionProperty, new Binding(nameof(VideoFramePresenter.StretchDirection)) { Source = owner.Presenter }),
            ];
            owner.Presenter.FrameInvalidated += OnFrameInvalidated;
            _video = new global::Avalonia.Controls.Border { Child = _mirror, Background = Brushes.Black, ClipToBounds = true };
            _commands = new MediaTransportControls();
            _commands.ConfigureFullWindowAction(() => owner.ExitFullWindow(), isFullWindow: true);
            _scroll = new NativeScrollViewer
            {
                Name = "PART_MediaFullWindowTransport", Content = _commands, ClipToBounds = true,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            };
            _cornerExit = new Button(chinese ? "\u9000\u51fa\u5168\u7a97\u53e3" : "Exit full window") { Name = "PART_MediaFullWindowExit" };
            _cornerExit.Click += (_, _) => owner.ExitFullWindow();
            foreach (var control in new Control[] { _video, _scroll, _cornerExit })
            {
                LogicalChildren.Add(control);
                VisualChildren.Add(control);
            }
        }

        public void Refresh()
        {
            bool show = _owner.AreTransportControlsEnabled && _owner.UseDefaultTransportControls;
            _commands.Controller = show ? _owner.Controller : null;
            _scroll.IsVisible = show;
            _cornerExit.IsVisible = !show;
            InvalidateMeasure();
        }

        public void Release()
        {
            _owner.Presenter.FrameInvalidated -= OnFrameInvalidated;
            _commands.Controller = null;
            foreach (var binding in _bindings) binding.Dispose();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var fallback = TopLevel.GetTopLevel(this)?.ClientSize ?? default;
            var size = new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : fallback.Width,
                double.IsFinite(availableSize.Height) ? availableSize.Height : fallback.Height);
            var cappedTransport = MeasureCommands(size);
            _video.Measure(new Size(size.Width, size.Height - cappedTransport));
            if (_cornerExit.IsVisible) _cornerExit.Measure(size);
            return size;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var cappedTransport = MeasureCommands(finalSize);
            var videoHeight = finalSize.Height - cappedTransport;
            _video.Arrange(new Rect(0, 0, finalSize.Width, videoHeight));
            if (_scroll.IsVisible)
                _scroll.Arrange(new Rect(0, videoHeight, finalSize.Width, cappedTransport));
            if (_cornerExit.IsVisible)
            {
                var size = _cornerExit.DesiredSize;
                _cornerExit.Arrange(new Rect(Math.Max(0, finalSize.Width - size.Width - 12),
                    Math.Min(12, finalSize.Height), size.Width, size.Height));
            }
            return finalSize;
        }

        private double MeasureCommands(Size size)
        {
            if (!_scroll.IsVisible) return 0;
            double cap = size.Height * MaxTransportFraction;
            _scroll.Measure(new Size(size.Width, cap));
            return Math.Min(cap, _scroll.DesiredSize.Height);
        }

        private void OnFrameInvalidated(object? sender, EventArgs e) => _mirror.InvalidateVisual();

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled || e.KeyModifiers != KeyModifiers.None) return;
            if (e.Key == Key.Escape || (e.Key == Key.F && ReferenceEquals(e.Source, this)))
                e.Handled = _owner.ExitFullWindow();
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (!e.Handled && ReferenceEquals(e.Source, _video))
                Focus(NavigationMethod.Pointer);
        }

        protected override AutomationPeer OnCreateAutomationPeer() => new HostPeer(this);

        private sealed class HostPeer(FullWindowHost owner) : ControlAutomationPeer(owner)
        {
            protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
            protected override string GetClassNameCore() => nameof(MediaPlayerElement);
        }
    }
}
