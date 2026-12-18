using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Input;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ButtonThemeTests
{
    [AvaloniaFact]
    public void AwAPaletteAndPlateAreScopedAndThemeAware()
    {
        AwATheme.Install(Application.Current!);
        var regular = new Button { Content = "Normal", ReduceMotion = true };
        var accent = new Button { Content = "Accent", IsAccent = true, ReduceMotion = true };
        var subtle = new Button { Content = "Subtle", IsSubtle = true, ReduceMotion = true };
        var native = new NativeButton { Content = "Unmodified native button" };
        var window = new Window
        {
            Width = 440, Height = 300, RequestedThemeVariant = ThemeVariant.Light,
            Content = new StackPanel { Children = { regular, accent, subtle, native } },
        };
        var customAccent = Color.FromRgb(25, 104, 156);
        window.Resources["AwA.ButtonAccentColor"] = customAccent;
        window.Show();
        try
        {
            Flush(window);
            var ordinaryPlate = Plate(regular);
            Assert.Equal(32, regular.MinHeight);
            Assert.Equal(new CornerRadius(4), ordinaryPlate.CornerRadius);
            Assert.Equal(new Thickness(11, 5.5), ordinaryPlate.Padding);
            Assert.Equal(new Thickness(1), ordinaryPlate.BorderThickness);
            Assert.Equal(Color.FromArgb(179, 255, 255, 255), Fill(ordinaryPlate));
            Assert.Equal(Color.FromArgb(41, 0, 0, 0),
                Assert.IsAssignableFrom<ILinearGradientBrush>(ordinaryPlate.BorderBrush).GradientStops.Last().Color);
            Assert.Equal(BackgroundSizing.InnerBorderEdge, ordinaryPlate.BackgroundSizing);
            Assert.Equal(customAccent, Fill(Plate(accent)));
            Assert.Equal(BackgroundSizing.OuterBorderEdge, Plate(accent).BackgroundSizing);
            Assert.Equal(0, Fill(Plate(subtle)).A);
            Assert.DoesNotContain(native.GetVisualDescendants(), v => v is Border { Name: "PART_AwAButtonPlate" });

            regular.IsEnabled = false;
            Flush(window);
            Assert.Equal(Color.FromArgb(77, 249, 249, 249), Fill(ordinaryPlate));
            regular.IsEnabled = true;
            window.RequestedThemeVariant = ThemeVariant.Dark;
            Flush(window);
            Assert.Equal(Color.FromArgb(15, 255, 255, 255), Fill(ordinaryPlate));
            Assert.Equal(Color.FromArgb(24, 255, 255, 255),
                Assert.IsAssignableFrom<ILinearGradientBrush>(ordinaryPlate.BorderBrush).GradientStops.First().Color);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NativePointerClickAndThreeStateToggleDriveTheAwAPlate()
    {
        AwATheme.Install(Application.Current!);
        var button = new Button { Content = "Save", Width = 140, ReduceMotion = true };
        var toggle = new ToggleButton("Pin", false, isThreeState: true) { Width = 140, ReduceMotion = true };
        var command = new RecordingCommand();
        button.Command = command;
        button.CommandParameter = "save-now";

        var window = new Window
        {
            Width = 420, Height = 260, RequestedThemeVariant = ThemeVariant.Light,
            Content = new StackPanel { Margin = new Thickness(25), Spacing = 15, Children = { button, toggle } },
        };
        var accent = Color.FromRgb(30, 110, 180);
        window.Resources["AwA.ButtonAccentColor"] = accent;
        window.Show();
        try
        {
            Flush(window);
            var target = CenterOf(button, window);
            window.MouseMove(target, RawInputModifiers.None);
            Assert.True(button.IsPointerOver);
            Assert.Equal(Color.FromArgb(128, 249, 249, 249), Fill(Plate(button)));
            window.MouseDown(target, MouseButton.Left, RawInputModifiers.None);
            Assert.True(button.IsPressed);
            Assert.Equal(Color.FromArgb(77, 249, 249, 249), Fill(Plate(button)));
            window.MouseUp(target, MouseButton.Left, RawInputModifiers.None);
            Assert.Equal("save-now", command.LastParameter);
            Assert.Equal(1, command.CallCount);

            Click(toggle);
            Assert.True(toggle.IsChecked);
            window.MouseMove(new Point(5, 5), RawInputModifiers.None);
            Assert.Equal(accent, Fill(Plate(toggle)));
            Click(toggle);
            Assert.Null(toggle.IsChecked);
            window.MouseMove(new Point(5, 5), RawInputModifiers.None);
            Assert.Equal(Color.FromArgb(179, 255, 255, 255), Fill(Plate(toggle)));
            Click(toggle);
            Assert.False(toggle.IsChecked);
        }
        finally { window.Close(); }

        void Click(NativeButton control)
        {
            var at = CenterOf(control, window);
            window.MouseMove(at, RawInputModifiers.None);
            window.MouseDown(at, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(at, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
        }
    }

    [AvaloniaFact]
    public void KeyboardFocusPaintsTwoOutwardStrokesAndMotionRetainsAwADurations()
    {
        AwATheme.Install(Application.Current!);
        var button = new Button { Width = 120, Height = 32, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(24) };
        var toggle = new ToggleButton("Pin", true) { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(20) };
        var window = new Window
        {
            Width = 330, Height = 230, RequestedThemeVariant = ThemeVariant.Light,
            Content = new Grid { Background = new SolidColorBrush(Color.FromRgb(128, 144, 160)), Children = { button, toggle } },
        };
        window.Show();
        try
        {
            Flush(window);
            Assert.Equal(TimeSpan.FromMilliseconds(83), Assert.Single(Plate(button).Transitions!.OfType<BrushTransition>()).Duration);
            var toggleTransition = Assert.Single(Plate(toggle).Transitions!.OfType<BrushTransition>());
            Assert.Equal(TimeSpan.FromMilliseconds(100), toggleTransition.Duration);
            Assert.IsType<SplineEasing>(toggleTransition.Easing);
            toggle.ReduceMotion = true;
            Assert.Null(Plate(toggle).Transitions);

            toggle.Focus();
            Assert.True(button.Focus(NavigationMethod.Tab));
            Flush(window);
            Assert.Single(window.GetVisualDescendants().OfType<Control>(), node => node.Name == "PART_AwAButtonFocusRing");
            var target = button.TranslatePoint(new Point(button.Bounds.Width / 2, 0), window)!.Value;
            using var frame = window.CaptureRenderedFrame();
            Assert.NotNull(frame);
            using var pixels = frame.Lock();
            var x = (int)Math.Round(target.X);
            var y = (int)Math.Round(target.Y);
            var outside = Pixel(x, y - 4);
            var outer = Pixel(x, y - 2);
            var inner = Pixel(x, y - 1);
            Assert.True(outer.R + 45 < outside.R, $"Outer focus stroke missing: outside={outside}, outer={outer}");
            Assert.True(inner.R > outside.R + 35, $"Inner focus stroke missing: outside={outside}, inner={inner}");

            (int R, int G, int B) Pixel(int px, int py)
            {
                var bytes = new byte[4];
                Marshal.Copy(IntPtr.Add(pixels.Address, py * pixels.RowBytes + px * 4), bytes, 0, bytes.Length);
                return pixels.Format == PixelFormat.Bgra8888 ? (bytes[2], bytes[1], bytes[0]) : (bytes[0], bytes[1], bytes[2]);
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void DefaultWindowsBlueUsesTheRealAwAShades()
    {
        AwATheme.Install(Application.Current!);
        var button = new Button("Accent") { IsAccent = true, ReduceMotion = true };
        var window = new Window { Content = button, RequestedThemeVariant = ThemeVariant.Light };
        window.Resources["SystemAccentColor"] = Color.FromRgb(0, 120, 212);
        window.Show();
        try
        {
            Flush(window);
            Assert.Equal(Color.FromRgb(0, 103, 192), Fill(Plate(button)));
            window.RequestedThemeVariant = ThemeVariant.Dark;
            Flush(window);
            Assert.Equal(Color.FromRgb(76, 194, 255), Fill(Plate(button)));
        }
        finally { window.Close(); }
    }

    private static Border Plate(NativeButton button) =>
        Assert.Single(button.GetVisualDescendants().OfType<Border>(), border => border.Name == "PART_AwAButtonPlate");

    private static Color Fill(Border plate) => Assert.IsAssignableFrom<ISolidColorBrush>(plate.Background).Color;
    private static Point CenterOf(Control control, Window window) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }

    private sealed class RecordingCommand : ICommand
    {
        public int CallCount { get; private set; }
        public object? LastParameter { get; private set; }
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) { CallCount++; LastParameter = parameter; }
    }
}
