# Avalonia 同功能端口：特性验收账本

范围：AwA 原库 → 独立 AwA.FluentUI.Avalonia 端口。这里的每项是可操作的**功能契约**，不是名字。“待验”不等于一定不存在；“同名”也不等于原契约齐全。公开声明数可用 tools/check-avalonia-surface.py 盘点；原 WinUI Gallery 的 220 条视觉矩阵、原 AwA 构建结果和本账本不能互相继承通过状态。关于范围和 326 个旧源码声明名的基线见 ../avalonia-migration.md。

## 记录模板

复制下面一行；每行只写一个明确可执行的行为与所需平台。同一控件的基础行为、焦点、动画和系统集成可拆成多行，分别晋级。

| 特性 ID | 源行为与引用 | 新实现与差异 | API | 行为 | 视觉 | 平台 | 证据、限制与可复测试 |
|---|---|---|---|---|---|---|---|
| e.g. INPUT-COMBO-ESC | 选中 B 后打开、用方向键预览 C，Esc 不提交，保留 B 与输入焦点；源文件/成员 | 新文件/成员；记录参数/命令/回调差异 | M 或 D | H、R 或 — | D、X 或 — | Windows: R；Browser: —；… | 条件、种子数据、操作、期望/实际、命令、测试名、日志/截图、未验分支 |

- **API**：M = 已查阅源与端口实现存在映射，仍不等于所有成员匹配；D = 已查阅并存在差异、替代或仅部分映射；— = 本轮未找到或未核对生产实现。只有确定与整个旧契约对应且完成 API 契约测试后才能在后续引入完整映射状态，不用计同名类代替。
- **行为**：H = 目标 headless 的具体用例已经通过；R = 对正确的实际端口进程/目标平台已跑原生交互；— = 未有已执行的对应证据。每次写测试名与断言范围，不能把测试源码、测试应用里的 Window 对象、成功构建或整套测试计数当作其他功能通过。
- **视觉**：D = 可用诊断对照但条件、帧网格或像素不严格；X = 同设置、同内容同状态的 RGBA 与适用动态的输入相对原帧均通过；— = 未具备该功能的同名对应、对照或验证证据。这里用“—”不替代有证据的“不适用”，确实无参考时写出核对链接；不缩放、补帧或者用最近帧填严格流程。
- **平台**：对每个交付目标写 R（真机）、—（未验）、N/A（必须记录能力边界与替代）。Windows Native/Browser/Linux/macOS 不互相替代。已验证的一项功能不推广到同平台其他能力。
- **证据字段**：记录源/端口版本（有提交时写提交）、构建配置、操作系统/平台、DPI/视口、主题/强调色/字体/语言/减少动效、所有者和输入方法、初始化条件、期望和实际、失败及原因、输出位置（能存保留无损原始文件与校验值）。不写真实密码、私有路径、设备内容或未授权输入。未执行就保留“—”。

## 证据批次 P2（0.1.0-preview.2）

源级复核范围：src/AwA.FluentUI 与 src/AwA.FluentUI.Avalonia 中下表的类/成员，tests/AwA.FluentUI.Avalonia.Tests 中的 InitialControlsTests.cs（17 项）与 ThemeTests.cs（1 项）。根协调者记录：独立 AwA.FluentUI.Avalonia.slnx 的 Release 构建 0 警告、0 错误；同一 preview.2 测试批次 **18 项 Avalonia headless 通过**，命令如下。编写者只读核对了测试定义和包，未重新运行构建、测试或 GUI；未发现本批次保留的 TRX，因此不编造测试产物路径。旧 AwA Release 另有 270 项测试通过，不计入 Avalonia。没有独立 Windows 系统窗体验收、平台媒体播放或匹配的 WinUI/Avalonia 无损视觉证据。

~~~powershell
dotnet test tests/AwA.FluentUI.Avalonia.Tests/AwA.FluentUI.Avalonia.Tests.csproj -c Release --no-build --no-restore --nologo
~~~

包存在性已实读：artifacts/avalonia-preview/AwA.FluentUI.Avalonia.0.1.0-preview.2.nupkg，SHA-256 `2c44d786276dabbebbc0a79b70eb36c9dfe8dd5c391b839105e466ebdabf1ad4`。包存在不证明发布、用户安装、运行或功能已迁移。

