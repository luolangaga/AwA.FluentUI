using UI = AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal static class GalleryArt
{
    const string ArtPrefix = "AwA.Gallery.Art/";
    static readonly System.Reflection.Assembly Assembly = typeof(GalleryArt).Assembly;
    static readonly Dictionary<string, string> EmbeddedPictures = Assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith(ArtPrefix, StringComparison.Ordinal) && name.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        .ToDictionary(name => Path.GetFileNameWithoutExtension(name), StringComparer.OrdinalIgnoreCase);

    internal static Stream? OpenBrowserAsset(string uri) => uri.StartsWith(ArtPrefix, StringComparison.Ordinal)
        ? Assembly.GetManifestResourceStream(uri)
        : null;

    static bool _preferEmbedded;
    internal static void UseEmbeddedArtwork() => _preferEmbedded = true;

    static bool UseEmbedded => OperatingSystem.IsBrowser() || _preferEmbedded;
    static string Asset(string name) => UseEmbedded ? ArtPrefix + name : Path.Combine(Assets, name);
    static readonly string Assets = Path.Combine(AppContext.BaseDirectory, "Shell", "Assets");
    static readonly string Controls = Path.Combine(Assets, "ControlImages");
    static readonly Lazy<Dictionary<string, string>> FilePictures = new(IndexPictures);

    static Dictionary<string, string> IndexPictures()
    {
        try
        {
            return Directory.Exists(Controls)
                ? Directory.EnumerateFiles(Controls, "*.png").ToDictionary(p => Path.GetFileNameWithoutExtension(p), StringComparer.OrdinalIgnoreCase)
                : new(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return new(StringComparer.OrdinalIgnoreCase);
        }
    }


    internal static string AppIconUri => Asset("AppIcon-192.png");
    internal static UI.ImageSource AppIconSource => Source(AppIconUri);

    // Image sources are cached per path: AwAUI caches decoded pixels per source instance, so creating a
    // fresh ImageSource on every rebuild re-decodes the artwork (full-size homepage art costs several MB each).
    static readonly Dictionary<string, UI.ImageSource> Sources = new(StringComparer.OrdinalIgnoreCase);

    static UI.ImageSource Source(string path)
    {
        lock (Sources)
        {
            if (!Sources.TryGetValue(path, out var source))
                Sources[path] = source = UI.ImageSource.FromUri(path);
            return source;
        }
    }

    internal static UI.ImageSource MaterialSource(string path) => Source(path);

    public static UI.Image Logo(int size) => Picture(AppIconUri, size);
    public static UI.Image Banner(bool dark) => new()
    {
        Source = Source(Asset(dark ? "TubaHome-hero-dark.jpg" : "TubaHome-hero-light.jpg")),
        Class = dark ? "gal-hero-art gal-hero-art-dark" : "gal-hero-art gal-hero-art-light", Alt = ""
    };

    static UI.Image Picture(string path, int size) => new()
    {
        Source = Source(path), Width = size, Height = size,
        Class = "gal-picture", Alt = ""
    };

    public static UI.Node Illustration(GalleryEntry entry, int size = 36)
    {
        // Match WinUI Gallery: each control shows its own artwork, and anything without artwork
        // falls back to the shared Placeholder illustration instead of a monochrome glyph.
        var pictures = UseEmbedded ? EmbeddedPictures : FilePictures.Value;
        if (pictures.TryGetValue(Alias(entry.Name), out var path)) return Picture(path, size);
        if (pictures.TryGetValue(entry.Name, out path)) return Picture(path, size);
        if (pictures.TryGetValue("Placeholder", out path)) return Picture(path, size);
        return new UI.Div { Class = "gal-category-art", Children = [Symbol(CategoryGlyph(entry.Category))] };
    }

    /// <summary>Maps component names to the artwork file names used by WinUI Gallery.</summary>
    static string Alias(string name) => name switch
    {
        "RadioButtons" => "RadioButton",
        "Rating" => "RatingControl",
        "CheckBox" => "Checkbox",
        "ListBox" or "ListViewItem" or "ListViewBase" => "ListView",
        "FontIcon" or "BitmapIcon" or "PathIcon" or "SymbolIcon" or "IconSourceElement"
            or "SymbolIconSource" or "FontIconSource" or "PathIconSource" or "ImageIconSource" or "BitmapIconSource"
            or "ImageIcon" => "IconElement",
        "Rectangle" or "Ellipse" or "Path" or "Polygon" or "Polyline" or "Line"
            or "LineGeometry" or "RectangleGeometry" or "EllipseGeometry" or "GeometryGroup" => "Shape",
        "LinearGradientBrush" or "SolidColorBrush" or "RadialGradientBrush" or "GradientStop"
            or "AcrylicBrush" or "MicaBackdrop" or "DesktopAcrylicBackdrop" or "SystemBackdropElement"
            or "StaticResource" or "Setter" or "Style" or "ResourceDictionary" or "DesignResourceTable"
            or "VerticalAlignment" or "HorizontalAlignment" or "Thickness" or "ThemeShadow" => "ColorPaletteResources",
        "NavigationViewItem" or "NavigationViewItemHeader" or "NavigationViewItemSeparator" => "NavigationView",
        "TabViewItem" => "TabView",
        "GridViewItem" => "GridView",
        "MenuFlyoutItem" or "MenuFlyoutSeparator" or "ToggleMenuFlyoutItem" or "RadioMenuFlyoutItem"
            or "MenuFlyoutSubItem" or "SplitMenuFlyoutItem" => "MenuFlyout",
        "MenuBarItem" => "MenuBar",
        "InkCanvas" or "InkToolbarToolButton" or "InkToolbarBallpointPenButton" or "InkToolbarFountainPenButton"
            or "InkToolbarPencilButton" or "InkToolbarHighlighterButton" or "InkToolbarEraserButton" => "InkToolbar",
        "LineChart" or "BarChart" or "PieChart" or "Samples" or "CategoryAxis" or "LinearAxis"
            or "DateTimeAxis" or "LineSeries" or "AreaSeries" or "BarSeries" => "Chart",
        "ItemsControl" or "ItemsRepeaterScrollHost" or "ItemContainer" => "ItemsRepeater",
        "CollectionViewSource" or "GroupStyle" or "DataTemplate" or "DataTemplateSelector"
            or "ItemsPanelTemplate" or "ItemsStackPanel" or "CollectionLayout" or "StackLayout"
            or "UniformGridLayout" or "LinedFlowLayout" or "ActivityFeedLayout" or "VariedImageSizeLayout"
            or "ItemsWrapGrid" or "VirtualizingStackPanel" or "VirtualizingUniformGrid"
            or "VariableSizedWrapGrid" => "LayoutPanel",
        "TreeViewItem" or "TreeViewNode" => "TreeView",
        "ScrollContentPresenter" or "ScrollBar" or "AnnotatedScrollBar" => "ScrollView",
        "SwipeItems" or "SwipeItem" => "SwipeControl",
        "RefreshContainer" or "RefreshVisualizer" => "PullToRefresh",
        "Run" or "Span" or "Bold" or "Italic" or "Underline" or "Paragraph" or "LineBreak"
            or "Hyperlink" or "InlineUIContainer" or "TextHighlighter" or "TextRange" => "TextBlock",
        "RichTextBlockOverflow" => "RichTextBlock",
        "PickerColumn" or "DateTimePickerFlyout" => "TimePicker",
        "InfoBarPanel" or "InfoBadge" => "InfoBar",
        "ExpanderBase" or "SettingsCard" => "Expander",
        "FlyoutAnimation" or "Popup" => "Flyout",
        "ToolTipService" => "ToolTip",
        "FocusVisual" => "Accessibility",
        "GridDefinitions" or "GridRowDefinitions" or "GridColumnDefinitions"
            or "RowDefinition" or "ColumnDefinition" => "Grid",
        "ContentPresenter" or "UserControl" or "SwitchPresenter" or "Case" or "ControlTemplate" => "CustomControls",
        "Page" => "NavigationView",
        "Frame" or "TransitionCollection" or "NavigationThemeTransition" or "EntranceNavigationTransitionInfo"
            or "DrillInNavigationTransitionInfo" or "SlideNavigationTransitionInfo" or "SuppressNavigationTransitionInfo"
            or "CommonNavigationTransitionInfo" or "ContinuumNavigationTransitionInfo" => "PageTransition",
        "BreadcrumbBarItem" => "BreadcrumbBar",
        "PivotItem" or "SelectorBar" or "SelectorBarItem" => "Pivot",
        "MediaTransportControls" => "MediaPlayerElement",
        "BitmapImage" or "SvgImageSource" => "Image",
        "CopyFeedbackIcon" => "AnimatedIcon",
        _ => name
    };

    public static UI.Text Symbol(string glyph) => new(glyph)
    {
        Class = "gal-symbol", Attributes = { ["aria-hidden"] = "true" }
    };

    // Gallery catalog group glyphs, with an all-controls symbol for new categories.
    public static string CategoryGlyph(string category) => category switch
    {
        "基础" or "基础知识" => "\uE8F1", "辅助功能" or "无障碍" => "\uE776",
        "基本输入" or "按钮" => "\uE73A", "集合" => "\uE902", "日期和时间" => "\uEC92",
        "设计" => "\uED5E", "对话框和浮层" or "对话框和浮出控件" => "\uE15F", "布局" => "\uE8A1",
        "媒体" => "\uEA69", "菜单和工具栏" => "\uE74E", "动画" or "运动" => "\uE945",
        "导航" => "\uE700", "滚动" => "\uE174", "Shell" or "外壳" => "\uE1E4",
        "状态和信息" => "\uE946", "样式" => "\uE790", "系统" => "\uE770",
        "文本" => "\uE8D2", "窗口" or "窗口管理" => "\uE7C4", "图标" => "\uE899",
        "图表" => "\uE9D2", "画笔" or "形状" => "\uE790", _ => "\uE71D"
    };
}
