using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ComboAppearanceTests
{
    [AvaloniaFact]
    public void AwAComboBoxUsesScopedChevronAndSelectedPillWithoutReplacingTheModels()
    {
        AwATheme.Install(Application.Current!);
        var colors = new[] { "Blue", "Green", "Red", "Yellow" };
        var combo = new ComboBox(colors) { Width = 200, SelectedIndex = 1 };
        var window = new Window { Width = 450, Height = 380, Content = combo };
        window.Show();
        try
        {
            Flush(window);
            var glyph = Assert.Single(combo.GetVisualDescendants().OfType<PathIcon>(), icon => icon.Name == "DropDownGlyph");
            Assert.Equal(12, glyph.Width);
            Assert.Equal(12, glyph.Height);
            Assert.Equal(14, glyph.Margin.Right);
            combo.IsDropDownOpen = true;
            Flush(window);
            var option = Assert.IsType<ComboBoxItem>(combo.ContainerFromIndex(1));
            var other = Assert.IsType<ComboBoxItem>(combo.ContainerFromIndex(2));
            Assert.True(option.IsSelected);
            Assert.False(other.IsSelected);
            var pill = Assert.Single(option.GetVisualDescendants().OfType<Border>(), x => x.Name == "PART_SelectionPill");
            Assert.True(pill.IsVisible);
            Assert.Equal(new Size(3, 16), pill.Bounds.Size);
            Assert.Equal(33, option.Bounds.Height, 0.5);
            Assert.Equal(37, other.Bounds.Y - option.Bounds.Y, 0.5);
            Assert.Same(colors[1], combo.SelectedItem);
            combo.IsDropDownOpen = false;
        }
        finally { window.Close(); }
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }
}