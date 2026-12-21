using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>
/// Behaviour acceptance for the interactive controls: real pointer and keyboard events through the AwAUI
/// input pipeline, asserted through each control's own change callbacks.
/// </summary>
public sealed class InputBehaviorTests
{
    sealed class Harness(UIHost host) : IDisposable
    {
        public UIHost Host { get; } = host;
        public Element Root => Host.Root.RootElement;
        public void Dispose() { Host.Root.Unmount(); Host.Dispose(); }

        public Element? ByClass(string name) => Find(Root, e => Has(e, name));
        public Element? ByTag(string tag) => Find(Root, e => e.Tag == tag);
        public IReadOnlyList<Element> AllByClass(string name) => Collect(Root, e => Has(e, name));

        public void Click(Element element) { Host.Root.Input.Click(element); Host.RunFrame(); }

        public void Key(PhysicalKey key, string? logical = null, KeyModifiers modifiers = KeyModifiers.None)
        {
            Host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, modifiers, false, 0, TimeSpan.Zero, logical));
            Host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, modifiers, false, 0, TimeSpan.Zero, logical));
            Host.RunFrame();
        }

        static bool Has(Element element, string className)
            => element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(className);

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

    static Harness Mount(Node content, bool reduceMotion = false)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(640, 480) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        if (reduceMotion) host.Pipeline.SetPrefersReducedMotion(true);
        host.UseFluentUI();
        host.Mount(new Div { Style = "padding:24px;display:flex;flex-direction:column;align-items:flex-start;gap:12px", Children = [content] });
        host.RunFrame();
        return new Harness(host);
    }

    [Fact]
    public void CalendarDatePickerUsesNativeFlyoutCadence()
    {
        using var ctx = Mount(new CalendarDatePicker
        {
            Header = "Calendar", PlaceholderText = "Pick a date",
            Culture = System.Globalization.CultureInfo.GetCultureInfo("en-US"), Style = "width:111px;",
        }, reduceMotion: true);
        ctx.Click(ctx.ByClass("afu-picker")!);
        var popup = ctx.ByClass("afu-calendar-picker-popup");
        Assert.NotNull(popup);
        var calendar = ctx.ByClass("afu-calendar")!;
        var days = ctx.AllByClass("afu-day");
        Assert.Equal(42, days.Count);
        Assert.Equal(300d, calendar.GetBoundingClientRect().Width, 0.6);
        Assert.Equal(42d, days[0].GetBoundingClientRect().Height, 0.6);
        Assert.Equal(42d, days[7].GetBoundingClientRect().Y - days[0].GetBoundingClientRect().Y, 0.6);
    }

    [Theory]
    [InlineData(0d, false, 320d)]
    [InlineData(0d, true, 320d)]
    [InlineData(460d, false, 460d)]
    public void ContentDialogUsesWinUIContentBounds(double requestedWidth, bool full, double expectedWidth)
    {
        var dialog = new ContentDialog
        {
            Title = "Save your work?", Content = new Div { Style = "display:flex;flex-direction:column;", Children = [new Text("A short native-sized body")] }, PrimaryButtonText = "Save",
            CloseButtonText = "Cancel", DefaultIsOpen = true, FullSizeDesired = full, Width = requestedWidth > 0 ? requestedWidth : null,
        };
        using var ctx = Mount(dialog, reduceMotion: true);
        ctx.Host.RunFrame();
        var rect = ctx.ByClass("af-dialog")!.GetBoundingClientRect();
        Assert.Equal(expectedWidth, rect.Width, 0.6);
        Assert.Equal(320, rect.X + rect.Width / 2, 1);
        Assert.Equal(240, rect.Y + rect.Height / 2, 1);
        Assert.InRange(rect.Height, 184, 448);
        if (full) Assert.Equal(448, rect.Height, 1);
    }

    [Fact]
    public void DropDownButtonSharesChevronMotionWithoutChangingMenuState()
    {
        using var ctx = Mount(new DropDownButton("Email")
        {
            Items = [new AwAUI.Controls.MenuFlyoutItem { Content = "Send" }],
        });
        var root = ctx.ByClass("fw-input-dropdown")!;
        var trigger = ctx.ByClass("aw-drop-down-button-trigger")!;
        var indicator = trigger.Children.Single(e => e.GetAttribute("part") == "indicator");
        Assert.InRange(indicator.BoundingRect.Width, 11.9, 12.1);
        Assert.Equal("true", indicator.GetAttribute("aria-hidden"));
        var bounds = trigger.GetBoundingClientRect();
        var p = new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down,
            PointerType.Mouse, 1, p, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.Zero), trigger);
        ctx.Host.RunFrame();
        Assert.Equal("press", root.GetAttributeOverride("data-fw-chevron-phase"));
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up,
            PointerType.Mouse, 1, p, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.Zero), trigger);
        ctx.Host.RunFrame();
        Assert.Equal("release", root.GetAttributeOverride("data-fw-chevron-phase"));
        ctx.Click(trigger);
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        var row = ctx.ByClass("aw-menu-flyout-item")!;
        Assert.InRange(row.BoundingRect.Width, 87.9, 88.1);
        Assert.InRange(row.BoundingRect.Height, 27.9, 28.1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SplitButtonAnimatesTheChevronOnlyForItsSeparateMenuButton(bool toggle)
    {
        int primaryInvoked = 0;
        SplitButton control = toggle ? new ToggleSplitButton("Choose color") : new SplitButton("Choose color");
        control.OnClick = _ => primaryInvoked++;
        control.Items = [new AwAUI.Controls.MenuItem { Header = "Green" }];
        using var ctx = Mount(control);
        var owner = ctx.ByClass("fw-input-split")!;
        var primary = ctx.ByClass("aw-split-button-primary")!;
        var secondary = ctx.ByClass("aw-split-button-toggle")!;
        var glyph = secondary.Children.Single(e => e.GetAttribute("part") == "indicator");
        Assert.InRange(glyph.BoundingRect.Width, 11.9, 12.1);
        void Pointer(Element target, bool down)
        {
            var b = target.GetBoundingClientRect();
            ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(
                down ? RawPointerEventType.Down : RawPointerEventType.Up, PointerType.Mouse, 1,
                new Point(b.X + b.Width / 2, b.Y + b.Height / 2),
                down ? PointerButtons.Left : PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.Zero), target);
            ctx.Host.RunFrame();
        }
        Pointer(primary, true);
        Assert.Null(owner.GetAttributeOverride("data-fw-chevron-phase"));
        Pointer(primary, false);
        ctx.Click(primary);
        Assert.Equal(1, primaryInvoked);
        if (toggle) Assert.Equal("true", primary.GetAttribute("aria-pressed"));
        Assert.Equal("false", secondary.GetAttribute("aria-expanded"));

        Pointer(secondary, true);
        Assert.Equal("press", owner.GetAttributeOverride("data-fw-chevron-phase"));
        Pointer(secondary, false);
        Assert.Equal("release", owner.GetAttributeOverride("data-fw-chevron-phase"));
        ctx.Click(secondary);
        Assert.Equal("true", secondary.GetAttribute("aria-expanded"));
        Assert.Equal(1, primaryInvoked);
    }

    [Fact]
    public void FlatMenuKeepsKeyboardFocusWithoutPaintingPointerHover()
    {
        using var ctx = Mount(new DropDownButton("Email")
        {
            Items = [new AwAUI.Controls.MenuFlyoutItem { Content = "Send" },
                     new AwAUI.Controls.MenuFlyoutItem { Content = "Reply" }],
        });
        var clock = new ManualUIClock();
        ctx.Host.Root.Clock = clock;
        ctx.Host.Pipeline.SetPrefersReducedMotion(true);
        ctx.Key(PhysicalKey.Tab, "Tab");
        var trigger = ctx.ByClass("aw-drop-down-button-trigger")!;
        Assert.Same(trigger, ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        var rows = ctx.AllByClass("aw-menu-flyout-item");
        Assert.Equal(2, rows.Count);
        Assert.Same(rows[0], ctx.Host.Root.FocusManager.FocusedElement);
        var style = rows[0].ComputedStyle!;
        Assert.True(style.ResolveColor(style.BackgroundColor).IsTransparent);
        Assert.Equal("Solid", style.OutlineStyle.ToString(), ignoreCase: true);
        ctx.Key(PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Same(rows[1], ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.Escape, "Escape");
        clock.Advance(TimeSpan.FromMilliseconds(350));
        for (int frame = 0; frame < 4; frame++) ctx.Host.RunFrame();
        Assert.Same(trigger, ctx.Host.Root.FocusManager.FocusedElement);
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FlyoutUsesItsOwnAnchorGapAndSolidHighContrastFallback(bool highContrast)
    {
        using var ctx = Mount(new Div
        {
            Style = "margin-top:144px",
            Children = [new Flyout("Open", "Information")],
        });
        ctx.Host.Pipeline.SetPrefersReducedMotion(true);
        if (highContrast)
            AwAUI.Themes.Fluent.FluentTheme.SetVariant(ctx.Host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.HighContrast);
        var trigger = ctx.ByClass("af-flyout-trigger")!;
        Assert.Contains("fw-input-button", trigger.ClassName);
        ctx.Click(trigger);
        for (int frame = 0; frame < 5; frame++) ctx.Host.RunFrame();
        var panel = ctx.ByClass("af-flyout")!;
        Assert.Equal("top", panel.GetAttribute("data-side"));
        Assert.InRange(trigger.GetBoundingClientRect().Y - panel.GetBoundingClientRect().Bottom, 3.9, 4.1);
        Assert.Equal(highContrast, panel.ComputedStyle!.BackdropFilter.IsNone);
        Assert.Contains("Information", panel.TextContent);
        ctx.Key(PhysicalKey.Escape, "Escape");
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
    }

    [Fact]
    public void ToggleSwitchFlipsByClickAndArrowKeys()
    {
        var states = new List<bool>();
        using var ctx = Mount(new ToggleSwitch { Header = "自动保存", IsOnChanged = states.Add });
        var control = ctx.ByClass("fw-input-switch");
        Assert.NotNull(control);

        ctx.Click(control!);
        Assert.Equal(new[] { true }, states);

        ctx.Click(control!);
        Assert.Equal(new[] { true, false }, states);

        // Keyboard: the focused switch turns on with ArrowRight and off with ArrowLeft.
        ctx.Click(control!);
        var afterClick = states.Count;
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        ctx.Key(PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.True(states.Count > afterClick);
    }

    [Fact]
    public void CheckBoxCyclesThroughThreeStates()
    {
        var states = new List<bool?>();
        using var ctx = Mount(new CheckBox("全选") { IsThreeState = true, IsCheckedChanged = states.Add });
        var box = ctx.ByClass("fw-input-check");
        Assert.NotNull(box);

        ctx.Click(box!);
        ctx.Click(box!);
        ctx.Click(box!);
        Assert.Equal(new bool?[] { true, null, false }, states.Take(3));
    }

    [Fact]
    public void SliderMovesWithKeyboard()
    {
        var values = new List<double>();
        using var ctx = Mount(new Slider { Header = "音量", DefaultValue = 40, ValueChanged = values.Add, Maximum = 100, StepFrequency = 5 });
        var slider = ctx.ByClass("fw-input-slider");
        Assert.NotNull(slider);
        ctx.Click(slider!);
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        ctx.Key(PhysicalKey.End, "End");
        ctx.Key(PhysicalKey.Home, "Home");
        Assert.NotEmpty(values);
        Assert.Contains(values, v => v > 40);
    }

    [Fact]
    public void RatingChangesWithKeyboard()
    {
        var values = new List<double>();
        using var ctx = Mount(new Rating { ValueChanged = values.Add });
        var rating = ctx.ByClass("fw-input-rating");
        Assert.NotNull(rating);
        ctx.Click(rating!);
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        Assert.NotEmpty(values);
        Assert.Contains(values, v => v >= 1);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void ComboBoxPopupOverlaysTheTriggerAndAlignsTheSelectedRow(int index)
    {
        using var ctx = Mount(new ComboBox("Blue", "Green", "Red", "Yellow")
        {
            DefaultSelectedIndex = index, Style = "width:200px;margin-top:160px",
        });
        ctx.Host.Pipeline.SetPrefersReducedMotion(true);
        var trigger = ctx.ByClass("aw-combobox")!;
        ctx.Click(trigger);
        for (int frame = 0; frame < 4; frame++) ctx.Host.RunFrame();
        var rows = ctx.AllByClass("aw-combobox-item");
        Assert.Equal(4, rows.Count);
        Assert.Equal("true", rows[index].GetAttribute("aria-selected"));
        var anchor = trigger.GetBoundingClientRect();
        var row = rows[index].GetBoundingClientRect();
        Assert.InRange(Math.Abs(row.Y + row.Height / 2 - anchor.Y - anchor.Height / 2), 0, 1);
        Assert.InRange(row.Width, 187.9, 188.1);
        Assert.InRange(row.Height, 32.9, 33.1);
        Assert.InRange(rows[1].GetBoundingClientRect().Y - rows[0].GetBoundingClientRect().Bottom, 3.9, 4.1);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(18)]
    public void ComboBoxScrollsLongListsToTheInitialSelectedRow(int index)
    {
        using var ctx = Mount(new ComboBox(Enumerable.Range(0, 30).Select(i => $"Color {i}").ToArray())
        {
            DefaultSelectedIndex = index, MaxDropDownHeight = 148, Style = "width:200px;margin-top:160px",
        });
        ctx.Host.Pipeline.SetPrefersReducedMotion(true);
        var trigger = ctx.ByClass("aw-combobox")!;
        ctx.Click(trigger);
        for (int frame = 0; frame < 6; frame++) ctx.Host.RunFrame();
        var rows = ctx.AllByClass("aw-combobox-item");
        var popup = ctx.ByClass("aw-combobox-popup")!;
        var row = rows[index].GetBoundingClientRect();
        var anchor = trigger.GetBoundingClientRect();
        Assert.Equal("true", rows[index].GetAttribute("aria-selected"));
        Assert.InRange(Math.Abs(row.Y + row.Height / 2 - anchor.Y - anchor.Height / 2), 0, 1);
        var top = popup.GetBoundingClientRect().Y;
        var scroll = popup.ScrollController;
        var moved = scroll.OffsetY + 37;
        scroll.JumpTo(0, moved);
        for (int frame = 0; frame < 4; frame++) ctx.Host.RunFrame();
        Assert.InRange(Math.Abs(scroll.OffsetY - moved), 0, 1);
        Assert.InRange(Math.Abs(popup.GetBoundingClientRect().Y - top), 0, 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ComboBoxPopupStaysInTheViewportAndRepositionsAfterReopen(bool rtl)
    {
        using var ctx = Mount(new ComboBox("Blue", "Green", "Red", "Yellow")
        {
            DefaultSelectedIndex = 1,
            Style = $"width:200px;margin-left:370px;margin-top:392px;direction:{(rtl ? "rtl" : "ltr")}",
        });
        ctx.Host.Pipeline.SetPrefersReducedMotion(true);
        var trigger = ctx.ByClass("aw-combobox")!;
        ctx.Click(trigger);
        for (int frame = 0; frame < 5; frame++) ctx.Host.RunFrame();
        var first = ctx.ByClass("aw-combobox-popup")!;
        var before = first.GetBoundingClientRect();
        Assert.InRange(before.Y, 0, 400);
        Assert.True(before.Bottom <= 480.5 && before.Right <= 640.5);
        Assert.Equal(rtl ? AwAUI.Css.Values.CssDirection.Rtl : AwAUI.Css.Values.CssDirection.Ltr,
            first.ComputedStyle!.Direction);
        Assert.NotNull(first.GetAttributeOverride("data-fw-combo-ready"));

        ctx.Key(PhysicalKey.Escape, "Escape");
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        ctx.Key(PhysicalKey.F4, "F4");
        for (int frame = 0; frame < 5; frame++) ctx.Host.RunFrame();
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        var after = ctx.ByClass("aw-combobox-popup")!.GetBoundingClientRect();
        Assert.InRange(Math.Abs(before.X - after.X) + Math.Abs(before.Y - after.Y), 0, 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ComboBoxBackdropUsesSolidMaterialInHighContrast(bool highContrast)
    {
        using var ctx = Mount(new ComboBox("Blue", "Green", "Red") { DefaultSelectedIndex = 1 });
        ctx.Host.Pipeline.SetPrefersReducedMotion(true);
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(ctx.Host.Root, highContrast
            ? AwAUI.Themes.Fluent.FluentThemeVariant.HighContrast : AwAUI.Themes.Fluent.FluentThemeVariant.Dark);
        ctx.Click(ctx.ByClass("aw-combobox")!);
        for (int frame = 0; frame < 4; frame++) ctx.Host.RunFrame();
        var popup = ctx.ByClass("aw-combobox-popup")!;
        Assert.Equal(highContrast, popup.ComputedStyle!.BackdropFilter.IsNone);
        Assert.Equal("true", ctx.AllByClass("aw-combobox-item")[1].GetAttribute("aria-selected"));
    }

    [Fact]
    public void EditableComboBoxKeepsTheListBelowTheTriggerWhenThereIsRoom()
    {
        using var ctx = Mount(new ComboBox("Blue", "Green", "Red", "Yellow")
        {
            IsEditable = true, DefaultIsDropDownOpen = true, Style = "width:200px;margin-top:70px",
        });
        ctx.Host.Pipeline.SetPrefersReducedMotion(true);
        for (int frame = 0; frame < 4; frame++) ctx.Host.RunFrame();
        var input = ctx.ByClass("aw-autocomplete-box")!.GetBoundingClientRect();
        var popup = ctx.ByClass("aw-autocomplete-box-popup")!.GetBoundingClientRect();
        Assert.True(popup.Y >= input.Bottom, $"Editable popup top {popup.Y} should be below {input.Bottom}");
    }

    [Theory]
    [InlineData(false, 7)]
    [InlineData(true, 1)]
    public void EditableComboBoxAboveKeepsTheFullListUnlessExplicitlyFiltered(bool filtered, int count)
    {
        using var ctx = Mount(new ComboBox("8", "9", "10", "11", "12", "14", "16")
        {
            IsEditable = true, DefaultSelectedIndex = 2, DefaultIsDropDownOpen = true,
            ItemFilter = filtered ? (item, text) => item?.ToString() == text : null,
            Style = "width:200px;margin-top:400px",
        }, reduceMotion: true);
        for (int frame = 0; frame < 6; frame++) ctx.Host.RunFrame();
        var input = Assert.IsType<InputElement>(ctx.ByTag("input"));
        Assert.Equal("10", input.Value);
        var anchor = ctx.ByClass("aw-autocomplete-box")!.GetBoundingClientRect();
        var popup = ctx.ByClass("aw-autocomplete-box-popup")!;
        var placement = popup.GetBoundingClientRect();
        Assert.NotNull(popup.GetAttribute("data-fw-editable-combo"));
        Assert.Equal("above", popup.GetAttribute("data-fw-editable-combo-side"));
        Assert.Equal(198, placement.Width, 0.5);
        Assert.InRange(placement.Bottom, anchor.Y - 1, anchor.Y + 1);
        var options = ctx.AllByClass("aw-autocomplete-box-item");
        Assert.Equal(count, options.Count);
        Assert.Single(options, option => option.GetAttribute("aria-selected") == "true");
    }

    [Fact]
    public void ComboBoxOpensSelectsAndCommitsByKeyboard()
    {
        var selected = new List<int>();
        using var ctx = Mount(new ComboBox("浅色", "深色", "跟随系统") { SelectedIndexChanged = selected.Add });
        var combo = ctx.ByClass("aw-combobox");
        Assert.NotNull(combo);
        ctx.Click(combo!);
        ctx.Key(PhysicalKey.ArrowDown, "ArrowDown");
        ctx.Key(PhysicalKey.Enter, "Enter");
        Assert.NotEmpty(selected);
        Assert.Contains(selected, i => i is 0 or 1 or 2);
    }

    [Fact]
    public void TextBoxAcceptsTypedText()
    {
        var texts = new List<string>();
        using var ctx = Mount(new TextBox { Header = "名称", TextChanged = texts.Add });
        var input = ctx.ByTag("input");
        Assert.NotNull(input);
        ctx.Click(input!);
        ctx.Host.Root.Input.DispatchTextInput("Fluent");
        ctx.Host.RunFrame();
        Assert.Contains(texts, t => t.Contains("Fluent"));
    }

    [Fact]
    public void TextBoxClearUsesTheEditorAndKeepsItsFocusAfterRealTextInput()
    {
        var observed = new List<string>();
        using var ctx = Mount(new TextBox { Header = "Enter your name:", PlaceholderText = "Name", Style = "width:105px;", TextChanged = observed.Add });
        var input = Assert.IsType<InputElement>(ctx.ByTag("input"));
        input.Focus();
        ctx.Host.RunFrame();
        Assert.Null(ctx.ByClass("afu-textbox-clear"));
        ctx.Host.Root.Input.DispatchTextInput("Fluent");
        ctx.Host.RunFrame();
        Assert.Equal("Fluent", input.Value);
        Assert.Equal(new[] { "Fluent" }, observed);
        var clear = ctx.ByClass("afu-textbox-clear")!;
        Assert.NotNull(clear);
        Assert.Equal(32, clear.GetBoundingRect().Width, 0.5);
        Assert.Equal(24, clear.GetBoundingRect().Height, 0.5);
        ctx.Click(clear);
        Assert.Equal("", input.Value);
        Assert.Equal(new[] { "Fluent", "" }, observed);
        Assert.Same(input, ctx.Host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void AutoSuggestQueryAndClearShareTheInputBorderAndKeepEditorFocus()
    {
        var submitted = new List<string>();
        var changed = new List<string>();
        using var ctx = Mount(new AutoSuggestBox
        {
            QueryIcon = "Find", TextChanged = changed.Add, QuerySubmitted = submitted.Add,
            ItemsSource = ["Foldex", "Scottish Fold"], Style = "width:300px;",
        });
        var panel = ctx.ByClass("afu-suggest-shell")!;
        var field = Assert.IsType<InputElement>(ctx.ByTag("input"));
        var query = ctx.ByClass("afu-suggest-query")!;
        Assert.Null(ctx.ByClass("afu-suggest-clear"));
        Assert.Same(panel, query.Parent);
        Assert.Equal(32, query.GetBoundingRect().Width, 0.5);
        Assert.Equal(28, query.GetBoundingRect().Height, 0.5);

        field.Focus();
        ctx.Host.Root.Input.DispatchTextInput("Fold");
        ctx.Host.RunFrame();
        var clear = ctx.ByClass("afu-suggest-clear")!;
        Assert.Same(panel, clear.Parent);
        Assert.Equal(32, clear.GetBoundingRect().Width, 0.5);
        Assert.Same(query, ctx.ByClass("afu-suggest-query"));
        Assert.True(clear.GetBoundingRect().Right <= query.GetBoundingRect().X + 0.5);
        Assert.Empty(submitted);
        ctx.Click(query);
        Assert.Equal(new[] { "Fold" }, submitted);
        ctx.Click(clear);
        Assert.Equal("", field.Value);
        Assert.Equal("", changed[^1]);
        Assert.Same(field, ctx.Host.Root.FocusManager.FocusedElement);
        Assert.Null(ctx.ByClass("afu-suggest-clear"));
        Assert.Single(submitted);
    }

    [Fact]
    public void AutoSuggestUsesNativeFaceAndSuggestionRowMetrics()
    {
        using var ctx = Mount(new AutoSuggestBox
        {
            ItemsSource = ["Foldex", "Scottish Fold"],
            ItemFilter = (item, query) => (item?.ToString() ?? "").Contains(query, StringComparison.OrdinalIgnoreCase),
            AriaLabel = "Basic AutoSuggestBox", Style = "width:300px;",
        });
        var field = ctx.ByClass("afu-suggest-shell")!;
        var input = Assert.IsType<InputElement>(ctx.ByTag("input"));
        input.Focus();
        ctx.Host.Root.Input.DispatchTextInput("Fold");
        ctx.Host.RunFrame();
        ctx.Host.RunFrame();
        Assert.Equal("Fold", input.Value);
        Assert.Equal("Basic AutoSuggestBox", input.GetAttribute("aria-label"));
        var choices = ctx.AllByClass("aw-autocomplete-box-item");
        Assert.Equal(2, choices.Count);
        Assert.Equal(32, field.GetBoundingRect().Height, 0.5);
        foreach (var choice in choices)
            Assert.Equal(40, choice.GetBoundingRect().Height, 0.5);
        Assert.Equal(40, choices[1].GetBoundingRect().Y - choices[0].GetBoundingRect().Y, 0.5);
        Assert.Equal(field.GetBoundingRect().Width, choices[0].GetBoundingRect().Width, 0.5);
    }

    [Fact]
    public void NumberBoxStepsWithArrowKeys()
    {
        var values = new List<double>();
        using var ctx = Mount(new NumberBox { Header = "数量", DefaultValue = 3, ValueChanged = values.Add });
        var input = ctx.ByTag("input");
        Assert.NotNull(input);
        ctx.Click(input!);
        ctx.Key(PhysicalKey.ArrowUp, "ArrowUp");
        Assert.NotEmpty(values);
        Assert.Contains(values, v => v > 3);
    }

    [Fact]
    public void NumberBoxInlineUsesNativeTargetsAndLeavesKeyboardOnTheEditor()
    {
        var values = new List<double>();
        using var ctx = Mount(new NumberBox
        {
            Header = "Enter an integer:",
            Style = "width:143px;",
            DefaultValue = 10,
            Minimum = 10,
            Maximum = 20,
            SmallChange = 10,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
            ValueChanged = values.Add,
        });
        var input = Assert.IsType<InputElement>(ctx.ByTag("input"));
        var row = ctx.ByClass("afu-number-inline")!;
        Assert.Equal(2, row.Children.Count);
        Assert.All(row.Children, button =>
        {
            Assert.Equal(32, button.GetBoundingRect().Width, 1);
            Assert.Equal(24, button.GetBoundingRect().Height, 1);
        });
        input.Focus();
        ctx.Host.RunFrame();
        Assert.Equal(0, input.SelectionStart);
        Assert.Equal(2, input.SelectionEnd);
        Assert.NotNull(ctx.ByClass("afu-number-clear"));

        ctx.Click(row.Children[1]);
        Assert.Empty(values);
        ctx.Click(row.Children[0]);
        Assert.Equal(new double[] { 20 }, values);
        Assert.Same(input, ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Click(row.Children[1]);
        Assert.Equal(new double[] { 20, 10 }, values);
        ctx.Click(ctx.ByClass("afu-number-clear")!);
        Assert.True(double.IsNaN(values[^1]));
        var count = values.Count;
        ctx.Key(PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(count, values.Count);
    }

    [Theory]
    [InlineData(NumberBoxSpinButtonPlacementMode.Compact, true)]
    [InlineData(NumberBoxSpinButtonPlacementMode.Hidden, false)]
    public void NumberBoxOnlyCompactOpensPopupAndBothKeepKeyboardStepping(NumberBoxSpinButtonPlacementMode mode, bool popup)
    {
        var values = new List<double>();
        using var ctx = Mount(new Div
        {
            Style = "display:flex;flex-direction:column;gap:64px;",
            Children =
            [
                new NumberBox { DefaultValue = 9, LargeChange = 25, SpinButtonPlacementMode = mode, ValueChanged = values.Add },
                new Button("Other") { Class = "number-blur-target" },
            ],
        });
        Assert.Null(ctx.ByClass("afu-number-popup"));
        Assert.Equal(popup, ctx.ByClass("afu-number-indicator") is not null);
        var input = Assert.IsType<InputElement>(ctx.ByTag("input"));
        input.Focus();
        ctx.Host.RunFrame();
        Assert.Equal(popup, ctx.ByClass("afu-number-popup") is not null);
        ctx.Key(PhysicalKey.PageUp, "PageUp");
        ctx.Key(PhysicalKey.PageDown, "PageDown");
        Assert.Equal(new double[] { 34, 9 }, values);
        ctx.Click(ctx.ByClass("number-blur-target")!);
        Assert.Null(ctx.ByClass("afu-number-popup"));
        Assert.Null(ctx.ByClass("afu-number-clear"));
    }

    [Fact]
    public void InfoBarReflowsTheWholeGroupAndReturnsToOneRowOnResize()
    {
        var width = new State<int>(210);
        using var ctx = Mount(new InfoBarResizeFixture(width));
        for (int i = 0; i < 5; i++) ctx.Host.RunFrame();
        var panel = ctx.ByClass("af-info-panel")!;
        var title = ctx.ByClass("af-info-title")!;
        var message = ctx.ByClass("af-info-message")!;
        var action = ctx.ByClass("af-info-action")!;
        Assert.Equal("vertical", panel.GetAttribute("data-af-info-flow"));
        Assert.Equal(title.GetBoundingRect().X, message.GetBoundingRect().X, .25);
        Assert.True(message.GetBoundingRect().Top >= title.GetBoundingRect().Bottom + 3);
        Assert.True(action.GetBoundingRect().Top >= message.GetBoundingRect().Bottom + 11);
        width.Value = 560;
        for (int i = 0; i < 6; i++) ctx.Host.RunFrame();
        Assert.Same(panel, ctx.ByClass("af-info-panel"));
        Assert.Equal("horizontal", panel.GetAttribute("data-af-info-flow"));
        Assert.True(message.GetBoundingRect().Left > title.GetBoundingRect().Right);
        Assert.True(action.GetBoundingRect().Left > message.GetBoundingRect().Right);
    }

    sealed class InfoBarResizeFixture(State<int> width) : Component
    {
        protected override Node Build() => new InfoBar("Title", "A short essential app message.")
        {
            Style = $"width:{width.Value}px;",
            ActionButton = new Button("Action"),
        };
    }

    [Fact]
    public void InfoBarCloseGlyphKeepsTheNativeTargetAndCancelableReason()
    {
        bool cancel = true;
        var events = new List<InfoBarCloseReason>();
        var bar = new InfoBar("Title", "Short")
        {
            Closing = e => { events.Add(e.Reason); e.Cancel = cancel; },
            Closed = events.Add,
        };
        using var ctx = Mount(bar);
        Assert.Equal(50, ctx.ByClass("af-info")!.GetBoundingClientRect().Height, 0.5);
        var close = ctx.ByClass("af-info-close")!;
        Assert.Equal(38, close.GetBoundingClientRect().Width, 0.5);
        Assert.Equal(38, close.GetBoundingClientRect().Height, 0.5);
        ctx.Click(close);
        Assert.NotNull(ctx.ByClass("af-info"));
        Assert.Equal(new[] { InfoBarCloseReason.CloseButton }, events);
        cancel = false;
        ctx.Click(close);
        Assert.Null(ctx.ByClass("af-info"));
        Assert.Equal(new[] { InfoBarCloseReason.CloseButton, InfoBarCloseReason.CloseButton, InfoBarCloseReason.CloseButton }, events);
    }

    [Fact]
    public void ExpanderTogglesByHeaderClick()
    {
        var expanded = new List<bool>();
        using var ctx = Mount(new Expander("标题", "内容") { IsExpandedChanged = expanded.Add });
        var header = ctx.ByClass("af-expand-toggle");
        Assert.NotNull(header);
        ctx.Click(header!);
        Assert.NotEmpty(expanded);
        Assert.True(expanded[0]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TabViewAnimatesOnlyNewlyInsertedTabsAndRespectsReducedMotion(bool reduced)
    {
        var view = new TabView(new TabViewItem("First"), new TabViewItem("Second"));
        using var ctx = Mount(view, reduced);
        Assert.Empty(ctx.AllByClass("fl-tab-inserted"));
        var added = new TabViewItem("Third");
        view.TabItems.Add(added);
        view.SelectedIndex = 0;
        ctx.Host.RunFrame();
        var incoming = ctx.AllByClass("fl-tab-inserted");
        if (reduced)
            Assert.Empty(incoming);
        else
            Assert.Equal("Third", Assert.Single(incoming).Children.Single(x => x.GetAttribute("role") == "tab").GetAttribute("aria-label"));
        var before = view.SelectedItem;
        view.MoveTab(0, 1);
        ctx.Host.RunFrame();
        Assert.Same(before, view.SelectedItem);
        Assert.Equal(reduced ? 0 : 1, ctx.AllByClass("fl-tab-inserted").Count);
        Assert.True(view.CloseTab(view.TabItems.IndexOf(added)));
        ctx.Host.RunFrame();
        Assert.Empty(ctx.AllByClass("fl-tab-inserted"));
    }

    [Fact]
    public void TabViewArrowsMoveFocusWithoutChangingSelectionOrWrapping()
    {
        using var ctx = Mount(new TabView(new TabViewItem("First", new Text("A")),
            new TabViewItem("Disabled", new Text("X")) { IsEnabled = false },
            new TabViewItem("Last", new Text("B"))));
        var tabs = ctx.AllByClass("fl-tab-header");
        var add = ctx.ByClass("fl-tab-add")!;
        ctx.Key(PhysicalKey.Tab, "Tab");
        Assert.Same(tabs[0], ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Same(tabs[0], ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Same(tabs[2], ctx.Host.Root.FocusManager.FocusedElement);
        Assert.Equal("true", tabs[0].GetAttribute("aria-selected"));
        Assert.Equal("false", tabs[2].GetAttribute("aria-selected"));
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Same(add, ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Same(add, ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Same(tabs[2], ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.Enter, "Enter");
        Assert.Equal("true", tabs[2].GetAttribute("aria-selected"));
        Assert.Equal("false", tabs[0].GetAttribute("aria-selected"));
        Assert.Null(ctx.ByClass("fl-nav-enter"));
    }

    [Fact]
    public void TabViewReturnsFocusToTheRemainingTabAfterClose()
    {
        using var ctx = Mount(new TabView(new TabViewItem("First", new Text("A")),
            new TabViewItem("Second", new Text("B")), new TabViewItem("Third", new Text("C"))));
        var tabs = ctx.AllByClass("fl-tab-header");
        ctx.Key(PhysicalKey.Tab, "Tab");
        Assert.Same(tabs[0], ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.KeyW, "w", KeyModifiers.Control);
        var remaining = ctx.AllByClass("fl-tab-header");
        Assert.Equal(2, remaining.Count);
        Assert.Same(remaining[0], ctx.Host.Root.FocusManager.FocusedElement);
        Assert.Equal("Second", remaining[0].GetAttribute("aria-label"));
        Assert.Equal("true", remaining[0].GetAttribute("aria-selected"));
    }

    [Fact]
    public void TabViewSelectsAnotherTabByClick()
    {
        var selection = new List<int>();
        using var ctx = Mount(new TabView(
            new TabViewItem("一", new Text("第一页")),
            new TabViewItem("二", new Text("第二页"))) { SelectionChanged = selection.Add });
        var headers = ctx.AllByClass("fl-tab-header");
        Assert.True(headers.Count >= 2, $"found {headers.Count} tab headers");
        ctx.Click(headers[1]);
        Assert.Contains(1, selection);
    }

    [Fact]
    public void ListViewSelectsARowByClick()
    {
        using var ctx = Mount(new ListView { ItemsSource = new[] { "一", "二", "三" } });
        var items = ctx.AllByClass("aw-listbox-item");
        Assert.Equal(3, items.Count);
        ctx.Click(items[1]);
        Assert.Equal("true", items[1].GetAttribute("aria-selected"));
    }

    [Fact]
    public void BreadcrumbBarInvokesTheClickedItem()
    {
        var clicked = new List<int>();
        using var ctx = Mount(new Div
        {
            Style = "width:560px",
            Children =
            [
                new BreadcrumbBar(
                    new BreadcrumbBarItem("根目录", () => { }),
                    new BreadcrumbBarItem("文档", () => { }),
                    new BreadcrumbBarItem("当前页", () => { })) { ItemClicked = clicked.Add }
            ]
        });
        var crumbs = ctx.AllByClass("fl-crumb")
            .Where(e => !e.ClassName.Contains("aw-menu-flyout-trigger"))
            .ToArray();
        Assert.True(crumbs.Length >= 2, $"found {crumbs.Length} crumbs");
        ctx.Click(crumbs[^2]);
        Assert.Contains(clicked, i => i == 1 || i == 2);
    }

    [Fact]
    public void TreeViewSelectsAndExpandsANode()
    {
        var selected = new List<object?>();
        var expanded = new List<IReadOnlyCollection<object>>();
        using var ctx = Mount(new TreeView
        {
            Style = "height:220px",
            RootNodes = [new TreeViewNode("docs", "文档", new TreeViewNode("intro", "入门"))],
            SelectedKeyChanged = selected.Add,
            ExpandedKeysChanged = expanded.Add
        });
        var row = ctx.Root.Children[0].Children[0].GetBoundingRect();
        Assert.True(row.Height > 0);
        var item = FindByAttribute(ctx.Root, "role", "treeitem");
        Assert.NotNull(item);
        ctx.Click(item!);
        Assert.Contains("docs", selected);
        var indicator = FindByAttribute(item!, "part", "indicator");
        Assert.NotNull(indicator);
        ctx.Click(indicator!);
        Assert.NotEmpty(expanded);
    }

    static Element? FindByAttribute(Element element, string name, string value)
    {
        if (element.GetAttribute(name) == value) return element;
        foreach (var child in element.Children)
            if (FindByAttribute(child, name, value) is { } found) return found;
        return null;
    }





    [Fact]
    public void MenuBarDownwardRevealMovesThePresenterWithTheContent()
    {
        using var ctx = Mount(new MenuBar(
            new MenuBarItem("File", new MenuFlyoutItem("New"), new MenuFlyoutItem("Open"),
                new MenuFlyoutItem("Save"), new MenuFlyoutItem("Exit"))));
        var clock = new ManualUIClock();
        ctx.Host.Root.Clock = clock;
        ctx.Root.SetStyleOverride("background-color", "#224466");
        ctx.Host.RunFrame();
        using var before = ctx.Host.CaptureSnapshot() ?? throw new InvalidOperationException("Missing pre-open frame");
        ctx.Click(Assert.Single(ctx.AllByClass("fl-menu-heading")));
        for (int i = 0; i < 5; i++) ctx.Host.RunFrame();
        var menu = Assert.Single(ctx.AllByClass("aw-menu-content"));
        Assert.Equal("bottom", menu.GetAttribute("data-side"));
        var atStart = menu.GetBoundingClientRect();
        var startAnchor = atStart.Y + menu.ComputedStyle!.ClipPath.InsetTop.Resolve((float)atStart.Height);
        clock.Advance(TimeSpan.FromMilliseconds(55));
        ctx.Host.RunFrame();
        var inMotion = menu.GetBoundingClientRect();
        var movingClip = menu.ComputedStyle!.ClipPath;
        Assert.NotEmpty(movingClip.InsetRadii);
        var movingAnchor = inMotion.Y + movingClip.InsetTop.Resolve((float)inMotion.Height);
        using var midway = ctx.Host.CaptureSnapshot() ?? throw new InvalidOperationException("Missing intermediate frame");
        clock.Advance(TimeSpan.FromMilliseconds(280));
        ctx.Host.RunFrame();
        var settled = menu.GetBoundingClientRect();
        Assert.InRange(settled.Y - atStart.Y, settled.Height * .43f, settled.Height * .51f);
        const double progress = 55d / 250d;
        var expected = (settled.Y - atStart.Y) * (1d - 3d * Math.Pow(progress, 2d / 3d) + 2d * progress);
        Assert.InRange((settled.Y - inMotion.Y) - expected, -1.5, 1.5);
        Assert.InRange(startAnchor - settled.Y, -1, 1);
        Assert.InRange(movingAnchor - settled.Y, -1, 1);

        // Real software-rendered pixels: the anchored region is painted from
        // the intermediate frame, but the unrevealed lower area is untouched.
        using var after = ctx.Host.CaptureSnapshot() ?? throw new InvalidOperationException("Missing settled frame");
        int x = (int)(settled.X + settled.Width - 15);
        int yVisible = (int)(settled.Y + 16);
        int yLater = (int)((inMotion.Y + inMotion.Height + settled.Y + settled.Height) / 2);
        Assert.True(Distance(before, midway, x, yVisible) > 30);
        Assert.True(Distance(before, after, x, yLater) > 30);
        Assert.InRange(Distance(before, midway, x, yLater), 0, 5);
        Assert.NotEmpty(menu.ComputedStyle!.ClipPath.InsetRadii);
        Assert.InRange(Distance(before, after, (int)Math.Ceiling(settled.X),
            (int)Math.Ceiling(settled.Y)), 0, 8);

        static int Distance(AwAUI.Graphics.Bitmap a, AwAUI.Graphics.Bitmap b, int x, int y)
        {
            var aa = a.GetRow(y);
            var bb = b.GetRow(y);
            int i = x * 4;
            return Math.Abs(aa[i] - bb[i]) + Math.Abs(aa[i + 1] - bb[i + 1]) +
                Math.Abs(aa[i + 2] - bb[i + 2]);
        }
    }

    [Fact]
    public void MenuBarTopLevelRevealsWithoutEntranceFadeAndEarlyEscapeKeepsItsPosition()
    {
        using var ctx = Mount(new MenuBar(
            new MenuBarItem("File", new MenuFlyoutItem("New"), new MenuFlyoutItem("Save")),
            new MenuBarItem("Edit", new MenuFlyoutItem("Copy"))));
        var clock = new ManualUIClock();
        ctx.Host.Root.Clock = clock;
        var headings = ctx.AllByClass("fl-menu-heading");
        Assert.Equal(2, headings.Count);
        ctx.Click(headings[0]);
        for (int i = 0; i < 5; i++) ctx.Host.RunFrame();
        var menu = Assert.Single(ctx.AllByClass("aw-menu-content"), p => p.GetAttribute("data-state") == "open");
        clock.Advance(TimeSpan.FromMilliseconds(32));
        ctx.Host.RunFrame();
        var opacity = menu.ComputedStyle!.Opacity;
        var y = menu.GetBoundingClientRect().Y;
        Assert.Equal(1f, opacity);
        Assert.Contains("fl-menubar-reveal", menu.ComputedStyle.AnimationName);

        ctx.Key(PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("false", headings[0].GetAttribute("aria-expanded"));
        var closing = Assert.Single(ctx.AllByClass("aw-menu-content"), p => p.GetAttribute("data-state") == "closed");
        Assert.Equal("true", closing.GetAttribute("aria-hidden"));
        Assert.InRange(closing.ComputedStyle!.Opacity, opacity - 0.02f, opacity + 0.02f);
        Assert.InRange(closing.GetBoundingClientRect().Y, y - 0.05f, y + 0.05f);
        clock.Advance(TimeSpan.FromMilliseconds(40));
        ctx.Host.RunFrame();
        Assert.InRange(closing.ComputedStyle.Opacity, 0.15f, 0.85f);
        clock.Advance(TimeSpan.FromMilliseconds(120));
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Empty(ctx.AllByClass("aw-menu-content"));
        Assert.Same(headings[0], ctx.Host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void MenuBarClosedHeadingsMoveFocusWithoutOpeningAndDownOpensTheNewOwner()
    {
        using var ctx = Mount(new MenuBar(
            new MenuBarItem("File", new MenuFlyoutItem("New")),
            new MenuBarItem("Disabled", new MenuFlyoutItem("Hidden")) { IsEnabled = false },
            new MenuBarItem("Edit", new MenuFlyoutItem("Copy")),
            new MenuBarItem("Help", new MenuFlyoutItem("About"))), reduceMotion: true);
        var headings = ctx.AllByClass("fl-menu-heading");
        ctx.Key(PhysicalKey.Tab, "Tab");
        Assert.Same(headings[0], ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Same(headings[0], ctx.Host.Root.FocusManager.FocusedElement);
        Assert.Empty(ctx.AllByClass("aw-menu-content"));
        ctx.Key(PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Same(headings[3], ctx.Host.Root.FocusManager.FocusedElement);
        Assert.Empty(ctx.AllByClass("aw-menu-content"));
        ctx.Key(PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("true", headings[3].GetAttribute("aria-expanded"));
        ctx.Key(PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Same(headings[3], ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Same(headings[0], ctx.Host.Root.FocusManager.FocusedElement);
        Assert.Empty(ctx.AllByClass("aw-menu-content"));
    }

    [Fact]
    public void MenuBarOnlyEnabledHeadingDoesNotOpenOnHorizontalArrows()
    {
        using var ctx = Mount(new MenuBar(new MenuBarItem("File", new MenuFlyoutItem("New"))),
            reduceMotion: true);
        var heading = Assert.Single(ctx.AllByClass("fl-menu-heading"));
        ctx.Key(PhysicalKey.Tab, "Tab");
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        ctx.Key(PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Same(heading, ctx.Host.Root.FocusManager.FocusedElement);
        Assert.Empty(ctx.AllByClass("aw-menu-content"));
        ctx.Key(PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("true", heading.GetAttribute("aria-expanded"));
    }

    [Fact]
    public void MenuBarParentAndCascadeRetainRoundedClipsWithReducedMotion()
    {
        using var ctx = Mount(new MenuBar(new MenuBarItem("File",
            new MenuFlyoutSubItem("Recent", new MenuFlyoutItem("Draft")))), reduceMotion: true);
        ctx.Root.SetStyleOverride("background-color", "#224466");
        ctx.Host.RunFrame();
        using var before = ctx.Host.CaptureSnapshot() ?? throw new InvalidOperationException("Missing baseline frame");
        ctx.Key(PhysicalKey.Tab, "Tab");
        ctx.Key(PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        var popups = ctx.AllByClass("aw-menu-content");
        Assert.Equal(2, popups.Count);
        Assert.All(popups, popup =>
        {
            Assert.NotEmpty(popup.ComputedStyle!.ClipPath.InsetRadii);
            Assert.Equal(0, popup.ComputedStyle.ClipPath.InsetTop.Resolve(100));
        });

        var cascade = Assert.Single(popups, popup => popup.Children.Any(
            child => child.ClassName.Contains("fl-menubar-cascade-entry")));
        var bounds = cascade.GetBoundingClientRect();
        using var after = ctx.Host.CaptureSnapshot() ?? throw new InvalidOperationException("Missing cascade frame");
        int y = (int)Math.Ceiling(bounds.Top);
        int x = (int)Math.Floor(bounds.Right - 1);
        Assert.InRange(PixelDelta(x, y), 0, 8);
        Assert.True(PixelDelta(x - 16, y + 12) > 30);

        int PixelDelta(int px, int py)
        {
            var a = before.GetRow(py);
            var b = after.GetRow(py);
            int i = px * 4;
            return Math.Abs(a[i] - b[i]) + Math.Abs(a[i + 1] - b[i + 1]) + Math.Abs(a[i + 2] - b[i + 2]);
        }
    }

    [Fact]
    public void MenuBarKeyboardSwitchesHeadingsAndEscapeReturnsToTheCurrentOwner()
    {
        using var ctx = Mount(new MenuBar(
            new MenuBarItem("File", new MenuFlyoutItem("New"), new MenuFlyoutItem("Save")),
            new MenuBarItem("Edit", new MenuFlyoutItem("Copy"))), reduceMotion: true);
        var headings = ctx.AllByClass("fl-menu-heading");
        ctx.Key(PhysicalKey.Tab, "Tab");
        Assert.Same(headings[0], ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("true", headings[0].GetAttribute("aria-expanded"));
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("false", headings[0].GetAttribute("aria-expanded"));
        Assert.Equal("true", headings[1].GetAttribute("aria-expanded"));
        Assert.Single(ctx.AllByClass("aw-menu-content"));
        ctx.Key(PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("false", headings[1].GetAttribute("aria-expanded"));
        Assert.Empty(ctx.AllByClass("aw-menu-content"));
        Assert.Same(headings[1], ctx.Host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void MenuBarKeyboardWrapsAcrossDisabledHeadingAndKeepsTheMenuOpen()
    {
        using var ctx = Mount(new MenuBar(
            new MenuBarItem("File", new MenuFlyoutItem("Open")),
            new MenuBarItem("Edit", new MenuFlyoutItem("Copy")),
            new MenuBarItem("Help", new MenuFlyoutItem("About")),
            new MenuBarItem("Disabled", new MenuFlyoutItem("Hidden")) { IsEnabled = false }), reduceMotion: true);
        var headings = ctx.AllByClass("fl-menu-heading");
        ctx.Key(PhysicalKey.Tab, "Tab");
        ctx.Key(PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("true", headings[0].GetAttribute("aria-expanded"));

        ctx.Key(PhysicalKey.ArrowLeft, "ArrowLeft");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("false", headings[0].GetAttribute("aria-expanded"));
        Assert.Equal("true", headings[2].GetAttribute("aria-expanded"));

        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("false", headings[2].GetAttribute("aria-expanded"));
        Assert.Equal("true", headings[0].GetAttribute("aria-expanded"));
        Assert.Single(ctx.AllByClass("aw-menu-content"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MenuBarHoverStaysClosedAndInitialPressOpensOnlyOnce(bool holdMouse)
    {
        var openEvents = new List<bool>();
        using var ctx = Mount(new MenuBar(
            new MenuBarItem("File", new MenuFlyoutItem("New")) { IsOpenChanged = openEvents.Add },
            new MenuBarItem("Edit", new MenuFlyoutItem("Copy"))), reduceMotion: true);
        var clock = new ManualUIClock();
        ctx.Host.Root.Clock = clock;
        var headings = ctx.AllByClass("fl-menu-heading");
        var first = headings[0].GetBoundingClientRect().Center;

        void Send(RawPointerEventType kind, PointerButtons held, PointerButtons changed)
        {
            ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(kind, PointerType.Mouse,
                1, first, held, changed, KeyModifiers.None, clock.Now));
            for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        }

        Send(RawPointerEventType.Move, PointerButtons.None, PointerButtons.None);
        if (holdMouse)
        {
            Send(RawPointerEventType.Down, PointerButtons.Left, PointerButtons.Left);
            Assert.Equal([true], openEvents);
            Assert.Single(ctx.AllByClass("aw-menu-content"));
        }
        clock.Advance(TimeSpan.FromMilliseconds(101));
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal(holdMouse ? 1 : 0, openEvents.Count);
        Assert.Equal(holdMouse ? 1 : 0, ctx.AllByClass("aw-menu-content").Count);
        clock.Advance(TimeSpan.FromMilliseconds(249));
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal(holdMouse ? 1 : 0, openEvents.Count);
        if (holdMouse)
        {
            Send(RawPointerEventType.Up, PointerButtons.None, PointerButtons.Left);
            Assert.Equal([true], openEvents);
            Assert.Single(ctx.AllByClass("aw-menu-content"));
        }
        else
        {
            // Accessibility/keyboard activation still bypasses the mouse-press guard.
            ctx.Click(headings[0]);
        }
        Assert.Equal([true], openEvents);
        var second = headings[1].GetBoundingClientRect().Center;
        ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move,
            PointerType.Mouse, 1, second, PointerButtons.None, PointerButtons.None,
            KeyModifiers.None, clock.Now));
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal([true, false], openEvents);
        Assert.Equal("true", headings[1].GetAttribute("aria-expanded"));
        Assert.Single(ctx.AllByClass("aw-menu-content"));
    }

    [Fact]
    public void MenuBarPointerTransfersImmediatelyOnlyAfterAnInitialMenuIsOpen()
    {
        using var ctx = Mount(new MenuBar(
            new MenuBarItem("File", new MenuFlyoutItem("New")),
            new MenuBarItem("Disabled", new MenuFlyoutItem("Hidden")) { IsEnabled = false },
            new MenuBarItem("Edit", new MenuFlyoutItem("Copy"))));
        var clock = new ManualUIClock();
        ctx.Host.Root.Clock = clock;
        var headings = ctx.AllByClass("fl-menu-heading");
        Move(headings[2]);
        Assert.Equal("false", headings[2].GetAttribute("aria-expanded"));
        ctx.Click(headings[0]);
        Assert.Equal("true", headings[0].GetAttribute("aria-expanded"));
        Move(headings[1]);
        Assert.Equal("true", headings[0].GetAttribute("aria-expanded"));
        Move(headings[2]);
        Assert.Equal("false", headings[0].GetAttribute("aria-expanded"));
        Assert.Equal("true", headings[2].GetAttribute("aria-expanded"));

        void Move(Element element)
        {
            ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move,
                PointerType.Mouse, 1, element.GetBoundingClientRect().Center,
                PointerButtons.None, PointerButtons.None, KeyModifiers.None, clock.Now), element);
            for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        }
    }

    [Fact]
    public void MenuBarRapidPointerRoundTripLeavesOnlyTheCurrentPopupInteractive()
    {
        using var ctx = Mount(new MenuBar(
            new MenuBarItem("File", new MenuFlyoutItem("New")),
            new MenuBarItem("Edit", new MenuFlyoutItem("Copy"))));
        var clock = new ManualUIClock();
        ctx.Host.Root.Clock = clock;
        var headings = ctx.AllByClass("fl-menu-heading");
        ctx.Click(headings[0]);
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        clock.Advance(TimeSpan.FromMilliseconds(32));
        ctx.Host.RunFrame();

        Move(headings[1]);
        Assert.Equal("true", headings[1].GetAttribute("aria-expanded"));
        clock.Advance(TimeSpan.FromMilliseconds(24));
        ctx.Host.RunFrame();
        Move(headings[0]);
        Assert.Equal("true", headings[0].GetAttribute("aria-expanded"));
        Assert.Equal("false", headings[1].GetAttribute("aria-expanded"));
        var live = Assert.Single(ctx.AllByClass("aw-menu-content"), p => p.GetAttribute("data-state") == "open");
        Assert.Equal(headings[0].Id, live.GetAttribute("aria-labelledby"));
        Assert.All(ctx.AllByClass("aw-menu-content").Where(p => !ReferenceEquals(live, p)),
            closing => Assert.Equal("true", closing.GetAttribute("aria-hidden")));

        clock.Advance(TimeSpan.FromMilliseconds(350));
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Same(live, Assert.Single(ctx.AllByClass("aw-menu-content")));
        Assert.Equal(1f, live.ComputedStyle!.Opacity);

        void Move(Element element)
        {
            ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move,
                PointerType.Mouse, 1, element.GetBoundingClientRect().Center,
                PointerButtons.None, PointerButtons.None, KeyModifiers.None, clock.Now), element);
            for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MenuBarCascadeKeepsItsOwnRevealCadenceAndHonorsReducedMotion(bool reduceMotion)
    {
        using var ctx = Mount(new MenuBar(
            new MenuBarItem("File", new MenuFlyoutSubItem("New", new MenuFlyoutItem("Plain Text Document")))),
            reduceMotion);
        var clock = new ManualUIClock();
        ctx.Host.Root.Clock = clock;
        ctx.Key(PhysicalKey.Tab, "Tab");
        ctx.Key(PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 5; i++) ctx.Host.RunFrame();
        var parent = Assert.Single(ctx.AllByClass("aw-menu-content"));
        // Match the native recording: the parent is stationary before New opens.
        clock.Advance(TimeSpan.FromMilliseconds(340));
        ctx.Host.RunFrame();
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        for (int i = 0; i < 5; i++) ctx.Host.RunFrame();
        var nested = Assert.Single(ctx.AllByClass("aw-menu-content"), p => !ReferenceEquals(p, parent));
        Assert.Contains(nested.GetAttribute("data-side"), new[] { "left", "right" });
        Assert.Equal(1f, nested.ComputedStyle!.Opacity);
        if (reduceMotion)
        {
            Assert.DoesNotContain("fl-menubar-reveal", parent.ComputedStyle!.AnimationName);
            Assert.DoesNotContain("fl-menubar-reveal", nested.ComputedStyle!.AnimationName);
            Assert.Equal(1f, parent.ComputedStyle.Opacity);
            Assert.Equal(1f, nested.ComputedStyle.Opacity);
        }
        else
        {
            Assert.Contains("fl-menubar-reveal", parent.ComputedStyle!.AnimationName);
            Assert.Contains("fl-menubar-reveal", nested.ComputedStyle!.AnimationName);
            Assert.True(parent.ComputedStyle.AnimationDuration[0] > 0);
            Assert.Equal(275f / 250f, nested.ComputedStyle.AnimationDuration[0] /
                parent.ComputedStyle.AnimationDuration[0], 3);
            var start = nested.GetBoundingClientRect();
            var anchor = start.Y + nested.ComputedStyle.ClipPath.InsetTop.Resolve((float)start.Height);
            clock.Advance(TimeSpan.FromMilliseconds(320));
            ctx.Host.RunFrame();
            var settled = nested.GetBoundingClientRect();
            Assert.InRange(settled.Y - start.Y, settled.Height * .69f, settled.Height * .76f);
            Assert.InRange(anchor - settled.Y, -1, 1);
        }
    }

    [Fact]
    public void MenuBarSubmenuKeepsHorizontalKeysForItsOwnOpenAndClose()
    {
        using var ctx = Mount(new MenuBar(
            new MenuBarItem("File", new MenuFlyoutSubItem("Send to", new MenuFlyoutItem("Archive"))),
            new MenuBarItem("Edit", new MenuFlyoutItem("Copy"))), reduceMotion: true);
        var headings = ctx.AllByClass("fl-menu-heading");
        ctx.Key(PhysicalKey.Tab, "Tab");
        ctx.Key(PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        var submenu = Assert.Single(ctx.AllByClass("fl-menubar-entry"));
        Assert.Same(submenu, ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("true", headings[0].GetAttribute("aria-expanded"));
        Assert.Equal("false", headings[1].GetAttribute("aria-expanded"));
        Assert.Same(Assert.Single(ctx.AllByClass("fl-menubar-cascade-entry")), ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.ArrowLeft, "ArrowLeft");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Empty(ctx.AllByClass("fl-menubar-cascade-entry"));
        Assert.Same(submenu, ctx.Host.Root.FocusManager.FocusedElement);
        Assert.Equal("true", headings[0].GetAttribute("aria-expanded"));
    }

    [Fact]
    public void MenuBarHomeEndAndKeyboardCommandsSkipDisabledRowsAndSeparators()
    {
        int selected = 0;
        using var ctx = Mount(new MenuBar(new MenuBarItem("File",
            new MenuFlyoutItem("Unavailable", () => selected = -1) { IsEnabled = false },
            new MenuFlyoutItem("New", () => selected = 1),
            new MenuFlyoutSeparator(),
            new MenuFlyoutItem("Save", () => selected = 2))), reduceMotion: true);
        var heading = Assert.Single(ctx.AllByClass("fl-menu-heading"));
        ctx.Key(PhysicalKey.Tab, "Tab");
        ctx.Key(PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        var entries = ctx.AllByClass("fl-menubar-entry");
        Assert.Equal(3, entries.Count);
        Assert.Same(entries[1], ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.End, "End");
        Assert.Same(entries[2], ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.Home, "Home");
        Assert.Same(entries[1], ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Same(entries[2], ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.Enter, "Enter");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal(2, selected);
        Assert.Equal("false", heading.GetAttribute("aria-expanded"));
        Assert.Empty(ctx.AllByClass("aw-menu-content"));
    }

    [Fact]
    public void MenuBarRadioChoiceSurvivesDismissalAndDoesNotChangeAnotherGroup()
    {
        var landscape = new RadioMenuFlyoutItem("Landscape", "Orientation");
        var portrait = new RadioMenuFlyoutItem("Portrait", "Orientation", true);
        var small = new RadioMenuFlyoutItem("Small icons", "Size", true);
        var large = new RadioMenuFlyoutItem("Large icons", "Size");
        using var ctx = Mount(new MenuBar(new MenuBarItem("View", landscape, portrait,
            new MenuFlyoutSeparator(), small, large)), reduceMotion: true);
        var heading = Assert.Single(ctx.AllByClass("fl-menu-heading"));
        ctx.Click(heading);
        ctx.Click(ctx.AllByClass("fl-menubar-entry")[0]);
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Equal("false", heading.GetAttribute("aria-expanded"));
        Assert.Empty(ctx.AllByClass("aw-menu-content"));
        ctx.Click(heading);
        var entries = ctx.AllByClass("fl-menubar-entry");
        Assert.Equal(new[] { "true", "false", "true", "false" },
            entries.Select(row => row.GetAttribute("aria-checked")).ToArray());
        Assert.True(landscape.IsChecked);
        Assert.False(portrait.IsChecked);
        Assert.True(small.IsChecked);
        Assert.False(large.IsChecked);
    }


    [Fact]
    public void MenuBarUpwardRevealKeepsItsLowerEdgeAttachedToTheHeading()
    {
        using var ctx = Mount(new Div
        {
            Style = "margin-top:376px",
            Children = [new MenuBar(new MenuBarItem("File", new MenuFlyoutItem("New"),
                new MenuFlyoutItem("Open"), new MenuFlyoutItem("Save"), new MenuFlyoutItem("Exit")))]
        });
        var clock = new ManualUIClock();
        ctx.Host.Root.Clock = clock;
        ctx.Click(Assert.Single(ctx.AllByClass("fl-menu-heading")));
        for (int i = 0; i < 5; i++) ctx.Host.RunFrame();
        var popup = Assert.Single(ctx.AllByClass("aw-menu-content"));
        Assert.Equal("top", popup.GetAttribute("data-side"));
        var start = popup.GetBoundingClientRect();
        var startBottom = start.Bottom - popup.ComputedStyle!.ClipPath.InsetBottom.Resolve((float)start.Height);
        clock.Advance(TimeSpan.FromMilliseconds(70));
        ctx.Host.RunFrame();
        var moving = popup.GetBoundingClientRect();
        var movingBottom = moving.Bottom - popup.ComputedStyle!.ClipPath.InsetBottom.Resolve((float)moving.Height);
        clock.Advance(TimeSpan.FromMilliseconds(300));
        ctx.Host.RunFrame();
        var settled = popup.GetBoundingClientRect();
        Assert.InRange(start.Y - settled.Y, settled.Height * .43, settled.Height * .51);
        Assert.InRange(startBottom - settled.Bottom, -1, 1);
        Assert.InRange(movingBottom - settled.Bottom, -1, 1);
        Assert.InRange(moving.Y, settled.Y, start.Y);
    }


    [Fact]
    public void MenuBarLiveReducedMotionSettlesOpenCascadeAndCancelsExit()
    {
        using var ctx = Mount(new MenuBar(new MenuBarItem("File",
            new MenuFlyoutSubItem("New", new MenuFlyoutItem("Plain Text Document")),
            new MenuFlyoutItem("Save"))));
        var clock = new ManualUIClock();
        ctx.Host.Root.Clock = clock;
        ctx.Key(PhysicalKey.Tab, "Tab");
        var heading = Assert.Single(ctx.AllByClass("fl-menu-heading"));
        ctx.Key(PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        var parent = Assert.Single(ctx.AllByClass("aw-menu-content"));
        Assert.Contains("fl-menubar-reveal", parent.ComputedStyle!.AnimationName);
        clock.Advance(TimeSpan.FromMilliseconds(320));
        ctx.Host.RunFrame();

        ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        var cascade = Assert.Single(ctx.AllByClass("aw-menu-content"), e => !ReferenceEquals(e, parent));
        Assert.Contains("fl-menubar-reveal", cascade.ComputedStyle!.AnimationName);
        var child = Assert.Single(ctx.AllByClass("fl-menubar-cascade-entry"));
        Assert.Same(child, ctx.Host.Root.FocusManager.FocusedElement);

        Assert.True(ctx.Host.Pipeline.SetPrefersReducedMotion(true));
        for (int i = 0; i < 5; i++) ctx.Host.RunFrame();
        Assert.DoesNotContain("fl-menubar-reveal", parent.ComputedStyle!.AnimationName);
        Assert.DoesNotContain("fl-menubar-reveal", cascade.ComputedStyle!.AnimationName);
        Assert.Equal(0f, cascade.ComputedStyle.ClipPath.InsetTop.Resolve((float)cascade.GetBoundingClientRect().Height));
        Assert.Same(child, ctx.Host.Root.FocusManager.FocusedElement);
        ctx.Key(PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Same(parent, Assert.Single(ctx.AllByClass("aw-menu-content")));

        Assert.True(ctx.Host.Pipeline.SetPrefersReducedMotion(false));
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        ctx.Key(PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        Assert.Contains(ctx.AllByClass("aw-menu-content"), p => p.GetAttribute("data-state") == "closed");
        Assert.True(ctx.Host.Pipeline.SetPrefersReducedMotion(true));
        for (int i = 0; i < 5; i++) ctx.Host.RunFrame();
        Assert.Empty(ctx.AllByClass("aw-menu-content"));
        Assert.Same(heading, ctx.Host.Root.FocusManager.FocusedElement);
    }


    [Theory]
    [InlineData("hover")]
    [InlineData("leave")]
    [InlineData("click")]
    [InlineData("keyboard")]
    public void MenuBarCascadeSeparatesMouseDwellFromExplicitOpening(string gesture)
    {
        using var ctx = Mount(new MenuBar(new MenuBarItem("File",
            new MenuFlyoutSubItem("New", new MenuFlyoutItem("Plain Text Document")),
            new MenuFlyoutItem("Open"))), reduceMotion: true);
        var clock = new ManualUIClock();
        ctx.Host.Root.Clock = clock;
        ctx.Click(Assert.Single(ctx.AllByClass("fl-menu-heading")));
        for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        var rows = ctx.AllByClass("fl-menubar-entry");
        Assert.Equal(2, rows.Count);
        var branch = rows[0];

        void Move(Element row)
        {
            ctx.Host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move,
                PointerType.Mouse, 1, row.GetBoundingClientRect().Center,
                PointerButtons.None, PointerButtons.None, KeyModifiers.None, clock.Now), row);
            ctx.Host.RunFrame();
        }

        void Advance(int ms)
        {
            clock.Advance(TimeSpan.FromMilliseconds(ms));
            for (int i = 0; i < 4; i++) ctx.Host.RunFrame();
        }

        void Closed()
        {
            Assert.Equal("false", branch.GetAttribute("aria-expanded"));
            Assert.Empty(ctx.AllByClass("fl-menubar-cascade-entry"));
        }

        void Open()
        {
            Assert.Equal("true", branch.GetAttribute("aria-expanded"));
            Assert.Single(ctx.AllByClass("fl-menubar-cascade-entry"));
        }

        Move(branch);
        Closed();
        if (gesture == "click")
        {
            ctx.Click(branch);
            Advance(0);
            Open();
            return;
        }
        if (gesture == "keyboard")
        {
            ctx.Key(PhysicalKey.ArrowRight, "ArrowRight");
            Advance(0);
            Open();
            return;
        }

        Advance(70);
        Closed();
        if (gesture == "leave")
        {
            Move(rows[1]);
            Advance(450);
            Closed();
            Move(branch);
            Advance(70);
            Closed();
        }
        Advance(29);
        Closed();
        Advance(2);
        Open();
    }

}
