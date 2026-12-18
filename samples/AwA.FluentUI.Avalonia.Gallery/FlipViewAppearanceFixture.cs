using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class FlipViewAppearanceFixture
{
    public static Window Create(bool vertical = false, bool replay = false, bool neighbor = false)
    {
        static Control Page(string name, string color) => new Border
        {
            Background = new SolidColorBrush(Color.Parse(color)),
            Child = new TextBlock { Text = name, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        IEnumerable<object> pages = neighbor
            ? new[] { Page("Page one", "#90313A"), Page("Page two", "#009654"), Page("Page three", "#344773") }
            : new[] { "Page one", "Page two", "Page three" };
        var flip = new FlipView(pages)
        {
            Width = 400, Height = 270, IsLooping = false,
            Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal,
            ShowIndicators = false, HorizontalAlignment = HorizontalAlignment.Left,
            Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)),
        };
        AutomationProperties.SetName(flip, vertical ? "Vertical FlipView diagnostic" : "Horizontal FlipView diagnostic");
        var status = new TextBlock { Text = "Selected page: 1" };
        flip.SelectedIndexChanged += (_, _) => status.Text = $"Selected page: {flip.SelectedIndex + 1}";
        var content = new StackPanel { Margin = new Thickness(32, 24), Spacing = 12, Children = { flip, status } };
        if (replay)
        {
            Action? finishHeldGesture = null;
            void Gesture(int distance, bool hold = false)
            {
                if (finishHeldGesture is not null || TopLevel.GetTopLevel(flip) is not { } root) return;
                var expected = flip.SelectedIndex == 0 ? "Page one" : "Page two";
                var source = flip.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(v => v.Text == expected);
                if (source?.TranslatePoint(new Point(source.Bounds.Width / 2, source.Bounds.Height / 2), root) is not Point from) return;
                var pointer = new Pointer(225, PointerType.Mouse, true);
                var stamp = (ulong)Environment.TickCount64;
                var down = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
                var moving = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.Other);
                var up = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);
                source.RaiseEvent(new PointerPressedEventArgs(source, pointer, root, from, stamp, down, KeyModifiers.None));
                DispatcherTimer.RunOnce(() =>
                {
                    var to = new Point(from.X, from.Y - distance);
                    source.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent, source, pointer, root, to,
                        (ulong)Environment.TickCount64, moving, KeyModifiers.None));
                    void Finish()
                    {
                        finishHeldGesture = null;
                        var receiver = pointer.Captured as InputElement ?? source;
                        receiver.RaiseEvent(new PointerReleasedEventArgs(receiver, pointer, root, to,
                            (ulong)Environment.TickCount64, up, KeyModifiers.None, MouseButton.Left));
                        pointer.Dispose();
                        status.Text = $"Gesture {distance}, page {flip.SelectedIndex + 1}";
                    }
                    if (hold)
                    {
                        finishHeldGesture = Finish;
                        status.Text = $"Holding {distance}, page {flip.SelectedIndex + 1}";
                    }
                    else DispatcherTimer.RunOnce(Finish, TimeSpan.FromMilliseconds(200));
                }, TimeSpan.FromMilliseconds(70));
            }

            var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            if (neighbor)
            {
                var hold = new Button("Hold 45 DIP drag");
                var release = new Button("Release held drag");
                hold.Click += (_, _) => Gesture(45, hold: true);
                release.Click += (_, _) => finishHeldGesture?.Invoke();
                actions.Children.Add(hold);
                actions.Children.Add(release);
            }
            else
            {
                var shortButton = new Button("Replay 45 DIP drag");
                shortButton.Click += (_, _) => Gesture(45);
                actions.Children.Add(shortButton);
            }
            var longButton = new Button("Replay 75 DIP drag");
            longButton.Click += (_, _) => Gesture(75);
            actions.Children.Add(longButton);
            content.Children.Add(actions);
        }
        return new Window
        {
            Title = "AwA Avalonia FlipView Appearance Acceptance",
            ShowActivated = false, Width = neighbor ? 520 : 480, Height = replay ? 430 : 360, CanResize = false,
            RequestedThemeVariant = ThemeVariant.Light, Content = content,
        };
    }
}
