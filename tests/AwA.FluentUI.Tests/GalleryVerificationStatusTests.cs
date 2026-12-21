using System.Text;
using AwA.FluentUI.Gallery;
using AwA.Gallery.Shared;
using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class GalleryVerificationStatusTests
{
    [Fact]
    public void OnlyExplicitUnambiguousStrictMatrixEntriesAreAccepted()
    {
        const string manifest = """
            {"format":1,"galleryShell":[{"entry":"Shell","strictPass":true}],"entries":[
              {"entry":"Button","static":"diagnostic","motion":"diagnostic","strictPass":false},
              {"entry":"Captured","static":"diagnostic","motion":"diagnostic"},
              {"entry":"Strict","strictPass":true},
              {"entry":"Collision","strictPass":true},
              {"entry":"Collision","strictPass":false},
              {"entry":"StringTrue","strictPass":"true"}
            ]}
            """;
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(manifest));
        Assert.Equal("Strict", Assert.Single(GalleryVerification.ReadOriginalStrict(input)));
        using var bad = new MemoryStream(Encoding.UTF8.GetBytes("{ invalid"));
        Assert.Empty(GalleryVerification.ReadOriginalStrict(bad));
        Assert.Equal(VerificationState.NotApplicable, GalleryVerification.ForAvalonia(null));
        Assert.Equal(VerificationState.Incomplete, GalleryVerification.ForAvalonia("Strict"));
    }

    [Fact]
    public void SearchAndDetailsExposeTheSameStatusWithoutRenamingTheCard()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(1280, 860) });
        using var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new GalleryView());
        host.RunFrame();
        var input = Assert.Single(Walk(host.Root.RootElement), e => e.Tag == "input");
        host.Root.Input.Click(input);
        host.Root.Input.DispatchTextInput("ComboBox");
        host.RunFrame();

        using var matrix = typeof(GalleryView).Assembly.GetManifestResourceStream(GalleryVerification.OriginalMatrixResource);
        Assert.NotNull(matrix);
        var state = GalleryVerification.ReadOriginalStrict(matrix).Contains("ComboBox")
            ? VerificationState.Verified : VerificationState.Incomplete;
        string badge = Assert.IsType<string>(GalleryVerification.Label(state));
        var cards = Walk(host.Root.RootElement).Where(e => Has(e,"gal-card")).ToArray();
        var card = Assert.Single(cards, e => e.GetAttribute("aria-label") == "ComboBox");
        Assert.Equal(GalleryVerification.Description(state), card.GetAttribute("aria-description"));
        Assert.Equal(badge, Assert.Single(Walk(card), e => Has(e,"gal-verification-badge")).TextContent);
        Assert.Equal(GalleryVerification.Legend, Assert.Single(Walk(host.Root.RootElement), e => Has(e,"gal-verification-legend")).TextContent);
        host.Root.Input.Click(card);
        host.RunFrame();
        Assert.Equal(badge, Assert.Single(Walk(host.Root.RootElement), e => Has(e,"gal-verification-badge")).TextContent);
        Assert.Single(Walk(host.Root.RootElement), e => Has(e,"gal-example"));
    }

    private static bool Has(Element element, string cls) =>
        element.ClassName.Split(' ',StringSplitOptions.RemoveEmptyEntries).Contains(cls);

    private static IEnumerable<Element> Walk(Element root)
    {
        yield return root;
        foreach (var child in root.Children.Where(e => e.GetAttribute("aria-hidden") != "true"))
            foreach (var descendant in Walk(child))
                yield return descendant;
    }
}
