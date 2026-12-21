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

    static Harness Create(GalleryView? view = null, int width = 1280, int height = 860, bool reduceMotion = false)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(width, height) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        if (reduceMotion) host.Pipeline.SetPrefersReducedMotion(true);
        host.Mount(view ?? new GalleryView());
        host.RunFrame();
        return new Harness(host);
    }

    [Fact]
    public void NarrowShellOpensNavigationOverContentWithoutMovingThePage()
    {
        using var ctx = Create(width: 840, height: 501, reduceMotion: true);
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal(48, ctx.ByClass("gal-rail")!.GetBoundingRect().Width, 1);
        var left = ctx.ByClass("gal-surface")!.GetBoundingRect().X;

        ctx.Host.Root.Input.Click(ctx.ByLabel("展开导航")!);
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        var overlay = ctx.ByClass("gal-rail-float");
        Assert.NotNull(overlay);
        Assert.Equal(320, overlay!.GetBoundingRect().Width, 1);
        Assert.Equal(left, ctx.ByClass("gal-surface")!.GetBoundingRect().X, 1);

        ctx.Host.Root.Input.Click(ctx.ByClass("gal-rail-dismiss")!);
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Null(ctx.ByClass("gal-rail-float"));
        Assert.Equal(48, ctx.ByClass("gal-rail")!.GetBoundingRect().Width, 1);
    }

    [Fact]
    public void QuickStartButtonAndEntryTileOpenTheSameInGalleryGuide()
    {
        using var ctx = Create();
        var callToAction = ctx.ByClass("gal-hero-cta");
        Assert.NotNull(callToAction);
        ctx.Host.Root.Input.Click(callToAction!);
        ctx.Host.RunFrame();
        Assert.Equal("快速开始", ctx.TextOf("gal-title"));
        var back = ctx.ByLabel("返回")!;
        var pane = ctx.ByLabel("收起导航")!;
        Assert.True(back.GetBoundingClientRect().X < pane.GetBoundingClientRect().X);
        Assert.Equal(2, ctx.AllByClass("gal-quick-route").Count);
        Assert.Null(ctx.ByClass("gal-quick-track"));

        ctx.Host.Root.Input.Click(ctx.ByLabel("返回")!);
        ctx.Host.RunFrame();
        Assert.NotNull(ctx.ByClass("gal-hero-cta"));
        ctx.Host.Root.Input.Click(ctx.AllByClass("gal-tile")[0]);
        ctx.Host.RunFrame();
        Assert.Equal("快速开始", ctx.TextOf("gal-title"));

        ctx.Host.Root.Input.Click(ctx.ByLabel("手写接入 NuGet")!);
        ctx.Host.RunFrame();
        Assert.NotNull(ctx.ByClass("gal-quick-manual"));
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

        Assert.DoesNotContain("gal-example", GalleryLayoutTests.ActiveClasses(ctx.ByClass("fw-page-current")!));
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
        OpenSettings(ctx);
        Assert.Equal("设置", ctx.TextOf("gal-title"));
        Assert.Equal(4, ctx.AllByClass("gal-settings-card").Count);
        Assert.True(ctx.ByLabel("窗口材质")?.IsDisabled);
        Assert.Null(ctx.ByClass("gal-native-material"));

        PickSetting(ctx, "应用主题", "深色");
        Assert.Equal("dark", ctx.Root.GetAttributeOverride("data-theme"));
        PickSetting(ctx, "应用主题", "高对比度");
        Assert.Equal("high-contrast", ctx.Root.GetAttributeOverride("data-theme"));
        PickSetting(ctx, "应用主题", "浅色");
        Assert.Equal("light", ctx.Root.GetAttributeOverride("data-theme"));
    }

    [Fact]
    public void SettingsMaterialSelectionUsesNativeCapabilityAndHighContrastForcesSolid()
    {
        var applied = new List<GalleryMaterial>();
        var saved = new List<GalleryPreferences>();
        var view = new GalleryView();
        view.ConfigureSettings(new(AwAUI.Themes.Fluent.FluentThemeVariant.Light, GalleryMaterial.Mica),
            material => { applied.Add(material); return material != GalleryMaterial.Acrylic; }, saved.Add);
        using var ctx = Create(view);
        OpenSettings(ctx);
        Assert.NotNull(ctx.ByClass("gal-native-material"));

        PickSetting(ctx, "窗口材质", "云母变体（Mica Alt）");
        Assert.Equal(GalleryMaterial.MicaAlt, applied.Last());
        Assert.Equal(GalleryMaterial.MicaAlt, saved.Last().Material);
        Assert.NotNull(ctx.ByClass("gal-native-material"));

        PickSetting(ctx, "窗口材质", "桌面亚克力");
        Assert.Equal(GalleryMaterial.Acrylic, applied.Last());
        Assert.Null(ctx.ByClass("gal-native-material"));
        Assert.Contains("系统未能应用", ctx.ByClass("gal-settings-list")!.TextContent);

        PickSetting(ctx, "窗口材质", "云母（Mica）");
        PickSetting(ctx, "应用主题", "高对比度");
        Assert.Equal(GalleryMaterial.Solid, applied.Last());
        Assert.Equal(GalleryMaterial.Mica, saved.Last().Material);
        Assert.Null(ctx.ByClass("gal-native-material"));

        PickSetting(ctx, "应用主题", "浅色");
        Assert.Equal(GalleryMaterial.Mica, applied.Last());
        Assert.NotNull(ctx.ByClass("gal-native-material"));

        PickSetting(ctx, "窗口材质", "纯色");
        Assert.Equal(GalleryMaterial.Solid, applied.Last());
        Assert.Null(ctx.ByClass("gal-native-material"));
    }

    [Theory]
    [InlineData(1280, 860, 310, 1220)]
    [InlineData(840, 501, 42, 790)]
    public void TitleAndDockedRailShareOneBackdropWithoutUnmaskingNativeCaptions(
        int width, int height, int railX, int contentX)
    {
        var view = new GalleryView();
        view.ConfigureSettings(new(AwAUI.Themes.Fluent.FluentThemeVariant.Light, GalleryMaterial.Mica),
            _ => true, null);
        using var ctx = Create(view, width, height, reduceMotion: true);
        // Match desktop composition's transparent clear without requiring DWM in this test.
        ctx.Host.ClearColor = Color.Transparent;
        ctx.Host.Pipeline.SetPrefersReducedMotion(true);
        ctx.Host.RunFrame();
        OpenSettings(ctx);
        Assert.NotNull(ctx.ByClass("gal-native-material"));
        Assert.Equal(0, Alpha(railX, 4)); // The title and rail expose the same DWM backdrop.
        if (ctx.ByClass("fwtb-captions") is not null)
            Assert.Equal(255, Alpha(width - 8, 4)); // Headless Gallery can omit the native caption lane.
        Assert.Equal(0, Alpha(railX, 60)); // Both wide and closed compact rails expose the backdrop.
        Assert.InRange(Alpha(contentX, 72), 120, 136); // WinUI's 50% Light content layer.
        PickSetting(ctx, "窗口材质", "纯色");
        Assert.Equal(255, Alpha(railX, 4));
        Assert.Equal(255, Alpha(railX, 60));
        Assert.Equal(255, Alpha(contentX, 72));
        using (var snapshot = ctx.Host.CaptureSnapshot())
            Assert.Equal(snapshot!.GetRow(4).Slice(railX * 4, 4).ToArray(), snapshot.GetRow(60).Slice(railX * 4, 4).ToArray());

        int Alpha(int x, int y)
        {
            using var snapshot = ctx.Host.CaptureSnapshot();
            Assert.NotNull(snapshot);
            return snapshot!.GetRow(y)[x * 4 + 3];
        }
    }

    [Fact]
    public void GalleryAppearancePreferencesPersistAndRejectInvalidValues()
    {
        var path = Path.Combine(Path.GetTempPath(), $"awa-gallery-preferences-{Guid.NewGuid():N}.txt");
        try
        {
            Assert.Equal(GalleryPreferences.Default, GalleryPreferencesStore.Read(path));
            var selected = new GalleryPreferences(AwAUI.Themes.Fluent.FluentThemeVariant.Dark, GalleryMaterial.Acrylic);
            GalleryPreferencesStore.Save(path, selected);
            Assert.Equal(selected, GalleryPreferencesStore.Read(path));
            File.WriteAllLines(path, ["unrecognized", "99"]);
            Assert.Equal(GalleryPreferences.Default, GalleryPreferencesStore.Read(path));
        }
        finally { File.Delete(path); }
    }

    static void OpenSettings(Harness ctx)
    {
        ctx.Host.Root.Input.Click(ctx.AllByClass("gal-nav").Last());
        ctx.Host.RunFrame();
    }

    static void PickSetting(Harness ctx, string label, string option)
    {
        var trigger = ctx.ByLabel(label);
        Assert.NotNull(trigger);
        ctx.Host.Root.Input.Click(trigger!);
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        var row = Assert.Single(ctx.AllByClass("aw-combobox-item"), e => e.TextContent == option);
        ctx.Host.Root.Input.Click(row);
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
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
        Assert.DoesNotContain("gal-example", GalleryLayoutTests.ActiveClasses(ctx.ByClass("fw-page-current")!));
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