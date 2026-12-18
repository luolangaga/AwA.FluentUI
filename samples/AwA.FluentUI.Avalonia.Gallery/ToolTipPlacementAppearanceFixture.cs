using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Automation.Peers;
using Avalonia.Styling;

namespace AwA.FluentUI.Avalonia.Gallery;

internal static class ToolTipPlacementAppearanceFixture
{
    private sealed class NativeTarget : Border
    {
        protected override AutomationPeer OnCreateAutomationPeer() => new ControlAutomationPeer(this);
    }

    internal static Window Create()
    {
        var anchor = new NativeTarget { Width = 180, Height = 48, Background = Brushes.LightBlue };
        var owner = new Button("Tooltip owner") { Width = 130 };
        var toggle = new Button("Toggle tooltip placement");
        var move = new Button("Move tooltip target");
        var status = new TextBlock { Text = "Tooltip closed" };
        var tip = new global::Avalonia.Controls.ToolTip { Content = new TextBlock { Text = "Placed tooltip" } };
        int opens = 0;
        global::Avalonia.Controls.ToolTip.AddToolTipOpeningHandler(owner, (_, _) => opens++);
        AutomationProperties.SetName(anchor, "Tooltip position target");
        AutomationProperties.SetAccessibilityView(anchor, AccessibilityView.Content);
        ToolTipService.SetToolTip(owner, tip, PlacementMode.Bottom);
        ToolTipService.SetShowDuration(owner, 0);
        ToolTipService.SetPlacementTarget(owner, anchor);
        ToolTipService.SetPlacementRect(owner, new Rect(20, 12, 100, 72));
        ToolTipService.SetHorizontalOffset(owner, 50);
        ToolTipService.SetVerticalOffset(owner, 22);
        toggle.Click += (_, _) =>
        {
            if (ToolTipService.GetIsOpen(owner))
                ToolTipService.Hide(owner);
            else
                ToolTipService.Show(owner);
            status.Text = ToolTipService.GetIsOpen(owner) ? "Tooltip open" : "Tooltip closed";
        };
        move.Click += (_, _) =>
        {
            Canvas.SetLeft(anchor, Canvas.GetLeft(anchor) + 55);
            Canvas.SetTop(anchor, Canvas.GetTop(anchor) + 12);
            status.Text = $"Moved target; tooltip opens {opens}";
        };
        var canvas = new Canvas { Children = { anchor, owner, toggle, move, status } };
        Canvas.SetLeft(move, 28); Canvas.SetTop(move, 185);
        Canvas.SetLeft(anchor, 318); Canvas.SetTop(anchor, 90);
        Canvas.SetLeft(owner, 28); Canvas.SetTop(owner, 70);
        Canvas.SetLeft(toggle, 28); Canvas.SetTop(toggle, 25);
        Canvas.SetLeft(status, 28); Canvas.SetTop(status, 140);
        return new Window
        {
            Width = 620, Height = 310, ShowActivated = false, WindowDecorations = WindowDecorations.None,
            Title = "AwA Avalonia Tooltip Placement Acceptance", RequestedThemeVariant = ThemeVariant.Light, Content = canvas,
        };
    }
}
