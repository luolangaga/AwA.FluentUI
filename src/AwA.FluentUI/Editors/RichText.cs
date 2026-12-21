using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.UI;
using Native = AwAUI.Controls;
using UiSpan = AwAUI.UI.Span;
using UiText = AwAUI.UI.Text;

namespace AwA.FluentUI;

public partial class Span : Native.Control
{
    public Span() { }
    public Span(string text) => Text = text;
    public string? Text { get; set; }
    public NodeList Inlines { get; set; } = [];
    protected virtual string InlineClass => "afu-span";
    protected override Node Build()
    {
        var span = Apply(new UiSpan(Text), InlineClass);
        foreach (var child in Inlines) span.Children.Add(child);
        return span;
    }
}

public sealed partial class Run : Span
{
    public Run() { }
    public Run(string text) : base(text) { }
}
public sealed partial class Bold : Span
{
    public Bold() { }
    public Bold(string text) : base(text) { }
    protected override string InlineClass => "afu-bold";
}
public sealed partial class Italic : Span
{
    public Italic() { }
    public Italic(string text) : base(text) { }
    protected override string InlineClass => "afu-italic";
}
public sealed partial class Underline : Span
{
    public Underline() { }
    public Underline(string text) : base(text) { }
    protected override string InlineClass => "afu-underline";
}
public sealed partial class LineBreak : Span
{
    public LineBreak() : base("\n") { }
}
public sealed partial class Hyperlink : Span
{
    public Hyperlink() { }
    public Hyperlink(string text) : base(text) { }
    public Uri? NavigateUri { get; set; }
    public Action<Uri>? Navigate { get; set; }
    public Action? Click { get; set; }
    protected override string InlineClass => "afu-link";
    private void Invoke() { Click?.Invoke(); if (NavigateUri is { } uri) Navigate?.Invoke(uri); }
    protected override Node Build()
    {
        var link = (UiSpan)base.Build();
        link.TabIndex = 0;
        link.Role = Role.Link;
        link.AriaLabel = AriaLabel ?? Text;
        link.OnClick = _ => Invoke();
        link.OnKeyDown = e => { if (e.Key == "Enter") { e.PreventDefault(); Invoke(); } };
        return link;
    }
}
public sealed partial class InlineUIContainer : Native.Control
{
    public Node? Child { get; set; }
    protected override Node Build() => Apply(new Div { Children = Child == null ? [] : [Child] }, "afu-inline");
}

public sealed record TextRange(int StartIndex, int Length);
public sealed record TextHighlighter(string Background, IReadOnlyList<TextRange> Ranges, string? Foreground = null);

public partial class TextBlock : Native.Control
{
    public TextBlock() { }
    public TextBlock(string text) => Text = text;
    public string? Text { get; set; }
    public NodeList Inlines { get; set; } = [];
    public IReadOnlyList<TextHighlighter> TextHighlighters { get; set; } = [];
    public bool IsTextSelectionEnabled { get; set; }
    public bool TextWrapping { get; set; } = true;
    public string? FontFamily { get; set; }
    public double? FontSize { get; set; }
    public string? FontWeight { get; set; }
    public string? FontStyle { get; set; }
    public string? FontStretch { get; set; }
    public double? CharacterSpacing { get; set; }
    public double? LineHeight { get; set; }
    public int? MaxLines { get; set; }
    public string? TextAlignment { get; set; }
    public string? HorizontalTextAlignment { get; set; }
    public string? TextTrimming { get; set; }
    public string? TextDecorations { get; set; }
    public string? TextReadingOrder { get; set; }
    public string? LineStackingStrategy { get; set; }
    public string? SelectionHighlightColor { get; set; }
    public string? OpticalMarginAlignment { get; set; }
    public bool? IsColorFontEnabled { get; set; }
    public bool? IsTextScaleFactorEnabled { get; set; }
    public double? TextIndent { get; set; }

