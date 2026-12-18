using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class PagerControlTests
{
    [AvaloniaFact]
    public void OriginalFortyPagePanelKeepsBoundedSlotsAndNativeNavigation()
    {
        AwATheme.Install(Application.Current!);
        var pager = new PagerControl
        {
            NumberOfPages = 40, DefaultSelectedPageIndex = 6, DisplayMode = PagerControlDisplayMode.ButtonPanel,
            FirstButtonVisibility = PagerButtonVisibility.HiddenOnEdge,
        };
        var window = Show(pager);
        try
        {
            Assert.Equal(6, pager.SelectedPageIndex);
            var panel = Part<StackPanel>(pager, "PART_PagePanel");
            Assert.Equal(7, panel.Children.Count);
            Assert.Equal(2, panel.Children.OfType<TextBlock>().Count());
            Assert.Equal(16, Assert.Single(panel.GetVisualDescendants().OfType<Border>(),
                b => b.Name == "PART_CurrentPageLine" && b.IsVisible).Bounds.Width);
            Invoke(Part<Button>(pager, "PART_NextButton"), window);
            Assert.Equal(7, pager.SelectedPageIndex);
            Invoke(Part<Button>(pager, "PART_LastButton"), window);
            Assert.Equal(39, pager.SelectedPageIndex);
            Assert.False(Part<Button>(pager, "PART_NextButton").IsEnabled);
            pager.Focus();
            pager.RaiseEvent(new KeyEventArgs { Key = Key.Home, RoutedEvent = InputElement.KeyDownEvent });
            Flush(window);
            Assert.Equal(0, pager.SelectedPageIndex);
            Assert.Equal(0, Part<Button>(pager, "PART_FirstButton").Opacity);
            Assert.False(Part<Button>(pager, "PART_PreviousButton").IsEnabled);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void AutoAndExplicitModesUseRealBoundedNativeEditorsIncludingUnboundedMode()
    {
        AwATheme.Install(Application.Current!);
        var pager = new PagerControl { NumberOfPages = 8, DefaultSelectedPageIndex = 2 };
        var window = Show(pager);
        try
        {
            var combo = Part<ComboBox>(pager, "PART_PagePicker");
            var number = Part<NumericUpDown>(pager, "PART_PageNumber");
            Assert.True(combo.IsVisible);
            Assert.False(number.IsVisible);
            Assert.Equal(3, combo.SelectedItem);
            combo.SelectedIndex = 5;
            Assert.Equal(5, pager.SelectedPageIndex);
            pager.NumberOfPages = -1;
            Flush(window);
            Assert.True(number.IsVisible);
            Assert.False(combo.IsVisible);
            Assert.False(Part<Button>(pager, "PART_LastButton").IsVisible);
            Assert.Equal((decimal)int.MaxValue, number.Maximum);
            number.Value = 123;
            Assert.Equal(122, pager.SelectedPageIndex);
            pager.NumberOfPages = 5;
            Flush(window);
            Assert.Equal(4, pager.SelectedPageIndex);
            Assert.Equal(5, combo.SelectedItem);
            pager.NumberOfPages = 0;
            Flush(window);
            Assert.False(combo.IsEnabled);
            Assert.False(Part<Button>(pager, "PART_NextButton").IsEnabled);
            Assert.Equal(-1, combo.SelectedIndex);
            Assert.Equal(7, PagerControl.PanelItems(40, 6).Count);
            Assert.Empty(PagerControl.PanelItems(0, 0));
        }
        finally { window.Close(); }
    }

    private static Window Show(PagerControl pager)
    {
        var window = new Window { Width = 640, Height = 280, Content = pager };
        window.Show();
        Flush(window);
        return window;
    }

    private static T Part<T>(Control owner, string name) where T : Control =>
        Assert.Single(owner.GetVisualDescendants().OfType<T>(), control => control.Name == name);

    private static void Invoke(Control button, Window window)
    {
        Assert.IsAssignableFrom<IInvokeProvider>(ControlAutomationPeer.CreatePeerForElement(button)).Invoke();
        Flush(window);
    }

    private static void Flush(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
