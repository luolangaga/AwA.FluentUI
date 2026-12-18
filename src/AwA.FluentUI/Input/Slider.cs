using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.FluentUI;

public enum TickPlacement { None, TopLeft, BottomRight, Outside, Inline }
public enum SliderSnapsTo { StepValues, Ticks }

/// <summary>Single-value slider using AwAUI's native track, drag capture and value scale.</summary>
public sealed partial class Slider : FluentInput
{
    readonly SliderBehavior _behavior = new();
    public string? Header { get; set; }
    public double Minimum { get; set; }
    public double Maximum { get; set; } = 100;
    public double SmallChange { get; set; } = 1;
    public double LargeChange { get; set; } = 10;
    public double StepFrequency { get; set; } = 1;
    public double TickFrequency { get; set; }
    public TickPlacement TickPlacement { get; set; }
    public SliderSnapsTo SnapsTo { get; set; }
    public Orientation Orientation { get; set; } = Orientation.Horizontal;
    public bool IsDirectionReversed { get; set; }
    public bool IsReadOnly { get; set; }
    public double? Value { get; set; }
    public double? DefaultValue { get; set; }
    public Action<double>? ValueChanged { get; set; }
    public Action<double>? ValueCommitted { get; set; }
    public bool IsThumbToolTipEnabled { get; set; } = true;
    public Func<double, string>? ThumbToolTipValueConverter { get; set; }

    int _buildCount;
    internal int BuildCount => _buildCount;

    protected override Node Build()
    {
        _buildCount++;
        bool vertical = Orientation == Orientation.Vertical;
        double step = SnapsTo == SliderSnapsTo.Ticks && TickFrequency > 0 ? TickFrequency : StepFrequency;
        var root = Apply(new UIButton { Disabled = !IsEnabled, OnKeyDown = KeyDown },
            vertical ? "fw-input-slider fw-slider-vertical" : "fw-input-slider");
        root.AriaLabel ??= Header;
        // The behaviour moves the thumb through style overrides, and the pipeline does not repaint an
        // updated override on a live element, so the slider is rebuilt while it is dragged.
        var parts = _behavior.Attach(root, Minimum, Maximum, step, Value, DefaultValue, ValueChanged,
            formatValueText: ThumbToolTipValueConverter, readOnly: IsReadOnly, orientation: Orientation,
            inverted: IsDirectionReversed, onValueCommit: ValueCommitted);
        parts.Track.Class = "fw-slider-track";
        parts.Range.Class = "fw-slider-fill";
        if (!vertical)
        {
            // The padded rail owns thumb travel and input. Only the fill paint extends to
            // the control edge, including when the native behavior reverses the anchor.
            parts.Range.Attributes["data-fw-fill-edge"] =
                parts.Range.Style.Text?.StartsWith("left: auto", StringComparison.Ordinal) == true ? "right" : "left";
        }
        parts.Thumb.Class = "fw-slider-thumb";
        parts.Thumb.Children.Add(new Div { Class = "fw-slider-dot" });
        if (IsThumbToolTipEnabled)
        {
            double current = Math.Clamp(_behavior.CurrentValue, Minimum, Maximum);
            string text = ThumbToolTipValueConverter?.Invoke(current) ?? current.ToString("0.########");
            parts.Thumb.Children.Add(new Div { Class = "fw-slider-tip", Children = [new Text(text)] });
        }
        if (TickPlacement != TickPlacement.None && TickFrequency > 0 && Maximum > Minimum)
            AddTicks(parts.Track, vertical);
        UseEffect(_behavior.CommitAvailability, IsEnabled, IsReadOnly);
        return WithHeader(Header, root);
    }
    void KeyDown(KeyEvent e)
    {
        if (!IsEnabled || IsReadOnly || e.HasPrimaryModifier) return;
        double delta = e.Key switch
        {
            "PageUp" => LargeChange, "PageDown" => -LargeChange,
            "ArrowRight" or "ArrowUp" when SmallChange != StepFrequency => SmallChange,
            "ArrowLeft" or "ArrowDown" when SmallChange != StepFrequency => -SmallChange,
            _ => 0,
        };
        if (delta == 0) return;
        e.PreventDefault();
        double next = Math.Clamp(_behavior.CurrentValue + (IsDirectionReversed ? -delta : delta), Minimum, Maximum);
        _behavior.SetCurrentValue(next);
        ValueCommitted?.Invoke(next);
    }

    void AddTicks(Div track, bool vertical)
    {
        double count = (Maximum - Minimum) / TickFrequency;
        if (!double.IsFinite(count) || count <= 0) return;
        // Bound the visual tree independently of pointer precision for tiny increments.
        double skip = Math.Max(1, Math.Ceiling(count / 999));
        for (int i = 0; i * skip <= count; i++)
        {
            double ratio = i * skip / count;
            if (IsDirectionReversed) ratio = 1 - ratio;
            string offset = FormattableString.Invariant($"{(vertical ? "bottom" : "left")}:{ratio * 100:0.######}%;");
            void Add(string side) => track.Children.Add(new Div { Class = "fw-slider-tick " + side, Style = offset });
            if (TickPlacement is TickPlacement.TopLeft or TickPlacement.Outside) Add("fw-before");
            if (TickPlacement is TickPlacement.BottomRight or TickPlacement.Outside) Add("fw-after");
            if (TickPlacement == TickPlacement.Inline) Add("fw-inline");
        }
    }
}
