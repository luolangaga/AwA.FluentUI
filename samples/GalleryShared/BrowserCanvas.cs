using System.Runtime.InteropServices.JavaScript;
using AwAUI.Browser;
using AwAUI.Graphics;
using AwAUI.Render;
using AwAUI.Rhi.WebGL;

namespace AwA.FluentUI.BrowserHosting;

internal static partial class BrowserCanvas
{
    [JSImport("globalThis.__awaResetCanvas")]
    internal static partial void ResetCanvas();

    internal static async Task<(BrowserWindow Window, RenderBackend Backend)> CreateAsync(BrowserPlatform platform, bool preferGpu)
    {
        if (preferGpu)
        {
            var window = platform.AttachCanvas("app", new BrowserWindowOptions { WebGL = true });
            try
            {
                var backend = await WebGLRenderer.TryCreateAsync(window.Handle);
                if (backend is not null) return (window, backend);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"WebGL initialization unavailable: {ex.Message}");
            }
            window.Close();
            ResetCanvas();
        }
        return (platform.AttachCanvas("app", new BrowserWindowOptions { WebGL = false }), new SoftwareRenderBackend());
    }
}
