using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class SwitchCaseAppearanceFixture
{
    public static Window Create()
    {
        int onlineCreates = 0;
        var offline = new TextBox { Text = "Retained offline edit" };
        global::Avalonia.Automation.AutomationProperties.SetName(offline, "Offline case");
        var sample = new SwitchPresenter(
            new Case("offline", offline),
            new Case("online") { CreateContent = () => new TextBlock { Text = $"Online case #{++onlineCreates}" } },
            new Case { IsDefault = true, Content = new TextBlock { Text = "Waiting for confirmation" } })
        { Value = "online" };
        var actions = new StackPanel { Orientation = global::Avalonia.Layout.Orientation.Horizontal, Spacing = 6 };
        foreach (var (value, label) in new[] { ("online", "Show online"), ("offline", "Show offline"), ("unknown", "Show fallback") })
        {
            var button = new Button(label);
            button.Click += (_, _) => sample.Value = value;
            actions.Children.Add(button);
        }
        return new Window
        {
            Title = "AwA Avalonia Switch Case Acceptance", ShowActivated = false,
            Width = 420, Height = 220, RequestedThemeVariant = ThemeVariant.Light,
            WindowDecorations = WindowDecorations.None,
            Content = new StackPanel
            {
                Margin = new Thickness(28, 26, 28, 0), Spacing = 12,
                Children = { actions, sample },
            },
        };
    }
}