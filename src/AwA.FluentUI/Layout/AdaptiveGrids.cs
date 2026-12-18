using System.Collections;
using System.Runtime.CompilerServices;
using AwAUI.Controls.Primitives;
using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>Measure available space after layout. Rebuild only when the number of lanes changes.</summary>
public abstract partial class AdaptiveGrid : LayoutControl
{
    private readonly Ref<Element> _viewport = new();
    private int _lanes = 1;

    public double ItemWidth { get; set; } = 96;
    public double ItemHeight { get; set; } = 48;
    public double Spacing { get; set; }
    public int MaximumRowsOrColumns { get; set; }
    protected virtual bool FillColumns => false;
    protected int Lanes => _lanes;
    protected Ref<Element> Viewport => Ref ?? _viewport;

    protected override void OnMount()
    {
        if (Root is { } root) root.LayoutCompleted += Measure;
    }

    protected override void OnUnmount()
    {
        if (Root is { } root) root.LayoutCompleted -= Measure;
    }

    private void Measure(UIRoot root)
    {
        if (Viewport.Current is not { IsRendered: true } viewport) return;
        var bounds = viewport.BoundingRect;
        var available = (FillColumns ? bounds.Height : bounds.Width) - 2 * ((Padding ?? 0) + (BorderThickness ?? 0));
        var size = FillColumns ? ItemHeight : ItemWidth;
        var limit = MaximumRowsOrColumns > 0 ? MaximumRowsOrColumns : int.MaxValue;
        var count = (int)Math.Clamp(Math.Floor((available + Spacing) / (size + Spacing)), 1, limit);
        if (count == _lanes) return;
        _lanes = count;
        InvalidateFromLayout();
    }

    protected void ValidateSizes()
    {
        if (!(ItemWidth > 0 && double.IsFinite(ItemWidth))) throw new ArgumentOutOfRangeException(nameof(ItemWidth));
        if (!(ItemHeight > 0 && double.IsFinite(ItemHeight))) throw new ArgumentOutOfRangeException(nameof(ItemHeight));
        if (!(Spacing >= 0 && double.IsFinite(Spacing))) throw new ArgumentOutOfRangeException(nameof(Spacing));
    }
}

/// <summary>Tiles use integer spans. A vertical flow needs a constrained height.</summary>
public sealed partial class VariableSizedWrapGrid : AdaptiveGrid
{
    private sealed record SpanSize(int Rows, int Columns);
    private static readonly ConditionalWeakTable<Node, SpanSize> Spans = new();

    public VariableSizedWrapGrid(params Node[] children) => Children = new NodeList(children);
    public NodeList Children { get; set; }
    public Orientation Orientation { get; set; } = Orientation.Horizontal;
    protected override bool FillColumns => Orientation == Orientation.Vertical;

    public static T SetSpan<T>(T child, int rows = 1, int columns = 1) where T : Node
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(rows, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(columns, 1);
        Spans.AddOrUpdate(child, new SpanSize(rows, columns));
        return child;
    }

    protected override Node Build()
    {
        ValidateSizes();
        var tracks = FillColumns
            ? $"grid-auto-flow:column dense;grid-template-rows:repeat({Lanes},{Length(ItemHeight)});"
            : $"grid-auto-flow:row dense;grid-template-columns:repeat({Lanes},{Length(ItemWidth)});";
        var root = Apply(new Div
        {
            Style = "display:grid;align-content:start;justify-content:start;" + tracks
                + $"grid-auto-rows:{Length(ItemHeight)};grid-auto-columns:{Length(ItemWidth)};gap:{Length(Spacing)};"
                + LayoutStyle()
        }, "fl-variable-wrap-grid");
        root.Ref = Viewport;
        foreach (var child in Children)
        {
            var (rows, columns) = Spans.TryGetValue(child, out var span) ? (span.Rows, span.Columns) : (1, 1);
            if (FillColumns) rows = Math.Min(rows, Lanes);
            else columns = Math.Min(columns, Lanes);
            root.Children.Add(new Div
            {
                Key = child.Key, Children = [child],
                Style = $"display:grid;grid-row:span {rows};grid-column:span {columns};"
            });
        }
        return root;
    }
}

/// <summary>Virtualizes fixed-height rows. ItemWidth is the minimum desired column width.</summary>
public sealed partial class VirtualizingUniformGrid : AdaptiveGrid
{
    public VirtualizingUniformGrid() => Height = 240;
    public IList? ItemsSource { get; set; }
    public Func<object?, Node>? ItemTemplate { get; set; }
    public Func<object?, object>? ItemKey { get; set; }
    public int Overscan { get; set; } = 2;
    public ScrollController? ScrollController { get; set; }
    public Action<object?>? OnSelect { get; set; }

    protected override Node Build()
    {
        ValidateSizes();
        var repeater = Host(new AwAUI.Controls.ItemsRepeater
        {
            Lanes = Lanes, ItemHeight = ItemHeight, RowGap = Spacing, ColumnGap = Spacing,
            Overscan = Overscan, ScrollController = ScrollController, ItemsSource = ItemsSource,
            ItemKey = ItemKey, ItemTemplate = OnSelect is null ? ItemTemplate : SelectableItem
        });
        repeater.Ref = Viewport;
        return repeater;
    }

    private Node SelectableItem(object? value) => new AwAUI.Controls.Button
    {
        Children = [ItemTemplate?.Invoke(value) ?? Node.From(value)],
        Style = "width:100%;height:100%;", OnClick = _ => OnSelect?.Invoke(value)
    };
}
