using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Styling;
using Grid = AwA.FluentUI.Avalonia.Layout.VariableSizedWrapGrid;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class VariableWrapGridAppearanceFixture
{
    public static Window Create()
    {
        var clicked = new TextBlock { Text = "No destination opened" };
        Button Tile(string title) => new(title, (_, _) => clicked.Text = $"Opened {title}")
        {
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
        };
        var grid = new Grid(Grid.SetSpan(Tile("Flights"), columns: 2), Grid.SetSpan(Tile("Rail"), columns: 2),
            Tile("Hotel"), Tile("Ferry"))
        {
            ItemWidth = 88, ItemHeight = 48, MaximumRowsOrColumns = 3, Spacing = 6,
            Width = 276, HorizontalAlignment = HorizontalAlignment.Left,
        };
        var narrow = new Button("Narrow display", (_, _) => grid.Width = 182);
        return new Window
        {
            Title = "AwA Avalonia Variable Wrap Grid Acceptance", ShowActivated = false,
            Width = 420, Height = 275, RequestedThemeVariant = ThemeVariant.Light,
            WindowDecorations = WindowDecorations.None,
            Content = new StackPanel { Margin = new Thickness(32), Spacing = 12, Children = { narrow, grid, clicked } },
        };
    }
}