using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

internal sealed class ComboSelectedPressAcceptanceFixture : Component
{
    private readonly Ref<Element> _trigger = new();
    private readonly SwappableStatus _status = new();

    private void OpenDropdown()
    {
        if (Root is { } root && _trigger.Current is { } trigger &&
            trigger.GetAttribute("aria-expanded") != "true")
            root.Input.Click(trigger);
    }

    private readonly List<IDisposable> _steps = [];

    private void StartReplay()
    {
        if (Root?.Clock is not { } clock || _steps.Count != 0) return;
        OpenDropdown();
        _steps.Add(clock.Schedule(TimeSpan.FromMilliseconds(650), () => Replay(RawPointerEventType.Move)));
        _steps.Add(clock.Schedule(TimeSpan.FromMilliseconds(6650), () => Replay(RawPointerEventType.Down)));
        _steps.Add(clock.Schedule(TimeSpan.FromMilliseconds(12650), () => Replay(RawPointerEventType.Cancel)));
    }

    protected override void OnUnmount()
    {
        foreach (var step in _steps) step.Dispose();
        _steps.Clear();
    }

    private void Replay(RawPointerEventType type)
    {
        if (Root is not { } root || FindSelected(root.RootElement) is not { } row) return;
        var center = row.GetBoundingClientRect().Center;
        var held = type == RawPointerEventType.Down ? PointerButtons.Left : PointerButtons.None;
        root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 265, center,
            changedButton: held, buttons: held, modifiers: KeyModifiers.None, timestamp: root.Clock?.Now ?? TimeSpan.Zero), row);
        if (type == RawPointerEventType.Cancel)
            root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 265, center,
                changedButton: PointerButtons.None, buttons: PointerButtons.None, modifiers: KeyModifiers.None,
                timestamp: root.Clock?.Now ?? TimeSpan.Zero), row);
        _status.Set(type == RawPointerEventType.Cancel ? "Green cancel, still selected" :
            type == RawPointerEventType.Down ? "Green down, still selected" : "Green hover, still selected");
    }

    private static Element? FindSelected(Element element)
    {
        if (element.GetAttribute("aria-selected") == "true" &&
            element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains("aw-combobox-item"))
            return element;
        foreach (var child in element.Children)
            if (FindSelected(child) is { } row) return row;
        return null;
    }

    protected override Node Build() => new Div
    {
        Style = "display:flex;flex-direction:row;gap:32px;align-items:flex-start;",
        Children =
        [
            new ComboBox("Blue", "Green", "Red", "Yellow")
            {
                AriaLabel = "Colors", DefaultSelectedIndex = 1,
                Style = GalleryApplication.ParityDark
                    ? "width:200px;--ComboBoxItemPillFillBrush:#4CC2FF"
                    : "width:200px;--ComboBoxItemPillFillBrush:#0067C0",
                Ref = _trigger,
            },
            new Div
            {
                Style = "display:flex;flex-direction:column;gap:6px;",
                Children = [
                    new Button("Start Green replay") { OnClick = _ => StartReplay() },
                    _status,
                ],
            },
        ],
    };

    private sealed class SwappableStatus : Component
    {
        private readonly State<string> _state = new("Replay pending");
        internal void Set(string text) => _state.Value = text;
        protected override Node Build() => new Text(_state.Value) { Role = Role.Text };
    }
}
