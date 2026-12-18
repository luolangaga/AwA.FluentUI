using System.Threading.Tasks;
using AwAUI.Browser;
using AwAUI.Graphics;
using AwAUI.Render;
using AwAUI.Rhi.WebGL;
using AwAUI.Text;
using AwAUI.UI;
using AwA.FluentUI;
using AwA.FluentUI.Gallery;

// WebAssembly host: the desktop gallery's own GalleryView runs in a canvas, so the gallery doubles as the
// documentation. Main returns immediately; the browser drives frames and input afterwards.
return await GalleryBrowser.RunAsync();

namespace AwA.FluentUI.Gallery
{
    /// <summary>Creates the browser platform, attaches the canvas and mounts the native shell.</summary>
    public static class GalleryBrowser
    {
        // Keep the host alive after Main returns: browser events still reach it.
        static RenderBackend? s_backend;
        static UIHost? s_host;

        public static async Task<int> RunAsync()
        {
            BrowserPlatform platform = await BrowserPlatform.CreateAsync();
            // WebGL2 unless the URL asks for software (?renderer=software). Software rasterisation of a
            // full page in the interpreter is unusably slow.
            bool useWebGL = !WantsSoftware();
            BrowserWindow window = platform.AttachCanvas("app", new BrowserWindowOptions { WebGL = useWebGL });
            s_backend = useWebGL ? await TryCreateGpuRenderer(window) : new SoftwareRenderBackend();
            s_host = new UIHost(window, s_backend, CreateTextEngine(), platform.Dispatcher);
            s_host.UseFluentUI();
            s_host.Pipeline.ScrollbarStyle = AwAUI.Platform.ScrollbarStyle.Overlay;
            s_host.AddStyleSheet(GalleryStyles.Css, "gallery");
            s_host.Mount(new GalleryView());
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
            catch (Exception) { return true; }
        }

        static async Task<RenderBackend> TryCreateGpuRenderer(BrowserWindow window)
        {
            try { return await WebGLRenderer.CreateAsync(window.Handle, preferGpu: true); }
            catch (Exception) { return new SoftwareRenderBackend(); }
        }

        static DefaultTextEngine CreateTextEngine()
        {
            var fonts = new FontCollection();
            Register(fonts, "AwA.FluentUI.Gallery.NotoSansSC-Subset.ttf");
            Register(fonts, "AwA.FluentUI.Gallery.WinUIOnWebFluentIcons.ttf");
            foreach (var family in new[] { "Noto Sans SC", "sans-serif", "system-ui", "ui-sans-serif", "serif", "monospace", "ui-monospace" })
                fonts.SetGenericFamily(family, "Noto Sans SC");
            return new DefaultTextEngine(fonts);

            static void Register(FontCollection fonts, string name)
            {
                // The subset lives in the shared gallery library, so look it up by assembly too.
                var assembly = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetManifestResourceNames().Contains(name));
                using var stream = assembly?.GetManifestResourceStream(name)
                    ?? throw new InvalidOperationException("Missing embedded font: " + name);
                var bytes = new byte[stream.Length];
                stream.ReadExactly(bytes);
                fonts.Register(bytes);
            }
        }
    }
}
