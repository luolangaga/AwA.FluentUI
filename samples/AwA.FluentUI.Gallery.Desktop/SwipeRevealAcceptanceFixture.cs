using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class SwipeRevealAcceptanceFixture : Component
{
    private readonly Ref<Element> _surface = new();
    private readonly Ref<Element> _outside = new();
    private int _outsideClicks;
    private readonly SwipeControl _swipe;
    private readonly State<string> _status = new("Swipe reveal: ready");
    private IDisposable? _next;
    private long _pointer;
    private Point _origin;
    private bool _down;
    private int _step;
    private static readonly int[] Offsets = [0, 12, 28, 48, 68, 84, 102, 120, 140, 160];

    public SwipeRevealAcceptanceFixture(bool contrastDiagnostic) => _swipe = CreateSurface(_surface, contrastDiagnostic);

    internal static SwipeControl CreateSurface(Ref<Element>? elementRef = null, bool contrastDiagnostic = false) => new()
    {
        Ref = elementRef,
        AriaLabel = "Swipe face parity",
        Style = "box-sizing:border-box;width:500px;height:68px;border:1px solid #FBFBFB;",
        LeftItems =
        [
            new SwipeItem("Accept", () => { }, contrastDiagnostic ? "var(--aw-accent)" : null, contrastDiagnostic ? "var(--aw-accent-text)" : null) { IconSource = new FontIconSource("\uE8FB") },
            new SwipeItem("Flag", () => { }, contrastDiagnostic ? "var(--aw-accent)" : null, contrastDiagnostic ? "var(--aw-accent-text)" : null) { IconSource = new FontIconSource("\uE7C1") },
        ],
        Content = new Div
        {
            Style = "width:100%;height:66px;display:flex;align-items:center;justify-content:center;font-size:14px;",
            Children = [new Text("Swipe Right") { Role = Role.Text }],
        },
    };

    private void Replay()
    {
        if (_next is not null || _down || Root?.Clock is not { } clock) return;
        _swipe.Close();
        _status.Value = "Swipe reveal: scheduled";
        _step = 0;
        _pointer = 7100 + (_pointer < 7100 ? 0 : (_pointer - 7100 + 1) % 100);
        _next = clock.Schedule(TimeSpan.FromMilliseconds(375), Advance);
    }

    private void Advance()
    {
        _next = null;
        if (Root is not { Clock: { } clock } root ||
            _surface.Current is not { IsRendered: true } surface ||
            !ReferenceEquals(root, surface.Root)) return;
        if (_step == 0)
        {
            var bounds = surface.GetBoundingClientRect();
            _origin = new Point(bounds.Left + 110, bounds.Center.Y);
            _down = true;
            Dispatch(root, RawPointerEventType.Down, 0);
        }
        else if (_step < Offsets.Length)
        {
            Dispatch(root, RawPointerEventType.Move, Offsets[_step]);
        }
        else
        {
            Dispatch(root, RawPointerEventType.Up, Offsets[^1]);
            _down = false;
            _status.Value = _swipe.OpenSide == SwipeSide.Left ? "Swipe reveal: left committed" : "Swipe reveal: not committed";
            return;
        }
        _step++;
        _next = clock.Schedule(TimeSpan.FromMilliseconds(50), Advance);
    }

    private void Dispatch(UIRoot root, RawPointerEventType type, int offset)
    {
        var changed = type is RawPointerEventType.Down or RawPointerEventType.Up ? PointerButtons.Left : PointerButtons.None;
        var held = type is RawPointerEventType.Down or RawPointerEventType.Move ? PointerButtons.Left : PointerButtons.None;
        root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, _pointer,
            new Point(_origin.X + offset, _origin.Y), changed, held, KeyModifiers.None, root.Clock?.Now ?? TimeSpan.Zero));
    }

    private void ReplayOutsidePress()
    {
        if (Root is not { } root || _outside.Current is not { IsRendered: true } outside ||
            !ReferenceEquals(root, outside.Root)) return;
        var position = outside.GetBoundingClientRect().Center;
        var now = root.Clock?.Now ?? TimeSpan.Zero;
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 7210,
            position, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, now));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 7210,
            position, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, now + TimeSpan.FromMilliseconds(1)));
    }

    protected override void OnUnmount()
    {
        _next?.Dispose();
        _next = null;
        if (_down && Root is { } root)
            Dispatch(root, RawPointerEventType.Cancel, Offsets[Math.Min(_step, Offsets.Length - 1)]);
        _down = false;
    }

    protected override Node Build() => new Div
    {
        Style = "display:flex;flex-direction:column;align-items:flex-start;gap:12px;",
        Children =
        [
            _swipe,
            new Div
            {
                Style = "display:flex;flex-direction:row;gap:8px;",
                Children =
                [
                    new Button("Replay right swipe") { OnClick = _ => Replay() },
                    new Button("Replay outside press") { OnClick = _ => ReplayOutsidePress() },
                    new Button("Outside target")
                    {
                        Ref = _outside,
                        OnClick = _ => _status.Value = $"Outside clicks: {++_outsideClicks}; reveal {_swipe.OpenSide}"
                    },
                ],
            },
            new Text(_status.Value) { Role = Role.Text },
        ],
    };
}

