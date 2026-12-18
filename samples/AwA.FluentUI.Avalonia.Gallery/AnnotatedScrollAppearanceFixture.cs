using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class AnnotatedScrollAppearanceFixture
{
    public static Window Create()
    {
        var rows = new StackPanel();
        for (var i = 1; i <= 5; i++)
            rows.Children.Add(new TextBlock { Text = $"Entry {i}", Height = 50, Padding = new Thickness(12, 8) });
        var source = new global::AwA.FluentUI.Avalonia.Layout.ScrollView
        {
            Width = 200, Height = 150, Content = rows,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalAlignment = VerticalAlignment.Top,
        };
        AutomationProperties.SetName(source, "Season entries");
        var bar = new AnnotatedScrollBar
        {
            Width = 100, Height = 200, Maximum = 100, Orientation = Orientation.Vertical, Source = source,
            Labels = [new(0, "Spring", "Spring details"), new(33, "Summer", "Summer details"),
                new(66, "Autumn", "Autumn details"), new(100, "Winter", "Winter details")],
        };
        AutomationProperties.SetName(bar, "Season timeline");
        var status = new TextBlock();
        void Sync() => status.Text = FormattableString.Invariant($"Season scroll offset {source.Offset.Y:0}");
        source.ScrollChanged += (_, _) => Sync();
        Sync();
        return new Window
        {
            Title = "AwA Avalonia Annotated Scroll Acceptance", ShowActivated = false,
            Width = 420, Height = 310, RequestedThemeVariant = ThemeVariant.Light,
            WindowDecorations = WindowDecorations.None,
            Content = new StackPanel
            {
                Margin = new Thickness(32, 24), Spacing = 8,
                Children = { new StackPanel { Orientation = Orientation.Horizontal, Spacing = 18, Children = { bar, source } }, status },
            },
        };
    }
}