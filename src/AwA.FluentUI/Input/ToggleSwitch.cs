using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using Native = AwAUI.Controls;

namespace AwA.FluentUI;

/// <summary>AwAUI switch with WinUI labels, directional keys and drag-to-toggle behavior.</summary>
public sealed partial class ToggleSwitch : FluentInput
{
    readonly ControllableState<bool> _on = new();
    readonly Ref<Element> _root = new();
    Element? _capture;
    long _pointer;
    double _start;
    bool _moved;
    bool _dragging;
    double? _offset;
    int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsDragging => _dragging;

    public ToggleSwitch() { }
    public ToggleSwitch(string header) => Header = header;
    public string? Header { get; set; }
    public string? OnContent { get; set; } = "On";
    public string? OffContent { get; set; } = "Off";
    public NodeList? Children { get; set; }
    public bool? IsOn { get; set; }
    public bool DefaultIsOn { get; set; }
    public Action<bool>? IsOnChanged { get; set; }
    public Action<bool>? Toggled { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        bool value = _on.Sync(IsOn, DefaultIsOn, next => { IsOnChanged?.Invoke(next); Toggled?.Invoke(next); });
        string? text = value ? OnContent : OffContent;
        var control = Decorate(new Native.ToggleSwitch
        {
            IsChecked = value, IsEnabled = IsEnabled, IsCheckedChanged = _on.Set,
            AriaLabel = Header ?? text, Children = Children ?? (string.IsNullOrEmpty(text) ? [] : [new Text(text)]),
        }, "fw-input-switch");
        var attrs = CopyAttributes();
        void Listen<T>(string name, Action<T> callback) where T : Event
        {
            var caller = attrs.TryGetValue(name, out var item) ? item as Action<T> : null;
            attrs[name] = (Action<T>)(e => { caller?.Invoke(e); if (!e.DefaultPrevented) callback(e); });
        }
        Listen<KeyEvent>("onkeydown", e =>
        {
            if (!IsEnabled) return;
            switch (e.Key)
            {
                case "ArrowUp": case "ArrowRight": case "End": _on.Set(true); break;
                case "ArrowDown": case "ArrowLeft": case "Home": _on.Set(false); break;
                default: return;
            }
            e.PreventDefault();
        });
        Listen<PointerEvent>("onpointerdown", e =>
        {
            if (!IsEnabled || !e.IsPrimary || e.Button is not (PointerButtons.Left or PointerButtons.None) || e.CurrentTarget is not { } target) return;
            _moved = false;
            _start = e.Position.X;
            _pointer = e.PointerId;
            _capture = target;
            target.SetAttributeOverride("data-fw-pointer-pressed", "true");
            target.SetPointerCapture(_pointer);
        });
        Listen<PointerEvent>("onpointermove", e =>
        {
            if (_capture is null || _pointer != e.PointerId) return;
            double dx = e.Position.X - _start;
            if (!_moved && Math.Abs(dx) <= 3) return;
            if (!_moved)
            {
                _moved = true;
                // Enter drag mode only once the pointer actually moves: a plain click must keep the
                // element identity so the thumb reposition transition still plays.
                _dragging = true;
                Invalidate();
            }
            // Paint-only update: writing State here would rebuild the whole control on every pointer move.
            _offset = Math.Clamp((value ? 20 : 0) + dx, 0, 20);
            _root.Current?.SetStyleOverride("--fw-switch-offset", FormattableString.Invariant($"{_offset:0.##}px"));
        });
        Listen<PointerEvent>("onpointerup", e =>
        {
            if (_capture is null || _pointer != e.PointerId) return;
            var end = _offset;
            Release();
            if (IsEnabled && end.HasValue) _on.Set(end > 10 || end == 10 && !_on.Value);
        });
        Listen<PointerEvent>("onpointercancel", e => { if (_pointer == e.PointerId) Release(); });
        Listen<PointerEvent>("onclick", e => { if (_moved && !e.IsSynthetic) e.PreventDefault(); _moved = false; });
        control.Attributes = attrs;
        control.Ref = _root;
        if (_dragging) control.Class += " fw-switch-dragging";
        UseEffect(() => Release, IsEnabled);
        return WithHeader(Header, control);
    }

    void Release()
    {
        var wasDragging = _dragging;
        _dragging = false;
        _offset = null;
        _capture?.SetAttributeOverride("data-fw-pointer-pressed", null);
        _capture?.ReleasePointerCapture(_pointer);
        _capture = null;
        _root.Current?.SetStyleOverride("--fw-switch-offset", null);
        if (wasDragging) Invalidate();
    }
}
