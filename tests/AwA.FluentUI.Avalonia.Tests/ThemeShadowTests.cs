using System;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ThemeShadowTests
{
    [AvaloniaFact]
    public void ElevationChangesRenderFartherOutsideUnchangedLayoutAt200Percent()
    {
        var shadow = new ThemeShadow("Surface") { Width = 100, Height = 76, Elevation = 4, Background = Brushes.White };
        var window = Show(shadow);
        try
        {
            window.SetRenderScaling(2);
            Flush(window);
            var surface = Surface(shadow);
            var layout = shadow.Bounds;
            Assert.Equal(new Thickness(24), shadow.Padding);
            Assert.Equal(new CornerRadius(8), surface.CornerRadius);
            Assert.False(shadow.ClipToBounds);
            Assert.Equal(1, surface.BoxShadow.Count);
            Assert.Equal(2, surface.BoxShadow[0].OffsetY);
            Assert.Equal(4, surface.BoxShadow[0].Blur);
            Assert.Equal(Color.FromArgb(41, 0, 0, 0), surface.BoxShadow[0].Color);
            var shortShadow = SampleBelow(window, surface, 8);

            shadow.Elevation = 24;
            Flush(window);
            Assert.Equal(layout, shadow.Bounds);
            Assert.Same(surface, Surface(shadow));
            Assert.Equal(12, surface.BoxShadow[0].OffsetY);
            Assert.Equal(24, surface.BoxShadow[0].Blur);
            var longShadow = SampleBelow(window, surface, 8);
            Assert.True(longShadow.R < shortShadow.R - 10, $"At the same outside pixel: low {shortShadow}, high {longShadow}.");

            shadow.Elevation = -3;
            Flush(window);
            Assert.Equal(0, surface.BoxShadow.Count);
            Assert.Equal(Colors.White, SampleBelow(window, surface, 8));
            shadow.Elevation = 200;
            Assert.Equal(128, surface.BoxShadow[0].Blur);
            Assert.Equal(64, surface.BoxShadow[0].OffsetY);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void SurfaceInheritsLiveResourcesAndElevationRetainsTheFocusedNativeChild()
    {
        var button = new NativeButton { Content = "Real action" };
        int clicks = 0;
        button.Click += (_, _) => clicks++;
        var shadow = new ThemeShadow(button);
        var window = Show(shadow);
        try
        {
            var surface = Surface(shadow);
            Assert.Equal(16, shadow.Elevation);
            var dark = new SolidColorBrush(Colors.DarkOliveGreen);
            window.Resources["SolidBackgroundFillColorSecondaryBrush"] = dark;
            window.RequestedThemeVariant = ThemeVariant.Dark;
            Flush(window);
            Assert.Same(dark, surface.Background);

            var custom = new SolidColorBrush(Colors.RoyalBlue);
            shadow.Background = custom;
            Assert.Same(custom, surface.Background);
            shadow.ClearValue(ThemeShadow.BackgroundProperty);
            Assert.Same(dark, surface.Background);
            Assert.True(button.Focus(NavigationMethod.Tab));
            shadow.Elevation = 12;
            Flush(window);
            Assert.Same(button, shadow.Content);
            Assert.True(button.IsFocused);
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(1, clicks);
        }
        finally { window.Close(); }
    }

    private static Border Surface(ThemeShadow shadow) =>
        Assert.Single(shadow.GetVisualDescendants().OfType<Border>(), item => item.Name == "PART_ShadowSurface");

    private static Color SampleBelow(Window window, Border surface, int dip)
    {
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var pixels = frame.Lock();
        var point = surface.TranslatePoint(new Point(surface.Bounds.Width / 2, surface.Bounds.Height + dip), window)!.Value;
        var x = (int)Math.Round(point.X * window.RenderScaling);
        var y = (int)Math.Round(point.Y * window.RenderScaling);
        var bytes = new byte[4];
        Marshal.Copy(IntPtr.Add(pixels.Address, y * pixels.RowBytes + 4 * x), bytes, 0, 4);
        return pixels.Format == PixelFormat.Bgra8888
            ? Color.FromRgb(bytes[2], bytes[1], bytes[0])
            : Color.FromRgb(bytes[0], bytes[1], bytes[2]);
    }

    private static Window Show(ThemeShadow shadow)
    {
        AwATheme.Install(Application.Current!);
        shadow.HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Center;
        shadow.VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center;
        var window = new Window
        {
            Width = 310, Height = 220, RequestedThemeVariant = ThemeVariant.Light,
            Content = new Grid { Background = Brushes.White, Children = { shadow } },
        };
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
