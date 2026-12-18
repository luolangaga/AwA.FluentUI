using System;
using System.Collections.Generic;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using NativeColorPicker = global::Avalonia.Controls.ColorPicker;
using NativeColorSpectrum = global::Avalonia.Controls.Primitives.ColorSpectrum;
using NativeColorView = global::Avalonia.Controls.ColorView;

namespace AwA.FluentUI.Avalonia;

/// <summary>Native Fluent color-picker flyout with two-way RGB and HSV binding.</summary>
public sealed class ColorPicker : NativeColorPicker
{
    public static readonly StyledProperty<Color> DefaultColorProperty =
        AvaloniaProperty.Register<ColorPicker, Color>(nameof(DefaultColor), Color.FromRgb(0, 120, 212));

    protected override Type StyleKeyOverride => typeof(NativeColorPicker);

    /// <summary>The initial color, used only when neither Color nor HsvColor is set or bound.</summary>
    public Color DefaultColor { get => GetValue(DefaultColorProperty); set => SetValue(DefaultColorProperty, value); }

    public ColorPicker() => Initialized += (_, _) =>
    {
        if (!IsSet(ColorProperty) && !IsSet(HsvColorProperty))
            SetCurrentValue(ColorProperty, DefaultColor);
    };
}

/// <summary>Inline color picker with the native spectrum, palette, RGB/HSV controls, and hex input.</summary>
public sealed class ColorView : NativeColorView
{
    public static readonly StyledProperty<Color> DefaultColorProperty =
        ColorPicker.DefaultColorProperty.AddOwner<ColorView>();

    protected override Type StyleKeyOverride => typeof(NativeColorView);

    public Color DefaultColor { get => GetValue(DefaultColorProperty); set => SetValue(DefaultColorProperty, value); }

    public ColorView() => Initialized += (_, _) =>
    {
        if (!IsSet(ColorProperty) && !IsSet(HsvColorProperty))
            SetCurrentValue(ColorProperty, DefaultColor);
    };
}

/// <summary>Native keyboard- and pointer-driven two-dimensional selection surface for a color editor.</summary>
public sealed class ColorSpectrum : NativeColorSpectrum
{
    public static readonly StyledProperty<Color> DefaultColorProperty =
        ColorPicker.DefaultColorProperty.AddOwner<ColorSpectrum>();

    protected override Type StyleKeyOverride => typeof(NativeColorSpectrum);

    public Color DefaultColor { get => GetValue(DefaultColorProperty); set => SetValue(DefaultColorProperty, value); }

    public ColorSpectrum() => Initialized += (_, _) =>
    {
        if (!IsSet(ColorProperty) && !IsSet(HsvColorProperty))
            SetCurrentValue(ColorProperty, DefaultColor);
    };
}

/// <summary>A rectangular set of swatches for the native Palette property, in row-major order.</summary>
public sealed class ColorSwatchPalette : IColorPalette
{
    private readonly Color[] _colors;

    public int ColorCount { get; }
    public int ShadeCount { get; }

    /// <param name="colorCount">The number of swatches in each row.</param>
    /// <param name="shadeCount">The number of rows.</param>
    /// <param name="colors">Exactly one color per cell, left to right, top to bottom.</param>
    public ColorSwatchPalette(int colorCount, int shadeCount, IEnumerable<Color> colors)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(colorCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(shadeCount);
        ArgumentNullException.ThrowIfNull(colors);
        ColorCount = colorCount;
        ShadeCount = shadeCount;
        const int maxSwatches = 4096; // A palette materializes one native item per swatch.
        if ((long)colorCount * shadeCount > maxSwatches)
            throw new ArgumentOutOfRangeException(nameof(shadeCount), $"A palette supports at most {maxSwatches} swatches.");

        _colors = new Color[colorCount * shadeCount];
        using var items = colors.GetEnumerator();
        for (var index = 0; index < _colors.Length; index++)
        {
            if (!items.MoveNext()) throw new ArgumentException("Not enough colors to fill the palette.", nameof(colors));
            _colors[index] = items.Current;
        }
        if (items.MoveNext()) throw new ArgumentException("Too many colors for the palette.", nameof(colors));
    }

    public Color GetColor(int colorIndex, int shadeIndex)
    {
        if ((uint)colorIndex >= (uint)ColorCount) throw new ArgumentOutOfRangeException(nameof(colorIndex));
        if ((uint)shadeIndex >= (uint)ShadeCount) throw new ArgumentOutOfRangeException(nameof(shadeIndex));
        return _colors[shadeIndex * ColorCount + colorIndex];
    }
}

