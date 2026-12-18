using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class ToolTipPlacementTests
{
    [Theory]
    [InlineData(Side.Top, -22)]
    [InlineData(Side.Bottom, 22)]
    [InlineData(Side.Left, -31)]
    [InlineData(Side.Right, 31)]
    public void OffsetUsesOnlyThePlacementAxis(Side side, float expectedEdge)
    {
        var owner = new Ref<Element>();
        var surface = new Ref<Element>();
        using var host = Mount(new ToolTip
        {
            Children = [new Div { Ref = owner, Style = "width:96px;height:48px;" }],
            Ref = surface, Content = "Hint", IsOpen = true, Placement = new Placement(side),
            HorizontalOffset = 31, VerticalOffset = 22
        });
        var anchor = owner.Current!.GetBoundingClientRect();
        var tip = surface.Current!.GetBoundingClientRect();
        var distance = side switch
        {
            Side.Top => tip.Bottom - anchor.Y,
            Side.Bottom => tip.Y - anchor.Bottom,
            Side.Left => tip.Right - anchor.X,
            _ => tip.X - anchor.Right
        };
        float expected = expectedEdge;
        Assert.InRange(Math.Abs(distance - expected), 0, 1f);
        float cross = side is Side.Top or Side.Bottom ? tip.Center.X - anchor.Center.X : tip.Center.Y - anchor.Center.Y;
        Assert.InRange(Math.Abs(cross), 0, 1f);
    }

    [Fact]
    public void RelativeRectUsesExplicitTargetAndOwnerKeepsAccessibleDescription()
    {
        var owner = new Ref<Element>();
        var reference = new Ref<Element>();
        var surface = new Ref<Element>();
        var templatedContent = new Ref<Element>();
        using var host = Mount(new Div
        {
            Children =
            [
                new ToolTip
                {
                    Id = "scope-tip",
                    Children = [new AwAUI.UI.Button { Ref = owner, Style = "width:96px;height:48px;", Children = ["Owner"] }],
                    PlacementTarget = reference, PlacementRect = new Rect(5, 10, 60, 100), Ref = surface,
                    Content = "Hint", IsOpen = true, Placement = new Placement(Side.Bottom),
                    ContentTemplate = data => new Div { Ref = templatedContent, Children = [$"Templated {data}"] }
                },
                new Div { Ref = reference, Style = "position:absolute;left:500px;top:250px;width:160px;height:48px;" }
            ]
        });
        var anchor = reference.Current!.GetBoundingClientRect();
        var tip = surface.Current!.GetBoundingClientRect();
        Assert.InRange(Math.Abs(tip.Y - (anchor.Y + 116)), 0, 1f);
        Assert.InRange(Math.Abs(tip.Center.X - (anchor.X + 35)), 0, 1f);
        Assert.Equal("scope-tip", owner.Current!.GetAttribute("aria-describedby"));
        Assert.Null(reference.Current.GetAttribute("aria-describedby"));
        Assert.NotNull(templatedContent.Current);
    }


    [Fact]
    public void ExplicitZeroReplacesDefaultGapAndRectFollowsOwnerScale()
    {
        var tipSurface = new Ref<Element>();
        var owner = new Ref<Element>();
        using var host = Mount(new ToolTip
        {
            Children = [new Div
            {
                Ref = owner, Style = "width:96px;height:48px;transform-origin:0 0;transform:scale(1.5);"
            }],
            Ref = tipSurface, Content = "Hint", IsOpen = true,
            Placement = new Placement(Side.Bottom), PlacementRect = new Rect(10, 8, 40, 30),
            VerticalOffset = 0
        });
        var anchor = owner.Current!.GetBoundingClientRect();
        var tip = tipSurface.Current!.GetBoundingClientRect();
        Assert.InRange(Math.Abs(anchor.Width - 144), 0, 1f);
        Assert.InRange(Math.Abs(tip.Center.X - (anchor.X + 45)), 0, 1f);
        Assert.InRange(Math.Abs(tip.Y - (anchor.Y + 57)), 0, 1f);
    }


    [Theory]
    [InlineData(PointerType.Mouse, 800, 20)]
    [InlineData(PointerType.Touch, 400, 39)]
    public void PointerHintUsesTheInputPointAndInputSpecificGap(PointerType kind, int delay, int gap)
    {
        var clock = new ManualUIClock();
        var owner = new Ref<Element>();
        var surface = new Ref<Element>();
        using var host = Mount(new ToolTip
        {
            Children = [new Div { Ref = owner, Style = "width:120px;height:60px;" }],
            Ref = surface, Content = "Hint", Placement = new Placement(Side.Bottom)
        }, clock);
        var element = owner.Current!;
        var bounds = element.GetBoundingClientRect();
        var first = new Point(bounds.X + 13, bounds.Y + 8);
        var later = new Point(bounds.X + 29, bounds.Y + 17);
        var down = kind == PointerType.Touch;
        Move(first, down ? RawPointerEventType.Down : RawPointerEventType.Move);
        clock.Advance(TimeSpan.FromMilliseconds(delay - 1));
        Move(later, RawPointerEventType.Move);
        Assert.Null(surface.Current);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        for (int i = 0; i < 8; i++) host.RunFrame();
        var rect = surface.Current!.GetBoundingClientRect();
        var expected = down ? first : later;
        Assert.InRange(Math.Abs(rect.Center.X - expected.X), 0, 1f);
        Assert.InRange(Math.Abs(rect.Y - (expected.Y + gap)), 0, 1f);

        void Move(Point point, RawPointerEventType type)
        {
            var buttons = down ? PointerButtons.Left : PointerButtons.None;
            host.Root.Input.DispatchPointer(new RawPointerEvent(type, kind, 1, point,
                buttons, type == RawPointerEventType.Down ? buttons : PointerButtons.None, KeyModifiers.None, clock.Now), element);
            host.RunFrame();
        }
    }


    [Fact]
    public void KeyboardFocusChoosesOwnerBoxRatherThanStaleMousePosition()
    {
        var clock = new ManualUIClock();
        var owner = new Ref<Element>();
        var surface = new Ref<Element>();
        using var host = Mount(new ToolTip
        {
            Children = [new AwAUI.UI.Button { Ref = owner, Style = "width:120px;height:60px;", Children = ["Owner"] }],
            Ref = surface, Content = "Hint", Placement = new Placement(Side.Bottom)
        }, clock);
        var element = owner.Current!;
        var anchor = element.GetBoundingClientRect();
        var point = new Point(anchor.X + 11, anchor.Y + 11);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, point,
            PointerButtons.None, PointerButtons.None, KeyModifiers.None, clock.Now), element);
        host.RunFrame();
        Assert.True(host.Root.FocusManager.Focus(element, FocusOrigin.Keyboard));
        for (int i = 0; i < 8; i++) host.RunFrame();
        var rect = surface.Current!.GetBoundingClientRect();
        Assert.InRange(Math.Abs(rect.Center.X - anchor.Center.X), 0, 1f);
        Assert.InRange(Math.Abs(rect.Y - (anchor.Bottom + 12)), 0, 1f);
        clock.Advance(TimeSpan.FromMilliseconds(800));
        for (int i = 0; i < 4; i++) host.RunFrame();
        Assert.Equal(rect, surface.Current!.GetBoundingClientRect());
    }

    static UIHost Mount(Node child, ManualUIClock? clock = null)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(1000, 680) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        if (clock is not null) host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(true);
        host.UseFluentUI();
        host.Mount(new Div { Style = "padding:260px 0 0 420px;", Children = [child] });
        for (int i = 0; i < 8; i++) host.RunFrame();
        return host;
    }
}
