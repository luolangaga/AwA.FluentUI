using System.Runtime.CompilerServices;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal static class LayoutExamples
{
    // Capture the compiled example so the code shown next to it stays in sync.
    private static GalleryEntry Demo(string name, string description, Func<Node> create,
        [CallerArgumentExpression(nameof(create))] string source = "")
    {
        var code = source.Split("=>", 2)[1].Trim().Replace("\n            ", "\n");
        if (code.Contains("Tile("))
            code = "Border Tile(string text) => new Border(text) { Padding = 10, CornerRadius = 6, Background = \"#3988dc26\" };\n\n" + code;
        return new GalleryEntry(name is "Rectangle" or "Ellipse" or "Polygon" ? "形状" : "布局",
            name, description, create, code);
    }

    private static Border Tile(string text) => new Border(text)
    {
        Padding = 10, CornerRadius = 6, Background = "#3988dc26"
    };

    public static IEnumerable<GalleryEntry> All()
    {
        yield return Demo("Grid", "行列从 0 开始。标题跨两列，左侧固定 112 像素，右侧占据剩余空间。", () =>
            new Grid(Grid.At(Tile("本周安排"), columnSpan: 2),
                Grid.At(Tile("周一"), row: 1), Grid.At(Tile("设计评审"), row: 1, column: 1))
            {
                RowDefinitions = "Auto,Auto", ColumnDefinitions = "112,*", RowSpacing = 6, ColumnSpacing = 6
            });
        yield return Demo("GridDefinitions", "按轴声明非可视轨道，放入网格即可生效。", () =>
            new Grid(new GridDefinitions(GridAxis.Columns, new ColumnDefinition("*"), new ColumnDefinition("2*")),
                Tile("1 份"), Grid.At(Tile("2 份"), column: 1)) { ColumnSpacing = 6 });
        yield return Demo("GridRowDefinitions", "第一行按内容测量，第二行伸展至网格底部。", () =>
            new Grid(Tile("工具栏"), Grid.At(Tile("画布"), row: 1))
            {
                Height = 132, RowSpacing = 6,
                RowDefinitions = new GridRowDefinitions(new RowDefinition("Auto"), new RowDefinition("*"))
            });
        yield return Demo("GridColumnDefinitions", "把列定义组合成可复用的集合。调整窗口宽度观察第二列。", () =>
            new Grid(Tile("名称"), Grid.At(Tile("春日旅行"), column: 1))
            {
                ColumnSpacing = 6,
                ColumnDefinitions = new GridColumnDefinitions(new ColumnDefinition(90), new ColumnDefinition("*"))
            });
        yield return Demo("RowDefinition", "固定行高与按内容自动分配的行可混合使用。", () =>
            new Grid(new RowDefinition(64), new RowDefinition(GridLength.Auto),
                Tile("64 像素"), Grid.At(Tile("自动"), row: 1)) { RowSpacing = 6 });
        yield return Demo("ColumnDefinition", "通过强类型星号权重分配两列宽度。", () =>
            new Grid(new ColumnDefinition(GridLength.Star(2)), new ColumnDefinition(GridLength.Star()),
                Tile("正文"), Grid.At(Tile("批注"), column: 1)) { ColumnSpacing = 6 });
        yield return Demo("StackPanel", "沿水平方向排列三个步骤，元素之间保留 8 像素。", () =>
            new StackPanel(Tile("1  选择"), Tile("2  预览"), Tile("3  导出"))
            { Orientation = Orientation.Horizontal, Spacing = 8 });
        yield return Demo("WrapPanel", "调整窗口宽度，标签会自动移至下一行。", () =>
            new WrapPanel(Tile("全部"), Tile("最近打开"), Tile("草稿"), Tile("与我共享"), Tile("收藏夹"))
            { Spacing = 8, MaxWidth = 320 });
        yield return Demo("RelativePanel", "将说明放在标题下方。标题尺寸发生变化时，说明会跟随移动。", () =>
            {
                var title = Tile("相册标题");
                return new RelativePanel(title, RelativePanel.SetBelow(new AwAUI.UI.Text("共 28 张照片"), title))
                { Height = 84 };
            });
        yield return Demo("Border", "用细边框、圆角和内边距突出一段提示。", () =>
            new Border("本地备份已完成")
            { BorderBrush = "#308471", BorderThickness = 1, CornerRadius = 8, Padding = 14, Background = "#30847120" });
        yield return Demo("Canvas", "从左上角和右下角分别定位，父容器改变大小时保持边距。", () =>
            new Canvas(Canvas.SetPosition(Tile("起点"), left: 6, top: 6),
                Canvas.SetPosition(Tile("终点"), right: 6, bottom: 6))
            { Height = 110, BorderBrush = "#88888880" });
        yield return Demo("LayoutPanel", "通过委托为同一组内容选择布局策略。", () =>
            new LayoutPanel(Tile("工作"), Tile("生活"), Tile("旅行"))
            { Layout = items => new WrapPanel { Children = items, Spacing = 10 } });
        yield return Demo("Viewbox", "按原始比例把小卡片缩放到指定区域。", () =>
            new Viewbox(Tile("75%")) { Width = 180, Height = 96, BorderBrush = "#88888880" });
        yield return Demo("VariableSizedWrapGrid", "宽磁贴占两列，高磁贴占两行。调整窗口宽度可重新排列。", () =>
            new VariableSizedWrapGrid(VariableSizedWrapGrid.SetSpan(Tile("日程"), columns: 2),
                VariableSizedWrapGrid.SetSpan(Tile("任务"), rows: 2), Tile("邮件"), Tile("相册"))
            { ItemWidth = 88, ItemHeight = 48, MaximumRowsOrColumns = 3, Spacing = 6 });
        yield return Demo("VirtualizingUniformGrid", "滚动浏览 10,000 项。仅为可见行和预加载行创建控件。", () =>
            new VirtualizingUniformGrid
            {
                ItemsSource = Enumerable.Range(1, 10000).ToArray(), ItemTemplate = number => Tile($"第 {number} 项"),
                Height = 200, ItemHeight = 42, ItemWidth = 110, Spacing = 6, Overscan = 2
            });
        yield return Demo("ContentPresenter", "用模板将数值转换为带单位的展示内容。", () =>
            new ContentPresenter(128) { ContentTemplate = size => Tile($"可用空间  {size} GB") });
        yield return Demo("Page", "页面标题与内容分开设置，可在挂载和离开时处理资源。", () =>
            new Page(new StackPanel(Tile("外观"), Tile("语言")) { Spacing = 6 }) { Title = "偏好设置" });
        yield return Demo("UserControl", "将一组相关元素封装为可复用的原生控件。", () =>
            new UserControl { RenderContent = () => new Border("当前账户 · 林岚") { Padding = 12, BorderBrush = "#88888880" } });
        yield return Demo("SwitchPresenter", "按状态值只创建匹配分支的内容。", () =>
            new SwitchPresenter(new Case("offline", "离线"), new Case("online") { CreateContent = () => Tile("在线") })
            { Value = "online" });
        yield return Demo("Case", "当前值未命中已有分支时，显示默认内容。", () =>
            new SwitchPresenter(new Case(1, "已完成"), new Case { IsDefault = true, Content = Tile("等待确认") })
            { Value = 0 });
        yield return Demo("Rectangle", "设置圆角半径、描边与填充颜色。", () =>
            new Rectangle { Width = 132, Height = 68, RadiusX = 12, RadiusY = 12,
                Fill = Color.Parse("#448ddc48"), Stroke = Color.Parse("#357ac6"), StrokeThickness = 2 });
        yield return Demo("Ellipse", "相同的宽度和高度绘制正圆，不同的值绘制椭圆。", () =>
            new StackPanel(new Ellipse { Width = 70, Height = 70, Fill = Color.Parse("#147e75") },
                new Ellipse { Width = 122, Height = 70, Fill = Color.Parse("#3ba69b") })
            { Orientation = Orientation.Horizontal, Spacing = 16 });
        yield return Demo("Polygon", "使用 0 到 1 之间的相对坐标，六边形随控件尺寸缩放。", () =>
            new Polygon { Width = 108, Height = 90, Normalized = true, Fill = Color.Parse("#8060b8"),
                Points = [new(0.25f, 0), new(0.75f, 0), new(1, 0.5f), new(0.75f, 1), new(0.25f, 1), new(0, 0.5f)] });
    }
}
