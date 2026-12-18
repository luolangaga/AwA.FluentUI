using System;
using System.Collections.ObjectModel;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class SwitchPresenterTests
{
    [AvaloniaFact]
    public void OnlyFirstMatchCreatesContentAndRemountingRestoresFreshBranchState()
    {
        AwATheme.Install(Application.Current!);
        int created = 0;
        var online = new Case("online") { CreateContent = () => { created++; return new NativeTextBox { Text = "Online" }; } };
        var duplicate = new Case("online") { CreateContent = () => throw new InvalidOperationException("Duplicate must not mount") };
        var offline = new Case("offline", new TextBlock { Text = "Offline" });
        var group = new SwitchPresenter(offline, online, duplicate)
        {
            Value = "offline",
            Compare = (a, b) => string.Equals(a as string, b as string, StringComparison.OrdinalIgnoreCase),
        };
        var window = new Window { Width = 420, Height = 240, Content = group };
        window.Show();
        try
        {
            Flush(window);
            Assert.Same(offline, group.CurrentCase);
            Assert.Equal(0, created);
            Assert.Contains((Control)offline.Content!, group.GetVisualDescendants());
            group.Value = "online";
            Flush(window);
            Assert.Same(online, group.CurrentCase);
            var first = Assert.Single(group.GetVisualDescendants().OfType<NativeTextBox>());
            first.Text = "Unsaved edits";
            group.Value = "ONLINE";
            Flush(window);
            Assert.Equal(1, created);
            Assert.Same(first, Assert.Single(group.GetVisualDescendants().OfType<NativeTextBox>()));
            group.Value = "offline";
            Flush(window);
            Assert.DoesNotContain(first, group.GetVisualDescendants());
            group.Value = "online";
            Flush(window);
            var fresh = Assert.Single(group.GetVisualDescendants().OfType<NativeTextBox>());
            Assert.NotSame(first, fresh);
            Assert.Equal("Online", fresh.Text);
            Assert.Equal(2, created);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void NullEqualityWinsBeforeDefaultAndLiveCasesReconcileWithoutWrongContent()
    {
        AwATheme.Install(Application.Current!);
        var fallback = new Case { IsDefault = true, Content = new Border { Background = Brushes.Blue } };
        var never = new Case { IsDefault = true, CreateContent = () => throw new InvalidOperationException("Second default") };
        var nullCase = new Case(null, new TextBlock { Text = "Null case" });
        var choices = new ObservableCollection<Case> { fallback, never, nullCase };
        var group = new SwitchPresenter { SwitchCases = choices };
        var window = new Window { Width = 420, Height = 240, Content = group };
        window.Show();
        try
        {
            Flush(window);
            Assert.Same(nullCase, group.CurrentCase);
            choices.Remove(nullCase);
            Flush(window);
            Assert.Same(fallback, group.CurrentCase);
            var newFallbackContent = new TextBlock { Text = "Fallback" };
            fallback.Content = newFallbackContent;
            Flush(window);
            Assert.Contains(newFallbackContent, group.GetVisualDescendants());
            var explicitCase = new Case(1, new TextBlock { Text = "One" });
            choices.Insert(0, explicitCase);
            explicitCase.Value = null;
            Flush(window);
            Assert.Same(explicitCase, group.CurrentCase);
            choices.Clear();
            Flush(window);
            Assert.Null(group.CurrentCase);
            Assert.Empty(group.GetVisualDescendants().OfType<TextBlock>());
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
