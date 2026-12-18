using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class ComboBoxItemIdentityTests
{
    sealed record Choice(string Id, string Caption, bool Enabled);

    [Fact]
    public void NonEditableKeyboardSelectionPreservesIdentityWithDuplicateLabels()
    {
        var disabled = new Choice("disabled", "Repeated label", false);
        var initial = new Choice("initial", "Repeated label", true);
        var next = new Choice("next", "Repeated label", true);
        var selection = new List<object?>();
        var combo = new ComboBox
        {
            ItemsSource = new[] { disabled, initial, next },
            DisplayMemberPath = nameof(Choice.Caption),
            SelectedValuePath = nameof(Choice.Id),
            IsItemEnabled = item => item is Choice { Enabled: true },
            DefaultSelectedIndex = 1,
            DefaultIsDropDownOpen = true,
            SelectionChanged = selection.Add,
        };
        using var fixture = new Fixture(combo);
        var rows = fixture.FindAll("aw-combobox-item");
        Assert.Equal(3, rows.Count);
        Assert.Equal("true", rows[0].GetAttribute("aria-disabled"));
        Assert.Equal("true", rows[1].GetAttribute("aria-selected"));
        Assert.Same(initial, combo.SelectedItem);

        Assert.Single(fixture.FindAll("aw-combobox")).Focus();
        fixture.Key(PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Empty(selection);
        fixture.Key(PhysicalKey.Enter, "Enter");

        Assert.Same(next, Assert.Single(selection));
        Assert.Same(next, combo.SelectedItem);
        Assert.Equal("next", combo.SelectedValue);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EditableFilterUsesOriginalItemsAndCommitsTheUnfilteredIndex(bool customTemplate)
    {
        var disabled = new Choice("target-disabled", "Same caption", false);
        var other = new Choice("other", "Same caption", true);
        var target = new Choice("target", "Same caption", true);
        var selectedIndices = new List<int>();
        var combo = new ComboBox
        {
            ItemsSource = new[] { disabled, other, target },
            IsEditable = true,
            DisplayMemberPath = nameof(Choice.Caption),
            SelectedValuePath = nameof(Choice.Id),
            IsItemEnabled = item => item is Choice { Enabled: true },
            ItemFilter = (item, query) => item is Choice option && option.Id.StartsWith(query, StringComparison.Ordinal),
            SelectedIndexChanged = selectedIndices.Add,
            ItemTemplate = customTemplate ? item => new Div
            {
                Class = "identity-test-rendered",
                Children = [new AwAUI.UI.Text(Assert.IsType<Choice>(item).Id)],
            } : null,
        };
        using var fixture = new Fixture(combo);
        var input = Assert.IsType<InputElement>(fixture.Descendants.Single(element => element.Tag == "input"));
        input.Focus();
        fixture.Host.Root.Input.DispatchTextInput("target");
        fixture.Host.RunFrame();
        Assert.Single(fixture.FindAll("aw-autocomplete-box-item"));
        Assert.Equal(customTemplate ? 1 : 0, fixture.FindAll("identity-test-rendered").Count);
        Assert.Empty(selectedIndices);

        fixture.Key(PhysicalKey.Enter, "Enter");

        Assert.Equal(2, Assert.Single(selectedIndices));
        Assert.Same(target, combo.SelectedItem);
        Assert.Equal("target", combo.SelectedValue);
        Assert.Equal("Same caption", input.Value);
    }

    [Fact]
    public void ClosedArrowHomeAndEndChangeTheShownSelectionWithoutOpening()
    {
        var changes = new List<int>();
        var choices = new[]
        {
            new Choice("blue", "Blue", true), new Choice("green", "Green", true),
            new Choice("disabled", "Disabled", false), new Choice("red", "Red", true),
        };
        var combo = new ComboBox
        {
            ItemsSource = choices, DefaultSelectedIndex = 1,
            DisplayMemberPath = nameof(Choice.Caption), SelectedValuePath = nameof(Choice.Id),
            IsItemEnabled = item => item is Choice { Enabled: true }, SelectedIndexChanged = changes.Add,
        };
        using var fixture = new Fixture(combo);
        var trigger = Assert.Single(fixture.FindAll("aw-combobox"));
        Assert.True(trigger.Focus());
        fixture.Key(PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("Red", trigger.TextContent);
        Assert.Same(choices[3], combo.SelectedItem);
        Assert.Equal("red", combo.SelectedValue);
        Assert.Same(trigger, fixture.Host.Root.FocusManager.FocusedElement);
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.Empty(fixture.FindAll("aw-combobox-popup"));
        fixture.Key(PhysicalKey.End, "End");
        fixture.Key(PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Single(changes);
        fixture.Key(PhysicalKey.Home, "Home");
        Assert.Equal("Blue", trigger.TextContent);
        fixture.Key(PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(new[] { 3, 0 }, changes);
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.Empty(fixture.FindAll("aw-combobox-popup"));
        fixture.Key(PhysicalKey.F4, "F4");
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        fixture.Key(PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(new[] { 3, 0 }, changes); // Open dropdown previews, but does not yet commit.
        fixture.Key(PhysicalKey.Enter, "Enter");
        Assert.Equal(new[] { 3, 0, 1 }, changes);
        Assert.Equal("Green", trigger.TextContent);
    }

    [Fact]
    public void ClosedSelectionTracksSeparatePositionsEvenWhenTwoItemsAreEqual()
    {
        var a = new Choice("same", "Same", true);
        var b = new Choice("same", "Same", true);
        var c = new Choice("third", "Third", true);
        var changes = new List<int>();
        var combo = new ComboBox { ItemsSource = new[] { a, b, c }, DefaultSelectedIndex = 0,
            DisplayMemberPath = nameof(Choice.Caption), SelectedIndexChanged = changes.Add };
        using var fixture = new Fixture(combo);
        Assert.Single(fixture.FindAll("aw-combobox")).Focus();
        fixture.Key(PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Same(b, combo.SelectedItem);
        fixture.Key(PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Same(c, combo.SelectedItem);
        Assert.Equal(new[] { 1, 2 }, changes);
    }

    [Fact]
    public void ExplicitAlwaysCommitsTheNativeHighlightWithoutMovingTheOpenPopup()
    {
        var changes = new List<int>();
        var combo = new ComboBox("Blue", "Green", "Skip me", "Red", "Yellow")
        {
            DefaultSelectedIndex = 1, SelectionChangedTrigger = "Always", IsItemEnabled = item => !Equals(item, "Skip me"),
            SelectedIndexChanged = changes.Add,
        };
        using var fixture = new Fixture(combo);
        var trigger = Assert.Single(fixture.FindAll("aw-combobox"));
        trigger.Focus();
        fixture.Key(PhysicalKey.F4, "F4");
        for (int i = 0; i < 3; i++) fixture.Host.RunFrame();
        var popup = Assert.Single(fixture.FindAll("aw-combobox-popup"));
        var top = popup.GetBoundingClientRect().Y;
        fixture.Key(PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 3; i++) fixture.Host.RunFrame();
        Assert.Equal(new[] { 3 }, changes);
        Assert.Equal("Red", combo.SelectedItem);
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        var selected = Assert.Single(fixture.FindAll("aw-combobox-item"), row => row.GetAttribute("aria-selected") == "true");
        Assert.Equal(selected.Id, trigger.GetAttribute("aria-activedescendant"));
        Assert.Equal(top, popup.GetBoundingClientRect().Y, .01f);

        fixture.Key(PhysicalKey.End, "End");
        for (int i = 0; i < 3; i++) fixture.Host.RunFrame();
        Assert.Equal(new[] { 3, 4 }, changes);
        fixture.Key(PhysicalKey.Enter, "Enter");
        Assert.Equal(new[] { 3, 4 }, changes);
        Assert.Equal("Yellow", trigger.TextContent);
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
    }

    [Fact]
    public void ClosedTypeSearchUsesARealPrefixAndTimeoutWithoutOpening()
    {
        var changes = new List<int>();
        var combo = new ComboBox("Blue", "Green", "Gray disabled", "Grape", "\u00c9meraude")
        {
            DefaultSelectedIndex = 0, IsItemEnabled = item => !Equals(item, "Gray disabled"),
            SelectedIndexChanged = changes.Add,
        };
        using var fixture = new Fixture(combo);
        var trigger = Assert.Single(fixture.FindAll("aw-combobox"));
        Assert.True(trigger.Focus());
        fixture.Key(PhysicalKey.KeyG, "G", 10);
        Assert.Equal("Green", trigger.TextContent);
        fixture.Key(PhysicalKey.KeyR, "r", 100);
        fixture.Key(PhysicalKey.KeyA, "a", 220);
        Assert.Equal("Grape", trigger.TextContent);
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.Empty(fixture.FindAll("aw-combobox-popup"));
        fixture.Key(PhysicalKey.Enter, "Enter", 250);
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        fixture.Key(PhysicalKey.KeyE, "e", 1280);
        Assert.Equal("\u00c9meraude", combo.SelectedItem);
        Assert.Equal(new[] { 1, 3, 4 }, changes);
        fixture.Key(PhysicalKey.Space, " ", 2400);
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
    }

    [Fact]
    public void DisablingSearchDoesNotDisableExplicitOpeningOrDirectionKeys()
    {
        var changes = new List<int>();
        var combo = new ComboBox("Blue", "Green", "Red")
        {
            DefaultSelectedIndex = 0, IsTextSearchEnabled = false, SelectedIndexChanged = changes.Add,
        };
        using var fixture = new Fixture(combo);
        var trigger = Assert.Single(fixture.FindAll("aw-combobox"));
        Assert.True(trigger.Focus());
        fixture.Key(PhysicalKey.KeyR, "r");
        Assert.Empty(changes);
        Assert.Equal("Blue", trigger.TextContent);
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        fixture.Key(PhysicalKey.Space, " ");
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        var previous = trigger.GetAttribute("aria-activedescendant");
        fixture.Key(PhysicalKey.KeyR, "r");
        Assert.Equal(previous, trigger.GetAttribute("aria-activedescendant"));
        fixture.Key(PhysicalKey.ArrowDown, "ArrowDown");
        fixture.Key(PhysicalKey.Enter, "Enter");
        Assert.Equal(new[] { 1 }, changes);
    }

    sealed class Fixture : IDisposable
    {
        public Fixture(Node content)
        {
            var platform = new HeadlessPlatform();
            var window = platform.CreateWindow(new WindowOptions { Size = new Size(640, 480) });
            Host = new UIHost(window, new SoftwareRenderBackend(),
                new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
            Host.Pipeline.SetPrefersReducedMotion(true);
            Host.UseFluentUI();
            Host.Mount(new Div { Style = "padding:24px", Children = [content] });
            for (var frame = 0; frame < 4; frame++) Host.RunFrame();
        }

        public UIHost Host { get; }
        public IEnumerable<Element> Descendants => Walk(Host.Root.RootElement);
        public IReadOnlyList<Element> FindAll(string className) => Descendants
            .Where(element => element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(className))
            .ToArray();

        public void Key(PhysicalKey key, string name, int timestampMs = 0)
        {
            Host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(timestampMs), name));
            Host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(timestampMs), name));
            Host.RunFrame();
        }

        static IEnumerable<Element> Walk(Element element)
        {
            yield return element;
            foreach (var child in element.Children)
                foreach (var descendant in Walk(child))
                    yield return descendant;
        }

        public void Dispose()
        {
            Host.Root.Unmount();
            Host.Dispose();
        }
    }
}