    /// <summary>WinUI typography props map to CSS declarations on this element.</summary>
    protected string TypographyCss()
    {
        var css = new System.Text.StringBuilder();
        if (FontFamily is { Length: > 0 }) css.Append($"font-family:{FontFamily};");
        if (FontSize is > 0) css.Append(FormattableString.Invariant($"font-size:{FontSize}px;"));
        if (FontWeight is { Length: > 0 }) css.Append($"font-weight:{FontWeight};");
        if (FontStyle is { Length: > 0 }) css.Append($"font-style:{FontStyle};");
        if (CharacterSpacing is { } spacing) css.Append(FormattableString.Invariant($"letter-spacing:{spacing / 1000.0:0.####}em;"));
        if (LineHeight is > 0) css.Append(FormattableString.Invariant($"line-height:{LineHeight}px;"));
        if (TextAlignment is { Length: > 0 }) css.Append($"text-align:{TextAlignment.ToLowerInvariant()};");
        if (HorizontalTextAlignment is { Length: > 0 }) css.Append($"text-align:{HorizontalTextAlignment.ToLowerInvariant()};");
        if (MaxLines is > 0) css.Append(FormattableString.Invariant($"max-height:{MaxLines * (LineHeight ?? FontSize ?? 20)}px;overflow:hidden;"));
        if (TextTrimming == "CharacterEllipsis") css.Append("text-overflow:ellipsis;overflow:hidden;white-space:nowrap;");
        if (TextDecorations == "Underline") css.Append("text-decoration:underline;");
        if (TextDecorations == "Strikethrough") css.Append("text-decoration:line-through;");
        if (TextIndent is { } indent) css.Append(FormattableString.Invariant($"text-indent:{indent}px;"));
        return css.ToString();
    }
    readonly Ref<Element> _selectableRef = new();
    bool _textMenuOpen;
    string _menuSelection = "";

    Element? SelectableTarget => (Ref ?? _selectableRef).Current;
    InputElement? SelectableEditor => SelectableTarget as InputElement;

    Node SelectableText(string? style) => SelectionMenu(new Div
    {
        Class = Class, Style = style,
        Children = [new Native.SelectableTextBlock
        {
            Id = Id, Ref = Ref ?? _selectableRef, Attributes = Attributes,
            Style = "width:100%;", AriaLabel = AriaLabel, Text = Text
        }]
    }, plain: true);

    Node SelectionMenu(ElementNode target, bool plain)
    {
        string allLabel = plain ? "\u5168\u9009" : "\u590d\u5236\u6574\u6bb5";
        var items = new MenuFlyoutItem[]
        {
            new("\u590d\u5236", () => CopySelection(_menuSelection), "\uE8C8")
                { IsEnabled = _menuSelection.Length > 0, KeyboardAcceleratorTextOverride = "Ctrl+C" },
            new(allLabel, () =>
            {
                if (plain) SelectableEditor?.SelectAll();
                else if (SelectableTarget?.TextContent is { Length: > 0 } paragraph) CopySelection(paragraph);
            }, plain ? "\uE8B3" : "\uE8C8")
                { IsEnabled = SelectableTarget?.TextContent.Length > 0 || !string.IsNullOrEmpty(Text),
                    KeyboardAcceleratorTextOverride = plain ? "Ctrl+A" : null },
        };
        var entries = MenuParts.Build(items, () => { }, nested: true);
        for (int i = 0; i < items.Length; i++)
            if (entries[i] is Native.MenuItem entry) entry.Attributes = new AttributeDictionary { ["aria-label"] = items[i].Text };

        return new Native.ContextMenu
        {
            AriaLabel = "\u6587\u5b57\u9009\u62e9", IsOpen = _textMenuOpen,
            IsOpenChanged = TextMenuChanged, Items = entries, Children = [target]
        };
    }

    void CopySelection(string value)
    {
        if (value.Length > 0 && Root?.Input.Clipboard is { } clipboard)
            _ = clipboard.SetTextAsync(value);
    }

