using AwAUI.Themes.Fluent;
using AwAUI.UI;
using UI = AwAUI.UI;
using Doc = AwA.FluentUI.Docs.DocsApp.Doc;

namespace AwA.FluentUI.Docs;

/// <summary>Article bodies for every documentation route. Pure prose + code, rendered by AwAUI.</summary>
internal static class DocsPages
{
    public static UI.Node Build(Doc page, string? control, string filter, Action<Doc, string?> go,
        Action<FluentThemeVariant> setTheme, FluentThemeVariant theme) => page switch
    {
        Doc.Intro => Intro(go),
        Doc.Install => Install(go),
        Doc.QuickStart => QuickStart(go),
        Doc.Theming => Theming(),
        Doc.Motion => Motion(),
        Doc.Window => WindowPage(),
        Doc.Demos => Demos(),
        Doc.Fidelity => Fidelity(),
        Doc.Controls => Controls(filter, go),
        Doc.Control => ControlDetail(control ?? "", go),
        Doc.Gallery => Gallery(go),
        Doc.License => License(),
        _ => Intro(go),
    };

    // ---------------------------------------------------------------- helpers
    static UI.Node H1(string text) => new UI.Text(text) { Class = "docs-h1" };
    static UI.Node Lede(string text) => new UI.Text(text) { Class = "docs-lede" };
    static UI.Node H2(string text) => new UI.Text(text) { Class = "docs-h2" };
    static UI.Node H3(string text) => new UI.Text(text) { Class = "docs-h3" };
    static UI.Node P(string text) => new UI.Text(text) { Class = "docs-p" };
    static UI.Node Muted(string text) => new UI.Text(text) { Class = "docs-muted" };
    static UI.Node Eyebrow(string text) => new UI.Text(text) { Class = "docs-eyebrow" };
    static UI.Node Code(string text) => new UI.Text(text) { Class = "docs-code" };

    static UI.Node Bullets(params string[] items) => new UI.Div
    {
        Class = "docs-bullets",
        Children = [.. items.Select(i => new UI.Div
        {
            Class = "docs-bullet",
            Children = [new UI.Text("•") { Class = "docs-bullet-dot" }, new UI.Text(i)]
        })]
    };

    static UI.Node Callout(string text, string glyph = "\uE946") => new UI.Div
    {
        Class = "docs-callout",
        Children = [new UI.Text(glyph) { Class = "docs-symbol docs-callout-icon" }, new UI.Text(text)]
    };

    static UI.Node Table(string[] headers, params string[][] rows)
    {
        var nodes = new NodeList
        {
            new UI.Div
            {
                Class = "docs-tr docs-tr-first",
                Children = [.. headers.Select(h => new UI.Text(h) { Class = "docs-td" })]
            }
        };
        foreach (var row in rows)
            nodes.Add(new UI.Div { Class = "docs-tr", Children = [.. row.Select(c => new UI.Text(c) { Class = "docs-td" })] });
        return new UI.Div { Class = "docs-table", Children = nodes };
    }

    static UI.Node LinkCard(string title, string hint, Action run) => new UI.Button
    {
        Class = "docs-card-link", AriaLabel = title, OnClick = _ => run(),
        Children = [new UI.Div { Children = [new UI.Text(title), new UI.Text(hint) { Class = "docs-muted" }] },
            new UI.Text("\uE76C") { Class = "docs-symbol" }]
    };

    static UI.Node Chips(params string[] values) => new UI.Div
    {
        Class = "docs-demo-row",
        Children = [.. values.Select(v => new UI.Text(v) { Class = "docs-chip" })]
    };

    static UI.Node LinkGrid(Action<Doc, string?> go, params (string Title, string Hint, Doc Page)[] links) => new UI.Div
    {
        Class = "docs-grid",
        Children = [.. links.Select(l => LinkCard(l.Title, l.Hint, () => go(l.Page, null)))]
    };

