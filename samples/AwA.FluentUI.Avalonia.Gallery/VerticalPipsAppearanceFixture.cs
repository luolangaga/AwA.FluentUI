using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class VerticalPipsAppearanceFixture
{
    internal static Window Create(bool horizontal)
    {
        var pips = new PipsPager(10)
        {
            Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical, MaxVisiblePips = 5,
            PreviousButtonVisibility = PagerButtonVisibility.Visible,
            NextButtonVisibility = PagerButtonVisibility.Visible,
            PreviousButtonLabel = "Previous page", NextButtonLabel = "Next page", PageLabelFormat = "Page {0}",
        };
        AutomationProperties.SetName(pips, horizontal ? "Horizontal message pages" : "Vertical message pages");
        var status = new TextBlock { Text = "Chosen page 1" };
        pips.SelectedIndexChanged += (_, _) => status.Text = $"Chosen page {pips.SelectedPageIndex + 1}";
        return new Window
        {
            Title = horizontal ? "AwA Avalonia Horizontal Pips Acceptance" : "AwA Avalonia Vertical Pips Acceptance", ShowActivated = false,
            Width = 300, Height = 225, RequestedThemeVariant = ThemeVariant.Light,
            WindowDecorations = WindowDecorations.None,
            Content = new StackPanel { Margin = new Thickness(36), Spacing = 8, Children = { pips, status } },
        };
    }
}