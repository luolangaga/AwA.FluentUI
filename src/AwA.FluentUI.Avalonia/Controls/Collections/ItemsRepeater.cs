using System.Collections;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Layout;
using NativeItemsControl = global::Avalonia.Controls.ItemsControl;
using NativePanel = global::Avalonia.Controls.Panel;
using NativeScrollViewer = global::Avalonia.Controls.ScrollViewer;
using NativeUniformGrid = global::Avalonia.Controls.Primitives.UniformGrid;
using NativeVirtualizingStackPanel = global::Avalonia.Controls.VirtualizingStackPanel;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// Renders retained items without a selection model. The default stack virtualizes with a
/// bounded scroll viewport; other layout panels can be supplied through <see cref="NativeItemsControl.ItemsPanel"/>.
/// </summary>
public sealed class ItemsRepeater : NativeItemsControl
{
    static ItemsRepeater() => ItemsPanelProperty.OverrideDefaultValue<ItemsRepeater>(CreateStackLayout());

    public ItemsRepeater() => Classes.Add("aw-fluent-items-repeater");

    public ItemsRepeater(IEnumerable items, IDataTemplate? itemTemplate = null) : this()
    {
        ArgumentNullException.ThrowIfNull(items);
        ItemTemplate = itemTemplate;
        ItemsSource = items;
    }

    protected override Type StyleKeyOverride => typeof(NativeItemsControl);

    /// <summary>Creates a native virtualizing stack in the specified orientation.</summary>
    public static global::Avalonia.Controls.ITemplate<NativePanel?> CreateStackLayout(Orientation orientation = Orientation.Vertical) =>
        new FuncTemplate<NativePanel?>(() => new NativeVirtualizingStackPanel { Orientation = orientation });

    /// <summary>Creates a native, nonvirtualized uniform grid for collections of manageable size.</summary>
    public static global::Avalonia.Controls.ITemplate<NativePanel?> CreateUniformGridLayout(
        int columns, double rowSpacing = 0, double columnSpacing = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        if (!double.IsFinite(rowSpacing) || rowSpacing < 0)
            throw new ArgumentOutOfRangeException(nameof(rowSpacing));
        if (!double.IsFinite(columnSpacing) || columnSpacing < 0)
            throw new ArgumentOutOfRangeException(nameof(columnSpacing));

        return new FuncTemplate<NativePanel?>(() => new NativeUniformGrid
        {
            Columns = columns,
            RowSpacing = rowSpacing,
            ColumnSpacing = columnSpacing
        });
    }

    /// <summary>
    /// Hosts this repeater in a native ScrollViewer. Put the result in a layout that bounds
    /// the scrolling axis, and enable horizontal scrolling explicitly for a horizontal stack.
    /// </summary>
    public NativeScrollViewer WithScrolling(
        ScrollBarVisibility horizontal = ScrollBarVisibility.Disabled,
        ScrollBarVisibility vertical = ScrollBarVisibility.Auto) =>
        new()
        {
            Content = this,
            HorizontalScrollBarVisibility = horizontal,
            VerticalScrollBarVisibility = vertical
        };
}
