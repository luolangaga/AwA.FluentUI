using System.Collections.Generic;

namespace AwA.FluentUI.Docs;

/// <summary>One public type in the library, as listed by the docs reference.</summary>
public sealed record ControlInfo(string Name, string Category, string Kind, string Source);

/// <summary>Hand-written docs data: version facts, curated snippets and the prose the site renders.</summary>
public static partial class DocsCatalog
{
    public const string Version = "0.1.0-preview.1";
    public const string AwauiVersion = "0.2.9";
    public const string Repository = "https://github.com/AwAUI/AwAUI";
    public const string Upstream = "https://github.com/Furry-Xiyi/WinUIonWeb";
    public const string Arc = "https://github.com/AwAUI/AwA.Arc";

    /// <summary>Categories in navigation order.</summary>
    public static readonly string[] Categories =
    [
        "布局与形状", "基本输入", "文本与日期", "集合与滚动", "导航与菜单",
        "状态与浮层", "媒体与图表", "图标与动画", "主题与外观", "窗口",
    ];

    /// <summary>Curated usage for the most requested controls; the reference falls back to a constructor.</summary>
    public static readonly Dictionary<string, string> Snippets = new()
    {
        ["Button"] = """
new Button("保存") { IsAccent = true, OnClick = _ => Save() };

new Button("更多") { IsSubtle = true, Children = [new SymbolIcon(Symbol.More)] }
""",
        ["ToggleSwitch"] = """
new ToggleSwitch("自动保存")
{
    DefaultIsOn = true,
    IsOnChanged = value => Console.WriteLine(value)
}
""",
        ["CheckBox"] = """
new CheckBox("全选")
{
    IsThreeState = true,
    DefaultIsChecked = null,
    IsCheckedChanged = value => Console.WriteLine(value)
}
""",
        ["Slider"] = """
new Slider
{
    Header = "音量",
    DefaultValue = 40,
    TickFrequency = 10,
    TickPlacement = TickPlacement.BottomRight
}
""",
        ["Rating"] = """
new Rating { PlaceholderValue = 3.5, Caption = "为此内容评分" }
""",
        ["ComboBox"] = """
new ComboBox("浅色", "深色", "跟随系统")
{
    Header = "主题",
    DefaultSelectedIndex = 2
}
""",
        ["TextBox"] = """
new TextBox("初始文本")
{
    Header = "名称",
    PlaceholderText = "输入名称",
    MaxLength = 64,
    TextChanged = text => Update(text)
}
""",
        ["NumberBox"] = """
new NumberBox { Header = "数量", Minimum = 1, Maximum = 99, DefaultValue = 1 }
""",
        ["AutoSuggestBox"] = """
new AutoSuggestBox
{
    Header = "城市",
    ItemsSource = ["上海", "上饶", "深圳"],
    TextChanged = text => Filter(text)
}
""",
        ["CalendarView"] = """
new CalendarView { SelectionMode = CalendarViewSelectionMode.Single }
""",
        ["DatePicker"] = """
new DatePicker { Header = "开始日期", SelectedDate = DateTimeOffset.Now }
""",
        ["ColorPicker"] = """
new ColorPicker { IsAlphaEnabled = true, DefaultColor = "#0078D4" }
""",
        ["InfoBar"] = """
new InfoBar("已保存", "所有更改已同步。")
{
    Severity = InfoBarSeverity.Success,
    IsClosable = true
}
""",
        ["InfoBadge"] = """
new InfoBadge(12) { AriaLabel = "12 条未读消息" }
""",
        ["ProgressBar"] = """
new ProgressBar { Value = 64, IsIndeterminate = false }
""",
        ["ProgressRing"] = """
new ProgressRing { Diameter = 40, IsActive = true }
""",
        ["Expander"] = """
new Expander("系统要求", "需要 4 GB 内存和 2 GB 可用磁盘空间。")
{
    Description = "查看安装条件"
}
""",
        ["ContentDialog"] = """
var dialog = new ContentDialog
{
    Title = "删除文件",
    Content = "此操作不可撤销。",
    PrimaryButtonText = "删除",
    CloseButtonText = "取消",
    DefaultButton = ContentDialogButton.Close
};
ContentDialogResult result = await dialog.ShowAsync();
""",
        ["TeachingTip"] = """
new TeachingTip
{
    Title = "新功能",
    Content = "现在可以用键盘重新排列标签页。",
    IsOpen = true
}
""",
        ["ListView"] = """
new ListView
{
    ItemsSource = items,
    SelectionMode = ListViewSelectionMode.Extended,
    ItemTemplate = new DataTemplate(item => new Text(item.ToString()!))
}
""",
        ["TreeView"] = """
new TreeView
{
    RootNodes =
    [
        new TreeViewNode("文档") { Children = [new TreeViewNode("入门")] }
    ]
}
""",
        ["TabView"] = """
new TabView(
    new TabViewItem("文档", new Text("第一个标签页")) { IsClosable = true },
    new TabViewItem("设置", new Text("第二个标签页")))
""",
        ["NavigationView"] = """
new NavigationView
{
    Header = "应用",
    MenuItems =
    [
        new NavigationViewItem("主页", "\uE80F", new HomePage()),
        new NavigationViewItem("设置", "\uE713", new SettingsPage())
    ]
}
""",
        ["Frame"] = """
var frame = new Frame(new HomePage());
frame.Navigate(new DetailPage(), new DrillInNavigationTransitionInfo());
frame.GoBack();
""",
        ["SplitView"] = """
new SplitView
{
    Pane = new Text("导航"),
    Content = new Text("内容"),
    IsPaneOpen = true,
    DisplayMode = SplitViewDisplayMode.CompactInline
}
""",
        ["MenuFlyout"] = """
new MenuFlyout("文件",
    new MenuFlyoutItem("新建", () => New()),
    new MenuFlyoutSeparator(),
    new MenuFlyoutItem("退出", () => Quit()))
""",
        ["CommandBar"] = """
new CommandBar(
    new AppBarButton("添加", "\uE710", Add),
    new AppBarButton("删除", "\uE74D", Delete))
""",
        ["BreadcrumbBar"] = """
new BreadcrumbBar(
    new BreadcrumbBarItem("根目录", () => Go("/")),
    new BreadcrumbBarItem("文档", () => Go("/docs")))
""",
        ["AnimatedIcon"] = """
var icon = new AnimatedIcon(AnimatedVisualSource.AnimatedSettingsVisualSource);
icon.SetState("PointerOver");   // Normal / PointerOver / Pressed / Copied …
""",
        ["AnimatedVisualPlayer"] = """
var player = new AnimatedVisualPlayer
{
    Source = AnimatedVisualSource.LottieLogo1,
    AutoPlay = true,
    IsLooping = true,
    Size = 160
};
player.Play(0, 1);
player.Pause();
""",
        ["CopyFeedbackIcon"] = """
var copy = new CopyFeedbackIcon();
copy.ShowCopied();
""",
        ["PersonPicture"] = """
new PersonPicture("Ada Lovelace") { BadgeNumber = 3, Size = 48 }
""",
        ["Image"] = """
new Image(ImageSource.FromFile("cover.png"))
{
    Width = 160,
    Alt = "封面",
    Stretch = Stretch.Uniform
}
""",
        ["PathIcon"] = """
new PathIcon("M2 12L9 19L22 5L20 3L9 15L4 10Z") { Size = 24 }
""",
        ["SymbolIcon"] = """
new SymbolIcon(Symbol.Calendar) { Size = 20 }
""",
        ["FontIcon"] = """
new FontIcon("\\uE713") { Size = 24 }
""",
        ["Border"] = """
new Border
{
    Child = new Text("内容"),
    Style = "padding:12px;border:1px solid var(--aw-border);border-radius:8px"
}
""",
        ["Grid"] = """
new Grid(
    Grid.At(card, 0, 0), Grid.At(sidebar, 0, 1))
{
    RowDefinitions = "Auto,*",
    ColumnDefinitions = "320,*",
    ColumnSpacing = 12
}
""",
        ["StackPanel"] = """
new StackPanel(title, body) { Spacing = 12, Padding = 24 }
""",
        ["WrapPanel"] = """
new WrapPanel(chip1, chip2, chip3) { Spacing = 8 }
""",
        ["Viewbox"] = """
new Viewbox(new PathIcon("M2 12L9 19L22 5Z")) { Width = 96, Height = 96 }
""",
        ["ProgressRingDemo"] = "",
    };

