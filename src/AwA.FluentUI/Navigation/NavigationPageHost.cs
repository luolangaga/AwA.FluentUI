using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.FluentUI;

/// <summary>Composition-only two-page outlet shared by Frame and Gallery. The old page remains
/// mounted only through its outro, with hit testing and accessibility disabled.</summary>
internal sealed partial class NavigationPageHost : Component
{
    public object PageKey { get; set; } = "";
    public Node? Content { get; set; }
    public NavigationTransition Effect { get; set; } = NavigationTransition.Suppress;
    public bool Backward { get; set; }

    object? _key;
    Node? _current;
    (object Key, Node Content)? _outgoing;
    string _motion = "";
    int _epoch;
    UIClock? _fallbackClock;

    protected override void OnUnmount() => _fallbackClock = null;

    protected override Node Build()
    {
        bool reduce = Root?.Host is { } host &&
            (host.Pipeline.StyleEngine.Environment.Media.PrefersReducedMotion
            || host.Window.GetFeature<IReducedMotionPreference>()?.PrefersReducedMotion == true);
        if (!Equals(_key, PageKey))
        {
            _motion = _key is null || reduce ? "" : Effect switch
            {
                NavigationTransition.Entrance => "entrance",
                NavigationTransition.DrillIn => "drill",
                NavigationTransition.SlideLeft => "slide-right",
                NavigationTransition.SlideRight => "slide-left",
                NavigationTransition.SlideUp => "slide-up",
                NavigationTransition.Common => "common",
                NavigationTransition.Continuum => "continuum",
                _ => "",
            };
            _outgoing = _motion.Length != 0 && _key is { } oldKey && _current is { } retired
                ? (oldKey, retired) : null;
            _key = PageKey;
            _epoch++;
        }
        _current = Content;

        var epoch = _epoch;
        UseEffect(() =>
        {
            if (_outgoing is null) return null;
            var clock = Root?.Clock ?? _fallbackClock;
            if (clock is null && Root?.Host?.Dispatcher is { } dispatcher)
                clock = _fallbackClock = UIClock.CreateSystem(dispatcher);
            // Keep the old page inert until the outgoing storyboard ends.
            int deadline = _motion switch { "common" => 165, "continuum" => 280, "slide-up" => 280, _ => 185 };
            var timer = clock?.Schedule(TimeSpan.FromMilliseconds(deadline), () => ClearOutgoing(epoch));
            return timer is null ? null : timer.Dispose;
        }, epoch);

        return new Div
        {
            Class = "fw-page-deck",
            Children = [
                new Div
                {
                    Key = PageKey,
                    Class = "fw-page-layer fw-page-current" + (reduce ? "" : MotionClass()),
                    Children = Content is null ? [] : [Content],
                },
                !reduce && _outgoing is { } old ? new Div
                {
                    Key = old.Key,
                    Class = "fw-page-layer fw-page-exit" + MotionClass(),
                    Attributes =
                    {
                        ["inert"] = "", ["aria-hidden"] = "true",
                    },
                    Children = [old.Content],
                } : null,
            ]
        };
    }

    string MotionClass() => _motion.Length == 0 ? "" : $" fw-page-{_motion}" + (Backward ? " fw-page-back" : "");

    void ClearOutgoing(int epoch)
    {
        if (epoch != _epoch || _outgoing is null) return;
        _outgoing = null;
        Invalidate();
    }
}