    // ------------------------------------------------------------------ pages
    static UI.Node Intro(Action<Doc, string?> go) => new UI.Div
    {
        Children = [
            Eyebrow("AwA.FluentUI"),
            H1("用原生 AwAUI 复刻 WinUI 的全部组件"),
            Lede("AwA.FluentUI 把 WinUIonWeb 的整套组件搬到 AwAUI 上：控件、布局、配色、圆角、动效曲线与逐帧矢量动画按上游数据重建，界面完全由 AwAUI 的样式、布局、光栅化与输入系统驱动。"),
            Callout("没有 WebView、没有浏览器内核、没有 JavaScript 桥。桌面端是原生窗口，浏览器端是 WebAssembly + canvas。"),
            H2("核心特性"),
            Bullets(
                "组件覆盖：上游 132 个单文件组件 + 71 个运行时注册类型，全部有公开 C# 类型。",
                "主题：WinUI 主题画笔、Segoe UI Variable 排版、浅色 / 深色 / 高对比度，强调色跟随系统。",
                "动效：WinUI 的 83 / 167 / 250 / 333ms 与四条标准曲线；9 套动画图标按原始 60fps 逐帧采样。",
                "窗口：无边框窗体 + 自绘标题栏、窗口按钮、拖拽与八向缩放；DWM Mica、圆角、深色标题栏。",
                "演示：220 个可交互 Gallery 示例，以及本站的实时演示页面。"),
            H2("架构一览"),
            Code("""
UIHost (AwAUI)
 ├─ StyleEngine      ← 本库的 CSS（主题令牌 + 控件样式）
 ├─ RenderPipeline   ← 布局 / 绘制 / CSS 过渡与 @keyframes
 ├─ TextEngine       ← Segoe UI Variable 文本栈
 └─ PlatformBackend  ← Win32 桌面 或 WebAssembly 浏览器
"""),
            H2("三条构建路径"),
            Table(["宿主", "包", "说明"],
                ["桌面（Windows）", "AwAUI.Desktop + AwAUI.Desktop.Windows", "原生窗口，可用 DWM Mica、系统标题按钮与媒体后端。"],
                ["浏览器", "AwAUI.Browser", "本站即此路径：WebAssembly + canvas，无需 JS 框架。"],
                ["无窗口", "AwAUI.Headless + 软件光栅化", "测试与截图：本站的 78 项回归测试在此运行。"]),
            H2("接下来"),
            LinkGrid(go,
                ("安装", "把库加进项目", Doc.Install),
                ("快速开始", "一个可运行的窗口", Doc.QuickStart),
                ("控件目录", "315 个公开类型", Doc.Controls),
                ("实时演示", "在浏览器里操作控件", Doc.Demos))
        ]
    };

    static UI.Node Install(Action<Doc, string?> go) => new UI.Div
    {
        Children = [
            H1("安装"),
            Lede("库以 NuGet 包分发，目标框架 net10.0；浏览器端需要 AwAUI.Browser，桌面端需要对应的 Desktop 包。"),
            H2("命令行"),
            Code("""
dotnet add package AwAUI --version 0.2.9
dotnet add package AwA.FluentUI --version 0.1.0-preview.1

# 桌面宿主
dotnet add package AwAUI.Desktop.Windows --version 0.2.9

# 浏览器宿主
dotnet add package AwAUI.Browser --version 0.2.9
"""),
            H2("项目文件"),
            Code("""
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>WinExe</OutputType>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="AwAUI.Desktop" Version="0.2.9" />
    <PackageReference Include="AwAUI.Desktop.Windows" Version="0.2.9" />
    <PackageReference Include="AwA.FluentUI" Version="0.1.0-preview.1" />
  </ItemGroup>
</Project>
"""),
            H2("注册主题与样式"),
            P("一行 UseFluentUI 同时注册 AwAUI 的 Fluent 主题、WinUI 主题画笔和本库的控件样式表。重复调用是幂等的。"),
            Code("""
.ConfigureHost(host => host.UseFluentUI())
"""),
            Callout("本库不自带全局状态：样式按窗口注册，主题通过 FluentTheme.SetVariant 应用到根节点。"),
            LinkGrid(go, ("快速开始", "写一个能跑的窗口", Doc.QuickStart))
        ]
    };

