using System;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class AnnotatedScrollBarTests
{
    [AvaloniaFact]
    public void VerticalGalleryPlacesFilteredMarkersAndKeepsNativeInvokeAndRange()
    {
        var labels = new ObservableCollection<ScrollAnnotation>
        {
            new(100, "Winter"), new(33, "Summer", "July section"), new(35, "Hidden near July"),
            new(0, "Spring"), new(66, "Autumn")
        };
        var bar = new AnnotatedScrollBar { Width = 100, Height = 200, Maximum = 100, ViewportSize = 20, Labels = labels };
        AutomationProperties.SetName(bar, "Year range");
        ScrollAnnotation? detail = null;
        bar.DetailLabelRequested = annotation => detail = annotation;
        var window = Show(bar);
        try
        {
            var markers = Markers(bar);
            Assert.Equal(new[] { "Spring", "Summer", "Autumn", "Winter" }, markers.Select(Label));
            Assert.Equal(0, markers[0].Bounds.Top, 2);
            Assert.Equal(200, markers[^1].Bounds.Bottom, 2);
            Assert.Equal((200 - markers[1].Bounds.Height) * .33, markers[1].Bounds.Top, 0);
            var track = Assert.Single(bar.GetVisualDescendants().OfType<Track>());
            Assert.Equal(14, track.Bounds.Width, 2);
            Assert.True(markers.All(marker => marker.Bounds.Right <= 84));

            var automation = ControlAutomationPeer.CreatePeerForElement(bar)!;
            Assert.Equal(AutomationControlType.ScrollBar, automation.GetAutomationControlType());
            var range = Assert.IsAssignableFrom<IRangeValueProvider>(automation);
            Assert.Equal(0, range.Value);
            var summerPeer = Assert.Single(Descendants(automation), peer => peer.GetName() == "July section");
            Assert.Equal(AutomationControlType.Button, summerPeer.GetAutomationControlType());
            Assert.IsAssignableFrom<IInvokeProvider>(summerPeer).Invoke();
            Flush(window);
            Assert.Equal(33, range.Value);
            Assert.Equal(FontWeight.SemiBold, Assert.IsType<TextBlock>(markers[1].Content).FontWeight);
            Assert.Same(markers[1], Markers(bar)[1]);

            var autumnLocation = Location(markers[2], window);
            window.MouseMove(autumnLocation, RawInputModifiers.None);
            Assert.Equal(labels[4], detail);
            window.MouseDown(autumnLocation, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(autumnLocation, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(66, bar.Value);
            bar.IsEnabled = false;
            window.MouseDown(Location(markers[0], window), MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(Location(markers[0], window), MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(66, bar.Value);

            labels.RemoveAt(1);
            Flush(window);
            Assert.Equal(new[] { "Spring", "Hidden near July", "Autumn", "Winter" }, Markers(bar).Select(Label));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void HorizontalNativeThumbKeyboardAndMarkersScrollOnlyTheConnectedAxis()
    {
        var source = new NativeScrollViewer
        {
            Height = 90, Width = 220, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            Content = new global::Avalonia.Controls.Border { Width = 700, Height = 450, Background = Brushes.Transparent },
        };
        var bar = new AnnotatedScrollBar
        {
            Width = 250, Height = 64, Orientation = Orientation.Horizontal, Source = source,
            LargeChange = 40, SmallChange = 10, ReduceMotion = true,
            Labels = [new(0, "Beginning"), new(120, "Second"), new(300, "Third")],
        };
        var window = Show(new StackPanel { Children = { bar, source } });
        try
        {
            source.Offset = new Vector(60, 45);
            Flush(window);
            Assert.Equal(60, bar.Value);
            var markers = Markers(bar);
            Assert.Equal(0, markers[0].Bounds.Left, 2);
            Assert.Equal((250 - markers[2].Bounds.Width) * 300 / bar.Maximum, markers[2].Bounds.Left, 0);
            Assert.All(markers, marker => Assert.Equal(0, marker.Bounds.Top, 2));

            Assert.True(bar.Focus(NavigationMethod.Tab));
            Press(window, PhysicalKey.PageDown);
            Assert.Equal(new Vector(100, 45), source.Offset);
            Press(window, PhysicalKey.ArrowRight);
            Assert.Equal(new Vector(110, 45), source.Offset);

            Assert.True(markers[2].Focus(NavigationMethod.Tab));
            Press(window, PhysicalKey.Space);
            Assert.Equal(new Vector(300, 45), source.Offset);

            var thumb = Assert.Single(bar.GetVisualDescendants().OfType<Thumb>());
            var start = Location(thumb, window);
            var destination = new Point(start.X + 22, start.Y);
            window.MouseMove(start, RawInputModifiers.None);
            window.MouseDown(start, MouseButton.Left, RawInputModifiers.None);
            window.MouseMove(destination, RawInputModifiers.LeftMouseButton);
            window.MouseUp(destination, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.True(source.Offset.X > 300);
            Assert.Equal(45, source.Offset.Y);
            Assert.Equal(source.Offset.X, bar.Value);

            window.MouseWheel(Location(thumb, window), new Vector(0, -1), RawInputModifiers.None);
            Flush(window);
            Assert.True(bar.Value > 300);
            Assert.Equal(bar.Value, source.Offset.X);
        }
        finally { window.Close(); }
    }

    private static NativeButton[] Markers(AnnotatedScrollBar bar) =>
        bar.GetVisualDescendants().OfType<NativeButton>().Where(button => button.Content is TextBlock).ToArray();

    private static string? Label(NativeButton button) => Assert.IsType<TextBlock>(button.Content).Text;

    private static System.Collections.Generic.IEnumerable<AutomationPeer> Descendants(AutomationPeer root)
    {
        foreach (var child in root.GetChildren() ?? Array.Empty<AutomationPeer>())
        {
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }

    private static Point Location(Control control, Window window) =>
        Assert.IsType<Point>(control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window));

    private static Window Show(Control content)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window
        {
            Width = 420, Height = 370, Content = new StackPanel { Children = { content } },
        };
        window.Show();
        Flush(window);
        return window;
    }

    private static void Press(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Flush(window);
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
