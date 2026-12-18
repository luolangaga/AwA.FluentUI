using Avalonia;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Themes.Fluent;

namespace AwA.FluentUI.Avalonia;

/// <summary>Installs the default Avalonia Fluent control templates, plus this library's overrides.</summary>
public static class AwATheme
{
    /// <summary>Install into a new Avalonia Application before creating windows. Safe to call twice.</summary>
    public static void Install(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);
        if (!application.Styles.OfType<FluentTheme>().Any())
            application.Styles.Add(new FluentTheme());

        AddStyle(application, "avares://Avalonia.Controls.DataGrid/Themes/Fluent.xaml");
        AddStyle(application, "avares://Avalonia.Controls.ColorPicker/Themes/Fluent/Fluent.xaml");
        AddStyle(application, "avares://AwA.FluentUI.Avalonia/AwAOverrides.axaml");
    }

    private static void AddStyle(Application application, string path)
    {
        var source = new Uri(path);
        if (!application.Styles.OfType<StyleInclude>().Any(include => include.Source == source))
            application.Styles.Add(new StyleInclude(source) { Source = source });
    }
}
