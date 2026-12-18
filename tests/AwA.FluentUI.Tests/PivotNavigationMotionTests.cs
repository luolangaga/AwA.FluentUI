using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class PivotNavigationMotionTests
{
    [Fact]
    public void ProgrammaticTransitionsUseTheResolvedDestinationAndDoNotRepeatSelectionEvents()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(520, 400) });
        using var renderer = new SoftwareRenderBackend();
        using var host = new UIHost(window, renderer, new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        var clock = new ManualUIClock();
        host.Root.Clock = clock;
        var events = new List<int>();
        var pivot = new Pivot(
            new PivotItem("All", new Text("all emails go here.")),
            new PivotItem("Unread", new Text("unread emails go here.")),
            new PivotItem("Flagged", new Text("flagged emails go here.")) { IsEnabled = false },
            new PivotItem("Urgent", new Text("urgent emails go here.")))
        {
            Title = new Text("EMAIL"), SelectionChanged = events.Add
        };
        host.Mount(pivot);
        host.RunFrame();

        Element Page()
        {
            host.RunFrame();
            return Assert.Single(host.Root.RootElement.Children[0].Children,
                child => child.ClassName.Contains("fl-nav-page", StringComparison.Ordinal));
        }

        pivot.Select(3);
        Assert.Contains("fl-pivot-exit", Page().ClassName);
        Assert.Equal("all emails go here.", Page().TextContent);
        Assert.Equal("true", Page().GetAttribute("aria-hidden"));
        clock.Advance(TimeSpan.FromMilliseconds(82));
        Assert.Equal("all emails go here.", Page().TextContent);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Contains("fl-nav-left", Page().ClassName);
        Assert.Equal("urgent emails go here.", Page().TextContent);

        pivot.SelectedIndex = 2; // Disabled index resolves to first enabled item.
        Assert.Contains("fl-pivot-exit-back", Page().ClassName);
        clock.Advance(TimeSpan.FromMilliseconds(83));
        var all = Page();
        Assert.Contains("fl-nav-right", all.ClassName);
        Assert.Equal("all emails go here.", all.TextContent);
        Assert.Equal(0, pivot.SelectedIndex);

        pivot.SelectedIndex = 0; // Same effective destination does not remount the page.
        Assert.Same(all, Page());
        pivot.SelectedIndex = 1;
        clock.Advance(TimeSpan.FromMilliseconds(83));
        Assert.Contains("fl-nav-left", Page().ClassName);
        Assert.Equal("unread emails go here.", Page().TextContent);
        Assert.Equal(new[] { 3 }, events);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RapidRequestsKeepOnlyTheLatestPageAndRespectReducedMotion(bool reduced)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(520, 400) });
        using var renderer = new SoftwareRenderBackend();
        using var host = new UIHost(window, renderer, new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Pipeline.SetPrefersReducedMotion(reduced);
        var clock = new ManualUIClock();
        host.Root.Clock = clock;
        var pivot = new Pivot(new PivotItem("First", new Text("First body")),
            new PivotItem("Second", new Text("Second body")), new PivotItem("Third", new Text("Third body")));
        host.Mount(pivot);
        host.RunFrame();

        Element Page()
        {
            host.RunFrame();
            return Assert.Single(host.Root.RootElement.Children[0].Children,
                child => child.ClassName.Contains("fl-nav-page", StringComparison.Ordinal));
        }

        pivot.Select(1);
        pivot.Select(2);
        Assert.Equal(2, pivot.SelectedIndex);
        if (!reduced)
        {
            Assert.Equal("First body", Page().TextContent);
            pivot.Select(0); // Returning to the outgoing page cancels the pending swap.
            clock.Advance(TimeSpan.FromMilliseconds(100));
            Assert.Equal("First body", Page().TextContent);
            Assert.DoesNotContain("fl-pivot-exit", Page().ClassName);
            pivot.Select(1);
            clock.Advance(TimeSpan.FromMilliseconds(40));
            pivot.Select(2);
            clock.Advance(TimeSpan.FromMilliseconds(43)); // Keep the original 83 ms boundary.
        }
        var active = Page();
        Assert.Equal("Third body", active.TextContent);
        Assert.Equal(!reduced, active.ClassName.Contains("fl-pivot-enter", StringComparison.Ordinal));
        Assert.DoesNotContain("Second body", host.Root.RootElement.TextContent);
    }
}