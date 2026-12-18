using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.UI;
using Native = AwAUI.Controls;
using UiText = AwAUI.UI.Text;
using UiColor = AwAUI.Color;

namespace AwA.FluentUI;

public enum CharacterCasing { Normal, Lower, Upper }
public enum PasswordRevealMode { Peek, Hidden, Visible }

public sealed partial class TextBox : EditorField
{
    private string? _value;
    private readonly Ref<Element> _input = new();
    public string? Text { get; set; }
    public string DefaultText { get; set; } = "";
    public Action<string>? TextChanged { get; set; }
    public Action<string>? Submitted { get; set; }
    public bool AcceptsReturn { get; set; }
    public int MaxLength { get; set; }
    public bool ShowDeleteButton { get; set; } = true;
    public bool IsReadOnly { get; set; }
    public bool IsInvalid { get; set; }
    public CharacterCasing CharacterCasing { get; set; }
    public string? InputScope { get; set; }
    public Action<KeyEvent>? KeyDown { get; set; }
    public Action<FocusEvent>? GotFocus { get; set; }
    public Action<FocusEvent>? LostFocus { get; set; }
    public InputElement? Editor => _input.Current as InputElement;
    public void SelectAll() => Editor?.SelectAll();
    public void Select(int start, int length) => Editor?.SetSelectionRange(start, start + length);
    public string CurrentText => Text ?? _value ?? DefaultText;
    internal static string Limit(string text, int length)
    {
        if (length <= 0 || text.Length <= length) return text;
        return text[..(char.IsHighSurrogate(text[length - 1]) ? length - 1 : length)];
    }
    private void Change(string text)
    {
        _value = Limit(CharacterCasing switch { CharacterCasing.Lower => text.ToLower(CultureInfo.CurrentCulture),
            CharacterCasing.Upper => text.ToUpper(CultureInfo.CurrentCulture), _ => text }, MaxLength);
        TextChanged?.Invoke(_value);
        Invalidate();
    }
    protected override Node Build()
    {
        Input input = AcceptsReturn ? new TextArea() : new Input();
        // A stable key keeps the same element across rebuilds (the context menu rebuilds the field), so
        // the caret, selection and focus survive instead of resetting.
        input.Key = "afu-editor";
        input.Value = CurrentText;
        input.Placeholder = PlaceholderText;
        input.Ref = _input;
        input.Class = "afu-input";
        input.Role = Role.TextBox;
        input.InputMode = InputScope;
        input.AriaLabel = AriaLabel ?? Header ?? PlaceholderText;
        input.Disabled = !IsEnabled;
        input.ReadOnly = IsReadOnly;
        input.OnInput = e => Change(e.Value);
        input.OnSubmit = _ => Submitted?.Invoke(CurrentText);
        input.OnKeyDown = KeyDown;
        input.OnFocus = GotFocus;
        input.OnBlur = LostFocus;
        var box = new Div { Class = "afu-edit afu-textbox-edit", Children = [input] };
        if (IsInvalid) box.Attributes["aria-invalid"] = "true";
        if (ShowDeleteButton && !AcceptsReturn && IsEnabled && !IsReadOnly && CurrentText.Length > 0)
        {
            var clear = ActionButton("\uE894", "\u6e05\u9664", () => { Change(""); Editor?.Focus(); });
            clear.Class = "afu-action afu-clear afu-textbox-clear";
            clear.TabIndex = -1;
            clear.OnPointerDown = e => e.PreventDefault();
            box.Children.Add(clear);
        }
        var field = Field(WithTextMenu(box, input, () => Editor, canEdit: !IsReadOnly, isReadOnly: IsReadOnly));
        field.Class += " afu-textbox";
        return field;
    }
}

