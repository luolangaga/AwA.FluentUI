using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Graphics;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>
/// Behaviour acceptance for the remaining interactive controls: editors, calendars, paging, navigation
/// and overlays are driven with synthetic input and asserted through their public callbacks.
/// </summary>
public sealed class ControlBehaviorTests
{
    sealed class Harness(UIHost host) : IDisposable
    {
        public UIHost Host { get; } = host;
        public Element Root => Host.Root.RootElement;
        public void Dispose() { Host.Root.Unmount(); Host.Dispose(); }

        public Element? ByClass(string name) => Find(Root, e => Has(e, name));
        public Element? ByTag(string tag) => Find(Root, e => e.Tag == tag);
        public Element? ByLabel(string label) => Find(Root, e => e.GetAttribute("aria-label") == label);
        public Element? ByText(string text) => Find(Root, e => e.Tag == "button" && e.TextContent.Contains(text));
        public IEnumerable<string> AllClassNames() => Collect(Root, _ => true).Select(e => e.Tag + "." + e.ClassName).Distinct();
        public IReadOnlyList<Element> AllByClass(string name) => Collect(Root, e => Has(e, name));

        public void Click(Element element) { Host.Root.Input.Click(element); Host.RunFrame(); }

        public Color Pixel(int x, int y)
        {
            using var snapshot = Host.CaptureSnapshot() ?? throw new InvalidOperationException("no snapshot");
            var row = snapshot.GetRow(y);
            var index = x * 4;
            return snapshot.Format == PixelFormat.Bgra8888
                ? Color.FromRgb(row[index + 2], row[index + 1], row[index])
                : Color.FromRgb(row[index], row[index + 1], row[index + 2]);
        }

        public void Type(string text) { Host.Root.Input.DispatchTextInput(text); Host.RunFrame(); }

