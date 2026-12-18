using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.FluentUI.Gallery;

// Explicit acceptance fixture; dispatches only to the owned app's focused input.
internal sealed class EditableComboKeyboardAcceptanceFixture : Component
{
    void OpenFromUp()
    {
        if (Root is not { } root) return;
        var input = FindInput(root.RootElement);
        if (input is null || !ReferenceEquals(input.Root, root)) return;
        root.FocusManager.Focus(input, FocusOrigin.Keyboard);
        if (!ReferenceEquals(root.FocusManager.FocusedElement, input)) return;
        var time = root.Clock?.Now ?? TimeSpan.Zero;
        root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowUp,
            KeyModifiers.None, false, 0, time, "ArrowUp"));
        root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.ArrowUp,
            KeyModifiers.None, false, 0, time, "ArrowUp"));
    }

    IDisposable? _pending;

    void CancelDraft()
    {
        if (_pending is not null || Root is not { Clock: { } clock } root ||
            FindInput(root.RootElement) is not { } input || !ReferenceEquals(input.Root, root)) return;
        root.FocusManager.Focus(input, FocusOrigin.Keyboard);
        if (!ReferenceEquals(root.FocusManager.FocusedElement, input)) return;
        Dispatch(PhysicalKey.KeyA, "a", KeyModifiers.Control);
        root.Input.DispatchTextInput("101");
        _pending = clock.Schedule(TimeSpan.FromMilliseconds(4600), () =>
        {
            _pending = null;
            if (ReferenceEquals(Root, root) && ReferenceEquals(root.FocusManager.FocusedElement, input))
                Dispatch(PhysicalKey.Escape, "Escape", KeyModifiers.None);
        });

        void Dispatch(PhysicalKey key, string logical, KeyModifiers modifiers)
        {
            var time = clock.Now;
            root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, modifiers, false, 0, time, logical));
            root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, modifiers, false, 0, time, logical));
        }
    }

    protected override void OnUnmount() => _pending?.Dispose();

    static InputElement? FindInput(Element element)
    {
        if (element is InputElement input && input.Tag == "input") return input;
        foreach (var child in element.Children)
            if (FindInput(child) is { } result) return result;
        return null;
    }

    protected override Node Build() => new Div
    {
        Style = "display:flex;flex-direction:row;align-items:flex-end;gap:16px;",
        Children =
        [
            new ComboBox("8", "9", "10", "11", "12", "14", "16", "18", "20", "24", "28", "36", "48", "72")
            {
                Header = "Font Size", AriaLabel = "Font Size keyboard fixture",
                IsEditable = true, DefaultSelectedIndex = 2, Style = "width:200px",
            },
            new Button("Replay Font Size Up") { OnClick = _ => OpenFromUp() },
            new Button("Replay Font Size Escape") { OnClick = _ => CancelDraft() },
        ],
    };
}
