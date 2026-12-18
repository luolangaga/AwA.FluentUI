using System.Globalization;
using AwAUI.Controls;
using AwAUI.UI;

namespace AwA.FluentUI;

public enum BackdropKind { Mica, MicaAlt, Acrylic, Solid }

public partial class SystemBackdropElement : ContentControl
{
    public BackdropKind Kind { get; set; } = BackdropKind.Mica;
    /// <summary>Optional backdrop; when set it replaces <see cref="Kind"/>.</summary>
    public SystemBackdrop? SystemBackdrop { get; set; }
    protected override Node BuildTemplate()
    {
        var kind = SystemBackdrop?.Kind ?? Kind;
        var classes = "fw-material fw-" + kind.ToString().ToLowerInvariant();
        var body = new Div { Children = BuildContent() };
        return SystemBackdrop is null ? Apply(body, classes)
            : Apply(new Div { Children = [body], Style = "background:" + SystemBackdrop.ToCss() + ";border-radius:8px" }, classes);
    }
}

/// <summary>A reusable window material description (Mica, acrylic or solid).</summary>
public abstract record SystemBackdrop(BackdropKind Kind, string? TintColor = null, double TintOpacity = .8)
{
    public string ToCss()
    {
        var tint = TintColor is null ? null : FormattableString.Invariant($"color-mix(in srgb, {TintColor} {TintOpacity * 100:0}%, transparent)");
        return Kind switch
        {
            BackdropKind.Mica => "linear-gradient(125deg,var(--aw-bg),var(--aw-surface))",
            BackdropKind.MicaAlt => "linear-gradient(120deg,var(--aw-control-hover),var(--aw-bg))",
            BackdropKind.Acrylic => tint ?? "var(--aw-surface)",
            _ => tint ?? "var(--aw-surface)",
        };
    }
}

public sealed record MicaBackdrop(BackdropKind Kind = BackdropKind.Mica) : SystemBackdrop(Kind);
public sealed record DesktopAcrylicBackdrop(string? TintColor = null, double TintOpacity = .8) : SystemBackdrop(BackdropKind.Acrylic, TintColor, TintOpacity);

public static class SystemBackdropExtensions
{
    /// <summary>Creates the host element for a backdrop description.</summary>
    public static SystemBackdropElement ToElement(this SystemBackdrop backdrop, Node? content = null, string? style = null)
        => new() { SystemBackdrop = backdrop, Kind = backdrop.Kind, Content = content, Style = style ?? "padding:24px;border-radius:8px;min-height:72px" };
}

public sealed partial class ThemeShadow : ContentControl
{
    public float Elevation { get; set; } = 16;
    protected override Node BuildTemplate()
    {
        var depth = Math.Clamp(Elevation, 0, 128);
        return Apply(new Div
        {
            Style = FormattableString.Invariant($"box-shadow:0 {depth/2}px {depth}px rgba(0,0,0,.16), 0 0 2px rgba(0,0,0,.1)"),
            Children = BuildContent()
        }, "fw-shadow");
    }
}

public sealed record GradientStop(string Color, double Offset);

public sealed partial class RadialGradientBrush : ContentControl
{
    public float CenterX { get; set; } = .5f;
    public float CenterY { get; set; } = .5f;
    public IReadOnlyList<GradientStop> GradientStops { get; set; } = [new("#8bd8ff",0), new("#005fb8",1)];
    protected override Node BuildTemplate()
    {
        var stops = string.Join(",", GradientStops.OrderBy(s=>s.Offset).Select(s =>
            FormattableString.Invariant($"{s.Color} {Math.Clamp(s.Offset,0,1)*100}%")));
        return Apply(new Div { Style = FormattableString.Invariant($"background:radial-gradient(ellipse at {CenterX*100}% {CenterY*100}%,{stops})"), Children = BuildContent() }, "fw-gradient");
    }
}

public sealed partial class DesignResourceTable : Control
{
    public IReadOnlyList<string> Resources { get; set; } = ["TextFillColorPrimaryBrush", "TextFillColorSecondaryBrush", "AccentFillColorDefaultBrush", "SystemFillColorSuccessBrush", "SystemFillColorCautionBrush", "SystemFillColorCriticalBrush"];
    protected override Node Build() => Apply(new Div
    {
        Children = [.. Resources.Select(name => new Div
        {
            Key = name, Class="fw-color-row", Children = [new Div { Style = $"background-color:var(--{name});width:32px;height:32px;border-radius:4px;" }, new Text(name)]
        })]
    }, "fw-resource-table");
}
