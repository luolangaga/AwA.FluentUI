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
        public Element? ById(string id) => Find(Root, e => e.GetAttribute("id") == id);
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

    internal static IEnumerable<string> ActiveClasses(Element root)
    {
        if (root.GetAttribute("aria-hidden") == "true") yield break;
        foreach (var name in root.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries)) yield return name;
        foreach (var child in root.Children)
            foreach (var cls in ActiveClasses(child)) yield return cls;
    }

    /// <summary>Pill offset from the inline style; the pill is positioned imperatively.</summary>
    static double ParsePillTop(string? style)
    {
        var match = System.Text.RegularExpressions.Regex.Match(style ?? "", @"(-?[\d.]+)px");
        return match.Success && double.TryParse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture, out var y)
            ? y : double.NaN;
    }
    static Harness Create(bool reducedMotion = false, ManualUIClock? clock = null, int width = 1280, Node? demo = null)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(width, 860) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        if (clock is not null) host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(reducedMotion);
        host.UseFluentUI();
        host.Mount(demo ?? new Gallery.GalleryView());
        host.RunFrame();
        return new Harness(host);
    }

    [Theory]
    [InlineData(440)]
    [InlineData(1280)]
    public void QuickStartTeachesBothRoutesWithRealCopyableSamples(int width)
    {
        using var ctx = Create(width: width);
        ctx.Click(ctx.ByClass("gal-hero-cta")!);
        Assert.NotNull(ctx.ByClass("gal-quick-start"));
        var ai = ctx.ById("quickstart-route-ai")!;
        var manual = ctx.ById("quickstart-route-manual")!;
        Assert.NotNull(ai);
        Assert.NotNull(manual);
        Assert.Null(ctx.ByClass("gal-quick-track"));
        ctx.Click(ai);
        Assert.Equal("true", ai.GetAttribute("aria-pressed"));
        Assert.Equal("false", manual.GetAttribute("aria-pressed"));
        Assert.Null(ctx.ByClass("gal-quick-manual"));
        var aiBody = ctx.ByClass("gal-quick-ai")!.TextContent;
        Assert.Contains("skills/awa-fluentui", aiBody);
        Assert.Contains("SKILL.md", aiBody);
        Assert.Contains("references/", aiBody);
        Assert.Contains("GitHub", aiBody);
        Assert.Contains("https://github.com/luolangaga/AwA.FluentUI/tree/main/skills/awa-fluentui", aiBody);
        Assert.Contains("Skills 目录", aiBody);
        Assert.Contains("$awa-fluentui", aiBody);
        Assert.Contains("Windows 设置窗口", aiBody);
        Assert.Contains("保存反馈", aiBody);
        Assert.DoesNotContain("Avalonia", aiBody);
        Assert.DoesNotContain("不要换用", aiBody);
        Assert.Equal("复制安装提示词,复制提示词",
            string.Join(",", ctx.AllByClass("gal-copy").Select(e => e.GetAttribute("aria-label"))));

        ctx.Click(manual);
        Assert.Null(ctx.ByClass("gal-quick-ai"));
        Assert.Equal("true", manual.GetAttribute("aria-pressed"));
        var manualBody = ctx.ByClass("gal-quick-manual")!.TextContent;
        Assert.Contains("NuGet.org", manualBody);
        Assert.Contains("Luolan.AwA.FluentUI --version 0.1.0-preview.3", manualBody);
        Assert.Contains("AwAUI.Desktop --version 0.2.22", manualBody);
        Assert.Contains("AwAUI.Desktop.Windows --version 0.2.22", manualBody);
        Assert.Contains("AwAUI.Markup --version 0.2.22", manualBody);
        Assert.Contains("ConfigureHost(host => host.UseFluentUI())", manualBody);
        Assert.Contains("NotificationPreferences.awaui", manualBody);
        Assert.Contains("C# Build()", manualBody);
        Assert.Contains(".awaui", manualBody);
        Assert.Contains("已保存。当前生效：关闭", manualBody);
        Assert.DoesNotContain("可选验证", manualBody);
        foreach (var forbidden in new[] { "GitHub", "本地包", "备用", "Visual Studio", "Avalonia", "NuGet.Config", ".nupkg" })
            Assert.DoesNotContain(forbidden, manualBody);
        Assert.Equal("复制命令,复制命令,复制代码,复制代码,复制代码,复制命令",
            string.Join(",", ctx.AllByClass("gal-copy").Select(e => e.GetAttribute("aria-label"))));
        Assert.Null(ctx.ById("quickstart-notifications"));
        var sections = ctx.AllByClass("gal-quick-section");
        Assert.Equal(4, sections.Count);
        Assert.Contains("预期运行结果", sections[^1].TextContent);
        Assert.Contains("new StackPanel", AwA.FluentUI.QuickStart.QuickStartSource.Host);
        Assert.Contains("new Button", AwA.FluentUI.QuickStart.QuickStartSource.Card);
        Assert.Contains("Content = \"保存\"", AwA.FluentUI.QuickStart.QuickStartSource.Card);
        Assert.DoesNotContain("new Button(", AwA.FluentUI.QuickStart.QuickStartSource.Card);
        Assert.Contains("<SettingsCard", AwA.FluentUI.QuickStart.QuickStartSource.CardMarkup);
        Assert.Contains("<ToggleSwitch", AwA.FluentUI.QuickStart.QuickStartSource.CardMarkup);
        Assert.Contains("@onclick=\"Save\"", AwA.FluentUI.QuickStart.QuickStartSource.CardMarkup);
        Assert.Contains("@code", AwA.FluentUI.QuickStart.QuickStartSource.CardMarkup);

        var sourceToggles = ctx.AllByClass("gal-source-toggle");
        var cardSource = Assert.Single(sourceToggles, e => e.TextContent.EndsWith("NotificationPreferences.cs", StringComparison.Ordinal));
        var markupSource = Assert.Single(sourceToggles, e => e.TextContent.EndsWith("NotificationPreferences.awaui", StringComparison.Ordinal));
        var hostSource = Assert.Single(sourceToggles, e => e.TextContent.EndsWith("Program.cs", StringComparison.Ordinal));
        Assert.Equal("false", cardSource.GetAttribute("aria-expanded"));
        Assert.Equal("false", markupSource.GetAttribute("aria-expanded"));
        Assert.Equal("true", hostSource.GetAttribute("aria-expanded"));
        Assert.Contains(ctx.AllByClass("gal-code"),
            e => e.TextContent == AwA.FluentUI.QuickStart.QuickStartSource.Host);
        ctx.Click(cardSource);
        Assert.Contains(ctx.AllByClass("gal-code"),
            e => e.TextContent == AwA.FluentUI.QuickStart.QuickStartSource.Card);
        ctx.Click(markupSource);
        Assert.Contains(ctx.AllByClass("gal-code"),
            e => e.TextContent == AwA.FluentUI.QuickStart.QuickStartSource.CardMarkup);
    }

    [Fact]
    public void HomeHeaderAndArtSpanTheContentSurface()
    {
        using var ctx = Create();
        var hero = ctx.ByClass("gal-home-header");
        Assert.NotNull(hero);
        var box = hero!.GetBoundingRect();
        Assert.Equal(box, ctx.ByClass("gal-hero-backdrop")!.GetBoundingRect());
        // The hero spans the content surface, which starts right of the 320px pane.
        // The surface has a 1px border, so the hero spans its 959px content box.
        var surface = ctx.ByClass("gal-surface")!.GetBoundingRect();
        Assert.Equal(surface.Width - 1, box.Width, 1);
        Assert.Equal(surface.X + 1, box.X, 1);
    }

    [Fact]
    public void TileStripUsesWinUiReferenceTileSizeAndGaps()
    {
        using var ctx = Create();
        var tiles = ctx.ByClass("gal-tiles");
        Assert.NotNull(tiles);
        var strip = tiles!.GetBoundingRect();
        Assert.Equal(4, tiles.Children.Count);

        foreach (var tile in tiles.Children)
        {
            Assert.Equal(232, tile.GetBoundingRect().Width, 1);
            Assert.Equal(172, tile.GetBoundingRect().Height, 1);
        }

        var first = tiles.Children[0].GetBoundingRect();
        var second = tiles.Children[1].GetBoundingRect();
        Assert.Equal(first.Y, second.Y, 1);
        Assert.Equal(244, second.X - first.X, 1);
        Assert.InRange(strip.Height, 140, 200);
    }

    [Theory]
    [InlineData(1280)]
    [InlineData(840)]
    [InlineData(600)]
    [InlineData(360)]
    public void HomeFiltersAreFullyBelowTheArtworkAndSwitchPanels(int width)
    {
        using var ctx = Create(reducedMotion: true, width: width);
        var art = ctx.ByClass("gal-hero-backdrop")!.GetBoundingRect();
        var tile = ctx.AllByClass("gal-tile")[0].GetBoundingRect();
        var pills = ctx.AllByClass("gal-pill");
        Assert.Equal(2, pills.Count);
        foreach (var pill in pills)
        {
            var box = pill.GetBoundingRect();
            Assert.Equal(32, box.Height, 1);
            Assert.Equal(24, box.Y - (art.Y + art.Height), 1);
            Assert.Equal(54, box.Y - (tile.Y + tile.Height), 1);

            // The top half that was hidden in the screenshot must hit the filter, not the banner.
            var hit = ctx.Host.Pipeline.HitTest(new Point(box.Center.X, box.Y + 4));
            Assert.True(hit == pill || hit?.Parent == pill);
        }

        Assert.Equal("true", pills[0].GetAttribute("aria-pressed"));
        ctx.Click(pills[1]);
        Assert.Equal("true", ctx.AllByClass("gal-pill")[1].GetAttribute("aria-pressed"));
        Assert.NotNull(ctx.ByClass("gal-empty"));
        ctx.Click(ctx.AllByClass("gal-pill")[0]);
        Assert.Equal("true", ctx.AllByClass("gal-pill")[0].GetAttribute("aria-pressed"));
        Assert.NotNull(ctx.ByClass("gal-sections"));
    }

    [Fact]
    public void SidebarChevronOnlyTogglesWhileLabelSelectsAndOtherGroupsStayOpen()
    {
        using var ctx = Create(reducedMotion: true);
        Element Row(string label) =>
            Assert.Single(ctx.AllByClass("gal-nav"), e => e.GetAttribute("aria-label") == label);
        Element Chevron(string label) =>
            Assert.Single(ctx.AllByClass("gal-nav-expand"), e => e.GetAttribute("aria-label") == label);
        Element Current() =>
            Assert.Single(ctx.AllByClass("gal-nav"), e => e.GetAttribute("aria-current") == "page");

        var basic = Row("基本输入");
        var basicChevron = Chevron("展开 基本输入");
        var rowHit = ctx.Host.Pipeline.HitTest(basic.GetBoundingRect().Center);
        var chevronHit = ctx.Host.Pipeline.HitTest(basicChevron.GetBoundingRect().Center);
        Assert.NotNull(rowHit);
        Assert.NotNull(chevronHit);
        Assert.True(basic.IsInclusiveAncestorOf(rowHit!));
        Assert.True(basicChevron.IsInclusiveAncestorOf(chevronHit!));
        Assert.False(basic.IsInclusiveAncestorOf(chevronHit!));

        ctx.Click(basicChevron);
        Assert.Equal("主页", Current().GetAttribute("aria-label"));
        Assert.Equal("true", Row("基本输入").GetAttribute("aria-expanded"));
        ctx.Click(Chevron("展开 集合"));
        Assert.Equal("true", Row("基本输入").GetAttribute("aria-expanded"));
        Assert.Equal("true", Row("集合").GetAttribute("aria-expanded"));
        Assert.Equal("主页", Current().GetAttribute("aria-label"));

        ctx.Click(Row("Button"));
        Assert.Equal("Button", Current().GetAttribute("aria-label"));
        Assert.NotNull(ctx.ByClass("gal-example"));

        ctx.Click(Chevron("收起 基本输入"));
        Assert.Equal("基本输入", Current().GetAttribute("aria-label"));
        Assert.Equal("Button", ctx.ByClass("gal-title")?.TextContent);
        Assert.Equal("true", Row("集合").GetAttribute("aria-expanded"));

        ctx.Click(Chevron("展开 基本输入"));
        Assert.Equal("Button", Current().GetAttribute("aria-label"));
        Assert.Equal("Button", ctx.ByClass("gal-title")?.TextContent);

        ctx.Click(Row("集合"));
        Assert.Equal("集合", Current().GetAttribute("aria-label"));
        Assert.Equal("集合", ctx.ByClass("gal-title")?.TextContent);
        Assert.Equal("false", Row("集合").GetAttribute("aria-expanded"));
        Assert.Equal("true", Row("基本输入").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void SidebarRowAndFooterHaveTheSameInsetButDividerSpansThePane()
    {
        using var ctx = Create(reducedMotion: true);
        var rail = ctx.ByClass("gal-rail")!.GetBoundingRect();
        var footer = ctx.ByClass("gal-rail-foot")!;
        var settings = footer.Children.Single();
        var section = ctx.AllByClass("gal-nav").First(row => row.GetAttribute("aria-expanded") == "false");
        var footerBounds = footer.GetBoundingRect();
        var settingsBounds = settings.GetBoundingRect();
        var sectionBounds = section.GetBoundingRect();
        Assert.Equal(rail.Left, footerBounds.Left, 1);
        Assert.Equal(rail.Right, footerBounds.Right, 1);
        Assert.Equal(rail.Left + 4, sectionBounds.Left, 1);
        Assert.Equal(rail.Right - 4, sectionBounds.Right, 1);
        Assert.Equal(sectionBounds.Left, settingsBounds.Left, 1);
        Assert.Equal(sectionBounds.Right, settingsBounds.Right, 1);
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
        Assert.DoesNotContain("gal-example", ActiveClasses(ctx.ByClass("fw-page-current")!));
        Assert.Equal("搜索结果", ctx.ByClass("gal-title")?.TextContent);
    }

    [Fact]
    public void DropDownButtonDetailShowsObjectInitializerAndAwauiSamples()
    {
        using var ctx = Create();
        var input = ctx.ByTag("input")!;
        ctx.Click(input);
        ctx.Type("DropDownButton");
        var card = ctx.ByClass("gal-card")!;
        Assert.Equal("DropDownButton", ctx.ByClass("gal-card-name")?.TextContent);
        ctx.Click(card);

        Assert.Equal("DropDownButton", ctx.ByClass("gal-title")?.TextContent);
        var sources = ctx.AllByClass("gal-source");
        Assert.Equal(2, sources.Count);
        var toggles = ctx.AllByClass("gal-source-toggle").Select(e => e.TextContent).ToArray();
        Assert.Contains("C# Build() 示例代码", toggles[0]);
        Assert.Contains(".awaui 示例代码", toggles[1]);
        Assert.Equal("复制代码,复制代码",
            string.Join(",", ctx.AllByClass("gal-copy").Select(e => e.GetAttribute("aria-label"))));

        var code = ctx.AllByClass("gal-code").Select(e => e.TextContent).ToArray();
        Assert.Equal(2, code.Length);
        Assert.Contains("new DropDownButton {", code[0]);
        Assert.Contains("Content = \"排序\"", code[0]);
        Assert.DoesNotContain("new DropDownButton(\"", code[0]);
        Assert.Contains("@using AwA.FluentUI", code[1]);
        Assert.Contains("<DropDownButton", code[1]);
        Assert.Contains("Content=\"@(\"排序\")\"", code[1]);
        Assert.Contains("AwAUI.Controls.MenuFlyoutItem", code[1]);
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
        Assert.Contains(reducedMotion ? "none" : "fw-page-rise-in", Style(ctx.ByClass("fw-page-current")!, "animation-name"));
        Assert.Equal(reducedMotion ? "none" : "gal-pill-land-a", Style(pill, "animation-name"));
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

    [Theory]
    [InlineData(840)]
    [InlineData(1280)]
    public void SameDepthSelectionStretchesWithinTheSourceThenContractsWithinTheTarget(int width)
    {
        var clock = new ManualUIClock();
        using var ctx = Create(clock: clock, width: width);
        void Advance(int ms)
        {
            clock.Advance(TimeSpan.FromMilliseconds(ms));
            ctx.Host.RunFrame();
        }
        Advance(700);
        var first = ctx.AllByClass("gal-nav")[0];
        var second = ctx.AllByClass("gal-nav")[1];
        var initial = Assert.Single(CaptureSelectionRuns(ctx.Host, 5));
        Assert.InRange(initial.Length, 13, 16);

        ctx.Click(second);
        Assert.Equal(initial, Assert.Single(CaptureSelectionRuns(ctx.Host, 5)));
        Advance(190);
        var grow = Assert.Single(CaptureSelectionRuns(ctx.Host, 5));
        Assert.InRange(grow.Top, initial.Top - 1, initial.Top + 2);
        Assert.InRange(grow.Length, initial.Length + 2, 27);

        Advance(35);
        var land = Assert.Single(CaptureSelectionRuns(ctx.Host, 5));
        var row = second.GetBoundingRect();
        Assert.InRange(land.Top, (int)row.Y, (int)row.Center.Y);
        Assert.InRange(land.Length, initial.Length + 2, 27);
        Advance(400);
        var settled = Assert.Single(CaptureSelectionRuns(ctx.Host, 5));
        Assert.True(settled.Top > initial.Top + 30);
        Assert.Equal(initial.Length, settled.Length);

        ctx.Click(first);
        Advance(190);
        var growUp = Assert.Single(CaptureSelectionRuns(ctx.Host, 5));
        Assert.InRange(growUp.Top + growUp.Length, settled.Top + settled.Length - 1, settled.Top + settled.Length + 2);
        Assert.True(growUp.Length > settled.Length);
        Advance(35);
        var landUp = Assert.Single(CaptureSelectionRuns(ctx.Host, 5));
        Assert.InRange(landUp.Top, (int)first.GetBoundingRect().Center.Y - 17, initial.Top + 1);
        Assert.True(landUp.Length > initial.Length);
        Advance(400);
        Assert.Equal(initial, Assert.Single(CaptureSelectionRuns(ctx.Host, 5)));
    }

    [Fact]
    public void CrossDepthHandoffUsesItsOwnAnchorsAndDoesNotSlideBetweenColumns()
    {
        var clock = new ManualUIClock();
        using var ctx = Create(clock: clock);
        var group = ctx.AllByClass("gal-nav").First(e => e.GetAttribute("aria-expanded") == "false");
        ctx.Click(group);
        clock.Advance(TimeSpan.FromMilliseconds(650));
        ctx.Host.RunFrame();
        var child = ctx.AllByClass("gal-nav-sub")[0];
        ctx.Click(child);
        var active = ctx.ByClass("gal-nav-pill")!;
        var leaving = ctx.ByClass("gal-nav-pill-outgoing")!;
        Assert.Contains("gal-pill-depth-in-b", active.ComputedStyle!.AnimationName);
        Assert.Contains("gal-pill-depth-out-b", leaving.ComputedStyle!.AnimationName);
        clock.Advance(TimeSpan.FromMilliseconds(300));
        ctx.Host.RunFrame();
        Assert.Single(CaptureSelectionRuns(ctx.Host, 5));
        Assert.Single(CaptureSelectionRuns(ctx.Host, 37));
        clock.Advance(TimeSpan.FromMilliseconds(325));
        ctx.Host.RunFrame();
        Assert.Empty(CaptureSelectionRuns(ctx.Host, 5));
        Assert.Single(CaptureSelectionRuns(ctx.Host, 37));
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
        Advance(185);
        var middle = CaptureSelectionRuns(ctx.Host, nestedMarker);
        if (reducedMotion)
        {
            var target = Assert.Single(middle);
            Assert.Equal(initial.Top + 40, target.Top);
            Assert.Equal(initial.Length, target.Length);
        }
        else
        {
            var moving = Assert.Single(middle);
            Assert.InRange(moving.Top, initial.Top - 1, initial.Top + 2);
            Assert.InRange(moving.Length, initial.Length + 1, 27);
        }

        // Re-select the first item before the original outgoing layer completes.
        ctx.Click(Nested("DropDownButton"));
        Advance(700);
        Assert.Equal(initial, Assert.Single(CaptureSelectionRuns(ctx.Host, nestedMarker)));
        Assert.Empty(CaptureSelectionRuns(ctx.Host, 5));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SettingsAndBackUseTheNativeDirectionalEntranceAndRespectReducedMotion(bool reduce)
    {
        var clock = new ManualUIClock();
        using var ctx = Create(reducedMotion: reduce, clock: clock);
        ctx.Click(ctx.ByClass("gal-rail-foot")!.Children.Single());
        Assert.NotNull(ctx.ByClass("gal-settings-page"));
        var current = ctx.ByClass("fw-page-current")!;
        var settledY = current.GetBoundingRect().Y;

        if (reduce)
        {
            Assert.Null(ctx.ByClass("fw-page-exit"));
            Assert.Equal(settledY, current.GetBoundingClientRect().Y, .5);
        }
        else
        {
            Assert.Contains("fw-page-rise-in", current.ComputedStyle!.AnimationName);
            Assert.Contains("fw-page-fade-out", ctx.ByClass("fw-page-exit")!.ComputedStyle!.AnimationName);
            Assert.NotNull(ctx.ByClass("fw-page-exit")!.GetAttribute("inert"));
            Assert.InRange(current.GetBoundingClientRect().Y - settledY, 139, 141);
            Advance(90);
            Assert.Equal(0f, current.ComputedStyle!.Opacity);
            Advance(108);
            Assert.Null(ctx.ByClass("fw-page-exit"));
            Assert.InRange(current.GetBoundingClientRect().Y - settledY, 1, 139);
            Advance(350);
            Assert.Equal(settledY, current.GetBoundingClientRect().Y, .5);
            Assert.Equal(1f, current.ComputedStyle!.Opacity);
        }

        var buttons = ctx.AllByClass("fwtb-button");
        Assert.Equal(2, buttons.Count);
        ctx.Click(buttons[0]);
        Assert.NotNull(ctx.ByClass("gal-home-header"));
        current = ctx.ByClass("fw-page-current")!;
        if (!reduce)
        {
            Assert.Contains("fw-page-fade-in", current.ComputedStyle!.AnimationName);
            Assert.Contains("fw-page-drop-out", ctx.ByClass("fw-page-exit")!.ComputedStyle!.AnimationName);
            Advance(80);
            Assert.Equal(0f, current.ComputedStyle!.Opacity);
            Advance(470);
            Assert.Null(ctx.ByClass("fw-page-exit"));
            Assert.Equal(1f, current.ComputedStyle!.Opacity);
        }
        Assert.Single(ctx.AllByClass("fwtb-button"));

        void Advance(int ms)
        {
            clock.Advance(TimeSpan.FromMilliseconds(ms));
            ctx.Host.RunFrame();
        }
    }

    [Theory]
    [InlineData(0, "fw-page-rise-in", "fw-page-fade-in")]
    [InlineData(1, "fw-page-rise-in", "fw-page-fade-in")]
    [InlineData(2, "fw-page-scale-in", "fw-page-scale-in")]
    [InlineData(3, "", "")]
    [InlineData(4, "fw-page-slide-in", "fw-page-slide-in")]
    [InlineData(5, "fw-page-slide-in", "fw-page-slide-in")]
    [InlineData(6, "fw-page-common-in", "fw-page-common-back-in")]
    [InlineData(7, "fw-page-cont-scale", "fw-page-cont-fade-in")]
    public void PageTransitionPreviewSupportsForwardAndMatchingBack(int option, string forward, string back)
    {
        var clock = new ManualUIClock();
        using var ctx = Create(clock: clock, demo: new Gallery.PageTransitionPreview());
        var options = ctx.AllByClass("fw-input-radio");
        Assert.Equal(8, options.Count);
        ctx.Click(options[option]);
        ctx.Click(ctx.ById("page-transition-forward")!);
        var current = ctx.ByClass("fw-page-current")!;
        Assert.Contains("Page 2", current.TextContent);
        if (forward.Length == 0) Assert.Null(ctx.ByClass("fw-page-exit"));
        else
        {
            Assert.Contains(forward, current.ComputedStyle!.AnimationName);
            Assert.NotNull(ctx.ByClass("fw-page-exit"));
        }
        clock.Advance(TimeSpan.FromSeconds(1));
        ctx.Host.RunFrame();
        Assert.Null(ctx.ByClass("fw-page-exit"));
        ctx.Click(ctx.ById("page-transition-back")!);
        current = ctx.ByClass("fw-page-current")!;
        Assert.Contains("Page 1", current.TextContent);
        if (back.Length == 0) Assert.Null(ctx.ByClass("fw-page-exit"));
        else
        {
            Assert.Contains(back, current.ComputedStyle!.AnimationName);
            Assert.Contains("fw-page-back", current.ClassName);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ShellGlyphsKeepPlayingAfterRouteAndPaneReconciliation(bool reduce)
    {
        var clock = new ManualUIClock();
        using var ctx = Create(reducedMotion: reduce, clock: clock, width: 840);
        var originalToggle = ctx.AllByClass("fwtb-button").Single();
        var toggleGlyph = Assert.IsType<AnimatedIcon>(originalToggle.FirstChild!.Owner);
        var gearButton = ctx.ByClass("gal-rail-foot")!.FirstChild!;
        var gearGlyph = Assert.IsType<AnimatedIcon>(gearButton.FirstChild!.Owner);
        Assert.Equal(AnimatedVisualSource.AnimatedSettingsVisualSource, gearGlyph.Source);

        CheckPointerStates(originalToggle, toggleGlyph);
        ctx.Click(originalToggle); // Updates both the rail and the toggle's accessible label.
        Assert.Same(originalToggle, ctx.AllByClass("fwtb-button").Single());
        CheckPointerStates(originalToggle, toggleGlyph);
        ctx.Click(originalToggle);
        Advance(360);

        CheckPointerStates(gearButton, gearGlyph);
        ctx.Click(gearButton);
        Assert.Same(gearGlyph, ctx.ByClass("gal-rail-foot")!.FirstChild!.FirstChild!.Owner);
        var buttons = ctx.AllByClass("fwtb-button");
        Assert.Equal(2, buttons.Count);
        Assert.Same(toggleGlyph, buttons[1].FirstChild!.Owner);
        CheckPointerStates(buttons[1], toggleGlyph);
        CheckPointerStates(buttons[0], Assert.IsType<AnimatedIcon>(buttons[0].FirstChild!.Owner));
        CheckPointerStates(gearButton, gearGlyph);

        void Advance(int milliseconds)
        {
            clock.Advance(TimeSpan.FromMilliseconds(milliseconds));
            ctx.Host.RunFrame();
        }
        void CheckPointerStates(Element button, AnimatedIcon glyph)
        {
            var at = button.GetBoundingClientRect().Center;
            void Pointer(RawPointerEventType type, Point where, PointerButtons buttons, Element? hit)
            {
                ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 1,
                    where, buttons, buttons, KeyModifiers.None, clock.Now), hit);
                ctx.Host.RunFrame();
            }
            Pointer(RawPointerEventType.Move, at, PointerButtons.None, button);
            Assert.Equal(reduce ? "Normal" : "PointerOver", glyph.CurrentState);
            double first = glyph.Progress;
            Advance(68);
            if (!reduce) Assert.True(glyph.Progress > first, "A mounted glyph must advance through actual frames.");

            Pointer(RawPointerEventType.Down, at, PointerButtons.Left, button);
            Assert.Equal(reduce ? "Normal" : "Pressed", glyph.CurrentState);
            Advance(170);
            Pointer(RawPointerEventType.Move, new Point(425, 70), PointerButtons.Left, ctx.Root);
            Pointer(RawPointerEventType.Up, new Point(425, 70), PointerButtons.None, ctx.Root);
            Pointer(RawPointerEventType.Move, new Point(425, 70), PointerButtons.None, ctx.Root);
            Assert.Equal("Normal", glyph.CurrentState);
            Advance(370);
        }
    }

    [Fact]
    public void CompactRailAnimatesBothWaysWithoutMovingTheContent()
    {
        var clock = new ManualUIClock();
        using var ctx = Create(clock: clock, width: 840);
        var surface = ctx.ByClass("gal-surface")!;
        var rail = ctx.ByClass("gal-rail")!;
        for (int i = 0; i < 3; i++) ctx.Host.RunFrame();
        clock.Advance(TimeSpan.FromMilliseconds(300));
        ctx.Host.RunFrame();
        Assert.Equal(48, rail.GetBoundingRect().Width, 1);
        var x = surface.GetBoundingRect().X;
        Assert.Equal(48, x, 1);
        Assert.Single(CaptureSelectionRuns(ctx.Host, 5));

        ctx.Click(Assert.Single(ctx.AllByClass("fwtb-button")));
        clock.Advance(TimeSpan.FromMilliseconds(32));
        ctx.Host.RunFrame();
        Assert.Same(rail, ctx.ByClass("gal-rail"));
        Assert.InRange(rail.GetBoundingRect().Width, 49, 319);
        Assert.Equal(x, surface.GetBoundingRect().X, 1);
        clock.Advance(TimeSpan.FromMilliseconds(230));
        ctx.Host.RunFrame();
        Assert.Equal(320, rail.GetBoundingRect().Width, 1);
        Assert.Single(CaptureSelectionRuns(ctx.Host, 6));

        ctx.Click(Assert.Single(ctx.AllByClass("fwtb-button")));
        clock.Advance(TimeSpan.FromMilliseconds(24));
        ctx.Host.RunFrame();
        Assert.InRange(rail.GetBoundingRect().Width, 49, 319);
        Assert.Equal(x, surface.GetBoundingRect().X, 1);
        clock.Advance(TimeSpan.FromMilliseconds(120));
        ctx.Host.RunFrame();
        Assert.Equal(48, rail.GetBoundingRect().Width, 1);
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
        var selected = Current();
        Assert.Same(settings, selected);
        var footer = ctx.ByClass("gal-rail-foot")!.GetBoundingRect();
        var panel = ctx.ByClass("gal-rail")!.GetBoundingRect();
        Assert.Equal(panel.Y + panel.Height, footer.Y + footer.Height, 1);
        Assert.Equal(selected.GetBoundingRect().Center.Y, ctx.ByClass("gal-footer-pill")!.GetBoundingRect().Center.Y, 1);
    }

}