    public const string IntroWhy = """
AwA.FluentUI 把 WinUIonWeb 的整套 WinUI 组件搬到 AwAUI 上：控件、布局、颜色、圆角、动效曲线与逐帧矢量动画都按上游数据重建，界面由 AwAUI 的样式引擎、布局引擎、光栅化与输入系统驱动。

没有任何 WebView、浏览器或 JavaScript 桥。桌面端是原生窗口，浏览器端是 WebAssembly + canvas。
""";

    public const string CoverageTable = """
| 范围 | 数量 | 说明 |
|---|---|---|
| WinUIonWeb 单文件组件 | 132 | 全部有公开 C# 类型与 Gallery 示例 |
| 运行时额外注册类型 | 71 | 几何、集合布局、图标源、文本内联、导航过渡、资源字典 |
| 本库公开类型 | 315 | 含参数类型、枚举、记录与工具 |
| 动画资源 | 10 | 9 套动画图标 + Gallery 标志，逐帧矢量 |
| Gallery 示例 | 220 | 17 个分类，可挂载、渲染、交互 |
| 回归测试 | 139 | 覆盖、渲染、动效、交互、窗口、尺寸、颜色、样式解析 |
""";

    public const string FidelityNotes = """
- 视觉模板用 CSS + 原生元素重建，尺寸、圆角、配色、时长与曲线对齐 WinUI 规范；未做逐像素截图比对。
- 依赖浏览器合成器的效果（如 `backdrop-filter` 真实模糊）在部分后端退化为半透明色。
- `RichEditBox` 使用原生输入与格式预览；媒体控件依赖 AwAUI 的平台媒体后端。
- AwAUI 桌面后端暂不支持“内容延伸进标题栏”，因此本库提供无边框窗体 + 自绘标题栏（FluentTitleBar）。
""";

    public const string LicenseList = """
| 来源 | 许可 | 用途 |
|---|---|---|
| AwAUI | MIT | 渲染、布局、样式、控件基座 |
| WinUIonWeb | MIT | 组件 API、样式数据、动画合成 |
| WinUIonWeb Gallery | MIT | 示例结构、离线插图与图标 |
| Microsoft WinUI | MIT | 主题画笔、符号字形、交互音效 |
| Fluent System Icons | MIT | 开源图标轮廓 |
| FlashCap | MIT | Gallery 摄像头预览 |
""";
}
