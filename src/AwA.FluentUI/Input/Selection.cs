using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Globalization;
using System.Xml.Linq;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using Native = AwAUI.Controls;
using Primitives = AwAUI.Controls.Primitives;

namespace AwA.FluentUI;

public sealed partial class CheckBox : FluentInput
{
    readonly State<bool?> _markState = new(false);
    bool _markInitialized;

    sealed partial class CheckMarkPlayer : AnimatedVisualPlayer
    {
        readonly State<bool?> _state;
        bool _initialized;
        bool? _previous;

        public CheckMarkPlayer(State<bool?> state)
        {
            _state = state;
            Source = AnimatedVisualSource.AnimatedAcceptVisualSource;
            Size = 20;
            AutoPlay = IsLooping = false;
        }

        protected override double FrameIntervalMs => 1000d / 60;
        static readonly ConcurrentDictionary<int, SvgDocument> NormalizedFrames = new();

        protected override SvgDocument RenderFrame(double progress)
        {
            var source = AnimatedVisual.Load(Source);
            var index = (int)Math.Round(Math.Clamp(progress, 0, 1) * source.FrameCount);
            return NormalizedFrames.GetOrAdd(index, i => NormalizeAcceptFrame(source.FrameMarkup(i / (double)source.FrameCount)));
        }

