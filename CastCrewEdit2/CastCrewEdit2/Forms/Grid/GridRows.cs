using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;

/// <summary>
/// Builds unattached rows for <see cref="DataGridViewRowCollection.AddRange"/> (one layout pass instead of one per <c>Rows.Add()</c>).
/// </summary>
internal static class GridRows
{
    /// <summary>
    /// Creates an unattached row like <c>Rows.Add()</c> does: a clone of the row template with one cell per column.
    /// </summary>
    internal static DataGridViewRow CreateDetachedRow(this DataGridView dataGridView)
    {
        var row = (DataGridViewRow)dataGridView.RowTemplate.Clone();

        row.CreateCells(dataGridView);

        return row;
    }

    /// <summary>
    /// Sets a cell value by column name. Unattached rows can't resolve column names themselves, so the grid's column index is used.
    /// </summary>
    internal static void SetValue(this DataGridViewRow row
        , DataGridView dataGridView
        , string columnName
        , object value)
        => row.Cells[dataGridView.Columns[columnName].Index].Value = value;
}
