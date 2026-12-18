using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class FlipViewAppearanceTests
{
    [AvaloniaFact]
    public void NativeArrowsUseAwAGeometryAndOnlyRevealReachablePages()
    {
        AwATheme.Install(Application.Current!);
        var flip = new FlipView(new[] { "one", "two", "three" })
        {
            ReduceMotion = true, PreviousLabel = "Previous slide", NextLabel = "Next slide",
        };
        using var host = new Fixture(flip);
        var previous = Part(flip, "PART_PreviousButton");
        var next = Part(flip, "PART_NextButton");
        Assert.Equal(16, previous.Bounds.Width, 0.01);
        Assert.Equal(38, previous.Bounds.Height, 0.01);
        Assert.Equal(16, next.Bounds.Width, 0.01);
        Assert.Equal(38, next.Bounds.Height, 0.01);
        Assert.Equal(1, previous.Bounds.Left, 0.01);
        Assert.Equal(1, flip.Bounds.Width - next.Bounds.Right, 0.01);
        Assert.False(previous.IsEnabled);
        Assert.True(next.IsEnabled);
        Assert.Equal(0, next.Opacity);
        Assert.False(next.IsHitTestVisible);

        host.MoveTo(new Point(200, 132));
        Assert.Equal(1, next.Opacity);
        Assert.True(next.IsHitTestVisible);
        Assert.Equal(0, previous.Opacity);
        var peer = ControlAutomationPeer.CreatePeerForElement(next);
        Assert.Equal("Next slide", peer?.GetName());

        host.Activate(next);
        Assert.Equal(1, flip.SelectedIndex);
        Assert.True(previous.IsEnabled);
        Assert.True(next.IsEnabled);
        host.Activate(next);
        Assert.Equal(2, flip.SelectedIndex);
        Assert.False(next.IsEnabled);
        Assert.False(next.IsHitTestVisible);

        host.Activate(previous);
        Assert.Equal(1, flip.SelectedIndex);
        host.Activate(previous);
        Assert.Equal(0, flip.SelectedIndex);
        Assert.False(previous.IsEnabled);
        flip.IsLooping = true;
        host.Activate(previous);
        Assert.Equal(2, flip.SelectedIndex);
    }

    [AvaloniaFact]
    public void FocusRevealsHorizontalNavigationAndRtlReversesIt()
    {
        AwATheme.Install(Application.Current!);
        var flip = new FlipView(new[] { "one", "two", "three" }) { ReduceMotion = true };
        using var host = new Fixture(flip);
        var previous = Part(flip, "PART_PreviousButton");
        var next = Part(flip, "PART_NextButton");

        Assert.True(flip.Focus(NavigationMethod.Tab));
        host.Flush();
        Assert.Equal(1, next.Opacity);
        Assert.Equal(0, previous.Opacity);
        Assert.False(SendKey(flip, Key.Up));
        Assert.False(SendKey(flip, Key.Down));
        Assert.False(SendKey(flip, Key.Right, KeyModifiers.Control));
        Assert.Equal(0, flip.SelectedIndex);
        Assert.True(SendKey(flip, Key.Right));
        Assert.Equal(1, flip.SelectedIndex);

        flip.FlowDirection = FlowDirection.RightToLeft;
        Assert.True(SendKey(flip, Key.Left));
        Assert.Equal(2, flip.SelectedIndex);
        Assert.True(SendKey(flip, Key.Home));
        Assert.Equal(0, flip.SelectedIndex);
        Assert.True(SendKey(flip, Key.End));
        Assert.Equal(2, flip.SelectedIndex);
        flip.IsLooping = true;
        Assert.True(SendKey(flip, Key.Left));
        Assert.Equal(0, flip.SelectedIndex);
        host.Outside.Focus();
        host.Flush();
        Assert.Equal(0, previous.Opacity);
        Assert.False(previous.IsHitTestVisible);
    }

    [AvaloniaFact]
    public void PageEditorsKeepTheirArrowsAndTheRegionWorksWithoutNavigationButtons()
    {
        AwATheme.Install(Application.Current!);
        var editor = new NativeTextBox { Text = "sample" };
        var flip = new FlipView(new Control[] { editor, new TextBlock { Text = "Page two" } })
        {
            ShowNavigation = false, ShowIndicators = false, ReduceMotion = true,
        };
        using var host = new Fixture(flip);
        Assert.False(Part(flip, "PART_NextButton").IsVisible);
        Assert.True(editor.Focus(NavigationMethod.Tab));
        editor.SelectionStart = 0;
        editor.SelectionEnd = 0;
        editor.CaretIndex = 0;
        SendKey(editor, Key.Right);
        Assert.Equal(1, editor.CaretIndex);
        Assert.Equal(0, flip.SelectedIndex);
        SendKey(editor, Key.End);
        Assert.Equal(editor.Text!.Length, editor.CaretIndex);
        Assert.Equal(0, flip.SelectedIndex);
        Assert.True(flip.Focus(NavigationMethod.Tab));
        Assert.True(SendKey(flip, Key.Right));
        Assert.Equal(1, flip.SelectedIndex);
    }

    private static NativeButton Part(FlipView flip, string name) =>
        Assert.Single(flip.GetVisualDescendants().OfType<NativeButton>(), b => b.Name == name);

    private static bool SendKey(InputElement target, Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        var args = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyModifiers = modifiers };
        target.RaiseEvent(args);
        return args.Handled;
    }

    private sealed class Fixture : System.IDisposable
    {
        public Fixture(FlipView flip)
        {
            Outside = new NativeButton { Width = 64, Height = 28, Content = "Outside" };
            flip.Width = 300;
            flip.Height = 140;
            Canvas.SetLeft(flip, 40);
            Canvas.SetTop(flip, 60);
            Window = new Window { Width = 400, Height = 240, Content = new Canvas { Children = { Outside, flip } } };
            Window.Show();
            Outside.Focus();
            MoveTo(new Point(14, 14));
        }

        public NativeButton Outside { get; }
        private Window Window { get; }

        public void MoveTo(Point at)
        {
            Window.MouseMove(at, RawInputModifiers.None);
            Flush();
        }

        public void Flush()
        {
            Dispatcher.UIThread.RunJobs();
            Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }

        public void Activate(NativeButton button)
        {
            Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(button)).Invoke();
            Flush();
        }

        public void Dispose() => Window.Close();
    }
}
