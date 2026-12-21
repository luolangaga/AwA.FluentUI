using AwAUI.UI;
using Native = AwAUI.Controls;

namespace AwA.FluentUI.Gallery;

internal static class InputExamples
{
    const string Category = "基本输入";
    public static IEnumerable<GalleryEntry> All()
    {
        yield return new GalleryEntry(Category, "Button", "比较标准、强调、低强调和禁用按钮。", () => new ActionDemo { Kind = "Button" },
            "new Button(\"保存\", e => Save()) { IsAccent = true }");
        yield return new GalleryEntry(Category, "CheckBox", "依次切换选中、部分选中和未选中。", () => new CheckBox("全选") { IsThreeState = true, DefaultIsChecked = null },
            "new CheckBox(\"全选\") { IsThreeState = true, DefaultIsChecked = null }");
        yield return new GalleryEntry(Category, "ComboBox", "从列表选择，或在可编辑组合框中输入文字筛选。", () => Row(
            new ComboBox("浅色", "深色", "跟随系统") { Header = "主题", DefaultSelectedIndex = 2 },
            new ComboBox("杭州", "苏州", "广州", "上海") { Header = "城市", IsEditable = true, PlaceholderText = "输入城市" }),
            "new ComboBox(\"浅色\", \"深色\", \"跟随系统\") { Header = \"主题\", DefaultSelectedIndex = 2 }");
        yield return new GalleryEntry(Category, "ComboBoxItem", "按 F4 展开，用方向键跳过禁用项，按 Enter 确认或 Esc 取消。", () => new ComboBox
        {
            Header = "导出质量", DefaultSelectedIndex = 0,
            Items = [new ComboBoxItem("标准") { Tag = 1 }, new ComboBoxItem("高清（不可用）") { Tag = 2, IsEnabled = false }, new ComboBoxItem("原图") { Tag = 3 }],
        }, "new ComboBox { Header = \"导出质量\", Items = [new ComboBoxItem(\"标准\"), new ComboBoxItem(\"高清\") { IsEnabled = false }, new ComboBoxItem(\"原图\")] }");
        yield return new GalleryEntry(Category, "DropDownButton", "展开菜单并选择排序方式。", () => new ActionDemo { Kind = "DropDownButton" },
            "new DropDownButton { Content = \"排序\", Items = [new AwAUI.Controls.MenuFlyoutItem { Content = \"按名称\" }] }",
            "@using AwA.FluentUI\n\n<DropDownButton Content=\"@(\"排序\")\"\n                Items=\"@([new AwAUI.Controls.MenuFlyoutItem { Content = \"按名称\" }])\" />");
        yield return new GalleryEntry(Category, "HyperlinkButton", "点击链接，在下方预览经验证的网址。", () => new ActionDemo { Kind = "HyperlinkButton" },
            "new HyperlinkButton(\"了解 Fluent 设计\", \"https://fluent2.microsoft.design/\") { OnNavigate = uri => ShowAddress(uri) }");
        yield return new GalleryEntry(Category, "RadioButton", "组内互斥，使用方向键切换纸张方向。", () => Row(
            new RadioButton("纵向") { GroupName = "paper", DefaultIsChecked = true }, new RadioButton("横向") { GroupName = "paper" }),
            "new RadioButton(\"纵向\") { GroupName = \"paper\", DefaultIsChecked = true }");
        yield return new GalleryEntry(Category, "RadioButtons", "在两列单选项中选择同步频率。", () => new RadioButtons("实时", "每小时", "每天", "手动")
            { Header = "同步频率", DefaultSelectedIndex = 1, MaxColumns = 2 },
            "new RadioButtons(\"实时\", \"每小时\", \"每天\", \"手动\") { Header = \"同步频率\", MaxColumns = 2, DefaultSelectedIndex = 1 }");
        yield return new GalleryEntry(Category, "Rating", "悬停预览，点击评分。再次点击同一星级可清除评分。", () => new Rating { PlaceholderValue = 3.5, Caption = "为此内容评分" },
            "new Rating { PlaceholderValue = 3.5, Caption = \"为此内容评分\" }");
        yield return new GalleryEntry(Category, "RepeatButton", "按住按钮持续增加数量，松开停止。", () => new ActionDemo { Kind = "RepeatButton" },
            "new RepeatButton(\"增加\", e => count++) { Delay = 450, Interval = 90 }");
        yield return new GalleryEntry(Category, "Slider", "拖动滑块或使用方向键调整音量。", () => new Slider
            { Header = "音量", DefaultValue = 40, TickFrequency = 10, TickPlacement = TickPlacement.BottomRight, ThumbToolTipValueConverter = n => $"{n}%" },
            "new Slider { Header = \"音量\", DefaultValue = 40, TickFrequency = 10, TickPlacement = TickPlacement.BottomRight }");
        yield return new GalleryEntry(Category, "SplitButton", "主按钮执行默认操作，箭头打开更多导出格式。", () => new ActionDemo { Kind = "SplitButton" },
            "new SplitButton(\"导出\", e => Export()) { Items = [new AwAUI.Controls.MenuItem { Header = \"导出 PDF\" }] }");
        yield return new GalleryEntry(Category, "ToggleButton", "点击按钮切换加粗状态。", () => new ToggleButton("加粗") { DefaultIsChecked = true },
            "new ToggleButton(\"加粗\") { DefaultIsChecked = true }");
        yield return new GalleryEntry(Category, "ToggleSplitButton", "主按钮切换高亮，箭头选择高亮颜色。", () => new ActionDemo { Kind = "ToggleSplitButton" },
            "new ToggleSplitButton(\"高亮\") { DefaultIsChecked = true, Items = [new AwAUI.Controls.MenuItem { Header = \"黄色\" }] }");
        yield return new GalleryEntry(Category, "ToggleSwitch", "单击或拖动开关，也可以使用空格和方向键。", () => new ToggleSwitch("自动保存")
            { DefaultIsOn = true, OnContent = "开", OffContent = "关" },
            "new ToggleSwitch(\"自动保存\") { DefaultIsOn = true, OnContent = \"开\", OffContent = \"关\" }");
    }