public sealed partial class PasswordBox : EditorField
{
    private bool _peek;
    private string? _value;
    private readonly Ref<Element> _input = new();
    public string? Password { get; set; }
    public string DefaultPassword { get; set; } = "";
    public Action<string>? PasswordChanged { get; set; }
    public Action? Submitted { get; set; }
    public int MaxLength { get; set; }
    public PasswordRevealMode PasswordRevealMode { get; set; }
    private void Reveal(bool peek) { _peek = peek; Invalidate(); }
    protected override Node Build()
    {
        bool visible = PasswordRevealMode == PasswordRevealMode.Visible || IsEnabled && PasswordRevealMode == PasswordRevealMode.Peek && _peek;
        var input = new Input
        {
            Ref = _input, Class = "afu-input", Role = Role.TextBox, IsSensitive = true, ShowSuggestions = false,
            InputType = visible ? "text" : "password", Value = Password ?? _value ?? DefaultPassword,
            Placeholder = PlaceholderText, AriaLabel = AriaLabel ?? Header ?? "密码", Disabled = !IsEnabled,
            OnInput = e => { _value = TextBox.Limit(e.Value, MaxLength); PasswordChanged?.Invoke(_value); Invalidate(); },
            OnSubmit = _ => Submitted?.Invoke(), OnBlur = _ => Reveal(false)
        };
        var box = new Div { Class = "afu-edit afu-textbox-edit", Children = [input] };
        if (PasswordRevealMode == PasswordRevealMode.Peek && IsEnabled && input.Value.Length > 0)
        {
            var eye = ActionButton("\uE7B3", "按住显示密码", () => { });
            eye.Class = "afu-action afu-glyph";
            eye.OnPointerDown = e => { e.PreventDefault(); e.CurrentTarget?.SetPointerCapture(e.PointerId); Reveal(true); };
            eye.OnPointerUp = e => { e.CurrentTarget?.ReleasePointerCapture(e.PointerId); Reveal(false); };
            eye.OnPointerLeave = _ => Reveal(false);
            eye.OnPointerCancel = _ => Reveal(false);
            eye.OnKeyDown = e => { if (e.Key is " " or "Enter") Reveal(true); };
            eye.OnKeyUp = _ => Reveal(false);
            eye.OnBlur = _ => Reveal(false);
            box.Children.Add(eye);
        }
        // Password fields never expose cut/copy to the clipboard.
        var field = Field(WithTextMenu(box, input, () => _input.Current as InputElement, canEdit: true, isReadOnly: false, canCopy: false));
        field.Class += " afu-textbox";
        return field;
    }
}

