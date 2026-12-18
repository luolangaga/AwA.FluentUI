using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class RefreshContainerInputTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void PullCommitsOnlyAtTheReleaseThreshold(bool wrongAxis, bool moveBack, bool cancel)
    {
        int called = 0;
        var states = new List<RefreshVisualizerState>();
        var refresh = new RefreshContainer
        {
            Style = "width:300px;height:240px;", Threshold = 60,
            Content = new Text("List"),
            RefreshRequested = _ => { called++; return Task.CompletedTask; },
            StateChanged = states.Add,
        };
        using var fixture = new Fixture(refresh);
        var from = new Point(65, 65);
        var past = wrongAxis ? new Point(180, 77) : new Point(65, 160);
        fixture.Pointer(RawPointerEventType.Down, from);
        fixture.Pointer(RawPointerEventType.Move, past);
        Assert.Equal(0, called);
        if (wrongAxis) Assert.Empty(states);
        else Assert.Contains(RefreshVisualizerState.Pending, states);
        fixture.Pointer(cancel ? RawPointerEventType.Cancel : RawPointerEventType.Up, moveBack ? from : past);
        Assert.Equal(wrongAxis || moveBack || cancel ? 0 : 1, called);
        Assert.Equal(RefreshVisualizerState.Idle, refresh.CurrentState);
    }

    [Fact]
    public void NativeChildButtonStillReceivesOrdinaryTap()
    {
        int called = 0;
        int tapped = 0;
        var refresh = new RefreshContainer
        {
            Style = "width:300px;height:240px;",
            Content = new AwAUI.UI.Button
            {
                Style = "width:120px;height:50px", Children = [new Text("Child")], OnClick = _ => tapped++,
            },
            RefreshRequested = _ => { called++; return Task.CompletedTask; },
        };
        using var fixture = new Fixture(refresh);
        fixture.Pointer(RawPointerEventType.Down, new Point(48, 48));
        fixture.Pointer(RawPointerEventType.Up, new Point(48, 48));
        Assert.Equal(1, tapped);
        Assert.Equal(0, called);
    }

    private sealed class Fixture : IDisposable
    {
        private readonly UIHost _host;
        private int _time;

        public Fixture(RefreshContainer refresh)
        {
            var platform = new HeadlessPlatform();
            var window = platform.CreateWindow(new WindowOptions { Size = new Size(520, 420) });
            _host = new UIHost(window, new SoftwareRenderBackend(),
                new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
            _host.Pipeline.SetPrefersReducedMotion(true);
            _host.UseFluentUI();
            _host.Mount(new Div { Style = "padding:24px;", Children = [refresh] });
            for (int n = 0; n < 4; n++) _host.RunFrame();
        }

        public void Pointer(RawPointerEventType type, Point point)
        {
            var changed = type is RawPointerEventType.Down or RawPointerEventType.Up ? PointerButtons.Left : PointerButtons.None;
            var held = type is RawPointerEventType.Down or RawPointerEventType.Move ? PointerButtons.Left : PointerButtons.None;
            _host.Root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 1, point, changed, held,
                KeyModifiers.None, TimeSpan.FromMilliseconds(++_time * 16)));
            for (int n = 0; n < 4; n++) _host.RunFrame();
        }

        public void Dispose()
        {
            _host.Root.Unmount();
            _host.Dispose();
        }
    }
}
