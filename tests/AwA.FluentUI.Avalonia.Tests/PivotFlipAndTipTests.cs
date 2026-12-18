using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class PivotFlipAndTipTests
{
    [AvaloniaFact]
    public void PivotSkipsDisabledTabsAndRetainsTheSelectedObject()
    {
        AwATheme.Install(Application.Current!);
        var first = new PivotItem("Item", new TextBlock { Text = "first" });
        var disabled = new PivotItem("Item", "disabled") { IsEnabled = false };
        var third = new PivotItem("Item", new TextBlock { Text = "third" });
        var pivot = new Pivot(first, disabled, third) { SelectedIndex = 0, Title = "Example pivot" };
        var window = new Window { Width = 460, Height = 300, Content = pivot };
        window.Show();
        try
        {
            Flush(window);
            Assert.Same(first, pivot.SelectedItem);
            Assert.True(pivot.SelectNext());
            Assert.Same(third, pivot.SelectedItem);
            Assert.Same(third.Content, pivot.SelectedContent);
            Assert.True(pivot.SelectNext());
            Assert.Same(first, pivot.SelectedItem);
            pivot.IsLocked = true;
            Assert.False(pivot.SelectNext());
            Assert.Same(first, pivot.SelectedItem);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void FlipViewMovesRealCarouselAndSynchronizesPips()
    {
        AwATheme.Install(Application.Current!);
        var first = new PageModel("A");
        var second = new PageModel("B");
        var third = new PageModel("C");
        var template = new FuncDataTemplate<PageModel>((item, _) => new TextBlock { Text = item?.Title });
        var flip = new FlipView(new[] { first, second, third }, template)
        {
            DefaultSelectedIndex = 1, IsLooping = true, ShowIndicators = true,
        };
        var window = new Window { Width = 380, Height = 220, Content = flip };
        window.Show();
        try
        {
            Flush(window);
            Assert.Same(second, flip.SelectedItem);
            var pips = Assert.Single(flip.GetVisualDescendants().OfType<PipsPager>());
            Assert.Equal(1, pips.SelectedPageIndex);
            flip.Next();
            Flush(window);
            Assert.Same(third, flip.SelectedItem);
            Assert.Equal(2, pips.SelectedPageIndex);
            flip.Next();
            Flush(window);
            Assert.Same(first, flip.SelectedItem);
            pips.SelectPage(1);
            Flush(window);
            Assert.Same(second, flip.SelectedItem);
            Assert.Contains(flip.GetVisualDescendants().OfType<TextBlock>(), x => x.Text == "B");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TooltipServiceOpensAndClearsTheRealNativeTip()
    {
        AwATheme.Install(Application.Current!);
        var button = new global::Avalonia.Controls.Button { Content = "Copy" };
        var marker = new TextBlock { Text = "Clipboard help" };
        ToolTipService.SetToolTip(button, marker, PlacementMode.Top, 0);
        var window = new Window { Width = 380, Height = 220, Content = button };
        window.Show();
        try
        {
            Flush(window);
            Assert.False(ToolTipService.GetIsOpen(button));
            Assert.True(ToolTipService.Show(button));
            Flush(window);
            Assert.True(ToolTipService.GetIsOpen(button));
            Assert.Same(marker, ToolTipService.GetTip(button));
            ToolTipService.SetTip(button, null);
            Flush(window);
            Assert.False(ToolTipService.GetIsOpen(button));
        }
        finally { window.Close(); }
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }

    private sealed record PageModel(string Title);
}