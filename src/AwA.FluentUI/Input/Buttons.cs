using System;
using System.Windows.Input;
using AwAUI.UI;
using Native = AwAUI.Controls;
using Primitives = AwAUI.Controls.Primitives;

namespace AwA.FluentUI;

/// <summary>Common presentation and accessibility options for Fluent inputs.</summary>
public abstract partial class FluentInput : Native.Control
{
    public bool IsEnabled { get; set; } = true;

    protected T Decorate<T>(T control, string classes) where T : Native.Control
    {
        control.Id = Id;
        control.Class = classes + " " + Class.Text;
        control.Ref = Ref;
        control.Style = Style;
        control.AriaLabel = AriaLabel ?? control.AriaLabel;
        control.Attributes = Attributes;
        return control;
    }

    protected AttributeDictionary CopyAttributes()
    {
        var attributes = new AttributeDictionary();
        if (Attributes is not null)
            foreach (var item in Attributes) attributes[item.Key] = item.Value;
        return attributes;
    }

    protected Node WithHeader(string? header, Node control)
        => string.IsNullOrEmpty(header) ? control : new Div
        {
            Class = IsEnabled ? "fw-input-field" : "fw-input-field fw-disabled", Children = [new Text(header), control],
        };
}

public abstract partial class FluentButtonBase : FluentInput
{
    public object? Content { get; set; }
    public NodeList? Children { get; set; }
    public Func<object, Node>? ContentTemplate { get; set; }
    public Action<PointerEvent>? OnClick { get; set; }
    public ICommand? Command { get; set; }
    public object? CommandParameter { get; set; }

    protected NodeList Label() => Children ?? (Content is null ? [] :
        [ContentTemplate?.Invoke(Content) ?? Content as Node ?? new Text(Content.ToString())]);
}

public sealed partial class Button : FluentButtonBase
{
    public Button() { }
    public Button(string content, Action<PointerEvent>? onClick = null) => (Content, OnClick) = (content, onClick);
    public Button(Node content) => Content = content;
    public bool IsAccent { get; set; }
    public bool IsSubtle { get; set; }
    public object? Flyout { get; set; }
    public bool IsThreeState { get; set; }

    protected override Node Build() => Decorate(new Native.Button
    {
        Children = Label(), IsEnabled = IsEnabled, IsAccent = IsAccent, OnClick = OnClick,
        Command = Command, CommandParameter = CommandParameter,
    }, IsSubtle ? "fw-input-button fw-subtle" : "fw-input-button");
}

public sealed partial class RepeatButton : FluentButtonBase
{
    public RepeatButton() { }
    public RepeatButton(string content, Action<PointerEvent>? onClick = null) => (Content, OnClick) = (content, onClick);
    public int Delay { get; set; } = 250;
    public int Interval { get; set; } = 250;
    public bool IsAccent { get; set; }

    protected override Node Build() => Decorate(new Native.RepeatButton
    {
        Children = Label(), IsEnabled = IsEnabled, OnClick = OnClick, Command = Command,
        CommandParameter = CommandParameter, Delay = Math.Max(0, Delay), Interval = Math.Max(1, Interval),
    }, IsAccent ? "fw-input-button accent" : "fw-input-button");
}

public sealed partial class HyperlinkButton : FluentButtonBase
{
    public HyperlinkButton() { }
    public HyperlinkButton(string content, string? navigateUri = null) => (Content, NavigateUri) = (content, navigateUri);
    public string? NavigateUri { get; set; }
    /// <summary>The application handles the validated HTTP(S) destination.</summary>
    public Action<Uri>? OnNavigate { get; set; }
    /// <summary>Opt in to a persistent underline. The stock WinUI button has none.</summary>
    public bool Underline { get; set; }

    protected override Node Build() => Decorate(new Native.HyperlinkButton
    {
        Children = Label(), IsEnabled = IsEnabled, OnClick = OnClick, Command = Command,
        CommandParameter = CommandParameter, NavigateUri = NavigateUri, OnNavigate = OnNavigate,
    }, Underline ? "fw-input-link" : "fw-input-link fw-no-underline");
}

public sealed partial class ToggleButton : FluentButtonBase
{
    readonly Primitives.ControllableState<bool?> _checked = new();
    public ToggleButton() { }
    public ToggleButton(string content) => Content = content;
    public bool? IsChecked { get; set; }
    public bool? DefaultIsChecked { get; set; } = false;
    public bool IsThreeState { get; set; }
    public Action<bool?>? IsCheckedChanged { get; set; }
    public Action? Checked { get; set; }
    public Action? Unchecked { get; set; }
    public Action? Indeterminate { get; set; }

    protected override Node Build()
    {
        bool? value = _checked.Sync(IsChecked.HasValue, IsChecked, DefaultIsChecked, next =>
        {
            IsCheckedChanged?.Invoke(next);
            (next switch { true => Checked, false => Unchecked, _ => Indeterminate })?.Invoke();
        });
        var button = Decorate(new Native.Button
        {
            Children = Label(), IsEnabled = IsEnabled, IsAccent = value == true,
            Command = Command, CommandParameter = CommandParameter,
            OnClick = e =>
            {
                _checked.Update(v => v switch { false => true, true when IsThreeState => null, _ => false });
                OnClick?.Invoke(e);
            },
        }, "fw-input-button fw-input-toggle");
        var attributes = CopyAttributes();
        attributes["aria-pressed"] = value switch { true => "true", false => "false", _ => "mixed" };
        button.Attributes = attributes;
        return button;
    }
}

