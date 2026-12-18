using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class ButtonAppearanceFixture
{
    internal const string Title = "AwA Avalonia Button Appearance Acceptance";

    internal static bool IsSwitch(string value) => value is "--parity-awa-button" or
        "--parity-awa-button-disabled" or "--parity-awa-button-dark" or "--parity-awa-toggle-button";

    internal static Window Create(string variant)
    {
        var dark = variant == "--parity-awa-button-dark";
        var toggleMode = variant == "--parity-awa-toggle-button";
        var surface = new StackPanel
        {
            Margin = new Thickness(toggleMode ? 32 : 48),
            HorizontalAlignment = HorizontalAlignment.Left,
            Spacing = 4,
        };
        if (toggleMode)
        {
            var toggle = new ToggleButton("ToggleButton") { Width = 107, HorizontalAlignment = HorizontalAlignment.Left };
            AutomationProperties.SetName(toggle, "Fixture ToggleButton");
            var disabled = new CheckBox("Fixture Disable toggle");
            disabled.IsCheckedChanged += (_, _) => toggle.IsEnabled = disabled.IsChecked != true;
            surface.Children.Add(toggle);
            surface.Children.Add(disabled);
        }
        else
        {
            var button = new Button("Standard XAML button")
            {
                Width = 165.5,
                IsEnabled = variant != "--parity-awa-button-disabled",
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            AutomationProperties.SetName(button, "Standard XAML");
            surface.Children.Add(button);
        }
        var window = new Window
        {
            Title = Title, ShowActivated = false, Width = toggleMode ? 300 : 360,
            Height = toggleMode ? 170 : 200, WindowDecorations = WindowDecorations.None,
            RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light,
            Background = new SolidColorBrush(Color.Parse(dark ? "#202020" : "#F3F3F3")),
            Content = surface,
        };
        // The original AwA capture explicitly pins SystemAppearance.Light.ControlAccent.
        window.Resources["AwA.ButtonAccentColor"] = Color.Parse(dark ? "#4CC2FF" : "#0067C0");
        return window;
    }
}
