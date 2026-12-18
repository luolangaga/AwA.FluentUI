using System.Linq;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class InfoBarPanelTests
{
    [AvaloniaFact]
    public void OverflowMovesEveryPartToOneColumnAndKeepsItsNativeContent()
    {
        AwATheme.Install(Application.Current!);
        var calls = 0;
        var action = new NativeButton { Content = "Retry", Width = 84, Height = 30 };
        action.Click += (_, _) => calls++;
        var editor = new NativeTextBox { Width = 100, Height = 30, Text = "draft" };
        var panel = new InfoBarPanel
        {
            Width = 580,
            VerticalAlignment = VerticalAlignment.Top,
            Title = "Sync complete",
            Message = "3 items were uploaded",
            Content = editor,
            ActionButton = action,
        };
        // Measure the authored DIP offsets before the platform rounds both adjacent edges independently.
        var window = new Window { Width = 680, Height = 320, Content = panel, UseLayoutRounding = false };
        window.Show();
        try
        {
            Flush(window);
            var title = Part<TextBlock>(panel, "PART_Title");
            var message = Part<TextBlock>(panel, "PART_Message");
            var body = Part<ContentPresenter>(panel, "PART_ContentPresenter");
            var button = Part<ContentPresenter>(panel, "PART_ActionButton");

            Assert.Equal(FontWeight.SemiBold, title.FontWeight);
            AssertNoticeText(title, "Sync complete");
            AssertNoticeText(message, "3 items were uploaded");
            AssertNear(46, panel.Bounds.Height);
            AssertNear(14, message.Bounds.Left - title.Bounds.Right);
            AssertNear(14, body.Bounds.Left - message.Bounds.Right);
            AssertNear(16, button.Bounds.Left - body.Bounds.Right);

            panel.Width = 177;
            Flush(window);
            Assert.Same(title, Part<TextBlock>(panel, "PART_Title"));
            AssertNear(0, title.Bounds.Left);
            AssertNear(title.Bounds.Left, message.Bounds.Left);
            AssertNear(title.Bounds.Left, body.Bounds.Left);
            AssertNear(title.Bounds.Left, button.Bounds.Left);
            AssertNear(13.5, title.Bounds.Top);
            AssertNear(4, message.Bounds.Top - title.Bounds.Bottom);
            AssertNear(0, body.Bounds.Top - message.Bounds.Bottom);
            AssertNear(12, button.Bounds.Top - body.Bounds.Bottom);
            AssertNear(18, Part<Panel>(panel, "PART_FlowPanel").Bounds.Height - button.Bounds.Bottom);
            Assert.Same(editor, body.Content);
            Assert.Same(editor, body.Child);
            Assert.Equal("draft", editor.Text);
            Assert.Same(action, button.Content);
            Assert.Same(action, button.Child);

            Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(action)).Invoke();
            Flush(window);
            Assert.Equal(1, calls);

            panel.Width = 580;
            Flush(window);
            AssertNear(16, button.Bounds.Left - body.Bounds.Right);
            AssertNear(46, panel.Bounds.Height);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ExplicitVerticalPaddingAndDynamicSlotsDoNotLeaveEmptyGaps()
    {
        AwATheme.Install(Application.Current!);
        var panel = new InfoBarPanel
        {
            Width = 500, VerticalAlignment = VerticalAlignment.Top, Title = "Status",
            Message = "Available", Vertical = true, VerticalOrientationPadding = 9,
        };
        var window = new Window { Width = 600, Height = 360, Content = panel };
        window.Show();
        try
        {
            Flush(window);
            var title = Part<TextBlock>(panel, "PART_Title");
            var message = Part<TextBlock>(panel, "PART_Message");
            var flow = Part<Panel>(panel, "PART_FlowPanel");
            AssertNear(9, title.Bounds.Top);
            AssertNear(4, message.Bounds.Top - title.Bounds.Bottom);
            AssertNear(9, flow.Bounds.Height - message.Bounds.Bottom);

            var action = new NativeButton { Content = "Details", Width = 90, Height = 34 };
            panel.ActionButton = action;
            panel.Title = null;
            panel.Message = "";
            panel.Vertical = false;
            panel.VerticalOrientationPadding = double.NaN;
            Flush(window);
            var button = Part<ContentPresenter>(panel, "PART_ActionButton");
            Assert.False(title.IsVisible);
            Assert.False(message.IsVisible);
            AssertNear(13.5, button.Bounds.Top);
            AssertNear(0, button.Bounds.Left);
            AssertNear(18, flow.Bounds.Height - button.Bounds.Bottom);

            panel.Title = "Status";
            panel.ActionButton = null;
            panel.Message = "Available";
            Flush(window);
            Assert.False(button.IsVisible);
            AssertNoticeText(title, "Status");
            AssertNoticeText(message, "Available");
            AssertNear(14, message.Bounds.Left - title.Bounds.Right);
            AssertNear(46, panel.Bounds.Height);
        }
        finally { window.Close(); }
    }

    private static T Part<T>(Control parent, string name) where T : Control
    {
        // The caller's native Button can have its own PART_ContentPresenter.
        // Resolve the panel's direct slots, not descendants of those slots.
        var flow = Assert.Single(parent.GetVisualDescendants().OfType<Panel>(), p => p.Name == "PART_FlowPanel");
        return name == flow.Name
            ? Assert.IsAssignableFrom<T>(flow)
            : Assert.IsAssignableFrom<T>(Assert.Single(flow.Children, p => p.Name == name));
    }

    private static void AssertNoticeText(TextBlock text, string expected)
    {
        var peer = Assert.IsType<TextBlockAutomationPeer>(ControlAutomationPeer.CreatePeerForElement(text));
        Assert.True(peer.IsContentElement());
        Assert.True(peer.IsControlElement());
        Assert.Equal(expected, peer.GetName());
    }

    private static void AssertNear(double expected, double actual) =>
        Assert.InRange(actual, expected - .51, expected + .51);

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
