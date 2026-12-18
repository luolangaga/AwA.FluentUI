using System.Globalization;

namespace AwA.FluentUI;

/// <summary>
/// WinUI motion tokens. Durations and curves match the Fluent Design motion spec so native transitions can
/// reference the same values as the stylesheet.
/// </summary>
public static class Motion
{
    public const int FastMs = 83;
    public const int NormalMs = 167;
    public const int SlowMs = 250;
    public const int EmphasisMs = 333;

    public const string Decelerate = "cubic-bezier(0,0,0,1)";
    public const string Accelerate = "cubic-bezier(1,0,1,1)";
    public const string Standard = "cubic-bezier(0.8,0,0.2,1)";
    public const string PointToPoint = "cubic-bezier(0.55,0.55,0,1)";

    /// <summary>Hover and press feedback.</summary>
    public static string Fast(string properties = "background-color,color") => Transition(properties, FastMs, Decelerate);

    /// <summary>State changes such as expanding, selecting or opening.</summary>
    public static string Normal(string properties) => Transition(properties, NormalMs, Decelerate);

    /// <summary>Page and pane movement.</summary>
    public static string Slow(string properties) => Transition(properties, SlowMs, Standard);

    /// <summary>Emphasized entrance.</summary>
    public static string Emphasis(string properties) => Transition(properties, EmphasisMs, Standard);

    public static string Inline(Func<string, string> transition) => transition("all");

    static string Transition(string properties, int durationMs, string easing)
        => string.Join(", ", properties.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(property => FormattableString.Invariant($"{property} {durationMs}ms {easing}")));


    internal static string Seconds(int milliseconds) => (milliseconds / 1000d).ToString("0.###", CultureInfo.InvariantCulture) + "s";
}
