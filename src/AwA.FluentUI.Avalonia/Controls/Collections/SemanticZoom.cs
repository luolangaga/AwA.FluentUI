using System;
using System.Threading;
using System.Threading.Tasks;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeTextBox = global::Avalonia.Controls.TextBox;
using NativeComboBox = global::Avalonia.Controls.ComboBox;
using NativeAutoCompleteBox = global::Avalonia.Controls.AutoCompleteBox;

namespace AwA.FluentUI.Avalonia;

/// <summary>Switches between detail and overview controls without recreating or replacing either view.</summary>
/// <remarks>Group mapping and scroll synchronization remain the responsibility of the supplied views.</remarks>
public sealed class SemanticZoom : Grid
{
    public static readonly StyledProperty<Control?> ZoomedInViewProperty =
        AvaloniaProperty.Register<SemanticZoom, Control?>(nameof(ZoomedInView));
    public static readonly StyledProperty<Control?> ZoomedOutViewProperty =
        AvaloniaProperty.Register<SemanticZoom, Control?>(nameof(ZoomedOutView));
    public static readonly StyledProperty<bool> IsZoomedOutProperty =
        AvaloniaProperty.Register<SemanticZoom, bool>(nameof(IsZoomedOut), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<bool> DefaultZoomedOutProperty =
        AvaloniaProperty.Register<SemanticZoom, bool>(nameof(DefaultZoomedOut));
    public static readonly StyledProperty<bool> CanChangeViewsProperty =
        AvaloniaProperty.Register<SemanticZoom, bool>(nameof(CanChangeViews), defaultValue: true);
    public static readonly StyledProperty<bool> IsZoomOutButtonEnabledProperty =
        AvaloniaProperty.Register<SemanticZoom, bool>(nameof(IsZoomOutButtonEnabled), defaultValue: true);
    public static readonly StyledProperty<bool> PrefersReducedMotionProperty =
        AvaloniaProperty.Register<SemanticZoom, bool>(nameof(PrefersReducedMotion));
    public static readonly StyledProperty<TimeSpan> TransitionDurationProperty =
        AvaloniaProperty.Register<SemanticZoom, TimeSpan>(nameof(TransitionDuration), TimeSpan.FromMilliseconds(250));

    private readonly Border _detail = new() { RenderTransform = new ScaleTransform(1, 1), RenderTransformOrigin = RelativePoint.Center };
    private readonly Border _overview = new() { RenderTransform = new ScaleTransform(1, 1), RenderTransformOrigin = RelativePoint.Center };
    private readonly NativeButton _switch = new()
    {
        Width = 28, Height = 28, MinWidth = 0, MinHeight = 0, Padding = new Thickness(0), Margin = new Thickness(4),
        FontSize = 18, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
        HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
    };
    private CancellationTokenSource? _animation;
    private bool _attached, _initialized;

    public SemanticZoom()
    {
        Classes.Add("aw-fluent-semantic-zoom");
        ClipToBounds = true;
        Background = Brushes.Transparent;
        Focusable = true;
        AutomationProperties.SetAutomationId(_switch, "SemanticZoomSwitch");
        _switch.Click += (_, _) => ChangeView(!IsZoomedOut);
        Children.Add(_detail);
        Children.Add(_overview);
        Children.Add(_switch);
        RefreshViews(animate: false);
    }

    public Control? ZoomedInView { get => GetValue(ZoomedInViewProperty); set => SetValue(ZoomedInViewProperty, value); }
    public Control? ZoomedOutView { get => GetValue(ZoomedOutViewProperty); set => SetValue(ZoomedOutViewProperty, value); }
    public bool IsZoomedOut { get => GetValue(IsZoomedOutProperty); set => SetValue(IsZoomedOutProperty, value); }
    public bool IsZoomedInViewActive => !IsZoomedOut;
    public bool DefaultZoomedOut { get => GetValue(DefaultZoomedOutProperty); set => SetValue(DefaultZoomedOutProperty, value); }
    public bool CanChangeViews { get => GetValue(CanChangeViewsProperty); set => SetValue(CanChangeViewsProperty, value); }
    public bool IsZoomOutButtonEnabled { get => GetValue(IsZoomOutButtonEnabledProperty); set => SetValue(IsZoomOutButtonEnabledProperty, value); }
    public bool PrefersReducedMotion { get => GetValue(PrefersReducedMotionProperty); set => SetValue(PrefersReducedMotionProperty, value); }
    public TimeSpan TransitionDuration { get => GetValue(TransitionDurationProperty); set => SetValue(TransitionDurationProperty, value); }

    public event Action<bool>? ViewChangeStarted;
    public event Action<bool>? IsZoomedOutChanged;

    /// <summary>Requests a switch only when enabled, unlocked and the destination view exists.</summary>
    public bool ChangeView(bool zoomOut)
    {
        if (!IsEffectivelyEnabled || !CanChangeViews || IsZoomedOut == zoomOut || (zoomOut ? ZoomedOutView : ZoomedInView) is null)
            return false;
        ViewChangeStarted?.Invoke(zoomOut);
        SetCurrentValue(IsZoomedOutProperty, zoomOut);
        return IsZoomedOut == zoomOut;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (!_initialized)
        {
            _initialized = true;
            if (DefaultZoomedOut && !IsSet(IsZoomedOutProperty))
                SetCurrentValue(IsZoomedOutProperty, true);
        }
        _attached = true;
        RefreshViews(animate: false);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        CancelAnimation();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (_detail is null) return;
        if (change.Property == IsZoomedOutProperty)
        {
            RefreshViews(_attached);
            IsZoomedOutChanged?.Invoke(IsZoomedOut);
        }
        else if (change.Property == ZoomedInViewProperty || change.Property == ZoomedOutViewProperty ||
                 change.Property == IsZoomOutButtonEnabledProperty || change.Property == CanChangeViewsProperty ||
                 change.Property == PrefersReducedMotionProperty || change.Property == TransitionDurationProperty)
        {
            RefreshViews(animate: false);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || PreserveSourceInput(e.Source)) return;
        if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None)
        {
            e.Handled = ChangeView(false);
            return;
        }
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control) ||
            (e.KeyModifiers & (KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
            return;
        if (e.Key is Key.Subtract or Key.OemMinus)
            e.Handled = ChangeView(true);
        else if (e.Key is Key.Add or Key.OemPlus)
            e.Handled = ChangeView(false);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Handled || PreserveSourceInput(e.Source) || e.Delta.Y == 0 ||
            !e.KeyModifiers.HasFlag(KeyModifiers.Control) ||
            (e.KeyModifiers & (KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
            return;
        // Avalonia wheel delta is positive toward the top.
        e.Handled = ChangeView(e.Delta.Y < 0);
    }

    private bool PreserveSourceInput(object? source)
    {
        if (source is not Visual visual) return false;
        return visual.FindAncestorOfType<NativeTextBox>(includeSelf: true) is not null ||
               visual.FindAncestorOfType<NativeComboBox>(includeSelf: true) is not null ||
               visual.FindAncestorOfType<NativeAutoCompleteBox>(includeSelf: true) is not null ||
               visual.FindAncestorOfType<SemanticZoom>(includeSelf: true) is { } nested && !ReferenceEquals(nested, this);
    }

    private void RefreshViews(bool animate)
    {
        CancelAnimation();
        Control? detail = ZoomedInView, overview = ZoomedOutView;
        bool sharedView = detail is not null && ReferenceEquals(detail, overview);
        if (sharedView) overview = null;
        var next = IsZoomedOut && !sharedView ? _overview : _detail;
        var previous = ReferenceEquals(next, _detail) ? _overview : _detail;
        bool moveFocus = previous.IsVisible && TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is Visual focused &&
            previous.IsVisualAncestorOf(focused);

        if (!ReferenceEquals(_detail.Child, detail)) _detail.Child = null;
        if (!ReferenceEquals(_overview.Child, overview)) _overview.Child = null;
        if (!ReferenceEquals(_detail.Child, detail)) _detail.Child = detail;
        if (!ReferenceEquals(_overview.Child, overview)) _overview.Child = overview;
        previous.IsVisible = false;
        next.IsVisible = true;

        _switch.IsVisible = IsZoomOutButtonEnabled && CanChangeViews;
        _switch.IsEnabled = (IsZoomedOut ? ZoomedInView : ZoomedOutView) is not null;
        _switch.Content = IsZoomedOut ? "+" : "\u2212";
        AutomationProperties.SetName(_switch, IsZoomedOut ? "Zoom in" : "Zoom out");
        if (moveFocus) Focus();

        if (animate && !PrefersReducedMotion && TransitionDuration > TimeSpan.Zero && next.Child is not null && !sharedView)
        {
            _animation = new CancellationTokenSource();
            _ = AnimateAsync(next, _animation.Token);
        }
    }

    private async Task AnimateAsync(Border slot, CancellationToken token)
    {
        double from = IsZoomedOut ? 1.2 : .8;
        var animation = new Animation
        {
            Duration = TransitionDuration,
            Children =
            {
                new KeyFrame { Cue = new Cue(0),
                    Setters = { new Setter(OpacityProperty, 0d), new Setter(ScaleTransform.ScaleXProperty, from), new Setter(ScaleTransform.ScaleYProperty, from) } },
                new KeyFrame { Cue = new Cue(1),
                    Setters = { new Setter(OpacityProperty, 1d), new Setter(ScaleTransform.ScaleXProperty, 1d), new Setter(ScaleTransform.ScaleYProperty, 1d) } }
            }
        };
        try { await animation.RunAsync(slot, token); }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private void CancelAnimation()
    {
        _animation?.Cancel();
        _animation?.Dispose();
        _animation = null;
    }
}

