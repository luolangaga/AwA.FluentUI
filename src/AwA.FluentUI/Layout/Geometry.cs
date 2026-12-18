using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>
/// A nonvisual shape description, like WinUI's Geometry objects. Coordinates are logical pixels in the
/// shape's own box; the shape paints the result without stretching it.
/// </summary>
public abstract class Geometry
{
    internal abstract VectorPath? Build(Rect bounds);
}

public sealed class LineGeometry(Point startPoint, Point endPoint) : Geometry
{
    public Point StartPoint { get; set; } = startPoint;
    public Point EndPoint { get; set; } = endPoint;

    internal override VectorPath? Build(Rect bounds)
    {
        var builder = new PathBuilder();
        builder.MoveTo(StartPoint).LineTo(EndPoint);
        return builder.ToPath();
    }
}

public sealed class RectangleGeometry(Rect rect, float radiusX = 0, float radiusY = 0) : Geometry
{
    public Rect Rect { get; set; } = rect;
    public float RadiusX { get; set; } = radiusX;
    public float RadiusY { get; set; } = radiusY;

    internal override VectorPath? Build(Rect bounds)
    {
        if (Rect.Width <= 0 || Rect.Height <= 0) return null;
        var radius = new Size(RadiusX, RadiusY);
        return VectorPath.FromRoundRect(new RoundRect(Rect, radius, radius, radius, radius));
    }
}

public sealed class EllipseGeometry(Point center, float radiusX, float radiusY) : Geometry
{
    public Point Center { get; set; } = center;
    public float RadiusX { get; set; } = radiusX;
    public float RadiusY { get; set; } = radiusY;

    internal override VectorPath? Build(Rect bounds)
        => RadiusX <= 0 || RadiusY <= 0 ? null
            : VectorPath.FromEllipse(new Rect(Center.X - RadiusX, Center.Y - RadiusY, RadiusX * 2, RadiusY * 2));
}

/// <summary>Combines several geometries into one path; FillRule decides how overlaps fill.</summary>
public sealed class GeometryGroup(params Geometry[] children) : Geometry
{
    public IReadOnlyList<Geometry> Children { get; set; } = children;
    public FillRule FillRule { get; set; }

    internal override VectorPath? Build(Rect bounds)
    {
        var builder = new PathBuilder { FillRule = FillRule };
        var any = false;
        foreach (var child in Children)
        {
            if (child.Build(bounds) is not { } path || path.IsEmpty) continue;
            Append(builder, path);
            any = true;
        }
        return any ? builder.ToPath() : null;
    }

    static void Append(PathBuilder builder, VectorPath path)
    {
        foreach (var (verb, points) in path.Segments())
        {
            switch (verb)
            {
                case PathVerb.Move: builder.MoveTo(points[0]); break;
                case PathVerb.Line: builder.LineTo(points[0]); break;
                case PathVerb.Quad: builder.QuadTo(points[0], points[1]); break;
                case PathVerb.Cubic: builder.CubicTo(points[0], points[1], points[2]); break;
                case PathVerb.Close: builder.Close(); break;
            }
        }
    }
}

/// <summary>A path described with SVG path data (<c>M</c>, <c>L</c>, <c>C</c>, <c>Q</c>, <c>A</c>, <c>Z</c>…).</summary>
public sealed class PathGeometry(string data) : Geometry
{
    public string Data { get; set; } = data;
    public FillRule FillRule { get; set; }

    internal override VectorPath? Build(Rect bounds)
    {
        var builder = new PathBuilder { FillRule = FillRule };
        return SvgPathReader.Read(Data, builder) ? builder.ToPath() : null;
    }
}

/// <summary>Paints a <see cref="Geometry"/>; the native counterpart of Path with Path.Data.</summary>
public sealed partial class GeometryShape(Geometry? data = null) : Shape
{
    public Geometry? Data { get; set; } = data;
    public FillRule FillRule { get; set; }

    protected override VectorPath? Geometry(Rect bounds)
    {
        if (Data is null) return null;
        if (Data is PathGeometry path) path.FillRule = FillRule;
        return Data.Build(bounds);
    }
}

