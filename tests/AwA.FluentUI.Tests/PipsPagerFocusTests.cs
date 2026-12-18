using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class PipsPagerFocusTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ArrowFocusCanTravelBeyondVisiblePipsBeforeEnterSelects(bool vertical)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(520, 380) });
        using var renderer = new SoftwareRenderBackend();
        using var host = new UIHost(window, renderer, new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Pipeline.SetPrefersReducedMotion(true);
        var notifications = new List<int>();
        var outside = new Ref<Element>();
        var control = new PipsPager
        {
            NumberOfPages = 10, MaxVisiblePips = 3,
            Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal,
            SelectedIndexChanged = notifications.Add,
        };
        host.Mount(new Div { Children = [control, new AwAUI.UI.Button { Ref = outside, Children = [new Text("Outside")] }] });
        host.RunFrame();
        var pager = host.Root.RootElement.Children[0].Children[0];
        var initial = pager.Children[0];
        Assert.True(initial.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard }));
        string Name(Element e) => e.GetAttribute("aria-label") ?? "";
        void Press(PhysicalKey physical, string key)
        {
            host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, physical, KeyModifiers.None, false, 0, TimeSpan.Zero, key));
            host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, physical, KeyModifiers.None, false, 0, TimeSpan.Zero, key));
            for (int n = 0; n < 3; n++) host.RunFrame();
        }

        for (int page = 2; page <= 5; page++)
        {
            Press(vertical ? PhysicalKey.ArrowDown : PhysicalKey.ArrowRight, vertical ? "ArrowDown" : "ArrowRight");
            var focus = host.Root.FocusManager.FocusedElement;
            Assert.NotNull(focus);
            Assert.Contains($" {page} ", Name(focus));
            Assert.Equal("0", focus.GetAttribute("tabindex"));
            Assert.Equal(0, control.CurrentPageIndex);
            Assert.Empty(notifications);
        }

        Press(PhysicalKey.Enter, "Enter");
        Assert.Equal(new[] { 4 }, notifications);
        Assert.Equal(4, control.CurrentPageIndex);
        Assert.Contains(" 5 ", Name(Assert.Single(pager.Children, e => e.GetAttribute("aria-current") == "page")));
        Press(vertical ? PhysicalKey.ArrowUp : PhysicalKey.ArrowLeft, vertical ? "ArrowUp" : "ArrowLeft");
        Assert.True(outside.Current!.Focus());
        host.RunFrame();
        Assert.Contains(" 5 ", Name(Assert.Single(pager.Children, e => e.GetAttribute("tabindex") == "0")));
    }
}