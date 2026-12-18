using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>
/// Paint-only animation guarantee from the AwAUI performance guide: continuous pointer motion must not
/// rebuild the component tree. A drag over the switch may rebuild when it starts and ends, nothing more.
/// </summary>
public sealed class PaintOnlyTests
{
    sealed class Harness(UIHost host) : IDisposable
    {
        public UIHost Host { get; } = host;
        public Element Root => Host.Root.RootElement;
        public void Dispose() { Host.Root.Unmount(); Host.Dispose(); }

        public Element? ByClass(string name) => Find(Root, e => Has(e, name));

        public void Pointer(RawPointerEventType type, Element target, Point position, PointerButtons buttons)
        {
            var raw = new RawPointerEvent(type, PointerType.Mouse, 1, position,
                type == RawPointerEventType.Move ? PointerButtons.None : PointerButtons.Left,
                buttons, KeyModifiers.None, TimeSpan.Zero);
            Host.Root.Input.DispatchPointer(raw, target);
            Host.RunFrame();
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
    }

    static Harness Create(Node content)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(400, 240) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new Div { Style = "padding:20px", Children = [content] });
        host.RunFrame();
        return new Harness(host);
    }

    [Fact]
    public void DraggingTheSwitchDoesNotRebuildPerPointerMove()
    {
        var toggle = new ToggleSwitch { Header = "开关" };
        using var ctx = Create(toggle);
        var track = ctx.ByClass("fw-input-switch");
        Assert.NotNull(track);
        Assert.Equal(1, toggle.BuildCount);

        var origin = track!.GetBoundingRect();
        var start = new Point(origin.X + 20, origin.Y + 20);
        ctx.Pointer(RawPointerEventType.Down, track, start, PointerButtons.Left);
        var afterDown = toggle.BuildCount;

        for (var i = 1; i <= 20; i++)
            ctx.Pointer(RawPointerEventType.Move, track, new Point(start.X + i, start.Y), PointerButtons.Left);
        var afterMoves = toggle.BuildCount;

        ctx.Pointer(RawPointerEventType.Up, track, new Point(start.X + 20, start.Y), PointerButtons.None);
        var afterUp = toggle.BuildCount;

        // A press alone must not rebuild (so a click keeps its transition); entering drag mode rebuilds once.
        Assert.Equal(1, afterDown);
        Assert.Equal(afterDown + 1, afterMoves);
        Assert.True(afterUp - afterMoves <= 1, "releasing the switch may rebuild once to drop the drag class");
    }

    [Fact]
    public void DraggingUpdatesTheThumbThroughAStyleOverride()
    {
        var toggle = new ToggleSwitch();
        using var ctx = Create(toggle);
        var track = ctx.ByClass("fw-input-switch")!;
        var origin = track.GetBoundingRect();
        var start = new Point(origin.X + 20, origin.Y + 20);

        ctx.Pointer(RawPointerEventType.Down, track, start, PointerButtons.Left);
        ctx.Pointer(RawPointerEventType.Move, track, new Point(start.X + 8, start.Y), PointerButtons.Left);

        var overrides = track.GetStyleOverride("--fw-switch-offset");
        Assert.NotNull(overrides);
        Assert.Contains("px", overrides);
        Assert.Contains("fw-switch-dragging", track.ClassName);
    }

    [Fact]
    public void RatingOnlyRebuildsWhenTheDiscreteValueChanges()
    {
        var rating = new Rating();
        using var ctx = Create(rating);
        var row = ctx.ByClass("fw-input-rating")!;
        var box = row.GetBoundingRect();
        var y = box.Y + box.Height / 2;
        // The first move establishes the preview (null -> 1), which is a legitimate rebuild.
        ctx.Pointer(RawPointerEventType.Move, row, new Point(box.X + 2, y), PointerButtons.None);
        var startBuilds = rating.BuildCount;

        // Moving inside the same star keeps the discrete value, so nothing may rebuild.
        for (var i = 1; i <= 8; i++)
            ctx.Pointer(RawPointerEventType.Move, row, new Point(box.X + 2 + i * 0.5f, y), PointerButtons.None);

        Assert.Equal(startBuilds, rating.BuildCount);
    }

    [Fact]
    public void SwipingDoesNotRebuildPerPointerMove()
    {
        var swipe = new SwipeControl
        {
            Style = "width:320px",
            RightItems = [new SwipeItem("删除", () => { }, "#c42b1c")],
            Content = new Text("向左滑动"),
        };
        using var ctx = Create(swipe);
        var face = ctx.ByClass("fl-swipe-face");
        Assert.NotNull(face);
        var builds = swipe.BuildCount;
        var box = face!.GetBoundingRect();
        var start = new Point(box.X + box.Width - 20, box.Y + box.Height / 2);

        ctx.Pointer(RawPointerEventType.Down, face, start, PointerButtons.Left);
        for (var i = 1; i <= 20; i++)
            ctx.Pointer(RawPointerEventType.Move, face, new Point(start.X - i * 3, start.Y), PointerButtons.Left);

        // Only the initial press and no per-move rebuilds; the face follows through a style override.
        Assert.Equal(builds, swipe.BuildCount);
        Assert.NotNull(face.GetStyleOverride("transform"));
    }

    [Fact]
    public void SliderRebuildsWhileDraggingSoTheThumbFollows()
    {
        var slider = new Slider { Header = "音量", DefaultValue = 40, Style = "width:240px" };
        using var ctx = Create(slider);
        var root = ctx.ByClass("fw-input-slider")!;
        var box = root.GetBoundingRect();
        var y = box.Y + box.Height / 2;
        var builds = slider.BuildCount;

        ctx.Pointer(RawPointerEventType.Down, root, new Point(box.X + 20, y), PointerButtons.Left);
        for (var i = 1; i <= 6; i++)
            ctx.Pointer(RawPointerEventType.Move, root, new Point(box.X + 20 + i * 18, y), PointerButtons.Left);

        // The AwAUI behaviour updates the thumb through a style override that the pipeline does not
        // repaint on a live element, so the slider deliberately rebuilds while dragged.
        Assert.True(slider.BuildCount > builds, "the slider did not rebuild while dragging");
    }

    [Fact]
    public void DraggingTheSliderChangesItsValue()
    {
        var values = new List<double>();
        var slider = new Slider { Header = "音量", DefaultValue = 40, ValueChanged = values.Add, Style = "width:240px" };
        using var ctx = Create(slider);
        var root = ctx.ByClass("fw-input-slider");
        Assert.NotNull(root);
        var box = root!.GetBoundingRect();
        var y = box.Y + box.Height / 2;
        ctx.Pointer(RawPointerEventType.Down, root, new Point(box.X + 20, y), PointerButtons.Left);
        for (var i = 1; i <= 10; i++)
            ctx.Pointer(RawPointerEventType.Move, root, new Point(box.X + 20 + i * 15, y), PointerButtons.Left);
        ctx.Pointer(RawPointerEventType.Up, root, new Point(box.X + 170, y), PointerButtons.None);
        Assert.NotEmpty(values);
        Assert.True(values[^1] > 40, $"last value {values[^1]:0.#} did not increase");
    }

    [Fact]
    public void SliderStillDragsAfterARebuild()
    {
        var values = new List<double>();
        var slider = new Slider { Header = "音量", DefaultValue = 40, ValueChanged = values.Add, Style = "width:240px" };
        using var ctx = Create(slider);

        // Force a rebuild the way a hover or layout change would.
        slider.Header = "音量 2";
        ctx.Host.RunFrame();

        var root = ctx.ByClass("fw-input-slider");
        Assert.NotNull(root);
        var box = root!.GetBoundingRect();
        var y = box.Y + box.Height / 2;
        ctx.Pointer(RawPointerEventType.Down, root, new Point(box.X + 20, y), PointerButtons.Left);
        for (var i = 1; i <= 10; i++)
            ctx.Pointer(RawPointerEventType.Move, root, new Point(box.X + 20 + i * 15, y), PointerButtons.Left);
        ctx.Pointer(RawPointerEventType.Up, root, new Point(box.X + 170, y), PointerButtons.None);
        Assert.NotEmpty(values);
        Assert.True(values[^1] > 40, $"last value {values[^1]:0.#} did not increase after the rebuild");
    }

    [Fact]
    public void DraggingTheSliderMovesTheThumbVisually()
    {
        var slider = new Slider { Header = "音量", DefaultValue = 20, Style = "width:240px" };
        using var ctx = Create(slider);
        var root = ctx.ByClass("fw-input-slider")!;
        var box = root.GetBoundingRect();
        var y = box.Y + box.Height / 2;

        double ThumbX() => ctx.ByClass("fw-slider-thumb")!.GetBoundingRect().X;
        var before = ThumbX();

        ctx.Pointer(RawPointerEventType.Down, root, new Point(box.X + 20, y), PointerButtons.Left);
        for (var i = 1; i <= 8; i++)
            ctx.Pointer(RawPointerEventType.Move, root, new Point(box.X + 20 + i * 18, y), PointerButtons.Left);
        ctx.Pointer(RawPointerEventType.Up, root, new Point(box.X + 164, y), PointerButtons.None);

        var after = ThumbX();
        Assert.True(after > before + 10, $"thumb did not move: {before:0.#} -> {after:0.#}");
    }
}