using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using AwAUI.Text;
using UIText = AwAUI.UI.Text;
using UIButton = AwAUI.UI.Button;

namespace AwA.FluentUI;

/// <summary>Multi-series native plot using AwAUI chart scales and vector drawing. Select a legend item to toggle a series.</summary>
public sealed partial class Chart : Component
{
    static readonly string[] Palette = ["#0067c0", "#107c10", "#c239b3", "#d83b01", "#008575", "#6264a7"];
    static readonly Stroke Thin = new(1);
    readonly HashSet<ChartSeries> _hidden = [];
    public float Height { get; set; } = 320;
    public IReadOnlyDictionary<string, Samples> Data { get; set; } = new Dictionary<string, Samples>();
    public IReadOnlyDictionary<string, ChartAxis> Axes { get; set; } = new Dictionary<string, ChartAxis>();
    public IReadOnlyList<ChartSeries> Series { get; set; } = [];
    public ChartAxis XAxis { get; set; } = new LinearAxis();
    public ChartAxis YAxis { get; set; } = new LinearAxis { GridLines = ChartGridLines.Major };
    public bool ShowLegend { get; set; }
    public string? LegendTitle { get; set; }
    public string? Locale { get; set; }
    public string? AccessibleName { get; set; }
    public string? AccessibleDescription { get; set; }
    public Action<ChartSeries, bool>? SeriesVisibilityChanged { get; set; }
    public void Refresh() => Invalidate();
    public bool IsSeriesVisible(ChartSeries series) => series.IsVisible && !_hidden.Contains(series);
    public void ToggleSeries(ChartSeries series)
    {
        if (!series.IsVisible) return;
        if (!_hidden.Add(series)) _hidden.Remove(series);
        SeriesVisibilityChanged?.Invoke(series, IsSeriesVisible(series));
        Refresh();
    }

    protected override Node Build()
    {
        _hidden.RemoveWhere(s => !Series.Contains(s));
        var root = new Div { Style = "display:flex;flex-direction:column;width:100%;min-width:0;font-size:12px;color:var(--aw-text);" };
        root.Children.Add(new DrawingSurface(PaintChart)
        {
            AriaLabel = AccessibleName ?? "图表", Attributes = { ["aria-description"] = AccessibleDescription },
            Height = Height, Style = "width:100%;min-width:0;", AlwaysRepaint = true
        });
        if (!ShowLegend || !Series.Any(s => !string.IsNullOrEmpty(s.Title))) return root;
        var legend = new Div { Style = "display:flex;flex-direction:row;align-items:center;justify-content:center;flex-wrap:wrap;gap:12px;" };
        if (LegendTitle != null) legend.Children.Add(new UIText(LegendTitle) { Style = "font-weight:600;" });
        for (int i = 0; i < Series.Count; i++)
        {
            var s = Series[i];
            if (string.IsNullOrEmpty(s.Title)) continue;
            string color = s.Stroke ?? s.Fill ?? Palette[i % Palette.Length];
            legend.Children.Add(new UIButton
            {
                Class = "fl-media-tool", Style = "width:auto;height:28px;flex-direction:row;gap:5px;padding:0 4px;" + (IsSeriesVisible(s) ? "" : "opacity:.55;"),
                Disabled = !s.IsVisible, AriaLabel = s.Title, Attributes = { ["aria-pressed"] = IsSeriesVisible(s) ? "true" : "false" },
                OnClick = _ => ToggleSeries(s), Children = [new Div { Style = $"background:{color};width:10px;height:10px;border-radius:2px;" }, new UIText(s.Title)]
            });
        }
        root.Children.Add(legend);
        return root;
    }

    sealed record Row(ChartSeries Series, int Index, PlotScale X, PlotScale Y, int Band, IReadOnlyList<object?> Xs, IReadOnlyList<object?> Ys)
    {
        public object? XValue(int i) => Xs.Count == 0 ? i + 1 : i < Xs.Count ? Xs[i] : null;
    }