        static SvgDocument NormalizeAcceptFrame(string markup)
        {
            var xml = XElement.Parse(markup);
            // The accept source uses a normalized pathLength=1 dash to reveal a two-segment
            // check. Bake that trim into a polyline so renderers that use absolute SVG dash
            // lengths still paint the actual revealed part, not repeated tiny dashes.
            foreach (var path in xml.Descendants().Where(node => node.Name.LocalName == "path").ToArray())
            {
                if ((string?)path.Attribute("pathLength") != "1") continue;
                var coordinates = ((string?)path.Attribute("d") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var dashes = ((string?)path.Attribute("stroke-dasharray") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (coordinates.Length != 9 || coordinates[0] != "M" || coordinates[3] != "L" ||
                    coordinates[6] != "L" || dashes.Length != 2)
                    throw new InvalidOperationException("Unexpected AnimatedAccept source path");
                static double Number(string number) => double.Parse(number, CultureInfo.InvariantCulture);
                var available = Number(dashes[0]);
                var offset = Number((string?)path.Attribute("stroke-dashoffset") ?? "0");
                var startFraction = Math.Clamp(-offset, 0, 1);
                var endFraction = Math.Clamp(-offset + available, 0, 1);
                if (endFraction <= startFraction)
                {
                    path.Remove();
                    continue;
                }

                (double X, double Y) a = (Number(coordinates[1]), Number(coordinates[2]));
                (double X, double Y) b = (Number(coordinates[4]), Number(coordinates[5]));
                (double X, double Y) c = (Number(coordinates[7]), Number(coordinates[8]));
                static double Distance((double X, double Y) a, (double X, double Y) b) =>
                    Math.Sqrt(Math.Pow(b.X - a.X, 2) + Math.Pow(b.Y - a.Y, 2));
                var first = Distance(a, b);
                var second = Distance(b, c);
                static (double X, double Y) Lerp((double X, double Y) a, (double X, double Y) b, double t)
                    => (a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
                (double X, double Y) At(double d) => d <= first ? Lerp(a, b, d / first) : Lerp(b, c, (d - first) / second);
                static string PointText((double X, double Y) p) => FormattableString.Invariant($"{p.X:0.######} {p.Y:0.######}");
                var from = startFraction * (first + second);
                var to = endFraction * (first + second);
                var join = from < first && to > first ? $" L {PointText(b)}" : "";
                path.SetAttributeValue("d", $"M {PointText(At(from))}{join} L {PointText(At(to))}");
                path.SetAttributeValue("pathLength", null);
                path.SetAttributeValue("stroke-dasharray", null);
                path.SetAttributeValue("stroke-dashoffset", null);
            }
            return SvgDocument.Parse(xml.ToString(SaveOptions.DisableFormatting));
        }

        protected override void ConfigurePlayback()
        {
            bool? next = _state.Value;
            UseEffect(() =>
            {
                var marks = AnimatedVisual.Load(Source).Markers;
                if (_initialized && _previous == false && next == true)
                    // Matched desktop takes consistently show the plate first, then the
                    // first visible path after about 4-5 presentation frames.
                    PlayAfter(TimeSpan.FromMilliseconds(40),
                        marks["NormalOffToNormalOn_Start"], marks["NormalOffToNormalOn_End"]);
                else if (_initialized && _previous == true && next == false)
                    Play(marks["NormalOnToNormalOff_Start"], marks["NormalOnToNormalOff_End"]);
                else
                    SetProgress(marks[next switch
                    {
                        true => "NormalOffToNormalOn_End",
                        false => "NormalOnToNormalOff_End",
                        _ => "NormalIndeterminate",
                    }]);
                _previous = next;
                _initialized = true;
                return null;
            }, next);
        }
    }

    public CheckBox() { }
    public CheckBox(string content) => Content = content;
    public string? Content { get; set; }
    public NodeList? Children { get; set; }
    public bool? IsChecked { get; set; }
    public bool? DefaultIsChecked { get; set; } = false;
    public bool IsThreeState { get; set; }
    public bool IsReadOnly { get; set; }
    public string? Name { get; set; }
    public bool Required { get; set; }
    public Action<bool?>? IsCheckedChanged { get; set; }
    public Action? Checked { get; set; }
    public Action? Unchecked { get; set; }
    public Action? Indeterminate { get; set; }

    protected override Node Build()
    {
        if (!_markInitialized || IsChecked.HasValue)
        {
            _markState.Value = IsChecked ?? DefaultIsChecked;
            _markInitialized = true;
        }
        var player = new CheckMarkPlayer(_markState) { Class = "fw-check-vector fw-check-vector-animated" };
        player.Attributes = new AttributeDictionary { ["aria-hidden"] = "true" };
        var visual = AnimatedVisual.Load(AnimatedVisualSource.AnimatedAcceptVisualSource);
        Svg Glyph(string marker, string kind)
        {
            var icon = new Svg(visual.Frame(visual.Markers[marker])) { Width = 20, Height = 20, Class = "fw-check-vector " + kind };
            icon.Attributes["aria-hidden"] = "true";
            return icon;
        }
        NodeList content = [.. (Children ?? (Content is null ? new NodeList() : [new Text(Content)])),
            player, Glyph("NormalOffToNormalOn_End", "fw-check-vector-on"),
            Glyph("NormalIndeterminate", "fw-check-vector-mixed")];
        var check = new Native.CheckBox
        {
            Children = content,
            DefaultIsChecked = DefaultIsChecked, IsThreeState = IsThreeState,
            IsEnabled = IsEnabled, ReadOnly = IsReadOnly, Name = Name, Required = Required,
            IsCheckedChanged = value =>
            {
                if (!IsChecked.HasValue) _markState.Value = value;
                IsCheckedChanged?.Invoke(value);
                (value switch { true => Checked, false => Unchecked, _ => Indeterminate })?.Invoke();
            },
        };
        if (IsChecked.HasValue) check.IsChecked = IsChecked;
        return Decorate(check, "fw-input-check");
    }
}

public sealed partial class RadioButton : FluentInput
{
    public RadioButton() { }
    public RadioButton(string content) => Content = content;
    public string? Content { get; set; }
    public NodeList? Children { get; set; }
    public string? GroupName { get; set; }
    public string? Name { get; set; }
    public string? Value { get; set; }
    public bool? IsChecked { get; set; }
    public bool DefaultIsChecked { get; set; }
    public Action<bool>? IsCheckedChanged { get; set; }
    public bool IsReadOnly { get; set; }
    public Action? Checked { get; set; }
    public Action? Unchecked { get; set; }

    protected override Node Build() => Decorate(new Native.RadioButton
    {
        Children = Children ?? (Content is null ? [] : [new Text(Content)]),
        IsEnabled = IsEnabled, GroupName = GroupName, Name = Name, Value = Value ?? Content ?? "on",
        DefaultIsChecked = DefaultIsChecked, IsChecked = IsChecked, ReadOnly = IsReadOnly,
        IsCheckedChanged = value =>
        {
            IsCheckedChanged?.Invoke(value);
            (value ? Checked : Unchecked)?.Invoke();
        },
    }, "fw-input-radio");
}

public sealed partial class RadioButtons : FluentInput
{
    readonly Primitives.ControllableState<int> _selection = new();
    readonly string _group = "fw-radios-" + Guid.NewGuid().ToString("N");
    public RadioButtons() { }
    public RadioButtons(params string[] items) => ItemsSource = items;
    public string? Header { get; set; }
    public IReadOnlyList<string> ItemsSource { get; set; } = [];
    public Func<int, bool>? IsItemEnabled { get; set; }
    public Func<string, Node>? ItemTemplate { get; set; }
    public int MaxColumns { get; set; } = 1;
    public int? SelectedIndex { get; set; }
    public int DefaultSelectedIndex { get; set; } = -1;
    public Action<int>? SelectedIndexChanged { get; set; }
    public Action<string?>? SelectionChanged { get; set; }

    protected override Node Build()
    {
        int selected = _selection.Sync(SelectedIndex.HasValue, SelectedIndex ?? -1, DefaultSelectedIndex, index =>
        {
            SelectedIndexChanged?.Invoke(index);
            SelectionChanged?.Invoke(index >= 0 && index < ItemsSource.Count ? ItemsSource[index] : null);
        });
        int columns = Math.Clamp(MaxColumns, 1, Math.Max(1, ItemsSource.Count));
        var group = Apply(new Div(), "fw-input-radios");
        group.Attributes["role"] = "radiogroup";
        group.AriaLabel ??= Header;
        group.Style = $"display:grid;grid-template-columns:repeat({columns}, minmax(0, 1fr));column-gap:16px;" + Style.Text;
        for (int i = 0; i < ItemsSource.Count; i++)
        {
            int index = i;
            string item = ItemsSource[index];
            group.Children.Add(new Native.RadioButton
            {
                GroupName = _group, IsEnabled = IsEnabled && (IsItemEnabled?.Invoke(index) ?? true),
                Class = "fw-input-radio", IsChecked = selected == index, Value = item,
                Children = [ItemTemplate?.Invoke(item) ?? new Text(item)],
                IsCheckedChanged = on => { if (on) _selection.Set(index); },
            });
        }
        return WithHeader(Header, group);
    }
}

/// <summary>A declarative option. The parent supplies the focusable listbox and option semantics.</summary>
public sealed partial class ComboBoxItem : FluentInput
{
    public ComboBoxItem() { }
    public ComboBoxItem(object content) => Content = content;
    public object? Content { get; set; }
    public NodeList? Children { get; set; }
    public object? Tag { get; set; }
    /// <summary>Text for the collapsed button and keyboard search when the content is graphical.</summary>
    public string? TextValue { get; set; }

    internal static string Label(object? value) => value switch
    {
        ComboBoxItem item => item.TextValue ?? item.AriaLabel ?? Label(item.Content ?? item.Children),
        Text text => text.Content ?? string.Empty,
        TextNode text => text.Text,
        Native.TextBlock text => text.Text ?? Label(text.Children),
        ElementNode element => element.AriaLabel ?? Label(element.Children),
        Fragment fragment => Label(fragment.Children),
        NodeList children => string.Concat(children.Select(Label)),
        _ => value?.ToString() ?? string.Empty,
    };

    protected override Node Build() => Apply(new Div
    {
        Children = Children ?? [Content as Node ?? new Text(Content?.ToString())],
    }, "fw-input-option");
}

/// <summary>Editable mode uses AwAUI's autocomplete popup. Selection indices refer to the unfiltered source.</summary>
public sealed partial class ComboBox : FluentInput
{
    readonly Primitives.ControllableState<bool> _open = new();
    readonly Ref<Element> _editableRoot = new();
    readonly Primitives.ControllableState<string> _editableText = new(StringComparer.Ordinal);
    string? _editableInitialText;
    bool _editableNativeClosePending;
    readonly Ref<Element> _comboRoot = new();
    readonly Primitives.TypeAhead _closedSearch = new();
    public ComboBox() { }
    public ComboBox(params string[] items) => ItemsSource = items;
    public IEnumerable? ItemsSource { get; set; }
    public NodeList? Children { get; set; }
    public IReadOnlyList<ComboBoxItem>? Items { get; set; }
    IEnumerable? Source => ItemsSource ?? Items ?? (IEnumerable?)Children;
    public Func<object?, Node>? ItemTemplate { get; set; }
    public Func<object?, string?>? ItemText { get; set; }
    public Func<object?, bool>? IsItemEnabled { get; set; }
    public Func<object?, string, bool>? ItemFilter { get; set; }
    public string? Header { get; set; }
    public string? PlaceholderText { get; set; }
    public int? SelectedIndex { get; set; }
    public int DefaultSelectedIndex { get; set; } = -1;
    public Action<int>? SelectedIndexChanged { get; set; }
    public Action<object?>? SelectionChanged { get; set; }
    int? _lastPickedIndex;
    object? _selectedItem;
    object? _selectedValue;
    /// <summary>Current selection; updated internally when the user picks an item.</summary>
    public object? SelectedItem { get => _selectedItem; set { _selectedItem = value; _lastPickedIndex = null; } }
    public object? SelectedValue { get => _selectedValue; set => _selectedValue = value; }
    public string? SelectedValuePath { get; set; }
    public string? DisplayMemberPath { get; set; }
    public bool IsTextSearchEnabled { get; set; } = true;
    public Func<object?, Node>? HeaderTemplate { get; set; }
    public string? Description { get; set; }
    public string? ItemContainerStyle { get; set; }
    public string? PlaceholderForeground { get; set; }
    /// <summary>Set to Always to commit open keyboard navigation immediately; otherwise preview until confirmation.</summary>
    public string? SelectionChangedTrigger { get; set; }
    public bool IsEditable { get; set; }
    public bool IsReadOnly { get; set; }
    public bool? IsDropDownOpen { get; set; }
    public bool DefaultIsDropDownOpen { get; set; }
    public Action<bool>? IsDropDownOpenChanged { get; set; }
    public string? Text { get; set; }
    public string? DefaultText { get; set; }
    public Action<string>? TextChanged { get; set; }
    double? _maxDropDownHeight;
    public double MaxDropDownHeight { get => _maxDropDownHeight ?? (IsEditable ? 640 : 320); set => _maxDropDownHeight = value; }

    void PositionEditablePopup(UIRoot root, Element? trigger)
    {
        if (trigger?.FirstChild is not { } box ||
            box.FirstChild is not { } input ||
            input.GetAttribute("aria-controls") is not { } id ||
            FindPopup(root.RootElement, id) is not { Parent: { } wrapper } popup) return;
        var anchor = box.GetBoundingClientRect();
        var viewport = root.ViewportSize;
        if (anchor.Width <= 0 || viewport.Width <= 0 || viewport.Height <= 0) return;
        popup.SetAttributeOverride("data-fw-editable-combo", "");
        double roomBelow = Math.Max(0, viewport.Height - anchor.Bottom - 4);
        double roomAbove = Math.Max(0, anchor.Y - 4);
        double requested = double.IsFinite(MaxDropDownHeight) && MaxDropDownHeight > 0 ? MaxDropDownHeight : 640;
        var rows = popup.Children.Where(e => e.GetAttribute("role") == "option").ToArray();
        double measured = rows.Sum(e => (double)e.BoundingRect.Height) + Math.Max(0, rows.Length - 1) * 4 + 12;
        bool below = Math.Min(requested, measured) <= roomBelow || roomBelow >= roomAbove;
        popup.SetAttributeOverride("data-fw-editable-combo-side", below ? "below" : "above");
        double height = Math.Min(Math.Max(0, (below ? roomBelow : roomAbove)), requested);
        if (height <= 0) return;
        double width = Math.Min(Math.Max(0, anchor.Width - 2), Math.Max(0, viewport.Width - 8));
        var baseRect = wrapper.GetBoundingClientRect();
        popup.SetStyleOverride("width", Px(width));
        popup.SetStyleOverride("min-width", Px(width));
        popup.SetStyleOverride("max-width", Px(width));
        popup.SetStyleOverride("max-height", Px(height));
        double left = Math.Clamp(anchor.X + 1, 0, Math.Max(0, viewport.Width - width));
        double top = below ? anchor.Bottom : anchor.Y - Math.Min(height, measured);
        popup.SetStyleOverride("left", Px(left - baseRect.X));
        popup.SetStyleOverride("top", Px(Math.Max(0, top) - baseRect.Y));
        popup.SetStyleOverride("direction", input.ComputedStyle?.Direction == AwAUI.Css.Values.CssDirection.Rtl ? "rtl" : "ltr");

        static string Px(double value) => FormattableString.Invariant($"{value:0.###}px");
    }

    // A non-editable WinUI ComboBox drops its selection list over the trigger.
    // Keep native Popper ownership, keyboard handling and dismissal; only move the
    // portaled surface. Editable autocomplete keeps its separate below/above layout.
    Element? PositionSelectionPopup(UIRoot root, Element? trigger, Element? previousSurface, ref double? openingRowCenter)
    {
        if (trigger is not { IsRendered: true } || trigger.GetAttribute("aria-controls") is not { } id) return null;
        if (FindPopup(root.RootElement, id) is not { Parent: { } wrapper } popup) return null;
        var anchor = trigger.GetBoundingClientRect();
        var baseRect = wrapper.GetBoundingClientRect();
        var viewport = root.ViewportSize;
        double maxHeight = double.IsFinite(MaxDropDownHeight) && MaxDropDownHeight > 0 ? MaxDropDownHeight : 320;
        var height = Math.Min(maxHeight, viewport.Height);
        if (height <= 0 || popup.BoundingRect.Height <= 0) return null;
        popup.SetStyleOverride("max-height", Px(height));
        popup.SetStyleOverride("max-width", Px(viewport.Width));

        var rows = popup.Children.Where(e => e.GetAttribute("role") == "option" ||
            e.ClassName.Split(' ').Contains("aw-combobox-item")).ToArray();
        var alignedRow = rows.FirstOrDefault(e => e.GetAttribute("aria-selected") == "true")
            ?? (rows.Length == 0 ? null : rows[rows.Length / 2]);
        var surface = popup.GetBoundingClientRect();
        var scroll = popup.ScrollController;
        double shownHeight = Math.Min(height, surface.Height);
        double anchorCenter = anchor.Y + anchor.Height / 2;
        if (!ReferenceEquals(previousSurface, popup)) openingRowCenter = null;
        double alignedCenter = openingRowCenter ?? (alignedRow is null ? 0 : alignedRow.GetBoundingClientRect().Y - surface.Y
            + scroll.OffsetY + alignedRow.BoundingRect.Height / 2);
        if (alignedRow is not null) openingRowCenter = alignedCenter;
        double preferredOffset = Math.Clamp(alignedCenter - shownHeight / 2, 0, scroll.MaxOffset.Y);
        double desiredTop = alignedRow is null ? anchor.Y : anchorCenter - alignedCenter + preferredOffset;
        double top = Math.Clamp(desiredTop, 0, Math.Max(0, viewport.Height - shownHeight));
        // Reveal the initial selection, but never pull a user's later scroll back to that row.
        if (alignedRow is not null && scroll.MaxOffset.Y > 0 &&
            popup.GetAttributeOverride("data-fw-combo-scroll-initialized") is null)
        {
            scroll.JumpTo(scroll.OffsetX, Math.Clamp(alignedCenter - (anchorCenter - top), 0, scroll.MaxOffset.Y));
            popup.SetAttributeOverride("data-fw-combo-scroll-initialized", "");
        }
        bool rtl = trigger.ComputedStyle?.Direction == AwAUI.Css.Values.CssDirection.Rtl;
        popup.SetStyleOverride("direction", rtl ? "rtl" : "ltr");
        double desiredLeft = rtl ? anchor.X + anchor.Width - surface.Width : anchor.X;
        double left = Math.Clamp(desiredLeft, 0, Math.Max(0, viewport.Width - surface.Width));
        popup.SetStyleOverride("top", Px(top - baseRect.Y));
        popup.SetStyleOverride("left", Px(left - baseRect.X));
        double center = Math.Clamp(anchor.Y + anchor.Height / 2 - top, 0, shownHeight);
        SetClip("open", .50);
        // The edge closer to the selected row clears first; the longer side
        // follows the reference's slower tail. Mirror it for lower selections.
        double openHalf = Math.Max(shownHeight * .25, Math.Abs(center - shownHeight / 2));
        popup.SetStyleOverride("--fw-combo-long-clip-top", Px(center > shownHeight / 2 ? Math.Max(0, center - openHalf) : 0));
        popup.SetStyleOverride("--fw-combo-long-clip-bottom", Px(center <= shownHeight / 2 ? Math.Max(0, shownHeight - center - openHalf) : 0));
        SetClip("close", .15);
        popup.SetAttributeOverride("data-fw-combo-ready", "");

        void SetClip(string phase, double ratio)
        {
            double half = Math.Max(shownHeight * ratio / 2, Math.Abs(center - shownHeight / 2)
                - shownHeight * (1 - ratio) / 2 + shownHeight * ratio / 2);
            popup.SetStyleOverride($"--fw-combo-{phase}-clip-top", Px(Math.Max(0, center - half)));
            popup.SetStyleOverride($"--fw-combo-{phase}-clip-bottom", Px(Math.Max(0, shownHeight - center - half)));
        }

        return popup;

        static string Px(double value) => FormattableString.Invariant($"{value:0.###}px");
    }

    static Element? FindPopup(Element current, string id)
    {
        if (current.Id == id && current.GetAttribute("part") == "popup") return current;
        foreach (var child in current.Children)
            if (FindPopup(child, id) is { } found) return found;
        return null;
    }

    bool CanSelect(object? item) => item is not ComboBoxItem { IsEnabled: false } && (IsItemEnabled?.Invoke(item) ?? true);

    void KeyDown(KeyEvent e, Ref<Element>? triggerRef)
    {
        if (e.DefaultPrevented || !IsEnabled || IsReadOnly) return;
        if (!IsEditable && Primitives.TypeAhead.IsTypeAheadKey(e.Key, e.Modifiers))
        {
            bool typingClosed = !_open.Value && IsTextSearchEnabled && _closedSearch.IsTypingAhead(e.Timestamp);
            if (e.Key != " " || typingClosed)
            {
                if (!IsTextSearchEnabled || !_open.Value)
                {
                    e.PreventDefault();
                    if (IsTextSearchEnabled) SearchClosedSelection(e.Key, e.Timestamp, typingClosed);
                }
                return;
            }
        }
        if (e.Modifiers != KeyModifiers.None) return;
        if (e.Key == "F4")
        {
            e.PreventDefault();
            if (!e.IsRepeat) _open.Update(open => !open);
            return;
        }
        if (IsEditable) return;
        bool typing = IsTextSearchEnabled && _closedSearch.IsTypingAhead(e.Timestamp);
        if (!_open.Value && typing && e.Key == "Enter")
        {
            e.PreventDefault(); // Closed search already selected its result.
            return;
        }
        if (_open.Value)
        {
            if (string.Equals(SelectionChangedTrigger, "Always", StringComparison.OrdinalIgnoreCase)
                && e.Key is ("ArrowDown" or "ArrowUp" or "Home" or "End" or "PageUp" or "PageDown")
                && Root is { } root && triggerRef?.Current is { } trigger)
            {
                // The native handler chooses the actual active descendant (including viewport/page movement).
                var previous = trigger.GetAttribute("aria-activedescendant");
                root.RequestAfterLayout(() => CommitKeyboardHighlight(root, trigger, previous));
            }
            return;
        }
        if (e.Key is not ("ArrowDown" or "ArrowUp" or "Home" or "End")) return;

        // Unlike an open dropdown, WinUI's closed selection moves without opening a popup.
        e.PreventDefault();
        if (Source is not { } source) return;
        var items = source.Cast<object?>().ToArray();
        int current = SelectedIndex ?? ResolvePickedIndex();
        int step = e.Key is "End" or "ArrowUp" ? -1 : 1;
        int next = e.Key switch
        {
            "Home" => 0,
            "End" => items.Length - 1,
            _ => (uint)current < (uint)items.Length ? current + step : step > 0 ? 0 : -1,
        };
        while ((uint)next < (uint)items.Length && !CanSelect(items[next])) next += step;
        if ((uint)next >= (uint)items.Length || next == current) return;
        CommitSelection(next, items[next]);
        Invalidate(); // The native picker renders the committed index, not just the callback.
    }

    void SearchClosedSelection(string key, TimeSpan timestamp, bool continuing)
    {
        var search = _closedSearch.Append(key, timestamp);
        if (Source is not { } source) return;
        var items = source.Cast<object?>().ToArray();
        if (items.Length == 0) return;
        var current = SelectedIndex ?? ResolvePickedIndex();
        int start = (uint)current >= (uint)items.Length ? 0 : continuing ? current : (current + 1) % items.Length;
        var compare = CultureInfo.CurrentCulture.CompareInfo;
        const CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace
            | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth;
        for (int n = 0; n < items.Length; n++)
        {
            int index = (start + n) % items.Length;
            if (!CanSelect(items[index]) || LabelOf(items[index]) is not { } label ||
                !compare.IsPrefix(label.Trim(), search, options)) continue;
            if (index != current)
            {
                CommitSelection(index, items[index]);
                Invalidate();
            }
            return;
        }
    }

    void CommitKeyboardHighlight(UIRoot root, Element trigger, string? previous)
    {
        if (!_open.Value || !ReferenceEquals(Root, root) || !ReferenceEquals(trigger.Root, root)
            || trigger.GetAttribute("aria-expanded") != "true"
            || trigger.GetAttribute("aria-activedescendant") is not { } active || active == previous
            || trigger.GetAttribute("aria-controls") is not { } popupId
            || FindPopup(root.RootElement, popupId) is not { } popup) return;

        int index = 0;
        foreach (var row in popup.Children)
        {
            if (row.GetAttribute("role") != "option") continue;
            if (row.Id != active) { index++; continue; }
            if (index != (SelectedIndex ?? ResolvePickedIndex()) && row.GetAttribute("aria-disabled") != "true")
            {
                Select(index);
                Invalidate();
            }
            return;
        }
    }

    void Select(int index)
    {
        object? selected = null;
        if (Source is { } source && index >= 0)
        {
            int i = 0;
            foreach (var item in source)
                if (i++ == index) { selected = item; break; }
        }
        CommitSelection(index, selected);
    }

    void SelectEditableIndex(int index)
    {
        // AutoCompleteBox reports -1 on every text edit. In a ComboBox the
        // editor draft is independent of the last committed list selection.
        if (index >= 0) Select(index);
    }

    string EditableRestoreValue()
    {
        int index = SelectedIndex ?? ResolvePickedIndex();
        if (index >= 0 && Source is { } items)
        {
            int i = 0;
            foreach (var item in items)
                if (i++ == index) return LabelOf(item) ?? "";
        }
        return _editableInitialText ?? "";
    }

    void ChangeEditableOpen(bool open)
    {
        if (!open && Root is { } root)
        {
            _editableNativeClosePending = true;
            root.RequestAfterLayout(() => _editableNativeClosePending = false);
        }
        _open.Set(open);
    }

    void CancelEditableDraft(KeyEvent e, InputElement editor, bool nativeAlreadyClosed)
    {
        var restore = EditableRestoreValue();
        if (!nativeAlreadyClosed && !_open.Value &&
            string.Equals(restore, editor.Value, StringComparison.Ordinal)) return;
        e.PreventDefault();
        if (e.IsRepeat) return;
        _editableText.Set(restore);
        if (!nativeAlreadyClosed) _open.Set(false);
        if (Root is not { } root) return;
        root.RequestAfterLayout(() =>
        {
            // A controlled Text owner may choose not to accept the request.
            if (ReferenceEquals(editor.Root, root) && ReferenceEquals(root.FocusManager.FocusedElement, editor) &&
                !editor.IsComposing && string.Equals(editor.Value, restore, StringComparison.Ordinal))
                editor.SelectAll();
        });
    }


    void CommitSelection(int index, object? item)
    {
        _lastPickedIndex = index;
        _selectedItem = item;
        _selectedValue = ValueOf(item);
        SelectedIndexChanged?.Invoke(index);
        SelectionChanged?.Invoke(item);
    }

    int ResolvePickedIndex()
    {
        if (_lastPickedIndex is int tracked && tracked >= 0 && Source is { } source)
        {
            int i = 0;
            foreach (var item in source)
                if (i++ == tracked)
                {
                    if (ReferenceEquals(item, _selectedItem) ||
                        (_selectedItem is ValueType && Equals(item, _selectedItem))) return tracked;
                    break;
                }
        }
        return IndexOf(_selectedItem);
    }

    /// <summary>Reads a dot separated path (SelectedValuePath / DisplayMemberPath) off an item.</summary>
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "DisplayMemberPath / SelectedValuePath name properties of app-provided data, which the app keeps alive.")]
    object? ReadPath(object? item, string? path)
    {
        if (item is null || path is not { Length: > 0 }) return item;
        object? value = item;
        foreach (var segment in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (value is null) return null;
            value = value is IDictionary dictionary ? dictionary[segment]
                : value.GetType().GetProperty(segment)?.GetValue(value);
        }
        return value;
    }

