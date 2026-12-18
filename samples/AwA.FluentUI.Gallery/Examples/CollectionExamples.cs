using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UI = AwAUI.UI;
using DG = AwAUI.Controls.DataGrid;
using Axis = AwAUI.Controls.Primitives.Orientation;

namespace AwA.FluentUI.Gallery;

internal static partial class CollectionExamples
{
    private static readonly string[] Places = ["杭州", "苏州", "上海", "南京", "宁波", "绍兴"];
    private const string ListSize = "width:340px;height:208px;";
    private static UI.Div Label(string text, string style = "") => new() { Style = "padding:8px 12px;" + style, Children = [new UI.Text(text)] };
    private static UI.Div Rows(int count = 30)
    {
        var root = new UI.Div();
        for (int i = 1; i <= count; i++) root.Children.Add(Label($"第 {i:00} 站　{Places[(i - 1) % Places.Length]}", "height:40px;box-sizing:border-box;border-bottom:1px solid var(--aw-border);"));
        return root;
    }
    private static string[] Many() => Enumerable.Range(1, 10000).Select(i => $"{i:00000}　{Places[i % Places.Length]}").ToArray();
    private sealed class Train(string city, int minutes, bool direct)
    {
        public string City { get; set; } = city;
        public int Minutes { get; set; } = minutes;
        public bool Direct { get; set; } = direct;
    }
    private static TreeView ProvinceTree(TreeViewSelectionMode mode, string label) => new()
    {
        Style = "width:320px;", AriaLabel = label, SelectionMode = mode, DefaultExpandedKeys = ["zj"],
        ItemsSource = [new("zj", "浙江", [new("hz", "杭州"), new("nb", "宁波")]), new("js", "江苏", [new("sz", "苏州"), new("nj", "南京")])],
    };

