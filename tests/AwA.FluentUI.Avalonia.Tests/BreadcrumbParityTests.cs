using System.Collections.ObjectModel;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeMenuItem = global::Avalonia.Controls.MenuItem;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class BreadcrumbParityTests
{
    [AvaloniaFact]
    public void NativeOverflowActivationTruncatesTheRealObservablePathWithStableOriginalIdentity()
    {
        AwATheme.Install(Application.Current!);
        var home = new Location(1, "Home");
        var first = new Location(2, "Same");
        var second = new Location(3, "Same");
        var current = new Location(4, "Current");
        var path = new ObservableCollection<Location>([home, first, second, current]);
        var bar = new BreadcrumbBar
        {
            ItemsSource = path,
            ItemLabelSelector = value => (value as Location)?.Label,
            MaxVisibleItems = 2,
            TruncateOnItemClick = true,
            ReduceMotion = true,
        };
        var window = ShowBar(bar);
        try
        {
            var overflow = Assert.Single(bar.GetVisualDescendants().OfType<NativeButton>(),
                button => button.Classes.Contains("aw-fluent-breadcrumb-overflow"));
            var menu = Assert.IsType<MenuFlyout>(overflow.Flyout);
            menu.ShowAt(overflow);
            Flush(window);
            var hidden = Assert.IsAssignableFrom<IEnumerable<NativeMenuItem>>(menu.ItemsSource).ToArray();
            Assert.Equal(new[] { "Same", "Home" }, hidden.Select(item => Assert.IsType<string>(item.Header)));
            BreadcrumbBarItemClickedEventArgs? clicked = null;
            bar.ItemClicked += (_, e) => clicked = e;

            var peer = ControlAutomationPeer.CreatePeerForElement(hidden[0]);
            Assert.IsAssignableFrom<IInvokeProvider>(peer).Invoke();
            Flush(window);

            Assert.NotNull(clicked);
            Assert.Equal(1, clicked.Index);
            Assert.Same(first, clicked.Item);
            Assert.Collection(path, item => Assert.Same(home, item), item => Assert.Same(first, item));
            Assert.False(menu.IsOpen);
            Assert.Equal(new[] { "Home", "Same" }, PathButtons(bar).Select(x => Assert.IsType<string>(x.Content)));
            Assert.All(PathButtons(bar), b => Assert.Equal(26, b.Height));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ControlledPathTemplatesReceiveTheOriginalItemOrExplicitTagWithoutEditingReadOnlySources()
    {
        AwATheme.Install(Application.Current!);
        var tag = new Location(3, "tag");
        var item = new BreadcrumbBarItem("Label") { Tag = tag, OverflowLabel = "Menu Label" };
        item.ContentTemplate = new FuncDataTemplate<object>((_, _) => new TextBlock { Text = "Item visual" });
        var plain = new Location(1, "Original");
        var items = new object[] { plain, item, new Location(4, "End") };
        var bar = new BreadcrumbBar
        {
            ItemsSource = Array.AsReadOnly(items),
            ItemTemplate = new FuncDataTemplate<object>((_, _) => new TextBlock { Text = "Bar visual" }),
            TruncateOnItemClick = true,
            ReduceMotion = true,
        };
        var window = ShowBar(bar);
        try
        {
            var buttons = PathButtons(bar);
            Assert.Same(plain, buttons[0].Content);
            Assert.Same(tag, buttons[1].Content);
            Assert.All(buttons, b => Assert.Equal(25, b.Height));

            BreadcrumbBarItemClickedEventArgs? clicked = null;
            bar.ItemClicked += (_, e) => clicked = e;
            bar.Invoke(0);
            Assert.NotNull(clicked);
            Assert.Same(plain, clicked.Item);
            Assert.False(bar.TryTruncateAfter(0));
            Assert.Equal(3, PathButtons(bar).Length);

            // The original component treats a string as one data item rather than chars.
            bar.ItemTemplate = null;
            bar.ItemsSource = "Home";
            Flush(window);
            Assert.Equal("Home", Assert.Single(PathButtons(bar)).Content);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void RtlMirrorsVisibleOrderWhileKeepingTheSuffixAndLatestObservableLabels()
    {
        AwATheme.Install(Application.Current!);
        var first = new BreadcrumbBarItem("Root");
        var next = new BreadcrumbBarItem("Middle");
        var current = new BreadcrumbBarItem("Leaf");
        var source = new ObservableCollection<BreadcrumbBarItem>([first, next, current]);
        var bar = new BreadcrumbBar
        {
            ItemsSource = source,
            FlowDirection = FlowDirection.RightToLeft,
            MaxVisibleItems = 2,
            ReduceMotion = true,
        };
        var window = ShowBar(bar);
        try
        {
            var initial = PathButtons(bar);
            Assert.Equal(new[] { "Middle", "Leaf" }, initial.Select(x => AutomationProperties.GetName(x)));
            Assert.True(initial[0].TranslatePoint(default, window)!.Value.X >
                initial[1].TranslatePoint(default, window)!.Value.X);

            next.Content = "Renamed";
            source.Remove(current);
            Flush(window);
            var updated = PathButtons(bar);
            Assert.Equal(new[] { "Root", "Renamed" }, updated.Select(x => AutomationProperties.GetName(x)));
            Assert.Contains("current", updated[1].Classes);
            Assert.True(updated[0].TranslatePoint(default, window)!.Value.X >
                updated[1].TranslatePoint(default, window)!.Value.X);
        }
        finally { window.Close(); }
    }

    private static Window ShowBar(BreadcrumbBar bar)
    {
        var window = new Window { Width = 600, Height = 160, Content = bar };
        window.Show();
        Flush(window);
        return window;
    }

    private static NativeButton[] PathButtons(BreadcrumbBar bar) =>
        bar.GetVisualDescendants().OfType<NativeButton>()
            .Where(x => x.IsTabStop && x.Classes.Contains("aw-fluent-breadcrumb-item"))
            .OrderBy(x => x.TabIndex).ToArray();

    private static void Flush(Window window)
    {
        for (int i = 0; i < 3; i++)
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }
    }

    private sealed record Location(int Id, string Label);
}

