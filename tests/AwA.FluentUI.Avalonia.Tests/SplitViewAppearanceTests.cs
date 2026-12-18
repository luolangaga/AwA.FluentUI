using System;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Shapes;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using NativeSplitView = global::Avalonia.Controls.SplitView;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class SplitViewAppearanceTests
{
    [AvaloniaFact]
    public void InlinePaintMatchesTheAwAOpenAndClosedSeam()
    {
        AwATheme.Install(Application.Current!);
        var content = new Border();
        var pane = new Border();
        var fill = Color.FromRgb(242, 242, 242);
        var surface = Color.FromRgb(243, 243, 243);
        var brush = new SolidColorBrush(fill);
        var split = new SplitView
        {
            Width = 400, Height = 300, HorizontalAlignment = HorizontalAlignment.Left,
            DisplayMode = SplitViewDisplayMode.Inline, IsPaneOpen = true,
            OpenPaneLength = 256, CompactPaneLength = 48, Pane = pane, Content = content,
            PaneBackground = brush,
        };
        var window = Open(split);
        try
        {
            var root = PaneRoot(split);
            root.Transitions = null;
            var plate = Plate(split);
            Assert.Same(brush, plate.Background);
            Assert.Equal(0, Assert.IsAssignableFrom<ISolidColorBrush>(root.Background).Color.A);
            Assert.Equal(default(Thickness), plate.BorderThickness);
            Assert.Equal(default(CornerRadius), plate.CornerRadius);
            Assert.Equal(default(Thickness), PanePresenter(split).Margin);
            Assert.Equal(256d, root.Bounds.Width);
            Assert.Equal(0d, pane.TranslatePoint(default, split)!.Value.X);
            Assert.Equal(256d, content.TranslatePoint(default, split)!.Value.X);
            var origin = split.TranslatePoint(default, window)!.Value;
            var left = new Point(origin.X + 255, origin.Y + 90);
            var right = new Point(origin.X + 256, origin.Y + 90);
            using (var open = window.CaptureRenderedFrame())
            {
                Assert.NotNull(open);
                using var pixels = open.Lock();
                Assert.Equal(fill, ReadPixel(pixels, left));
                Assert.Equal(surface, ReadPixel(pixels, right));
            }

            var updated = new SolidColorBrush(Colors.Coral);
            split.PaneBackground = updated;
            Flush(window);
            Assert.Same(updated, plate.Background);
            Assert.Equal(0, Assert.IsAssignableFrom<ISolidColorBrush>(root.Background).Color.A);

            split.IsPaneOpen = false;
            Flush(window);
            Assert.Equal(0d, root.Bounds.Width);
            Assert.Equal(0d, content.TranslatePoint(default, split)!.Value.X);
            using var closed = window.CaptureRenderedFrame();
            Assert.NotNull(closed);
            using var closedPixels = closed.Lock();
            Assert.Equal(surface, ReadPixel(closedPixels, left));
            Assert.Equal(surface, ReadPixel(closedPixels, right));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void RightOverlayPaintDoesNotReplaceTheNativeDismissLayer()
    {
        AwATheme.Install(Application.Current!);
        var paneBrush = new SolidColorBrush(Colors.Coral);
        var content = new Border();
        var split = new SplitView
        {
            DisplayMode = SplitViewDisplayMode.Overlay,
            PanePlacement = SplitViewPanePlacement.Right,
            OpenPaneLength = 160,
            IsPaneOpen = true,
            UseLightDismissOverlayMode = true,
            Pane = new Border(),
            Content = content,
            PaneBackground = paneBrush,
        };
        var window = Open(split);
        try
        {
            var root = PaneRoot(split);
            root.Transitions = null;
            var plate = Plate(split);
            var layer = Assert.Single(split.GetVisualDescendants().OfType<Rectangle>(), r => r.Name == "LightDismissLayer");
            Assert.True(layer.IsVisible);
            Assert.NotSame(paneBrush, layer.Fill);
            Assert.Same(paneBrush, plate.Background);
            Assert.Equal(new Thickness(1), plate.BorderThickness);
            Assert.Equal(new Thickness(1), PanePresenter(split).Margin);
            Assert.Equal(new CornerRadius(8, 0, 0, 8), plate.CornerRadius);
            Assert.Equal(split.Bounds.Width, content.Bounds.Width);
            var inside = root.TranslatePoint(new Point(root.Bounds.Width / 2, root.Bounds.Height / 2), window)!.Value;
            Assert.True(inside.X > split.Bounds.Width / 2);

            Click(window, inside);
            Assert.True(split.IsPaneOpen);
            Click(window, split.TranslatePoint(new Point(24, 80), window)!.Value);
            Assert.False(split.IsPaneOpen);
            Assert.False(layer.IsVisible);
            Assert.Equal(default(Thickness), plate.BorderThickness);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void DefaultFlatPaintAndCompactRailAreScopedToAwASplitView()
    {
        AwATheme.Install(Application.Current!);
        var body = new Border();
        var compact = new SplitView
        {
            Width = 400, Height = 170, HorizontalAlignment = HorizontalAlignment.Left,
            DisplayMode = SplitViewDisplayMode.CompactInline,
            CompactPaneLength = 48, OpenPaneLength = 256,
            Pane = new Border(), Content = body,
        };
        var native = new NativeSplitView { IsPaneOpen = true, Pane = new Border(), Height = 56 };
        var window = Open(new StackPanel { Children = { compact, native } });
        try
        {
            var root = PaneRoot(compact);
            root.Transitions = null;
            var plate = Plate(compact);
            Assert.Equal(0, Assert.IsAssignableFrom<ISolidColorBrush>(plate.Background).Color.A);
            Assert.Equal(48d, root.Bounds.Width);
            Assert.Equal(48d, body.TranslatePoint(default, compact)!.Value.X);
            Assert.DoesNotContain(native.GetVisualDescendants(), visual => visual is Border { Name: "PART_AwASplitViewPanePlate" });

            compact.DisplayMode = SplitViewDisplayMode.CompactOverlay;
            compact.TogglePane();
            Flush(window);
            Assert.True(compact.IsPaneOpen);
            Assert.Equal(256d, root.Bounds.Width);
            Assert.Equal(48d, body.TranslatePoint(default, compact)!.Value.X);
            Assert.Equal(new CornerRadius(0, 8, 8, 0), plate.CornerRadius);
            Assert.Equal(Color.Parse("#FFFFFF"), Assert.IsAssignableFrom<ISolidColorBrush>(plate.Background).Color);
            window.RequestedThemeVariant = ThemeVariant.Dark;
            Flush(window);
            Assert.Equal(Color.Parse("#282828"), Assert.IsAssignableFrom<ISolidColorBrush>(plate.Background).Color);
            compact.TogglePane();
            Flush(window);
            Assert.Equal(48d, root.Bounds.Width);
            Assert.Equal(default(Thickness), plate.BorderThickness);
            Assert.Equal(0, Assert.IsAssignableFrom<ISolidColorBrush>(plate.Background).Color.A);
        }
        finally { window.Close(); }
    }

    private static Window Open(Control content)
    {
        var window = new Window
        {
            Width = 520, Height = 390, Content = content, Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)),
            RequestedThemeVariant = ThemeVariant.Light,
        };
        window.Show();
        Flush(window);
        return window;
    }

    private static Panel PaneRoot(SplitView split) =>
        Assert.Single(split.GetVisualDescendants().OfType<Panel>(), panel => panel.Name == "PART_PaneRoot");

    private static Border Plate(SplitView split) =>
        Assert.Single(split.GetVisualDescendants().OfType<Border>(), border => border.Name == "PART_AwASplitViewPanePlate");

    private static ContentPresenter PanePresenter(SplitView split) =>
        Assert.Single(split.GetVisualDescendants().OfType<ContentPresenter>(), p => p.Name == "PART_PanePresenter");

    private static void Click(Window window, Point point)
    {
        window.MouseMove(point, RawInputModifiers.None);
        window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
        Flush(window);
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }

    private static Color ReadPixel(ILockedFramebuffer pixels, Point at)
    {
        var bytes = new byte[4];
        Marshal.Copy(IntPtr.Add(pixels.Address, (int)at.Y * pixels.RowBytes + (int)at.X * 4), bytes, 0, bytes.Length);
        return pixels.Format == PixelFormat.Bgra8888
            ? Color.FromArgb(bytes[3], bytes[2], bytes[1], bytes[0])
            : Color.FromArgb(bytes[3], bytes[0], bytes[1], bytes[2]);
    }
}
