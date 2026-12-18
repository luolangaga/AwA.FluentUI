# 快速开始

下面是**两个独立的示例项目**，不要把两段代码加到同一个项目。需要 .NET 10 SDK 或能面向 `net10.0` 构建的更新 SDK。首次还原需要访问依赖包源。下面按本次 Release 的版本填写：原 AwA.FluentUI `0.1.0-preview.2` 搭配 AwAUI `0.2.22`；Avalonia 版 `0.1.0-preview.52` 搭配 Avalonia Desktop `12.1.4`。这是可复现的版本组合，不是最新或公网发布声明。换用其他预览包时，使用实际文件名对应的版本。

## 准备 NuGet 包源

从本仓库 **Releases** 下载与你选的路线对应的 `.nupkg`，放进本地文件夹。要直接试界面，则下载相应的 Windows x64 Gallery ZIP，解压并启动其中的 Gallery，不需要安装 `.nupkg`。如果你只有源码，在仓库根目录构建本地包：

```powershell
dotnet pack src/AwA.FluentUI/AwA.FluentUI.csproj -c Release -o artifacts/local-packages
dotnet pack src/AwA.FluentUI.Avalonia/AwA.FluentUI.Avalonia.csproj -c Release -o artifacts/local-packages
```

设定包目录（本地打包时改成 `artifacts/local-packages` 的绝对路径）。这些命令不发布包，也不修改全局包源：

```powershell
$packages = 'D:\packages\awafluent'
$upstream = 'https://api.nuget.org/v3/index.json'
```

如有上游依赖镜像，可替换 `$upstream`。遇到 `NU1101` 先检查包 ID、本地目录和实际预览版本；遇到 `NU1301` 检查上游源和网络。

## A. 原 AwAUI 版：建一个 Windows 窗口

```powershell
dotnet new console -n HelloAwA -f net10.0 --no-restore
cd HelloAwA
dotnet add package AwA.FluentUI --version 0.1.0-preview.2 --no-restore
dotnet add package AwAUI.Desktop.Windows --version 0.2.22 --no-restore
dotnet restore --source "$packages" --source "$upstream"
```

用下列代码替换 `Program.cs`：

```csharp
using AwAUI;
using AwAUI.Desktop;
using AwAUI.Platform;
using AwAUI.UI;
using AwA.FluentUI;

return AwAppBuilder.Create()
    .UsePlatformDetect()
    .UseDefaultTextEngine()
    .ConfigureHost(host => host.UseFluentUI())
    .Run<DemoApp>(args);

public sealed class DemoApp : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        if (Lifetime is not DesktopApplicationLifetime desktop) return;

        desktop.MainWindow = new Window(new WindowOptions { Title = "Hello, AwA", Size = new(480, 280) })
        {
            Content = new AwA.FluentUI.StackPanel(
                new AwA.FluentUI.TextBlock("Hello, AwA!"),
                new AwA.FluentUI.Button("Save") { IsAccent = true },
                new AwA.FluentUI.ToggleSwitch("Auto-save") { DefaultIsOn = true })
            { Spacing = 12, Padding = 24 },
        };
    }
}
```

执行 `dotnet run --no-restore`。`UsePlatformDetect()` 找到 Windows 桌面平台，`UseDefaultTextEngine()` 配置文字渲染，`UseFluentUI()` 为 AwAUI 宿主安装样式。这个示例没有注册媒体后端，也不启用自绘窗体。

## B. Avalonia 版：建一个窗口

回到用于放示例的目录，不要在 `HelloAwA` 内执行：

```powershell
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
