using AwAUI;
using AwAUI.Graphics;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

/// <summary>
/// Colour parity: renders real controls and samples the framebuffer, so accent fills, track colours and
/// semantic colours are locked to the Fluent theme instead of being asserted from stylesheet text.
/// </summary>
public sealed class ColorParityTests
{
    sealed class Surface(UIHost host) : IDisposable
    {
        public UIHost Host { get; } = host;
        public void Dispose() { Host.Root.Unmount(); Host.Dispose(); }

        public Color At(Element element, double fractionX = .5, double fractionY = .5)
        {
            var box = element.GetBoundingRect();
            return Pixel((int)Math.Round(box.X + box.Width * fractionX), (int)Math.Round(box.Y + box.Height * fractionY));
        }

        public Color Pixel(int x, int y)
        {
            using var snapshot = Host.CaptureSnapshot() ?? throw new InvalidOperationException("no snapshot");
            return Read(snapshot, x, y);
        }

        static Color Read(Bitmap snapshot, int x, int y)
        {
            var row = snapshot.GetRow(y);
            var index = x * 4;
            return snapshot.Format == PixelFormat.Bgra8888
                ? Color.FromRgb(row[index + 2], row[index + 1], row[index])
                : Color.FromRgb(row[index], row[index + 1], row[index + 2]);
        }

        /// <summary>Counts pixels close to <paramref name="expected"/> inside the element's box.</summary>
        public int Count(Element element, string expected, int tolerance = 6)
        {
            var (r, g, b) = Parse(expected);
            var box = element.GetBoundingRect();
            using var snapshot = Host.CaptureSnapshot() ?? throw new InvalidOperationException("no snapshot");
            var hits = 0;
            for (var y = (int)box.Y; y < (int)(box.Y + box.Height); y++)
                for (var x = (int)box.X; x < (int)(box.X + box.Width); x++)
                {
                    var pixel = Read(snapshot, x, y);
                    if (Math.Abs(ToByte(pixel.R) - r) <= tolerance &&
                        Math.Abs(ToByte(pixel.G) - g) <= tolerance &&
                        Math.Abs(ToByte(pixel.B) - b) <= tolerance) hits++;
                }
            return hits;
        }
    }

