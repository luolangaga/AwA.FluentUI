using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;

namespace AwA.FluentUI;

public enum NumberBoxSpinButtonPlacementMode { Hidden, Compact, Inline }
public enum NumberBoxValidationMode { InvalidInputOverwritten, Disabled }

public sealed partial class NumberBox : EditorField
{
    private double? _number;
    private string? _draft;
    private bool _focused;
    private readonly Ref<Element> _input = new();
    private InputElement? Editor => _input.Current as InputElement;
    public double? Value { get; set; }
    public double? DefaultValue { get; set; }
    public double Minimum { get; set; } = double.NegativeInfinity;
    public double Maximum { get; set; } = double.PositiveInfinity;
    public double SmallChange { get; set; } = 1;
    public double LargeChange { get; set; } = 10;
    public bool AcceptsExpression { get; set; }
    public bool IsWrapEnabled { get; set; }
    public NumberBoxSpinButtonPlacementMode SpinButtonPlacementMode { get; set; }
    public NumberBoxValidationMode ValidationMode { get; set; }
    public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;
    public Func<double, string>? NumberFormatter { get; set; }
    public Action<double>? ValueChanged { get; set; }
    private double Current => Value ?? _number ?? DefaultValue ?? double.NaN;
    private double Min => Math.Min(Minimum, Maximum);
    private double Max => Math.Max(Minimum, Maximum);
    private string Display => !double.IsFinite(Current) ? "" : NumberFormatter?.Invoke(Current) ?? Current.ToString("G15", Culture);

