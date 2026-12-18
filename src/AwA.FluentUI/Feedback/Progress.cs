using System;
using System.Globalization;
using AwAUI.Controls;
using AwAUI.Svg;
using AwAUI.UI;
using static System.FormattableString;

namespace AwA.FluentUI;

/// <summary>Range coercion and accessibility shared by both Fluent progress visuals.</summary>
public abstract partial class ProgressIndicator : Control
{
    private double? _lastValue;
    public double Minimum { get; set; }
    public double Maximum { get; set; } = 100;
    public double Value { get; set; }
    public bool IsIndeterminate { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsTabStop { get; set; }
    public string? Foreground { get; set; }
    public string? Background { get; set; }
    public Action<double>? ValueChanged { get; set; }

    protected Div CreateRoot(string name, bool active, out double fraction)
    {
        double min = double.IsFinite(Minimum) ? Minimum : 0;
        double max = Math.Max(min, double.IsFinite(Maximum) ? Maximum : 100);
        double value = Math.Clamp(double.IsFinite(Value) ? Value : min, min, max);
        fraction = ProgressMath.Fraction(value, min, max);
        var root = Apply(new Div { Role = Role.ProgressBar, TabIndex = IsEnabled && IsTabStop ? 0 : null }, name);
        root.Attributes["aria-hidden"] = active ? null : "true";
        root.Attributes["aria-disabled"] = IsEnabled ? null : "true";
        root.Attributes["aria-busy"] = active && IsIndeterminate ? "true" : null;
        if (active && !IsIndeterminate)
        {
            root.Attributes["aria-valuemin"] = min.ToString(CultureInfo.InvariantCulture);
            root.Attributes["aria-valuemax"] = max.ToString(CultureInfo.InvariantCulture);
            root.Attributes["aria-valuenow"] = value.ToString(CultureInfo.InvariantCulture);
        }
        UseEffect(() =>
        {
            var previous = _lastValue;
            _lastValue = value;
            if (previous.HasValue && previous != value) ValueChanged?.Invoke(value);
            return null;
        }, value);
        return root;
    }
}


public sealed partial class ProgressBar : ProgressIndicator
{
    public bool ShowError { get; set; }
    public bool ShowPaused { get; set; }
    public int Height { get; set; } = 3;
    public int CornerRadius { get; set; } = 2;

    private double? _previousDeterminate;
    private double _repositionStart;
    private int _revision;

    protected override Node Build()
    {
        var root = CreateRoot("af-progress", true, out var fraction);
        var foreground = Foreground ?? "var(--ProgressBarForeground, var(--aw-accent, #0067c0))";
        var color = ShowError ? "var(--ProgressBarErrorForegroundColor, #c42b1c)"
            : ShowPaused ? "var(--ProgressBarPausedForegroundColor, #9d5d00)" : foreground;
        var radius = Math.Min(Math.Max(0, CornerRadius), Math.Max(1, Height) / 2d);
        var host = Root?.Host;
        bool reduceMotion = host?.Window.GetFeature<AwAUI.Platform.IReducedMotionPreference>()?.PrefersReducedMotion == true
            || host?.Pipeline.StyleEngine.Environment.Media.PrefersReducedMotion == true;
        bool busy = IsIndeterminate && !ShowPaused && !ShowError;
        var clip = new Div
        {
            Class = reduceMotion ? "af-progress-clip af-no-motion" : "af-progress-clip",
            Style = Invariant($"height:{Math.Max(1, Height)}px; --af-bar-radius:{radius}px; --af-bar-active:{foreground}; --af-bar-fill:{color};")
        };

        // WinUI hides the thin track in all indeterminate states, not just while moving.
        if (!IsIndeterminate)
            clip.Children.Add(new Div
            {
                Class = "af-progress-track",
                Style = $"background-color:{Background ?? "var(--ProgressBarBackground, #00000072)"};"
            });
        if (busy)
        {
            clip.Children.Add(new Div { Key = "first", Class = "af-progress-fill af-progress-first" });
            if (!reduceMotion) clip.Children.Add(new Div { Key = "second", Class = "af-progress-fill af-progress-second" });
        }
        else if (IsIndeterminate)
        {
            clip.Children.Add(new Div
            {
                Key = ShowError ? "indeterminate-error" : "indeterminate-paused",
                Class = "af-progress-fill af-progress-settle"
            });
        }
        else
        {
            // WinUI updates the width immediately and animates the start edge back to
            // zero. During a decrease the shorter pill can have a gap on its left.
            if (_previousDeterminate != fraction)
            {
                _repositionStart = _previousDeterminate is double old && !ShowPaused ? old - fraction : 0;
                _previousDeterminate = fraction;
                ++_revision;
            }
            var animate = !reduceMotion && !ShowPaused && fraction > 0 && _repositionStart != 0;
            clip.Children.Add(new Div
            {
                Key = $"indicator-{_revision}",
                Class = animate ? "af-progress-fill af-progress-reposition" : "af-progress-fill",
                Style = Invariant($"width:{100 * fraction:0.###}%; --af-bar-shift:{100 * _repositionStart:0.###}%;")
            });
        }
        if (IsIndeterminate)
        {
            _repositionStart = 0;
            _previousDeterminate = null;
        }
        root.Children.Add(clip);
        return root;
    }
}

public sealed partial class ProgressRing : ProgressIndicator
{
    public ProgressRing() => IsIndeterminate = true;
    public bool IsActive { get; set; } = true;
    public double Diameter { get; set; } = 32;
    public bool Animate { get; set; } = true;
    private double _start, _target, _displayed, _duration;
    private bool _running, _spinning;
    private TimeSpan _origin;
    // Native 60-DIP WGC sequence repeats about every 2,083 ms.
    private const double SpinPeriodMs = 125_000d / 60;