下表路径简记：**AwA/** = src/AwA.FluentUI/；**Av/** = src/AwA.FluentUI.Avalonia/；**T.** = InitialControlsTests 测试方法；**Theme.** = ThemeTests 测试方法。P2 下表均 `V=—`、`P=—`，即没有已知相应的视觉和真机平台通过，避免重复铺列后误读为整表通过。`H` 只代表同行列明的断言。

## 第一批功能级实测账本

| ID / 最小验收项 | 原行为 → 新实现与差异 | API / 行为 | P2 已有证据与下一步 |
|---|---|---|---|
| INPUT-COMBO-IDENTITY：同标签两个对象，索引 1 仍选第二个对象 | AwA/Input/Selection.cs ComboBox → Av/Controls/Selection/ComboBox.cs；编辑用 Avalonia 继承属性，WithHeader 返回单独包装，不等同旧 Header API | D / H | T.EditableComboKeepsIdentityWhenLabelsAreEqual：身份与标题 wrapper 存在。未验 UI 可编辑提交、Esc、禁用项、选择后焦点、弹出方向或动画。 |
| INPUT-TOGGLE-TRISTATE：True→null | AwA/Input/Buttons.cs ToggleButton → Av/Controls/Buttons/ToggleButton.cs，原回调与原生路由事件不同 | D / H | T.ToggleAndRepeatUseNativeStatesAndBoundedIntervals；程序化三态通过，不覆盖按 Space、实际点击或快速切换。 |
| INPUT-REPEAT-CONSTRAINT：延迟/频率参数 | AwA/Input/Buttons.cs RepeatButton → Av/Controls/Buttons/RepeatButton.cs，保留 500/33ms 默认和边界 | M / H | T.ToggleAndRepeatUseNativeStatesAndBoundedIntervals；只测默认值与负数矫正。长按计次、释放后不重触发、失焦停止需测。 |
| INPUT-SLIDER-DEFAULT：显式值优先 | AwA/Input/Slider.cs Slider → Av/Controls/Ranges/Slider.cs | M / H | T.AutoSuggestCanSubmitFreeFormTextAndSliderKeepsAnExplicitValue；构造时 20 覆盖默认 80。拖动、键盘、拒绝值、提交事件及刻度另测。 |
| EDIT-PASSWORD-UIA：默认掩码与 ValuePattern | AwA/Editors/Inputs.cs PasswordBox → Av/Controls/Editors/TextEditors.cs PasswordBox；实现有受控显示及专用 automation peer | D / H | T.PasswordBoxDoesNotPublishPlainTextToValueAutomation：合成字符串、默认遮蔽、peer 不是 IValueProvider。未覆盖系统级 UIA、复制/粘贴、按住释放/失焦重遮蔽和 IME。 |
| EDIT-NUMBER-EVAL：合法式与除零 | AwA/Editors/NumberBox.cs（double） → Av/Controls/Editors/NumberBox.cs（decimal、NumericUpDown）；保留表达式入口，但类型、范围和溢出语义不同 | D / H | T.NumberBoxParsesExpressionsAndRejectsDivisionByZero：2×(3+4)^2=98 和除零拒绝。culture、步长/循环、三个箭头模式及 Enter/Esc 需实测。 |
| EDIT-SUGGEST-SUBMIT：无建议仍提交原输入文本 | AwA/Editors/Inputs.cs AutoSuggestBox → Av/Controls/Editors/AutoSuggestBox.cs、原生 AutoCompleteBox。旧 ItemsSourceProvider/取消令牌/防抖不在这次扫描的 Av 新公开 API 中 | D / H | T.AutoSuggestCanSubmitFreeFormTextAndSliderKeepsAnExplicitValue：SubmitQuery 回送 free。实时输入、异步与过期结果、键盘选择未验。 |
| PICK-CALENDAR-DATE-ALIAS：Date、SelectedDate 同步 | AwA/Editors/Calendar.cs CalendarDatePicker → Av/Controls/Pickers/DateTimePickers.cs | M / H | T.CalendarAliasAndDateBoundsUseNativeSelectionProperties：设置日期边界后双向同步有效日期；未测试拒绝越界、打开/取消、格式、键盘。TimePicker/CalendarView 等成员不能借用此通过。 |
| PICK-COLOR-ARGB：保留 Alpha | AwA/Editors/Inputs.cs ColorPicker → Av/Controls/Colors/ColorEditors.cs，使用 Avalonia 颜色及包 | D / H | T.NativeColorPickerKeepsTheAlphaAndExpanderHonorsCancellation：ARGB 属性赋值并读回。颜色面板输入、HSV/Alpha 同步、无障碍未验。 |
| FB-INFOBAR-CLOSE：取消并报告程序化原因 | AwA/Feedback/Information.cs InfoBar → Av/Controls/Feedback/InfoBar.cs，新的事件参数类和 Avalonia 设置值路径 | D / H | T.InfoBarCanCancelCloseAndReportProgrammaticClose：取消不改状态，允许后触发 Programmatic，重开可用。用户关闭、动作按钮、窄栏、多级颜色/焦点与严格动画仍待独立证据。 |
| FB-BADGE-STATE：点/图标/数值为零来回切换 | AwA/Feedback/Information.cs InfoBadge → Av/Controls/Feedback/InfoBadge.cs，显示类型由端口 View 处理 | M / H | T.BadgeAndListPreserveNativeStateAndModelIdentity：默认点、设置图标、值 0、重回 −1。图标可读性、位置切换与字体未验。 |
| FB-PROGRESS-STATE：范围钳制与显式减少动效 | AwA/Feedback/Progress.cs → Av/Controls/Feedback/Progress.cs | M / H | T.ProgressControlsRespectNativeRangeAndExplicitReducedMotion：Value 钳制 40、Invalidate 属性、环直径及不确定状态。没有视觉证据说明真的在正确时刻停止、恢复动画。 |
| FB-EXPANDER-VETO：程序化展开可被取消 | AwA/Feedback/Disclosures.cs Expander → Av/Controls/Feedback/Expander.cs | M / H | T.NativeColorPickerKeepsTheAlphaAndExpanderHonorsCancellation：Expand/Collapse 与取消。打开方向、键盘、时序与压缩布局未测。 |
| FB-FLYOUT-LIFECYCLE：有归属锚点，允许取消开/关 | AwA/Feedback/Popups.cs Flyout → Av/Controls/Popups/Flyout.cs，原生 Popup 体系 | D / H | T.PopupOpeningAndClosingHonorCancellationOnAnOwnedAnchor：锚点归属与四个分支；其 TeachingTip 只断言默认不是轻触关闭，不能当 TeachingTip 交互通过。 |
| FB-DIALOG-REUSE：同 owner 首次 Primary，再次 None | AwA/Feedback/ContentDialog.cs ContentDialog → Av/Dialogs/ContentDialog.cs，Avalonia ShowDialogAsync owner | D / H | T.ModalDialogReturnsTypedResultAndReusesTheOwner：使用 Hide 驱动，不是按原生按钮。未覆盖 Escape、Tab 焦点还原、跨平台真正模态窗口与关闭取消。 |
| NAV-TAB-CLOSE：取消，然后关闭后台页不换当前选中项 | AwA/Navigation/Tabs.cs TabView → Av/Controls/Navigation/TabView*.cs | M / H | T.TabViewCanCancelClosingAndKeepsBackgroundSelection：两项同标题、取消后台关闭、精确选中对象、程序化添加。未验拖动重排、狭长溢出关闭、焦点/动画。 |
| COL-LIST-IDENTITY：两行同标签时仍选原对象 | AwA/Collections/Items.cs ListView → Av/Controls/Collections/ListView.cs | M / H | T.BadgeAndListPreserveNativeStateAndModelIdentity：程序化索引选中引用一致。批量变更、排序后选择、虚拟化回收和上下滚动焦点未实测。 |
| COL-TABLE-ADAPTER：原表格功能和新 DataGrid 不是同名迁移 | AwA/Collections/Items.cs TableView → Av/Controls/DataGrid/DataGrid.cs/DataGridColumns.cs，组件改用 Avalonia DataGrid | D / H | T.NativeGridCreatesBindableColumnsAndKeepsTheSelectedRow、T.NativeDataGridCanCommitATextCellToTheOriginalObject：绑定列、两对象同标签、可见、一格真实编辑器 Begin/Commit 回写。仍需多列类型、排序、Tab/方向键、取消编辑、异步/大量行与资源回收。 |
| THEME-INSTALL：安装两次不重复样式 | AwA/Theme/FluentControls.cs UseFluentUI → Av/AwATheme.cs Install + AwAOverrides.axaml，入口与资源不同 | D / H | Theme.ThemeCanBeInstalledTwiceWithoutDuplicatingNativeTemplates。T.PreviewControlsMeasureTogetherInAnActualAvaloniaWindow 另外断言同窗布局；该 Window 仍属于测试项目的 headless。高对比和系统 accent 动态变更未验。 |
| WIN-FRAME-DEFAULT：把标题区与 resize 留给系统 | AwA/Window/FluentWindowShell.cs / FluentTitleBar.cs / WindowSnapLayouts.cs → Av/Windowing/FluentWindow.cs；文档明示新端口尚不复刻旧自绘标题栏 | D / H | T.NativeWindowKeepsTheOperatingSystemFrame：检查 Full 装饰、非扩展客户区、最小宽度。不是原生系统 Snap、窗口恢复、角缩放或迁移显示器通过。 |
| WIN-FRAME-ACTIONS：原生桌面实操需要分项检查 | AwA/Window/IWindowActions.cs 与 WindowSnapLayouts.cs → Av/Windowing/FluentWindow.cs 公开 Maximize/Minimize/Restore/ToggleMaximize | D / — | 源码仅验证目标 UI 线程和 Can… 门控。最小化经任务栏恢复、系统菜单、鼠标悬停 Snap 选区、Win+Z、八边角与混合 DPI 需要逐项真机；不要把 WindowState 请求当系统动作成功。 |
| WIN-PICKER-OWNER：真实 owner 打开/取消/保存/文件夹 | 原 Gallery 媒体用 AwAUI 平台打开，Av/Windowing/FluentFilePicker.cs、FluentSaveAndFolderPicker.cs、PickerOwnerGate.cs 提供独立 owner 帮助方法 | D / — | 新源码有 top-level StorageProvider 和重复打开门控；尚未观察所需平台实际系统对话框或 picker 后的视频播放。用公开样本验证、取消后不访问私有文件。 |

## 高风险与未覆盖分账（不纳入上表已验证数）

| 范围 | 首个可执行验收 | 当前证据 |
|---|---|---|
| MediaPlayerElement / MediaTransportControls | 从已知公开示例原生打开→播放→暂停→seek→全窗→恢复；核实进度、音量和错误、可见控制条、不出现下半黑条。 | 以上 P2 扫描未观察对应 Av 生产类型，也没有端口视频平台证据。原 AwA 已修的黑边不转记。 |
| 相机、Ink、图表 | 无设备拒绝权限；Ink 压力/橡皮/撤销；图表多类型、动态数据、轴与滚动。分平台实测。 | 此次 Av 读取未找到成套生产实现；不推断第三方组件能力已集成。 |
| NavigationView/Frame/Menu 复杂路线与动画 | 选中、回退取消、响应宽度切换、键盘、溢出与轻触关闭，快速反选按同输入录帧。 | P2 读到 SelectorBar、TabView、SplitView，不替代完整导航或菜单。 |
| Browser 与其他平台 | 独立入口真实启动、渲染、键盘、文件选择、回退逻辑；不能用 Windows 特有能力假装支持。 | 已有可看独立 Avalonia Desktop Gallery 源，未看到已验收的 Avalonia Browser/文档或其他平台证据。 |
| 真实 WinUI 视觉 | 先做 ComboBox→InfoBar→TabView；每项至少留原版与候选的 normal/keyboard-focus/selected/disabled，匹配主题/DPI/输入锚点。 | 原 AwA 已有诊断矩阵与受约束 WGC 窗口工具，但该批次无端口可迁移 strict 条目。 |


### Preview 3 verified rows (2026-12-18)

In the Windows checkout the separate Avalonia solution built in Release, and 22 Avalonia headless tests passed. Preview 3 adds separately verified API and behavior slices; visual and interactive OS evidence are still pending.
- Layout.Grid: test asserts auto/star arrangement with row/column gaps and an attached cell; StackPanel, WrapPanel, Canvas, Viewbox use retained native layouts but some wrappers have no independent behavior test.
- ItemsRepeater: original ItemsSource and ItemTemplate preserved; with 2,000 items and a bounded native ScrollViewer, at most 40 containers exist at each endpoint and the last row is realized after scrolling to the end. UniformGrid alternative is not virtualized.
- NavigationView: test selects a second item with the same label through native ListBox; both item identity and the requested page object survive, selection and invocation are separate, and the pane toggles. Pointer-specific invocation, hierarchy, footer and responsiveness are still unverified/missing.
- CommandBar: the native overflow opens; enabled command receives the exact parameter, overflow checkbox state changes, and a disabled secondary command is presented disabled. Automatic ranked overflow and WinUI closed display modes are unimplemented.

### Native decoder acceptance on Windows (2026-12-18)

- Source: Controls/Media/Windows/WindowsVideoFrameReader.cs, Windows Media Foundation Source Reader, video-only RGB32. Test command: dotnet run --project tools/AvaloniaMediaDecodeSmoke/AvaloniaMediaDecodeSmoke.csproj -c Release -- <controlled-local-video>.
- Two prior project WMV fixtures (ASCII and Chinese paths) decoded actual 512 x 288 opaque BGRA frames at 0 and 40 ms with different content hashes. Seeking to 0 decoded the same initial frame. This verifies real Windows-only decode and seek, not synchronized audio, transport controls, frame cadence, fullscreen, or playback on any other OS.
- VideoFramePresenter accepts decoded BGRA through an Avalonia-owned WriteableBitmap rather than a child HWND. Gallery has a Windows-only first-frame preview through its native file picker, explicitly not playback. The interactive picker/preview path itself has not been verified in Preview 4 by the smoke command.

### Preview 5 verified scope (2026-12-18)

- Skia headless suite: 30 passed. Footer and main navigation expose exact original selected objects; selecting one clears the other. Native menu/control automation expands a submenu and toggles a real option. Native ScrollView test validates 600 to 1200 DIP extent on doubling zoom, focal anchor offset and clamping at maximum.
- Windows native playback smoke tool advanced through 7 PTS values on each project-generated English/Chinese-named WMV, displayed distinct real images, stopped at 200ms when paused, resumed after seeking to zero and stopped presenting on disposal. Gallery exposes local open, then Play, Pause and Back to start. There is no audio backend or sync, and the GUI route and playback on other platforms have not passed acceptance.
- Local package AwA.FluentUI.Avalonia.0.1.0-preview.5.nupkg produced with zero Release warnings/errors. Not published.

### Preview 6 verification (2026-12-18)

- 33 Avalonia headless tests, Release zero warnings/errors. New checks: fractional rating exposed through native range automation while clear respects read-only; five actual pips stay bounded on wrapped selection; native breadcrumb ellipsis invocation returns the original same-label parent object and index. Not equivalent motion, all bindings, or all platforms.
- Windows Source Reader and playback use MF_PD_DURATION. Known sample duration 12.144 s; requested 620 ms yielded 640 ms decoded first visible timestamp, then seeking to known EOF preserved last position without a new sample, and Play returned to zero. Gallery adds a real seek slider using duration when available; its full native user input path remains unverified. Still video-only in the shipped preview.
- Independent Media Engine probe reads two native streams off the same source and uses its shared engine clock. Muted with zero volume before source load/play, the 12.144 s dual-stream fixture advanced from 0 to about 2 s, and 47 distinct WIC BGRA frame hashes were read. This is evidence for the prospective backend's clock and video transfer, not audio output or A/V timing proof.
- Local package AwA.FluentUI.Avalonia.0.1.0-preview.6.nupkg. Not published.

Follow-up muted Media Engine diagnostic: native pause clock delta 0.000 ms over the sampled interval; request at 4.00 s settled on resume and transferred a frame at PTS 4.040 s. The paused-only seek did not settle before resume in this fixture; do not certify a paused still image in that engine yet.

### Preview 7 product integration (2026-12-18)

- Pivot native selection skips disabled tabs and wraps while preserving panel content objects. FlipView shows actual native Carousel content; retained page indicator follows or changes that selection. ToolTipService opens and closes the native anchored popup on the supplied owner. The suite covers these through live headless controls, not exact appearance.
- Windows Media Engine branch in the library uses a single native audio/video clock and transfers true BGRA video to the existing Avalonia presenter. One managed delivery may be in flight; pending native seek is pumped without presenting transient frames. The stand-alone product smoke ran with mute and volume zero, confirmed both tracks, actual decoded frame changes and a held clock while paused, then resumed at real PTS 4.000 s. The Gallery wires this engine and a selectable video-only fallback, with no audible output until someone selects Enable sound. Sound output and quantitative A/V sync are not verified; platform support is Windows only for this backend.

### Preview 8 verified slices

- 39 headless tests: GridView uses real containers, keeps original item identity and preserves selection when the layout reflows from three columns to two; not virtualized by default. NavigationView changes size bands with hysteresis while preserving selected page and a manual open override. ToggleSplitButton uses enabled native menu part when the primary command cannot execute, and opening the menu does not toggle the primary state.
- The reserved filename test uses an exact copy of the project WMV named with Chinese glyphs, # and %23. Both Source Reader and the shipping shared-clock Media Engine production branches pass load and actual muted playback. The rapid seek test accepts only a frame near 1.5 s after issuing an earlier 7 s request, and rejects a visible frame from the obsolete request. This is video and engine-clock evidence, not audible output. Package remains local; no platform claim outside tested Windows.

### Windows Avalonia GUI, permanently muted (2026-12-18)

The dedicated Gallery mode validates a local fixture hash and keeps a read-only lease; it does not show a file picker or enable sound. Run tools/accept-avalonia-muted-player.ps1 after building the fixture and the exact-title WGC tool. Its 20261218-013713-236 capture was from the exact launched PID at 192 DPI. The 180 × 518 center video crop contained 95 WGC frames and 79 consecutive pixel changes. During the classified playing interval, 26 compositor frames contained 16 distinct top-half and 16 distinct bottom-half images. After resuming, 31 samples had 31 distinct images in each half. Neither measured playing/resumed interval had even one qualifying black row at the bottom (RGB max ≤16 on >91% of pixels). Render delivery stopped during settled pause (no new WGC frames in the settled interval, displayed 0.76s label unchanged over 510ms). Scoped UIA skip and Play showed a new muted engine frame at or after 4s; 7.92s was the status at the end of recording, not the first post-seek label. This demonstrates real Windows GUI video through the port's pane, pause, jump and restart, not native picker traversal, audible output, measured A/V sync, or cross-platform playback. It is separate from the earlier AwA GUI black-region measurement and cannot claim a complete-player pixel match.


### Windows 11 custom-chrome proof of concept (opt-in Gallery, 192 DPI)

- --parity-awa-custom-chrome uses a real WindowDrawnDecorations theme, WindowDecorations.Full with extension enabled, 48 DIP top row and 46 DIP system command buttons. The stock Library FluentWindow/normal Gallery still uses the native frame. The acceptance fixture expressly declares when the OS did not extend the client area.
- The extended fixture verified title input through UIA ValuePattern. Scoped caption Invoke switched the native WindowPattern to Maximized and back to Normal. At 192 DPI the actual caption button was 92 x 96 physical; the owned HWND returned HTMAXBUTTON (9) at its center, HTCLIENT (1) at the search edit, and HTCAPTION (2) in drag space. Split non-client sampling against actual physical window/visible extents found HTLEFT/HTRIGHT/HTTOP/HTBOTTOM and all four distinct diagonal codes (13/14 in a 2D top-corner scan, 16/17 near the bottom). This is a native hit-test proof, not a physical resize or Snap Layouts assertion.
- Still unverified for this Avalonia window: actual Win+Z, maximizing-button hover and selecting a Snap zone, real resize drags at eight directions, title double-click, system-menu route and mixed-DPI resizes. Its top-left native resize zone includes invisible pixels; UIA visible rectangle alone gave wrong expectations. Keep the default native frame until behavior is actually demonstrated. The original library Snap results must not be reused as this fixture's result.


- Subsequent dedicated caption command smoke confirmed minimize via the real caption button (IsIconic), nonactivating restore of the same HWND, and Close via the real caption button; only the dedicated process exited. No physical or external input was sent.


### Native Windows picker to Avalonia muted playback, end-to-end

- tools/accept-avalonia-muted-picker.ps1 verified the exact owned #32770 Windows file picker and actual library storage path under --accept-muted-player-picker. Only two preexisting project-owned exact-hash WMV fixtures were allowed. No global keyboard/mouse events or system volume changes. The production playback backend ran muted throughout.
- Ordinary picker-sample.wmv became selection 2, actual muted A/V playback position reached 0.28s. After pausing at 0.28s, a genuine FileOpen dialog Cancel preserved selection 2 and the playhead exactly at 0.28s. Picking the Unicode filename ending in #%23.wmv then became selection 3, reset position and advanced to 0.48s while reporting the real muted A/V engine.
- This covers picker ownership, selecting both tested paths, decoded playback progress and cancellation. The earlier independent player fixture captured the top and bottom video region plus pause/seek; this picker run did not add a screen/audio capture or certify exact sound/A-V synchrony, all codec formats, negative fixture security cases, or other operating systems.

### 2026-12-18 04:43：已验收切片与下一道门槛
| 切片 | 已证实 | 尚未达到 |
| --- | --- | --- |
| 库级 Windows 11 自绘窗 | opt-in；真实最大化、还原、最小化、窄窗关闭；后台 HTMAXBUTTON/HTCAPTION/搜索框和八个边角命中；系统菜单命令存在 | 不宣称真实 Win+Z、悬停分区、分区落位、物理拖边或混合 DPI |
| MediaPlayerElement | 原生文件选择、取消保留、中文及符号路径、静音视频上下运动的无损样本；原库也复验了旧黑槽 | 真机有声/A-V 同步、其它播放器尺寸、视频格式和平台 |
| ComboBox | 非编辑 popup 行与原 AwA 同量级，深色 #4CC2FF 实心条保留且文本偏色减小；曾测编辑选区与开动画 | 未做完整主题、选中和焦点描边逐像素/逐帧矩阵 |
| ExpanderBase / InfoBarPanel | 实际页眉输入和开合互不干扰；通知横竖动作、高度及 UIA 标题消息 | 不是全部主题/自动换行的像素或动画验收 |
| SemanticZoom / RefreshContainer | 真机保留详情编辑状态、展平/概览；真机同事件刷新防重入和后续正常、Headless模拟鼠标手势 | 真机触屏、全方向拖动、SemanticZoom 捏合和分组联动 |
| FlipView | 横向/纵向真机实际按钮与边界；原库 Headless 纵向真实输入事件流模拟保留子内容 | 未验实体鼠标拖动、触屏、两库动效与多主题逐像素 |


### 2026-12-18: RadioButtons and native split flyout actions (preview.30)

The Avalonia port now has a reusable native RadioButtons group, not just independent RadioButton controls: a named group with optional header, 16-DIP column spacing, observable choices, templates, a two-way selected index, default selection, disabled-item skipping and keyboard movement. Windows UI Automation found one named group and four native radio options arranged in two columns. Default Hourly changed to Daily through the native radio action; it remained the sole selection. Script: tools/accept-avalonia-radio-group.ps1. Windows UI Automation also opened and closed the icon ToggleSplitButton with its native ExpandCollapse provider, found both visible alternatives, and kept the primary On (tools/accept-avalonia-toggle-split.ps1). No popup pixel or animation match is inferred. Release 133/133; package DLL SHA256 matches the tested build; no publish.


### 2026-12-18: SwitchPresenter and Case (preview.31)

Added native Avalonia conditional content selection with first matching or first default case, custom comparisons, observable changes, templates, and lazy content factories. Only the active branch is hosted. Direct native control instances can retain their data across selection changes, while lazy factories are called for a fresh view upon reactivation. The owned Windows UIA fixture checked initial online, offline edit, fallback, retained edit on return, and a fresh online view. Each step confirmed that inactive branches were absent. Script: tools/accept-avalonia-switch-case.ps1. Release 135/135 and local package DLL hashes matched; no publication.


### 2026-12-18: Native-frame comparison for Windows Snap (background)

The native-frame comparator and reusable AwA-frame fixtures share the 880x620 DIP client request and 330x310 DIP minimum properties. A background-only Windows A/B measured both at 192 DPI on a 2880x1704 physical-pixel work area. Actual clients both measured 1760x1240. Both have style 0x16CF0000 and extended style 0x00240100; each has native caption/system menu/resize/minimize/maximize bits. Visible DWM rectangles were 1764x1242 for AwA versus 1764x1300 for the native frame. No Snap was triggered, and configured minimum is not a measurement of actual WM_GETMINMAXINFO. Evidence: artifacts/avalonia-snap-compare-build/passive-pair-20261218-053019-968.json. Use tools/observe-avalonia-snap.ps1 for read-only measurements during a later human-operated dock/resize check; it supplies no keyboard or mouse input.


### 2026-12-18: PagerControl (preview.32)

Native Avalonia port of the AwA pager. Includes page button panel with noninteractive ellipses, native ComboBox and numeric entry, unbounded mode, first/previous/next/last controls, zero-based two-way index and visible current-page marker. Windows UIA found native group Message pagination and current page help on the selected button, following 7 -> 8 -> 40 -> 1 -> 2 -> 1 in the 40-page button panel. Next and Previous were disabled at their respective boundaries. Other modes are covered by focused headless tests; no pixel-match claim. Release 137 tests passed and the local preview package DLL hash matches the tested assembly.


### 2026-12-18: ParallaxView (preview.33)

Avalonia native port of the AwA clipped scroll-driven layer. Supports horizontal and vertical shift, reverse sign, start/end offsets, ratio limit, and optional extrapolation. Genuine Windows UIA on the scoped fixture used the source's native ScrollPattern; propping the source at 0%, 50%, 100%, 0% produced actual translated layer Y positions 0, -46, -92, 0 DIP relative to the fixed 64-DIP view. The fixture uses original AwA sample dimensions (340x64 banner, 92 DIP shift, 150 DIP scrolling source). A headless real routed wheel and hit-test verifies off-screen children do not receive clicks. No Windows framebuffer pixel-match or horizontal Windows scroll claim. Release 139/139, local preview DLL matches tested assembly. Script: tools/accept-avalonia-parallax.ps1.


### 2026-12-18: AnnotatedScrollBar (preview.34)

The Avalonia port layers native annotation buttons beside its native ScrollBar, preserving the real Track and Thumb. Labels are range-positioned and ordered, with crowding suppression, an accent for the current annotation, optional detail on hover or keyboard focus, and support for a linked ScrollViewer. Native Windows UIA found one named ScrollBar with RangeValue 0..100 and ordered annotation buttons. It moved the bar and linked list together at 0 -> 33 -> 66 -> 40 -> 100 using native annotation Invoke and range SetValue. In headless real routed input tests, click, hover, left/right keyboard navigation, page keys, thumb drag, wheel and independent axes were exercised. This is not physical input or a framebuffer comparison on Windows. Release 141/141; preview.34 local DLL matches the tested assembly. Windows fixture: tools/accept-avalonia-annotated-scroll.ps1.


### Manual Windows 11 Snap gate (not yet passed)

Use the same display and exact same build for native-frame and AwA-frame fixture windows. Keep other windows untouched. On each fixture: restore it; access Snap via Maximize hover and place it in a left zone; restore it; use Win+Z on that fixture and select a zone with the keyboard; restore it and drag a corner. Record the chosen zone and input method independently of the observer. Compare actual DWM visible bounds against the same monitor work area and the native-frame result; compare minimum drag bounds separately, not a hardcoded 1440x1704 outcome. If the flyout opens but a zone is too wide, inspect the minimum track size before changing the hit testing. If only hover fails, inspect the maximize hit target and nonclient behavior. A Maximize button, a hit code, a foreground window, or an approximately half-width rectangle alone is not proof of Snap. A second mixed-DPI display is a separate run.


### 2026-12-18: PersonPicture (preview.35)

Ported AwA's default 48-DIP circular image/initials/group/avatar surface plus numeric (99+ cap) or glyph badge, Unicode grapheme initials, native profile IImage and themed colors. Isolated Windows UI Automation at 192 DPI exposed exactly four named Image peers, each 96x96 physical pixels, for initials, badge, group and picture-plus-badge states. Decorative content did not introduce additional Image peers. Headless Skia pixel reads at 200% verify a wide image covers the circle center and upper edge while corners show the background. This does not imply unmeasured WinUI/AwA glyph or photo pixels match. Release 148/148; local package DLL matches the tested assembly. Windows fixture: tools/accept-avalonia-person-picture.ps1.


### 2026-12-18: VariableSizedWrapGrid (preview.36)

Real Avalonia panel port of AwA's variable-span dense wrapping: horizontal/vertical lane packing, 88x48 DIP sample cell sizes, spacing, span placement and resize without remounting the children. Windows UIA at 192 DPI verified that two wide items occupy two columns and a later normal item fills the earlier hole at (188,0) DIP with a 276-DIP panel. Narrowing to 182 DIP moves that same native Hotel button to (0,108) relative to the grid; the UIA runtime identity is unchanged and invoking it reaches the actual tile action. Headless tests cover reversed orientation and large span input. This is a layout/action diagnostic, not a pixel comparison. 151/151 Release tests; package DLL matches the tested assembly. Windows fixture: tools/accept-avalonia-variable-wrap-grid.ps1.


### 2026-12-18: Responsive Avalonia MediaPlayerElement (preview.37)

The previous Gallery layout was reproduced with a synthetic frame and no media: at 168x156 and 168x78 DIP it placed video below the viewport (y=231 DIP) and cropped commands. The native Avalonia layout element now reserves at least half the bounded height for its own retained VideoFramePresenter. Its transport slot uses a native ScrollViewer; the Gallery uses a wrapping toolbar with the same commands and native picker; status no longer overlays the video. Headless real frame readback and keyboard traversal cover both sizes and 14 synthetic commands. The library container itself leaves frame decoding and command behavior to the existing backend and supplied controls.

On real Windows at 192 DPI, with the approved and silent WMV, the 168x156 DIP Gallery viewport retained a fitted picture of 277x156 physical pixels. The 160x124 central crop has 106 captured frames, 105 changed, all 9,920 pixels in each half changing over the take; no static rows in this region. Native ScrollPattern reached 100 percent in the transport while the fitted video rectangle remained unchanged, and muted playback reached at least 7.92 s. Evidence artifacts/avalonia-narrow-muted-060908-506. Regular-size Windows native picker after integration again accepted ASCII and Chinese/reserved names; cancellation retained the paused position 2.32 s. Only the allowed fixture was used. Release 154/154, package DLL exact match; no publish or full parity claim. Script: tools/accept-avalonia-media-narrow-muted.ps1.


### 2026-12-18: ThemeShadow (preview.38)

Native content host port of original AwA elevation, 8-DIP rounded surface and preserved content focus; nonzero elevation renders outside the border unless explicitly clipped. Windows UIA found equally-sized native buttons and invoked the 24-DIP button. At 192 DPI the isolated real WGC frame (artifacts/avalonia-shadow-depths-061500-352) gave flat R=243 for elevation 0, and at 8 physical pixels below the respective card R=242, 229, 219 for elevation 4,12,24. This establishes native shadow decay and usable contents, not direct pixel parity with original AwA or another composition engine. Full Release 156/156, package DLL hashes matched. Fixture script tools/accept-avalonia-theme-shadow.ps1.


### 2026-12-18: PipsPager keyboard, UI Automation and vertical geometry (preview.39)

Arrow keys move actual native radio focus without committing; this can move beyond the visible set, and Tab out restores the selected page as the reentry point. Enter or Space commits with one event. Tests exercise horizontal, vertical and RTL layouts and a single visible pip window. Windows uncovered a separate native SelectionItem path: the radio could mark itself selected but leave the application on page 1. Native checked state is now synchronized to SelectedPageIndex without duplicating a click. Real Windows selected page 3 and verified the application output. The vertical geometry at 192 DPI was 456 px high before, then 216 px, matching original AwA and official reference: 48 px track width, two 48 px navigation buttons, five 24 px pips, zero extra pitch. Border/glyph pixels and physical Windows arrow input are not certified. Release 160/160; package DLL hash matches. Script tools/accept-avalonia-pips-vertical.ps1.

### 2026-12-18: SwipeControl reverse drag across an open tray (preview.49)

Native Avalonia now keeps the already-open side locked for the lifetime of a drag: reversing beyond closed clamps at zero. Release closes; a separate next drag can reveal/execute the opposite side. A drag starting closed can reverse normally; cancellation and loss of capture restore the original open side. Mouse/touch, four directions, action/scroll ownership and cancellation are covered by 18 focused tests; full Release 199/199 and isolated Gallery 0 warnings/errors.

Windows acceptance: `tools/accept-avalonia-swipe-no-cross.ps1` with `artifacts/avalonia-swipe-cross-49` opens Left through the owned fixture, replays two app-local routed drags and observes Left -> None -> Right. The opposite action is exposed through UI Automation only after the second drag. This is a real Windows app test, not global synthetic mouse/touch or a physical-input claim.

Local package `artifacts/avalonia-preview/AwA.FluentUI.Avalonia.0.1.0-preview.49.nupkg`; its library DLL, the test DLL copy and isolated Windows fixture DLL matched SHA-256 `BA17FDFB64C885FD6C6EE3E7AF668A5A6F2CC371C77AA377BE6006113E1CB79D`. Not published.

### 2026-12-18: Avalonia preview.50 integration and Windows evidence

- Editable ComboBox: the collapsed ArrowUp case was red, then joins ArrowDown on the editable opening path without changing PageUp/PageDown or modified-key routing. Focus, selection/text and Escape baseline hold; Combo focused Release 25/25. The isolated Windows Gallery, tools/accept-avalonia-combo-editable-keyboard.ps1, observed UIA Expanded, all fourteen rows above the editor and selected index 2 / value 10. Local Avalonia routed key replay, no OS-global keys.
- Swipe Reveal: 12 DIP label, built-in icon slot 16 DIP, 2 DIP layout gap and 4/4/4/2 inset, without changing Execute, custom icon dimensions or action identity. Swipe focused 20/20. True Windows 192 DPI: the two 280x124 crop action groups both showed separate actual icon/label ink (13 physical-pixel ink gap; not equal to the 2 DIP layout gap). Artifacts avalonia-swipe-content-074752-266 and avalonia-swipe-palette-074751-087: RGB245 for both action backgrounds and outside press still closed while reaching the neighbor once.
- FlipView: default full-page track shows the real adjacent realized control during horizontal/vertical drag, selection remains unchanged until commit, preview absent from Control view/UIA and Tab navigation. Existing/native fractional or consumer panel modes are preserved. Release focused 17/17 covered mouse/touch, LTR/RTL, recycling/attachment, template churn and collection changes. Windows tools/accept-avalonia-flipview-neighbor.ps1, artifact avalonia-flip-neighbor-074731-816: in a 120x108 diagnostic crop green neighbor pixels were 0 before, 9360 at 45 DIP hold and 0 after release; selection stayed page 1. 75 DIP release exposed page 2. The solid colors label fixture pages and do not imply visual component or motion frame equality.
- Full Avalonia Release 211/211; isolated Gallery no warnings or errors. Local artifacts/avalonia-preview/AwA.FluentUI.Avalonia.0.1.0-preview.50.nupkg library SHA-256 8FAA164AC62F8F0C0D7B9439530ABB7ADA1F6422CAFC980740245A82213F36EC matched both full test and isolated Windows Gallery DLLs. Not published.

### 2026-12-18: Windows A/V engine paused seek without playback resume

New tools/accept-avalonia-muted-paused-seek.ps1 runs the isolated preview.50 Gallery against the same SHA-256-pinned 512x288 approved muted WMV. Three independent native Media Foundation sessions reported a stable paused frame at 2.68/2.72/2.68 s, stepped to a presented frame at 4.00 s in 175/166/160 ms of post-invoke observer polling, and stayed at 4.00 s for another 450 ms. No Play was invoked after pressing Skip to 4 seconds, no volume changes and no user files. The measured elapsed time starts after the automation invocation returns, not end-to-end latency. This supplements tests that immediately resumed after seek and does not prove audible A/V sync, arbitrary codecs or the later reusable library controller integration.

### 2026-12-18: Reusable Avalonia playback controller and real Windows opt-in transport

The library now exposes MediaPlaybackController, IMediaPlaybackBackend, immutable playback snapshots and reusable MediaTransportControls. Hosts opt in via UseDefaultTransportControls; legacy custom transport/presenter continues to take precedence. Default toolbar exercises Play/Pause/Seek/Stop, lifecycle, clamping and dismissal, with queued old-session updates ignored and only owned backends disposed. Isolated Release 10/10 with fake-backend lifecycle, native controls and Windows adapter state coverage.

The separate --accept-muted-player-library path uses the existing Windows A/V backend with the exact approved SHA-256 fixture and permanent mute. Unchanged normal sample and other acceptance paths. tools/accept-avalonia-muted-library-player.ps1 on the fresh isolated Gallery (0 warnings/errors) observed Ready 0.00 -> Playing and Pause at real 0.08 -> Paused 4.00 without resume -> Stopped 0.00. Each seek/stop timestamp came from a delivered frame, not the requested position. Play/Pause/Stop were real library controls; the precise 4-second acceptance button calls library Seek, so this run did not prove slider UIA commit. No audible sync, arbitrary codec, fullscreen or auto-hide claim. Earlier debug output demonstrated an older isolated MSBuild output was stale; fixed source was verified only with fresh isolated artifacts and the exact owned process/title.

### 2026-12-18: Preview.51, FlipView preserves release pose and real library transport

Original retained FlipView probe (artifacts/flip-release-reference-probe/reference-samples.txt) proved 333 ms easing from actual held pixels (.1,.9,.2,1), for commit, short release and cancel. Avalonia default full-page two-axis route now keeps both rendered controls in their exact release pose at t0, then uses that same curve. True image tests sampled t0, 24, 80 and 333 ms for both axes, including subthreshold/cancel; only one selection event at commit. ReduceMotion and system animation suppression settle immediately without the default transition replay; caller custom transitions and native/fractional behavior retain ownership. Nonadjacent loop hops not claimed as covered.

On Windows at 192 DPI (system motion enabled, read-only), tools/accept-avalonia-flipview-continuity.ps1 started scoped WGC before local 75 DIP replay. artifact avalonia-flip-motion-075950-518: green neighbor span in a 24x516 region built 0 -> 138 while held, then 248/330/430/479/485/491 and on to 516, never moving backward. This proves multiple presented release stages and the endpoint, not exact timing relative to pointer release on WinUI. Native app-replayed pointer, not OS inputs.

tools/accept-avalonia-muted-library-player.ps1 -Build Preview51 revalidated the exact final Gallery: Ready 0.00, Playing 0.20, Paused 0.40, seek while paused 4.00, Stop 0.00. The legacy narrow permanently muted route also passed: 277x156 physical-pixel video at 192 DPI, native controls scrollable to 100%, 111 captured frames/103 changed (avalonia-narrow-muted-075936-528). No audio output, audible sync, fullscreen or codec-general claim.

Full Avalonia Release 226/226, isolated Gallery 0 warnings/errors. Local pack artifacts/avalonia-preview/AwA.FluentUI.Avalonia.0.1.0-preview.51.nupkg; library DLL SHA-256 61598B9F96A9E9E88BB4EAA631597E869E6E88EE06615922C0A09157E250E4BA matched package/tests/Windows, not published.
