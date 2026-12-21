# 快速开始

两条路线任选其一，把原版 AwA.FluentUI 接入你自己的项目。组件库本身跨平台（AwAUI 桌面与浏览器宿主）；下面的手写路线以 Windows 桌面宿主为例，其他宿主的包和入口见 [Skill 的窗口文档](../skills/awa-fluentui/references/windows.md)。

## 1. 使用 AI

1. 在 AI 工具中打开你的项目目录；空目录也可以。
2. 复制下面的安装提示词发给 AI，让它从 GitHub 获取整个 [`skills/awa-fluentui`](../skills/awa-fluentui/) 文件夹并装进自己的 Skills 目录，目录名保留 `awa-fluentui`，并保留其中的 `SKILL.md`、`references/` 和 `scripts/`。

> 请从这个 GitHub 仓库为我安装 Agent Skill：https://github.com/luolangaga/AwA.FluentUI/tree/main/skills/awa-fluentui 。把整个 awa-fluentui 文件夹（包含 SKILL.md、references/ 和 scripts/）放到你的 Skills 目录，目录名保留 awa-fluentui；安装完成后告诉我。

3. 回到自己的项目，在 AI 工具里调用 `$awa-fluentui` 并发送下面的提示；如果工具不支持 `$` 调用，就直接让 AI 读取该文件夹里的 [SKILL.md](../skills/awa-fluentui/SKILL.md) 再开始。

> 使用 $awa-fluentui 为我创建一个 Windows 设置窗口：包含一张设置卡片、一个“桌面通知”开关和一个“保存”按钮，保存后在窗口中显示保存反馈。先识别当前项目的版本和宿主；如果目录还是空的，就用 .NET 10 新建项目并按需从 NuGet.org 安装依赖。完成后构建并告诉我怎么运行。

按 AI 给出的命令运行并打开窗口，切换「桌面通知」开关后点击「保存」，确认窗口中出现保存反馈。

## 2. 手写接入 NuGet

需要 Windows 和 .NET 10 SDK。已有面向 `net10.0` 的项目直接打开项目目录，从第 2 步开始。

```powershell
dotnet new console -n AwAStarter -f net10.0 --no-restore
cd AwAStarter
```

从 NuGet.org 安装组件包和 Windows 宿主依赖：

```powershell
dotnet add package Luolan.AwA.FluentUI --version 0.1.0-preview.3 --no-restore
dotnet add package AwAUI.Desktop --version 0.2.22 --no-restore
dotnet add package AwAUI.Desktop.Windows --version 0.2.22 --no-restore
dotnet add package AwAUI.Markup --version 0.2.22 --no-restore
dotnet restore --source https://api.nuget.org/v3/index.json
```

组件包是 `Luolan.AwA.FluentUI` `0.1.0-preview.3`，Windows 宿主依赖是 `AwAUI.Desktop` 和 `AwAUI.Desktop.Windows` `0.2.22`，`AwAUI.Markup` `0.2.22` 用来在构建时编译 `.awaui` 文件。包 ID 带 `Luolan.` 前缀，C# 命名空间仍是 `AwA.FluentUI`。

用 [Program.cs](../samples/AwA.FluentUI.QuickStart/Program.cs) 替换模板入口，然后从两种组件写法中任选一种：

- **C# `Component.Build()`：** 新增 [NotificationPreferences.cs](../samples/AwA.FluentUI.QuickStart/NotificationPreferences.cs)。控件属性直接写在对象初始化器里，例如 `new Button { Content = "保存", IsAccent = true }`。
- **`.awaui` 单文件组件：** 新增 [NotificationPreferences.awaui](../samples/AwA.FluentUI.QuickStart/NotificationPreferences.awaui)。它由 `AwAUI.Markup` 在构建时编译成同名组件类，和 `Program.cs` 直接配合。

两种写法生成同一个 `AwA.FluentUI.QuickStart.NotificationPreferences` 类，二选一即可；`Program.cs` 都通过 `ConfigureHost(host => host.UseFluentUI())` 注册组件库。

```powershell
dotnet run -c Release --no-restore
```

运行后会打开标题为「AwA.FluentUI · 通知偏好」的窗口。切换「桌面通知」开关并点击「保存」，底部状态显示「已保存。当前生效：关闭」；再次切换后点击「撤销更改」，开关恢复为上次保存的状态。示例只更新内存状态，不修改 Windows 设置。

## 附：Avalonia 版


回到用于放示例的目录，不要在 `HelloAwA` 内执行：

```powershell
$packages = 'D:\packages\awafluent'
$upstream = 'https://api.nuget.org/v3/index.json'
dotnet new console -n HelloAvalonia -f net10.0 --no-restore
cd HelloAvalonia
dotnet add package AwA.FluentUI.Avalonia --version 0.1.0-preview.52 --no-restore
dotnet add package Avalonia.Desktop --version 12.1.4 --no-restore
dotnet restore --source "$packages" --source "$upstream"
```

用下列代码替换 `Program.cs`：

```csharp
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using AwA.FluentUI.Avalonia;

return AppBuilder.Configure<DemoApp>()
    .UsePlatformDetect()
    .StartWithClassicDesktopLifetime(args);

public sealed class DemoApp : Application
{
    public override void Initialize() => AwATheme.Install(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new Window
            {
                Title = "Hello, Avalonia",
                Width = 480,
                Height = 280,
                Content = new Avalonia.Controls.StackPanel
                {
                    Margin = new Thickness(24),
                    Spacing = 12,
                    Children =
                    {
                        new TextBlock { Text = "Hello, Avalonia!" },
                        new AwA.FluentUI.Avalonia.Button("Save") { IsAccent = true },
                        new AwA.FluentUI.Avalonia.ToggleSwitch { Content = "Auto-save", IsChecked = true },
                    },
                },
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
```

执行 `dotnet run --no-restore`。`AwATheme.Install(this)` 安装 Avalonia Fluent 主题与本库的局部覆盖。若使用 AXAML，可用 `xmlns:awa="using:AwA.FluentUI.Avalonia"` 引用包内控件；`Window`、`TextBlock` 仍可使用 Avalonia 自带类型。两个库的状态 API 不同，例如原版 `ToggleSwitch.DefaultIsOn` 与 Avalonia 的 `ToggleSwitch.IsChecked`；迁移时请检查属性、模板和事件，不要只改命名空间。

**下一步：** [运行 Gallery、测试并了解平台边界](platform-and-verification.md)。
