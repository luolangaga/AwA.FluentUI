using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Chrome;
using global::Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class FluentWindowChromeTests
{
    [AvaloniaFact]
    public void OptInOnHeadlessLeavesNativeDefaultsAndContentAlone()
    {
        var content = new Border();
        var window = new FluentWindow { Content = content };
        try
        {
            int calls = 0;
            Assert.False(window.TryEnableAwAChrome(() => { calls++; return new Border(); }));
            Assert.False(window.TryEnableAwAChrome());
            Assert.Equal(0, calls);
            Assert.Null(window.WindowDecorationsTheme);
            Assert.Equal(WindowDecorations.Full, window.WindowDecorations);
            Assert.False(window.ExtendClientAreaToDecorationsHint);
            Assert.Equal(-1, window.ExtendClientAreaTitleBarHeightHint);
            Assert.Same(content, window.Content);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void RefusedOptInDoesNotOverwriteExistingDecorationSettings()
    {
        var theme = new ControlTheme(typeof(WindowDrawnDecorations));
        var window = new FluentWindow
        {
            WindowDecorations = WindowDecorations.BorderOnly,
            WindowDecorationsTheme = theme,
            ExtendClientAreaTitleBarHeightHint = 32,
        };
        try
        {
            Assert.False(window.TryEnableAwAChrome());
            Assert.Same(theme, window.WindowDecorationsTheme);
            Assert.Equal(WindowDecorations.BorderOnly, window.WindowDecorations);
            Assert.False(window.ExtendClientAreaToDecorationsHint);
            Assert.Equal(32, window.ExtendClientAreaTitleBarHeightHint);
        }
        finally { window.Close(); }
    }
}
