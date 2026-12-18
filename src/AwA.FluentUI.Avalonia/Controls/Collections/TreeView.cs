using System.Collections;
using global::Avalonia.Controls.Templates;
using NativeControl = global::Avalonia.Controls.Control;
using NativeTextBlock = global::Avalonia.Controls.TextBlock;
using NativeTreeView = global::Avalonia.Controls.TreeView;
using NativeTreeViewItem = global::Avalonia.Controls.TreeViewItem;

namespace AwA.FluentUI.Avalonia;

/// <summary>A retained hierarchy with native expansion, keyboard navigation and single or multiple selection.</summary>
public sealed class TreeView : NativeTreeView
{
    public TreeView() => Classes.Add("aw-fluent-tree-view");

    public TreeView(IEnumerable roots, ITreeDataTemplate? itemTemplate = null) : this()
    {
        ArgumentNullException.ThrowIfNull(roots);
        ItemTemplate = itemTemplate;
        ItemsSource = roots;
    }

    protected override Type StyleKeyOverride => typeof(NativeTreeView);

    /// <summary>
    /// Uses original root and child data without flattening or projecting it for selection.
    /// Return observable child collections for incremental changes. Use a native TreeDataTemplate
    /// with a child-source binding if a model can replace its whole child collection.
    /// </summary>
    public static TreeView FromHierarchy<T>(
        IEnumerable<T> roots,
        Func<T, IEnumerable<T>?> children,
        Func<T, NativeControl>? buildHeader = null)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(children);
        var template = new FuncTreeDataTemplate<T>(
            (item, _) => buildHeader?.Invoke(item) ?? new NativeTextBlock { Text = item?.ToString() },
            item => children(item) ?? Array.Empty<T>());
        return new TreeView(roots, template);
    }
}

/// <summary>An explicit native tree node with optionally observable child items.</summary>
public sealed class TreeViewItem : NativeTreeViewItem
{
    public TreeViewItem() => Classes.Add("aw-fluent-tree-view-item");

    public TreeViewItem(object? header, IEnumerable? children = null) : this()
    {
        Header = header;
        ItemsSource = children;
    }

    protected override Type StyleKeyOverride => typeof(NativeTreeViewItem);
}
