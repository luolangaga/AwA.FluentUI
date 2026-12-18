using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class RadioButtonAppearanceTests
{
    [AvaloniaFact]
    public void AwAPressPreviewDoesNotSelectAndMatchesThe200PercentGeometry()
    {
        AwATheme.Install(Application.Current!);
        var radio = new RadioButton("Option 1") { ReduceMotion = true, Margin = new Thickness(24) };
        var window = Mount(radio);
        try
        {
            window.SetRenderScaling(2);
            Flush(window);
            var plate = Part(radio, "PART_AwARadioPlate");
            var selected = Part(radio, "PART_AwARadioDot");
            var preview = Part(radio, "PART_AwARadioPressPreview");
            Assert.Equal(new Size(20, 20), plate.Bounds.Size);
            Assert.Equal(new CornerRadius(10), plate.CornerRadius);
            Assert.Equal(32, radio.MinHeight);
            Assert.Equal(Color.FromRgb(237, 237, 237), ReadPlate(window, plate).Side);
            Assert.False(preview.IsVisible);
            Assert.Equal(0, selected.Opacity);

            var point = plate.TranslatePoint(new Point(10, 10), window)!.Value;
            window.MouseMove(point, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(Color.FromRgb(229, 229, 229), ReadPlate(window, plate).Side);

            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.True(radio.IsPressed);
            Assert.False(radio.IsChecked);
            Assert.True(preview.IsVisible);
            Assert.Equal(new Size(10, 10), preview.Bounds.Size);
            Assert.Null(preview.Transitions);
            var pressed = ReadPlate(window, plate);
            Assert.Equal(Color.FromRgb(220, 220, 220), pressed.Side);
            Assert.Equal(Colors.White, pressed.Center);
            Assert.Equal((20, 20), BoundsOf(pressed.Bright));
            Assert.InRange(pressed.Bright.Count, 280, 330);

            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseMove(new Point(5, 5), RawInputModifiers.None);
            Flush(window);
            Assert.True(radio.IsChecked);
            Assert.False(preview.IsVisible);
            Assert.Equal(new Size(12, 12), selected.Bounds.Size);
            var rest = ReadPlate(window, plate);
            Assert.Equal(Color.FromRgb(0, 103, 192), rest.Side);
            Assert.Equal(Colors.White, rest.Center);
            Assert.Equal((24, 24), BoundsOf(rest.Bright));
            Assert.InRange(rest.Bright.Count, 390, 442);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void GroupNameKeyboardAndSelectionItemRemainNativeAcrossPanels()
    {
        AwATheme.Install(Application.Current!);
        var first = new RadioButton("First", "same-group", true) { ReduceMotion = true };
        var second = new RadioButton("Second", "same-group") { ReduceMotion = true };
        var independent = new RadioButton("Other", "other-group", true);
        var window = Mount(new StackPanel
        {
            Margin = new Thickness(20),
            Children =
            {
                new StackPanel { Children = { first } },
                new StackPanel { Children = { second } },
                independent,
            },
        });

        try
        {
            Flush(window);
            var firstPeer = ControlAutomationPeer.CreatePeerForElement(first);
            var secondPeer = ControlAutomationPeer.CreatePeerForElement(second);
            Assert.Equal(AutomationControlType.RadioButton, secondPeer.GetAutomationControlType());
            var firstSelection = Assert.IsAssignableFrom<ISelectionItemProvider>(firstPeer);
            var secondSelection = Assert.IsAssignableFrom<ISelectionItemProvider>(secondPeer);
            Assert.True(firstSelection.IsSelected);
            Assert.False(secondSelection.IsSelected);

            Assert.True(second.Focus(NavigationMethod.Tab));
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Assert.False(secondSelection.IsSelected);
            Assert.True(firstSelection.IsSelected);
            window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Flush(window);
            Assert.True(secondSelection.IsSelected);
            Assert.False(firstSelection.IsSelected);
            Assert.True(independent.IsChecked);

            firstSelection.Select();
            Flush(window);
            Assert.True(firstSelection.IsSelected);
            Assert.False(secondSelection.IsSelected);
            Assert.True(independent.IsChecked);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void SizeAndAlphaTransitionsFollowAwAAndReducedMotionKeepsStateColors()
    {
        AwATheme.Install(Application.Current!);
        var radio = new RadioButton("Option 1", isChecked: true);
        var window = Mount(radio);
        try
        {
            Flush(window);
            var plate = Part(radio, "PART_AwARadioPlate");
            var dot = Part(radio, "PART_AwARadioDot");
            var effects = dot.Transitions!.OfType<DoubleTransition>().Select(item => item.Duration.TotalMilliseconds).OrderBy(value => value);
            Assert.Equal(new[] { 83d, 167d, 167d }, effects);
            Assert.Null(plate.Transitions);
            radio.ReduceMotion = true;
            Assert.Null(dot.Transitions);
            Assert.Equal(12, dot.Width);
            Assert.Equal(Color.FromRgb(0, 103, 192), Assert.IsAssignableFrom<ISolidColorBrush>(plate.Background).Color);
            radio.IsEnabled = false;
            Assert.Equal(14, dot.Width);
            Assert.Equal(Color.FromArgb(55, 0, 0, 0), Assert.IsAssignableFrom<ISolidColorBrush>(plate.Background).Color);
            Assert.True(radio.IsChecked);
        }
        finally { window.Close(); }
    }

    private static Window Mount(Control content)
    {
        var window = new Window
        {
            Width = 390, Height = 210, RequestedThemeVariant = ThemeVariant.Light,
            Content = new Grid { Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)), Children = { content } },
        };
        window.Resources["AwA.RadioButtonAccentColor"] = Color.FromRgb(0, 103, 192);
        window.Show();
        return window;
    }

    private static Border Part(RadioButton owner, string name) =>
        Assert.Single(owner.GetVisualDescendants().OfType<Border>(), element => element.Name == name);

    private static (int Width, int Height) BoundsOf(List<PixelPoint> points) =>
        (points.Max(p => p.X) - points.Min(p => p.X) + 1, points.Max(p => p.Y) - points.Min(p => p.Y) + 1);

    private static (Color Side, Color Center, List<PixelPoint> Bright) ReadPlate(Window window, Border plate)
    {
        using var capture = window.CaptureRenderedFrame();
        Assert.NotNull(capture);
        using var pixels = capture.Lock();
        var origin = plate.TranslatePoint(default, window)!.Value;
        var scale = window.RenderScaling;
        var x0 = (int)Math.Round(origin.X * scale);
        var y0 = (int)Math.Round(origin.Y * scale);
        var size = (int)Math.Round(20 * scale);
        var bright = new List<PixelPoint>();
        for (var y = 5; y < size - 5; y++)
            for (var x = 5; x < size - 5; x++)
            {
                var color = Read(x, y);
                if (color.R >= 247 && color.G >= 247 && color.B >= 247)
                    bright.Add(new PixelPoint(x, y));
            }

        return (Read((int)(3 * scale), size / 2), Read(size / 2, size / 2), bright);

        Color Read(int x, int y)
        {
            var bytes = new byte[4];
            Marshal.Copy(IntPtr.Add(pixels.Address, (y0 + y) * pixels.RowBytes + 4 * (x0 + x)), bytes, 0, 4);
            return pixels.Format == PixelFormat.Bgra8888 ? Color.FromRgb(bytes[2], bytes[1], bytes[0]) : Color.FromRgb(bytes[0], bytes[1], bytes[2]);
        }
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }
}
