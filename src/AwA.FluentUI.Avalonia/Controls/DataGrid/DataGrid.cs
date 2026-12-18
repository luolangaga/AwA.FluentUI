using System.Collections;
using NativeDataGrid = global::Avalonia.Controls.DataGrid;
using NativeDataGridColumn = global::Avalonia.Controls.DataGridColumn;

namespace AwA.FluentUI.Avalonia;

/// <summary>
/// Editable retained grid built on Avalonia DataGrid. Uses the native column collection,
/// selection, sorting, and cell and row edit lifecycle without projecting row data.
/// </summary>
public sealed class DataGrid : NativeDataGrid
{
    public DataGrid() => Classes.Add("aw-fluent-data-grid");

    /// <summary>
    /// Uses the original row source. Supplying columns disables auto-generation; without
    /// columns, the native AutoGenerateColumns default is left unchanged.
    /// </summary>
    public DataGrid(IEnumerable rows, params NativeDataGridColumn[] columns) : this()
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(columns);

        if (columns.Length != 0)
        {
            AutoGenerateColumns = false;
            foreach (var column in columns)
                Columns.Add(column);
        }

        ItemsSource = rows;
    }

    protected override Type StyleKeyOverride => typeof(NativeDataGrid);
}
