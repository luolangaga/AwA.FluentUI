using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class FlipViewInteractionTests
{
    [Fact]
    public void BoundedFlipViewChangesTheExposedPageAndStopsAtTheLastPage()
    {
        var changes = new List<int>();
        using var fixture = new Fixture(new FlipView
        {
            ItemsSource = new[] { "Cliff", "Grapes", "Rainier" },
            Style = "width:400px;height:270px",
            SelectedIndexChanged = changes.Add,
        });

        fixture.AssertCurrentPage("Cliff", 3);
        Assert.True(fixture.Part("previous").IsDisabled);
        Assert.False(fixture.Part("next").IsDisabled);
        Assert.DoesNotContain(fixture.Elements, e => e.GetAttribute("part") == "indicators");

        fixture.Click("next");
        fixture.AssertCurrentPage("Grapes", 3);
        Assert.False(fixture.Part("previous").IsDisabled);
        Assert.False(fixture.Part("next").IsDisabled);
        fixture.Click("next");
        fixture.AssertCurrentPage("Rainier", 3);
        Assert.True(fixture.Part("next").IsDisabled);
        fixture.Click("next");
        fixture.AssertCurrentPage("Rainier", 3);
        fixture.Click("previous");
        fixture.AssertCurrentPage("Grapes", 3);
        Assert.Equal(new[] { 1, 2, 1 }, changes);
    }

    [Fact]
    public void OptInIndicatorsFollowTheVisiblePageAndKeepTheirSelectionWhenDisabled()
    {
        var changes = new List<int>();
        using var fixture = new Fixture(new FlipView
        {
            ItemsSource = new[] { "Cliff", "Grapes", "Rainier" },
            Style = "width:400px;height:270px",
            DefaultSelectedIndex = 1,
            ShowIndicators = true,
            IsEnabled = false,
            SelectedIndexChanged = changes.Add,
        });

        var indicators = fixture.Elements.Where(e => e.GetAttribute("part") == "indicator").ToArray();
        Assert.Equal(3, indicators.Length);
        Assert.All(indicators, e => Assert.True(e.IsDisabled));
        Assert.Same(indicators[1], Assert.Single(indicators, e => e.GetAttribute("aria-selected") == "true"));
        Assert.True(fixture.Part("previous").IsDisabled);
        Assert.True(fixture.Part("next").IsDisabled);
        fixture.AssertCurrentPage("Grapes", 3);
        fixture.Click("next");
        fixture.AssertCurrentPage("Grapes", 3);
        Assert.Empty(changes);
    }

    [Fact]
    public void ArrowKeysPageFromNavigationButNotFromAnInteractiveSlideChild()
    {
        var changes = new List<int>();
        using var fixture = new Fixture(new FlipView
        {
            Children =
            [
                new AwAUI.UI.Button { AriaLabel = "Slide action", Children = [new AwAUI.UI.Text("Cliff")] },
                new AwAUI.UI.Text("Grapes"),
                new AwAUI.UI.Text("Rainier"),
            ],
            Style = "width:400px;height:270px",
            SelectedIndexChanged = changes.Add,
        });

        var child = Assert.Single(fixture.Elements, e => e.GetAttribute("aria-label") == "Slide action");
        Assert.True(child.Focus());
        fixture.Key(PhysicalKey.ArrowRight, "ArrowRight");
        fixture.AssertCurrentPage("Cliff", 3);
        Assert.Empty(changes);

        var next = fixture.Part("next");
        Assert.Equal(16d, (double)next.GetBoundingRect().Width, 0);
        Assert.Equal(38d, (double)next.GetBoundingRect().Height, 0);
        Assert.True(next.Focus());
        fixture.Key(PhysicalKey.ArrowRight, "ArrowRight");
        fixture.AssertCurrentPage("Grapes", 3);
        Assert.Equal(1, Assert.Single(changes));
    }


    [Fact]
    public void VerticalPagesMoveOnYAxisAndUseUpDownNavigation()
    {
        var changes = new List<int>();
        using var fixture = new Fixture(new FlipView
        {
            Orientation = AwAUI.Controls.Primitives.Orientation.Vertical,
            ItemsSource = new[] { "Cliff", "Grapes", "Rainier" },
            Style = "width:400px;height:270px",
            SelectedIndexChanged = changes.Add,
        });

        Assert.Equal("vertical", fixture.Part("region").GetAttribute("data-orientation"));
        var viewport = fixture.Part("viewport").GetBoundingClientRect();
        var pages = fixture.Elements.Where(e => e.GetAttribute("part") == "slide").ToArray();
        Assert.Equal(3, pages.Length);
        Assert.Equal((double)viewport.Y, pages[0].GetBoundingClientRect().Y, 1);
        Assert.Equal((double)viewport.Bottom, pages[1].GetBoundingClientRect().Y, 1);
        Assert.Equal((double)viewport.X, pages[1].GetBoundingClientRect().X, 1);
        var next = fixture.Part("next");
        var nextRect = next.GetBoundingClientRect();
        Assert.Equal(38d, (double)nextRect.Width, 1);
        Assert.Equal(16d, (double)nextRect.Height, 1);
        Assert.True(nextRect.Center.Y > viewport.Center.Y);
        Assert.True(next.Focus());
        fixture.Key(PhysicalKey.ArrowRight, "ArrowRight");
        fixture.AssertCurrentPage("Cliff", 3);
        Assert.Empty(changes);
        fixture.Key(PhysicalKey.ArrowDown, "ArrowDown");
        fixture.AssertCurrentPage("Grapes", 3);
        pages = fixture.Elements.Where(e => e.GetAttribute("part") == "slide").ToArray();
        Assert.Equal((double)viewport.Y, pages[1].GetBoundingClientRect().Y, 1);

        fixture.Click("next");
        fixture.AssertCurrentPage("Rainier", 3);
        Assert.True(fixture.Part("next").IsDisabled);
        Assert.True(fixture.Part("previous").Focus());
        fixture.Key(PhysicalKey.ArrowUp, "ArrowUp");
        fixture.AssertCurrentPage("Grapes", 3);
        Assert.Equal(new[] { 1, 2, 1 }, changes);
    }


    [Theory]
    [InlineData(PointerType.Mouse)]
    [InlineData(PointerType.Touch)]
    public void VerticalDragTracksThePointerAndCommitsOnlyOnRelease(PointerType device)
    {
        var changes = new List<int>();
        using var fixture = new Fixture(Vertical(changes.Add));
        var viewport = fixture.Part("viewport").GetBoundingClientRect();
        var start = new Point(viewport.X + 120, viewport.Y + 140);
        var end = new Point(start.X + 3, start.Y - 78);
        fixture.Pointer(RawPointerEventType.Down, start, device);
        fixture.Pointer(RawPointerEventType.Move, end, device);
        Assert.Empty(changes);
        fixture.AssertCurrentPage("Cliff", 3);
        Assert.InRange(fixture.Part("track").GetBoundingClientRect().Y, viewport.Y - 80, viewport.Y - 76);
        fixture.Pointer(RawPointerEventType.Up, end, device);
        Assert.Equal(new[] { 1 }, changes);
        fixture.AssertCurrentPage("Grapes", 3);
        Assert.Equal((double)(viewport.Y - viewport.Height), fixture.Part("track").GetBoundingClientRect().Y, 1);
    }

    [Fact]
    public void VerticalDragRejectsOtherAxisAndSnapsBackOnShortDragOrCancel()
    {
        var changes = new List<int>();
        using var fixture = new Fixture(Vertical(changes.Add));
        var viewport = fixture.Part("viewport").GetBoundingClientRect();
        var start = new Point(viewport.X + 120, viewport.Y + 140);
        fixture.Drag(start, new Point(start.X + 72, start.Y - 4));
        fixture.Drag(start, new Point(start.X, start.Y - 30));
        fixture.Drag(start, new Point(start.X, start.Y - 90), cancel: true);
        fixture.Drag(start, new Point(start.X, start.Y + 90)); // Non-looping upper edge.
        // A release that returns inside the threshold must not use a stale move sample.
        fixture.Pointer(RawPointerEventType.Down, start);
        fixture.Pointer(RawPointerEventType.Move, new Point(start.X, start.Y - 100));
        fixture.Pointer(RawPointerEventType.Up, new Point(start.X, start.Y - 10));
        Assert.Empty(changes);
        fixture.AssertCurrentPage("Cliff", 3);
        Assert.Equal((double)viewport.Y, fixture.Part("track").GetBoundingClientRect().Y, 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VerticalDragWrapsAtAnEdgeButControlledSelectionOnlyRequestsThePage(bool controlled)
    {
        var changes = new List<int>();
        var control = Vertical(changes.Add);
        control.IsLooping = true;
        if (controlled) control.SelectedIndex = 0;
        using var fixture = new Fixture(control);
        var viewport = fixture.Part("viewport").GetBoundingClientRect();
        var start = new Point(viewport.X + 120, viewport.Y + 120);
        fixture.Drag(start, new Point(start.X, start.Y + 85));
        Assert.Equal(2, Assert.Single(changes));
        fixture.AssertCurrentPage(controlled ? "Cliff" : "Rainier", 3);
    }

    [Fact]
    public void VerticalDragDoesNotArmOnButtonsOrScrollableSlideContent()
    {
        int clicks = 0, scrollMoves = 0;
        var changes = new List<int>();
        var control = Vertical(changes.Add);
        control.ItemsSource = null;
        control.Children =
        [
            new Div
            {
                Style = "height:270px;",
                Children =
                [
                    new AwAUI.UI.Button
                    {
                        AriaLabel = "Child action", Style = "width:130px;height:80px;",
                        Children = [new AwAUI.UI.Text("Action")], OnClick = _ => clicks++,
                    },
                    new Div
                    {
                        Class = "scroll-child", Style = "width:130px;height:120px;overflow-y:scroll",
                        Children = [new Div { Style = "height:280px", Children = [new AwAUI.UI.Text("Scrollable")] }],
                        OnPointerMove = _ => scrollMoves++,
                    }
                ]
            },
            new AwAUI.UI.Text("Grapes"),
        ];
        using var fixture = new Fixture(control);
        var button = Assert.Single(fixture.Elements, e => e.GetAttribute("aria-label") == "Child action");
        var buttonPos = button.GetBoundingClientRect().Center;
        fixture.Drag(buttonPos, buttonPos);
        Assert.Equal(1, clicks);
        fixture.Drag(buttonPos, new Point(buttonPos.X, buttonPos.Y + 80));

        var scroll = Assert.Single(fixture.Elements, e => e.ClassName == "scroll-child");
        var scrollRect = scroll.GetBoundingClientRect();
        var scrollPos = new Point(scrollRect.Center.X, scrollRect.Bottom - 16);
        fixture.Drag(scrollPos, new Point(scrollPos.X, scrollPos.Y - 75));
        Assert.True(scrollMoves > 0);
        var beforeScroll = scroll.ScrollController.OffsetY;
        var touchEnd = new Point(scrollPos.X, scrollPos.Y - 75);
        fixture.Pointer(RawPointerEventType.Down, scrollPos, PointerType.Touch);
        fixture.Pointer(RawPointerEventType.Move, new Point(scrollPos.X, scrollPos.Y - 20), PointerType.Touch);
        fixture.Pointer(RawPointerEventType.Move, touchEnd, PointerType.Touch);
        fixture.Pointer(RawPointerEventType.Up, touchEnd, PointerType.Touch);
        Assert.True(scroll.ScrollController.OffsetY > beforeScroll);
        Assert.Empty(changes);
        Assert.Equal((double)fixture.Part("viewport").GetBoundingClientRect().Y,
            fixture.Part("track").GetBoundingClientRect().Y, 1);
    }

    private static FlipView Vertical(Action<int> changed) => new()
    {
        Orientation = AwAUI.Controls.Primitives.Orientation.Vertical,
        ItemsSource = new[] { "Cliff", "Grapes", "Rainier" },
        Style = "width:400px;height:270px",
        SelectedIndexChanged = changed,
    };


    private sealed class Fixture : IDisposable
    {
        private readonly UIHost _host;

        public Fixture(Node content)
        {
            var platform = new HeadlessPlatform();
            var window = platform.CreateWindow(new WindowOptions { Size = new Size(640, 520) });
            _host = new UIHost(window, new SoftwareRenderBackend(),
                new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
            _host.Pipeline.SetPrefersReducedMotion(true);
            _host.UseFluentUI();
            _host.Mount(new Div { Style = "padding:24px", Children = [content] });
            RunFrames();
        }

        public IEnumerable<Element> Elements => Walk(_host.Root.RootElement);

        public Element Part(string name) => Assert.Single(Elements, e => e.GetAttribute("part") == name);

        public void Click(string part)
        {
            _host.Root.Input.Click(Part(part));
            RunFrames();
        }

        public void Key(PhysicalKey key, string name)
        {
            _host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, KeyModifiers.None, false, 0, TimeSpan.Zero, name));
            _host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, KeyModifiers.None, false, 0, TimeSpan.Zero, name));
            RunFrames();
        }


        public void Pointer(RawPointerEventType type, Point at, PointerType device = PointerType.Mouse)
        {
            var changed = type is RawPointerEventType.Down or RawPointerEventType.Up ? PointerButtons.Left : PointerButtons.None;
            var held = type is RawPointerEventType.Down or RawPointerEventType.Move ? PointerButtons.Left : PointerButtons.None;
            _host.Root.Input.DispatchPointer(new RawPointerEvent(type, device, 1, at, changed, held,
                KeyModifiers.None, TimeSpan.FromMilliseconds(++_timestamp * 16)));
            RunFrames();
        }

        private int _timestamp;

        public void Drag(Point from, Point to, bool cancel = false)
        {
            Pointer(RawPointerEventType.Down, from);
            if (from != to) Pointer(RawPointerEventType.Move, to);
            Pointer(cancel ? RawPointerEventType.Cancel : RawPointerEventType.Up, to);
        }


        public void AssertCurrentPage(string label, int count)
        {
            var pages = Elements.Where(e => e.GetAttribute("part") == "slide").ToArray();
            Assert.Equal(count, pages.Length);
            var active = Assert.Single(pages, e => e.GetAttribute("aria-hidden") != "true");
            Assert.Equal(label, active.TextContent);
        }

        private void RunFrames()
        {
            for (int frame = 0; frame < 4; frame++) _host.RunFrame();
        }

        private static IEnumerable<Element> Walk(Element element)
        {
            yield return element;
            foreach (var child in element.Children)
                foreach (var descendant in Walk(child))
                    yield return descendant;
        }

        public void Dispose()
        {
            _host.Root.Unmount();
            _host.Dispose();
        }
    }
}

