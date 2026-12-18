using AwAUI.Controls;
using AwAUI.Themes.Fluent;
using AwAUI.UI;
using UI = AwAUI.UI;

namespace AwA.FluentUI.Docs;

/// <summary>
/// The documentation shell: a header, a sectioned navigation rail and a scrolling article.
/// Everything is drawn by AwAUI, including the code samples and the live component playground.
/// </summary>
public sealed partial class DocsApp : UI.Component
{
    public enum Doc { Intro, Install, QuickStart, Theming, Motion, Window, Demos, Fidelity, Controls, Control, Gallery, License }

    sealed record Route(Doc Page, string? Control = null);

    readonly UI.State<Route> _route = new(new Route(Doc.Intro));
    readonly UI.State<FluentThemeVariant> _theme = new(FluentThemeVariant.System);
    readonly UI.State<string> _filter = new("");
    readonly UI.Ref<UI.Element> _search = new();
    bool _dark;

    /// <summary>Render backend shown in the header so a slow page can be diagnosed at a glance.</summary>
    public static string RendererLabel { get; set; } = "software";
    public static string PixelRatioLabel { get; set; } = "1";

    /// <summary>Article shown on first mount; the browser host sets it from <c>?page=</c>.</summary>
    public Doc StartPage { get; set; } = Doc.Intro;

    protected override string ScopedStyleSheet => ShellStyles;

    protected override void OnMount()
    {
        if (StartPage != Doc.Intro) _route.Value = new Route(StartPage);
        ApplyTheme();
    }

    /// <summary>Maps a <c>?page=</c> slug to an article; unknown slugs fall back to the overview.</summary>
    public static Doc PageFromSlug(string slug) => slug.ToLowerInvariant() switch
    {
        "install" => Doc.Install,
        "quickstart" => Doc.QuickStart,
        "theming" => Doc.Theming,
        "motion" => Doc.Motion,
        "window" => Doc.Window,
        "demos" => Doc.Demos,
        "fidelity" => Doc.Fidelity,
        "controls" => Doc.Controls,
        "gallery" => Doc.Gallery,
        "license" => Doc.License,
        _ => Doc.Intro,
    };

    void ApplyTheme()
    {
        var appearance = SystemAppearance.Current();
        var variant = _theme.Peek() switch
        {
            FluentThemeVariant.System => appearance.IsDark ? FluentThemeVariant.Dark : FluentThemeVariant.Light,
            var explicitVariant => explicitVariant,
        };
        _dark = variant is FluentThemeVariant.Dark or FluentThemeVariant.HighContrast;
        if (Root is { } root)
        {
            FluentTheme.SetVariant(root, variant);
            var accent = appearance.AccentColor;
            root.RootElement.SetStyleOverride("--aw-accent", accent);
            root.RootElement.SetStyleOverride("--aw-focus", accent);
            root.RootElement.SetStyleOverride("--aw-accent-hover", FluentColor.Blend(accent, _dark ? 0.12 : -0.10));
            root.RootElement.SetStyleOverride("--aw-accent-pressed", FluentColor.Blend(accent, _dark ? -0.08 : -0.20));
        }
        Invalidate();
    }

    void SetTheme(FluentThemeVariant variant)
    {
        _theme.Value = variant;
        ApplyTheme();
    }

    void Go(Doc page, string? control = null) => _route.Value = new Route(page, control);

    protected override UI.Node Build()
    {
        var route = _route.Value;
        return new UI.Div
        {
            Class = "docs-root",
            Children = [Header(), new UI.Div { Class = "docs-body", Children = [Rail(route), Surface(route)] }, new WindowResizeGrips()]
        };
    }

