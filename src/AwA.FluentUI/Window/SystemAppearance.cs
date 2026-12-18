using System.Globalization;
using Microsoft.Win32;

namespace AwA.FluentUI;

/// <summary>Windows personalization values the Fluent theme needs at startup and after a theme change.</summary>
public sealed record SystemAppearance(bool IsDark, bool IsHighContrast, string AccentColor)
{
    public string? AccentDark1 { get; init; }
    public string? AccentDark2 { get; init; }
    public string? AccentLight3 { get; init; }
    public string? AccentLight2 { get; init; }

    public static SystemAppearance Light { get; } = new(false, false, "#0078d4")
    {
        AccentDark1 = "#0067C0",
        AccentDark2 = "#003E92",
        AccentLight3 = "#99EBFF",
        AccentLight2 = "#4CC2FF",
    };

    public string ControlAccent(bool darkTheme)
        => (darkTheme ? AccentLight2 : AccentDark1) ?? AccentColor;

    /// <summary>Reads the current personalization settings. Off Windows, or when the keys are unreadable, returns <see cref="Light"/>.</summary>
    public static SystemAppearance Current()
    {
        if (!OperatingSystem.IsWindows()) return Light;
        try
        {
            using var personalize = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var dark = ReadInt(personalize, "AppsUseLightTheme") == 0;
            var contrast = ReadInt(personalize, "HighContrast") == 1;
            using var dwm = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            var raw = ReadInt(dwm, "ColorizationColor");
            var accent = raw is 0 or null ? Light.AccentColor : FromColorization(raw.Value);
            using var accentSettings = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent");
            var palette = accentSettings?.GetValue("AccentPalette") as byte[];
            return WithControlPalette(new SystemAppearance(dark, contrast, accent), palette);
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return Light;
        }
    }

    internal static SystemAppearance WithControlPalette(SystemAppearance appearance, byte[]? palette)
    {
        // Explorer stores Light3, Light2, Light1, Accent, Dark1, Dark2 and Dark3
        // as consecutive four-byte RGB entries. The fourth byte is reserved.
        if (palette is not { Length: >= 28 })
            return string.Equals(appearance.AccentColor, Light.AccentColor, StringComparison.OrdinalIgnoreCase)
                ? appearance with { AccentDark1 = Light.AccentDark1, AccentDark2 = Light.AccentDark2, AccentLight2 = Light.AccentLight2, AccentLight3 = Light.AccentLight3 }
                : appearance;

        string Rgb(int index)
        {
            int start = index * 4;
            return FormattableString.Invariant($"#{palette[start]:X2}{palette[start + 1]:X2}{palette[start + 2]:X2}");
        }
        return appearance with { AccentLight3 = Rgb(0), AccentLight2 = Rgb(1), AccentDark1 = Rgb(4), AccentDark2 = Rgb(5) };
    }


    /// <summary>DWM stores <c>0xAARRGGBB</c>, which is not a CSS color order.</summary>
    internal static string FromColorization(int value)
        => FormattableString.Invariant($"#{(value >> 16) & 0xFF:X2}{(value >> 8) & 0xFF:X2}{value & 0xFF:X2}");

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static int? ReadInt(RegistryKey? key, string name)
    {
        if (key?.GetValue(name) is not { } value) return null;
        return value switch
        {
            int number => number,
            long wide => (int)wide,
            string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => null,
        };
    }
}
