using System.Text.Json;

namespace AwA.Gallery.Shared;

internal enum VerificationState
{
    NotApplicable,
    Incomplete,
    Verified
}

/// <summary>Gallery acceptance status is separate from implementation/test availability.</summary>
internal static class GalleryVerification
{
    internal const string OriginalMatrixResource = "AwA.Gallery.OriginalParityMatrix.json";
    internal const string IncompleteLabel = "未完成";
    internal const string VerifiedLabel = "已验收";
    internal const string Legend = "“未完成”表示尚未通过完整验收，示例仍可试用。";

    private static readonly Lazy<HashSet<string>> OriginalStrict = new(LoadOriginal);

    // Avalonia has its own acceptance target (AwA behavior and visuals), not the
    // original WinUI parity matrix. Build/headless checks and diagnostic captures
    // are not full control acceptance. Only add invariant IDs here after that gate passes.
    private static readonly HashSet<string> AvaloniaStrict = new(StringComparer.Ordinal);

    internal static VerificationState ForOriginal(string? controlId) =>
        string.IsNullOrWhiteSpace(controlId) ? VerificationState.NotApplicable :
        OriginalStrict.Value.Contains(controlId) ? VerificationState.Verified : VerificationState.Incomplete;

    internal static VerificationState ForAvalonia(string? controlId) =>
        string.IsNullOrWhiteSpace(controlId) ? VerificationState.NotApplicable :
        AvaloniaStrict.Contains(controlId) ? VerificationState.Verified : VerificationState.Incomplete;

    internal static string? Label(VerificationState state) => state switch
    {
        VerificationState.Incomplete => IncompleteLabel,
        VerificationState.Verified => VerifiedLabel,
        _ => null,
    };

    internal static string? Description(VerificationState state) =>
        Label(state) is { } label ? $"验收状态：{label}" : null;

    private static HashSet<string> LoadOriginal()
    {
        using var manifest = typeof(GalleryVerification).Assembly.GetManifestResourceStream(OriginalMatrixResource);
        return ReadOriginalStrict(manifest);
    }

    internal static HashSet<string> ReadOriginalStrict(Stream? manifest)
    {
        var strict = new HashSet<string>(StringComparer.Ordinal);
        if (manifest is null) return strict;

        try
        {
            using var json = JsonDocument.Parse(manifest);
            var document = json.RootElement;
            if (document.ValueKind != JsonValueKind.Object ||
                !document.TryGetProperty("format", out var version) || version.ValueKind != JsonValueKind.Number ||
                !version.TryGetInt32(out int format) || format != 1 ||
                !document.TryGetProperty("entries", out var entries) || entries.ValueKind != JsonValueKind.Array)
                return strict;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Object ||
                    !entry.TryGetProperty("entry", out var name) || name.ValueKind != JsonValueKind.String ||
                    name.GetString() is not { Length: > 0 } id)
                    continue;
                if (!seen.Add(id))
                {
                    strict.Remove(id);
                    continue;
                }

                // Never equate subsection evidence, diagnostic static captures, or
                // successful motion experiments with the matrix's explicit overall pass.
                if (entry.TryGetProperty("strictPass", out var accepted) && accepted.ValueKind == JsonValueKind.True)
                    strict.Add(id);
            }
        }
        catch (JsonException)
        {
            strict.Clear();
        }

        return strict;
    }
}
