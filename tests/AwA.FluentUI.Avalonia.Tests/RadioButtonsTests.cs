using System.Collections.ObjectModel;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class RadioButtonsTests
{
    [AvaloniaFact]
    public void RadioGroupUsesNativeChoicesTwoColumnsAndSkipsDisabledOptions()
    {
        AwATheme.Install(Application.Current!);
        var group = new RadioButtons("Same", "Disabled", "Same")
        {
            Header = "Choose a format", MaxColumns = 2, DefaultSelectedIndex = 0,
            IsItemEnabled = index => index != 1, Width = 330,
        };
        var window = new Window { Width = 420, Height = 260, Content = group };
        window.Show();
        try
        {
            Flush(window);
            var peer = Assert.IsAssignableFrom<AutomationPeer>(ControlAutomationPeer.CreatePeerForElement(group));
            Assert.Equal(AutomationControlType.Group, peer.GetAutomationControlType());
            Assert.Equal("Choose a format", peer.GetName());
            var buttons = group.GetVisualDescendants().OfType<RadioButton>().ToArray();
            Assert.Equal(3, buttons.Length);
            Assert.Equal(16, (buttons[0].GetVisualParent() as Grid)!.ColumnSpacing);
            Assert.True(buttons[1].Bounds.X > buttons[0].Bounds.X);
            Assert.True(buttons[2].Bounds.Y > buttons[0].Bounds.Y);
            Assert.False(buttons[1].IsEnabled);
            Assert.True(buttons[0].IsChecked);
            Assert.True(buttons[0].IsTabStop);
            RadioButtonsSelectionChangedEventArgs? selection = null;
            group.SelectionChanged += (_, args) => selection = args;
            Assert.True(buttons[0].Focus(NavigationMethod.Tab));
            buttons[0].RaiseEvent(new KeyEventArgs { Key = Key.Right, RoutedEvent = InputElement.KeyDownEvent });
            Flush(window);
            Assert.Equal(2, group.SelectedIndex);
            Assert.Equal("Same", group.SelectedItem);
            Assert.True(buttons[2].IsFocused);
            Assert.True(buttons[2].IsChecked);
            Assert.False(buttons[0].IsChecked);
            Assert.Equal(2, selection?.SelectedIndex);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NativeChoicesKeepCallerTemplateAndFollowObservableUpdates()
    {
        AwATheme.Install(Application.Current!);
        var input = new ObservableCollection<string> { "One", "Two" };
        var template = new FuncDataTemplate<string>((text, _) => new TextBlock { Text = "[" + text + "]" });
        var group = new RadioButtons
        {
            ItemsSource = input, ItemTemplate = template, SelectedIndex = -1, DefaultSelectedIndex = 1,
        };
        var window = new Window { Width = 400, Height = 260, Content = group };
        window.Show();
        try
        {
            Flush(window);
            Assert.Equal(-1, group.SelectedIndex);
            var second = group.GetVisualDescendants().OfType<RadioButton>().Last();
            Assert.Same(template, second.ContentTemplate);
            second.IsChecked = true;
            Assert.Equal(1, group.SelectedIndex);
            input.RemoveAt(1);
            Flush(window);
            Assert.Equal(-1, group.SelectedIndex);
            Assert.Single(group.GetVisualDescendants().OfType<RadioButton>());
        }
        finally { window.Close(); }
    }

    private static void Flush(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
