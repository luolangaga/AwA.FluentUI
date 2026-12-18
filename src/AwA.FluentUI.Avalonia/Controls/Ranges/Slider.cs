using System;
using global::Avalonia;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using NativeSlider = global::Avalonia.Controls.Slider;

namespace AwA.FluentUI.Avalonia;

/// <summary>Native range slider with one-time default value and a separate user commit event.</summary>
public sealed class Slider : NativeSlider
{
    public static readonly StyledProperty<double?> DefaultValueProperty =
        AvaloniaProperty.Register<Slider, double?>(nameof(DefaultValue),
            validate: value => value is null || double.IsFinite(value.Value));

    private IPointer? _activePointer;
    private double _pointerStartValue;

    protected override Type StyleKeyOverride => typeof(NativeSlider);

    /// <summary>Initial value used only when no binding or local Value is provided.</summary>
    public double? DefaultValue { get => GetValue(DefaultValueProperty); set => SetValue(DefaultValueProperty, value); }

    /// <summary>Raised when the user changes the value with a range key or completes a pointer gesture.</summary>
    public event EventHandler<SliderValueCommittedEventArgs>? ValueCommitted;

    public Slider()
    {
        SetCurrentValue(MaximumProperty, 100);
        SetCurrentValue(SmallChangeProperty, 1);
        SetCurrentValue(LargeChangeProperty, 10);
        Initialized += (_, _) =>
        {
            if (!IsSet(ValueProperty) && DefaultValue is { } value)
                SetCurrentValue(ValueProperty, Math.Clamp(value, Minimum, Maximum));
        };

        AddHandler(PointerPressedEvent, BeginPointer, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, EndPointer, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(PointerCaptureLostEvent, LosePointer, RoutingStrategies.Direct | RoutingStrategies.Bubble,
            handledEventsToo: true);
        DetachedFromVisualTree += (_, _) => _activePointer = null;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!IsEffectivelyEnabled) return;
        var previous = Value;
        base.OnKeyDown(e);
        if (e.Handled) NotifyCommit(previous);
    }

    private void BeginPointer(object? sender, PointerPressedEventArgs e)
    {
        if (_activePointer is not null || !IsEffectivelyEnabled ||
            !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _activePointer = e.Pointer;
        _pointerStartValue = Value;
    }

    private void EndPointer(object? sender, PointerReleasedEventArgs e)
    {
        if (!ReferenceEquals(_activePointer, e.Pointer) || e.InitialPressMouseButton != MouseButton.Left) return;
        _activePointer = null;
        if (IsEffectivelyEnabled) NotifyCommit(_pointerStartValue);
    }

    private void LosePointer(object? sender, PointerCaptureLostEventArgs e)
    {
        if (ReferenceEquals(_activePointer, e.Pointer)) _activePointer = null;
    }

    private void NotifyCommit(double previous)
    {
        if (previous != Value) ValueCommitted?.Invoke(this, new(previous, Value));
    }
}

public sealed class SliderValueCommittedEventArgs(double oldValue, double newValue) : EventArgs
{
    public double OldValue { get; } = oldValue;
    public double NewValue { get; } = newValue;
}

