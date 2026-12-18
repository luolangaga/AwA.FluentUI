using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class DarkComboTypographyTests
{
    [AvaloniaFact]
    public void GeneratedDarkLabelsUseGrayTextAndHalfDipBaselineWithoutMovingTheRowOrPill()
    {
        AwATheme.Install(Application.Current!);
        var combo = CreateCombo();
        var window = Show(combo, ThemeVariant.Dark);
        try
        {
            combo.IsDropDownOpen = true;
            Flush(window);
            for (int index = 0; index < 4; index++)
            {
                var row = Option(combo, index);
                var label = Label(row);
                var offset = Assert.IsType<TranslateTransform>(label.RenderTransform);
                Assert.Equal(0, offset.X);
                Assert.Equal(.5, offset.Y);
                Assert.Equal(TextRenderingMode.Antialias, TextOptions.GetTextRenderingMode(label));
                Assert.Equal(33, row.Bounds.Height, .01);
            }

            var selected = Option(combo, 1);
            var pill = Assert.Single(selected.GetVisualDescendants().OfType<Border>(), x => x.Name == "PART_SelectionPill");
            Assert.Equal(new Size(3, 16), pill.Bounds.Size);
            Assert.Null(pill.RenderTransform);
            Assert.Equal(Color.FromRgb(76, 194, 255), Assert.IsAssignableFrom<ISolidColorBrush>(pill.Background).Color);

            combo.IsDropDownOpen = false;
            window.RequestedThemeVariant = ThemeVariant.Light;
            combo.IsDropDownOpen = true;
            Flush(window);
            CheckUnchanged(Label(Option(combo, 1)));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EditableAndCallerTemplatedLabelsAreNotAdjusted()
    {
        AwATheme.Install(Application.Current!);
        var editable = CreateCombo();
        editable.IsEditable = true;
        var templateCombo = CreateCombo();
        templateCombo.ItemTemplate = new FuncDataTemplate<string>((value, _) =>
            new TextBlock { Text = value, RenderTransform = new TranslateTransform(0, 2) });
        var stack = new StackPanel { Children = { editable, templateCombo } };
        var window = Show(stack, ThemeVariant.Dark);
        try
        {
            editable.IsDropDownOpen = true;
            Flush(window);
            CheckUnchanged(Label(Option(editable, 1)));
            editable.IsDropDownOpen = false;
            templateCombo.IsDropDownOpen = true;
            Flush(window);
            var custom = Label(Option(templateCombo, 1));
            Assert.Equal(2, Assert.IsType<TranslateTransform>(custom.RenderTransform).Y);
            Assert.Equal(TextRenderingMode.Unspecified, TextOptions.GetTextRenderingMode(custom));
        }
        finally { window.Close(); }
    }

    private static ComboBox CreateCombo() => new()
    {
        ItemsSource = new[] { "Blue", "Green", "Red", "Yellow" },
        Width = 200, ReduceMotion = true, SelectedIndex = 1,
    };

    private static Window Show(Control control, ThemeVariant variant)
    {
        var window = new Window { Width = 420, Height = 400, Content = control, RequestedThemeVariant = variant };
        window.Show();
        Flush(window);
        return window;
    }

    private static ComboBoxItem Option(ComboBox combo, int index) =>
        Assert.IsType<ComboBoxItem>(combo.ContainerFromIndex(index));

    private static TextBlock Label(ComboBoxItem row)
    {
        var presenter = Assert.Single(row.GetVisualDescendants().OfType<ContentPresenter>(), x => x.Name == "PART_ContentPresenter");
        return Assert.IsAssignableFrom<TextBlock>(presenter.Child);
    }

    private static void CheckUnchanged(TextBlock label)
    {
        Assert.Null(label.RenderTransform);
        Assert.Equal(TextRenderingMode.Unspecified, TextOptions.GetTextRenderingMode(label));
    }

    private static void Flush(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
