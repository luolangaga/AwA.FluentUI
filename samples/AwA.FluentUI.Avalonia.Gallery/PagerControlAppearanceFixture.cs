using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class PagerControlAppearanceFixture
{
    public static Window Create()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        var pager = new PagerControl
        {
            NumberOfPages = 40, DefaultSelectedPageIndex = 6,
            DisplayMode = PagerControlDisplayMode.ButtonPanel,
        };
        AutomationProperties.SetName(pager, "Message pagination");
        var status = new TextBlock();
        void Sync() => status.Text = $"Message page {pager.SelectedPageIndex + 1} of 40";
        pager.SelectedIndexChanged += (_, _) => Sync();
        Sync();
        return new Window
        {
            Title = "AwA Avalonia Pager Control Acceptance", ShowActivated = false,
            Width = 540, Height = 210, RequestedThemeVariant = ThemeVariant.Light,
            WindowDecorations = WindowDecorations.None,
            Content = new StackPanel { Margin = new Thickness(32), Spacing = 12, Children = { pager, status } },
        };
    }
}