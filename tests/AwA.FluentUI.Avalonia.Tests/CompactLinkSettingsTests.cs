using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class CompactLinkSettingsTests
{
    [AvaloniaFact]
    public void CompactNumberBoxOpensNativeSpinnerAndPreservesTextFocus()
    {
        AwATheme.Install(Application.Current!);
        var box = new NumberBox { DefaultValue = 4m, Minimum = 0m, Maximum = 8m, Increment = 1m, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        var field = new global::Avalonia.Controls.TextBox { Text = "Other" };
        var window = new Window { Width = 470, Height = 230, Content = new StackPanel { Children = { box, field } } };
        window.Show();
        try
        {
            Flush(window);
            Assert.False(box.ShowButtonSpinner);
            var editor = Assert.Single(box.GetVisualDescendants().OfType<global::Avalonia.Controls.TextBox>());
            editor.Focus();
            Flush(window);
            Assert.True(box.IsCompactPopupOpen);
            var increase = Assert.Single(window.GetVisualDescendants().OfType<NativeButton>(),
                x => AutomationProperties.GetName(x) == "Increase value");
            Invoke(increase);
            Flush(window);
            Assert.Equal(5m, box.Value);
            Assert.True(editor.IsFocused);
            field.Focus();
            Flush(window);
            Assert.False(box.IsCompactPopupOpen);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void HyperlinkRaisesOnlySafeLocalHandlerAndNeverAutoLaunches()
    {
        AwATheme.Install(Application.Current!);
        var seen = new List<Uri>();
        var link = new HyperlinkButton("Learn", "https://example.invalid/docs") { OnNavigate = seen.Add };
        var window = new Window { Width = 360, Height = 180, Content = link };
        window.Show();
        try
        {
            Flush(window);
            Invoke(link);
            Flush(window);
            Assert.Equal("example.invalid", Assert.Single(seen).Host);
            Assert.True(link.IsVisited);
            link.NavigateUri = "file:///C:/no-launch";
            Invoke(link);
            Flush(window);
            Assert.Single(seen);
            Assert.False(link.IsVisited);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void SettingsCardDoesNotTurnEmbeddedControlsIntoCardCommands()
    {
        AwATheme.Install(Application.Current!);
        var child = new NativeButton { Content = "Inner action" };
        var card = new SettingsCard("Updates", child)
        {
            Description = "Controls the test update service",
            IsClickEnabled = true,
            ActionAutomationName = "Open settings details",
        };
        int inner = 0, outer = 0;
        child.Click += (_, _) => inner++;
        card.Click += (_, _) => outer++;
        var window = new Window { Width = 480, Height = 190, Content = card };
        window.Show();
        try
        {
            Flush(window);
            var action = Assert.Single(card.GetVisualDescendants().OfType<NativeButton>(), x =>
                AutomationProperties.GetName(x) == "Open settings details");
            Invoke(child);
            Flush(window);
            Assert.Equal(1, inner);
            Assert.Equal(0, outer);
            Invoke(action);
            Flush(window);
            Assert.Equal(1, inner);
            Assert.Equal(1, outer);
        }
        finally { window.Close(); }
    }

    private static void Invoke(NativeButton button) =>
        Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(button)).Invoke();

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }
}