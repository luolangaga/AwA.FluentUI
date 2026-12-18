using System;
using System.Collections.Generic;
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

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class PivotAppearanceTests(ITestOutputHelper output)
{
    [AvaloniaFact]
    public void SelectedPipeHasAwAGeometryAndOnlyPaintsAtTheSelectedHeader()
    {
        var first = new PivotItem("All", new TextBox { Text = "Retained editor" });
        var second = new PivotItem("Unread", new TextBlock { Text = "Unread page" });
        var pivot = new Pivot(first, second);
        var window = Show(pivot);
        try
        {
            var firstPipe = Pipe(first);
            var secondPipe = Pipe(second);
            var firstRect = PaintedPipe(window, firstPipe);
            Assert.True(first.IsSelected && firstPipe.IsVisible);
            Assert.False(secondPipe.IsVisible);

            var click = second.TranslatePoint(second.Bounds.Center - second.Bounds.Position, window)!.Value;
            window.MouseDown(click, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(click, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Same(second, pivot.SelectedItem);
            var secondRect = PaintedPipe(window, secondPipe);
            output.WriteLine($"192 DPI pipe bounds: {firstRect} / {secondRect}. Fluent accent: {Assert.IsAssignableFrom<ISolidColorBrush>(secondPipe.Background).Color}.");
            Assert.False(firstPipe.IsVisible);
            Assert.True(secondPipe.IsVisible);
            for (int i = 0; i < 8; i++)
            {
                AvaloniaHeadlessPlatform.ForceRenderTimerTick(1);
                Flush(window);
                Assert.Equal(secondRect, PaintedPipe(window, secondPipe));
            }

            // On the 192 DPI reference, both selected pipes are 6 pixels tall,
            // 4 px up from the bottom of 96 px header hit rectangles.
            Assert.True(firstRect.Height == 6 && secondRect.Height == 6,
                $"Reference pipe height is 6 px; rendered {firstRect}, {secondRect}; header sizes {first.Bounds.Size}, {second.Bounds.Size}.");
            Assert.Equal(24, firstRect.X - (int)(first.TranslatePoint(default, window)!.Value.X * 2));
            Assert.Equal(24, secondRect.X - (int)(second.TranslatePoint(default, window)!.Value.X * 2));
            Assert.Equal(86, firstRect.Y - (int)(first.TranslatePoint(default, window)!.Value.Y * 2));
            Assert.Equal(86, secondRect.Y - (int)(second.TranslatePoint(default, window)!.Value.Y * 2));
            Assert.True(secondRect.Width > firstRect.Width);

            Assert.True(second.Focus(NavigationMethod.Tab));
            window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
            Flush(window);
            Assert.Same(first, pivot.SelectedItem);
            Assert.Same(first, window.FocusManager!.GetFocusedElement());
            Assert.True(firstPipe.IsVisible);
            Assert.Equal(3, firstPipe.Bounds.Height);
            Assert.Same(first.Content, pivot.SelectedContent);
            Assert.False(secondPipe.IsVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void GeneratedHeadersPreserveThemeAndRtlAndDoNotRestyleVerticalTabs()
    {
        var pivot = new Pivot { ItemsSource = new[] { "All", "Unread" }, FlowDirection = FlowDirection.RightToLeft };
        var window = Show(pivot);
        try
        {
            var first = Assert.IsType<PivotItem>(pivot.ContainerFromIndex(0));
            var second = Assert.IsType<PivotItem>(pivot.ContainerFromIndex(1));
            Assert.Equal("All", first.Header);
            Assert.True(first.TranslatePoint(default, window)!.Value.X > second.TranslatePoint(default, window)!.Value.X);
            Assert.Equal(3, Pipe(first).Bounds.Height);
            Assert.False(Pipe(second).IsVisible);
            var accent = new SolidColorBrush(Colors.HotPink);
            window.Resources["TabItemHeaderSelectedPipeFill"] = accent;
            window.RequestedThemeVariant = ThemeVariant.Dark;
            Flush(window);
            Assert.Same(accent, Pipe(first).Background);
            Assert.True(pivot.Select(1));
            Flush(window);
            Assert.Equal("Unread", pivot.SelectedItem);
            Assert.Same(accent, Pipe(second).Background);
            Assert.False(Pipe(first).IsVisible);

            pivot.TabStripPlacement = Dock.Left;
            Flush(window);
            var vertical = Assert.IsType<PivotItem>(pivot.ContainerFromIndex(1));
            Assert.Equal(Dock.Left, vertical.TabStripPlacement);
            Assert.Equal(24, Pipe(vertical).Bounds.Height);
            Assert.Equal(2, Pipe(vertical).Bounds.Width);
        }
        finally { window.Close(); }
    }

    private static Border Pipe(TabItem item) =>
        Assert.Single(item.GetVisualDescendants().OfType<Border>(), border => border.Name == "PART_SelectedPipe");

    private static Window Show(Pivot pivot)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window
        {
            Width = 420, Height = 220, RequestedThemeVariant = ThemeVariant.Light,
            Content = new Border { Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)), Child = pivot },
        };
        window.Show();
        window.SetRenderScaling(2);
        Flush(window);
        return window;
    }

    private static PixelRect PaintedPipe(Window window, Border expectedPipe)
    {
        var fill = Assert.IsAssignableFrom<ISolidColorBrush>(expectedPipe.Background).Color;
        Assert.Equal(255, fill.A);
        var header = expectedPipe.FindAncestorOfType<TabItem>()!;
        var origin = header.TranslatePoint(default, window)!.Value;
        var x = (int)Math.Round(origin.X * 2);
        var y = (int)Math.Round(origin.Y * 2);
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var pixels = frame.Lock();
        var hits = new List<PixelPoint>();
        var bytes = new byte[4];
        for (int row = y + (int)header.Bounds.Height * 2 - 15; row < y + (int)header.Bounds.Height * 2; row++)
            for (int col = 0; col < 2 * 250; col++)
            {
                Marshal.Copy(IntPtr.Add(pixels.Address, row * pixels.RowBytes + col * 4), bytes, 0, 4);
                var color = pixels.Format == PixelFormat.Bgra8888
                    ? Color.FromRgb(bytes[2], bytes[1], bytes[0])
                    : Color.FromRgb(bytes[0], bytes[1], bytes[2]);
                if (color == fill)
                    hits.Add(new PixelPoint(col, row));
            }
        Assert.NotEmpty(hits);
        Assert.All(hits, p => Assert.InRange(p.X, x, x + (int)Math.Ceiling(header.Bounds.Width * 2)));
        var left = hits.Min(p => p.X);
        var top = hits.Min(p => p.Y);
        return new PixelRect(left, top, hits.Max(p => p.X) - left + 1, hits.Max(p => p.Y) - top + 1);
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
