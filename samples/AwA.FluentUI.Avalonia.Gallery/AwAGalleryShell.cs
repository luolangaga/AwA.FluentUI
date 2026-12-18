using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Gallery.Shared;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Markup.Xaml.MarkupExtensions;
using global::Avalonia.Media;
using global::Avalonia.Media.Imaging;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeComboBox = global::Avalonia.Controls.ComboBox;
using NativeToggleButton = global::Avalonia.Controls.Primitives.ToggleButton;

namespace AwA.FluentUI.Avalonia.Gallery;

internal sealed record AwAGalleryPage(string Title, string Description, string Icon, Control Content,
    string Category = "基本输入", string? VerificationId = null);

/// <summary>The Avalonia sample's branded shell; changing it doesn't change the OS frame or library theme.</summary>
internal sealed class AwAGalleryShell : UserControl
{
    private const string Layer = "AwAGallery.Layer";
    private const string Surface = "AwAGallery.Surface";
    private const string Card = "AwAGallery.Card";
    private const string Line = "AwAGallery.Line";
    private const string Ink = "AwAGallery.Ink";
    private const string Muted = "AwAGallery.Muted";
    private const string HeroFade = "AwAGallery.HeroFade";
    private const string HeroBackground = "AwAGallery.HeroBackground";

    private readonly AwAGalleryPage[] _pages;
    private readonly string[] _categories;
    private readonly Action<ThemeVariant>? _setTheme;
    private readonly NavigationView _navigation;
    private readonly AutoSuggestBox _search;
    private readonly NativeButton _back;
    private readonly ScrollViewer _scroller;
    private readonly ThemeVariantScope _themeScope;
    private ThemeVariant _chosenTheme;
    private readonly Stack<Route> _history = new();
    private readonly Dictionary<Route, NavigationViewItem> _navItems = new();
    private readonly Dictionary<NavigationViewItem, Route> _navRoutes = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<AwAGalleryPage, Control> _details = new(ReferenceEqualityComparer.Instance);
    private readonly List<AwAGalleryPage> _recent = new();
    private readonly HashSet<AwAGalleryPage> _favorites = new(ReferenceEqualityComparer.Instance);
    private readonly Bitmap? _appIcon;
    private const string HeroArtwork = "AwAGallery.HeroArtwork";
    private Route? _current;
    private bool _syncNavigation;
    private bool _syncSearch;
    private bool _showFavorites;

