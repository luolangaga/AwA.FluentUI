using System.Globalization;
using AwAUI.Charts;

namespace AwA.FluentUI;

public enum ChartGridLines { None, Major, Minor }
public enum ChartDash { Solid, Dash, Dot, DashDot, DashDotDot }
public enum ChartMarker { Circle, Square, Diamond, Triangle, X, Plus, Asterisk, ShortDash, LongDash }
public enum ChartIntervalType { Auto, Day, Week, Month }
public enum ChartSortKey { Index, Value }
public enum ChartSortOrder { Ascending, Descending }
public enum ChartOrientation { Vertical, Horizontal }
public sealed record ChartPointStyle(string? Label = null, ChartMarker? MarkerShape = null, string? MarkerFill = null);
public sealed class Samples
{
    public IReadOnlyList<object?> ItemsSource { get; set; } = [];
    public Samples(params object?[] values) => ItemsSource = values;
}

public abstract class ChartAxis
{
    public string? Label { get; set; }
    public string? LabelFormat { get; set; }
    public ChartGridLines GridLines { get; set; }
    public bool IsVisible { get; set; } = true;
    public bool ShowTickLabels { get; set; } = true;
    public bool ShowTickMarks { get; set; } = true;
    public string? TickBrush { get; set; }
    public object? Minimum { get; set; }
    public object? Maximum { get; set; }
    public double Interval { get; set; }
    public double? Spacing { get; set; }

    internal double Number(object? input)
    {
        if (input is null) return double.NaN;
        if (input is DateTimeOffset dto) return dto.ToUnixTimeMilliseconds();
        if (input is DateTime date) return new DateTimeOffset(date.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(date, DateTimeKind.Utc) : date).ToUnixTimeMilliseconds();
        if (this is DateTimeAxis && input is string s && DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time)) return time.ToUnixTimeMilliseconds();
        return double.TryParse(Convert.ToString(input, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v) ? v : double.NaN;
    }

    internal string Format(double value, CultureInfo culture)
    {
        if (this is not DateTimeAxis) return value.ToString(LabelFormat ?? "#,0.######", culture);
        if (value is < -62135596800000 or > 253402300799999) return "";
        var date = DateTimeOffset.FromUnixTimeMilliseconds((long)value);
        return date.ToString(LabelFormat switch { "shortdate" => "d", "month day" => "MMMM d", null => "MMM d", _ => LabelFormat }, culture);
    }
}
public sealed class CategoryAxis : ChartAxis
{
    public ChartSortKey SortKey { get; set; }
    public ChartSortOrder SortOrder { get; set; }
}
public sealed class LinearAxis : ChartAxis { }
public sealed class DateTimeAxis : ChartAxis { public ChartIntervalType IntervalType { get; set; } }

public abstract class ChartSeries
{
    public string? Title { get; set; }
    public ChartAxis? XAxis { get; set; }
    public ChartAxis? YAxis { get; set; }
    public string? XAxisKey { get; set; }
    public string? YAxisKey { get; set; }
    public string? XValuesKey { get; set; }
    public string? YValuesKey { get; set; }
    public IReadOnlyList<object?> XValues { get; set; } = [];
    public IReadOnlyList<object?> YValues { get; set; } = [];
    public bool IsVisible { get; set; } = true;
    public string? Stroke { get; set; }
    public string? Fill { get; set; }
    public float StrokeThickness { get; set; } = 2;
    public ChartDash StrokeDashStyle { get; set; }
    public ChartMarker MarkerShape { get; set; }
    public string? DataMarkerBrush { get; set; }
    public string? DataLabelBrush { get; set; }
    public bool ShowDataMarkers { get; set; }
    public bool ShowDataLabels { get; set; }
    public IReadOnlyDictionary<int, ChartPointStyle>? PointStyles { get; set; }
}
public sealed class LineSeries : ChartSeries { }
public sealed class AreaSeries : ChartSeries { }
public sealed class BarSeries : ChartSeries { public ChartOrientation Orientation { get; set; } }

