using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class CheckBoxAppearanceFixture
{
    internal const string Title = "AwA Avalonia CheckBox Appearance Acceptance";
    internal static bool IsSwitch(string value) =>
        value is "--parity-awa-checkbox-off" or "--parity-awa-checkbox-on" or "--parity-awa-checkbox-mixed";

    internal static Window Create(string variant)
    {
        bool? checkState = variant switch
        {
            "--parity-awa-checkbox-on" => true,
            "--parity-awa-checkbox-mixed" => null,
            _ => false,
        };
        var check = new CheckBox("Three-state", checkState)
        {
            IsThreeState = true, HorizontalAlignment = HorizontalAlignment.Left,
        };
        AutomationProperties.SetName(check, "Fixture three-state CheckBox");
        var window = new Window
        {
            Title = Title, ShowActivated = false, Width = 360, Height = 200,
            WindowDecorations = WindowDecorations.None, RequestedThemeVariant = ThemeVariant.Light,
            Background = new SolidColorBrush(Color.Parse("#F3F3F3")),
            Content = new StackPanel { Margin = new Thickness(48), Children = { check } },
        };
        window.Resources["AwA.CheckBoxAccentColor"] = Color.Parse("#0067C0");
        return window;
    }
}
