using System;
using System.Collections.Generic;
using AwAUI.UI;
using AwAUI.Controls.Primitives;
using NativeButton = AwAUI.Controls.Button;

namespace AwA.FluentUI.Gallery;

internal static partial class FeedbackExamples
{
    private const string Status = "状态和信息";
    private const string Overlays = "对话框和浮层";
    private const string Layout = "布局";

    public static IEnumerable<GalleryEntry> All()
    {
        yield return new GalleryEntry(Status, "ProgressBar", "调整传输进度，比较暂停、出错和不确定状态。", () => new ProgressDemo(),
            "new ProgressBar { Value = 64, AriaLabel = \"传输进度\" }");
        yield return new GalleryEntry(Status, "ProgressRing", "改变圆环进度或暂停加载动画。", () => new ProgressDemo { Ring = true },
            "new ProgressRing { Diameter = 40, IsIndeterminate = false, Value = 64 }");
        yield return new GalleryEntry(Status, "InfoBadge", "显示新消息圆点、图标和动态未读数。", () => new BadgeDemo(),
            "new InfoBadge(12) { AriaLabel = \"12 条未读消息\" }");
        yield return new GalleryEntry(Status, "InfoBar", "关闭任意通知，或恢复全部四种严重级别。", () => new MessagesDemo(),
            "new InfoBar(\"已保存\", \"所有更改已同步。\") { Severity = InfoBarSeverity.Success }");
        yield return new GalleryEntry(Status, "InfoBarPanel", "切换标题、消息和操作的排列方式。", () => new PanelDemo(),
            "new InfoBarPanel { Title = \"同步完成\", Message = \"已上传 3 个文件。\", Vertical = true }");
        yield return new GalleryEntry(Layout, "Expander", "展开详细信息，或从下方展开更多选项。", () => Stack(
            new Expander("系统要求", "需要 4 GB 内存和 2 GB 可用磁盘空间。") { Description = "查看安装条件" },
            new Expander("高级选项", new AwAUI.Controls.CheckBox { Children = ["下载后自动安装"] }) { ExpandDirection = ExpandDirection.Up }),
            "new Expander(\"系统要求\", \"需要 4 GB 内存。\")");
        yield return new GalleryEntry(Layout, "ExpanderBase", "标题中的独立复选框不会改变展开状态。", () => Stack(new ExpanderBase
        {
            Header = "通知", Description = "选择接收方式", HeaderControls = new AwAUI.Controls.CheckBox { Children = ["启用"], DefaultIsChecked = true },
            DefaultIsExpanded = true, Content = new AwAUI.Controls.CheckBox { Children = ["有新消息时播放声音"] }
        }), "new ExpanderBase { Header = \"通知\", DefaultIsExpanded = true, Content = \"接收新消息\" }");
        yield return new GalleryEntry(Layout, "SettingsCard", "在卡片中更改设置，或通过操作箭头查看详情。", () => new SettingsDemo(),
            "new SettingsCard { Header = \"应用通知\", Description = \"在通知中心显示\", Content = new AwAUI.Controls.CheckBox { Children = [\"启用\"] } }");
        yield return new GalleryEntry(Overlays, "ContentDialog", "试用三个操作，按 Esc 取消，并查看对话框的返回值。", () => new DialogDemo(),
            "new ContentDialog { Trigger = \"关闭文档\", Title = \"保存更改？\", PrimaryButtonText = \"保存\", SecondaryButtonText = \"不保存\", CloseButtonText = \"取消\", DefaultButton = ContentDialogButton.Primary }");
        yield return new GalleryEntry(Overlays, "Popup", "打开锚定浮层，单击外部或按 Esc 关闭。", () => new Popup
        {
            Trigger = "查看状态", Content = new InfoBar("连接正常", "上次同步在 1 分钟前。") { IsClosable = false, Severity = InfoBarSeverity.Success },
            IsLightDismissEnabled = true
        }, "new Popup { Trigger = \"查看状态\", Content = \"连接正常\", IsLightDismissEnabled = true }");
        yield return new GalleryEntry(Overlays, "Flyout", "在同一上下文编辑选项，支持边缘避让。", () => new Flyout("查看选项", Stack(
            new AwAUI.Controls.CheckBox { Children = ["显示文件扩展名"], DefaultIsChecked = true },
            new AwAUI.Controls.CheckBox { Children = ["显示隐藏文件"] })) { ShowCloseButton = true, CloseButtonText = "完成" },
            "new Flyout(\"查看选项\", \"选择要显示的内容。\") { ShowCloseButton = true }");
        yield return new GalleryEntry(Overlays, "FlyoutAnimation", "从不同方向重播 750 毫秒的展开动画。", () => new AnimationDemo(),
            "new FlyoutAnimation { Direction = Side.Top, Content = \"预览\" }");
        yield return new GalleryEntry(Overlays, "TeachingTip", "打开引导提示，试用主操作或关闭提示。", () => new TeachingDemo(),
            "new TeachingTip { Trigger = \"使用技巧\", Title = \"快速查找\", Subtitle = \"按 Ctrl + F 搜索。\", CloseButtonContent = \"知道了\" }");
        yield return new GalleryEntry(Overlays, "ToolTip", "悬停、触摸长按或用 Tab 将焦点移到按钮。", () => new ToolTip(
            new AwAUI.UI.Button { Class = "aw-button", Children = ["保存"] }, "保存当前文档 (Ctrl + S)"),
            "new ToolTip(new AwAUI.UI.Button { Class = \"aw-button\", Children = [\"保存\"] }, \"保存当前文档 (Ctrl + S)\")");
        yield return new GalleryEntry(Overlays, "ToolTipService", "为已有控件附加提示，自定义提示的方位。", () => Row(
            ToolTipService.SetToolTip(new NativeButton { Children = ["上方"] }, "提示显示在上方"),
            ToolTipService.SetToolTip(new NativeButton { Children = ["右侧"] }, "提示显示在右侧", Placement.Right)),
            "ToolTipService.SetToolTip(new AwAUI.Controls.Button { Children = [\"右侧\"] }, \"右侧提示\", Placement.Right)");
        yield return new GalleryEntry(Status, "FocusVisual", "按 Tab 键，在两个按钮间移动焦点以查看双色焦点框。", () => Row(
            FocusButton("上一步"), FocusButton("下一步")),
            "new AwAUI.UI.Button { Class = \"aw-button\", Style = \"position:relative;\", Children = [\"下一步\", new FocusVisual()] }");
    }

