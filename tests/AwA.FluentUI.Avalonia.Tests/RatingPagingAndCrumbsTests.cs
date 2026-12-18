using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class RatingPagingAndCrumbsTests
{
    [AvaloniaFact]
    public void RatingPreservesFractionalValueUnsetAndNativeAutomationRange()
    {
        AwATheme.Install(Application.Current!);
        var control = new RatingControl { PlaceholderValue = 3.5, Caption = "Quality", MaxRating = 5 };
        Assert.Equal(-1, control.Value);
        var peer = ControlAutomationPeer.CreatePeerForElement(control);
        var range = Assert.IsAssignableFrom<IRangeValueProvider>(peer);
        Assert.Equal(0, range.Value);
        Assert.Equal(5, range.Maximum);
        range.SetValue(2.5);
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.Equal(2.5, control.Value);
        Assert.True(control.Clear());
        Assert.Equal(-1, control.Value);
        control.Value = 4.5;
        control.MaxRating = 3;
        Assert.Equal(3, control.Value);
        control.IsReadOnly = true;
        Assert.True(range.IsReadOnly);
        Assert.False(control.Clear());
        Assert.Equal(3, control.Value);
    }

    [AvaloniaFact]
    public void PagerKeepsFiveRealPipsAndWrapsFiniteNavigation()
    {
        AwATheme.Install(Application.Current!);
        var pager = new PipsPager(12, 0)
        {
            WrapMode = true,
            PreviousButtonVisibility = PagerButtonVisibility.HiddenOnEdge,
            NextButtonVisibility = PagerButtonVisibility.Visible,
        };
        var window = new Window { Width = 350, Height = 140, Content = pager };
        window.Show();
        try
        {
            window.UpdateLayout();
            Assert.Equal(new[] { 0, 1, 2, 3, 4 }, pager.VisiblePageIndices);
            pager.PreviousPage();
            Assert.Equal(11, pager.SelectedPageIndex);
            Assert.Equal(new[] { 7, 8, 9, 10, 11 }, pager.VisiblePageIndices);
            window.UpdateLayout();
            var pips = pager.GetVisualDescendants().OfType<global::Avalonia.Controls.RadioButton>().Where(x => x.IsVisible).ToArray();
            Assert.Equal(5, pips.Length);
            Assert.Single(pips, x => x.IsChecked == true);
            pager.NextPage();
            Assert.Equal(0, pager.SelectedPageIndex);
            pager.NumberOfPages = 0;
            Assert.Empty(pager.VisiblePageIndices);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void BreadcrumbOverflowUsesNativeMenuAndKeepsOriginalItemIdentity()
    {
        AwATheme.Install(Application.Current!);
        var root = new BreadcrumbBarItem("Same");
        var folder = new BreadcrumbBarItem("Same");
        var sub = new BreadcrumbBarItem("Same");
        var end = new BreadcrumbBarItem("Current");
        var control = new BreadcrumbBar(root, folder, sub, end) { MaxVisibleItems = 2 };
        var window = new Window { Width = 450, Height = 170, Content = control };
        window.Show();
        try
        {
            window.UpdateLayout();
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var overflow = Assert.Single(control.GetVisualDescendants().OfType<global::Avalonia.Controls.Button>(),
                b => b.Classes.Contains("aw-fluent-breadcrumb-overflow"));
            var menu = Assert.IsType<MenuFlyout>(overflow.Flyout);
            menu.ShowAt(overflow);
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.True(menu.IsOpen);
            var hidden = Assert.IsAssignableFrom<IEnumerable<MenuItem>>(menu.ItemsSource).ToArray();
            Assert.NotEmpty(hidden);
            BreadcrumbBarItemClickedEventArgs? result = null;
            control.ItemClicked += (_, e) => result = e;
            var peer = ControlAutomationPeer.CreatePeerForElement(hidden[0]);
            Assert.IsAssignableFrom<IInvokeProvider>(peer).Invoke();
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.NotNull(result);
            Assert.Same(folder, result.Item);
            Assert.Equal(1, result.Index);
        }
        finally { window.Close(); }
    }
}