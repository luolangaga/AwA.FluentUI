using UI = AwAUI.UI;
using static AwA.FluentUI.Gallery.GalleryArt;

namespace AwA.FluentUI.Gallery;

// Each detail route owns a fresh preview. Rebuilding the surrounding chrome must not reset it.
internal sealed partial class GalleryPreview(GalleryEntry entry) : UI.Component
{
    protected override UI.Node Build() => entry.Create();
}

internal sealed partial class GallerySource(string code, string title = "C# 示例代码", bool defaultExpanded = true, string copyLabel = "复制代码", bool wrap = false) : UI.Component
{
    readonly UI.State<string> _feedback = new("");
    readonly UI.State<bool> _expanded = new(defaultExpanded);
    IDisposable? _clear;
    protected override void OnUnmount() => _clear?.Dispose();

    async Task CopyAsync()
    {
        var success = false;
        try
        {
            success = Root?.Input.Clipboard is { } clipboard && await clipboard.SetTextAsync(code);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or NotSupportedException)
        {
            // The clipboard may be unavailable while another process owns it.
        }
        if (!IsMounted) return;
        _feedback.Value = success ? "已复制" : "复制失败";
        _clear?.Dispose();
        _clear = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(1800), () => _feedback.Value = "");
    }

    protected override UI.Node Build() => new UI.Div
    {
        Class = "gal-source", Children = [
            new UI.Div { Class = "gal-source-head", Children = [
                new UI.Button
                {
                    Class = "gal-action gal-source-toggle", OnClick = _ => _expanded.Value = !_expanded.Value,
                    Attributes = { ["aria-expanded"] = _expanded.Value ? "true" : "false" },
                    Children = [Symbol(_expanded.Value ? "\uE70E" : "\uE70D"), new UI.Text(title)]
                },
                new UI.Button
                {
                    Class = "gal-action gal-copy", AriaLabel = copyLabel, OnClick = e => _ = CopyAsync(),
                    Children = [new CopyFeedbackIcon { Size = 18, State = _feedback.Value == "已复制" ? "Copied" : "Normal" },
                        new UI.Text(_feedback.Value.Length == 0 ? copyLabel : _feedback.Value) { Attributes = { ["aria-live"] = "polite" } }]
                }
            ] },
            _expanded.Value ? new UI.Div { Class = "gal-code-area", Children = [new UI.Text(code) { Class = wrap ? "gal-code gal-code-wrap" : "gal-code" }] } : null
        ]
    };
}
