using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UI = AwAUI.UI;

namespace AwA.FluentUI.Docs;

/// <summary>Live playground: the same library code that the desktop Gallery runs, mounted in the browser.</summary>
internal static class DocsDemos
{
    public static UI.Node All() => new UI.Div
    {
        Children = [
            Section("按钮与切换", () => new ButtonDemo()),
            Section("表单", () => new FormDemo()),
            Section("状态与进度", () => new StatusDemo()),
            Section("展开与对话框", () => new DisclosureDemo()),
            Section("标签页与列表", () => new TabsDemo()),
            Section("逐帧矢量动画", () => new MotionDemo()),
        ]
    };

    static UI.Node Section(string title, Func<UI.Component> create) => new UI.Div
    {
        Children = [new UI.Text(title) { Class = "docs-h3" }, new UI.Div { Class = "docs-demo", Children = [create()] }]
    };

    sealed partial class ButtonDemo : UI.Component
    {
        readonly UI.State<int> _count = new(0);
        protected override UI.Node Build() => new UI.Div
        {
            Children = [
                new UI.Div
                {
                    Class = "docs-demo-row",
                    Children = [
                        new Button("保存") { IsAccent = true, OnClick = _ => _count.Value++ },
                        new Button("取消") { OnClick = _ => _count.Value = 0 },
                        new Button("更多信息") { IsSubtle = true },
                        new Button("不可用") { IsEnabled = false },
                    ]
                },
                new UI.Text($"已点击 {_count.Peek()} 次") { Class = "docs-muted" }
            ]
        };
    }

    sealed partial class FormDemo : UI.Component
    {
        readonly UI.State<bool> _autoSave = new(true);
        readonly UI.State<string?> _city = new("上海");
        protected override UI.Node Build() => new UI.Div
        {
            Style = "display:flex;flex-direction:column;gap:14px;max-width:520px",
            Children = [
                new TextBox { Header = "显示名称", DefaultText = "Fluent Studio", MaxLength = 30, Description = "最多 30 个字符" },
                new ComboBox("上海", "深圳", "北京") { Header = "城市", DefaultSelectedIndex = 0 },
                new ToggleSwitch("自动保存") { DefaultIsOn = true, IsOnChanged = value => _autoSave.Value = value },
                new Slider { Header = "音量", DefaultValue = 40, TickFrequency = 10, TickPlacement = TickPlacement.BottomRight },
                new Rating { PlaceholderValue = 3.5, Caption = "为此页面评分" },
                new CheckBox("接收更新通知") { DefaultIsChecked = true },
                new UI.Text(_autoSave.Peek() ? "自动保存已开启" : "自动保存已关闭") { Class = "docs-muted" }
            ]
        };
    }

    sealed partial class StatusDemo : UI.Component
    {
        readonly UI.State<InfoBarSeverity> _severity = new(InfoBarSeverity.Success);
        readonly UI.State<bool> _indeterminate = new(false);
        protected override UI.Node Build() => new UI.Div
        {
            Children = [
                new UI.Div
                {
                    Class = "docs-demo-row",
                    Children = [.. Enum.GetValues<InfoBarSeverity>().Select(s =>
                        new Button(s.ToString()) { OnClick = _ => _severity.Value = s } as UI.Node)]
                },
                new InfoBar(_severity.Peek().ToString(), "这是一条由原生 InfoBar 呈现的状态消息。")
                {
                    Severity = _severity.Peek(), IsClosable = false
                },
                new UI.Div
                {
                    Class = "docs-demo-row",
                    Children = [
                        new ProgressBar { Value = 64, IsIndeterminate = _indeterminate.Peek(), Style = "width:220px" },
                        new ProgressRing { Diameter = 28, IsActive = _indeterminate.Peek() },
                        new Button("切换不确定状态") { OnClick = _ => _indeterminate.Value = !_indeterminate.Peek() }
                    ]
                }
            ]
        };
    }

