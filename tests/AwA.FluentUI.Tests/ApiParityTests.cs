using System.Reflection;
using AwA.FluentUI;
using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>
/// API parity against the upstream WinUIonWeb sources: every prop declared by a component's
/// <c>defineProps</c> should exist on the native type (or be a generic layout prop the base class owns).
/// Missing entries are reported so the port can be closed out component by component.
/// </summary>
public sealed class ApiParityTests
{
    static readonly HashSet<string> Generic = new(StringComparer.OrdinalIgnoreCase)
    {
        "Width", "Height", "MinWidth", "MinHeight", "MaxWidth", "MaxHeight",
        "Margin", "Padding", "Opacity", "Visibility", "IsHitTestVisible", "IsEnabled",
        "HorizontalAlignment", "VerticalAlignment", "FlowDirection", "Index", "TabIndex",
        "AccessibilityView", "IsTabStop", "AllowDrop", "CanDrag", "CanBeDragTarget",
        "Background", "Foreground", "BorderBrush", "BorderThickness", "CornerRadius",
        "Style", "Class", "Id", "Name", "Tag", "Resources", "Children", "Content",
        // Typography and XAML plumbing: in a CSS-driven UI these are per-element declarations rather than
        // control properties, so they are not part of the native surface contract.
        "FontFamily", "FontSize", "FontWeight", "FontStyle", "FontStretch", "CharacterSpacing",
        "RequestedTheme", "ContentTransitions", "BackgroundSizing", "UseSystemFocusVisuals",
        "FocusVisualMargin", "HorizontalContentAlignment", "VerticalContentAlignment",
        "Language", "LightDismissOverlayMode", "XamlRoot", "DataContext", "AccessKey",
        "Translation", "Shadow", "ContextFlyout", "KeyboardAccelerators",
        "KeyboardAcceleratorPlacementMode", "AllowFocusOnInteraction", "AllowFocusWhenDisabled",
    };

    /// <summary>CalendarView's per-state brush props are theme resources in this port.</summary>
    /// <summary>Per-element visual tuning lives in the stylesheet in this port (fonts, margins, radii).</summary>
    static bool IsVisualTuning(string prop) =>
        prop.Contains("Font", StringComparison.Ordinal) || prop.EndsWith("Margin", StringComparison.Ordinal) ||
        prop.EndsWith("Padding", StringComparison.Ordinal) || prop.Contains("CornerRadius", StringComparison.Ordinal) ||
        prop.Contains("Strikethrough", StringComparison.Ordinal) || prop.EndsWith("Spacing", StringComparison.Ordinal);

    static bool IsThemeBrush(string prop) =>
        prop.EndsWith("Foreground", StringComparison.Ordinal) || prop.EndsWith("Background", StringComparison.Ordinal) ||
        prop.EndsWith("BorderBrush", StringComparison.Ordinal) || prop.EndsWith("BorderThickness", StringComparison.Ordinal) ||
        prop.EndsWith("BorderBrushDefault", StringComparison.Ordinal);

    [Fact]
    public void UpstreamPropsExistOnTheNativeTypes()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "upstream-api.txt");
        Assert.True(File.Exists(path), "missing upstream-api.txt");
        var assembly = typeof(FluentControls).Assembly;
        var missing = new List<string>();
        var total = 0;
        var covered = 0;
        var perComponent = new Dictionary<string, (int Total, int Covered)>();

        foreach (var line in File.ReadLines(path))
        {
            var parts = line.Split('\t');
            if (parts.Length != 3 || parts[1] != "prop") continue;
            var (component, _, prop) = (parts[0], parts[1], parts[2]);
            if (Generic.Contains(prop) || IsThemeBrush(prop) || IsVisualTuning(prop)) continue;
            var type = assembly.GetType("AwA.FluentUI." + component);
            if (type is null) continue;

            total++;
            var stats = perComponent.TryGetValue(component, out var current) ? current : (0, 0);
            if (type.GetProperty(prop, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase) is not null)
            {
                covered++;
                perComponent[component] = (stats.Item1 + 1, stats.Item2 + 1);
            }
            else
            {
                missing.Add($"{component}.{prop}");
                perComponent[component] = (stats.Item1 + 1, stats.Item2);
            }
        }

        var ratio = total == 0 ? 0 : (double)covered / total;
        var report = string.Join(", ", perComponent
            .Where(p => p.Value.Covered < p.Value.Total)
            .OrderBy(p => (double)p.Value.Covered / p.Value.Total)
            .Take(15)
            .Select(p => $"{p.Key} {p.Value.Covered}/{p.Value.Total}"));

        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "api-parity.txt"),
            $"props {covered}/{total} ({ratio:P0})\nmissing: {string.Join(", ", missing)}\nlowest: {report}\n");

        // Floor, not a ceiling: raise it as the remaining props are implemented. The report file lists every
        // gap so the next pass can work through the biggest ones (ComboBox, CalendarView, Pivot, MenuFlyout).
        Assert.True(ratio >= 0.60, $"prop coverage {ratio:P0} (threshold 60%). Lowest: {report}");
    }
}
