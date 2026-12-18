using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeTextBox = global::Avalonia.Controls.TextBox;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ComboPaletteInheritanceTests
{
    [AvaloniaFact]
    public void DarkDefaultsFollowCapturedAwAPaletteAndRespectLiveAncestorOverrides()
    {
        AwATheme.Install(Application.Current!);
        var combo = new ComboBox(new[] { "Blue", "Green", "Red", "Yellow" }) { Width = 200, SelectedIndex = 1, ReduceMotion = true };
        var window = new Window { Width = 440, Height = 410, Content = combo, RequestedThemeVariant = ThemeVariant.Dark };
        window.Show();
        try
        {
            Flush(window);
            combo.IsDropDownOpen = true;
            Flush(window);

            var surface = FindSurface(combo);
            var option = Assert.IsType<ComboBoxItem>(combo.ContainerFromIndex(1));
            var pill = Descendant<Border>(option, "PART_SelectionPill");
            var plate = Descendant<ContentPresenter>(option, "PART_ContentPresenter");
            Assert.Equal(Color.Parse("#FF2E2E2E"), ColorOf(surface.Background));
            Assert.Equal(Color.Parse("#FF3A3A3A"), ColorOf(plate.Background));
            Assert.Equal(Color.Parse("#FF4CC2FF"), ColorOf(pill.Background));

            window.Resources[ComboBox.PopupBackgroundResourceKey] = Brushes.DarkSlateBlue;
            window.Resources[ComboBox.SelectedItemBackgroundResourceKey] = Brushes.MidnightBlue;
            window.Resources[ComboBox.SelectionIndicatorResourceKey] = Brushes.Gold;
            Flush(window);
            Assert.Equal(Colors.DarkSlateBlue, ColorOf(surface.Background));
            Assert.Equal(Colors.MidnightBlue, ColorOf(plate.Background));
            Assert.Equal(Colors.Gold, ColorOf(pill.Background));
            Assert.True(combo.IsDropDownOpen);
            Assert.Equal(1, combo.SelectedIndex);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ScopedHighContrastAndEditableSelectionTokensKeepReadableNativeBrushes()
    {
        AwATheme.Install(Application.Current!);
        var combo = new ComboBox(new[] { "8", "9", "10" })
        {
            Width = 200, IsEditable = true, SelectedIndex = 2, ReduceMotion = true,
        };
        var window = new Window
        {
            Width = 440, Height = 410, Content = combo,
            RequestedThemeVariant = new ThemeVariant("HighContrast", ThemeVariant.Dark),
        };
        window.Show();
        try
        {
            Flush(window);
            combo.IsDropDownOpen = true;
            Flush(window);
            var surface = FindSurface(combo);
            var editor = Descendant<NativeTextBox>(combo, "PART_EditableTextBox");
            // Headless native platform has no high-contrast palette by default;
            // the explicit host variant still chooses readable contrast roles.
            Assert.Equal(Colors.Black, ColorOf(surface.Background));
            Assert.Equal(Colors.White, ColorOf(surface.BorderBrush));
            Assert.Equal(Colors.Black, ColorOf(editor.SelectionForegroundBrush));
            Assert.NotEqual(ColorOf(editor.SelectionForegroundBrush), ColorOf(editor.SelectionBrush));

            window.Resources[ComboBox.EditableSelectionBackgroundResourceKey] = Color.Parse("#FFDDB707");
            window.Resources[ComboBox.EditableSelectionForegroundResourceKey] = Brushes.DarkGreen;
            Flush(window);
            Assert.Equal(Color.Parse("#FFDDB707"), ColorOf(editor.SelectionBrush));
            Assert.Equal(Colors.DarkGreen, ColorOf(editor.SelectionForegroundBrush));
            Assert.Equal("10", editor.Text);
        }
        finally { window.Close(); }
    }

    private static T Descendant<T>(Control owner, string name) where T : Control =>
        Assert.Single(owner.GetVisualDescendants().OfType<T>(), item => item.Name == name);

    private static Border FindSurface(ComboBox combo) => Assert.IsType<Border>(Descendant<Popup>(combo, "PART_Popup").Child);
    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static void Flush(Window window)
    {
        for (int i = 0; i < 3; i++)
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
        }
    }
}

