using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>
/// The browser build cannot fall back to system fonts, so every CJK character the documentation uses must
/// exist in the embedded Noto Sans SC subset. Regenerate with tools/collect-chars.mjs + tools/subset-font.py.
/// </summary>
public sealed class FontCoverageTests
{
    [Fact]
    public void EmbeddedFontCoversEveryCharacterTheDocsUse()
    {
        var coveragePath = Path.Combine(AppContext.BaseDirectory, "FontCoverage.txt");
        Assert.True(File.Exists(coveragePath), "missing font coverage snapshot");
        var covered = File.ReadAllText(coveragePath).ToHashSet();

        var root = FindRepositoryRoot();
        if (root is null) return; // source checkout not available (packaged test run)

        var used = new HashSet<char>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "samples", "AwA.FluentUI.Docs.Core"), "*.cs")
            .Concat(Directory.EnumerateFiles(Path.Combine(root, "samples", "AwA.FluentUI.Docs"), "*.cs")))
            foreach (var character in File.ReadAllText(file))
                if (character is >= '\u4e00' and <= '\u9fff') used.Add(character);

        var missing = used.Where(c => !covered.Contains(c)).OrderBy(c => c).ToArray();
        Assert.True(missing.Length == 0,
            $"the font subset is missing {missing.Length} characters: {new string(missing)} — regenerate the subset");
    }

    static string? FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "AwA.FluentUI.slnx"))) return directory.FullName;
            directory = directory.Parent;
        }
        return null;
    }
}