    object? ValueOf(object? item) => ReadPath(item, SelectedValuePath);

    int IndexOf(object? item)
    {
        if (item is null || Source is not { } source) return -1;
        int i = 0;
        foreach (var candidate in source)
        {
            if (Equals(candidate, item)) return i;
            i++;
        }
        return -1;
    }

    /// <summary>Display text resolution: DisplayMemberPath, then ItemText, then ComboBoxItem.Label.</summary>
    string? LabelOf(object? item)
    {
        if (item is not null && DisplayMemberPath is { Length: > 0 } && ReadPath(item, DisplayMemberPath) is { } value)
            return value.ToString();
        return (ItemText ?? ComboBoxItem.Label)(item);
    }

    protected override Node Build()
    {
        bool open = _open.Sync(IsDropDownOpen.HasValue, IsDropDownOpen ?? false, DefaultIsDropDownOpen, IsDropDownOpenChanged);
        int preselected = ResolvePickedIndex();
        // Reflect an index-based initial selection on the object surface without firing callbacks.
        if (_lastPickedIndex is null && _selectedItem is null && preselected < 0)
        {
            int initial = SelectedIndex ?? DefaultSelectedIndex;
            if (initial >= 0 && Source is { } initialSource)
            {
                int i = 0;
                foreach (var item in initialSource)
                {
                    if (i++ != initial) continue;
                    _lastPickedIndex = initial;
                    preselected = initial;
                    _selectedItem = item;
                    _selectedValue = ValueOf(item);
                    break;
                }
            }
        }
        Func<object?, string?> text = LabelOf;
        string? editableText = null;
        if (IsEditable)
        {
            var initialText = DefaultText ?? (_selectedItem is { } initialItem ? text(initialItem) : null) ?? "";
            _editableInitialText ??= Text ?? initialText;
            editableText = _editableText.Sync(Text is not null, Text ?? "", initialText, TextChanged);
        }
        Native.ItemsControl picker = IsEditable ? new Native.AutoCompleteBox
        {
            IsEnabled = IsEnabled, IsReadOnly = IsReadOnly, Watermark = PlaceholderText,
            SelectedIndex = SelectedIndex ?? (preselected >= 0 ? preselected : null), DefaultSelectedIndex = DefaultSelectedIndex, SelectedIndexChanged = SelectEditableIndex,
            ItemText = text, IsItemEnabled = CanSelect, ItemFilter = ItemFilter ?? ((_, _) => true),
            Text = editableText, TextChanged = _editableText.Set,
            IsDropDownOpen = open, IsDropDownOpenChanged = ChangeEditableOpen,
            MaxDropDownHeight = MaxDropDownHeight,
        } : new Native.ComboBox
        {
            IsEnabled = IsEnabled, ReadOnly = IsReadOnly, Placeholder = PlaceholderText,
            SelectedIndex = SelectedIndex ?? (preselected >= 0 ? preselected : null), DefaultSelectedIndex = DefaultSelectedIndex, SelectedIndexChanged = Select,
            ItemText = text, IsItemEnabled = CanSelect,
            IsDropDownOpen = open, DropDownOpenChanged = _open.Set,
        };
        // Keep original items for selection, disabled checks and editable filtering. The display
        // template alone converts models to labels, so visually identical items stay distinct.
        picker.ItemsSource = Source;
        picker.ItemTemplate = ItemTemplate ?? (item => item is Node node ? node : new Text(text(item)));
        picker.AriaLabel = Header ?? PlaceholderText;
        Decorate(picker, "fw-input-combo");
        var attributes = CopyAttributes();
        var caller = attributes.TryGetValue("onkeydown", out var key) ? key as Action<KeyEvent> : null;
        attributes["onkeydown"] = (Action<KeyEvent>)(e => { caller?.Invoke(e); KeyDown(e, picker.Ref); });
        if (IsEditable)
        {
            var capture = attributes.TryGetValue("onkeydowncapture", out var onCapture) ? onCapture as Action<KeyEvent> : null;
            attributes["onkeydowncapture"] = (Action<KeyEvent>)(e =>
            {
                // The native dismissable layer runs before capture. If this very popup has
                // already requested close, still restore its draft without a second close.
                bool wasPrevented = e.DefaultPrevented;
                capture?.Invoke(e);
                if (e.IsImmediatePropagationStopped || !IsEnabled || IsReadOnly ||
                    e.Target is not InputElement editor || editor.IsComposing || e.Modifiers != KeyModifiers.None) return;
                if (e.Key == "Escape")
                {
                    bool nativeAlreadyClosed = wasPrevented && _editableNativeClosePending &&
                        editor.GetAttribute("aria-expanded") == "true";
                    if (!e.DefaultPrevented || nativeAlreadyClosed)
                        CancelEditableDraft(e, editor, nativeAlreadyClosed);
                    return;
                }
                // WinUI opens a closed editable combo on either direction key. AutoCompleteBox
                // owns Down and open navigation, but consumes closed Up without opening.
                if (e.DefaultPrevented || _open.Value || e.Key != "ArrowUp") return;
                e.PreventDefault();
                if (!e.IsRepeat) _open.Set(true);
            });
        }
        else
        {
            var blur = attributes.TryGetValue("onblur", out var onBlur) ? onBlur as Action<FocusEvent> : null;
            attributes["onblur"] = (Action<FocusEvent>)(e => { _closedSearch.Reset(); blur?.Invoke(e); });
            SmallChevronMotion.Wire(attributes, IsEnabled && !IsReadOnly, queueEarlyRelease: true);
        }
        attributes["aria-keyshortcuts"] = "F4 Alt+ArrowDown Alt+ArrowUp";
        picker.Attributes = attributes;
        picker.Ref ??= IsEditable ? _editableRoot : _comboRoot;
        UseEffect(() =>
        {
            if (open) _closedSearch.Reset();
            if (!open || Root is not { } root || picker.Ref is not { } trigger) return null;
            Element? surface = null;
            double? openingRowCenter = null;
            void Layout(UIRoot r)
            {
                if (IsEditable) PositionEditablePopup(r, trigger.Current);
                else surface = PositionSelectionPopup(r, trigger.Current, surface, ref openingRowCenter) ?? surface;
            }
            root.LayoutCompleted += Layout;
            return () =>
            {
                root.LayoutCompleted -= Layout;
                surface?.SetAttributeOverride("data-fw-combo-ready", null);
                surface?.SetAttributeOverride("data-fw-combo-scroll-initialized", null);
            };
        }, IsEditable, open, picker.Ref, MaxDropDownHeight);
        UseEffect(() =>
        {
            if (!IsEnabled && !_open.IsControlled) _open.Set(false);
            // AutoCompleteBox applies control attributes to its outer div, not to the focused input.
            if (!IsEditable || picker.Ref?.Current?.FirstChild?.FirstChild is not { } input) return null;
            input.SetAttributeOverride("aria-label", picker.AriaLabel);
            input.SetAttributeOverride("aria-keyshortcuts", "F4 Alt+ArrowDown Alt+ArrowUp");
            return null;
        }, IsEnabled, IsEditable, picker.AriaLabel, Header, Ref);
        if (!IsEditable && double.IsFinite(MaxDropDownHeight) && MaxDropDownHeight > 0)
            picker.Style = FormattableString.Invariant($"--aw-combobox-max-height:min({MaxDropDownHeight}px, var(--aw-popper-available-height, {MaxDropDownHeight}px));") + Style.Text;
        return WithHeader(Header, picker);
    }
}
