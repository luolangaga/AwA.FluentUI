using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class ParallaxAppearanceFixture
{
    public static Window Create()
    {
        var content = new StackPanel();
        for (var i = 1; i <= 15; i++)
            content.Children.Add(new TextBlock { Text = $"Stop {i}", Height = 42, Padding = new Thickness(12, 8) });
        var source = new global::AwA.FluentUI.Avalonia.Layout.ScrollView
        {
            Width = 340, Height = 150, Content = content,
            VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        };
        AutomationProperties.SetName(source, "Railway scroll source");
        var strips = new StackPanel();
        foreach (var (label, brush) in new[] { ("First station", Brushes.DarkBlue), ("Midway station", Brushes.DarkGreen), ("Last station", Brushes.DarkRed) })
            strips.Children.Add(new Border
            {
                Height = 52, Background = brush,
                Child = new TextBlock { Text = label, Foreground = Brushes.White, Margin = new Thickness(12, 10) },
            });
        var parallax = new global::AwA.FluentUI.Avalonia.Layout.ParallaxView(strips)
        {
            Width = 340, Height = 64, VerticalShift = 92, Source = source,
        };
        var status = new TextBlock();
        void Report()
        {
            if (strips.TranslatePoint(new Point(0, 0), parallax) is { } actual)
            {
                string next = FormattableString.Invariant($"Parallax Y {actual.Y:0}; window {parallax.Bounds.Height:0}");
                if (status.Text != next) status.Text = next;
            }
        }
        void ScheduleReport() => Dispatcher.UIThread.Post(Report, DispatcherPriority.Background);
        source.ScrollChanged += (_, _) => ScheduleReport();
        parallax.LayoutUpdated += (_, _) => Report();

        return new Window
        {
            Title = "AwA Avalonia Parallax Acceptance", ShowActivated = false,
            Width = 420, Height = 310, RequestedThemeVariant = ThemeVariant.Light,
            WindowDecorations = WindowDecorations.None,
            Content = new StackPanel { Margin = new Thickness(32, 24), Spacing = 8, Children = { parallax, source, status } },
        };
    }
}