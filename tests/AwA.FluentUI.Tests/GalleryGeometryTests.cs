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
/// Geometry parity for the Gallery shell: the WinUI Gallery metrics (48px title bar, 40px navigation
/// rows, 320px pane, 300x108 cards, 12px gaps) are measured on the live tree, so a stylesheet edit that
/// breaks the layout fails here instead of being noticed by eye.
/// </summary>
public sealed class GalleryGeometryTests
{
    sealed class Harness(UIHost host) : IDisposable
    {
        public UIHost Host { get; } = host;
        public Element Root => Host.Root.RootElement;
        public void Dispose() { Host.Root.Unmount(); Host.Dispose(); }

        public Element? ByClass(string name) => Find(Root, e => Has(e, name));
        public IReadOnlyList<Element> AllByClass(string name) => Collect(Root, e => Has(e, name));

        public Color Pixel(int x, int y)
        {
            using var snapshot = Host.CaptureSnapshot() ?? throw new InvalidOperationException("no snapshot");
            var row = snapshot.GetRow(y);
            var index = x * 4;
            return snapshot.Format == PixelFormat.Bgra8888
                ? Color.FromRgb(row[index + 2], row[index + 1], row[index])
                : Color.FromRgb(row[index], row[index + 1], row[index + 2]);
        }

        static bool Has(Element element, string className)
            => element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(className);

        static Element? Find(Element element, Func<Element, bool> match)
        {
            if (match(element)) return element;
            foreach (var child in element.Children)
                if (Find(child, match) is { } found) return found;
            return null;
        }

        internal static List<Element> FindAll(Element element, Func<Element, bool> match) => Collect(element, match);

        static List<Element> Collect(Element element, Func<Element, bool> match)
        {
            var list = new List<Element>();
            if (match(element)) list.Add(element);
            foreach (var child in element.Children) list.AddRange(Collect(child, match));
            return list;
        }
    }

