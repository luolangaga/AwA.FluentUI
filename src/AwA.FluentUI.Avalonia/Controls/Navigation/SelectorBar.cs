using global::Avalonia.Controls;

namespace AwA.FluentUI.Avalonia;

/// <summary>A single-selection, tab-style selector with native Avalonia keyboard and automation behavior.</summary>
public sealed class SelectorBar : TabControl
{
    public SelectorBar() => Classes.Add("aw-fluent-selector-bar");

    public SelectorBar(params SelectorBarItem[] items) : this()
    {
        foreach (var item in items)
            Items.Add(item);
    }

    protected override Type StyleKeyOverride => typeof(TabControl);
}

/// <summary>A selector label, optionally with retained content for the selected item.</summary>
public sealed class SelectorBarItem : TabItem
{
    public SelectorBarItem() => Classes.Add("aw-fluent-selector-bar-item");

    public SelectorBarItem(object? header, object? content = null) : this()
    {
        Header = header;
        Content = content;
    }

    protected override Type StyleKeyOverride => typeof(TabItem);
}