    static Color Brush(string? value, Color fallback) => Color.TryParse(value, out var c) ? c : fallback;
    void PaintChart(DrawingSurfacePaintContext context)
    {
        var culture = string.IsNullOrWhiteSpace(Locale) ? CultureInfo.CurrentCulture : CultureInfo.GetCultureInfo(Locale);
        var dc = context.DrawingContext;
        var box = context.ContentBox;
        var foreground = context.Style.Color.Value;
        var secondary = foreground.WithAlpha(foreground.A * .72f);
        var grid = Color.FromRgba(128, 128, 128, 96);
        var xs = new Dictionary<ChartAxis, PlotScale>();
        var ys = new Dictionary<ChartAxis, PlotScale>();
        var rows = new List<Row>();
        PlotScale Scale(Dictionary<ChartAxis, PlotScale> group, ChartAxis fallback, string? key)
        {
            var axis = key != null && Axes.TryGetValue(key, out var named) ? named : fallback;
            if (!group.TryGetValue(axis, out var scale)) group[axis] = scale = new PlotScale(axis);
            return scale;
        }
        IReadOnlyList<object?> Values(string? key, IReadOnlyList<object?> data) => key != null && Data.TryGetValue(key, out var named) ? named.ItemsSource : data;
        for (int i = 0; i < Series.Count; i++)
        {
            var s = Series[i];
            if (!IsSeriesVisible(s)) continue;
            var x = Scale(xs, s.XAxis ?? XAxis, s.XAxisKey);
            var y = Scale(ys, s.YAxis ?? YAxis, s.YAxisKey);
            var row = new Row(s, i, x, y, s is BarSeries ? x.Bars++ : 0, Values(s.XValuesKey, s.XValues), Values(s.YValuesKey, s.YValues));
            rows.Add(row);
            if (s is not LineSeries) y.Include(0);
            for (int j = 0; j < row.Ys.Count; j++)
            {
                x.Include(row.XValue(j), y.Axis.Number(row.Ys[j]));
                y.Include(row.Ys[j]);
            }
        }
        var primaryX = rows.FirstOrDefault()?.X ?? Scale(xs, XAxis, null);
        var primaryY = rows.FirstOrDefault()?.Y ?? Scale(ys, YAxis, null);
        bool horizontal = rows.Count != 0 && rows.All(r => r.Series is BarSeries { Orientation: ChartOrientation.Horizontal });
        var vertical = horizontal ? primaryX : primaryY;
        var bottom = horizontal ? primaryY : primaryX;
        float left = box.Left + Math.Min(box.Width / 3, !vertical.Axis.IsVisible ? 10 : vertical.Axis is CategoryAxis ? 96 : 64);
        float right = Math.Max(left + 1, box.Right - 18), top = box.Top + 18;
        float floor = Math.Max(top + 1, box.Bottom - (!bottom.Axis.IsVisible ? 12 : bottom.Axis.Label == null ? 39 : 56));
        foreach (var x in xs.Values) x.Arrange(horizontal ? top : left, horizontal ? floor : right);
        foreach (var y in ys.Values) y.Arrange(horizontal ? left : floor, horizontal ? right : top);
        Axis(vertical, false);
        Axis(bottom, true);
        foreach (var row in rows) DrawRow(row);

        void Label(string text, float x, float y, Color color, float align = .5f)
        {
            var style = new ParagraphStyle { TextStyle = new TextStyle { FontSize = 12, Color = color }, MaxLines = 1 };
            var layout = context.TextEngine.CreateLayout(text, style);
            layout.Paint(dc, new Point(x - layout.MaxIntrinsicWidth * align, y - 8));
        }
        void Axis(PlotScale scale, bool alongX)
        {
            var axis = scale.Axis;
            if (!axis.IsVisible) return;
            var color = Brush(axis.TickBrush, secondary);
            void GridLine(float p) => dc.DrawLine(alongX ? new(p, top) : new(left, p), alongX ? new(p, floor) : new(right, p), grid, Thin);
            float? previous = null;
            foreach (var tick in scale.Ticks(alongX, culture))
            {
                float p = tick.Position;
                if (axis.GridLines != ChartGridLines.None) GridLine(p);
                if (axis.GridLines == ChartGridLines.Minor && axis is not CategoryAxis && previous is float last) GridLine((p + last) / 2);
                previous = p;
                if (axis.ShowTickMarks) dc.DrawLine(alongX ? new(p, floor) : new(left - 4, p), alongX ? new(p, floor + 4) : new(left, p), color, Thin);
                if (axis.ShowTickLabels) Label(tick.Label, alongX ? p : left - 7, alongX ? floor + 17 : p, secondary, alongX ? .5f : 1);
            }
            dc.DrawLine(new(left, floor), alongX ? new(right, floor) : new(left, top), color, Thin);
            if (string.IsNullOrEmpty(axis.Label)) return;
            if (alongX) Label(axis.Label, (left + right) / 2, floor + 41, secondary);
            else
            {
                dc.Save(); dc.Translate(box.Left + 13, (top + floor) / 2); dc.Transform(Matrix3x2.CreateRotation(-MathF.PI / 2));
                Label(axis.Label, 0, 0, secondary); dc.Restore();
            }
        }
        void DrawRow(Row row)
        {
            var s = row.Series;
            var color = Brush(Palette[row.Index % Palette.Length], foreground);
            var line = Brush(s.Stroke, color);
            var fill = Brush(s.Fill, s is AreaSeries ? color.WithAlpha(.32f) : color);
            float[]? dashes = s.StrokeDashStyle switch { ChartDash.Dash => [8, 4], ChartDash.Dot => [1, 4], ChartDash.DashDot => [8, 4, 1, 4], ChartDash.DashDotDot => [8, 4, 1, 4, 1, 4], _ => null };
            var stroke = new Stroke(s.StrokeThickness, dashes: dashes);
            var baseline = row.Y.Baseline;
            var count = Math.Max(1, row.X.CategoryCount == 0 ? row.Ys.Count : row.X.CategoryCount);
            float band = (horizontal ? floor - top : right - left) * .72f / count / Math.Max(1, row.X.Bars);
            float offset = (row.Band - row.X.Bars * .5f) * band;
            var dots = new List<(int Index, Point Point, double Value)>();
            PathBuilder? path = null, area = null;
            float lastX = 0;
            void Finish()
            {
                if (area != null) { area.LineTo(lastX, baseline); area.Close(); dc.FillPath(area.ToPath(), fill); area = null; }
                if (path != null && s.StrokeThickness > 0) dc.StrokePath(path.ToPath(), line, stroke);
                path = null;
            }
            dc.Save(); dc.ClipRect(new Rect(left, top, right - left, floor - top));
            for (int i = 0; i < row.Ys.Count; i++)
            {
                var xv = row.X.Read(row.XValue(i)); var yv = row.Y.Read(row.Ys[i]);
                if (!double.IsFinite(xv) || !double.IsFinite(yv)) { Finish(); continue; }
                var x = row.X.Pixel(xv); var y = row.Y.Pixel(yv);
                if (!float.IsFinite(x) || !float.IsFinite(y)) { Finish(); continue; }
                if (s is BarSeries)
                {
                    dc.FillRect(horizontal ? new Rect(Math.Min(y, baseline), x + offset, Math.Abs(y - baseline), band)
                        : new Rect(x + offset, Math.Min(y, baseline), band, Math.Abs(y - baseline)), fill);
                    x += offset + band / 2;
                }
                else
                {
                    if (path == null)
                    {
                        path = new(); path.MoveTo(x, y);
                        if (s is AreaSeries) { area = new(); area.MoveTo(x, baseline); }
                    }
                    else path.LineTo(x, y);
                    area?.LineTo(x, y); lastX = x;
                }
                var p = horizontal ? new Point(y, x) : new Point(x, y);
                if (p.X >= left && p.X <= right && p.Y >= top && p.Y <= floor && (s.ShowDataMarkers || s.ShowDataLabels || s.PointStyles != null)) dots.Add((i, p, yv));
            }
            Finish(); dc.Restore();
            foreach (var (index, p, value) in dots)
            {
                var style = s.PointStyles?.GetValueOrDefault(index);
                if (s is not BarSeries && (s.ShowDataMarkers || style?.MarkerShape != null))
                    Marker(dc, p, style?.MarkerShape ?? s.MarkerShape, Brush(style?.MarkerFill ?? s.DataMarkerBrush, line));
                if (s.ShowDataLabels) Label(style?.Label ?? row.Y.Axis.Format(value, culture), horizontal ? p.X + 5 : p.X, horizontal ? p.Y : p.Y - 12, Brush(s.DataLabelBrush, foreground), horizontal ? 0 : .5f);
            }
        }
    }

