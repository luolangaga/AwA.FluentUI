using System;
using System.Collections.Generic;
using AwAUI.UI;
using NativeButton = AwAUI.Controls.Button;

namespace AwA.FluentUI.Gallery;

internal static class NavigationExamples
{
    private const string Nav = "导航", Menus = "菜单和工具栏";
    private static Node Stack(params Node[] children) => new Div
    {
        Style = "display:flex;flex-direction:column;gap:14px;min-width:0;width:100%;", Children = new NodeList(children)
    };
    private static Node Row(params Node[] children) => new Div
    {
        Style = "display:flex;align-items:center;gap:8px;flex-wrap:wrap;", Children = new NodeList(children)
    };
    private static Node ActionButton(string text, Action action) => new NativeButton { Children = [text], OnClick = _ => action() };
    private static Node Report(Func<Action<string>, Node> create)
    {
        var result = new Frame(new Text("请选择一个操作"));
        return Stack(create(message => result.Content = new Text(message)), result);
    }

    public static IEnumerable<GalleryEntry> All()
    {
        yield return new GalleryEntry(Nav, "NavigationView", "展开侧栏或选择相册中的子项。通过按钮比较顶部导航、紧凑模式和自动布局。", Navigation,
            "new NavigationView(new NavigationViewItem(\"主页\", \"\\uE80F\", new Text(\"欢迎回来\")), new NavigationViewItem(\"收藏夹\", \"\\uE734\"))");
        yield return new GalleryEntry(Nav, "NavigationViewItem", "选择主导航项并在内容区域查看对应页面。", () => new NavigationView(
            new NavigationViewItem("相册", "\uEB9F", new Text("上周末的照片")), new NavigationViewItem("视频", "\uE714", new Text("旅行短片")))
            { PaneDisplayMode = NavigationViewPaneDisplayMode.Top, IsSettingsVisible = false },
            "new NavigationViewItem(\"相册\", \"\\uEB9F\", new Text(\"上周末的照片\"))");
        yield return new GalleryEntry(Nav, "NavigationViewItemHeader", "将常用页面与资料库按标题分组。", () => GroupedNavigation(true), "new NavigationViewItemHeader(\"资料库\")");
        yield return new GalleryEntry(Nav, "NavigationViewItemSeparator", "使用分隔线区分两组可选页面。", () => GroupedNavigation(false), "new NavigationViewItemSeparator()");
        yield return new GalleryEntry(Nav, "Frame", "进入下一页，或使用后退、前进按钮浏览历史。", History,
            "var frame = new Frame(new Text(\"首页\"));\nframe.Navigate(new Text(\"详情\"), NavigationTransition.DrillIn);\nframe.GoBack();");
        yield return new GalleryEntry(Nav, "TabView", "拖动标签排序，使用加号新建标签。按 Ctrl+W 关闭当前页。", () => new TabView(
            new TabViewItem("项目概览", new Text("计划、进度及负责人"), "\uE80F") { IsClosable = false },
            new TabViewItem("会议记录", new Text("下周一评审原型。"), "\uE70B"), new TabViewItem("资料", new Text("设计资源"), "\uE8B7")),
            "new TabView(new TabViewItem(\"首页\", new Text(\"欢迎\")) { IsClosable = false }, new TabViewItem(\"笔记\"))");
        yield return new GalleryEntry(Nav, "TabViewItem", "切换紧凑标签。固定页不可关闭，未选中的标签只显示图标。", () => new TabView(
            new TabViewItem("收件箱", new Text("今天收到 3 封邮件"), "\uE715") { IsClosable = false },
            new TabViewItem("日历", new Text("明天 10:00 团队会议"), "\uE787"), new TabViewItem("联系人", new Text("常用联系人"), "\uE77B"))
            { TabWidthMode = TabViewWidthMode.Compact }, "new TabViewItem(\"收件箱\", new Text(\"未读邮件\"), \"\\uE715\") { IsClosable = false }");
        yield return new GalleryEntry(Nav, "BreadcrumbBar", "点击任意一级跳回该目录；折叠的上级目录放在省略号里。", () => new BreadcrumbTrailDemo(),
            "new BreadcrumbBar(new BreadcrumbBarItem(\"图片\"), new BreadcrumbBarItem(\"旅行\"))");
        yield return new GalleryEntry(Nav, "BreadcrumbBarItem", "单独为每一级目录指定跳转操作。", () => Report(log => new BreadcrumbBar(
            new BreadcrumbBarItem("文档", () => log("打开文档")), new BreadcrumbBarItem("项目", () => log("打开项目")), new BreadcrumbBarItem("草稿", () => log("打开草稿")))),
            "new BreadcrumbBarItem(\"文档\", () => Console.WriteLine(\"打开文档\"))");
        yield return new GalleryEntry(Nav, "Pivot", "用左右方向键浏览不同时间范围的内容。", () => new Pivot(
            new PivotItem("今天", new Text("晴，24°C")), new PivotItem("明天", new Text("多云，21°C")), new PivotItem("周末", new Text("小雨，18°C"))) { Title = new Text("天气预报") },
            "new Pivot(new PivotItem(\"今天\", new Text(\"晴\")), new PivotItem(\"明天\", new Text(\"多云\")))");
        yield return new GalleryEntry(Nav, "PivotItem", "选择标题查看对应正文，禁用的页无法选中。", () => new Pivot(
            new PivotItem("曲目", new Text("月光奏鸣曲")), new PivotItem("歌词") { IsEnabled = false }, new PivotItem("专辑", new Text("钢琴小品集"))),
            "new PivotItem(\"曲目\", new Text(\"月光奏鸣曲\"))");
        yield return new GalleryEntry(Nav, "SelectorBar", "切换筛选条件，观察下方指示线和内容过渡。", () => new SelectorBar(
            new SelectorBarItem("全部") { Content = new Text("所有项目 · 20") }, new SelectorBarItem("收藏") { Content = new Text("已收藏 · 5") },
            new SelectorBarItem("最近") { Content = new Text("最近查看 · 7") }), "new SelectorBar(new SelectorBarItem(\"全部\"), new SelectorBarItem(\"收藏\"))");
        yield return new GalleryEntry(Nav, "SelectorBarItem", "选择带图标的项目，查看选择事件返回的索引。", () => Report(log => new SelectorBar(
            new SelectorBarItem("照片", "\uEB9F"), new SelectorBarItem("音乐", "\uE8D6"), new SelectorBarItem("视频", "\uE714")) { SelectionChanged = i => log("SelectedIndex = " + i) }),
            "new SelectorBarItem(\"音乐\", \"\\uE8D6\")");
        yield return new GalleryEntry("布局", "SplitView", "展开覆盖式侧栏，点击外部或按 Esc 关闭。", () => new SplitView
        {
            Trigger = new Text("切换侧栏"), Pane = Stack(new Text("文件夹"), new Text("下载"), new Text("文档")),
            OpenPaneLength = 180, Content = new Text("当前文件夹中的文件"), Style = "height:180px;"
        }, "new SplitView { Trigger = new Text(\"切换\"), Pane = new Text(\"侧栏\"), Content = new Text(\"正文\") }");
        yield return new GalleryEntry("外壳", "TitleBar", "点击标题栏上的返回、导航或用户按钮。", () => Report(log => new TitleBar("笔记本")
        {
            Subtitle = "项目草稿", IsBackButtonVisible = true, IsPaneToggleButtonVisible = true,
            BackRequested = () => log("已请求返回"), PaneToggleRequested = () => log("已请求切换侧栏"),
            RightHeader = ActionButton("帐户", () => log("查看帐户"))
        }), "new TitleBar(\"笔记本\") { Subtitle = \"项目草稿\", IsBackButtonVisible = true }");

        yield return new GalleryEntry(Menus, "AppBarButton", "点击命令按钮，在下方查看保存次数。", () => Report(log =>
        {
            int count = 0;
            return Row(new AppBarButton("保存", "\uE74E", () => log($"已保存 {++count} 次")));
        }), "new AppBarButton(\"保存\", \"\\uE74E\", () => Console.WriteLine(\"保存\"))");
        yield return new GalleryEntry(Menus, "AppBarSeparator", "使用分隔线对编辑和文件操作分组。", () => Report(log => Row(
            new AppBarButton("剪切", "\uE8C6", () => log("剪切")), new AppBarButton("复制", "\uE8C8", () => log("复制")), new AppBarSeparator(),
            new AppBarButton("保存", "\uE74E", () => log("已保存")))), "new CommandBar(new AppBarButton(\"复制\"), new AppBarSeparator(), new AppBarButton(\"保存\"))");
        yield return new GalleryEntry(Menus, "AppBarToggleButton", "开关加粗和斜体，比较选中样式。", () => Report(log => Row(
            new AppBarToggleButton("加粗", "\uE8DD", b => log(b ? "加粗已开启" : "加粗已取消")), new AppBarToggleButton("斜体", "\uE8DB", b => log(b ? "斜体已开启" : "斜体已取消")))),
            "new AppBarToggleButton(\"加粗\", \"\\uE8DD\") { IsChecked = true }");
        yield return new GalleryEntry(Menus, "CommandBar", "缩窄窗口使次要命令移入更多菜单。", () => Report(log => new CommandBar(
            new AppBarButton("新建", "\uE710", () => log("新建")), new AppBarButton("打开", "\uE8E5", () => log("打开")) { DynamicOverflowOrder = 1 },
            new AppBarButton("保存", "\uE74E", () => log("保存")), new AppBarSeparator(), new AppBarToggleButton("收藏", "\uE734", b => log(b ? "已收藏" : "已取消收藏")))
        {
            DefaultLabelPosition = CommandBarLabelPosition.Right, SecondaryCommands = [new AppBarButton("共享", "\uE72D", () => log("共享")), new AppBarButton("打印", "\uE749", () => log("打印"))]
        }), "new CommandBar(new AppBarButton(\"保存\", \"\\uE74E\")) { SecondaryCommands = [new AppBarButton(\"打印\")] }");
        yield return new GalleryEntry(Menus, "CommandBarFlyout", "打开浮动工具栏，展开更多编辑命令。", () => Report(log => Row(new CommandBarFlyout("编辑选中文本",
            new AppBarButton("剪切", "\uE8C6", () => log("剪切")), new AppBarButton("复制", "\uE8C8", () => log("复制")), new AppBarButton("粘贴", "\uE77F", () => log("粘贴")))
            { SecondaryCommands = [new AppBarButton("全选", "\uE8B3", () => log("已全选"))] })), "new CommandBarFlyout(\"编辑\", new AppBarButton(\"复制\", \"\\uE8C8\"))");
        yield return new GalleryEntry(Menus, "MenuBar", "打开文件或视图菜单，使用方向键浏览子菜单。", () => Report(log => new MenuBar(
            new MenuBarItem("文件", new MenuFlyoutItem("新建", () => log("新建文档")), Recent(log), new MenuFlyoutSeparator(), new MenuFlyoutItem("保存", () => log("已保存"))),
            new MenuBarItem("视图", new ToggleMenuFlyoutItem("状态栏", true, value => log(value ? "显示状态栏" : "隐藏状态栏")), new MenuFlyoutItem("全屏", () => log("全屏"))))),
            "new MenuBar(new MenuBarItem(\"文件\", new MenuFlyoutItem(\"新建\")), new MenuBarItem(\"编辑\", new MenuFlyoutItem(\"复制\")))");
        yield return new GalleryEntry(Menus, "MenuBarItem", "选择编辑菜单中的命令，或查看禁用的菜单标题。", () => Report(log => new MenuBar(
            new MenuBarItem("编辑", new MenuFlyoutItem("撤销", () => log("撤销")), new MenuFlyoutItem("重做", () => log("重做"))), new MenuBarItem("帮助") { IsEnabled = false })),
            "new MenuBarItem(\"编辑\", new MenuFlyoutItem(\"撤销\"), new MenuFlyoutItem(\"重做\"))");
        yield return new GalleryEntry(Menus, "MenuFlyout", "通过按钮或向下键打开操作菜单，按 Esc 取消。", () => Report(log => Row(new MenuFlyout("操作",
            new MenuFlyoutItem("复制", () => log("已复制"), "\uE8C8"), new MenuFlyoutItem("重命名", () => log("重命名"), "\uE8AC"), new MenuFlyoutItem("删除", () => log("删除"), "\uE74D")))),
            "new MenuFlyout(\"操作\", new MenuFlyoutItem(\"复制\"), new MenuFlyoutItem(\"重命名\"))");
        yield return new GalleryEntry(Menus, "MenuFlyoutItem", "比较带快捷键提示的命令与不可用命令。", () => Report(log => Row(new MenuFlyout("文件",
            new MenuFlyoutItem("保存", () => log("已保存"), "\uE74E") { KeyboardAcceleratorTextOverride = "Ctrl+S" }, new MenuFlyoutItem("另存为") { IsEnabled = false }))),
            "new MenuFlyoutItem(\"保存\") { KeyboardAcceleratorTextOverride = \"Ctrl+S\" }");
        yield return new GalleryEntry(Menus, "MenuFlyoutSeparator", "将常用操作与删除操作分开。", () => Report(log => Row(new MenuFlyout("管理",
            new MenuFlyoutItem("移动", () => log("移动")), new MenuFlyoutSeparator(), new MenuFlyoutItem("删除", () => log("删除"))))), "new MenuFlyoutSeparator()");
        yield return new GalleryEntry(Menus, "MenuFlyoutSubItem", "悬停或按向右键查看最近打开的文件。", () => Report(log => Row(new MenuFlyout("打开", Recent(log)))),
            "new MenuFlyoutSubItem(\"最近打开\", new MenuFlyoutItem(\"草稿.txt\"))");
        yield return new GalleryEntry(Menus, "ToggleMenuFlyoutItem", "保持菜单打开，分别切换两个视图选项。", () => Report(log => Row(new MenuFlyout("显示",
            new ToggleMenuFlyoutItem("网格线", true, b => log(b ? "显示网格" : "隐藏网格")) { PreventDismissOnPointer = true },
            new ToggleMenuFlyoutItem("标尺", false, b => log(b ? "显示标尺" : "隐藏标尺")) { PreventDismissOnPointer = true }))), "new ToggleMenuFlyoutItem(\"网格线\", true)");
        yield return new GalleryEntry(Menus, "RadioMenuFlyoutItem", "在同组排序选项中只保留一项勾选。", () => Report(log => Row(new MenuFlyout("排序依据",
            new RadioMenuFlyoutItem("名称", "sort", true) { Click = () => log("按名称排序") }, new RadioMenuFlyoutItem("日期", "sort") { Click = () => log("按日期排序") },
            new RadioMenuFlyoutItem("大小", "sort") { Click = () => log("按大小排序") }))), "new RadioMenuFlyoutItem(\"名称\", \"sort\", true)");
    }

