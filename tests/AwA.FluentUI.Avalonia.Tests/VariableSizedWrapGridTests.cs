using System;
using Avalonia.Headless.XUnit;
using Xunit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Threading;
using AwA.FluentUI.Avalonia.Layout;
using NativeBorder = global::Avalonia.Controls.Border;

namespace AwA.FluentUI.Avalonia.Tests;

public sealed class VariableSizedWrapGridTests
{
    [AvaloniaFact]
    public void HorizontalDenseSpansFillEarlierHolesAndResizeWithoutReplacingAnEditor()
    {
        var first = VariableSizedWrapGrid.SetSpan(new NativeBorder(), rows: 2, columns: 2);
        var second = VariableSizedWrapGrid.SetSpan(new NativeBorder(), columns: 2);
        var editor = new global::Avalonia.Controls.TextBox { Text = "kept", MinWidth = 0, MinHeight = 0 };
        var last = new NativeBorder();
        var wrap = new VariableSizedWrapGrid(first, second, editor, last)
        {
            Width = 276, ItemWidth = 88, ItemHeight = 48, Spacing = 6, MaximumRowsOrColumns = 3,
        };
        var window = Show(wrap);
        try
        {
            Assert.Equal(new Rect(0, 0, 182, 102), first.Bounds);
            Assert.Equal(new Rect(0, 108, 182, 48), second.Bounds);
            Assert.Equal(new Rect(188, 0, 88, 48), editor.Bounds);
            Assert.Equal(new Rect(188, 54, 88, 48), last.Bounds);
            Assert.True(editor.Focus(NavigationMethod.Tab));
            editor.Text = "typing survives resize";

            wrap.Width = 182;
            Flush(window);
            Assert.Equal(new Rect(0, 0, 182, 102), first.Bounds);
            Assert.Equal(new Rect(0, 108, 182, 48), second.Bounds);
            Assert.Equal(new Rect(0, 162, 88, 48), editor.Bounds);
            Assert.Equal(new Rect(94, 162, 88, 48), last.Bounds);
            Assert.Equal("typing survives resize", editor.Text);
            Assert.True(editor.IsFocused);
            Assert.Same(editor, wrap.Children[2]);

            VariableSizedWrapGrid.SetColumnSpan(first, 1);
            Flush(window);
            Assert.Equal(new Rect(0, 0, 88, 102), first.Bounds);
            Assert.Equal(new Rect(94, 0, 88, 48), editor.Bounds);
            Assert.Throws<ArgumentOutOfRangeException>(() => VariableSizedWrapGrid.SetSpan(editor, rows: 0));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void VerticalDenseFlowUsesHeightAndClampsOnlyTheCrossAxisSpan()
    {
        var first = VariableSizedWrapGrid.SetSpan(new NativeBorder(), rows: 2, columns: 2);
        var second = VariableSizedWrapGrid.SetSpan(new NativeBorder(), rows: 2);
        var third = new NativeBorder();
        var wrap = new VariableSizedWrapGrid(first, second, third)
        {
            Height = 156, ItemWidth = 88, ItemHeight = 48, Spacing = 6,
            Orientation = Orientation.Vertical, MaximumRowsOrColumns = 3,
        };
        var window = Show(wrap);
        try
        {
            Assert.Equal(new Rect(0, 0, 182, 102), first.Bounds);
            Assert.Equal(new Rect(188, 0, 88, 102), second.Bounds);
            Assert.Equal(new Rect(0, 108, 88, 48), third.Bounds);

            wrap.MaximumRowsOrColumns = 2;
            Flush(window);
            Assert.Equal(new Rect(282, 0, 88, 48), third.Bounds);
            VariableSizedWrapGrid.SetSpan(first, rows: 10, columns: 3);
            Flush(window);
            Assert.Equal(new Rect(0, 0, 276, 102), first.Bounds);
            Assert.Equal(new Rect(282, 0, 88, 102), second.Bounds);
            Assert.Equal(new Rect(376, 0, 88, 48), third.Bounds);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void UnconstrainedMeasureAndVeryLargeSpansDoNotScanIndividualCells()
    {
        var first = VariableSizedWrapGrid.SetSpan(new NativeBorder(), rows: 1_000_000, columns: 4);
        var last = new NativeBorder();
        var wrap = new VariableSizedWrapGrid(first, last)
        {
            ItemWidth = 2, ItemHeight = 3, Spacing = 1, MaximumRowsOrColumns = 4,
        };
        wrap.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Assert.Equal(new Size(11, 4_000_003), wrap.DesiredSize);
    }

    private static Window Show(Control content)
    {
        AwATheme.Install(Application.Current!);
        var window = new Window { Width = 520, Height = 320, Content = content };
        window.Show();
        Flush(window);
        return window;
    }

    private static void Flush(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
    }
}
