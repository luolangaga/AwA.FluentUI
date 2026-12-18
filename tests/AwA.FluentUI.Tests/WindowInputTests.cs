using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>
/// Interaction acceptance for the window shell. Real pointer events go through the AwAUI input pipeline
/// and every window operation is recorded, so caption buttons, dragging, double-click maximize and the
/// resize grips are asserted exactly - not inferred from screenshots.
/// </summary>
public sealed class WindowInputTests
{
    sealed class RecordingWindow : IWindowActions
    {
        public bool Maximized { get; private set; }
        public int DragMoves { get; private set; }
        public List<WindowResizeEdge> Resizes { get; } = [];
        public int Minimizes { get; private set; }
        public int Closes { get; private set; }
        public bool IsMaximized => Maximized;
        public bool IsActive => true;
        public bool BeginDragMove() { DragMoves++; return true; }
        public bool BeginDragResize(WindowResizeEdge edge) { Resizes.Add(edge); return true; }
        public bool ToggleMaximize() { Maximized = !Maximized; return true; }
        public bool Minimize() { Minimizes++; return true; }
        public void Close() => Closes++;
    }

    sealed class Harness(UIHost host) : IDisposable
    {
        public UIHost Host { get; } = host;
        public Element Root => Host.Root.RootElement;
        public void Dispose() => Host.Dispose();

        public Element? ByClass(string className) => Find(Root, e => e.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(className));
        public Element? ByLabel(string label) => Find(Root, e => e.GetAttribute("aria-label") == label);

        static Element? Find(Element element, Func<Element, bool> match)
        {
            if (match(element)) return element;
            foreach (var child in element.Children)
                if (Find(child, match) is { } found) return found;
            return null;
        }
    }

