using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using NativeDropDownButton = global::Avalonia.Controls.DropDownButton;

namespace AwA.FluentUI.Avalonia;

/// <summary>A retained chevron button for native Avalonia menus and custom flyouts.</summary>
public sealed class DropDownButton : NativeDropDownButton
{
    public DropDownButton() => Classes.Add("aw-fluent-drop-down-button");

    public DropDownButton(object? content, FlyoutBase? flyout = null) : this()
    {
        Content = content;
        Flyout = flyout;
    }

    protected override Type StyleKeyOverride => typeof(NativeDropDownButton);

    /// <summary>Creates a drop-down backed by a native menu without replacing the item source.</summary>
    public static DropDownButton FromMenu(object? content, System.Collections.IEnumerable items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return new DropDownButton(content, new global::Avalonia.Controls.MenuFlyout { ItemsSource = items });
    }
}