    private static Node FocusButton(string text) => new AwAUI.UI.Button
    {
        AriaLabel = text, Class = "aw-button", Style = "position:relative;overflow:visible;outline:none;", Children = [text, new FocusVisual()]
    };

    private sealed partial class BadgeDemo : Component
    {
        readonly State<int> _count = new(12);
        protected override Node Build() => Row(new Text("收件箱"), new InfoBadge(_count.Value), new InfoBadge { IconSource = "✓" },
            new InfoBadge(), ActionButton("新消息", () => _count.Value++), ActionButton("全部已读", () => _count.Value = 0));
    }

    private sealed partial class MessagesDemo : Component
    {
        readonly State<int> _reset = new(0);
        protected override Node Build()
        {
            var messages = Stack(new InfoBar("正在同步", "关闭此消息不会中断同步。"),
                new InfoBar("已保存", "所有更改已同步。") { Severity = InfoBarSeverity.Success },
                new InfoBar("存储空间不足", "还剩 120 MB。") { Severity = InfoBarSeverity.Warning },
                new InfoBar("上传失败", "请检查网络连接。") { Severity = InfoBarSeverity.Error });
            messages.Key = _reset.Value.ToString();
            return Stack(messages, Row(ActionButton("恢复通知", () => _reset.Value++)));
        }
    }

    private sealed partial class PanelDemo : Component
    {
        readonly State<bool> _vertical = new(false);
        protected override Node Build() => new InfoBarPanel
        {
            Vertical = _vertical.Value, Title = "同步完成", Message = "已上传 3 个文件。",
            ActionButton = ActionButton(_vertical.Value ? "水平排列" : "垂直排列", () => _vertical.Value = !_vertical.Value)
        };
    }

