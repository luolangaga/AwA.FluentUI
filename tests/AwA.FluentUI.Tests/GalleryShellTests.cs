using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using AwA.FluentUI.Gallery;
using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>
/// Shell behaviour acceptance: the reported "top bar does nothing" class of bugs is covered here by
/// driving the real Gallery with synthetic pointer and text input and asserting navigation results.
/// </summary>
public sealed class GalleryShellTests
{
    sealed class Harness(UIHost host) : IDisposable
    {
        public UIHost Host { get; } = host;
        public Element Root => Host.Root.RootElement;

        public void Dispose()
        {
            Host.Root.Unmount();
            Host.Dispose();
        }

        public Element? ByClass(string className) => Find(Root, e => Has(e, className));
        public Element? ByLabel(string label) => Find(Root, e => e.GetAttribute("aria-label") == label);
        public Element? ByTag(string tag) => Find(Root, e => e.Tag == tag);
        public IReadOnlyList<Element> AllByClass(string className) => Collect(Root, e => Has(e, className));

        public string TextOf(string className) => ByClass(className)?.TextContent ?? "";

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

    static Harness Create()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(1280, 860) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new Gallery.GalleryView());
        host.RunFrame();
        return new Harness(host);
    }

    [Fact]
    public void ClickingACardOpensItsDetailPage()
    {
        using var ctx = Create();
        var card = ctx.ByClass("gal-card");
        Assert.NotNull(card);
        var name = ctx.TextOf("gal-card-name");
        Assert.NotEmpty(name);

        ctx.Host.Root.Input.Click(card!);
        ctx.Host.RunFrame();

        Assert.Equal(name, ctx.TextOf("gal-title"));
        Assert.NotNull(ctx.ByClass("gal-example"));
    }

    [Fact]
    public void BackButtonOnTheTitleBarReturnsToTheList()
    {
        using var ctx = Create();
        var card = ctx.ByClass("gal-card")!;
        ctx.Host.Root.Input.Click(card);
        ctx.Host.RunFrame();
        Assert.NotNull(ctx.ByClass("gal-example"));

        var back = ctx.ByLabel("返回");
        Assert.NotNull(back);
        ctx.Host.Root.Input.Click(back!);
        ctx.Host.RunFrame();

        Assert.Null(ctx.ByClass("gal-example"));
        Assert.NotNull(ctx.ByClass("gal-hero-title"));
    }

    [Fact]
    public void TypingInTheSearchBoxNavigatesToResults()
    {
        using var ctx = Create();
        var input = ctx.ByTag("input");
        Assert.NotNull(input);
        ctx.Host.Root.Input.Click(input!);
        ctx.Host.Root.Input.DispatchTextInput("grid");
        ctx.Host.RunFrame();

        Assert.Equal("搜索结果", ctx.TextOf("gal-title"));
        var names = ctx.AllByClass("gal-card-name").Select(e => e.TextContent).ToArray();
        Assert.NotEmpty(names);
        Assert.All(names, n => Assert.Contains("grid", n, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ExpandingAGroupRevealsItsControlsAndOpensOne()
    {
        using var ctx = Create();
        var group = ctx.AllByClass("gal-nav")
            .First(e => e.GetAttribute("aria-expanded") == "false");
        var label = group.Children.First(c => c.ClassName.Contains("gal-nav-label")).TextContent;

        ctx.Host.Root.Input.Click(group);
        ctx.Host.RunFrame();

        var sub = ctx.AllByClass("gal-nav-sub").FirstOrDefault();
        Assert.NotNull(sub);
        var target = sub!.Children.First(c => c.ClassName.Contains("gal-nav-label")).TextContent;

        ctx.Host.Root.Input.Click(sub);
        ctx.Host.RunFrame();
        Assert.Equal(target, ctx.TextOf("gal-title"));
        Assert.NotEmpty(label);
    }

    [Fact]
    public void SettingsThemeChoicesSwitchTheRootVariant()
    {
        using var ctx = Create();
        var settings = ctx.AllByClass("gal-nav").Last();
        ctx.Host.Root.Input.Click(settings);
        ctx.Host.RunFrame();

        var dark = ctx.AllByClass("gal-pill").First(e => e.TextContent.Contains("深色"));
        ctx.Host.Root.Input.Click(dark);
        ctx.Host.RunFrame();
        Assert.Equal("dark", ctx.Root.GetAttributeOverride("data-theme"));

        var highContrast = ctx.AllByClass("gal-pill").First(e => e.TextContent.Contains("高对比度"));
        ctx.Host.Root.Input.Click(highContrast);
        ctx.Host.RunFrame();
        Assert.Equal("high-contrast", ctx.Root.GetAttributeOverride("data-theme"));

        var light = ctx.AllByClass("gal-pill").First(e => e.TextContent.Contains("浅色"));
        ctx.Host.Root.Input.Click(light);
        ctx.Host.RunFrame();
        Assert.Equal("light", ctx.Root.GetAttributeOverride("data-theme"));
    }

    [Fact]
    public void SearchClearsBackToThePreviousPage()
    {
        using var ctx = Create();
        var input = ctx.ByTag("input")!;
        ctx.Host.Root.Input.Click(input);
        ctx.Host.Root.Input.DispatchTextInput("list");
        ctx.Host.RunFrame();
        Assert.Equal("搜索结果", ctx.TextOf("gal-title"));

        var clear = ctx.ByLabel("清除搜索");
        Assert.NotNull(clear);
        ctx.Host.Root.Input.Click(clear!);
        ctx.Host.RunFrame();
        Assert.Null(ctx.ByClass("gal-example"));
    }

    [Fact]
    public void TitleBarSearchFillsItsLaneAtTheSpecHeight()
    {
        using var ctx = Create();
        var search = ctx.ByClass("gal-search");
        Assert.NotNull(search);
        var lane = search!.Parent;
        Assert.NotNull(lane);
        Assert.Contains("fwtb-lane", lane!.ClassName);
        var box = search.GetBoundingRect();
        Assert.Equal(32, box.Height, 0.5);
        Assert.Equal(lane.GetBoundingRect().Width, box.Width, 1);
        Assert.InRange(box.Width, 300, 700);
    }

    [Fact]
    public void EveryCatalogEntryIsReachableThroughSearch()
    {
        var unreachable = GalleryCatalog.All
            .Where(entry => !Gallery.GalleryView.Matches(entry.Name).Any(found => found.Name == entry.Name))
            .Select(entry => entry.Name)
            .ToArray();
        Assert.True(unreachable.Length == 0, "not found by search: " + string.Join(", ", unreachable));
    }

    [Fact]
    public void SearchPrefersTheExactNameMatch()
    {
        var first = Gallery.GalleryView.Matches("Button").First();
        Assert.Equal("Button", first.Name);
    }
}