using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Themes.Fluent;
using AwA.FluentUI.Avalonia;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(AwA.FluentUI.Avalonia.Tests.TestApp))]

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class TestApp : Application
{
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<TestApp>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

public sealed class ThemeTests
{
    [AvaloniaFact]
    public void ThemeCanBeInstalledTwiceWithoutDuplicatingNativeTemplates()
    {
        var app = Application.Current!;
        AwATheme.Install(app);
        int count = app.Styles.Count;
        AwATheme.Install(app);
        Assert.Equal(count, app.Styles.Count);
        Assert.Single(app.Styles.OfType<FluentTheme>());
    }
}