    static UI.Node QuickStart(Action<Doc, string?> go) => new UI.Div
    {
        Children = [
            H1("快速开始"),
            Lede("一个完整的桌面应用：无边框窗口、自绘标题栏、原生 Fluent 控件。"),
            Code("""
using AwAUI;
using AwAUI.Desktop;
using AwAUI.Platform;
using AwAUI.UI;
using AwA.FluentUI;

return AwAppBuilder.Create()
    .UsePlatformDetect()
    .UseDefaultTextEngine()
    .ConfigureHost(host => host.UseFluentUI())
    .Run<MyApp>(args);

public sealed class MyApp : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        if (Lifetime is not DesktopApplicationLifetime desktop) return;

        var window = new Window(new WindowOptions
        {
            Title = "示例",
            Size = new Size(960, 640),
            Decorations = WindowDecorations.None,   // 自绘标题栏
        })
        {
            Content = new StackPanel(
                new TextBlock("Fluent 控件") { Style = "font-size:20px;font-weight:600" },
                new Button("保存") { IsAccent = true, OnClick = _ => Console.WriteLine("saved") },
                new ToggleSwitch("自动保存") { DefaultIsOn = true },
                new Rating { PlaceholderValue = 3.5 })
            { Spacing = 12, Padding = 24 }
        };

        window.Opened += _ =>
            FluentWindowChrome.TryApply(window, FluentWindowOptions.FromAppearance(SystemAppearance.Current()));
        desktop.MainWindow = window;
    }
}
"""),
            H2("浏览器宿主"),
            P("同一个组件树可以跑在浏览器里：换成 BrowserPlatform 与 WebAssembly 宿主即可。"),
            Code("""
<Project Sdk="Microsoft.NET.Sdk.WebAssembly">
  <PropertyGroup>
    <TargetFramework>net10.0-browser</TargetFramework>
    <OutputType>Exe</OutputType>
    <InvariantGlobalization>true</InvariantGlobalization>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="AwAUI" Version="0.2.9" />
    <PackageReference Include="AwAUI.Browser" Version="0.2.9" />
    <PackageReference Include="AwA.FluentUI" Version="0.1.0-preview.1" />
  </ItemGroup>
</Project>
"""),
            Code("""
public static async Task<int> Main(string[] args)
{
    var platform = await BrowserPlatform.CreateAsync();
    var window = platform.AttachCanvas("app");
    var host = new UIHost(window, new SoftwareRenderBackend(),
        new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
    host.UseFluentUI();
    host.Mount(new DocsApp());
    window.RequestFrame();
    return 0;
}
"""),
            H2("下一步"),
            LinkGrid(go,
                ("主题与外观", "颜色、字体、强调色", Doc.Theming),
                ("动效", "曲线、时长与矢量动画", Doc.Motion),
                ("无边框窗口", "标题栏与缩放", Doc.Window))
        ]
    };

