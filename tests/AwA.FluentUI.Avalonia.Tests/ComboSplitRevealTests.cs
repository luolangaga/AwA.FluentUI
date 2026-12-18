using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ComboSplitRevealTests
{
    [AvaloniaFact]
    public void NonEditableGreenStartsWithTwoClippedEdgesButKeepsTheSelectedModel()
    {
        AwATheme.Install(Application.Current!);
        var colors = new[] { "Blue", "Green", "Red", "Yellow" };
        var combo = new ComboBox(colors) { Width = 200, SelectedIndex = 1 };
        var canvas = new Canvas { Children = { combo } };
        Canvas.SetLeft(combo, 80);
        Canvas.SetTop(combo, 170);
        var window = new Window { Width = 440, Height = 410, Content = canvas };
        window.Show();
        try
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            combo.IsDropDownOpen = true;
            var surface = FindSurface(combo);
            surface.UpdateLayout();
            window.UpdateLayout();
            // Inspect the synchronous initial inset before the render clock can advance.

            var clip = Assert.IsType<RectangleGeometry>(surface.Clip);
            double height = surface.Bounds.Height;
            Assert.True(height > 140);
            Assert.True(clip.Rect.Y > 0, $"Clip {clip.Rect}; surface {surface.Bounds}; trigger {combo.Bounds}; center {combo.TranslatePoint(new Point(combo.Bounds.Width / 2, combo.Bounds.Height / 2), surface)}.");
            Assert.True(clip.Rect.Bottom < height, $"Clip {clip.Rect}; surface {surface.Bounds}; trigger {combo.Bounds}; center {combo.TranslatePoint(new Point(combo.Bounds.Width / 2, combo.Bounds.Height / 2), surface)}; item {combo.ContainerFromIndex(1)?.Bounds}.");
            Assert.InRange(clip.Rect.Height / height, 0.48, 0.65);
            Assert.Same(colors[1], combo.SelectedItem);
            var selected = Assert.IsType<ComboBoxItem>(combo.ContainerFromIndex(1));
            Assert.True(selected.IsSelected);

            combo.IsDropDownOpen = false;
            Assert.Null(surface.Clip);
            Assert.Same(colors[1], combo.SelectedItem);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void QuickReopenAndReducedMotionReleaseTheClipWithoutClosingTheActivePopup()
    {
        AwATheme.Install(Application.Current!);
        var first = new ComboBox(new[] { 1, 2, 3, 4 }) { SelectedIndex = 1, Width = 180 };
        var second = new ComboBox(new[] { 1, 2, 3, 4 }) { SelectedIndex = 2, Width = 180 };
        var canvas = new Canvas { Children = { first, second } };
        Canvas.SetLeft(first, 50);
        Canvas.SetTop(first, 155);
        Canvas.SetLeft(second, 240);
        Canvas.SetTop(second, 155);
        var window = new Window { Width = 460, Height = 360, Content = canvas };
        window.Show();
        try
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            first.IsDropDownOpen = true;
            var firstSurface = FindSurface(first);
            var firstClip = Assert.IsType<RectangleGeometry>(firstSurface.Clip);
            first.IsDropDownOpen = false;
            Assert.Null(firstSurface.Clip);
            first.IsDropDownOpen = true;
            Assert.NotSame(firstClip, Assert.IsType<RectangleGeometry>(firstSurface.Clip));
            first.IsDropDownOpen = false;

            second.IsDropDownOpen = true;
            var secondSurface = FindSurface(second);
            Assert.IsType<RectangleGeometry>(secondSurface.Clip);
            Assert.NotSame(firstClip, secondSurface.Clip);
            second.ReduceMotion = true;
            Assert.Null(secondSurface.Clip);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
            Dispatcher.UIThread.RunJobs();
            Assert.True(second.IsDropDownOpen);
            Assert.Equal(2, second.SelectedIndex);

            second.IsDropDownOpen = false;
            second.IsDropDownOpen = true;
            Assert.Null(secondSurface.Clip);
            Assert.True(second.IsDropDownOpen);
        }
        finally
        {
            window.Close();
        }
    }


    [AvaloniaFact]
    public void AnimatedFramesPublishNewClipResourcesWithoutReopeningThePopup()
    {
        AwATheme.Install(Application.Current!);
        var combo = new ComboBox(new[] { "Blue", "Green", "Red", "Yellow" }) { SelectedIndex = 1, Width = 200 };
        var canvas = new Canvas { Children = { combo } };
        Canvas.SetLeft(combo, 80);
        Canvas.SetTop(combo, 170);
        var window = new Window { Width = 440, Height = 410, Content = canvas };
        window.Show();
        try
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            combo.IsDropDownOpen = true;
            var surface = FindSurface(combo);
            surface.UpdateLayout();
            window.UpdateLayout();

            // Drive the same native frame callback at known times; the test does
            // not depend on OS scheduling or wait for an animation in real time.
            var frame = typeof(ComboBox).GetMethod("AdvancePopupReveal", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.NotNull(frame);
            frame.Invoke(combo, [TimeSpan.Zero]);
            var initial = Assert.IsType<RectangleGeometry>(surface.Clip);
            var initialRect = initial.Rect;
            frame.Invoke(combo, [TimeSpan.FromMilliseconds(46)]);
            var next = Assert.IsType<RectangleGeometry>(surface.Clip);
            Assert.NotSame(initial, next);
            Assert.Equal(initialRect, initial.Rect);
            Assert.True(next.Rect.Height > initial.Rect.Height);
            Assert.True(next.Rect.Height < surface.Bounds.Height);
            Assert.True(combo.IsDropDownOpen);
            Assert.Equal(1, combo.SelectedIndex);
            frame.Invoke(combo, [TimeSpan.FromMilliseconds(225)]);
            Assert.Null(surface.Clip);
            Assert.True(combo.IsDropDownOpen);
        }
        finally
        {
            window.Close();
        }
    }


    private static Border FindSurface(ComboBox combo)
    {
        var popup = Assert.Single(combo.GetVisualDescendants().OfType<Popup>(), p => p.Name == "PART_Popup");
        return Assert.IsType<Border>(popup.Child);
    }
}

