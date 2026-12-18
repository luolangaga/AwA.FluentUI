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
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ItemContainerTests
{
    [AvaloniaFact]
    public void ActualRowClickAndKeyboardPreserveUncontrolledSelectionAndConditionalInvocation()
    {
        var changes = new List<bool>();
        int invoked = 0;
        var row = new ItemContainer("Cloud files")
        {
            DefaultSelected = true, IsSelectedChanged = changes.Add, ItemInvoked = () => invoked++,
            ShowSelectionCheckBox = true, ReduceMotion = true,
        };
        var window = Show(row);
        try
        {
            Assert.True(row.CurrentIsSelected);
            Assert.Null(row.IsSelected);
            Assert.Empty(changes);
            Assert.Equal(40, row.Bounds.Height, 1);

            var indicator = Part<Border>(row, "PART_SelectionIndicator");
            var scale = Assert.IsType<ScaleTransform>(indicator.RenderTransform);
            var box = Part<Border>(row, "PART_SelectionCheckBox");
            var tick = Part<PathIcon>(row, "PART_SelectionTick");
            Assert.Equal(18, box.Bounds.Width, 1);
            Assert.Equal(18, box.Bounds.Height, 1);
            Assert.Equal(3, indicator.Bounds.Width, 1);
            Assert.Equal(16, indicator.Bounds.Height, 1);
            Assert.True(box.IsVisible);
            Assert.True(tick.IsVisible);
            Assert.Equal(1, scale.ScaleY);

            var point = row.TranslatePoint(new Point(row.Bounds.Width - 4, 20), window);
            Assert.NotNull(point);
            window.MouseDown(point.Value, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(.625, scale.ScaleY, 3);
            window.MouseUp(point.Value, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.False(row.CurrentIsSelected);
            Assert.False(tick.IsVisible);
            Assert.Equal(0, scale.ScaleY);
            Assert.Equal(new[] { false }, changes);
            Assert.Equal(1, invoked);

            Assert.True(row.Focus(NavigationMethod.Tab));
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
            Flush(window);
            Assert.True(row.CurrentIsSelected);
            Assert.Equal(new[] { false, true }, changes);
            Assert.Equal(2, invoked);

            row.CanUserSelect = false;
            Press(window, PhysicalKey.Enter);
            Assert.True(row.CurrentIsSelected);
            Assert.Equal(new[] { false, true }, changes);
            Assert.Equal(3, invoked);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void RoutedMouseAndSpaceOnNativeChildButtonDoNotToggleOrInvokeRow()
    {
        int actions = 0, itemInvocations = 0;
        var action = new NativeButton { Content = "Edit" };
        action.Click += (_, _) => actions++;
        var row = new ItemContainer(action) { ItemInvoked = () => itemInvocations++ };
        var window = Show(row);
        try
        {
            Assert.Same(action, row.Child);
            var point = action.TranslatePoint(new Point(action.Bounds.Width / 2, action.Bounds.Height / 2), window);
            Assert.NotNull(point);
            window.MouseDown(point.Value, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point.Value, MouseButton.Left, RawInputModifiers.None);
            Flush(window);
            Assert.Equal(1, actions);
            Assert.True(action.Focus(NavigationMethod.Tab));
            Press(window, PhysicalKey.Space);
            Assert.Equal(2, actions);
            Assert.Equal(0, itemInvocations);
            Assert.False(row.CurrentIsSelected);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NativeAutomationExposesNamedListItemAndControlledSelectionOnlyAsksForAChange()
    {
        var requests = new List<bool>();
        int invokes = 0;
        var row = new ItemContainer("Avalonia project")
        {
            IsSelected = false, IsSelectedChanged = requests.Add, ItemInvoked = () => invokes++,
        };
        var window = Show(row);
        try
        {
            var peer = Assert.IsAssignableFrom<AutomationPeer>(ControlAutomationPeer.CreatePeerForElement(row));
            var selection = Assert.IsAssignableFrom<ISelectionItemProvider>(peer);
            var invocation = Assert.IsAssignableFrom<IInvokeProvider>(peer);
            Assert.Equal(AutomationControlType.ListItem, peer.GetAutomationControlType());
            Assert.Equal("Avalonia project", peer.GetName());
            Assert.True(peer.IsContentElement());
            Assert.True(peer.IsControlElement());
            selection.Select();
            Flush(window);
            Assert.Equal(new[] { true }, requests);
            Assert.Equal(0, invokes);
            Assert.False(selection.IsSelected);

            row.IsSelected = true;
            Assert.True(selection.IsSelected);
            selection.RemoveFromSelection();
            Flush(window);
            Assert.Equal(new[] { true, false }, requests);
            Assert.True(selection.IsSelected);

            invocation.Invoke();
            Flush(window);
            Assert.Equal(new[] { true, false, false }, requests);
            Assert.Equal(1, invokes);

            row.IsEnabled = false;
            selection.RemoveFromSelection();
            invocation.Invoke();
            Flush(window);
            Assert.Equal(new[] { true, false, false }, requests);
            Assert.Equal(1, invokes);
        }
        finally { window.Close(); }
    }

    private static Window Show(ItemContainer row)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window { Width = 420, Height = 240, Content = new StackPanel { Children = { row } } };
        window.Show();
        Flush(window);
        return window;
    }

    private static T Part<T>(ItemContainer row, string name) where T : Control =>
        Assert.Single(row.GetVisualDescendants().OfType<T>(), p => p.Name == name);

    private static void Press(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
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
