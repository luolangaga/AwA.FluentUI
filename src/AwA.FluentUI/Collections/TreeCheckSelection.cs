using NativeTreeItem = AwAUI.Controls.TreeViewItem;

namespace AwA.FluentUI;

/// <summary>Chooses how an item participates in tree selection.</summary>
public enum TreeViewSelectionMode { None, Single, Multiple }

internal sealed class TreeCheckSelection
{
    sealed class Entry(object key, bool enabled, int index)
    {
        public object Key { get; } = key;
        public bool Enabled { get; } = enabled;
        public int Index { get; } = index;
        public List<Entry> Children { get; } = [];
        public string State { get; set; } = "off";
    }

    readonly Dictionary<object, Entry> _byKey = [];
    readonly List<Entry> _preorder = [];
    readonly List<Entry> _roots = [];
    readonly HashSet<object> _checkedLeaves = [];

    public TreeCheckSelection(IReadOnlyList<NativeTreeItem>? items,
        IReadOnlyDictionary<object, IReadOnlyList<NativeTreeItem>> lazyChildren,
        IEnumerable<object> selectedKeys)
    {
        if (items is not null)
            foreach (var item in items) _roots.Add(Add(item, true, lazyChildren));

        foreach (var key in selectedKeys)
            if (_byKey.TryGetValue(key, out var entry)) Mark(entry, true);
        Recalculate();
    }

    Entry Add(NativeTreeItem item, bool enabled,
        IReadOnlyDictionary<object, IReadOnlyList<NativeTreeItem>> cached)
    {
        var entry = new Entry(item.Key, enabled && item.IsEnabled, _preorder.Count);
        _byKey.Add(item.Key, entry);
        _preorder.Add(entry);
        var children = item.Children;
        if (children is null) cached.TryGetValue(item.Key, out children);
        if (children is not null)
            foreach (var child in children) entry.Children.Add(Add(child, entry.Enabled, cached));
        return entry;
    }

    public IReadOnlyList<object> SelectedKeys { get; private set; } = [];
    public int IndexOf(object key) => _byKey.TryGetValue(key, out var entry) ? entry.Index : -1;
    public string StateOf(int index) => (uint)index < (uint)_preorder.Count ? _preorder[index].State : "off";

    public bool Toggle(object key)
    {
        if (!_byKey.TryGetValue(key, out var entry) || !entry.Enabled) return false;
        Mark(entry, entry.State != "on");
        Recalculate();
        return true;
    }

    void Mark(Entry entry, bool selected)
    {
        if (!entry.Enabled) return;
        bool any = false;
        foreach (var child in entry.Children)
        {
            if (!child.Enabled) continue;
            any = true;
            Mark(child, selected);
        }
        if (any) return;
        if (selected) _checkedLeaves.Add(entry.Key);
        else _checkedLeaves.Remove(entry.Key);
    }

    string Calculate(Entry entry)
    {
        if (!entry.Enabled) return entry.State = "off";
        int total = 0, selected = 0;
        bool partlySelected = false;
        foreach (var child in entry.Children)
        {
            if (!child.Enabled) continue;
            total++;
            var value = Calculate(child);
            if (value != "off") partlySelected = true;
            if (value == "on") selected++;
        }
        if (total == 0) return entry.State = _checkedLeaves.Contains(entry.Key) ? "on" : "off";
        return entry.State = selected == total ? "on" : partlySelected ? "mixed" : "off";
    }

    void Recalculate()
    {
        foreach (var root in _roots) Calculate(root);
        SelectedKeys = _preorder.Where(entry => entry.State == "on").Select(entry => entry.Key).ToArray();
    }
}
