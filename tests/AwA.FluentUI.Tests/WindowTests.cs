using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class WindowTests
{
    static (UIHost Host, HeadlessPlatform Platform) CreateHost(Size size)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = size });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        return (host, platform);
    }

    static Element? Find(Element root, string className)
    {
        if (root.ClassName.Split(' ').Contains(className)) return root;
        foreach (var child in root.Children)
            if (Find(child, className) is { } found) return found;
        return null;
    }

    [Fact]
    public void ShellRendersTitleBarContentAndResizeGrips()
    {
        var (host, _) = CreateHost(new Size(1000, 700));
        using (host)
        {
            host.Mount(new FluentWindowShell
            {
                Title = "示例",
                TitleBarContent = new TextBox { PlaceholderText = "搜索" },
                Content = new Text("内容"),
                PaneToggleInvoked = () => { },
            });
            host.RunFrame();
            var root = host.Root.RootElement;
            Assert.NotNull(Find(root, "fwshell"));
            Assert.NotNull(Find(root, "fwtb"));
            Assert.NotNull(Find(root, "fwgrips"));
            Assert.Equal(8, Find(root, "fwgrips")!.Children.Count);
            host.Root.Unmount();
        }
    }

    [Fact]
    public void TitleBarShowsFlatCaptionLaneOnlyWhenAWindowIsAttached()
    {
        var (host, _) = CreateHost(new Size(800, 400));
        using (host)
        {
            host.Mount(new FluentTitleBar { Title = "示例" });
            host.RunFrame();
            var root = host.Root.RootElement;
            var bar = Find(root, "fwtb");
            Assert.NotNull(bar);
            // The headless host exposes no window, so the bar must not invent caption buttons.
            Assert.Null(Find(root, "fwtb-captions"));
            host.Root.Unmount();
        }
    }

    [Theory]
    [InlineData(2, 2, 13)]
    [InlineData(3998, 2, 14)]
    [InlineData(2, 2998, 16)]
    [InlineData(3998, 2998, 17)]
    [InlineData(2, 120, 10)]
    [InlineData(3998, 120, 11)]
    [InlineData(120, 2, 12)]
    [InlineData(120, 2998, 15)]
    [InlineData(180, 180, 1)]
    public void NativeResizeHitTestRecognizesAllEightZonesAtTwoHundredPercent(int x, int y, int expected)
    {
        if (!OperatingSystem.IsWindows()) return;
        Assert.Equal(expected, WindowSnapLayouts.ResizeHitTest(x, y, 4000, 3000, 2));
    }

    [Fact]
    public void ChromeApplicationIsSafeWithoutAWin32Handle()
    {
        // Browser and headless hosts have no HWND: applying chrome must be a no-op, never a crash.
        Assert.False(FluentWindowChrome.Apply(IntPtr.Zero, new FluentWindowOptions()));
        Assert.False(FluentWindowChrome.TryApply(new Window(new WindowOptions()), FluentWindowOptions.FromAppearance(SystemAppearance.Light)));
    }
}
