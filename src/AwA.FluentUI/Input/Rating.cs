using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.FluentUI;

/// <summary>Star rating. A negative value denotes an unset rating. Fractions are clipped per glyph.</summary>
public sealed partial class Rating : FluentInput
{
    readonly ControllableState<double> _value = new();
    readonly State<int?> _preview = new((int?)null);
    Element? _capture;
    long _pointer;
    public double? Value { get; set; }
    public double DefaultValue { get; set; } = -1;
    public double PlaceholderValue { get; set; } = -1;
    public int InitialSetValue { get; set; } = 1;
    public int MaxRating { get; set; } = 5;
    public bool IsReadOnly { get; set; }
    public bool IsClearEnabled { get; set; } = true;
    public string? Caption { get; set; }
    public Action<double>? ValueChanged { get; set; }
    int _buildCount;
    internal int BuildCount => _buildCount;
    int Max => Math.Max(1, MaxRating);
    double Coerce(double value) => value < 0 || !double.IsFinite(value) ? -1 : Math.Clamp(value, 1, Max);

    protected override Node Build()
    {
        _buildCount++;
        double value = Coerce(_value.Sync(Value, DefaultValue, ValueChanged));
        int? preview = IsEnabled && !IsReadOnly ? _preview.Value : null;
        bool placeholder = value < 0 && PlaceholderValue >= 0;
        double display = preview ?? (placeholder ? Coerce(PlaceholderValue) : value);
        var slider = Apply(new UIButton
        {
            Role = Role.Slider, Disabled = !IsEnabled, OnKeyDown = KeyDown,
            OnPointerEnter = Preview, OnPointerMove = Preview,
            OnPointerLeave = _ => { if (_capture is null) _preview.Value = null; },
            OnPointerDown = e =>
            {
                if (!IsEnabled || IsReadOnly || !e.IsPrimary || e.Button is not (PointerButtons.Left or PointerButtons.None)) return;
                _capture = e.CurrentTarget;
                _pointer = e.PointerId;
                _capture?.SetPointerCapture(_pointer);
                Preview(e);
            },
            OnPointerUp = e =>
            {
                if (_capture is null || e.PointerId != _pointer) return;
                int next = StarAt(e);
                Release();
                if (IsEnabled && !IsReadOnly) Commit(next, true);
            },
            OnPointerCancel = e => { if (e.PointerId == _pointer) Release(); },
        }, "fw-input-rating");
        slider.AriaLabel ??= Caption;
        slider.Attributes["aria-valuemin"] = "0";
        slider.Attributes["aria-valuemax"] = Max.ToString(CultureInfo.InvariantCulture);
        slider.Attributes["aria-valuenow"] = Math.Max(0, value).ToString(CultureInfo.InvariantCulture);
        slider.Attributes["aria-readonly"] = IsReadOnly ? "true" : "false";
        slider.Attributes["data-state"] = preview.HasValue && value < 0 ? (placeholder ? "preview-placeholder" : "preview") : placeholder ? "placeholder" : "set";
        for (int i = 0; i < Max; i++)
        {
            var star = new Div { Class = "fw-star", Children = [new Text("\ue734")] };
            star.Attributes["aria-hidden"] = "true";
            double fraction = Math.Clamp(display - i, 0, 1);
            if (fraction > 0) star.Children.Add(new Div
            {
                Class = "fw-star-fill", Style = FormattableString.Invariant($"width:{fraction * 16:0.####}px;"),
                Children = [new Text("\ue735") { Style = "width:16px;flex-shrink:0;" }],
            });
            slider.Children.Add(star);
        }
        UseEffect(() => Release, IsEnabled, IsReadOnly);
        return string.IsNullOrEmpty(Caption) ? slider : new Div
        {
            Class = "fw-rating-row", Children = [slider, new Text(Caption) { Class = "fw-rating-caption" }],
        };
    }

    void Preview(PointerEvent e)
    {
        if (!IsEnabled || IsReadOnly || !e.IsPrimary || e.PointerType == PointerType.Touch && _capture is null) return;
        // Only the discrete star under the pointer matters; moving inside one star must not rebuild.
        var next = StarAt(e);
        if (_preview.Peek() != next) _preview.Value = next;
    }

    int StarAt(PointerEvent e)
    {
        if (e.CurrentTarget is not { } target || target.BoundingRect.Width <= 0) return 0;
        var point = e.Position;
        if (target.Root?.Pipeline is RenderPipeline pipeline && !pipeline.TryMapToElement(target, point, out point)) return 0;
        return Math.Clamp((int)Math.Ceiling((point.X - target.BoundingRect.Left) / target.BoundingRect.Width * Max), 0, Max);
    }

    void Release()
    {
        _capture?.ReleasePointerCapture(_pointer);
        _capture = null;
        _preview.Value = null;
    }

    void KeyDown(KeyEvent e)
    {
        if (!IsEnabled || IsReadOnly) return;
        double value = Coerce(_value.Value);
        int first = Math.Clamp(InitialSetValue, 1, Max);
        double? next = e.Key switch
        {
            "Home" => 0, "End" => Max,
            "ArrowDown" or "ArrowLeft" => value < 0 ? first : Math.Ceiling(value) - 1,
            "ArrowUp" or "ArrowRight" => value < 0 ? first : Math.Floor(value) + 1,
            _ => null,
        };
        if (!next.HasValue) return;
        e.PreventDefault();
        _preview.Value = null;
        Commit(next.Value, false);
    }

    void Commit(double next, bool pointer)
    {
        if (next <= 0 && _value.Value < 0) return;
        if (next <= 0 || pointer && next == Coerce(_value.Value) && IsClearEnabled)
            next = IsClearEnabled ? -1 : 1;
        _value.Set(Coerce(next));
    }
}
