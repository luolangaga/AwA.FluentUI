using System.Collections;
using System.Collections.ObjectModel;
using AwAUI.Controls;
using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>A CSS custom-property reference resolved by the window theme.</summary>
public sealed record StaticResource(string Key)
{
    public string Css => $"var(--{Key})";
    public override string ToString() => Css;
    public static implicit operator string(StaticResource resource) => resource.Css;
}

/// <summary>
/// A keyed set of theme-aware values. Values are published as CSS custom properties on the control that
/// hosts the dictionary, so every descendant resolves them like a WinUI resource lookup.
/// </summary>
public sealed class ResourceDictionary : IEnumerable<KeyValuePair<string, string>>
{
    readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

    public ResourceDictionary() { }
    public ResourceDictionary(IEnumerable<KeyValuePair<string, string>> values)
    {
        foreach (var pair in values) _values[pair.Key] = pair.Value;
    }

    public string? Theme { get; set; }
    public ResourceDictionary? MergedWith { get; set; }
    public int Count => _values.Count;
    public string this[string key] { get => _values[key]; set => _values[key] = value; }
    public bool ContainsKey(string key) => _values.ContainsKey(key);
    public bool TryGetValue(string key, out string value) => _values.TryGetValue(key, out value!);
    public StaticResource Resource(string key) => new(key);
    public void Add(string key, string value) => _values[key] = value;
    public bool Remove(string key) => _values.Remove(key);
    public void Clear() => _values.Clear();

    public string ToCss()
    {
        var declarations = MergedWith is null ? _values : MergedWith._values.Concat(_values)
            .GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.Last().Value);
        return string.Join(";", declarations.Select(p => $"--{p.Key}:{p.Value}"));
    }

    public IEnumerator<KeyValuePair<string, string>> GetEnumerator() => _values.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>Hosts a resource dictionary as a CSS variable scope for its content.</summary>
public sealed partial class ResourceScope(ResourceDictionary resources) : ContentControl
{
    public ResourceDictionary Resources { get; set; } = resources;

    protected override Node BuildTemplate() => Apply(new Div
    {
        Style = Resources.ToCss(),
        Children = BuildContent()
    }, "fw-resource-scope");
}

/// <summary>Reads the current value of a theme resource for display or for native painting.</summary>
public static class ThemeResources
{
    public static string Brush(string key) => $"var(--{key})";
    public static readonly string[] FluentPaintKeys =
    [
        "TextFillColorPrimaryBrush", "TextFillColorSecondaryBrush", "TextFillColorTertiaryBrush",
        "AccentFillColorDefaultBrush", "AccentFillColorSecondaryBrush", "AccentFillColorTertiaryBrush",
        "ControlFillColorDefaultBrush", "ControlFillColorSecondaryBrush", "ControlFillColorTertiaryBrush",
        "ControlStrokeColorDefaultBrush", "ControlStrokeColorSecondaryBrush",
        "SystemFillColorSuccessBrush", "SystemFillColorCautionBrush", "SystemFillColorCriticalBrush",
    ];
}
