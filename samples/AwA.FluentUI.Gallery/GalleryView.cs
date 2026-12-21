using AwA.Gallery.Shared;
using AwAUI.Themes.Fluent;
using AwAUI.UI;
using Controls = AwAUI.Controls;
using UI = AwAUI.UI;
using static AwA.FluentUI.Gallery.GalleryArt;

namespace AwA.FluentUI.Gallery;

/// <summary>
/// WinUI Gallery shell. A borderless window draws its own 48px title bar (pane toggle, app icon, title,
/// search, caption buttons); the body is a 320px expandable navigation pane plus the content surface.
/// </summary>
public sealed partial class GalleryView : UI.Component
{
    enum Page { Home, All, Category, Search, Detail, Settings, QuickStart }
    sealed record Route(Page Page, string Value = "", GalleryEntry? Entry = null);

    readonly UI.State<Route> _route = new(new Route(Page.Home));
    readonly UI.State<bool> _collapsed = new(false);
    readonly UI.State<bool> _compactOverlay = new(false);
    bool _compactViewport;
    readonly record struct Visit(Route Route, NavigationTransition Arrival);
    NavigationTransition _arrival = NavigationTransition.Suppress, _pageEffect = NavigationTransition.Suppress;
    bool _pageBack;
    bool IsPaneCompact => _compactViewport ? !_compactOverlay.Value : _collapsed.Value;
    readonly UI.State<bool> _favoritesTab = new(false);
    readonly UI.State<FluentThemeVariant> _theme = new(FluentThemeVariant.System);
    readonly UI.State<HashSet<string>> _openGroups = new(new HashSet<string>(StringComparer.Ordinal));
    readonly UI.Ref<UI.Element> _search = new();
    readonly UI.Ref<UI.Element> _rail = new();
    readonly UI.Ref<UI.Element> _railContent = new();
    readonly UI.Ref<UI.Element> _pill = new();
    readonly UI.Ref<UI.Element> _pillClip = new();
    readonly UI.Ref<UI.Element> _outgoingPill = new();
    readonly UI.Ref<UI.Element> _outgoingPillClip = new();

    readonly record struct PillRow(double Top, double Height, double Left)
    {
        public double PillHeight => Math.Min(16, Height);
        public double Inset => (Height - PillHeight) / 2;
        public double PillTop => Top + Inset;
    }

    PillRow? _positionedPill;
    Route? _pillRoute;
    bool _pillMotionAlternate;
    readonly Stack<Visit> _back = new();
    readonly Stack<Visit> _forward = new();
    readonly GalleryHistory _history = new();
    readonly string[] _categories = GalleryCatalog.All.Select(e => e.Category).Distinct().ToArray();
    bool _dark;

    protected override string ScopedStyleSheet => GalleryStyles.Css;

    public event Action<SystemAppearance>? AppearanceApplied;
    public SystemAppearance Appearance { get; private set; } = SystemAppearance.Light;

    protected override void OnMount()
    {
        ApplyAppearance();
        if (Root is { } root) root.LayoutCompleted += PositionPill;
    }

    protected override void OnUnmount()
    {
        if (Root is { } root) root.LayoutCompleted -= PositionPill;
    }

    /// <summary>
    /// Position the selection indicator and its source/target handoff within the scrolling rail.
    /// </summary>
    void PositionPill(UIRoot root)
    {
        var width = root.RootElement.GetBoundingRect().Width;
        var compactViewport = width > 0 && width < 1008;
        if (_compactViewport != compactViewport)
        {
            _compactViewport = compactViewport;
            _compactOverlay.Value = false;
            Invalidate();
        }
        MeasureTopNavigation();
        PositionPill();
    }

    Element? _positionedPillClip;

