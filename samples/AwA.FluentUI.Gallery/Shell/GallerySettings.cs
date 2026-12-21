using System.Reflection;
using AwAUI.Themes.Fluent;
using UI = AwAUI.UI;
using static AwA.FluentUI.Gallery.GalleryArt;

namespace AwA.FluentUI.Gallery;

public sealed partial class GalleryView
{
    static readonly (FluentThemeVariant Value, string Label)[] ThemeChoices =
    [
        (FluentThemeVariant.Light, "浅色"), (FluentThemeVariant.Dark, "深色"),
        (FluentThemeVariant.System, "跟随系统"), (FluentThemeVariant.HighContrast, "高对比度")
    ];
    static readonly (GalleryMaterial Value, string Label)[] BackdropChoices =
    [
        (GalleryMaterial.Mica, "云母（Mica）"), (GalleryMaterial.MicaAlt, "云母变体（Mica Alt）"),
        (GalleryMaterial.Acrylic, "桌面亚克力"), (GalleryMaterial.Solid, "纯色")
    ];

    readonly UI.State<GalleryMaterial> _material = new(GalleryMaterial.Solid);
    readonly UI.State<bool> _nativeMaterial = new(false);
    readonly UI.State<bool> _materialFallback = new(false);
    readonly UI.State<bool> _topNavigation = new(false);
    readonly UI.State<bool> _soundExpanded = new(false);
    readonly UI.State<bool> _aboutExpanded = new(false);
    readonly UI.State<string> _aboutFeedback = new("");
    internal bool UsePlatformChrome { get; set; }
    internal bool SystemCaptionInput { get; set; }
    internal bool ShowWindowCaptionButtons { get; set; } = true;
    Func<GalleryMaterial, bool>? _applyMaterial;
    Action<GalleryPreferences>? _saveSettings;

    internal void ConfigureSettings(GalleryPreferences preferences,
        Func<GalleryMaterial, bool>? applyMaterial, Action<GalleryPreferences>? saveSettings)
    {
        _theme.Value = preferences.Theme;
        _topNavigation.Value = preferences.TopNavigation;
        _material.Value = applyMaterial is null ? GalleryMaterial.Solid : preferences.Material;
        _applyMaterial = applyMaterial;
        _saveSettings = saveSettings;
    }

    internal void RefreshWindowMaterial()
    {
#if AWAUI_NATIVE_WINDOW_THEME
        if (UsePlatformChrome && HostWindow is { } window)
            window.Theme = _theme.Peek() switch
            {
                FluentThemeVariant.Dark => AwAUI.Platform.WindowTheme.Dark,
                FluentThemeVariant.Light => AwAUI.Platform.WindowTheme.Light,
                _ => AwAUI.Platform.WindowTheme.System,
            };
#endif
        if (_applyMaterial is not { } apply) return;
        var selected = _material.Peek();
        bool highContrast = _theme.Peek() == FluentThemeVariant.HighContrast ||
            (_theme.Peek() == FluentThemeVariant.System && Appearance.IsHighContrast);
        bool accepted = apply(highContrast ? GalleryMaterial.Solid : selected);
        bool showNative = accepted && !highContrast && selected != GalleryMaterial.Solid;
        // :root[data-aw-fluent] otherwise paints an opaque host background behind the
        // transparent Gallery and window-shell layers, hiding the actual DWM material.
        Root?.RootElement.SetStyleOverride("background-color", showNative ? "transparent" : null);
        _nativeMaterial.Value = showNative;
        _materialFallback.Value = !accepted && selected != GalleryMaterial.Solid;
    }

    void SaveSettings() => _saveSettings?.Invoke(new(_theme.Peek(), _material.Peek(), _topNavigation.Peek()));

    void SetMaterial(GalleryMaterial material)
    {
        if (_applyMaterial is null || _material.Peek() == material) return;
        _material.Value = material;
        RefreshWindowMaterial();
        SaveSettings();
    }

