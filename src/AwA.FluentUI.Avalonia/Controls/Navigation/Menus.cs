using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using NativeMenu = global::Avalonia.Controls.Menu;
using NativeMenuItem = global::Avalonia.Controls.MenuItem;
using NativeSeparator = global::Avalonia.Controls.Separator;
using NativeMenuFlyout = global::Avalonia.Controls.MenuFlyout;
using NativeContextMenu = global::Avalonia.Controls.ContextMenu;

namespace AwA.FluentUI.Avalonia;

/// <summary>A menu strip inheriting native menu focus, access keys, and submenu navigation.</summary>
public class MenuBar : NativeMenu
{
    public MenuBar() => Classes.Add("aw-fluent-menu-bar");

    public MenuBar(params MenuBarItem[] items) : this()
    {
        ArgumentNullException.ThrowIfNull(items);
        foreach (var item in items)
            Items.Add(item);
    }

    protected override Type StyleKeyOverride => typeof(NativeMenu);
}

/// <summary>A top-level menu heading; bind Header or populate the native Items collection.</summary>
public class MenuBarItem : NativeMenuItem
{
    static MenuBarItem() => IsSubMenuOpenProperty.OverrideMetadata<MenuBarItem>(
        new StyledPropertyMetadata<bool>(defaultBindingMode: BindingMode.TwoWay));

    public MenuBarItem() => Classes.Add("aw-fluent-menu-heading");

    public MenuBarItem(object? title, params Control[] items) : this()
    {
        Header = title;
        MenuSurfaces.AddItems(Items, items);
    }

    /// <summary>Convenience alias for Header. Bind Header directly in XAML.</summary>
    public object? Title { get => Header; set => Header = value; }

    protected override Type StyleKeyOverride => typeof(NativeMenuItem);
    protected override bool IsEnabledCore => base.IsEnabledCore && ItemCount > 0;
}

/// <summary>A native command item shared by menu bars, flyouts, and context menus.</summary>
/// <remarks>
/// Use Header for binding, Command and CommandParameter for actions, and HotKey
/// for a real shortcut. InputGesture sets only the displayed gesture.
/// </remarks>
public class MenuFlyoutItem : NativeMenuItem
{
    public MenuFlyoutItem() => Classes.Add("aw-fluent-menu-item");

    public MenuFlyoutItem(object? text) : this() => Header = text;

    /// <summary>Convenience alias for a string Header. Bind Header directly in XAML.</summary>
    public string? Text { get => Header as string; set => Header = value; }

    protected override Type StyleKeyOverride => typeof(NativeMenuItem);
}

/// <summary>A native cascading submenu that opens only when it has children.</summary>
public sealed class MenuFlyoutSubItem : MenuFlyoutItem
{
    public MenuFlyoutSubItem() { }

    public MenuFlyoutSubItem(object? text, params Control[] items) : base(text) =>
        MenuSurfaces.AddItems(Items, items);

    protected override bool IsEnabledCore => base.IsEnabledCore && ItemCount > 0;
}

/// <summary>A native checkable menu item; IsChecked binds two-way by default.</summary>
public class ToggleMenuFlyoutItem : MenuFlyoutItem
{
    static ToggleMenuFlyoutItem() => IsCheckedProperty.OverrideMetadata<ToggleMenuFlyoutItem>(
        new StyledPropertyMetadata<bool>(defaultBindingMode: BindingMode.TwoWay));

    public ToggleMenuFlyoutItem() => SetCurrentValue(ToggleTypeProperty, MenuItemToggleType.CheckBox);

    public ToggleMenuFlyoutItem(object? text, bool isChecked = false) : this()
    {
        Header = text;
        IsChecked = isChecked;
    }
}

/// <summary>A single-select menu item using Avalonia's native radio grouping.</summary>
public sealed class RadioMenuFlyoutItem : ToggleMenuFlyoutItem
{
    public RadioMenuFlyoutItem() => SetCurrentValue(ToggleTypeProperty, MenuItemToggleType.Radio);

    public RadioMenuFlyoutItem(object? text, string? groupName, bool isChecked = false) : this()
    {
        Header = text;
        GroupName = groupName;
        IsChecked = isChecked;
    }
}

public sealed class MenuFlyoutSeparator : NativeSeparator
{
    protected override Type StyleKeyOverride => typeof(NativeSeparator);
}

/// <summary>Creates native Avalonia menus without an adapter, cloned items, or a replacement popup.</summary>
public static class MenuSurfaces
{
    /// <summary>Use with Button.Flyout, Control.ContextFlyout, or ShowAt on a mounted anchor.</summary>
    public static NativeMenuFlyout CreateFlyout(params Control[] items)
    {
        var menu = new AwAMenuFlyout();
        AddItems(menu.Items, items);
        return menu;
    }

    /// <summary>Assign to Control.ContextMenu for native pointer and keyboard context requests.</summary>
    public static NativeContextMenu CreateContextMenu(params Control[] items)
    {
        var menu = new NativeContextMenu();
        AddItems(menu.Items, items);
        return menu;
    }

    // Each supplied control should belong to only one menu instance, just like native Items.
    internal static void AddItems(System.Collections.IList target, Control[] items)
    {
        ArgumentNullException.ThrowIfNull(items);
        foreach (var item in items)
            target.Add(item);
    }
}
