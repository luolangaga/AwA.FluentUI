# AwA.FluentUI → Avalonia：同功能迁移清单

本文件记录旧引擎基线、迁移边界和可核验的完成条件，不是迁移完成声明。旧 src/AwA.FluentUI、AwA Gallery 与原 WinUI 验收资料继续独立维护；Avalonia 版本使用独立库、命名空间、示例入口和测试结果，不反向接入 AwAUI 渲染，也不覆盖旧产品。同名类型、相似皮肤、未测平台和单纯构建成功均不表示迁移完成。

## 已盘点的源范围

- src/AwA.FluentUI：58 个手写 C# 源文件、13 个 CSS 文件、10 个功能目录；**326 个不同的顶层 public 声明名**，包括控件、枚举、记录、数据/布局类型和一项委托。这不等于 326 个控件，不含嵌套类型、成员、生成代码或外部包的继承 API；逐目录名单见附录。
- 9 个 Gallery 示例源码文件、20 个现有测试源码文件、43 个不同的桌面 --parity-… 参数。43 是参数种类，不是覆盖率。另有共享 Gallery、Desktop、Browser、Docs/Core 与 Docs/WebAssembly 五个测试以外的样例/文档项目。
- AwA 源项目使用 net10.0、AwAUIVersion=0.2.22，联动 AwAUI、DataGrid、Media、Charts 和分析器 AwAUI.Generators；这些不是新 Avalonia 控件库可依赖的运行时。涉及这些包的部分要迁移协议和功能，不是照抄类型名。
- 视觉资产包括 9 份压缩动画图标、Gallery 标志、字体/图标及笔刷。移植前核对原许可证与实际资产来源、字体 fallback，不因迁移而丢失授权说明。
- tools/gallery-parity-matrix.json 的 **220 项**属于“AwA 与 Microsoft WinUI Gallery”对照目录，含示例和布局/资源子类型，不是源公开 API 名单，也不是 Avalonia 移植分母。这次读取：**22 静态诊断、21 动态诊断、198 两类均未采集、0 strictPass**；Gallery shell 独立计数。Avalonia 不继承其中任何通过状态。

## 功能分组与验收缺口

以下均为源契约/迁移方案；本文编写时未执行 Avalonia 构建、启动或功能验收。新库实际状态以对应源码、测试与证据为准，未列证据的范围按未验收计。

| 源功能组 | 声明 | 迁移与验收重点 |
|---|---:|---|
| Input | 19 | Button、Repeat、Toggle、CheckBox 三态、Radio 分组、Slider、Rating、Split/DropDown、ComboBox。保留命令与事件、初始默认与受控值、禁用项、键盘焦点、长按重复、取消点击；ComboBox 验证选中项身份与重复标签、Esc 复原、选择后焦点、可编辑过滤/提交、上下弹出和轻触取消。 |
| Editors | 37 | TextBox/PasswordBox/AutoSuggest、NumberBox、富文本和行内元素、颜色与日期时间。验证文本清空/复制粘贴/IME/撤销、密码默认隐藏且窥视释放必还原且不将实际值暴露给日志或辅助技术、异步建议取消/陈旧结果、NumberBox 表达式/步长/溢出/本地化、日期范围与单多选、颜色 RGB/HSV/Alpha。 |
| Collections | 53 | List/Grid/Tree/Table、分组和模板、Repeater、滚动/分页、SemanticZoom、刷新/Swipe。验证键盘/程序化/指针选择与范围、三态、集合变更时的选中对象和锚点、离屏虚拟化/容器回收、组合滚动及树嵌套、刷新取消和资源释放。不用普通非虚拟化列表顶替复杂布局。 |
| Navigation | 49 | NavigationView、Frame、TabView/Pivot、SelectorBar、Breadcrumb、SplitView、CommandBar/Menu。验证前进/后退与取消跳转、选中及焦点分离、层级项、标签新增/关闭/重排/溢出、响应式面板、Escape/轻触取消、嵌套子菜单、状态/动画重入。 |
| Feedback | 26 | ContentDialog、Flyout/Popup、TeachingTip、ToolTip、Expander、InfoBar/InfoBadge、进度与 SettingsCard。验证对话框返回值和关闭取消、关闭原因及事件顺序、所有者与焦点还原、嵌套弹出/遮挡/碰撞、语义级别/公告、确定/不确定进度、降低动效，以及宽度改变时标题/说明/操作从行到列。 |
| Layout | 39 | 布局、资源呈现及形状。验证测量/安排、Auto/星号/指定尺寸、适应列切换、嵌套面板、相对排列、换行、字体与长内容、本地化和 RTL；用真实虚拟化与滚动数据验布局，不仅看静态匹配。 |
| Media | 35 | 播放器及控制条含播放/暂停/停/seek、音量/速率/循环、缩放/全窗、快捷按钮、海报、错误与状态；原生文件打开、视频下半区域不黑、文件句柄释放。CaptureElement 需验帧回调/取消/截图及无设备/拒绝权限；InkCanvas/InkToolbar 与 Chart/轴/线面积柱需验压力/橡皮/撤销和数据/坐标/缩放。不能用静态海报或普通视频元素替代 HWND 合成及媒体功能。 |
| Theme | 21 | 用 Avalonia 主题入口+资源字典+ControlTheme 承接 UseFluentUI 的角色，不装载 AwA CSS。保留亮/暗/高对比、强调色、焦点轮廓、文字度量与资源覆盖顺序。验证动态切换、局部覆盖及减少动效。 |
| Visuals | 34 | 图标/字形/位图/SVG/头像、遮罩、阴影、画刷、动画与系统背景。验证颜色绑定、普通/悬停/按下/释放/复制状态、卸载回收、RTL 和 100/150/200% 缩放。系统 Mica/Acrylic 和应用层模糊的差异需显式标注。 |
| Window | 13 | 迁移 FluentWindowShell、FluentTitleBar、WindowResizeGrips、WindowActions 与原生桥。Windows 核验最大化/还原/最小化/关闭/系统菜单/Snap、8 方向、拖动、显示器工作区与混合 DPI、句柄销毁及重新关联；其他后端保留可用普通窗口，并标注不适用项。 |

