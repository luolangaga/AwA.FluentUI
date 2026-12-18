using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Data;

namespace AwA.FluentUI.Avalonia;

/// <summary>Creates native Avalonia columns, including their original binding and editing behavior.</summary>
public static class DataGridColumns
{
    /// <summary>Creates a text column. Pass a separate binding for each column.</summary>
    public static DataGridTextColumn Text(object? header, BindingBase binding, bool isReadOnly = false)
    {
        ArgumentNullException.ThrowIfNull(binding);
        return new DataGridTextColumn { Header = header, Binding = binding, IsReadOnly = isReadOnly };
    }

    /// <summary>Creates a checkbox column for boolean or nullable boolean values.</summary>
    public static DataGridCheckBoxColumn CheckBox(
        object? header, BindingBase binding, bool isThreeState = false, bool isReadOnly = false)
    {
        ArgumentNullException.ThrowIfNull(binding);
        return new DataGridCheckBoxColumn
        {
            Header = header,
            Binding = binding,
            IsThreeState = isThreeState,
            IsReadOnly = isReadOnly
        };
    }

    /// <summary>Creates a display column that can be edited if an edit template is provided.</summary>
    public static DataGridTemplateColumn Template(
        object? header, IDataTemplate display, IDataTemplate? editing = null, string? sortMemberPath = null)
    {
        ArgumentNullException.ThrowIfNull(display);
        var column = new DataGridTemplateColumn { Header = header, CellTemplate = display };
        if (editing is not null)
            column.CellEditingTemplate = editing;
        if (sortMemberPath is not null)
            column.SortMemberPath = sortMemberPath;
        return column;
    }
}
