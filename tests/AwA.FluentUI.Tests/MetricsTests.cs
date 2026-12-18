using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>
/// Metric acceptance against the WinUI spec: control heights, switch/indicator sizes and progress
/// thickness are measured on the real element tree, not read from the stylesheet.
/// </summary>
public sealed class MetricsTests
{
    static Harness Mount(Node content, bool reduceMotion = false)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(600, 400) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        if (reduceMotion) host.Pipeline.SetPrefersReducedMotion(true);
        host.UseFluentUI();
        host.Mount(new Div
        {
            Style = "padding:24px;display:flex;flex-direction:column;align-items:flex-start;gap:12px",
            Children = [content]
        });
        host.RunFrame();
        return new Harness(host);
    }

    sealed class Harness(UIHost host) : IDisposable
    {
        public UIHost Host { get; } = host;
        public Element Control => Host.Root.RootElement.Children[0].Children[0];
        public Element? ByClass(string name) => Find(Control, e => e.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(name));
        public void Dispose() { Host.Root.Unmount(); Host.Dispose(); }

        static Element? Find(Element element, Func<Element, bool> match)
        {
            if (match(element)) return element;
            foreach (var child in element.Children)
                if (Find(child, match) is { } found) return found;
            return null;
        }
    }

    [Fact]
    public void StandardControlsAre32High()
    {
        using var button = Mount(new Button("保存"));
        Assert.Equal(32, button.Control.GetBoundingRect().Height, 0.5);
        Assert.True(button.Control.GetBoundingRect().Width >= 32, "a button must be at least 32 wide");

        using var checkBox = Mount(new CheckBox("选项"));
        Assert.Equal(32, checkBox.Control.GetBoundingRect().Height, 0.5);

        using var combo = Mount(new ComboBox("A", "B"));
        Assert.Equal(32, combo.Control.GetBoundingRect().Height, 0.5);

        using var rating = Mount(new Rating());
        Assert.Equal(32, rating.Control.GetBoundingRect().Height, 0.5);
    }

    [Fact]
    public void InfoBadgeSymbolAndDotUseTheirNativeDiameter()
    {
        using var icon = Mount(new InfoBadge { IconSource = "\uEA38" });
        Assert.Equal(16, icon.Control.GetBoundingRect().Width, .5);
        Assert.Equal(16, icon.Control.GetBoundingRect().Height, .5);
        using var dot = Mount(new InfoBadge());
        Assert.Equal(4, dot.Control.GetBoundingRect().Width, .5);
        Assert.Equal(4, dot.Control.GetBoundingRect().Height, .5);
    }

    [Fact]
    public void RatingStarsSitAtTopOfTheFullHitArea()
    {
        using var ctx = Mount(new Rating { Caption = "312 ratings" });
        var target = ctx.ByClass("fw-input-rating")!.GetBoundingRect();
        var star = ctx.ByClass("fw-star")!.GetBoundingRect();
        Assert.Equal(32, target.Height, .5);
        Assert.Equal(16, star.Height, .5);
        Assert.Equal(target.Top, star.Top, .5);
    }

    [Fact]
    public void CheckBoxIndicatorIsTwentyPixels()
    {
        using var ctx = Mount(new CheckBox("选项"));
        var box = ctx.ByClass("fw-input-check")!.Children[0].GetBoundingRect();
        Assert.Equal(20, box.Width, 0.5);
        Assert.Equal(20, box.Height, 0.5);
    }

    [Fact]
    public void ToggleSwitchUsesA40By20Track()
    {
        using var ctx = Mount(new ToggleSwitch());
        // The switch row is 40 high; the track itself is 40 wide and 20 high.
        var row = ctx.Control.GetBoundingRect();
        Assert.Equal(40, row.Height, 0.5);
        var track = ctx.ByClass("fw-input-switch")!.Children[0].GetBoundingRect();
        Assert.Equal(40, track.Width, 0.5);
        Assert.Equal(20, track.Height, 0.5);
    }

    [Fact]
    public void ProgressAndBadgeMatchFluentThickness()
    {
        using var bar = Mount(new ProgressBar { Value = 40 });
        Assert.Equal(3, bar.Control.GetBoundingRect().Height, 0.5);

        using var ring = Mount(new ProgressRing());
        Assert.Equal(32, ring.Control.GetBoundingRect().Width, 0.5);
        Assert.Equal(32, ring.Control.GetBoundingRect().Height, 0.5);

        using var badge = Mount(new InfoBadge(3));
        Assert.Equal(16, badge.Control.GetBoundingRect().Height, 0.5);
    }

    [Fact]
    public void TextAndNumberFieldsStretchAndKeepA32Field()
    {
        using var text = Mount(new TextBox { Header = "名称" });
        // Header + 8 DIP gap + 32 DIP field in the deterministic headless font.
        Assert.Equal(60, text.Control.GetBoundingRect().Height, 0.5);
        var field = text.ByClass("afu-edit") ?? text.ByClass("afu-row");
        Assert.NotNull(field);
        Assert.Equal(32, field!.GetBoundingRect().Height, 0.5);

        using var number = Mount(new NumberBox { Header = "数量" });
        // The native NumberBox sample measures 118 physical pixels at 200%.
        Assert.Equal(59, number.Control.GetBoundingRect().Height, 0.5);
        Assert.Equal(32, number.ByClass("afu-number-edit")!.GetBoundingRect().Height, 0.5);
    }

    [Fact]
    public void ListViewRowsAreFortyHigh()
    {
        using var ctx = Mount(new ListView { ItemsSource = new[] { "a", "b" } });
        var item = ctx.ByClass("aw-listbox-item");
        Assert.NotNull(item);
        Assert.Equal(40, item!.GetBoundingRect().Height, 0.5);
    }

    [Fact]
    public void ExpanderChevronUsesTheHeaderButtonWithoutInterceptingIndependentActions()
    {
        int actions = 0;
        using var ctx = Mount(new Expander("Header", "Content")
        {
            Style = "width:228.5px;",
            HeaderControls = new AwAUI.UI.Button
            {
                Class = "fixture-expander-action",
                Style = "width:28px; height:24px;",
                AriaLabel = "Independent action",
                OnClick = _ => actions++,
                Children = ["+"],
            },
        });
        var root = ctx.Control;
        var toggle = ctx.ByClass("af-expand-toggle")!;
        var arrow = ctx.ByClass("af-expand-arrow")!;
        var separate = ctx.ByClass("fixture-expander-action")!;
        var header = ctx.ByClass("af-expand-header")!.GetBoundingRect();
        Assert.Equal(48, header.Height, 0.01);
        Assert.Equal("false", toggle.GetAttribute("aria-expanded"));
        Assert.Equal("true", arrow.GetAttribute("aria-hidden"));

        Element Target(Element visual)
        {
            var r = visual.GetBoundingRect();
            return ctx.Host.Pipeline.HitTest(new Point(r.X + r.Width / 2, r.Y + r.Height / 2))!;
        }
        Assert.Same(toggle, Target(arrow));
        ctx.Host.Root.Input.Click(Target(arrow));
        ctx.Host.RunFrame();
        Assert.Equal("true", ctx.ByClass("af-expand-toggle")!.GetAttribute("aria-expanded"));
        Assert.Equal("true", root.GetAttribute("data-expanded"));
        ctx.Host.Root.Input.Click(Target(separate));
        ctx.Host.RunFrame();
        Assert.Equal(1, actions);
        Assert.Equal("true", root.GetAttribute("data-expanded"));
    }

    sealed class ControlledExpander(State<bool> value, ExpandDirection direction) : Component
    {
        protected override Node Build() => new Expander("Header", new AwAUI.UI.Button
        {
            Class = "fixture-expander-body-button", Children = ["Content action"]
        })
        {
            Style = "width:228.5px;",
            IsExpanded = value.Value,
            ExpandDirection = direction,
        };
    }

    [Theory]
    [InlineData(ExpandDirection.Down)]
    [InlineData(ExpandDirection.Up)]
    public void ExpanderRestoresHeaderFocusAfterControlledCollapseInReducedMotion(ExpandDirection direction)
    {
        var expanded = new State<bool>(true);
        using var ctx = Mount(new ControlledExpander(expanded, direction), reduceMotion: true);
        var header = ctx.ByClass("af-expand-toggle")!;
        var innerButton = ctx.ByClass("fixture-expander-body-button")!;
        innerButton.Focus();
        Assert.Same(innerButton, ctx.Host.Root.FocusManager.FocusedElement);
        expanded.Value = false;
        for (int n = 0; n < 4; n++) ctx.Host.RunFrame();
        Assert.Equal("false", header.GetAttribute("aria-expanded"));
        Assert.Null(ctx.ByClass("fixture-expander-body-button"));
        Assert.Same(header, ctx.Host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void ExpanderHeaderIsAtLeast48High()
    {
        using var ctx = Mount(new Expander("标题", "内容"));
        var header = ctx.ByClass("af-expand-header");
        Assert.NotNull(header);
        var height = header!.GetBoundingRect().Height;
        Assert.InRange(height, 48, 52);
    }
}
