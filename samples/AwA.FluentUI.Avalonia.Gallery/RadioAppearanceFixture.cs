using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class RadioAppearanceFixture
{
    internal const string Title = "AwA Avalonia RadioButton Appearance Acceptance";

    internal static Window Create(bool selected)
    {
        var radio = new RadioButton("Option 1", "AwA fixture radio", selected);
        AutomationProperties.SetName(radio, "Fixture RadioButton");
        var window = new Window
        {
            Title = Title, ShowActivated = false, Width = 360, Height = 200,
            WindowDecorations = WindowDecorations.None, RequestedThemeVariant = ThemeVariant.Light,
            Background = new SolidColorBrush(Color.Parse("#F3F3F3")),
            Content = new StackPanel { Margin = new Thickness(48), Children = { radio } },
        };
        window.Resources["AwA.RadioButtonAccentColor"] = Color.Parse("#0067C0");
        return window;
    }
}
