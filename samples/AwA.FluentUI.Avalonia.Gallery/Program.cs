using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Styling;
using AwA.FluentUI.Avalonia;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class Program
{
    internal static MutedPlayerAcceptance? Acceptance { get; private set; }
    internal static string? LayoutParityFixture { get; private set; }
    internal static bool? RadioParityFixture { get; private set; }
    internal static string? CheckBoxParityFixture { get; private set; }
    internal static bool ToggleSwitchParityFixture { get; private set; }
    internal static bool ComboChevronReplayFixture { get; private set; }
    internal static bool ComboParityFixture { get; private set; }
    internal static bool EditableComboParityFixture { get; private set; }
    internal static bool EditableComboKeyboardParityFixture { get; private set; }
    internal static bool DarkComboParityFixture { get; private set; }
    internal static bool OverlayComboParityFixture { get; private set; }
    internal static bool ShellParityFixture { get; private set; }
    internal static bool FlipViewParityFixture { get; private set; }
    internal static bool VerticalFlipViewReplayFixture { get; private set; }
    internal static bool VerticalFlipViewNeighborFixture { get; private set; }
    internal static bool VerticalFlipViewParityFixture { get; private set; }
    internal static bool MenuFlyoutParityFixture { get; private set; }
    internal static bool TeachingTipParityFixture { get; private set; }
    internal static bool SwipeCrossReplayFixture { get; private set; }
    internal static bool SwipeOutsideReplayFixture { get; private set; }
    internal static bool SwipeSurfaceParityFixture { get; private set; }
    internal static bool ToggleSplitParityFixture { get; private set; }
    internal static bool RadioGroupParityFixture { get; private set; }
    internal static bool SwitchCaseParityFixture { get; private set; }
    internal static bool PagerControlParityFixture { get; private set; }
    internal static bool ParallaxParityFixture { get; private set; }
    internal static bool AnnotatedScrollParityFixture { get; private set; }
    internal static bool PersonPictureParityFixture { get; private set; }
    internal static bool VariableWrapGridParityFixture { get; private set; }
    internal static bool PivotEmailParityFixture { get; private set; }
    internal static bool ThemeShadowParityFixture { get; private set; }
    internal static bool ToolTipPlacementParityFixture { get; private set; }
    internal static bool HorizontalPipsParityFixture { get; private set; }
    internal static bool VerticalPipsParityFixture { get; private set; }

    internal static string? ButtonParityFixture { get; private set; }
    internal static bool CustomChromeParityFixture { get; private set; }
    internal static bool LibraryChromeParityFixture { get; private set; }
    internal static bool LockedLibraryChromeParityFixture { get; private set; }
    internal static bool NativeLibraryChromeParityFixture { get; private set; }

    [STAThread]
    public static int Main(string[] args)
    {
        if (args is [var libraryChrome] && libraryChrome is ReusableChromeAppearanceFixture.Switch or ReusableChromeAppearanceFixture.LockedSwitch or ReusableChromeAppearanceFixture.NativeSwitch)
        {
            LibraryChromeParityFixture = true;
            LockedLibraryChromeParityFixture = libraryChrome == ReusableChromeAppearanceFixture.LockedSwitch;
            NativeLibraryChromeParityFixture = libraryChrome == ReusableChromeAppearanceFixture.NativeSwitch;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args.Contains(CustomChromeAppearanceFixture.Switch, StringComparer.Ordinal))
        {
            if (args is not [CustomChromeAppearanceFixture.Switch] || !CustomChromeAppearanceFixture.IsSupported)
            {
                Console.Error.WriteLine("Usage on Windows 11: --parity-awa-custom-chrome");
                return 2;
            }
            CustomChromeParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is [var layoutFixture] && LayoutAppearanceFixtures.IsSwitch(layoutFixture))
        {
            LayoutParityFixture = layoutFixture;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }

        if (args is [var radioFixture] && radioFixture is "--parity-awa-radio-off" or "--parity-awa-radio-on")
        {
            RadioParityFixture = radioFixture == "--parity-awa-radio-on";
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is [var checkFixture] && CheckBoxAppearanceFixture.IsSwitch(checkFixture))
        {
            CheckBoxParityFixture = checkFixture;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-toggle-switch"])
        {
            ToggleSwitchParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is [var buttonFixture] && ButtonAppearanceFixture.IsSwitch(buttonFixture))
        {
            ButtonParityFixture = buttonFixture;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-tooltip-placement"])
        {
            ToolTipPlacementParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-pips-vertical"] or ["--parity-awa-pips-horizontal"])
        {
            HorizontalPipsParityFixture = args[0] == "--parity-awa-pips-horizontal";
            VerticalPipsParityFixture = !HorizontalPipsParityFixture;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-pivot-email"])
        {
            PivotEmailParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-theme-shadow"])
        {
            ThemeShadowParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-variable-wrap-grid"])
        {
            VariableWrapGridParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-person-picture"])
        {
            PersonPictureParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-annotated-scroll"])
        {
            AnnotatedScrollParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-parallax"])
        {
            ParallaxParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-pager-control"])
        {
            PagerControlParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-switch-case"])
        {
            SwitchCaseParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-radio-group"])
        {
            RadioGroupParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-toggle-split-bullets"])
        {
            ToggleSplitParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-swipe-surface"] or ["--parity-awa-swipe-outside"] or ["--parity-awa-swipe-cross"])
        {
            SwipeSurfaceParityFixture = true;
            SwipeOutsideReplayFixture = args[0] == "--parity-awa-swipe-outside";
            SwipeCrossReplayFixture = args[0] == "--parity-awa-swipe-cross";
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-teachingtip-native"])
        {
            TeachingTipParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-menu-flyout"])
        {
            MenuFlyoutParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is [var flipFixture] && flipFixture is "--parity-awa-flipview" or "--parity-awa-flipview-vertical" or "--parity-awa-flipview-vertical-replay" or "--parity-awa-flipview-neighbor")
        {
            FlipViewParityFixture = true;
            VerticalFlipViewNeighborFixture = flipFixture == "--parity-awa-flipview-neighbor";
            VerticalFlipViewReplayFixture = flipFixture == "--parity-awa-flipview-vertical-replay" || VerticalFlipViewNeighborFixture;
            VerticalFlipViewParityFixture = VerticalFlipViewReplayFixture || flipFixture == "--parity-awa-flipview-vertical";
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is ["--parity-awa-shell"])
        {
            ShellParityFixture = true;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        if (args is [var comboFixture] && comboFixture is "--parity-awa-combo" or "--parity-awa-combo-editable" or "--parity-awa-combo-dark" or "--parity-awa-combo-overlay" or "--parity-awa-combo-chevron-queue" or "--parity-awa-combo-editable-keyboard")
        {
            ComboParityFixture = true;
            ComboChevronReplayFixture = comboFixture == "--parity-awa-combo-chevron-queue";
            EditableComboKeyboardParityFixture = comboFixture == "--parity-awa-combo-editable-keyboard";
            EditableComboParityFixture = comboFixture == "--parity-awa-combo-editable" || EditableComboKeyboardParityFixture;
            DarkComboParityFixture = comboFixture == "--parity-awa-combo-dark";
            OverlayComboParityFixture = comboFixture == "--parity-awa-combo-overlay";
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }

        if (!args.Any(arg => arg.StartsWith(MutedPlayerAcceptance.Switch, StringComparison.OrdinalIgnoreCase)))
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
            return 0;
        }

        if (!OperatingSystem.IsWindows() || args.Length != 2 ||
            (args[0] != MutedPlayerAcceptance.Switch && args[0] != MutedPlayerAcceptance.PickerSwitch && args[0] != MutedPlayerAcceptance.NarrowSwitch && args[0] != MutedPlayerAcceptance.LibrarySwitch))
        {
            Console.Error.WriteLine("Usage on Windows: --accept-muted-player[-picker|-narrow|-library] <absolute-approved-fixture>");
            return 2;
        }

        try
        {
            using var fixture = MutedPlayerAcceptance.Open(args[1], exercisePicker: args[0] == MutedPlayerAcceptance.PickerSwitch, narrow: args[0] == MutedPlayerAcceptance.NarrowSwitch, useLibraryTransport: args[0] == MutedPlayerAcceptance.LibrarySwitch);
            Acceptance = fixture;
            BuildAvaloniaApp().StartWithClassicDesktopLifetime([]);
            return 0;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Muted player acceptance refused: {ex.Message}");
            return 2;
        }
        finally { Acceptance = null; }
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<GalleryApp>().UsePlatformDetect();
}

public sealed class GalleryApp : Application
{
    public override void Initialize() => AwATheme.Install(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (Program.Acceptance is { } fixture && OperatingSystem.IsWindows())
            {
                desktop.MainWindow = new FluentWindow
                {
                    Title = fixture.Title, ShowActivated = false,
                    Width = fixture.Narrow ? 192 : 800, Height = fixture.Narrow ? 180 : 555,
                    MinWidth = fixture.Narrow ? 192 : 600, MinHeight = fixture.Narrow ? 180 : 520,
                    WindowDecorations = fixture.Narrow ? WindowDecorations.None : WindowDecorations.Full,
                    Content = new WindowsVideoGalleryPane(fixture) { Margin = new Thickness(fixture.Narrow ? 12 : 16) },
                };
            }
            else if (Program.LibraryChromeParityFixture)
                desktop.MainWindow = ReusableChromeAppearanceFixture.Create(locked: Program.LockedLibraryChromeParityFixture, nativeFrame: Program.NativeLibraryChromeParityFixture);
            else if (Program.CustomChromeParityFixture)
                desktop.MainWindow = CustomChromeAppearanceFixture.Create();
            else if (Program.ButtonParityFixture is { } buttonFixture)
                desktop.MainWindow = ButtonAppearanceFixture.Create(buttonFixture);
            else if (Program.LayoutParityFixture is { } layoutFixture)
                desktop.MainWindow = LayoutAppearanceFixtures.Create(layoutFixture);
            else if (Program.RadioParityFixture is bool radioSelected)
                desktop.MainWindow = RadioAppearanceFixture.Create(radioSelected);
            else if (Program.CheckBoxParityFixture is { } checkFixture)
                desktop.MainWindow = CheckBoxAppearanceFixture.Create(checkFixture);
            else if (Program.ToggleSwitchParityFixture)
                desktop.MainWindow = ToggleSwitchAppearanceFixture.Create();
            else if (Program.ToolTipPlacementParityFixture)
                desktop.MainWindow = ToolTipPlacementAppearanceFixture.Create();
            else if (Program.VerticalPipsParityFixture || Program.HorizontalPipsParityFixture)
                desktop.MainWindow = VerticalPipsAppearanceFixture.Create(Program.HorizontalPipsParityFixture);
            else if (Program.PivotEmailParityFixture)
                desktop.MainWindow = PivotAppearanceFixture.Create();
            else if (Program.ThemeShadowParityFixture)
                desktop.MainWindow = ThemeShadowAppearanceFixture.Create();
            else if (Program.VariableWrapGridParityFixture)
                desktop.MainWindow = VariableWrapGridAppearanceFixture.Create();
            else if (Program.PersonPictureParityFixture)
                desktop.MainWindow = PersonPictureAppearanceFixture.Create();
            else if (Program.AnnotatedScrollParityFixture)
                desktop.MainWindow = AnnotatedScrollAppearanceFixture.Create();
            else if (Program.ParallaxParityFixture)
                desktop.MainWindow = ParallaxAppearanceFixture.Create();
            else if (Program.PagerControlParityFixture)
                desktop.MainWindow = PagerControlAppearanceFixture.Create();
            else if (Program.SwitchCaseParityFixture)
                desktop.MainWindow = SwitchCaseAppearanceFixture.Create();
            else if (Program.RadioGroupParityFixture)
                desktop.MainWindow = RadioGroupAppearanceFixture.Create();
            else if (Program.ToggleSplitParityFixture)
                desktop.MainWindow = ToggleSplitAppearanceFixture.Create();
            else if (Program.SwipeSurfaceParityFixture)
                desktop.MainWindow = SwipeSurfaceAppearanceFixture.Create(Program.SwipeOutsideReplayFixture, Program.SwipeCrossReplayFixture);
            else if (Program.TeachingTipParityFixture)
                desktop.MainWindow = TeachingTipAppearanceFixture.Create();
            else if (Program.MenuFlyoutParityFixture)
                desktop.MainWindow = MenuFlyoutAppearanceFixture.Create();
            else if (Program.FlipViewParityFixture)
                desktop.MainWindow = FlipViewAppearanceFixture.Create(Program.VerticalFlipViewParityFixture, Program.VerticalFlipViewReplayFixture, Program.VerticalFlipViewNeighborFixture);
            else if (Program.ComboParityFixture)
                desktop.MainWindow = ComboAppearanceFixture.Create(Program.EditableComboParityFixture, Program.DarkComboParityFixture, Program.OverlayComboParityFixture, Program.ComboChevronReplayFixture, Program.EditableComboKeyboardParityFixture);
            else
                desktop.MainWindow = BuildWindow();
        }
        base.OnFrameworkInitializationCompleted();
    }

    private sealed class GridEntry(string name, bool active)
    {
        public string Name { get; set; } = name;
        public bool Active { get; set; } = active;
    }

    private Window BuildWindow()
    {
        var libraryPages = new List<AwAGalleryPage>();
        void AddPage(string category, string title, string description, params Control[] examples)
        {
            var content = new StackPanel { Spacing = 16 };
            foreach (var example in examples)
                content.Children.Add(example);
            var card = new Border { Child = content };
            card.Classes.Add("awa-gallery-card");
            libraryPages.Add(new AwAGalleryPage(title, description, CategoryIcon(category), card, category, VerificationId: title));
        }

        static string CategoryIcon(string category) => category switch
        {
            "基本输入" => "\uE73A", "文本" => "\uE8D2", "日期和时间" => "\uEC92",
            "状态和信息" => "\uE946", "对话框和浮层" => "\uE15F", "集合" => "\uE902",
            "导航" => "\uE700", "菜单和工具栏" => "\uE74E", "滚动" => "\uE174",
            "布局" => "\uE8A1", "媒体" => "\uEA69", _ => "\uE71D",
        };

        var buttonStatus = new TextBlock { Text = "选择一个按钮。" };
        var standard = new AwA.FluentUI.Avalonia.Button("标准按钮", (_, _) => buttonStatus.Text = "已点击标准按钮。");
        var accent = new AwA.FluentUI.Avalonia.Button("强调按钮", (_, _) => buttonStatus.Text = "已点击强调按钮。") { IsAccent = true };
        var disabled = new AwA.FluentUI.Avalonia.Button("禁用按钮") { IsEnabled = false };
        AddPage("基本输入", "Button", "比较标准、强调和禁用按钮。",
            new WrapPanel { ItemSpacing = 8, LineSpacing = 8, Children = { standard, accent, disabled } }, buttonStatus);
        var repeatButtonSample = new AwA.FluentUI.Avalonia.RepeatButton { Content = "Click and hold" };
        var repeatCount = 0;
        var repeatCounter = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        repeatButtonSample.Click += (_, _) => repeatCounter.Text = $"Number of clicks: {++repeatCount}";
        var repeatPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children = { repeatButtonSample, repeatCounter },
        };
        AddPage("基本输入", "RepeatButton", "按住持续触发，松开停止，默认等待与重复间隔均为 250 毫秒。", repeatPanel);

        var toggleSwitch = new ToggleSwitch("Wi-Fi") { OffContent = "关闭", OnContent = "开启" };
        AddPage("基本输入", "ToggleSwitch", "用指针或键盘操作 AwA 滑块，体验滑动、悬停和按压状态。", toggleSwitch);

        var checkbox = new AwA.FluentUI.Avalonia.CheckBox("Optional setting", true) { IsThreeState = true };
        var first = new AwA.FluentUI.Avalonia.RadioButton("First", "gallery-example", true);
        var second = new AwA.FluentUI.Avalonia.RadioButton("Second", "gallery-example");
        AddPage("基本输入", "CheckBox", "体验三态复选和未确定状态。", checkbox);
        AddPage("文本", "TextBox", "输入或编辑单行文本。", new EditorField
        {
            Header = "文本", Content = new AwA.FluentUI.Avalonia.TextBox { MinWidth = 180 },
        });
        AddPage("文本", "PasswordBox", "使用可遮蔽输入的文本框。请勿输入真实密码。", new EditorField
        {
            Header = "密码", Content = new PasswordBox { MinWidth = 180 },
        });
        AddPage("基本输入", "NumberBox", "支持数字、表达式与内置增减按钮。", new EditorField
        {
            Header = "数字", Content = new NumberBox { DefaultValue = 8, AcceptsExpression = true, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline },
        });
        AddPage("基本输入", "RadioButton", "在同一组中切换互斥选项。",
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { first, second } });
        var bar = new AwA.FluentUI.Avalonia.InfoBar("Native Avalonia InfoBar", "Try changing severity, closing, and reopening the banner.") { IsOpen = true };
        var reopen = new global::Avalonia.Controls.Button { Content = "Reopen and change severity" };
        reopen.Click += (_, _) =>
        {
            bar.Severity = (AwA.FluentUI.Avalonia.InfoBarSeverity)(((int)bar.Severity + 1) % 4);
            bar.Open();
        };
        AddPage("状态和信息", "InfoBar", "关闭提示条、改变严重程度并重新打开。", reopen, bar);
        AddPage("状态和信息", "ProgressBar", "查看确定进度。",
            new AwA.FluentUI.Avalonia.ProgressBar { Minimum = 0, Maximum = 100, Value = 60 });
        AddPage("状态和信息", "ProgressRing", "查看不确定进度。",
            new AwA.FluentUI.Avalonia.ProgressRing { Diameter = 36, IsIndeterminate = true });
        var panelStatus = new TextBlock { Text = "Layout action count: 0" };
        var count = 0;
        var panelAction = new AwA.FluentUI.Avalonia.Button("History",
            (_, _) => panelStatus.Text = $"Layout action count: {++count}");
        var panel = new InfoBarPanel
        {
            Title = "Sync completed", Message = "Uploaded three files", ActionButton = panelAction,
            MaxWidth = 510, HorizontalAlignment = HorizontalAlignment.Left,
        };
        var switchLayout = new AwA.FluentUI.Avalonia.Button("Toggle panel layout", (_, _) => panel.Vertical = !panel.Vertical);
        AddPage("\u72b6\u6001\u4e0e\u4fe1\u606f", "InfoBarPanel",
            "\u6a2a\u7eb5\u5e03\u5c40\u4e4b\u95f4\u5207\u6362\uff0c\u52a8\u4f5c\u6309\u94ae\u4fdd\u7559\u539f\u72b6\u6001\u3002",
            switchLayout, panel, panelStatus);
        var tabs = new TabView(
            new TabViewItem { Header = "First", Content = "First tab body" },
            new TabViewItem { Header = "Second", Content = "Second tab body" }) { SelectedIndex = 0, MinHeight = 104 };
        tabs.AddTabButtonClick += (_, _) => tabs.AddTab(new TabViewItem { Header = "New tab", Content = "New tab body" });
        AddPage("导航", "TabView", "选择、添加或关闭独立标签页。", tabs);
        AddPage("日期和时间", "DatePicker", "从日期选项中选择一天。",
            new EditorField { Header = "日期", Content = new AwA.FluentUI.Avalonia.DatePicker() });
        AddPage("日期和时间", "TimePicker", "选择小时和分钟。",
            new EditorField { Header = "时间", Content = new AwA.FluentUI.Avalonia.TimePicker { MinuteIncrement = 15 } });
        var alert = new AwA.FluentUI.Avalonia.Button("Open modal example");
        alert.Click += async (_, _) =>
        {
            var owner = TopLevel.GetTopLevel(alert) as Window;
            if (owner is null) return;
            var dialog = new AwA.FluentUI.Avalonia.ContentDialog
            {
                Title = "Native modal example",
                Content = "This dialog belongs to this Gallery window.",
                PrimaryButtonText = "OK",
                CloseButtonText = "Cancel",
                DefaultButton = AwA.FluentUI.Avalonia.ContentDialogButton.Primary,
            };
            await dialog.ShowDialogAsync(owner);
        };
        AddPage("对话框和浮层", "ContentDialog", "在当前窗口打开所属的模态对话框。", alert);
        AddPage("对话框和浮层", "TeachingTip", "在控件旁打开带关闭按钮的提示。", new AwA.FluentUI.Avalonia.Button("Open teaching tip")
        {
            Flyout = new TeachingTip
            {
                Title = "Anchored hint",
                Subtitle = "The popup follows this Avalonia control.",
                Content = "Try Escape or the close button.",
                CloseButtonContent = "Close",
            },
        });
        AddPage("文本", "AutoSuggestBox", "输入名称并从建议中选择颜色。", new EditorField
        {
            Header = "颜色", Content = new AutoSuggestBox { ItemsSource = new[] { "Blue", "Green", "Red" }, MinWidth = 180 },
        });
        AddPage("基本输入", "Slider", "拖动滑块改变范围内的值。",
            new AwA.FluentUI.Avalonia.Slider { Value = 42, Minimum = 0, Maximum = 100 });
        AddPage("集合", "ListView", "浏览和选择列表条目。",
            new AwA.FluentUI.Avalonia.ListView(new[] { "Line one", "Line two", "Line three" }) { SelectedIndex = 1, Height = 94 });
        var group = new AwA.FluentUI.Avalonia.TreeViewItem("Controls") { IsExpanded = true };
        group.Items.Add(new AwA.FluentUI.Avalonia.TreeViewItem("Input"));
        group.Items.Add(new AwA.FluentUI.Avalonia.TreeViewItem("Feedback"));
        var tree = new AwA.FluentUI.Avalonia.TreeView { MaxHeight = 130 };
        tree.Items.Add(group);
        AddPage("集合", "TreeView", "展开分组并选择原始树节点。", tree);
        AddPage("状态和信息", "InfoBadge", "在控件旁显示计数徽标。", new InfoBadgeHost
        {
            Content = new AwA.FluentUI.Avalonia.Button("Notifications") { HorizontalAlignment = HorizontalAlignment.Left },
            Badge = new InfoBadge { Value = 3 },
            HorizontalAlignment = HorizontalAlignment.Left,
        });
        var items = new[] { new GridEntry("Inbox", true), new GridEntry("Archive", false) };
        var grid = new AwA.FluentUI.Avalonia.DataGrid(items,
            DataGridColumns.Text("Name", new global::Avalonia.Data.Binding(nameof(GridEntry.Name))),
            DataGridColumns.CheckBox("Active", new global::Avalonia.Data.Binding(nameof(GridEntry.Active)))) { Height = 130 };
        AddPage("集合", "DataGrid", "编辑真实的数据行和复选列。", grid);
        AddPage("基本输入", "ColorPicker", "选择颜色和不透明度。",
            new EditorField { Header = "颜色", Content = new AwA.FluentUI.Avalonia.ColorPicker() });
        AddPage("布局", "Expander", "展开和折叠原生内容区域。",
            new Expander { Header = "展开示例", Content = "单击标题可展开或折叠内容。" });
        var headerOption = new AwA.FluentUI.Avalonia.CheckBox("\u542f\u7528\u901a\u77e5", true);
        global::Avalonia.Automation.AutomationProperties.SetName(headerOption, "ExpanderBase header option");
        var notificationExpander = new ExpanderBase
        {
            Header = "\u901a\u77e5", Description = "\u9009\u62e9\u63a5\u6536\u65b9\u5f0f",
            HeaderControls = headerOption, DefaultIsExpanded = true,
            Content = new AwA.FluentUI.Avalonia.CheckBox("\u6536\u5230\u6d88\u606f\u65f6\u63d0\u793a"),
        };
        global::Avalonia.Automation.AutomationProperties.SetName(notificationExpander, "ExpanderBase notifications");
        AddPage("\u5e03\u5c40", "ExpanderBase", "\u72ec\u7acb\u9875\u7709\u9009\u9879\u4e0d\u6539\u53d8\u5c55\u5f00\u72b6\u6001\u3002",
            notificationExpander);
        var commandMessage = new TextBlock { Text = "Choose a command" };
        var refresh = new AppBarButton("Refresh");
        refresh.Click += (_, _) => commandMessage.Text = "Refreshed";
        var pin = new AppBarToggleButton("Pin");
        pin.Click += (_, _) => commandMessage.Text = pin.IsChecked ? "Pinned" : "Unpinned";
        var toolbar = new CommandBar(refresh) { Content = commandMessage, Margin = new Thickness(0, 8) };
        toolbar.SecondaryCommands.Add(pin);
        toolbar.SecondaryCommands.Add(new AppBarButton("Unavailable") { IsEnabled = false });
        AddPage("菜单和工具栏", "CommandBar", "运行主要命令，或打开溢出菜单。", toolbar);
        AddPage("导航", "NavigationView", "切换分栏的导航选中项和内容。", new AwA.FluentUI.Avalonia.NavigationView(
            new NavigationViewItem("Overview", "O", new TextBlock { Text = "Overview page", Margin = new Thickness(12) }),
            new NavigationViewItem("Details", "D", new TextBlock { Text = "Details page", Margin = new Thickness(12) }))
            { IsPaneOpen = true, Height = 168 });
        var longList = new ItemsRepeater(Enumerable.Range(1, 1000)
            .Select(i => $"Replicating retained item {i}").ToArray());
        var recycler = longList.WithScrolling();
        recycler.Height = 132;
        AddPage("集合", "ItemsRepeater", "滚动浏览一千个虚拟化条目。", recycler);
        var menuStatus = new TextBlock { Text = "Native menu idle" };
        var toggleMenu = new ToggleMenuFlyoutItem("Show labels");
        var openMenu = new MenuFlyoutItem("Open demo");
        openMenu.Click += (_, _) => menuStatus.Text = "Native menu invoked";
        AddPage("菜单和工具栏", "MenuBar", "打开菜单、执行命令并切换选项。",
            new MenuBar(new MenuBarItem("_File", openMenu), new MenuBarItem("_View", toggleMenu)), menuStatus);
        var flyoutStatus = new TextBlock { Text = "MenuFlyout choice: none" };
        MenuFlyoutItem FlyoutChoice(string label)
        {
            var item = new MenuFlyoutItem(label);
            item.Click += (_, _) => flyoutStatus.Text = $"MenuFlyout choice: {label}";
            return item;
        }
        var quickActions = new AwA.FluentUI.Avalonia.DropDownButton("Email")
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            Flyout = MenuSurfaces.CreateFlyout(FlyoutChoice("Send"), FlyoutChoice("Reply"), FlyoutChoice("Reply All")),
        };
        var compactMenu = new ToggleMenuFlyoutItem("Compact rows");
        compactMenu.Click += (_, _) => flyoutStatus.Text = $"Compact rows: {(compactMenu.IsChecked ? "on" : "off")}";
        var extraActions = new AwA.FluentUI.Avalonia.Button("More email actions")
        {
            Flyout = MenuSurfaces.CreateFlyout(compactMenu, new MenuFlyoutSeparator(),
                new MenuFlyoutSubItem("Forward", FlyoutChoice("Send as attachment"), FlyoutChoice("Copy message"))),
        };
        AddPage("\u83dc\u5355\u4e0e\u5de5\u5177\u680f", "MenuFlyout", "\u6253\u5f00\u5feb\u6377\u547d\u4ee4\u3001\u5207\u6362\u9009\u9879\u6216\u5c55\u5f00\u5b50\u83dc\u5355\u3002",
            quickActions, extraActions, flyoutStatus);
        var refreshStatus = new TextBlock { Text = "Refresh completed: 0" };
        var refreshItems = new System.Collections.ObjectModel.ObservableCollection<string>(
            Enumerable.Range(1, 10).Select(n => $"Refresh row {n}"));
        var refreshContainer = new AwA.FluentUI.Avalonia.RefreshContainer
        {
            Threshold = 72, Height = 192,
            Content = new global::Avalonia.Controls.ScrollViewer
            {
                Content = new ItemsControl { ItemsSource = refreshItems },
            },
        };
        int refreshed = 0;
        refreshContainer.RefreshRequested = async ct =>
        {
            refreshStatus.Text = "Refresh busy";
            await Task.Delay(850, ct);
            refreshItems.Insert(0, $"Loaded revision {++refreshed}");
            refreshStatus.Text = $"Refresh completed: {refreshed}";
        };
        var refreshTrigger = new AwA.FluentUI.Avalonia.Button("Request refresh",
            async (_, _) => await refreshContainer.RequestRefreshAsync());
        var twoRequests = new AwA.FluentUI.Avalonia.Button("Request refresh twice", async (_, _) =>
        {
            var firstRefresh = refreshContainer.RequestRefreshAsync();
            await refreshContainer.RequestRefreshAsync();
            await firstRefresh;
        });
        AddPage("\u96c6\u5408", "RefreshContainer", "\u4e0b\u62c9\u3001\u6309 F5 \u6216\u70b9\u6309\u94ae\u5237\u65b0\u6eda\u52a8\u5217\u8868\u3002",
            refreshTrigger, twoRequests, refreshContainer, refreshStatus);
        var scrollStatus = new TextBlock { Text = "Standalone scroll value: 20" };
        var showcaseBar = new AwA.FluentUI.Avalonia.ScrollBar
        {
            Minimum = 0, Maximum = 100, Value = 20, SmallChange = 1, LargeChange = 12,
            ViewportSize = 35, Orientation = Orientation.Horizontal,
            Width = 322, HorizontalAlignment = HorizontalAlignment.Left,
        };
        global::Avalonia.Automation.AutomationProperties.SetName(showcaseBar, "Standalone scroll bar");
        showcaseBar.ValueChanged += (_, _) => scrollStatus.Text = $"Standalone scroll value: {showcaseBar.Value:0}";
        AddPage("\u5e03\u5c40", "ScrollBar", "\u4f7f\u7528\u539f\u751f\u6eda\u52a8\u624b\u67c4\u3001\u6eda\u8f6e\u6216\u952e\u76d8\u6539\u53d8\u8303\u56f4\u3002",
            showcaseBar, scrollStatus);
        var largeLayout = new Border { Width = 560, Height = 320, Child = new TextBlock { Text = "Try Ctrl+wheel to zoom" } };
        var scrollDemo = new AwA.FluentUI.Avalonia.Layout.ScrollView(new AwA.FluentUI.Avalonia.Layout.ScrollZoomPresenter(largeLayout))
        {
            Height = 120, MaxWidth = 340, ZoomMode = true,
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        };
        AddPage("滚动", "ScrollView", "滚动内容并使用 Ctrl+滚轮缩放。", scrollDemo);
        var crumbStatus = new TextBlock { Text = "Choose a parent path item" };
        var crumbs = new BreadcrumbBar(new BreadcrumbBarItem("Gallery"), new BreadcrumbBarItem("Examples"),
            new BreadcrumbBarItem("Collections"), new BreadcrumbBarItem("Current"))
            { MaxVisibleItems = 3, TruncateOnItemClick = true };
        crumbs.ItemClicked += (_, args) => crumbStatus.Text = $"Path position {args.Index + 1}";
        AddPage("导航", "BreadcrumbBar", "沿路径层级导航，或打开隐藏路径菜单。", crumbs, crumbStatus);
        var pageStatus = new TextBlock { Text = "Page 1 of 12" };
        var pagePips = new PipsPager(12)
        {
            WrapMode = true,
            PreviousButtonVisibility = PagerButtonVisibility.Visible,
            NextButtonVisibility = PagerButtonVisibility.Visible,
        };
        pagePips.SelectedIndexChanged += (_, args) => pageStatus.Text = $"Page {args.SelectedPageIndex + 1} of 12";
        AddPage("导航", "PipsPager", "使用圆点和翻页按钮选择页面。", pageStatus, pagePips);
        AddPage("基本输入", "RatingControl", "使用键盘或鼠标设置评分。",
            new RatingControl { Caption = "为此示例评分", PlaceholderValue = 3.5 });
        var tooltip = ToolTipService.SetToolTip(new AwA.FluentUI.Avalonia.Button("Hover for tooltip"),
            "Native, anchored tooltip", PlacementMode.Top, 350);
        AddPage("对话框和浮层", "ToolTip", "将指针停在按钮上查看提示。", tooltip);
        AddPage("导航", "Pivot", "切换 Retained 标签与内容。", new Pivot(new PivotItem("General", "First pivot page"),
            new PivotItem("Advanced", "Second pivot page")) { Title = "Native pivot", Height = 134 });
        var carousel = new FlipView(new[] { "First slide", "Second slide", "Third slide" },
            new global::Avalonia.Controls.Templates.FuncDataTemplate<string>((item, _) =>
                new TextBlock { Text = item, FontSize = 23, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }))
            { Height = 110, IsLooping = true, ShowIndicators = true };
        AddPage("集合", "FlipView", "使用导航按钮在轮播幻灯片之间切换。", carousel);
        var zoomFilter = new AwA.FluentUI.Avalonia.TextBox { PlaceholderText = "\u7b5b\u9009\u57ce\u5e02" };
        global::Avalonia.Automation.AutomationProperties.SetName(zoomFilter, "SemanticZoom retained filter");
        var semantic = new SemanticZoom
        {
            Height = 210,
            ZoomedInView = new StackPanel
            {
                Spacing = 8, Children =
                {
                    new TextBlock { Text = "Detailed place list" }, zoomFilter,
                    new GridView(new[] { "\u676d\u5dde", "\u5357\u4eac", "\u4e0a\u6d77" })
                        { Columns = 2, Height = 104 },
                },
            },
            ZoomedOutView = new StackPanel
            {
                Spacing = 8, Children =
                {
                    new TextBlock { Text = "Place groups" },
                    new AwA.FluentUI.Avalonia.ListView(new[] { "\u6d59\u6c5f", "\u6c5f\u82cf", "\u4e0a\u6d77" })
                        { Height = 128 },
                },
            },
        };
        AddPage("\u96c6\u5408", "SemanticZoom", "\u5728\u8be6\u60c5\u548c\u7ec4\u6982\u89c8\u4e4b\u95f4\u5207\u6362\uff0c\u4fdd\u7559\u4e24\u8fb9\u7684\u539f\u63a7\u4ef6\u72b6\u6001\u3002",
            semantic);
        var swipeStatus = new TextBlock { Text = "Swipe archives: 0" };
        int swipeCount = 0;
        var swipe = new SwipeControl
        {
            Width = 360, Height = 108, HorizontalAlignment = HorizontalAlignment.Left,
            Content = new AwA.FluentUI.Avalonia.Button("Open card"),
            LeftItems = new SwipeItems(SwipeMode.Reveal,
                new SwipeItem("Archive", () => swipeStatus.Text = $"Swipe archives: {++swipeCount}") { IconSource = "\uE7B8" }),
            RightItems = new SwipeItems(SwipeMode.Execute,
                new SwipeItem("Flag", () => swipeStatus.Text = "Swipe flagged")),
        };
        var openSwipe = new AwA.FluentUI.Avalonia.Button("Open leading tray", (_, _) => swipe.Open(SwipeSide.Left));
        AddPage("\u96c6\u5408", "SwipeControl", "\u6ed1\u52a8\u663e\u793a\u64cd\u4f5c\u6216\u6267\u884c\u547d\u4ee4\uff0c\u5185\u90e8\u6309\u94ae\u4f9d\u7136\u72ec\u7acb\u3002",
            openSwipe, swipe, swipeStatus);
        var itemStatus = new TextBlock { Text = "Item selection: off" };
        var itemOperations = new TextBlock { Text = "Item tools invoked: 0" };
        int itemCount = 0;
        var item = new ItemContainer
        {
            ShowSelectionCheckBox = true, CanUserSelect = true,
            IsSelectedChanged = selected => itemStatus.Text = selected ? "Item selection: on" : "Item selection: off",
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 16,
                Children =
                {
                    new TextBlock { Text = "Owned item" },
                    new AwA.FluentUI.Avalonia.Button("Item tools", (_, _) => itemOperations.Text = $"Item tools invoked: {++itemCount}"),
                },
            },
        };
        global::Avalonia.Automation.AutomationProperties.SetName(item, "Selectable item sample");
        AddPage("\u96c6\u5408", "ItemContainer", "\u884c\u53ef\u9009\u4e2d\uff1b\u5185\u90e8\u52a8\u4f5c\u72ec\u7acb\u64cd\u4f5c\u3002",
            item, itemStatus, itemOperations);
        var gridShowcase = new GridView(new[] { "One", "Two", "Three", "Four", "Five", "Six" })
        {
            Columns = 3, MinItemWidth = 95, ItemHeight = 48, Height = 112, SelectedIndex = 1,
        };
        AddPage("集合", "GridView", "在网格中选择一个项目。", gridShowcase);
        var splitStatus = new TextBlock { Text = "Choose Pin or open its menu" };
        var splitOptions = new MenuFlyoutItem("Show options");
        splitOptions.Click += (_, _) => splitStatus.Text = "Split menu invoked";
        var toggleSplit = new ToggleSplitButton("Pin", MenuSurfaces.CreateFlyout(splitOptions));
        toggleSplit.Click += (_, _) => splitStatus.Text = toggleSplit.IsChecked ? "Pinned" : "Unpinned";
        AddPage("基本输入", "ToggleSplitButton", "切换主按钮状态，或打开下拉选项。", toggleSplit, splitStatus);
        if (OperatingSystem.IsWindows())
            AddPage("媒体", "MediaPlayerElement", "打开本地视频，播放、暂停并调整播放位置。", new WindowsVideoGalleryPane());
        var greenPicker = new AwA.FluentUI.Avalonia.ComboBox(new[] { "Blue", "Green", "Red", "Yellow" })
        {
            SelectedIndex = 1, Width = 200, PlaceholderText = "Pick a color",
        };
        var greenField = greenPicker.WithHeader("Colors");
        greenField.HorizontalAlignment = HorizontalAlignment.Left;
        var editablePicker = new AwA.FluentUI.Avalonia.ComboBox(new[] { "8", "9", "10", "11", "12", "14", "16", "18", "20", "24", "28", "36", "48", "72" })
        {
            SelectedIndex = 2, Width = 200, IsEditable = true,
        };
        var editableField = editablePicker.WithHeader("Font Size");
        editableField.HorizontalAlignment = HorizontalAlignment.Left;
        var combos = new StackPanel { Spacing = 24, Children = { greenField, editableField } };
        libraryPages.Insert(0, new AwAGalleryPage("ComboBox", "从列表选择颜色，并在可编辑下拉框中设置字号。", "\uE73A", combos, "基本输入", VerificationId: "ComboBox"));
        return new FluentWindow
        {
            Title = Program.ShellParityFixture ? "AwA Avalonia Gallery Shell Acceptance" : "AwA.FluentUI Avalonia Gallery",
            ShowActivated = !Program.ShellParityFixture, Width = 1080, Height = 710, MinWidth = 440, MinHeight = 400,
            Content = AwAGalleryShell.Wrap(libraryPages, theme => RequestedThemeVariant = theme)
        };
    }
}