    private sealed partial class SettingsDemo : Component
    {
        readonly State<bool> _details = new(false);
        protected override Node Build() => Stack(new SettingsCard
        {
            Header = "应用通知", Description = "在通知中心显示", Content = new AwAUI.Controls.CheckBox { Children = ["启用"], DefaultIsChecked = true }
        }, new SettingsCard
        {
            Header = "设备信息", Description = _details.Value ? "Windows 11 · 64 位操作系统" : "查看系统版本",
            IsClickEnabled = true, ActionIcon = _details.Value ? "−" : "›", Click = _ => _details.Value = !_details.Value
        });
    }

    private sealed partial class DialogDemo : Component
    {
        readonly State<string> _status = new("文档有尚未保存的更改。");
        protected override Node Build() => Row(new ContentDialog
        {
            Trigger = "关闭文档", Title = "保存更改？", Content = "如果不保存，将丢失对“项目计划”所做的更改。",
            PrimaryButtonText = "保存", SecondaryButtonText = "不保存", CloseButtonText = "取消", DefaultButton = ContentDialogButton.Primary,
            Closed = result => _status.Value = result switch { ContentDialogResult.Primary => "已保存。", ContentDialogResult.Secondary => "已放弃更改。", _ => "已取消关闭。" }
        }, new Text(_status.Value));
    }

    private sealed partial class TeachingDemo : Component
    {
        readonly State<bool> _open = new(false);
        readonly State<bool> _tried = new(false);
        protected override Node Build() => Row(new TeachingTip
        {
            Trigger = "使用技巧", Title = "快速查找", Subtitle = "按 Ctrl + F 在文档中查找文字。", IsOpen = _open.Value, IsOpenChanged = value => _open.Value = value,
            ActionButtonContent = "试试看", CloseButtonContent = "知道了", ActionButtonClick = () => { _tried.Value = true; _open.Value = false; }
        }, _tried.Value ? new AwAUI.UI.Input { AriaLabel = "查找文字", Class = "aw-textbox" } : new Fragment());
    }

    private sealed partial class AnimationDemo : Component
    {
        readonly State<int> _count = new(0);
        protected override Node Build() => Stack(Row(ActionButton("重播", () => _count.Value++)), new FlyoutAnimation
        {
            Key = _count.Value.ToString(), Direction = (Side)(_count.Value % 4), Content = new SettingsCard { Header = "快速设置", Description = "每次重播会切换展开方向。" }
        });
    }

    private static NativeButton ActionButton(string text, Action run) => new() { AriaLabel = text, Children = [text], OnClick = _ => run() };
    private static Div Row(params Node[] children) => new() { Style = "display:flex;flex-direction:row;align-items:center;gap:12px;flex-wrap:wrap;", Children = [..children] };
    private static Div Stack(params Node[] children) => new() { Style = "display:flex;flex-direction:column;gap:16px;width:100%;max-width:540px;", Children = [..children] };

    private sealed partial class ProgressDemo : Component
    {
        public bool Ring { get; set; }
        readonly State<int> _progress = new(64);
        readonly State<bool> _active = new(true);
        protected override Node Build()
        {
            var value = _progress.Value;
            var controls = Row(ActionButton("−10%", () => _progress.Value = Math.Max(0, value - 10)), new Text($"{value}%"),
                ActionButton("+10%", () => _progress.Value = Math.Min(100, value + 10)),
                ActionButton(_active.Value ? "暂停" : "继续", () => _active.Value = !_active.Value));
            return Ring ? Stack(Row(new ProgressRing { AriaLabel = "加载中", IsActive = _active.Value },
                new ProgressRing { AriaLabel = "完成比例", Diameter = 48, IsIndeterminate = false, Value = value }), controls)
                : Stack(new ProgressBar { AriaLabel = "传输进度", Value = value, ShowPaused = !_active.Value },
                    new ProgressBar { AriaLabel = "准备中", IsIndeterminate = true, ShowPaused = !_active.Value },
                    new ProgressBar { AriaLabel = "传输出错", ShowError = true, Value = value }, controls);
        }
    }
}
