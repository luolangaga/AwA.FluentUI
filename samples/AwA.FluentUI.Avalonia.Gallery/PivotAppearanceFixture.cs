using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class PivotAppearanceFixture
{
    internal const string Title = "AwA Avalonia Pivot Appearance Acceptance";

    internal static Window Create()
    {
        var view = new Pivot(Item("All", "all emails go here."),
            Item("Unread", "unread emails go here."), Item("Flagged", "flagged emails go here."),
            Item("Urgent", "urgent emails go here."))
        {
            Title = "EMAIL", Width = 997, Height = 400, SelectedIndex = 0,
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left,
        };
        AutomationProperties.SetName(view, "Pivot email diagnostic");
        return new Window
        {
            Title = Title, Width = 1085, Height = 490,
            ShowActivated = false, WindowDecorations = WindowDecorations.None,
            RequestedThemeVariant = ThemeVariant.Light,
            Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)),
            Content = new StackPanel { Margin = new Thickness(44, 36, 44, 0), Children = { view } }
        };
    }

    private static PivotItem Item(string title, string body)
    {
        var item = new PivotItem(title, new TextBlock { Text = body, MinHeight = 306 });
        AutomationProperties.SetName(item, title);
        AutomationProperties.SetAutomationId(item, "AwAPivot" + title);
        return item;
    }
}
