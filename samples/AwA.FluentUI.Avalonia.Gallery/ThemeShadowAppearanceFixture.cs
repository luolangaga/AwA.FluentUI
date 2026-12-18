using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class ThemeShadowAppearanceFixture
{
    internal static Window Create()
    {
        var stack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 34, Margin = new Thickness(36, 40, 0, 0) };
        var status = new TextBlock { Text = "No shadow action yet" };
        var window = new Window
        {
            // Existing project fixture title enables the same narrowly allowlisted WGC tool.
            Title = "AwA Avalonia Button Appearance Acceptance",
            Width = 620, Height = 225, ShowActivated = false,
            RequestedThemeVariant = ThemeVariant.Light, WindowDecorations = WindowDecorations.None,
            Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)),
            Content = new StackPanel { Spacing = 55, Children = { stack, status } },
        };
        foreach (var depth in new[] { 0, 4, 12, 24 })
        {
            var button = new Button($"{depth} px", (_, _) => status.Text = $"Depth {depth} action");
            stack.Children.Add(new ThemeShadow
            {
                Width = 108, Height = 72, Elevation = depth, Content = button,
            });
        }
        return window;
    }
}