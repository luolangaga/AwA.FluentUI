using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class LayoutAppearanceFixtures
{
    internal const string ContentOwnerTitle = "AwA Avalonia ContentDialog Appearance Acceptance";
    internal const string SplitTitle = "AwA Avalonia SplitView Appearance Acceptance";
    internal static bool IsSwitch(string value) => value is "--parity-awa-contentdialog" or "--parity-awa-splitview";
    private static IBrush Brush(string hex) => new SolidColorBrush(Color.Parse(hex));

    internal static Window Create(string kind) => kind == "--parity-awa-contentdialog" ? CreateDialogOwner() : CreateSplit();

    private static Window CreateDialogOwner()
    {
        var launch = new Button("Show dialog") { HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetAutomationId(launch, "AwAContentDialogLaunch");
        var status = new TextBlock();
        AutomationProperties.SetAutomationId(status, "AwAContentDialogResult");
        var window = MakeOwner(ContentOwnerTitle, 680, 470,
            new StackPanel { Margin = new Thickness(36, 40, 0, 0), Spacing = 12, Children = { launch, status } });
        launch.Click += async (_, _) =>
        {
            if (!launch.IsEnabled) return;
            launch.IsEnabled = false;
            try
            {
                var dialog = new ContentDialog
                {
                    Title = "Save your work?",
                    PrimaryButtonText = "Save",
                    SecondaryButtonText = "Don't Save",
                    CloseButtonText = "Cancel",
                    DefaultButton = ContentDialogButton.Primary,
                    Content = new StackPanel
                    {
                        Width = 270,
                        Children =
                        {
                            new TextBlock { Text = "Lorem ipsum dolor sit amet, adipisicing elit.", FontSize = 14, LineHeight = 19 },
                            new CheckBox("Upload your content to the cloud."),
                        },
                    },
                };
                status.Text = await dialog.ShowDialogAsync(window) == ContentDialogResult.None
                    ? "User canceled the dialog" : "User accepted the dialog";
            }
            finally { launch.IsEnabled = true; }
        };
        return window;
    }

    private static Window CreateSplit()
    {
        var title = new TextBlock
        {
            Text = "SPLITVIEW CONTENT", FontWeight = FontWeight.SemiBold, FontSize = 14, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(12),
        };
        AutomationProperties.SetAutomationId(title, "AwASplitViewContent");
        var panePanel = new StackPanel();
        panePanel.Children.Add(new TextBlock
        {
            Text = "PANE CONTENT", FontWeight = FontWeight.SemiBold, FontSize = 14, Margin = new Thickness(60, 12, 0, 12),
        });
        foreach (var (caption, glyph) in new[] { ("People", ""), ("Globe", ""), ("Message", ""), ("Mail", "") })
        {
            panePanel.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal, Height = 40, Spacing = 24, Margin = new Thickness(18, 0, 0, 0),
                Children =
                {
                    new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 20, VerticalAlignment = VerticalAlignment.Center },
                    new TextBlock { Text = caption, FontSize = 14, VerticalAlignment = VerticalAlignment.Center },
                },
            });
        }
        var split = new SplitView
        {
            Width = 400, Height = 300, DisplayMode = SplitViewDisplayMode.Inline,
            OpenPaneLength = 256, CompactPaneLength = 48, PaneBackground = Brush("#F2F2F2"),
            IsPaneOpen = true, Pane = panePanel, Content = title,
        };
        var toggle = new ToggleButton("IsPaneOpen", true) { HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetAutomationId(toggle, "AwASplitViewToggle");
        toggle.IsCheckedChanged += (_, _) => split.IsPaneOpen = toggle.IsChecked == true;
        return MakeOwner(SplitTitle, 520, 390, new StackPanel
        {
            Margin = new Thickness(30),
            HorizontalAlignment = HorizontalAlignment.Left,
            Spacing = 12, Children = { split, toggle },
        });
    }

    private static Window MakeOwner(string title, int width, int height, Control content) => new()
    {
        Title = title, WindowDecorations = WindowDecorations.None, ShowActivated = false,
        Width = width, Height = height, RequestedThemeVariant = ThemeVariant.Light,
        Background = Brush("#F3F3F3"), Content = content,
    };
}
