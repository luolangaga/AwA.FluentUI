using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class SwipeCrossAcceptanceFixture : Component
{
    readonly Ref<Element> _surface = new();
    readonly SwipeControl _swipe;
    readonly State<string> _status = new("Tray None; replay 0");
    IDisposable? _next;
    int _passes;
    int _step;
    readonly List<string> _trace = [];
    Point _origin;
    static readonly int[] Travel = [0, -24, -60, -120, -180, -245];

    public SwipeCrossAcceptanceFixture()
    {
        _swipe = SwipeRevealAcceptanceFixture.CreateSurface(_surface);
        _swipe.RightItems = [new SwipeItem("Archive right", () => { })];
    }

    void Replay()
    {
        if (_next is not null || Root?.Clock is not { } clock) return;
        _step = 0;
        _trace.Clear();
        _next = clock.Schedule(TimeSpan.FromMilliseconds(430), Step);
    }

    void Step()
    {
        _next = null;
        if (Root is not { Clock: { } clock } root || _surface.Current is not { IsRendered: true } surface ||
            !ReferenceEquals(root, surface.Root)) return;
        var face = surface.Children.FirstOrDefault(e => e.ClassName.Split(' ').Contains("fl-swipe-face"));
        if (face is null || !ReferenceEquals(face.Root, root)) return;
        if (_step == 0)
        {
            // Choose the visible face, not the exposed action tray.
            var card = surface.GetBoundingClientRect();
            var front = face.GetBoundingClientRect();
            var right = Math.Min(card.Right, front.Right);
            var left = Math.Max(card.Left, front.Left);
            _origin = new Point((left + right) / 2, card.Center.Y);
        }
        var type = _step == 0 ? RawPointerEventType.Down : _step < Travel.Length ? RawPointerEventType.Move : RawPointerEventType.Up;
        var buttons = type == RawPointerEventType.Up ? PointerButtons.None : PointerButtons.Left;
        var changed = type == RawPointerEventType.Move ? PointerButtons.None : PointerButtons.Left;
        var point = new Point(_origin.X + Travel[Math.Min(_step, Travel.Length - 1)], _origin.Y);
        root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 7400 + _passes, point,
            changedButton: changed, buttons: buttons, modifiers: KeyModifiers.None, timestamp: clock.Now));
        _trace.Add($"{type}:{face.HasPointerCapture(7400 + _passes)}:{face.GetBoundingClientRect().X:F1}");
        if (type == RawPointerEventType.Up)
        {
            _status.Value = $"Tray {_swipe.OpenSide}; replay {++_passes}";
            return;
        }
        _step++;
        _next = clock.Schedule(TimeSpan.FromMilliseconds(45), Step);
    }

    protected override void OnUnmount() => _next?.Dispose();

    protected override Node Build() => new Div
    {
        Style = "display:flex;flex-direction:column;align-items:flex-start;gap:12px;",
        Children =
        [
            _swipe,
            new Div
            {
                Style = "display:flex;gap:8px;",
                Children =
                [
                    new Button("Open left tray")
                    {
                        OnClick = _ =>
                        {
                            _swipe.Open(SwipeSide.Left);
                            _status.Value = $"Tray {_swipe.OpenSide}; replay {_passes}";
                        }
                    },
                    new Button("Replay leftward drag") { OnClick = _ => Replay() },
                ],
            },
            new Text(_status.Value) { Role = Role.Text },
            new Text("Trace: " + string.Join(" ", _trace)) { Role = Role.Text },
        ],
    };
}