    void TextMenuChanged(bool open)
    {
        _textMenuOpen = open;
        _menuSelection = "";
        if (open && Root is { } owner && SelectableTarget is { } target)
        {
            // Snapshot before the menu takes focus. Only offer Copy for selection touching this paragraph.
            _menuSelection = target is InputElement editor ? editor.SelectedText
                : owner.Selection.TryGetSelectionRange(target, out _, out _) ? owner.Selection.SelectedText : "";
        }
        else if (!open && Root is { } root && SelectableTarget is { IsFocusable: true } focusTarget)
        {
            // Return to the text on Escape/selection without stealing a real outside click.
            var previous = root.FocusManager.FocusedElement;
            void Restore(UIRoot laidOut)
            {
                laidOut.LayoutCompleted -= Restore;
                var current = laidOut.FocusManager.FocusedElement;
                if (!_textMenuOpen && ReferenceEquals(focusTarget.Root, laidOut) &&
                    (current is null || ReferenceEquals(current, previous) &&
                        previous?.ClassName.Split(' ').Contains("fl-menu-item") == true))
                    focusTarget.Focus(new FocusOptions { Origin = FocusOrigin.Programmatic, PreventScroll = true });
            }
            root.LayoutCompleted += Restore;
        }
        Invalidate();
    }

    protected override Node Build()
    {
        var typography = TypographyCss();
        var style = typography.Length == 0 ? Style.Text : Style.Text + ";" + typography;
        if (IsTextSelectionEnabled && Inlines.Count == 0 && TextHighlighters.Count == 0)
            return SelectableText(style);
        var text = Apply(new UiText(), TextWrapping ? "afu-text" : "afu-text afu-trim");
        if (typography.Length > 0) text.Style = style;
        if (TextHighlighters.Count == 0 || string.IsNullOrEmpty(Text)) text.Content = Text;
        else
        {
            int offset = 0;
            foreach (var (range, highlight) in TextHighlighters.SelectMany(h => h.Ranges.Select(r => (r, h))).OrderBy(t => t.r.StartIndex))
            {
                int start = Math.Clamp(range.StartIndex, offset, Text.Length);
                int end = (int)Math.Clamp((long)range.StartIndex + range.Length, start, Text.Length);
                if (end == start) continue;
                if (start > offset) text.Children.Add(new UiSpan(Text[offset..start]));
                text.Children.Add(new UiSpan(Text[start..end]) { Style = $"background-color:{highlight.Background};color:{highlight.Foreground ?? "var(--aw-text)"};" });
                offset = end;
            }
            if (offset < Text.Length) text.Children.Add(new UiSpan(Text[offset..]));
        }
        // Inline text runs use the paragraph shaper. Interactive children need their own layout boxes and hit targets.
        Div? flow = null;
        foreach (var child in Inlines)
        {
            if (child is not InlineUIContainer) { text.Children.Add(child); continue; }
            flow ??= new Div { Class = "afu-inline-flow" };
            if (!string.IsNullOrEmpty(text.Content) || text.Children.Count > 0) flow.Children.Add(text);
            flow.Children.Add(child);
            text = new UiText { Class = "afu-text" };
        }
        if (flow == null)
        {
            if (!IsTextSelectionEnabled) return text;
            text.Ref = Ref ?? _selectableRef;
            text.Style = (text.Style.Text ?? "") + ";user-select:text;";
            // Keep the original ranges and inline paragraph; the wrapper only supplies input and the menu.
            return SelectionMenu(new Div { Style = "min-width:0;", Children = [text] }, plain: false);
        }
        if (text.Children.Count > 0) flow.Children.Add(text);
        return flow;
    }
}

public sealed partial class Paragraph : TextBlock
{
    public Paragraph() { }
    public Paragraph(string text) : base(text) { }
}