    private AwAGalleryShell(IEnumerable<AwAGalleryPage> pages, Action<ThemeVariant>? setTheme)
    {
        _pages = pages.ToArray();
        _categories = _pages.Select(page => page.Category).Distinct(StringComparer.Ordinal).ToArray();
        _setTheme = setTheme;
        _chosenTheme = Application.Current?.RequestedThemeVariant ?? ThemeVariant.Default;
        _appIcon = LoadArt("AppIcon-192.png");
        var lightArt = LoadArt("TubaHome-hero-light.jpg");
        var darkArt = LoadArt("TubaHome-hero-dark.jpg");
        Resources.ThemeDictionaries[ThemeVariant.Light] = MakePalette(dark: false, artwork: lightArt);
        Resources.ThemeDictionaries[ThemeVariant.Dark] = MakePalette(dark: true, artwork: darkArt);
        Resources.ThemeDictionaries[ThemeVariant.Default] = MakePalette(dark: false, artwork: lightArt);

        _navigation = new NavigationView
        {
            PaneDisplayMode = NavigationViewPaneDisplayMode.Auto,
            CompactModeThresholdWidth = 480,
            ExpandedModeThresholdWidth = 720,
            PaneModeHysteresis = 12,
            OpenPaneLength = 320,
            CompactPaneLength = 48,
            IsPaneToggleButtonVisible = false,
        };
        _navigation.Bind(global::Avalonia.Controls.SplitView.PaneBackgroundProperty, Resource(Layer));
        ConfigureNavigation();

        _search = new AutoSuggestBox
        {
            MinWidth = 0,
            PlaceholderText = "搜索控件和示例",
            ItemsSource = _pages,
            MinimumPrefixLength = 1,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _search.ValueMemberBinding = new global::Avalonia.Data.Binding(nameof(AwAGalleryPage.Title));
        _search.PropertyChanged += (_, change) =>
        {
            if (change.Property == AutoCompleteBox.TextProperty)
                SearchTextChanged();
        };
        _search.QuerySubmitted += (_, args) =>
        {
            if (args.ChosenSuggestion is AwAGalleryPage page)
                Go(new(RouteKind.Detail, page));
            else if (args.QueryText.Trim() is { Length: > 0 } query)
            {
                if (FindPages(query).FirstOrDefault() is { } first)
                    Go(new(RouteKind.Detail, first));
                else
                    Go(new(RouteKind.Search, Query: query));
            }
        };
        AutomationProperties.SetName(_search, "搜索控件和示例");

        _back = ToolButton("返回", "\uE72B", "‹");
        _back.IsEnabled = false;
        _back.Click += (_, _) => GoBack();

        _scroller = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        };
        var frame = new Border
        {
            CornerRadius = new CornerRadius(8, 0, 0, 0),
            BorderThickness = new Thickness(1, 1, 0, 0),
            ClipToBounds = true,
            Child = _scroller,
        };
        frame.Bind(Border.BackgroundProperty, Resource(Surface));
        frame.Bind(Border.BorderBrushProperty, Resource(Line));
        _navigation.Content = frame;

        var toolbar = BuildToolbar();
        DockPanel.SetDock(toolbar, Dock.Top);
        var root = new DockPanel { Children = { toolbar, _navigation } };
        root.Bind(Panel.BackgroundProperty, Resource(Layer));
        _themeScope = new ThemeVariantScope { Child = root };
        Content = _themeScope;
        AddHandler(KeyDownEvent, OnShellKeyDown, RoutingStrategies.Tunnel);
        _navigation.SelectionChanged += (_, args) => NavigateFrom(args.SelectedItem);
        _navigation.ItemInvoked += (_, args) => NavigateFrom(args.InvokedItem, invoked: true);
        Show(new(RouteKind.Home));
    }

    /// <summary>Wraps a detached, existing demo surface without replacing its controls.</summary>
    public static AwAGalleryShell Wrap(Control showcase) =>
        Wrap(new[] { new AwAGalleryPage("控件示例", "浏览现有 Avalonia 控件和交互演示。", "\uE71D", showcase) });

    /// <summary>Builds an opt-in shell over already-constructed, detached sample pages.</summary>
    public static AwAGalleryShell Wrap(IEnumerable<AwAGalleryPage> pages, Action<ThemeVariant>? setTheme = null)
    {
        ArgumentNullException.ThrowIfNull(pages);
        var entries = pages.ToArray();
        var content = new HashSet<Control>(ReferenceEqualityComparer.Instance);
        foreach (var entry in entries)
        {
            ArgumentNullException.ThrowIfNull(entry);
            ArgumentNullException.ThrowIfNull(entry.Content);
            if (string.IsNullOrWhiteSpace(entry.Category) || string.IsNullOrWhiteSpace(entry.Title))
                throw new ArgumentException("Every Gallery page needs a title and category.", nameof(pages));
            if (entry.Content.Parent is not null || !content.Add(entry.Content))
                throw new ArgumentException("Each Gallery page needs a different detached content control.", nameof(pages));
        }
        return new AwAGalleryShell(entries, setTheme);
    }

