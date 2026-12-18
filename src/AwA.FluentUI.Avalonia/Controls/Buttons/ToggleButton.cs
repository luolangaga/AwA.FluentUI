using global::Avalonia;
using global::Avalonia.Interactivity;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Data;
using global::Avalonia.Layout;
using NativeToggleButton = global::Avalonia.Controls.Primitives.ToggleButton;

namespace AwA.FluentUI.Avalonia;

/// <summary>A retained toggle button with native two-way nullable selection and keyboard input.</summary>
public sealed class ToggleButton : NativeToggleButton
{
    public static readonly RoutedEvent<RoutedEventArgs> CheckedEvent =
        RoutedEvent.Register<ToggleButton, RoutedEventArgs>(nameof(Checked), RoutingStrategies.Bubble);
    public static readonly RoutedEvent<RoutedEventArgs> UncheckedEvent =
        RoutedEvent.Register<ToggleButton, RoutedEventArgs>(nameof(Unchecked), RoutingStrategies.Bubble);
    public static readonly RoutedEvent<RoutedEventArgs> IndeterminateEvent =
        RoutedEvent.Register<ToggleButton, RoutedEventArgs>(nameof(Indeterminate), RoutingStrategies.Bubble);

    public static readonly StyledProperty<bool> ReduceMotionProperty =
        Button.ReduceMotionProperty.AddOwner<ToggleButton>();

    private AwAButtonTheme.ButtonPlate? _plate;

    static ToggleButton()
    {
        TemplateProperty.OverrideDefaultValue<ToggleButton>(AwAButtonTheme.Template);
        MinHeightProperty.OverrideDefaultValue<ToggleButton>(32);
        FontSizeProperty.OverrideDefaultValue<ToggleButton>(14);
        HorizontalContentAlignmentProperty.OverrideDefaultValue<ToggleButton>(HorizontalAlignment.Center);
        VerticalContentAlignmentProperty.OverrideDefaultValue<ToggleButton>(VerticalAlignment.Center);
        PaddingProperty.OverrideDefaultValue<ToggleButton>(new Thickness(11, 5.5));
        BorderThicknessProperty.OverrideDefaultValue<ToggleButton>(new Thickness(1));
        CornerRadiusProperty.OverrideDefaultValue<ToggleButton>(new CornerRadius(4));
    }

    public ToggleButton()
    {
        Classes.Add("aw-fluent-toggle-button");
        SetValue(FocusAdornerProperty, AwAButtonTheme.FocusTemplate, BindingPriority.Style);
        ActualThemeVariantChanged += (_, _) => _plate?.Refresh();
        ResourcesChanged += (_, _) => _plate?.Refresh();
    }

    public ToggleButton(object? content, bool? isChecked = false, bool isThreeState = false) : this()
    {
        Content = content;
        IsThreeState = isThreeState;
        IsChecked = isChecked;
    }

    /// <summary>Disables the AwA fill transition while leaving native toggle behavior intact.</summary>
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
        if (change.Property == IsCheckedProperty || change.Property == ReduceMotionProperty ||
            AwAButtonTheme.AffectsChrome(change.Property))
            _plate?.Refresh();
    }

    public event EventHandler<RoutedEventArgs>? Checked
    {
        add => AddHandler(CheckedEvent, value);
        remove => RemoveHandler(CheckedEvent, value);
    }

    public event EventHandler<RoutedEventArgs>? Unchecked
    {
        add => AddHandler(UncheckedEvent, value);
        remove => RemoveHandler(UncheckedEvent, value);
    }

    public event EventHandler<RoutedEventArgs>? Indeterminate
    {
        add => AddHandler(IndeterminateEvent, value);
        remove => RemoveHandler(IndeterminateEvent, value);
    }

    protected override void OnIsCheckedChanged(RoutedEventArgs e)
    {
        var stateEvent = IsChecked switch
        {
            true => CheckedEvent,
            false => UncheckedEvent,
            null => IndeterminateEvent
        };
        RaiseEvent(new RoutedEventArgs(stateEvent));
        base.OnIsCheckedChanged(e);
    }
}
