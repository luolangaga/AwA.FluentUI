using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>Native vector shape, painted in its measured content box.</summary>
public abstract partial class Shape : LayoutControl
{
    public Color Fill { get; set; } = Color.Transparent;
    public Color Stroke { get; set; } = Color.Transparent;
    public float StrokeThickness { get; set; } = 1;

    protected override Node Build() => Apply(new PaintSurface(Draw)
    {
        Width = (float)(Width ?? 64), Height = (float)(Height ?? 64),
        Style = "display:block;" + LayoutStyle()
    }, "fl-shape");

    protected abstract VectorPath? Geometry(Rect bounds);

    private void Draw(DrawingContext context, Rect bounds)
    {
        var line = Stroke.IsTransparent || !(StrokeThickness > 0) ? 0 : StrokeThickness;
        var inset = line / 2;
        if (bounds.Width <= line || bounds.Height <= line) return;
        var path = Geometry(new Rect(bounds.X + inset, bounds.Y + inset, bounds.Width - line, bounds.Height - line));
        if (path is null || path.IsEmpty) return;
        if (!Fill.IsTransparent) context.FillPath(path, Fill);
        if (line > 0) context.StrokePath(path, Stroke, new Stroke(line, join: StrokeJoin.Round));
    }
}

public sealed partial class Rectangle : Shape
{
    public float RadiusX { get; set; }
    public float RadiusY { get; set; }

    protected override VectorPath Geometry(Rect bounds)
    {
        var radius = new Size(RadiusX, RadiusY);
        return VectorPath.FromRoundRect(new RoundRect(bounds, radius, radius, radius, radius));
    }
}

public sealed partial class Ellipse : Shape
{
    protected override VectorPath Geometry(Rect bounds) => VectorPath.FromEllipse(bounds);
}

public sealed partial class Polygon : Shape
{
    /// <summary>Vertices in local logical pixels, or fractions of the box if Normalized is true.</summary>
    public IReadOnlyList<Point> Points { get; set; } = [];
    public bool Normalized { get; set; }
    public FillRule FillRule { get; set; }

    protected override VectorPath? Geometry(Rect bounds)
    {
        if (Points.Count < 3) return null;
        Point Project(Point p) => new(bounds.Left + p.X * (Normalized ? bounds.Width : 1),
            bounds.Top + p.Y * (Normalized ? bounds.Height : 1));
        var builder = new PathBuilder { FillRule = FillRule };
        builder.MoveTo(Project(Points[0]));
        for (int i = 1; i < Points.Count; i++) builder.LineTo(Project(Points[i]));
        return builder.Close().ToPath();
    }
}
