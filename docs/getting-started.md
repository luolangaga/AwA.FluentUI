# 原 AwAUI 版快速开始

用 .NET 10 SDK 或可面向 `net10.0` 的更新 SDK。在 Windows 桌面先验证最小示例。GitHub Release 的 ZIP 是演示程序；应用项目依赖应使用单独下载的 `.nupkg`。

把下载的包放进本地目录。下面的命令不会修改全局包源或推送包：

```powershell
$packages = 'D:\packages\awafluent'
$upstream = 'https://api.nuget.org/v3/index.json'
```

`$packages` 改成实际文件夹，`$upstream` 用来还原平台及第三方依赖，也可以替换为你可用的镜像。版本号使用实际下载文件名；示例的版本组合不代表公网最新版本。

## 新建 Windows 应用

```powershell
dotnet new console -n HelloAwA -f net10.0 --no-restore
cd HelloAwA
dotnet add package Luolan.AwA.FluentUI --version 0.1.0-preview.3 --no-restore
dotnet add package AwAUI.Desktop.Windows --version 0.2.22 --no-restore
dotnet restore --source "$packages" --source "$upstream"
```

将 `Program.cs` 替换为：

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

运行 `dotnet run --no-restore`。这段代码安装主题并打开一个窗口，不注册媒体后端，也不启用自绘窗体。

## 从源码打包

在本仓库根目录执行：

```powershell
dotnet pack src/AwA.FluentUI/AwA.FluentUI.csproj -c Release -o artifacts/local-packages
```

打包输出是本地文件，不自动发布。若出现 `NU1101`，检查包名、版本与本地路径；`NU1301` 则检查上游源的网络或授权。媒体、窗口和浏览器是各自的验收路径；请参照仓库里的 Gallery 和已有详细参考，不要从这个示例推断全部兼容性。

## 本地尝试 Native AOT 构建（Windows x64）

以下命令显式要求 Native AOT，而非普通的自包含发布。它需要相应的本机 C++ 工具链；**命令或单次编译成功不能证明发布 ZIP 已通过 Native AOT 验收**。请查看对应 Release 的产物与实测记录，确认具体版本的发布方式和验证状态。

```powershell
dotnet publish samples/AwA.FluentUI.Gallery.Desktop -c Release -r win-x64 --self-contained true -p:PublishAot=true -o artifacts/gallery-aot-win-x64
```