    void PositionPill()
    {
        if (_railContent.Current is not { } rail || _pill.Current is not { } pill ||
            _pillClip.Current is not { } pillClip || _outgoingPill.Current is not { } outgoing ||
            _outgoingPillClip.Current is not { } outgoingClip) return;
        Element? row = null;
        foreach (var child in rail.Children)
        {
            var candidate = child.ClassName == "gal-nav-branch" ? child.FirstChild : child;
            if (candidate?.GetAttribute("aria-current") == "page") { row = candidate; break; }
        }
        if (row is null)
        {
            if (_positionedPill is not null)
            {
                pill.SetStyleOverride("--gal-pill-motion", null);
                outgoing.SetStyleOverride("--gal-pill-motion", null);
                pillClip.SetStyleOverride("height", null);
            }
            _positionedPill = null;
            _pillRoute = null;
            return;
        }

        var railBox = rail.GetBoundingRect();
        var rowBox = row.GetBoundingRect();
        if (rowBox.Height <= 0 || railBox.Height <= 0) return;
        var route = _route.Peek();
        bool nested = row.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("gal-nav-sub");
        var next = new PillRow(rowBox.Y - railBox.Y, rowBox.Height, nested ? 32 : 0);
        var previous = _positionedPill;
        bool sameLayer = ReferenceEquals(_positionedPillClip, pillClip);
        if (sameLayer && previous == next && _pillRoute == route) return;
        bool changedTarget = sameLayer && previous is PillRow old && old != next && _pillRoute is not null &&
            (_pillRoute != route || old.Left != next.Left);

        _positionedPillClip = pillClip;
        _positionedPill = next;
        _pillRoute = route;
        PositionIndicator(pillClip, pill, next);
        if (!changedTarget || previous is not { } from)
        {
            outgoing.SetStyleOverride("--gal-pill-motion", null);
            pill.SetStyleOverride("--gal-pill-motion", null);
            return;
        }

        PositionIndicator(outgoingClip, outgoing, from);
        _pillMotionAlternate = !_pillMotionAlternate;
        string suffix = _pillMotionAlternate ? "a" : "b";
        bool nextBelow = from.PillTop < next.PillTop;

        if (from.Left != next.Left)
        {
            // Unequal indentation: the original draws a shrink and grow in place.
            outgoing.SetStyleOverride("transform-origin", nextBelow ? "center bottom" : "center top");
            pill.SetStyleOverride("transform-origin", nextBelow ? "center top" : "center bottom");
            outgoing.SetStyleOverride("--gal-pill-motion", $"gal-pill-depth-out-{suffix}");
            pill.SetStyleOverride("--gal-pill-motion", $"gal-pill-depth-in-{suffix}");
            return;
        }

        // Stock Gallery 3.1 recordings show the old row's clip until the first
        // 200 ms segment ends, then the new row's clip for the contraction.
        // A new selection interrupts at the previous destination, as in WinUI.
        outgoing.SetStyleOverride("transform-origin", nextBelow ? "center top" : "center bottom");
        pill.SetStyleOverride("transform-origin", nextBelow ? "center bottom" : "center top");
        double travel = Math.Abs(next.PillTop - from.PillTop);
        outgoing.SetStyleOverride("--gal-pill-peak", Scale(1 + travel / from.PillHeight));
        pill.SetStyleOverride("--gal-pill-peak", Scale(1 + travel / next.PillHeight));
        outgoing.SetStyleOverride("--gal-pill-motion", $"gal-pill-leave-{suffix}");
        pill.SetStyleOverride("--gal-pill-motion", $"gal-pill-land-{suffix}");
    }

    static void PositionIndicator(Element clip, Element indicator, PillRow row)
    {
        clip.SetStyleOverride("top", Px(row.Top));
        clip.SetStyleOverride("left", Px(row.Left));
        clip.SetStyleOverride("height", Px(row.Height));
        indicator.SetStyleOverride("top", Px(row.Inset));
        indicator.SetStyleOverride("height", Px(row.PillHeight));
    }

    static string Px(double value) => FormattableString.Invariant($"{value:0.###}px");
    static string Scale(double value) => FormattableString.Invariant($"{value:0.####}");

    /// <summary>Re-reads Windows personalization. Safe to call when the window is activated.</summary>
    public void RefreshAppearance()
    {
        if (_theme.Peek() != FluentThemeVariant.System) return;
        ApplyAppearance();
        Invalidate();
    }

    void SetTheme(FluentThemeVariant variant)
    {
        _theme.Value = variant;
        ApplyAppearance();
        SaveSettings();
    }

