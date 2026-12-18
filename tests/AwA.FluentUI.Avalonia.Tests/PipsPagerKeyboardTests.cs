using System.Collections.Generic;
using System.Linq;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;
using NativeRadioButton = global::Avalonia.Controls.RadioButton;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class PipsPagerKeyboardTests
{
    [AvaloniaFact]
    public void ArrowsMoveRealFocusPastVisiblePipsWithoutCommittingUntilEnterOrSpace()
    {
        var pager = new PipsPager(12, 2) { MaxVisiblePips = 3, WrapMode = true };
        var events = new List<(int Previous, int Next)>();
        pager.SelectedIndexChanged += (_, args) => events.Add((args.PreviousPageIndex, args.SelectedPageIndex));
        var (window, before, _) = Show(pager);
        try
        {
            Assert.True(before.Focus(NavigationMethod.Tab));
            Press(window, PhysicalKey.Tab);
            Assert.Same(Pip(pager, 2), Focused(pager));
            Press(window, PhysicalKey.ArrowRight);
            Assert.Equal(2, pager.SelectedPageIndex);
            Assert.Same(Pip(pager, 3), Focused(pager));
            Assert.True(Pip(pager, 2).IsChecked);
            Assert.False(Pip(pager, 3).IsChecked);
            Assert.Empty(events);
            Assert.True(IsSelected(pager, 2));
            Assert.False(IsSelected(pager, 3));

            for (int step = 0; step < 4; step++) Press(window, PhysicalKey.ArrowRight);
            Assert.Equal(new[] { 5, 6, 7 }, pager.VisiblePageIndices);
            Assert.Same(Pip(pager, 7), Focused(pager));
            Assert.Equal(2, pager.SelectedPageIndex);
            Assert.Empty(events);
            Press(window, PhysicalKey.Enter);
            Assert.Equal(7, pager.SelectedPageIndex);
            Assert.Same(Pip(pager, 7), Focused(pager));
            Assert.True(IsSelected(pager, 7));
            Assert.Equal(new[] { (2, 7) }, events);
            Press(window, PhysicalKey.ArrowLeft);
            Assert.Same(Pip(pager, 6), Focused(pager));
            Assert.Equal(7, pager.SelectedPageIndex);
            Press(window, PhysicalKey.Space);
            Assert.Equal(6, pager.SelectedPageIndex);
            Assert.Equal(new[] { (2, 7), (7, 6) }, events);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void VerticalFocusWindowBeginsAgainAtTheCommittedPageAfterTabLeaves()
    {
        var pager = new PipsPager(15, 4)
        {
            Orientation = Orientation.Vertical, FlowDirection = FlowDirection.RightToLeft, MaxVisiblePips = 1,
        };
        var (window, before, after) = Show(pager);
        try
        {
            Assert.True(before.Focus(NavigationMethod.Tab));
            Press(window, PhysicalKey.Tab);
            Assert.Same(Pip(pager, 4), Focused(pager));
            Press(window, PhysicalKey.ArrowDown);
            Assert.Equal(new[] { 5 }, pager.VisiblePageIndices);
            Assert.Same(Pip(pager, 5), Focused(pager));
            Press(window, PhysicalKey.ArrowUp);
            Assert.Same(Pip(pager, 4), Focused(pager));
            Press(window, PhysicalKey.End);
            Assert.Same(Pip(pager, 14), Focused(pager));
            Assert.Equal(4, pager.SelectedPageIndex);

            Press(window, PhysicalKey.Tab);
            Assert.True(after.IsFocused);
            Assert.Equal(new[] { 4 }, pager.VisiblePageIndices);
            Press(window, PhysicalKey.Tab, RawInputModifiers.Shift);
            Assert.Same(Pip(pager, 4), Focused(pager));
            Assert.True(Pip(pager, 4).IsTabStop);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void RtlHorizontalArrowsReverseAndEdgesDoNotWrapFocusButButtonsStillWrapPages()
    {
        var pager = new PipsPager(8, 0) { FlowDirection = FlowDirection.RightToLeft, WrapMode = true, MaxVisiblePips = 2 };
        var (window, _, _) = Show(pager);
        try
        {
            Assert.True(Pip(pager, 0).Focus(NavigationMethod.Tab));
            Press(window, PhysicalKey.ArrowRight);
            Assert.Same(Pip(pager, 0), Focused(pager));
            Press(window, PhysicalKey.ArrowLeft);
            Assert.Same(Pip(pager, 1), Focused(pager));
            Assert.Equal(0, pager.SelectedPageIndex);
            Press(window, PhysicalKey.ArrowDown);
            Assert.Same(Pip(pager, 0), Focused(pager));
            Assert.Equal(0, pager.SelectedPageIndex);
            Press(window, PhysicalKey.ArrowUp);
            Assert.Same(Pip(pager, 1), Focused(pager));
            Press(window, PhysicalKey.Home);
            Assert.Same(Pip(pager, 0), Focused(pager));
            pager.PreviousPage();
            Assert.Equal(7, pager.SelectedPageIndex);
            Assert.Equal(new[] { 6, 7 }, pager.VisiblePageIndices);
            Assert.Same(Pip(pager, 7), Focused(pager));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NativeSelectionItemCommitsExactlyOnceAndVerticalLayoutMatchesAwA()
    {
        var pager = new PipsPager(10, 0)
        {
            Orientation = Orientation.Vertical,
            PreviousButtonVisibility = PagerButtonVisibility.Visible,
            NextButtonVisibility = PagerButtonVisibility.Visible,
        };
        var events = new List<int>();
        pager.SelectedIndexChanged += (_, args) => events.Add(args.SelectedPageIndex);
        var (window, _, _) = Show(pager);
        try
        {
            Assert.Equal(108, pager.Bounds.Height);
            Assert.Equal(new Size(24, 12), Pip(pager, 0).Bounds.Size);
            var item = Assert.IsAssignableFrom<ISelectionItemProvider>(ControlAutomationPeer.CreatePeerForElement(Pip(pager, 2)));
            item.Select();
            Flush(window);
            Assert.Equal(2, pager.SelectedPageIndex);
            Assert.Equal(new[] { 2 }, events);
            Assert.True(item.IsSelected);
            Assert.False(IsSelected(pager, 0));
        }
        finally { window.Close(); }
    }

    private static bool IsSelected(PipsPager pager, int page) =>
        Assert.IsAssignableFrom<ISelectionItemProvider>(ControlAutomationPeer.CreatePeerForElement(Pip(pager, page))).IsSelected;

    private static NativeRadioButton Pip(PipsPager pager, int index) =>
        Assert.Single(pager.GetVisualDescendants().OfType<NativeRadioButton>(), pip => pip.Tag is int page && page == index);

    private static NativeRadioButton Focused(PipsPager pager) =>
        Assert.Single(pager.GetVisualDescendants().OfType<NativeRadioButton>(), pip => pip.IsFocused);

    private static (Window Window, NativeButton Before, NativeButton After) Show(PipsPager pager)
    {
        AwATheme.Install(Application.Current!);
        var before = new NativeButton { Content = "Before" };
        var after = new NativeButton { Content = "After" };
        var window = new Window
        {
            Width = 510, Height = 290,
            Content = new StackPanel { Children = { before, pager, after } },
        };
        window.Show();
        Flush(window);
        return (window, before, after);
    }

    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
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