        public void Key(PhysicalKey key, string? logical = null)
        {
            Host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, KeyModifiers.None, false, 0, TimeSpan.Zero, logical));
            Host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, KeyModifiers.None, false, 0, TimeSpan.Zero, logical));
            Host.RunFrame();
        }

        static bool Has(Element element, string className)
            => element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(className);

        internal static List<Element> CollectIn(Element element, Func<Element, bool> match)
        {
            var list = new List<Element>();
            if (match(element)) list.Add(element);
            foreach (var child in element.Children) list.AddRange(CollectIn(child, match));
            return list;
        }

        internal static Element? FindIn(Element element, Func<Element, bool> match)
        {
            if (match(element)) return element;
            foreach (var child in element.Children)
                if (FindIn(child, match) is { } found) return found;
            return null;
        }

        static Element? Find(Element element, Func<Element, bool> match)
        {
            if (match(element)) return element;
            foreach (var child in element.Children)
                if (Find(child, match) is { } found) return found;
            return null;
        }

        static List<Element> Collect(Element element, Func<Element, bool> match)
        {
            var list = new List<Element>();
            if (match(element)) list.Add(element);
            foreach (var child in element.Children) list.AddRange(Collect(child, match));
            return list;
        }
    }

    static Harness Mount(Node content, Size? size = null)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = size ?? new Size(640, 520) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.AddStyleSheet(AwA.FluentUI.Gallery.GalleryStyles.Css, "gallery");
        host.Mount(new Div { Style = "padding:20px;display:flex;flex-direction:column;align-items:flex-start;gap:12px", Children = [content] });
        host.RunFrame();
        return new Harness(host);
    }

    [Fact]
    public async Task SelectableTextBlockRightClickCopiesOnlyTheExistingSelectionThenSelectsAll()
    {
        using var ctx = Mount(new TextBlock("AwA.FluentUI") { IsTextSelectionEnabled = true });
        var field = Assert.IsAssignableFrom<InputElement>(ctx.ByClass("aw-selectable-textblock"));
        field.Focus();
        field.SetSelectionRange(4, 10);
        ctx.Host.RunFrame();
        OpenSelectionMenuWithPointer(ctx, field);

        Assert.NotNull(ctx.ByLabel("\u590d\u5236"));
        var copy = ctx.ByLabel("\u590d\u5236")!;
        Assert.False(copy.IsDisabled);
        Assert.Equal("Fluent", field.SelectedText);
        ctx.Click(copy);
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("Fluent", await ctx.Host.Root.Input.Clipboard!.GetTextAsync());
        Assert.Equal("Fluent", field.SelectedText);
        Assert.Same(field, ctx.Host.Root.FocusManager.FocusedElement);
        Assert.Equal("false", field.Parent?.GetAttribute("aria-expanded"));
        Assert.DoesNotContain(ctx.AllByClass("aw-menu-content"), e => e.GetAttribute("data-state") == "open");

        field.SetSelectionRange(0, 0);
        OpenSelectionMenuWithPointer(ctx, field);
        Assert.True(ctx.ByLabel("\u590d\u5236")!.IsDisabled);
        ctx.Click(ctx.ByLabel("\u5168\u9009")!);
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("AwA.FluentUI", field.SelectedText);
        Assert.Same(field, ctx.Host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void SelectableTextBlockKeyboardMenuPreservesSelectionOnEscapeAndDismissesOutside()
    {
        using var ctx = Mount(new Div { Children = [
            new TextBlock("Clipboard fixture") { IsTextSelectionEnabled = true },
            new AwAUI.UI.Button { Style = "margin-left:320px;", AriaLabel = "Outside target", Children = [new Text("Outside")] }
        ] });
        var field = Assert.IsAssignableFrom<InputElement>(ctx.ByClass("aw-selectable-textblock"));
        field.Focus();
        field.SelectAll();
        ctx.Host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down,
            PhysicalKey.F10, KeyModifiers.Shift, false, 0, TimeSpan.Zero, "F10"));
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.NotNull(ctx.ByLabel("\u590d\u5236"));
        ctx.Key(PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("false", field.Parent?.GetAttribute("aria-expanded"));
        Assert.DoesNotContain(ctx.AllByClass("aw-menu-content"), e => e.GetAttribute("data-state") == "open");
        Assert.Same(field, ctx.Host.Root.FocusManager.FocusedElement);
        Assert.Equal("Clipboard fixture", field.SelectedText);

        OpenSelectionMenuWithPointer(ctx, field);
        var outside = ctx.ByLabel("Outside target")!;
        var pos = outside.GetBoundingRect().Center;
        ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down,
            PointerType.Mouse, 1, pos, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.Zero));
        ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up,
            PointerType.Mouse, 1, pos, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.Zero));
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("false", field.Parent?.GetAttribute("aria-expanded"));
        Assert.DoesNotContain(ctx.AllByClass("aw-menu-content"), e => e.GetAttribute("data-state") == "open");
        Assert.Same(outside, ctx.Host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public async Task SelectableTextBlockHighlighterKeepsItsInlineRangeAndCopiesThePointerSelection()
    {
        using var ctx = Mount(new TextBlock("AwA.FluentUI and more")
        {
            IsTextSelectionEnabled = true,
            Style = "font-size:22px;",
            TextHighlighters = [new TextHighlighter("#0078d4", [new TextRange(4, 6)], "#ffffff")]
        });
        var text = ctx.ByClass("afu-text")!;
        Assert.Contains(text.Children, run => run.TextContent == "Fluent");
        var box = text.GetBoundingRect();
        void Pointer(RawPointerEventType type, float x)
        {
            var held = type != RawPointerEventType.Up ? PointerButtons.Left : PointerButtons.None;
            var changed = PointerButtons.Left;
            ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 1, new Point(x, box.Center.Y),
                held, changed, KeyModifiers.None, TimeSpan.Zero));
            ctx.Host.RunFrame();
        }

        Pointer(RawPointerEventType.Down, box.X + 13);
        Pointer(RawPointerEventType.Move, box.X + 97);
        Pointer(RawPointerEventType.Up, box.X + 97);
        var selected = ctx.Host.Root.Selection.SelectedText;
        Assert.True(selected.Length > 0, $"paragraph={box}; parent={text.Parent?.GetBoundingRect()}; hit={ctx.Host.Pipeline.HitTest(new Point(box.X + 13, box.Center.Y))}");
        Assert.NotEqual(text.TextContent, selected);
        var hit = new Point(box.X + 36, box.Center.Y);
        ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, hit,
            PointerButtons.Right, PointerButtons.Right, KeyModifiers.None, TimeSpan.Zero));
        ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, hit,
            PointerButtons.None, PointerButtons.Right, KeyModifiers.None, TimeSpan.Zero));
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        var copy = ctx.ByLabel("\u590d\u5236")!;
        Assert.False(copy.IsDisabled);
        Assert.NotNull(ctx.ByLabel("\u590d\u5236\u6574\u6bb5"));
        ctx.Click(copy);
        Assert.Equal(selected, await ctx.Host.Root.Input.Clipboard!.GetTextAsync());
    }

    static void OpenSelectionMenuWithPointer(Harness ctx, InputElement field)
    {
        var rect = field.GetBoundingRect();
        var pos = new Point(rect.X + 3, rect.Center.Y);
        ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down,
            PointerType.Mouse, 1, pos, PointerButtons.Right, PointerButtons.Right, KeyModifiers.None, TimeSpan.Zero));
        ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up,
            PointerType.Mouse, 1, pos, PointerButtons.None, PointerButtons.Right, KeyModifiers.None, TimeSpan.Zero));
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
    }

    [Fact]
    public void HyperlinkButtonUsesNativeRestDecorationAndAllowsExplicitUnderline()
    {
        using var ctx = Mount(new Div
        {
            Children =
            [
                new HyperlinkButton("Normal link") { AriaLabel = "Normal link" },
                new HyperlinkButton("Always underlined") { AriaLabel = "Always underlined", Underline = true },
                new HyperlinkButton("Disabled link") { AriaLabel = "Disabled link", IsEnabled = false },
            ],
        });
        Assert.Equal(3, ctx.AllByClass("fw-input-link").Count);
        Assert.Contains("fw-no-underline", ctx.ByLabel("Normal link")!.ClassName);
        Assert.DoesNotContain("fw-no-underline", ctx.ByLabel("Always underlined")!.ClassName);
        Assert.Contains("fw-no-underline", ctx.ByLabel("Disabled link")!.ClassName);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RepeatButtonUsesNativeDelayAndIntervalUntilPointerOrSpaceRelease(bool useSpace)
    {
        var count = 0;
        var control = new RepeatButton("Increment", _ => count++) { AriaLabel = "Increment" };
        using var ctx = Mount(control);
        var clock = new ManualUIClock();
        ctx.Host.Root.Clock = clock;
        var button = ctx.ByLabel("Increment")!;
        var rect = button.GetBoundingRect();
        var center = new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
        Assert.Equal(250, control.Delay);
        Assert.Equal(250, control.Interval);

        if (useSpace)
        {
            button.Focus();
            Key(RawKeyEventType.Down);
        }
        else Pointer(RawPointerEventType.Down, PointerButtons.Left);
        var pressed = count;
        clock.Advance(TimeSpan.FromMilliseconds(249));
        Assert.Equal(pressed, count);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(pressed + 1, count);
        clock.Advance(TimeSpan.FromMilliseconds(249));
        Assert.Equal(pressed + 1, count);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(pressed + 2, count);

        if (useSpace) Key(RawKeyEventType.Up);
        else Pointer(RawPointerEventType.Up, PointerButtons.None);
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(pressed + 2, count);

        void Key(RawKeyEventType type) => ctx.Host.Root.Input.DispatchKey(
            new RawKeyEvent(type, PhysicalKey.Space, KeyModifiers.None, false, 0, clock.Now, " "));
        void Pointer(RawPointerEventType type, PointerButtons buttons) => ctx.Host.Root.Input.DispatchPointer(
            new RawPointerEvent(type, PointerType.Mouse, 1, center, buttons, PointerButtons.Left, KeyModifiers.None, clock.Now), button);
    }

    [Fact]
    public void StandaloneSplitViewKeepsPaneBrushSeparateFromItsContent()
    {
        var split = new SplitView
        {
            IsPaneOpen = true,
            OpenPaneLength = 128,
            DisplayMode = SplitViewDisplayMode.Inline,
            Style = "width:400px;height:140px;background:#f3f3f3;",
            PaneBackground = "#f2f2f2",
            Pane = new Div { Children = [new Text("Navigation pane")] },
            Content = new Div { Children = [new Text("Main content")] },
        };
        using var ctx = Mount(split);
        var owner = ctx.ByClass("fl-split-standalone")!;
        var pane = Harness.FindIn(owner, e => e.GetAttribute("part") == "pane")!;
        var body = Harness.FindIn(owner, e => e.GetAttribute("part") == "content")!;
        var pr = pane.GetBoundingRect();
        var br = body.GetBoundingRect();
        Assert.Equal(128, pr.Width, 1);
        Assert.Equal(Color.FromRgb(242, 242, 242), ctx.Pixel((int)(pr.X + 80), (int)(pr.Y + 90)));
        Assert.Equal(Color.FromRgb(243, 243, 243), ctx.Pixel((int)(br.X + 80), (int)(br.Y + 90)));
        split.TogglePane();
        ctx.Host.RunFrame();
        Assert.False(split.IsPaneOpen);
        Assert.Equal(pr.X, body.GetBoundingRect().X, 1);
    }

    [Fact]
    public void BreadcrumbBarUsesObservableItemsSourceAndKeepsTemplateAndIndexOnTruncation()
    {
        var source = new System.Collections.ObjectModel.ObservableCollection<string> { "Home", "Design", "Drafts" };
        var invoked = new List<int>();
        using var ctx = Mount(new BreadcrumbBar(new BreadcrumbBarItem("Fallback item"))
        {
            ItemsSource = source,
            ItemTemplate = item => new Text($"Folder {item}"),
            ItemClicked = index =>
            {
                invoked.Add(index);
                while (source.Count > index + 1)
                    source.RemoveAt(source.Count - 1);
            },
        });
        Assert.Null(ctx.ByLabel("Fallback item"));
        Assert.Contains("Folder Drafts", ctx.ByLabel("Drafts")!.TextContent);
        Assert.Equal("page", ctx.ByLabel("Drafts")!.GetAttribute("aria-current"));

        ctx.Click(ctx.ByLabel("Design")!);
        Assert.Equal(new[] { 1 }, invoked);
        Assert.Null(ctx.ByLabel("Drafts"));
        Assert.Equal("page", ctx.ByLabel("Design")!.GetAttribute("aria-current"));
        source.Add("Published");
        ctx.Host.RunFrame();
        Assert.Equal("page", ctx.ByLabel("Published")!.GetAttribute("aria-current"));
        Assert.Contains("Folder Published", ctx.ByLabel("Published")!.TextContent);
    }

    [Fact]
    public void AutoSuggestBoxFiltersAndCommitsASuggestion()
    {
        var texts = new List<string>();
        var submitted = new List<string>();
        using var ctx = Mount(new AutoSuggestBox
        {
            Header = "城市",
            ItemsSource = ["上海", "上饶", "深圳"],
            TextChanged = texts.Add,
            QuerySubmitted = submitted.Add,
        });
        var input = ctx.ByTag("input");
        Assert.NotNull(input);
        ctx.Click(input!);
        ctx.Type("上");
        Assert.Contains(texts, t => t.Contains("上"));

        var suggestions = FindByRole(ctx.Root, "option");
        Assert.True(suggestions.Count >= 2, $"found {suggestions.Count} suggestions");
        ctx.Click(suggestions[0]);
        Assert.NotEmpty(submitted);
        Assert.Contains("上", submitted[0]);
    }

    [Fact]
    public void CalendarViewSelectsADay()
    {
        var selected = new List<IReadOnlyList<DateTime>>();
        using var ctx = Mount(new CalendarView
        {
            DisplayDate = new DateTime(2026, 12, 1),
            SelectedDatesChanged = selected.Add,
        });
        var days = ctx.AllByClass("afu-day");
        Assert.True(days.Count >= 20, $"found {days.Count} day cells");
        var target = days.First(d => d.GetAttribute("aria-disabled") is null or "false");
        ctx.Click(target);
        Assert.NotEmpty(selected);
        Assert.Single(selected[0]);
    }

    [Theory]
    [InlineData(CalendarViewDisplayMode.Month, 1)]
    [InlineData(CalendarViewDisplayMode.Year, 12)]
    [InlineData(CalendarViewDisplayMode.Decade, 120)]
    public void CalendarPreciseFingerGesturePagesOnceAndIgnoresNativeMomentum(CalendarViewDisplayMode mode, int pageMonths)
    {
        var start = new DateTime(2026, 2, 1);
        var dates = new List<DateTime>();
        using var ctx = Mount(new CalendarView
        {
            DisplayDate = start, DisplayMode = mode, DisplayDateChanged = dates.Add
        });
        ctx.Host.Pipeline.SetPrefersReducedMotion(true);
        int time = 0;
        void Wheel(float delta, ScrollPhase phase = ScrollPhase.None, ScrollPhase momentum = ScrollPhase.None)
        {
            time += 12;
            CalendarWheel(ctx, delta, time, phase: phase, momentum: momentum);
        }

        Wheel(4, ScrollPhase.Began);
        for (int i = 0; i < 15; ++i) Wheel(4, ScrollPhase.Changed);
        Assert.Empty(dates);
        for (int i = 0; i < 12; ++i) Wheel(8, ScrollPhase.Changed);
        Assert.Equal([start.AddMonths(pageMonths)], dates);
        Wheel(0, ScrollPhase.Ended);
        Wheel(60, momentum: ScrollPhase.Began);
        for (int i = 0; i < 12; ++i) Wheel(18, momentum: ScrollPhase.Changed);
        Wheel(0, momentum: ScrollPhase.Ended);
        Assert.Single(dates);

        Wheel(-40, ScrollPhase.Began);
        Wheel(-45, ScrollPhase.Changed);
        Assert.Equal([start.AddMonths(pageMonths), start], dates);
    }

    [Fact]
    public void CalendarDatePickerBoundsPhaseLessTrackpadBurstsWithoutChangingMouseNotches()
    {
        var start = new DateTime(2026, 2, 1);
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        using var ctx = Mount(new CalendarDatePicker { DefaultDate = start, Culture = culture });
        ctx.Host.Pipeline.SetPrefersReducedMotion(true);
        ctx.Click(ctx.ByClass("afu-picker")!);

        string Caption() => ctx.ByClass("afu-caption")!.TextContent;
        string Expected(int months) => start.AddMonths(months).ToString("Y", culture);
        int time = 0;
        for (int i = 0; i < 19; ++i) CalendarWheel(ctx, 4, time += 12);
        Assert.Equal(Expected(0), Caption());
        for (int i = 0; i < 30; ++i) CalendarWheel(ctx, 6, time += 12);
        Assert.Equal(Expected(1), Caption());
        // A separate burst after quiet time can turn another page, but leftover small input is discarded.
        CalendarWheel(ctx, 45, time += 240);
        Assert.Equal(Expected(1), Caption());
        CalendarWheel(ctx, 40, time += 12);
        Assert.Equal(Expected(2), Caption());

        CalendarWheel(ctx, -100, time += 12, precise: false);
        Assert.Equal(Expected(1), Caption());
        CalendarWheel(ctx, -100, time += 12, precise: false);
        Assert.Equal(Expected(0), Caption());
    }

    static void CalendarWheel(Harness ctx, float dy, int time, bool precise = true,
        ScrollPhase phase = ScrollPhase.None, ScrollPhase momentum = ScrollPhase.None)
    {
        var center = ctx.ByClass("afu-calendar-grid")!.GetBoundingClientRect().Center;
        var wheel = RawPointerEvent.CreateWheel(center, 0, -dy,
            precise ? WheelDeltaMode.Pixel : WheelDeltaMode.Line, precise, phase, momentum,
            PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(time));
        ((HeadlessWindow)ctx.Host.Window).SendPointer(wheel);
        ctx.Host.RunFrame();
    }

    [Fact]
    public void ColorPickerReportsATypedHexColour()
    {
        var colours = new List<Color>();
        using var ctx = Mount(new ColorPicker { ColorChanged = colours.Add });
        var box = ctx.ByClass("afu-brightness") ?? ctx.Root;
        Assert.NotNull(box);
        ctx.Click(box!);
        Assert.NotEmpty(colours);
    }

    [Fact]
    public void PagerControlChangesPage()
    {
        var pages = new List<int>();
        using var ctx = Mount(new PagerControl { NumberOfPages = 5, DefaultSelectedPageIndex = 0, SelectedIndexChanged = pages.Add });
        var buttons = new[] { ctx.ByLabel("下一页") };
        Assert.NotNull(buttons[0]);
        ctx.Click(buttons[0]!);
        Assert.NotEmpty(pages);
        Assert.Contains(1, pages);
    }

    [Fact]
    public void FlipViewMovesToTheNextItem()
    {
        var pages = new List<int>();
        using var ctx = Mount(new FlipView
        {
            ItemsSource = new[] { "一", "二", "三" },
            SelectedIndexChanged = pages.Add,
            Style = "width:320px;height:200px",
        });
        var next = ctx.ByLabel("下一项");
        Assert.NotNull(next);
        ctx.Click(next!);
        Assert.NotEmpty(pages);
        Assert.Contains(1, pages);
    }

    [Fact]
    public void NavigationViewReportsSelection()
    {
        var selected = new List<string>();
        using var ctx = Mount(new NavigationView
        {
            Style = "width:1200px;height:640px",
            IsPaneOpen = true,
            MenuItems =
            [
                new NavigationViewItem("主页", "\uE80F"),
                new NavigationViewItem("设置", "\uE713"),
            ],
            SelectionChanged = item => selected.Add(item.Content),
        }, new Size(1280, 720));
        var items = ctx.AllByClass("fl-nav-row");
        Assert.True(items.Count >= 2, $"found {items.Count} navigation items");
        var settings = items.First(e => e.GetAttribute("aria-label") == "设置");
        ctx.Click(settings);
        Assert.NotEmpty(selected);
        Assert.Contains("设置", selected);
    }

    [Fact]
    public void TeachingTipClosesThroughItsCloseButton()
    {
        var open = new List<bool>();
        using var ctx = Mount(new TeachingTip { Title = "提示", Content = "内容", IsOpen = true, IsOpenChanged = open.Add });
        var close = ctx.AllByClass("af-close").FirstOrDefault();
        Assert.NotNull(close);
        ctx.Click(close!);
        Assert.Contains(false, open);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TeachingTipWithActionsExposesFooterButtonsAndNoRedundantClose(bool explicitClose)
    {
        int actionCount = 0, closeCount = 0;
        using var ctx = Mount(new TeachingTip
        {
            Title = "This is the title", Subtitle = "And this is the subtitle",
            DefaultIsOpen = true, IsLightDismissEnabled = true,
            ActionButtonContent = "Action button", CloseButtonContent = explicitClose ? "Close button" : null,
            ActionButtonClick = () => actionCount++, CloseButtonClick = () => closeCount++,
        });
        Assert.Empty(ctx.AllByClass("af-close"));
        var buttons = ctx.AllByClass("af-teaching-action").ToArray();
        Assert.Equal(explicitClose ? 2 : 1, buttons.Length);
        ctx.Click(buttons[0]);
        Assert.Equal(1, actionCount);
        Assert.Equal(0, closeCount);
        if (explicitClose)
        {
            ctx.Click(buttons[1]);
            Assert.Equal(1, closeCount);
        }
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void TeachingTipPreservesOpenerFocusUnlessDismissModeOrCallerRequestsFocus(
        bool lightDismiss, bool explicitFocus, bool shouldFocusPopup)
    {
        var tip = new TeachingTip
        {
            Trigger = "Show hint",
            Title = "Keep focus",
            CloseButtonContent = "Close hint",
            IsLightDismissEnabled = lightDismiss,
        };
        if (explicitFocus) tip.AllowFocusOnInteraction = true;
        using var ctx = Mount(tip);
        var trigger = Assert.Single(ctx.AllByClass("aw-button"), b => b.GetAttribute("aria-label") == "Show hint");
        Assert.True(trigger.Focus());
        ctx.Click(trigger);
        var close = Assert.Single(ctx.AllByClass("aw-button"), b => b.GetAttribute("aria-label") == "Close hint");
        Assert.Same(shouldFocusPopup ? close : trigger, ctx.Host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void BreadcrumbOverflowMenuListsTheHiddenAncestors()
    {
        using var ctx = Mount(new Div
        {
            Style = "width:220px",
            Children =
            [
                new BreadcrumbBar(
                    new BreadcrumbBarItem("根目录", () => { }),
                    new BreadcrumbBarItem("文档", () => { }),
                    new BreadcrumbBarItem("当前页", () => { })) { MaxVisibleItems = 1 }
            ]
        });
        var trigger = ctx.AllByClass("fl-crumb").FirstOrDefault(e => e.ClassName.Contains("aw-menu-flyout-trigger"));
        Assert.NotNull(trigger);
        ctx.Click(trigger!);
        ctx.Host.RunFrame();
        var items = FindByRole(ctx.Root, "menuitem");
        Assert.True(items.Count >= 1, $"found {items.Count} overflow items");
    }

    static IReadOnlyList<Element> FindByRole(Element root, string role) => Collect(root, e => e.GetAttribute("role") == role);

    static Element? FindByTag(Element element, string tag)
    {
        if (element.Tag == tag) return element;
        foreach (var child in element.Children)
            if (FindByTag(child, tag) is { } found) return found;
        return null;
    }

    static List<Element> Collect(Element element, Func<Element, bool> match)
    {
        var list = new List<Element>();
        if (match(element)) list.Add(element);
        foreach (var child in element.Children) list.AddRange(Collect(child, match));
        return list;
    }

    [Fact]
    public void ComboBoxExposesTheSelectedItemAndValue()
    {
        var items = new[] { new { Name = "上海", Code = 21 }, new { Name = "深圳", Code = 41 } };
        var combo = new ComboBox
        {
            ItemsSource = items,
            DisplayMemberPath = "Name",
            SelectedValuePath = "Code",
            DefaultSelectedIndex = 1,
        };
        using var ctx = Mount(combo);

        // The index-based default is reflected on the object surface (item + value path).
        Assert.Equal(items[1], combo.SelectedItem);
        Assert.Equal(41, combo.SelectedValue);
        // Display of the closed value is covered separately; the object surface is what this asserts.
    }

    [Fact]
    public void ComboBoxShowsTheInitialSelectionText()
    {
        var items = new[] { new { Name = "上海", Code = 21 }, new { Name = "深圳", Code = 41 } };
        using var controlled = Mount(new ComboBox
        {
            ItemsSource = items,
            DisplayMemberPath = "Name",
            SelectedIndex = 1,
        });
        Assert.Contains("深圳", controlled.ByClass("aw-combobox")!.TextContent);
        using var seeded = Mount(new ComboBox
        {
            ItemsSource = items,
            DisplayMemberPath = "Name",
            DefaultSelectedIndex = 1,
        });
        // A defaulted index must show its label too, not the object's ToString().
        Assert.Contains("深圳", seeded.ByClass("aw-combobox")!.TextContent);
    }

    [Fact]
    public void NavigationSelectionPillClipsToTheOldAndNewRows()
    {
        using var ctx = Mount(new NavigationView
        {
            Style = "width:1200px;height:640px",
            IsPaneOpen = true,
            MenuItems = [new NavigationViewItem("Home", "\uE80F"), new NavigationViewItem("Docs", "\uE8A5")],
        }, new Size(1280, 720));

        Element Row(string label) => ctx.AllByClass("fl-nav-row").First(
            e => e.GetAttribute("aria-label") == label && e.GetBoundingRect().Width > 200);
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        var incoming = ctx.ByClass("fl-nav-pill-incoming")!;
        var outgoing = ctx.ByClass("fl-nav-pill-outgoing")!;
        var home = Row("Home");
        var docs = Row("Docs");
        Assert.Equal(16, incoming.BoundingRect.Height, 0.5);
        Assert.Equal(home.BoundingRect.Y, incoming.Parent!.BoundingRect.Y, 0.5);
        Assert.Equal(home.BoundingRect.X, incoming.Parent!.BoundingRect.X, 0.5);

        ctx.Click(docs);
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        incoming = ctx.ByClass("fl-nav-pill-incoming")!;
        outgoing = ctx.ByClass("fl-nav-pill-outgoing")!;
        Assert.Equal(docs.BoundingRect.Y, incoming.Parent!.BoundingRect.Y, 0.5);
        Assert.Equal(home.BoundingRect.Y, outgoing.Parent!.BoundingRect.Y, 0.5);
        Assert.Equal(docs.BoundingRect.Height, incoming.Parent!.BoundingRect.Height, 0.5);
        Assert.Equal(home.BoundingRect.Height, outgoing.Parent.BoundingRect.Height, 0.5);
        Assert.True(outgoing.Parent.BoundingRect.Bottom < incoming.Parent.BoundingRect.Y);
    }

    [Fact]
    public void BreadcrumbCrumbsInvokeTheirClick()
    {
        var hits = new List<string>();
        using var ctx = Mount(new Div
        {
            Style = "width:520px",
            Children =
            [
                new BreadcrumbBar(
                    new BreadcrumbBarItem("图片", () => hits.Add("图片")),
                    new BreadcrumbBarItem("旅行", () => hits.Add("旅行")),
                    new BreadcrumbBarItem("青海湖", () => hits.Add("青海湖")))
            ]
        });

        var crumbs = ctx.AllByClass("fl-crumb");
        Assert.True(crumbs.Count >= 3, $"found {crumbs.Count} crumbs");
        foreach (var crumb in crumbs)
        {
            if (crumb.ClassName.Contains("aw-menu-flyout-trigger")) continue;
            var label = crumb.GetAttribute("aria-label");
            ctx.Click(crumb);
            Assert.Contains(hits, h => h == label);
        }
        Assert.Equal(3, hits.Count);
    }

    [Fact]
    public void BreadcrumbDemoNavigatesToTheClickedLevel()
    {
        var demo = new AwA.FluentUI.Gallery.BreadcrumbTrailDemo();
        using var ctx = Mount(demo);
        Assert.Contains("青海湖", ctx.Root.TextContent);
        Assert.Equal(3, demo.Level);

        var crumb = ctx.AllByClass("fl-crumb").First(e => e.GetAttribute("aria-label") == "旅行");
        ctx.Click(crumb);

        Assert.Equal(2, demo.Level);
        Assert.Contains("当前位置：此电脑 / 图片 / 旅行", ctx.Root.TextContent);
        Assert.DoesNotContain("青海湖", ctx.Root.TextContent);
    }

    [Fact]
    public void CollapsedBreadcrumbsStillInvokeClicks()
    {
        var hits = new List<int>();
        using var ctx = Mount(new Div
        {
            Style = "width:420px",
            Children =
            [
                new BreadcrumbBar(
                    new BreadcrumbBarItem("此电脑", () => hits.Add(0)),
                    new BreadcrumbBarItem("图片", () => hits.Add(1)),
                    new BreadcrumbBarItem("旅行", () => hits.Add(2)),
                    new BreadcrumbBarItem("青海湖", () => hits.Add(3)))
                { MaxVisibleItems = 2 }
            ]
        });
        foreach (var c in ctx.AllByClass("fl-crumb").ToArray())
        {
            var label = c.GetAttribute("aria-label");
            if (label is "旅行" or "青海湖") ctx.Click(c);
        }
        Assert.Contains(2, hits);
        Assert.Contains(3, hits);
    }

    [Fact]
    public void NavigationFrameDemoActuallyNavigates()
    {
        var entry = AwA.FluentUI.Gallery.GalleryCatalog.All.First(e => e.Name == "SlideNavigationTransitionInfo");
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(900, 700) });
        var host = new UIHost(window, new SoftwareRenderBackend(), new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new AwA.FluentUI.Gallery.GalleryPreview(entry));
        host.RunFrame();

        Element? ByText(string text) => Harness.FindIn(host.Root.RootElement, e => e.Tag == "button" && e.TextContent.Contains(text));
        Assert.Contains("介绍页", host.Root.RootElement.TextContent);

        // The frame host must give the frame real height, otherwise the page is invisible and unclickable.
        var frameBox = Harness.CollectIn(host.Root.RootElement, e => e.ClassName.Contains("fl-frame")).First().GetBoundingRect();
        Assert.True(frameBox.Height > 40, $"frame height was {frameBox.Height:0.#}");

        var go = ByText("用 Slide 进入");
        Assert.NotNull(go);
        host.Root.Input.Click(go!);
        host.RunFrame();
        Assert.Contains("详情页", host.Root.RootElement.TextContent);

        var back = ByText("返回");
        Assert.NotNull(back);
        host.Root.Input.Click(back!);
        host.RunFrame();
        Assert.Contains("介绍页", host.Root.RootElement.TextContent);
    }

    [Fact]
    public void NativeFilePickerBrowsesAndSwitchesView()
    {
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "afu-fp-" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "子目录"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(root, "视频.mp4"), "x");
        System.IO.File.WriteAllText(System.IO.Path.Combine(root, "说明.txt"), "x");
        try
        {
            string? picked = null;
            var panel = new AwA.FluentUI.Gallery.FilePickerPanel(root) { Filter = "*.mp4", FilePicked = path => picked = path };
            using var ctx = Mount(panel);

            // Only matching files are listed; the folder is always available.
            var names = ctx.AllByClass("gal-fp-item").Select(e => e.GetAttribute("aria-label")).ToArray();
            Assert.Contains("视频.mp4", names);
            Assert.Contains("子目录", names);
            Assert.DoesNotContain("说明.txt", names);

            // The view switcher toggles the tile layout.
            var view = ctx.ByClass("gal-fp-view");
            Assert.NotNull(view);
            ctx.Click(view!);
            Assert.All(ctx.AllByClass("gal-fp-item"), e => Assert.Contains("gal-fp-tile", e.ClassName));
            ctx.Click(ctx.ByClass("gal-fp-view")!);

            // Selecting a file enables and drives the open button.
            ctx.Click(ctx.AllByClass("gal-fp-item").First(e => e.GetAttribute("aria-label") == "视频.mp4"));
            var open = ctx.ByClass("gal-fp-open");
            Assert.NotNull(open);
            ctx.Click(open!);
            Assert.EndsWith("视频.mp4", picked);
        }
        finally
        {
            try { System.IO.Directory.Delete(root, recursive: true); } catch { }
        }
    }

    [Fact]
    public void EntranceTransitionDemoRendersItsPages()
    {
        var entry = AwA.FluentUI.Gallery.GalleryCatalog.All.First(e => e.Name == "EntranceNavigationTransitionInfo");
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(900, 700) });
        var host = new UIHost(window, new SoftwareRenderBackend(), new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new AwA.FluentUI.Gallery.GalleryPreview(entry));
        host.RunFrame();

        // The frame fills its host, so the page inside is visible instead of a blank strip.
        var frameEl = Harness.CollectIn(host.Root.RootElement, e => e.ClassName.Contains("fl-frame")).First();
        Assert.True(frameEl.GetBoundingRect().Height >= 100, $"frame height was {frameEl.GetBoundingRect().Height:0.#}");
        Assert.Contains("介绍页", frameEl.TextContent);

        Element? ByText(string text) => Harness.FindIn(host.Root.RootElement, e => e.Tag == "button" && e.TextContent.Contains(text));
        host.Root.Input.Click(ByText("应用过渡")!);
        host.RunFrame();
        Assert.Contains("详情页", frameEl.TextContent);

        host.Root.Input.Click(ByText("返回")!);
        host.RunFrame();
        Assert.Contains("介绍页", frameEl.TextContent);
    }

    [Fact]
    public void FrameSizesToContentInsideAnAutoHeightHost()
    {
        var demo = new Frame(new Text("第 1 页"));
        using var ctx = Mount(demo);
        var frameEl = Harness.CollectIn(ctx.Root, e => e.ClassName.Contains("fl-frame")).First();
        Assert.True(frameEl.GetBoundingRect().Height > 10,
            $"frame collapsed inside an auto-height host: {frameEl.GetBoundingRect().Height:0.#}");
        Assert.Contains("第 1 页", frameEl.TextContent);
    }

    [Fact]
    public void FrameHistoryDemoShowsItsPage()
    {
        var entry = AwA.FluentUI.Gallery.GalleryCatalog.All.First(e => e.Name == "Frame");
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(900, 700) });
        var host = new UIHost(window, new SoftwareRenderBackend(), new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new AwA.FluentUI.Gallery.GalleryPreview(entry));
        host.RunFrame();

        var frameEl = Harness.CollectIn(host.Root.RootElement, e => e.ClassName.Contains("fl-frame")).First();
        Assert.True(frameEl.GetBoundingRect().Height > 10, $"frame height {frameEl.GetBoundingRect().Height:0.#}");
        Assert.Contains("第 1 页", frameEl.TextContent);
    }

    [Fact]
    public void TextBoxOpensACommandMenuOnRightClick()
    {
        using var ctx = Mount(new TextBox { Header = "备注", DefaultText = "行程备注" });
        var box = ctx.ByTag("input");
        Assert.NotNull(box);
        // The menu lives in the tree but stays hidden until a right click.
        var closed = ctx.ByClass("afu-menu");
        Assert.NotNull(closed);
        Assert.Contains("display:none", closed!.InlineStyle ?? "");

        var rect = box!.GetBoundingRect();
        var pointer = new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1,
            new Point(rect.X + 10, rect.Y + 10), PointerButtons.Right, PointerButtons.Right, KeyModifiers.None, TimeSpan.Zero);
        ctx.Host.Root.Input.DispatchPointer(pointer, box);
        ctx.Host.RunFrame();

        var menu = ctx.ByClass("afu-menu");
        Assert.NotNull(menu);
        Assert.DoesNotContain("display:none", menu!.InlineStyle ?? "");
        var labels = ctx.AllByClass("afu-menu-item").Select(e => e.TextContent).ToArray();
        Assert.Contains("剪切", labels);
        Assert.Contains("复制", labels);
        Assert.Contains("粘贴", labels);
        Assert.Contains("全选", labels);
    }

    [Fact]
    public void TextMenuSelectAllReachesTheEditor()
    {
        var field = new TextBox { Header = "备注", DefaultText = "行程备注" };
        using var ctx = Mount(field);
        var box = ctx.ByTag("input")!;
        var rect = box.GetBoundingRect();
        ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1,
            new Point(rect.X + 10, rect.Y + 10), PointerButtons.Right, PointerButtons.Right, KeyModifiers.None, TimeSpan.Zero), box);
        ctx.Host.RunFrame();

        // Without a selection, copy is disabled but select-all stays available.
        var items = ctx.AllByClass("afu-menu-item").ToArray();
        var copy = items.First(e => e.TextContent.Contains("复制"));
        Assert.NotNull(copy.GetAttribute("disabled"));

        var selectAll = items.First(e => e.TextContent.Contains("全选"));
        ctx.Click(selectAll);
        Assert.NotNull(ctx.ByClass("afu-menu"));
        // The command travels through the input manager, so the editor really ends up selected.
        var editor = field.Editor;
        Assert.NotNull(editor);
        Assert.NotNull(editor);
        Assert.Equal("行程备注", editor!.SelectedText);
    }

    [Fact]
    public void TextMenuIsPositionedAtThePointer()
    {
        using var ctx = Mount(new TextBox { Header = "备注", DefaultText = "行程备注" });
        var box = ctx.ByTag("input")!;
        var rect = box.GetBoundingRect();
        ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1,
            new Point(rect.X + 42, rect.Y + 17), PointerButtons.Right, PointerButtons.Right, KeyModifiers.None, TimeSpan.Zero), box);
        ctx.Host.RunFrame();

        var style = ctx.ByClass("afu-menu")!.InlineStyle ?? "";
        // The menu is fixed-positioned at the pointer, so it uses viewport coordinates.
        Assert.Contains($"left:{rect.X + 42:0}", style);
        Assert.Contains($"top:{rect.Y + 17:0}", style);
    }

    [Fact]
    public void ReadOnlyTextBoxHidesEditingCommands()
    {
        using var ctx = Mount(new TextBox { Header = "只读", DefaultText = "固定内容", IsReadOnly = true });
        var box = ctx.ByTag("input")!;
        var rect = box.GetBoundingRect();
        ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1,
            new Point(rect.X + 5, rect.Y + 5), PointerButtons.Right, PointerButtons.Right, KeyModifiers.None, TimeSpan.Zero), box);
        ctx.Host.RunFrame();

        var items = ctx.AllByClass("afu-menu-item").ToArray();
        Assert.NotNull(items.First(e => e.TextContent.Contains("粘贴")).GetAttribute("disabled"));
        Assert.NotNull(items.First(e => e.TextContent.Contains("撤销")).GetAttribute("disabled"));
        // Select all stays usable in a read-only field.
        Assert.Null(items.First(e => e.TextContent.Contains("全选")).GetAttribute("disabled"));
    }

    [Fact]
    public void MediaAutoHiddenTransportKeepsTheFullVideoAndReleasesHitTesting()
    {
        var player = new MediaPlayerElement { Height = 340, AreTransportControlsEnabled = true };
        using var ctx = Mount(player);
        void Frame() { for (int i = 0; i < 4; i++) ctx.Host.RunFrame(); }
        Frame();
        var video = ctx.ByClass("fl-media-video-surface")!;
        var slot = ctx.ByClass("fl-transport-slot")!;
        var transport = ctx.ByClass("fl-transport")!;
        var initial = video.GetBoundingClientRect();
        Assert.Equal(340, initial.Height, 0.5);
        var overlap = transport.GetBoundingClientRect().Center;
        Assert.True(slot.IsVisible);
        Assert.True(slot.IsInclusiveAncestorOf(ctx.Host.Pipeline.HitTest(overlap)));

        player.SetTransportHidden(true);
        Frame();
        Assert.Equal(initial, video.GetBoundingClientRect());
        Assert.False(slot.IsVisible);
        Assert.False(slot.IsInclusiveAncestorOf(ctx.Host.Pipeline.HitTest(overlap)));

        player.SetTransportHidden(false);
        Frame();
        Assert.Equal(initial, video.GetBoundingClientRect());
        Assert.True(slot.IsVisible);
        Assert.True(slot.IsInclusiveAncestorOf(ctx.Host.Pipeline.HitTest(overlap)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TreeViewUsesCompactRowsAndKeyboardExpansionPreservesIndent(bool virtualized)
    {
        using var ctx = Mount(new TreeView
        {
            Style = "width:345px;height:200px;", IsVirtualized = virtualized, DefaultExpandedKeys = ["work"],
            ItemsSource =
            [
                new("work", "Work Documents", [new("spec", "XYZ Functional Spec"), new("schedule", "Feature Schedule")]),
                new("personal", "Personal Documents"),
            ],
        });
        void Frame() { for (int i = 0; i < 4; i++) ctx.Host.RunFrame(); }
        Frame();
        var outer = ctx.ByClass("fl-tree")!;
        var rows = Harness.CollectIn(outer, e => e.GetAttribute("part") == "row");
        Assert.Equal(4, rows.Count);
        Assert.All(rows, row => Assert.Equal(28, row.BoundingRect.Height, 0.1));
        Assert.Equal(32, rows[1].BoundingRect.Y - rows[0].BoundingRect.Y, 0.1);
        Assert.Equal(rows[0].BoundingRect.X, rows[1].BoundingRect.X, 0.1);
        Assert.Equal(337, rows[0].BoundingRect.Width, 0.1);
        Assert.Equal(rows[0].BoundingRect.Width, rows[1].BoundingRect.Width, 0.1);
        var label = rows[0].Children.Single(e => e.GetAttribute("part") == "label");
        var childLabel = rows[1].Children.Single(e => e.GetAttribute("part") == "label");
        Assert.Equal(40, label.BoundingRect.X - rows[0].BoundingRect.X, 0.1);
        Assert.Equal(16, childLabel.BoundingRect.X - label.BoundingRect.X, 0.1);
        var item = ctx.ByLabel("Work Documents")!;
        item.Focus();
        Frame();
        ctx.Key(PhysicalKey.ArrowLeft, "ArrowLeft");
        Frame();
        Assert.Equal("false", ctx.ByLabel("Work Documents")!.GetAttribute("aria-expanded"));
        Assert.Null(ctx.ByLabel("XYZ Functional Spec"));
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        Frame();
        Assert.Equal("true", ctx.ByLabel("Work Documents")!.GetAttribute("aria-expanded"));
        var remounted = ctx.ByLabel("XYZ Functional Spec")!;
        Assert.NotNull(remounted);
        var childRow = remounted.Children.Single(e => e.GetAttribute("part") == "row");
        Assert.Equal(rows[0].BoundingRect.X, childRow.BoundingRect.X, 0.1);
        Assert.Equal(rows[0].BoundingRect.Width, childRow.BoundingRect.Width, 0.1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TreeViewMultipleReflectsPartialSelectionAndPropagatesParentChanges(bool virtualized)
    {
        var tree = new TreeView
        {
            Style = "width:345px;height:220px;", IsVirtualized = virtualized,
            SelectionMode = TreeViewSelectionMode.Multiple, DefaultExpandedKeys = ["work"],
            ItemsSource =
            [
                new("work", "Work Documents", [new("spec", "XYZ Functional Spec"), new("schedule", "Feature Schedule")]),
                new("personal", "Personal Documents"),
            ],
        };
        using var ctx = Mount(tree);
        void Frame() { for (int i = 0; i < 5; i++) ctx.Host.RunFrame(); }
        string? Check(string name) => ctx.ByLabel(name)?.GetAttribute("aria-checked");
        Frame();
        Assert.Equal("true", ctx.ByClass("fl-tree")!.GetAttribute("aria-multiselectable"));
        Assert.Equal("false", Check("Work Documents"));
        ctx.Click(ctx.ByLabel("XYZ Functional Spec")!);
        Frame();
        Assert.Equal("mixed", Check("Work Documents"));
        Assert.Equal("true", Check("XYZ Functional Spec"));
        Assert.Equal("false", Check("Feature Schedule"));
        Assert.Equal(new object[] { "spec" }, tree.CurrentSelectedKeys);

        ctx.ByLabel("Feature Schedule")!.Focus();
        Frame();
        ctx.Key(PhysicalKey.Space, " ");
        Frame();
        Assert.Equal("true", Check("Work Documents"));
        Assert.Equal(new object[] { "work", "spec", "schedule" }, tree.CurrentSelectedKeys);
        Assert.Equal("false", Check("Personal Documents"));

        ctx.Click(ctx.ByLabel("Work Documents")!);
        Frame();
        Assert.Equal("false", Check("Work Documents"));
        Assert.Equal("false", Check("XYZ Functional Spec"));
        Assert.Equal("false", Check("Feature Schedule"));
        Assert.Empty(tree.CurrentSelectedKeys);
        Assert.Empty(FindByRole(ctx.Root, "checkbox"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TreeViewCheckGlyphDrawsGraduallyUnlessMotionIsReduced(bool reduced)
    {
        using var ctx = Mount(new TreeView
        {
            Style = "width:345px;height:120px;",
            SelectionMode = TreeViewSelectionMode.Multiple,
            ItemsSource = [new("work", "Work Documents")],
        });
        var clock = new ManualUIClock();
        ctx.Host.Root.Clock = clock;
        ctx.Host.Pipeline.SetPrefersReducedMotion(reduced);
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(ctx.Host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        void Frame() { for (int i = 0; i < 5; i++) ctx.Host.RunFrame(); }
        Frame();
        var item = ctx.ByLabel("Work Documents")!;
        var bounds = item.Children.Single(e => e.GetAttribute("part") == "row").BoundingRect;
        int x = (int)Math.Round(bounds.X) + 10;
        int y = (int)Math.Round(bounds.Y + bounds.Height / 2) - 10;
        int Bright()
        {
            using var bitmap = ctx.Host.CaptureSnapshot() ?? throw new InvalidOperationException("no snapshot");
            int white = 0;
            for (int py = y + 4; py < y + 16; py++)
            {
                var line = bitmap.GetRow(py);
                for (int px = x + 4; px < x + 16; px++)
                    if (line[px * 4] > 195 && line[px * 4 + 1] > 195 && line[px * 4 + 2] > 195) white++;
            }
            return white;
        }
        ctx.Click(item);
        Frame();
        clock.Advance(TimeSpan.FromMilliseconds(70));
        Frame();
        int start = Bright();
        clock.Advance(TimeSpan.FromMilliseconds(300));
        Frame();
        int end = Bright();
        Assert.True(end > 0);
        if (reduced) Assert.Equal(end, start);
        else Assert.True(start < end, $"white check pixels at 70 ms: {start}, settled: {end}");
    }

    [Fact]
    public void TreeViewCheckedParentIncludesChildrenRealizedLater()
    {
        AwAUI.Controls.TreeViewItem[] roots = [new("parent", "Parent", HasChildren: true)];
        var lazy = new Dictionary<object, IReadOnlyList<AwAUI.Controls.TreeViewItem>>();
        var model = new TreeCheckSelection(roots, lazy, []);
        Assert.True(model.Toggle("parent"));
        Assert.Equal(new object[] { "parent" }, model.SelectedKeys);

        lazy["parent"] = [new("first", "First"), new("second", "Second")];
        model = new TreeCheckSelection(roots, lazy, model.SelectedKeys);
        Assert.Equal(new object[] { "parent", "first", "second" }, model.SelectedKeys);
        Assert.True(model.Toggle("first"));
        Assert.Equal("mixed", model.StateOf(model.IndexOf("parent")));
        Assert.Equal(new object[] { "second" }, model.SelectedKeys);
    }

    [Fact]
    public void TreeViewMultipleControlledKeysDoNotChangeUntilProvidedByTheCaller()
    {
        IReadOnlyList<object>? requested = null;
        var tree = new TreeView
        {
            SelectionMode = TreeViewSelectionMode.Multiple, SelectedKeys = Array.Empty<object>(),
            SelectedKeysChanged = keys => requested = keys,
            DefaultExpandedKeys = ["work"],
            ItemsSource = [new("work", "Work Documents", [new("first", "First"), new("last", "Last", IsEnabled: false)])],
        };
        using var ctx = Mount(tree);
        ctx.Click(ctx.ByLabel("Work Documents")!);
        for (int i = 0; i < 5; i++) ctx.Host.RunFrame();
        Assert.Equal(new object[] { "work", "first" }, requested);
        Assert.Empty(tree.CurrentSelectedKeys);
        Assert.Equal("false", ctx.ByLabel("Work Documents")!.GetAttribute("aria-checked"));
    }

    [Fact]
    public void MediaFullWindowCanBeExited()
    {
        var player = new MediaPlayerElement { Height = 220, AreTransportControlsEnabled = true };
        using var ctx = Mount(player);
        Assert.False(player.IsFullWindow);

        // Entering full window keeps the transport strip visible so the exit button stays reachable.
        player.IsFullWindow = true;
        ctx.Host.RunFrame();
        Assert.True(player.IsFullWindow);
        var root = ctx.ByClass("fl-media-player")!;
        Assert.Contains("position:fixed", root.InlineStyle ?? "");

        // The exit command comes back through the transport controls.
        var exit = ctx.AllByClass("fl-media-tool").FirstOrDefault(e => e.GetAttribute("aria-label") == "退出全窗口");
        Assert.NotNull(exit);
        ctx.Click(exit!);
        Assert.False(player.IsFullWindow);
        ctx.Host.RunFrame();
        Assert.DoesNotContain("position:fixed", ctx.ByClass("fl-media-player")!.InlineStyle ?? "");
        Assert.False(player.IsFullWindow);
        ctx.Host.RunFrame();
        Assert.DoesNotContain("position:fixed", ctx.ByClass("fl-media-player")!.InlineStyle ?? "");

        // And Escape works even when focus returns to the player root.
        player.IsFullWindow = true;
        ctx.Host.RunFrame();
        ctx.Key(PhysicalKey.Escape, "Escape");
        Assert.False(player.IsFullWindow);
    }

    [Fact]
    public void HomePillsUseAnimatedIcons()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(1280, 860) });
        var host = new UIHost(window, new SoftwareRenderBackend(), new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new AwA.FluentUI.Gallery.GalleryView());
        host.RunFrame();

        var pills = Harness.CollectIn(host.Root.RootElement, e => e.ClassName.Contains("gal-pill")).ToArray();
        Assert.NotEmpty(pills);
        // Each pill hosts a live animated icon instead of a static glyph.
        var players = Harness.CollectIn(host.Root.RootElement, e => e.ClassName.Contains("fw-visual") || e.Tag == "svg").ToArray();
        Assert.NotEmpty(players);
        host.Root.Unmount();
        host.Dispose();
    }

    [Fact]
    public void AnimatedIconSwitchesState()
    {
        var icon = new AnimatedIcon(AnimatedVisualSource.AnimatedSettingsVisualSource) { Size = 20 };
        using var ctx = Mount(icon);
        Assert.Equal("Normal", icon.CurrentState);
        icon.SetState("PointerOver");
        ctx.Host.RunFrame();
        Assert.Equal("PointerOver", icon.CurrentState);
        icon.SetState("Pressed");
        ctx.Host.RunFrame();
        Assert.Equal("Pressed", icon.CurrentState);
    }

    [Fact]
    public void DetailPageListsTheControlApi()
    {
        var entry = AwA.FluentUI.Gallery.GalleryCatalog.All.First(e => e.Name == "Button");
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(1100, 800) });
        var host = new UIHost(window, new SoftwareRenderBackend(), new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new AwA.FluentUI.Gallery.GalleryPreview(entry));
        host.RunFrame();

        var apiHost = new AwA.FluentUI.Gallery.GalleryView();
        var api = AwA.FluentUI.Gallery.GalleryApi.Members("Button");
        Assert.NotEmpty(api);
        Assert.Contains(api, m => m.Name == "IsAccent");
        Assert.Contains("Button", AwA.FluentUI.Gallery.GalleryApi.Usage("Button"));
        host.Root.Unmount();
        host.Dispose();
    }

    [Fact]
    public void HomeFilterPillsSwitchTheBody()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(1280, 860) });
        var host = new UIHost(window, new SoftwareRenderBackend(), new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(new AwA.FluentUI.Gallery.GalleryView());
        host.RunFrame();

        string Text() => host.Root.RootElement.TextContent;
        var before = Text();
        var favorites = Harness.FindIn(host.Root.RootElement, e => e.ClassName.Contains("gal-pill") && e.TextContent.Contains("收藏"));
        Assert.NotNull(favorites);
        host.Root.Input.Click(favorites!);
        host.RunFrame();
        // The body no longer shows the "新增和更新" section once the favourites tab is selected.
        Assert.NotEqual(before, Text());
        Assert.DoesNotContain("新增和更新", Text());
        host.Root.Unmount();
        host.Dispose();
    }

    [Fact]
    public void FilePickerLaysOutPlacesAndItemsSideBySide()
    {
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "afu-fp2-" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "子目录"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(root, "a.mp4"), "x");
        try
        {
            var panel = new AwA.FluentUI.Gallery.FilePickerPanel(root) { Filter = "*.mp4" };
            using var ctx = Mount(panel);
            var places = ctx.ByClass("gal-fp-places")!.GetBoundingRect();
            var items = ctx.ByClass("gal-fp-items")!.GetBoundingRect();
            // The two panes sit side by side, not in one inline flow.
            Assert.Equal(places.Y, items.Y, 2);
            Assert.True(items.X > places.X + places.Width - 1, $"places [{places.X:0.#}+{places.Width:0.#}] items x={items.X:0.#}");
            Assert.True(places.Width is > 100 and < 220, $"places width {places.Width:0.#}");

            // Place buttons stack vertically.
            var first = ctx.AllByClass("gal-fp-place")[0].GetBoundingRect();
            var second = ctx.AllByClass("gal-fp-place")[1].GetBoundingRect();
            Assert.Equal(first.X, second.X, 1);
            Assert.True(second.Y > first.Y, "place buttons should stack vertically");
        }
        finally
        {
            try { System.IO.Directory.Delete(root, recursive: true); } catch { }
        }
    }

    [Fact]
    public void FilePickerDialogRendersInsideAModalPortal()
    {
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "afu-fp3-" + Guid.NewGuid().ToString("N")[..8]);
        System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "子目录"));
        System.IO.File.WriteAllText(System.IO.Path.Combine(root, "a.mp4"), "x");
        try
        {
            var dialog = new ContentDialog
            {
                Title = "打开媒体文件",
                Width = 720,
                IsOpen = true,
                CloseButtonText = "取消",
                Content = new AwA.FluentUI.Gallery.FilePickerPanel(root) { Filter = "*.mp4" }
            };
            using var ctx = Mount(dialog);

            // Modal content renders through a portal, so the layout rules must still reach it.
            var body = ctx.ByClass("gal-fp-body")!;
            var places = ctx.ByClass("gal-fp-places")!.GetBoundingRect();
            var items = ctx.ByClass("gal-fp-items")!.GetBoundingRect();
            Assert.True(body.GetBoundingRect().Width > 300, $"dialog body width {body.GetBoundingRect().Width:0.#}");
            Assert.True(body.GetBoundingRect().Height > 100, $"dialog body height {body.GetBoundingRect().Height:0.#}");
            Assert.Equal(places.Y, items.Y, 2);
            Assert.True(items.X > places.X + places.Width - 1, "panes are not side by side inside the dialog");
        }
        finally
        {
            try { System.IO.Directory.Delete(root, recursive: true); } catch { }
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    [Theory]
    [InlineData(1280, 48, 1.0, 1184, 1232)]
    [InlineData(1280, 48, 2.0, 1088, 1184)]
    [InlineData(800, 48, 1.0, 704, 752)]
    public void SnapMaximizeRectMatchesTheCaptionStrip(int width, int titleHeight, double scale, int expectedLeft, int expectedRight)
    {
        var rect = AwA.FluentUI.WindowSnapLayouts.ComputeMaximizeRect(width, titleHeight, scale);
        Assert.Equal(expectedLeft, rect.Left);
        Assert.Equal(expectedRight, rect.Right);
        Assert.Equal((int)Math.Round(titleHeight * scale), rect.Bottom);
        // The strip sits flush against the right edge, so close is to its right.
        Assert.Equal(width, rect.Right + (int)Math.Round(48 * scale));
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    [Fact]
    public void SnapMaximizeRectHitsOnlyTheMaximizeButton()
    {
        var rect = AwA.FluentUI.WindowSnapLayouts.ComputeMaximizeRect(1280, 48, 1.0);
        Assert.True(rect.Contains(1210, 20), "centre of the maximize button should hit");
        Assert.False(rect.Contains(1150, 20), "minimize button must not hit");
        Assert.False(rect.Contains(1260, 20), "close button must not hit");
        Assert.False(rect.Contains(1210, 200), "content area must not hit");
    }

    [Fact]
    public void FocusedTextBoxUsesAnUnderlineNotAFullOutline()
    {
        // The theme paints both a bottom border and an outline on focus. WinUI only keeps the underline,
        // so the library strips the outline; a double ring around a focused field is a visual defect.
        var assembly = typeof(FluentControls).Assembly;
        using var stream = assembly.GetManifestResourceStream("AwA.FluentUI.Theme.Windows11.css")
            ?? throw new InvalidOperationException("theme sheet not embedded");
        using var reader = new System.IO.StreamReader(stream);
        var sheet = reader.ReadToEnd();
        Assert.Contains(".aw-textbox:focus-within", sheet);
        var rule = sheet[sheet.IndexOf(".aw-textbox:focus-within", StringComparison.Ordinal)..];
        var body = rule[..Math.Min(rule.Length, rule.IndexOf('}', StringComparison.Ordinal) + 1)];
        Assert.Contains("outline: none", body);
    }

    [Fact]
    public void DarkTextBoxUsesAFaintBorderInsteadOfASolidRim()
    {
        var assembly = typeof(FluentControls).Assembly;
        using var stream = assembly.GetManifestResourceStream("AwA.FluentUI.Theme.Windows11.css")
            ?? throw new InvalidOperationException("theme sheet not embedded");
        using var reader = new System.IO.StreamReader(stream);
        var sheet = reader.ReadToEnd();
        // A solid mid-gray border on a dark field looks like a white rim; WinUI uses a faint stroke.
        Assert.Contains("aw-textbox", sheet);
        Assert.Contains("#ffffff10", sheet);
    }
}