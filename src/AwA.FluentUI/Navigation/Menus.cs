using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using Native = AwAUI.Controls;

namespace AwA.FluentUI;

/// <summary>Action data shared by flat flyouts, nested submenus and menu bars.</summary>
public class MenuFlyoutItem(string text = "", Action? click = null, string? icon = null)
{
    public string Text { get; set; } = text;
    public string? Icon { get; set; } = icon;
    public Action? Click { get; set; } = click;
    public object? Tag { get; set; }
    public ICommand? Command { get; set; }
    public object? CommandParameter { get; set; }
    public string? KeyboardAcceleratorTextOverride { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool PreventDismissOnPointer { get; set; }
    public bool CanInvoke => IsEnabled && this is not (MenuFlyoutSeparator or MenuFlyoutSubItem) && (Command?.CanExecute(CommandParameter) ?? true);

    public bool Invoke(IEnumerable<MenuFlyoutItem>? siblings = null)
    {
        if (!CanInvoke) return false;
        UpdateSelection(siblings ?? []);
        Click?.Invoke();
        Command?.Execute(CommandParameter);
        return true;
    }

    internal virtual void UpdateSelection(IEnumerable<MenuFlyoutItem> siblings) { }
}

public sealed class MenuFlyoutSeparator : MenuFlyoutItem;
public sealed class MenuFlyoutSubItem(string text = "", params MenuFlyoutItem[] items) : MenuFlyoutItem(text)
{
    public IReadOnlyList<MenuFlyoutItem> Items { get; set; } = items;
}

public class ToggleMenuFlyoutItem(string text = "", bool isChecked = false, Action<bool>? changed = null) : MenuFlyoutItem(text)
{
    public bool IsChecked { get; set; } = isChecked;
    public Action<bool>? IsCheckedChanged { get; set; } = changed;
    internal void Check(bool value)
    {
        if (value == IsChecked) return;
        IsChecked = value;
        IsCheckedChanged?.Invoke(value);
    }
    internal override void UpdateSelection(IEnumerable<MenuFlyoutItem> siblings) => Check(!IsChecked);
}

public sealed class RadioMenuFlyoutItem(string text = "", string groupName = "", bool isChecked = false) : ToggleMenuFlyoutItem(text, isChecked)
{
    public string GroupName { get; set; } = groupName;
    internal override void UpdateSelection(IEnumerable<MenuFlyoutItem> siblings)
    {
        foreach (var other in siblings.OfType<RadioMenuFlyoutItem>())
            if (other != this && other.GroupName == GroupName) other.Check(false);
        Check(true);
    }
}

internal static class MenuParts
{
    internal static NodeList Build(IReadOnlyList<MenuFlyoutItem> items, Action refresh, bool nested, bool menuBar = false)
    {
        var result = new NodeList();
        bool icons = items.Any(i => i.Icon != null);
        bool checks = items.Any(i => i is ToggleMenuFlyoutItem);
        foreach (var item in items)
        {
            if (item is MenuFlyoutSeparator)
            {
                result.Add(new Div { Role = Role.Separator, Class = "fl-menu-rule" });
                continue;
            }
            var toggle = item as ToggleMenuFlyoutItem;
            var label = new AwAUI.UI.Span { Class = "fl-menu-label" };
            if (checks && (!nested || toggle == null))
                label.Children.Add(NavParts.Glyph(toggle?.IsChecked == true ? item is RadioMenuFlyoutItem ? "\uE915" : "\uE73E" : ""));
            if (icons) label.Children.Add(NavParts.Glyph(item.Icon ?? ""));
            label.Children.Add(new Text(item.Text));
            void Invoke(PointerEvent e)
            {
                if (e.DefaultPrevented || !item.CanInvoke) return;
                item.UpdateSelection(items);
                item.Click?.Invoke();
                if (toggle != null) refresh();
                // The native menu normally executes ICommand and closes the entire chain.
                if (!item.PreventDismissOnPointer || e.IsSynthetic) return;
                e.PreventDefault();
                if (item.CanInvoke) item.Command?.Execute(item.CommandParameter);
            }
            if (nested)
            {
                result.Add(new Native.MenuItem
                {
                    Key = item, Class = menuBar ? "fl-menu-item fl-menubar-entry" : "fl-menu-item", Header = label, TextValue = item.Text,
                    InputGesture = item.KeyboardAcceleratorTextOverride,
                    Command = item.Command, CommandParameter = item.CommandParameter, OnClick = Invoke,
                    IsChecked = toggle?.IsChecked, IsRadio = item is RadioMenuFlyoutItem,
                    IsEnabled = item.IsEnabled && item is not MenuFlyoutSubItem { Items.Count: 0 },
                    Children = item is MenuFlyoutSubItem sub ? Build(sub.Items, refresh, true) : null
                });
            }
            else
            {
                if (item.KeyboardAcceleratorTextOverride is { } gesture)
                    label.Children.Add(new AwAUI.UI.Span { Class = "fl-menu-gesture", Children = [new Text(gesture)] });
                var entry = new Native.MenuFlyoutItem
                {
                    Key = item, Class = "fl-menu-item", Content = label, IsEnabled = item.IsEnabled,
                    AriaLabel = item.Text, TextValue = item.Text, OnClick = Invoke,
                    Command = item.Command, CommandParameter = item.CommandParameter
                };
                if (toggle != null) entry.Attributes = new AttributeDictionary
                {
                    ["role"] = item is RadioMenuFlyoutItem ? "menuitemradio" : "menuitemcheckbox",
                    ["aria-checked"] = toggle.IsChecked ? "true" : "false"
                };
                result.Add(entry);
            }
        }
        return result;
    }
}

public sealed partial class MenuFlyout(string trigger = "菜单", params MenuFlyoutItem[] items) : Component
{
    private bool _open;
    public object Trigger { get; set; } = trigger;
    public string? TriggerAriaLabel { get; set; }
    public string TriggerClass { get; set; } = "fl-menu-button";
    public IReadOnlyList<MenuFlyoutItem> Items { get; set; } = items;
    public bool IsEnabled { get; set; } = true;
    public Placement Placement { get; set; } = Placement.BottomStart;
    public bool IsOpen { get => _open; set { if (_open != value) { _open = value; Invalidate(); } } }
    public Action<bool>? IsOpenChanged { get; set; }
    public Action? Opened { get; set; }
    public Action? Closed { get; set; }
    public void Show() => SetOpen(true);
    public void Hide() => SetOpen(false);
    private void SetOpen(bool value)
    {
        if (value == _open || (value && (!IsEnabled || Items.Count == 0))) return;
        _open = value;
        Invalidate();
        IsOpenChanged?.Invoke(value);
        (value ? Opened : Closed)?.Invoke();
    }
    protected override Node Build()
    {
        bool nested = Items.Any(i => i is MenuFlyoutSubItem);
        var children = MenuParts.Build(Items, () => Invalidate(), nested);
        if (nested) return new Native.Menu
        {
            Class = "fl-menu-bar fl-standalone", Children = [new Native.MenuItem
            {
                Header = Trigger, Class = TriggerClass, IsEnabled = IsEnabled,
                TextValue = TriggerAriaLabel ?? Trigger as string,
                IsSubMenuOpen = _open, IsSubMenuOpenChanged = SetOpen, Children = children
            }]
        };
        return new Native.MenuFlyout
        {
            Trigger = Trigger, TriggerClass = TriggerClass, TriggerAriaLabel = TriggerAriaLabel ?? Trigger as string,
            IsEnabled = IsEnabled && Items.Count > 0, IsOpen = _open, IsOpenChanged = SetOpen,
            Placement = Placement, Children = children
        };
    }
}

public sealed class MenuBarItem(string title = "", params MenuFlyoutItem[] items)
{
    public string Title { get; set; } = title;
    public bool IsEnabled { get; set; } = true;
    public IReadOnlyList<MenuFlyoutItem> Items { get; set; } = items;
    public Action<bool>? IsOpenChanged { get; set; }
}

public sealed partial class MenuBar(params MenuBarItem[] items) : Component
{
    public IReadOnlyList<MenuBarItem> Items { get; set; } = items;
    public bool IsEnabled { get; set; } = true;
    protected override Node Build()
    {
        var bar = new Native.Menu { Class = "fl-menu-bar", Children = [] };
        foreach (var item in Items)
            bar.Children.Add(new Native.MenuItem
            {
                Key = item, Class = "fl-menu-heading", Header = item.Title, TextValue = item.Title,
                IsEnabled = IsEnabled && item.IsEnabled && item.Items.Count != 0,
                IsSubMenuOpenChanged = item.IsOpenChanged,
                Children = MenuParts.Build(item.Items, () => Invalidate(), true, menuBar: true)
            });
        return bar;
    }
}
