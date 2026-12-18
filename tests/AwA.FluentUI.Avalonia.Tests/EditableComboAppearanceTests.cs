using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Media;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class EditableComboAppearanceTests
{
    private static readonly string[] FontSizes =
        ["8", "9", "10", "11", "12", "14", "16", "18", "20", "24", "28", "36", "48", "72"];

    [AvaloniaFact]
    public void FontSizeUsesInsetAbovePlacementAndIndependentHighlightNearTheBottom()
    {
        AwATheme.Install(Application.Current!);
        var combo = MakeFontCombo();
        var (window, canvas) = ShowCombo(combo, 610);
        try
        {
            Flush(window);
            var editor = FindEditor(combo);
            Assert.Equal("10", editor.Text);
            combo.IsDropDownOpen = true;
            Flush(window);

            var popup = FindPopup(combo);
            Assert.Equal(PlacementMode.TopEdgeAlignedLeft, popup.Placement);
            Assert.Equal(198, popup.Width, 0.1);
            Assert.Equal(1, popup.HorizontalOffset, 0.1);
            Assert.Equal(0, popup.VerticalOffset, 0.1);
            Assert.True(popup.MaxHeight >= 526);
            var first = Assert.IsType<ComboBoxItem>(combo.ContainerFromIndex(0));
            var selected = Assert.IsType<ComboBoxItem>(combo.ContainerFromIndex(2));
            Assert.True(FindBorder(first, "PART_AwAEditableHighlight").IsVisible);
            Assert.False(first.IsSelected);
            Assert.True(selected.IsSelected);
            Assert.True(FindBorder(selected, "PART_SelectionPill").IsVisible);
            Assert.Equal(33, first.Bounds.Height, 0.5);
            Assert.Equal(74, selected.Bounds.Y - first.Bounds.Y, 0.5);

            combo.IsDropDownOpen = false;
            Canvas.SetTop(combo, 18);
            Flush(window);
            combo.IsDropDownOpen = true;
            Flush(window);
            Assert.Equal(PlacementMode.BottomEdgeAlignedLeft, popup.Placement);
            Assert.Same(combo, Assert.Single(canvas.Children));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void EditableKeyboardHighlightsWithoutCommittingAndKeepsNativeTextSelection()
    {
        AwATheme.Install(Application.Current!);
        var combo = MakeFontCombo();
        var (window, _) = ShowCombo(combo, 35);
        try
        {
            Flush(window);
            var editor = FindEditor(combo);
            Assert.True(editor.Focus());
            Flush(window);
            editor.SelectionStart = 0;
            editor.SelectionEnd = 1;
            Assert.True(FindBorder(combo, "PART_AwAEditableUnderline").IsVisible);
            Assert.Equal(Color.Parse("#FF0078D4"), Assert.IsAssignableFrom<ISolidColorBrush>(editor.SelectionBrush).Color);

            SendKey(editor, Key.Down);
            Flush(window);
            Assert.True(combo.IsDropDownOpen);
            Assert.Equal(2, combo.SelectedIndex);
            Assert.Equal("1", editor.SelectedText);
            SendKey(editor, Key.Down);
            Flush(window);
            Assert.Equal(2, combo.SelectedIndex);
            Assert.True(FindBorder(Assert.IsType<ComboBoxItem>(combo.ContainerFromIndex(1)),
                "PART_AwAEditableHighlight").IsVisible);
            SendKey(editor, Key.Escape);
            Flush(window);
            Assert.False(combo.IsDropDownOpen);
            Assert.Equal("10", editor.Text);
            Assert.Equal("1", editor.SelectedText);

            SendKey(editor, Key.Down);
            Flush(window);
            SendKey(editor, Key.Down);
            Flush(window);
            SendKey(editor, Key.Enter);
            Flush(window);
            Assert.False(combo.IsDropDownOpen);
            Assert.Equal(1, combo.SelectedIndex);
            Assert.Equal("9", editor.Text);
            Assert.Equal(1, editor.CaretIndex);
            Assert.Equal(string.Empty, editor.SelectedText);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(Key.Up, PhysicalKey.ArrowUp, RawInputModifiers.None, true)]
    [InlineData(Key.Down, PhysicalKey.ArrowDown, RawInputModifiers.None, true)]
    [InlineData(Key.PageUp, PhysicalKey.PageUp, RawInputModifiers.None, false)]
    [InlineData(Key.PageDown, PhysicalKey.PageDown, RawInputModifiers.None, true)]
    [InlineData(Key.Up, PhysicalKey.ArrowUp, RawInputModifiers.Control, false)]
    public void ClosedFontSizeKeyboardOpensAboveWithoutCommitting(
        Key key, PhysicalKey physicalKey, RawInputModifiers modifiers, bool shouldOpen)
    {
        AwATheme.Install(Application.Current!);
        var combo = MakeFontCombo();
        var (window, _) = ShowCombo(combo, 610);
        try
        {
            Flush(window);
            var editor = FindEditor(combo);
            Assert.True(editor.Focus());
            Flush(window);
            editor.SelectionStart = 0;
            editor.SelectionEnd = 1;
            int selections = 0;
            combo.SelectionChanged += (_, _) => selections++;
            Assert.False(combo.IsDropDownOpen);

            window.KeyPress(key, modifiers, physicalKey, null);
            Flush(window);

            Assert.Equal(shouldOpen, combo.IsDropDownOpen);
            Assert.True(editor.IsFocused);
            // Modified arrows may use the native editor/base route; the popup must remain closed.
            if (modifiers != RawInputModifiers.None) return;
            Assert.Equal(2, combo.SelectedIndex);
            Assert.Equal("10", editor.Text);
            Assert.Equal(0, selections);
            if (shouldOpen)
            {
                Assert.Equal("1", editor.SelectedText);
                Assert.Equal(14, combo.ItemCount);
                Assert.Equal(PlacementMode.TopEdgeAlignedLeft, FindPopup(combo).Placement);
                Assert.True(Assert.IsType<ComboBoxItem>(combo.ContainerFromIndex(2)).IsSelected);
                SendKey(editor, Key.Escape);
                Flush(window);
                Assert.False(combo.IsDropDownOpen);
                Assert.Equal("10", editor.Text);
                Assert.Equal("1", editor.SelectedText);
                Assert.Equal(0, selections);
            }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EditableRevealAnchorsAtOpenerAndReleasesTheClipOnCloseOrReducedMotion()
    {
        AwATheme.Install(Application.Current!);
        var combo = MakeFontCombo();
        var (window, _) = ShowCombo(combo, 610);
        try
        {
            Flush(window);
            combo.IsDropDownOpen = true;
            Flush(window);
            var selected = Assert.IsType<ComboBoxItem>(combo.ContainerFromIndex(2));
            var surface = Assert.Single(selected.GetVisualAncestors().OfType<Border>(), border => border.Name == "PopupBorder");
            var above = Assert.IsType<RectangleGeometry>(surface.Clip).Rect;
            // Layout may have advanced the real render clock; enforce the anchored partial range.
            Assert.InRange(above.Top / surface.Bounds.Height, .001, .3551);
            Assert.Equal(surface.Bounds.Height, above.Bottom, 2);

            combo.IsDropDownOpen = false;
            Assert.Null(surface.Clip);
            Canvas.SetTop(combo, 20);
            Flush(window);
            combo.IsDropDownOpen = true;
            Flush(window);
            var below = Assert.IsType<RectangleGeometry>(surface.Clip).Rect;
            Assert.Equal(0, below.Top);
            Assert.InRange(below.Height / surface.Bounds.Height, .6449, .999);

            combo.ReduceMotion = true;
            Assert.Null(surface.Clip);
            Assert.True(combo.IsDropDownOpen);
            combo.IsDropDownOpen = false;
            combo.IsDropDownOpen = true;
            Flush(window);
            Assert.Null(surface.Clip);
            Assert.Equal(2, combo.SelectedIndex);
        }
        finally { window.Close(); }
    }

    private static ComboBox MakeFontCombo() => new(FontSizes) { IsEditable = true, Width = 200, SelectedIndex = 2 };

    private static (Window Window, Canvas Canvas) ShowCombo(ComboBox combo, double top)
    {
        var canvas = new Canvas { Children = { combo } };
        Canvas.SetLeft(combo, 30);
        Canvas.SetTop(combo, top);
        var window = new Window { Width = 450, Height = 740, Content = canvas };
        window.Show();
        return (window, canvas);
    }

    private static NativeTextBox FindEditor(ComboBox combo) => Assert.Single(
        combo.GetVisualDescendants().OfType<NativeTextBox>(), p => p.Name == "PART_EditableTextBox");

    private static Popup FindPopup(ComboBox combo) => Assert.Single(
        combo.GetVisualDescendants().OfType<Popup>(), p => p.Name == "PART_Popup");

    private static Border FindBorder(Control control, string name) => Assert.Single(
        control.GetVisualDescendants().OfType<Border>(), p => p.Name == name);

    private static void SendKey(NativeTextBox editor, Key key) =>
        editor.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key });

    private static void Flush(Window window)
    {
        for (int i = 0; i < 3; i++)
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }
    }
}