    static (Surface Surface, Element Control) Mount(Node content, Size? size = null, bool reduceMotion = false)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = size ?? new Size(420, 260) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        if (reduceMotion) host.Pipeline.SetPrefersReducedMotion(true);
        host.UseFluentUI();
        host.Mount(new Div { Style = "padding:20px;background-color:#ffffff", Children = [content] });
        host.RunFrame();
        return (new Surface(host), host.Root.RootElement.Children[0].Children[0]);
    }

    static byte ToByte(float value) => (byte)Math.Clamp((int)Math.Round(value * 255), 0, 255);

    static string Hex(Color color) => $"#{ToByte(color.R):X2}{ToByte(color.G):X2}{ToByte(color.B):X2}";

    static (int R, int G, int B) Parse(string hex) => (
        Convert.ToInt32(hex.Substring(1, 2), 16),
        Convert.ToInt32(hex.Substring(3, 2), 16),
        Convert.ToInt32(hex.Substring(5, 2), 16));

    static Element ByClass(Surface surface, string name) => Find(surface.Host.Root.RootElement, name)
        ?? throw new InvalidOperationException("missing " + name);

    static Element? Find(Element element, string name)
    {
        if (element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(name)) return element;
        foreach (var child in element.Children)
            if (Find(child, name) is { } found) return found;
        return null;
    }

    [Fact]
    public void ToggleSplitCheckedChevronUsesItsCheckedResource()
    {
        var (surface, _) = Mount(new ToggleSplitButton("Bullets")
        {
            Style = "--SplitButtonForegroundSecondary:#546476;--SplitButtonForegroundChecked:#F1F2F3;",
        }, reduceMotion: true);
        using (surface)
        {
            var primary = ByClass(surface, "aw-split-button-primary");
            var arrow = ByClass(surface, "aw-split-button-toggle");
            var indicator = Assert.Single(arrow.Children, e => e.GetAttribute("part") == "indicator");
            Assert.Equal("#546476", Hex(indicator.ComputedStyle!.BackgroundColor.Value));
            surface.Host.Root.Input.Click(primary);
            for (int i = 0; i < 4; i++) surface.Host.RunFrame();
            Assert.Equal("true", primary.GetAttribute("aria-pressed"));
            Assert.Equal("#F1F2F3", Hex(indicator.ComputedStyle!.BackgroundColor.Value));
        }
    }


    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ComboBoxQuickReleaseFinishesTheDownSegmentWithoutSnapping(bool reducedMotion)
    {
        var (surface, _) = Mount(new ComboBox("Green", "Red")
        {
            DefaultSelectedIndex = 0, Style = "width:200px",
        }, reduceMotion: reducedMotion);
        using (surface)
        {
            var host = surface.Host;
            var clock = new ManualUIClock();
            host.Root.Clock = clock;
            var trigger = ByClass(surface, "aw-combobox");
            var arrow = ByClass(surface, "aw-combobox-indicator");
            var at = trigger.GetBoundingRect().Center;
            void Pointer(RawPointerEventType type, PointerButtons held, PointerButtons changed) =>
                host.Root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 1, at,
                    held, changed, KeyModifiers.None, clock.Now), trigger);

            host.RunFrame();
            float Y() => arrow.GetBoundingClientRect().Y;
            var rest = Y();
            Pointer(RawPointerEventType.Down, PointerButtons.Left, PointerButtons.Left);
            host.RunFrame();
            clock.Advance(TimeSpan.FromMilliseconds(30));
            host.RunFrame();
            var before = Y();
            Pointer(RawPointerEventType.Cancel, PointerButtons.None, PointerButtons.None);
            host.RunFrame();
            if (reducedMotion)
            {
                Assert.Equal(rest, Y());
                Assert.Null(trigger.GetAttributeOverride("data-fw-chevron-phase"));
                return;
            }
            Assert.Equal("press", trigger.GetAttributeOverride("data-fw-chevron-phase"));
            Assert.InRange(Math.Abs(Y() - before), 0, .01f);
            clock.Advance(TimeSpan.FromMilliseconds(90));
            host.RunFrame();
            Assert.True(Y() >= before);
            Assert.Equal("press", trigger.GetAttributeOverride("data-fw-chevron-phase"));
            clock.Advance(TimeSpan.FromMilliseconds(31));
            for (int i = 0; i < 4; i++) host.RunFrame();
            Assert.Equal("release", trigger.GetAttributeOverride("data-fw-chevron-phase"));
            Assert.InRange(Y() - rest, 1.80f, 1.90f);
            clock.Advance(TimeSpan.FromMilliseconds(83));
            host.RunFrame();
            Assert.InRange(Y() - rest, -.80f, -.70f);
            clock.Advance(TimeSpan.FromMilliseconds(220));
            for (int i = 0; i < 4; i++) host.RunFrame();
            Assert.Equal(rest, Y(), 2);
            Assert.Null(trigger.GetAttributeOverride("data-fw-chevron-phase"));
        }
    }


    [Fact]
    public void ClosedComboKeyboardFocusPaintsNativeGapAndBluePillButPointerFocusDoesNot()
    {
        var picker = new ComboBox("Green", "Red") { DefaultSelectedIndex = 0, Style = "width:200px;" };
        var (surface, _) = Mount(new Div { Style = "background-color:#F3F3F3;padding:24px;width:350px;", Children = [picker] }, reduceMotion: true);
        using (surface)
        {
            var host = surface.Host;
            var trigger = ByClass(surface, "aw-combobox");
            trigger.SetStyleOverride("--ComboBoxItemPillFillBrush", "#0067C0");
            var box = trigger.GetBoundingRect();
            int x = (int)box.X + 100;
            int y = (int)box.Y;
            var plate = Hex(surface.Pixel(x, y + 8));
            Assert.NotEqual("#F3F3F3", plate);
            Assert.Equal("#F3F3F3", Hex(surface.Pixel(x, y - 1)));

            Assert.True(host.Root.FocusManager.Focus(trigger, FocusOrigin.Keyboard));
            for (int i = 0; i < 4; i++) host.RunFrame();
            Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
            Assert.Equal(plate, Hex(surface.Pixel(x, y - 1)));
            Assert.NotEqual(plate, Hex(surface.Pixel(x, y - 3)));
            Assert.Equal("#0067C0", Hex(surface.Pixel((int)box.X + 2, (int)box.Center.Y)));

            trigger.Blur();
            host.Root.FocusManager.Focus(trigger, FocusOrigin.Pointer);
            for (int i = 0; i < 4; i++) host.RunFrame();
            Assert.Equal("#F3F3F3", Hex(surface.Pixel(x, y - 1)));
            Assert.NotEqual("#0067C0", Hex(surface.Pixel((int)box.X + 2, (int)box.Center.Y)));
        }
    }

    const string Accent = "#005FB8";
    [Fact]
    public void EditableComboSelectedTextUsesItsOwnNativeBlueNotTheUnderline()
    {
        var (surface, _) = Mount(new ComboBox("8", "9", "10", "11")
        {
            Header = "Font Size", IsEditable = true, DefaultSelectedIndex = 2, Style = "width:200px",
        }, reduceMotion: true);
        using (surface)
        {
            var text = Assert.Single(Descendants(surface.Host.Root.RootElement).OfType<InputElement>());
            text.SetStyleOverride("--TextControlSelectionHighlightColor", "#0078D4");
            Assert.Equal("10", text.Value);
            text.Focus();
            text.SetSelectionRange(2, 2);
            surface.Host.RunFrame();
            Assert.Equal(0, surface.Count(text, "#0078D4", 0));

            text.SetSelectionRange(0, 2);
            surface.Host.RunFrame();
            Assert.Equal(0, text.SelectionStart);
            Assert.Equal(2, text.SelectionEnd);
            Assert.True(surface.Count(text, "#0078D4", 0) >= 30, "Selected glyphs must have the native blue text background.");

            text.SetSelectionRange(2, 2);
            surface.Host.RunFrame();
            Assert.Equal(0, surface.Count(text, "#0078D4", 0));
        }

        static IEnumerable<Element> Descendants(Element node)
        {
            yield return node;
            foreach (var child in node.Children)
                foreach (var result in Descendants(child))
                    yield return result;
        }
    }


    [Fact]
    public void AccentButtonUsesTheThemeAccentFill()
    {
        var (surface, control) = Mount(new Button("保存") { IsAccent = true });
        using (surface) Assert.Equal(Accent, Hex(surface.At(control, .1, .5)));
    }

    [Fact]
    public void StandardButtonStaysNeutral()
    {
        var (surface, control) = Mount(new Button("取消"));
        using (surface)
        {
            var rest = surface.At(control, .1, .5);
            Assert.True(ToByte(rest.R) > 240 && ToByte(rest.G) > 240 && ToByte(rest.B) > 240,
                $"rest fill was {Hex(rest)}");
            Assert.Equal(0, surface.Count(control, Accent));
        }
    }

    [Fact]
    public void ToggleButtonUsesTheAccentOnlyWhileChecked()
    {
        var (surface, item) = Mount(new ToggleButton("ToggleButton"), reduceMotion: true);
        using (surface)
        {
            Assert.NotEqual(Accent, Hex(surface.At(item, .12, .5)));
            Assert.Equal("false", item.GetAttribute("aria-pressed"));
            surface.Host.Root.Input.Click(item);
            surface.Host.RunFrame();
            Assert.Equal("true", item.GetAttribute("aria-pressed"));
            Assert.Equal(Accent, Hex(surface.At(item, .12, .5)));
            surface.Host.Root.Input.Click(item);
            surface.Host.RunFrame();
            Assert.Equal("false", item.GetAttribute("aria-pressed"));
            Assert.NotEqual(Accent, Hex(surface.At(item, .12, .5)));
        }
    }

    [Fact]
    public void NumberBoxFocusUsesWinUISelectionAccent()
    {
        var (surface, _) = Mount(new NumberBox { DefaultValue = 10, Style = "width:143px;--TextControlSelectionHighlightColor:#0078D4;" });
        using (surface)
        {
            var input = Assert.IsType<InputElement>(ByClass(surface, "afu-input"));
            Assert.Equal(0, surface.Count(input, "#0078D4", tolerance: 0));
            input.Focus();
            surface.Host.RunFrame();
            Assert.Equal("10", input.SelectedText);
            Assert.InRange(surface.Count(input, "#0078D4", tolerance: 0), 100, 450);
        }
    }

    [Fact]
    public void ToggleSwitchTrackDiffersBetweenOffAndOn()
    {
        var (offSurface, offControl) = Mount(new ToggleSwitch());
        using var _ = offSurface;
        var offTrack = ByClass(offSurface, "fw-input-switch").Children[0];
        var off = Hex(offSurface.At(offTrack, .2, .5));

        var (onSurface, onControl) = Mount(new ToggleSwitch { DefaultIsOn = true });
        using var __ = onSurface;
        var onTrack = ByClass(onSurface, "fw-input-switch").Children[0];
        var on = Hex(onSurface.At(onTrack, .2, .5));

        Assert.NotEqual(off, on);
        Assert.Equal(Accent, on);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public void CheckBoxUsesTheMeasuredVectorMarkFootprint(bool? initial)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(180, 90) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        host.UseFluentUI();
        host.Pipeline.SetPrefersReducedMotion(true);
        host.Mount(new Div
        {
            Style = "padding:20px;background-color:#f3f3f3",
            Children = [new CheckBox("Sample") { IsThreeState = true, DefaultIsChecked = initial }],
        });
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        host.RunFrame();
        var box = ByClass(surface, "fw-input-check").Children[0].GetBoundingRect();
        int left = (int)Math.Round(box.X), top = (int)Math.Round(box.Y);
        var mark = new List<(int X, int Y)>();
        using var bitmap = host.CaptureSnapshot() ?? throw new InvalidOperationException("Missing checkbox frame");
        for (int y = 4; y < 16; y++)
        {
            var row = bitmap.GetRow(top + y);
            for (int x = 4; x < 16; x++)
            {
                var pixel = row.Slice((left + x) * 4, 3);
                // The 1 DIP half-selected line straddles two rows at this 100% fixture.
                // Use red coverage (the accent's red channel is zero), not a fully opaque cutoff.
                var red = pixel[bitmap.Format == PixelFormat.Bgra8888 ? 2 : 0];
                if (red > (initial == true ? 185 : 100)) mark.Add((x, y));
            }
        }
        Assert.NotEmpty(mark);
        int width = mark.Max(p => p.X) - mark.Min(p => p.X) + 1;
        int height = mark.Max(p => p.Y) - mark.Min(p => p.Y) + 1;
        Assert.InRange(width, initial == true ? 9 : 7, initial == true ? 11 : 10);
        Assert.InRange(height, initial == true ? 6 : 1, initial == true ? 8 : 2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CheckBoxRevealsTheSourceVectorPathOrShowsItImmediatelyInReducedMotion(bool reducedMotion)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(180, 90) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        var clock = new ManualUIClock();
        host.Root.Clock = clock;
        host.UseFluentUI();
        host.Pipeline.SetPrefersReducedMotion(reducedMotion);
        host.Mount(new Div
        {
            Style = "padding:20px;background-color:#f3f3f3",
            Children = [new CheckBox("Sample")],
        });
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        host.RunFrame();
        var control = ByClass(surface, "fw-input-check");
        var box = control.Children[0].GetBoundingRect();
        int left = (int)Math.Round(box.X), top = (int)Math.Round(box.Y);
        int MarkWidth()
        {
            int first = 20, last = -1;
            using var frame = host.CaptureSnapshot() ?? throw new InvalidOperationException("Missing checkbox frame");
            for (int y = 4; y < 16; y++)
            {
                var row = frame.GetRow(top + y);
                int red = frame.Format == PixelFormat.Bgra8888 ? 2 : 0;
                for (int x = 4; x < 16; x++)
                {
                    if (row[(left + x) * 4 + red] <= 120) continue;
                    first = Math.Min(first, x);
                    last = Math.Max(last, x);
                }
            }
            return Math.Max(0, last - first + 1);
        }
        host.Root.Input.Click(control);
        host.RunFrame();
        Assert.Equal(Accent, Hex(surface.Pixel(left + 10, top + 2)));
        int first = MarkWidth();
        clock.Advance(TimeSpan.FromMilliseconds(150));
        host.RunFrame();
        int middle = MarkWidth();
        clock.Advance(TimeSpan.FromMilliseconds(300));
        host.RunFrame();
        int settled = MarkWidth();

        Assert.InRange(settled, 9, 12);
        if (reducedMotion)
        {
            Assert.Equal(settled, first);
            Assert.Equal(settled, middle);
        }
        else
        {
            Assert.True(first < middle && middle < settled, $"path widths: {first} / {middle} / {settled}");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UnselectedRadioShowsPressPreviewWithoutCommittingSelection(bool reducedMotion)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(180, 90) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        var clock = new ManualUIClock();
        host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(reducedMotion);
        host.UseFluentUI();
        host.Mount(new Div
        {
            Style = "padding:20px;background-color:#f3f3f3",
            Children = [new RadioButton("Option 1")],
        });
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        host.RunFrame();
        var control = ByClass(surface, "fw-input-radio");
        var track = control.Children[0].GetBoundingRect();
        var center = new Point(track.X + 10, track.Y + 10);
        void Pointer(RawPointerEventType type, PointerButtons pressed)
        {
            host.Root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 1, center,
                pressed, type == RawPointerEventType.Up ? PointerButtons.Left : pressed, KeyModifiers.None, clock.Now), control);
            host.RunFrame();
        }
        Pointer(RawPointerEventType.Move, PointerButtons.None);
        var hovered = ToByte(surface.Pixel((int)center.X, (int)track.Y + 3).R);
        Pointer(RawPointerEventType.Down, PointerButtons.Left);
        var pressed = ToByte(surface.Pixel((int)center.X, (int)track.Y + 3).R);
        Assert.True(pressed < hovered, $"plate should switch immediately: {hovered} -> {pressed}");
        Assert.Equal("false", control.GetAttribute("aria-checked"));
        clock.Advance(TimeSpan.FromMilliseconds(220));
        host.RunFrame();
        Assert.InRange(ToByte(surface.Pixel((int)center.X, (int)center.Y).R), 245, 255);

        Pointer(RawPointerEventType.Up, PointerButtons.None);
        host.RunFrame();
        Assert.True(ToByte(surface.Pixel((int)center.X, (int)center.Y).R) < 240);
        // DispatchPointer injects the raw transitions; model the platform's completed click separately.
        host.Root.Input.Click(ByClass(surface, "fw-input-radio"));
        host.RunFrame();
        Assert.Equal("true", ByClass(surface, "fw-input-radio").GetAttribute("aria-checked"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NavigationViewIndicatorNeverPaintsAcrossTheRowGap(bool reducedMotion)
    {
        var platform = new HeadlessPlatform();
        var clock = new ManualUIClock();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(720, 480) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(reducedMotion);
        host.UseFluentUI();
        var one = new NavigationViewItem("One");
        var two = new NavigationViewItem("Two");
        var nav = new NavigationView(one, two)
        {
            PaneDisplayMode = NavigationViewPaneDisplayMode.Left,
            Style = "width:600px;height:400px",
        };
        host.Mount(nav);
        void Frame() { for (int i = 0; i < 4; i++) host.RunFrame(); }
        Frame();
        var incoming = ByClass(surface, "fl-nav-pill-incoming").Parent!;
        var outgoing = ByClass(surface, "fl-nav-pill-outgoing").Parent!;
        var oldBounds = incoming.BoundingRect;
        nav.Invoke(two);
        Frame();
        clock.Advance(TimeSpan.FromMilliseconds(200));
        Frame();
        incoming = ByClass(surface, "fl-nav-pill-incoming").Parent!;
        outgoing = ByClass(surface, "fl-nav-pill-outgoing").Parent!;
        var newBounds = incoming.BoundingRect;
        Assert.Equal(oldBounds.Y, outgoing.BoundingRect.Y, 0.5);
        int x = (int)Math.Round(newBounds.X) + 1;
        int Blue(double top, double end)
        {
            int blue = 0;
            for (int y = (int)Math.Ceiling(top); y < (int)Math.Floor(end); y++)
            {
                var color = surface.Pixel(x, y);
                if (ToByte(color.B) > ToByte(color.R) + 55) blue++;
            }
            return blue;
        }

        Assert.Equal(0, Blue(oldBounds.Bottom, newBounds.Y));
        Assert.Equal(!reducedMotion, Blue(oldBounds.Y, oldBounds.Bottom) > 0);
        Assert.True(Blue(newBounds.Y, newBounds.Bottom) > 0);
        clock.Advance(TimeSpan.FromMilliseconds(600));
        Frame();
        Assert.Equal(0, Blue(oldBounds.Y, oldBounds.Bottom));
        Assert.InRange(Blue(newBounds.Y, newBounds.Bottom), 14, 16);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SelectorBarSelectionAppearsInPlaceAndNeverCrossesOtherItems(bool reducedMotion)
    {
        var platform = new HeadlessPlatform();
        var clock = new ManualUIClock();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(480, 180) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(reducedMotion);
        host.UseFluentUI();
        var selector = new SelectorBar(new SelectorBarItem("Recent"), new SelectorBarItem("Shared"),
            new SelectorBarItem("Favorites"), new SelectorBarItem("Disabled") { IsEnabled = false });
        host.Mount(new Div { Style = "padding:12px;background:#f3f3f3", Children = [selector] });
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        void Frame() { for (int i = 0; i < 4; i++) host.RunFrame(); }
        Frame();
        var bar = ByClass(surface, "fl-selector-standard");
        var rows = bar.Children.Where(e => e.ClassName.Contains("fl-selector-item")).ToArray();
        Assert.Equal(4, rows.Length);
        var boxes = rows.Select(e => e.BoundingRect).ToArray();
        Assert.All(boxes, box => Assert.Equal(40, box.Height, 0.1));
        Assert.Equal(boxes[0].Right, boxes[1].X, 0.1);
        var pill = ByClass(surface, "fl-selector-pill");
        var bounds = pill.BoundingRect;
        Assert.Equal(16, bounds.Width, 0.1);
        Assert.Equal(3, bounds.Height, 0.1);
        Assert.Equal(boxes[0].Y + 40, bounds.Y + 3, 0.1);
        int Blue(int i)
        {
            var row = boxes[i];
            int y = (int)Math.Round(row.Y + row.Height - 2);
            return Enumerable.Range((int)Math.Ceiling(row.X), (int)Math.Floor(row.Width))
                .Count(x =>
                {
                    var pixel = surface.Pixel(x, y);
                    return ToByte(pixel.B) > ToByte(pixel.R) + 45;
                });
        }
        Assert.Equal(16, Blue(0));
        selector.Select(2);
        Frame();
        clock.Advance(TimeSpan.FromMilliseconds(60));
        Frame();
        Assert.Equal(0, Blue(0));
        Assert.Equal(0, Blue(1));
        if (reducedMotion) Assert.Equal(16, Blue(2));
        else Assert.InRange(Blue(2), 5, 15);
        selector.Select(3);
        Assert.Equal(2, selector.SelectedIndex);
        clock.Advance(TimeSpan.FromMilliseconds(240));
        Frame();
        Assert.Equal(16, Blue(2));
    }

    [Fact]
    public void ListViewSelectedRowPaintsAnInsetPillWithoutASelectionOutline()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(460, 260) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        host.Pipeline.SetPrefersReducedMotion(true);
        host.UseFluentUI();
        host.Mount(new Div
        {
            Style = "padding:20px;background:#f3f3f3",
            Children = [new ListView(new[] { "Kendall Collins", "Henry Ross" })
                { DefaultSelectedIndex = 0, Style = "width:350px;border:1px solid transparent" }],
        });
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        for (int i = 0; i < 4; i++) host.RunFrame();
        var first = ByClass(surface, "aw-listbox-item");
        var rect = first.BoundingRect;
        Assert.Equal(348, rect.Width, 0.1);
        Assert.Equal(40, rect.Height, 0.1);
        int x = (int)Math.Round(rect.X), y = (int)Math.Round(rect.Y);
        bool IsBlue(int px, int py)
        {
            var color = surface.Pixel(px, py);
            return ToByte(color.B) > ToByte(color.R) + 55;
        }
        Assert.Equal("true", first.GetAttribute("aria-selected"));
        Assert.False(IsBlue(x + 2, y + 20));
        Assert.True(IsBlue(x + 5, y + 20));
        Assert.False(IsBlue(x + 20, y + 1));
        Assert.False(IsBlue(x + (int)rect.Width - 1, y + 20));
        Assert.Equal(234, ToByte(surface.Pixel(x + 200, y + 20).R));
    }

    [Fact]
    public void ListViewMultipleChecksToggleTheirRowWithoutAddingTabStops()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(480, 240) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        host.UseFluentUI();
        host.Mount(new Div
        {
            Style = "padding:20px;background:#f3f3f3",
            Children = [new ListView(new[] { "One", "Two", "Three" })
                { SelectionMode = ListViewSelectionMode.Multiple, Style = "width:380px" }],
        });
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        void Frame() { for (int i = 0; i < 4; i++) host.RunFrame(); }
        Frame();
        var list = ByClass(surface, "fl-list-view-inline-checks");
        var items = list.Children.Where(e => e.ClassName.Contains("aw-listbox-item")).ToArray();
        Assert.Equal(3, items.Length);
        Assert.Equal("true", list.GetAttribute("aria-multiselectable"));
        Assert.DoesNotContain(items.SelectMany(e => e.Children), e => e.IsFocusable);
        bool Blue(Element row)
        {
            var b = row.BoundingRect;
            var pixel = surface.Pixel((int)b.X + 18, (int)b.Y + (int)(b.Height / 2) - 5);
            return ToByte(pixel.B) > ToByte(pixel.R) + 55;
        }
        Assert.All(items, row => Assert.False(Blue(row)));
        host.Root.Input.Click(items[0]);
        host.Root.Input.Click(items[1]);
        Frame();
        Assert.Equal(new[] { "true", "true", "false" }, items.Select(e => e.GetAttribute("aria-selected")));
        Assert.True(Blue(items[0]));
        Assert.True(Blue(items[1]));
        Assert.False(Blue(items[2]));
        host.Root.Input.Click(items[0]);
        Frame();
        Assert.Equal(new[] { "false", "true", "false" }, items.Select(e => e.GetAttribute("aria-selected")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProgressRingUsesItsOwnStartTimeAndHonorsReducedMotion(bool reduced)
    {
        var platform = new HeadlessPlatform();
        var clock = new ManualUIClock();
        clock.Advance(TimeSpan.FromMilliseconds(1250));
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(240, 180) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(reduced);
        host.UseFluentUI();
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        host.Mount(new Div { Style = "padding:20px;background:#fff", Children = [new ProgressRing { Diameter = 60, Foreground = "#0067c0" }] });
        void Render() { for (int i = 0; i < 4; i++) host.RunFrame(); }
        Render();
        var ring = ByClass(surface, "af-ring");
        int start = surface.Count(ring, "#0067c0", 15);
        clock.Advance(TimeSpan.FromMilliseconds(530));
        Render();
        int later = surface.Count(ring, "#0067c0", 15);
        if (reduced)
        {
            Assert.True(start > 70);
            Assert.Equal(start, later);
        }
        else
        {
            Assert.Equal(0, start);
            Assert.True(later > 70);
        }
    }

    [Fact]
    public void ProgressRingRetargetsDownwardEvenWhenCurrentPaintIsBelowTheNewValue()
    {
        var platform = new HeadlessPlatform();
        var clock = new ManualUIClock();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(240, 180) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(false);
        host.UseFluentUI();

        var probe = new ProgressRetargetProbe();
        host.Mount(probe);
        void Render() { for (int i = 0; i < 4; i++) host.RunFrame(); }
        Render();
        var ring = ByClass(surface, "af-ring");
        probe.Set(90);
        Render();
        clock.Advance(TimeSpan.FromMilliseconds(160));
        Render();
        int whileGrowing = surface.Count(ring, "#0067c0", 15);
        Assert.InRange(whileGrowing, 70, 400);

        probe.Set(45); // Below the old target (90), but still above the current arc (~18).
        Render();
        int retargeted = surface.Count(ring, "#0067c0", 15);
        Assert.True(retargeted > whileGrowing * 1.7, $"Rendered progress stalled: {whileGrowing} -> {retargeted}");
        Assert.Equal("45", ring.GetAttribute("aria-valuenow"));
        clock.Advance(TimeSpan.FromSeconds(2));
        Render();
        Assert.Equal(retargeted, surface.Count(ring, "#0067c0", 15));
    }

    private sealed class ProgressRetargetProbe : Component
    {
        private readonly State<double> _value = new(10);
        public void Set(double value) => _value.Value = value;
        protected override Node Build() => new Div
        {
            Style = "padding:20px;background:#fff;",
            Children = [new ProgressRing { IsIndeterminate = false, Diameter = 60, Value = _value.Value, Foreground = "#0067c0" }],
        };
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NonEditableComboBoxUsesItsSelectedPressedResources(bool reducedMotion)
    {
        var (surface, _) = Mount(new Div
        {
            Style = "padding-top:130px;background:#F3F3F3",
            Children = [new ComboBox("Blue", "Green", "Red", "Yellow")
                { DefaultSelectedIndex = 1, Style = "width:200px" }],
        }, new Size(360, 360), reducedMotion);
        using (surface)
        {
            var host = surface.Host;
            var clock = new ManualUIClock();
            host.Root.Clock = clock;
            var trigger = ByClass(surface, "aw-combobox");
            void Render() { for (int i = 0; i < 4; i++) host.RunFrame(); }
            void Advance(int milliseconds)
            {
                clock.Advance(TimeSpan.FromMilliseconds(milliseconds));
                Render();
            }

            host.Root.Input.Click(trigger);
            Render();
            Advance(250);
            var popup = ByClass(surface, "aw-combobox-popup");
            // Distinct opaque probes verify the stock semantic token path independent
            // of the platform acrylic/noise and the system accent.
            popup.SetStyleOverride("--ComboBoxItemBackgroundSelectedPointerOver", "#95AAC0");
            popup.SetStyleOverride("--ComboBoxItemBackgroundSelectedPressed", "#334E69");
            popup.SetStyleOverride("--ComboBoxItemForegroundSelected", "#010203");
            popup.SetStyleOverride("--ComboBoxItemForegroundSelectedPointerOver", "#010203");
            popup.SetStyleOverride("--ComboBoxItemForegroundSelectedPressed", "#F8E6A0");
            popup.SetStyleOverride("--ComboBoxItemPillFillBrush", "#0067C0");
            Render();

            var selected = Assert.Single(popup.Children, row => row.GetAttribute("aria-selected") == "true");
            var rect = selected.GetBoundingClientRect();
            var at = rect.Center;
            string Fill() => Hex(surface.Pixel((int)at.X, (int)at.Y));
            void Pointer(RawPointerEventType type, PointerButtons changed, PointerButtons held)
            {
                host.Root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 1, at,
                    changed, held, KeyModifiers.None, clock.Now), selected);
                Render();
            }

            Pointer(RawPointerEventType.Move, PointerButtons.None, PointerButtons.None);
            Advance(100);
            Assert.Equal("#95AAC0", Fill());
            Assert.Equal("#010203", Hex(selected.ComputedStyle!.Color.Value));
            int restingBlue = surface.Count(selected, "#0067C0", 10);
            Assert.InRange(restingBlue, 25, 55);

            Pointer(RawPointerEventType.Down, PointerButtons.Left, PointerButtons.Left);
            Assert.Equal("#334E69", Fill());
            Assert.Equal("#F8E6A0", Hex(selected.ComputedStyle!.Color.Value));
            Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
            Assert.Equal("true", selected.GetAttribute("aria-selected"));
            Advance(180);
            int pressedBlue = surface.Count(selected, "#0067C0", 10);
            Assert.InRange(pressedBlue, 15, restingBlue - 5);

            Pointer(RawPointerEventType.Cancel, PointerButtons.None, PointerButtons.None);
            Pointer(RawPointerEventType.Move, PointerButtons.None, PointerButtons.None);
            Advance(180);
            Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
            Assert.Equal("true", selected.GetAttribute("aria-selected"));
            Assert.Equal("#95AAC0", Fill());
            Assert.Equal("#010203", Hex(selected.ComputedStyle!.Color.Value));
            Assert.Equal(restingBlue, surface.Count(selected, "#0067C0", 10));
        }
    }


    [Fact]
    public void ComboBoxPaintsTheAccentPillOnlyOnTheSelectedRow()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(320, 420) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        host.Pipeline.SetPrefersReducedMotion(true);
        host.UseFluentUI();
        host.Mount(new Div
        {
            Style = "padding:160px 20px 20px;background-color:#f3f3f3",
            Children = [new ComboBox("Blue", "Green", "Red", "Yellow")
                { DefaultSelectedIndex = 1, Style = "width:200px" }],
        });
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        host.RunFrame();
        host.Root.Input.Click(ByClass(surface, "aw-combobox"));
        for (int i = 0; i < 4; i++) host.RunFrame();
        var popup = ByClass(surface, "aw-combobox-popup");
        var rows = popup.Children.Where(e => e.ClassName.Contains("aw-combobox-item")).ToArray();
        Assert.Equal(4, rows.Length);
        for (int i = 0; i < rows.Length; i++)
        {
            var rect = rows[i].GetBoundingClientRect();
            var pixel = surface.Pixel((int)rect.X + 2, (int)(rect.Y + rect.Height / 2));
            Assert.Equal(i == 1, ToByte(pixel.B) > ToByte(pixel.R) + 45);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HorizontalSliderPaintsTheFullRailButKeepsAnInsetValueAxis(bool reversed)
    {
        var (surface, slider) = Mount(new Slider
        {
            DefaultValue = 40, IsDirectionReversed = reversed, Style = "width:200px",
        });
        using (surface)
        {
            var bounds = slider.GetBoundingRect();
            var track = ByClass(surface, "fw-slider-track").GetBoundingRect();
            Assert.Equal(40, double.Parse(slider.GetAttribute("aria-valuenow")!, System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal(10, track.X - bounds.X, 0.3);
            Assert.Equal(180, track.Width, 0.3);
            int left = (int)Math.Round(bounds.X);
            int right = (int)Math.Round(bounds.Right);
            int y = (int)Math.Round(track.Y + track.Height / 2);
            var start = surface.Pixel(left + 3, y);
            var end = surface.Pixel(right - 3, y);
            Assert.Equal(!reversed, ToByte(start.B) > ToByte(start.R) + 50);
            Assert.Equal(reversed, ToByte(end.B) > ToByte(end.R) + 50);
            Assert.True(ToByte(start.R) < 180 && ToByte(end.R) < 180,
                $"both visual rail ends must be painted, got {Hex(start)} / {Hex(end)}");
        }
    }

    [Fact]
    public void CheckedCheckBoxPaintsTheAccent()
    {
        var (surface, control) = Mount(new CheckBox("选项") { DefaultIsChecked = true });
        using (surface)
            Assert.True(surface.Count(control, Accent) > 60, "the checked box must be filled with the accent colour");

        var (uncheckedSurface, uncheckedControl) = Mount(new CheckBox("选项"));
        using (uncheckedSurface)
            Assert.Equal(0, uncheckedSurface.Count(uncheckedControl, Accent));
    }


    [Fact]
    public void IndeterminateProgressBarHidesItsTrackAndRetainsAVisibleReducedMotionIndicator()
    {
        var platform = new HeadlessPlatform();
        var clock = new ManualUIClock();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(300, 160) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(true);
        host.UseFluentUI();
        host.Mount(new Div
        {
            Style = "padding:20px;background:#ffffff",
            Children = [new ProgressBar { Style = "width:130px", IsIndeterminate = true, Foreground = "#0067c0", Background = "#000000" }]
        });
        for (int i = 0; i < 4; i++) host.RunFrame();
        var bar = ByClass(surface, "af-progress");
        Assert.Null(Find(bar, "af-progress-track"));
        Assert.Equal("#FFFFFF", Hex(surface.At(bar, .1, .35)));
        Assert.Equal("#0067C0", Hex(surface.At(bar, .5, .35)));
        clock.Advance(TimeSpan.FromSeconds(4));
        host.RunFrame();
        Assert.Equal("#0067C0", Hex(surface.At(bar, .5, .35)));
    }

    [Fact]
    public void IndeterminateErrorUsesItsThemeBrushAndFillsTheControl()
    {
        var (surface, bar) = Mount(new ProgressBar
        {
            Style = "--ProgressBarErrorForegroundColor:#c42b1c;width:130px",
            ShowError = true,
            ShowPaused = true,
            IsIndeterminate = true
        }, reduceMotion: true);
        using (surface)
        {
            Assert.Null(Find(bar, "af-progress-track"));
            Assert.NotNull(Find(bar, "af-progress-settle"));
            Assert.Equal("#C42B1C", Hex(surface.At(bar, .15, .35)));
            Assert.Equal("#C42B1C", Hex(surface.At(bar, .85, .35)));
        }
    }

    [Fact]
    public void ProgressBarFillIsTheAccent()
    {
        var (surface, control) = Mount(new ProgressBar { Value = 50, Style = "width:200px" });
        using (surface)
        {
            var fill = ByClass(surface, "af-progress-fill");
            Assert.Equal(Accent, Hex(surface.At(fill, .2, .5)));
        }
    }

    [Fact]
    public void InfoBarSeverityColoursMatchFluentSemantics()
    {
        int Severity(InfoBarSeverity severity, string expected)
        {
            var (surface, control) = Mount(new InfoBar("标题", "消息")
            {
                Severity = severity, IsClosable = false, Style = "width:320px"
            });
            using (surface) return surface.Count(control, expected, tolerance: 12);
        }

        // Fluent light semantic colours: success #0f7b0f, critical #c42b1c.
        Assert.True(Severity(InfoBarSeverity.Success, "#0F7B0F") > 30, "success glyph colour missing");
        Assert.True(Severity(InfoBarSeverity.Error, "#C42B1C") > 30, "error glyph colour missing");
    }

    [Fact]
    public void TextRendersVisibleGlyphs()
    {
        var (surface, control) = Mount(new Text("Fluent") { Style = "font-size:24px;color:#000000" });
        using (surface)
        {
            var box = control.GetBoundingRect();
            var dark = 0;
            for (var y = (int)box.Y; y < (int)(box.Y + box.Height); y++)
                for (var x = (int)box.X; x < (int)(box.X + box.Width); x++)
                {
                    var pixel = surface.Pixel(x, y);
                    if (ToByte(pixel.R) < 80 && ToByte(pixel.G) < 80 && ToByte(pixel.B) < 80) dark++;
                }
            Assert.True(dark > 20, $"text produced only {dark} dark pixels");
        }
    }
    [Fact]
    public void KeyboardFocusPaintsTwoWinUiStrokes()
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(250, 100) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        host.UseFluentUI();
        host.Mount(new Div
        {
            Style = "padding:20px;background-color:#808080",
            Children = [new Button("Button")],
        });
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        host.RunFrame();
        var button = ByClass(surface, "fw-input-button");
        var bounds = button.GetBoundingRect();
        int left = (int)Math.Round(bounds.X);
        int y = (int)Math.Round(bounds.Y + bounds.Height / 2);
        Assert.Equal("#808080", Hex(surface.Pixel(left - 1, y)));

        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Tab,
            KeyModifiers.None, false, 0, TimeSpan.Zero, "Tab"));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.Tab,
            KeyModifiers.None, false, 0, TimeSpan.Zero, "Tab"));
        host.RunFrame();

        Assert.InRange(ToByte(surface.Pixel(left - 1, y).R), 200, 250);
        Assert.InRange(ToByte(surface.Pixel(left - 2, y).R), 0, 40);
        Assert.InRange(ToByte(surface.Pixel(left - 3, y).R), 0, 40);
        Assert.Equal("#808080", Hex(surface.Pixel(left - 4, y)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HyperlinkTabFocusUsesBothSystemStrokesButPointerFocusDoesNot(bool dark)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(270, 125) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        host.UseFluentUI();
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, dark
            ? AwAUI.Themes.Fluent.FluentThemeVariant.Dark
            : AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        int clicks = 0;
        host.Mount(new Div
        {
            Style = "padding:24px;background:#808080;",
            Children = [new HyperlinkButton("Read more") { OnClick = _ => clicks++ }],
        });
        host.RunFrame();
        var link = ByClass(surface, "fw-input-link");
        var bounds = link.GetBoundingRect();
        int left = (int)Math.Round(bounds.Left);
        int y = (int)Math.Round(bounds.Center.Y);
        Color Pixel(int offset) => surface.Pixel(left - offset, y);
        void AssertNoFocusInk()
        {
            for (int i = 1; i <= 5; i++) Assert.Equal("#808080", Hex(Pixel(i)));
        }
        AssertNoFocusInk();

        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Tab,
            KeyModifiers.None, false, 0, TimeSpan.Zero, "Tab"));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.Tab,
            KeyModifiers.None, false, 0, TimeSpan.Zero, "Tab"));
        host.RunFrame();
        Assert.Same(link, host.Root.FocusManager.FocusedElement);
        Assert.InRange(ToByte(Pixel(1).R), dark ? 0 : 200, dark ? 65 : 249);
        for (int i = 2; i <= 3; i++) Assert.InRange(ToByte(Pixel(i).R), dark ? 234 : 0, dark ? 255 : 40);
        Assert.Equal("#808080", Hex(Pixel(4)));

        link.Blur();
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, bounds.Center,
            PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, bounds.Center,
            PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
        host.RunFrame();
        Assert.Same(link, host.Root.FocusManager.FocusedElement);
        Assert.Equal(1, clicks);
        AssertNoFocusInk();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AccentButtonHoverPaintsTheNativeDuration(bool reducedMotion)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(250, 100) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        var clock = new ManualUIClock();
        host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(reducedMotion);
        host.UseFluentUI();
        host.Mount(new Div
        {
            Style = "padding:20px;background-color:#ffffff",
            Children = [new Button("Button") { IsAccent = true }],
        });
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        host.RunFrame();
        var button = ByClass(surface, "fw-input-button");
        var box = button.GetBoundingRect();
        string Painted() => Hex(surface.At(button, .1, .5));

        var rest = Painted();
        var hover = new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1,
            new Point(box.X + box.Width / 2, box.Y + box.Height / 2),
            PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.Zero);
        host.Root.Input.DispatchPointer(hover, button);
        host.RunFrame();
        var first = Painted();
        clock.Advance(TimeSpan.FromMilliseconds(41));
        host.RunFrame();
        var middle = Painted();
        clock.Advance(TimeSpan.FromMilliseconds(42));
        host.RunFrame();
        var final = Painted();

        Assert.NotEqual(rest, final);
        if (reducedMotion)
        {
            Assert.Equal(final, first);
            Assert.Equal(final, middle);
        }
        else
        {
            Assert.Equal(rest, first);
            Assert.NotEqual(rest, middle);
            Assert.NotEqual(final, middle);
            clock.Advance(TimeSpan.FromMilliseconds(20));
            host.RunFrame();
            Assert.Equal(final, Painted());
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ToggleSwitchKnobPaintsNativeHoverAndPressWidths(bool reducedMotion, bool isOn)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(250, 110) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        var clock = new ManualUIClock();
        host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(reducedMotion);
        host.UseFluentUI();
        host.Mount(new Div
        {
            Style = "padding:20px;background-color:#ffffff",
            Children = [new ToggleSwitch { DefaultIsOn = isOn }],
        });
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        host.RunFrame();

        var control = ByClass(surface, "fw-input-switch");
        var track = control.Children[0].GetBoundingRect();
        var center = new Point(track.X + 10, track.Y + 10);
        int[] KnobPixels()
        {
            int left = (int)Math.Round(track.X);
            int y = (int)Math.Round(center.Y);
            return Enumerable.Range(2, 36)
                .Where(x => isOn ? ToByte(surface.Pixel(left + x, y).R) > 190
                                 : ToByte(surface.Pixel(left + x, y).R) < 160)
                .ToArray();
        }

        int Width() => KnobPixels().Length;
        void Pointer(RawPointerEventType type, PointerButtons button)
        {
            host.Root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 1, center,
                button, button, KeyModifiers.None, clock.Now), control);
            host.RunFrame();
        }

        int rest = Width();
        Assert.InRange(rest, 11, 12);
        Pointer(RawPointerEventType.Move, PointerButtons.None);
        int hoverStart = Width();
        clock.Advance(TimeSpan.FromMilliseconds(83));
        host.RunFrame();
        int hover = Width();
        Assert.InRange(hover, 13, 14);
        Assert.Equal(reducedMotion ? hover : rest, hoverStart);

        Pointer(RawPointerEventType.Down, PointerButtons.Left);
        int pressStart = Width();
        clock.Advance(TimeSpan.FromMilliseconds(83));
        host.RunFrame();
        int pressed = Width();
        Assert.InRange(pressed, 16, 17);
        Assert.Equal(reducedMotion ? pressed : hover, pressStart);
        var painted = KnobPixels();
        if (isOn)
            Assert.InRange(painted[^1], 35, 37);
        else
            Assert.InRange(painted[0], 3, 4);
    }


    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ToggleSwitchSpaceHoldKeepsTheRestingTrackAndKnob(bool startOn)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(250, 110) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        var clock = new ManualUIClock();
        host.Root.Clock = clock;
        host.UseFluentUI();
        host.Mount(new Div
        {
            Style = "padding:20px;background-color:#f3f3f3",
            Children = [new ToggleSwitch { DefaultIsOn = startOn }],
        });
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        host.RunFrame();
        void Key(RawKeyEventType type, PhysicalKey physical, string logical)
        {
            host.Root.Input.DispatchKey(new RawKeyEvent(type, physical, KeyModifiers.None, false, 0, clock.Now, logical));
            host.RunFrame();
        }
        byte[] TrackRow()
        {
            using var frame = host.CaptureSnapshot() ?? throw new InvalidOperationException("Missing frame");
            var bounds = ByClass(surface, "fw-input-switch").Children[0].GetBoundingRect();
            return frame.GetRow((int)(bounds.Y + 10)).Slice((int)bounds.X * 4, 40 * 4).ToArray();
        }
        Key(RawKeyEventType.Down, PhysicalKey.Tab, "Tab");
        Key(RawKeyEventType.Up, PhysicalKey.Tab, "Tab");

        var control = ByClass(surface, "fw-input-switch");
        var rest = TrackRow();
        Key(RawKeyEventType.Down, PhysicalKey.Space, " ");
        clock.Advance(TimeSpan.FromMilliseconds(150));
        host.RunFrame();
        Assert.Equal(startOn ? "checked" : "unchecked", control.GetAttribute("data-state"));
        Assert.Equal(rest, TrackRow());

        Key(RawKeyEventType.Up, PhysicalKey.Space, " ");
        clock.Advance(TimeSpan.FromMilliseconds(500));
        host.RunFrame();
        Assert.Equal(startOn ? "unchecked" : "checked", control.GetAttribute("data-state"));
        Assert.False(rest.SequenceEqual(TrackRow()));
    }

    sealed class ToggleTrackFixture(bool startOn) : Component
    {
        public State<bool> IsOn { get; } = new(startOn);

        protected override Node Build() => new ToggleSwitch { IsOn = IsOn.Value };
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ToggleSwitchTrackOnlyFadesWhenTurningOn(bool reducedMotion)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(250, 110) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        using var surface = new Surface(host);
        var clock = new ManualUIClock();
        host.Root.Clock = clock;
        host.Pipeline.SetPrefersReducedMotion(reducedMotion);
        host.UseFluentUI();
        var fixture = new ToggleTrackFixture(true);
        host.Mount(new Div
        {
            Style = "padding:20px;background-color:#f3f3f3",
            Children = [fixture],
        });
        AwAUI.Themes.Fluent.FluentTheme.SetVariant(host.Root, AwAUI.Themes.Fluent.FluentThemeVariant.Light);
        host.RunFrame();

        string TrackColor() => Hex(surface.At(ByClass(surface, "fw-input-switch").Children[0]));
        string on = TrackColor();
        fixture.IsOn.Value = false;
        host.RunFrame();
        string firstOff = TrackColor();
        // The translucent 1 DIP stroke composites with the card, not with the off track fill.
        var offTrack = ByClass(surface, "fw-input-switch").Children[0].GetBoundingRect();
        var border = surface.Pixel((int)(offTrack.X + offTrack.Width / 2), (int)offTrack.Y);
        Assert.InRange(ToByte(border.R), 133, 135);
        Assert.Equal(ToByte(border.R), ToByte(border.G));
        Assert.Equal(ToByte(border.R), ToByte(border.B));
        clock.Advance(TimeSpan.FromMilliseconds(500));
        host.RunFrame();
        string off = TrackColor();
        Assert.NotEqual(on, off);
        Assert.Equal(off, firstOff);

        fixture.IsOn.Value = true;
        host.RunFrame();
        Assert.Equal(reducedMotion ? on : off, TrackColor());
        clock.Advance(TimeSpan.FromMilliseconds(500));
        host.RunFrame();
        Assert.Equal(on, TrackColor());
    }
}
