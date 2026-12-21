using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UiText = AwAUI.UI.Text;

namespace AwA.FluentUI.Gallery;

internal static class EditorExamples
{
    private const string Dates = "日期和时间";
    private const string Text = "文本";
    private static readonly CultureInfo Chinese = CultureInfo.GetCultureInfo("zh-CN");
    private static Div Stack(params Node[] children) => new()
    {
        Style = "display:flex; flex-direction:column; gap:16px; max-width:100%;", Children = [.. children]
    };

    public static IEnumerable<GalleryEntry> All()
    {
        foreach (var entry in InlineExamples()) yield return entry;
        yield return new GalleryEntry(Dates, "CalendarDatePicker", "选择预约日期。周末不可选，按 Esc 可以关闭日历。", () => new CalendarDatePicker
        {
            Header = "预约日期", Culture = Chinese, DateFormat = "yyyy 年 M 月 d 日", MinDate = DateTime.Today,
            PlaceholderText = "请选择工作日", IsBlackout = d => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday
        }, "new CalendarDatePicker { Header = \"预约日期\", MinDate = DateTime.Today }");
        yield return new GalleryEntry(Dates, "CalendarView", "点击标题切换月、年和十年视图。可以选择多个日期，蓝点标识每周例会。", () =>
        {
            var message = new State<string>("已选择今天");
            return Stack(new CalendarView
            {
                Culture = Chinese, FirstDayOfWeek = DayOfWeek.Monday, SelectionMode = CalendarViewSelectionMode.Multiple,
                DefaultSelectedDates = [DateTime.Today], DensityColor = d => d.DayOfWeek == DayOfWeek.Wednesday ? "#60adff" : null,
                SelectedDatesChanged = dates => message.Value = $"已选择 {dates.Count} 天"
            }, UiText.Bind(() => message.Value));
        }, "new CalendarView { SelectionMode = CalendarViewSelectionMode.Multiple, DefaultSelectedDates = [DateTime.Today] }");
        yield return new GalleryEntry(Dates, "DatePicker", "用滚轮或上下方向键选择日期。月份变化时日期自动适配当月天数。", () => Stack(
            new DatePicker { Culture = Chinese, Header = "出发日期", DefaultSelectedDate = DateTime.Today },
            new DatePicker { Culture = Chinese, Header = "到期月份", DayVisible = false, MinYear = DateTime.Today.Year }),
            "new DatePicker { Header = \"出发日期\", DefaultSelectedDate = DateTime.Today }");
        yield return new GalleryEntry(Dates, "TimePicker", "试用 24 小时制和带上午、下午标记的 12 小时制。", () => Stack(
            new TimePicker { Header = "提醒时间", DefaultSelectedTime = new TimeSpan(9, 15, 0), MinuteIncrement = 5 },
            new TimePicker { Header = "预约时间", Culture = Chinese, ClockIdentifier = "12HourClock", MinuteIncrement = 15, DefaultSelectedTime = new TimeSpan(14, 30, 0) }),
            "new TimePicker { ClockIdentifier = \"12HourClock\", MinuteIncrement = 15 }");
        yield return new GalleryEntry(Dates, "PickerColumn", "拖动、滚动或使用方向键切换星期。按 Home 或 End 跳到首尾。", () =>
            new PickerColumn { Items = Chinese.DateTimeFormat.DayNames, AutomationName = "星期", DefaultSelectedIndex = (int)DateTime.Today.DayOfWeek,
                Style = "width:140px; flex:none; background-color:var(--aw-surface); border-radius:8px;" },
            "new PickerColumn { Items = [\"周一\", \"周二\", \"周三\"], AutomationName = \"星期\" }");
        yield return new GalleryEntry(Dates, "DateTimePickerFlyout", "展开时间面板，使用左右方向键移动焦点，确认或取消本次修改。", () =>
        {
            var message = new State<string>("尚未确认时间");
            return Stack(new TimePicker { Header = "会议开始时间", MinuteIncrement = 10,
                TimeChanged = value => message.Value = $"已确认 {value:hh\\:mm}" }, UiText.Bind(() => message.Value));
        }, "new DateTimePickerFlyout { Columns = [new PickerColumn { Items = [\"上午\", \"下午\"], ShouldLoop = false }] }");
        yield return new GalleryEntry("基本输入", "ColorPicker", "切换方形或圆形色谱。拖动选择颜色，调整明度和透明度，或直接编辑 RGB、HSV 和十六进制值。",
            () => new ColorExample(), "new ColorPicker { IsAlphaEnabled = true, ColorSpectrumShape = ColorSpectrumShape.Ring }");
        yield return new GalleryEntry(Text, "AutoSuggestBox", "输入城市名称或拼音，使用上下键浏览建议，然后按 Enter。", () =>
        {
            var result = new State<string>("试试输入 sh 或 杭");
            return Stack(new AutoSuggestBox { Header = "目的地", PlaceholderText = "搜索城市", QueryIcon = "\uE721",
                ItemsSource = ["北京 Beijing", "上海 Shanghai", "深圳 Shenzhen", "杭州 Hangzhou", "广州 Guangzhou", "成都 Chengdu"],
                ItemFilter = (item, query) => item?.ToString()?.Contains(query, StringComparison.OrdinalIgnoreCase) == true,
                QuerySubmitted = value => result.Value = "查询结果  " + value }, UiText.Bind(() => result.Value));
        }, "new AutoSuggestBox { PlaceholderText = \"搜索城市\", ItemsSource = [\"北京\", \"上海\", \"深圳\"] }");
        yield return new GalleryEntry(Text, "TextBox", "编辑单行或多行文本；右键打开剪切、复制、粘贴、全选、撤销菜单。", () => Stack(
            new TextBox { Header = "显示名称", DefaultText = "Fluent Studio", MaxLength = 30, Description = "最多 30 个字符" },
            new TextBox { Header = "备注", AcceptsReturn = true, PlaceholderText = "输入备注，按 Enter 换行" },
            new TextBox { Header = "账户 ID", IsReadOnly = true, DefaultText = "AWA-2026" }),
            "new TextBox { Header = \"显示名称\", MaxLength = 30, PlaceholderText = \"输入名称\" }");
        yield return new GalleryEntry(Text, "PasswordBox", "按住眼睛图标临时显示密码，松开后恢复遮挡。第二个输入框禁止显示。", () => Stack(
            new PasswordBox { Header = "密码", PlaceholderText = "输入密码", DefaultPassword = "Sample2026" },
            new PasswordBox { Header = "确认密码", PasswordRevealMode = PasswordRevealMode.Hidden, PlaceholderText = "再次输入密码" }),
            "new PasswordBox { Header = \"密码\", PasswordRevealMode = PasswordRevealMode.Peek }");
        yield return new GalleryEntry(Text, "NumberBox", "输入 (4+5)*3 后按 Enter 计算。上下键微调，Page Up 和 Page Down 每次改变 10。", () => Stack(
            new NumberBox { Header = "订购数量", AcceptsExpression = true, DefaultValue = 12, Minimum = 0, Maximum = 100, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline },
            new NumberBox { Header = "小时（循环）", DefaultValue = 23, Minimum = 0, Maximum = 23, IsWrapEnabled = true, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact }),
            "new NumberBox { AcceptsExpression = true, Minimum = 0, Maximum = 100, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline }");
        yield return new GalleryEntry(Text, "TextBlock", "查看文字高亮、内联样式和可选择复制的文本。", () => Stack(
            new TextBlock("AwA.FluentUI 组件库") { Style = "font-size:24px; font-weight:600;" },
            new TextBlock("点击或选择下面的文字进行复制。") { TextHighlighters = [new TextHighlighter("#ffe788", [new TextRange(3, 2)], "#242424")] },
            new TextBlock("dotnet add package AwA.FluentUI") { IsTextSelectionEnabled = true, Style = "width: 350px;" }),
            "new TextBlock(\"AwA.FluentUI\") { IsTextSelectionEnabled = true }");
        yield return new GalleryEntry(Text, "RichEditBox", "选中一段文字，然后使用格式工具或 Ctrl+B、Ctrl+I、Ctrl+U。下方实时预览格式。", () =>
            new RichEditBox { Header = "编辑公告", DefaultText = "本周五下午三点，设计评审会将在 302 会议室举行。", Style = "width:440px;" },
            "new RichEditBox { Header = \"编辑公告\", DefaultText = \"选中这段文字并加粗。\" }");
        yield return new GalleryEntry(Text, "RichTextBlock", "使用段落、加粗、斜体、下划线和可点击的超链接排版。", () =>
        {
            var message = new State<string>("点击“查看详情”试试。");
            return Stack(new RichTextBlock { Blocks = [new Paragraph { Inlines = [new Bold("设计工作坊"), new LineBreak(), new Run("周四下午 "),
                new Italic("14:00"), new Run(" · "), new Underline("创意中心") ] }, new Paragraph { Inlines = [new Hyperlink("查看详情")
                { Click = () => message.Value = "活动含原型演示与开放讨论，预计 90 分钟。" }] }] }, UiText.Bind(() => message.Value));
        }, "new RichTextBlock { Blocks = [new Paragraph { Inlines = [new Bold(\"标题\"), new LineBreak(), new Run(\"正文\")] }] }");
        yield return new GalleryEntry(Text, "RichTextBlockOverflow", "将超出第一栏段落数的内容接排到下一栏。", () =>
        {
            var source = new RichTextBlock { MaxBlocks = 2, Style = "flex:1;", Blocks = [new Paragraph("第一栏") { Style = "font-weight:600;" },
                new Paragraph("将一个文档分成多个段落，按顺序阅读。"), new Paragraph("第二栏") { Style = "font-weight:600;" }, new Paragraph("这里显示文档余下的段落。") ] };
            return new Div { Style = "display:flex;flex-direction:row;gap:24px;width:420px;max-width:100%;", Children = [source, new RichTextBlockOverflow { Source = source, Style = "flex:1;" }] };
        }, "var source = new RichTextBlock { MaxBlocks = 1, Blocks = [new Paragraph(\"开篇\"), new Paragraph(\"续篇\")] };\nvar continuation = new RichTextBlockOverflow { Source = source };");
    }

