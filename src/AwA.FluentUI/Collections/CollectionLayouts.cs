using System;
using System.Linq;
using AwAUI.UI;
using Native = AwAUI.Controls;
using Axis = AwAUI.Controls.Primitives.Orientation;
using static System.FormattableString;

namespace AwA.FluentUI;

/// <summary>Reusable panel resource for ListView, ItemsView and ItemsRepeater.</summary>
public class CollectionLayout
{
    public Func<NodeList, Node>? ArrangeItems { get; init; }
    public virtual Node Arrange(NodeList items) => ArrangeItems?.Invoke(items) ?? new Div { Children = items };
    public static implicit operator Func<NodeList, Node>(CollectionLayout layout) => layout.Arrange;
}

public sealed class ItemsPanelTemplate(CollectionLayout panel)
{
    public CollectionLayout Panel { get; } = panel;
    public Node Create(NodeList nodes) => Panel.Arrange(nodes);
    public static implicit operator Func<NodeList, Node>(ItemsPanelTemplate template) => template.Create;
}

public class StackLayout : CollectionLayout
{
    public Axis Orientation { get; init; } = Axis.Vertical;
    public double Spacing { get; init; }
    public override Node Arrange(NodeList items) => new Div
    {
        Style = Invariant($"display:flex;flex-direction:{(Orientation == Axis.Vertical ? "column" : "row")};gap:{Math.Max(0, Spacing)}px;"), Children = items
    };
}

public sealed class ItemsStackPanel : StackLayout { }

public sealed class VirtualizingStackPanel : StackLayout
{
    public double? ItemSize { get; init; } = 40;
    public int Overscan { get; init; } = 2;
}

public class UniformGridLayout : CollectionLayout
{
    public int MaximumRowsOrColumns { get; init; } = 3;
    public double MinItemWidth { get; init; } = 72;
    public double MinItemHeight { get; init; } = 40;
    public double MinRowSpacing { get; init; } = 4;
    public double MinColumnSpacing { get; init; } = 4;
    public override Node Arrange(NodeList items)
    {
        var grid = new Div
        {
            Style = Invariant($"display:grid;grid-template-columns:repeat({Math.Max(1, MaximumRowsOrColumns)},minmax({Math.Max(0, MinItemWidth)}px,1fr));row-gap:{Math.Max(0, MinRowSpacing)}px;column-gap:{Math.Max(0, MinColumnSpacing)}px;")
        };
        foreach (var item in items) grid.Children.Add(new Div { Style = Invariant($"min-height:{Math.Max(0, MinItemHeight)}px;"), Children = [item] });
        return grid;
    }
}

public sealed class ItemsWrapGrid : UniformGridLayout
{
    public override Node Arrange(NodeList items)
    {
        var panel = new Div { Style = Invariant($"display:flex;flex-direction:row;flex-wrap:wrap;gap:{Math.Max(0, MinRowSpacing)}px {Math.Max(0, MinColumnSpacing)}px;") };
        foreach (var item in items) panel.Children.Add(new Div { Style = Invariant($"flex:1 0 {Math.Max(1, MinItemWidth)}px;min-height:{MinItemHeight}px;min-width:{100d / (Math.Max(1, MaximumRowsOrColumns) + 1)}%;"), Children = [item] });
        return panel;
    }
}

public sealed class LinedFlowLayout : CollectionLayout
{
    public double LineHeight { get; init; } = 64;
    public double LineSpacing { get; init; } = 4;
    public double MinItemSpacing { get; init; } = 4;
    public Func<int, double>? AspectRatio { get; init; }
    public override Node Arrange(NodeList items)
    {
        var panel = new Div { Style = Invariant($"display:flex;flex-direction:row;flex-wrap:wrap;gap:{Math.Max(0, LineSpacing)}px {Math.Max(0, MinItemSpacing)}px;") };
        for (int i = 0; i < items.Count; i++)
        {
            double ratio = Math.Clamp(AspectRatio?.Invoke(i) ?? 1, .05, 20);
            panel.Children.Add(new Div { Style = Invariant($"height:{LineHeight}px;flex:{ratio} 1 {ratio * LineHeight}px;overflow:hidden;"), Children = [items[i]] });
        }
        return panel;
    }
}

/// <summary>Three tiles per row on four tracks. The wide tile alternates between the right and left edge.</summary>
public sealed class ActivityFeedLayout : CollectionLayout
{
    public double RowSpacing { get; init; } = 4;
    public double ColumnSpacing { get; init; } = 4;
    public double MinItemHeight { get; init; } = 64;
    public override Node Arrange(NodeList items)
    {
        var grid = new Div { Style = Invariant($"display:grid;grid-template-columns:repeat(4,minmax(0,1fr));row-gap:{RowSpacing}px;column-gap:{ColumnSpacing}px;") };
        for (int i = 0; i < items.Count; i++)
        {
            int span = i % 6 is 2 or 3 ? 2 : 1;
            grid.Children.Add(new Div { Style = Invariant($"grid-column:span {span};min-height:{MinItemHeight}px;"), Children = [items[i]] });
        }
        return grid;
    }
}

/// <summary>Pack each tile into the shortest column, breaking ties from left to right.</summary>
public sealed class VariedImageSizeLayout : CollectionLayout
{
    public double Width { get; init; } = 150;
    public double AvailableWidth { get; init; } = 450;
    public double Gap { get; init; } = 4;
    public Func<int, double>? ItemHeight { get; init; }
    public override Node Arrange(NodeList items)
    {
        double width = Math.Max(1, Width), gap = Math.Max(0, Gap);
        int count = Math.Clamp((int)((AvailableWidth + gap) / (width + gap)), 1, 64);
        var heights = new double[count];
        var panel = new Div();
        for (int i = 0; i < items.Count; i++)
        {
            int column = Array.IndexOf(heights, heights.Min());
            double height = Math.Clamp(ItemHeight?.Invoke(i) ?? width, 1, 1_000_000);
            panel.Children.Add(new Div { Style = Invariant($"position:absolute;left:{column * (width + gap)}px;top:{heights[column]}px;width:{width}px;height:{height}px;overflow:hidden;"), Children = [items[i]] });
            heights[column] += height + gap;
        }
        panel.Style = Invariant($"position:relative;width:{count * (width + gap) - gap}px;height:{Math.Max(0, heights.Max() - gap)}px;");
        return panel;
    }
}

public sealed partial class ScrollContentPresenter : Native.Control
{
    public Node? Content { get; set; }
    public bool CanHorizontallyScroll { get; set; }
    public bool CanVerticallyScroll { get; set; } = true;
    public ScrollController? Controller { get; set; }
    internal Div PresentContent(bool standalone = false)
    {
        var body = new Div();
        if (standalone)
        {
            body.ScrollController = Controller;
            body.Style = $"overflow-x:{(CanHorizontallyScroll ? "auto" : "hidden")};overflow-y:{(CanVerticallyScroll ? "auto" : "hidden")};";
        }
        var presenter = Apply(body, "fl-scroll-presenter");
        if (Content != null) presenter.Children.Add(Content);
        return presenter;
    }
    protected override Node Build() => PresentContent(standalone: true);
}