    // ---------------------------------------------------------------- header
    UI.Node Header() => new UI.Div
    {
        Class = "docs-header",
        Children = [
            new UI.Div { Class = "docs-brand", Children = [Logo(), new UI.Text("AwA.FluentUI") { Class = "docs-brand-name" }] },
            new UI.Text(DocsCatalog.Version) { Class = "docs-pill-soft" },
            new UI.Text($"{RendererLabel} · {PixelRatioLabel}x") { Class = "docs-pill-soft" },
            new UI.Div { Class = "docs-spacer" },
            new TextBox
            {
                Class = "docs-search", Ref = _search, AriaLabel = "搜索控件",
                PlaceholderText = "搜索控件 (Ctrl+F)", Text = _filter.Peek(),
                TextChanged = value => { _filter.Value = value; if (_route.Peek().Page != Doc.Controls) Go(Doc.Controls); }
            },
            IconButton(_dark ? "切换到浅色" : "切换到深色", _dark ? "\uE706" : "\uE708",
                () => SetTheme(_dark ? FluentThemeVariant.Light : FluentThemeVariant.Dark)),
            IconButton("跟随系统主题", "\uE7F4", () => SetTheme(FluentThemeVariant.System)),
            IconButton("许可与致谢", "\uE946", () => Go(Doc.License)),
        ]
    };

    UI.Node Logo() => new UI.Div
    {
        Class = "docs-logo",
        Children = [new UI.Text("\uE8F1") { Class = "docs-symbol" }]
    };

    UI.Button IconButton(string label, string glyph, Action run) => new()
    {
        Class = "docs-icon-button", AriaLabel = label, OnClick = _ => run(),
        Children = [new UI.Text(glyph) { Class = "docs-symbol" }]
    };

    // ------------------------------------------------------------------ rail
    UI.Node Rail(Route current)
    {
        var nodes = new NodeList();
        nodes.Add(new UI.Text("开始") { Class = "docs-nav-section" });
        foreach (var (page, label, glyph) in new (Doc, string, string)[]
        {
            (Doc.Intro, "概览", "\uE946"),
            (Doc.Install, "安装", "\uE896"),
            (Doc.QuickStart, "快速开始", "\uE8A5"),
        })
            nodes.Add(NavItem(page, label, glyph, current));

        nodes.Add(new UI.Text("指南") { Class = "docs-nav-section" });
        foreach (var (page, label, glyph) in new (Doc, string, string)[]
        {
            (Doc.Theming, "主题与外观", "\uE790"),
            (Doc.Motion, "动效", "\uE945"),
            (Doc.Window, "无边框窗口", "\uE7C4"),
            (Doc.Demos, "实时演示", "\uE7FC"),
            (Doc.Fidelity, "一致性说明", "\uE9D9"),
        })
            nodes.Add(NavItem(page, label, glyph, current));

        nodes.Add(new UI.Text("参考") { Class = "docs-nav-section" });
        nodes.Add(NavItem(Doc.Controls, "控件目录", "\uE8FD", current));
        nodes.Add(NavItem(Doc.Gallery, "Gallery", "\uE80F", current));
        nodes.Add(NavItem(Doc.License, "许可与致谢", "\uE8A9", current));

        return new UI.Div { Class = "docs-rail", Children = nodes };
    }

    UI.Button NavItem(Doc page, string label, string glyph, Route current)
    {
        var active = current.Page == page;
        return new UI.Button
        {
            Key = page, Class = "docs-nav" + (active ? " docs-nav-selected" : ""),
            AriaLabel = label, Attributes = { ["aria-current"] = active ? "page" : null },
            OnClick = _ => Go(page),
            Children = [new UI.Div { Class = "docs-indicator" }, new UI.Text(glyph) { Class = "docs-symbol" }, new UI.Text(label)]
        };
    }

    // --------------------------------------------------------------- surface
    UI.Node Surface(Route route) => new UI.Div
    {
        Class = "docs-surface",
        Children = [new UI.Div
        {
            Class = "docs-scroll", Key = route.Page,
            Children = [new UI.Div { Class = "docs-article", Children = [DocsPages.Build(route.Page, route.Control, _filter.Peek(), Go, SetTheme, _theme.Peek())] }]
        }]
    };

