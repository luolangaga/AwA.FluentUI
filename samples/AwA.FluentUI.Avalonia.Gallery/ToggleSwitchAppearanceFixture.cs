using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class ToggleSwitchAppearanceFixture
{
    internal const string Title = "AwA Avalonia ToggleSwitch Appearance Acceptance";

    internal static Window Create()
    {
        var toggle = new ToggleSwitch { IsOn = false, OffContent = "Off", OnContent = "On", HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetName(toggle, "Fixture ToggleSwitch");
        AutomationProperties.SetAutomationId(toggle, "AwAToggleSwitchAcceptance");
        var window = new Window
        {
            Title = Title, ShowActivated = false, Width = 360, Height = 200,
            WindowDecorations = WindowDecorations.None, RequestedThemeVariant = ThemeVariant.Light,
            Background = new SolidColorBrush(Color.Parse("#F3F3F3")),
            Content = new StackPanel { Margin = new Thickness(48), Children = { toggle } },
        };
        window.Resources["AwA.ToggleSwitchAccentColor"] = Color.Parse("#0067C0");
        return window;
    }
}