public sealed partial class AutoSuggestBox : EditorField
{
    private string? _value;
    private readonly Ref<Element> _suggestRoot = new();
    private readonly Ref<Element> _suggestShell = new();
    public string? Text { get; set; }
    public string DefaultText { get; set; } = "";
    public Action<string>? TextChanged { get; set; }
    public Action<string>? QuerySubmitted { get; set; }
    public Action<object?>? SuggestionChosen { get; set; }
    public IReadOnlyList<object?> ItemsSource { get; set; } = [];
    public Func<string, CancellationToken, Task<IEnumerable<object?>?>>? ItemsSourceProvider { get; set; }
    public TimeSpan Debounce { get; set; } = TimeSpan.FromMilliseconds(160);
    public Action<Exception>? ItemsSourceError { get; set; }
    public Func<object?, string, bool>? ItemFilter { get; set; }
    public Func<object?, string?>? ItemText { get; set; }
    public Func<object?, Node>? ItemTemplate { get; set; }
    public bool? IsSuggestionListOpen { get; set; }
    public Action<bool>? IsSuggestionListOpenChanged { get; set; }
    public double MaxSuggestionListHeight { get; set; } = 300;
    public string? QueryIcon { get; set; }
    public bool ShowDeleteButton { get; set; } = true;
    public int MinimumPrefixLength { get; set; } = 1;
    protected override Node Build()
    {
        var suggest = new Native.AutoCompleteBox
        {
            Class = "afu-suggest", Ref = _suggestRoot, Text = Text ?? _value ?? DefaultText, Watermark = PlaceholderText,
            AriaLabel = AriaLabel ?? Header ?? PlaceholderText, ShowButton = false, IsEnabled = IsEnabled,
            IsDropDownOpen = IsSuggestionListOpen, IsDropDownOpenChanged = IsSuggestionListOpenChanged,
            ItemsSource = ItemsSource, ItemsSourceProvider = ItemsSourceProvider, ItemsSourceProviderDebounce = Debounce,
            ItemsSourceError = ItemsSourceError, ItemText = ItemText, ItemFilter = ItemFilter, ItemTemplate = ItemTemplate,
            MaxDropDownHeight = MaxSuggestionListHeight, MinimumPrefixLength = MinimumPrefixLength,
            TextChanged = text => { _value = text; TextChanged?.Invoke(text); Invalidate(); }
        };
        suggest.SelectedIndexChanged = i =>
        {
            if (i < 0) return;
            var item = i < ItemsSource.Count && ItemsSourceProvider == null ? ItemsSource[i] : suggest.SelectedItem;
            SuggestionChosen?.Invoke(item);
            QuerySubmitted?.Invoke(ItemText?.Invoke(item) ?? item?.ToString() ?? "");
        };
        void Submit() => QuerySubmitted?.Invoke(Text ?? _value ?? DefaultText);
        void ClearInput()
        {
            if (!IsEnabled || Root is not { } root || _suggestRoot.Current?.FirstChild?.FirstChild is not InputElement input) return;
            input.Focus();
            input.SelectAll();
            // Clear through the actual text-edit path so filtering, dismiss, callbacks and undo agree.
            root.Input.DispatchKey(new global::AwAUI.Platform.RawKeyEvent(global::AwAUI.Platform.RawKeyEventType.Down,
                global::AwAUI.Platform.PhysicalKey.Backspace, global::AwAUI.Platform.KeyModifiers.None, false, 0, TimeSpan.Zero, "Backspace"));
            root.Input.DispatchKey(new global::AwAUI.Platform.RawKeyEvent(global::AwAUI.Platform.RawKeyEventType.Up,
                global::AwAUI.Platform.PhysicalKey.Backspace, global::AwAUI.Platform.KeyModifiers.None, false, 0, TimeSpan.Zero, "Backspace"));
        }
        var row = new Div
        {
            Ref = _suggestShell, Class = "afu-edit afu-suggest-shell", Children = [suggest],
            OnKeyDown = e => { if (!e.DefaultPrevented && e.Key == "Enter") Submit(); },
        };
        if (ShowDeleteButton && IsEnabled && (Text ?? _value ?? DefaultText).Length > 0)
        {
            var clear = ActionButton("\uE894", "\u6e05\u9664", ClearInput);
            clear.Key = "suggest-clear";
            clear.Class = "afu-action afu-clear afu-suggest-clear";
            clear.TabIndex = -1;
            clear.OnPointerDown = e => e.PreventDefault();
            row.Children.Add(clear);
        }
        if (QueryIcon is { } glyph)
        {
            var query = ActionButton(string.Equals(glyph, "Find", StringComparison.OrdinalIgnoreCase) ? "\uE721" : glyph, "\u641c\u7d22", Submit, !IsEnabled);
            query.Key = "suggest-query";
            query.Class = "afu-action afu-suggest-query";
            query.TabIndex = -1;
            query.OnPointerDown = e => e.PreventDefault();
            row.Children.Add(query);
        }
        UseEffect(() =>
        {
            if (Root is not { } root) return null;
            void Update(UIRoot _)
            {
                if (_suggestRoot.Current?.FirstChild?.FirstChild is not { } input) return;
                input.SetAttributeOverride("aria-label", AriaLabel ?? Header ?? PlaceholderText);
                if (_suggestShell.Current is not { } anchor || input.GetAttribute("aria-controls") is not { } id ||
                    FindPopup(root.RootElement, id) is not { Parent: { } portal } popup) return;
                popup.SetAttributeOverride("data-fw-autosuggest", "");
                var area = anchor.GetBoundingClientRect();
                var baseRect = portal.GetBoundingClientRect();
                if (area.Width <= 0) return;
                double width = Math.Min(area.Width, root.ViewportSize.Width);
                if (width <= 0) return;
                var measured = popup.GetBoundingClientRect().Height;
                var below = root.ViewportSize.Height - area.Bottom;
                double top = measured <= below || below >= area.Y
                    ? area.Bottom - 1 : Math.Max(0, area.Y - measured + 1);
                popup.SetStyleOverride("left", Px(Math.Clamp(area.X, 0, root.ViewportSize.Width - width) - baseRect.X));
                popup.SetStyleOverride("top", Px(top - baseRect.Y));
                popup.SetStyleOverride("width", Px(width));
                popup.SetStyleOverride("min-width", Px(width));
                popup.SetStyleOverride("max-width", Px(width));
            }
            root.LayoutCompleted += Update;
            return () => root.LayoutCompleted -= Update;
        }, _suggestRoot, AriaLabel, Header, PlaceholderText);
        return Field(row);
    }

    private static Element? FindPopup(Element node, string id)
    {
        if (node.Id == id && node.GetAttribute("part") == "popup") return node;
        foreach (var child in node.Children)
            if (FindPopup(child, id) is { } match) return match;
        return null;
    }

    private static string Px(double value) => FormattableString.Invariant($"{value:0.###}px");
}

public enum ColorSpectrumShape { Box, Ring }

