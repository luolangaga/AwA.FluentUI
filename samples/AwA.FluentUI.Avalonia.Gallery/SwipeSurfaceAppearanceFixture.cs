using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class SwipeSurfaceAppearanceFixture
{
    public static Window Create(bool replayOutside = false, bool replayCross = false)
    {
        var swipe = new SwipeControl
        {
            Width = 500, Height = 68, HorizontalAlignment = HorizontalAlignment.Left,
            BorderBrush = new SolidColorBrush(Color.FromRgb(251, 251, 251)),
            BorderThickness = new Thickness(1),
            Content = new TextBlock
            {
                Text = "Swipe Right", FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
            },
            LeftItems = new SwipeItems(SwipeMode.Reveal,
                new SwipeItem("Accept", () => { }) { IconSource = "\uE8FB" },
                new SwipeItem("Flag", () => { }) { IconSource = "\uE7C1" }),
        };
        AutomationProperties.SetName(swipe, "Swipe face parity");
        var frame = new StackPanel { Margin = new Thickness(40, 32, 0, 0), Children = { swipe } };
        if (replayOutside)
        {
            var open = new Button("Reveal actions");
            var replay = new Button("Replay outside press");
            var target = new Button("Outside target") { ClickMode = ClickMode.Press };
            var status = new TextBlock { Text = "Outside clicks: 0; reveal None" };
            int clicks = 0;
            open.Click += (_, _) => swipe.Open(SwipeSide.Left);
            target.Click += (_, _) => status.Text = $"Outside clicks: {++clicks}; reveal {swipe.OpenSide}";
            replay.Click += (_, _) =>
            {
                if (TopLevel.GetTopLevel(target) is not { } root ||
                    target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), root) is not Point at)
                    return;
                var pointer = new Pointer(244, PointerType.Mouse, true);
                var press = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
                target.RaiseEvent(new PointerPressedEventArgs(target, pointer, root, at, (ulong)Environment.TickCount64,
                    press, KeyModifiers.None));
                var up = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);
                target.RaiseEvent(new PointerReleasedEventArgs(target, pointer, root, at, (ulong)Environment.TickCount64,
                    up, KeyModifiers.None, MouseButton.Left));
                pointer.Dispose();
            };
            frame.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { open, replay, target } });
            frame.Children.Add(status);
        }
        if (replayCross && swipe.Content is TextBlock source)
        {
            swipe.RightItems = new SwipeItems(SwipeMode.Reveal, new SwipeItem("Archive right", () => { }));
            var open = new Button("Open left tray");
            var replay = new Button("Replay leftward drag");
            var status = new TextBlock { Text = "Tray None; replay 0" };
            int plays = 0;
            open.Click += (_, _) =>
            {
                swipe.Open(SwipeSide.Left);
                status.Text = $"Tray {swipe.OpenSide}; replay {plays}";
            };
            replay.Click += (_, _) => DispatcherTimer.RunOnce(() =>
            {
                if (TopLevel.GetTopLevel(swipe) is not { } root ||
                    source.TranslatePoint(new Point(source.Bounds.Width / 2, source.Bounds.Height / 2), root) is not Point from)
                    return;
                var pointer = new Pointer(500 + plays, PointerType.Mouse, true);
                var press = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
                var move = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.Other);
                var up = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);
                var near = new Point(from.X - 20, from.Y);
                var far = new Point(from.X - 250, from.Y);
                source.RaiseEvent(new PointerPressedEventArgs(source, pointer, root, from,
                    (ulong)Environment.TickCount64, press, KeyModifiers.None));
                DispatcherTimer.RunOnce(() =>
                {
                    source.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent, source, pointer, root, near,
                        (ulong)Environment.TickCount64, move, KeyModifiers.None));
                    var receiver = pointer.Captured as InputElement ?? source;
                    receiver.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent, receiver, pointer, root, far,
                        (ulong)Environment.TickCount64, move, KeyModifiers.None));
                    DispatcherTimer.RunOnce(() =>
                    {
                        receiver.RaiseEvent(new PointerReleasedEventArgs(receiver, pointer, root, far,
                            (ulong)Environment.TickCount64, up, KeyModifiers.None, MouseButton.Left));
                        pointer.Dispose();
                        status.Text = $"Tray {swipe.OpenSide}; replay {++plays}";
                    }, TimeSpan.FromMilliseconds(90));
                }, TimeSpan.FromMilliseconds(65));
            }, TimeSpan.FromMilliseconds(320));
            frame.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { open, replay } });
            frame.Children.Add(status);
        }
        return new Window
        {
            Title = "AwA Avalonia Swipe Appearance Acceptance",
            ShowActivated = false, Width = 580, Height = replayOutside || replayCross ? 220 : 160,
            RequestedThemeVariant = ThemeVariant.Light, WindowDecorations = WindowDecorations.None,
            Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)),
            Content = frame,
        };
    }
}
