using AwA.FluentUI.QuickStart;
using UI = AwAUI.UI;

namespace AwA.FluentUI.Gallery;

public sealed partial class GalleryView
{
    enum QuickStartTrack { Choose, AI, Manual }
    readonly UI.State<QuickStartTrack> _quickStartTrack = new(QuickStartTrack.Choose);

    internal const string SkillFolder = "skills/awa-fluentui";
    internal const string SkillRepoUrl = "https://github.com/luolangaga/AwA.FluentUI/tree/main/skills/awa-fluentui";
    internal const string QuickStartInstallSkillPrompt = """
        请从这个 GitHub 仓库为我安装 Agent Skill：https://github.com/luolangaga/AwA.FluentUI/tree/main/skills/awa-fluentui 。把整个 awa-fluentui 文件夹（包含 SKILL.md、references/ 和 scripts/）放到你的 Skills 目录，目录名保留 awa-fluentui；安装完成后告诉我。
        """;
    internal const string QuickStartCreateProject = """
        dotnet new console -n AwAStarter -f net10.0 --no-restore
        cd AwAStarter
        """;
    internal const string QuickStartInstallPackages = """
        dotnet add package Luolan.AwA.FluentUI --version 0.1.0-preview.3 --no-restore
        dotnet add package AwAUI.Desktop --version 0.2.22 --no-restore
        dotnet add package AwAUI.Desktop.Windows --version 0.2.22 --no-restore
        dotnet add package AwAUI.Markup --version 0.2.22 --no-restore
        dotnet restore --source https://api.nuget.org/v3/index.json
        """;
    internal const string QuickStartRunProject = "dotnet run -c Release --no-restore";
    internal const string QuickStartAiPrompt = """
        使用 $awa-fluentui 为我创建一个 Windows 设置窗口：包含一张设置卡片、一个“桌面通知”开关和一个“保存”按钮，保存后在窗口中显示保存反馈。先识别当前项目的版本和宿主；如果目录还是空的，就用 .NET 10 新建项目并按需从 NuGet.org 安装依赖。完成后构建并告诉我怎么运行。
        """;

    UI.Node QuickStart()
    {
        var selected = _quickStartTrack.Value;
        UI.Button RouteCard(QuickStartTrack route, string id, string icon, string title, string description)
            => new()
            {
                Id = id,
                Class = "gal-quick-route" + (selected == route ? " gal-quick-route-active" : ""),
                AriaLabel = title,
                Attributes = { ["aria-pressed"] = selected == route ? "true" : "false" },
                OnClick = _ => _quickStartTrack.Value = route,
                Children = [
                    new UI.Text(icon) { Class = "gal-symbol gal-quick-route-icon" },
                    new UI.Div
                    {
                        Class = "gal-quick-route-copy",
                        Children = [new UI.Text(title) { Class = "gal-heading" },
                            new UI.Text(description) { Class = "gal-muted" }]
                    },
                    GalleryArt.Symbol(selected == route ? "\uE73E" : "\uE72A")
                ]
            };

        return new UI.Div
        {
            Class = "gal-page gal-page-padded gal-quick-start",
            Children = [new UI.Div
            {
                Class = "gal-stack gal-quick-stack",
                Children = [
                    new UI.Text("快速开始") { Class = "gal-title" },
                    new UI.Text("把 AwA.FluentUI 接入你自己的项目。下面两条路线任选其一，点击卡片查看对应步骤；手写路线以 Windows 桌面宿主为例，组件示例同时给出 C# Build() 和 .awaui 两种写法。") { Class = "gal-muted" },
                    new UI.Div
                    {
                        Class = "gal-quick-routes",
                        Attributes = { ["role"] = "group", ["aria-label"] = "接入方式" },
                        Children = [
                            RouteCard(QuickStartTrack.AI, "quickstart-route-ai", "\uE99A", "使用 AI",
                                "安装整个 Skill 后调用 $awa-fluentui。"),
                            RouteCard(QuickStartTrack.Manual, "quickstart-route-manual", "\uE943", "手写接入 NuGet",
                                "从新建或打开 .NET 10 项目开始，从 NuGet.org 安装并运行第一个窗口。")
                        ]
                    },
                    selected switch
                    {
                        QuickStartTrack.AI => QuickStartAi(),
                        QuickStartTrack.Manual => QuickStartManual(),
                        _ => new UI.Text("已有项目就打开项目目录；没有项目就从空目录开始。") { Class = "gal-quick-choice-hint gal-muted" }
                    }
                ],
            }]
        };
    }

