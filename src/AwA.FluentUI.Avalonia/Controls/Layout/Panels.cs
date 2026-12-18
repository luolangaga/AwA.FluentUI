using System;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using NativeCanvas = global::Avalonia.Controls.Canvas;
using NativeGrid = global::Avalonia.Controls.Grid;
using NativeStackPanel = global::Avalonia.Controls.StackPanel;
using NativeViewbox = global::Avalonia.Controls.Viewbox;
using NativeWrapPanel = global::Avalonia.Controls.WrapPanel;

namespace AwA.FluentUI.Avalonia.Layout;

/// <summary>Native stack layout with optional children in declaration order.</summary>
public sealed class StackPanel : NativeStackPanel
{
    protected override Type StyleKeyOverride => typeof(NativeStackPanel);

    public StackPanel() { }

    public StackPanel(params Control[] children) => Children.AddRange(children);
}

/// <summary>Native wrapping layout with optional fixed item dimensions and independent spacing.</summary>
public sealed class WrapPanel : NativeWrapPanel
{
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<WrapPanel, double>(nameof(Spacing),
            validate: spacing => spacing >= 0 && double.IsFinite(spacing));

    protected override Type StyleKeyOverride => typeof(NativeWrapPanel);

    /// <summary>Sets default spacing on both axes; explicit ItemSpacing and LineSpacing take precedence.</summary>
    public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

    public WrapPanel()
    {
        // Preserve independently set/bound axis properties rather than synchronizing local values.
        var spacing = this.GetObservable(SpacingProperty);
        Bind(ItemSpacingProperty, spacing, BindingPriority.Style);
        Bind(LineSpacingProperty, spacing, BindingPriority.Style);
    }

    public WrapPanel(params Control[] children) : this() => Children.AddRange(children);
}

/// <summary>Native grid with pixel, auto, and proportional tracks, spans, and logical spacing.</summary>
public sealed class Grid : NativeGrid
{
    protected override Type StyleKeyOverride => typeof(NativeGrid);

    public Grid() { }

    public Grid(params Control[] children) => Children.AddRange(children);

    /// <summary>Creates definitions from standard Avalonia track syntax, such as "Auto, 2*, 48".</summary>
    public Grid(string rows, string columns, params Control[] children)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(columns);
        RowDefinitions = new RowDefinitions(rows);
        ColumnDefinitions = new ColumnDefinitions(columns);
        Children.AddRange(children);
    }

    /// <summary>Sets zero-based native attached placement properties and returns the same child.</summary>
    public static T At<T>(T child, int row = 0, int column = 0, int rowSpan = 1, int columnSpan = 1) where T : Control
    {
        ArgumentNullException.ThrowIfNull(child);
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfLessThan(rowSpan, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(columnSpan, 1);
        SetRow(child, row);
        SetColumn(child, column);
        SetRowSpan(child, rowSpan);
        SetColumnSpan(child, columnSpan);
        return child;
    }
}

/// <summary>Places children at logical pixel offsets, with the native leading-edge priority when both edges are set.</summary>
public sealed class Canvas : NativeCanvas
{
    protected override Type StyleKeyOverride => typeof(NativeCanvas);

    public Canvas() { }

    public Canvas(params Control[] children) => Children.AddRange(children);

    /// <summary>Sets native attached offsets and clears the local value for any omitted edge.</summary>
    public static T SetPosition<T>(T child, double? left = null, double? top = null,
        double? right = null, double? bottom = null) where T : Control
    {
        ArgumentNullException.ThrowIfNull(child);
        ValidateOffset(left, nameof(left));
        ValidateOffset(top, nameof(top));
        ValidateOffset(right, nameof(right));
        ValidateOffset(bottom, nameof(bottom));

        if (left is { } x) SetLeft(child, x); else child.ClearValue(LeftProperty);
        if (top is { } y) SetTop(child, y); else child.ClearValue(TopProperty);
        if (right is { } r) SetRight(child, r); else child.ClearValue(RightProperty);
        if (bottom is { } b) SetBottom(child, b); else child.ClearValue(BottomProperty);
        return child;
    }

    private static void ValidateOffset(double? offset, string name)
    {
        if (offset is { } value && !double.IsFinite(value))
            throw new ArgumentOutOfRangeException(name, "A canvas offset must be finite.");
    }
}

/// <summary>Scales one child using native stretch, stretch direction, and layout rounding.</summary>
public sealed class Viewbox : NativeViewbox
{
    protected override Type StyleKeyOverride => typeof(NativeViewbox);

    public Viewbox() { }

    public Viewbox(Control? child) => Child = child;
}

