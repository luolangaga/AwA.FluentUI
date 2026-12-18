using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class RadioGroupAppearanceFixture
{
    public static Window Create() => new()
    {
        Title = "AwA Avalonia Radio Group Acceptance", ShowActivated = false,
        Width = 420, Height = 220, RequestedThemeVariant = ThemeVariant.Light,
        WindowDecorations = WindowDecorations.None,
        Content = new StackPanel
        {
            Margin = new Thickness(32, 24, 0, 0),
            Children =
            {
                new RadioButtons("Live", "Hourly", "Daily", "Manual")
                {
                    Header = "Sync frequency", DefaultSelectedIndex = 1, MaxColumns = 2,
                    HorizontalAlignment = HorizontalAlignment.Left,
                },
            },
        },
    };
}