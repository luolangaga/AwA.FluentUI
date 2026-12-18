using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class SplitButtonAccessibilityTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExplicitGroupLabelNamesAnIconOnlyPrimaryButNotTheDropdown(bool toggle)
    {
        var callerRef = new Ref<Element>();
        var changes = new List<bool>();
        int clicks = 0;
        SplitButton split = toggle ? new ToggleSplitButton { IsCheckedChanged = changes.Add } : new SplitButton();
        split.AriaLabel = "Bullets";
        split.DropDownAriaLabel = "Bullet alternatives";
        split.OnClick = _ => clicks++;
        split.Children = [new AwAUI.UI.Text("\u2022")];
        split.Ref = callerRef;
        var untouched = new SplitButton("Second shortcut") { DropDownAriaLabel = "Second alternatives" };
        using var host = Mount(new Div { Children = [split, untouched] });
        var group = Assert.IsType<Element>(callerRef.Current);
        Assert.Equal("group", group.GetAttribute("part"));
        var primary = Part(group, "primary");
        var menu = Part(group, "toggle");
        Assert.Equal("Bullets", Name(host, group));
        Assert.Equal("Bullets", Name(host, primary));
        Assert.Equal("Bullet alternatives", Name(host, menu));
        Assert.Single(host.Root.Accessibility.FindByName("Second shortcut"), n => n.Role == "button");
        Assert.Single(host.Root.Accessibility.FindByName("Second alternatives"), n => n.Role == "button");
        Assert.Single(host.Root.Accessibility.FindByName("Bullets"), n => n.Role == "button");

        host.Root.Input.Click(primary);
        Flush(host);
        Assert.Equal(1, clicks);
        Assert.Same(group, callerRef.Current);
        Assert.Equal("Bullets", Name(host, primary));
        if (toggle)
        {
            Assert.True(Assert.Single(changes));
            Assert.Equal("true", primary.GetAttribute("aria-pressed"));
        }
        else Assert.Empty(changes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PrimaryNameTracksOverridesAndClearsBackToContentWithoutReplacingTheElement(bool toggle)
    {
        var groupLabel = new State<string?>("Group name");
        var primaryLabel = new State<string?>("Primary override");
        var callerRef = new Ref<Element>();
        using var host = Mount(new LabelFixture(groupLabel, primaryLabel, callerRef, toggle));
        var group = Assert.IsType<Element>(callerRef.Current);
        var button = Part(group, "primary");
        var arrow = Part(group, "toggle");
        Assert.Equal("Group name", Name(host, group));
        Assert.Equal("Primary override", Name(host, button));
        Assert.Equal("Alternatives", Name(host, arrow));

        primaryLabel.Value = "New action";
        Flush(host);
        Assert.Equal("New action", Name(host, button));
        primaryLabel.Value = null;
        Flush(host);
        Assert.Equal("Group name", Name(host, button));
        groupLabel.Value = "Renamed group";
        Flush(host);
        Assert.Equal("Renamed group", Name(host, button));
        groupLabel.Value = null;
        Flush(host);
        Assert.Null(button.GetAttributeOverride("aria-label"));
        Assert.Equal("Visual caption", Name(host, button));
        Assert.Equal("Alternatives", Name(host, arrow));
        Assert.Same(group, callerRef.Current);
        Assert.Same(button, Part(group, "primary"));
    }

    [Fact]
    public void PrimaryNameAlsoWorksWhenNoCallerRefWasSupplied()
    {
        using var host = Mount(new SplitButton { AriaLabel = "Dismiss", Children = [new AwAUI.UI.Text("X")] });
        var primary = Assert.Single(host.Root.Accessibility.FindByName("Dismiss"), n => n.Role == "button");
        Assert.Equal("primary", primary.Element.GetAttribute("part"));
    }

    private sealed class LabelFixture(State<string?> groupLabel, State<string?> primaryLabel, Ref<Element> group, bool toggle) : Component
    {
        protected override Node Build()
        {
            SplitButton control = toggle ? new ToggleSplitButton("Visual caption") : new SplitButton("Visual caption");
            control.Ref = group;
            control.AriaLabel = groupLabel.Value;
            control.PrimaryAriaLabel = primaryLabel.Value;
            control.DropDownAriaLabel = "Alternatives";
            return control;
        }
    }

    private static string? Name(UIHost host, Element element) =>
        Assert.Single(host.Root.Accessibility.Nodes, x => ReferenceEquals(x.Element, element)).Name;
    private static Element Part(Element group, string part) =>
        Assert.Single(group.Children, e => e.GetAttribute("part") == part);

    private static UIHost Mount(Node content)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(750, 440) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(content);
        Flush(host);
        return host;
    }

    private static void Flush(UIHost host)
    {
        for (int frame = 0; frame < 5; frame++) host.RunFrame();
    }
}

