using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>
/// The browser build cannot fall back to system fonts, so every CJK character the Gallery and its shared sample use must
/// exist in the embedded Noto Sans SC subset. Regenerate with tools/collect-chars.mjs + tools/subset-font.py.
/// </summary>
public sealed class FontCoverageTests
{
    [Fact]
    public void GallerySubsetContainsTheChineseCharactersInItsSource()
    {
        var root = FindRepositoryRoot();
        if (root is null) return;

        var covered = File.ReadAllText(Path.Combine(root, "samples", "AwA.FluentUI.Gallery",
            "Shell", "Assets", "NotoSansSC-Gallery.ttf.coverage.txt")).ToHashSet();
        string[] directories = ["samples/AwA.FluentUI.Gallery", "samples/AwA.FluentUI.Gallery.Browser", "samples/AwA.FluentUI.QuickStart", "src/AwA.FluentUI"];
        var missing = directories
            .SelectMany(dir => Directory.EnumerateFiles(Path.Combine(root, dir), "*.*", SearchOption.AllDirectories)
                .Where(path => Path.GetExtension(path) is ".cs" or ".css")
                .Where(path => !Path.GetRelativePath(Path.Combine(root, dir), path)
                    .Split(Path.DirectorySeparatorChar).Any(part => part is "obj" or "bin" or "Assets")))
            .SelectMany(File.ReadAllText)
            .Where(c => c is >= '\u3400' and <= '\u4dbf' or >= '\u4e00' and <= '\u9fff')
            .Where(c => !covered.Contains(c))
            .Distinct()
            .Order()
            .ToArray();
        Assert.True(missing.Length == 0,
            $"Gallery 字库缺少 {missing.Length} 个汉字：{new string(missing)}");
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
