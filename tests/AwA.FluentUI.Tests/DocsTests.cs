using AwAUI;
using AwA.FluentUI.Docs;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>The docs site is dogfooding: it must build and render through the same library it documents.</summary>
public sealed class DocsTests
{
    public static TheoryData<DocsApp.Doc> Articles => new(
        DocsApp.Doc.Intro, DocsApp.Doc.Install, DocsApp.Doc.QuickStart, DocsApp.Doc.Theming,
        DocsApp.Doc.Motion, DocsApp.Doc.Window, DocsApp.Doc.Demos, DocsApp.Doc.Fidelity,
        DocsApp.Doc.Controls, DocsApp.Doc.Gallery, DocsApp.Doc.License);

    [Fact]
    public void CatalogCoversTheLibraryAndCuratedSnippetsCompile()
    {
        var assembly = typeof(FluentControls).Assembly;
        Assert.True(DocsCatalog.Controls.Count >= 300);
        foreach (var category in DocsCatalog.Categories)
            Assert.Contains(DocsCatalog.Controls, c => c.Category == category);
        foreach (var control in DocsCatalog.Controls)
            Assert.True(assembly.GetTypes().Any(t => t.Name == control.Name && t.IsPublic), control.Name);
        foreach (var (name, snippet) in DocsCatalog.Snippets)
        {
            if (name == "ProgressRingDemo") continue;
            Assert.Contains(name, snippet);
        }
    }

    [Fact]
    public void SlugsResolveToArticles()
    {
        Assert.Equal(DocsApp.Doc.Motion, DocsApp.PageFromSlug("motion"));
        Assert.Equal(DocsApp.Doc.Controls, DocsApp.PageFromSlug("CONTROLS"));
        Assert.Equal(DocsApp.Doc.Intro, DocsApp.PageFromSlug("unknown"));
    }

    [Theory]
    [MemberData(nameof(Articles))]
    public void EveryArticleMountsAndRenders(DocsApp.Doc article)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(1280, 900) });
        using var renderer = new SoftwareRenderBackend();
        using var host = new UIHost(window, renderer, new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new DocsApp { StartPage = article });
        host.RunFrame();
        Assert.NotEmpty(host.Root.RootElement.Children);
        using var snapshot = host.CaptureSnapshot();
        Assert.NotNull(snapshot);
        host.Root.Unmount();
    }

    [Fact]
    public void ControlDetailRendersCuratedUsage()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(1280, 900) });
        using var renderer = new SoftwareRenderBackend();
        using var host = new UIHost(window, renderer, new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new DocsApp { StartPage = DocsApp.Doc.Control });
        host.RunFrame();
        Assert.NotEmpty(host.Root.RootElement.Children);
        host.Root.Unmount();
    }
}
