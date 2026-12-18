using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class SwipeControlInteractionTests
{
    [Theory]
    [InlineData(SwipeSide.Left, PointerType.Mouse, 1, 0)]
    [InlineData(SwipeSide.Right, PointerType.Touch, -1, 0)]
    [InlineData(SwipeSide.Top, PointerType.Mouse, 0, 1)]
    [InlineData(SwipeSide.Bottom, PointerType.Touch, 0, -1)]
    public void OnlyRecognizedMovementClaimsPointerAndReleaseUsesActualCoordinates(
        SwipeSide side, PointerType device, int x, int y)
    {
        var changes = new List<SwipeSide>();
        var swipe = Create(side, new SwipeItem("Action", () => { }));
        swipe.OpenSideChanged = changes.Add;
        using var f = new Fixture(swipe);
        Point from = f.At("fl-swipe-face");
        Point Move(int amount) => new(from.X + x * amount, from.Y + y * amount);
        int builds = swipe.BuildCount;
        f.Send(RawPointerEventType.Down, from, device);
        Assert.False(f.Find("fl-swipe-face").HasPointerCapture(1));
        f.Send(RawPointerEventType.Move, Move(2), device);
        Assert.Equal(0d, f.Offset(f.At("fl-swipe-face"), from), .01);
        f.Send(RawPointerEventType.Move, Move(65), device);
        Assert.True(f.Find("fl-swipe-face").HasPointerCapture(1));
        Assert.Equal(65d, f.Offset(f.At("fl-swipe-face"), from), .01);
        Assert.Equal(builds, swipe.BuildCount);
        Assert.Empty(changes);
        f.Send(RawPointerEventType.Up, Move(10), device);
        Assert.Empty(changes);
        Assert.Equal(0d, f.Offset(f.At("fl-swipe-face"), from), .01);

        f.Send(RawPointerEventType.Down, from, device);
        f.Send(RawPointerEventType.Move, Move(12), device);
        f.Send(RawPointerEventType.Up, Move(65), device);
        Assert.Equal(side, Assert.Single(changes));
        Assert.Equal(side, swipe.OpenSide);
        Assert.Equal(80d, f.Offset(f.At("fl-swipe-face"), from), .01);
    }

    [Fact]
    public void UnconfiguredAndOrthogonalMovementNeverCapturesAndCancelRestoresOpenSide()
    {
        var changes = new List<SwipeSide>();
        var swipe = Create(SwipeSide.Left, new SwipeItem("Action", () => { }));
        swipe.OpenSideChanged = changes.Add;
        using var f = new Fixture(swipe);
        Point from = f.At("fl-swipe-face");
        f.Send(RawPointerEventType.Down, from);
        f.Send(RawPointerEventType.Move, new Point(from.X - 50, from.Y));
        Assert.False(f.Find("fl-swipe-face").HasPointerCapture(1));
        f.Send(RawPointerEventType.Up, f.At("outside"));
        Assert.False(f.Find("fl-swipe-face").HasPointerCapture(1));
        Assert.Empty(changes);

        swipe.Open(SwipeSide.Left);
        f.Run();
        var opened = f.At("fl-swipe-face");
        Assert.Equal(80d, f.Offset(opened, from), .01);
        f.Send(RawPointerEventType.Down, opened);
        f.Send(RawPointerEventType.Move, new Point(opened.X, opened.Y + 50));
        Assert.False(f.Find("fl-swipe-face").HasPointerCapture(1));
        f.Send(RawPointerEventType.Up, f.At("outside"));
        Assert.False(f.Find("fl-swipe-face").HasPointerCapture(1));
        Assert.Equal(80d, f.Offset(f.At("fl-swipe-face"), from), .01);

        f.Send(RawPointerEventType.Down, opened);
        f.Send(RawPointerEventType.Move, new Point(opened.X - 55, opened.Y));
        Assert.Equal(25d, f.Offset(f.At("fl-swipe-face"), from), .01);
        f.Send(RawPointerEventType.Cancel, new Point(opened.X - 55, opened.Y));
        Assert.Equal(SwipeSide.Left, Assert.Single(changes));
        Assert.Equal(80d, f.Offset(f.At("fl-swipe-face"), from), .01);
        swipe.Close();
        f.Run();
        Assert.Equal(new[] { SwipeSide.Left, SwipeSide.None }, changes);
    }

    [Fact]
    public void ASecondTouchDoesNotStealTheArmedFirstContact()
    {
        var swipe = Create(SwipeSide.Right, new SwipeItem("Action", () => { }));
        using var f = new Fixture(swipe);
        var origin = f.At("fl-swipe-face");
        var other = new Point(origin.X, origin.Y + 35);
        var face = f.Find("fl-swipe-face");
        f.Send(RawPointerEventType.Down, origin, PointerType.Touch, pointer: 1);
        f.Send(RawPointerEventType.Down, other, PointerType.Touch, pointer: 2);
        f.Send(RawPointerEventType.Move, new Point(other.X - 70, other.Y), PointerType.Touch, pointer: 2);
        Assert.False(face.HasPointerCapture(2));
        f.Send(RawPointerEventType.Up, other, PointerType.Touch, pointer: 2);
        Assert.Equal(SwipeSide.None, swipe.OpenSide);

        var end = new Point(origin.X - 70, origin.Y);
        f.Send(RawPointerEventType.Move, end, PointerType.Touch, pointer: 1);
        Assert.True(face.HasPointerCapture(1));
        f.Send(RawPointerEventType.Up, end, PointerType.Touch, pointer: 1);
        Assert.Equal(SwipeSide.Right, swipe.OpenSide);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExecuteInvokesOnlyAfterThresholdOnReleaseAndOnlyOnce(bool stayOpen)
    {
        int invoked = 0, bubbledClicks = 0;
        var swipe = Create(SwipeSide.Right, new SwipeItem("Action", () => invoked++, RemainOpen: stayOpen));
        ((Div)swipe.Content!).OnClick = _ => bubbledClicks++;
        swipe.Mode = SwipeMode.Execute;
        using var f = new Fixture(swipe);
        Point from = f.At("fl-swipe-face");
        Point Move(int amount) => new(from.X - amount, from.Y);
        f.Send(RawPointerEventType.Down, from);
        f.Send(RawPointerEventType.Move, Move(75));
        f.Send(RawPointerEventType.Up, Move(60));
        Assert.Equal(0, invoked);
        f.Send(RawPointerEventType.Down, from);
        f.Send(RawPointerEventType.Move, Move(75));
        f.Send(RawPointerEventType.Cancel, Move(75));
        Assert.Equal(0, invoked);
        f.Send(RawPointerEventType.Down, from);
        f.Send(RawPointerEventType.Move, Move(20));
        Assert.Equal(0, invoked);
        f.Send(RawPointerEventType.Up, Move(75));
        Assert.Equal(1, invoked);
        Assert.Equal(0, bubbledClicks);
        Assert.Equal(stayOpen ? SwipeSide.Right : SwipeSide.None, swipe.OpenSide);
        if (stayOpen)
        {
            Point opened = f.At("fl-swipe-face");
            f.Send(RawPointerEventType.Down, opened);
            f.Send(RawPointerEventType.Move, new Point(opened.X + 10, opened.Y));
            f.Send(RawPointerEventType.Up, opened);
            Assert.Equal(1, invoked);
            Assert.Equal(SwipeSide.Right, swipe.OpenSide);
        }
    }

    [Fact]
    public void ButtonsEditorsAndNativeScrollableContentKeepTheirInputs()
    {
        int clicks = 0;
        var swipe = Create(SwipeSide.Bottom, new SwipeItem("Action", () => { }));
        swipe.Content = new Div
        {
            Style = "height:320px;",
            Children =
            [
                new AwAUI.UI.Button { Class = "child-button", Style = "width:140px;height:45px;", Children = ["Click"], OnClick = _ => clicks++ },
                new AwAUI.UI.Input { Class = "child-editor", Style = "display:block;width:150px;height:38px;", Value = "ABCD" },
                new Div
                {
                    Class = "child-scroll",
                    Style = "width:170px;height:140px;overflow-y:scroll;",
                    Children = [new Div { Style = "height:330px", Children = [new AwAUI.UI.Text("Scrollable")] }],
                },
            ],
        };
        using var f = new Fixture(swipe);
        var button = f.At("child-button");
        f.Send(RawPointerEventType.Down, button);
        f.Send(RawPointerEventType.Up, button);
        Assert.Equal(1, clicks);

        var input = Assert.IsType<InputElement>(f.Find("child-editor"));
        Assert.True(input.Focus());
        f.Key(PhysicalKey.End, "End");
        int caret = input.SelectionStart;
        Assert.True(caret > 0);
        f.Key(PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(caret - 1, input.SelectionStart);
        f.Key(PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(SwipeSide.None, swipe.OpenSide);

        var scroll = f.Find("child-scroll");
        var before = scroll.ScrollController.OffsetY;
        var pt = new Point(scroll.GetBoundingRect().Center.X, scroll.GetBoundingRect().Bottom - 20);
        f.Send(RawPointerEventType.Down, pt, PointerType.Touch);
        f.Send(RawPointerEventType.Move, new Point(pt.X, pt.Y - 20), PointerType.Touch);
        f.Send(RawPointerEventType.Move, new Point(pt.X, pt.Y - 80), PointerType.Touch);
        f.Send(RawPointerEventType.Up, new Point(pt.X, pt.Y - 80), PointerType.Touch);
        Assert.True(scroll.ScrollController.OffsetY > before);
        Assert.Equal(SwipeSide.None, swipe.OpenSide);

        Assert.True(f.Find("fl-swipe").Focus());
        f.Key(PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(SwipeSide.Bottom, swipe.OpenSide);
        Assert.True(input.Focus());
        f.Key(PhysicalKey.Escape, "Escape");
        Assert.Equal(SwipeSide.Bottom, swipe.OpenSide);
        Assert.True(f.Find("fl-swipe").Focus());
        f.Key(PhysicalKey.Escape, "Escape");
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
    }

    [Theory]
    [InlineData(SwipeSide.Left, PointerType.Mouse, 1, 0, "#D01242")]
    [InlineData(SwipeSide.Right, PointerType.Touch, -1, 0, "#214ACD")]
    [InlineData(SwipeSide.Top, PointerType.Mouse, 0, 1, "#219B40")]
    [InlineData(SwipeSide.Bottom, PointerType.Touch, 0, -1, "#D68108")]
    public void ActionPaintAppearsInFirstDragFrameButCannotBeUsedUntilCommit(
        SwipeSide side, PointerType device, int x, int y, string accent)
    {
        var invoked = new List<SwipeSide>();
        var swipe = FourColoredTrays(invoked);
        using var f = new Fixture(swipe);
        var from = f.At("fl-swipe-face");
        var frame = f.Find("fl-swipe").GetBoundingClientRect();
        Point Offset(int dip) => new(from.X + x * dip, from.Y + y * dip);
        Point NearEdge(int depth) => new(
            x switch { > 0 => frame.Left + depth, < 0 => frame.Right - depth, _ => frame.Center.X + 30 },
            y switch { > 0 => frame.Top + depth, < 0 => frame.Bottom - depth, _ => frame.Center.Y + 30 });
        var revealed = NearEdge(10);
        var covered = NearEdge(55);
        var baseline = f.Pixel(revealed);
        int initialBuilds = swipe.BuildCount;
        var retained = f.Action(side);
        void AssertUnavailable(SwipeSide target)
        {
            var action = f.Action(target);
            Assert.True(action.IsInert);
            Assert.False(action.IsFocusable);
            Assert.Empty(f.ActionPeers(target));
        }
        foreach (var target in new[] { SwipeSide.Left, SwipeSide.Right, SwipeSide.Top, SwipeSide.Bottom })
        {
            AssertUnavailable(target);
            Assert.False(f.Action(target).IsRendered);
        }
        Assert.NotEqual(accent, baseline);

        f.Send(RawPointerEventType.Down, from, device);
        Assert.Equal(baseline, f.Pixel(revealed));
        f.Send(RawPointerEventType.Move, Offset(20), device);
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
        Assert.Equal(accent, f.Pixel(revealed));
        Assert.NotEqual(accent, f.Pixel(covered));
        Assert.True(retained.IsRendered);
        AssertUnavailable(side);
        Assert.False(f.HitsAction(revealed, retained));
        foreach (var target in new[] { SwipeSide.Left, SwipeSide.Right, SwipeSide.Top, SwipeSide.Bottom }.Where(t => t != side))
        {
            Assert.False(f.Action(target).IsRendered);
            AssertUnavailable(target);
        }

        foreach (int amount in new[] { 25, 28, 31, 36, 40 })
        {
            f.Send(RawPointerEventType.Move, Offset(amount), device);
            Assert.Equal(accent, f.Pixel(revealed));
            Assert.NotEqual(accent, f.Pixel(covered));
            Assert.Same(retained, f.Action(side));
        }
        Assert.Equal(initialBuilds, swipe.BuildCount);
        Assert.Empty(invoked);

        f.Send(RawPointerEventType.Up, Offset(45), device);
        Assert.Equal(side, swipe.OpenSide);
        Assert.Equal(accent, f.Pixel(covered));
        Assert.Same(retained, f.Action(side));
        Assert.True(retained.IsFocusable);
        Assert.Single(f.ActionPeers(side));
        Assert.True(f.HitsAction(revealed, retained), f.HitDetails(revealed, retained));
        f.Send(RawPointerEventType.Down, revealed);
        f.Send(RawPointerEventType.Up, revealed);
        Assert.Equal(side, Assert.Single(invoked));
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
        Assert.Equal(baseline, f.Pixel(revealed));
        AssertUnavailable(side);
    }

    [Fact]
    public void DragReversalSwapsVisibleTraysNoRebuildAndCancelledOrDisabledInputPaintsNone()
    {
        var invoked = new List<SwipeSide>();
        var swipe = FourColoredTrays(invoked);
        using var f = new Fixture(swipe);
        var frame = f.Find("fl-swipe").GetBoundingClientRect();
        var from = f.At("fl-swipe-face");
        var left = new Point(frame.Left + 10, frame.Center.Y + 30);
        var right = new Point(frame.Right - 10, frame.Center.Y + 30);
        string beforeLeft = f.Pixel(left), beforeRight = f.Pixel(right);
        int builds = swipe.BuildCount;
        f.Send(RawPointerEventType.Down, from);
        f.Send(RawPointerEventType.Move, new Point(from.X + 30, from.Y));
        Assert.Equal("#D01242", f.Pixel(left));
        Assert.Equal(beforeRight, f.Pixel(right));
        f.Send(RawPointerEventType.Move, new Point(from.X - 30, from.Y));
        Assert.Equal(beforeLeft, f.Pixel(left));
        Assert.Equal("#214ACD", f.Pixel(right));
        Assert.False(f.Action(SwipeSide.Left).IsRendered);
        Assert.True(f.Action(SwipeSide.Right).IsRendered);
        Assert.Equal(builds, swipe.BuildCount);
        f.Send(RawPointerEventType.Cancel, new Point(from.X - 30, from.Y));
        Assert.Equal(beforeRight, f.Pixel(right));
        Assert.False(f.Action(SwipeSide.Right).IsRendered);

        swipe.IsEnabled = false;
        f.Send(RawPointerEventType.Down, from);
        f.Send(RawPointerEventType.Move, new Point(from.X - 70, from.Y));
        f.Send(RawPointerEventType.Up, new Point(from.X - 70, from.Y));
        Assert.Equal(beforeRight, f.Pixel(right));
        Assert.Empty(invoked);
        Assert.Empty(f.ActionPeers(SwipeSide.Right));
    }

    [Theory]
    [InlineData(SwipeSide.Left, SwipeSide.Right, -1, 0, false)]
    [InlineData(SwipeSide.Right, SwipeSide.Left, 1, 0, true)]
    [InlineData(SwipeSide.Top, SwipeSide.Bottom, 0, -1, true)]
    [InlineData(SwipeSide.Bottom, SwipeSide.Top, 0, 1, false)]
    public void ADragFromAnOpenTrayMustCloseBeforeAnotherGestureCanOpenTheOppositeSide(
        SwipeSide first, SwipeSide opposite, int x, int y, bool executeOpposite)
    {
        int invoked = 0;
        var changes = new List<SwipeSide>();
        var swipe = FourColoredTrays(new List<SwipeSide>());
        var oppositeAction = new SwipeItem(opposite + " action", () => invoked++, RemainOpen: true);
        var list = new SwipeItems { Mode = executeOpposite ? SwipeMode.Execute : SwipeMode.Reveal };
        list.Add(oppositeAction);
        switch (opposite)
        {
            case SwipeSide.Left: swipe.LeftItems = list; break;
            case SwipeSide.Right: swipe.RightItems = list; break;
            case SwipeSide.Top: swipe.TopItems = list; break;
            case SwipeSide.Bottom: swipe.BottomItems = list; break;
        }
        swipe.OpenSideChanged = changes.Add;
        using var f = new Fixture(swipe);
        var neutral = f.At("fl-swipe-face");
        swipe.Open(first);
        f.Run();
        var opened = f.At("fl-swipe-face");
        Point Shift(Point p, int distance) => new(p.X + x * distance, p.Y + y * distance);
        Assert.Equal(80d, f.Offset(opened, neutral), .01);

        f.Send(RawPointerEventType.Down, opened);
        f.Send(RawPointerEventType.Move, Shift(opened, 180));
        Assert.Equal(0d, f.Offset(f.At("fl-swipe-face"), neutral), .01);
        Assert.False(f.Action(opposite).IsRendered);
        Assert.Equal(first, swipe.OpenSide);
        f.Send(RawPointerEventType.Cancel, Shift(opened, 180));
        Assert.Equal(opened, f.At("fl-swipe-face"));
        Assert.Equal(first, Assert.Single(changes));
        Assert.Equal(0, invoked);

        f.Send(RawPointerEventType.Down, opened);
        f.Send(RawPointerEventType.Move, Shift(opened, 50));
        // The last native position is deliberately beyond the opposite opening threshold.
        f.Send(RawPointerEventType.Up, Shift(opened, 180));
        Assert.Equal(SwipeSide.None, swipe.OpenSide);
        Assert.Equal(new[] { first, SwipeSide.None }, changes);
        Assert.Equal(0, invoked);

        f.Send(RawPointerEventType.Down, neutral);
        f.Send(RawPointerEventType.Move, Shift(neutral, 75));
        f.Send(RawPointerEventType.Up, Shift(neutral, 75));
        Assert.Equal(opposite, swipe.OpenSide);
        Assert.Equal(new[] { first, SwipeSide.None, opposite }, changes);
        Assert.Equal(executeOpposite ? 1 : 0, invoked);
    }

    private static SwipeControl FourColoredTrays(ICollection<SwipeSide> invoked)
    {
        SwipeItem Action(SwipeSide side, string color) => new(side + " action", () => invoked.Add(side), color, "#fff");
        var swipe = Create(SwipeSide.Left, Action(SwipeSide.Left, "#D01242"));
        swipe.RightItems = [Action(SwipeSide.Right, "#214ACD")];
        swipe.TopItems = [Action(SwipeSide.Top, "#219B40")];
        swipe.BottomItems = [Action(SwipeSide.Bottom, "#D68108")];
        return swipe;
    }

    private static SwipeControl Create(SwipeSide side, SwipeItem item) => new()
    {
        Style = "width:400px;height:320px",
        Content = new Div { Style = "height:320px;", Children = [new AwAUI.UI.Text("Swipe")] },
        LeftItems = side == SwipeSide.Left ? [item] : [],
        RightItems = side == SwipeSide.Right ? [item] : [],
        TopItems = side == SwipeSide.Top ? [item] : [],
        BottomItems = side == SwipeSide.Bottom ? [item] : [],
    };


    [Theory]
    [InlineData(SwipeMode.Reveal, false, SwipeSide.None)]
    [InlineData(SwipeMode.Reveal, true, SwipeSide.None)]
    [InlineData(SwipeMode.Execute, true, SwipeSide.Left)]
    [InlineData(SwipeMode.Execute, false, SwipeSide.None)]
    public void OutsidePointerPressClosesWithoutConsumingAnOutsideButton(
        SwipeMode mode, bool sticky, SwipeSide next)
    {
        int actions = 0;
        int clicks = 0;
        var swipe = Create(SwipeSide.Left, new SwipeItem("Left action", () => actions++, RemainOpen: sticky));
        swipe.Mode = mode;
        using var f = new Fixture(swipe, () => clicks++);
        swipe.Open(SwipeSide.Left);
        f.Run();
        Assert.Single(f.ActionPeers(SwipeSide.Left));

        var at = f.At("outside");
        f.Send(RawPointerEventType.Down, at);
        Assert.Equal(next, swipe.OpenSide);
        f.Send(RawPointerEventType.Up, at);
        Assert.Equal(1, clicks);
        Assert.Equal(0, actions);
        Assert.Equal(next == SwipeSide.None ? 0 : 1, f.ActionPeers(SwipeSide.Left).Count);
    }



    [Fact]
    public void RevealDefaultsUseThemeBrushesAndCustomActionsRetainTheirPaint()
    {
        var swipe = new SwipeControl
        {
            Style = "width:360px;height:90px;--SwipeItemBackground:#CCDDEE;--SwipeItemForeground:#203040;--SwipeItemBackgroundPressed:#A0B0C0;",
            LeftItems = [
                new SwipeItem("Left action", () => { }),
                new SwipeItem("Custom", () => { }, "#488866", "#112233")
            ],
            Content = new Text("Swipe Right"),
        };
        using var f = new Fixture(swipe);
        swipe.Open(SwipeSide.Left);
        f.Run();
        var box = f.Find("fl-swipe").GetBoundingClientRect();
        var first = new Point(box.Left + 8, box.Top + 8);
        var second = new Point(box.Left + 88, box.Top + 8);
        Assert.Equal("#CCDDEE", f.Pixel(first));
        Assert.Equal("#488866", f.Pixel(second));
        var ink = f.Action(SwipeSide.Left).ComputedStyle!.Color;
        Assert.Equal(Color.FromRgb(0x20, 0x30, 0x40), ink.Value);
        f.Send(RawPointerEventType.Down, first);
        Assert.Equal("#A0B0C0", f.Pixel(first));
        Assert.Equal("#488866", f.Pixel(second));
    }


    [Theory]
    [InlineData(SwipeMode.Reveal, 16, 12, 2, 1)]
    [InlineData(SwipeMode.Execute, 20, 14, 4, 0)]
    public void TypedSwipeActionMeasuresAndPaintsAtItsModeSpecificSizes(
        SwipeMode mode, int fontGlyphSize, int labelSize, int gap, int verticalInset)
    {
        const string ink = "#CF106B";
        var swipe = Create(SwipeSide.Left, new SwipeItem("Left action", () => { }, "#DDEEFF", ink)
        {
            IconSource = new FontIconSource("\uE8FB")
        });
        swipe.Mode = mode;
        using var f = new Fixture(swipe);
        swipe.Open(SwipeSide.Left);
        f.Run();
        var button = f.Action(SwipeSide.Left);
        var content = Assert.Single(button.Children);
        var iconSlot = content.Children[0];
        var icon = Assert.Single(iconSlot.Children);
        var label = content.Children[1];
        var iconBounds = iconSlot.GetBoundingRect();
        var labelBounds = label.GetBoundingRect();

        Assert.Equal(80d, button.GetBoundingRect().Width, .01);
        Assert.Equal((double)fontGlyphSize, iconBounds.Height, .01);
        Assert.Equal((double)fontGlyphSize, iconBounds.Width, .01);
        Assert.Equal(fontGlyphSize, icon.ComputedStyle!.FontSize);
        Assert.Equal(labelSize, label.ComputedStyle!.FontSize);
        Assert.Equal((double)gap, labelBounds.Top - iconBounds.Bottom, .25);
        Assert.Equal((double)verticalInset, content.GetBoundingRect().Center.Y - button.GetBoundingRect().Center.Y, .5);
        Assert.Equal("true", iconSlot.GetAttribute("aria-hidden"));
        Assert.Single(f.ActionPeers(SwipeSide.Left));

        bool PaintsInk(Element e) => f.InkCount(e.GetBoundingRect()) > 0;
        Assert.True(PaintsInk(icon));
        Assert.True(PaintsInk(label));
        Assert.Equal(0, f.InkCount(new Rect(iconBounds.X, iconBounds.Bottom, iconBounds.Width, gap)));
    }

    [Fact]
    public void RevealDoesNotResizeExplicitCustomIconsAndLabelOnlyActionsHaveNoSpuriousSlot()
    {
        var swipe = Create(SwipeSide.Left, new SwipeItem("Left action", () => { }) { IconSource = new SizedSwipeIcon() });
        swipe.LeftItems = [swipe.LeftItems[0], new SwipeItem("Plain", () => { })];
        using var f = new Fixture(swipe);
        swipe.Open(SwipeSide.Left);
        f.Run();

        var iconSlot = f.Find("fl-swipe-icon");
        var custom = Assert.Single(iconSlot.Children);
        Assert.Equal(31d, custom.GetBoundingRect().Height, .01);
        Assert.Equal(31d, custom.GetBoundingRect().Width, .01);
        Assert.Equal("true", iconSlot.GetAttribute("aria-hidden"));
        var text = Assert.Single(f.ActionPeer("Plain").Element.Children);
        Assert.Equal(12f, text.ComputedStyle!.FontSize);
    }

    private sealed record SizedSwipeIcon : IconSource
    {
        public override IconElement Create() => new FontIcon("A") { Size = 31 };
    }

    private sealed class Fixture : IDisposable
    {
        private readonly UIHost _host;
        private int _step;


        public Fixture(SwipeControl swipe, Action? outsideClick = null)
        {
            var platform = new HeadlessPlatform();
            var window = platform.CreateWindow(new WindowOptions { Size = new Size(640, 520) });
            _host = new UIHost(window, new SoftwareRenderBackend(),
                new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
            _host.Pipeline.SetPrefersReducedMotion(true);
            _host.UseFluentUI();
            _host.Mount(new Div
            {
                Style = "padding:24px;",
                Children =
                [
                    swipe,
                    new AwAUI.UI.Button { Class = "outside", Style = "display:block;width:400px;height:100px;background:#444;", OnClick = _ => outsideClick?.Invoke() },
                ],
            });
            Run();
        }

        public Element Find(string cls) => Assert.Single(Walk(_host.Root.RootElement),
            e => e.ClassName.Split(' ').Contains(cls));
        public Element Action(SwipeSide side) => Assert.Single(Walk(_host.Root.RootElement),
            e => e.ClassName.Split(' ').Contains("fl-swipe-action") && e.GetAttribute("aria-label") == side + " action");
        public IReadOnlyList<AwAUI.UI.Accessibility.AccessibilityNode> ActionPeers(SwipeSide side) =>
            _host.Root.Accessibility.FindByName(side + " action").Where(node => node.Role == "button").ToArray();
        public AwAUI.UI.Accessibility.AccessibilityNode ActionPeer(string label) =>
            Assert.Single(_host.Root.Accessibility.FindByName(label), n => n.Role == "button");
        public int InkCount(Rect box)
        {
            using var image = _host.CaptureSnapshot() ?? throw new InvalidOperationException("No rendered frame");
            int count = 0;
            for (int y = (int)Math.Ceiling(box.Top); y < (int)Math.Floor(box.Bottom); y++)
            {
                var row = image.GetRow(y);
                for (int x = (int)Math.Ceiling(box.Left); x < (int)Math.Floor(box.Right); x++)
                {
                    int i = x * 4;
                    int red = row[i + (image.Format == AwAUI.Graphics.PixelFormat.Bgra8888 ? 2 : 0)];
                    int blue = row[i + (image.Format == AwAUI.Graphics.PixelFormat.Bgra8888 ? 0 : 2)];
                    if (red > 195 && row[i + 1] < 75 && blue > 80 && blue < 170) count++;
                }
            }
            return count;
        }

        public bool HitsAction(Point at, Element action)
        {
            for (var e = _host.Pipeline.HitTest(at); e is not null; e = e.Parent)
                if (ReferenceEquals(action, e)) return true;
            return false;
        }
        public string HitDetails(Point at, Element action)
        {
            var hit = _host.Pipeline.HitTest(at);
            return $"At {at}: {hit?.Tag}.{hit?.ClassName} vs {action.GetBoundingClientRect()}; button={action.ComputedStyle?.PointerEvents}, tray={action.Parent?.ComputedStyle?.PointerEvents}; no a11y exclusion: {!action.IsInert}.";
        }
        public string Pixel(Point at)
        {
            using var frame = _host.CaptureSnapshot() ?? throw new InvalidOperationException("No rendered frame");
            var row = frame.GetRow((int)at.Y);
            var start = (int)at.X * 4;
            return frame.Format == AwAUI.Graphics.PixelFormat.Bgra8888
                ? $"#{row[start + 2]:X2}{row[start + 1]:X2}{row[start]:X2}"
                : $"#{row[start]:X2}{row[start + 1]:X2}{row[start + 2]:X2}";
        }

        public Point At(string cls) => Find(cls).GetBoundingClientRect().Center;
        public double Offset(Point a, Point b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        public void Send(RawPointerEventType type, Point at, PointerType device = PointerType.Mouse, long pointer = 1)
        {
            var changed = type is RawPointerEventType.Down or RawPointerEventType.Up ? PointerButtons.Left : PointerButtons.None;
            var held = type is RawPointerEventType.Down or RawPointerEventType.Move ? PointerButtons.Left : PointerButtons.None;
            _host.Root.Input.DispatchPointer(new RawPointerEvent(type, device, pointer, at, changed, held,
                KeyModifiers.None, TimeSpan.FromMilliseconds(++_step * 16)));
            Run();
        }
        public void Key(PhysicalKey key, string name)
        {
            _host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, KeyModifiers.None, false, 0, TimeSpan.Zero, name));
            _host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, KeyModifiers.None, false, 0, TimeSpan.Zero, name));
            Run();
        }
        public void Run()
        {
            for (int frame = 0; frame < 4; frame++) _host.RunFrame();
        }
        private static IEnumerable<Element> Walk(Element element)
        {
            yield return element;
            foreach (var child in element.Children)
                foreach (var descendant in Walk(child))
                    yield return descendant;
        }
        public void Dispose()
        {
            _host.Root.Unmount();
            _host.Dispose();
        }
    }
}

