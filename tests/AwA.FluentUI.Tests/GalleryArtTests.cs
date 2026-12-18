using AwA.FluentUI.Gallery;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>Every card must show coloured artwork, matching WinUI Gallery's own artwork set.</summary>
public sealed class GalleryArtTests
{
    [Fact]
    public void EveryEntryResolvesToAnImageNotAGlyph()
    {
        var drawing = new List<string>();
        var placeholder = new List<string>();
        foreach (var entry in GalleryCatalog.All)
        {
            var node = GalleryArt.Illustration(entry, 48);
            if (node is not AwAUI.UI.Image image || image.Source is null)
            {
                drawing.Add(entry.Name);
                continue;
            }
            // The shared placeholder is the WinUI Gallery fallback, but a card should rarely need it.
            if (image.Class.Text.Contains("gal-picture") && image.Source.ToString()?.Contains("Placeholder") == true)
                placeholder.Add(entry.Name);
        }
        Assert.True(drawing.Count == 0, "cards without artwork: " + string.Join(", ", drawing));
        Assert.True(placeholder.Count <= 40, $"placeholder used by {placeholder.Count}: " + string.Join(", ", placeholder));
    }
}
