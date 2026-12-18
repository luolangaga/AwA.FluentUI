using System.Threading.Tasks;
using AwAUI.Browser;
using AwAUI.Graphics;
using AwAUI.Render;
using AwAUI.Rhi.WebGL;
using AwAUI.Text;
using AwAUI.UI;
using AwA.FluentUI;
using AwA.FluentUI.Docs;

namespace AwA.FluentUI.Docs;

/// <summary>
/// Documentation site entry point: creates the browser platform, attaches the canvas and mounts the
/// native docs shell. Main returns immediately; the browser drives frames and input afterwards.
/// </summary>
public static class Program
{
    // Keep the host alive after Main returns: browser events still reach it.
    static AwAUI.Graphics.RenderBackend? s_backend;
    static UIHost? s_host;

    public static async Task<int> Main(string[] args)
    {
        BrowserPlatform platform = await BrowserPlatform.CreateAsync();
        // WebGL2 unless the URL asks for software (?renderer=software). Scrolling a full article with
        // software rasterisation in the interpreter is unusably slow.
        var useWebGL = !WantsSoftware();
        BrowserWindow window = platform.AttachCanvas("app", new BrowserWindowOptions { WebGL = useWebGL });
        s_backend = useWebGL ? await TryCreateGpuRenderer(window) : new SoftwareRenderBackend();
        DocsApp.RendererLabel = useWebGL && s_backend is not SoftwareRenderBackend ? "WebGL2" : "software";
        DocsApp.PixelRatioLabel = ReadPixelRatio();
        s_host = new UIHost(window, s_backend, CreateTextEngine(), platform.Dispatcher);
        s_host.UseFluentUI();
        s_host.Pipeline.ScrollbarStyle = AwAUI.Platform.ScrollbarStyle.Overlay;
        s_host.Mount(new DocsApp { StartPage = StartPage() });
        window.RequestFrame();
        return 0;
    }

    static bool WantsSoftware()
    {
        if (!OperatingSystem.IsBrowser()) return true;
        try
        {
            using var location = System.Runtime.InteropServices.JavaScript.JSHost.GlobalThis.GetPropertyAsJSObject("location");
            var search = location?.GetPropertyAsString("search") ?? "";
            return search.Contains("renderer=software", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return true;
        }
    }

    static string ReadPixelRatio()
    {
        if (!OperatingSystem.IsBrowser()) return "1";
        try
        {
            var ratio = System.Runtime.InteropServices.JavaScript.JSHost.GlobalThis
                .GetPropertyAsDouble("__awauiDpr");
            return ratio.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            return "1";
        }
    }

    /// <summary>Prefers WebGL2; falls back to the software rasteriser when the context cannot be created.</summary>
    static async Task<AwAUI.Graphics.RenderBackend> TryCreateGpuRenderer(BrowserWindow window)
    {
        try
        {
            return await WebGLRenderer.CreateAsync(window.Handle, preferGpu: true);
        }
        catch (Exception)
        {
            return new SoftwareRenderBackend();
        }
    }

    /// <summary>Reads <c>?page=motion</c> so every article has a shareable URL.</summary>
    static DocsApp.Doc StartPage()
    {
        if (!OperatingSystem.IsBrowser()) return DocsApp.Doc.Intro;
        try
        {
            using var location = System.Runtime.InteropServices.JavaScript.JSHost.GlobalThis.GetPropertyAsJSObject("location");
            var search = location?.GetPropertyAsString("search") ?? "";
            var index = search.IndexOf("page=", StringComparison.OrdinalIgnoreCase);
            return index < 0 ? DocsApp.Doc.Intro : DocsApp.PageFromSlug(search[(index + 5)..].Split('&')[0]);
        }
        catch (Exception)
        {
            return DocsApp.Doc.Intro;
        }
    }

    /// <summary>Registers the embedded CJK font and points the generic families at it.</summary>
    static DefaultTextEngine CreateTextEngine()
    {
        var fonts = new FontCollection();
        Register(fonts, "AwA.FluentUI.Docs.NotoSansSC-Subset.ttf");
        Register(fonts, "AwA.FluentUI.Docs.WinUIOnWebFluentIcons.ttf");
        foreach (var family in new[] { "Noto Sans SC", "sans-serif", "system-ui", "ui-sans-serif", "serif", "monospace", "ui-monospace" })
            fonts.SetGenericFamily(family, "Noto Sans SC");
        return new DefaultTextEngine(fonts);

        static void Register(FontCollection fonts, string name)
        {
            using var stream = typeof(Program).Assembly.GetManifestResourceStream(name)
                ?? throw new InvalidOperationException("Missing embedded font: " + name);
            var bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);
            fonts.Register(bytes);
        }
    }
}
