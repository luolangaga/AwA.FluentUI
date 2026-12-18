using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NativeContainer = global::Avalonia.Controls.RefreshContainer;
using NativeVisualizer = global::Avalonia.Controls.RefreshVisualizer;
using NativeState = global::Avalonia.Controls.RefreshVisualizerState;
using NativeDirection = global::Avalonia.Input.PullDirection;

namespace AwA.FluentUI.Avalonia;

public enum RefreshPullDirection { TopToBottom, BottomToTop, LeftToRight, RightToLeft }
public enum RefreshVisualizerState { Idle, Peeking, Interacting, Pending, Refreshing }

/// <summary>
/// AwA async refresh on Avalonia's native pull-to-refresh visualizer and gesture adapter.
/// Pull gestures require native scrollable content (a ScrollViewer, or a control with one).
/// Programmatic refresh and F5 also work without a gesture.
/// </summary>
public sealed class RefreshContainer : NativeContainer
{
    public new static readonly StyledProperty<RefreshPullDirection> PullDirectionProperty =
        AvaloniaProperty.Register<RefreshContainer, RefreshPullDirection>(nameof(PullDirection));
    public static readonly StyledProperty<double> ThresholdProperty =
        AvaloniaProperty.Register<RefreshContainer, double>(nameof(Threshold), 72d);
    public static readonly DirectProperty<RefreshContainer, RefreshVisualizerState> CurrentStateProperty =
        AvaloniaProperty.RegisterDirect<RefreshContainer, RefreshVisualizerState>(nameof(CurrentState), o => o.CurrentState);

    // Avalonia 12.1's default visualizer enters Pending after a pull greater than
    // 0.8 times its dimension. Adjust the owned native visualizer, not the adapter.
    private const double NativeExecutionRatio = .8;
    private NativeVisualizer? _observedVisualizer;
    private NativeVisualizer? _ownedVisualizer;
    private RefreshVisualizerState _currentState;
    private RefreshSession? _active;
    private Task? _programmaticResult;
    private bool _starting;

    static RefreshContainer()
    {
        FocusableProperty.OverrideDefaultValue<RefreshContainer>(true);
        IsMouseEnabledProperty.OverrideDefaultValue<RefreshContainer>(true);
    }

    public RefreshContainer() => base.RefreshRequested += OnNativeRefreshRequested;

    protected override Type StyleKeyOverride => typeof(NativeContainer);

    public new RefreshPullDirection PullDirection
    {
        get => GetValue(PullDirectionProperty);
        set => SetValue(PullDirectionProperty, value);
    }

    /// <summary>
    /// The nominal pull threshold, in DIP, for the default native visualizer.
    /// Applications that replace the visualizer configure its own dimensions.
    /// </summary>
    public double Threshold { get => GetValue(ThresholdProperty); set => SetValue(ThresholdProperty, value); }

    /// <summary>Optional asynchronous reload handler. The token is cancelled when the container is detached.</summary>
    public new Func<CancellationToken, Task>? RefreshRequested { get; set; }
    public Action<Exception>? RefreshFailed { get; set; }
    public Action<RefreshVisualizerState>? StateChanged { get; set; }
    public RefreshVisualizerState CurrentState => _currentState;

    public new void RequestRefresh() => _ = RequestRefreshAsync();

