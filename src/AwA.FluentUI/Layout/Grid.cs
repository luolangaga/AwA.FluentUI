using System.Globalization;
using System.Runtime.CompilerServices;
using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>A logical pixel size, Auto, or a proportional share of remaining space.</summary>
public readonly record struct GridLength
{
    private readonly string? _track;
    private GridLength(string track) => _track = track;
    public static GridLength Auto => default;
    public static GridLength Star(double weight = 1) => new(Format(weight) + "fr");
    public static GridLength Pixels(double value) => new(Format(value) + "px");
    internal string Track => _track ?? "auto";

    private static string Format(double value) => double.IsFinite(value) && value >= 0
        ? value.ToString(CultureInfo.InvariantCulture) : throw new ArgumentOutOfRangeException(nameof(value));

    public static GridLength Parse(string text)
    {
        text = text.Trim();
        if (text.Equals("Auto", StringComparison.OrdinalIgnoreCase)) return Auto;
        if (text == "*") return Star();
        var star = text.EndsWith('*');
        var number = star ? text[..^1] : text;
        if (!double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            throw new FormatException($"Expected Auto, a pixel length or a star length, got '{text}'.");
        return star ? Star(value) : Pixels(value);
    }

    public static implicit operator GridLength(double value) => Pixels(value);
    public static implicit operator GridLength(string text) => Parse(text);
}

public sealed partial class RowDefinition : Component
{
    public RowDefinition() { }
    public RowDefinition(GridLength height) => Height = height;
    public GridLength Height { get; set; } = GridLength.Star();
    protected override Node Build() => new Fragment();
}

public sealed partial class ColumnDefinition : Component
{
    public ColumnDefinition() { }
    public ColumnDefinition(GridLength width) => Width = width;
    public GridLength Width { get; set; } = GridLength.Star();
    protected override Node Build() => new Fragment();
}

public enum GridAxis { Rows, Columns }

/// <summary>Nonvisual declarations consumed by a parent Grid, in declaration order.</summary>
public partial class GridDefinitions : Component
{
    public GridDefinitions(GridAxis axis, params Node[] definitions)
    {
        Axis = axis;
        Children = new NodeList(definitions);
    }

    public GridAxis Axis { get; set; }
    public NodeList Children { get; set; }
    protected override Node Build() => new Fragment();

    internal IEnumerable<string> Tracks => Children.Select(node => (Axis, node) switch
    {
        (GridAxis.Rows, RowDefinition row) => row.Height.Track,
        (GridAxis.Columns, ColumnDefinition column) => column.Width.Track,
        _ => throw new ArgumentException($"A {node.GetType().Name} cannot define {Axis}.")
    });
}

public sealed partial class GridRowDefinitions : GridDefinitions
{
    public GridRowDefinitions(params RowDefinition[] rows) : base(GridAxis.Rows, rows) { }
    public static implicit operator GridRowDefinitions(string text) =>
        new(text.Split(',').Select((n, i) => new RowDefinition(n) { Key = i }).ToArray());
}

public sealed partial class GridColumnDefinitions : GridDefinitions
{
    public GridColumnDefinitions(params ColumnDefinition[] columns) : base(GridAxis.Columns, columns) { }
    public static implicit operator GridColumnDefinitions(string text) =>
        new(text.Split(',').Select((n, i) => new ColumnDefinition(n) { Key = i }).ToArray());
}

/// <summary>Zero-based placement. Children without a position share cell (0, 0).</summary>
public sealed partial class Grid : Panel
{
    private sealed record Cell(int Row, int Column, int RowSpan, int ColumnSpan);
    private static readonly ConditionalWeakTable<Node, Cell> Cells = new();

    public Grid(params Node[] children) : base(children) { }
    public GridRowDefinitions? RowDefinitions { get; set; }
    public GridColumnDefinitions? ColumnDefinitions { get; set; }
    public double RowSpacing { get; set; }
    public double ColumnSpacing { get; set; }

    public static T At<T>(T child, int row = 0, int column = 0, int rowSpan = 1, int columnSpan = 1) where T : Node
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfLessThan(rowSpan, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(columnSpan, 1);
        Cells.AddOrUpdate(child, new Cell(row, column, rowSpan, columnSpan));
        return child;
    }

    protected override Node Build()
    {
        var rows = new List<string>(RowDefinitions?.Tracks ?? []);
        var columns = new List<string>(ColumnDefinitions?.Tracks ?? []);
        var nodes = new NodeList(Children.Count);
        foreach (var child in Children)
        {
            switch (child)
            {
                case GridDefinitions group:
                    (group.Axis == GridAxis.Rows ? rows : columns).AddRange(group.Tracks);
                    continue;
                case RowDefinition row: rows.Add(row.Height.Track); continue;
                case ColumnDefinition column: columns.Add(column.Width.Track); continue;
            }
            var position = Cells.TryGetValue(child, out var p)
                ? FormattableString.Invariant($"grid-row:{p.Row + 1} / span {p.RowSpan};grid-column:{p.Column + 1} / span {p.ColumnSpan};")
                : "grid-row:1;grid-column:1;";
            nodes.Add(new Div
            {
                Key = child.Key, Children = [child],
                Style = position + "display:grid;min-width:0;min-height:0;"
            });
        }
        if (rows.Count == 0) rows.Add("1fr");
        if (columns.Count == 0) columns.Add("1fr");
        return Host(new AwAUI.Controls.Grid
        {
            RowDefinitions = string.Join(' ', rows), ColumnDefinitions = string.Join(' ', columns),
            RowSpacing = RowSpacing, ColumnSpacing = ColumnSpacing, Children = nodes
        });
    }
}
