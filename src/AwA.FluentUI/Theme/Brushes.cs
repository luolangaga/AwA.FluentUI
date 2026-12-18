using System.Globalization;
using AwAUI;
using AwAUI.Controls;
using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>Horizontal placement of a child inside its container.</summary>
public enum HorizontalAlignment { Left, Center, Right, Stretch }

/// <summary>Vertical placement of a child inside its container.</summary>
public enum VerticalAlignment { Top, Center, Bottom, Stretch }

/// <summary>
/// A native fill description. Unlike the painting brushes in <c>AwAUI.Graphics</c>, these describe a
/// CSS background for a control box, so they compose with layout, borders and the Fluent theme.
/// </summary>
public abstract partial class FluentBrush : ContentControl
{
    public abstract string ToCss();

    protected override Node BuildTemplate() => Apply(new Div
    {
        Style = "background:" + ToCss(),
        Children = BuildContent()
    }, "fw-brush");
}

public sealed partial class SolidColorBrush(string color = "var(--aw-accent)") : FluentBrush
{
    public string Color { get; set; } = color;
    public static SolidColorBrush FromResource(string resourceKey) => new($"var(--{resourceKey})");
    public override string ToCss() => Color;
}

public enum BrushMappingMode { RelativeToBoundingBox, Absolute }

public sealed partial class LinearGradientBrush : FluentBrush
{
    public IReadOnlyList<GradientStop> GradientStops { get; set; } = [new("#60cdff", 0), new("#005fb8", 1)];
    /// <summary>Start point in fractions of the box (0–1) unless <see cref="MappingMode"/> is Absolute.</summary>
    public Point StartPoint { get; set; } = new(0, 0);
    public Point EndPoint { get; set; } = new(1, 1);
    public BrushMappingMode MappingMode { get; set; }

    public override string ToCss()
    {
        var stops = string.Join(",", GradientStops.OrderBy(s => s.Offset).Select(s =>
            FormattableString.Invariant($"{s.Color} {Math.Clamp(s.Offset, 0, 1) * 100:0.##}%")));
        var start = MappingMode == BrushMappingMode.RelativeToBoundingBox ? StartPoint : new Point(0, 0);
        var end = MappingMode == BrushMappingMode.RelativeToBoundingBox ? EndPoint : new Point(1, 1);
        var angle = Math.Atan2(end.Y - start.Y, end.X - start.X) * 180 / Math.PI + 90;
        return FormattableString.Invariant($"linear-gradient({angle:0.##}deg,{stops})");
    }
}

public enum AcrylicKind { Background, InApp, BackgroundAcrylic }

/// <summary>Translucent material with a tint, opacity and a solid fallback for reduced-transparency hosts.</summary>
public sealed partial class AcrylicBrush : FluentBrush
{
    public string TintColor { get; set; } = "var(--aw-surface)";
    public double TintOpacity { get; set; } = .8;
    public string FallbackColor { get; set; } = "var(--aw-surface)";
    public AcrylicKind Kind { get; set; } = AcrylicKind.Background;
    public double BlurAmount { get; set; } = 30;

    public override string ToCss() => FormattableString.Invariant(
        $"color-mix(in srgb, {TintColor} {Math.Clamp(TintOpacity, 0, 1) * 100:0.##}%, transparent)");
}

/// <summary>A single CSS declaration applied by a <see cref="Style"/>.</summary>
public sealed record Setter(string Property, string Value);

/// <summary>
/// A reusable set of declarations. Native AwAUI has no template lookup, so a Style is applied directly to a
/// control's inline declarations, which is where WinUI's local values would win anyway.
/// </summary>
public sealed class Style
{
    public Style(params Setter[] setters) => Setters = setters;
    public IReadOnlyList<Setter> Setters { get; init; }
    public string? BasedOn { get; init; }
    public string ToCss() => string.Join(";", Setters.Select(s => $"{s.Property}:{s.Value}")) + ";";
    public void ApplyTo(AwAUI.Controls.Control control) => control.Style = ToCss() + control.Style.Text;
}

/// <summary>A structural template delegate for templated controls.</summary>
public sealed record ControlTemplate(Func<Control, Node> Build)
{
    public static ControlTemplate Of(Func<Control, Node> build) => new(build);
}

public enum Visibility { Visible, Collapsed }

public static class AlignmentExtensions
{
    public static string ToCss(this HorizontalAlignment value) => value switch
    {
        HorizontalAlignment.Left => "flex-start",
        HorizontalAlignment.Center => "center",
        HorizontalAlignment.Right => "flex-end",
        _ => "stretch",
    };

    public static string ToCss(this VerticalAlignment value) => value switch
    {
        VerticalAlignment.Top => "flex-start",
        VerticalAlignment.Center => "center",
        VerticalAlignment.Bottom => "flex-end",
        _ => "stretch",
    };

    public static void Apply<T>(this Style style, T control) where T : AwAUI.Controls.Control => style.ApplyTo(control);
}

/// <summary>Placement helpers for grid and stack children.</summary>
public static class LayoutAlignment
{
    public static T Align<T>(this T node, HorizontalAlignment horizontal = HorizontalAlignment.Stretch,
        VerticalAlignment vertical = VerticalAlignment.Stretch) where T : ElementNode
    {
        node.Style = (node.Style.Text ?? "") +
            FormattableString.Invariant($";align-self:{horizontal.ToCss()};justify-self:{vertical.ToCss()};");
        return node;
    }
}