## Avalonia 实现路径

1. **隔离新库与入口。** 新增独立可打包库、独立 Gallery 和 headless 测试。旧库及旧构建目标不因新项目回归；可共用经测试的纯业务逻辑，不能把 AwA Node、UIHost、事件或旧渲染程序集带进新包装层。确认各目标的 Avalonia 包版本一致。本清单不假定已选定包号。
2. **迁移交互契约，而非宣称二进制兼容。** 内容改用 Avalonia Control/数据模板，可绑定状态采用合适的 StyledProperty 或 DirectProperty，输入转换为路由事件/回调，ControlTheme、TemplatePart、伪类和用户可替换模板承接皮肤。建立明确对应表以记录签名变化；先明确受控状态和事件顺序，再补细视觉。空实现遇到现有 API 不应默默成功。
3. **分平台接线。** 文件选择用 TopLevel.StorageProvider，区分取消、无 provider、不支持与不可读；不假定一定有磁盘路径。视频、设备捕获、系统背景、原生窗口句柄通过能力接口接入，不能把 Windows 系统菜单、DWM/Snap 或相机视作 Browser 的默认能力。原生子视图须验裁剪、层级、释放和 fallback；没有同功能 backend 时明确未移植。
4. **阶段执行，保留全范围。** 主题/窗体/焦点及常用输入；编辑/日期/弹出/反馈/导航；虚拟化集合/布局/富文本/图标动画；媒体/相机/Ink/Chart、各平台、Gallery/Docs 与打包。隔离源码可并行，GUI/真机与共享 solution 集成串行。
5. **分别记录功能和视觉。** 每个源声明保留“未移植 / 只有 API 或模板 / 行为经测试 / 目标平台真机已验”状态，平台缺口另列；视觉使用“未采集 / 诊断 / 严格”。语义测试、构建、目录展示、局部像素不能填满功能/平台/严格视觉三列；无 Microsoft 同名对应的自定义类型仍需功能验收。