    static Harness Create(Node content, Size size)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = size });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(content);
        host.RunFrame();
        return new Harness(host);
    }

    [Fact]
    public void NarrowTitleBarAlwaysReservesTheCaptionStrip()
    {
        var actions = new RecordingWindow();
        using var ctx = Create(new FluentTitleBar
        {
            Title = new string('W', 48),
            Content = new Div { Style = "width:450px;min-width:160px", Children = [new Text("Search")] },
            RightHeader = new Div { Style = "width:90px", Children = [new Text("Toolbar")] },
            WindowActions = actions,
        }, new Size(440, 400));

        var bar = ctx.ByClass("fwtb")!.GetBoundingClientRect();
        var caption = ctx.ByClass("fwtb-captions")!.GetBoundingClientRect();
        var close = ctx.ByClass("fwtb-close")!;
        Assert.Equal(bar.Right, caption.Right, .5);
        Assert.Equal(138, caption.Width, .5);
        Assert.Equal(bar.Right, close.GetBoundingClientRect().Right, .5);
        ctx.Host.Root.Input.Click(close);
        Assert.Equal(1, actions.Closes);
    }

    [Fact]
    public void CaptionButtonsMinimizeMaximizeRestoreAndClose()
    {
        var actions = new RecordingWindow();
        using var ctx = Create(new FluentWindowShell { Title = "示例", Content = new Text("内容"), WindowActions = actions },
            new Size(1000, 700));

        var maximize = ctx.ByLabel("最大化");
        Assert.NotNull(maximize);
        ctx.Host.Root.Input.Click(maximize!);
        Assert.True(actions.IsMaximized);

        ctx.Host.RunFrame();
        var restore = ctx.ByLabel("还原");
        Assert.NotNull(restore);
        ctx.Host.Root.Input.Click(restore!);
        Assert.False(actions.IsMaximized);

        var minimize = ctx.ByLabel("最小化");
        Assert.NotNull(minimize);
        ctx.Host.Root.Input.Click(minimize!);
        Assert.Equal(1, actions.Minimizes);

        var close = ctx.ByLabel("关闭");
        Assert.NotNull(close);
        ctx.Host.Root.Input.Click(close!);
        Assert.Equal(1, actions.Closes);
    }

    [Fact]
    public void CaptionPressNeverStartsAWindowMove()
    {
        var actions = new RecordingWindow();
        using var ctx = Create(new FluentWindowShell { Title = "示例", Content = new Text("内容"), WindowActions = actions },
            new Size(1000, 700));
        foreach (var label in new[] { "最小化", "最大化", "关闭" })
        {
            var button = ctx.ByLabel(label)!;
            ctx.Host.Root.Input.Click(button);
        }
        // The bug was that the whole bar dragged on press and swallowed these clicks.
        Assert.Equal(0, actions.DragMoves);
        Assert.Equal(1, actions.Minimizes);
        Assert.Equal(1, actions.Closes);
    }

    [Fact]
    public void EmptyTitleAreaStartsAWindowMove()
    {
        var actions = new RecordingWindow();
        using var ctx = Create(new FluentWindowShell { Title = "示例", Content = new Text("内容"), WindowActions = actions },
            new Size(1000, 700));
        var bar = ctx.ByClass("fwtb");
        Assert.NotNull(bar);
        ctx.Host.Root.Input.Click(bar!);
        Assert.Equal(1, actions.DragMoves);
    }

    [Fact]
    public void TwoQuickPressesOnTheTitleToggleMaximize()
    {
        var actions = new RecordingWindow();
        using var ctx = Create(new FluentWindowShell { Title = "示例", Content = new Text("内容"), WindowActions = actions },
            new Size(1000, 700));
        var bar = ctx.ByClass("fwtb")!;
        ctx.Host.Root.Input.Click(bar, new Point(120, 24));
        ctx.Host.Root.Input.Click(bar, new Point(120, 24));
        Assert.True(actions.IsMaximized);
        ctx.Host.Root.Input.Click(bar, new Point(120, 24));
        ctx.Host.Root.Input.Click(bar, new Point(120, 24));
        Assert.False(actions.IsMaximized);
    }

    [Theory]
    [InlineData("fwgrip-n", WindowResizeEdge.North)]
    [InlineData("fwgrip-s", WindowResizeEdge.South)]
    [InlineData("fwgrip-w", WindowResizeEdge.West)]
    [InlineData("fwgrip-e", WindowResizeEdge.East)]
    [InlineData("fwgrip-nw", WindowResizeEdge.NorthWest)]
    [InlineData("fwgrip-ne", WindowResizeEdge.NorthEast)]
    [InlineData("fwgrip-sw", WindowResizeEdge.SouthWest)]
    [InlineData("fwgrip-se", WindowResizeEdge.SouthEast)]
    public void EveryResizeGripRequestsANativeResize(string className, WindowResizeEdge edge)
    {
        var actions = new RecordingWindow();
        using var ctx = Create(new FluentWindowShell { Title = "示例", Content = new Text("内容"), WindowActions = actions },
            new Size(1000, 700));
        var grip = ctx.ByClass(className);
        Assert.NotNull(grip);
        ctx.Host.Root.Input.Click(grip!, new Point(2, 2));
        Assert.Equal([edge], actions.Resizes);
    }

    [Fact]
    public void ResizeGripsCoverTheWindowEdges()
    {
        var actions = new RecordingWindow();
        using var ctx = Create(new FluentWindowShell { Title = "示例", Content = new Text("内容"), WindowActions = actions },
            new Size(1000, 700));
        var overlay = ctx.ByClass("fwgrips");
        Assert.NotNull(overlay);
        Assert.Equal(8, overlay!.Children.Count);
        foreach (var grip in overlay.Children)
        {
            var bounds = grip.GetBoundingRect();
            Assert.True(bounds.Width > 0 && bounds.Height > 0, $"{grip.ClassName} is {bounds.Width}x{bounds.Height}");
        }
        var barBox = ctx.ByClass("fwtb")!.GetBoundingRect();
        Assert.True(barBox.Width > 800 && barBox.Height >= 44, $"title bar is {barBox.Width}x{barBox.Height}");
    }

    [Fact]
    public void ClickingANavigationItemTakesFocusAwayFromTheSearchBox()
    {
        using var ctx = Create(new Gallery.GalleryView(), new Size(1280, 860));
        var search = ctx.ByClass("gal-search");
        Assert.NotNull(search);
        var input = FindTag(search!, "input");
        Assert.NotNull(input);
        ctx.Host.Root.Input.Click(input!);
        ctx.Host.RunFrame();
        var focusedInSearch = ctx.Host.Root.FocusManager.FocusedElement;
        Assert.NotNull(focusedInSearch);

        var nav = ctx.ByClass("gal-nav");
        Assert.NotNull(nav);
        ctx.Host.Root.Input.Click(nav!);
        ctx.Host.RunFrame();
        Assert.NotSame(focusedInSearch, ctx.Host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void GalleryKeepsA320PaneAndASingleTileRow()
    {
        using var ctx = Create(new Gallery.GalleryView(), new Size(1280, 860));
        var rail = ctx.ByClass("gal-rail");
        Assert.NotNull(rail);
        Assert.Equal(320, rail!.GetBoundingRect().Width, 1);

        var tiles = ctx.ByClass("gal-tiles");
        Assert.NotNull(tiles);
        var tileElements = tiles!.Children;
        Assert.Equal(4, tileElements.Count);
        // All four tiles share one row: WinUI Gallery scrolls the strip instead of wrapping.
        var top = tileElements[0].GetBoundingRect().Top;
        foreach (var tile in tileElements)
            Assert.Equal(top, tile.GetBoundingRect().Top, 1);
        var strip = tiles.GetBoundingRect();
        Assert.True(strip.Height < tileElements[0].GetBoundingRect().Height * 1.6,
            $"tile strip is {strip.Height}px tall for a {tileElements[0].GetBoundingRect().Height}px tile");
    }

    static Element? FindTag(Element element, string tag)
    {
        if (element.Tag == tag) return element;
        foreach (var child in element.Children)
            if (FindTag(child, tag) is { } found) return found;
        return null;
    }
}
