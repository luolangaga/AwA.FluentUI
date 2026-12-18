using AwA.FluentUI.Gallery;
using AwAUI;
using AwAUI.Headless;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Themes.Fluent;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class GalleryTests
{
    [Fact]
    public void UpstreamComponentsHavePublicTypesAndLiveExamples()
    {
        var upstream = File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory,"WinUIonWeb.txt"));
        var assembly = typeof(FluentControls).Assembly;
        Assert.Equal(132, upstream.Length);
        Assert.DoesNotContain(assembly.GetReferencedAssemblies(), a => a.Name!.Contains("WebView"));
        Assert.Distinct(GalleryCatalog.All.Select(e=>e.Name));
        foreach (var name in upstream)
        {
            Assert.True(assembly.GetType("AwA.FluentUI." + name)?.IsPublic, name);
            var example = Assert.Single(GalleryCatalog.All, e => e.Name == name);
            Assert.NotEmpty(example.Code);
            Assert.NotNull(example.Create());
        }
    }

    [Fact]
    public void EveryRegisteredUpstreamHelperHasANativeType()
    {
        var assembly = typeof(FluentControls).Assembly;
        var missing = new List<string>();
        foreach (var name in File.ReadAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "WinUIonWeb.extra.txt")))
        {
            if (string.IsNullOrWhiteSpace(name)) continue;
            var found = assembly.GetTypes().Any(t => t.IsPublic && t.Name == name)
                || typeof(AwAUI.Platform.Thickness).Name == name;
            if (!found) missing.Add(name);
        }
        Assert.True(missing.Count == 0, "Missing native types: " + string.Join(", ", missing));
    }

    [Fact]
    public void ShippedStylesheetsParseWithoutDiagnostics()
    {
        var assembly = typeof(FluentControls).Assembly;
        var sheets = assembly.GetManifestResourceNames().Where(n => n.EndsWith(".css", StringComparison.Ordinal)).ToArray();
        Assert.NotEmpty(sheets);
        foreach (var name in sheets)
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
            var sheet = AwAUI.Css.StyleSheet.Parse(reader.ReadToEnd(), name);
            Assert.NotNull(sheet);
        }
    }

    [Fact]
    public void AllOriginalVectorFramesParse()
    {
        foreach (var source in Enum.GetValues<AnimatedVisualSource>())
        {
            var clip = AnimatedVisual.Load(source);
            Assert.True(clip.Duration.TotalMilliseconds > 0);
            for (int frame = 0; frame <= clip.FrameCount; frame++)
                Assert.NotNull(clip.Frame((double)frame/clip.FrameCount));
        }
    }

    [Fact]
    public void PlayerPausesAndReleasesClockOnUnmount()
    {
        var clock = new ManualUIClock();
        var root = new UIRoot { Clock = clock };
        var player = new AnimatedVisualPlayer();
        root.Mount(player);
        clock.Advance(TimeSpan.FromSeconds(1));
        player.Pause();
        Assert.InRange(player.Progress, .15, .18);
        var position = player.Progress;
        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(position, player.Progress);
        player.Resume();
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(player.Progress > position);
        root.Unmount();
        Assert.Equal(0, clock.PendingCount);
    }

    [Fact]
    public void AllExamplesRenderWithNativeTheme()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(960, 620) });
        using var renderer = new SoftwareRenderBackend();
        var engine = new DefaultTextEngine(SystemFonts.CreateCollection());
        using var host = new UIHost(window, renderer, engine, platform.Dispatcher);
        host.UseFluentUI();
        int count = host.Pipeline.StyleEngine.StyleSheets.Count;
        host.UseFluentUI();
        Assert.Equal(count, host.Pipeline.StyleEngine.StyleSheets.Count);
        foreach (var entry in GalleryCatalog.All)
        {
            try
            {
                host.Mount(new Div { Class = "sample", Style = "padding:32px;background-color:var(--aw-bg);color:var(--aw-text)", Children = [entry.Create()] });
                host.RunFrame();
                Assert.NotEmpty(host.Root.RootElement.Children);
                SaveFrame(host,entry.Name);
                host.Root.Unmount();
            }
            catch (Exception error) { throw new InvalidOperationException($"Failed rendering {entry.Name}",error); }
        }
    }

    static void SaveFrame(UIHost host,string name)
    {
        if (Environment.GetEnvironmentVariable("FLUENT_SCREENSHOTS") is not { Length: > 0 } directory) return;
        Directory.CreateDirectory(directory);
        using var image = host.CaptureSnapshot();
        Assert.NotNull(image);
        PngCodec.Save(image,System.IO.Path.Combine(directory,name+".png"));
    }
}