    private static MenuFlyoutSubItem Recent(Action<string> log) => new("最近打开", new MenuFlyoutItem("草稿.txt", () => log("打开草稿.txt")), new MenuFlyoutItem("笔记.txt", () => log("打开笔记.txt")));
    private static Node GroupedNavigation(bool header) => new NavigationView(new NavigationViewItem("主页", "\uE80F"),
        header ? new NavigationViewItemHeader("资料库") : new NavigationViewItemSeparator(), new NavigationViewItem("文档", "\uE8A5"), new NavigationViewItem("图片", "\uEB9F"))
        { PaneDisplayMode = NavigationViewPaneDisplayMode.Left, OpenPaneLength = 172, IsSettingsVisible = false, Style = "height:210px;" };
    private static Node Navigation()
    {
        var navigation = new NavigationView(new NavigationViewItem("主页", "\uE80F", new Text("欢迎回来")),
            new NavigationViewItem("相册", "\uEB9F") { SelectsOnInvoked = false, MenuItems = [new NavigationViewItem("旅行"), new NavigationViewItem("家人")] },
            new NavigationViewItem("收藏", "\uE734", new Text("已收藏 5 张照片")))
            { PaneDisplayMode = NavigationViewPaneDisplayMode.Left, OpenPaneLength = 180, Style = "height:300px;" };
        void Change(NavigationViewPaneDisplayMode mode) { navigation.PaneDisplayMode = mode; navigation.IsPaneOpen = mode == NavigationViewPaneDisplayMode.Left; }
        return Stack(Row(ActionButton("左侧", () => Change(NavigationViewPaneDisplayMode.Left)), ActionButton("紧凑", () => Change(NavigationViewPaneDisplayMode.LeftCompact)),
            ActionButton("顶部", () => Change(NavigationViewPaneDisplayMode.Top)), ActionButton("自动", () => Change(NavigationViewPaneDisplayMode.Auto))), navigation);
    }
    private static Node History()
    {
        var frame = new Frame(new Text("第 1 页"));
        int number = 1;
        return Stack(Row(ActionButton("后退", () => frame.GoBack()), ActionButton("前进", () => frame.GoForward()),
            ActionButton("新页面", () => frame.Navigate(new Text($"第 {++number} 页"), NavigationTransition.DrillIn))), frame);
    }
}

/// <summary>Breadcrumb demo that really navigates: clicking a level truncates the trail to it.</summary>
internal sealed partial class BreadcrumbTrailDemo : Component
{
    static readonly string[] Path = ["此电脑", "图片", "旅行", "青海湖"];
    readonly State<int> _level = new(Path.Length - 1);
    internal int Level => _level.Peek();

    protected override Node Build()
    {
        int level = Math.Clamp(_level.Value, 0, Path.Length - 1);
        var items = new BreadcrumbBarItem[level + 1];
        for (int i = 0; i <= level; i++)
        {
            int index = i;
            items[i] = new BreadcrumbBarItem(Path[i], () => _level.Value = index);
        }
        return new Div
        {
            Children =
            [
                new BreadcrumbBar(items) { MaxVisibleItems = 2, ItemClicked = index => _level.Value = Math.Clamp(index, 0, Path.Length - 1) },
                new Text($"当前位置：{string.Join(" / ", Path.Take(level + 1))}") { Class = "gal-log" }
            ]
        };
    }
}