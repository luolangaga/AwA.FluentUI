using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class SemanticZoomInputTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void ParentShortcutIsConsumedOnlyWhenAViewCanActuallyChange(bool mayChange, bool hasOverview)
    {
        var changes = new List<bool>();
        var start = new List<bool>();
        using var fixture = new Fixture(new SemanticZoom
        {
            ZoomedInView = new Text("Detail"),
            ZoomedOutView = hasOverview ? new Text("Overview") : null,
            CanChangeViews = mayChange,
            IsZoomedOutChanged = changes.Add, ViewChangeStarted = start.Add,
        });
        fixture.ZoomOut();
        bool accepted = mayChange && hasOverview;
        Assert.Equal(accepted, fixture.ParentKeyWasConsumed);
        Assert.Equal(accepted ? new[] { true } : Array.Empty<bool>(), changes);
        Assert.Equal(changes, start);
        Assert.Contains(accepted ? "Overview" : "Detail", fixture.Root.TextContent);
        Assert.Contains("fl-semantic-no-motion", fixture.Root.ClassName);
        if (accepted)
        {
            fixture.ZoomOut();
            Assert.False(fixture.ParentKeyWasConsumed);
            Assert.Single(changes);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EditingSurvivesShowingTheOtherViewAndReturning(bool reduced)
    {
        var control = new SemanticZoom
        {
            ZoomedInView = new Input { Class = "detail-editor", AriaLabel = "Detail editor", Value = "Seed", Style = "display:block;height:44px;" },
            ZoomedOutView = new Input { Class = "overview-editor", AriaLabel = "Overview editor", Value = "Overview", Style = "display:block;height:84px;" },
        };
        using var fixture = new Fixture(control, reduced);
        var detail = fixture.Input("detail-editor");
        Assert.True(detail.Focus());
        fixture.Press(PhysicalKey.End, "End");
        fixture.Type(" draft");
        Assert.Equal("Seed draft", detail.Value);
        var overview = fixture.Input("overview-editor");
        Assert.False(overview.IsRendered);
        Assert.False(overview.IsFocusable);
        Assert.False(overview.Focus());
        Assert.Empty(fixture.Names("Overview editor"));
        Assert.Equal(44d, fixture.Root.GetBoundingRect().Height, .01);
        Assert.True(fixture.Hits(detail));
        fixture.ZoomOut();
        Assert.False(fixture.ParentKeyWasConsumed);
        Assert.True(control.IsZoomedInViewActive);

        control.ChangeView(true);
        fixture.Advance(300);
        Assert.Same(fixture.Root, fixture.Focused);
        Assert.Same(overview, fixture.Input("overview-editor"));
        Assert.False(detail.IsRendered);
        Assert.False(detail.IsFocusable);
        Assert.Empty(fixture.Names("Detail editor"));
        Assert.Single(fixture.Names("Overview editor"));
        Assert.Equal(84d, fixture.Root.GetBoundingRect().Height, .01);
        Assert.True(fixture.Hits(overview));
        Assert.True(overview.Focus());
        fixture.Press(PhysicalKey.End, "End");
        fixture.Type(" draft");
        control.ChangeView(false);
        fixture.Advance(300);
        var returned = fixture.Input("detail-editor");
        Assert.Equal("Seed draft", returned.Value);
        Assert.Same(detail, returned);
        Assert.True(returned.IsFocusable);
        Assert.Same(fixture.Root, fixture.Focused);
        Assert.Equal("Overview draft", overview.Value);
        Assert.False(overview.IsRendered);
    }

    [Fact]
    public void AViewUsedForBothSlotsIsMountedOnceAndKeepsItsState()
    {
        var shared = new Input { Class = "shared-editor", Value = "Seed" };
        var control = new SemanticZoom { ZoomedInView = shared, ZoomedOutView = shared };
        using var fixture = new Fixture(control);
        var editor = fixture.Input("shared-editor");
        Assert.True(editor.Focus());
        fixture.Press(PhysicalKey.End, "End");
        fixture.Type(" shared");
        control.ChangeView(true);
        fixture.Advance(350);
        Assert.False(control.IsZoomedInViewActive);
        Assert.Same(editor, fixture.Input("shared-editor"));
        Assert.Same(editor, fixture.Focused);
        Assert.Equal("Seed shared", editor.Value);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EnterAnimationOnlyAffectsTheActiveRetainedViewAndHonorsReducedMotion(bool reduced)
    {
        var control = new SemanticZoom
        {
            ZoomedInView = new Input { Class = "detail-editor", Value = "Detail", Style = "width:160px;" },
            ZoomedOutView = new Input { Class = "overview-editor", Value = "Overview" },
        };
        using var fixture = new Fixture(control, reduced);
        Assert.Equal(1d, fixture.Presenter.ComputedStyle!.Opacity, .001);
        for (int pass = 0; pass < 3; pass++)
        {
            bool overview = pass % 2 == 0;
            control.ChangeView(overview);
            fixture.Advance(0);
            var entering = fixture.Presenter;
            Assert.False(fixture.Input(overview ? "detail-editor" : "overview-editor").IsRendered);
            Assert.Equal(reduced ? 1d : 0d, entering.ComputedStyle!.Opacity, .005);
            var view = fixture.Input(overview ? "overview-editor" : "detail-editor");
            double initialWidth = reduced ? 160 : overview ? 192 : 128;
            Assert.Equal(initialWidth, view.GetBoundingClientRect().Width, .25);
            fixture.Advance(125);
            if (reduced) Assert.Equal(1d, entering.ComputedStyle!.Opacity, .005);
            else Assert.InRange(entering.ComputedStyle!.Opacity, .1f, .999f);
            fixture.Advance(125);
            Assert.Equal(1d, entering.ComputedStyle!.Opacity, .005);
            Assert.Equal(160d, view.GetBoundingClientRect().Width, .25);
        }
    }

    private sealed class Fixture : IDisposable
    {
        private readonly UIHost _host;
        private readonly ManualUIClock _clock = new();
        public bool ParentKeyWasConsumed { get; private set; }
        public Element Root => Assert.Single(Walk(_host.Root.RootElement), e =>
            e.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("fl-semantic"));

        public Fixture(Node child, bool reduced = true)
        {
            var platform = new HeadlessPlatform();
            var window = platform.CreateWindow(new WindowOptions { Size = new Size(500, 330) });
            _host = new UIHost(window, new SoftwareRenderBackend(),
                new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
            _host.Root.Clock = _clock;
            _host.Pipeline.SetPrefersReducedMotion(reduced);
            _host.UseFluentUI();
            _host.Mount(new Div
            {
                Children = [child],
                OnKeyDown = args => ParentKeyWasConsumed = args.DefaultPrevented,
            });
            RunFrames();
            Assert.True(Root.Focus());
        }

        public void ZoomOut()
        {
            ParentKeyWasConsumed = false;
            _host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Minus,
                KeyModifiers.Control, false, 0, TimeSpan.Zero, "-"));
            _host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.Minus,
                KeyModifiers.Control, false, 0, TimeSpan.Zero, "-"));
            RunFrames();
        }

        public Element Presenter => Assert.Single(Walk(Root), e => e.ClassName == "fl-semantic-content" && e.IsRendered);
        public Element? Focused => _host.Root.FocusManager.FocusedElement;
        public IReadOnlyList<AwAUI.UI.Accessibility.AccessibilityNode> Names(string label) => _host.Root.Accessibility.FindByName(label);
        public bool Hits(Element item) => item.IsInclusiveAncestorOf(_host.Pipeline.HitTest(item.GetBoundingClientRect().Center));
        public InputElement Input(string name) => Assert.IsType<InputElement>(Assert.Single(Walk(_host.Root.RootElement), e => e.ClassName == name));
        public void Type(string text)
        {
            _host.Root.Input.DispatchTextInput(text);
            RunFrames();
        }
        public void Press(PhysicalKey key, string logical)
        {
            _host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, KeyModifiers.None, false, 0, TimeSpan.Zero, logical));
            _host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, KeyModifiers.None, false, 0, TimeSpan.Zero, logical));
            RunFrames();
        }
        public void Advance(int ms)
        {
            RunFrames();
            _clock.Advance(TimeSpan.FromMilliseconds(ms));
            RunFrames();
        }
        private void RunFrames()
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
