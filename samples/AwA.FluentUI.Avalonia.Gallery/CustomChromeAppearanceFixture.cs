using System;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Chrome;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using NativeButton = global::Avalonia.Controls.Button;
using NativeTextBox = global::Avalonia.Controls.TextBox;
using NativeToggleButton = global::Avalonia.Controls.Primitives.ToggleButton;

namespace AwA.FluentUI.Avalonia.Gallery;

/// <summary>
/// Experimental Windows 11 acceptance fixture. It deliberately leaves the default Gallery window
/// alone, and relies only on Avalonia's decoration theme, real window roles and native frame.
/// </summary>
internal static class CustomChromeAppearanceFixture
{
    internal const string Switch = "--parity-awa-custom-chrome";
    internal const string Title = "AwA Avalonia Custom Chrome Acceptance";
    internal static bool IsSupported => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000);
    private const double CaptionHeight = 48;
    private const double CaptionWidth = 46;

    private static readonly IBrush Layer = Brush("#F3F3F3");
    private static readonly IBrush Surface = Brush("#F9F9F9");
    private static readonly IBrush Ink = Brush("#1B1B1B");
    private static readonly IBrush Muted = Brush("#616161");
    private static readonly IBrush Outline = Brush("#E5E5E5");
    private static readonly IBrush Accent = Brush("#0067C0");
    private static readonly IBrush Hover = Brush("#0A000000");
    private static readonly IBrush Press = Brush("#06000000");
    private static readonly IBrush CloseHover = Brush("#C42B1C");
    private static readonly IBrush ClosePress = Brush("#A5261A");

    internal static Window Create()
    {
        if (!IsSupported)
            throw new PlatformNotSupportedException("The custom chrome acceptance fixture requires Windows 11.");

        var window = new Window
        {
            Title = Title,
            ShowActivated = false,
            Width = 880, Height = 620, MinWidth = 440, MinHeight = 400,
            WindowDecorations = WindowDecorations.Full,
            ExtendClientAreaToDecorationsHint = true,
            ExtendClientAreaTitleBarHeightHint = CaptionHeight,
            RequestedThemeVariant = ThemeVariant.Light,
            Background = Layer,
            CanResize = true, CanMinimize = true, CanMaximize = true,
        };

        var mode = Text("", 14);
        AutomationProperties.SetAutomationId(mode, "FixtureChromeMode");
        var status = Text("在标题栏输入并按 Enter，验证输入区域没有被当作拖动区。", 14);
        AutomationProperties.SetAutomationId(status, "FixtureTitleSearchStatus");
        var pane = new Border
        {
            Background = Layer,
            Width = 155,
            Padding = new Thickness(16),
            Child = Text("导航窗格", 15),
        };
        DockPanel.SetDock(pane, Dock.Left);
        var content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 12,
            Children =
            {
                Text("AwA.FluentUI Gallery", 28, FontWeight.SemiBold),
                Text("Windows 11 自绘标题栏 · 实验验收窗口", 15),
                mode,
                status,
            },
        };
        var panel = new Border
        {
            Background = Surface,
            BorderBrush = Outline,
            BorderThickness = new Thickness(1, 1, 0, 0),
            CornerRadius = new CornerRadius(8, 0, 0, 0),
            Child = content,
        };
        var body = new DockPanel { Children = { pane, panel } };
        body.Bind(Layoutable.MarginProperty, new Binding(nameof(Window.WindowDecorationMargin)) { Source = window });
        window.Content = body;

        var theme = new ControlTheme(typeof(WindowDrawnDecorations));
        theme.Setters.Add(new Setter(WindowDrawnDecorations.DefaultTitleBarHeightProperty, CaptionHeight));
        theme.Setters.Add(new Setter(WindowDrawnDecorations.DefaultFrameThicknessProperty, new Thickness(0)));
        theme.Setters.Add(new Setter(WindowDrawnDecorations.DefaultShadowThicknessProperty, new Thickness(0)));
        theme.Setters.Add(new Setter(WindowDrawnDecorations.TemplateProperty, new ChromeTemplate(window, pane, status)));
        window.WindowDecorationsTheme = theme;

        void UpdateMode()
        {
            mode.Text = window.IsExtendedIntoWindowDecorations
                ? "自绘标题栏已启用。可测试悬停分区、双击标题、窗口边角与系统菜单。"
                : "自绘标题栏未启用；当前为原生边框后备，不能用于确认自绘验收通过。";
        }
        window.Opened += (_, _) => UpdateMode();
        window.PropertyChanged += (_, args) =>
        {
            if (args.Property == Window.IsExtendedIntoWindowDecorationsProperty)
                UpdateMode();
        };
        UpdateMode();
        return window;
    }

    private sealed class ChromeTemplate(Window owner, Control sidebar, TextBlock status) : IWindowDrawnDecorationsTemplate
    {
        public TemplateResult<WindowDrawnDecorationsContent> Build()
        {
            var scope = new NameScope();
            var titlebar = new Grid
            {
                Name = "PART_TitleBar",
                Height = CaptionHeight,
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                Background = Layer,
            };
            scope.Register(titlebar.Name, titlebar);
            WindowDecorationProperties.SetElementRole(titlebar, WindowDecorationsElementRole.TitleBar);

            var paneToggle = new NativeToggleButton
            {
                Width = 40, Height = 36, Margin = new Thickness(4, 0),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Content = Glyph("\uE700"), IsChecked = sidebar.IsVisible,
            };
            AutomationProperties.SetName(paneToggle, "Toggle navigation pane");
            AutomationProperties.SetAutomationId(paneToggle, "FixturePaneToggle");
            ToolTip.SetTip(paneToggle, "切换导航窗格");
            WindowDecorationProperties.SetElementRole(paneToggle, WindowDecorationsElementRole.User);
            paneToggle.Click += (_, _) => sidebar.IsVisible = paneToggle.IsChecked == true;
            var app = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { paneToggle, Text("AwA.FluentUI Gallery", 13, FontWeight.SemiBold) },
            };
            titlebar.Children.Add(app);

            var lane = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("24,*,24"),
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(lane, 1);
            var search = new NativeTextBox
            {
                PlaceholderText = "搜索控件和示例",
                Height = 32, MinWidth = 0, MaxWidth = 360,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Center,
            };
            AutomationProperties.SetName(search, "Search controls and samples");
            AutomationProperties.SetAutomationId(search, "FixtureTitleSearch");
            WindowDecorationProperties.SetElementRole(search, WindowDecorationsElementRole.User);
            search.KeyDown += (_, args) =>
            {
                if (!args.Handled && args.Key == Key.Enter)
                {
                    status.Text = string.IsNullOrWhiteSpace(search.Text)
                        ? "标题栏搜索：未输入文字。"
                        : $"标题栏搜索：{search.Text}";
                    args.Handled = true;
                }
            };
            Grid.SetColumn(search, 1);
            lane.Children.Add(search);
            titlebar.Children.Add(lane);

            var min = Caption("PART_MinimizeButton", "\uE921", WindowDecorationsElementRole.MinimizeButton, scope);
            var max = Caption("PART_MaximizeButton", "\uE922", WindowDecorationsElementRole.MaximizeButton, scope);
            var close = Caption("PART_CloseButton", "\uE8BB", WindowDecorationsElementRole.CloseButton, scope, isClose: true);
            var captions = new StackPanel { Orientation = Orientation.Horizontal, Children = { min, max, close } };
            Grid.SetColumn(captions, 2);
            titlebar.Children.Add(captions);

            void SyncCaptionState()
            {
                var maximized = owner.WindowState == WindowState.Maximized;
                max.Icon.Text = maximized ? "\uE923" : "\uE922";
                max.IsEnabled = owner.CanMaximize;
                min.IsEnabled = owner.CanMinimize;
                AutomationProperties.SetName(max, maximized ? "Restore" : "Maximize");
                ToolTip.SetTip(max, maximized ? "还原" : "最大化");
            }
            void OwnerChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
            {
                if (args.Property == Window.WindowStateProperty || args.Property == Window.CanMaximizeProperty
                    || args.Property == Window.CanMinimizeProperty)
                    SyncCaptionState();
            }
            titlebar.AttachedToVisualTree += (_, _) =>
            {
                owner.PropertyChanged += OwnerChanged;
                SyncCaptionState();
            };
            titlebar.DetachedFromVisualTree += (_, _) => owner.PropertyChanged -= OwnerChanged;

            // WindowDrawnDecorations consumes the registered PART_* buttons and owns their Click
            // commands. The roles separately drive real OS hit testing; do not duplicate either path.
            scope.Complete();
            return new TemplateResult<WindowDrawnDecorationsContent>(new WindowDrawnDecorationsContent { Overlay = titlebar }, scope);
        }

        object? ITemplate.Build() => Build();
    }

    private static CaptionButton Caption(string name, string glyph, WindowDecorationsElementRole role,
        INameScope scope, bool isClose = false)
    {
        var button = new CaptionButton(glyph, isClose)
        {
            Name = name, Width = CaptionWidth, Height = CaptionHeight,
            Padding = new Thickness(0), Margin = new Thickness(0), CornerRadius = new CornerRadius(0),
            BorderThickness = new Thickness(1),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        WindowDecorationProperties.SetElementRole(button, role);
        scope.Register(name, button);
        if (name == "PART_MinimizeButton")
            ToolTip.SetTip(button, "最小化");
        else if (isClose)
            ToolTip.SetTip(button, "关闭");
        return button;
    }

    private sealed class CaptionButton : NativeButton
    {
        private static readonly ControlTheme PaintTheme = CreatePaintTheme();
        private readonly bool _isClose;
        private bool _ready;
        internal TextBlock Icon { get; }

        internal CaptionButton(string glyph, bool isClose)
        {
            _isClose = isClose;
            Theme = PaintTheme;
            Icon = Glyph(glyph);
            Icon.Bind(TextBlock.ForegroundProperty, new Binding(nameof(Foreground)) { Source = this });
            Content = Icon;
            _ready = true;
            Repaint();
        }

        private void Repaint()
        {
            Background = !IsEffectivelyEnabled ? Brushes.Transparent
                : IsPressed ? (_isClose ? ClosePress : Press)
                : IsPointerOver ? (_isClose ? CloseHover : Hover) : Brushes.Transparent;
            Foreground = !IsEffectivelyEnabled ? Muted
                : _isClose && (IsPointerOver || IsPressed) ? Brushes.White : Ink;
            BorderBrush = IsFocused ? Accent : Brushes.Transparent;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (_ready && (change.Property == IsPointerOverProperty || change.Property == IsPressedProperty
                || change.Property == IsEffectivelyEnabledProperty || change.Property == IsFocusedProperty))
                Repaint();
        }

        private static ControlTheme CreatePaintTheme()
        {
            var theme = new ControlTheme(typeof(NativeButton));
            theme.Setters.Add(new Setter(TemplateProperty, new FuncControlTemplate<NativeButton>((_, scope) =>
            {
                var presenter = new ContentPresenter { Name = "PART_ContentPresenter" };
                presenter.Bind(ContentPresenter.ContentProperty, new TemplateBinding(ContentProperty));
                presenter.Bind(ContentPresenter.ForegroundProperty, new TemplateBinding(ForegroundProperty));
                presenter.Bind(ContentPresenter.BackgroundProperty, new TemplateBinding(BackgroundProperty));
                presenter.Bind(ContentPresenter.BorderBrushProperty, new TemplateBinding(BorderBrushProperty));
                presenter.Bind(ContentPresenter.BorderThicknessProperty, new TemplateBinding(BorderThicknessProperty));
                presenter.Bind(ContentPresenter.HorizontalContentAlignmentProperty, new TemplateBinding(HorizontalContentAlignmentProperty));
                presenter.Bind(ContentPresenter.VerticalContentAlignmentProperty, new TemplateBinding(VerticalContentAlignmentProperty));
                scope.Register(presenter.Name, presenter);
                return presenter;
            })));
            return theme;
        }
    }

    private static TextBlock Glyph(string value) => new()
    {
        Text = value, FontSize = 10, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
        Foreground = Ink, TextAlignment = TextAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false,
    };

    private static TextBlock Text(string value, double size, FontWeight weight = FontWeight.Normal) => new()
    {
        Text = value, FontSize = size, FontWeight = weight, Foreground = Ink,
        VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap,
    };

    private static IBrush Brush(string value) => new SolidColorBrush(Color.Parse(value));
}
