using global::Avalonia;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using NativeRepeatButton = global::Avalonia.Controls.RepeatButton;

namespace AwA.FluentUI.Avalonia;

/// <summary>A retained button that repeats its native click and command while held.</summary>
public sealed class RepeatButton : NativeRepeatButton
{
    public static readonly StyledProperty<bool> IsAccentProperty = Button.IsAccentProperty.AddOwner<RepeatButton>();
    public static readonly StyledProperty<bool> ReduceMotionProperty = Button.ReduceMotionProperty.AddOwner<RepeatButton>();

    private AwAButtonTheme.ButtonPlate? _plate;

    static RepeatButton()
    {
        TemplateProperty.OverrideDefaultValue<RepeatButton>(AwAButtonTheme.Template);
        MinHeightProperty.OverrideDefaultValue<RepeatButton>(32);
        FontSizeProperty.OverrideDefaultValue<RepeatButton>(14);
        HorizontalContentAlignmentProperty.OverrideDefaultValue<RepeatButton>(HorizontalAlignment.Center);
        VerticalContentAlignmentProperty.OverrideDefaultValue<RepeatButton>(VerticalAlignment.Center);
        PaddingProperty.OverrideDefaultValue<RepeatButton>(new Thickness(11, 5.5));
        BorderThicknessProperty.OverrideDefaultValue<RepeatButton>(new Thickness(1));
        CornerRadiusProperty.OverrideDefaultValue<RepeatButton>(new CornerRadius(4));
        DelayProperty.OverrideMetadata<RepeatButton>(new StyledPropertyMetadata<int>(
            defaultValue: 250, coerce: (_, value) => Math.Max(0, value)));
        IntervalProperty.OverrideMetadata<RepeatButton>(new StyledPropertyMetadata<int>(
            defaultValue: 250, coerce: (_, value) => Math.Max(1, value)));
    }

    public RepeatButton()
    {
        Classes.Add("aw-fluent-repeat-button");
        SetValue(FocusAdornerProperty, AwAButtonTheme.FocusTemplate, BindingPriority.Style);
        ActualThemeVariantChanged += (_, _) => _plate?.Refresh();
        ResourcesChanged += (_, _) => _plate?.Refresh();
    }

    public RepeatButton(object? content, EventHandler<RoutedEventArgs>? onClick = null) : this()
    {
        Content = content;
        if (onClick is not null)
            Click += onClick;
    }

    /// <summary>Uses the shared AwA accent palette.</summary>
    public bool IsAccent { get => GetValue(IsAccentProperty); set => SetValue(IsAccentProperty, value); }

    /// <summary>Disables the fill transition without disabling native click repetition.</summary>
    public bool ReduceMotion { get => GetValue(ReduceMotionProperty); set => SetValue(ReduceMotionProperty, value); }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _plate = e.NameScope.Find("PART_AwAButtonPlate") as AwAButtonTheme.ButtonPlate;
        _plate?.Refresh();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsAccentProperty)
            Classes.Set("accent", change.GetNewValue<bool>());
        if (change.Property == IsAccentProperty || change.Property == ReduceMotionProperty ||
            AwAButtonTheme.AffectsChrome(change.Property))
            _plate?.Refresh();
    }
}
