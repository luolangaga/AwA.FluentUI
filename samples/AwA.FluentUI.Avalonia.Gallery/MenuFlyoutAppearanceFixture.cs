using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class MenuFlyoutAppearanceFixture
{
    internal const string Title = "AwA Avalonia MenuFlyout Appearance Acceptance";

    public static Window Create()
    {
        var menu = new AwAMenuFlyout(new MenuFlyoutItem("Send"), new MenuFlyoutItem("Reply"), new MenuFlyoutItem("Reply All"));
        // This opt-in fixture keeps the real popup's overlay rendered by its owner
        // so the lossless sampler can be armed before the menu opens.
        menu.Popup.ShouldUseOverlayLayer = true;
        var trigger = new DropDownButton("Email")
        {
            Width = 77.5, Flyout = menu, HorizontalAlignment = HorizontalAlignment.Left,
        };
        AutomationProperties.SetName(trigger, "Email");
        return new Window
        {
            Title = Title, ShowActivated = false, Width = 360, Height = 320,
            RequestedThemeVariant = ThemeVariant.Light, WindowDecorations = WindowDecorations.None,
            Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)),
            Content = new StackPanel { Margin = new Thickness(48, 140, 48, 0), Children = { trigger } },
        };
    }
}
