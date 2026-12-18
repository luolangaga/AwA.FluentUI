using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

/// <summary>
/// A native file browser used instead of the system open dialog. The Windows dialog is drawn by the OS, so
/// its view switcher cannot be styled, translated or controlled; this panel keeps the whole flow inside the
/// AwAUI tree and works the same on every host (desktop, headless, browser).
/// </summary>
internal sealed partial class FilePickerPanel : Component
{
    static readonly (string Label, string Glyph, Environment.SpecialFolder Folder)[] Places =
    [
        ("主文件夹", "\uE80F", Environment.SpecialFolder.UserProfile),
        ("桌面", "\uE8FC", Environment.SpecialFolder.Desktop),
        ("下载", "\uE896", Environment.SpecialFolder.UserProfile),
        ("文档", "\uE8A5", Environment.SpecialFolder.MyDocuments),
        ("图片", "\uEB9F", Environment.SpecialFolder.MyPictures),
        ("音乐", "\uE8D6", Environment.SpecialFolder.MyMusic),
        ("视频", "\uE714", Environment.SpecialFolder.MyVideos),
    ];

    readonly State<string> _directory = new(Home());
    readonly State<string?> _selected = new((string?)null);
    readonly State<bool> _tiles = new(false);
    readonly State<string?> _error = new((string?)null);

    protected override string ScopedStyleSheet => GalleryStyles.FilePickerCss;

    public FilePickerPanel() { }

    /// <summary>Opens at a specific directory instead of the user profile.</summary>
    public FilePickerPanel(string directory) => _directory.Value = directory;

    /// <summary>Space separated patterns such as "*.mp4;*.mp3"; empty shows every file.</summary>
    public string Filter { get; set; } = "";
    public Action<string>? FilePicked { get; set; }

    static string Home()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return Directory.Exists(profile) ? profile : AppContext.BaseDirectory;
    }

    static string PlacePath((string Label, string Glyph, Environment.SpecialFolder Folder) place)
    {
        if (place.Label == "下载")
        {
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var download = Path.Combine(profile, "Downloads");
            if (Directory.Exists(download)) return download;
        }
        var path = Environment.GetFolderPath(place.Folder);
        return Directory.Exists(path) ? path : Home();
    }

    string[] Patterns() =>
        Filter.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    bool Matches(string file)
    {
        var patterns = Patterns();
        if (patterns.Length == 0) return true;
        var name = Path.GetFileName(file);
        return patterns.Any(p => MatchesPattern(name, p));
    }

    static bool MatchesPattern(string name, string pattern)
    {
        if (pattern.StartsWith("*.", StringComparison.Ordinal) && pattern.IndexOf('*', 1) < 0)
            return name.EndsWith(pattern[1..], StringComparison.OrdinalIgnoreCase);
        return true;
    }

    FileSystemInfo[] Entries(string directory)
    {
        try
        {
            var info = new DirectoryInfo(directory);
            if (!info.Exists) return [];
            return [.. info.EnumerateDirectories().OrderBy(d => d.Name, StringComparer.CurrentCulture),
                    .. info.EnumerateFiles().Where(f => Matches(f.Name)).OrderBy(f => f.Name, StringComparer.CurrentCulture)];
        }
        catch (Exception ex)
        {
            _error.Value = ex.Message;
            return [];
        }
    }

    void Enter(FileSystemInfo info)
    {
        if (info is DirectoryInfo)
        {
            _directory.Value = info.FullName;
            _selected.Value = null;
            _error.Value = null;
        }
        else
        {
            _selected.Value = info.FullName;
        }
    }

    protected override Node Build()
    {
        var entries = Entries(_directory.Value);
        var tiles = _tiles.Value;
        var left = new Div
        {
            Class = "gal-fp-places",
            Children = [.. Places.Select(place => new Button
            {
                Class = "gal-fp-place",
                Key = place.Label,
                AriaLabel = place.Label,
                OnClick = _ => { _directory.Value = PlacePath(place); _selected.Value = null; },
                Children = [
                    new Text(place.Glyph) { Class = "gal-symbol" },
                    new Text(place.Label) { Class = "gal-fp-place-label" }
                ]
            })]
        };

        var right = new Div
        {
            Class = tiles ? "gal-fp-items gal-fp-tiles" : "gal-fp-items",
            Children = [.. entries.Select(info => Entry(info, tiles))]
        };

        var path = new Div
        {
            Class = "gal-fp-path",
            Children = [
                new Button("↑")
                {
                    Class = "gal-fp-up",
                    IsEnabled = Path.GetDirectoryName(_directory.Value) is not null,
                    OnClick = _ => { if (Path.GetDirectoryName(_directory.Value) is { } up) { _directory.Value = up; _selected.Value = null; } }
                },
                new Text(_directory.Value) { Class = "gal-fp-path-text" },
                new Button(_tiles.Value ? "列表" : "平铺")
                {
                    Class = "gal-fp-view",
                    OnClick = _ => _tiles.Value = !_tiles.Peek(),
                }
            ]
        };

        return new Div
        {
            Class = "gal-fp",
            Children = [
                path,
                new Div { Class = "gal-fp-body", Children = [left, right] },
                _error.Value is { Length: > 0 } message ? new Text(message) { Class = "gal-fp-error" } : null,
                new Div
                {
                    Class = "gal-fp-footer",
                    Children = [
                        new Text(_selected.Value is { } file ? Path.GetFileName(file) : "未选择文件") { Class = "gal-fp-selected" },
                        new Button("打开")
                        {
                            Class = "gal-fp-open",
                            IsEnabled = _selected.Value is not null,
                            OnClick = _ => { if (_selected.Value is { } chosen) FilePicked?.Invoke(chosen); }
                        }
                    ]
                }
            ]
        };
    }

    Node Entry(FileSystemInfo info, bool tiles)
    {
        if (info.FullName is not { } fullName) return new Text(info.Name);
        var isDirectory = info is DirectoryInfo;
        var selected = _selected.Value == fullName;
        var button = new Button
        {
            Key = fullName,
            Class = "gal-fp-item" + (selected ? " gal-fp-item-selected" : "") + (tiles ? " gal-fp-tile" : ""),
            AriaLabel = info.Name,
            OnClick = _ => Enter(info),
            Children = [
                new Text(isDirectory ? "\uE8B7" : Glyph(info.Name)) { Class = "gal-fp-icon" },
                new Text(info.Name) { Class = "gal-fp-name" }
            ]
        };
        if (!isDirectory && selected && button.Attributes is { } attributes) attributes["aria-selected"] = "true";
        return button;
    }

    static string Glyph(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".bmp" => "\uEB9F",
        ".mp4" or ".m4v" or ".avi" or ".wmv" or ".mkv" => "\uE714",
        ".mp3" or ".wav" or ".m4a" or ".wma" or ".flac" => "\uE8D6",
        ".cs" or ".js" or ".ts" or ".py" => "\uE943",
        ".md" or ".txt" => "\uE8A5",
        _ => "\uE7C3",
    };
}
