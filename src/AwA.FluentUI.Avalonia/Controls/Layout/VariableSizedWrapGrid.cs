using System;
using System.Collections.Generic;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;

namespace AwA.FluentUI.Avalonia.Layout;

/// <summary>Fixed-size cells with dense, ordered placement of retained controls spanning multiple rows or columns.</summary>
public sealed class VariableSizedWrapGrid : Panel
{
    public static readonly StyledProperty<double> ItemWidthProperty =
        AvaloniaProperty.Register<VariableSizedWrapGrid, double>(nameof(ItemWidth), 96, validate: IsPositiveFinite);
    public static readonly StyledProperty<double> ItemHeightProperty =
        AvaloniaProperty.Register<VariableSizedWrapGrid, double>(nameof(ItemHeight), 48, validate: IsPositiveFinite);
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<VariableSizedWrapGrid, double>(nameof(Spacing), validate: value => value >= 0 && double.IsFinite(value));
    public static readonly StyledProperty<int> MaximumRowsOrColumnsProperty =
        AvaloniaProperty.Register<VariableSizedWrapGrid, int>(nameof(MaximumRowsOrColumns));
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<VariableSizedWrapGrid, Orientation>(nameof(Orientation), Orientation.Horizontal);
    public static readonly AttachedProperty<int> RowSpanProperty =
        AvaloniaProperty.RegisterAttached<VariableSizedWrapGrid, Control, int>("RowSpan", 1, validate: span => span >= 1);
    public static readonly AttachedProperty<int> ColumnSpanProperty =
        AvaloniaProperty.RegisterAttached<VariableSizedWrapGrid, Control, int>("ColumnSpan", 1, validate: span => span >= 1);

    static VariableSizedWrapGrid()
    {
        AffectsMeasure<VariableSizedWrapGrid>(ItemWidthProperty, ItemHeightProperty, SpacingProperty,
            MaximumRowsOrColumnsProperty, OrientationProperty);
        AffectsParentMeasure<VariableSizedWrapGrid>(RowSpanProperty, ColumnSpanProperty);
    }

    public VariableSizedWrapGrid() { }
    public VariableSizedWrapGrid(params Control[] children) => Children.AddRange(children);

