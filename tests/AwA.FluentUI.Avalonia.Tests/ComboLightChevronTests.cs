using System;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using NativeComboBox = global::Avalonia.Controls.ComboBox;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class ComboLightChevronTests
{
    private const string NativeRest = "ComboBoxDropDownGlyphForeground";
    private const string AwARest = "AwAComboLightChevronBrush";

    [AvaloniaFact]
    public void LightRestUsesAwASecondaryInkWithoutChangingTheNativeBackgroundOrNeighbor()
    {
        var (window, picker, native, _) = Show();
        try
        {
            var glyph = Glyph(picker);
            Assert.Equal(Color.FromArgb(158, 0, 0, 0), ColorOf(glyph.Foreground));
            Assert.Equal(Color.FromArgb(204, 0, 0, 0), ColorOf(Glyph(native).Foreground));
            Assert.Equal(new Thickness(0, 0, 14, 0), glyph.Margin);
            Assert.Equal(new Size(12, 12), glyph.Bounds.Size);
            var field = Assert.Single(picker.GetVisualDescendants().OfType<Border>(), view => view.Name == "Background");
            Assert.Equal(Color.FromRgb(248, 248, 248), ReadFieldPixel(window, field));
            Assert.InRange(DarkestGlyphPixel(window, glyph), 92, 96);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void RawNativeResourcesAndDirectBindingKeepPriorityOverAwADefault()
    {
        var (window, picker, native, panel) = Show();
        try
        {
            Assert.Equal(Color.FromArgb(158, 0, 0, 0), ColorOf(Glyph(picker).Foreground));
            panel.Resources["TextFillColorSecondaryBrush"] = Brushes.Purple;
            Flush(window);
            Assert.Same(Brushes.Purple, Glyph(picker).Foreground);
            panel.Resources[AwARest] = Brushes.BlueViolet;
            Flush(window);
            Assert.Same(Brushes.BlueViolet, Glyph(picker).Foreground);
            window.Resources[NativeRest] = Brushes.Coral;
            Flush(window);
            Assert.Same(Brushes.Coral, Glyph(picker).Foreground);
            Assert.Same(Brushes.Coral, Glyph(native).Foreground);
            picker.Resources[NativeRest] = Brushes.Green;
            Flush(window);
            Assert.Same(Brushes.Green, Glyph(picker).Foreground);

            var source = new TextBlock { Foreground = Brushes.Gold };
            using var foreground = Glyph(picker).Bind(PathIcon.ForegroundProperty, source.GetObservable(TextBlock.ForegroundProperty), BindingPriority.LocalValue);
            picker.Resources.Remove(NativeRest);
            window.Resources.Remove(NativeRest);
            Flush(window);
            Assert.Same(Brushes.Gold, Glyph(picker).Foreground);
            source.Foreground = Brushes.HotPink;
            Flush(window);
            Assert.Same(Brushes.HotPink, Glyph(picker).Foreground);
            foreground.Dispose();
            Flush(window);
            Assert.Same(Brushes.BlueViolet, Glyph(picker).Foreground);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EditableDarkHighContrastFocusAndDisabledKeepTheirStockOrExistingScopedTokens()
    {
        var (window, picker, native, _) = Show();
        try
        {
            picker.IsEditable = true;
            Flush(window);
            Assert.Equal(ColorOf(Glyph(native).Foreground), ColorOf(Glyph(picker).Foreground));
            picker.IsEditable = false;
            Flush(window);
            Assert.Equal(Color.FromArgb(158, 0, 0, 0), ColorOf(Glyph(picker).Foreground));

            window.RequestedThemeVariant = ThemeVariant.Dark;
            Flush(window);
            Assert.Equal(ColorOf(Glyph(native).Foreground), ColorOf(Glyph(picker).Foreground));
            window.RequestedThemeVariant = new ThemeVariant("HighContrast", ThemeVariant.Light);
            Flush(window);
            Assert.Equal(Colors.Black, ColorOf(Glyph(picker).Foreground));
            window.RequestedThemeVariant = ThemeVariant.Light;
            window.Resources["ComboBoxDropDownGlyphForegroundFocused"] = Brushes.Navy;
            window.Resources["ComboBoxDropDownGlyphForegroundDisabled"] = Brushes.OrangeRed;
            Flush(window);
            Assert.True(picker.Focus(NavigationMethod.Tab));
            Flush(window);
            Assert.Same(Brushes.Navy, Glyph(picker).Foreground);
            picker.IsEnabled = false;
            Flush(window);
            Assert.Same(Brushes.OrangeRed, Glyph(picker).Foreground);
        }
        finally { window.Close(); }
    }

    private static (Window Window, ComboBox AwA, NativeComboBox Native, StackPanel Panel) Show()
    {
        AwATheme.Install(Application.Current!);
        var picker = new ComboBox(new[] { "Blue", "Green", "Red", "Yellow" })
        {
            Width = 200, SelectedIndex = 1, ReduceMotion = true,
        };
        var native = new NativeComboBox { Width = 200, ItemsSource = new[] { "Blue", "Green" }, SelectedIndex = 1 };
        var parent = new StackPanel { Children = { picker, native }, Spacing = 20, Margin = new Thickness(28) };
        var window = new Window
        {
            Width = 420, Height = 230, RequestedThemeVariant = ThemeVariant.Light,
            Content = new Grid { Background = new SolidColorBrush(Color.FromRgb(243, 243, 243)), Children = { parent } },
        };
        window.Show();
        window.SetRenderScaling(2);
        Flush(window);
        return (window, picker, native, parent);
    }

    private static PathIcon Glyph(Control picker) =>
        Assert.Single(picker.GetVisualDescendants().OfType<PathIcon>(), icon => icon.Name == "DropDownGlyph");

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static byte DarkestGlyphPixel(Window window, PathIcon icon)
    {
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var pixels = frame.Lock();
        var start = icon.TranslatePoint(default, window)!.Value;
        var x0 = (int)Math.Round(start.X * 2);
        var y0 = (int)Math.Round(start.Y * 2);
        byte darkest = 255;
        for (int y = 0; y < 24; y++)
            for (int x = 0; x < 24; x++)
                darkest = Math.Min(darkest, Read(pixels, x0 + x, y0 + y).R);
        return darkest;
    }

    private static Color ReadFieldPixel(Window window, Border field)
    {
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        using var pixels = frame.Lock();
        var point = field.TranslatePoint(new Point(field.Bounds.Width - 39, field.Bounds.Height / 2), window)!.Value;
        return Read(pixels, (int)Math.Round(point.X * 2), (int)Math.Round(point.Y * 2));
    }

    private static Color Read(ILockedFramebuffer pixels, int x, int y)
    {
        var bytes = new byte[4];
        Marshal.Copy(IntPtr.Add(pixels.Address, y * pixels.RowBytes + x * 4), bytes, 0, 4);
        return pixels.Format == PixelFormat.Bgra8888 ? Color.FromRgb(bytes[2], bytes[1], bytes[0])
            : Color.FromRgb(bytes[0], bytes[1], bytes[2]);
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
