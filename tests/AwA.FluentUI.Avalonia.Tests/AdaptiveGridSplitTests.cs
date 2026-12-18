using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class AdaptiveGridSplitTests
{
    [AvaloniaFact]
    public void AdaptivePaneChangesBandsButKeepsSelectionAndExplicitToggle()
    {
        AwATheme.Install(Application.Current!);
        var first = new NavigationViewItem("First", "F", new TextBlock { Text = "first" });
        var second = new NavigationViewItem("Second", "S", new TextBlock { Text = "second" });
        var nav = new NavigationView(first, second)
        {
            SelectedItem = second, PaneDisplayMode = NavigationViewPaneDisplayMode.Auto,
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left, Width = 1100,
        };
        var window = new Window { Width = 1250, Height = 350, Content = nav };
        window.Show();
        try
        {
            Flush(window);
            Assert.Equal(NavigationViewPaneDisplayMode.Left, nav.EffectivePaneDisplayMode);
            Assert.True(nav.IsPaneOpen);
            nav.Width = 1000;
            Flush(window);
            Assert.Equal(NavigationViewPaneDisplayMode.Left, nav.EffectivePaneDisplayMode);
            nav.Width = 720;
            Flush(window);
            Assert.Equal(NavigationViewPaneDisplayMode.LeftCompact, nav.EffectivePaneDisplayMode);
            nav.PaneOpenOverride = true;
            nav.Width = 540;
            Flush(window);
            Assert.Equal(NavigationViewPaneDisplayMode.LeftMinimal, nav.EffectivePaneDisplayMode);
            Assert.True(nav.IsPaneOpen);
            Assert.Same(second, nav.SelectedItem);
            Assert.Same(second.Page, nav.Content);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void GridWrapsRowsWithoutReplacingOriginalModels()
    {
        AwATheme.Install(Application.Current!);
        var items = Enumerable.Range(1, 5).Select(n => new Cell(n)).ToArray();
        var template = new FuncDataTemplate<Cell>((value, _) => new TextBlock { Text = value?.Index.ToString() });
        var grid = new GridView(items, template) { Columns = 3, MinItemWidth = 80, ItemHeight = 45, Width = 360, SelectedIndex = 3 };
        var window = new Window { Width = 465, Height = 270, Content = grid };
        window.Show();
        try
        {
            Flush(window);
            Assert.Same(items[3], grid.SelectedItem);
            var a = Assert.IsType<GridViewItem>(grid.ContainerFromIndex(0));
            var b = Assert.IsType<GridViewItem>(grid.ContainerFromIndex(1));
            var c = Assert.IsType<GridViewItem>(grid.ContainerFromIndex(2));
            var d = Assert.IsType<GridViewItem>(grid.ContainerFromIndex(3));
            Assert.Equal(a.Bounds.Y, c.Bounds.Y);
            Assert.True(d.Bounds.Y > c.Bounds.Y);
            Assert.True(b.Bounds.X > a.Bounds.X);
            grid.Width = 195;
            Flush(window);
            Assert.True(c.Bounds.Y > a.Bounds.Y);
            Assert.Same(items[3], grid.SelectedItem);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void SplitButtonMenuRemainsActionableWhenPrimaryCannotExecute()
    {
        AwATheme.Install(Application.Current!);
        var item = new MenuFlyoutItem("Options");
        var menu = MenuSurfaces.CreateFlyout(item);
        var split = new ToggleSplitButton("Pin", menu) { Command = new DisabledCommand() };
        var window = new Window { Width = 420, Height = 220, Content = split };
        window.Show();
        try
        {
            Flush(window);
            Assert.True(split.IsEffectivelyEnabled);
            var parts = split.GetVisualDescendants().OfType<global::Avalonia.Controls.Button>().ToArray();
            var main = Assert.Single(parts, button => button.Name == "PART_PrimaryButton");
            var more = Assert.Single(parts, button => button.Name == "PART_SecondaryButton");
            Assert.False(main.IsEffectivelyEnabled);
            Assert.True(more.IsEffectivelyEnabled);
            Assert.True(split.ShowFlyout());
            Flush(window);
            Assert.True(menu.IsOpen);
            Assert.False(split.IsChecked);
            split.HideFlyout();
            Flush(window);
            Assert.False(menu.IsOpen);
        }
        finally { window.Close(); }
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }

    private sealed record Cell(int Index);

    private sealed class DisabledCommand : System.Windows.Input.ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => false;
        public void Execute(object? parameter) => throw new InvalidOperationException("Disabled command ran.");
    }
}