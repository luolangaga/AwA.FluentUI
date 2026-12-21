using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

public sealed record GalleryEntry(string Category, string Name, string Description, Func<Node> Create, string Code, string? MarkupCode = null);

public static class GalleryCatalog
{
    /// <summary>
    /// Every example. Sources are enumerated defensively: a demo a trimmed WebAssembly build cannot
    /// materialise (missing reflection metadata, no file system) must not take the whole gallery down.
    /// </summary>
    public static IReadOnlyList<GalleryEntry> All { get; } =
    [
        .. Safe(InputExamples.All),
        .. Safe(CollectionExamples.All),
        .. Safe(EditorExamples.All),
        .. Safe(FeedbackExamples.All),
        .. Safe(LayoutExamples.All),
        .. Safe(NavigationExamples.All),
        .. Safe(MediaExamples.All),
        .. Safe(ExtraExamples.All),
        .. Safe(VisualExamples.All),
    ];

    /// <summary>Examples skipped because their source threw while enumerating (diagnostics only).</summary>
    public static int Skipped { get; private set; }

    static IEnumerable<GalleryEntry> Safe(Func<IEnumerable<GalleryEntry>> factory)
    {
        IEnumerator<GalleryEntry> enumerator;
        try { enumerator = factory().GetEnumerator(); }
        catch (Exception) { Skipped++; yield break; }
        while (true)
        {
            GalleryEntry current;
            try
            {
                if (!enumerator.MoveNext()) break;
                current = enumerator.Current;
            }
            catch (Exception) { Skipped++; break; }
            yield return current;
        }
    }
}
