using System.Globalization;

namespace AwA.FluentUI;

/// <summary>Color math used to derive accent states from the Windows accent color.</summary>
public static class FluentColor
{
    /// <summary>Mixes a <c>#RRGGBB</c> color toward white (positive) or black (negative), like WinUI's accent shades.</summary>
    public static string Blend(string hex, double amount)
    {
        if (!TryParse(hex, out var r, out var g, out var b)) return hex;
        byte Mix(int channel) => (byte)Math.Clamp((int)Math.Round(channel + (amount >= 0 ? (255 - channel) * amount : channel * amount)), 0, 255);
        return Format(Mix(r), Mix(g), Mix(b));
    }

    /// <summary>Returns an <c>#RRGGBBAA</c> color at the given opacity.</summary>
    public static string WithAlpha(string hex, double alpha)
    {
        if (!TryParse(hex, out var r, out var g, out var b)) return hex;
        var a = (byte)Math.Clamp((int)Math.Round(Math.Clamp(alpha, 0, 1) * 255), 0, 255);
        return Format(r, g, b) + a.ToString("X2", CultureInfo.InvariantCulture);
    }

    /// <summary>Picks the readable text color for a background, as WinUI does for accent fills.</summary>
    public static string ContrastText(string background)
    {
        if (!TryParse(background, out var r, out var g, out var b)) return "#FFFFFF";
        var luminance = (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255;
        return luminance > 0.55 ? "#000000" : "#FFFFFF";
    }

    static string Format(byte r, byte g, byte b)
        => string.Create(CultureInfo.InvariantCulture, $"#{r:X2}{g:X2}{b:X2}");

    static bool TryParse(string hex, out byte r, out byte g, out byte b)
    {
        r = g = b = 0;
        if (string.IsNullOrEmpty(hex)) return false;
        var text = hex.TrimStart('#');
        if (text.Length != 6 || !uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value)) return false;
        r = (byte)((value >> 16) & 0xFF);
        g = (byte)((value >> 8) & 0xFF);
        b = (byte)(value & 0xFF);
        return true;
    }
}
