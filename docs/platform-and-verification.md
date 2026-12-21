# 项目结构、平台要求与验收

## 选对入口

| 路径 | 用途 |
|---|---|
| `src/AwA.FluentUI/` | 原库：AwAUI 节点、样式表、动作和 Windows 配合层 |
| `src/AwA.FluentUI.Avalonia/` | Avalonia 库：原生 Control、StyledProperty、模板、主题和平台服务 |
| `samples/AwA.FluentUI.Gallery/` | 原 Gallery 的共享页面与素材，不是桌面启动项目 |
| `samples/AwA.FluentUI.Gallery.Desktop/` | 原 Gallery 的 Windows 桌面入口 |
| [浏览器 Gallery](../samples/AwA.FluentUI.Gallery.Browser/) | 原渲染栈的 WebAssembly 入口，包含同一套快速开始教程 |
| `samples/AwA.FluentUI.Avalonia.Gallery/` | Avalonia 示例和 Windows 诊断入口，部分示例需要目标平台服务 |
| `tests/` 与 `tools/` | 两套各自的测试、逐像素／时间序列比较、验收脚本与记录 |

两套方案共享设计目标，而不是一个渲染器。业务数据和一些纯逻辑可以移植；控件属性、事件、模板、原生对话框和平台资源应分别适配。

## 源码构建与测试

从仓库根目录运行，先用 .NET 10 SDK 确认依赖能正常还原。仅需要桌面项目时，不必先编译浏览器文档站。

```powershell
# 原版
dotnet build samples/AwA.FluentUI.Gallery.Desktop -c Release
dotnet test tests/AwA.FluentUI.Tests -c Release

# Avalonia
dotnet build AwA.FluentUI.Avalonia.slnx -c Release
dotnet test tests/AwA.FluentUI.Avalonia.Tests -c Release
```

原版整体解决方案 `AwA.FluentUI.slnx` 还包含浏览器项目。要在 Windows 额外构建 WebAssembly，可安装 `wasm-tools` 工作负载：

```powershell
dotnet workload install wasm-tools
```

最后一行需要 Node.js，只用来提供本地静态文件。浏览器打开 `http://127.0.0.1:5178/`。正常源码构建使用 NuGet 的 AwAUI；开发者可有意用 `UseLocalAwAUI=true` 走 `.refs/AwAUI` 活动源码，但它不是普通安装要求。不要把源码模式测试当成包模式结果。

### 发布浏览器 Gallery

正式预览用 WebAssembly AOT 构建，滚动时减少解释执行的开销，不降低画布的原生像素密度。安装对应 .NET 10 SDK 的 `wasm-tools` 后，从仓库根目录运行：

```powershell
./tools/publish-gallery-web.ps1 -OutputDirectory artifacts/gallery-web
node tools/serve.mjs artifacts/gallery-web/wwwroot 5178
```

同一机器装了多份 SDK 时，可用 `-SdkVersion` 指定已装好 `wasm-tools` 的 .NET 10 SDK。只想快速打包做基线对比时，可用 `-Interpreter`，不建议把该构建当作正式的流畅预览。发布到静态站点时上传完整的 `wwwroot`（含 `.nojekyll`、`_framework` 和 `_content` 如存在），并在支持的站点上启用 Brotli 或 gzip。AOT 首次下载更大，已缓存的版本仍可直接复用指纹资源。



## 目前支持到哪里

| 范围 | 可用路径 | 仍需单独验收／未完成 |
|---|---|---|
| 常用控件 | 两套分别有按钮、开关、组合框、文本／数字输入、集合与导航等示例。Avalonia 版本保留原生绑定、焦点与模板。 | 全源 API、所有视觉状态、100/150/200% DPI、浅深色和高对比度、禁用／减少动效、逐帧动画并未全部对齐；相同控件名不保证全部迁移。 |
| 文件选择 | Avalonia 通过当前窗口的 `TopLevel.StorageProvider` 使用平台选择器；Windows 示例使用当前拥有者窗口。 | 不可用的平台、取消、文件权限和文件类型要单独处理；不承诺跨桌面或浏览器的对话框完全一致。 |
| Windows 窗体 | 系统窗体与自绘窗体是不同路径；DWM、Snap、系统菜单和窗口尺寸依赖真实 Windows 窗口与设备。 | 不以 Headless 或普通最大化通过替代真实 Snap 布局、系统菜单 Move/Size、八向缩放、跨屏不同 DPI 与触屏验收。请查对应验收记录。 |
| 媒体 | 原版依赖 AwAUI.Media 与宿主选择的后端；Windows Gallery 注册 Win32 后端。Avalonia 有 `VideoFramePresenter`、`MediaPlaybackController` 和可选默认控制条；Windows Gallery 有独立的受控静音验收。 | 仅安装 UI 包不等于拥有通用编解码器。其他系统、浏览器、音频输出、设备捕获／权限、所有容器格式和自定义控制条全屏不能从一段 Windows 静音样片推断。 |
| 示例和许可 | Gallery 可演示正常交互并附带部分诊断素材；资源归属见下方。 | 示例不是通用应用模板，测试覆盖也不等于端到端跨平台认证。 |

### Avalonia 媒体接入的边界

1. 由应用在选定平台打开媒体并实现 `IMediaPlaybackBackend`，提供连贯的播放状态和当前位置。通过 `MediaPlaybackController` 连接播放／暂停／停止／定位；只有明确标记为拥有的后端才由控制器释放。
2. 解码帧在 UI 线程交给 `player.Presenter.Present(frame)`。视频区与控制条独立排版，并非用一个原生子窗口盖住整个播放器。
3. `MediaPlayerElement` 默认不替代调用方的 `TransportControls`；要使用内置控制条，设置 `AreTransportControlsEnabled` 和 `UseDefaultTransportControls`，不传自定义控制条。可选窗口内全屏只镜像保留的位图与内置命令，不是操作系统全屏，也不会把调用方控件移到其他宿主。
4. Windows 样例的系统媒体后端要求 Windows 的 Media Foundation／Media Engine；格式是否可用由系统组件决定。仅静音验收通过时，不代表测试过声音、音量或所有解码器。Avalonia UI 本身不依赖原 AwAUI 的播放器。

### 资源说明

项目自有标志 `AwA-Mark.svg` 与其 PNG 应用图标是同一设计。Gallery 的 `TubaHome-hero-light.jpg` 和 `TubaHome-hero-dark.jpg` 是项目所有者提供的 Tuba Home 封面，来自 `TubaWinUi3.WinUI3/Assets/HomeHero`，不在这里另行宣称第三方素材许可。早期 Gallery 插图、动图和图标另有各自来源：[Gallery 美术资源](../samples/AwA.FluentUI.Gallery/Shell/Assets/NOTICE.md) · [第三方版权说明](../licenses/)。

## 看证据，再决定是否采用

- [原版 Gallery 对照记录](../tools/gallery-parity.md)与[测试矩阵](../tools/gallery-parity-matrix.json)
- [Avalonia 迁移清单](../avalonia-migration.md)、[功能验收](../tools/avalonia-feature-acceptance.md)、[视觉对照](../tools/avalonia-visual-parity.md)
- [预览记录](../avalonia-preview.md)按历史迭代书写；前面章节的旧限制不应覆盖后续章节的证据，反之单次通过也不能推广为全平台完验。

提交问题时请带上组件库版本、操作系统、语言、主题、缩放和复现步骤；如果是布局或动画差异，请说明对比的控件状态，并在能复现时附截图或录制时间范围。
