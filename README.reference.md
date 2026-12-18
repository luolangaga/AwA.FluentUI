# AwA.FluentUI

**把 [WinUIonWeb](https://github.com/Furry-Xiyi/WinUIonWeb) 的全部 WinUI 组件，以纯原生 [AwAUI](https://github.com/AwAUI/AwAUI) 控件、绘制与动画实现，并提供可交互 Gallery。**

参照 [AwA.Arc](https://github.com/AwAUI/AwA.Arc) 的组织方式：独立库项目 + 演示程序 + 测试，控件、主题、动效资源和示例分层放置。

> 本库**不使用 WebView、浏览器或 JS 桥**。所有界面都是 AwAUI 原生节点树，由 AwAUI 的样式引擎（CSS 子集）、布局、光栅化和输入系统驱动。

---

## 快速开始

```powershell
dotnet add package AwAUI --version 0.2.9
dotnet add package AwA.FluentUI      # 本库
```

```csharp
using AwAUI;
using AwAUI.Desktop;
using AwA.FluentUI;

return AwAppBuilder.Create()
    .UsePlatformDetect()
    .ConfigureHost(host => host.UseFluentUI())   // 注册 Fluent 主题 + 本库样式表
    .Run<MyApp>(args);

public sealed class MyApp : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        if (Lifetime is not DesktopApplicationLifetime desktop) return;
        var window = new Window(new WindowOptions { Title = "示例", Size = new Size(960, 640) })
        {
            Content = new StackPanel(
                new TextBlock("Fluent 控件") { Style = "font-size:20px;font-weight:600" },
                new Button("保存") { IsAccent = true, OnClick = _ => Console.WriteLine("saved") },
                new ToggleSwitch("自动保存") { DefaultIsOn = true })
            { Spacing = 12, Padding = 24 }
        };
        // Windows 11 原生窗口外观：Mica、圆角、深色标题栏；窗口显示后应用，并在激活时跟随系统主题。
        window.Opened += _ => FluentWindowChrome.TryApply(window, FluentWindowOptions.FromAppearance(SystemAppearance.Current()));
        window.Activated += _ => FluentWindowChrome.TryApply(window, FluentWindowOptions.FromAppearance(SystemAppearance.Current()));
        desktop.MainWindow = window;
    }
}
```

控件命名与 WinUI / WinUIonWeb 保持一致：`Button`、`ToggleSwitch`、`NavigationView`、`TabView`、`ContentDialog`、`CalendarView`、`ColorPicker`、`InfoBar`、`ListView`、`TreeView`、`MediaPlayerElement`、`InkCanvas`、`Chart` 等。

---

## 项目结构

```
src/AwA.FluentUI/            组件库
  Input/ Editors/ Collections/ Navigation/ Feedback/ Layout/ Media/ Visuals/
  Theme/                     Fluent 主题桥接、WinUI 主题变量、Win11 排版与动效令牌
  Window/                    DWM 窗口外观（Mica / 圆角 / 深色标题栏）、系统主题与强调色
  Visuals/Resources/         上游 9 套动画图标 + Gallery 标志的逐帧矢量资源
samples/AwA.FluentUI.Gallery/  原生 Gallery（导航、搜索、主题切换、复制代码、收藏）
samples/AwA.FluentUI.Docs/     官方文档站（同一套库编译成 WebAssembly，无 JS 框架）
samples/AwA.FluentUI.Docs.Core/ 文档内容（net10.0，可在测试中无窗口渲染验证）
tests/AwA.FluentUI.Tests/      覆盖、渲染、动效与交互回归测试
vendor/Generator/              AwAUI 组件属性生成器（源码引入，MIT）
licenses/                      上游许可与第三方声明
tools/import-resources.mjs     上游动画/主题资源的一次性转换脚本
```

## 设计要点

- **主题与样式**：`FluentControls.UseFluentUI()` 把 AwAUI 自带的 Fluent 主题、WinUI 主题画笔（由上游 `winuiThemeBrushes.css` 转换为原生命名空间）和本库控件样式表注册到窗口；全部通过 AwAUI 的 CSS 引擎解析，支持 Light / Dark / HighContrast。
- **动画**：`Motion` 提供 WinUI 的 Fast 83ms / Normal 167ms / Slow 250ms / Emphasis 333ms 与四条标准曲线；控件状态切换由原生 CSS 过渡和 `@keyframes` 驱动。`AnimatedIcon` / `AnimatedVisualPlayer` 按上游合成的原始帧率（多为 60fps）逐帧采样矢量，状态名（`Normal`、`PointerOver`、`Pressed`、`Copied`…）与标记点完全来自上游数据。
- **Windows 11 窗口**：`FluentWindowShell` 把整扇无边框窗体封装成一个组件（48px 标题栏、汉堡/返回按钮、内容栏位、三个全高平坦窗口按钮、八向缩放握柄、DWM 材质），`window.UseFluentChrome()` 负责 Mica、圆角、深色标题栏与系统明暗跟随；`FluentWindowChrome` / `FluentTitleBar` / `WindowResizeGrips` 也可单独使用。
- **可访问性**：交互控件使用原生按钮/输入元素并带有 `AriaLabel`、`aria-pressed`、`aria-expanded` 等状态；焦点框按 WinUI 规范绘制。

## Gallery

```powershell
dotnet run --project samples/AwA.FluentUI.Gallery
```

- 支持 `--software` 强制软件渲染。
- 左侧按分类浏览，顶部搜索（`Ctrl+F`）、前进/后退（`Alt+←/→`）、明暗主题切换；详情页可直接运行示例并复制 C# 代码。

## 官方文档站

文档站用**这套库自身**构建：`.NET WebAssembly` + `AwAUI.Browser`，页面由 AwAUI 的原生节点树渲染，没有 HTML 组件库、没有 JS 框架，也没有 WebView。

```powershell
dotnet publish samples/AwA.FluentUI.Docs -c Release -o artifacts/docs-web
node tools/serve.mjs artifacts/docs-web/wwwroot 5178   # http://127.0.0.1:5178/
```

内容：概览、安装、快速开始、主题与外观、动效、无边框窗口、实时演示、一致性说明、控件目录（315 个公开类型，可搜索、可深链接 `?page=…`）、Gallery 说明、许可与致谢。站内“实时演示”页运行的就是与桌面端相同的控件代码。

WebAssembly 无法枚举系统字体，站点内嵌两份字体：正文 Noto Sans SC 子集（SIL OFL 1.1），图标 WinUIOnWeb Fluent Icons（MIT）。子集按 `samples/AwA.FluentUI.Docs*` 里实际出现的字符生成，改文案后必须重新生成，否则新字会变成方框：

```powershell
node tools/collect-chars.mjs
python tools/subset-font.py artifacts/NotoSansSC-Regular.ttf artifacts/docs-chars.txt samples/AwA.FluentUI.Docs/Assets/NotoSansSC-Subset.ttf
```

测试 `FontCoverageTests` 会比对当前文案与字体覆盖，缺字直接失败。

默认使用 WebGL2 呈现（`AwAUI.Rhi.WebGL`）；创建失败或加 `?renderer=software` 时回退软件光栅化。页头会显示当前后端与像素比（例如 `WebGL2 · 1x`），卡顿时先看这里。

滚动开销用 `tools/scroll-bench.ps1` 通过 DevTools 协议实测（60 次滚轮、单核百分比）：

| 页面 | 优化前 | 优化后 |
|---|---|---|
| 控件目录（315 条） | 101% | **24%** |
| Gallery 文章 | — | 23% |
| 概览 | — | 28% |
| 空闲 | 52%（早期版本） | **2.3%** |

三项措施：控件目录分页（每页 30 条，避免每个滚轮事件重排上千个元素）、画布像素比上限 1（HiDPI 下少 2–4 倍光栅化面积，可用 `?dpr=1.5` 提高清晰度）、WebGL2 呈现。动效示例默认不自动循环播放。

## 内存

Release 版 Gallery 冷启动约 **235 MB 工作集 / 191 MB 私有**（`dotnet build -c Release` 后直接运行）。托管堆只占其中很小一部分：实测宿主 0.4 MB、主题样式解析 12.9 MB、首屏界面 4.1 MB，其余是 .NET 运行时、GPU 呈现目标与字体/图像缓存。

`awaui dev` 的热重载实例会额外持有诊断缓冲与增量程序集，实测可达 480 MB——看到 390 MB 时通常就是这种开发实例，而不是发布版。

## 交互性能（按 AwAUI「构建高性能组件」准则）

准则要求**连续指针运动不得写 `State<T>`**（会重建整棵子树），应改用 `Ref<Element>` + `SetStyleOverride` 走只重绘路径。审计与改造结果（以组件 `Build()` 次数为准，测试断言）：

| 控件 | 改造前（每次指针移动） | 现在 |
|---|---|---|
| ToggleSwitch 拖拽 | 重建 1 次 | **0 次**（`--fw-switch-offset` 样式覆写） |
| SwipeControl 拖拽 | 重建 1 次 | **0 次**（`transform` 覆写） |
| Rating 悬停预览 | 重建 1 次 | **仅星级变化时重建** |
| InkCanvas 书写 | — | 已是 `DrawingSurfaceElement.InvalidatePaint()` 只重绘 |
| Slider 拖拽 | 重建 1 次 | **0 次**：改为一性构建节点图，避免 `Attach` 在 `Build` 里读取内部拖拽 State |

另外顺手修好了开关的拖拽反馈：`--fw-switch-offset` 之前没有任何 CSS 消费，拖动时滑块其实不动。

截图：`artifacts/docs-intro.png`、`docs-motion.png`、`docs-controls.png`、`docs-demos.png`、`docs-window.png`。

## 覆盖范围

| 来源 | 数量 | 说明 |
|---|---|---|
| `src/components/*.vue` | 132 | 全部有 `AwA.FluentUI` 公开类型与 Gallery 示例 |
| 运行时额外注册类型 | 71 | 几何图形、集合布局、图标源、文本内联、导航过渡、资源字典等 |
| 动画资源 | 9 + 1 | 上游动画图标与 Gallery Lottie 标志，逐帧矢量 |
| Gallery 示例 | 220 | 17 个分类，每个示例都可挂载、渲染、交互 |
| 文档文章 | 11 | 概览、安装、快速开始、主题、动效、窗口、演示、一致性、控件目录、Gallery、许可 |
| 回归测试 | 141 | 覆盖、渲染、动效、交互、样式解析、文档文章渲染 |

回归测试会校验：上游组件名都有公开类型和示例、所有动画帧可解析、示例在 headless 渲染管线中可挂载/卸载、40+ 项交互断言、样式表解析零诊断、文档站每篇文章都能渲染，以及**原生 CSS 过渡确实逐帧插值**（对比过渡开始、中间、结束三帧的像素）。

```powershell
dotnet test tests/AwA.FluentUI.Tests -c Release
```

## 与上游的差异

诚实说明，避免"逐像素一致"的过度承诺：

- 布局与排版由 AwAUI 的 CSS 子集和文本引擎完成，个别仅靠浏览器特性实现的效果（如 `backdrop-filter` 真实模糊）在部分渲染后端上退化为半透明色。
- **Mica 不能透过客户区**：AwAUI 的呈现路径把整帧不透明写入窗口（D3D11 交换链 `DXGI_ALPHA_MODE_IGNORE`，软件路径为 DIB + BitBlt），DWM 材质只作用于窗口边框与阴影。已让客户区底色与 Mica 基色一致（浅色 `#F3F3F3` / 深色 `#202020`），因此接缝不可见；真正的实时模糊需要把呈现器改成带 alpha 的合成交换链。
- 控件的视觉模板以 CSS + 原生元素重建，而非 XAML 模板；尺寸、圆角、配色、时长、曲线对齐 WinUI 规范，但未做逐像素截图比对。
- `RichEditBox` 使用原生文本输入与格式预览；`MediaPlayerElement` / `CaptureElement` 依赖 AwAUI 的桌面媒体后端（Windows 上为 Win32 后端）。
- 尚未实现真正的内容延伸标题栏（AwAUI 桌面后端暂不支持），使用系统标题栏 + DWM 配色，因此仍保留系统标题按钮与窗口吸附。

## 许可

本库代码采用 MIT。上游素材许可见 [licenses/](licenses/)：WinUIonWeb、WinUIonWeb Gallery、AwAUI、Microsoft WinUI 与 Fluent System Icons。

## 浏览器版 Gallery（WebAssembly）

同一个 `GalleryView` 现在有两个宿主，因此 Gallery 本身即是组件文档：

```powershell
# 桌面（Win32 无边框窗口）
cd samples\AwA.FluentUI.Gallery.Desktop
dotnet run

# 浏览器（WebAssembly）——只监听 HTTP，不会有证书问题
cd samples\AwA.FluentUI.Gallery.Browser
dotnet run
# 打开 http://127.0.0.1:65446/

# 发布
dotnet publish samples\AwA.FluentUI.Gallery.Browser -c Release -r browser-wasm -o artifacts\gallery-web
node tools\serve.mjs artifacts\gallery-web\wwwroot 5179
```

三个项目：

| 项目 | 作用 |
|---|---|
| `AwA.FluentUI.Gallery` | 共享 UI 类库（多目标）：`GalleryView`、220 个示例、样式与资源 |
| `AwA.FluentUI.Gallery.Desktop` | 桌面宿主（WinExe，`net10.0`）：Win32 窗口 + 原生媒体后端 |
| `AwA.FluentUI.Gallery.Browser` | 浏览器宿主（`net10.0-browser`，WebAssembly SDK）：canvas + WebGL2 |

浏览器宿主用 `applicationUrl` 固定 HTTP 端口；不设时 `WasmAppHost` 会同时监听 HTTPS，而本机开发证书通常未受信任，浏览器加载调试符号时会 `Failed to fetch` 并白屏。确实需要 HTTPS 时执行一次 `dotnet dev-certs https --trust`。

多目标项目必须用 `-f` 指定框架。`--launch-profile` 是关键：不指定时 `WasmAppHost` 会同时监听 HTTPS，而本机开发证书通常未受信任，浏览器会在加载调试符号时报 `Failed to fetch`（表现为白屏）。若确实要用 HTTPS，先执行 `dotnet dev-certs https --trust`。

`Properties/launchSettings.json` 里已经放好两个 profile，Visual Studio / Rider 的启动下拉框同样可选。

`AwA.FluentUI.Gallery.csproj` 是多目标（`net10.0` 桌面 + `net10.0-browser` Web），用 `DESKTOP` / `BROWSER` 常量隔离平台差异：

| 能力 | 桌面 | 浏览器 |
|---|---|---|
| 窗口与标题栏 | Win32 无边框窗口 | canvas 全屏 |
| 摄像头预览 | FlashCap | 暂不支持（示例提示） |
| 本地媒体文件 | Media Foundation | 未接 |
| 图片素材 | 文件系统 | 仅字形回退（`wwwroot/Shell/Assets` 可补） |

Web 端默认 WebGL2（加 `?renderer=software` 回退），像素比默认限制为 1（`?dpr=1.5` 提高清晰度）。中文与图标字形内嵌在程序集里，因此无需系统字体。

示例目录在枚举时容错：某个示例在裁剪后的 WASM 上无法构造时会被跳过，而不是让整站白屏（`GalleryCatalog.Skipped` 记录数量）。