    public static IEnumerable<GalleryEntry> All()
    {
        foreach (var entry in Resources()) yield return entry;
        yield return new GalleryEntry("集合", "FlipView", "拖动轮播内容，或悬停后用两侧按钮切换。", () => new FlipView
        {
            Style = "width:400px;", ItemsSource = Places, ShowIndicators = true, AriaLabel = "城市相册",
            ItemTemplate = city => Label($"{city}", $"height:180px;display:flex;align-items:center;justify-content:center;font-size:28px;color:white;background:{(Array.IndexOf(Places, city) % 2 == 0 ? "#195b88" : "#406f65")};")
        }, "new FlipView { ItemsSource = new[] { \"杭州\", \"上海\" }, ShowIndicators = true }");
        yield return new GalleryEntry("集合", "GridView", "点击网格中的城市以选择目的地。", () => new GridView(Places)
        {
            Style = "width:390px;", DefaultSelectedIndex = 1, ItemTemplate = x => Label($"{x}", "display:flex;align-items:center;justify-content:center;height:56px;width:100%;border-radius:4px;background:var(--aw-surface);")
        }, "new GridView(new[] { \"杭州\", \"上海\", \"苏州\" }) { Columns = 3 }");
        yield return new GalleryEntry("集合", "ItemContainer", "单击或按空格切换勾选状态。", () => new ItemContainer(new UI.Text("保存到我的行程")) { ShowSelectionCheckBox = true, Style = "width:240px;" }, "new ItemContainer(new AwAUI.UI.Text(\"收藏\")) { ShowSelectionCheckBox = true }");
        yield return new GalleryEntry("集合", "ItemsControl", "用同一模板显示一组行程。", () => new ItemsControl(Places) { ItemTemplate = item => Label($"直达　{item}") }, "new ItemsControl(new[] { \"杭州\", \"苏州\" })");
        yield return new GalleryEntry("集合", "ItemsRepeater", "两列虚拟布局，仅创建可见区域及其邻近项目。", () => new ItemsRepeater { ItemsSource = Many(), Style = "width:420px;height:220px;", Columns = 2, ColumnSpacing = 6, ItemTemplate = x => Label($"{x}") }, "new ItemsRepeater { ItemsSource = Enumerable.Range(1, 10000).ToArray(), Columns = 2, Style = \"height:220px;\" }");
        yield return new GalleryEntry("集合", "ItemsRepeaterScrollHost", "在独立视口中滚动一万条数据。", () => new ItemsRepeaterScrollHost { Style = ListSize, Repeater = new ItemsRepeater { ItemsSource = Many(), Style = "height:100%;" } }, "new ItemsRepeaterScrollHost { Repeater = new ItemsRepeater { ItemsSource = new[] { 1, 2, 3 } } }");
        yield return new GalleryEntry("集合", "ItemsView", "双列选择视图，按住 Shift 可连续选择。", () => new ItemsView(Places) { Style = "width:340px;", Columns = 2, SelectionMode = ListViewSelectionMode.Extended }, "new ItemsView(new[] { \"杭州\", \"上海\" }) { Columns = 2 }");
        yield return new GalleryEntry("集合", "ListBox", "使用方向键移动焦点，按空格选择城市。", () => new ListBox(Places) { Style = ListSize, DefaultSelectedIndex = 2 }, "new ListBox(new[] { \"杭州\", \"上海\" }) { DefaultSelectedIndex = 0 }");
        yield return new GalleryEntry("集合", "ListView", "单击可多选，垂直拖动行可调整顺序。", () => new ListView(Places.ToList()) { Style = ListSize, CanReorderItems = true, SelectionMode = ListViewSelectionMode.Multiple, DefaultSelectedIndex = 0 }, "new ListView(new List<string> { \"杭州\", \"苏州\", \"上海\" }) { CanReorderItems = true }");
        yield return new GalleryEntry("集合", "TreeView", "单选树节点，或在多选示例中观察父子联动和半选。", () => new UI.Div
        {
            Style = "display:flex;flex-direction:column;gap:8px;",
            Children =
            [
                Label("单选", "font-weight:600;"),
                ProvinceTree(TreeViewSelectionMode.Single, "城市树单选"),
                Label("多选与半选", "font-weight:600;"),
                ProvinceTree(TreeViewSelectionMode.Multiple, "城市树多选"),
            ],
        }, "new TreeView { SelectionMode = TreeViewSelectionMode.Multiple, ItemsSource = [new(1, \"浙江\", [new(2, \"杭州\")])] }");
        yield return new GalleryEntry("集合", "TableView", "点击列头排序，双击或按 F2 编辑，回车确认。", () => new TableView
        {
            Style = "width:480px;height:222px;", IsReadOnly = false,
            ItemsSource = new Train[] { new("杭州", 48, true), new("南京", 95, true), new("宁波", 132, false), new("苏州", 32, true) },
            Columns = [new DG.DataGridTextColumn { Header = "目的地", Binding = "City" }, new DG.DataGridTextColumn { Header = "分钟", Binding = "Minutes" }, new DG.DataGridCheckBoxColumn { Header = "直达", Binding = "Direct" }]
        }, "new TableView { ItemsSource = new[] { new { City = \"杭州\", Minutes = 48 } }, Style = \"height:200px;\" }");
        yield return new GalleryEntry("滚动", "AnnotatedScrollBar", "点击标注跳转，拖动滑块调整位置。", () => new AnnotatedScrollBar { Maximum = 100, ViewportSize = 20, Style = "height:200px;width:100px;", Labels = [new(0, "春季"), new(33, "夏季"), new(66, "秋季"), new(100, "冬季")] }, "new AnnotatedScrollBar { Maximum = 100, Labels = [new(0, \"春\"), new(100, \"冬\")], Style = \"width:80px;\" }");
        yield return new GalleryEntry("滚动", "PagerControl", "首尾跳转和省略号会随当前页移动。", () => new PagerControl { NumberOfPages = 40, DefaultSelectedPageIndex = 6, DisplayMode = PagerControlDisplayMode.ButtonPanel }, "new PagerControl { NumberOfPages = 40, DisplayMode = PagerControlDisplayMode.ButtonPanel }");
        yield return new GalleryEntry("滚动", "PipsPager", "选择圆点，或按左右方向键循环翻页。", () => new PipsPager { NumberOfPages = 12, WrapMode = true, PreviousButtonVisibility = PagerButtonVisibility.Visible, NextButtonVisibility = PagerButtonVisibility.Visible }, "new PipsPager { NumberOfPages = 12, MaxVisiblePips = 5, WrapMode = true }");
        yield return new GalleryEntry("滚动", "ParallaxView", "滚动下方列表，让上方背景以不同的速度移动。", () =>
        {
            var source = new UI.ScrollController();
            return new UI.Div { Style = "width:340px;", Children = [new ParallaxView { Source = source, VerticalShift = 92, Style = "height:64px;", Child = Label("江南之旅\n沿途车站\n下一程", "font-size:20px;line-height:46px;white-space:pre;height:158px;background:var(--aw-accent);color:var(--aw-accent-text);") }, new ScrollView(Rows()) { Controller = source, Style = "height:150px;" }] };
        }, "var source = new AwAUI.UI.ScrollController();\nvar layer = new ParallaxView { Source = source, VerticalShift = 92, Child = new AwAUI.UI.Text(\"江南之旅\") };\nvar view = new ScrollView { Controller = source };");
        yield return new GalleryEntry("滚动", "RefreshContainer", "从顶部下拉 72 像素，或按 F5 触发异步刷新。", () => new RefreshContainer { Style = ListSize, Content = new ScrollView(Rows()) { Style = ListSize }, RefreshRequested = token => Task.Delay(1300, token) }, "new RefreshContainer { Content = new AwAUI.UI.Text(\"下拉刷新\"), RefreshRequested = token => Task.Delay(1300, token) }");
        yield return new GalleryEntry("滚动", "RefreshVisualizer", "从左到右展示下拉、准备刷新和正在刷新。", () => new UI.Div { Style = "display:flex;flex-direction:row;gap:24px;", Children = [new RefreshVisualizer { State = RefreshVisualizerState.Interacting, InteractionRatio = .6 }, new RefreshVisualizer { State = RefreshVisualizerState.Pending }, new RefreshVisualizer { State = RefreshVisualizerState.Refreshing }] }, "new RefreshVisualizer { State = RefreshVisualizerState.Refreshing }");
        yield return new GalleryEntry("滚动", "ScrollBar", "拖动滑块，或按 Home、End 与翻页键调整进度。", () => new ScrollBar { Maximum = 100, DefaultValue = 25, ViewportSize = 25, Orientation = Axis.Horizontal, Style = "width:320px;" }, "new ScrollBar { Maximum = 100, ViewportSize = 25 }");
        yield return new GalleryEntry("滚动", "ScrollView", "滚动查看各站，按住 Ctrl 滚轮缩放。", () => new ScrollView(Rows()) { Style = ListSize, ZoomMode = true }, "new ScrollView(new AwAUI.UI.Text(\"按住 Ctrl 缩放\")) { ZoomMode = true }");
        yield return new GalleryEntry("滚动", "ScrollViewer", "用滚轮或键盘在视口中浏览长内容。", () => new ScrollViewer(Rows()) { Style = ListSize }, "new ScrollViewer(new AwAUI.UI.Text(\"内容\")) { Style = \"height:150px;\" }");
        yield return new GalleryEntry("滚动", "SemanticZoom", "点击右下角按钮在城市和省份两种视图之间切换。", () => new SemanticZoom { Style = ListSize, ZoomedInView = new GridView(Places) { Columns = 2 }, ZoomedOutView = new GridView(new[] { "浙江", "江苏", "上海" }) }, "new SemanticZoom { ZoomedInView = new ListView(new[] { \"苏州\" }), ZoomedOutView = new ListView(new[] { \"江苏\" }) }");
        yield return new GalleryEntry("滚动", "SwipeControl", "向左或向右滑动行程，选择操作，按 Esc 关闭。", () => new SwipeDemo(), "new SwipeControl { Content = new AwAUI.UI.Text(\"杭州东\"), LeftItems = [new SwipeItem(\"收藏\", () => Console.WriteLine(\"已收藏\"))] }");
    }
    private static IEnumerable<GalleryEntry> Resources()
    {
        static CollectionViewSource Grouped() => new()
        {
            Source = new CollectionViewGroup[] { new("浙江", ["杭州", "宁波", "绍兴"]), new("江苏", ["苏州", "南京"]) },
            IsSourceGrouped = true
        };
        static ItemsView Tiles(CollectionLayout layout) => new(Places)
        {
            Style = "width:386px;max-height:284px;", Layout = layout, SelectionMode = ListViewSelectionMode.Multiple,
            ItemTemplate = item => Label($"{item}", "font-weight:600;color:var(--aw-accent);background:var(--aw-surface);border-radius:4px;width:100%;")
        };
        yield return new GalleryEntry("集合", "CollectionViewSource", "按省份分组展示城市，跨组切换选中项。", () => new ListView(Grouped()) { Style = ListSize, DefaultSelectedIndex = 0 },
            "new ListView(new CollectionViewSource { Source = new[] { new { Items = new[] { 1, 2, 3 } } }, IsSourceGrouped = true })");
        yield return new GalleryEntry("集合", "GroupStyle", "使用自定义标题呈现省份，点击城市进行多选。", () => new ListView(Grouped()) { Style = ListSize, SelectionMode = ListViewSelectionMode.Multiple,
            GroupStyle = new GroupStyle { HeaderTemplate = new DataTemplate(g => Label($"{g}省", "color:var(--aw-accent);font-weight:600;")) } },
            "new GroupStyle { HeaderTemplate = new DataTemplate(g => new AwAUI.UI.Text($\"{g}省\")) }");
        yield return new GalleryEntry("集合", "TreeViewItem", "展开树形列表，查看自定义节点标题。", () => new TreeView { Style = ListSize, RootNodes = [new TreeViewItem(1, "车站", new TreeViewItem(2, "杭州东"), new TreeViewItem(3, "上海虹桥")) { IsExpanded = true, HeaderContent = Label("常用车站", "font-weight:600;") }] },
            "new TreeView { RootNodes = [new TreeViewItem(1, \"浙江\", new TreeViewItem(2, \"杭州\"))] }");
        yield return new GalleryEntry("集合", "TreeViewNode", "展开和选择操作会同步到节点模型。", () => new TreeView { Style = ListSize, RootNodes = [new TreeViewNode(1, "长三角", new TreeViewNode(2, "浙江", new TreeViewNode(3, "杭州")), new TreeViewNode(4, "上海")) { IsExpanded = true }] },
            "new TreeView { RootNodes = [new TreeViewNode(1, \"浙江\", new TreeViewNode(2, \"宁波\"))] }");
        yield return new GalleryEntry("集合", "DataTemplate", "为每个可选项复用同一个城市显示模板。", () => new ListView(Places) { Style = ListSize, ItemTemplate = new DataTemplate(x => Label($"直达　{x}")) },
            "new DataTemplate(x => new AwAUI.UI.Text($\"车站 {x}\"))");
        yield return new GalleryEntry("集合", "DataTemplateSelector", "按数据选择模板，突出显示热门目的地。", () => new ListView(Places) { Style = ListSize, ItemTemplateSelector = new DataTemplateSelector(item => item is "杭州" or "南京" ? new DataTemplate(x => Label($"{x}　热门", "color:var(--aw-accent);")) : null) },
            "new DataTemplateSelector(x => x is string ? new DataTemplate(y => new AwAUI.UI.Text($\"{y}\")) : null)");
        yield return new GalleryEntry("集合", "ItemsPanelTemplate", "把列表的显示面板替换成两列布局。", () => new ListView(Places) { Style = ListSize, ItemsPanel = new ItemsPanelTemplate(new UniformGridLayout { MaximumRowsOrColumns = 2 }) },
            "new ItemsPanelTemplate(new UniformGridLayout { MaximumRowsOrColumns = 2 })");
        yield return new GalleryEntry("集合", "ItemsStackPanel", "在水平方向排列和选择站点。", () => new ListView(Places) { Style = "width:420px;", ItemsPanel = new ItemsPanelTemplate(new ItemsStackPanel { Orientation = Axis.Horizontal, Spacing = 4 }) },
            "new ItemsPanelTemplate(new ItemsStackPanel { Spacing = 4 })");
        yield return new GalleryEntry("滚动", "ScrollContentPresenter", "在限定的区域内滚动行程详情。", () => new ScrollContentPresenter { Style = ListSize, Content = Rows() },
            "new ScrollContentPresenter { Content = new AwAUI.UI.Text(\"内容\"), Style = \"height:160px;\" }");
        yield return new GalleryEntry("集合", "CollectionLayout", "委托布局负责排列每个可选择的城市。", () => Tiles(new CollectionLayout { ArrangeItems = nodes => new UI.Div { Children = nodes, Style = "display:flex;flex-wrap:wrap;flex-direction:row;gap:4px;" } }),
            "new CollectionLayout { ArrangeItems = nodes => new AwAUI.UI.Div { Children = nodes } }");
        yield return new GalleryEntry("集合", "StackLayout", "按顺序排列项目，支持选择多个站点。", () => Tiles(new StackLayout { Spacing = 4 }), "new StackLayout { Spacing = 4 }");
        yield return new GalleryEntry("集合", "UniformGridLayout", "使用相同宽度的网格选择目的地。", () => Tiles(new UniformGridLayout { MaximumRowsOrColumns = 3 }), "new UniformGridLayout { MaximumRowsOrColumns = 3 }");
        yield return new GalleryEntry("集合", "LinedFlowLayout", "在相同的行高内按宽高比排列可选项目。", () => Tiles(new LinedFlowLayout { LineHeight = 64, AspectRatio = i => 1.5 + i % 3 * .5 }), "new LinedFlowLayout { LineHeight = 64, AspectRatio = i => 1.5 + i % 3 * .5 }");
        yield return new GalleryEntry("集合", "ActivityFeedLayout", "每行三个项目，宽项目在左右两端交替。", () => Tiles(new ActivityFeedLayout()), "new ActivityFeedLayout { MinItemHeight = 64 }");
        yield return new GalleryEntry("集合", "VariedImageSizeLayout", "高度不同的项目优先排入最短的一列。", () => Tiles(new VariedImageSizeLayout { AvailableWidth = 370, Width = 120, ItemHeight = i => 56 + i % 3 * 24 }), "new VariedImageSizeLayout { Width = 120, AvailableWidth = 370, ItemHeight = i => 56 + i % 3 * 24 }");
        yield return new GalleryEntry("集合", "ItemsWrapGrid", "城市项目分行排列，点击可多选。", () => Tiles(new ItemsWrapGrid { MinItemWidth = 112 }), "new ItemsWrapGrid { MinItemWidth = 112 }");
        yield return new GalleryEntry("集合", "VirtualizingStackPanel", "快速滚动一万行，按 End 跳到最后一项。", () => new ListView(Many()) { Style = ListSize, ItemsPanel = new ItemsPanelTemplate(new VirtualizingStackPanel { ItemSize = 40, Overscan = 3 }) }, "new ItemsPanelTemplate(new VirtualizingStackPanel { ItemSize = 40, Overscan = 3 })");
        yield return new GalleryEntry("滚动", "SwipeItems", "向右滑出收藏和归档操作，向左滑动执行单个操作。", () => new SwipeDemo { UseCollection = true }, "new SwipeItems { new SwipeItem(\"收藏\", () => Console.WriteLine(\"已收藏\")) }");
    }
    private sealed partial class SwipeDemo : UI.Component
    {
        public bool UseCollection { get; set; }
        private readonly UI.State<string> _status = new("左右滑动以查看更多操作");
        protected override UI.Node Build() => new SwipeControl
        {
            Style = "width:360px;border-radius:6px;border:1px solid var(--aw-border);", Content = Label("杭州东　→　上海虹桥\n" + _status.Value, "white-space:pre;line-height:24px;"),
            LeftItems = UseCollection ? new SwipeItems { new SwipeItem("收藏", () => _status.Value = "已收藏"), new SwipeItem("归档", () => _status.Value = "已归档", "#845321", "white") } : [new SwipeItem("收藏", () => _status.Value = "已收藏")],
            RightItems = new SwipeItems(UseCollection ? SwipeMode.Execute : SwipeMode.Reveal, new SwipeItem("归档", () => _status.Value = "已归档", "#845321", "white"))
        };
    }
}
