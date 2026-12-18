using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.FluentUI.Shapes;

/// <summary>Straight line between two points.</summary>
public sealed partial class Line : Shape
{
    public Point StartPoint { get; set; }
    public Point EndPoint { get; set; } = new(64, 64);

    protected override VectorPath? Geometry(Rect bounds)
    {
        var builder = new PathBuilder();
        builder.MoveTo(StartPoint).LineTo(EndPoint);
        return builder.ToPath();
    }
}

/// <summary>Connected points that are not closed.</summary>
public sealed partial class Polyline : Shape
{
    public IReadOnlyList<Point> Points { get; set; } = [];

    protected override VectorPath? Geometry(Rect bounds)
    {
        if (Points.Count < 2) return null;
        var builder = new PathBuilder();
        builder.MoveTo(Points[0]);
        for (int i = 1; i < Points.Count; i++) builder.LineTo(Points[i]);
        return builder.ToPath();
    }
}

/// <summary>Filled or stroked path described with SVG path data.</summary>
public sealed partial class Path(string data = "") : Shape
{
    public string Data { get; set; } = data;
    public FillRule FillRule { get; set; }

    protected override VectorPath? Geometry(Rect bounds)
    {
        var builder = new PathBuilder { FillRule = FillRule };
        return SvgPathReader.Read(Data, builder) ? builder.ToPath() : null;
    }
}