    static UI.Node QuickSection(string title, params UI.Node[] children) => new UI.Div
    {
        Class = "gal-quick-section",
        Children = [new UI.Text(title) { Class = "gal-heading" }, .. children]
    };

    static UI.Node QuickStartAi() => new UI.Div
    {
        Key = "quickstart-ai", Class = "gal-quick-track gal-quick-ai",
        Children = [
            QuickSection("1. 复制安装提示词，让 AI 从 GitHub 安装 Skill",
                new UI.Text("在 AI 工具中打开你的项目目录（空目录也可以）。复制下面的安装提示词发给 AI，让它从 GitHub 获取整个 skills/awa-fluentui 文件夹并装进自己的 Skills 目录；目录名保留 awa-fluentui，并保留里面的 SKILL.md、references/ 和 scripts/。"),
                new GallerySource(QuickStartInstallSkillPrompt, "安装提示词 · 让 AI 从 GitHub 安装", true, "复制安装提示词", true),
                new UI.Text("SKILL.md 是入口，references/ 里保存 API 目录、窗口用法和可编译示例，AI 会按需读取。") { Class = "gal-muted" }),
            QuickSection("2. 在自己的项目里调用 $awa-fluentui",
                new UI.Text("安装完成后，在项目目录的 AI 工具里输入 $awa-fluentui 加上任务描述。支持 Skill 的工具会自动读取整个文件夹；如果不支持 $ 调用，就直接让 AI 读取 awa-fluentui 文件夹里的 SKILL.md 再开始。")),
            QuickSection("3. 复制提示词发给 AI",
                new GallerySource(QuickStartAiPrompt, "提示词 · 可直接发送给 AI", true, "复制提示词", true)),
            QuickSection("4. 运行并检查结果",
                new UI.Text("按 AI 给出的命令构建并打开窗口，切换「桌面通知」开关后点击「保存」，确认窗口中出现保存反馈。"))
        ]
    };

    UI.Node QuickStartManual() => new UI.Div
    {
        Key = "quickstart-manual", Class = "gal-quick-track gal-quick-manual",
        Children = [
            QuickSection("1. 新建或打开 .NET 10 项目",
                new UI.Text("需要 Windows 和 .NET 10 SDK。在 PowerShell 里从空目录开始；已有面向 net10.0 的项目就直接打开项目目录，从第 2 步开始。"),
                new GallerySource(QuickStartCreateProject, "PowerShell · 新建项目", false, "复制命令")),
            QuickSection("2. 从 NuGet.org 安装依赖",
                new UI.Text("在项目目录执行下面的命令。组件包是 Luolan.AwA.FluentUI 0.1.0-preview.3，Windows 宿主依赖是 AwAUI.Desktop 和 AwAUI.Desktop.Windows 0.2.22，AwAUI.Markup 0.2.22 用来在构建时编译 .awaui 文件，全部从 NuGet.org 安装。"),
                new GallerySource(QuickStartInstallPackages, "PowerShell · 安装包", true, "复制命令"),
                new UI.Text("包 ID 有 Luolan. 前缀，C# 命名空间仍是 AwA.FluentUI。") { Class = "gal-muted" }),
            QuickSection("3. 放入入口和组件并运行",
                new UI.Text("用下面的 Program.cs 替换模板入口，然后在两种组件写法中任选一种放进项目：C# Build() 写法保存为 NotificationPreferences.cs，.awaui 单文件组件写法保存为 NotificationPreferences.awaui。两者生成同一个组件类，二选一即可，不要同时保留两个文件。Program.cs 是完整入口，通过 ConfigureHost(host => host.UseFluentUI()) 注册组件库；.awaui 由 AwAUI.Markup 在构建时编译。"),
                new GallerySource(QuickStartSource.Host, "Program.cs", true),
                new GallerySource(QuickStartSource.Card, "NotificationPreferences.cs", false),
                new GallerySource(QuickStartSource.CardMarkup, "NotificationPreferences.awaui", false),
                new GallerySource(QuickStartRunProject, "PowerShell · 启动窗口", true, "复制命令")),
            QuickSection("4. 预期运行结果",
                new UI.Text("运行后会打开标题为「AwA.FluentUI · 通知偏好」的窗口。切换「桌面通知」开关并点击「保存」，底部状态显示「已保存。当前生效：关闭」；再次切换后点击「撤销更改」，开关恢复为上次保存的状态。"))
        ]
    };
}