    public double ItemWidth { get => GetValue(ItemWidthProperty); set => SetValue(ItemWidthProperty, value); }
    public double ItemHeight { get => GetValue(ItemHeightProperty); set => SetValue(ItemHeightProperty, value); }
    public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }
    /// <summary>Maximum columns in horizontal flow or maximum rows in vertical flow. Nonpositive means unlimited.</summary>
    public int MaximumRowsOrColumns { get => GetValue(MaximumRowsOrColumnsProperty); set => SetValue(MaximumRowsOrColumnsProperty, value); }
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }

    public static int GetRowSpan(Control child) => child.GetValue(RowSpanProperty);
    public static void SetRowSpan(Control child, int value) => child.SetValue(RowSpanProperty, value);
    public static int GetColumnSpan(Control child) => child.GetValue(ColumnSpanProperty);
    public static void SetColumnSpan(Control child, int value) => child.SetValue(ColumnSpanProperty, value);

    /// <summary>Applies the requested spans, returning the same native child for use in declarations.</summary>
    public static T SetSpan<T>(T child, int rows = 1, int columns = 1) where T : Control
    {
        ArgumentNullException.ThrowIfNull(child);
        ArgumentOutOfRangeException.ThrowIfLessThan(rows, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);
        SetRowSpan(child, rows);
        SetColumnSpan(child, columns);
        return child;
    }

    protected override Size MeasureOverride(Size availableSize) => LayoutChildren(availableSize, arrange: false);

    protected override Size ArrangeOverride(Size finalSize)
    {
        LayoutChildren(finalSize, arrange: true);
        return finalSize;
    }

    private Size LayoutChildren(Size availableSize, bool arrange)
    {
        bool vertical = Orientation == Orientation.Vertical;
        var occupied = new List<CellRect>();
        var earliestBySpan = new Dictionary<(int Minor, int Major), CellRect>();
        var lanes = GetLanes(vertical ? availableSize.Height : availableSize.Width, vertical);
        double right = 0, bottom = 0;
        foreach (var child in Children)
        {
            if (!child.IsVisible) continue;
            var rows = GetRowSpan(child);
            var columns = GetColumnSpan(child);
            var minorSpan = Math.Min(lanes, vertical ? rows : columns);
            var majorSpan = vertical ? columns : rows;
            var key = (minorSpan, majorSpan);
            var placement = FindPlacement(occupied, lanes, minorSpan, majorSpan, earliestBySpan.GetValueOrDefault(key));
            occupied.Add(placement);
            // Adding tiles cannot make an earlier position valid for a later tile with the same dimensions.
            earliestBySpan[key] = placement;

            var x = vertical ? placement.Major : placement.Minor;
            var y = vertical ? placement.Minor : placement.Major;
            var rect = new Rect(Offset(x, ItemWidth), Offset(y, ItemHeight),
                SpanLength(vertical ? majorSpan : minorSpan, ItemWidth),
                SpanLength(vertical ? minorSpan : majorSpan, ItemHeight));
            // Available cross size can change between measure and arrange; native children cache identical constraints.
            child.Measure(rect.Size);
            if (arrange) child.Arrange(rect);
            right = Math.Max(right, rect.Right);
            bottom = Math.Max(bottom, rect.Bottom);
        }
        return new Size(right, bottom);
    }

    private int GetLanes(double available, bool vertical)
    {
        int limit = MaximumRowsOrColumns > 0 ? MaximumRowsOrColumns : int.MaxValue;
        if (double.IsPositiveInfinity(available))
        {
            long visibleSpanSum = 0;
            foreach (var child in Children)
            {
                if (!child.IsVisible) continue;
                visibleSpanSum += vertical ? GetRowSpan(child) : GetColumnSpan(child);
                if (visibleSpanSum >= limit) return limit;
            }
            return (int)Math.Max(1, visibleSpanSum);
        }
        var lane = vertical ? ItemHeight : ItemWidth;
        // Normalize to avoid infinity/infinity near the representable range.
        var factor = Math.Max(lane, Spacing);
        var dividend = available + Spacing;
        var divisor = lane + Spacing;
        var count = double.IsFinite(dividend) && double.IsFinite(divisor) ? dividend / divisor
            : (available / factor + Spacing / factor) / (lane / factor + Spacing / factor);
        return (int)Math.Clamp(Math.Floor(count), 1, limit);
    }

    private static CellRect FindPlacement(List<CellRect> occupied, int lanes, int minorSpan, int majorSpan, CellRect resume)
    {
        // Restart at the origin for each item, as CSS dense placement does. Jump over blockers rather than
        // allocating a matrix (a span may cover thousands of cells) or iterating one cell at a time.
        long major = resume.Major;
        long minorStart = resume.Minor;
        while (true)
        {
            long minor = minorStart;
            minorStart = 0;
            long nextMajor = long.MaxValue;
            while (minor <= lanes - minorSpan)
            {
                long skipTo = minor;
                foreach (var cell in occupied)
                {
                    if (major >= cell.MajorEnd || cell.Major >= major + majorSpan ||
                        minor >= cell.MinorEnd || cell.Minor >= minor + minorSpan)
                        continue;
                    skipTo = Math.Max(skipTo, cell.MinorEnd);
                    nextMajor = Math.Min(nextMajor, cell.MajorEnd);
                }
                if (skipTo == minor) return new CellRect(minor, major, minorSpan, majorSpan);
                minor = skipTo;
            }
            major = nextMajor;
        }
    }

    private double Offset(long track, double size) => track * size + track * Spacing;
    private double SpanLength(int count, double size) => count * size + (count - 1) * Spacing;
    private static bool IsPositiveFinite(double value) => value > 0 && double.IsFinite(value);

    private readonly record struct CellRect(long Minor, long Major, int MinorSpan, int MajorSpan)
    {
        public long MinorEnd => Minor + MinorSpan;
        public long MajorEnd => Major + MajorSpan;
    }
}
