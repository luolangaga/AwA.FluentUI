using AwAUI;
using AwAUI.Graphics;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Themes.Fluent;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>
/// Hero, tile strip and navigation-group geometry plus the full search → open → back chain. The shell is
/// driven with synthetic input so the measurements describe the page a visitor actually sees.
/// </summary>
public sealed class GalleryLayoutTests
{
    sealed class Harness(UIHost host) : IDisposable
    {
        public UIHost Host { get; } = host;
        public Element Root => Host.Root.RootElement;
        public void Dispose() { Host.Root.Unmount(); Host.Dispose(); }

        public Element? ByClass(string name) => Find(Root, e => Has(e, name));
        public Element? ByTag(string tag) => Find(Root, e => e.Tag == tag);
        public IReadOnlyList<Element> AllByClass(string name) => Collect(Root, e => Has(e, name));

        public void Click(Element element) { Host.Root.Input.Click(element); Host.RunFrame(); }
        public void Type(string text) { Host.Root.Input.DispatchTextInput(text); Host.RunFrame(); }

        static bool Has(Element element, string className)
            => element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(className);

        static Element? Find(Element element, Func<Element, bool> match)
        {
            if (match(element)) return element;
            foreach (var child in element.Children)
                if (Find(child, match) is { } found) return found;
            return null;
        }

        static List<Element> Collect(Element element, Func<Element, bool> match)
        {
            var list = new List<Element>();
            if (match(element)) list.Add(element);
            foreach (var child in element.Children) list.AddRange(Collect(child, match));
            return list;
        }
    }

