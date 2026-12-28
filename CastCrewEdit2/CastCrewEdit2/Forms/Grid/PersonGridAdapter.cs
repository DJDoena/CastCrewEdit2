using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;

/// <summary>
/// Grid code shared by <see cref="CastGridAdapter"/> and <see cref="CrewGridAdapter"/>.
/// Each row's <see cref="DataGridViewRow.Tag"/> holds its model (<see cref="CastInfo"/> / <see cref="CrewInfo"/>).
/// </summary>
internal static class PersonGridAdapter
{
    #region Services

    public static void GetBirthYears(this DataGridView dataGridView
        , Dictionary<string, PersonInfo> persons
        , DefaultValues defaultValues
        , Log log
        , bool isCast
        , Action<MessageEntry> addMessage
        , SetProgress setProgress)
        => dataGridView.RunInFillMode(() =>
        {
            var rows = dataGridView.Rows;

            BirthYearService.GetBirthYears(dataGridView.GetRowModels<PersonInfo>()
                , persons
                , defaultValues
                , log
                , isCast
                , addMessage
                , setProgress
                , (rowIndex, birthYear) => SetBirthYearCell(rows[rowIndex]
                    , birthYear
                    , isCast)
                , (rowIndex, firstRowIndex) => CopyBirthYearCell(rows[firstRowIndex], rows[rowIndex]));
        });

    public static void GetHeadshots(this DataGridView dataGridView
        , DefaultValues defaultValues
        , bool isCast
        , Action<MessageEntry> addMessage
        , SetProgress setProgress)
        => dataGridView.RunInFillMode(() => HeadshotService.GetHeadshots(dataGridView.GetRowModels<PersonInfo>()
            , defaultValues
            , isCast
            , addMessage
            , setProgress));

    private static void SetBirthYearCell(DataGridViewRow row
        , string birthYear
        , bool isCast)
    {
        var cell = row.Cells[ColumnNames.BirthYear];

        cell.Value = birthYear;

        if (!isCast || !((CastInfo)row.Tag).IsAdditionalRow)
        {
            cell.Style.BackColor = Color.White;
        }
    }

    private static void CopyBirthYearCell(DataGridViewRow firstRow, DataGridViewRow row)
    {
        var firstCell = firstRow.Cells[ColumnNames.BirthYear];

        var cell = row.Cells[ColumnNames.BirthYear];

        cell.Value = firstCell.Value;

        if (row.Tag is not CastInfo castMember || !castMember.IsAdditionalRow)
        {
            cell.Style.BackColor = firstCell.Style.BackColor;
        }
    }

    #endregion

    #region Columns and rows

    internal static T CreateColumn<T>(string name
        , string headerText
        , bool readOnly = false)
        where T : DataGridViewColumn, new()
        => new()
        {
            Name = name,
            HeaderText = headerText,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            ReadOnly = readOnly,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

    internal static DataGridViewDisableButtonColumn CreateButtonColumn(string name, string headerText)
        => new()
        {
            Name = name,
            HeaderText = headerText,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            Text = name,
            UseColumnTextForButtonValue = true,
        };

    /// <summary>
    /// Creates an unattached row with one cell per column (cloned from the column's cell template).
    /// </summary>
    internal static DataGridViewRow CreateRow(this DataGridView dataGridView)
    {
        var row = new DataGridViewRow();

        for (var columnIndex = 0; columnIndex < dataGridView.Columns.Count; columnIndex++)
        {
            var column = dataGridView.Columns[columnIndex];

            var cell = (DataGridViewCell)column.CellTemplate.Clone();

            row.Cells.Add(cell);
        }

        return row;
    }

    internal static void SetCellValue(this DataGridView dataGridView
        , DataGridViewRow row
        , string columnName
        , object value)
        => row.Cells[dataGridView.Columns[columnName].Index].Value = value;

    internal static DataGridViewCell GetCell(this DataGridView dataGridView
        , DataGridViewRow row
        , string columnName)
        => row.Cells[dataGridView.Columns[columnName].Index];

    internal static List<T> GetRowModels<T>(this DataGridView dataGridView)
        where T : PersonInfo
        => dataGridView.Rows.Cast<DataGridViewRow>().Select(row => (T)row.Tag).ToList();

    // Cell values are read like the export does (value?.ToString()), so a cleared cell (DBNull) becomes "" instead of throwing.
    internal static string GetCellText(this DataGridViewRow row, string columnName)
        => row.Cells[columnName].Value?.ToString();

    #endregion

    internal static void ShowCopyToClipboardFailed()
        => MessageBox.Show(MessageBoxTexts.CopyToClipboardFailed
            , MessageBoxTexts.ErrorHeader
            , MessageBoxButtons.OK
            , MessageBoxIcon.Exclamation);
}
