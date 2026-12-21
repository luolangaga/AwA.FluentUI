using AwAUI.Text;

namespace AwA.FluentUI.Gallery;

// Some Linux systems and HarmonyOS hosts have no readable CJK fonts for the
// .NET text engine. Register the licensed Gallery subset as a local fallback.
internal static class GalleryPlatformFonts
{
    internal static void AddFallback(FontCollection fonts)
    {
        Register("AwA.FluentUI.Gallery.NotoSansSC-Subset.ttf");
        Register("AwA.FluentUI.Gallery.WinUIOnWebFluentIcons.ttf");
        fonts.SetGenericFamily("Segoe Fluent Icons", "WinUIOnWeb Fluent Icons");
        fonts.SetGenericFamily("Segoe MDL2 Assets", "WinUIOnWeb Fluent Icons");

        void Register(string name)
        {
            using var stream = typeof(GalleryPlatformFonts).Assembly.GetManifestResourceStream(name)
                ?? throw new InvalidOperationException($"Missing Gallery font: {name}");
            var bytes = new byte[checked((int)stream.Length)];
            stream.ReadExactly(bytes);
            fonts.Register(bytes);
        }
    }
}
