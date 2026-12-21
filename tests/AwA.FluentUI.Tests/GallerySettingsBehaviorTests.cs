using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Themes.Fluent;
using AwAUI.UI;
using AwA.FluentUI.Gallery;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class GallerySettingsBehaviorTests
{
    [Fact]
    public void NavigationStyleSelectionSavesTheRequestedLayoutAndRestoresTheInitialChoice()
    {
        var initial = new GalleryPreferences(FluentThemeVariant.Dark, GalleryMaterial.MicaAlt, TopNavigation: true);
        var saved = new List<GalleryPreferences>();
        using var fixture = new Harness(initial, saved.Add);
        var combo = fixture.ByLabel("导航方式");
        Assert.Contains("顶部", combo.TextContent);
        fixture.Click(combo);
        fixture.Click(fixture.ByOption("左侧"));
        var left = Assert.Single(saved);
        Assert.Equal(initial with { TopNavigation = false }, left);
        Assert.Contains("左侧", fixture.ByLabel("导航方式").TextContent);

        fixture.Click(fixture.ByLabel("导航方式"));
        fixture.Click(fixture.ByOption("顶部"));
        Assert.Equal(initial, saved.Last());
        Assert.Contains("顶部", fixture.ByLabel("导航方式").TextContent);
    }

    [Fact]
    public void TopNavigationReusesOneIndicatorWhenChangingRoutes()
    {
        using var fixture = new Harness(GalleryPreferences.Default with { TopNavigation = true });
        var marker = fixture.ByClass("gal-top-mark");
        Assert.Equal("true", marker.GetAttribute("aria-hidden"));

        var home = fixture.ByLabel("\u4e3b\u9875", "gal-top-entry");
        fixture.Click(home);
        Assert.Same(marker, fixture.ByClass("gal-top-mark"));
        Assert.Equal("page", home.GetAttribute("aria-current"));

        var all = fixture.ByLabel("\u6240\u6709\u63a7\u4ef6", "gal-top-entry");
        fixture.Click(all);
        Assert.Same(marker, fixture.ByClass("gal-top-mark"));
        Assert.Equal("page", all.GetAttribute("aria-current"));
        Assert.NotEqual("page", home.GetAttribute("aria-current"));
    }

    [Fact]
    public void DesktopPreferencesKeepLegacyValuesAndRoundTripTopNavigation()
    {
        var path = Path.Combine(Path.GetTempPath(), $"awa-gallery-navigation-{Guid.NewGuid():N}.txt");
        try
        {
            File.WriteAllLines(path, ["Dark", "Acrylic"]);
            var legacy = new GalleryPreferences(FluentThemeVariant.Dark, GalleryMaterial.Acrylic);
            Assert.Equal(legacy, GalleryPreferencesStore.Read(path));
            var top = legacy with { TopNavigation = true };
            GalleryPreferencesStore.Save(path, top);
            Assert.Equal(top, GalleryPreferencesStore.Read(path));
            File.WriteAllLines(path, ["Dark", "Acrylic", "Unrecognized"]);
            Assert.Equal(legacy, GalleryPreferencesStore.Read(path));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task AboutExposesVersionCopiesCloneCommandAndRoutesOnlyToValidLinks()
    {
        using var fixture = new Harness(GalleryPreferences.Default);
        Assert.Matches(@"^\d+\.\d+\.\d+", fixture.ByClass("gal-settings-version").TextContent);
        fixture.Click(fixture.ByLabel("关于 AwA.FluentUI Gallery", "af-expand-toggle"));
        fixture.Click(fixture.ByLabel("复制 Git 命令", "af-settings-hit"));
        var clipboard = fixture.Host.Root.Input.Clipboard;
        Assert.NotNull(clipboard);
        Assert.Equal("git clone https://github.com/luolangaga/AwA.FluentUI.git", await clipboard!.GetTextAsync());

        var issue = fixture.Find(e => e.GetAttribute("role") == "link" && e.TextContent == "打开 GitHub Issues");
        fixture.Click(issue);
        var launcher = Assert.IsType<HeadlessLauncher>(fixture.Host.Root.Platform.Launcher);
        Assert.Equal(new Uri("https://github.com/luolangaga/AwA.FluentUI/issues"), Assert.Single(launcher.LaunchUriCalls));
    }

    [Fact]
    public void UnsupportedControlSoundIsClearlyDisabledAndTheExplanationCanExpand()
    {
        using var fixture = new Harness(GalleryPreferences.Default);
        var toggle = fixture.ByLabel("控件声音反馈");
        Assert.True(toggle.IsDisabled);
        Assert.Equal("false", toggle.GetAttribute("aria-checked"));
        fixture.Click(fixture.ByLabel("声音", "af-expand-toggle"));
        Assert.NotNull(fixture.Find(e => e.TextContent == "此功能需要控件声音支持。"));
    }

    sealed class Harness : IDisposable
    {
        public UIHost Host { get; }

        public Harness(GalleryPreferences initial, Action<GalleryPreferences>? save = null)
        {
            var platform = new HeadlessPlatform();
            var window = platform.CreateWindow(new WindowOptions { Size = new Size(1280, 980) });
            Host = new UIHost(window, new SoftwareRenderBackend(),
                new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
            Host.UseFluentUI();
            Host.Pipeline.SetPrefersReducedMotion(true);
            var view = new GalleryView();
            view.ConfigureSettings(initial, _ => true, save);
            view.OpenSettingsForParityCapture();
            Host.Mount(view);
            for (int i = 0; i < 4; i++) Host.RunFrame();
        }

        public Element ByLabel(string label, string? className = null) => Find(e => e.GetAttribute("aria-label") == label
            && (className is null || e.ClassName.Split(' ').Contains(className)));
        public Element ByOption(string text) => Find(e => e.GetAttribute("role") == "option" && e.TextContent == text);
        public Element ByClass(string name) => Find(e => e.ClassName.Split(' ').Contains(name));
        public Element Find(Func<Element, bool> match)
        {
            var result = Recurse(Host.Root.RootElement);
            Assert.NotNull(result);
            return result!;
            Element? Recurse(Element node)
            {
                if (match(node)) return node;
                foreach (var child in node.Children)
                    if (Recurse(child) is { } found) return found;
                return null;
            }
        }

        public void Click(Element element)
        {
            Host.Root.Input.Click(element);
            for (int i = 0; i < 4; i++) Host.RunFrame();
        }

        public void Dispose()
        {
            Host.Root.Unmount();
            Host.Dispose();
        }
    }
}
