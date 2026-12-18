using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class ToggleSplitAppearanceFixture
{
    private static PathIcon Icon() => new()
    {
        Width = 20, Height = 20,
        Data = Geometry.Parse("M2,4 H4 V6 H2 Z M6,4 H18 V6 H6 Z M2,9 H4 V11 H2 Z M6,9 H18 V11 H6 Z M2,14 H4 V16 H2 Z M6,14 H18 V16 H6 Z"),
    };

    public static Window Create()
    {
        var options = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        foreach (var label in new[] { "Bulleted list", "Numbered list" })
        {
            var option = new global::Avalonia.Controls.Button { Content = label };
            AutomationProperties.SetName(option, label);
            options.Children.Add(option);
        }
        var split = new ToggleSplitButton(Icon(), new Flyout { Content = options })
        {
            PrimaryAutomationName = "Bullets",
            DropDownAutomationName = "Bullet alternatives",
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        AutomationProperties.SetName(split, "Bullets");
        return new Window
        {
            Title = "AwA Avalonia Toggle Split Acceptance", ShowActivated = false,
            Width = 420, Height = 220, RequestedThemeVariant = ThemeVariant.Light,
            WindowDecorations = WindowDecorations.None,
            Content = new StackPanel { Margin = new Thickness(42, 36, 0, 0), Children = { split } },
        };
    }
}