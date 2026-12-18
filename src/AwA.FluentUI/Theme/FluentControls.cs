using AwAUI.Css;
using AwAUI.Themes.Fluent;
using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>Per-window native style registration. No global theme or control state.</summary>
public static class FluentControls
{
    static readonly Lazy<StyleSheet[]> Sheets = new(() =>
    {
        var assembly = typeof(FluentControls).Assembly;
        return assembly.GetManifestResourceNames()
            .Where(n => n.EndsWith(".css", StringComparison.Ordinal))
            .OrderBy(n => n.Contains(".Theme.") ? 0 : 1).ThenBy(n => n, StringComparer.Ordinal)
            .Select(name =>
            {
                using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
                return StyleSheet.Parse(reader.ReadToEnd(), name);
            }).ToArray();
    });

    public static UIHost UseFluentUI(this UIHost host)
    {
        host.UseFluentTheme();
        foreach (var sheet in Sheets.Value)
            if (!host.Pipeline.StyleEngine.StyleSheets.Any(item => ReferenceEquals(item.Sheet, sheet)))
                host.AddStyleSheet(sheet);
        return host;
    }
}