    const string ShellStyles = """
        .docs-root {
            --docs-bg: #f3f3f3;
            --docs-card: #f9f9f9;
            --docs-line: #e5e5e5;
            --docs-hover: rgba(0,0,0,.0373);
            --docs-selected: rgba(0,0,0,.0605);
            --docs-text: #1b1b1b;
            --docs-text-2: #616161;
            --docs-code: #f6f6f6;
            width: 100%; height: 100%; display: flex; flex-direction: column;
            background-color: var(--docs-bg); color: var(--docs-text);
            font-family: "Noto Sans SC", "Segoe UI Variable Text", "Segoe UI", "Microsoft YaHei UI", system-ui, sans-serif;
            font-size: 14px; line-height: 22px;
        }
        :root[data-theme="dark"] .docs-root, :root[data-theme="high-contrast"] .docs-root {
            --docs-bg: #202020; --docs-card: #272727; --docs-line: #3a3a3a;
            --docs-hover: rgba(255,255,255,.06); --docs-selected: rgba(255,255,255,.084);
            --docs-text: #ffffff; --docs-text-2: #c5c5c5; --docs-code: #242424;
        }
        .docs-header {
            display: flex; align-items: center; gap: 8px; height: 48px; flex-shrink: 0;
            padding: 0 12px; border-bottom: 1px solid var(--docs-line);
        }
        .docs-brand { display: flex; align-items: center; gap: 10px; }
        .docs-logo {
            width: 24px; height: 24px; border-radius: 6px; display: flex; align-items: center; justify-content: center;
            background-color: var(--aw-accent); color: var(--aw-accent-text);
        }
        .docs-brand-name { font-weight: 600; font-size: 14px; }
        .docs-pill-soft {
            font-size: 12px; line-height: 20px; padding: 0 8px; border-radius: 10px;
            border: 1px solid var(--docs-line); color: var(--docs-text-2);
        }
        .docs-spacer { flex: 1; }
        .docs-search { width: 260px; }
        .docs-icon-button {
            width: 36px; height: 32px; flex-shrink: 0; display: flex; align-items: center; justify-content: center;
            border: 0; border-radius: 4px; background-color: transparent; color: var(--docs-text); cursor: pointer;
            transition: background-color 83ms cubic-bezier(0,0,0,1);
        }
        .docs-icon-button:hover { background-color: var(--docs-hover); }
        .docs-symbol {
            font-family: "WinUIOnWeb Fluent Icons", "Segoe Fluent Icons", "Segoe MDL2 Assets";
            font-size: 16px; line-height: 20px;
        }
        .docs-body { display: flex; flex: 1; min-height: 0; }
        .docs-rail {
            width: 256px; flex-shrink: 0; display: flex; flex-direction: column;
            padding: 8px; gap: 2px; overflow-y: auto;
        }
        .docs-nav {
            position: relative; display: flex; align-items: center; gap: 12px; height: 36px;
            padding: 0 12px 0 16px; border: 0; border-radius: 4px; background-color: transparent;
            color: var(--docs-text); text-align: left; cursor: pointer; font-size: 14px;
            transition: background-color 83ms cubic-bezier(0,0,0,1);
        }
        .docs-nav:hover { background-color: var(--docs-hover); }
        .docs-nav-selected { background-color: var(--docs-selected); }
        .docs-indicator {
            position: absolute; left: 0; top: 50%; transform: translateY(-50%);
            width: 3px; height: 0; border-radius: 2px; background-color: var(--aw-accent);
            transition: height 167ms cubic-bezier(0,0,0,1);
        }
        .docs-nav-selected .docs-indicator { height: 16px; }
        .docs-nav-section {
            margin: 16px 0 4px; padding: 0 16px; font-size: 12px; font-weight: 600; color: var(--docs-text-2);
        }
        .docs-surface {
            flex: 1; min-width: 0; display: flex; flex-direction: column;
            background-color: var(--docs-card); border: 1px solid var(--docs-line);
            border-right: 0; border-bottom: 0; border-top-left-radius: 8px; overflow: hidden;
        }
        .docs-scroll { flex: 1; min-height: 0; overflow-y: auto; }
        .docs-article {
            max-width: 960px; padding: 40px 48px 72px; display: flex; flex-direction: column; gap: 16px;
        }
        .docs-h1 { font-size: 32px; line-height: 42px; font-weight: 600; font-family: "Noto Sans SC", "Segoe UI Variable Display", "Segoe UI", sans-serif; }
        .docs-lede { font-size: 16px; line-height: 26px; color: var(--docs-text-2); }
        .docs-h2 { font-size: 20px; line-height: 28px; font-weight: 600; margin-top: 20px; }
        .docs-h3 { font-size: 16px; line-height: 24px; font-weight: 600; margin-top: 8px; }
        .docs-p { line-height: 24px; }
        .docs-muted { color: var(--docs-text-2); }
        .docs-code {
            font-family: "Cascadia Mono", "Consolas", monospace; font-size: 13px; line-height: 20px;
            background-color: var(--docs-code); border: 1px solid var(--docs-line); border-radius: 6px;
            padding: 14px 16px; white-space: pre; overflow-x: auto; color: var(--docs-text);
        }
        .docs-bullets { display: flex; flex-direction: column; gap: 6px; }
        .docs-bullet { display: flex; gap: 10px; }
        .docs-bullet-dot { color: var(--aw-accent); font-weight: 700; }
        .docs-callout {
            display: flex; gap: 12px; padding: 12px 16px; border-radius: 6px;
            border: 1px solid var(--docs-line); background-color: var(--docs-code);
        }
        .docs-callout-icon { color: var(--aw-accent); }
        .docs-table { display: flex; flex-direction: column; border: 1px solid var(--docs-line); border-radius: 6px; overflow: hidden; }
        .docs-tr { display: flex; border-top: 1px solid var(--docs-line); }
        .docs-tr-first { border-top: 0; background-color: var(--docs-code); font-weight: 600; }
        .docs-td { flex: 1; padding: 8px 12px; min-width: 0; }
        .docs-demo {
            display: flex; flex-direction: column; gap: 12px; padding: 20px;
            border: 1px solid var(--docs-line); border-radius: 8px; background-color: var(--aw-surface);
        }
        .docs-demo-row { display: flex; align-items: center; gap: 12px; flex-wrap: wrap; }
        .docs-chip {
            display: inline-flex; align-items: center; height: 24px; padding: 0 10px; border-radius: 12px;
            background-color: var(--docs-code); border: 1px solid var(--docs-line); font-size: 12px;
        }
        .docs-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(220px, 1fr)); gap: 8px; }
        .docs-card-link {
            display: flex; align-items: center; justify-content: space-between; gap: 8px;
            padding: 10px 12px; border: 1px solid var(--docs-line); border-radius: 6px;
            background-color: var(--aw-surface); color: var(--docs-text); cursor: pointer; text-align: left;
            transition: background-color 83ms cubic-bezier(0,0,0,1);
        }
        .docs-card-link:hover { background-color: var(--aw-control-hover); }
        .docs-eyebrow { font-size: 12px; letter-spacing: .04em; text-transform: uppercase; color: var(--docs-text-2); }
        @media (max-width: 900px) {
            .docs-rail { width: 60px; }
            .docs-nav { justify-content: center; padding: 0; }
            .docs-nav-section, .docs-nav > text:last-child { display: none; }
            .docs-article { padding: 24px; }
            .docs-search { width: 160px; }
        }
        @media (prefers-reduced-motion: reduce) {
            .docs-nav, .docs-indicator, .docs-icon-button, .docs-card-link { transition: none; }
        }
        """;
}