    void ApplyAppearance()
    {
        var appearance = SystemAppearance.Current();
        Appearance = appearance;
        var variant = _theme.Peek() switch
        {
            FluentThemeVariant.System => appearance.IsHighContrast ? FluentThemeVariant.HighContrast
                : appearance.IsDark ? FluentThemeVariant.Dark : FluentThemeVariant.Light,
            var explicitVariant => explicitVariant,
        };
        _dark = variant is FluentThemeVariant.Dark or FluentThemeVariant.HighContrast;
        if (Root is { } root)
        {
            FluentTheme.SetVariant(root, variant);
            var rawAccent = appearance.AccentColor;
            bool dark = variant == FluentThemeVariant.Dark;
            bool highContrast = variant == FluentThemeVariant.HighContrast;
            var accent = highContrast ? "Highlight" : appearance.ControlAccent(dark);
            root.RootElement.SetStyleOverride("--gal-selection-accent", accent);
            root.RootElement.SetStyleOverride("--SystemAccentColor", rawAccent);
            root.RootElement.SetStyleOverride("--SystemAccentColorDark1", appearance.ControlAccent(false));
            root.RootElement.SetStyleOverride("--SystemAccentColorLight2", appearance.ControlAccent(true));
            root.RootElement.SetStyleOverride("--SystemAccentColorDark2", appearance.AccentDark2);
            root.RootElement.SetStyleOverride("--SystemAccentColorLight3", appearance.AccentLight3);
            root.RootElement.SetStyleOverride("--winui-system-accent-color", rawAccent);
            root.RootElement.SetStyleOverride("--aw-accent", accent);
            root.RootElement.SetStyleOverride("--aw-focus", accent);
            root.RootElement.SetStyleOverride("--aw-accent-hover", highContrast ? accent : FluentColor.Blend(accent, dark ? 0.12 : -0.10));
            root.RootElement.SetStyleOverride("--aw-accent-pressed", highContrast ? accent : FluentColor.Blend(accent, dark ? -0.08 : -0.20));
        }
        RefreshWindowMaterial();
        AppearanceApplied?.Invoke(appearance);
    }

    void Open(Route next, NavigationTransition arrival = NavigationTransition.Entrance)
    {
        var current = _route.Value;
        if (current == next) return;
        if (current.Page != Page.Search || next.Page != Page.Search) _back.Push(new(current, _arrival));
        _forward.Clear();
        Navigate(next, arrival, arrival, backward: false);
    }

    internal void OpenSettingsForParityCapture() => Open(new(Page.Settings));

