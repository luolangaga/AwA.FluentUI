using AwAUI;
using AwAUI.Headless;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using Xunit;

namespace AwA.FluentUI.Tests;

public sealed class InfoBarPanelAccessibilityTests
{
    private const string Title = "New update";
    private const string Message = "An important update is ready. Save your current work, then install the update when convenient.";

    [Fact]
    public void TitleAndMessageExposeRealReadOnlyTextUnderExistingLiveRegion()
    {
        using var host = Mount(new InfoBar(Title, Message)
        {
            Severity = InfoBarSeverity.Error,
            CloseButtonLabel = "Dismiss update",
            ActionButton = new Button("Install update"),
        });
        var tree = host.Root.Accessibility;
        var region = Assert.Single(tree.FindByRole("alert"));
        Assert.Equal("assertive", region.Element.GetAttribute("aria-live"));
        Assert.Equal("true", region.Element.GetAttribute("aria-atomic"));

        var title = Assert.Single(tree.FindByName(Title), x => x.Role == "text");
        var message = Assert.Single(tree.FindByName(Message), x => x.Role == "text");
        foreach (var (node, content) in new[] { (title, Title), (message, Message) })
        {
            var text = Assert.IsType<TextElement>(node.Element);
            Assert.Equal(content, text.Content);
            Assert.Same(region, node.Parent);
            Assert.Null(text.GetAttribute("aria-label"));
            Assert.False(text.IsFocusable);
            Assert.True(node.Bounds.Width > 0 && node.Bounds.Height > 0);
        }
        Assert.Same(region, Assert.Single(tree.FindByName("Dismiss update"), x => x.Role == "button").Parent);
        Assert.Same(region, Assert.Single(tree.FindByName("Install update"), x => x.Role == "button").Parent);
    }

    [Theory]
    [InlineData(190, true)]
    [InlineData(770, false)]
    public void SemanticTextPreservesBareTextGeometryAndWrapping(int width, bool vertical)
    {
        // Measure the old DOM shape and real panel independently at the same origin for identical pixel rounding.
        var oldShape = new Div
        {
            Class = vertical ? "af-info-panel af-vertical" : "af-info-panel",
            Style = $"width:{width}px;",
            Children =
            [
                new Div { Class = "af-info-title", Children = [Title] },
                new Div { Class = "af-info-message", Children = [Message] },
            ],
        };

        (Rect Panel, Rect TitleBounds, Rect MessageBounds) expected;
        using (var legacy = Mount(oldShape))
        {
            var panel = Assert.Single(legacy.Root.RootElement.Children);
            expected = (panel.GetBoundingRect(), panel.Children[0].GetBoundingRect(), panel.Children[1].GetBoundingRect());
        }

        using var host = Mount(new InfoBarPanel { Title = Title, Message = Message, Vertical = vertical, Style = $"width:{width}px;" });
        var current = Assert.Single(host.Root.RootElement.Children);
        Assert.Equal(vertical ? "vertical" : "horizontal", current.GetAttribute("data-af-info-flow"));
        Assert.Equal(expected.Panel, current.GetBoundingRect());
        Assert.Equal(expected.TitleBounds, current.Children[0].GetBoundingRect());
        Assert.Equal(expected.MessageBounds, current.Children[1].GetBoundingRect());
        if (vertical) Assert.True(expected.MessageBounds.Height > 2 * expected.TitleBounds.Height);
    }

    private static UIHost Mount(Node content)
    {
        var platform = new HeadlessPlatform();
        var window = platform.CreateWindow(new WindowOptions { Size = new Size(800, 480) });
        var host = new UIHost(window, new SoftwareRenderBackend(),
            new DefaultTextEngine(SystemFonts.CreateCollection()), platform.Dispatcher);
        host.UseFluentUI();
        host.Mount(content);
        for (int frame = 0; frame < 6; frame++) host.RunFrame();
        return host;
    }
}