/// <summary>Shows a run of paragraphs. Additional columns can reference this source and start at its block limit.</summary>
public sealed partial class RichTextBlock : Native.Control
{
    public NodeList Blocks { get; set; } = [];
    public int MaxBlocks { get; set; } = int.MaxValue;
    public string? FontFamily { get; set; }
    public double? FontSize { get; set; }
    public string? FontWeight { get; set; }
    public string? FontStyle { get; set; }
    public double? LineHeight { get; set; }
    public int? MaxLines { get; set; }
    public string? TextAlignment { get; set; }
    public string? HorizontalTextAlignment { get; set; }
    public string? TextWrapping { get; set; }
    public string? TextTrimming { get; set; }
    public string? TextDecorations { get; set; }
    public double? CharacterSpacing { get; set; }
    public bool? IsTextSelectionEnabled { get; set; }
    public string? SelectionHighlightColor { get; set; }
    public bool? IsColorFontEnabled { get; set; }
    public bool? IsTextScaleFactorEnabled { get; set; }
    public bool HasOverflowContent => Blocks.Count > MaxBlocks;
    internal NodeList Slice(int offset, int count)
    {
        var result = new NodeList();
        for (int i = Math.Max(0, offset); i < Blocks.Count && result.Count < count; i++) result.Add(Blocks[i]);
        return result;
    }
    protected override Node Build()
    {
        var css = new System.Text.StringBuilder();
        if (FontFamily is { Length: > 0 }) css.Append($"font-family:{FontFamily};");
        if (FontSize is > 0) css.Append(FormattableString.Invariant($"font-size:{FontSize}px;"));
        if (FontWeight is { Length: > 0 }) css.Append($"font-weight:{FontWeight};");
        if (FontStyle is { Length: > 0 }) css.Append($"font-style:{FontStyle};");
        if (LineHeight is > 0) css.Append(FormattableString.Invariant($"line-height:{LineHeight}px;"));
        if (CharacterSpacing is { } spacing) css.Append(FormattableString.Invariant($"letter-spacing:{spacing / 1000.0:0.####}em;"));
        if (TextAlignment is { Length: > 0 }) css.Append($"text-align:{TextAlignment.ToLowerInvariant()};");
        if (HorizontalTextAlignment is { Length: > 0 }) css.Append($"text-align:{HorizontalTextAlignment.ToLowerInvariant()};");
        if (TextWrapping == "NoWrap") css.Append("white-space:nowrap;");
        if (TextTrimming == "CharacterEllipsis") css.Append("text-overflow:ellipsis;overflow:hidden;");
        if (MaxLines is > 0) css.Append(FormattableString.Invariant($"max-height:{MaxLines * (LineHeight ?? FontSize ?? 20)}px;overflow:hidden;"));
        if (TextDecorations == "Underline") css.Append("text-decoration:underline;");
        var block = Apply(new Div { Children = Slice(0, MaxBlocks) }, "afu-document");
        if (css.Length > 0) block.Style = Style.Text + ";" + css;
        return block;
    }
}

public sealed partial class RichTextBlockOverflow : Native.Control
{
    public RichTextBlock? Source { get; set; }
    public int? StartBlock { get; set; }
    public int MaxBlocks { get; set; } = int.MaxValue;
    protected override Node Build() => Apply(new Div { Children = Source?.Slice(StartBlock ?? Source.MaxBlocks, MaxBlocks) ?? [] }, "afu-document");
}

[Flags]
public enum RichTextFormat { Normal = 0, Bold = 1, Italic = 2, Underline = 4, Strikethrough = 8, Highlight = 16 }
public sealed record RichTextRun(string Text, RichTextFormat Format);

