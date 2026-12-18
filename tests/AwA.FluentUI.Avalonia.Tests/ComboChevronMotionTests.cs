using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Interactivity;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ComboChevronMotionTests
{
    private static readonly ConditionalWeakTable<ComboBox, ManualFrames> Frames = new();
    [AvaloniaFact]
    public void PointerClickQueuesEarlyReboundAndLeavesNativePopupAndSelectionAlone()
    {
        var (window, combo, _) = Show();
        var point = TriggerPoint(combo, window);
        try
        {
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Assert.True(Sample(combo, 0));
            Assert.True(Sample(combo, 30));
            var beforeRelease = Offset(combo);
            Assert.InRange(beforeRelease, .47, .50);
            Assert.False(combo.IsDropDownOpen);

            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Assert.Equal(beforeRelease, Offset(combo));
            Assert.True(combo.IsDropDownOpen);
            Assert.Equal(1, combo.SelectedIndex);
            Assert.True(Sample(combo, 150));
            Assert.Equal(1.875, Offset(combo), 5);
            Assert.True(Sample(combo, 150 + (1000d / 12)));
            Assert.Equal(-.75, Offset(combo), 5);
            Assert.False(Sample(combo, 450));
            Assert.Equal(0, Offset(combo));
            Assert.True(combo.IsDropDownOpen);
            Assert.Equal(1, combo.SelectedIndex);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EarlyCaptureTransferReboundsEvenWithoutAnOwnerReleaseAndHeldPressDoesNotTick()
    {
        var (window, combo, other) = Show();
        var point = TriggerPoint(combo, window);
        IPointer? pointer = null;
        combo.AddHandler(InputElement.PointerPressedEvent, (_, args) => pointer = args.Pointer, RoutingStrategies.Tunnel);
        try
        {
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Assert.NotNull(pointer);
            pointer.Capture(combo); // Test an actual native capture loss, not a forged animation-phase event.
            Assert.True(Sample(combo, 0));
            Assert.True(Sample(combo, 30));
            pointer.Capture(other);
            Assert.Same(other, pointer.Captured);
            Assert.True(Sample(combo, 150));
            Assert.Equal(1.875, Offset(combo), 5);
            Assert.True(Sample(combo, 150 + (1000d / 12)));
            Assert.Equal(-.75, Offset(combo), 5);
            Assert.False(Sample(combo, 450));
            Assert.Equal(0, Offset(combo));
            Assert.False(combo.IsDropDownOpen);
            pointer.Capture(null);
            var outside = other.TranslatePoint(new Point(10, 10), window)!.Value;
            window.MouseUp(outside, MouseButton.Left, RawInputModifiers.None);

            window.MouseMove(point, RawInputModifiers.None);
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Assert.True(Sample(combo, 500));
            Assert.False(Sample(combo, 650));
            Assert.Equal(1.875, Offset(combo), 5);
            Assert.False(Sample(combo, 1100));
            Assert.Equal(1.875, Offset(combo), 5);
            window.MouseMove(outside, RawInputModifiers.LeftMouseButton);
            Assert.True(Sample(combo, 1200));
            Assert.True(Sample(combo, 1200 + (1000d / 12)));
            Assert.Equal(-.75, Offset(combo), 5);
            Assert.False(Sample(combo, 1500));
            Assert.Equal(0, Offset(combo));
            window.MouseUp(outside, MouseButton.Left, RawInputModifiers.None);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void RepressDuringQueuedDownCancelsPendingReleaseAndKeepsTheCurrentPose()
    {
        var (window, combo, other) = Show();
        var point = TriggerPoint(combo, window);
        var outside = other.TranslatePoint(new Point(10, 10), window)!.Value;
        IPointer? pointer = null;
        combo.AddHandler(InputElement.PointerPressedEvent, (_, args) => pointer = args.Pointer, RoutingStrategies.Tunnel);
        try
        {
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Assert.NotNull(pointer);
            pointer.Capture(combo);
            Assert.True(Sample(combo, 0));
            Assert.True(Sample(combo, 30));
            pointer.Capture(other);
            window.MouseMove(outside, RawInputModifiers.LeftMouseButton);
            window.MouseUp(outside, MouseButton.Left, RawInputModifiers.None);
            pointer.Capture(null);
            var before = Offset(combo);
            Assert.False(combo.IsDropDownOpen);
            window.MouseMove(point, RawInputModifiers.None);
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Assert.Equal(before, Offset(combo));
            Assert.False(Sample(combo, 150));
            Assert.Equal(1.875, Offset(combo), 5);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Assert.True(combo.IsDropDownOpen);
            Assert.True(Sample(combo, 175));
            Assert.True(Sample(combo, 175 + (1000d / 12)));
            Assert.Equal(-.75, Offset(combo), 5);
            Assert.False(Sample(combo, 475));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void KeyboardAndNativePopupRowsDoNotAnimateTheTrigger()
    {
        var (window, combo, _) = Show();
        try
        {
            FindPopup(combo).ShouldUseOverlayLayer = true;
            Assert.True(combo.Focus(NavigationMethod.Tab));
            window.KeyPressQwerty(PhysicalKey.F4, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.F4, RawInputModifiers.None);
            Flush(window);
            Assert.True(combo.IsDropDownOpen);
            Assert.False(Sample(combo, 0));
            Assert.Equal(0, Offset(combo));
            // Finish the independent popup reveal before routing mouse input to an actual option.
            combo.ReduceMotion = true;
            Flush(window);
            combo.ReduceMotion = false;

            var target = Assert.IsType<ComboBoxItem>(combo.ContainerFromIndex(2));
            var location = target.TranslatePoint(new Point(14, target.Bounds.Height / 2), window)!.Value;
            window.MouseDown(location, MouseButton.Left, RawInputModifiers.None);
            Assert.False(Sample(combo, 30));
            Assert.Equal(0, Offset(combo));
            window.MouseUp(location, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(2, combo.SelectedIndex);
            Assert.False(combo.IsDropDownOpen);
            Assert.Equal(0, Offset(combo));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ReduceMotionDisabledThemeAndEditableTransitionsCannotLeaveOrReplayAStaleOffset()
    {
        var (window, combo, _) = Show();
        var point = TriggerPoint(combo, window);
        try
        {
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Assert.True(Sample(combo, 0));
            Assert.True(Sample(combo, 30));
            Assert.True(Offset(combo) > 0);
            combo.ReduceMotion = true;
            Assert.Equal(0, Offset(combo));
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Assert.False(Sample(combo, 200));
            Assert.True(combo.IsDropDownOpen);
            combo.IsDropDownOpen = false;

            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Assert.False(Sample(combo, 300));
            Assert.Equal(0, Offset(combo));
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            combo.IsDropDownOpen = false;
            combo.ReduceMotion = false;
            Flush(window);

            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Assert.True(Sample(combo, 400));
            Assert.True(Sample(combo, 430));
            window.RequestedThemeVariant = ThemeVariant.Dark;
            Assert.Equal(0, Offset(combo));
            Assert.False(Sample(combo, 450));
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            combo.IsDropDownOpen = false;
            Flush(window);

            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Assert.True(Sample(combo, 500));
            Assert.True(Sample(combo, 530));
            combo.IsEnabled = false;
            Assert.Equal(0, Offset(combo));
            Assert.False(Sample(combo, 560));
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            combo.IsEnabled = true;
            combo.IsEditable = true;
            Flush(window);
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            Assert.False(Sample(combo, 700));
            Assert.Equal(0, Offset(combo));
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
        }
        finally { window.Close(); }
    }

    private static (Window Window, ComboBox Combo, NativeButton Other) Show()
    {
        AwATheme.Install(Application.Current!);
        var clock = new ManualFrames();
        var ctor = typeof(ComboBox).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, binder: null,
            types: [typeof(Action<TopLevel, Action<TimeSpan>>)], modifiers: null);
        Assert.NotNull(ctor);
        var combo = Assert.IsType<ComboBox>(ctor.Invoke([(Action<TopLevel, Action<TimeSpan>>)clock.Queue]));
        combo.ItemsSource = new[] { "Blue", "Green", "Red", "Yellow" };
        combo.Width = 190;
        combo.SelectedIndex = 1;
        Frames.Add(combo, clock);
        var other = new NativeButton { Content = "Other" };
        Canvas.SetLeft(combo, 70);
        Canvas.SetTop(combo, 155);
        Canvas.SetLeft(other, 310);
        Canvas.SetTop(other, 120);
        var window = new Window
        {
            Width = 460, Height = 380, RequestedThemeVariant = ThemeVariant.Light,
            Content = new Canvas { Children = { combo, other } },
        };
        window.Show();
        Flush(window);
        return (window, combo, other);
    }

    private static Popup FindPopup(ComboBox combo) =>
        Assert.Single(combo.GetVisualDescendants().OfType<Popup>(), p => p.Name == "PART_Popup");

    private static Point TriggerPoint(ComboBox combo, Window window) =>
        Assert.IsType<Point>(combo.TranslatePoint(new Point(combo.Bounds.Width - 20, combo.Bounds.Height / 2), window));

    private static bool Sample(ComboBox combo, double milliseconds) => Frames.GetValue(combo, _ => throw new InvalidOperationException()).Step(milliseconds);

    private sealed class ManualFrames
    {
        private Action<TimeSpan>? _queued;

        public void Queue(TopLevel root, Action<TimeSpan> frame)
        {
            Assert.Null(_queued); // A control may have no more than one outstanding chevron frame.
            _queued = frame;
        }

        public bool Step(double milliseconds)
        {
            var frame = _queued;
            _queued = null;
            frame?.Invoke(TimeSpan.FromMilliseconds(milliseconds));
            return _queued is not null;
        }
    }

    private static double Offset(ComboBox combo)
    {
        var glyph = Assert.Single(combo.GetVisualDescendants().OfType<Control>(), item => item.Name == "PART_AwASmallChevron");
        return Assert.IsType<double>(glyph.GetType().GetProperty("VerticalOffset")?.GetValue(glyph));
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