    static UI.Node Theming() => new UI.Div
    {
        Children = [
            H1("主题与外观"),
            Lede("主题由 AwAUI 的 Fluent 令牌、WinUI 主题画笔和 Windows 个人化设置三者共同决定。"),
            H2("变体"),
            Table(["API", "作用"],
                ["FluentTheme.SetVariant(root, System)", "跟随系统明暗与高对比度（默认推荐）。"],
                ["FluentTheme.SetVariant(root, Light / Dark)", "强制指定变体。"],
                ["FluentTheme.SetCompact(root, true)", "紧凑密度：控件 26px、间距收窄。"]),
            Code("""
FluentTheme.SetVariant(root, FluentThemeVariant.System);
FluentTheme.SetCompact(root, compact: true);
"""),
            H2("系统强调色"),
            P("SystemAppearance 读取 Windows 的明暗、高对比度与 DWM ColorizationColor；把强调色写成 CSS 变量即可让所有控件跟随。"),
            Code("""
var appearance = SystemAppearance.Current();
root.RootElement.SetStyleOverride("--aw-accent", appearance.AccentColor);
root.RootElement.SetStyleOverride("--aw-accent-hover", FluentColor.Blend(appearance.AccentColor, .12));
root.RootElement.SetStyleOverride("--aw-accent-pressed", FluentColor.Blend(appearance.AccentColor, -.08));
"""),
            H2("颜色工具"),
            Table(["成员", "说明"],
                ["FluentColor.Blend(hex, amount)", "向白（正）或黑（负）混合，用于 hover / pressed。"],
                ["FluentColor.WithAlpha(hex, alpha)", "生成 #RRGGBBAA。"],
                ["FluentColor.ContrastText(hex)", "按亮度选择可读的前景（黑或白）。"]),
            H2("画笔与材质"),
            Code("""
new SolidColorBrush("#4576e8") { Content = "强调色" };
new LinearGradientBrush { GradientStops = [new("#fce100", 0), new("#e81123", 1)] };
new AcrylicBrush { TintColor = "#8b5cf6", TintOpacity = .7 };
new MicaBackdrop().ToElement();
"""),
            H2("排版"),
            P("系统字体栈按 Windows 11 的顺序解析：Segoe UI Variable Text / Display → Segoe UI → 系统默认。标题使用 Display 光学尺寸。"),
            Code("""
--aw-font-family: "Segoe UI Variable Text", "Segoe UI", system-ui, sans-serif;
--fw-font-display: "Segoe UI Variable Display", "Segoe UI", sans-serif;
"""),
            Callout("主题资源键直接来自 WinUI，例如 TextFillColorPrimaryBrush、AccentFillColorDefaultBrush、SystemFillColorCriticalBrush。")
        ]
    };

    static UI.Node Motion() => new UI.Div
    {
        Children = [
            H1("动效"),
            Lede("时长与曲线对齐 WinUI 规范；控件状态由原生 CSS 过渡驱动，图标与标志由逐帧矢量采样驱动。"),
            H2("令牌"),
            Table(["名称", "时长", "曲线", "用途"],
                ["Fast", "83ms", "cubic-bezier(0,0,0,1)", "hover / 按下反馈"],
                ["Normal", "167ms", "cubic-bezier(0,0,0,1)", "展开、选中、状态切换"],
                ["Slow", "250ms", "cubic-bezier(0.8,0,0.2,1)", "页面与窗格移动"],
                ["Emphasis", "333ms", "cubic-bezier(0.8,0,0.2,1)", "强调入场"]),
            Code("""
style = Motion.Fast();                 // background-color 83ms …
style = Motion.Normal("transform");    // transform 167ms …
style = Motion.Slow("width");
style = Motion.Emphasis("opacity");
"""),
            H2("动画图标"),
            P("九套图标来自上游官方合成数据：每一帧都是矢量，状态标记（Normal / PointerOver / Pressed / Copied）与上游完全一致，因此过渡时长与关键帧曲线也一致。"),
            Code("""
var icon = new AnimatedIcon(AnimatedVisualSource.AnimatedSettingsVisualSource);
icon.SetState("PointerOver");   // 过渡片段取自上游标记点
"""),
            H2("播放器"),
            Code("""
var player = new AnimatedVisualPlayer
{
    Source = AnimatedVisualSource.LottieLogo1,
    AutoPlay = true, IsLooping = true, Size = 160
};
player.Play();        // 正放
player.Play(1, 0);    // 倒放
player.Pause();
player.Resume();
"""),
            Callout("播放器使用宿主时钟：桌面端由 UI 线程调度器驱动，测试与预览端可注入 ManualUIClock 做确定性推进。"),
            DocsDemos.All()
        ]
    };

