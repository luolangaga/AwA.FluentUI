using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class CalendarAndHierarchyTests
{
    private static DateTime Day(int value) => new(2026, 12, value);

    [AvaloniaFact]
    public void CalendarKeepsRangeWhenBlackoutOrInvalidSingleRangeWouldCorruptSelection()
    {
        var view = new CalendarView { SelectionMode = CalendarSelectionMode.MultipleRange };
        view.SetDateRange(Day(2), Day(20));
        view.SetDisplayDate(Day(1));
        Assert.Equal(Day(2), view.DisplayDate.Date);
        Assert.True(view.TryAddBlackoutRange(Day(7), Day(8)));
        Assert.True(view.TrySelectRange(Day(5), Day(3)));
        Assert.Equal(new[] { Day(3), Day(4), Day(5) }, view.SelectedDates.OrderBy(x => x));
        Assert.True(view.TrySelectRange(Day(10), Day(11), additive: true));
        var old = view.SelectedDates.ToArray();
        Assert.False(view.TrySelectRange(Day(6), Day(9)));
        Assert.False(view.TrySetSelectedDates(new[] { Day(3), Day(1) }));
        Assert.Equal(old, view.SelectedDates.ToArray());
        Assert.False(view.TryAddBlackoutRange(Day(5), Day(5)));

        view.SelectionMode = CalendarSelectionMode.SingleRange;
        Assert.True(view.TrySelectRange(Day(10), Day(12)));
        Assert.False(view.TryToggleDate(Day(11)));
        Assert.Equal(new[] { Day(10), Day(11), Day(12) }, view.SelectedDates.OrderBy(x => x));
        view.SetDateRange(Day(11), Day(12));
        Assert.Equal(new[] { Day(11), Day(12) }, view.SelectedDates.OrderBy(x => x));
    }

    [AvaloniaFact]
    public void NavigationRevealsTheRealDescendantAndCollapseFallsBackToVisibleParent()
    {
        AwATheme.Install(Application.Current!);
        var parentPage = new TextBlock { Text = "Parent" };
        var childPage = new TextBlock { Text = "Child" };
        var parent = new NavigationViewItem("Same", page: parentPage);
        var child = new NavigationViewItem("Same", page: childPage);
        parent.MenuItems.Add(child);
        var nav = new NavigationView(parent) { IsPaneOpen = true };
        var window = new Window { Width = 460, Height = 260, Content = nav };
        window.Show();
        try
        {
            window.UpdateLayout();
            var list = Assert.Single(nav.GetVisualDescendants().OfType<ListBox>(), box => box.Items.Contains(parent));
            Assert.DoesNotContain(child, list.Items);
            var invoked = 0;
            nav.ItemInvoked += (_, _) => invoked++;
            nav.SelectedItem = child;
            window.UpdateLayout();
            Assert.True(parent.IsExpanded);
            Assert.Same(child, nav.SelectedItem);
            Assert.Same(childPage, nav.Content);
            Assert.Same(child, list.SelectedItem);
            Assert.Contains(child, list.Items);
            parent.ToggleExpanded();
            window.UpdateLayout();
            Assert.Same(parent, nav.SelectedItem);
            Assert.Same(parentPage, nav.Content);
            Assert.DoesNotContain(child, list.Items);
            Assert.Equal(0, invoked);
        }
        finally { window.Close(); }
    }
}