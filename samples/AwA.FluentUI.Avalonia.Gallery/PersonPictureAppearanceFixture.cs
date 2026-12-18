using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class PersonPictureAppearanceFixture
{
    public static Window Create()
    {
        var picture = new DrawingImage
        {
            Drawing = new GeometryDrawing
            {
                Geometry = new RectangleGeometry(new Rect(0, 0, 84, 56)), Brush = Brushes.DarkCyan,
            },
        };
        return new Window
        {
            Title = "AwA Avalonia Person Picture Acceptance", ShowActivated = false,
            Width = 420, Height = 220, RequestedThemeVariant = ThemeVariant.Light,
            WindowDecorations = WindowDecorations.None,
            Content = new StackPanel
            {
                Margin = new Thickness(32), Orientation = Orientation.Horizontal, Spacing = 18,
                Children =
                {
                    new PersonPicture("Ada Lovelace"),
                    new PersonPicture("Grace Hopper") { BadgeNumber = 3 },
                    new PersonPicture("Research group") { IsGroup = true },
                    new PersonPicture("Portrait sample") { ProfilePicture = picture, BadgeNumber = 100 },
                },
            },
        };
    }
}