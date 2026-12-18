using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.VisualTree;
using LayoutGrid = AwA.FluentUI.Avalonia.Layout.Grid;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class NavigationAndLayoutTests
{
    [AvaloniaFact]
    public void LayoutGridKeepsNativeMeasureAndAttachedCellPlacement()
    {
        var first = new Border { Width = 22, Height = 16 };
        var second = new Border();
        var grid = new LayoutGrid("Auto,*", "Auto,*", first, LayoutGrid.At(second, row: 1, column: 1))
        {
            RowSpacing = 6,
            ColumnSpacing = 4
        };
        grid.Measure(new Size(100, 80));
        grid.Arrange(new Rect(0, 0, 100, 80));
        Assert.Equal(new Rect(26, 22, 74, 58), second.Bounds);
    }

    [AvaloniaFact]
    public void RepeaterOnlyRealizesVisibleItemsAndCanReachEnd()
    {
        AwATheme.Install(Application.Current!);
        var items = Enumerable.Range(0, 2000).ToArray();
        var template = new FuncDataTemplate<int>((x, _) => new TextBlock { Text = x.ToString(), Height = 24 });
        var repeater = new ItemsRepeater(items, template);
        var viewport = repeater.WithScrolling();
        var window = new Window { Width = 260, Height = 240, Content = viewport };
        window.Show();
        try
        {
            window.UpdateLayout();
            Assert.Same(items, repeater.ItemsSource);
            Assert.Same(template, repeater.ItemTemplate);
            var panel = Assert.Single(repeater.GetVisualDescendants().OfType<VirtualizingStackPanel>());
            Assert.InRange(panel.Children.Count, 1, 40);
            Assert.NotNull(repeater.ContainerFromIndex(0));
            Assert.Null(repeater.ContainerFromIndex(items.Length - 1));
            viewport.Offset = new Vector(0, viewport.ScrollBarMaximum.Y);
            window.UpdateLayout();
            Assert.InRange(panel.Children.Count, 1, 40);
            Assert.NotNull(repeater.ContainerFromIndex(items.Length - 1));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NativeNavigationKeepsOriginalItemsAndPageOnSelection()
    {
        AwATheme.Install(Application.Current!);
        var homePage = new TextBlock { Text = "Home page" };
        var inboxPage = new TextBlock { Text = "Inbox page" };
        var home = new NavigationViewItem("Same label", icon: "H", page: homePage);
        var inbox = new NavigationViewItem("Same label", icon: "I", page: inboxPage);
        var nav = new NavigationView(home, inbox);
        Assert.Same(home, nav.SelectedItem);
        Assert.Same(homePage, nav.Content);
        int changed = 0, invoked = 0;
        nav.SelectionChanged += (_, _) => changed++;
        nav.ItemInvoked += (_, _) => invoked++;
        var window = new Window { Width = 430, Height = 260, Content = nav };
        window.Show();
        try
        {
            window.UpdateLayout();
            nav.TogglePane();
            window.UpdateLayout();
            Assert.True(nav.IsPaneOpen);
            var list = Assert.Single(nav.GetVisualDescendants().OfType<ListBox>(), box => box.Items.Contains(home));
            list.SelectedItem = inbox;
            Assert.Same(inbox, nav.SelectedItem);
            Assert.Same(inboxPage, nav.Content);
            Assert.Equal(1, changed);
            Assert.Equal(0, invoked);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ToolbarOpensNativeMenuAndKeepsToggleAndCommandState()
    {
        AwATheme.Install(Application.Current!);
        var parameter = new object();
        var primaryCommand = new RecordingCommand();
        var overflowCommand = new RecordingCommand();
        var primary = new AppBarButton("Save") { Command = primaryCommand, CommandParameter = parameter };
        var pin = new AppBarToggleButton("Pin") { Command = overflowCommand, CommandParameter = parameter, IsChecked = true };
        var locked = new AppBarButton("Delete") { IsEnabled = false };
        var bar = new CommandBar(primary);
        bar.SecondaryCommands.Add(pin);
        bar.SecondaryCommands.Add(new AppBarSeparator());
        bar.SecondaryCommands.Add(locked);
        var window = new Window { Width = 440, Height = 210, Content = bar };
        window.Show();
        try
        {
            window.UpdateLayout();
            var buttons = bar.GetVisualDescendants().OfType<global::Avalonia.Controls.Button>().ToArray();
            var save = Assert.Single(buttons, x => x.Classes.Contains("aw-fluent-primary-command"));
            var peer = global::Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(save);
            Assert.IsAssignableFrom<global::Avalonia.Automation.Provider.IInvokeProvider>(peer).Invoke();
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.Same(parameter, primaryCommand.Last);
            var more = Assert.Single(buttons, x => x.Name == "PART_OverflowButton");
            var menu = Assert.IsType<MenuFlyout>(more.Flyout);
            bar.Show();
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.True(menu.IsOpen);
            var entry = Assert.IsType<MenuItem>(menu.Items[0]);
            Assert.True(entry.IsChecked);
            var blocked = Assert.IsType<MenuItem>(menu.Items[2]);
            Assert.False(blocked.IsEnabled);
            var entryPeer = global::Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(entry);
            Assert.IsAssignableFrom<global::Avalonia.Automation.Provider.IInvokeProvider>(entryPeer).Invoke();
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.False(pin.IsChecked);
            Assert.Same(parameter, overflowCommand.Last);
        }
        finally { window.Close(); }
    }


    [AvaloniaFact]
    public void ResizingMovesRankedGroupIntoActualOverflowAndRestoresTheButtons()
    {
        AwATheme.Install(Application.Current!);
        var first = new AppBarButton("First ranked native command") { DynamicOverflowOrder = 1 };
        var second = new AppBarButton("Second ranked native command") { DynamicOverflowOrder = 1 };
        var trailing = new AppBarButton("Trailing resident command");
        var secondary = new AppBarButton("Secondary command");
        var bar = new CommandBar(first, second, trailing)
        {
            HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left,
            Width = 1400
        };
        bar.SecondaryCommands.Add(secondary);
        var window = new Window { Width = 1500, Height = 220, Content = bar };
        window.Show();
        try
        {
            Flush();
            var detail = string.Join("; ", bar.GetVisualDescendants().OfType<Control>().Where(c => c.Name is not null || c.GetType().Name == "CommandCell").Select(c => $"{c.Name ?? c.GetType().Name}:bounds={c.Bounds.Width}/desired={c.DesiredSize.Width}"));
            Assert.True(bar.OverflowedPrimaryCommands.Count == 0, $"initial overflow at bar={bar.Bounds.Width}/{bar.DesiredSize.Width}, window={window.Bounds.Width}: {detail}");
            var nativeButtons = bar.GetVisualDescendants().OfType<global::Avalonia.Controls.Button>().ToArray();
            var resident = Assert.Single(nativeButtons, b => Equals(b.Content, trailing.Label));
            var moreAtWide = Assert.Single(nativeButtons, b => b.Name == "PART_OverflowButton");
            var narrow = resident.DesiredSize.Width + moreAtWide.DesiredSize.Width + 12;

            bar.Width = narrow;
            Flush();
            Assert.Equal(new[] { first, second }, bar.OverflowedPrimaryCommands);
            var button = Assert.Single(bar.GetVisualDescendants().OfType<global::Avalonia.Controls.Button>(), x => x.Name == "PART_OverflowButton");
            var menu = Assert.IsType<MenuFlyout>(button.Flyout);
            bar.Show();
            Flush();
            Assert.True(menu.IsOpen);
            Assert.Equal(new[] { first.Label, second.Label, secondary.Label }, menu.Items.OfType<MenuItem>().Select(x => x.Header));
            bar.Hide();
            bar.Width = 1400;
            Flush();
            Assert.Empty(bar.OverflowedPrimaryCommands);
            Assert.Equal(new[] { secondary.Label }, menu.Items.OfType<MenuItem>().Select(x => x.Header));

            bar.IsDynamicOverflowEnabled = false;
            bar.Width = narrow;
            Flush();
            Assert.Empty(bar.OverflowedPrimaryCommands);
        }
        finally { window.Close(); }

        void Flush()
        {
            window.UpdateLayout();
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        }
    }

    private sealed class RecordingCommand : System.Windows.Input.ICommand
    {
        public object? Last { get; private set; }
        public event EventHandler? CanExecuteChanged { add {} remove {} }
        public bool CanExecute(object? value) => true;
        public void Execute(object? value) => Last = value;
    }
}