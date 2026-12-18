using System.Collections;
using global::Avalonia.Controls.Templates;
using NativeListBox = global::Avalonia.Controls.ListBox;
using NativeListBoxItem = global::Avalonia.Controls.ListBoxItem;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// A retained list with Avalonia's native selection model, scrolling, and item virtualization.
/// Supplies the original item reference to the selection model, independent of display text.
/// </summary>
public sealed class ListView : NativeListBox
{
    public ListView() => Classes.Add("aw-fluent-list-view");

    public ListView(IEnumerable items, IDataTemplate? itemTemplate = null) : this()
    {
        ArgumentNullException.ThrowIfNull(items);
        ItemTemplate = itemTemplate;
        ItemsSource = items;
    }

    protected override Type StyleKeyOverride => typeof(NativeListBox);
}

/// <summary>A native list row for lists defined with controls rather than data binding.</summary>
public sealed class ListViewItem : NativeListBoxItem
{
    public ListViewItem() => Classes.Add("aw-fluent-list-view-item");

    public ListViewItem(object? content) : this() => Content = content;

    protected override Type StyleKeyOverride => typeof(NativeListBoxItem);
}
