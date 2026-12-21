using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.HarmonyOS;
using AwAUI.HarmonyOS.Interop;
using AwA.FluentUI;
using AwA.FluentUI.Gallery;

namespace AwA.FluentUI.Gallery.HarmonyOS;

// ABI entry point expected by the v0.3.0 ArkTS XComponent and N-API bridge.
public static unsafe class AppEntry
{
    [UnmanagedCallersOnly(EntryPoint = "awaui_ohos_app_init", CallConvs = new[] { typeof(CallConvCdecl) })]
    public static int Init(int width, int height, double density, OhosHostCallbacks* callbacks)
    {
        GalleryArt.UseEmbeddedArtwork();
        return OhosAppBuilder.Create()
            .ConfigureFonts(GalleryPlatformFonts.AddFallback)
            .ConfigureHost(host =>
            {
                host.Root.Images.ResourceResolver = GalleryArt.OpenBrowserAsset;
                host.UseFluentUI();
                host.AddStyleSheet(GalleryStyles.Css, "gallery");
            })
            .Init(width, height, density, callbacks, _ => new GalleryView
            {
                UsePlatformChrome = true,
                ShowWindowCaptionButtons = false
            });
    }
}