    internal static Div Row(params Node[] children) => new()
    {
        Style = "display:flex;align-items:center;gap:12px;flex-wrap:wrap;", Children = [.. children],
    };
}

internal sealed partial class ActionDemo : Component
{
    readonly State<int> _count = new(0);
    readonly State<string> _status = new("");
    public string Kind { get; set; } = "Button";
    Native.MenuFlyoutItem FlyoutItem(string title) => new() { Content = title, OnClick = _ => _status.Value = title };
    Native.MenuItem Item(string title) => new() { Header = title, OnClick = _ => _status.Value = title };

    protected override Node Build()
    {
        Node control = Kind switch
        {
            "RepeatButton" => new RepeatButton("增加", _ => _count.Value++) { Delay = 450, Interval = 90 },
            "DropDownButton" => new DropDownButton { Content = "排序", Items = [FlyoutItem("按名称"), FlyoutItem("按日期"), FlyoutItem("按大小")] },
            "HyperlinkButton" => new HyperlinkButton("了解 Fluent 设计", "https://fluent2.microsoft.design/") { OnNavigate = uri => _status.Value = uri.AbsoluteUri },
            "SplitButton" => new SplitButton("导出", _ => _status.Value = "导出 PNG") { DropDownAriaLabel = "导出格式", Items = [Item("导出 PDF"), Item("导出 JPEG")] },
            "ToggleSplitButton" => new ToggleSplitButton("高亮") { DropDownAriaLabel = "高亮颜色", DefaultIsChecked = true, Items = [Item("黄色"), Item("蓝色"), Item("绿色")] },
            _ => InputExamples.Row(new Button("保存", _ => _status.Value = "已保存") { IsAccent = true },
                new Button("取消", _ => _status.Value = "已取消"), new Button("跳过", _ => _status.Value = "已跳过") { IsSubtle = true },
                new Button("不可用") { IsEnabled = false }),
        };
        return new Div
        {
            Style = "display:flex;flex-direction:column;align-items:flex-start;gap:10px;",
            Children = [control, new Text(Kind == "RepeatButton" ? $"数量为 {_count.Value}" : _status.Value)],
        };
    }
}
