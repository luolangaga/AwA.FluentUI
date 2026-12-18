using System.Linq;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia.Tests;

public class ToggleSplitAppearanceTests
{
    [AvaloniaFact]
    public void IconTemplateUsesBulletsBoundsResolvedInkAndIndependentNativeActions()
    {
        var flyout = new MenuFlyout { Items = { new MenuFlyoutItem { Header = "Bulleted list" } } };
        var row = new ToggleSplitButton(new PathIcon
        {
            Width = 20, Height = 20, Data = Geometry.Parse("M1,2 H4 V5 H1 Z M7,2 H19 V5 H7 Z M1,9 H4 V12 H1 Z M7,9 H19 V12 H7 Z"),
        }, flyout) { DropDownAutomationName = "Bullet alternatives" };
        AutomationProperties.SetName(row, "Bullets");
        var window = Show(row);
        try
        {
            var primary = Part<NativeButton>(row, "PART_PrimaryButton");
            var secondary = Part<NativeButton>(row, "PART_SecondaryButton");
            var arrow = Part<global::Avalonia.Controls.Shapes.Path>(row, "PART_AwAChevron");
            var splitPeer = Assert.IsAssignableFrom<IToggleProvider>(ControlAutomationPeer.CreatePeerForElement(row));
            Assert.Equal(new Size(78, 33), row.Bounds.Size);
            Assert.Equal(new Size(41, 33), primary.Bounds.Size);
            Assert.Equal(new Size(36, 33), secondary.Bounds.Size);
            Assert.Equal(new Size(12, 12), Assert.IsType<Canvas>(secondary.Content).Bounds.Size);
            Assert.InRange(arrow.Data!.Bounds.Width, 7.9, 8.1);
            Assert.Equal("Bullets", ControlAutomationPeer.CreatePeerForElement(primary)!.GetName());
            Assert.Equal("Bullet alternatives", ControlAutomationPeer.CreatePeerForElement(secondary)!.GetName());

            Click(window, primary);
            Assert.True(row.IsChecked);
            Assert.Equal(ToggleState.On, splitPeer.ToggleState);
            var mainPresenter = Part<ContentPresenter>(primary, "PART_ContentPresenter");
            Assert.IsAssignableFrom<ISolidColorBrush>(mainPresenter.Background);
            var secondaryPresenter = Part<ContentPresenter>(secondary, "PART_ContentPresenter");
            window.MouseMove(new Point(5, 5), RawInputModifiers.None);
            Flush(window);
            var idleInk = Assert.IsAssignableFrom<ISolidColorBrush>(arrow.Fill);
            Assert.Equal(Colors.White, idleInk.Color);
            Assert.Same(secondaryPresenter.Foreground, arrow.Fill);

            var mainBrush = mainPresenter.Background;
            Click(window, secondary);
            Assert.True(flyout.IsOpen);
            Assert.True(row.IsChecked);
            Assert.Equal("checked", primary.Tag);
            Assert.Equal("checked-flyout-open", secondary.Tag);
            Assert.Same(mainBrush, mainPresenter.Background);
            Assert.Same(secondaryPresenter.Foreground, arrow.Fill);
            row.HideFlyout();
            Flush(window);

            row.PrimaryAutomationName = "Toggle bullets";
            Assert.Equal("Toggle bullets", ControlAutomationPeer.CreatePeerForElement(primary)!.GetName());
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TextKeepsNativeSplitSizingAndUsesItsOwnContentName()
    {
        var row = new ToggleSplitButton("A comfortably wide label");
        var window = Show(row);
        try
        {
            Assert.Equal(32, row.Bounds.Height);
            Assert.True(row.Bounds.Width > 78);
            var primary = Part<NativeButton>(row, "PART_PrimaryButton");
            var secondary = Part<NativeButton>(row, "PART_SecondaryButton");
            Assert.Equal(32, secondary.Bounds.Width);
            Assert.Equal("A comfortably wide label", ControlAutomationPeer.CreatePeerForElement(primary)!.GetName());
            Assert.False(secondary.IsEffectivelyEnabled);
        }
        finally { window.Close(); }
    }

    private static T Part<T>(Control owner, string name) where T : Control =>
        Assert.Single(owner.GetVisualDescendants().OfType<T>(), p => p.Name == name);

    private static Window Show(Control target)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window { Width = 470, Height = 260, Content = new Border { Padding = new Thickness(35), Child = target } };
        window.Show();
        Flush(window);
        return window;
    }

    private static void Click(Window window, Control target)
    {
        var point = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window);
        Assert.True(point.HasValue);
        window.MouseMove(point.Value, RawInputModifiers.None);
        window.MouseDown(point.Value, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(point.Value, MouseButton.Left, RawInputModifiers.None);
        Flush(window);
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
