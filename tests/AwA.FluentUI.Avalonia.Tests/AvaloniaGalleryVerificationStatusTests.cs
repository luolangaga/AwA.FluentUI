using AwA.FluentUI.Avalonia.Gallery;
using AwA.Gallery.Shared;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class AvaloniaGalleryVerificationStatusTests
{
    [AvaloniaFact]
    public void SearchAndDetailsShowStatusOnlyForAnIdentifiedControlPage()
    {
        AwATheme.Install(Application.Current!);
        var shell = AwAGalleryShell.Wrap(
        [
            new AwAGalleryPage("ProbeControl", "A real control sample", "?", new TextBlock { Text = "Real sample" },
                VerificationId: "ProbeControl"),
            new AwAGalleryPage("ProbeOverview", "A generic overview", "?", new TextBlock { Text = "Overview sample" }),
        ]);
        var window = new Window { Width = 1100, Height = 850, Content = shell };
        window.Show();
        try
        {
            Frames();
            var search = Assert.Single(shell.GetVisualDescendants().OfType<AutoSuggestBox>());
            search.Text = "Probe";
            Frames();
            var cards = shell.GetVisualDescendants().OfType<NativeButton>().ToArray();
            var control = Assert.Single(cards, c => AutomationProperties.GetName(c) == "ProbeControl" && c.Content is DockPanel);
            var overview = Assert.Single(cards, c => AutomationProperties.GetName(c) == "ProbeOverview" && c.Content is DockPanel);
            Assert.Equal("验收状态：未完成", AutomationProperties.GetHelpText(control));
            Assert.Contains(control.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == GalleryVerification.IncompleteLabel);
            Assert.DoesNotContain(overview.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == GalleryVerification.IncompleteLabel);
            Assert.Contains(shell.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == GalleryVerification.Legend);

            control.RaiseEvent(new RoutedEventArgs(NativeButton.ClickEvent));
            Frames();
            Assert.Contains(shell.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Real sample");
            Assert.Single(shell.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == GalleryVerification.IncompleteLabel);
        }
        finally { window.Close(); }

        void Frames()
        {
            for (int i = 0; i < 5; i++) { window.UpdateLayout(); Dispatcher.UIThread.RunJobs(); }
        }
    }
}
