<p align="center"><img src="samples/AwA.FluentUI.Gallery/Shell/Assets/AwA-Mark.svg" width="96" alt="AwA.FluentUI 标志"></p>

# AwA.FluentUI

用原生控件实现 WinUI 风格界面。仓库维护两套独立的 .NET 10 组件库：一套面向 AwAUI，一套面向 Avalonia。都不是 WebView 封装；同名控件也不意味着 API、平台行为或像素完全相同。

| 你的项目 | 选这个库 | 初始化方式 |
|---|---|---|
| 已使用 [AwAUI](https://github.com/AwAUI/AwAUI)，想沿用原生节点、主题和动效 | `AwA.FluentUI` | `host.UseFluentUI()` |
| 已使用 Avalonia，想用原生控件、绑定和模板 | `AwA.FluentUI.Avalonia`（预览） | `AwATheme.Install(this)` |

**第一次使用？** 从[快速开始：安装与两个最小项目](docs/getting-started.md)选一条路线。NuGet 指南从本地包源安装，不假设预览包已发布至 nuget.org。

## 下载与试用

在仓库的 **Releases** 页面找对应版本：原 AwAUI 与 Avalonia 各有一份 Windows x64 Gallery ZIP，解压后运行对应的 Gallery；同时提供两个 `.nupkg`，用于项目依赖。ZIP 是演示程序，`.nupkg` 是开发用组件包，不要混用。访问下载附件需要具备该仓库的权限。

### 从源码运行 Gallery

要求 .NET 10 SDK；这两个桌面示例先在 Windows 上运行。从仓库根目录执行：

```powershell
dotnet run --project samples/AwA.FluentUI.Gallery.Desktop -c Release
dotnet run --project samples/AwA.FluentUI.Avalonia.Gallery -c Release
```

Gallery 是控件、交互和诊断的示例，不是完整的业务播放器，也不是兼容性证书。原版另外提供[浏览器 Gallery](samples/AwA.FluentUI.Gallery.Browser/)和[WebAssembly 文档站源码](samples/AwA.FluentUI.Docs/)，不代表 Avalonia 已完成浏览器移植。

## 查看支持范围

- [项目结构、平台要求与验收状态](docs/platform-and-verification.md)：媒体后端、文件选择器、窗口操作和未完成项。
- [Avalonia 迁移清单](avalonia-migration.md) · [Avalonia 预览记录](avalonia-preview.md) · [功能验收](tools/avalonia-feature-acceptance.md)
- [原版 Gallery 视觉对照](tools/gallery-parity.md) · [Avalonia 视觉对照](tools/avalonia-visual-parity.md)
- [原 README 归档](README.reference.md)：保留早期架构、Web、字体、性能和对照记录；历史安装命令和统计不作为当前指南。

## 来源与许可

项目代码采用 MIT。设计和资源参考 [WinUIonWeb](https://github.com/Furry-Xiyi/WinUIonWeb)、[WinUIonWeb Gallery](https://github.com/Furry-Xiyi/WinUIonWeb-Gallery)、[Microsoft WinUI Gallery](https://github.com/microsoft/WinUI-Gallery) 和 Fluent System Icons。[第三方许可与说明](licenses/)与[Gallery 美术资源来源](samples/AwA.FluentUI.Gallery/Shell/Assets/NOTICE.md)分别列出来源。Gallery 使用项目创作的 [AwA 标志](samples/AwA.FluentUI.Gallery/Shell/Assets/AwA-Mark.svg)；浅色／深色封面来自项目所有者提供的 Tuba Home 封面，不归入上述第三方插图或其许可声明。