    sealed partial class DisclosureDemo : UI.Component
    {
        protected override UI.Node Build() => new UI.Div
        {
            Children = [
                new Expander("系统要求", "需要 4 GB 内存与 2 GB 可用磁盘空间。") { Description = "查看安装条件", DefaultIsExpanded = true },
                new UI.Div
                {
                    Class = "docs-demo-row",
                    Style = "margin-top:12px",
                    Children = [
                        new ContentDialog
                        {
                            Trigger = "打开对话框", Title = "保存更改？",
                            Content = "如果不保存，将丢失对“项目计划”所做的更改。",
                            PrimaryButtonText = "保存", SecondaryButtonText = "不保存", CloseButtonText = "取消",
                            DefaultButton = ContentDialogButton.Primary
                        },
                        new TeachingTip
                        {
                            Title = "提示", Content = "TeachingTip 会锚定在内容旁边。", IsOpen = false
                        }
                    ]
                }
            ]
        };
    }

    sealed partial class TabsDemo : UI.Component
    {
        protected override UI.Node Build() => new UI.Div
        {
            Children = [
                new TabView(
                    new TabViewItem("文档", new UI.Text("第一个标签页的内容。") { Class = "docs-muted" }) { IsClosable = true },
                    new TabViewItem("示例", new UI.Text("第二个标签页的内容。") { Class = "docs-muted" }) { IsClosable = true }),
                new UI.Div { Style = "height:12px" },
                new ListView
                {
                    ItemsSource = new[] { "Grid", "StackPanel", "TabView", "ListView" },
                    ItemTemplate = new DataTemplate(item => new UI.Text(item?.ToString() ?? "")),
                    SelectionMode = ListViewSelectionMode.Single,
                    Style = "height:140px"
                }
            ]
        };
    }

    sealed partial class MotionDemo : UI.Component
    {
        static readonly AnimatedVisualSource[] Icons =
        [
            AnimatedVisualSource.AnimatedSettingsVisualSource,
            AnimatedVisualSource.AnimatedFindVisualSource,
            AnimatedVisualSource.AnimatedBackVisualSource,
            AnimatedVisualSource.AnimatedChevronDownSmallVisualSource,
            AnimatedVisualSource.AnimatedCopyVisualSource,
        ];

        protected override UI.Node Build() => new UI.Div
        {
            Children = [
                new UI.Div
                {
                    Class = "docs-demo-row",
                    Children = [.. Icons.Select(source => new IconTrigger(source) as UI.Node)]
                },
                new UI.Div { Style = "height:12px" },
                // No autoplay: a looping player keeps the whole canvas repainting, which is expensive
                // in the interpreter. Visitors start it explicitly.
                new LogoPlayerDemo()
            ]
        };
    }

    sealed partial class IconTrigger(AnimatedVisualSource source) : UI.Component
    {
        readonly UI.State<string> _state = new("Normal");
        bool _on;

        protected override UI.Node Build()
        {
            var icon = new AnimatedIcon(source) { Size = 24, State = _state.Peek() };
            var toggle = AnimatedVisual.Load(source).Markers.Keys.Any(k => k.StartsWith("NormalOffTo"));
            void Set(string next)
            {
                _on = next == "Pressed" && toggle ? !_on : _on;
                _state.Value = next + (toggle ? _on ? "On" : "Off" : "");
            }
            return new UI.Button
            {
                Class = "docs-icon-button", AriaLabel = source.ToString(),
                Style = "width:48px;height:48px;border:1px solid var(--docs-line)",
                OnPointerEnter = _ => Set("PointerOver"), OnPointerLeave = _ => Set("Normal"),
                OnPointerDown = _ => Set("Pressed"), OnPointerUp = _ => Set("PointerOver"),
                OnClick = _ => Set(source == AnimatedVisualSource.AnimatedCopyVisualSource ? "Copied" : "PointerOver"),
                Children = [icon]
            };
        }
    }

    /// <summary>The Gallery logo composition, played only on demand.</summary>
    sealed partial class LogoPlayerDemo : UI.Component
    {
        readonly AnimatedVisualPlayer _player = new()
        {
            Source = AnimatedVisualSource.LottieLogo1,
            Size = 96,
            AutoPlay = false,
        };

        protected override UI.Node Build() => new UI.Div
        {
            Style = "display:flex;align-items:center;gap:16px",
            Children = [
                _player,
                new UI.Div
                {
                    Style = "display:flex;flex-direction:column;gap:8px",
                    Children = [
                        new Button("播放") { OnClick = _ => _player.Play(loop: true) },
                        new Button("暂停") { OnClick = _ => _player.Pause() },
                        new UI.Text("循环播放会持续重绘整块画布，按需播放可保持页面流畅。") { Class = "docs-muted" }
                    ]
                }
            ]
        };
    }
}