    /// <summary>Requests a native refresh on the UI thread. Requests made while refreshing are ignored.</summary>
    public Task RequestRefreshAsync()
    {
        Dispatcher.UIThread.VerifyAccess();
        if (!IsEffectivelyEnabled || _active is not null || _starting)
            return Task.CompletedTask;

        _starting = true;
        try
        {
            ApplyTemplate();
            base.RequestRefresh();
            return _programmaticResult ?? Task.CompletedTask;
        }
        finally
        {
            _programmaticResult = null;
            _starting = false;
        }
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        var before = Visualizer;
        base.OnApplyTemplate(e);
        if (before is null && Visualizer is { } owned)
        {
            _ownedVisualizer = owned;
            owned.SetCurrentValue(ContentProperty, RefreshChrome.CreateNativeBadge());
        }
        ObserveVisualizer();
        ApplyThreshold();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PullDirectionProperty)
        {
            base.PullDirection = PullDirection switch
            {
                RefreshPullDirection.BottomToTop => NativeDirection.BottomToTop,
                RefreshPullDirection.LeftToRight => NativeDirection.LeftToRight,
                RefreshPullDirection.RightToLeft => NativeDirection.RightToLeft,
                _ => NativeDirection.TopToBottom,
            };
        }
        else if (change.Property == NativeContainer.VisualizerProperty)
        {
            ObserveVisualizer();
        }
        if (change.Property == NativeContainer.PullDirectionProperty || change.Property == ThresholdProperty)
            ApplyThreshold();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e.Key == Key.F5 && e.KeyModifiers == KeyModifiers.None &&
            IsEffectivelyEnabled)
        {
            e.Handled = true;
            _ = RequestRefreshAsync();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        var old = _active;
        _active = null;
        if (old is not null)
        {
            try { old.Cancellation.Cancel(); }
            catch (AggregateException error) { RefreshFailed?.Invoke(error); }
            finally { old.CompleteDeferral(); }
        }
        base.OnDetachedFromVisualTree(e);
    }

    private void ApplyThreshold()
    {
        if (_ownedVisualizer is not { } visualizer || !ReferenceEquals(Visualizer, visualizer))
            return;

        var threshold = double.IsFinite(Threshold) && Threshold > 0 ? Threshold : 72;
        var dimension = threshold / NativeExecutionRatio;
        if (!double.IsFinite(dimension))
            dimension = 90;
        bool vertical = base.PullDirection is NativeDirection.TopToBottom or NativeDirection.BottomToTop;
        visualizer.SetCurrentValue(HeightProperty, vertical ? dimension : double.NaN);
        visualizer.SetCurrentValue(WidthProperty, vertical ? double.NaN : dimension);
    }

    private void ObserveVisualizer()
    {
        if (!ReferenceEquals(_observedVisualizer, Visualizer))
        {
            if (_observedVisualizer is { } old) old.PropertyChanged -= OnVisualizerChanged;
            _observedVisualizer = Visualizer;
            if (_observedVisualizer is { } current) current.PropertyChanged += OnVisualizerChanged;
        }
        ReadState();
    }

    private void OnVisualizerChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == NativeVisualizer.RefreshVisualizerStateProperty)
            ReadState();
    }

    private void ReadState()
    {
        var native = _observedVisualizer?.GetValue(NativeVisualizer.RefreshVisualizerStateProperty);
        var state = native switch
        {
            NativeState.Peeking => RefreshVisualizerState.Peeking,
            NativeState.Interacting => RefreshVisualizerState.Interacting,
            NativeState.Pending => RefreshVisualizerState.Pending,
            NativeState.Refreshing => RefreshVisualizerState.Refreshing,
            _ => RefreshVisualizerState.Idle,
        };
        // Avalonia sets its ratio to one before a programmatic refresh. The
        // resulting Peek is not a pull gesture and is not an AwA state change.
        if (_currentState == state || (_starting && state == RefreshVisualizerState.Peeking)) return;
        SetAndRaise(CurrentStateProperty, ref _currentState, state);
        StateChanged?.Invoke(state);
    }

    private void OnNativeRefreshRequested(object? sender, RefreshRequestedEventArgs e)
    {
        // Nested refresh containers raise the same bubbling event.
        if (!ReferenceEquals(e.Source, this) || !IsEffectivelyEnabled || _active is not null ||
            RefreshRequested is not { } handler)
            return;

        var session = new RefreshSession(e.GetDeferral());
        _active = session;
        var task = RunRefreshAsync(session, handler);
        if (_starting)
            _programmaticResult = task;
    }

    private async Task RunRefreshAsync(RefreshSession session, Func<CancellationToken, Task> handler)
    {
        Exception? failure = null;
        try { await handler(session.Cancellation.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) when (session.Cancellation.IsCancellationRequested) { }
        catch (Exception error) { failure = error; }

        void Complete()
        {
            session.Cancellation.Dispose();
            if (!ReferenceEquals(_active, session)) return;
            _active = null;
            session.CompleteDeferral();
            if (failure is not null)
                RefreshFailed?.Invoke(failure);
        }

        if (Dispatcher.UIThread.CheckAccess()) Complete();
        else await Dispatcher.UIThread.InvokeAsync(Complete);
    }

    private sealed class RefreshSession(RefreshCompletionDeferral deferral)
    {
        private RefreshCompletionDeferral? _deferral = deferral;
        public CancellationTokenSource Cancellation { get; } = new();
        public void CompleteDeferral() => Interlocked.Exchange(ref _deferral, null)?.Complete();
    }
}
