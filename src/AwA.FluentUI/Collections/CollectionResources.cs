using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using AwAUI.UI;
using Native = AwAUI.Controls;
using UiText = AwAUI.UI.Text;

namespace AwA.FluentUI;

/// <summary>Nonvisual item template. No wrapper is inserted around the rendered node.</summary>
public sealed class DataTemplate(Func<object?, Node> create)
{
    public Node LoadContent(object? item) => create(item);
    public static implicit operator Func<object?, Node>(DataTemplate template) => template.LoadContent;
}

public sealed class DataTemplateSelector(Func<object?, DataTemplate?> select)
{
    public DataTemplate? DefaultTemplate { get; init; }
    public DataTemplate? SelectTemplate(object? item) => select(item) ?? DefaultTemplate;
}

public sealed record CollectionViewGroup(object? Group, IReadOnlyList<object?> GroupItems);

/// <summary>Flattens grouped data for selection while retaining each header and its contiguous range.</summary>
public sealed class CollectionViewSource : IEnumerable<object?>
{
    public IEnumerable? Source { get; set; }
    public bool IsSourceGrouped { get; set; }
    public string ItemsPath { get; set; } = "Items";
    public Func<object?, IEnumerable?>? GroupItemsSelector { get; set; }
    [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Trimming", "IL2075",
        Justification = "Group items are resolved by name against app data, which keeps those properties alive.")]
    private IEnumerable? ReadItems(object? group)
    {
        if (GroupItemsSelector != null) return GroupItemsSelector(group);
        if (group is CollectionViewGroup known) return known.GroupItems;
        object? value = group;
        foreach (var segment in ItemsPath.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (value == null) break;
            value = value is IDictionary dictionary ? dictionary[segment] : value.GetType().GetProperty(segment)?.GetValue(value);
        }
        return value as IEnumerable;
    }
    public IReadOnlyList<CollectionViewGroup> CollectionGroups => IsSourceGrouped && Source != null
        ? Source.Cast<object?>().Select(g => new CollectionViewGroup(g is CollectionViewGroup group ? group.Group : g,
            ReadItems(g)?.Cast<object?>().ToArray() ?? [])).ToArray() : [];
    public IReadOnlyList<object?> Groups => CollectionGroups.Select(g => g.Group).ToArray();
    public IReadOnlyList<object?> View => IsSourceGrouped ? CollectionGroups.SelectMany(g => g.GroupItems).ToArray()
        : Source?.Cast<object?>().ToArray() ?? [];
    public IEnumerator<object?> GetEnumerator() => View.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class GroupStyle
{
    public DataTemplate? HeaderTemplate { get; init; }
    public bool HidesIfEmpty { get; init; }
    public int Spacing { get; init; } = 6;
    internal Node Arrange(NodeList items, IReadOnlyList<CollectionViewGroup> groups, Func<NodeList, Node>? panel)
    {
        var container = new Div { Style = $"display:flex;flex-direction:column;gap:{Math.Max(0, Spacing)}px;" };
        int index = 0;
        foreach (var group in groups)
        {
            if (HidesIfEmpty && group.GroupItems.Count == 0) continue;
            var section = new Div();
            section.Attributes["role"] = "group";
            section.AriaLabel = group.Group?.ToString();
            section.Children.Add(HeaderTemplate?.LoadContent(group.Group) ?? new Div { Style = "font-weight:600;padding:6px 12px;", Children = [new UiText(section.AriaLabel ?? "")] });
            NodeList rows = [];
            for (int i = 0; i < group.GroupItems.Count && index < items.Count; i++) rows.Add(items[index++]);
            section.Children.Add(panel?.Invoke(rows) ?? new Div { Children = rows });
            container.Children.Add(section);
        }
        return container;
    }
}

public class TreeViewNode
{
    public TreeViewNode() { }
    public TreeViewNode(object key, string content, params TreeViewNode[] children)
    {
        Key = key;
        Content = content;
        Children = children;
    }
    public object Key { get; set; } = new object();
    public string Content { get; set; } = "";
    public bool IsEnabled { get; set; } = true;
    public bool IsExpanded { get; set; }
    public bool IsSelected { get; set; }
    public bool HasUnrealizedChildren { get; set; }
    public IReadOnlyList<TreeViewNode> Children { get; set; } = [];
    internal Native.TreeViewItem Snapshot() => new(Key, Content, HasUnrealizedChildren && Children.Count == 0 ? null : Children.Select(x => x.Snapshot()).ToArray(), IsEnabled, HasUnrealizedChildren || Children.Count > 0);
    internal IEnumerable<TreeViewNode> Walk()
    {
        yield return this;
        foreach (var child in Children)
            foreach (var descendant in child.Walk()) yield return descendant;
    }
}

public sealed class TreeViewItem : TreeViewNode
{
    public TreeViewItem() { }
    public TreeViewItem(object key, string header, params TreeViewNode[] children) : base(key, header, children) { }
    public string Header { get => Content; set => Content = value; }
    public Node? HeaderContent { get; set; }
}

/// <summary>Notifies an attached SwipeControl after committed vector changes.</summary>
public sealed class SwipeItems : ObservableCollection<SwipeItem>
{
    public SwipeItems() { }
    public SwipeItems(SwipeMode mode, params SwipeItem[] entries)
    {
        Mode = mode;
        ReplaceAll(entries);
    }
    private SwipeMode _mode;
    public SwipeMode Mode
    {
        get => _mode;
        set
        {
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value));
            Validate(value, Count);
            if (_mode == value) return;
            _mode = value;
            OnPropertyChanged(new(nameof(Mode)));
        }
    }
    public int Size => Count;
    public SwipeItem GetAt(int index) => this[index];
    public void SetAt(int index, SwipeItem value) => this[index] = value;
    public void InsertAt(int index, SwipeItem value) => Insert(index, value);
    public void Append(SwipeItem value) => Add(value);
    public void RemoveAtEnd() => RemoveAt(Count - 1);
    public IReadOnlyList<SwipeItem> GetView() => Array.AsReadOnly(this.ToArray());
    private static void Validate(SwipeMode mode, int count)
    {
        if (mode == SwipeMode.Execute && count > 1) throw new InvalidOperationException("Execute mode supports only one swipe action.");
    }
    protected override void InsertItem(int index, SwipeItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Validate(Mode, Count + 1);
        base.InsertItem(index, item);
    }
    protected override void SetItem(int index, SwipeItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        base.SetItem(index, item);
    }
    public void ReplaceAll(IEnumerable<SwipeItem> items)
    {
        var next = items.ToArray();
        Validate(Mode, next.Length);
        foreach (var item in next) ArgumentNullException.ThrowIfNull(item);
        CheckReentrancy();
        Items.Clear();
        foreach (var item in next) Items.Add(item);
        OnPropertyChanged(new(nameof(Count)));
        OnPropertyChanged(new("Item[]"));
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
    }
}
