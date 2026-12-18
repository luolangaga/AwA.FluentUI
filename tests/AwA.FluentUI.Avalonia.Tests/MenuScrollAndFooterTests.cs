using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.VisualTree;
using LayoutScrollView = AwA.FluentUI.Avalonia.Layout.ScrollView;
using ScrollZoomPresenter = AwA.FluentUI.Avalonia.Layout.ScrollZoomPresenter;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class MenuScrollAndFooterTests
{
    [AvaloniaFact]
    public void ScrollViewUsesNativeExtentAndClampsZoomedOffset()
    {
        AwATheme.Install(Application.Current!);
        var large = new Border { Width = 600, Height = 400 };
        var scroll = new LayoutScrollView(new ScrollZoomPresenter(large))
        {
            ZoomMode = true,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        var window = new Window { Width = 280, Height = 210, Content = scroll };
        window.Show();
        try
        {
            Flush(window);
            Assert.Equal(600, scroll.Extent.Width, 0.5);
            scroll.ScrollTo(100, 80);
            Flush(window);
            Assert.Equal(100, scroll.HorizontalOffset, 0.5);
            Assert.True(scroll.ZoomTo(2, new Point(40, 30)));
            Flush(window);
            Assert.Equal(1200, scroll.Extent.Width, 0.5);
            Assert.Equal(240, scroll.HorizontalOffset, 1);
            scroll.ScrollTo(10_000, 10_000);
            Assert.Equal(scroll.ScrollableWidth, scroll.HorizontalOffset, 0.5);
            Assert.Equal(scroll.ScrollableHeight, scroll.VerticalOffset, 0.5);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void FooterAndMainMenuShareExactSelectedObject()
    {
        AwATheme.Install(Application.Current!);
        var main = new NavigationViewItem("Repeated", page: new TextBlock { Text = "main" });
        var secondary = new NavigationViewItem("Repeated", page: new TextBlock { Text = "footer" });
        var nav = new NavigationView(main) { IsPaneOpen = true };
        nav.FooterMenuItems.Add(secondary);
        var window = new Window { Width = 460, Height = 280, Content = nav };
        window.Show();
        try
        {
            Flush(window);
            var lists = nav.GetVisualDescendants().OfType<ListBox>().ToArray();
            var mainList = Assert.Single(lists, l => l.Items.Contains(main));
            var footerList = Assert.Single(lists, l => l.Items.Contains(secondary));
            footerList.SelectedItem = secondary;
            Assert.Same(secondary, nav.SelectedItem);
            Assert.Same(secondary.Page, nav.Content);
            Assert.Null(mainList.SelectedItem);
            mainList.SelectedItem = main;
            Assert.Same(main, nav.SelectedItem);
            Assert.Null(footerList.SelectedItem);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ToggleMenuUsesNativePopupAndTogglesThroughAutomation()
    {
        AwATheme.Install(Application.Current!);
        var check = new ToggleMenuFlyoutItem("Preview");
        var submenu = new MenuFlyoutSubItem("Tools", check);
        var heading = new MenuBarItem("_File", submenu);
        var toolbar = new MenuBar(heading);
        var window = new Window { Width = 440, Height = 200, Content = toolbar };
        window.Show();
        try
        {
            Flush(window);
            Assert.Same(heading, toolbar.Items[0]);
            heading.IsSubMenuOpen = true;
            Flush(window);
            Assert.True(heading.IsSubMenuOpen);
            submenu.IsSubMenuOpen = true;
            Flush(window);
            Assert.True(submenu.IsSubMenuOpen);
            Assert.Same(check, submenu.Items[0]);
            var peer = global::Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(check);
            Assert.IsAssignableFrom<global::Avalonia.Automation.Provider.IInvokeProvider>(peer).Invoke();
            Flush(window);
            Assert.True(check.IsChecked);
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
}