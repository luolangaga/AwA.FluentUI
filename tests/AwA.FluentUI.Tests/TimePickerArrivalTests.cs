using System.Globalization;
using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class TimePickerArrivalTests
{
    private static readonly TimeSpan Initial = new(18, 15, 0);

    [Fact]
    public void TwentyFourHourArrivalRendersOnlyQuarterHourMinuteChoices()
    {
        var picker = ArrivalPicker();
        using var fixture = new Fixture(picker);

        fixture.AssertFace("18", "15");
        fixture.Open();

        var columns = fixture.Columns();
        Assert.Equal(2, columns.Length);
        Assert.Equal("18", SelectedText(columns[0]));
        Assert.Equal("15", SelectedText(columns[1]));
        Assert.Equal(new[] { "00", "15", "30", "45" },
            columns[1].Children.Select(row => row.TextContent).Distinct().OrderBy(x => x).ToArray());

        fixture.Click(fixture.Action(accept: false));
        fixture.AssertClosed();
        fixture.AssertFace("18", "15");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ArrivalDraftCanBeCancelledAndOnlyConfirmationCommits(bool useKeyboard)
    {
        var selected = new List<TimeSpan?>();
        var changed = new List<TimeSpan>();
        var picker = ArrivalPicker();
        picker.SelectedTimeChanged = selected.Add;
        picker.TimeChanged = changed.Add;
        using var fixture = new Fixture(picker);

        fixture.Open();
        ChooseDraft();
        if (useKeyboard) fixture.Key(PhysicalKey.Escape, "Escape");
        else fixture.Click(fixture.Action(accept: false));
        fixture.AssertClosed();
        fixture.AssertFace("18", "15");
        Assert.Empty(selected);
        Assert.Empty(changed);

        fixture.Open();
        Assert.Equal("18", SelectedText(fixture.Columns()[0]));
        Assert.Equal("15", SelectedText(fixture.Columns()[1]));
        ChooseDraft();
        if (useKeyboard) fixture.Key(PhysicalKey.Enter, "Enter");
        else fixture.Click(fixture.Action(accept: true));

        fixture.AssertClosed();
        var expected = new TimeSpan(19, 30, 0);
        Assert.Equal((TimeSpan?)expected, Assert.Single(selected));
        Assert.Equal(expected, Assert.Single(changed));
        fixture.AssertFace("19", "30");

        fixture.Open();
        Assert.Equal("19", SelectedText(fixture.Columns()[0]));
        Assert.Equal("30", SelectedText(fixture.Columns()[1]));
        fixture.Click(fixture.Action(accept: true));
        fixture.AssertClosed();
        Assert.Single(selected);
        Assert.Single(changed);

        void ChooseDraft()
        {
            Assert.True(fixture.Columns()[0].Focus());
            fixture.Key(PhysicalKey.ArrowDown, "ArrowDown");
            Assert.True(fixture.Columns()[1].Focus());
            fixture.Key(PhysicalKey.ArrowDown, "ArrowDown");
            Assert.Equal("19", SelectedText(fixture.Columns()[0]));
            Assert.Equal("30", SelectedText(fixture.Columns()[1]));
            fixture.AssertFace("18", "15");
            Assert.Empty(selected);
            Assert.Empty(changed);
        }
    }

    private static TimePicker ArrivalPicker() => new()
    {
        Header = "Arrival time",
        ClockIdentifier = AwAUI.Controls.ClockIdentifiers.TwentyFourHourClock,
        Culture = CultureInfo.GetCultureInfo("en-GB"),
        DefaultSelectedTime = Initial,
        MinuteIncrement = 15,
    };

    private static string SelectedText(Element column) =>
        Assert.Single(column.Children, row => row.GetAttribute("aria-selected") == "true").TextContent;

    private sealed class Fixture : IDisposable
    {
        private readonly UIHost _host;

        public Fixture(Node content)
        {
            var platform = new HeadlessPlatform();
            var window = platform.CreateWindow(new WindowOptions { Size = new Size(640, 640) });
            _host = new UIHost(window, new SoftwareRenderBackend(),
                new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
            _host.Pipeline.SetPrefersReducedMotion(true);
            _host.UseFluentUI();
            _host.Mount(new Div { Style = "width:300px;padding:24px", Children = [content] });
            RunFrames();
        }

        private Element Trigger => Assert.Single(Walk(_host.Root.RootElement), e =>
            e.Tag == "button" && e.GetAttribute("aria-haspopup") == "dialog" &&
            e.GetAttribute("aria-label") == "Arrival time");
        private Element Flyout => Assert.Single(Walk(_host.Root.RootElement), e =>
            e.IsRendered && HasClass(e, "afu-flyout"));

        public Element[] Columns() => Walk(Flyout).Where(e => HasClass(e, "afu-wheel")).ToArray();

        public Element Action(bool accept)
        {
            var label = accept ? "\u786e\u8ba4" : "\u53d6\u6d88";
            return Assert.Single(Walk(Flyout), e => e.Tag == "button" && e.GetAttribute("aria-label") == label);
        }

        public void Open()
        {
            AssertClosed();
            Click(Trigger);
            Assert.Equal("true", Trigger.GetAttribute("aria-expanded"));
        }

        public void AssertClosed() => Assert.Equal("false", Trigger.GetAttribute("aria-expanded"));

        public void AssertFace(params string[] parts) =>
            Assert.Equal(parts, Walk(Trigger).Where(e => HasClass(e, "afu-part")).Select(e => e.TextContent).ToArray());

        public void Click(Element target)
        {
            _host.Root.Input.Click(target);
            RunFrames();
        }

        public void Key(PhysicalKey key, string logical)
        {
            _host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, KeyModifiers.None, false, 0, TimeSpan.Zero, logical));
            _host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, KeyModifiers.None, false, 0, TimeSpan.Zero, logical));
            RunFrames();
        }

        private void RunFrames()
        {
            for (int frame = 0; frame < 4; frame++) _host.RunFrame();
        }

        private static bool HasClass(Element e, string name) =>
            e.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(name);

        private static IEnumerable<Element> Walk(Element element)
        {
            yield return element;
            foreach (var child in element.Children)
                foreach (var descendant in Walk(child))
                    yield return descendant;
        }

        public void Dispose()
        {
            _host.Root.Unmount();
            _host.Dispose();
        }
    }
}

