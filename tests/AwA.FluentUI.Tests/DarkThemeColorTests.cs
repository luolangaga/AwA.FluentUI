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
/// Dark-theme colour parity: the darker palette must resolve from the same tokens, so a light-only
/// stylesheet or a hard-coded brush shows up as a failing sample instead of a visual surprise.
/// </summary>
public sealed class DarkThemeColorTests
{
    sealed class Surface(UIHost host) : IDisposable
    {
        public UIHost Host { get; } = host;
        public void Dispose() { Host.Root.Unmount(); Host.Dispose(); }

        public Color At(Element element, double fractionX = .5, double fractionY = .5)
        {
            var box = element.GetBoundingRect();
            using var snapshot = Host.CaptureSnapshot() ?? throw new InvalidOperationException("no snapshot");
            var x = (int)Math.Round(box.X + box.Width * fractionX);
            var y = (int)Math.Round(box.Y + box.Height * fractionY);
            var row = snapshot.GetRow(y);
            var index = x * 4;
            return snapshot.Format == PixelFormat.Bgra8888
                ? Color.FromRgb(row[index + 2], row[index + 1], row[index])
                : Color.FromRgb(row[index], row[index + 1], row[index + 2]);
        }

        public int Count(Element element, string expected, int tolerance = 8)
        {
            var (r, g, b) = Parse(expected);
            var box = element.GetBoundingRect();
            using var snapshot = Host.CaptureSnapshot() ?? throw new InvalidOperationException("no snapshot");
            var hits = 0;
            for (var y = (int)box.Y; y < (int)(box.Y + box.Height); y++)
                for (var x = (int)box.X; x < (int)(box.X + box.Width); x++)
                {
                    var row = snapshot.GetRow(y);
                    var index = x * 4;
                    var pixel = snapshot.Format == PixelFormat.Bgra8888
                        ? Color.FromRgb(row[index + 2], row[index + 1], row[index])
                        : Color.FromRgb(row[index], row[index + 1], row[index + 2]);
                    if (Math.Abs(ToByte(pixel.R) - r) <= tolerance &&
                        Math.Abs(ToByte(pixel.G) - g) <= tolerance &&
                        Math.Abs(ToByte(pixel.B) - b) <= tolerance) hits++;
                }
            return hits;
        }
    }

    static (Surface Surface, Element Control) Mount(Node content, FluentThemeVariant variant)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(420, 260) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        FluentTheme.SetVariant(host.Root, variant);
        host.Mount(new Div { Class = "sample", Children = [content] });
        host.RunFrame();
        return (new Surface(host), host.Root.RootElement.Children[0].Children[0]);
    }

    static byte ToByte(float value) => (byte)Math.Clamp((int)Math.Round(value * 255), 0, 255);
    static string Hex(Color color) => $"#{ToByte(color.R):X2}{ToByte(color.G):X2}{ToByte(color.B):X2}";
    static (int R, int G, int B) Parse(string hex) => (
        Convert.ToInt32(hex.Substring(1, 2), 16),
        Convert.ToInt32(hex.Substring(3, 2), 16),
        Convert.ToInt32(hex.Substring(5, 2), 16));

    [Fact]
    public void LightAndDarkSurfacesDiffer()
    {
        string SurfaceColour(FluentThemeVariant variant)
        {
            var (surface, _) = Mount(new Text("内容"), variant);
            using (surface) return Hex(surface.Host.Root.RootElement.Children[0].GetBoundingClientRect().Width > 0
                ? surface.At(surface.Host.Root.RootElement.Children[0], .02, .98)
                : default);
        }

        var light = SurfaceColour(FluentThemeVariant.Light);
        var dark = SurfaceColour(FluentThemeVariant.Dark);
        Assert.NotEqual(light, dark);
    }

    [Fact]
    public void DarkAccentButtonUsesTheDarkAccent()
    {
        var (surface, control) = Mount(new Button("保存") { IsAccent = true }, FluentThemeVariant.Dark);
        using (surface)
        {
            // AwAUI's dark Fluent palette uses #60cdff for the accent fill.
            Assert.Equal("#60CDFF", Hex(surface.At(control, .1, .5)));
        }
    }

    [Fact]
    public void DarkProgressAndSwitchFollowTheDarkAccent()
    {
        var (barSurface, _) = Mount(new ProgressBar { Value = 50, Style = "width:200px" }, FluentThemeVariant.Dark);
        using (barSurface)
        {
            var fill = Find(barSurface.Host.Root.RootElement, "af-progress-fill")!;
            Assert.Equal("#60CDFF", Hex(barSurface.At(fill, .2, .5)));
        }

        var (switchSurface, _) = Mount(new ToggleSwitch { DefaultIsOn = true }, FluentThemeVariant.Dark);
        using (switchSurface)
        {
            var track = Find(switchSurface.Host.Root.RootElement, "fw-input-switch")!.Children[0];
            Assert.Equal("#60CDFF", Hex(switchSurface.At(track, .2, .5)));
        }
    }

    [Fact]
    public void DarkTextIsReadableOnDarkSurfaces()
    {
        var (surface, control) = Mount(new Text("Fluent") { Style = "font-size:24px" }, FluentThemeVariant.Dark);
        using (surface)
        {
            var box = control.GetBoundingRect();
            var bright = 0;
            for (var y = (int)box.Y; y < (int)(box.Y + box.Height); y++)
                for (var x = (int)box.X; x < (int)(box.X + box.Width); x++)
                {
                    var pixel = surface.At(control, (x - box.X) / Math.Max(1, box.Width), (y - box.Y) / Math.Max(1, box.Height));
                    if (ToByte(pixel.R) > 200 && ToByte(pixel.G) > 200 && ToByte(pixel.B) > 200) bright++;
                }
            Assert.True(bright > 20, $"only {bright} bright text pixels on the dark theme");
        }
    }

    static Element? Find(Element element, string name)
    {
        if (element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(name)) return element;
        foreach (var child in element.Children)
            if (Find(child, name) is { } found) return found;
        return null;
    }
}
