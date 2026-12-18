using System.Diagnostics;
using System.Windows.Input;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeRepeatButton = global::Avalonia.Controls.RepeatButton;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class RepeatButtonThemeTests
{
    [AvaloniaFact]
    public void RepeatButtonUsesTheSharedAwAPlateAndNativeTimingProperties()
    {
        AwATheme.Install(Application.Current!);
        var repeat = new RepeatButton("Repeat") { ReduceMotion = true };
        var native = Assert.IsAssignableFrom<NativeRepeatButton>(repeat);
        Assert.Equal(250, native.Delay);
        Assert.Equal(250, native.Interval);
        native.Delay = -1;
        native.Interval = 0;
        Assert.Equal(0, repeat.Delay);
        Assert.Equal(1, repeat.Interval);
        native.Delay = 90;
        native.Interval = 60;
        Assert.Equal(90, repeat.Delay);
        Assert.Equal(60, repeat.Interval);

        var window = new Window
        {
            Width = 320, Height = 180, RequestedThemeVariant = ThemeVariant.Light, Content = repeat
        };
        var accent = Color.FromRgb(22, 76, 129);
        window.Resources["AwA.ButtonAccentColor"] = accent;
        window.Show();
        try
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            var plate = Assert.Single(repeat.GetVisualDescendants().OfType<Border>(),
                b => b.Name == "PART_AwAButtonPlate");
            Assert.Equal(new CornerRadius(4), plate.CornerRadius);
            Assert.Equal(new Thickness(1), plate.BorderThickness);
            Assert.Equal(new Thickness(11, 5.5), plate.Padding);
            Assert.Equal(Color.FromArgb(179, 255, 255, 255), Assert.IsAssignableFrom<ISolidColorBrush>(plate.Background).Color);
            Assert.Equal(Color.FromArgb(41, 0, 0, 0),
                Assert.IsAssignableFrom<ILinearGradientBrush>(plate.BorderBrush).GradientStops.Last().Color);
            Assert.Null(plate.Transitions);
            repeat.IsAccent = true;
            Assert.Equal(accent, Assert.IsAssignableFrom<ISolidColorBrush>(plate.Background).Color);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task NativeAutomationAndHeldPointerInvokeTheRepeatButtonCommand()
    {
        AwATheme.Install(Application.Current!);
        var command = new RecordingCommand();
        var repeat = new RepeatButton("Repeat")
        {
            Width = 120, Height = 34, Delay = 20, Interval = 20, Command = command, CommandParameter = "held"
        };
        var window = new Window { Width = 300, Height = 180, Content = repeat };
        window.Show();
        try
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            var provider = Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(repeat));
            provider.Invoke();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, command.Count);
            Assert.Equal("held", command.LastParameter);

            var at = repeat.TranslatePoint(new Point(repeat.Bounds.Width / 2, repeat.Bounds.Height / 2), window)!.Value;
            window.MouseMove(at, RawInputModifiers.None);
            window.MouseDown(at, MouseButton.Left, RawInputModifiers.None);
            try
            {
                var elapsed = Stopwatch.StartNew();
                while (command.Count < 3 && elapsed.Elapsed < TimeSpan.FromSeconds(3))
                    await Task.Delay(10);
                Assert.True(command.Count >= 3, "Native repeat timer did not invoke the held command twice.");
            }
            finally { window.MouseUp(at, MouseButton.Left, RawInputModifiers.None); }
            var released = command.Count;
            await Task.Delay(90);
            Assert.Equal(released, command.Count);
        }
        finally { window.Close(); }
    }

    private sealed class RecordingCommand : ICommand
    {
        public int Count { get; private set; }
        public object? LastParameter { get; private set; }
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) { Count++; LastParameter = parameter; }
    }
}