    WindowBackdrop ChromeBackdrop => _material.Value switch
    {
        GalleryMaterial.Mica when _nativeMaterial.Value => WindowBackdrop.Mica,
        GalleryMaterial.MicaAlt when _nativeMaterial.Value => WindowBackdrop.Tabbed,
        GalleryMaterial.Acrylic when _nativeMaterial.Value => WindowBackdrop.Acrylic,
        _ => WindowBackdrop.None
    };

    const string ProjectRepository = "https://github.com/luolangaga/AwA.FluentUI";
    const string CloneCommand = "git clone " + ProjectRepository + ".git";

    static readonly string GalleryVersion = VersionLabel();
    static string VersionLabel()
    {
        var assembly = typeof(GalleryView).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return version?.Split('+', 2)[0] ?? assembly.GetName().Version?.ToString() ?? "";
    }

    void SetTopNavigation(bool top)
    {
        if (_topNavigation.Peek() == top) return;
        _topNavigation.Value = top;
        SaveSettings();
    }

    async Task CopyCloneCommand()
    {
        bool copied = false;
        try
        {
            copied = Root?.Input.Clipboard is { } clipboard && await clipboard.SetTextAsync(CloneCommand);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException) { }
        if (IsMounted) _aboutFeedback.Value = copied ? "已复制" : "复制失败";
    }

    async Task OpenSettingsLink(Uri uri)
    {
        bool opened = false;
        try
        {
            opened = Root?.Platform.Launcher is { } launcher && launcher.CanLaunchUri(uri) && await launcher.LaunchUriAsync(uri);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException) { }
        if (IsMounted) _aboutFeedback.Value = opened ? "" : "无法打开链接";
    }

    HyperlinkButton AboutLink(string title, string url) => new(title, url)
    {
        Class = "gal-settings-about-link",
        OnNavigate = uri => _ = OpenSettingsLink(uri),
    };

    UI.Node AboutSettings() => new Expander
    {
        AriaLabel = "关于 AwA.FluentUI Gallery",
        Class = "gal-settings-about gal-settings-expander",
        Header = "AwA.FluentUI Gallery",
        HeaderIcon = Logo(20),
        Description = "由 AwAUI 原生渲染。",
        HeaderControls = new UI.Text(GalleryVersion) { Class = "gal-muted gal-settings-version" },
        IsExpanded = _aboutExpanded.Value,
        IsExpandedChanged = isOpen => _aboutExpanded.Value = isOpen,
        Padding = 0,
        Content = new UI.Div
        {
            Class = "gal-settings-list gal-settings-about-list",
            Children =
            [
                new SettingsCard
                {
                    Class = "gal-settings-card",
                    Header = "复制 Git 命令",
                    AriaLabel = "复制 Git 命令",
                    HeaderIcon = Symbol("\uE943"),
                    Content = new UI.Text(CloneCommand) { Class = "gal-settings-clone gal-muted" },
                    ActionIcon = Symbol("\uE8C8"),
                    IsClickEnabled = true,
                    Click = e => _ = CopyCloneCommand()
                },
                Card("问题反馈", null, "\uE946", AboutLink("打开 GitHub Issues", ProjectRepository + "/issues")),
                new SettingsCard
                {
                    Class = "gal-settings-card",
                    Header = "依赖和参考",
                    HeaderIcon = Symbol("\uE8A7"),
                    ContentAlignment = SettingsCardContentAlignment.Vertical,
                    Content = new UI.Div
                    {
                        Class = "gal-settings-reference-links",
                        Children =
                        [
                            AboutLink("AwAUI", "https://github.com/AwAUI/AwAUI"),
                            AboutLink("WinUI Gallery", "https://github.com/microsoft/WinUI-Gallery"),
                            AboutLink("Windows Community Toolkit", "https://github.com/CommunityToolkit/Windows"),
                            AboutLink("AwA.FluentUI", ProjectRepository)
                        ]
                    }
                },
                _aboutFeedback.Value.Length == 0 ? null : new UI.Text(_aboutFeedback.Value)
                {
                    Class = "gal-settings-feedback gal-muted",
                    Attributes = { ["aria-live"] = "polite" }
                }
            ]
        }
    };

