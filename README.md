<p align="center"><img src="samples/AwA.FluentUI.Gallery/Shell/Assets/AwA-Mark.svg" width="88" alt="AwA.FluentUI 标志"></p>

# AwA.FluentUI

面向 **AwAUI** 的原生 WinUI 风格组件库。用 AwAUI 节点、样式和动画实现界面，不需要 WebView。此仓库只维护原 AwAUI 版；Avalonia 实现使用独立的包、控件与主题。

## 看看 Gallery

![AwA.FluentUI 原版 Gallery 主界面](docs/images/gallery-home.png)

*原 AwAUI 版 Windows Gallery。可浏览控件、尝试交互与查阅示例。*

![控件目录与未完成标记](docs/images/gallery-controls.png)

*实拍控件目录；「未完成」表示未通过完整验收。*

## Windows x64 Native AOT

在 Windows x64 验证了原生 EXE 启动、首页和静音视频浮层。应用不加载 CoreCLR。 下载 AOT ZIP 后请解压整个目录再运行，不要单独移动 EXE；所需原生库和资源已经随包附带。

[Avalonia 独立仓库](https://github.com/luolangaga/AwA.FluentUI.Avalonia)

## 开始使用

- **只想试用：** 在本仓库 Releases 页面下载 Windows x64 Gallery ZIP，完整解压后启动 Gallery。私有仓库附件需要相应的 GitHub 访问权限。
- **在项目里用：** 从同一页下载 `Luolan.AwA.FluentUI` 的 `.nupkg`，按[快速开始](docs/getting-started.md)用本地 NuGet 源安装。这里不假定该包已发布到 nuget.org。
- **从源码运行：** 安装 .NET 10 SDK，在仓库根目录执行：

```powershell
dotnet run --project samples/AwA.FluentUI.Gallery.Desktop -c Release
dotnet test tests/AwA.FluentUI.Tests -c Release
```

更早的双库联合 Release 仍保留在原标签历史中。此仓库的新 Release 只发布原 AwAUI 版；Avalonia 版请到其独立仓库下载。

## 实现与边界

组件覆盖常用输入、导航、布局、反馈与集合控件。Gallery 是可运行的示例，不表示每种主题、DPI、动画和输入方式都已逐项对照。视频依赖宿主注册的媒体后端；Windows Snap、DWM 和自绘窗体属于 Windows 平台行为。原版还保留独立的浏览器 Gallery 与 WebAssembly 文档站源码。

[快速开始](docs/getting-started.md) · [详细历史参考](README.reference.md) · [视觉验收记录](tools/gallery-parity.md) · [第三方许可](licenses/)

项目代码采用 MIT。WinUIonWeb、Microsoft WinUI Gallery 与 Fluent System Icons 的独立资源归属见 [Gallery 素材说明](samples/AwA.FluentUI.Gallery/Shell/Assets/NOTICE.md)及第三方许可。
