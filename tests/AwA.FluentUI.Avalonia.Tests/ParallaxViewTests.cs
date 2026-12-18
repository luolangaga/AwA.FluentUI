using System.Linq;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using AwA.FluentUI.Avalonia.Layout;
using NativeCanvas = global::Avalonia.Controls.Canvas;
using NativeStackPanel = global::Avalonia.Controls.StackPanel;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ParallaxViewTests
{
    [AvaloniaFact]
    public void NativeScrollOffsetsDriveBothAxesWithClampingRatioAndLiveExtent()
    {
        var content = new global::Avalonia.Controls.Border { Width = 500, Height = 460 };
        var viewer = MakeViewer(content);
        var layer = new ParallaxView(new TextBlock { Text = "Layer" })
        {
            Source = viewer, Width = 120, Height = 64, HorizontalShift = 60, VerticalShift = -80,
            HorizontalSourceStartOffset = 20, HorizontalSourceEndOffset = 120, MaxHorizontalShiftRatio = .4,
            VerticalSourceStartOffset = 30, VerticalSourceEndOffset = 130,
        };
        var window = Show(new NativeStackPanel { Children = { layer, viewer } });
        try
        {
            var translation = Translation(layer);
            Assert.Equal(0, translation.X);
            Assert.Equal(-80, translation.Y);
            Assert.Equal(new Size(180, 144), layer.GetVisualChildren().Single().Bounds.Size);
            Assert.True(layer.ClipToBounds);

            viewer.ScrollTo(70, 80);
            Flush(window);
            Assert.Equal(-20, translation.X, 3);
            Assert.Equal(-40, translation.Y, 3);
            viewer.ScrollTo(180, 180);
            Flush(window);
            Assert.Equal(-40, translation.X, 3);
            Assert.Equal(0, translation.Y, 3);

            layer.IsHorizontalShiftClamped = false;
            layer.IsVerticalShiftClamped = false;
            Assert.Equal(-64, translation.X, 3);
            Assert.Equal(40, translation.Y, 3);

            layer.VerticalSourceEndOffset = null;
            layer.VerticalSourceStartOffset = 0;
            layer.VerticalShift = 92;
            Assert.Equal(-92 * 180 / viewer.ScrollableHeight, translation.Y, 3);
            var previous = translation.Y;
            content.Height = 600;
            Flush(window);
            Assert.Equal(-92 * 180 / viewer.ScrollableHeight, translation.Y, 3);
            Assert.True(translation.Y > previous);
            layer.VerticalSourceEndOffset = 0;
            Assert.Equal(0, translation.Y);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void WheelMovesClippedNativeContentAndReattachmentUsesOnlyCurrentSource()
    {
        var viewer = MakeViewer(new global::Avalonia.Controls.Border { Width = 200, Height = 500, Background = Brushes.Transparent });
        var other = MakeViewer(new global::Avalonia.Controls.Border { Width = 200, Height = 500, Background = Brushes.Transparent });
        int clicks = 0;
        var buttonTransform = new TranslateTransform(2, 0);
        var button = new global::Avalonia.Controls.Button { Content = "Layer action", Width = 90, Height = 26, RenderTransform = buttonTransform };
        button.Click += (_, _) => clicks++;
        var canvas = new NativeCanvas { Children = { button }, Background = Brushes.Transparent };
        NativeCanvas.SetTop(button, 72);
        NativeCanvas.SetLeft(button, 12);
        var layer = new ParallaxView(canvas) { Source = viewer, Width = 200, Height = 64, VerticalShift = 92 };
        var stack = new NativeStackPanel { Children = { layer, viewer, other } };
        var window = Show(stack);
        try
        {
            void ClickButton()
            {
                var point = Assert.IsType<Point>(button.TranslatePoint(new Point(10, 10), window));
                window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
                window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
                Flush(window);
            }

            ClickButton();
            Assert.Equal(0, clicks);
            var pointer = Assert.IsType<Point>(viewer.TranslatePoint(new Point(20, 50), window));
            window.MouseWheel(pointer, new Vector(0, -1), RawInputModifiers.None);
            Flush(window);
            Assert.True(viewer.VerticalOffset > 0);
            var translation = Translation(layer);
            Assert.True(translation.Y < 0);

            viewer.ScrollTo(0, viewer.ScrollableHeight / 2);
            Flush(window);
            Assert.Equal(-46, translation.Y, 3);
            ClickButton();
            Assert.Equal(1, clicks);
            Assert.Same(buttonTransform, button.RenderTransform);

            layer.Source = other;
            Assert.Equal(0, translation.Y);
            viewer.ScrollTo(0, viewer.ScrollableHeight);
            Assert.Equal(0, translation.Y);
            stack.Children.Remove(layer);
            Flush(window);
            other.ScrollTo(0, other.ScrollableHeight / 2);
            Flush(window);
            Assert.Equal(0, translation.Y);
            stack.Children.Insert(0, layer);
            Flush(window);
            Assert.Equal(-46, translation.Y, 3);
            layer.Source = null;
            Assert.Equal(0, translation.Y);
        }
        finally { window.Close(); }
    }

    private static TranslateTransform Translation(ParallaxView layer) =>
        Assert.IsType<TranslateTransform>(layer.GetVisualChildren().Single().RenderTransform);

    private static ScrollView MakeViewer(Control content) => new(content)
    {
        Width = 200, Height = 120, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
    };

    private static Window Show(Control content)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window { Width = 350, Height = 400, Content = content };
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
