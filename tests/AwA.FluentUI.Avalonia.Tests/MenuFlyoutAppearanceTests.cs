using Avalonia.Headless.XUnit;
using System.Linq;
using global::Avalonia.VisualTree;
using global::Avalonia.Input;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using NativeMenuFlyout = global::Avalonia.Controls.MenuFlyout;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class MenuFlyoutAppearanceTests
{
    [AvaloniaFact]
    public void ScopedPresenterUsesAwATrayBrushesAndCompactNativeRows()
    {
        AwATheme.Install(Application.Current!);
        var reply = new MenuFlyoutItem("Reply");
        var forward = new MenuFlyoutItem("Forward");
        var flyout = Assert.IsType<AwAMenuFlyout>(MenuSurfaces.CreateFlyout(reply, forward));
        var anchor = new Button { Content = "Actions", Flyout = flyout, HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left, VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top, Margin = new Thickness(20) };
        var window = new Window { Width = 500, Height = 320, RequestedThemeVariant = ThemeVariant.Light, Content = anchor };
        window.Show();
        try
        {
            flyout.ShowAt(anchor);
            Flush(window);
            var presenter = Assert.IsType<MenuFlyoutPresenter>(flyout.Popup.Child);
            Assert.Equal(Color.FromRgb(250, 250, 250), Assert.IsAssignableFrom<ISolidColorBrush>(presenter.Background).Color);
            Assert.Equal(new CornerRadius(8), presenter.CornerRadius);
            Assert.Equal(98, presenter.MinWidth);
            Assert.Equal(28, reply.MinHeight);
            Assert.Equal(new Thickness(0, 2), reply.Margin);
            Assert.Equal(new Thickness(11, 3.5, 11, 4.5), forward.Padding);
            Assert.Equal(88, reply.Bounds.Width, 1);
            var gesture = Assert.Single(reply.GetVisualDescendants().OfType<TextBlock>(), x => x.Name == "PART_InputGestureText");
            Assert.False(gesture.IsVisible);
            reply.InputGesture = new KeyGesture(Key.R, KeyModifiers.Control);
            Flush(window);
            Assert.True(gesture.IsVisible);
            Assert.Contains("R", gesture.Text);

            var unrelated = new NativeMenuFlyout();
            unrelated.Items.Add(new MenuItem { Header = "Unmodified" });
            flyout.Hide();
            unrelated.ShowAt(anchor);
            Flush(window);
            Assert.DoesNotContain("aw-fluent-menu-flyout", unrelated.Popup.Child!.Classes);
            unrelated.Hide();
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void DarkFlyoutKeepsNativeSubmenusCheckItemsAndRadioGroups()
    {
        AwATheme.Install(Application.Current!);
        var toggle = new ToggleMenuFlyoutItem("Preview") { StaysOpenOnClick = true };
        var first = new RadioMenuFlyoutItem("Ascending", "sort", true) { StaysOpenOnClick = true };
        var second = new RadioMenuFlyoutItem("Descending", "sort") { StaysOpenOnClick = true };
        var sorts = new MenuFlyoutSubItem("Sort", first, second);
        var flyout = new AwAMenuFlyout(toggle, sorts);
        var anchor = new Button { Content = "Actions", Flyout = flyout, HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left, VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Top, Margin = new Thickness(20) };
        var window = new Window { Width = 500, Height = 320, RequestedThemeVariant = ThemeVariant.Dark, Content = anchor };
        window.Show();
        try
        {
            flyout.ShowAt(anchor);
            Flush(window);
            var presenter = Assert.IsType<MenuFlyoutPresenter>(flyout.Popup.Child);
            Assert.Equal(Color.FromRgb(47, 47, 47), Assert.IsAssignableFrom<ISolidColorBrush>(presenter.Background).Color);
            Invoke(toggle);
            Flush(window);
            Assert.True(toggle.IsChecked);
            Assert.True(flyout.IsOpen);
            sorts.Open();
            Flush(window);
            Assert.True(sorts.IsSubMenuOpen);
            Invoke(second);
            Flush(window);
            Assert.False(first.IsChecked);
            Assert.True(second.IsChecked);
            Assert.Same(second, sorts.Items[1]);
            flyout.Hide();
        }
        finally { window.Close(); }
    }

    private static void Invoke(Control item) =>
        Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(item)).Invoke();

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }
}