/// <summary>Minimal SVG path-data reader for the subset WinUI geometry uses.</summary>
internal static class SvgPathReader
{
    public static bool Read(string? data, PathBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(data)) return false;
        var text = data.AsSpan();
        int i = 0;
        char command = '\0';
        Point current = default, start = default, lastControl = default;
        bool any = false;
        char lastCommand = '\0';
        while (i < text.Length)
        {
            Skip(text, ref i);
            if (i >= text.Length) break;
            if (char.IsLetter(text[i])) { command = text[i++]; }
            else if (command == '\0') return false;
            bool relative = char.IsLower(command);
            var op = char.ToUpperInvariant(command);
            switch (op)
            {
                case 'M':
                case 'L':
                {
                    if (!Number(text, ref i, out var x) || !Number(text, ref i, out var y)) return false;
                    var p = relative ? new Point(current.X + x, current.Y + y) : new Point(x, y);
                    if (op == 'M' && command == 'M') { builder.MoveTo(p); start = p; command = relative ? 'l' : 'L'; }
                    else if (op == 'M' && !any) { builder.MoveTo(p); start = p; }
                    else builder.LineTo(p);
                    current = p;
                    lastCommand = op;
                    break;
                }
                case 'H':
                {
                    if (!Number(text, ref i, out var x)) return false;
                    var p = new Point(relative ? current.X + x : x, current.Y);
                    builder.LineTo(p);
                    current = p;
                    break;
                }
                case 'V':
                {
                    if (!Number(text, ref i, out var y)) return false;
                    var p = new Point(current.X, relative ? current.Y + y : y);
                    builder.LineTo(p);
                    current = p;
                    break;
                }
                case 'C':
                {
                    if (!Number(text, ref i, out var x1) || !Number(text, ref i, out var y1) ||
                        !Number(text, ref i, out var x2) || !Number(text, ref i, out var y2) ||
                        !Number(text, ref i, out var x) || !Number(text, ref i, out var y)) return false;
                    var c1 = relative ? new Point(current.X + x1, current.Y + y1) : new Point(x1, y1);
                    var c2 = relative ? new Point(current.X + x2, current.Y + y2) : new Point(x2, y2);
                    var p = relative ? new Point(current.X + x, current.Y + y) : new Point(x, y);
                    builder.CubicTo(c1, c2, p);
                    lastControl = c2;
                    current = p;
                    lastCommand = 'C';
                    break;
                }
                case 'S':
                {
                    if (!Number(text, ref i, out var x2) || !Number(text, ref i, out var y2) ||
                        !Number(text, ref i, out var x) || !Number(text, ref i, out var y)) return false;
                    var c1 = lastCommand is 'C' or 'S' ? new Point(current.X * 2 - lastControl.X, current.Y * 2 - lastControl.Y) : current;
                    var c2 = relative ? new Point(current.X + x2, current.Y + y2) : new Point(x2, y2);
                    var p = relative ? new Point(current.X + x, current.Y + y) : new Point(x, y);
                    builder.CubicTo(c1, c2, p);
                    lastControl = c2;
                    current = p;
                    lastCommand = 'S';
                    break;
                }
                case 'Q':
                {
                    if (!Number(text, ref i, out var x1) || !Number(text, ref i, out var y1) ||
                        !Number(text, ref i, out var x) || !Number(text, ref i, out var y)) return false;
                    var c = relative ? new Point(current.X + x1, current.Y + y1) : new Point(x1, y1);
                    var p = relative ? new Point(current.X + x, current.Y + y) : new Point(x, y);
                    builder.QuadTo(c, p);
                    lastControl = c;
                    current = p;
                    lastCommand = 'Q';
                    break;
                }
                case 'T':
                {
                    if (!Number(text, ref i, out var x) || !Number(text, ref i, out var y)) return false;
                    var c = lastCommand is 'Q' or 'T' ? new Point(current.X * 2 - lastControl.X, current.Y * 2 - lastControl.Y) : current;
                    var p = relative ? new Point(current.X + x, current.Y + y) : new Point(x, y);
                    builder.QuadTo(c, p);
                    lastControl = c;
                    current = p;
                    lastCommand = 'T';
                    break;
                }
                case 'A':
                {
                    if (!Number(text, ref i, out var rx) || !Number(text, ref i, out var ry) ||
                        !Number(text, ref i, out var rotation) || !Flag(text, ref i, out var large) ||
                        !Flag(text, ref i, out var sweep) ||
                        !Number(text, ref i, out var x) || !Number(text, ref i, out var y)) return false;
                    var p = relative ? new Point(current.X + x, current.Y + y) : new Point(x, y);
                    ArcTo(builder, current, p, Math.Abs(rx), Math.Abs(ry), rotation, large, sweep);
                    current = p;
                    lastCommand = 'A';
                    break;
                }
                case 'Z':
                    builder.Close();
                    current = start;
                    lastCommand = 'Z';
                    break;
                default:
                    return false;
            }
            any = true;
        }
        return any;
    }

    /// <summary>Endpoint parameterization converted to cubic Béziers (SVG 1.1 F.6).</summary>
    static void ArcTo(PathBuilder builder, Point from, Point to, double rx, double ry, double rotation, bool large, bool sweep)
    {
        if (rx == 0 || ry == 0 || (from.X == to.X && from.Y == to.Y)) { builder.LineTo(to); return; }
        var phi = rotation * Math.PI / 180;
        var cos = Math.Cos(phi);
        var sin = Math.Sin(phi);
        var dx = (from.X - to.X) / 2;
        var dy = (from.Y - to.Y) / 2;
        var x1 = cos * dx + sin * dy;
        var y1 = -sin * dx + cos * dy;
        var lambda = (x1 * x1) / (rx * rx) + (y1 * y1) / (ry * ry);
        if (lambda > 1) { rx *= Math.Sqrt(lambda); ry *= Math.Sqrt(lambda); }
        var sign = large == sweep ? -1 : 1;
        var numerator = rx * rx * ry * ry - rx * rx * y1 * y1 - ry * ry * x1 * x1;
        var denominator = rx * rx * y1 * y1 + ry * ry * x1 * x1;
        var coef = denominator == 0 ? 0 : sign * Math.Sqrt(Math.Max(0, numerator / denominator));
        var cx1 = coef * rx * y1 / ry;
        var cy1 = -coef * ry * x1 / rx;
        var cx = cos * cx1 - sin * cy1 + (from.X + to.X) / 2;
        var cy = sin * cx1 + cos * cy1 + (from.Y + to.Y) / 2;
        double Angle(double ux, double uy, double vx, double vy)
        {
            var dot = ux * vx + uy * vy;
            var len = Math.Sqrt((ux * ux + uy * uy) * (vx * vx + vy * vy));
            var angle = Math.Acos(Math.Clamp(len == 0 ? 1 : dot / len, -1, 1));
            return ux * vy - uy * vx < 0 ? -angle : angle;
        }
        var startAngle = Angle(1, 0, (x1 - cx1) / rx, (y1 - cy1) / ry);
        var delta = Angle((x1 - cx1) / rx, (y1 - cy1) / ry, (-x1 - cx1) / rx, (-y1 - cy1) / ry);
        if (!sweep && delta > 0) delta -= 2 * Math.PI;
        else if (sweep && delta < 0) delta += 2 * Math.PI;
        Point At(double angle) => new(
            (float)(cx + rx * Math.Cos(angle) * cos - ry * Math.Sin(angle) * sin),
            (float)(cy + rx * Math.Cos(angle) * sin + ry * Math.Sin(angle) * cos));
        var segments = Math.Max(1, (int)Math.Ceiling(Math.Abs(delta) / (Math.PI / 2)));
        var step = delta / segments;
        var control = 4.0 / 3.0 * Math.Tan(step / 4);
        var angle2 = startAngle;
        for (int s = 0; s < segments; s++)
        {
            var next = angle2 + step;
            var p1 = At(angle2);
            var p2 = At(next);
            double D(double a) => -rx * Math.Sin(a) * cos - ry * Math.Cos(a) * sin;
            double E(double a) => -rx * Math.Sin(a) * sin + ry * Math.Cos(a) * cos;
            var c1 = new Point((float)(p1.X + control * D(angle2)), (float)(p1.Y + control * E(angle2)));
            var c2 = new Point((float)(p2.X - control * D(next)), (float)(p2.Y - control * E(next)));
            builder.CubicTo(c1, c2, p2);
            angle2 = next;
        }
    }

    static void Skip(ReadOnlySpan<char> text, ref int i)
    {
        while (i < text.Length && (char.IsWhiteSpace(text[i]) || text[i] == ',')) i++;
    }

    static bool Number(ReadOnlySpan<char> text, ref int i, out float value)
    {
        Skip(text, ref i);
        var start = i;
        if (i < text.Length && (text[i] == '+' || text[i] == '-')) i++;
        while (i < text.Length && char.IsDigit(text[i])) i++;
        if (i < text.Length && text[i] == '.') { i++; while (i < text.Length && char.IsDigit(text[i])) i++; }
        if (i < text.Length && (text[i] == 'e' || text[i] == 'E'))
        {
            i++;
            if (i < text.Length && (text[i] == '+' || text[i] == '-')) i++;
            while (i < text.Length && char.IsDigit(text[i])) i++;
        }
        return float.TryParse(text[start..i], NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    static bool Flag(ReadOnlySpan<char> text, ref int i, out bool value)
    {
        Skip(text, ref i);
        if (i >= text.Length || (text[i] != '0' && text[i] != '1')) { value = false; return false; }
        value = text[i++] == '1';
        return true;
    }
}