/// <summary>Selection-based formatting on top of AwAUI's native IME and multiline input.</summary>
public sealed partial class RichEditBox : EditorField
{
    private readonly Ref<Element> _input = new();
    private string? _text;
    private readonly List<RichTextFormat> _styles = [];
    private RichTextFormat _typing;
    public string DefaultText { get; set; } = "";
    public bool IsReadOnly { get; set; }
    public bool ShowToolbar { get; set; } = true;
    public bool ShowPreview { get; set; } = true;
    public Action<string>? TextChanged { get; set; }
    public Action<IReadOnlyList<RichTextRun>>? DocumentChanged { get; set; }
    public string Text => _text ?? DefaultText;
    public InputElement? Editor => _input.Current as InputElement;
    public IReadOnlyList<RichTextRun> GetRuns()
    {
        var result = new List<RichTextRun>();
        if (_text == null) return [new RichTextRun(DefaultText, RichTextFormat.Normal)];
        for (int i = 0; i < _styles.Count;)
        {
            int end = i + 1;
            while (end < _styles.Count && _styles[end] == _styles[i]) end++;
            result.Add(new RichTextRun(_text[i..end], _styles[i]));
            i = end;
        }
        return result;
    }
    public void SetRuns(IEnumerable<RichTextRun> runs)
    {
        var snapshot = runs.ToArray();
        _text = string.Concat(snapshot.Select(r => r.Text));
        _styles.Clear();
        foreach (var run in snapshot) _styles.AddRange(Enumerable.Repeat(run.Format, run.Text.Length));
        Invalidate();
    }
    private void Replace(string value)
    {
        int start = 0, previous = Text.Length, next = value.Length;
        while (start < previous && start < next && Text[start] == value[start]) start++;
        while (previous > start && next > start && Text[previous - 1] == value[next - 1]) { previous--; next--; }
        _styles.RemoveRange(start, previous - start);
        _styles.InsertRange(start, Enumerable.Repeat(_typing, next - start));
        _text = value;
        TextChanged?.Invoke(value);
        DocumentChanged?.Invoke(GetRuns());
        Invalidate();
    }
    public void Toggle(RichTextFormat style)
    {
        if (!IsEnabled || IsReadOnly || Editor is not { } input) return;
        int start = input.SelectionStart, end = input.SelectionEnd;
        if (start == end) _typing ^= style;
        else
        {
            bool remove = _styles.GetRange(start, end - start).All(s => (s & style) != 0);
            for (int i = start; i < end; i++) _styles[i] = remove ? _styles[i] & ~style : _styles[i] | style;
            DocumentChanged?.Invoke(GetRuns());
        }
        input.Focus();
        input.SetSelectionRange(start, end);
        Invalidate();
    }
    protected override Node Build()
    {
        if (_text == null) { _text = DefaultText; _styles.AddRange(Enumerable.Repeat(RichTextFormat.Normal, _text.Length)); }
        var panel = new Div { Class = "afu-rich" };
        if (ShowToolbar)
        {
            var bar = new Div { Class = "afu-row afu-rich-bar" };
            void Tool(string text, string label, RichTextFormat style)
            {
                var button = ActionButton(text, label, () => Toggle(style), IsReadOnly || !IsEnabled);
                button.OnPointerDown = e => e.PreventDefault();
                button.Style = Css(style);
                button.Attributes["aria-pressed"] = (_typing & style) != 0 ? "true" : "false";
                bar.Children.Add(button);
            }
            Tool("B", "加粗", RichTextFormat.Bold);
            Tool("I", "斜体", RichTextFormat.Italic);
            Tool("U", "下划线", RichTextFormat.Underline);
            Tool("S", "删除线", RichTextFormat.Strikethrough);
            Tool("Aa", "高亮", RichTextFormat.Highlight);
            panel.Children.Add(bar);
        }
        panel.Children.Add(new TextArea
        {
            Class = "afu-input", Value = Text, AriaLabel = AriaLabel ?? Header ?? "编辑文档", Placeholder = PlaceholderText,
            Disabled = !IsEnabled, ReadOnly = IsReadOnly, Ref = _input, OnInput = e => Replace(e.Value),
            OnKeyDown = e =>
            {
                if (!e.HasPrimaryModifier) return;
                var format = e.Key.ToLowerInvariant() switch { "b" => RichTextFormat.Bold, "i" => RichTextFormat.Italic, "u" => RichTextFormat.Underline, _ => RichTextFormat.Normal };
                if (format != RichTextFormat.Normal) { e.PreventDefault(); Toggle(format); }
            }
        });
        if (ShowPreview && Text.Length > 0)
        {
            var preview = new UiText { Class = "afu-rich-preview", AriaLabel = "格式预览" };
            foreach (var run in GetRuns()) preview.Children.Add(new UiSpan(run.Text) { Style = Css(run.Format) });
            panel.Children.Add(preview);
        }
        return Field(WithTextMenu(panel, null, () => _input.Current as InputElement, canEdit: !IsReadOnly, isReadOnly: IsReadOnly));
    }
    private static string Css(RichTextFormat f) =>
        (f.HasFlag(RichTextFormat.Bold) ? "font-weight:700;" : "") +
        (f.HasFlag(RichTextFormat.Italic) ? "font-style:italic;" : "") +
        (f.HasFlag(RichTextFormat.Underline) ? "text-decoration:underline;" : "") +
        (f.HasFlag(RichTextFormat.Strikethrough) ? "text-decoration:line-through;" : "") +
        (f.HasFlag(RichTextFormat.Highlight) ? "background-color:#ffe788;color:#242424;" : "");
}