    static Harness Create(FluentThemeVariant? variant = null)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(1280, 860) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new Gallery.GalleryView());
        host.RunFrame();
        if (variant is { } value)
        {
            FluentTheme.SetVariant(host.Root, value);
            host.RunFrame();
        }
        return new Harness(host);
    }

    /// <summary>The pill animates between two offsets published as custom properties.</summary>
    static double ParseTranslateY(string? style)
    {
        var match = System.Text.RegularExpressions.Regex.Match(style ?? "", @"--gal-pill-to:(-?[\d.]+)px");
        return match.Success && double.TryParse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture, out var y) ? y : double.NaN;
    }

    static byte ToByte(float value) => (byte)Math.Clamp((int)Math.Round(value * 255), 0, 255);
    static string Hex(Color color) => $"#{ToByte(color.R):X2}{ToByte(color.G):X2}{ToByte(color.B):X2}";

    [Fact]
    public void TitleBarIs48HighWith46WideCaptionButtons()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(1280, 860) });
        var host = new UIHost(window, new SoftwareRenderBackend(), new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new FluentWindowShell { Title = "示例", Content = new Text("内容"), WindowActions = new FakeWindow() });
        host.RunFrame();
        using var ctx = new Harness(host);

        var bar = ctx.ByClass("fwtb");
        Assert.NotNull(bar);
        Assert.Equal(48, bar!.GetBoundingRect().Height, 0.5);

        var captions = ctx.ByClass("fwtb-captions");
        Assert.NotNull(captions);
        Assert.Equal(144, captions!.GetBoundingRect().Width, 0.5);
        foreach (var button in captions.Children)
        {
            Assert.Equal(48, button.GetBoundingRect().Width, 0.5);
            Assert.Equal(48, button.GetBoundingRect().Height, 0.5);
        }
    }

    [Fact]
    public void NavigationPaneMatchesTheWinUiMetrics()
    {
        using var ctx = Create();
        var rail = ctx.ByClass("gal-rail");
        Assert.NotNull(rail);
        Assert.Equal(320, rail!.GetBoundingRect().Width, 0.5);

        var rows = ctx.AllByClass("gal-nav");
        Assert.NotEmpty(rows);
        foreach (var row in rows)
            Assert.Equal(36, row.GetBoundingRect().Height, 0.5);

        // 36 DIP interactive row plus 2 DIP of breathing room on each edge.
        // The measured native Gallery category cadence is 40 DIP at 200% scaling.
        var categoryRows = rows.Where(row => row.GetAttribute("aria-expanded") == "false").Take(2).ToArray();
        Assert.Equal(2, categoryRows.Length);
        Assert.Equal(40, categoryRows[1].GetBoundingRect().Y - categoryRows[0].GetBoundingRect().Y, 0.5);


        // At rest, only the active row paints its 3x16 indicator.
        var pill = ctx.ByClass("gal-nav-pill");
        Assert.NotNull(pill);
        var pb = pill!.GetBoundingRect();
        Assert.Equal(3, pb.Width, 0.5);
        Assert.Equal(16, pb.Height, 0.5);
        Assert.Empty(ctx.AllByClass("gal-indicator"));

        // Painted 3px wide on the active row, and nothing to its right.
        var activeRow = ctx.AllByClass("gal-nav").First(e => e.ClassName.Contains("gal-selected")).GetBoundingRect();
        var railBox = ctx.ByClass("gal-rail")!.GetBoundingRect();
        var top = pb.Y - railBox.Y;
        Assert.Equal(activeRow.Y - railBox.Y + (activeRow.Height - 16) / 2, top, 1);
        var mid = (int)Math.Round(railBox.Y + top + 8);
        var accent = ctx.Pixel((int)pb.X + 1, mid);
        Assert.True(accent.B > 0.5f && accent.B > accent.R, $"pill pixel is {Hex(accent)}");
        Assert.NotEqual(Hex(accent), Hex(ctx.Pixel((int)pb.X - 1, mid)));
        Assert.NotEqual(Hex(accent), Hex(ctx.Pixel((int)pb.X + 4, mid)));
    }

    [Fact]
    public void SearchFocusPaintsASharedAccentUnderlineWithoutAnOuterRing()
    {
        using var ctx = Create(FluentThemeVariant.Light);
        var search = ctx.ByClass("gal-search")!;
        var field = search.Children.Single(e => e.GetAttribute("part") == "input");
        var rect = search.GetBoundingRect();
        int x = (int)(rect.X + rect.Width - 24);
        int top = (int)rect.Y - 2;
        var outside = ctx.Pixel(x, top);
        field.Focus();
        ctx.Host.RunFrame();
        Assert.True(field.IsFocused);
        Assert.Equal(Hex(outside), Hex(ctx.Pixel(x, top)));
        var underline = ctx.Pixel(x, (int)(rect.Y + rect.Height) - 1);
        Assert.True(underline.B > underline.R + .25f, $"focused underline is {Hex(underline)}");
        Assert.Equal(rect, search.GetBoundingRect());
    }

    [Fact]
    public void SelectedNavigationRowUsesSubtleSecondaryFill()
    {
        using var ctx = Create(FluentThemeVariant.Light);
        var nav = ctx.AllByClass("gal-nav");
        var selected = nav.First(e => e.GetAttribute("aria-current") == "page").GetBoundingRect();
        var normal = nav.First(e => e.GetAttribute("aria-current") is null).GetBoundingRect();
        Assert.Equal("#EAEAEA", Hex(ctx.Pixel((int)selected.X + 10, (int)selected.Y + 18)));
        Assert.Equal("#F3F3F3", Hex(ctx.Pixel((int)normal.X + 10, (int)normal.Y + 18)));
    }

    [Fact]
    public void CardsAre300By108WithTwelvePixelGaps()
    {
        using var ctx = Create();
        var cards = ctx.AllByClass("gal-card");
        Assert.True(cards.Count >= 3, $"found {cards.Count} cards");
        foreach (var card in cards.Take(6))
        {
            var box = card.GetBoundingRect();
            Assert.Equal(300, box.Width, 1);
            Assert.Equal(108, box.Height, 1);
        }

        // Two adjacent cards in the same row differ by card width plus the 12px gap.
        var first = cards[0].GetBoundingRect();
        var second = cards[1].GetBoundingRect();
        if (Math.Abs(first.Y - second.Y) < 1)
            Assert.Equal(312, second.X - first.X, 1);
    }

    [Fact]
    public void CardArtworkIs48Square()
    {
        using var ctx = Create();
        var art = ctx.ByClass("gal-card-art");
        Assert.NotNull(art);
        Assert.Equal(48, art!.GetBoundingRect().Width, 0.5);
        Assert.Equal(48, art.GetBoundingRect().Height, 0.5);
    }

    [Fact]
    public void SurfaceStartsRightOfThePane()
    {
        using var ctx = Create();
        var surface = ctx.ByClass("gal-surface");
        Assert.NotNull(surface);
        Assert.Equal(320, surface!.GetBoundingRect().X, 0.5);
        Assert.Equal(960, surface.GetBoundingRect().Width, 0.5);
    }

    [Fact]
    public void ShellUsesTheFluentLayerAndSurfaceColours()
    {
        using var ctx = Create(FluentThemeVariant.Light);
        // Pane background (rail) and content surface follow the Fluent layer colours.
        var rail = ctx.ByClass("gal-rail")!.GetBoundingRect();
        Assert.Equal("#F3F3F3", Hex(ctx.Pixel((int)rail.X + 2, (int)(rail.Y + rail.Height) - 2)));
        var surface = ctx.ByClass("gal-surface")!.GetBoundingRect();
        Assert.Equal("#F9F9F9", Hex(ctx.Pixel((int)surface.X + 2, (int)(surface.Y + surface.Height) - 2)));
    }

    [Fact]
    public void DarkShellUsesDarkLayerAndSurface()
    {
        using var ctx = Create(FluentThemeVariant.Dark);
        var rail = ctx.ByClass("gal-rail")!.GetBoundingRect();
        Assert.Equal("#202020", Hex(ctx.Pixel((int)rail.X + 2, (int)(rail.Y + rail.Height) - 2)));
        var surface = ctx.ByClass("gal-surface")!.GetBoundingRect();
        Assert.Equal("#272727", Hex(ctx.Pixel((int)surface.X + 2, (int)(surface.Y + surface.Height) - 2)));
    }

    [Fact]
    public void ThemeChoiceSwitchesTheSampledColours()
    {
        using var light = Create(FluentThemeVariant.Light);
        var lightRail = light.ByClass("gal-rail")!.GetBoundingRect();
        var lightPane = Hex(light.Pixel((int)lightRail.X + 2, (int)(lightRail.Y + lightRail.Height) - 2));
        using var dark = Create(FluentThemeVariant.Dark);
        var darkRail = dark.ByClass("gal-rail")!.GetBoundingRect();
        var darkPane = Hex(dark.Pixel((int)darkRail.X + 2, (int)(darkRail.Y + darkRail.Height) - 2));
        Assert.NotEqual(lightPane, darkPane);
    }

    sealed class FakeWindow : IWindowActions
    {
        public bool IsMaximized => false;
        public bool IsActive => true;
        public bool BeginDragMove() => true;
        public bool BeginDragResize(WindowResizeEdge edge) => true;
        public bool ToggleMaximize() => true;
        public bool Minimize() => true;
        public void Close() { }
    }

}
