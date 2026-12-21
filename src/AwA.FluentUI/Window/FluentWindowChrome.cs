using System.Runtime.InteropServices;
using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>Maps to DWMWA_SYSTEMBACKDROP_TYPE. Values are the DWM constants, not an ordinal range.</summary>
public enum WindowBackdrop
{
    Auto = 0,
    None = 1,
    Mica = 2,
    Acrylic = 3,
    Tabbed = 4,
}

/// <summary>Native Windows 11 window appearance. Colors are CSS-style <c>#RRGGBB</c> values.</summary>
public sealed record FluentWindowOptions
{
    public bool DarkMode { get; init; }
    public WindowBackdrop Backdrop { get; init; } = WindowBackdrop.Mica;
    public string? CaptionColor { get; init; }
    internal bool ResetCaptionColors { get; init; }
    public string? BorderColor { get; init; }
    public string? TextColor { get; init; }
    public bool RoundedCorners { get; init; } = true;

    public static FluentWindowOptions FromAppearance(SystemAppearance appearance) => new()
    {
        DarkMode = appearance.IsDark,
        Backdrop = WindowBackdrop.Mica,
        CaptionColor = appearance.IsDark ? "#202020" : "#f3f3f3",
        BorderColor = appearance.IsDark ? "#3a3a3a" : "#dadada",
        TextColor = appearance.IsDark ? "#f5f5f5" : "#1b1b1b",
    };
}

/// <summary>
/// Applies Windows 11 DWM chrome: Mica/acrylic system backdrop, rounded corners, dark caption and Fluent
/// caption colors. No-ops on other platforms so callers can invoke it unconditionally.
/// </summary>
public static class FluentWindowChrome
{
    const int DwmwaUseImmersiveDarkMode = 20;
    const int DwmwaWindowCornerPreference = 33;
    const int DwmwaBorderColor = 34;
    const int DwmwaCaptionColor = 35;
    const int DwmwaColorDefault = unchecked((int)0xFFFFFFFF);
    const int DwmwaTextColor = 36;
    const int DwmwaSystemBackdropType = 38;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static bool Apply(IntPtr hwnd, FluentWindowOptions options)
    {
        if (hwnd == IntPtr.Zero || !OperatingSystem.IsWindows()) return false;
        var applied = false;
        int dark = options.DarkMode ? 1 : 0;
        applied |= Set(hwnd, DwmwaUseImmersiveDarkMode, dark);
        applied |= Set(hwnd, DwmwaWindowCornerPreference, options.RoundedCorners ? 2 : 1);
        applied |= Set(hwnd, DwmwaSystemBackdropType, (int)options.Backdrop);
        if (options.ResetCaptionColors)
        {
            // Explicitly clear any prior solid tint; omitting the attribute keeps the previous value.
            applied |= Set(hwnd, DwmwaCaptionColor, DwmwaColorDefault);
            applied |= Set(hwnd, DwmwaTextColor, DwmwaColorDefault);
        }
        else
        {
            if (options.CaptionColor is { } caption) applied |= SetColor(hwnd, DwmwaCaptionColor, caption);
            if (options.TextColor is { } text) applied |= SetColor(hwnd, DwmwaTextColor, text);
        }
        if (options.BorderColor is { } border) applied |= SetColor(hwnd, DwmwaBorderColor, border);
        return applied;
    }

    /// <summary>Applies chrome to the actual hosting AwAUI window.</summary>
    public static bool TryApply(Window window, FluentWindowOptions options)
        => TryGetHandle(window, out var hwnd) && Apply(hwnd, options);

    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "The Win32 window exposes a public Handle property; browsers never reach this path.")]
    internal static bool TryGetHandle(Window window, out IntPtr hwnd)
    {
        hwnd = IntPtr.Zero;
        if (!OperatingSystem.IsWindows() || window.Host?.Window is not { } platform) return false;
        if (platform.GetType().GetProperty("Handle")?.GetValue(platform) is not IntPtr handle || handle == IntPtr.Zero)
            return false;
        hwnd = handle;
        return true;
    }

    /// <summary>Makes the window repaint its non-client frame after a caption color change.</summary>
    public static void Refresh(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !OperatingSystem.IsWindows()) return;
        Set(hwnd, DwmwaWindowCornerPreference, 2);
    }

    static bool Set(IntPtr hwnd, int attribute, int value)
        => DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(int)) == 0;

    static bool SetColor(IntPtr hwnd, int attribute, string css)
    {
        if (!TryParse(css, out var color)) return false;
        return DwmSetWindowAttribute(hwnd, attribute, ref color, sizeof(int)) == 0;
    }

    /// <summary>DWM colors are <c>0x00BBGGRR</c>.</summary>
    internal static bool TryParse(string css, out int color)
    {
        color = 0;
        var text = css.Trim().TrimStart('#');
        if (text.Length != 6 || !uint.TryParse(text, System.Globalization.NumberStyles.HexNumber, null, out var rgb)) return false;
        var r = (int)(rgb >> 16) & 0xFF;
        var g = (int)(rgb >> 8) & 0xFF;
        var b = (int)rgb & 0xFF;
        color = (b << 16) | (g << 8) | r;
        return true;
    }
}