    private void ConfigureNavigation()
    {
        Add(new(RouteKind.Home), "主页", "\uE80F", "⌂");
        var section = new NavigationViewItem("控件") { IsEnabled = false, Height = 24, MinHeight = 24 };
        _navigation.MenuItems.Add(section);
        _navigation.PropertyChanged += (_, change) =>
        {
            if (change.Property == global::Avalonia.Controls.SplitView.IsPaneOpenProperty)
                section.IsVisible = _navigation.IsPaneOpen;
        };
        section.IsVisible = _navigation.IsPaneOpen;

        Add(new(RouteKind.All), "所有控件", "\uE71D", "▦");
        foreach (var category in _categories)
        {
            var parent = Add(new(RouteKind.Category, Category: category), category, CategoryGlyph(category), "▦");
            foreach (var page in _pages.Where(page => page.Category == category))
                Add(new(RouteKind.Detail, page), page.Title, "", "", parent: parent);
        }
        Add(new(RouteKind.Settings), "设置", "\uE713", "⚙", footer: true);

        NavigationViewItem Add(Route route, string text, string glyph, string fallback,
            NavigationViewItem? parent = null, bool footer = false)
        {
            var item = new NavigationViewItem(text, OperatingSystem.IsWindows() ? glyph : fallback)
            {
                Height = 36, MinHeight = 36, Margin = new Thickness(4, 2),
            };
            if (item.Content is StackPanel { Children: [TextBlock icon, ..] } row)
            {
                if (OperatingSystem.IsWindows())
                    icon.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
                if (parent is not null)
                {
                    row.Children.Remove(icon);
                    item.Padding = new Thickness(19, 0, 0, 0);
                }
            }

            _navItems.Add(route, item);
            _navRoutes.Add(item, route);
            (parent?.MenuItems ?? (footer ? _navigation.FooterMenuItems : _navigation.MenuItems)).Add(item);
            return item;
        }
    }

    private static string CategoryGlyph(string category) => category switch
    {
        "基本输入" => "\uE73A", "集合" => "\uE902", "日期和时间" => "\uEC92", "文本" => "\uE8D2",
        "状态和信息" => "\uE946", "对话框和浮层" => "\uE15F", "布局" => "\uE8A1", "媒体" => "\uEA69",
        "菜单和工具栏" => "\uE74E", "导航" => "\uE700", "滚动" => "\uE174", "设计" => "\uED5E",
        "动画" => "\uE945", "形状" => "\uE790", _ => "\uE71D",
    };

    private Control BuildToolbar()
    {
        var toggle = ToolButton("切换导航窗格", "\uE700", "☰");
        toggle.Click += (_, _) => _navigation.TogglePane();

        var title = Label("AwA.FluentUI Gallery", 13, FontWeight.SemiBold);
        var icon = _appIcon is null
            ? (Control)Label("◈", 17, FontWeight.SemiBold)
            : new Image { Source = _appIcon, Width = 16, Height = 16, VerticalAlignment = VerticalAlignment.Center };
        var app = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 5,
            Children = { toggle, _back, icon, title },
        };

        var submit = ToolButton("搜索", "\uE721", "⌕");
        submit.Width = 34;
        submit.Height = 32;
        submit.Click += (_, _) => _search.SubmitQuery();
        var searchRegion = new DockPanel
        {
            MinWidth = 0,
            MaxWidth = 580,
            Margin = new Thickness(8, 0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { submit, _search },
        };
        DockPanel.SetDock(submit, Dock.Right);

        var bar = new Grid
        {
            Height = 48,
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            Margin = new Thickness(4, 0),
        };
        var balance = new Border { Width = 154, IsHitTestVisible = false };
        Grid.SetColumn(searchRegion, 1);
        Grid.SetColumn(balance, 2);
        bar.Children.Add(app);
        bar.Children.Add(searchRegion);
        bar.Children.Add(balance);
        bar.SizeChanged += (_, args) =>
        {
            title.IsVisible = args.NewSize.Width > 680;
            icon.IsVisible = args.NewSize.Width > 550;
            balance.Width = args.NewSize.Width > 900 ? 154 : args.NewSize.Width > 680 ? 56 : 0;
        };
        return bar;
    }

    private void NavigateFrom(NavigationViewItem? item, bool invoked = false)
    {
        if (_syncNavigation || item is null || !_navRoutes.TryGetValue(item, out var route))
            return;
        Go(route);
        if (invoked && route.Kind == RouteKind.Category && _navigation.IsPaneOpen)
            item.ToggleExpanded();
    }

