using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class ComboChevronQueueAcceptanceFixture : Component
{
    readonly Ref<Element> _trigger = new();
    IDisposable? _pending;
    IDisposable? _release;

    void Replay()
    {
        _pending?.Dispose();
        _release?.Dispose();
        var clock = Root?.Clock;
        if (clock is null) return;
        // The isolated Windows recorder is started before invoking the local input replay.
        _pending = clock.Schedule(TimeSpan.FromMilliseconds(350), () =>
        {
            Dispatch(RawPointerEventType.Down);
            _release = clock.Schedule(TimeSpan.FromMilliseconds(30), () => Dispatch(RawPointerEventType.Cancel));
        });
    }

    void Dispatch(RawPointerEventType type)
    {
        if (_trigger.Current is not { } element || Root is not { } root || !ReferenceEquals(element.Root, root)) return;
        var buttons = type == RawPointerEventType.Down ? PointerButtons.Left : PointerButtons.None;
        root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 7,
            element.GetBoundingClientRect().Center, buttons, buttons, KeyModifiers.None, root.Clock?.Now ?? TimeSpan.Zero), element);
    }

    void FocusTrigger(FocusOrigin origin)
    {
        if (_trigger.Current is not { } element || Root is not { } root) return;
        element.Blur();
        root.FocusManager.Focus(element, origin);
    }

    protected override void OnUnmount()
    {
        _pending?.Dispose();
        _release?.Dispose();
    }

    protected override Node Build() => new Div
    {
        Style = "display:flex;flex-direction:column;align-items:flex-start;gap:28px;",
        Children =
        [
            new ComboBox("Blue", "Green", "Red", "Yellow")
            {
                AriaLabel = "Colors", DefaultSelectedIndex = 1, Style = GalleryApplication.ParityDark ? "width:200px;--ComboBoxItemPillFillBrush:#4CC2FF;" : "width:200px;--ComboBoxItemPillFillBrush:#0067C0;", Ref = _trigger,
            },
            new Div
            {
                Style = "display:flex;flex-direction:row;gap:8px;",
                Children =
                [
                    new Button("Replay quick cancellation") { OnClick = _ => Replay() },
                    new Button("Keyboard focus") { OnClick = _ => FocusTrigger(FocusOrigin.Keyboard) },
                    new Button("Pointer focus") { OnClick = _ => FocusTrigger(FocusOrigin.Pointer) },
                ],
            },
        ],
    };
}
