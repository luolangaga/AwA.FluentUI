using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class EditableComboBoxKeyboardTests
{
    [Theory]
    [InlineData(PhysicalKey.ArrowUp, "ArrowUp")]
    [InlineData(PhysicalKey.ArrowDown, "ArrowDown")]
    public void ClosedEditableFontSizeOpensAboveWithoutCommitting(PhysicalKey key, string name)
    {
        var sizes = new[] { "8", "9", "10", "11", "12", "14", "16", "18", "20", "24", "28", "36", "48", "72" };
        var selection = new List<int>();
        var opening = new List<bool>();
        var combo = new ComboBox(sizes)
        {
            IsEditable = true, DefaultSelectedIndex = 2, Style = "width:200px;margin-top:640px",
            SelectedIndexChanged = selection.Add, IsDropDownOpenChanged = opening.Add
        };
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(640, 740) });
        using var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.Pipeline.SetPrefersReducedMotion(true);
        host.UseFluentUI();
        host.Mount(new Div { Style = "padding:24px", Children = [combo] });
        Frames();
        var input = Assert.IsType<InputElement>(Walk(host.Root.RootElement).Single(e => e.Tag == "input"));
        Assert.True(input.Focus());
        Assert.Equal("false", input.GetAttribute("aria-expanded"));
        Assert.Equal("10", input.Value);

        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, KeyModifiers.None,
            false, 0, TimeSpan.Zero, name));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, KeyModifiers.None,
            false, 0, TimeSpan.Zero, name));
        Frames();

        Assert.Equal("true", input.GetAttribute("aria-expanded"));
        Assert.Same(input, host.Root.FocusManager.FocusedElement);
        Assert.Equal("10", input.Value);
        Assert.Empty(selection);
        Assert.True(Assert.Single(opening));
        var popup = Assert.Single(Walk(host.Root.RootElement), e => HasClass(e, "aw-autocomplete-box-popup"));
        Assert.Equal("above", popup.GetAttribute("data-fw-editable-combo-side"));
        var anchor = Assert.Single(Walk(host.Root.RootElement), e => HasClass(e, "aw-autocomplete-box"));
        Assert.InRange(popup.GetBoundingClientRect().Bottom, anchor.GetBoundingClientRect().Y - 1,
            anchor.GetBoundingClientRect().Y + 1);
        var rows = Walk(popup).Where(e => HasClass(e, "aw-autocomplete-box-item")).ToArray();
        Assert.Equal(14, rows.Length);
        Assert.Equal("10", Assert.Single(rows, e => e.GetAttribute("aria-selected") == "true").TextContent);

        void Frames() { for (int i = 0; i < 6; i++) host.RunFrame(); }
    }

    [Theory]
    [InlineData(2, "10")]
    [InlineData(-1, "")]
    public void EditableComboBoxEscapeRestoresCommittedValueAndReopens(int initial, string committed)
    {
        var sizes = new[] { "8", "9", "10", "11", "12", "14", "16", "18", "20", "24", "28", "36", "48", "72" };
        var selected = new List<int>();
        var text = new List<string>();
        var opened = new List<bool>();
        var combo = new ComboBox(sizes)
        {
            IsEditable = true, DefaultSelectedIndex = initial, Style = "width:200px;margin-top:640px",
            SelectedIndexChanged = selected.Add, TextChanged = text.Add, IsDropDownOpenChanged = opened.Add,
        };
        using var host = Mount(combo);
        var input = Assert.Single(Walk(host.Root.RootElement).OfType<InputElement>());
        Assert.True(input.Focus());
        Assert.Equal(committed, input.Value);

        Key(host, PhysicalKey.KeyA, "a", KeyModifiers.Control);
        host.Root.Input.DispatchTextInput("101");
        Frames(host);
        Assert.Equal("101", input.Value);
        Assert.Equal("true", input.GetAttribute("aria-expanded"));

        Key(host, PhysicalKey.Escape, "Escape");
        Assert.Equal("false", input.GetAttribute("aria-expanded"));
        Assert.Equal(committed, input.Value);
        Assert.Equal(0, input.SelectionStart);
        Assert.Equal(committed.Length, input.SelectionEnd);
        Assert.Same(input, host.Root.FocusManager.FocusedElement);
        Assert.Equal(initial >= 0 ? committed : null, combo.SelectedItem);
        Assert.Empty(selected);
        Assert.Equal(new[] { "101", committed }, text);

        Key(host, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(new[] { true, false, true }, opened);
        var popup = Assert.Single(Walk(host.Root.RootElement), e => HasClass(e, "aw-autocomplete-box-popup"));
        var rows = Walk(popup).Where(e => HasClass(e, "aw-autocomplete-box-item")).ToArray();
        Assert.Equal(sizes.Length, rows.Length);
        if (initial >= 0)
            Assert.Equal(committed, Assert.Single(rows, e => e.GetAttribute("aria-selected") == "true").TextContent);
        else
            Assert.DoesNotContain(rows, e => e.GetAttribute("aria-selected") == "true");
    }

    [Fact]
    public void AutoSuggestBoxEscapeKeepsItsFreeText()
    {
        var changes = new List<string>();
        var submits = new List<string>();
        using var host = Mount(new AutoSuggestBox
        {
            ItemsSource = new[] { "100", "101", "102" },
            TextChanged = changes.Add, QuerySubmitted = submits.Add,
        });
        var input = Assert.Single(Walk(host.Root.RootElement).OfType<InputElement>());
        Assert.True(input.Focus());
        host.Root.Input.DispatchTextInput("10");
        Frames(host);
        Assert.Equal("true", input.GetAttribute("aria-expanded"));
        Key(host, PhysicalKey.Escape, "Escape");
        Assert.Equal("false", input.GetAttribute("aria-expanded"));
        Assert.Equal("10", input.Value);
        Assert.Equal("10", Assert.Single(changes));
        Assert.Empty(submits);
    }

    private static UIHost Mount(Node control)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(640, 740) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.Pipeline.SetPrefersReducedMotion(true);
        host.UseFluentUI();
        host.Mount(new Div { Style = "padding:24px", Children = [control] });
        Frames(host);
        return host;
    }

    private static void Key(UIHost host, PhysicalKey key, string name, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, modifiers,
            false, 0, TimeSpan.Zero, name));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, modifiers,
            false, 0, TimeSpan.Zero, name));
        Frames(host);
    }

    private static void Frames(UIHost host)
    {
        for (int i = 0; i < 6; i++) host.RunFrame();
    }


    private static bool HasClass(Element element, string name) =>
        element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(name);

    private static IEnumerable<Element> Walk(Element element)
    {
        yield return element;
        foreach (var child in element.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }
}
