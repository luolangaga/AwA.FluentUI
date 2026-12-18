using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Css.Values;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class TeachingTipTailTests
{
    [Theory]
    [InlineData(Side.Top, "top", 20, 10)]
    [InlineData(Side.Bottom, "bottom", 20, 10)]
    [InlineData(Side.Left, "left", 10, 20)]
    [InlineData(Side.Right, "right", 10, 20)]
    public void TailUsesResolvedSideAndDoesNotInterceptInput(Side side, string sideName, int width, int height)
    {
        using var host = Mount(side, showTail: true);
        var surface = Find(host, "af-teaching");
        Assert.Equal(sideName, surface.GetAttribute("data-side"));
        var tail = Find(host, "af-teaching-tail");
        var fill = Find(host, "af-teaching-tail-fill");
        var rect = tail.GetBoundingRect();
        var card = surface.GetBoundingRect();
        Assert.Equal(width, (double)rect.Width, 1);
        Assert.Equal(height, (double)rect.Height, 1);
        Assert.Equal(CssBasicShapeKind.Polygon, tail.ComputedStyle!.ClipPath.ShapeKind);
        Assert.Equal(CssBasicShapeKind.Polygon, fill.ComputedStyle!.ClipPath.ShapeKind);
        Assert.Equal("true", tail.GetAttribute("aria-hidden"));

        if (side is Side.Top or Side.Bottom)
        {
            Assert.InRange(Math.Abs(rect.Center.X - card.Center.X), 0, 1.1f);
            Assert.True(side == Side.Top ? rect.Bottom > card.Bottom : rect.Y < card.Y);
        }
        else
        {
            Assert.InRange(Math.Abs(rect.Center.Y - card.Center.Y), 0, 1.1f);
            Assert.True(side == Side.Left ? rect.Right > card.Right : rect.X < card.X);
        }

        var hit = host.Pipeline.HitTest(rect.Center);
        Assert.NotSame(tail, hit);
        Assert.NotSame(fill, hit);
        Assert.NotSame(surface, hit);
    }

    [Fact]
    public void DisablingTailDoesNotMountEitherPaintLayer()
    {
        using var host = Mount(Side.Top, showTail: false);
        Assert.DoesNotContain(Descendants(host.Root.RootElement), e => HasClass(e, "af-teaching-tail"));
        Assert.DoesNotContain(Descendants(host.Root.RootElement), e => HasClass(e, "af-teaching-tail-fill"));
        Assert.NotNull(Find(host, "af-teaching"));
    }

    private static UIHost Mount(Side side, bool showTail)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(1100, 700) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.Pipeline.SetPrefersReducedMotion(true);
        host.UseFluentUI();
        host.Mount(new Div
        {
            Style = "padding:280px 0 0 480px;",
            Children = [new TeachingTip
            {
                Trigger = "Anchor",
                Title = "Help",
                Placement = new Placement(side),
                DefaultIsOpen = true,
                IsTailVisible = showTail,
                AllowFocusOnInteraction = false,
            }]
        });
        for (int frame = 0; frame < 6; frame++) host.RunFrame();
        return host;
    }

    private static Element Find(UIHost host, string name) =>
        Assert.Single(Descendants(host.Root.RootElement), e => e.IsRendered && HasClass(e, name));

    private static bool HasClass(Element element, string name) =>
        element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(name);

    private static IEnumerable<Element> Descendants(Element element)
    {
        yield return element;
        foreach (var child in element.Children)
            foreach (var descendant in Descendants(child))
                yield return descendant;
    }
}

