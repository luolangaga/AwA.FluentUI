using System.Threading.Tasks;
using AwAUI.Browser;
using AwAUI.Graphics;
using AwAUI.Media.Browser;
using AwAUI.Render;
using AwA.FluentUI.BrowserHosting;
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
            platform.UseMedia();
            // WebGL2 unless the URL asks for software (?renderer=software). Software rasterisation of a
            // full page in the interpreter is unusably slow.
            bool useWebGL = !string.Equals(QueryValue("renderer"), "software", StringComparison.OrdinalIgnoreCase);
            var (window, backend) = await BrowserCanvas.CreateAsync(platform, useWebGL);
            s_backend = backend;
            s_host = new UIHost(window, s_backend, CreateTextEngine(), platform.Dispatcher);
            s_host.Root.Images.ResourceResolver = GalleryArt.OpenBrowserAsset;
            s_host.UseFluentUI();
            s_host.Pipeline.ScrollbarStyle = AwAUI.Platform.ScrollbarStyle.Overlay;
            s_host.AddStyleSheet(GalleryStyles.Css, "gallery");
            var view = new GalleryView();
            if (QueryValue("sample") is { Length: > 0 and <= 120 } sample)
                view.OpenInitialSample(sample);
            s_host.Mount(view);
            window.RequestFrame();
            return 0;
        }

        static string? QueryValue(string name)
        {
            if (!OperatingSystem.IsBrowser()) return null;
            try
            {
                using var location = System.Runtime.InteropServices.JavaScript.JSHost.GlobalThis.GetPropertyAsJSObject("location");
                var search = location?.GetPropertyAsString("search") ?? "";
                foreach (var value in search.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    int equals = value.IndexOf('=');
                    if (equals > 0 && value[..equals].Equals(name, StringComparison.OrdinalIgnoreCase))
                        return Uri.UnescapeDataString(value[(equals + 1)..]);
                }
                return null;
            }
            catch (Exception) { return null; }
        }

        static DefaultTextEngine CreateTextEngine()
        {
            var fonts = new FontCollection();
            Register(fonts, "AwA.FluentUI.Gallery.NotoSansSC-Subset.ttf");
            Register(fonts, "AwA.FluentUI.Gallery.WinUIOnWebFluentIcons.ttf");
            fonts.SetGenericFamily("Segoe Fluent Icons", "WinUIOnWeb Fluent Icons");
            fonts.SetGenericFamily("Segoe MDL2 Assets", "WinUIOnWeb Fluent Icons");
            foreach (var family in new[] { "Noto Sans SC", "sans-serif", "system-ui", "ui-sans-serif", "serif", "monospace", "ui-monospace" })
                fonts.SetGenericFamily(family, "Noto Sans SC");
            return new DefaultTextEngine(fonts);

            static void Register(FontCollection fonts, string name)
            {
                using var stream = typeof(GalleryView).Assembly.GetManifestResourceStream(name)
                    ?? throw new InvalidOperationException("Missing embedded font: " + name);
                var bytes = new byte[stream.Length];
                stream.ReadExactly(bytes);
                fonts.Register(bytes);
            }
        }
    }
}
