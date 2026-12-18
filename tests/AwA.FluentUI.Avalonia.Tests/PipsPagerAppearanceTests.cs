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
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeRadioButton = global::Avalonia.Controls.RadioButton;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class PipsPagerAppearanceTests
{
    [AvaloniaFact]
    public void HorizontalHitGeometryAndRestingPixelsFollowTheMeasuredAwARail()
    {
        var pager = new PipsPager(10, 0)
        {
            PreviousButtonVisibility = PagerButtonVisibility.HiddenOnEdge,
            NextButtonVisibility = PagerButtonVisibility.Visible,
        };
        var window = Show(pager);
        try
        {
            var pips = VisiblePips(pager);
            var previous = Nav(pager, "PART_PreviousButton");
            var next = Nav(pager, "PART_NextButton");
            var rail = Assert.Single(pager.GetVisualDescendants().OfType<StackPanel>(), p => p.Name == "PART_PagerLayout");
            Assert.Equal(new Size(108, 24), pager.Bounds.Size);
            Assert.Equal(new Size(108, 24), rail.Bounds.Size);
            Assert.Equal(new Rect(0, 0, 24, 24), previous.Bounds);
            Assert.Equal(new Rect(84, 0, 24, 24), next.Bounds);
            Assert.Equal(0, previous.Opacity);
            for (var i = 0; i < pips.Length; i++)
            {
                Assert.Equal(new Size(12, 24), pips[i].Bounds.Size);
                Assert.Equal(new Point(24 + i * 12, 0), pips[i].TranslatePoint(default, rail));
            }

            var selected = Mark(pips[0]);
            var normal = Mark(pips[1]);
            Assert.Equal(new Size(6, 6), selected.Bounds.Size);
            Assert.Equal(new Size(4, 4), normal.Bounds.Size);
            Assert.Equal(Color.FromRgb(134, 134, 134), ReadAt(window, selected, new Point(3, 3)));
            Assert.Equal(Color.FromRgb(134, 134, 134), ReadAt(window, normal, new Point(2, 2)));
            var arrow = Assert.Single(next.GetVisualDescendants().OfType<Control>(), p => p.Name == "PART_PipsChevron");
            if (OperatingSystem.IsWindows())
            {
                var glyph = Assert.IsType<TextBlock>(arrow);
                Assert.Equal("\uEDDC", glyph.Text);
                Assert.Equal(8, glyph.FontSize);
            }
            else Assert.IsType<global::Avalonia.Controls.Shapes.Path>(arrow);
            Assert.Equal(-90, Assert.IsType<RotateTransform>(Assert.IsType<TransformGroup>(arrow.RenderTransform).Children[0]).Angle);
            Assert.True(CountDark(window, next) > 60, "The chevron should render into the actual 200% capture.");

            pager.Orientation = Orientation.Vertical;
            Flush(window);
            Assert.Equal(new Size(24, 108), rail.Bounds.Size);
            Assert.Equal(new Rect(0, 84, 24, 24), next.Bounds);
            Assert.Equal(new Size(24, 12), pips[0].Bounds.Size);
            Assert.Equal(0, Assert.IsType<RotateTransform>(Assert.IsType<TransformGroup>(arrow.RenderTransform).Children[0]).Angle);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void HoverPressAndKeyboardFocusRemainSeparateFromSelectedAndThemeFollowsLocalTokens()
    {
        var pager = new PipsPager(10, 0);
        var window = Show(pager);
        try
        {
            var pips = VisiblePips(pager);
            var target = pips[1];
            var mark = Mark(target);
            var point = target.TranslatePoint(new Point(6, 12), window)!.Value;
            window.MouseMove(point, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(new Size(6, 6), mark.Bounds.Size);
            Assert.Equal(0, pager.SelectedPageIndex);
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(new Size(4, 4), mark.Bounds.Size);
            Assert.Equal(0, pager.SelectedPageIndex);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseMove(new Point(5, 5), RawInputModifiers.None);
            Flush(window);
            Assert.Equal(1, pager.SelectedPageIndex);
            Assert.Equal(new Size(6, 6), mark.Bounds.Size);
            Assert.Equal(default, Face(target).BorderThickness);

            var first = pips[0];
            Assert.True(first.Focus(NavigationMethod.Tab));
            Flush(window);
            Assert.Equal(new Thickness(2), Face(first).BorderThickness);
            Assert.Equal(new Size(4, 4), Mark(first).Bounds.Size);
            Assert.Equal(1, pager.SelectedPageIndex);

            var selectedOverride = new SolidColorBrush(Colors.Orange);
            var normalOverride = new SolidColorBrush(Colors.Aquamarine);
            window.Resources["AwA.PipsPagerSelectionIndicatorForegroundSelected"] = selectedOverride;
            window.Resources["PipsPagerSelectionIndicatorForeground"] = normalOverride;
            window.RequestedThemeVariant = ThemeVariant.Dark;
            Flush(window);
            Assert.Same(selectedOverride, mark.Background);
            Assert.Same(normalOverride, Mark(first).Background);
            pager.SelectedPipBrush = Brushes.HotPink;
            Assert.Same(Brushes.HotPink, mark.Background);
        }
        finally { window.Close(); }
    }

    private static NativeButton Nav(PipsPager pager, string name) =>
        Assert.Single(pager.GetVisualDescendants().OfType<NativeButton>(), button => button.Name == name);

    private static NativeRadioButton[] VisiblePips(PipsPager pager) =>
        pager.GetVisualDescendants().OfType<NativeRadioButton>().OrderBy(button => (int)button.Tag!).ToArray();

    private static Border Mark(Control pip) =>
        Assert.Single(pip.GetVisualDescendants().OfType<Border>(), part => part.Name == "PART_PipMark");

    private static Border Face(Control pip) =>
        Assert.Single(pip.GetVisualDescendants().OfType<Border>(), part => part.Name == "PART_PipFace");

    private static Color ReadAt(Window window, Control control, Point local)
    {
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var pixels = frame.Lock();
        var point = control.TranslatePoint(local, window)!.Value;
        return Read(pixels, (int)Math.Round(point.X * 2), (int)Math.Round(point.Y * 2));
    }

    private static int CountDark(Window window, Control button)
    {
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var pixels = frame.Lock();
        var origin = button.TranslatePoint(default, window)!.Value;
        int x0 = (int)Math.Round(origin.X * 2), y0 = (int)Math.Round(origin.Y * 2);
        int count = 0;
        for (int y = 4; y < 44; y++)
            for (int x = 4; x < 44; x++)
                if (Read(pixels, x0 + x, y0 + y).R < 180) count++;
        return count;
    }

    private static Color Read(ILockedFramebuffer pixels, int x, int y)
    {
        var bytes = new byte[4];
        Marshal.Copy(IntPtr.Add(pixels.Address, y * pixels.RowBytes + 4 * x), bytes, 0, 4);
        return pixels.Format == PixelFormat.Bgra8888
            ? Color.FromRgb(bytes[2], bytes[1], bytes[0])
            : Color.FromRgb(bytes[0], bytes[1], bytes[2]);
    }

    private static Window Show(Control content)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window
        {
            Width = 380, Height = 240, RequestedThemeVariant = ThemeVariant.Light,
            Content = new Grid { Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)), Children = { content } },
        };
        content.Margin = new Thickness(28);
        window.Show();
        window.SetRenderScaling(2);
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
