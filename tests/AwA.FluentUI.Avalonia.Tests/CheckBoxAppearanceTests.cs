using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using GlyphPath = global::Avalonia.Controls.Shapes.Path;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class CheckBoxAppearanceTests
{
    [AvaloniaFact]
    public void SettledAwAPlateUsesTheNativeSizeAndBothActualVectorShapes()
    {
        AwATheme.Install(Application.Current!);
        var check = new CheckBox("Remember", false) { IsThreeState = true, ReduceMotion = true, Margin = new Thickness(24) };
        var window = Mount(check);
        try
        {
            // The captured WinUI/AwA reference is 192 DPI. At 1x the centered
            // 1.225-DIP mixed stroke spans two subpixel rows with no pure-white core.
            window.SetRenderScaling(2);
            Flush(window);
            Assert.Equal(2, window.RenderScaling);
            var plate = Part<Border>(check, "PART_AwACheckBoxPlate");
            var glyph = Part<GlyphPath>(check, "PART_AwACheckBoxGlyph");
            Assert.Equal(new Size(20, 20), plate.Bounds.Size);
            Assert.Equal(new CornerRadius(4), plate.CornerRadius);
            Assert.Equal(32, check.MinHeight);
            Assert.Null(glyph.Data);
            Assert.Equal(Color.FromRgb(237, 237, 237), ReadPlate(window, plate).Center);

            check.IsChecked = true;
            Flush(window);
            var accepted = Assert.IsAssignableFrom<Geometry>(glyph.Data).Bounds;
            Assert.InRange(accepted.Width, 9.3, 9.4);
            Assert.InRange(accepted.Height, 6.2, 6.4);
            var acceptedFrame = ReadPlate(window, plate);
            Assert.InRange(acceptedFrame.Bright.Count, 30, 65);
            Assert.InRange(acceptedFrame.Bright.Max(p => p.X) - acceptedFrame.Bright.Min(p => p.X) + 1, 19, 21);
            Assert.InRange(acceptedFrame.Bright.Max(p => p.Y) - acceptedFrame.Bright.Min(p => p.Y) + 1, 13, 15);

            check.IsChecked = null;
            Flush(window);
            var mixed = Assert.IsAssignableFrom<Geometry>(glyph.Data).Bounds;
            Assert.InRange(mixed.Width, 7.2, 7.3);
            Assert.Equal(0, mixed.Height);
            var mixedFrame = ReadPlate(window, plate);
            Assert.InRange(mixedFrame.Bright.Count, 30, 34);
            Assert.Equal(16, mixedFrame.Bright.Max(p => p.X) - mixedFrame.Bright.Min(p => p.X) + 1);
            Assert.Equal(2, mixedFrame.Bright.Max(p => p.Y) - mixedFrame.Bright.Min(p => p.Y) + 1);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void PressReleaseSpaceAndAutomationKeepNativeThreeStateSemantics()
    {
        AwATheme.Install(Application.Current!);
        var check = new CheckBox("Remember", false) { IsThreeState = true, ReduceMotion = true, Margin = new Thickness(24) };
        var window = Mount(check);
        try
        {
            Flush(window);
            var peer = ControlAutomationPeer.CreatePeerForElement(check);
            Assert.Equal(AutomationControlType.CheckBox, peer.GetAutomationControlType());
            var toggle = Assert.IsAssignableFrom<IToggleProvider>(peer);
            Assert.Equal(ToggleState.Off, toggle.ToggleState);

            var plate = Part<Border>(check, "PART_AwACheckBoxPlate");
            var point = plate.TranslatePoint(new Point(10, 10), window)!.Value;
            window.MouseMove(point, RawInputModifiers.None);
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Assert.True(check.IsPressed);
            Assert.Equal(ToggleState.Off, toggle.ToggleState);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(ToggleState.On, toggle.ToggleState);

            Assert.True(check.Focus(NavigationMethod.Tab));
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Assert.Equal(ToggleState.On, toggle.ToggleState);
            window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(ToggleState.Indeterminate, toggle.ToggleState);

            toggle.Toggle();
            Flush(window);
            Assert.Equal(ToggleState.Off, toggle.ToggleState);

            check.IsReadOnly = true;
            toggle.Toggle();
            Flush(window);
            Assert.Equal(ToggleState.Off, toggle.ToggleState);
            check.IsChecked = true;
            Assert.Equal(ToggleState.On, toggle.ToggleState);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task SwitchingOnRevealsARealPartialPathBeforeReducedMotionFinishesIt()
    {
        AwATheme.Install(Application.Current!);
        var check = new CheckBox("Remember", false) { Margin = new Thickness(24) };
        var window = Mount(check);
        try
        {
            Flush(window);
            var plate = Part<Border>(check, "PART_AwACheckBoxPlate");
            var glyph = Part<GlyphPath>(check, "PART_AwACheckBoxGlyph");
            check.IsChecked = true;
            Assert.Null(glyph.Data); // the AwA plate changes before the first ink sample
            Assert.Equal(Color.FromRgb(0, 103, 192),
                Assert.IsAssignableFrom<ISolidColorBrush>(plate.Background).Color);

            Rect? partial = null;
            var started = Stopwatch.GetTimestamp();
            while (Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(1))
            {
                AvaloniaHeadlessPlatform.ForceRenderTimerTick(1);
                global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
                if (glyph.Data is { } geometry && geometry.Bounds.Width is > .2 and < 9.2)
                {
                    partial = geometry.Bounds;
                    break;
                }
                await Task.Delay(12);
            }
            Assert.NotNull(partial);
            var partialWidth = partial.Value.Width;
            check.ReduceMotion = true;
            Assert.True(Assert.IsAssignableFrom<Geometry>(glyph.Data).Bounds.Width > partialWidth);
            check.IsChecked = false;
            Assert.Null(glyph.Data);
        }
        finally { window.Close(); }
    }

    private static Window Mount(CheckBox check)
    {
        var window = new Window
        {
            Width = 390, Height = 200, RequestedThemeVariant = ThemeVariant.Light,
            Content = new Grid { Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)), Children = { check } },
        };
        window.Resources["AwA.CheckBoxAccentColor"] = Color.FromRgb(0, 103, 192);
        window.Show();
        return window;
    }

    private static T Part<T>(Control owner, string name) where T : Control =>
        Assert.Single(owner.GetVisualDescendants().OfType<T>(), node => node.Name == name);

    private static (Color Center, List<PixelPoint> Bright) ReadPlate(Window window, Border plate)
    {
        using var capture = window.CaptureRenderedFrame();
        Assert.NotNull(capture);
        using var pixels = capture.Lock();
        var origin = plate.TranslatePoint(default, window)!.Value;
        var scale = window.RenderScaling;
        var x0 = (int)Math.Round(origin.X * scale);
        var y0 = (int)Math.Round(origin.Y * scale);
        var physicalPlateSize = (int)Math.Round(20 * scale);
        var inset = (int)Math.Round(2 * scale);
        var bright = new List<PixelPoint>();
        for (var y = inset; y < physicalPlateSize - inset; y++)
            for (var x = inset; x < physicalPlateSize - inset; x++)
            {
                var color = Read(x, y);
                if (color.R >= 242 && color.G >= 242 && color.B >= 242)
                    bright.Add(new PixelPoint(x, y));
            }
        return (Read(physicalPlateSize / 2, physicalPlateSize / 2), bright);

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
