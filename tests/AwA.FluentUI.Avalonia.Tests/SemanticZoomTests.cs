using System.Collections.Generic;
using System.ComponentModel;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class SemanticZoomTests
{
    [AvaloniaFact]
    public void NativeSwitchPeerChangesRetainedArbitraryViewsAndWritesTwoWayBinding()
    {
        var detail = new NativeTextBox { Text = "Details" };
        var overview = new CheckBox("Overview") { IsChecked = true };
        var model = new ZoomModel();
        var zoom = CreateZoom(detail, overview);
        using var binding = zoom.Bind(SemanticZoom.IsZoomedOutProperty, new Binding(nameof(ZoomModel.Out)) { Source = model });
        var events = new List<string>();
        zoom.ViewChangeStarted += value => events.Add($"start:{value}");
        zoom.IsZoomedOutChanged += value => events.Add($"changed:{value}");
        var window = Show(zoom);
        try
        {
            Assert.True(zoom.IsZoomedInViewActive);
            var detailRoot = TopLevel.GetTopLevel(detail);
            var overviewRoot = TopLevel.GetTopLevel(overview);
            Assert.NotNull(detailRoot);
            Assert.NotNull(overviewRoot);
            Assert.False(overview.IsEffectivelyVisible);
            detail.Text = "Editing state";

            var button = Switch(zoom);
            Assert.Equal("Zoom out", AutomationProperties.GetName(button));
            var peer = Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(button));
            peer.Invoke();
            Flush(window);
            Assert.True(zoom.IsZoomedOut);
            Assert.True(model.Out);
            Assert.True(overview.IsEffectivelyVisible);
            Assert.False(detail.IsEffectivelyVisible);
            Assert.Equal("Zoom in", AutomationProperties.GetName(button));
            Assert.Same(detailRoot, TopLevel.GetTopLevel(detail));
            Assert.Same(overviewRoot, TopLevel.GetTopLevel(overview));

            peer.Invoke();
            Flush(window);
            Assert.False(model.Out);
            Assert.True(detail.IsEffectivelyVisible);
            Assert.Equal("Editing state", detail.Text);
            Assert.True(overview.IsChecked);
            Assert.Equal(new[] { "start:True", "changed:True", "start:False", "changed:False" }, events);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ShortcutsAndWheelSwitchOnlyWhenPossibleAndDoNotStealFromEditor()
    {
        var detail = new NativeTextBox { Text = "ABCD" };
        var overview = new TextBlock { Text = "Overview" };
        var zoom = CreateZoom(detail, overview);
        var window = Show(zoom);
        try
        {
            Assert.True(detail.Focus());
            detail.CaretIndex = 3;
            Key(window, PhysicalKey.ArrowLeft, RawInputModifiers.None);
            Assert.Equal(2, detail.CaretIndex);
            Key(window, PhysicalKey.Minus, RawInputModifiers.Control);
            Assert.False(zoom.IsZoomedOut);

            Assert.True(zoom.Focus());
            Key(window, PhysicalKey.Minus, RawInputModifiers.Control);
            Assert.True(zoom.IsZoomedOut);
            Key(window, PhysicalKey.Escape, RawInputModifiers.None);
            Assert.True(zoom.IsZoomedInViewActive);

            // Hide the editor just for hit-testing wheel outside an editing child.
            zoom.ZoomedInView = new TextBlock { Text = "Details" };
            Flush(window);
            window.MouseWheel(new Point(80, 30), new Vector(0, -1), RawInputModifiers.None);
            Flush(window);
            Assert.True(zoom.IsZoomedInViewActive);
            window.MouseWheel(new Point(80, 30), new Vector(0, -1), RawInputModifiers.Control);
            Flush(window);
            Assert.True(zoom.IsZoomedOut);
            window.MouseWheel(new Point(80, 30), new Vector(0, 1), RawInputModifiers.Control);
            Flush(window);
            Assert.True(zoom.IsZoomedInViewActive);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void LockedDisabledAndMissingDestinationsAreNotCommitted()
    {
        var zoom = new SemanticZoom { ZoomedInView = new TextBlock { Text = "Detail" }, PrefersReducedMotion = true };
        var events = new List<bool>();
        zoom.ViewChangeStarted += events.Add;
        var window = Show(zoom);
        try
        {
            Assert.False(Switch(zoom).IsEnabled);
            Assert.False(zoom.ChangeView(true));
            zoom.ZoomedOutView = new TextBlock { Text = "Overview" };
            zoom.CanChangeViews = false;
            Assert.False(Switch(zoom).IsVisible);
            Assert.False(zoom.ChangeView(true));
            zoom.CanChangeViews = true;
            zoom.IsEnabled = false;
            Assert.False(zoom.ChangeView(true));
            Assert.Empty(events);

            zoom.IsEnabled = true;
            zoom.IsZoomOutButtonEnabled = false;
            Assert.False(Switch(zoom).IsVisible);
            Assert.True(zoom.ChangeView(true));
            Assert.True(Assert.Single(events));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ReducedMotionSwitchCommitsFinalVisibilityAndMovesFocusOutOfHiddenDetail()
    {
        var detail = new NativeTextBox { Text = "Detail" };
        var overview = new NativeButton { Content = "Overview action" };
        var zoom = CreateZoom(detail, overview);
        var window = Show(zoom);
        try
        {
            Assert.True(detail.Focus());
            Assert.True(zoom.ChangeView(true));
            Assert.True(overview.IsEffectivelyVisible);
            Assert.False(detail.IsEffectivelyVisible);
            Assert.Same(zoom, window.FocusManager?.GetFocusedElement());
            Assert.Equal(1, Assert.IsType<Border>(overview.GetVisualParent()).Opacity);
        }
        finally { window.Close(); }
    }

    private static SemanticZoom CreateZoom(Control detail, Control overview) => new()
    {
        ZoomedInView = detail, ZoomedOutView = overview, PrefersReducedMotion = true,
        Width = 410, Height = 250
    };

    private static NativeButton Switch(SemanticZoom zoom) =>
        Assert.Single(zoom.GetVisualDescendants().OfType<NativeButton>(),
            x => AutomationProperties.GetAutomationId(x) == "SemanticZoomSwitch");

    private static Window Show(Control control)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window { Width = 410, Height = 250, Content = control };
        window.Show();
        Flush(window);
        return window;
    }

    private static void Key(Window window, PhysicalKey key, RawInputModifiers modifiers)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
        Flush(window);
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }

    private sealed class ZoomModel : INotifyPropertyChanged
    {
        private bool _out;
        public bool Out
        {
            get => _out;
            set
            {
                if (_out == value) return;
                _out = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Out)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}