    internal void OpenInitialSample(string name)
    {
        var sample = GalleryCatalog.All.FirstOrDefault(entry => entry.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (sample is not null)
            Open(new(Page.Detail, sample.Category, sample), NavigationTransition.Suppress);
    }

    void Navigate(Route route, NavigationTransition arrival, NavigationTransition effect, bool backward)
    {
        _arrival = arrival;
        _pageEffect = effect;
        _pageBack = backward;
        if (route.Entry is { } entry)
        {
            _history.Visit(entry);
            SetGroupExpanded(entry.Category, true);
        }
        _route.Value = route;
    }

    void SetGroupExpanded(string group, bool expanded)
    {
        var current = _openGroups.Peek();
        if (current.Contains(group) == expanded) return;
        var next = new HashSet<string>(current, StringComparer.Ordinal);
        if (expanded) next.Add(group);
        else next.Remove(group);
        _openGroups.Value = next;
    }


    void Go(Stack<Visit> from, Stack<Visit> to)
    {
        if (!from.TryPop(out var next)) return;
        to.Push(new(_route.Value, _arrival));
        bool backward = ReferenceEquals(from, _back);
        Navigate(next.Route, next.Arrival, backward ? _arrival : next.Arrival, backward);
    }

    void Search(string query)
    {
        if (query.Length != 0) Open(new(Page.Search, query), NavigationTransition.Suppress);
        else if (_route.Value.Page == Page.Search) Go(_back, _forward);
    }

    internal static IEnumerable<GalleryEntry> Matches(string query)
    {
        query = query.Trim();
        return GalleryCatalog.All.Where(e => e.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
            || e.Description.Contains(query, StringComparison.OrdinalIgnoreCase) || e.Category.Contains(query, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(e => e.Name.Equals(query, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(e => e.Name.StartsWith(query, StringComparison.OrdinalIgnoreCase));
    }

    void OnKeyDown(UI.KeyEvent key)
    {
        if (key.DefaultPrevented) return;
        if (key.HasPrimaryModifier && key.Key is "f" or "F" or "k" or "K") _search.Current?.Focus();
        else if (key.Key == "Escape" && _compactOverlay.Value) _compactOverlay.Value = false;
        else if (key.Key == "Escape" && _route.Value.Page == Page.Search) Search("");
        else if (key.Matches(UI.KeyGesture.Parse("Alt+ArrowLeft"))) Go(_back, _forward);
        else if (key.Matches(UI.KeyGesture.Parse("Alt+ArrowRight"))) Go(_forward, _back);
        else return;
        key.PreventDefault();
    }

    protected override UI.Node Build()
    {
        bool top = _topNavigation.Value;
        var route = _route.Value;
        var searchBox = new Controls.TextBox
        {
            Class = "gal-search", AriaLabel = "搜索控件和示例", Ref = _search,
            Watermark = "搜索控件和示例 (Ctrl+F)", Text = route.Page == Page.Search ? route.Value : "",
            TextChanged = Search,
            InnerRightContent = route.Page == Page.Search && route.Value.Length > 0
                ? ActionButton("清除搜索", "\uE711", () => Search(""), "gal-icon-button")
                : Symbol("\uE721"),
            OnSubmit = _ =>
            {
                if (route.Page == Page.Search && Matches(route.Value).FirstOrDefault() is { } item) Show(item);
            }
        };

        return new UI.Div
        {
            Class = "gal-root" + (_nativeMaterial.Value ? " gal-native-material" : "") + (top ? " gal-top-mode" : ""), OnKeyDown = OnKeyDown,
            Children = [new FluentWindowShell
            {
                Title = "AwA.FluentUI Gallery",
                Icon = GalleryArt.AppIconSource,
                TitleBarContent = searchBox,
                PaneToggleInvoked = top ? null : () =>
                {
                    if (_compactViewport) _compactOverlay.Value = !_compactOverlay.Value;
                    else _collapsed.Value = !_collapsed.Value;
                },
                PaneToggleLabel = IsPaneCompact ? "展开导航" : "收起导航",
                ShowBackButton = _back.Count > 0,
                BackButtonInvoked = () => Go(_back, _forward),
                Backdrop = ChromeBackdrop,
                UsePlatformChrome = UsePlatformChrome,
                SystemCaptionInput = SystemCaptionInput,
                ShowCaptionButtons = ShowWindowCaptionButtons,
                Content = new UI.Div
                {
                    Class = "gal-shell-body",
                    Children = [top ? TopNavigation(route) : null, new UI.Div
                    {
                    Class = "gal-body",
                    Children = [
                        top ? null : Sidebar(route),
                        !top && _compactViewport ? new UI.Div { Class = "gal-rail-spacer", Key = "compact-rail-spacing" } : null,
                        !top && _compactOverlay.Value ? new UI.Button
                        {
                            Class = "gal-rail-dismiss", AriaLabel = "关闭导航", TabIndex = -1,
                            OnClick = _ => _compactOverlay.Value = false
                        } : null,
                        new UI.Div
                        {
                            Class = "gal-surface",
                            Children = [new NavigationPageHost
                            {
                                PageKey = route.Page == Page.Search ? "search" : route,
                                Effect = _pageEffect, Backward = _pageBack,
                                Content = new UI.Div
                                {
                                    Class = OperatingSystem.IsBrowser() && route.Page == Page.All
                                        ? "gal-scroll gal-catalog-viewport" : "gal-scroll",
                                    Children = [new UI.Div
                                    {
                                        Class = "gal-page-host",
                                        Children = [Content(route)]
                                    }]
                                }
                            }]
                        }
                    ]
                    }]
                }
            }]
        };
    }

    static UI.Button ActionButton(string label, string glyph, Action run, string css = "gal-action", bool disabled = false) => new()
    {
        Class = css, AriaLabel = label, Disabled = disabled,
        OnClick = _ => run(), Children = [Symbol(glyph)]
    };

    UI.Div Sidebar(Route current)
    {
        var compact = IsPaneCompact;
        var open = _openGroups.Value;

        UI.Node Item(string title, string glyph, Route route, bool expandable = false, bool sub = false, int delay = -1)
        {
            var active = current == route || (route.Page == Page.Category &&
                current.Entry?.Category == route.Value && (compact || !open.Contains(route.Value)));
            var expanded = open.Contains(route.Value);
            var button = new UI.Button
            {
                Key = route, Class = "gal-nav" + (active ? " gal-selected" : "") + (sub ? " gal-nav-sub" : ""),
                AriaLabel = title, Attributes =
                {
                    ["aria-current"] = active ? "page" : null,
                    ["aria-expanded"] = expandable ? expanded ? "true" : "false" : null
                },
                OnClick = _ =>
                {
                    if (expandable) SetGroupExpanded(route.Value, !expanded);
                    else if (_compactOverlay.Value) _compactOverlay.Value = false;
                    Open(route);
                },
                OnKeyDown = expandable ? key =>
                {
                    if (key.DefaultPrevented || key.Modifiers != AwAUI.Platform.KeyModifiers.None) return;
                    if (key.Key is "ArrowLeft" or "ArrowRight")
                    {
                        SetGroupExpanded(route.Value, key.Key == "ArrowRight");
                        key.PreventDefault();
                    }
                } : null,
                // Nested rows carry no icon in WinUI 3; their text lines up with the parent label.
                Children = [
                    sub ? null : route.Page == Page.Settings
                        ? new AnimatedIcon(AnimatedVisualSource.AnimatedSettingsVisualSource) { Size = 16, Class = "gal-settings-glyph" }
                        : Symbol(glyph),
                    new UI.Text(title) { Class = "gal-nav-label" },
                    route.Page == Page.Settings && active
                        ? new UI.Div { Class = "gal-footer-pill", Attributes = { ["aria-hidden"] = "true" } } : null
                ]
            };
            // Nested rows fly down into place, staggered by their position in the group (WinUI expansion).
            if (route.Page == Page.Settings) AnimatedIcon.FollowButtonState(button);
            if (sub && delay >= 0) button.Style = FormattableString.Invariant($"animation-delay:{delay}ms");

            if (!expandable) return button;
            // WinUI NavigationView invokes and selects the label row, but the dedicated chevron
            // only toggles expansion. Keep the physical click paths separate without nesting buttons.
            return new UI.Div
            {
                Key = route, Class = "gal-nav-branch",
                Children = [button, compact ? null : new UI.Button
                {
                    Class = "gal-nav-expand",
                    TabIndex = -1, AriaLabel = (expanded ? "收起 " : "展开 ") + title,
                    Attributes = { ["aria-expanded"] = expanded ? "true" : "false" },
                    OnClick = _ => SetGroupExpanded(route.Value, !expanded),
                    Children = [new UI.Text("\uE70D")
                    {
                        Class = "gal-chevron" + (expanded ? " gal-chevron-open" : ""),
                        Attributes = { ["aria-hidden"] = "true" }
                    }]
                }]
            };
        }

        var nodes = new NodeList
        {
            Item("主页", "\uE80F", new(Page.Home)),
            new UI.Div { Class = "gal-section gal-section-first", Children = [new UI.Text("控件")] },
            Item("所有控件", "\uE71D", new(Page.All)),
        };
        foreach (var category in _categories)
        {
            nodes.Add(Item(category, CategoryGlyph(category), new(Page.Category, category), expandable: true));
            if (compact || !open.Contains(category)) continue;
            int step = 0;
            foreach (var entry in GalleryCatalog.All.Where(e => e.Category == category))
                nodes.Add(Item(entry.Name, "\uE8A7", new(Page.Detail, entry.Category, entry), sub: true,
                    delay: Math.Min(step++ * 18, 180)));
        }

        return new UI.Div
        {
            Key = "gallery-sidebar", Ref = _rail, Class = "gal-rail" + (_compactViewport ? " gal-rail-overlay" : "") + (compact ? " gal-rail-compact" : "")
                + (_compactOverlay.Value ? " gal-rail-float" : "")
                + (current.Page == Page.Settings ? " gal-rail-settings-active" : ""),
            // The pill lives in the scroll content, not in the scroll container: an absolutely positioned
            // child of the scroller itself does not move when the content scrolls.
            Children = [new UI.Div
            {
                Class = "gal-rail-scroll", Children = [new UI.Div
                {
                Ref = _railContent, Class = "gal-rail-inner",
                Children = [.. nodes,
                    new UI.Div
                    {
                        Ref = _outgoingPillClip, Class = "gal-nav-pill-clip", Key = "gal-nav-pill-outgoing-slot",
                        Children = [new UI.Div { Ref = _outgoingPill, Class = "gal-nav-pill-shape gal-nav-pill-outgoing" }]
                    },
                    new UI.Div
                    {
                        Ref = _pillClip, Class = "gal-nav-pill-clip", Key = "gal-nav-pill-active-slot",
                        Children = [new UI.Div { Ref = _pill, Class = "gal-nav-pill-shape gal-nav-pill" }]
                    }
                ]
                }]
            },
            new UI.Div { Class = "gal-rail-foot", Children = [Item("设置", "\uE713", new(Page.Settings))] }]
        };
    }

    UI.Node Content(Route route) => route.Page switch
    {
        Page.Home => Home(),
        Page.QuickStart => QuickStart(),
        Page.Category => ListPage(route.Value, GalleryCatalog.All.Where(e => e.Category == route.Value), isCategory: true),
        Page.Search => ListPage("搜索结果", Matches(route.Value)),
        Page.Detail => Detail(route.Entry!),
        Page.Settings => Settings(),
        _ => OperatingSystem.IsBrowser() ? VirtualCatalog() : ListPage("所有控件", SortedCatalog)
    };

    void Show(GalleryEntry entry, bool drillIn = false) => Open(new(Page.Detail, entry.Category, entry),
        drillIn ? NavigationTransition.DrillIn : NavigationTransition.Entrance);

    static readonly GalleryEntry[] SortedCatalog = GalleryCatalog.All
        .OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToArray();

    UI.Div Cards(IEnumerable<GalleryEntry> entries, bool singleRow = false) => new()
    {
        Class = "gal-grid" + (singleRow ? " gal-grid-single" : ""),
        Children = [.. entries.Select(Card)]
    };

    UI.Button Card(GalleryEntry e) => new()
    {
        Key = e, Class = "gal-card", AriaLabel = e.Name, OnClick = _ => Show(e, drillIn: true),
        Attributes = { ["aria-description"] = GalleryVerification.Description(GalleryVerification.ForOriginal(e.Name)) },
        Children = [
            new UI.Div { Class = "gal-card-art", Children = [Illustration(e, 48)] },
            new UI.Div
            {
                Class = "gal-card-text", Children = [
                    new UI.Div
                    {
                        Class = "gal-card-heading", Children = [
                            new UI.Text(e.Name) { Class = "gal-card-name" }, VerificationBadge(e.Name)]
                    },
                    new UI.Text(e.Description) { Class = "gal-card-desc" }]
            }
        ]
    };

    // The browser paints its own canvas and mirrors the accessibility tree into the DOM.
    // Keep a responsive grid, but only mount visible rows and a small buffer around them.
    readonly UI.ScrollController _catalogScroll = new();

    UI.Node VirtualCatalog() => new UI.Div
    {
        Class = "gal-page gal-page-padded gal-catalog-page", OnKeyDown = CatalogKeyDown,
        Children = [
            new UI.Text("所有控件") { Class = "gal-title" },
            new UI.Text($"{SortedCatalog.Length} 个示例") { Class = "gal-muted" },
            new UI.Text(GalleryVerification.Legend) { Class = "gal-muted gal-verification-legend" },
            new VirtualizingUniformGrid
            {
                Class = "gal-catalog-grid", AriaLabel = "可滚动的控件列表",
                Height = null, ItemWidth = 300, ItemHeight = 116, Spacing = 12, Overscan = 1,
                ItemsSource = SortedCatalog, ScrollController = _catalogScroll,
                ItemKey = item => (GalleryEntry)item!,
                ItemTemplate = item => Card((GalleryEntry)item!)
            }
        ]
    };


    void CatalogKeyDown(UI.KeyEvent key)
    {
        if (key.DefaultPrevented || key.HasPrimaryModifier) return;
        var viewport = _catalogScroll.ViewportSize.Height;
        if (viewport <= 0) return;
        var page = Math.Max(116, viewport - 116);
        double? offset = key.Key switch
        {
            "Home" => 0,
            "End" => _catalogScroll.MaxOffset.Y,
            "PageUp" => _catalogScroll.OffsetY - page,
            "PageDown" => _catalogScroll.OffsetY + page,
            "ArrowUp" => _catalogScroll.OffsetY - 48,
            "ArrowDown" => _catalogScroll.OffsetY + 48,
            _ => null
        };
        if (offset is not { } y) return;
        key.PreventDefault();
        _ = _catalogScroll.ScrollTo(0, y);
    }

    static UI.Node? VerificationBadge(string controlId)
    {
        var status = GalleryVerification.ForOriginal(controlId);
        return GalleryVerification.Label(status) is { } label
            ? new UI.Text(label) { Class = "gal-verification-badge", Attributes = { ["aria-label"] = GalleryVerification.Description(status) } }
            : null;
    }

    UI.Node ListPage(string heading, IEnumerable<GalleryEntry> entries, bool isCategory = false)
    {
        var items = entries.ToArray();
        return new UI.Div
        {
            Class = isCategory ? "gal-page gal-page-padded gal-category-page" : "gal-page gal-page-padded",
            Children = [new UI.Div
            {
                Class = "gal-stack", Children = [
                    new UI.Text(heading) { Class = "gal-title" },
                    isCategory ? null : new UI.Text($"{items.Length} 个示例") { Class = "gal-muted" },
                    !isCategory && items.Length > 0 ? new UI.Text(GalleryVerification.Legend) { Class = "gal-muted gal-verification-legend" } : null,
                    items.Length == 0 ? new UI.Text("没有找到匹配的示例。试试控件名、分类或描述中的关键词。") : Cards(items)
                ]
            }]
        };
    }

    UI.Node Home()
    {
        bool favorites = _favoritesTab.Value;
        UI.Button Pill(string text, bool value)
        {
            var icon = new AnimatedIcon(value
                ? AnimatedVisualSource.AnimatedSettingsVisualSource
                : AnimatedVisualSource.AnimatedGlobalNavigationButtonVisualSource) { Size = 16 };
            return new UI.Button
            {
                Class = "gal-pill" + (favorites == value ? " gal-active" : ""),
                Attributes = { ["aria-pressed"] = favorites == value ? "true" : "false" },
                OnClick = _ => _favoritesTab.Value = value,
                AriaLabel = text,
                OnPointerEnter = _ => icon.SetState("PointerOver"),
                OnPointerLeave = _ => icon.SetState("Normal"),
                OnPointerDown = _ => icon.SetState("Pressed"),
                OnPointerUp = _ => icon.SetState("PointerOver"),
                Children = [icon, new UI.Text(text)]
            };
        }

        var tiles = new (string Title, string Description, string Glyph, Action Run)[]
        {
            ("入门", "了解 AwAUI 原生 Fluent 组件。", "\uE82D", () => Open(new(Page.QuickStart))),
            ("设计", "颜色、排版、材质与动效规范。", "\uED5E", () => Open(new(Page.Category, "设计"))),
            ("动画", "过渡曲线与逐帧矢量图标。", "\uE945", () => Open(new(Page.Category, "动画"))),
            ("形状", "路径、几何与原生矢量绘制。", "\uE790", () => Open(new(Page.Category, "形状"))),
        };

        var recent = _history.Recent.ToArray();
        var updated = GalleryCatalog.All
            .OrderByDescending(e => e.Category is "动画" or "设计")
            .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase).Take(6).ToArray();

        UI.Node Body() => favorites
            ? Favorites()
            : new UI.Div
            {
                Class = "gal-sections", Children = [
                    recent.Length == 0 ? null : new UI.Text("最近访问") { Class = "gal-heading" },
                    recent.Length == 0 ? null : Cards(recent, singleRow: true),
                    new UI.Text("新增和更新") { Class = "gal-heading" },
                    Cards(updated)
                ]
            };

        return new UI.Div
        {
            Class = "gal-page", Children = [
                new UI.Div
                {
                    Class = "gal-home-header", Children = [
                        new UI.Div
                        {
                            Class = "gal-hero-backdrop",
                            Attributes = { ["aria-hidden"] = "true" },
                            Children = [
                                Banner(dark: false),
                                Banner(dark: true),
                                new UI.Div { Class = "gal-hero-fade" },
                                new UI.Div { Class = "gal-hero-bottom-fade" }
                            ]
                        },
                        new UI.Div
                        {
                            Class = "gal-hero", Children = [
                                new UI.Div
                                {
                                    Class = "gal-hero-copy", Children = [
                                        new UI.Text("AwAUI · 原生 Fluent 组件") { Class = "gal-hero-kicker" },
                                        new UI.Text("AwA.FluentUI Gallery") { Class = "gal-hero-title" },
                                        new UI.Text($"浏览 {_categories.Length} 个分类、{GalleryCatalog.All.Count} 个原生示例，全部由 AwAUI 绘制。") { Class = "gal-hero-intro" },
                                        new UI.Button
                                        {
                                            Class = "gal-hero-cta", AriaLabel = "快速开始",
                                            OnClick = _ => Open(new(Page.QuickStart)),
                                            Children = [new UI.Text("快速开始"), Symbol("\uE72A")]
                                        }
                                    ]
                                }
                            ]
                        },
                        new UI.Div
                        {
                            Class = "gal-tiles", Children = [.. tiles.Select(t => new UI.Button
                            {
                                Key = t.Title, Class = "gal-tile", OnClick = _ => t.Run(), Children = [
                                    new UI.Text(t.Glyph) { Class = "gal-symbol gal-tile-icon" },
                                    new UI.Text(t.Title) { Class = "gal-tile-title" },
                                    new UI.Text(t.Description) { Class = "gal-tile-desc" },
                                    new UI.Text("\uE8A7") { Class = "gal-symbol gal-tile-link" }
                                ]
                            })]
                        }
                    ]
                },
                new UI.Div { Class = "gal-filters", Children = [Pill("最近", false), Pill("收藏", true)] },
                Body()
            ]
        };
    }

    UI.Node Favorites() => _history.Favorites.Count == 0
        ? new UI.Div
        {
            Class = "gal-empty", Children = [
                Symbol("\uE734"), new UI.Text("还没有收藏的示例") { Class = "gal-heading" },
                new UI.Text("在示例页选择星标，即可在这里快速访问。") { Class = "gal-muted" }]
        }
        : new UI.Div { Class = "gal-sections", Children = [Cards(_history.Favorites)] };

    UI.Node Detail(GalleryEntry entry)
    {
        var favorite = _history.Favorites.Contains(entry);
        return new UI.Div
        {
            Class = "gal-page gal-page-padded",
            Children = [new UI.Div
            {
                Class = "gal-stack", Children = [
                    new UI.Text(entry.Category) { Class = "gal-muted" },
                    new UI.Div
                    {
                        Class = "gal-row", Children = [
                            new UI.Text(entry.Name) { Class = "gal-title" },
                            VerificationBadge(entry.Name),
                            new UI.Div { Class = "gal-spacer" },
                            ActionButton(favorite ? "取消收藏" : "添加到收藏", favorite ? "\uE735" : "\uE734", () =>
                            {
                                _history.Toggle(entry);
                                Invalidate();
                            }, "gal-action gal-icon-button")
                        ]
                    },
                    new UI.Text(entry.Description) { Class = "gal-muted" },
                    new UI.Text("交互示例") { Class = "gal-heading" },
                    new UI.Div { Class = "gal-example", Children = [new GalleryPreview(entry)] },
                    new GallerySource(entry.Code, "C# Build() 示例代码"),
                    entry.MarkupCode is { Length: > 0 } markup
                        ? new GallerySource(markup, ".awaui 示例代码")
                        : null,
                    ApiCard(entry.Name),
                    new UI.Button("← 返回") { Class = "gal-crumb", OnClick = _ => Go(_back, _forward), Disabled = _back.Count == 0 }
                ]
            }]
        };
    }

    /// <summary>
    /// A short reference for newcomers: the properties this control declares itself, plus the constructor
    /// shape. The full surface (inherited layout/typography props) is documented in the docs site.
    /// </summary>
    UI.Node ApiCard(string name)
    {
        var members = GalleryApi.Members(name);
        int total = GalleryApi.MemberCount(name);
        if (members.Count == 0) return new UI.Div();
        return new UI.Div
        {
            Class = "gal-stack",
            Children = [
                new UI.Text("常用 API") { Class = "gal-heading" },
                new UI.Text("构造：") { Class = "gal-muted" },
                new UI.Div { Class = "gal-code-inline", Children = [new UI.Text(GalleryApi.Usage(name))] },
                new UI.Text($"这个控件自己有 {total} 个可写属性，下面是最常用的 {members.Count} 个：") { Class = "gal-muted" },
                new UI.Div
                {
                    Class = "gal-api-grid",
                    Children = [.. members.Select(m => new UI.Div
                    {
                        Class = "gal-api-row",
                        Children = [
                            new UI.Text(m.Name) { Class = "gal-api-name" },
                            new UI.Text(m.Type) { Class = "gal-api-type" }
                        ]
                    })]
                },
                new UI.Text("所有属性都可以直接写在对象初始化器里，例如 new Button { Content = \"保存\", IsAccent = true }。") { Class = "gal-muted" }
            ]
        };
    }
}
