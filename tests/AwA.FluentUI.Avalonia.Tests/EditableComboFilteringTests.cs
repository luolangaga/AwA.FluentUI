using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia.Automation.Provider;
using Avalonia.Automation.Peers;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Input.TextInput;
using global::Avalonia.Media;
using global::Avalonia.Interactivity;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using NativeComboBox = global::Avalonia.Controls.ComboBox;
using NativeComboBoxItem = global::Avalonia.Controls.ComboBoxItem;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class EditableComboFilteringTests
{
    [AvaloniaFact]
    public void RoutedDraftNarrowsDisabledDuplicateOptionsAndEnterCommitsOriginalIndexOnlyOnce()
    {
        using var fixture = new Fixture();
        var combo = fixture.Combo;
        var editor = fixture.Editor;
        editor.SelectAll();
        fixture.Type("2");
        fixture.AssertDraft("2", [1,3]);
        Assert.True(combo.IsDropDownOpen);
        Assert.True(editor.IsFocused);
        Assert.Equal(0, combo.SelectedIndex);
        Assert.Same(fixture.Source[0], combo.SelectedItem);
        Assert.Equal("10", combo.Text);
        var value = Assert.IsAssignableFrom<IValueProvider>(ControlAutomationPeer.CreatePeerForElement(combo));
        var editorValue = Assert.IsAssignableFrom<IValueProvider>(ControlAutomationPeer.CreatePeerForElement(editor));
        Assert.Equal("10", value.Value);
        Assert.Equal("2", editorValue.Value);
        Assert.Empty(fixture.IndexChanges);
        Assert.Empty(fixture.TextChanges);

        fixture.Key(Key.Down, PhysicalKey.ArrowDown);
        Assert.Equal(3, fixture.HighlightedSourceIndex);
        Assert.Equal(0, combo.SelectedIndex);
        Assert.Empty(fixture.IndexChanges);

        fixture.Key(Key.Enter, PhysicalKey.Enter);
        Assert.False(combo.IsDropDownOpen);
        Assert.Equal(3, combo.SelectedIndex);
        Assert.Same(fixture.Source[3], combo.SelectedItem);
        Assert.Equal("24", combo.Text);
        Assert.Equal("24", editor.Text);
        Assert.Equal("24", value.Value);
        Assert.Equal("24", editorValue.Value);
        Assert.Equal(new[] {3}, fixture.IndexChanges);
        Assert.Equal(new[] {"24"}, fixture.TextChanges);
        Assert.Equal(new[] {"index:3","text:24"}, fixture.Callbacks);
        Assert.True(editor.IsFocused);
        Assert.Equal(2, editor.CaretIndex);
        Assert.Empty(editor.SelectedText ?? "");
    }

    [AvaloniaTheory]
    [InlineData("2", true)]
    [InlineData("20", false)]
    [InlineData("101", false)]
    public void EscapeRollsBackOpenOrClosedDraftWithoutSelectionOrTextCallbacks(string draft, bool open)
    {
        using var fixture = new Fixture();
        fixture.Editor.SelectAll();
        fixture.Type(draft);
        Assert.Equal(draft, fixture.Editor.Text);
        Assert.Equal("10", fixture.Combo.Text);
        Assert.Equal(open, fixture.Combo.IsDropDownOpen);
        Assert.Equal(0, fixture.Combo.SelectedIndex);
        Assert.Empty(fixture.IndexChanges);
        Assert.Empty(fixture.TextChanges);
        fixture.Key(Key.Escape, PhysicalKey.Escape);
        Assert.False(fixture.Combo.IsDropDownOpen);
        Assert.Equal(0, fixture.Combo.SelectedIndex);
        Assert.Same(fixture.Source[0], fixture.Combo.SelectedItem);
        Assert.Equal("10", fixture.Editor.Text);
        Assert.Equal("10", fixture.Editor.SelectedText);
        Assert.Empty(fixture.IndexChanges);
        Assert.Empty(fixture.TextChanges);
        fixture.Key(Key.Up, PhysicalKey.ArrowUp);
        fixture.AssertDraft("10", [0,1,3]);
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void StockEditorAndExplicitCallerPanelRemainUnchangedWithoutAnActiveOptIn(bool filters, bool callerPanel)
    {
        var customPanel = callerPanel ? new FuncTemplate<Panel?>(() => new StackPanel()) : null;
        using var fixture = new Fixture(filters, customPanel);
        if (callerPanel) Assert.Same(customPanel, fixture.Combo.ItemsPanel);
        Assert.False(fixture.HasTransaction);
        fixture.Editor.SelectAll();
        fixture.Type("24");
        Assert.Equal("24", fixture.Combo.Text);
        Assert.Equal(1, fixture.Combo.SelectedIndex); // unchanged native exact-label selection
        Assert.Same(fixture.Source[1], fixture.Combo.SelectedItem);
        Assert.Equal(new[] {1}, fixture.IndexChanges);
        Assert.Equal(new[] {"24"}, fixture.TextChanges);
    }

    [AvaloniaFact]
    public void ReplacingItemsPanelDuringDraftCancelsWithoutClobberingTheCallerPanelOrEmittingCallbacks()
    {
        using var fixture = new Fixture();
        fixture.Editor.SelectAll();
        fixture.Type("2");
        Assert.True(fixture.HasTransaction);
        Assert.True(fixture.Combo.IsDropDownOpen);
        var customPanel = new FuncTemplate<Panel?>(() => new StackPanel());
        fixture.Combo.ItemsPanel = customPanel;
        fixture.Key(Key.Escape, PhysicalKey.Escape);
        Assert.Same(customPanel, fixture.Combo.ItemsPanel);
        Assert.False(fixture.HasTransaction);
        Assert.Equal("10", fixture.Editor.Text);
        Assert.Equal(0, fixture.Combo.SelectedIndex);
        Assert.Empty(fixture.IndexChanges);
        Assert.Empty(fixture.TextChanges);
        fixture.Editor.SelectAll();
        fixture.Type("24");
        Assert.Equal(1, fixture.Combo.SelectedIndex);
        Assert.Equal("24", fixture.Combo.Text);
    }

    [AvaloniaFact]
    public void ACallerTemplateWithRealNamedPartsKeepsItsOwnTextBinding()
    {
        var customTemplate = new FuncControlTemplate<NativeComboBox>((_,scope) =>
        {
            var editor = new NativeTextBox { Name = "PART_EditableTextBox" };
            var popup = new Popup { Name = "PART_Popup" };
            editor.Bind(NativeTextBox.TextProperty, new TemplateBinding(NativeComboBox.TextProperty) { Mode = BindingMode.TwoWay });
            scope.Register(editor.Name,editor);
            scope.Register(popup.Name,popup);
            return new StackPanel { Children = { editor,popup } };
        });
        using var fixture = new Fixture(filters:true,customTemplate:customTemplate);
        Assert.Same(customTemplate,fixture.Combo.Template);
        Assert.False(fixture.HasTransaction);
        fixture.Editor.SelectAll();
        fixture.Type("24");
        Assert.Equal("24",fixture.Combo.Text);
        Assert.Equal(1,fixture.Combo.SelectedIndex);
    }

    [AvaloniaFact]
    public void ADisabledReplacementDuringDraftDoesNotAllowCommittingItsStaleOriginalIndex()
    {
        using var fixture = new Fixture();
        fixture.Editor.SelectAll();
        fixture.Type("2");
        fixture.Key(Key.Down, PhysicalKey.ArrowDown);
        Assert.Equal(3, fixture.HighlightedSourceIndex);
        fixture.Source[3] = new Model(99, "24", false);
        fixture.Key(Key.Enter, PhysicalKey.Enter);
        Assert.Same(fixture.Source[1],fixture.Combo.SelectedItem);
        Assert.Equal(1,fixture.Combo.SelectedIndex);
        Assert.Equal("24",fixture.Editor.Text);
        Assert.Equal(new[] {1},fixture.IndexChanges);
        Assert.Equal(new[] {"24"},fixture.TextChanges);
    }

    [AvaloniaFact]
    public void NativeMouseSelectionCommitsOnlyTheClickedDuplicateAndKeepsAwAVisuals()
    {
        using var fixture = new Fixture();
        fixture.Editor.SelectAll();
        fixture.Type("2");
        var first = Assert.IsType<ComboBoxItem>(fixture.Combo.ContainerFromIndex(1));
        var second = Assert.IsType<ComboBoxItem>(fixture.Combo.ContainerFromIndex(3));
        Assert.True(first.GetVisualDescendants().OfType<Border>().Single(v => v.Name == "PART_AwAEditableHighlight").IsVisible);
        var surface = second.GetVisualAncestors().OfType<Border>().Single(v => v.Name == "PopupBorder");
        Assert.IsType<RectangleGeometry>(surface.Clip);
        fixture.Combo.ReduceMotion = true;
        Assert.Null(surface.Clip);
        fixture.Click(second);
        Assert.False(fixture.Combo.IsDropDownOpen);
        Assert.Same(fixture.Source[3],fixture.Combo.SelectedItem);
        Assert.Equal(new[] {3},fixture.IndexChanges);
        Assert.Equal(new[] {"24"},fixture.TextChanges);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void NativeTabAndOutsideDismissWithoutCommittingSuggestedItems(bool useOutside)
    {
        using var fixture = new Fixture();
        fixture.Editor.SelectAll();
        fixture.Type("2");
        Assert.True(fixture.Combo.IsDropDownOpen);
        if (useOutside) fixture.Click(fixture.Outside);
        else fixture.Key(Key.Tab,PhysicalKey.Tab);
        Assert.False(fixture.Combo.IsDropDownOpen);
        Assert.Equal(0,fixture.Combo.SelectedIndex);
        Assert.Equal("10",fixture.Editor.Text);
        Assert.Empty(fixture.IndexChanges);
        Assert.Empty(fixture.TextChanges);
        if (!useOutside) Assert.True(fixture.Outside.IsFocused);
    }

    [AvaloniaFact]
    public void NativeImePreeditDoesNotOpenOrChangeSelectionBeforeCommittedInput()
    {
        using var fixture = new Fixture();
        fixture.Editor.SelectAll();
        var request = new TextInputMethodClientRequestedEventArgs
        {
            RoutedEvent = InputElement.TextInputMethodClientRequestedEvent
        };
        fixture.Editor.RaiseEvent(request);
        var client = Assert.IsAssignableFrom<TextInputMethodClient>(request.Client);
        Assert.True(client.SupportsPreedit);
        client.SetPreeditText("pinyin", 3);
        fixture.Flush();
        Assert.False(fixture.Combo.IsDropDownOpen);
        Assert.Equal("10",fixture.Editor.Text);
        Assert.Empty(fixture.IndexChanges);
        Assert.Empty(fixture.TextChanges);
        client.SetPreeditText(null);
        fixture.Type("2");
        fixture.AssertDraft("2",[1,3]);
        Assert.Empty(fixture.IndexChanges);
        Assert.Empty(fixture.TextChanges);
    }

    [AvaloniaFact]
    public void BroadFilterUsesBoundedNativeRowsAndScrollsToAnOriginalSourceIndex()
    {
        var source = new ObservableCollection<Model>(Enumerable.Range(0,700).Select(i =>
            new Model(i, i == 0 ? "10" : i % 2 == 0 ? $"target {i}" : $"other {i}",true)));
        using var fixture = new Fixture(source:source);
        int prepared = 0;
        fixture.Combo.ContainerPrepared += (_,_) => prepared++;
        fixture.Editor.SelectAll();
        fixture.Type("target");
        Assert.True(fixture.Combo.IsDropDownOpen);
        Assert.Same(source,fixture.Combo.ItemsSource);
        var first = Assert.IsType<ComboBoxItem>(fixture.Combo.ContainerFromIndex(2));
        var viewer = first.GetVisualAncestors().OfType<ScrollViewer>().Single();
        Assert.Equal(349*first.DesiredSize.Height,viewer.Extent.Height,1);
        Assert.InRange(fixture.Combo.GetRealizedContainers().Count(),2,30);
        Assert.InRange(prepared,2,40);

        fixture.Combo.ScrollIntoView(688);
        fixture.Flush();
        var far = Assert.IsType<ComboBoxItem>(fixture.Combo.ContainerFromIndex(688));
        Assert.Same(source[688],far.Content);
        Assert.Equal(688,fixture.Combo.IndexFromContainer(far));
        Assert.True(viewer.Offset.Y>10000);
        var peer = ControlAutomationPeer.CreatePeerForElement(far);
        Assert.IsAssignableFrom<ISelectionItemProvider>(peer);
        Assert.InRange(fixture.Combo.GetRealizedContainers().Count(),2,30);
        Assert.InRange(prepared,2,70);
        Assert.Empty(fixture.IndexChanges);
    }

    [AvaloniaFact]
    public void RealNativeSelectionProviderCommitsTheFilteredDuplicateIdentity()
    {
        using var fixture = new Fixture();
        fixture.Editor.SelectAll();
        fixture.Type("2");
        var second = Assert.IsType<ComboBoxItem>(fixture.Combo.ContainerFromIndex(3));
        var provider = Assert.IsAssignableFrom<ISelectionItemProvider>(ControlAutomationPeer.CreatePeerForElement(second));
        provider.Select();
        fixture.Flush();
        Assert.Same(fixture.Source[3],fixture.Combo.SelectedItem);
        Assert.Equal(3,fixture.Combo.SelectedIndex);
        Assert.Equal("24",fixture.Editor.Text);
        Assert.Equal(new[] {3},fixture.IndexChanges);
        Assert.Equal(new[] {"24"},fixture.TextChanges);
    }

    [AvaloniaFact]
    public void TypingTheAlreadyCommittedLabelClearsAStaleFilteredQueryWithoutCallbacks()
    {
        using var fixture = new Fixture();
        fixture.Editor.SelectAll();
        fixture.Type("2");
        fixture.AssertDraft("2", [1,3]);
        Assert.True(fixture.Combo.IsDropDownOpen);
        fixture.Editor.SelectAll();
        fixture.Type("10");
        Assert.Equal("10",fixture.Editor.Text);
        Assert.Equal(0,fixture.Combo.SelectedIndex);
        Assert.False(fixture.Combo.IsDropDownOpen);
        Assert.Empty(fixture.Callbacks);
        fixture.Key(Key.Up, PhysicalKey.ArrowUp);
        fixture.AssertDraft("10", [0,1,3]);
        Assert.Empty(fixture.Callbacks);
    }

    private sealed class Fixture : IDisposable
    {
        public ObservableCollection<Model> Source {get;} = [new(0,"10",true),new(1,"24",true),new(2,"20",false),new(3,"24",true),new(4,"24",false)];
        public ComboBox Combo {get;}
        public NativeTextBox Editor {get;}
        public List<int> IndexChanges {get;} = [];
        public List<string> Callbacks {get;} = [];
        public List<string?> TextChanges {get;} = [];
        private Window Window {get;}
        public global::Avalonia.Controls.Button Outside { get; } = new() { Content="Outside", Width=90, Height=35 };
        public bool HasTransaction => Combo.ItemsPanel != ItemsControl.ItemsPanelProperty.GetDefaultValue(Combo) && Combo.GetRealizedContainers().Any(c => c.GetVisualParent() is VirtualizingPanel and not VirtualizingStackPanel);
        public int HighlightedSourceIndex => Combo.GetRealizedContainers().OfType<ComboBoxItem>()
            .Where(x => x.GetVisualDescendants().OfType<Border>().Any(v => v.Name == "PART_AwAEditableHighlight" && v.IsVisible))
            .Select(Combo.IndexFromContainer).DefaultIfEmpty(-1).Single();

        public Fixture(bool filters = true, FuncTemplate<Panel?>? customPanel = null, IControlTemplate? customTemplate = null, ObservableCollection<Model>? source = null)
        {
            AwATheme.Install(Application.Current!);
            if (source is not null) Source = source;
            Combo = new ComboBox { ItemsSource = Source, IsEditable = true, Width = 220, SelectedIndex = 0 };
            if (filters)
            {
                Combo.IsItemEnabled = x => x is Model { Enabled: true };
                Combo.ItemFilter = (x,q) => x is Model m && m.Caption.StartsWith(q, StringComparison.Ordinal);
            }
            if (customPanel != null) Combo.ItemsPanel = customPanel;
            if (customTemplate != null) Combo.Template = customTemplate;
            var canvas = new Canvas { Children = {Combo,Outside} };
            Canvas.SetLeft(Combo, 20);
            Canvas.SetTop(Combo, 350);
            Canvas.SetLeft(Outside, 330);
            Canvas.SetTop(Outside, 250);
            Window = new Window { Width = 450, Height = 500, Content = canvas };
            Window.Show();
            Flush();
            Editor = Combo.GetVisualDescendants().OfType<NativeTextBox>().Single(p => p.Name == "PART_EditableTextBox");
            Assert.True(Editor.Focus());
            Assert.Equal("10", Editor.Text);
            Combo.PropertyChanged += (_,e) =>
            {
                if (e.Property == NativeComboBox.SelectedIndexProperty) { IndexChanges.Add(e.GetNewValue<int>()); Callbacks.Add($"index:{e.GetNewValue<int>()}"); }
                if (e.Property == NativeComboBox.TextProperty) { TextChanges.Add(e.GetNewValue<string?>()); Callbacks.Add($"text:{e.GetNewValue<string?>()}"); }
            };
        }

        public void Key(Key key, PhysicalKey physical)
        {
            Window.KeyPress(key, RawInputModifiers.None, physical, null);
            Flush();
        }

        public void Type(string text)
        {
            Window.KeyTextInput(text);
            Flush();
        }

        public void AssertDraft(string expected, int[] rows)
        {
            Assert.Equal(expected, Editor.Text);
            Assert.Equal(rows, Combo.GetRealizedContainers().Select(Combo.IndexFromContainer).Order().ToArray());
        }

        public void Click(Control control)
        {
            var point = control.TranslatePoint(new Point(control.Bounds.Width / 2,control.Bounds.Height / 2),Window)!.Value;
            Window.MouseDown(point,MouseButton.Left);
            Window.MouseUp(point,MouseButton.Left);
            Flush();
        }

        public void Flush()
        {
            for (int i=0;i<6;i++) { Window.UpdateLayout(); Dispatcher.UIThread.RunJobs(); }
        }
        public void Dispose() => Window.Close();
    }

    private sealed record Model(int Id,string Caption,bool Enabled)
    {
        public override string ToString() => Caption;
    }

}
