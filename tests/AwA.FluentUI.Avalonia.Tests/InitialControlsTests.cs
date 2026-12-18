using Avalonia.Headless.XUnit;
using Xunit;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class InitialControlsTests
{
    [AvaloniaFact]
    public void EditableComboKeepsIdentityWhenLabelsAreEqual()
    {
        var a = new Choice(1, "Same");
        var b = new Choice(2, "Same");
        var combo = new ComboBox(new [] { a, b }) { IsEditable = true, SelectedIndex = 1 };
        Assert.Same(b, combo.SelectedItem);
        Assert.Same(a, combo.Items[0]);
        Assert.NotNull(combo.WithHeader("Color"));
    }

    [AvaloniaFact]
    public void InfoBarCanCancelCloseAndReportProgrammaticClose()
    {
        var bar = new InfoBar("Notice") { IsOpen = true };
        bool cancel = true;
        var reasons = new List<InfoBarCloseReason>();
        bar.Closing += (_, e) => e.Cancel = cancel;
        bar.Closed += (_, e) => reasons.Add(e.Reason);
        bar.Close();
        Assert.True(bar.IsOpen);
        Assert.Empty(reasons);
        cancel = false;
        bar.Close();
        Assert.False(bar.IsOpen);
        Assert.Equal(new [] { InfoBarCloseReason.Programmatic }, reasons);
        bar.Open();
        Assert.True(bar.IsOpen);
    }

    [AvaloniaFact]
    public void NativeWindowKeepsTheOperatingSystemFrame()
    {
        var window = new FluentWindow { MinWidth = 440, MinHeight = 400 };
        Assert.Equal(global::Avalonia.Controls.WindowDecorations.Full, window.WindowDecorations);
        Assert.False(window.ExtendClientAreaToDecorationsHint);
        Assert.Equal(440, window.MinWidth);
    }

    [AvaloniaFact]
    public void PasswordBoxDoesNotPublishPlainTextToValueAutomation()
    {
        var box = new PasswordBox { Password = "synthetic-only" };
        Assert.NotEqual(char.MinValue, box.PasswordChar);
        var peer = global::Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(box);
        Assert.NotNull(peer);
        Assert.False(peer is global::Avalonia.Automation.Provider.IValueProvider);
    }

    [AvaloniaFact]
    public void NumberBoxParsesExpressionsAndRejectsDivisionByZero()
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        Assert.True(NumberBox.TryEvaluate("2*(3+4)^2", culture, out decimal computed));
        Assert.Equal(98m, computed);
        Assert.False(NumberBox.TryEvaluate("3/0", culture, out _));
    }

    [AvaloniaFact]
    public void TabViewCanCancelClosingAndKeepsBackgroundSelection()
    {
        var first = new TabViewItem { Header = "Same", Content = "First" };
        var second = new TabViewItem { Header = "Same", Content = "Second" };
        var tabView = new TabView(first, second) { SelectedIndex = 0 };
        bool cancel = true;
        tabView.TabCloseRequested += (_, e) => e.Cancel = cancel;
        Assert.False(tabView.CloseTab(second));
        Assert.Equal(2, tabView.Items.Count);
        cancel = false;
        Assert.True(tabView.CloseTab(second));
        Assert.Same(first, tabView.SelectedItem);
        Assert.True(tabView.AddTab(new TabViewItem { Header = "Fresh" }));
        Assert.Equal(2, tabView.Items.Count);
    }

    [AvaloniaFact]
    public void ProgressControlsRespectNativeRangeAndExplicitReducedMotion()
    {
        var bar = new ProgressBar { Minimum = 20, Maximum = 40, Value = 50, IsIndeterminate = true, ReduceMotion = true };
        Assert.Equal(40, bar.Value);
        Assert.True(bar.ReduceMotion);
        var ring = new ProgressRing { Diameter = 36, IsIndeterminate = true, ReduceMotion = true };
        Assert.Equal(36, ring.Diameter);
        Assert.True(ring.IsIndeterminate);
    }

    [AvaloniaFact]
    public void PreviewControlsMeasureTogetherInAnActualAvaloniaWindow()
    {
        AwATheme.Install(global::Avalonia.Application.Current!);
        var tab = new TabView(new TabViewItem { Header = "One", Content = "Body" }) { SelectedIndex = 0, Width = 300, Height = 96 };
        var bar = new InfoBar("Notice", "The message is visible") { IsOpen = true };
        var root = new global::Avalonia.Controls.StackPanel
        {
            Children = { new ComboBox(new [] { "Blue", "Green" }).WithHeader("Colors"), bar, tab },
        };
        var window = new FluentWindow { Width = 640, Height = 480, Content = root };
        window.Show();
        try
        {
            root.Measure(new global::Avalonia.Size(620, 440));
            root.Arrange(new global::Avalonia.Rect(0, 0, 620, 440));
            Assert.True(bar.Bounds.Height >= 40);
            Assert.Equal(96, tab.Bounds.Height);
            Assert.True(tab.IsEffectivelyVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task ModalDialogReturnsTypedResultAndReusesTheOwner()
    {
        AwATheme.Install(global::Avalonia.Application.Current!);
        var owner = new FluentWindow { Width = 560, Height = 430 };
        owner.Show();
        try
        {
            var dialog = new ContentDialog { Title = "An example", Content = "Sample", PrimaryButtonText = "Accept" };
            var first = dialog.ShowDialogAsync(owner);
            Assert.True(dialog.IsOpen);
            dialog.Hide(ContentDialogResult.Primary);
            Assert.Equal(ContentDialogResult.Primary, await first);
            var second = dialog.ShowDialogAsync(owner);
            dialog.Hide();
            Assert.Equal(ContentDialogResult.None, await second);
            Assert.False(dialog.IsOpen);
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public void CalendarAliasAndDateBoundsUseNativeSelectionProperties()
    {
        var picker = new CalendarDatePicker();
        var a = new DateTime(2026, 5, 12);
        picker.SetDateRange(a, a.AddDays(5));
        picker.Date = a.AddDays(2);
        Assert.Equal(a.AddDays(2), picker.SelectedDate);
        picker.SelectedDate = a.AddDays(3);
        Assert.Equal(a.AddDays(3), picker.Date);
    }

    [AvaloniaFact]
    public void ToggleAndRepeatUseNativeStatesAndBoundedIntervals()
    {
        var toggle = new ToggleButton { IsThreeState = true, IsChecked = true };
        toggle.IsChecked = null;
        Assert.Null(toggle.IsChecked);
        var repeat = new RepeatButton();
        Assert.Equal(250, repeat.Delay);
        Assert.Equal(250, repeat.Interval);
        repeat.Delay = -1;
        repeat.Interval = -1;
        Assert.Equal(0, repeat.Delay);
        Assert.Equal(1, repeat.Interval);
    }

    [AvaloniaFact]
    public void PopupOpeningAndClosingHonorCancellationOnAnOwnedAnchor()
    {
        AwATheme.Install(global::Avalonia.Application.Current!);
        var anchor = new Button("Anchor");
        var owner = new FluentWindow { Width = 440, Height = 400, Content = anchor };
        owner.Show();
        try
        {
            var flyout = new Flyout { Content = "Example" };
            bool openingVeto = true, closingVeto = true;
            flyout.OpeningCancelable += (_, e) => e.Cancel = openingVeto;
            flyout.Closing += (_, e) => e.Cancel = closingVeto;
            flyout.ShowAt(anchor);
            Assert.False(flyout.IsOpen);
            openingVeto = false;
            flyout.ShowAt(anchor);
            Assert.True(flyout.IsOpen);
            flyout.Hide();
            Assert.True(flyout.IsOpen);
            closingVeto = false;
            flyout.Hide();
            Assert.False(flyout.IsOpen);
            Assert.False(new TeachingTip().IsLightDismissEnabled);
        }
        finally { owner.Close(); }
    }

    [AvaloniaFact]
    public void BadgeAndListPreserveNativeStateAndModelIdentity()
    {
        var badge = new InfoBadge();
        Assert.Equal(InfoBadgeDisplayKind.Dot, badge.DisplayKind);
        badge.IconSource = "!";
        Assert.Equal(InfoBadgeDisplayKind.Icon, badge.DisplayKind);
        badge.Value = 0;
        Assert.Equal(InfoBadgeDisplayKind.Value, badge.DisplayKind);
        badge.Value = -1;
        Assert.Equal(InfoBadgeDisplayKind.Icon, badge.DisplayKind);
        var first = new Choice(1, "Same");
        var second = new Choice(2, "Same");
        var items = new ListView(new[] { first, second }) { SelectedIndex = 1 };
        Assert.Same(second, items.SelectedItem);
    }

    [AvaloniaFact]
    public void AutoSuggestCanSubmitFreeFormTextAndSliderKeepsAnExplicitValue()
    {
        var box = new AutoSuggestBox { Text = "free" };
        var queries = new List<string>();
        box.QuerySubmitted += (_, e) => queries.Add(e.QueryText);
        box.SubmitQuery();
        Assert.Equal(new[] { "free" }, queries);
        var slider = new Slider { DefaultValue = 80, Value = 20 };
        Assert.Equal(20, slider.Value);
    }

    [AvaloniaFact]
    public void NativeGridCreatesBindableColumnsAndKeepsTheSelectedRow()
    {
        AwATheme.Install(global::Avalonia.Application.Current!);
        var first = new Choice(1, "Same");
        var second = new Choice(2, "Same");
        var grid = new DataGrid(new[] { first, second }, DataGridColumns.Text("Label", new global::Avalonia.Data.Binding(nameof(Choice.Label))));
        var host = new FluentWindow { Content = grid, Width = 440, Height = 400 };
        host.Show();
        try
        {
            grid.SelectedItem = second;
            Assert.Same(second, grid.SelectedItem);
            Assert.False(grid.AutoGenerateColumns);
            Assert.IsType<global::Avalonia.Controls.DataGridTextColumn>(Assert.Single(grid.Columns));
            Assert.True(grid.IsEffectivelyVisible);
        }
        finally { host.Close(); }
    }

    [AvaloniaFact]
    public void NativeColorPickerKeepsTheAlphaAndExpanderHonorsCancellation()
    {
        var color = global::Avalonia.Media.Color.FromArgb(112, 90, 10, 70);
        var picker = new ColorPicker { Color = color };
        var pane = new Expander { Header = "Details" };
        bool cancel = true;
        pane.Expanding += (_, e) => e.Cancel = cancel;
        pane.Expand();
        Assert.False(pane.IsExpanded);
        cancel = false;
        pane.Expand();
        Assert.True(pane.IsExpanded);
        Assert.Equal(color, picker.Color);
        pane.Collapse();
        Assert.False(pane.IsExpanded);
    }

    [AvaloniaFact]
    public void NativeDataGridCanCommitATextCellToTheOriginalObject()
    {
        AwATheme.Install(global::Avalonia.Application.Current!);
        var row = new EditableRow { Name = "Before" };
        var binding = new global::Avalonia.Data.Binding(nameof(EditableRow.Name))
        {
            Mode = global::Avalonia.Data.BindingMode.TwoWay,
        };
        var grid = new DataGrid(new[] { row }, DataGridColumns.Text("Name", binding));
        var owner = new FluentWindow { Width = 480, Height = 360, Content = grid };
        owner.Show();
        try
        {
            grid.SelectedItem = row;
            grid.CurrentColumn = grid.Columns[0];
            global::Avalonia.Controls.TextBox? editor = null;
            grid.PreparingCellForEdit += (_, e) => editor = e.EditingElement as global::Avalonia.Controls.TextBox;
            Assert.True(grid.BeginEdit());
            Assert.NotNull(editor);
            editor.Text = "After";
            Assert.True(grid.CommitEdit());
            Assert.Equal("After", row.Name);
        }
        finally { owner.Close(); }
    }

    sealed class EditableRow
    {
        public string? Name { get; set; }
    }

    sealed record Choice(int Id, string Label);
}
