using global::Avalonia;
using global::Avalonia.Interactivity;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Layout;
using NativeButton = global::Avalonia.Controls.Button;

namespace AwA.FluentUI.Avalonia;

/// <summary>A retained Avalonia button with native commands, input and an optional accent appearance.</summary>
public sealed class Button : NativeButton
{
    public static readonly StyledProperty<bool> IsAccentProperty =
        AvaloniaProperty.Register<Button, bool>(nameof(IsAccent));

    public static readonly StyledProperty<bool> IsSubtleProperty =
        AvaloniaProperty.Register<Button, bool>(nameof(IsSubtle));
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<Button, bool>(nameof(ReduceMotion));

    private AwAButtonTheme.ButtonPlate? _plate;

    static Button()
    {
        TemplateProperty.OverrideDefaultValue<Button>(AwAButtonTheme.Template);
        MinHeightProperty.OverrideDefaultValue<Button>(32);
        FontSizeProperty.OverrideDefaultValue<Button>(14);
        HorizontalContentAlignmentProperty.OverrideDefaultValue<Button>(HorizontalAlignment.Center);
        VerticalContentAlignmentProperty.OverrideDefaultValue<Button>(VerticalAlignment.Center);
        PaddingProperty.OverrideDefaultValue<Button>(new Thickness(11, 5.5));
        BorderThicknessProperty.OverrideDefaultValue<Button>(new Thickness(1));
        CornerRadiusProperty.OverrideDefaultValue<Button>(new CornerRadius(4));
    }

    public Button()
    {
        Classes.Add("aw-fluent-button");
        SetValue(FocusAdornerProperty, AwAButtonTheme.FocusTemplate, BindingPriority.Style);
        ActualThemeVariantChanged += (_, _) => _plate?.Refresh();
        ResourcesChanged += (_, _) => _plate?.Refresh();
    }

    public Button(object? content, EventHandler<RoutedEventArgs>? onClick = null) : this()
    {
        Content = content;
        if (onClick is not null)
            Click += onClick;
    }

    public bool IsSubtle { get => GetValue(IsSubtleProperty); set => SetValue(IsSubtleProperty, value); }

    /// <summary>Disables the AwA fill transition, without changing input or state colors.</summary>
    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _plate = e.NameScope.Find("PART_AwAButtonPlate") as AwAButtonTheme.ButtonPlate;
        _plate?.Refresh();
    }

    /// <summary>Uses the AwA accent palette.</summary>
    public bool IsAccent
    {
        get => GetValue(IsAccentProperty);
        set => SetValue(IsAccentProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsAccentProperty)
            Classes.Set("accent", change.GetNewValue<bool>());
        if (change.Property == IsAccentProperty || change.Property == IsSubtleProperty ||
            change.Property == ReduceMotionProperty || AwAButtonTheme.AffectsChrome(change.Property))
            _plate?.Refresh();
    }
}