Avalonia 官方参考（按所选版本逐一核对）：[Templated controls](https://docs.avaloniaui.net/docs/custom-controls/templated-controls/)、[Defining properties](https://docs.avaloniaui.net/docs/custom-controls/defining-properties)、[Native interop](https://docs.avaloniaui.net/docs/app-development/native-interop)、[Storage Provider](https://docs.avaloniaui.net/docs/services/storage/storage-provider)、[Supported platforms](https://docs.avaloniaui.net/docs/supported-platforms)。

## 完成门槛与证据

- **构建与独立性：** 新库、Gallery、各声明平台入口、文档和测试通过；旧 AwA 回归不下降。公开文档说明换名和行为差异，无空控件或吞错。
- **功能：** 每项功能覆盖初始值、程序化/绑定改变、用户操作与取消/禁用/失焦、卸载。布局或异步控件增加长内容/千项/快速重入。语义与焦点可以 headless 验收，实际原生输入、弹层/存储和帧节奏在目标桌面验收。
- **重点 Windows 真机：** 最大化/还原、最小化及从任务栏恢复、真实鼠标悬停 Snap 布局并选区、Win+Z、Win+方向键、八方向拖拽、系统菜单 Move/Size、跨不同缩放显示器。媒体实际打开文件、调整窗口/全窗并确认下半区域无黑条。通过独立夹具 HWND/进程身份和前台守卫发送真实鼠标/键盘，失败不向其他窗体发输入；旧 AwA 真机结果不能转记给 Avalonia。
- **视觉：** 同样例/内容/状态/主题/强调色/DPI/视口/locale/输入方式；原始无损逐帧保留 compositor 时间戳和输入相对时间，不缩放、不插帧、不用最近帧冒充精确。现有比较器只校验像素；现有捕获器限制窗口标题、进程身份、popup owner，新库复用前扩展允许规则和安全测试，不能放宽成桌面采集。浏览器和跨平台功能证据不能替代 Windows 参考。
- **汇报：** 源 API 台账、功能、平台、严格视觉四个分母分别统计。每个“完成”附源/新实现路径、行为测试及实际运行证据、未测硬件与环境。不把保留原工作、计划或同名实现报成验收。

## 附录：旧库顶层 public 声明名称

由旧库 C# 目录静态扫描生成。嵌套/生成器产物、方法/属性/事件和外部继承成员尚需逐一核对。本附录不是新库已实现 API 表。


### Collections（53）

`ActivityFeedLayout`、`AnnotatedScrollBar`、`CollectionLayout`、`CollectionViewGroup`、`CollectionViewSource`、`DataTemplate`、`DataTemplateSelector`、`FlipView`、`GridView`、`GroupStyle`、`ItemContainer`、`ItemsControl`、`ItemsPanelTemplate`、`ItemsRepeater`、`ItemsRepeaterScrollHost`、`ItemsStackPanel`、`ItemsView`、`ItemsWrapGrid`、`LinedFlowLayout`、`ListBox`、`ListView`、`ListViewSelectionMode`、`PageSelector`、`PagerButtonVisibility`、`PagerControl`、`PagerControlDisplayMode`、`ParallaxView`、`PipsPager`、`RefreshContainer`、`RefreshPullDirection`、`RefreshVisualizer`、`RefreshVisualizerState`、`ScrollAnnotation`、`ScrollBar`、`ScrollBarVisibility`、`ScrollContentPresenter`、`ScrollView`、`ScrollViewer`、`SemanticZoom`、`StackLayout`、`SwipeControl`、`SwipeItem`、`SwipeItems`、`SwipeMode`、`SwipeSide`、`TableView`、`TreeView`、`TreeViewItem`、`TreeViewNode`、`TreeViewSelectionMode`、`UniformGridLayout`、`VariedImageSizeLayout`、`VirtualizingStackPanel`。

### Editors（37）

`AutoSuggestBox`、`Bold`、`CalendarDatePicker`、`CalendarView`、`CalendarViewDisplayMode`、`CalendarViewSelectionMode`、`CharacterCasing`、`ColorPicker`、`ColorSpectrumShape`、`DatePicker`、`DateTimePickerFlyout`、`EditorField`、`Hyperlink`、`InlineUIContainer`、`Italic`、`LineBreak`、`NumberBox`、`NumberBoxSpinButtonPlacementMode`、`NumberBoxValidationMode`、`Paragraph`、`PasswordBox`、`PasswordRevealMode`、`PickerColumn`、`PickerField`、`RichEditBox`、`RichTextBlock`、`RichTextBlockOverflow`、`RichTextFormat`、`RichTextRun`、`Run`、`Span`、`TextBlock`、`TextBox`、`TextHighlighter`、`TextRange`、`TimePicker`、`Underline`。

### Feedback（26）

`ContentDialog`、`ContentDialogButton`、`ContentDialogClosingEventArgs`、`ContentDialogResult`、`ExpandDirection`、`Expander`、`ExpanderBase`、`Flyout`、`FlyoutAnimation`、`FocusVisual`、`InfoBadge`、`InfoBar`、`InfoBarCloseReason`、`InfoBarClosingEventArgs`、`InfoBarPanel`、`InfoBarSeverity`、`Popup`、`ProgressBar`、`ProgressIndicator`、`ProgressRing`、`SettingsCard`、`SettingsCardContentAlignment`、`TeachingTip`、`TeachingTipHeroContentPlacement`、`ToolTip`、`ToolTipService`。

### Input（19）

`Button`、`CheckBox`、`ComboBox`、`ComboBoxItem`、`DropDownButton`、`FluentButtonBase`、`FluentInput`、`HyperlinkButton`、`RadioButton`、`RadioButtons`、`Rating`、`RepeatButton`、`Slider`、`SliderSnapsTo`、`SplitButton`、`TickPlacement`、`ToggleButton`、`ToggleSplitButton`、`ToggleSwitch`。

### Layout（39）

`AdaptiveGrid`、`Border`、`Canvas`、`Case`、`ColumnDefinition`、`ContentPresenter`、`Ellipse`、`EllipseGeometry`、`Geometry`、`GeometryGroup`、`GeometryShape`、`Grid`、`GridAxis`、`GridColumnDefinitions`、`GridDefinitions`、`GridLength`、`GridRowDefinitions`、`LayoutControl`、`LayoutPanel`、`Line`、`LineGeometry`、`Page`、`Panel`、`Path`、`PathGeometry`、`Polygon`、`Polyline`、`Rectangle`、`RectangleGeometry`、`RelativePanel`、`RowDefinition`、`Shape`、`StackPanel`、`SwitchPresenter`、`UserControl`、`VariableSizedWrapGrid`、`Viewbox`、`VirtualizingUniformGrid`、`WrapPanel`。

### Media（35）

`AreaSeries`、`BarSeries`、`CaptureElement`、`CaptureSource`、`CategoryAxis`、`Chart`、`ChartAxis`、`ChartDash`、`ChartGridLines`、`ChartIntervalType`、`ChartMarker`、`ChartOrientation`、`ChartPointStyle`、`ChartSeries`、`ChartSortKey`、`ChartSortOrder`、`DateTimeAxis`、`InkCanvas`、`InkInputDeviceTypes`、`InkPoint`、`InkStroke`、`InkToolSettings`、`InkToolbar`、`InkToolbarBallpointPenButton`、`InkToolbarEraserButton`、`InkToolbarFountainPenButton`、`InkToolbarHighlighterButton`、`InkToolbarPencilButton`、`InkToolbarTool`、`InkToolbarToolButton`、`LineSeries`、`LinearAxis`、`MediaPlayerElement`、`MediaTransportControls`、`Samples`。

### Navigation（49）

`AppBarButton`、`AppBarClosedDisplayMode`、`AppBarSeparator`、`AppBarToggleButton`、`BreadcrumbBar`、`BreadcrumbBarItem`、`CommandBar`、`CommandBarFlyout`、`CommandBarLabelPosition`、`CommandBarOverflowButtonVisibility`、`CommonNavigationTransitionInfo`、`ContinuumNavigationTransitionInfo`、`DrillInNavigationTransitionInfo`、`EntranceNavigationTransitionInfo`、`Frame`、`MenuBar`、`MenuBarItem`、`MenuFlyout`、`MenuFlyoutItem`、`MenuFlyoutSeparator`、`MenuFlyoutSubItem`、`NavigationThemeTransition`、`NavigationTransition`、`NavigationTransitionExtensions`、`NavigationTransitionInfo`、`NavigationView`、`NavigationViewItem`、`NavigationViewItemHeader`、`NavigationViewItemSeparator`、`NavigationViewPaneDisplayMode`、`Pivot`、`PivotItem`、`RadioMenuFlyoutItem`、`SelectorBar`、`SelectorBarItem`、`SlideNavigationTransitionEffect`、`SlideNavigationTransitionInfo`、`SplitMenuFlyoutItem`、`SplitView`、`SplitViewDisplayMode`、`SplitViewPanePlacement`、`SuppressNavigationTransitionInfo`、`TabView`、`TabViewCloseButtonOverlayMode`、`TabViewItem`、`TabViewWidthMode`、`TitleBar`、`ToggleMenuFlyoutItem`、`TransitionCollection`。

### Theme（21）

`AcrylicBrush`、`AcrylicKind`、`AlignmentExtensions`、`BrushMappingMode`、`ControlTemplate`、`FluentBrush`、`FluentColor`、`FluentControls`、`HorizontalAlignment`、`LayoutAlignment`、`LinearGradientBrush`、`Motion`、`ResourceDictionary`、`ResourceScope`、`Setter`、`SolidColorBrush`、`StaticResource`、`Style`、`ThemeResources`、`VerticalAlignment`、`Visibility`。

### Visuals（34）

`AnimatedIcon`、`AnimatedVisual`、`AnimatedVisualPlayer`、`AnimatedVisualSource`、`BackdropKind`、`BitmapIcon`、`BitmapIconSource`、`BitmapImage`、`CopyFeedbackIcon`、`DesignResourceTable`、`DesktopAcrylicBackdrop`、`FontIcon`、`FontIconSource`、`GradientStop`、`IconElement`、`IconSource`、`IconSourceElement`、`Image`、`ImageIcon`、`ImageIconSource`、`MicaBackdrop`、`PathIcon`、`PathIconSource`、`PersonPicture`、`RadialGradientBrush`、`Stretch`、`SvgImageSource`、`Symbol`、`SymbolIcon`、`SymbolIconSource`、`SystemBackdrop`、`SystemBackdropElement`、`SystemBackdropExtensions`、`ThemeShadow`。

### Window（13）

`FluentTitleBar`、`FluentWindowChrome`、`FluentWindowExtensions`、`FluentWindowOptions`、`FluentWindowShell`、`IWindowActions`、`NullWindowActions`、`SystemAppearance`、`WindowActionExtensions`、`WindowActions`、`WindowBackdrop`、`WindowResizeGrips`、`WindowSnapLayouts`。
