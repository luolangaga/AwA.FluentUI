using System;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ToggleSwitchAppearanceTests
{
    [AvaloniaFact]
    public void ThumbUsesAwASizesAndDirectionalPressAnchorsWithNativeClick()
    {
        AwATheme.Install(Application.Current!);
        var control = new ToggleSwitch("Sync") { ReduceMotion = true, Margin = new Thickness(24) };
        var window = Mount(control);
        try
        {
            Flush(window);
            var track = Part<Grid>(control, "PART_AwASwitchTrack");
            var thumb = Part<Border>(control, "PART_AwAThumb");
            var moving = Part<Canvas>(control, "PART_MovingKnobs");
            Assert.Equal(new Size(40, 20), track.Bounds.Size);
            Assert.Equal((12d, 12d, 3.5d, 4d), ThumbPosition(thumb, moving));
            Assert.True(control.OffContentPresenter?.IsVisible);
            Assert.False(control.OnContentPresenter?.IsVisible);
            var left = ToWindow(track, window, 10);
            window.MouseMove(left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal((14d, 14d, 2.5d, 3d), ThumbPosition(thumb, moving));

            window.MouseDown(left, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal((17d, 14d, 3d, 3d), ThumbPosition(thumb, moving));
            window.MouseUp(left, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.True(control.IsOn);
            Assert.True(control.IsChecked);
            Assert.False(control.OffContentPresenter?.IsVisible);
            Assert.True(control.OnContentPresenter?.IsVisible);
            Assert.Equal((14d, 14d, 22.5d, 3d), ThumbPosition(thumb, moving));

            var right = ToWindow(track, window, 30);
            window.MouseMove(right, RawInputModifiers.None);
            window.MouseDown(right, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal((17d, 14d, 20d, 3d), ThumbPosition(thumb, moving));
            window.MouseUp(right, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.False(control.IsOn);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void DragAndDirectionalKeysSetTheNativeBoundStateWithoutDuplicateToggle()
    {
        AwATheme.Install(Application.Current!);
        var control = new ToggleSwitch("Sync") { ReduceMotion = true, Margin = new Thickness(24) };
        var window = Mount(control);
        try
        {
            Flush(window);
            int changed = 0, clicked = 0;
            control.Toggled += (_, _) => changed++;
            control.Click += (_, _) => clicked++;
            var track = Part<Grid>(control, "PART_AwASwitchTrack");
            var left = ToWindow(track, window, 8);
            var right = ToWindow(track, window, 28);
            window.MouseMove(left, RawInputModifiers.None);
            window.MouseDown(left, MouseButton.Left, RawInputModifiers.None);
            window.MouseMove(right, RawInputModifiers.LeftMouseButton);
            window.MouseUp(right, MouseButton.Left, RawInputModifiers.None);
            Flush(window);

            Assert.True(control.IsChecked);
            Assert.True(control.IsOn);
            Assert.Equal(1, changed);
            Assert.Equal(0, clicked);

            Assert.True(control.Focus(NavigationMethod.Tab));
            window.KeyPressQwerty(PhysicalKey.Home, RawInputModifiers.None);
            Assert.False(control.IsOn);
            window.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.None);
            Assert.True(control.IsOn);
            Assert.Equal(3, changed);

            control.IsOn = false;
            Assert.False(control.IsChecked);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TrackPaintMatchesMeasuredSolidPixelsAndMotionCanBeDisabled()
    {
        AwATheme.Install(Application.Current!);
        var control = new ToggleSwitch("Sync") { ReduceMotion = true, Margin = new Thickness(24) };
        var window = Mount(control);
        window.Resources["AwA.ToggleSwitchAccentColor"] = Color.FromRgb(0, 103, 192);
        try
        {
            Flush(window);
            var track = Part<Grid>(control, "PART_AwASwitchTrack");
            var center = ToWindow(track, window, 20);
            Assert.Equal(Color.FromRgb(237, 237, 237), ReadFramePixel(window, center));
            var motionPart = Part<Canvas>(control, "PART_MovingKnobs");
            Assert.Null(motionPart.Transitions);
            control.IsOn = true;
            Flush(window);
            Assert.Equal(Color.FromRgb(0, 103, 192), ReadFramePixel(window, center));

            control.ReduceMotion = false;
            Assert.Equal(TimeSpan.FromMilliseconds(383), Assert.Single(motionPart.Transitions!.OfType<DoubleTransition>()).Duration);
            Assert.All(Part<Border>(control, "PART_AwAThumb").Transitions!.OfType<DoubleTransition>(),
                item => Assert.Equal(TimeSpan.FromMilliseconds(83), item.Duration));
        }
        finally { window.Close(); }
    }

    private static Window Mount(ToggleSwitch control)
    {
        var window = new Window
        {
            Width = 390, Height = 230, RequestedThemeVariant = ThemeVariant.Light,
            Content = new Grid
            {
                Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)),
                Children = { control },
            },
        };
        window.Show();
        return window;
    }

    private static (double Width, double Height, double X, double Y) ThumbPosition(Border thumb, Canvas moving) =>
        (thumb.Width, thumb.Height, Canvas.GetLeft(thumb) + Canvas.GetLeft(moving), Canvas.GetTop(thumb));

    private static Point ToWindow(Control control, Window window, double x) =>
        control.TranslatePoint(new Point(x, control.Bounds.Height / 2), window)!.Value;

    private static T Part<T>(Control owner, string name) where T : Control =>
        Assert.Single(owner.GetVisualDescendants().OfType<T>(), node => node.Name == name);

    private static Color ReadFramePixel(Window window, Point point)
    {
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var pixels = frame.Lock();
        var bytes = new byte[4];
        var x = (int)Math.Floor(point.X);
        var y = (int)Math.Floor(point.Y);
        Marshal.Copy(IntPtr.Add(pixels.Address, y * pixels.RowBytes + x * 4), bytes, 0, 4);
        return pixels.Format == PixelFormat.Bgra8888
            ? Color.FromRgb(bytes[2], bytes[1], bytes[0]) : Color.FromRgb(bytes[0], bytes[1], bytes[2]);
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }
}