    UI.Node SoundSettings() => new Expander
    {
        AriaLabel = "声音",
        Class = "gal-settings-expander gal-settings-sound",
        Header = "声音",
        HeaderIcon = Symbol("\uEC4F"),
        Description = "当前版本不支持控件声音反馈。",
        HeaderControls = new ToggleSwitch
        {
            Id = "gallery-settings-sound",
            AriaLabel = "控件声音反馈",
            IsEnabled = false,
            IsOn = false,
            OffContent = "关闭",
        },
        IsExpanded = _soundExpanded.Value,
        IsExpandedChanged = isOpen => _soundExpanded.Value = isOpen,
        Padding = 0,
        Content = Card("空间音效", "此功能需要控件声音支持。", "\uE767")
    };

    static UI.Node Section(string title) => new UI.Text(title) { Class = "gal-settings-section" };
    static SettingsCard Card(string title, string? description, string glyph, UI.Node? content = null) => new()
    {
        Class = "gal-settings-card",
        Header = title,
        HeaderIcon = Symbol(glyph),
        Description = description,
        Content = content,
    };

    UI.Node Settings()
    {
        var theme = new ComboBox(ThemeChoices.Select(choice => choice.Label).ToArray())
        {
            Id = "gallery-settings-theme",
            AriaLabel = "应用主题",
            Class = "gal-setting-choice gal-theme-choice",
            SelectedIndex = Array.FindIndex(ThemeChoices, choice => choice.Value == _theme.Value),
            SelectedIndexChanged = index =>
            {
                if ((uint)index < (uint)ThemeChoices.Length && ThemeChoices[index].Value != _theme.Peek())
                    SetTheme(ThemeChoices[index].Value);
            },
        };
        var navigationStyle = new ComboBox("左侧", "顶部")
        {
            Id = "gallery-settings-navigation-style",
            AriaLabel = "导航方式",
            Class = "gal-setting-choice gal-navigation-choice",
            SelectedIndex = _topNavigation.Value ? 1 : 0,
            SelectedIndexChanged = index => { if (index is 0 or 1) SetTopNavigation(index == 1); }
        };
        var material = new ComboBox(BackdropChoices.Select(choice => choice.Label).ToArray())
        {
            Id = "gallery-settings-material",
            AriaLabel = "窗口材质",
            Class = "gal-setting-choice",
            IsEnabled = _applyMaterial is not null,
            SelectedIndex = Array.FindIndex(BackdropChoices, choice => choice.Value == _material.Value),
            SelectedIndexChanged = index =>
            {
                if ((uint)index < (uint)BackdropChoices.Length) SetMaterial(BackdropChoices[index].Value);
            },
        };
        string materialHint = _applyMaterial is null
            ? "此环境不支持系统窗口材质，使用纯色。"
            : _materialFallback.Value
                ? "系统未能应用所选材质，当前使用纯色。"
                : "更改导航和内容区域的系统材质。效果随 Windows 透明设置变化，高对比度使用纯色。";
        return new UI.Div
        {
            Class = "gal-page gal-settings-page",
            Children =
            [
                new UI.Text("设置") { Class = "gal-title gal-settings-title" },
                new UI.Div
                {
                    Class = "gal-settings-list",
                    Children =
                    [
                        Section("外观和行为"),
                        Card("应用主题", "选择应用显示的颜色模式。", "\uE790", theme),
                        Card("导航方式", null, "\uF594", navigationStyle),
                        Card("窗口材质", materialHint, "\uE7C4", material),
                        SoundSettings(),
                        Card("管理示例", "清除最近查看或收藏的示例。", "\uE8A9", new UI.Div
                        {
                            Class = "gal-settings-actions",
                            Children =
                            [
                                new Button("清除最近记录")
                                {
                                    IsEnabled = _history.Recent.Count > 0,
                                    OnClick = _ => { _history.ClearRecent(); Invalidate(); }
                                },
                                new Button("移除全部收藏")
                                {
                                    IsEnabled = _history.Favorites.Count > 0,
                                    OnClick = _ => { _history.ClearFavorites(); Invalidate(); }
                                },
                            ]
                        }),
                        Section("关于"),
                        AboutSettings()
                    ]
                }
            ]
        };

    }
}