    static UI.Node WindowPage() => new UI.Div
    {
        Children = [
            H1("无边框窗口"),
            Lede("整扇窗体是一个库组件：标题栏、窗口按钮、内容区、八向缩放握柄与 DWM 材质都在 FluentWindowShell 里，应用只提供内容。"),
            H2("一行接入"),
            Code("""
var window = new Window(new WindowOptions
{
    Title = "示例", Size = new Size(1280, 860),
    MinWidth = 640, MinHeight = 480,
    Decorations = WindowDecorations.None,
})
{
    Content = new FluentWindowShell
    {
        Title = "示例",
        Icon = ImageSource.FromFile("Assets/AppIcon.png"),
        TitleBarContent = searchBox,          // 标题栏中段
        PaneToggleInvoked = () => Toggle(),   // 汉堡按钮
        ShowBackButton = canGoBack,
        BackButtonInvoked = () => GoBack(),
        TitleBarBackground = "var(--app-layer)",
        Content = body,
    }
};

window.UseFluentChrome();   // DWM 材质 + 跟随系统明暗，窗口激活时自动重应用
"""),
            H2("窗口行为"),
            Bullets(
                "整行标题栏可拖动；双击切换最大化；最大化状态用真实窗口状态驱动字形。",
                "三个窗口按钮是全高的平坦命中区：透明底、无圆角、无投影，悬停才出现 Fluent 底色，关闭按钮悬停变红。",
                "四边与四角各有 5px 缩放握柄，调用平台的原生缩放循环。",
                "窗口激活 / 打开 / 状态变化时重新应用一次 DWM 设置，因此跟随系统明暗不需要应用代码。"),
            H2("部件"),
            Table(["类型", "职责"],
                ["FluentWindowShell", "整扇窗体：标题栏 + 内容 + 缩放握柄 + 材质，含可选的左侧窗格。"],
                ["FluentTitleBar", "单独的 48px 标题栏：汉堡 / 返回 / 图标 / 标题 / 内容栏位 / 三个窗口按钮。"],
                ["WindowResizeGrips", "八向缩放握柄；也可单独放在自定义布局的最后一层。"],
                ["FluentWindowChrome", "纯 DWM：系统背景、圆角、深色标题栏、标题栏与边框配色（不依赖窗体结构）。"],
                ["UseFluentChrome()", "为已有窗口挂上 DWM 材质与主题跟随，不改变其内容结构。"]),
            H2("自己拼装（高级）"),
            Code("""
var window = new Window(new WindowOptions
{
    Title = "示例", Size = new Size(1280, 860),
    Decorations = WindowDecorations.None,
})
{
    Content = new Div
    {
        Children = [
            new FluentTitleBar
            {
                Title = "示例",
                IconSource = ImageSource.FromFile("Assets/AppIcon.png"),
                PaneToggleInvoked = () => TogglePane(),
                Content = searchBox,
            },
            body,
            new WindowResizeGrips(),
        ]
    }
};
"""),
            H2("跟随系统主题"),
            Code("""
window.UseFluentChrome();   // 打开与激活时各应用一次；FluentWindowShell 内部也会调用
"""),
            Callout("实测：DWMWA_SYSTEMBACKDROP_TYPE = 2（Mica）、DWMWA_WINDOW_CORNER_PREFERENCE = 2（圆角）、DWMWA_USE_IMMERSIVE_DARK_MODE 随系统。"),
            H2("注意事项"),
            Bullets(
                "无边框窗口没有系统边框阴影；如需投影，用 ThemeShadow 包裹内容。",
                "窗口按钮是原生 button 元素，可 Tab 聚焦并用回车 / 空格触发。",
                "最小 / 最大尺寸由 WindowOptions 约束，最大化状态由平台维护。")
        ]
    };

    static UI.Node Demos() => new UI.Div
    {
        Children = [
            H1("实时演示"),
            Lede("下面每个示例都是本站正在运行的真实控件 —— 与桌面端、Gallery 使用的是同一份库代码。"),
            DocsDemos.All()
        ]
    };

