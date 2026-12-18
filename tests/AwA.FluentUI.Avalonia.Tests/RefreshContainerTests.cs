using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeContainer = global::Avalonia.Controls.RefreshContainer;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class RefreshContainerTests
{
    [AvaloniaFact]
    public async Task NativeDeferralHoldsStateAndAwAIgnoresRepeatedRequests()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var states = new List<RefreshVisualizerState>();
        int calls = 0;
        var container = new RefreshContainer
        {
            Content = Scrollable(),
            RefreshRequested = _ => { calls++; return gate.Task; },
            StateChanged = states.Add,
        };
        var window = Show(container);
        try
        {
            var refresh = container.RequestRefreshAsync();
            Assert.Equal(RefreshVisualizerState.Refreshing, container.CurrentState);
            Assert.False(refresh.IsCompleted);
            Assert.True(container.RequestRefreshAsync().IsCompleted);
            Assert.Equal(1, calls);

            gate.SetResult();
            await refresh.WaitAsync(TimeSpan.FromSeconds(3));
            Assert.Equal(RefreshVisualizerState.Idle, container.CurrentState);
            Assert.Equal(new[] { RefreshVisualizerState.Refreshing, RefreshVisualizerState.Idle }, states);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task DetachCancelsTheNativeDeferralAndFailureIsReportedWithoutStickingBusy()
    {
        bool cancelled = false;
        var failures = new List<Exception>();
        var container = new RefreshContainer
        {
            Content = Scrollable(), RefreshFailed = failures.Add,
            RefreshRequested = async token =>
            {
                using var registration = token.Register(() => cancelled = true);
                await Task.Delay(Timeout.Infinite, token);
            },
        };
        var window = Show(container);
        try
        {
            var last = container.RequestRefreshAsync();
            window.Content = null;
            Flush(window);
            Assert.True(cancelled);
            await last.WaitAsync(TimeSpan.FromSeconds(3));
            Assert.Empty(failures);
            Assert.Equal(RefreshVisualizerState.Idle, container.CurrentState);

            window.Content = container;
            Flush(window);
            var failure = new InvalidOperationException("refresh failed");
            container.RefreshRequested = _ => Task.FromException(failure);
            await container.RequestRefreshAsync().WaitAsync(TimeSpan.FromSeconds(3));
            Assert.Same(failure, Assert.Single(failures));
            Assert.Equal(RefreshVisualizerState.Idle, container.CurrentState);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ARealChildClickDoesNotRefreshAndF5UsesTheSameNativeRequest()
    {
        int clicks = 0, refreshes = 0;
        var child = new NativeButton { Content = "Independent action", Height = 34 };
        child.Click += (_, _) => clicks++;
        var container = new RefreshContainer
        {
            Content = Scrollable(child),
            RefreshRequested = _ => { refreshes++; return Task.CompletedTask; },
        };
        var window = Show(container);
        try
        {
            var point = child.TranslatePoint(new Point(child.Bounds.Width / 2, child.Bounds.Height / 2), window);
            Assert.NotNull(point);
            window.MouseDown(point.Value, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point.Value, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(1, clicks);
            Assert.Equal(0, refreshes);

            Assert.True(child.Focus());
            window.KeyPressQwerty(PhysicalKey.F5, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(1, refreshes);
            Assert.Equal(RefreshVisualizerState.Idle, container.CurrentState);

            container.IsEnabled = false;
            Assert.True(container.RequestRefreshAsync().IsCompleted);
            Assert.Equal(1, refreshes);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ActualNativeMousePullOnScrollableContentRefreshesOnlyAboveTheThreshold()
    {
        int refreshes = 0;
        var scroll = new NativeScrollViewer
        {
            Content = new Border { Height = 600, Background = global::Avalonia.Media.Brushes.Transparent },
        };
        var container = new RefreshContainer
        {
            Content = scroll,
            RefreshRequested = _ => { refreshes++; return Task.CompletedTask; },
        };
        var window = Show(container);
        try
        {
            void Pull(double distance)
            {
                var start = new Point(140, 100);
                window.MouseDown(start, MouseButton.Left, RawInputModifiers.None);
                for (double delta = 10; delta <= distance; delta += 10)
                {
                    window.MouseMove(new Point(start.X, start.Y + delta), RawInputModifiers.LeftMouseButton);
                    Flush(window);
                }
                window.MouseUp(new Point(start.X, start.Y + distance), MouseButton.Left, RawInputModifiers.None);
                Flush(window);
            }

            Pull(40);
            Assert.Equal(0, refreshes);
            Assert.Equal(RefreshVisualizerState.Idle, container.CurrentState);
            Pull(110);
            Assert.Equal(1, refreshes);
            Assert.Equal(RefreshVisualizerState.Idle, container.CurrentState);
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(RefreshPullDirection.TopToBottom, true)]
    [InlineData(RefreshPullDirection.BottomToTop, true)]
    [InlineData(RefreshPullDirection.LeftToRight, false)]
    [InlineData(RefreshPullDirection.RightToLeft, false)]
    public void FourDirectionsResizeTheDefaultNativeVisualizerOnThePullAxis(RefreshPullDirection direction, bool vertical)
    {
        var container = new RefreshContainer { Content = Scrollable(), PullDirection = direction, Threshold = 80 };
        var window = Show(container);
        try
        {
            var native = (NativeContainer)container;
            var visualizer = Assert.IsAssignableFrom<global::Avalonia.Controls.RefreshVisualizer>(native.Visualizer);
            Assert.Equal(direction.ToString(), native.PullDirection.ToString());
            Assert.Equal(100, vertical ? visualizer.Height : visualizer.Width, 2);
            Assert.True(double.IsNaN(vertical ? visualizer.Width : visualizer.Height));
            Assert.Equal(new CornerRadius(20), Assert.IsType<Border>(visualizer.Content).CornerRadius);
            container.Threshold = 40;
            Flush(window);
            Assert.Equal(50, vertical ? visualizer.Height : visualizer.Width, 2);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void StandaloneIndicatorUsesARealNativeActionAndDisableWhileBusy()
    {
        int calls = 0;
        var visualizer = new RefreshVisualizer { RefreshRequested = () => calls++ };
        var window = Show(visualizer);
        try
        {
            var button = Assert.Single(visualizer.GetVisualDescendants().OfType<NativeButton>(), p => p.Name == "PART_RefreshButton");
            Assert.Equal(40, button.Bounds.Width, 1);
            Assert.Equal(40, button.Bounds.Height, 1);
            Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(button)).Invoke();
            Flush(window);
            Assert.Equal(1, calls);

            visualizer.State = RefreshVisualizerState.Refreshing;
            Flush(window);
            var progress = Assert.Single(visualizer.GetVisualDescendants().OfType<ProgressRing>());
            Assert.False(button.IsEffectivelyEnabled);
            Assert.True(progress.IsVisible);
            Assert.True(progress.IsIndeterminate);
        }
        finally { window.Close(); }
    }

    private static NativeScrollViewer Scrollable(Control? child = null) => new()
    {
        Content = new StackPanel
        {
            Children = { child ?? new TextBlock { Text = "Scrollable items" }, new Border { Height = 500 } },
        },
    };

    private static Window Show(Control content)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window { Width = 500, Height = 320, Content = content };
        window.Show();
        Flush(window);
        return window;
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
