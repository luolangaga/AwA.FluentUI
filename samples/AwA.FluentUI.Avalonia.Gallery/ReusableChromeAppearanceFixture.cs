using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Styling;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class ReusableChromeAppearanceFixture
{
    internal const string Switch = "--parity-awa-library-chrome";
    internal const string Title = "AwA Avalonia Library Chrome Acceptance";
    internal const string LockedSwitch = "--parity-awa-library-chrome-locked";
    internal const string LockedTitle = "AwA Avalonia Locked Library Chrome Acceptance";
    internal const string NativeSwitch = "--parity-awa-library-chrome-native";
    internal const string NativeTitle = "AwA Avalonia Native Chrome Reference";

    internal static Window Create(bool locked = false, bool nativeFrame = false)
    {
        if (locked && nativeFrame) throw new ArgumentException("Choose only one comparison mode.");
        var owner = new FluentWindow
        {
            Title = nativeFrame ? NativeTitle : locked ? LockedTitle : Title, ShowActivated = false, Width = 880, Height = 620,
            CanResize = !locked, CanMaximize = !locked,
            MinWidth = 330, MinHeight = 310,
            RequestedThemeVariant = ThemeVariant.Light,
        };
        var mode = new TextBlock();
        AutomationProperties.SetAutomationId(mode, "FixtureChromeMode");
        var status = new TextBlock { Text = "Title search not submitted", TextWrapping = global::Avalonia.Media.TextWrapping.Wrap };
        AutomationProperties.SetAutomationId(status, "FixtureTitleSearchStatus");
        var content = new Border
        {
            Padding = new Thickness(24),
            Child = new StackPanel
            {
                Spacing = 12,
                Children = { new TextBlock { Text = "AwA.FluentUI Gallery", FontSize = 28 }, mode, status },
            },
        };
        content.Bind(Layoutable.MarginProperty, new Binding(nameof(Window.WindowDecorationMargin)) { Source = owner });
        owner.Content = content;
        var enabled = !nativeFrame && owner.TryEnableAwAChrome(() =>
        {
            var search = new NativeTextBox
            {
                MinWidth = 0, MaxWidth = 240, Height = 32, PlaceholderText = "Search controls",
                VerticalContentAlignment = VerticalAlignment.Center,
            };
            AutomationProperties.SetAutomationId(search, "FixtureTitleSearch");
            AutomationProperties.SetName(search, "Search controls and samples");
            search.KeyDown += (_, args) =>
            {
                if (!args.Handled && args.Key == Key.Enter)
                {
                    status.Text = $"Title search: {search.Text}";
                    args.Handled = true;
                }
            };
            return search;
        });
        void UpdateMode() => mode.Text = nativeFrame
            ? owner.IsExtendedIntoWindowDecorations ? "Native reference unexpectedly extended" : "Native chrome reference active"
            : enabled && owner.IsExtendedIntoWindowDecorations ? "Library AwA chrome active" : "Using native window chrome fallback";
        owner.Opened += (_, _) => UpdateMode();
        UpdateMode();
        return owner;
    }
}
