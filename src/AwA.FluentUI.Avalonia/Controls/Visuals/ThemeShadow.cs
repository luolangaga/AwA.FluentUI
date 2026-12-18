using System;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;
using global::Avalonia.Media;
using global::Avalonia.Styling;
using NativeBorder = global::Avalonia.Controls.Border;

namespace AwA.FluentUI.Avalonia;

/// <summary>A native content host with the original AwA elevation, surface, and soft drop shadow.</summary>
public sealed class ThemeShadow : ContentControl
{
    public static readonly StyledProperty<double> ElevationProperty =
        AvaloniaProperty.Register<ThemeShadow, double>(nameof(Elevation), 16, validate: double.IsFinite);

    private static readonly IBrush LightSurface = new SolidColorBrush(Color.FromRgb(255, 255, 255));
    private static readonly IBrush DarkSurface = new SolidColorBrush(Color.FromRgb(43, 43, 43));
    private static readonly Color ShadowColor = Color.FromArgb(41, 0, 0, 0);
    private NativeBorder? _surface;

    static ThemeShadow()
    {
        // TemplatedControl clips by default, which would discard the outer shadow entirely.
        ClipToBoundsProperty.OverrideDefaultValue<ThemeShadow>(false);
        PaddingProperty.OverrideDefaultValue<ThemeShadow>(new Thickness(24));
        CornerRadiusProperty.OverrideDefaultValue<ThemeShadow>(new CornerRadius(8));
        TemplateProperty.OverrideDefaultValue<ThemeShadow>(new FuncControlTemplate<ThemeShadow>((_, scope) =>
        {
            var presenter = new ContentPresenter { Name = "PART_ContentPresenter" };
            presenter.Bind(ContentPresenter.ContentProperty, new TemplateBinding { Property = ContentProperty });
            presenter.Bind(ContentPresenter.ContentTemplateProperty, new TemplateBinding { Property = ContentTemplateProperty });
            presenter.Bind(ContentPresenter.PaddingProperty, new TemplateBinding { Property = PaddingProperty });
            presenter.Bind(ContentPresenter.HorizontalContentAlignmentProperty, new TemplateBinding { Property = HorizontalContentAlignmentProperty });
            presenter.Bind(ContentPresenter.VerticalContentAlignmentProperty, new TemplateBinding { Property = VerticalContentAlignmentProperty });
            var surface = new NativeBorder { Name = "PART_ShadowSurface", Child = presenter };
            surface.Bind(NativeBorder.CornerRadiusProperty, new TemplateBinding { Property = CornerRadiusProperty });
            surface.Bind(NativeBorder.BorderBrushProperty, new TemplateBinding { Property = BorderBrushProperty });
            surface.Bind(NativeBorder.BorderThicknessProperty, new TemplateBinding { Property = BorderThicknessProperty });
            scope.Register(presenter.Name, presenter);
            scope.Register(surface.Name, surface);
            return surface;
        }));
    }

    public ThemeShadow()
    {
        ActualThemeVariantChanged += (_, _) => UpdateSurface();
        ResourcesChanged += (_, _) => UpdateSurface();
    }

    public ThemeShadow(object? content) : this() => Content = content;

    /// <summary>Shadow elevation in DIP. Rendering is limited to 0–128, like the source control.</summary>
    public double Elevation { get => GetValue(ElevationProperty); set => SetValue(ElevationProperty, value); }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _surface = e.NameScope.Find("PART_ShadowSurface") as NativeBorder;
        UpdateSurface();
        UpdateShadow();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ElevationProperty)
            UpdateShadow();
        else if (change.Property == BackgroundProperty)
            UpdateSurface();
    }

    private void UpdateShadow()
    {
        if (_surface is not { } surface) return;
        var elevation = Math.Clamp(Elevation, 0, 128);
        surface.BoxShadow = elevation > 0
            ? new BoxShadows(new BoxShadow { OffsetY = elevation / 2, Blur = elevation, Color = ShadowColor })
            : default;
    }

    private void UpdateSurface()
    {
        if (_surface is not { } surface) return;
        var theme = ActualThemeVariant;
        var dark = theme == ThemeVariant.Dark || theme?.InheritVariant == ThemeVariant.Dark;
        var fallback = this.TryFindResource("SolidBackgroundFillColorSecondaryBrush", theme, out var value) && value is IBrush brush
            ? brush : dark ? DarkSurface : LightSurface;
        surface.Background = Background ?? fallback;
    }
}