    /// <summary>Pill offset from the inline style; the pill is positioned imperatively.</summary>
    static double ParsePillTop(string? style)
    {
        var match = System.Text.RegularExpressions.Regex.Match(style ?? "", @"(-?[\d.]+)px");
        return match.Success && double.TryParse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture, out var y)
            ? y : double.NaN;
    }
    static Harness Create(bool reducedMotion = false, ManualUIClock? clock = null)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(1280, 860) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        if (clock is not null) host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(reducedMotion);
        host.UseFluentUI();
        host.Mount(new Gallery.GalleryView());
        host.RunFrame();
        return new Harness(host);
    }

    [Fact]
    public void HeroIs420HighAndFullBleed()
    {
        using var ctx = Create();
        var hero = ctx.ByClass("gal-hero");
        Assert.NotNull(hero);
        var box = hero!.GetBoundingRect();
        Assert.Equal(420, box.Height, 1);
        // The hero spans the content surface, which starts right of the 320px pane.
        // The surface has a 1px border, so the hero spans its 959px content box.
        var surface = ctx.ByClass("gal-surface")!.GetBoundingRect();
        Assert.Equal(surface.Width - 1, box.Width, 1);
        Assert.Equal(surface.X + 1, box.X, 1);
    }

    [Fact]
    public void TileStripIsOneRowOf300WideTiles()
    {
        using var ctx = Create();
        var tiles = ctx.ByClass("gal-tiles");
        Assert.NotNull(tiles);
        var strip = tiles!.GetBoundingRect();
        Assert.Equal(4, tiles.Children.Count);

        foreach (var tile in tiles.Children)
            Assert.Equal(300, tile.GetBoundingRect().Width, 1);

        var first = tiles.Children[0].GetBoundingRect();
        var second = tiles.Children[1].GetBoundingRect();
        Assert.Equal(first.Y, second.Y, 1);
        Assert.Equal(312, second.X - first.X, 1);
        Assert.InRange(strip.Height, 140, 200);
    }

    [Fact]
    public void ExpandingAGroupIndentsItsChildRows()
    {
        using var ctx = Create();
        var group = ctx.AllByClass("gal-nav").First(e => e.GetAttribute("aria-expanded") == "false");
        var groupLabel = group.Children.First(e => e.ClassName.Contains("gal-nav-label")).GetBoundingRect().X;

        ctx.Click(group);
        var children = ctx.AllByClass("gal-nav-sub");
        Assert.NotEmpty(children);
        Assert.Equal(36, children[0].GetBoundingRect().Height, 0.5);
        // Sub items line up with the parent label: 48px padding = 16 padding + 16 icon + 16 gap.
        var childLabel = children[0].Children.First(e => e.ClassName.Contains("gal-nav-label")).GetBoundingRect().X;
        Assert.Equal(0, childLabel - groupLabel, 1);
        // Nested rows carry no icon in WinUI 3.
        Assert.DoesNotContain(children[0].Children, e => e.ClassName.Contains("gal-symbol"));
    }

    [Fact]
    public void SearchResultsOpenTheDetailAndBackReturnsToTheList()
    {
        using var ctx = Create();
        var input = ctx.ByTag("input");
        Assert.NotNull(input);
        ctx.Click(input!);
        ctx.Type("TabView");

        Assert.Equal("搜索结果", ctx.ByClass("gal-title")?.TextContent);
        var card = ctx.ByClass("gal-card");
        Assert.NotNull(card);
        var name = ctx.ByClass("gal-card-name")?.TextContent;
        Assert.Equal("TabView", name);

        ctx.Click(card!);
        Assert.Equal("TabView", ctx.ByClass("gal-title")?.TextContent);
        Assert.NotNull(ctx.ByClass("gal-example"));

        var back = ctx.Root.Children
            .SelectMany(_ => ctx.AllByClass("fwtb-button"))
            .FirstOrDefault(e => e.GetAttribute("aria-label") == "返回");
        Assert.NotNull(back);
        ctx.Click(back!);
        Assert.Null(ctx.ByClass("gal-example"));
        Assert.Equal("搜索结果", ctx.ByClass("gal-title")?.TextContent);
    }

    [Fact]
    public void ExpandingACategoryAnimatesItsChildrenIn()
    {
        using var ctx = Create();
        var group = ctx.AllByClass("gal-nav").First(e => e.GetAttribute("aria-expanded") == "false");
        ctx.Click(group);

        var children = ctx.AllByClass("gal-nav-sub");
        Assert.NotEmpty(children);
        // The stylesheet drives a staggered fly-down; every row carries its own delay.
        Assert.All(children, row => Assert.Contains("animation-delay:", row.InlineStyle ?? ""));
        var first = children[0];
        Assert.Contains("animation-delay:0ms", first.InlineStyle ?? "");
        if (children.Count > 1)
            Assert.NotEqual(children[0].InlineStyle, children[1].InlineStyle);

        // The animated classes must actually be styled: without the rule the rows would just appear.
        var style = AwA.FluentUI.Gallery.GalleryStyles.Css;
        Assert.Contains("gal-nav-sub-in", style);
        Assert.Contains(".gal-nav-sub", style);
    }

    [Fact]
    public void SelectionPillKeepsWorkingWhileAGroupIsExpanded()
    {
        using var ctx = Create();
        string Style() => ctx.ByClass("gal-nav-pill")!.InlineStyle ?? "";
        var initial = Style();

        // Expand a group: rows below the group move, the pill must not fly to a stale position.
        var group = ctx.AllByClass("gal-nav").First(e => e.GetAttribute("aria-expanded") == "false");
        ctx.Click(group);
        var afterExpand = Style();

        // Collapse again and re-check.
        ctx.Click(ctx.AllByClass("gal-nav").First(e => e.GetAttribute("aria-expanded") == "true"));
        var afterCollapse = Style();

        var rail = ctx.ByClass("gal-rail")!.GetBoundingRect();
        var active = ctx.AllByClass("gal-nav").First(e => e.ClassName.Contains("gal-selected")).GetBoundingRect();
        var expected = active.Y - rail.Y + (active.Height - 16) / 2;
        var pillEl = ctx.ByClass("gal-nav-pill")!;
        var actual = pillEl.GetBoundingRect().Y - rail.Y;
        if (double.IsNaN(actual)) Assert.Fail($"pill inline=[{pillEl.InlineStyle}] box=[{pillEl.GetBoundingRect().X:0.#},{pillEl.GetBoundingRect().Y:0.#} {pillEl.GetBoundingRect().Width:0.#}x{pillEl.GetBoundingRect().Height:0.#}] selected={ctx.AllByClass("gal-selected").Count}");
        // The pill must already sit on the selected row in the same frame, not one frame later.
        Assert.Equal(expected, actual, 1);
    }


    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NavigationRespectsReducedMotion(bool reducedMotion)
    {
        using var ctx = Create(reducedMotion);
        var group = ctx.AllByClass("gal-nav").First(e => e.GetAttribute("aria-expanded") == "false");
        ctx.Click(group);

        var child = ctx.AllByClass("gal-nav-sub").First();
        var pill = ctx.ByClass("gal-nav-pill")!;
        var chevron = ctx.ByClass("gal-chevron-open")!;
        var page = ctx.ByClass("gal-page")!;

        static string? Style(Element element, string property) =>
            element.ComputedStyle?.GetPropertyValueText(property);

        Assert.Equal(reducedMotion ? "none" : "gal-nav-sub-in", Style(child, "animation-name"));
        Assert.Equal(reducedMotion ? "none" : "gal-enter", Style(page, "animation-name"));
        Assert.Equal(reducedMotion ? "none" : "gal-pill-stretch-a", Style(pill, "animation-name"));
        Assert.Equal(reducedMotion ? "none" : "transform", Style(chevron, "transition-property"));
    }

    [Fact]
    public void CategoryCardsMatchNativeGalleryGeometry()
    {
        using var ctx = Create(reducedMotion: true);
        ctx.Click(ctx.AllByClass("gal-nav").First(row => row.GetAttribute("aria-expanded") == "false"));
        var page = ctx.ByClass("gal-category-page");
        Assert.NotNull(page);
        Assert.Null(ctx.ByClass("gal-muted"));

        var title = ctx.ByClass("gal-title")!.GetBoundingRect();
        var card = ctx.ByClass("gal-card")!.GetBoundingRect();
        Assert.Equal(300, card.Width, 0.5);
        Assert.Equal(96, card.Height, 0.5);
        Assert.Equal(18, card.Y - title.Y - title.Height, 1);
    }

    [Fact]
    public void SelectionIndicatorPaintsTwoRowClippedLayersInBothDirections()
    {
        var clock = new ManualUIClock();
        using var ctx = Create(clock: clock);
        var first = ctx.AllByClass("gal-nav")[0];
        var second = ctx.AllByClass("gal-nav")[1];
        var origin = Assert.Single(CaptureSelectionRuns(ctx.Host, 5));
        Assert.InRange(origin.Length, 13, 16);

        ctx.Click(second);
        Assert.Equal(origin, Assert.Single(CaptureSelectionRuns(ctx.Host, 5)));
        clock.Advance(TimeSpan.FromMilliseconds(200));
        ctx.Host.RunFrame();
        var down = CaptureSelectionRuns(ctx.Host, 5);
        Assert.Equal(2, down.Count);
        Assert.True(down[0].Top + down[0].Length < down[1].Top, $"runs={string.Join(", ", down)}");

        clock.Advance(TimeSpan.FromMilliseconds(400));
        ctx.Host.RunFrame();
        var target = Assert.Single(CaptureSelectionRuns(ctx.Host, 5));
        Assert.True(target.Top > origin.Top + 30);
        Assert.InRange(target.Length, 13, 16);

        ctx.Click(first);
        clock.Advance(TimeSpan.FromMilliseconds(200));
        ctx.Host.RunFrame();
        var up = CaptureSelectionRuns(ctx.Host, 5);
        Assert.Equal(2, up.Count);
        Assert.True(up[0].Top + up[0].Length < up[1].Top, $"runs={string.Join(", ", up)}");
        clock.Advance(TimeSpan.FromMilliseconds(400));
        ctx.Host.RunFrame();
        Assert.Equal(origin, Assert.Single(CaptureSelectionRuns(ctx.Host, 5)));
    }

    static IReadOnlyList<(int Top, int Length)> CaptureSelectionRuns(UIHost host, int x)
    {
        using var image = host.CaptureSnapshot() ?? throw new InvalidOperationException("No Gallery frame");
        var runs = new List<(int Top, int Length)>();
        int offset = x * 4;
        int from = -1;
        bool bgra = image.Format == PixelFormat.Bgra8888;
        for (int y = 48; y < image.Height; y++)
        {
            var row = image.GetRow(y);
            int red = row[offset + (bgra ? 2 : 0)];
            int green = row[offset + 1];
            int blue = row[offset + (bgra ? 0 : 2)];
            if (blue >= red + 60 && blue >= green + 25)
            {
                if (from < 0) from = y;
            }
            else if (from >= 0)
            {
                runs.Add((from, y - from));
                from = -1;
            }
        }
        if (from >= 0) runs.Add((from, image.Height - from));
        return runs;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AdjacentNestedNavigationKeepsTheMeasuredIndentAndClearsInterruptedMotion(bool reducedMotion)
    {
        var clock = new ManualUIClock();
        using var ctx = Create(reducedMotion: reducedMotion, clock: clock);
        var group = ctx.AllByClass("gal-nav").First(row => row.GetAttribute("aria-expanded") == "false");
        ctx.Click(group);
        Element Nested(string label) =>
            Assert.Single(ctx.AllByClass("gal-nav-sub"), row => row.GetAttribute("aria-label") == label);
        void Advance(int ms)
        {
            clock.Advance(TimeSpan.FromMilliseconds(ms));
            ctx.Host.RunFrame();
        }
        ctx.Click(Nested("DropDownButton"));
        Advance(700);
        const int nestedMarker = 37;
        var initial = Assert.Single(CaptureSelectionRuns(ctx.Host, nestedMarker));
        Assert.Empty(CaptureSelectionRuns(ctx.Host, 5));

        ctx.Click(Nested("HyperlinkButton"));
        Advance(200);
        var middle = CaptureSelectionRuns(ctx.Host, nestedMarker);
        if (reducedMotion)
        {
            var target = Assert.Single(middle);
            Assert.Equal(initial.Top + 40, target.Top);
            Assert.Equal(initial.Length, target.Length);
        }
        else
        {
            Assert.Equal(2, middle.Count);
            Assert.Equal(4, middle[1].Top - (middle[0].Top + middle[0].Length));
        }

        // Re-select the first item before the original outgoing layer completes.
        ctx.Click(Nested("DropDownButton"));
        Advance(700);
        Assert.Equal(initial, Assert.Single(CaptureSelectionRuns(ctx.Host, nestedMarker)));
        Assert.Empty(CaptureSelectionRuns(ctx.Host, 5));
    }

    [Fact]
    public void SelectionIndicatorTracksTheExpandedChildAndSettings()
    {
        using var ctx = Create(reducedMotion: true);
        var category = ctx.AllByClass("gal-nav").First(e => e.GetAttribute("aria-expanded") == "false");
        ctx.Click(category);
        var child = ctx.AllByClass("gal-nav-sub").First();
        ctx.Click(child);

        Element Current() => Assert.Single(ctx.AllByClass("gal-nav"), row => row.GetAttribute("aria-current") == "page");
        void AssertPillCentered(Element row)
        {
            var rail = ctx.ByClass("gal-rail-inner")!.GetBoundingRect();
            var bounds = row.GetBoundingRect();
            double expected = bounds.Y - rail.Y + (bounds.Height - 16) / 2;
            Assert.Equal(expected, ctx.ByClass("gal-nav-pill")!.GetBoundingRect().Y - rail.Y, 1);
        }

        var activeChild = Current();
        Assert.Contains("gal-nav-sub", activeChild.ClassName);
        AssertPillCentered(activeChild);

        var settings = ctx.ByClass("gal-rail-foot")!.Children.Single();
        ctx.Click(settings);
        AssertPillCentered(Current());
    }

}