    static UI.Node Fidelity() => new UI.Div
    {
        Children = [
            H1("一致性说明"),
            Lede("这一页记录“已经对齐什么”和“还没有证明什么”，避免过度承诺。"),
            H2("覆盖"),
            Code(DocsCatalog.CoverageTable),
            H2("已用自动化证明"),
            Bullets(
                "上游每个组件名都能解析到公开类型，并且每个都有可运行的 Gallery 示例。",
                "十套动画资源的所有帧都能解析为矢量文档。",
                "220 个示例在真实渲染管线中挂载、绘制、卸载。",
                "原生 CSS 过渡确实逐帧插值：对比过渡开始、中间、结束三帧的像素。",
                "30+ 项交互断言：展开、关闭拦截、对话框结果、提示延迟边界、滑块与评分键盘操作。",
                "所有内置样式表解析零诊断。"),
            H2("尚未证明"),
            Code(DocsCatalog.FidelityNotes),
            H2("如何继续逼近"),
            Bullets(
                "逐页截图与上游 Gallery 并排比对，列出像素差异清单后逐个修正。",
                "为高频控件补齐 XAML 模板级别的视觉细节（按钮底边、下拉阴影层、焦点框偏移）。",
                "在桌面端增加自动化截图回归，防止样式改动造成回退。")
        ]
    };

    static UI.Node Controls(string filter, Action<Doc, string?> go)
        => new DocsControlsBrowser(filter, go);

    static UI.Node ControlDetail(string name, Action<Doc, string?> go)
    {
        var info = DocsCatalog.Controls.FirstOrDefault(c => c.Name == name);
        if (info is null) return new UI.Div { Children = [H1("未找到类型"), Muted(name)] };
        var snippet = DocsCatalog.Snippets.TryGetValue(info.Name, out var curated) ? curated : $"new {info.Name}();";
        return new UI.Div
        {
            Children = [
                new UI.Button("← 控件目录") { Class = "docs-card-link", OnClick = _ => go(Doc.Controls, null), Style = "align-self:flex-start" },
                Eyebrow(info.Category),
                H1(info.Name),
                Chips(info.Kind, info.Category, info.Source),
                H2("用法"),
                Code(snippet),
                H2("说明"),
                P(Describe(info)),
                Callout("本站与 Gallery 的示例共享同一份库代码；Gallery 中该控件有可交互示例与更多状态。"),
                H2("相关"),
                new UI.Div
                {
                    Class = "docs-demo-row",
                    Children = [.. DocsCatalog.Controls
                        .Where(c => c.Category == info.Category && c.Name != info.Name)
                        .Take(6)
                        .Select(c => new UI.Button(c.Name) { Class = "docs-chip", OnClick = _ => go(Doc.Control, c.Name) })]
                }
            ]
        };
    }

    static string Describe(ControlInfo info) => info.Category switch
    {
        "基本输入" => $"{info.Name} 是原生输入控件：键盘可达、带 aria 状态，悬停与按下使用 83ms 减速曲线，选中状态使用 167ms。",
        "文本与日期" => $"{info.Name} 复用 AwAUI 的文本栈与日期引擎，支持键盘编辑、选择与区域格式。",
        "集合与滚动" => $"{info.Name} 基于原生滚动与虚拟化：只实现可见区域及其邻近项，选择、分组与手势由 AwAUI 输入系统处理。",
        "导航与菜单" => $"{info.Name} 负责页面与命令的组织：过渡使用 DrillIn / Slide 等原生效果，键盘与焦点顺序遵循 Fluent 规范。",
        "状态与浮层" => $"{info.Name} 提供状态反馈或浮层：浮层锚定在触发器上，并为遮挡层自动处理焦点与 Esc 关闭。",
        "布局与形状" => $"{info.Name} 参与原生布局或矢量绘制：尺寸以 CSS 约束表达，形状通过 AwAUI 的矢量路径光栅化。",
        "媒体与图表" => $"{info.Name} 由平台媒体后端或原生图表绘制提供，播放、缩放与图例交互都在 UI 线程之外完成解码。",
        "图标与动画" => $"{info.Name} 使用逐帧矢量或字体字形：动画按上游标记点采样，颜色通过 currentColor 跟随主题。",
        "主题与外观" => $"{info.Name} 描述颜色、材质或资源：输出 CSS 值或变量作用域，因此能与其他控件组合。",
        "窗口" => $"{info.Name} 属于窗口外观层：DWM 设置或无边框窗体的标题栏、缩放握柄。",
        _ => $"{info.Name} 是 AwA.FluentUI 的公开类型。",
    };