public sealed partial class ColorPicker : Native.Control
{
    private UiColor? _value;
    private bool _hsv, _more;
    private long? _drag;
    private string? _hex;
    private double _hue, _saturation;
    public ColorSpectrumShape ColorSpectrumShape { get; set; }
    public bool IsColorPreviewVisible { get; set; } = true;
    public bool IsColorSliderVisible { get; set; } = true;
    public bool IsAlphaSliderVisible { get; set; } = true;
    public bool IsAlphaTextInputVisible { get; set; } = true;
    public UiColor? Color { get; set; }
    public UiColor DefaultColor { get; set; } = UiColor.FromRgb(0, 120, 212);
    public Action<UiColor>? ColorChanged { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsAlphaEnabled { get; set; }
    public bool IsHexInputVisible { get; set; } = true;
    public bool IsColorChannelTextInputVisible { get; set; } = true;
    public bool IsMoreButtonVisible { get; set; }
    public IReadOnlyList<UiColor> PaletteColors { get; set; } = [];
    private void Set(UiColor value) { _value = value; _hex = null; ColorChanged?.Invoke(value); Invalidate(); }
    private void Hsv(double h, double s, double v, double a)
    {
        _hue = Math.Clamp(h, 0, 360);
        _saturation = Math.Clamp(s, 0, 1);
        Set(Native.ColorMath.HsvToColor(_hue, _saturation, v, a));
    }
    private Div Spectrum(double h, double s, double v, double a)
    {
        bool ring = ColorSpectrumShape == ColorSpectrumShape.Ring;
        double angle = (h - 90) * Math.PI / 180;
        double x = ring ? .5 + Math.Cos(angle) * s * .492 : h / 360;
        double y = ring ? .5 + Math.Sin(angle) * s * .492 : 1 - s;
        string stroke = v > .5 && s < .5 ? "#111111" : "white";
        void Select(PointerEvent e)
        {
            if (e.CurrentTarget == null || !IsEnabled) return;
            var rect = e.CurrentTarget.GetBoundingClientRect();
            if (rect.Width <= 0 || rect.Height <= 0) return;
            double u = (e.Position.X - rect.X) / rect.Width, w = (e.Position.Y - rect.Y) / rect.Height;
            if (ring)
            {
                double dx = u - .5, dy = w - .5;
                Hsv((Math.Atan2(dy, dx) * 180 / Math.PI + 450) % 360, Math.Sqrt(dx * dx + dy * dy) / .492, v, a);
            }
            else Hsv(u * 360, 1 - w, v, a);
        }
        return new Div
        {
            Class = ring ? "afu-spectrum afu-ring" : "afu-spectrum", Role = Role.Group, AriaLabel = "色相与饱和度", TabIndex = IsEnabled ? 0 : -1,
            OnPointerDown = e =>
            {
                if (!IsEnabled || !e.IsPrimary) return;
                e.CurrentTarget?.Focus();
                _drag = e.PointerId;
                e.CurrentTarget?.SetPointerCapture(e.PointerId);
                Select(e);
            },
            OnPointerMove = e => { if (_drag == e.PointerId) Select(e); },
            OnPointerUp = e => { if (_drag == e.PointerId) { _drag = null; e.CurrentTarget?.ReleasePointerCapture(e.PointerId); } },
            OnPointerCancel = _ => _drag = null,
            OnKeyDown = e =>
            {
                if (!IsEnabled) return;
                switch (e.Key)
                {
                    case "ArrowUp": Hsv(h, s + .01, v, a); break;
                    case "ArrowDown": Hsv(h, s - .01, v, a); break;
                    case "ArrowLeft": Hsv((h + 359) % 360, s, v, a); break;
                    case "ArrowRight": Hsv((h + 1) % 360, s, v, a); break;
                    default: return;
                }
                e.PreventDefault();
            },
            Children = [new Div { Class = "afu-saturation" }, new Div { Class = "afu-shading", Style = FormattableString.Invariant($"opacity:{1-v:0.###};") },
                new Div { Class = "afu-color-thumb", Style = FormattableString.Invariant($"left:{x*100:0.##}%;top:{y*100:0.##}%;border-color:{stroke};") }]
        };
    }
    protected override Node Build()
    {
        var color = Color ?? _value ?? DefaultColor;
        bool expanded = !IsMoreButtonVisible || _more;
        var hsv = Native.ColorMath.ColorToHsv(color);
        if (hsv.V == 0) hsv.S = _saturation;
        if (hsv.S == 0 || hsv.V == 0 || _hue == 360 && hsv.H == 0) hsv.H = _hue;
        string opaque = Native.ColorMath.FormatHex(color);
        string full = Native.ColorMath.FormatHex(Native.ColorMath.HsvToColor(hsv.H, hsv.S, 1));
        string hex = IsAlphaEnabled ? opaque + ((int)Math.Round(hsv.A * 255)).ToString("X2", CultureInfo.InvariantCulture) : opaque;
        var panel = new Div { Class = "afu-row afu-spectrum-row", Children = [Spectrum(hsv.H, hsv.S, hsv.V, hsv.A)] };
        if (IsColorPreviewVisible) panel.Children.Add(new Div { Class = "afu-preview", AriaLabel = hex,
            Children = [new Div { Style = $"flex:1;background-color:{hex};" }] });
        var root = Apply(new Div { Children = [panel] }, "afu-color");
        root.AriaLabel = AriaLabel ?? "颜色";
        root.Attributes["aria-disabled"] = IsEnabled ? null : "true";
        if (IsColorSliderVisible) root.Children.Add(new Native.Slider { Class = "afu-brightness", Style = $"--afu-full:{full};",
            Minimum = 0, Maximum = 100, Value = Math.Round(hsv.V * 100), SmallChange = 1, AriaLabel = "明度", IsEnabled = IsEnabled,
            ValueChanged = value => Hsv(hsv.H, hsv.S, value / 100, hsv.A) });
        if (IsAlphaEnabled && IsAlphaSliderVisible) root.Children.Add(new Native.Slider { Class = "afu-opacity", Style = $"--afu-opaque:{opaque};",
            Minimum = 0, Maximum = 100, Value = Math.Round(hsv.A * 100), SmallChange = 1, AriaLabel = "不透明度", IsEnabled = IsEnabled,
            ValueChanged = value => Hsv(hsv.H, hsv.S, hsv.V, value / 100) });
        if (PaletteColors.Count > 0)
        {
            var swatches = new Div { Class = "afu-row", Style = "gap:4px;flex-wrap:wrap;" };
            foreach (var swatch in PaletteColors)
            {
                string rgb = Native.ColorMath.FormatHex(swatch);
                var button = EditorField.ActionButton("", rgb, () => Set(swatch), !IsEnabled);
                button.Style = $"background-color:{rgb};";
                swatches.Children.Add(button);
            }
            root.Children.Add(swatches);
        }
        if (IsMoreButtonVisible) root.Children.Add(EditorField.ActionButton(_more ? "收起 ⌃" : "更多 ⌄", "颜色选项", () => { _more = !_more; Invalidate(); }, !IsEnabled));
        if (expanded && IsHexInputVisible) root.Children.Add(new Native.TextBox { Text = _hex ?? hex, AriaLabel = "十六进制颜色", IsEnabled = IsEnabled,
            IsInvalid = _hex != null, TextChanged = text =>
            {
                var raw = text.Trim().TrimStart('#');
                if (raw.Length == 8 && IsAlphaEnabled) raw = raw[6..] + raw[..6];
                if (raw.Length is 6 or 8 && Native.ColorMath.TryParseHex(raw, IsAlphaEnabled, out var parsed)) Set(parsed);
                else { _hex = text; Invalidate(); }
            } });
        if (!expanded || !IsColorChannelTextInputVisible) return root;
        double[] values = _hsv ? [hsv.H, hsv.S * 100, hsv.V * 100, hsv.A * 100] : [color.R * 255, color.G * 255, color.B * 255, color.A * 100];
        var row = new Div { Class = "afu-row afu-channels" };
        row.Children.Add(EditorField.ActionButton(_hsv ? "HSV" : "RGB", "切换颜色空间", () => { _hsv = !_hsv; Invalidate(); }, !IsEnabled));
        for (int i = 0; i < (IsAlphaEnabled && IsAlphaTextInputVisible ? 4 : 3); i++)
        {
            int j = i;
            string channel = (_hsv ? "HSVA" : "RGBA")[i].ToString();
            row.Children.Add(new Native.NumericUpDown
            {
                Key = channel, AriaLabel = channel, Value = Math.Round(values[i]), IsEnabled = IsEnabled, Minimum = 0,
                Maximum = i == 3 ? 100 : _hsv ? i == 0 ? 359 : 100 : 255, ClipValueToMinMax = true, ShowButtonSpinner = false,
                ValueChanged = v =>
                {
                    if (v == null) return;
                    values[j] = v.Value;
                    if (_hsv) Hsv(values[0], values[1] / 100, values[2] / 100, values[3] / 100);
                    else Set(new UiColor((float)(values[0] / 255), (float)(values[1] / 255), (float)(values[2] / 255), (float)(values[3] / 100)));
                }
            });
        }
        root.Children.Add(row);
        return root;
    }
}
