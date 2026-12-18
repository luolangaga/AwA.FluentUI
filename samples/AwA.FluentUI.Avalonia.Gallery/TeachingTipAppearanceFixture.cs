using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class TeachingTipAppearanceFixture
{
    internal const string Title = "AwA Avalonia TeachingTip Appearance Acceptance";

    public static Window Create()
    {
        var tip = new TeachingTip
        {
            Title = "This is the title", Subtitle = "And this is the subtitle",
            CloseButtonContent = null, IsLightDismissEnabled = false, Placement = PlacementMode.Top,
            IconSource = new TextBlock
            {
                Text = "\uE72C", FontSize = 20, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
            },
        };
        var anchor = new Button("Show TeachingTip")
        {
            Flyout = tip, HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(48, 140, 0, 0),
        };
        AutomationProperties.SetName(anchor, "Show TeachingTip");
        return new Window
        {
            Title = Title, ShowActivated = false, Width = 480, Height = 320,
            RequestedThemeVariant = ThemeVariant.Light, WindowDecorations = WindowDecorations.None,
            Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)),
            Content = new StackPanel { Children = { anchor } },
        };
    }
}