    // Same precedence and left-associative powers as WinUIonWeb's NumberBoxParser.
    public static bool TryEvaluate(string source, CultureInfo culture, out double result)
    {
        result = double.NaN;
        var values = new Stack<double>();
        var operators = new Stack<char>();
        static int Priority(char c) => c switch { '^' => 3, '*' or '/' => 2, '+' or '-' => 1, _ => 0 };
        bool Reduce()
        {
            if (values.Count < 2) return false;
            double b = values.Pop(), a = values.Pop();
            double value = operators.Pop() switch
            {
                '+' => a + b, '-' => a - b, '*' => a * b, '/' => a / b, '^' => Math.Pow(a, b), _ => double.NaN
            };
            values.Push(value);
            return double.IsFinite(value);
        }
        bool operand = true;
        for (int i = 0; i < source.Length;)
        {
            char ch = source[i++];
            if (char.IsWhiteSpace(ch)) continue;
            if (operand)
            {
                if (ch == '(') { operators.Push(ch); continue; }
                int start = i - 1;
                while (i < source.Length && !char.IsWhiteSpace(source[i]) && source[i] is not ('(' or ')') && Priority(source[i]) == 0) i++;
                if (!double.TryParse(source.AsSpan(start, i - start), NumberStyles.Float | NumberStyles.AllowThousands, culture, out double v) || !double.IsFinite(v)) return false;
                values.Push(v);
                operand = false;
            }
            else if (ch == ')')
            {
                while (operators.TryPeek(out char op) && op != '(') if (!Reduce()) return false;
                if (!operators.TryPop(out _)) return false;
            }
            else
            {
                if (Priority(ch) == 0) return false;
                while (operators.TryPeek(out char op) && Priority(op) >= Priority(ch)) if (!Reduce()) return false;
                operators.Push(ch);
                operand = true;
            }
        }
        if (operand) return false;
        while (operators.Count > 0) if (!Reduce()) return false;
        if (values.Count != 1) return false;
        result = values.Pop();
        return true;
    }
    private void ApplyNumber(double value)
    {
        _draft = null;
        if (ValidationMode == NumberBoxValidationMode.InvalidInputOverwritten) value = Math.Clamp(value, Min, Max);
        if (!Current.Equals(value)) { _number = value; ValueChanged?.Invoke(value); }
        Invalidate();
    }
    private void Commit()
    {
        if (_draft == null) return;
        if (string.IsNullOrWhiteSpace(_draft)) { ApplyNumber(double.NaN); return; }
        if ((AcceptsExpression ? TryEvaluate(_draft, Culture, out var value) : double.TryParse(_draft, Culture, out value)) && double.IsFinite(value)) ApplyNumber(value);
        else if (ValidationMode != NumberBoxValidationMode.Disabled) { _draft = null; Invalidate(); }
    }
    private void ChangeBy(double delta)
    {
        if (!IsEnabled) return;
        Commit();
        if (!double.IsFinite(Current)) return;
        double value = Current + delta;
        if (IsWrapEnabled && value > Max && double.IsFinite(Min)) value = Min;
        else if (IsWrapEnabled && value < Min && double.IsFinite(Max)) value = Max;
        ApplyNumber(value);
    }
    protected override Node Build()
    {
        var input = new Input
        {
            Key = "number-editor", Ref = _input, Class = "afu-input", AriaLabel = AriaLabel ?? Header ?? "数值", InputMode = "decimal", Disabled = !IsEnabled,
            Value = _draft ?? Display, Placeholder = PlaceholderText,
            OnInput = e => { _draft = e.Value; Invalidate(); },
            OnSubmit = _ => Commit(), OnBlur = _ => { _focused = false; Commit(); Invalidate(); },
            OnFocus = _ => { _focused = true; Editor?.SelectAll(); Invalidate(); },
            OnWheel = e => { if (_focused && e.DeltaY != 0) { e.PreventDefault(); ChangeBy(-Math.Sign(e.DeltaY) * SmallChange); } },
            OnKeyDown = e =>
            {
                switch (e.Key)
                {
                    case "Escape": _draft = null; Invalidate(); break;
                    case "ArrowUp": ChangeBy(SmallChange); break;
                    case "ArrowDown": ChangeBy(-SmallChange); break;
                    case "PageUp": ChangeBy(LargeChange); break;
                    case "PageDown": ChangeBy(-LargeChange); break;
                    default: return;
                }
                e.PreventDefault();
            }
        };
        input.Attributes["role"] = "spinbutton";
        input.Attributes["aria-valuenow"] = double.IsFinite(Current) ? Current.ToString("R", CultureInfo.InvariantCulture) : null;
        input.Attributes["aria-valuemin"] = double.IsFinite(Min) ? Min.ToString("R", CultureInfo.InvariantCulture) : null;
        input.Attributes["aria-valuemax"] = double.IsFinite(Max) ? Max.ToString("R", CultureInfo.InvariantCulture) : null;
        if (NumberFormatter is not null) input.Attributes["aria-valuetext"] = Display;
        var inline = SpinButtonPlacementMode == NumberBoxSpinButtonPlacementMode.Inline;
        var compact = SpinButtonPlacementMode == NumberBoxSpinButtonPlacementMode.Compact;
        var row = new Div { Class = "afu-edit afu-number-edit", Children = [input] };
        if (_focused && IsEnabled && input.Value.Length > 0)
        {
            var clear = ActionButton("\uE894", "\u6e05\u9664", () => ApplyNumber(double.NaN));
            clear.Key = "number-clear";
            clear.Class = "afu-action afu-number-spin afu-number-clear";
            clear.TabIndex = -1;
            clear.OnPointerDown = e => e.PreventDefault();
            row.Children.Add(clear);
        }
        if (compact)
        {
            var indicator = new AwAUI.UI.Text("\uE70E\n\uE70D") { Class = "afu-number-indicator" };
            indicator.Attributes["aria-hidden"] = "true";
            row.Children.Add(indicator);
        }
        if (inline || compact && _focused && IsEnabled)
        {
            bool rangeLimited = !IsWrapEnabled && ValidationMode == NumberBoxValidationMode.InvalidInputOverwritten;
            bool unavailable = !IsEnabled || !double.IsFinite(Current);
            var up = SpinButton("\uE70E", "\u589e\u52a0", SmallChange, unavailable || rangeLimited && Current >= Max);
            var down = SpinButton("\uE70D", "\u51cf\u5c11", -SmallChange, unavailable || rangeLimited && Current <= Min);
            row.Children.Add(new Div { Key = "number-steppers", Class = inline ? "afu-number-inline" : "afu-number-popup", Children = [up, down] });
        }
        var field = Field(row);
        field.Class += " afu-number";
        return field;
    }

    private AwAUI.UI.Button SpinButton(string glyph, string name, double change, bool disabled)
    {
        var button = ActionButton(glyph, name, () =>
        {
            if (!_focused) Editor?.Focus();
            ChangeBy(change);
        }, disabled);
        button.Class = "afu-action afu-number-spin";
        button.TabIndex = -1;
        button.OnPointerDown = e => e.PreventDefault();
        return button;
    }
}
