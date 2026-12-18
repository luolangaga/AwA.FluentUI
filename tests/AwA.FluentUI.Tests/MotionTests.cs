using AwAUI;
using AwAUI.Graphics;
using AwAUI.Headless;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class MotionTests
{
    [Fact]
    public void TokensMatchTheFluentMotionSpec()
    {
        Assert.Equal(83, Motion.FastMs);
        Assert.Equal(167, Motion.NormalMs);
        Assert.Equal(250, Motion.SlowMs);
        Assert.Equal(333, Motion.EmphasisMs);
        Assert.Equal("cubic-bezier(0,0,0,1)", Motion.Decelerate);
        Assert.Equal("cubic-bezier(1,0,1,1)", Motion.Accelerate);
        Assert.Equal("cubic-bezier(0.8,0,0.2,1)", Motion.Standard);
        Assert.Contains("83ms", Motion.Fast());
        Assert.Contains("333ms", Motion.Emphasis("opacity"));
    }

    [Fact]
    public void WindowOptionsFollowTheSystemAppearance()
    {
        var light = FluentWindowOptions.FromAppearance(SystemAppearance.Light);
        Assert.False(light.DarkMode);
        Assert.Equal(WindowBackdrop.Mica, light.Backdrop);
        var dark = FluentWindowOptions.FromAppearance(new SystemAppearance(true, false, "#0078d4"));
        Assert.True(dark.DarkMode);
        Assert.Equal("#202020", dark.CaptionColor);
        Assert.Equal(2, (int)WindowBackdrop.Mica);
        Assert.Equal(3, (int)WindowBackdrop.Acrylic);
    }

    [Fact]
    public void AccentShadesKeepHueAndStayInRange()
    {
        Assert.Equal("#0078D4", FluentColor.Blend("#0078d4", 0));
        Assert.Equal("#FFFFFF", FluentColor.Blend("#000000", 1));
        Assert.Equal("#000000", FluentColor.Blend("#ffffff", -1));
        Assert.Equal("#FFFFFF", FluentColor.ContrastText("#0078d4"));
        Assert.Equal("#000000", FluentColor.ContrastText("#fce100"));
        Assert.EndsWith("80", FluentColor.WithAlpha("#0078d4", .5));
    }

    [Fact]
    public void DwmColorsUseBgrOrder()
    {
        Assert.Equal("#0078D4", SystemAppearance.FromColorization(unchecked((int)0xC40078D4)));
        Assert.True(FluentWindowChrome.TryParse("#0078D4", out var color));
        Assert.Equal(0x00D47800, color);
        Assert.False(FluentWindowChrome.TryParse("dodgerblue", out _));
    }

    [Fact]
    public void WindowChromeIsANoopOffWindows()
    {
        if (OperatingSystem.IsWindows()) return;
        Assert.False(FluentWindowChrome.Apply(new IntPtr(1), new FluentWindowOptions()));
    }

    [Fact]
    public void HostCreatesAClockOnDemandSoPlaybackRuns()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(400, 300) });
        using var renderer = new SoftwareRenderBackend();
        using var host = new UIHost(window, renderer, new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        Assert.NotNull(host.Root.Clock);
        var player = new AnimatedVisualPlayer();
        host.Mount(player);
        host.RunFrame();
        Assert.True(player.IsPlaying);
        player.Pause();
        host.Root.Unmount();
        Assert.False(player.IsPlaying);
    }

    [Fact]
    public void CssTransitionsInterpolateBetweenFrames()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(220, 220) });
        using var renderer = new SoftwareRenderBackend();
        using var host = new UIHost(window, renderer, new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        var clock = new ManualUIClock();
        host.Root.Clock = clock;
        var probe = new TransitionProbe();
        host.Mount(probe);
        host.RunFrame();
        var start = Frame(host);
        probe.Color = "#ffffff";
        probe.Reload();
        host.RunFrame();          // applies the new declaration and starts the transition
        clock.Advance(TimeSpan.FromMilliseconds(250));
        host.RunFrame();          // samples the interpolated value
        var middle = Frame(host);
        clock.Advance(TimeSpan.FromMilliseconds(750));
        host.RunFrame();
        var end = Frame(host);
        Assert.NotEqual(start, middle);
        Assert.NotEqual(middle, end);
        Assert.NotEqual(start, end);
        host.Root.Unmount();
    }

    sealed class TransitionProbe : Component
    {
        public string Color { get; set; } = "#000000";
        public void Reload() => Invalidate();
        protected override Node Build() => new Div
        {
            Style = $"width:200px;height:200px;background-color:{Color};transition:background-color 1000ms linear;"
        };
    }

    static string Frame(UIHost host)
    {
        using var snapshot = host.CaptureSnapshot();
        Assert.NotNull(snapshot);
        return Convert.ToHexString(PngCodec.Encode(snapshot!));
    }

    [Fact]
    public void AnimatedIconAdvancesThroughOriginalFrames()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(200, 200) });
        using var renderer = new SoftwareRenderBackend();
        using var host = new UIHost(window, renderer, new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        var clock = new ManualUIClock();
        host.Root.Clock = clock;
        var icon = new AnimatedIcon(AnimatedVisualSource.AnimatedSettingsVisualSource);
        host.Mount(new Div { Children = [icon] });
        host.RunFrame();
        icon.SetState("PointerOver");
        Assert.Contains("PointerOver", icon.CurrentState);
        clock.Advance(TimeSpan.FromMilliseconds(120));
        host.RunFrame();
        Assert.True(icon.Progress > 0, "the icon timeline did not advance");
        var visual = AnimatedVisual.Load(AnimatedVisualSource.AnimatedSettingsVisualSource);
        Assert.NotEqual(visual.FrameMarkup(0), visual.FrameMarkup(.4));
        host.Root.Unmount();
    }
    [Fact]
    public void SystemAccentPaletteSelectsWinUiShades()
    {
        var palette = new byte[28];
        palette[0] = 0x99; palette[1] = 0xeb; palette[2] = 0xff; palette[3] = 0xaa;
        palette[20] = 0x00; palette[21] = 0x3e; palette[22] = 0x92; palette[23] = 0xff;
        palette[4] = 0x4c; palette[5] = 0xc2; palette[6] = 0xff; palette[7] = 0xfe;
        palette[16] = 0x00; palette[17] = 0x67; palette[18] = 0xc0; palette[19] = 0xff;
        var appearance = new SystemAppearance(false, false, "#0078D4");
        var themed = SystemAppearance.WithControlPalette(appearance, palette);
        Assert.Equal("#0067C0", themed.ControlAccent(darkTheme: false));
        Assert.Equal("#4CC2FF", themed.ControlAccent(darkTheme: true));
        Assert.Equal("#003E92", themed.AccentDark2);
        Assert.Equal("#99EBFF", themed.AccentLight3);
        Assert.Equal("#0078D4", themed.AccentColor);
        Assert.Equal("#0067C0", SystemAppearance.WithControlPalette(appearance, []).ControlAccent(false));
        var custom = new SystemAppearance(false, false, "#BB1234");
        Assert.Equal("#BB1234", SystemAppearance.WithControlPalette(custom, null).ControlAccent(false));
    }

    [Fact]
    public void FastMotionAssignsTimeToEveryProperty()
    {
        Assert.Equal("background-color 83ms cubic-bezier(0,0,0,1), color 83ms cubic-bezier(0,0,0,1)", Motion.Fast());
        Assert.Equal("opacity 167ms cubic-bezier(0,0,0,1), transform 167ms cubic-bezier(0,0,0,1)",
            Motion.Normal("opacity, transform"));
        Assert.Equal("opacity 250ms cubic-bezier(0.8,0,0.2,1), transform 250ms cubic-bezier(0.8,0,0.2,1)",
            Motion.Slow(" opacity, transform "));
        Assert.Equal("all 333ms cubic-bezier(0.8,0,0.2,1)", Motion.Inline(Motion.Emphasis));
    }

}
