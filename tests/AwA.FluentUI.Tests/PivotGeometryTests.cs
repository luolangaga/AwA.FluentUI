using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class PivotGeometryTests
{
    [Fact]
    public void TitledPivotStartsHeadersAndContentAtTheNativeEmailOffsets()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(997, 400) });
        using var renderer = new SoftwareRenderBackend();
        using var host = new UIHost(window, renderer, new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        var clock = new ManualUIClock();
        host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(true);
        var body = new Ref<Element>();
        var control = new Pivot(
            new PivotItem("All", new Div { Ref = body, Children = [new Text("all emails go here.")] }),
            new PivotItem("Unread", new Text("unread emails go here.")),
            new PivotItem("Flagged", new Text("flagged emails go here.")),
            new PivotItem("Urgent", new Text("urgent emails go here.")))
        {
            Title = new Text("EMAIL"),
        };
        host.Mount(control);
        host.RunFrame();
        var pivot = host.Root.RootElement.Children[0];
        var headers = Assert.Single(pivot.Children, e => e.ClassName == "fl-pivot-headers").GetBoundingClientRect();
        var root = pivot.GetBoundingClientRect();
        var content = body.Current!.GetBoundingClientRect();
        Assert.Equal(46d, headers.Y - root.Y, .01);
        Assert.Equal(48d, headers.Height, .01);
        Assert.Equal(12d, content.X - root.X, .01);
        Assert.Equal(94d, content.Y - root.Y, .01);
        Assert.Equal(973d, content.Width, .01);
        var bar = Assert.Single(Assert.Single(pivot.Children, e => e.ClassName == "fl-pivot-headers").Children);
        double PipeLeft(int selected)
        {
            var tab = Assert.Single(bar.Children, t => t.GetAttribute("aria-selected") == "true");
            Assert.Same(bar.Children[selected], tab);
            var line = Assert.Single(tab.Children, e => e.ClassName == "fl-selector-line");
            Assert.Equal("true", line.GetAttribute("aria-hidden"));
            Assert.DoesNotContain(bar.Children.Where(t => t != tab).SelectMany(t => t.Children), e => e.ClassName == "fl-selector-line");
            var pipe = line.GetBoundingClientRect();
            var tabRect = tab.GetBoundingClientRect();
            Assert.Equal(12d, pipe.X - tabRect.X, .01);
            Assert.Equal(3d, pipe.Height, .01);
            Assert.Equal(tabRect.Width - 24d, pipe.Width, .01);
            return pipe.X;
        }
        var initial = PipeLeft(0);
        host.Pipeline.SetPrefersReducedMotion(false);
        control.SelectedIndex = 1;
        host.RunFrame();
        Assert.Equal(initial, PipeLeft(0));
        clock.Advance(TimeSpan.FromMilliseconds(83));
        host.RunFrame();
        Assert.True(PipeLeft(1) > initial);
    }
}