    // Source timeline from WinUIonWeb progressRuntime.ts, including the blank first frame.
    internal static double Trim(double progress) => progress switch
    {
        < 1d / 120 => 0,
        < .25 => .0001 + (progress - 1d / 120) * (.25 - .0001) * 120 / 29,
        < .75 => progress,
        < 118d / 120 => .75 + (progress - .75) * 26 / 28,
        < 119d / 120 => 29d / 30 + (progress - 118d / 120) * 4,
        _ => 1
    };

    protected override Node Build()
    {
        var root = CreateRoot("af-ring", IsActive, out var fraction);
        var host = Root?.Host;
        bool reduceMotion = host?.Window.GetFeature<AwAUI.Platform.IReducedMotionPreference>()?.PrefersReducedMotion == true
            || host?.Pipeline.StyleEngine.Environment.Media.PrefersReducedMotion == true;
        bool spin = IsActive && IsIndeterminate && Animate && !reduceMotion;
        bool grow = IsActive && !IsIndeterminate && Animate && !reduceMotion;
        var clock = Root?.Clock;
        UseEffect(() =>
        {
            bool increasing = grow && _running && fraction > _target;
            _start = increasing ? _displayed : fraction;
            _duration = increasing ? (fraction - _target) * 2000 : 0;
            _target = fraction;
            _running = grow;
            _spinning = spin;
            if (clock is null || (!spin && !increasing)) return null;
            _origin = clock.Now;
            IDisposable? next = null;
            void Frame()
            {
                Invalidate();
                if (spin || (clock.Now - _origin).TotalMilliseconds < _duration)
                    next = clock.Schedule(TimeSpan.FromMilliseconds(16), Frame);
            }
            next = clock.Schedule(TimeSpan.FromMilliseconds(16), Frame);
            return () => next?.Dispose();
        }, spin, grow, grow ? fraction : 0);

        var size = double.IsFinite(Diameter) ? Math.Clamp(Diameter, 16, 4096) : 32;
        var area = new Div { Style = Invariant($"position:relative;width:{size}px;height:{size}px;") };
        root.Children.Add(area);
        if (!IsActive) return root;
        var elapsed = Math.Max(0, ((clock?.Now ?? TimeSpan.Zero) - _origin).TotalMilliseconds);
        double rotation = -90, length;
        if (IsIndeterminate)
        {
            // Before the start effect runs, the root clock may already be far
            // from zero. Do not draw an arbitrary old phase in the first frame.
            double t = !spin ? .25 : _spinning ? (elapsed % SpinPeriodMs) / SpinPeriodMs : 0;
            rotation += t * 900 + Math.Max(0, t - .5) * 360;
            length = t < .5 ? t : 1 - t;
        }
        else
        {
            // A lower target cancels the previous growth even if the arc has
            // not reached the new value yet. There may be no later frame tick.
            if (!grow || !_running || fraction <= _displayed || fraction < _target) _displayed = fraction;
            else if (_target == fraction)
                _displayed = _duration > 0 ? _start + (_target - _start) * Math.Min(1, elapsed / _duration) : fraction;
            length = Trim(_displayed);
        }
        var radius = IsIndeterminate ? 43.8 : 44.25;
        var thickness = IsIndeterminate ? 9.25 : 8.296875;
        if (Background is { } background) area.Children.Add(Arc(size, radius, thickness, 1, 0, background));
        if (length > 0) area.Children.Add(Arc(size, radius, thickness, length, rotation, Foreground ?? "var(--ProgressRingForegroundThemeBrush, var(--aw-accent, #0067c0))"));
        return root;
    }

    private static Node Arc(double size, double radius, double width, double length, double angle, string color)
    {
        double perimeter = Math.Tau * radius;
        var markup = Invariant($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><circle cx='50' cy='50' r='{radius}' fill='none' stroke='currentColor' stroke-width='{width}' stroke-linecap='round' transform='rotate({angle:0.###} 50 50)' stroke-dasharray='{perimeter * length:0.###} {perimeter:0.###}'/></svg>");
        return new AwAUI.UI.Svg(SvgDocument.Parse(markup))
        {
            Width = (float)size, Height = (float)size,
            Style = $"position:absolute;left:0;top:0;color:{color};"
        };
    }
}