// A scale is shared by all series bound to the same axis. Categories are sorted after aggregating all their values.
internal sealed class PlotScale(ChartAxis axis)
{
    const double Day = 86400000;
    readonly Dictionary<string, double> _totals = [];
    readonly Dictionary<string, int> _indices = [];
    readonly LinearChartAxisScale _scale = new();
    double _min = double.PositiveInfinity, _max = double.NegativeInfinity;
    public ChartAxis Axis => axis;
    public int CategoryCount => _totals.Count;
    public int Bars { get; set; }
    public float Baseline => Pixel(Math.Clamp(0, _scale.DomainMin, _scale.DomainMax));
    public float Pixel(double value) => _scale.DataToPixel(value);
    public double Read(object? value) => axis is CategoryAxis ? _indices[value?.ToString() ?? ""] : axis.Number(value);
    public void Include(object? value, double weight = 0)
    {
        if (axis is CategoryAxis)
        {
            var key = value?.ToString() ?? "";
            _totals[key] = _totals.GetValueOrDefault(key) + (double.IsFinite(weight) ? weight : 0);
        }
        else if (axis.Number(value) is var number && double.IsFinite(number))
        {
            _min = Math.Min(number, _min); _max = Math.Max(number, _max);
        }
    }

    public void Arrange(float start, float end)
    {
        if (axis is CategoryAxis category)
        {
            IEnumerable<string> labels = _totals.Keys;
            if (category.SortKey == ChartSortKey.Value) labels = labels.OrderBy(l => _totals[l]);
            if (category.SortOrder == ChartSortOrder.Descending) labels = labels.Reverse();
            foreach (var label in labels) _indices[label] = _indices.Count;
            double pad = Bars > 0 || _indices.Count <= 1 ? .5 : 0;
            _min = -pad; _max = Math.Max(0, _indices.Count - 1) + pad;
        }
        else
        {
            if (!double.IsFinite(_min)) { _min = 0; _max = 1; }
            var low = axis.Number(axis.Minimum); var high = axis.Number(axis.Maximum);
            if (double.IsFinite(low)) _min = low;
            if (double.IsFinite(high)) _max = high;
            if (_min >= _max)
            {
                var delta = axis is DateTimeAxis ? Day : Math.Max(Math.Abs(_min) / 10, 1);
                if (double.IsFinite(high) && !double.IsFinite(low)) _min = _max - delta;
                else _max = _min + delta;
            }
        }
        _scale.DomainMin = _min; _scale.DomainMax = _max;
        _scale.RangeStart = start; _scale.RangeEnd = end;
    }

    public IEnumerable<ChartTick> Ticks(bool horizontal, CultureInfo culture)
    {
        float length = Math.Abs(_scale.RangeEnd - _scale.RangeStart);
        if (axis is CategoryAxis)
        {
            int skip = Math.Max(1, (int)Math.Ceiling(_indices.Count / Math.Max(1, length / (horizontal ? 58 : 22))));
            foreach (var (label, i) in _indices) if (i % skip == 0) yield return new ChartTick(i, Pixel(i), label);
            yield break;
        }
        double interval = axis.Spacing ?? axis.Interval;
        double amount = double.IsFinite(interval) && interval > 0 ? interval : 1;
        ChartTick Tick(double value) => new(value, Pixel(value), axis.Format(value, culture));
        if (axis is DateTimeAxis { IntervalType: ChartIntervalType.Month })
        {
            if (_min is < -62135596800000 or > 253402300799999) yield break;
            var start = DateTimeOffset.FromUnixTimeMilliseconds((long)_min);
            var month = new DateTimeOffset(start.Year, start.Month, 1, 0, 0, 0, TimeSpan.Zero);
            int stepMonths = (int)Math.Clamp(amount, 1, 120000);
            for (int i = 0; i < 64; i++)
            {
                long value = month.ToUnixTimeMilliseconds();
                if (value > _max) break;
                if (value >= _min) yield return Tick(value);
                if (stepMonths > (9999 - month.Year) * 12 + 12 - month.Month) break;
                month = month.AddMonths(stepMonths);
            }
            yield break;
        }
        double raw = (_max - _min) / Math.Max(2, Math.Floor(length / 65));
        double unit = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double nice = ((raw / unit) switch { < 1.5 => 1, < 3 => 2, < 7 => 5, _ => 10 }) * unit;
        double step = axis switch
        {
            DateTimeAxis { IntervalType: ChartIntervalType.Week } => 7 * Day * amount,
            DateTimeAxis { IntervalType: ChartIntervalType.Day } => Day * amount,
            DateTimeAxis => Math.Max(Day, Math.Round(nice / Day) * Day),
            _ => interval > 0 ? interval : nice
        };
        if (!double.IsFinite(step) || step <= 0) yield break;
        double origin = axis is DateTimeAxis { IntervalType: ChartIntervalType.Week } ? 4 * Day : 0;
        double first = Math.Ceiling((_min - origin) / step - 1e-9);
        for (int i = 0; i < 64; i++)
        {
            double n = origin + (first + i) * step;
            if (n > _max + step * 1e-9) break;
            yield return Tick(n);
        }
    }
}