    static UI.Node Gallery(Action<Doc, string?> go) => new UI.Div
    {
        Children = [
            H1("Gallery"),
            Lede("Gallery 是同一个库的桌面演示程序：220 个可交互示例、分类导航、搜索、收藏与最近访问。"),
            Code("""
dotnet run --project samples/AwA.FluentUI.Gallery

# 软件渲染（无 GPU 环境）
dotnet run --project samples/AwA.FluentUI.Gallery -- --software
"""),
            H2("结构"),
            Table(["文件", "作用"],
                ["GalleryView.cs", "外壳：自绘标题栏、320px 分组导航、Hero、磁贴、胶囊筛选、卡片。"],
                ["Examples/*.cs", "按分类组织的示例，每个示例返回原生节点并附带可复制代码。"],
                ["Shell/GalleryStyles.cs", "度量与配色：48px 标题栏、40px 导航行、108px 卡片。"],
                ["Shell/GalleryArt.cs", "离线插图与图标映射（WinUI Gallery 素材，MIT）。"]),
            H2("运行截图"),
            P("截图输出在 artifacts/screens（每个示例一张）与 artifacts/gallery-window.png（完整窗口）。"),
            H2("与文档站的关系"),
            Bullets(
                "两者都只依赖 AwA.FluentUI 与 AwAUI，没有任何 Web 技术。",
                "Gallery 面向“逐项体验控件”，文档站面向“阅读与检索 API”。",
                "示例代码来自同一份 Catalog，因此文档里的片段可以在 Gallery 中直接看到效果。")
            ,
            H2("构建本站"),
            P("本站本身就是这套库的产物：.NET WebAssembly + AwAUI 浏览器后端，界面里没有 HTML 组件，也没有 JS 框架。"),
            Code("""
# 编译为 WebAssembly 静态站点
dotnet publish samples/AwA.FluentUI.Docs -c Release -o artifacts/docs-web

# 本地预览（任意静态服务器均可）
node tools/serve.mjs artifacts/docs-web/wwwroot 5178

# 深链接
http://127.0.0.1:5178/?page=motion
"""),
            Callout("WebAssembly 无法枚举系统字体，因此站点内嵌两份字体：正文用 Noto Sans SC 子集（SIL OFL 1.1，约 290 KB，由 tools/collect-chars.mjs + tools/subset-font.py 按当前文案生成），图标用 WinUIOnWeb Fluent Icons（MIT，私有区字形）。"),
            Callout("呈现默认走 WebGL2；没有 GPU 或加 ?renderer=software 时回退到软件光栅化，此时整页滚动会明显变慢。")
        ]
    };

    static UI.Node License() => new UI.Div
    {
        Children = [
            H1("许可与致谢"),
            Lede("本库采用 MIT。以下上游素材与代码同样以 MIT 分发，完整文本见仓库 licenses/ 目录。"),
            Code(DocsCatalog.LicenseList),
            H2("引用"),
            Bullets(
                $"AwAUI — {DocsCatalog.Repository}",
                $"WinUIonWeb — {DocsCatalog.Upstream}",
                $"AwA.Arc（架构参照）— {DocsCatalog.Arc}",
                "Microsoft WinUI Gallery — 控件插图与示例结构"),
            Callout("如果你要再分发，请保留 licenses/ 下的许可文本与第三方声明。")
        ]
    };
}