public sealed partial class DropDownButton : FluentInput
{
    public DropDownButton() { }
    public DropDownButton(string content) => Content = content;
    public object? Content { get; set; }
    public NodeList? Children { get; set; }
    /// <summary>Flat menu entries using <see cref="Native.MenuFlyoutItem"/>.</summary>
    public NodeList? Items { get; set; }
    public string? MenuAriaLabel { get; set; }
    public bool? IsOpen { get; set; }
    public bool DefaultIsOpen { get; set; }
    public Action<bool>? IsOpenChanged { get; set; }
    public Primitives.Placement Placement { get; set; } = Primitives.Placement.BottomStart;

    protected override Node Build()
    {
        var button = Decorate(new Native.DropDownButton
        {
            Content = Content, Children = Children, Items = Items, MenuAriaLabel = MenuAriaLabel,
            IsEnabled = IsEnabled, IsOpen = IsOpen, DefaultIsOpen = DefaultIsOpen,
            IsOpenChanged = IsOpenChanged, Placement = Placement,
        }, "fw-input-dropdown");
        var attributes = CopyAttributes();
        SmallChevronMotion.Wire(attributes, IsEnabled, triggerPart: "trigger");
        button.Attributes = attributes;
        return button;
    }
}

public partial class SplitButton : FluentButtonBase
{
    public SplitButton() { }
    public SplitButton(string content, Action<PointerEvent>? onClick = null) => (Content, OnClick) = (content, onClick);
    /// <summary>Menu entries using <see cref="Native.MenuItem"/>, with optional nested items.</summary>
    public NodeList? Items { get; set; }
    public string? MenuAriaLabel { get; set; }
    public string? DropDownAriaLabel { get; set; }
    /// <summary>Accessible name for the primary action; defaults to the explicit group AriaLabel.</summary>
    public string? PrimaryAriaLabel { get; set; }
    public bool? IsOpen { get; set; }
    public bool DefaultIsOpen { get; set; }
    public Action<bool>? IsOpenChanged { get; set; }

    protected void ApplyPrimaryAccessibleName()
    {
        var label = !string.IsNullOrWhiteSpace(PrimaryAriaLabel) ? PrimaryAriaLabel :
            !string.IsNullOrWhiteSpace(AriaLabel) ? AriaLabel : null;
        UseEffect(() =>
        {
            if (label is null || Root is not { } root) return null;
            Element? primary = null;

            void Update(UIRoot _)
            {
                if (primary is not { IsAttached: true } || !ReferenceEquals(primary.Root, root))
                {
                    // Use only this component's host roots (not the window tree or its popup).
                    // Leaving the native Ref untouched also preserves its internal focus-restoration ref.
                    primary = null;
                    foreach (var group in GetRootElements())
                    {
                        if (group.GetAttribute("part") != "group") continue;
                        foreach (var child in group.Children)
                        {
                            if (child is not ButtonElement || child.GetAttribute("part") != "primary") continue;
                            primary = child;
                            break;
                        }
                        if (primary is not null) break;
                    }
                }
                primary?.SetAttributeOverride("aria-label", label);
            }

            Update(root);
            root.LayoutCompleted += Update;
            return () =>
            {
                root.LayoutCompleted -= Update;
                if (primary?.GetAttributeOverride("aria-label") == label)
                    primary.SetAttributeOverride("aria-label", null);
            };
        }, label);
    }

    protected override Node Build()
    {
        var button = Decorate(new Native.SplitButton
        {
            Children = Label(), IsEnabled = IsEnabled, OnClick = OnClick, Command = Command,
            CommandParameter = CommandParameter, Items = Items, MenuAriaLabel = MenuAriaLabel,
            DropDownAriaLabel = DropDownAriaLabel, IsOpen = IsOpen, DefaultIsOpen = DefaultIsOpen,
            IsOpenChanged = IsOpenChanged,
        }, "fw-input-split");
        var attributes = CopyAttributes();
        SmallChevronMotion.Wire(attributes, IsEnabled, triggerPart: "toggle");
        button.Attributes = attributes;
        ApplyPrimaryAccessibleName();
        return button;
    }
}

public sealed partial class ToggleSplitButton : SplitButton
{
    public ToggleSplitButton() { }
    public ToggleSplitButton(string content) : base(content) { }
    public bool? IsChecked { get; set; }
    public bool DefaultIsChecked { get; set; }
    public Action<bool>? IsCheckedChanged { get; set; }

    protected override Node Build()
    {
        var button = Decorate(new Native.ToggleSplitButton
        {
            Children = Label(), IsEnabled = IsEnabled, OnClick = OnClick, Command = Command,
            CommandParameter = CommandParameter, Items = Items, MenuAriaLabel = MenuAriaLabel,
            DropDownAriaLabel = DropDownAriaLabel, IsOpen = IsOpen, DefaultIsOpen = DefaultIsOpen,
            IsOpenChanged = IsOpenChanged, IsChecked = IsChecked, DefaultIsChecked = DefaultIsChecked,
            IsCheckedChanged = IsCheckedChanged,
        }, Content is IconElement && Children is null ? "fw-input-split fw-toggle-split-icon" : "fw-input-split");
        var attributes = CopyAttributes();
        SmallChevronMotion.Wire(attributes, IsEnabled, triggerPart: "toggle");
        button.Attributes = attributes;
        ApplyPrimaryAccessibleName();
        return button;
    }
}
