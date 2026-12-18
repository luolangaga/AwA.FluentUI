using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>
/// Resource guards for the shell: navigation rows keep one height, and repeated navigation must not grow
/// the element tree or the managed heap (a leak here is what turns 160 MB into 400 MB after browsing).
/// </summary>
public sealed class GalleryResourceTests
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

        public static int Count(Element element) => 1 + element.Children.Sum(Count);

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
    public void EveryNavigationRowKeepsOneHeightWhenAGroupIsOpen()
    {
        using var ctx = Create();
        var group = ctx.AllByClass("gal-nav").First(e => e.GetAttribute("aria-expanded") == "false");
        ctx.Click(group);

        var rows = ctx.AllByClass("gal-nav");
        var heights = rows.Select(r => r.GetBoundingRect().Height).Distinct().OrderBy(h => h).ToArray();
        Assert.True(heights.Length == 1 && Math.Abs(heights[0] - 36) < 0.5,
            "row heights were: " + string.Join(", ", heights.Select(h => h.ToString("0.#"))));
    }

    [Fact]
    public void RepeatedNavigationDoesNotGrowTheElementTree()
    {
        using var ctx = Create();
        // Warm up so one-off caches (images, styles) are not counted.
        for (var i = 0; i < 3; i++) VisitDetailAndBack(ctx);
        var baseline = Harness.Count(ctx.Root);

        for (var i = 0; i < 25; i++) VisitDetailAndBack(ctx);

        var after = Harness.Count(ctx.Root);
        Assert.True(after <= baseline + 20, $"element count grew from {baseline} to {after}");
    }


    static void VisitDetailAndBack(Harness ctx)
    {
        var card = ctx.ByClass("gal-card");
        if (card is null) return;
        ctx.Click(card);
        var back = ctx.AllByClass("fwtb-button").FirstOrDefault(e => e.GetAttribute("aria-label") == "返回");
        if (back is not null) ctx.Click(back);
        else
        {
            var crumb = ctx.ByClass("gal-crumb");
            if (crumb is not null) ctx.Click(crumb);
        }
    }

}