    private static IEnumerable<GalleryEntry> InlineExamples()
    {
        yield return new GalleryEntry(Text, "Run", "为同一段文字中的不同部分设置单独的颜色。", () => new TextBlock
        {
            Inlines = [new Run("同步状态  "), new Run("已完成") { Style = "font-weight:600; color:var(--aw-accent);" }]
        }, "new TextBlock { Inlines = [new Run(\"同步状态  \"), new Run(\"已完成\") { Style = \"color:var(--aw-accent);\" }] }");
        yield return new GalleryEntry(Text, "Span", "把多个行内片段组合成一组，共享前景色。", () => new TextBlock
        {
            Inlines = [new Run("正在播放  "), new Span { Style = "color:var(--aw-accent);", Inlines = [new Bold("月光"), new Italic("  Debussy")] }]
        }, "new TextBlock { Inlines = [new Span { Inlines = [new Bold(\"月光\"), new Italic(\"  Debussy\")] }] }");
        yield return new GalleryEntry(Text, "Bold", "用粗体标注正文中的重点。", () => new TextBlock
        {
            Inlines = [new Run("下次会议在"), new Bold("周五下午三点"), new Run("举行。")]
        }, "new TextBlock { Inlines = [new Run(\"会议时间  \"), new Bold(\"周五下午三点\")] }");
        yield return new GalleryEntry(Text, "Italic", "使用斜体排印作品名称。", () => new TextBlock
        {
            Inlines = [new Run("推荐阅读  "), new Italic("The Design of Everyday Things")]
        }, "new TextBlock { Inlines = [new Italic(\"The Design of Everyday Things\")] }");
        yield return new GalleryEntry(Text, "Underline", "为需要引起注意的词组添加下划线。", () => new TextBlock
        {
            Inlines = [new Run("请在出发前"), new Underline("确认所有行李"), new Run("。")]
        }, "new TextBlock { Inlines = [new Underline(\"确认所有行李\")] }");
        yield return new GalleryEntry(Text, "Paragraph", "分别设置标题段落和正文段落的样式。", () => new RichTextBlock { Blocks = [
            new Paragraph("摄影视角") { Style = "font-size:20px; font-weight:600;" }, new Paragraph("在清晨的柔光下拍摄，能让阴影显得更加细腻。") ] },
            "new RichTextBlock { Blocks = [new Paragraph(\"摄影视角\"), new Paragraph(\"在清晨的柔光下拍摄。\")] }");
        yield return new GalleryEntry(Text, "LineBreak", "在同一段落内强制换行。", () => new TextBlock
        {
            Inlines = [new Run("青山横北郭，"), new LineBreak(), new Run("白水绕东城。")]
        }, "new TextBlock { Inlines = [new Run(\"第一行\"), new LineBreak(), new Run(\"第二行\")] }");
        yield return new GalleryEntry(Text, "Hyperlink", "点击链接或用 Tab 聚焦后按 Enter 查看说明。", () =>
        {
            var message = new State<string>("");
            return Stack(new TextBlock { Inlines = [new Run("同步已暂停。"), new Hyperlink("查看原因")
                { Click = () => message.Value = "电池电量低于 20%，接通电源后将自动恢复。" }] }, UiText.Bind(() => message.Value));
        }, "new TextBlock { Inlines = [new Hyperlink(\"查看原因\") { Click = () => Console.WriteLine(\"已点击\") }] }");
        yield return new GalleryEntry(Text, "InlineUIContainer", "在行内嵌入可获得焦点的按钮。点击按钮更新数字。", () =>
        {
            var count = new State<int>(0);
            return Stack(new TextBlock { Inlines = [new Run("点击"), new InlineUIContainer { Child = new AwAUI.Controls.Button
                { Children = ["添加"], OnClick = _ => count.Value++ } }, new Run("放入购物袋。") ] }, UiText.Bind(() => $"已添加 {count.Value} 件商品"));
        }, "new TextBlock { Inlines = [new InlineUIContainer { Child = new AwAUI.Controls.Button { Children = [\"添加\"] } }] }");
        yield return new GalleryEntry(Text, "TextHighlighter", "用同一支荧光笔标注两次出现的搜索词。", () => new TextBlock("春风又绿江南岸，春水初生。")
        {
            TextHighlighters = [new TextHighlighter("#ffe788", [new TextRange(0, 1), new TextRange(8, 1)], "#242424")]
        }, "new TextBlock(\"春风又绿江南岸，春水初生。\") { TextHighlighters = [new TextHighlighter(\"#ffe788\", [new TextRange(0, 1), new TextRange(8, 1)], \"#242424\")] }");
        yield return new GalleryEntry(Text, "TextRange", "通过起始位置和长度定位文本，索引从零开始。", () => new TextBlock("AwA.FluentUI")
        {
            Style = "font-size:22px;", AriaLabel = "\u6587\u5b57\u9009\u62e9\u793a\u4f8b", IsTextSelectionEnabled = true, TextHighlighters = [new TextHighlighter("var(--aw-accent)", [new TextRange(4, 6)], "var(--aw-accent-text)")]
        }, "new TextRange(4, 6)");
    }
}

internal sealed partial class ColorExample : Component
{
    private readonly State<bool> _ring = new(false);
    protected override Node Build() => new Div
    {
        Style = "display:flex;flex-direction:column;gap:14px;",
        Children = [new AwAUI.Controls.CheckBox { Children = ["圆形色谱"], IsChecked = _ring.Value, IsCheckedChanged = value => _ring.Value = value == true },
            new ColorPicker { IsAlphaEnabled = true, ColorSpectrumShape = _ring.Value ? ColorSpectrumShape.Ring : ColorSpectrumShape.Box }]
    };
}
