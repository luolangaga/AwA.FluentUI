using AwAUI.Themes.Fluent;

namespace AwA.FluentUI.Gallery;

internal enum GalleryMaterial { Solid, Mica, MicaAlt, Acrylic }

internal readonly record struct GalleryPreferences(
    FluentThemeVariant Theme, GalleryMaterial Material, bool TopNavigation = false)
{
    public static GalleryPreferences Default => new(FluentThemeVariant.System, GalleryMaterial.Mica);
}

internal static class GalleryPreferencesStore
{
    public static string DesktopPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AwA.FluentUI.Gallery", "preferences.txt");

    public static GalleryPreferences Read(string path)
    {
        var result = GalleryPreferences.Default;
        try
        {
            if (!File.Exists(path)) return result;
            var values = File.ReadLines(path).Take(4).ToArray();
            if (values.Length is not (2 or 3)) return result;
            var theme = Enum.TryParse<FluentThemeVariant>(values[0], out var parsedTheme) && Enum.IsDefined(parsedTheme)
                ? parsedTheme : result.Theme;
            var material = Enum.TryParse<GalleryMaterial>(values[1], out var parsedMaterial) && Enum.IsDefined(parsedMaterial)
                ? parsedMaterial : result.Material;
            return new(theme, material, values.Length == 3 && values[2] == "Top");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return result; }
    }

    public static void Save(string path, GalleryPreferences preferences)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            if (Path.GetDirectoryName(path) is { Length: > 0 } directory) Directory.CreateDirectory(directory);
            File.WriteAllLines(temporary,
                [preferences.Theme.ToString(), preferences.Material.ToString(), preferences.TopNavigation ? "Top" : "Left"]);
            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Keep the in-memory selection on read-only profiles.
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}