    static void Marker(DrawingContext dc, Point p, ChartMarker shape, Color color)
    {
        var stroke = new Stroke(1.5f);
        void Line(float x, float y) => dc.DrawLine(new(p.X - x, p.Y - y), new(p.X + x, p.Y + y), color, stroke);
        switch (shape)
        {
            case ChartMarker.Square: dc.FillRect(new Rect(p.X - 4, p.Y - 4, 8, 8), color); break;
            case ChartMarker.Diamond:
            case ChartMarker.Triangle:
                var path = new PathBuilder(); path.MoveTo(p.X, p.Y - 4);
                float offset = shape == ChartMarker.Triangle ? 4 : 0;
                path.LineTo(p.X + 4, p.Y + offset);
                if (shape == ChartMarker.Diamond) path.LineTo(p.X, p.Y + 4);
                path.LineTo(p.X - 4, p.Y + offset); path.Close(); dc.FillPath(path.ToPath(), color); break;
            case ChartMarker.X: Line(4, 4); Line(4, -4); break;
            case ChartMarker.Asterisk: Line(4, 4); Line(4, -4); Line(0, 4); break;
            case ChartMarker.Plus: Line(4, 0); Line(0, 4); break;
            case ChartMarker.ShortDash: Line(2, 0); break;
            case ChartMarker.LongDash: Line(6, 0); break;
            default: dc.FillCircle(p, 4, color); break;
        }
    }
}