    private void SearchTextChanged()
    {
        if (_syncSearch)
            return;
        var query = _search.Text?.Trim();
        if (!string.IsNullOrEmpty(query))
            Go(new(RouteKind.Search, Query: query));
        else if (_current?.Kind == RouteKind.Search)
            GoBack();
    }

    private IEnumerable<AwAGalleryPage> FindPages(string query) => _pages
        .Where(page => page.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase)
            || page.Category.Contains(query, StringComparison.CurrentCultureIgnoreCase)
            || page.Description.Contains(query, StringComparison.CurrentCultureIgnoreCase))
        .OrderBy(page => string.Equals(page.Title, query, StringComparison.CurrentCultureIgnoreCase) ? 0
            : page.Title.StartsWith(query, StringComparison.CurrentCultureIgnoreCase) ? 1 : 2)
        .ThenBy(page => page.Title, StringComparer.CurrentCultureIgnoreCase);

    private void Go(Route route)
    {
        if (_current == route)
            return;
        if (_current is { } current && (current.Kind != RouteKind.Search || route.Kind != RouteKind.Search))
            _history.Push(current);
        Show(route);
    }

    private void GoBack()
    {
        if (_history.TryPop(out var route))
            Show(route);
    }

    private void Show(Route route)
    {
        _current = route;
        _syncNavigation = true;
        try
        {
            _navigation.SelectedItem = _navItems.TryGetValue(route, out var item) ? item : null;
        }
        finally { _syncNavigation = false; }
        _back.IsEnabled = _history.Count > 0;
        var searchText = route.Kind == RouteKind.Search ? route.Query : "";
        if (route.Kind != RouteKind.Search || !string.Equals(_search.Text?.Trim(), searchText, StringComparison.Ordinal))
        {
            _syncSearch = true;
            try
            {
                if (!string.Equals(_search.Text, searchText, StringComparison.Ordinal))
                    _search.Text = searchText;
                if (route.Kind != RouteKind.Search)
                    _search.IsSuggestionListOpen = false;
            }
            finally { _syncSearch = false; }
        }

        _scroller.Content = route.Kind switch
        {
            RouteKind.Home => BuildHome(),
            RouteKind.All => BuildCatalog("所有控件", $"{_pages.Length} 个示例",
                _pages.OrderBy(page => page.Title, StringComparer.OrdinalIgnoreCase)),
            RouteKind.Category when route.Category is { } category =>
                BuildCatalog(category, "", _pages.Where(page => page.Category == category)),
            RouteKind.Search => BuildSearch(route.Query ?? ""),
            RouteKind.Settings => BuildSettings(),
            RouteKind.Detail when route.Page is { } page => GetDetail(page),
            _ => BuildHome(),
        };
        _scroller.Offset = Vector.Zero;
    }

    private Control BuildHome()
    {
        var hero = new Grid { Height = 420, ClipToBounds = true };
        hero.Bind(Panel.BackgroundProperty, Resource(HeroBackground));
        var art = new Image
        {
            Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false,
        };
        art.Bind(Image.SourceProperty, Resource(HeroArtwork));
        hero.Children.Add(art);
        var soft = new Border { IsHitTestVisible = false };
        soft.Bind(Border.BackgroundProperty, Resource(HeroFade));
        hero.Children.Add(soft);

        var headline = Label("AwA.FluentUI Gallery", 40, FontWeight.SemiBold);
        if (OperatingSystem.IsWindows())
            headline.FontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI");
        var total = Label($"浏览 {_categories.Length} 个分类、{_pages.Length} 个原生示例。", 15);
        total.MaxWidth = 390;
        total.Bind(TextBlock.ForegroundProperty, Resource(Muted));
        hero.Children.Add(new StackPanel
        {
            Margin = new Thickness(36, 40, 32, 0),
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Left,
            Children = { Label("AwAUI · 原生 Fluent 组件", 16), headline, total },
        });

        var links = new WrapPanel { Margin = new Thickness(36, 8, 36, 0), ItemSpacing = 12, LineSpacing = 12 };
        links.Children.Add(QuickLink("基础", "浏览所有已移植控件", "\uE82D", new(RouteKind.All)));
        foreach (var feature in new[] { "基本输入", "导航", "媒体" })
        {
            if (_categories.Contains(feature, StringComparer.Ordinal))
                links.Children.Add(QuickLink(feature, $"浏览{feature}示例", CategoryGlyph(feature), new(RouteKind.Category, Category: feature)));
        }

        var tabs = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 24, 0, 16),
            Spacing = 8,
        };
        tabs.Children.Add(Filter("最近", false));
        tabs.Children.Add(Filter("收藏", true));
        var sections = new StackPanel { Margin = new Thickness(36, 0, 36, 36), Spacing = 12 };
        if (_showFavorites)
        {
            sections.Children.Add(Label("收藏的控件", 16, FontWeight.SemiBold));
            if (_favorites.Count == 0)
                sections.Children.Add(Label("暂无收藏。可在示例页点击「收藏」。", 14));
            else
                sections.Children.Add(MakeCards(_pages.Where(page => _favorites.Contains(page))));
        }
        else
        {
            if (_recent.Count > 0)
            {
                sections.Children.Add(Label("最近访问", 16, FontWeight.SemiBold));
                sections.Children.Add(MakeCards(_recent.Take(6)));
            }
            sections.Children.Add(Label("新增和更新", 16, FontWeight.SemiBold));
            sections.Children.Add(MakeCards(_pages
                .OrderByDescending(page => page.Category is "设计" or "动画")
                .ThenBy(page => page.Title, StringComparer.OrdinalIgnoreCase).Take(6)));
        }
        return new StackPanel { Children = { hero, links, tabs, sections } };

        NativeButton QuickLink(string text, string caption, string glyph, Route route)
        {
            var mark = Icon(glyph, "◇", 20);
            mark.Width = 34;
            DockPanel.SetDock(mark, Dock.Left);
            var hint = Label(caption, 12);
            hint.Bind(TextBlock.ForegroundProperty, Resource(Muted));
            var note = new StackPanel { Spacing = 2, Children = { Label(text, 14, FontWeight.SemiBold), hint } };
            var content = new DockPanel { Children = { mark, note } };
            var button = new NativeButton
            {
                Width = 208, MinHeight = 72, Padding = new Thickness(10),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
                HorizontalContentAlignment = HorizontalAlignment.Stretch, Content = content,
            };
            button.Bind(NativeButton.BackgroundProperty, Resource(Card));
            button.Bind(NativeButton.BorderBrushProperty, Resource(Line));
            button.Click += (_, _) => Go(route);
            return button;
        }

        NativeToggleButton Filter(string text, bool favorite)
        {
            var button = new NativeToggleButton
            {
                Content = text, IsChecked = _showFavorites == favorite, CornerRadius = new CornerRadius(16),
                Padding = new Thickness(16, 5), MinHeight = 32,
            };
            if (_showFavorites == favorite)
                button.Classes.Add("accent");
            button.Click += (_, _) =>
            {
                _showFavorites = favorite;
                _scroller.Content = BuildHome();
            };
            return button;
        }
    }

    private Control BuildCatalog(string title, string description, IEnumerable<AwAGalleryPage> pages)
    {
        var page = PageStack(title, description);
        var matches = pages.ToArray();
        if (matches.Any(entry => GalleryVerification.ForAvalonia(entry.VerificationId) != VerificationState.NotApplicable))
        {
            var legend = Label(GalleryVerification.Legend, 12);
            legend.Bind(TextBlock.ForegroundProperty, Resource(Muted));
            page.Children.Add(legend);
        }
        if (matches.Length == 0)
            page.Children.Add(Label("没有匹配的示例。请尝试其他关键词。", 14));
        else
            page.Children.Add(MakeCards(matches));
        return page;
    }

    private Control BuildSearch(string query)
    {
        var matches = FindPages(query).ToArray();
        return BuildCatalog("搜索结果", $"{matches.Length} 个示例", matches);
    }

    private Control GetDetail(AwAGalleryPage entry)
    {
        _recent.Remove(entry);
        _recent.Insert(0, entry);
        if (_recent.Count > 6)
            _recent.RemoveAt(6);
        if (_details.TryGetValue(entry, out var cached))
            return cached;

        var page = PageStack(entry.Title, entry.Description);
        if (VerificationBadge(entry) is { } badge)
            page.Children.Insert(1, badge);
        var pin = new NativeToggleButton
        {
            Content = "收藏",
            IsChecked = _favorites.Contains(entry),
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(12, 5),
        };
        pin.Click += (_, _) =>
        {
            if (pin.IsChecked == true)
                _favorites.Add(entry);
            else
                _favorites.Remove(entry);
        };
        page.Children.Add(pin);
        page.Children.Add(entry.Content);
        _details.Add(entry, page);
        return page;
    }

    private Control BuildSettings()
    {
        var page = PageStack("设置", "选择 Gallery 的外观。");
        var options = new NativeComboBox
        {
            ItemsSource = new[] { "跟随系统", "浅色", "深色" },
            SelectedIndex = _chosenTheme == ThemeVariant.Light ? 1 : _chosenTheme == ThemeVariant.Dark ? 2 : 0,
            MinWidth = 160,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        options.SelectionChanged += (_, _) =>
        {
            var theme = options.SelectedIndex == 1 ? ThemeVariant.Light
                : options.SelectedIndex == 2 ? ThemeVariant.Dark : ThemeVariant.Default;
            _chosenTheme = theme;
            if (_setTheme is not null)
                _setTheme(theme);
            else
                _themeScope.RequestedThemeVariant = theme;
        };
        AutomationProperties.SetName(options, "应用主题");
        page.Children.Add(Label("应用主题", 16, FontWeight.SemiBold));
        page.Children.Add(options);
        return page;
    }

    private WrapPanel MakeCards(IEnumerable<AwAGalleryPage> entries)
    {
        var grid = new WrapPanel { ItemSpacing = 12, LineSpacing = 12 };
        foreach (var entry in entries)
        {
            var icon = Icon(entry.Icon, "▦", 25);
            icon.Width = 48;
            icon.Height = 48;
            var caption = Label(entry.Description, 12);
            caption.Bind(TextBlock.ForegroundProperty, Resource(Muted));
            var heading = new WrapPanel { ItemSpacing = 6, LineSpacing = 2 };
            heading.Children.Add(Label(entry.Title, 14, FontWeight.SemiBold));
            if (VerificationBadge(entry) is { } badge) heading.Children.Add(badge);
            var copy = new StackPanel { Spacing = 4, Children = { heading, caption } };
            DockPanel.SetDock(icon, Dock.Left);
            var content = new DockPanel { Children = { icon, copy } };
            var card = new NativeButton
            {
                Width = 300,
                MinHeight = 96,
                Padding = new Thickness(12),
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Top,
                Content = content,
            };
            card.Bind(NativeButton.BackgroundProperty, Resource(Card));
            card.Bind(NativeButton.BorderBrushProperty, Resource(Line));
            AutomationProperties.SetName(card, entry.Title);
            if (GalleryVerification.Description(GalleryVerification.ForAvalonia(entry.VerificationId)) is { } description)
                AutomationProperties.SetHelpText(card, description);
            card.Click += (_, _) => Go(new(RouteKind.Detail, entry));
            grid.Children.Add(card);
        }
        return grid;
    }

    private static Border? VerificationBadge(AwAGalleryPage entry)
    {
        var status = GalleryVerification.ForAvalonia(entry.VerificationId);
        if (GalleryVerification.Label(status) is not { } text) return null;
        var label = Label(text, 11, FontWeight.SemiBold);
        AutomationProperties.SetName(label, GalleryVerification.Description(status)!);
        var badge = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(1), Padding = new Thickness(6, 1), Child = label,
        };
        badge.Bind(Border.BackgroundProperty, Resource(Layer));
        badge.Bind(Border.BorderBrushProperty, Resource(Line));
        return badge;
    }

    private static StackPanel PageStack(string heading, string detail)
    {
        var page = new StackPanel
        {
            Margin = new Thickness(36, 32, 36, 36), Spacing = 18,
            Children = { Label(heading, 28, FontWeight.SemiBold) },
        };
        if (detail.Length > 0)
        {
            var description = Label(detail, 14);
            description.Bind(TextBlock.ForegroundProperty, Resource(Muted));
            page.Children.Add(description);
        }
        return page;
    }

    private void OnShellKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.KeyModifiers == KeyModifiers.Control && (args.Key is Key.F or Key.K))
        {
            if (_search.GetVisualDescendants().OfType<global::Avalonia.Controls.TextBox>().FirstOrDefault() is { } editor)
            {
                editor.Focus(NavigationMethod.Directional);
                editor.SelectAll();
            }
            else
                _search.Focus(NavigationMethod.Directional);
            args.Handled = true;
        }
        else if (args.Key == Key.Escape && _current?.Kind == RouteKind.Search)
        {
            GoBack();
            args.Handled = true;
        }
        else if (args.KeyModifiers == KeyModifiers.Alt && args.Key == Key.Left && _history.Count > 0)
        {
            GoBack();
            args.Handled = true;
        }
    }

    private static NativeButton ToolButton(string text, string glyph, string fallback)
    {
        var button = new NativeButton
        {
            Width = 38, Height = 36, Padding = new Thickness(0),
            Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(4), Content = Icon(glyph, fallback, 16),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetName(button, text);
        ToolTip.SetTip(button, text);
        return button;
    }

    private static TextBlock Icon(string glyph, string fallback, double size)
    {
        var label = Label(OperatingSystem.IsWindows() ? glyph : fallback, size);
        label.TextAlignment = TextAlignment.Center;
        if (OperatingSystem.IsWindows())
            label.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        return label;
    }

    private static TextBlock Label(string text, double size, FontWeight weight = FontWeight.Normal)
    {
        var label = new TextBlock
        {
            Text = text, FontSize = size, FontWeight = weight,
            VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap,
        };
        label.Bind(TextBlock.ForegroundProperty, Resource(Ink));
        return label;
    }

    private static DynamicResourceExtension Resource(string key) => new(key);

    private static ResourceDictionary MakePalette(bool dark, Bitmap? artwork)
    {
        var fade = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse(dark ? "#F0272727" : "#F0F3F3F3"), 0),
                new GradientStop(Color.Parse(dark ? "#90272727" : "#90F3F3F3"), 0.32),
                new GradientStop(Colors.Transparent, 0.66),
            },
        };
        return new ResourceDictionary
        {
            [Layer] = Brush(dark ? "#202020" : "#F3F3F3"),
            [Surface] = Brush(dark ? "#272727" : "#F9F9F9"),
            [Card] = Brush(dark ? "#2C2C2C" : "#FFFFFF"),
            [Line] = Brush(dark ? "#3A3A3A" : "#E5E5E5"),
            [Ink] = Brush(dark ? "#FFFFFF" : "#1B1B1B"),
            [Muted] = Brush(dark ? "#C5C5C5" : "#616161"),
            [HeroBackground] = Brush(dark ? "#263443" : "#E4EDF9"),
            [HeroFade] = fade,
            [HeroArtwork] = artwork,
        };
        static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color));
    }

    private static Bitmap? LoadArt(string fileName)
    {
        var assembly = typeof(AwAGalleryShell).Assembly.GetName().Name;
        var uri = new Uri($"avares://{assembly}/GalleryAssets/{fileName}");
        if (!AssetLoader.Exists(uri))
            return null;
        using var stream = AssetLoader.Open(uri);
        return new Bitmap(stream);
    }

    private enum RouteKind { Home, All, Category, Detail, Search, Settings }
    private sealed record Route(RouteKind Kind, AwAGalleryPage? Page = null, string? Query = null, string? Category = null);
}
