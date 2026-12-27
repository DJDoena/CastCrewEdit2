using DoenaSoft.DVDProfiler.CastCrewEdit2.Extended;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Export;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using DoenaSoft.DVDProfiler.DVDProfilerXML.Version400;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid.PersonGridAdapter;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;

/// <summary>
/// Binds a cast <see cref="DataGridView"/> to its <see cref="CastInfo"/> rows: columns, fill and styling, cell edit → model sync and export.
/// </summary>
internal static class CastGridAdapter
{
    public static void CreateColumns(DataGridView dataGridView)
        => dataGridView.Columns.AddRange(
            CreateColumn<DataGridViewTextBoxColumn>(ColumnNames.FirstName
                , DataGridViewTexts.FirstName
                , readOnly: true)
            , CreateColumn<DataGridViewTextBoxColumn>(ColumnNames.MiddleName
                , DataGridViewTexts.MiddleName
                , readOnly: true)
            , CreateColumn<DataGridViewTextBoxColumn>(ColumnNames.LastName
                , DataGridViewTexts.LastName
                , readOnly: true)
            , CreateColumn<DataGridViewTextBoxColumn>(ColumnNames.BirthYear
                , DataGridViewTexts.BirthYear
                , readOnly: true)
            , CreateColumn<DataGridViewTextBoxColumn>(ColumnNames.Role, DataGridViewTexts.Role)
            , CreateColumn<DataGridViewCheckBoxColumn>(ColumnNames.Voice, DataGridViewTexts.Voice)
            , CreateColumn<DataGridViewCheckBoxColumn>(ColumnNames.Uncredited, DataGridViewTexts.Uncredited)
            , CreateColumn<DataGridViewTextBoxColumn>(ColumnNames.CreditedAs, DataGridViewTexts.CreditedAs)
            , CreateColumn<DataGridViewLinkColumn>(ColumnNames.Link, DataGridViewTexts.Link)
            , CreateButtonColumn(ColumnNames.MoveUp, DataGridViewTexts.MoveUp)
            , CreateButtonColumn(ColumnNames.MoveDown, DataGridViewTexts.MoveDown)
            , CreateButtonColumn(ColumnNames.RemoveRow, DataGridViewTexts.RemoveRow)
            , CreateColumn<DataGridViewTextBoxColumn>(ColumnNames.OriginalCredit, DataGridViewTexts.OriginalCredit));

    internal static List<CastInfo> GetRows(DataGridView dataGridView)
        => GetRowModels<CastInfo>(dataGridView);

    /// <summary>
    /// Whether the Move Up / Move Down / Remove button of the row is enabled.
    /// </summary>
    internal static bool IsButtonEnabled(DataGridViewRow row, string columnName)
        => ((DataGridViewDisableButtonCell)row.Cells[columnName]).Enabled;

    #region Fill

    public static void FillRows(DataGridView dataGridView
        , List<CastInfo> castList
        , bool isFirstDivider
        , bool isLastDivider)
    {
        GridFillMode.Run(dataGridView, () => AddRows(dataGridView
            , castList
            , isFirstDivider
            , isLastDivider));

        dataGridView.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
    }

    private static void AddRows(DataGridView dataGridView
        , List<CastInfo> castList
        , bool isFirstDivider
        , bool isLastDivider)
    {
        var offset = 0;

        var rows = new List<DataGridViewRow>(castList.Count + castList.Count / 10);

        for (var castIndex = 0; castIndex < castList.Count; castIndex++)
        {
            var castMember = castList[castIndex];

            var row = CreateRow(dataGridView);

            rows.Add(row);

            FormatRow(dataGridView
                , row
                , castMember
                , isFirstDivider
                , isLastDivider
                , castIndex != offset
                , castIndex != castList.Count - 1);

            if (castMember.FirstName == FirstNames.Title)
            {
                offset++;
            }

            SetCellValue(dataGridView
                , row
                , ColumnNames.FirstName
                , castMember.FirstName);
            SetCellValue(dataGridView
                , row
                , ColumnNames.MiddleName
                , castMember.MiddleName);
            SetCellValue(dataGridView
                , row
                , ColumnNames.LastName
                , castMember.LastName);
            SetCellValue(dataGridView
                , row
                , ColumnNames.BirthYear
                , castMember.GetDisplayBirthYear());
            SetCellValue(dataGridView
                , row
                , ColumnNames.Role
                , castMember.Role);
            SetCellValue(dataGridView
                , row
                , ColumnNames.Voice
                , castMember.Voice);
            SetCellValue(dataGridView
                , row
                , ColumnNames.Uncredited
                , castMember.Uncredited);
            SetCellValue(dataGridView
                , row
                , ColumnNames.CreditedAs
                , castMember.CreditedAs);
            SetCellValue(dataGridView
                , row
                , ColumnNames.Link
                , castMember.PersonLink);
            SetCellValue(dataGridView
                , row
                , ColumnNames.OriginalCredit
                , castMember.OriginalCredit);

            row.Tag = castMember;
        }

        dataGridView.Rows.AddRange(rows.ToArray());
    }

    private static void FormatRow(DataGridView dataGridView
        , DataGridViewRow row
        , CastInfo castMember
        , bool isFirstDivider
        , bool isLastDivider
        , bool canMoveUp
        , bool canMoveDown)
    {
        if (castMember.FirstName == FirstNames.Title)
        {
            FormatTitleRow(dataGridView, row);
        }
        else if (castMember.FirstName == FirstNames.Divider)
        {
            FormatDividerRow(dataGridView
                , row
                , isFirstDivider
                , isLastDivider);
        }
        else
        {
            FormatCastMemberRow(dataGridView
                , row
                , castMember
                , canMoveUp
                , canMoveDown);
        }
    }

    private static void FormatTitleRow(DataGridView dataGridView, DataGridViewRow row)
    {
        row.DefaultCellStyle.BackColor = Color.LightCyan;
        row.ReadOnly = true;
        GetCell(dataGridView
            , row
            , ColumnNames.LastName).ReadOnly = false;

        SetButtonEnabled(dataGridView
            , row
            , ColumnNames.MoveUp
            , false);
        SetButtonEnabled(dataGridView
            , row
            , ColumnNames.MoveDown
            , false);
        SetButtonEnabled(dataGridView
            , row
            , ColumnNames.RemoveRow
            , false);
    }

    private static void FormatDividerRow(DataGridView dataGridView
        , DataGridViewRow row
        , bool isFirstDivider
        , bool isLastDivider)
    {
        row.DefaultCellStyle.BackColor = Color.LightBlue;
        row.ReadOnly = true;

        GetCell(dataGridView
            , row
            , ColumnNames.MiddleName).ReadOnly = false;
        GetCell(dataGridView
            , row
            , ColumnNames.LastName).ReadOnly = false;

        if (isFirstDivider)
        {
            SetButtonEnabled(dataGridView
                , row
                , ColumnNames.MoveUp
                , false);
        }
        if (isLastDivider)
        {
            SetButtonEnabled(dataGridView
                , row
                , ColumnNames.MoveDown
                , false);
        }

        SetButtonEnabled(dataGridView
            , row
            , ColumnNames.RemoveRow
            , false);
    }

    private static void FormatCastMemberRow(DataGridView dataGridView
        , DataGridViewRow row
        , CastInfo castMember
        , bool canMoveUp
        , bool canMoveDown)
    {
        if (castMember.IsAdditionalRow)
        {
            row.DefaultCellStyle.BackColor = Color.LightGreen;
        }
        else
        {
            row.DefaultCellStyle.BackColor = Color.White;

            if (!castMember.BirthYearWasRetrieved)
            {
                GetCell(dataGridView
                    , row
                    , ColumnNames.BirthYear).Style.BackColor = Color.LightGray;
            }
        }

        GetCell(dataGridView
            , row
            , ColumnNames.LastName).ReadOnly = true;
        GetCell(dataGridView
            , row
            , ColumnNames.MiddleName).ReadOnly = true;

        SetButtonEnabled(dataGridView
            , row
            , ColumnNames.MoveUp
            , canMoveUp);
        SetButtonEnabled(dataGridView
            , row
            , ColumnNames.MoveDown
            , canMoveDown);
    }

    private static void SetButtonEnabled(DataGridView dataGridView
        , DataGridViewRow row
        , string columnName
        , bool enabled)
        => ((DataGridViewDisableButtonCell)GetCell(dataGridView
            , row
            , columnName)).Enabled = enabled;

    #endregion

    public static void OnCellValueChanged(object sender, DataGridViewCellEventArgs e)
    {
        var dataGridView = (DataGridView)sender;

        if (!GridFillMode.IsActive(dataGridView) && e.RowIndex >= 0 && e.ColumnIndex >= 0)
        {
            var row = dataGridView.Rows[e.RowIndex];

            var castMember = (CastInfo)row.Tag;

            switch (dataGridView.Columns[e.ColumnIndex].Name)
            {
                case ColumnNames.MiddleName: //episode number for dividers
                    {
                        castMember.MiddleName = GetCellText(row, ColumnNames.MiddleName);

                        break;
                    }
                case ColumnNames.LastName: //title for title rows
                    {
                        castMember.LastName = GetCellText(row, ColumnNames.LastName);

                        break;
                    }
                case ColumnNames.Role:
                    {
                        castMember.Role = GetCellText(row, ColumnNames.Role);

                        break;
                    }
                case ColumnNames.Voice:
                    {
                        castMember.Voice = GetCellText(row, ColumnNames.Voice);

                        break;
                    }
                case ColumnNames.Uncredited:
                    {
                        castMember.Uncredited = GetCellText(row, ColumnNames.Uncredited);

                        break;
                    }
                case ColumnNames.CreditedAs:
                    {
                        castMember.CreditedAs = GetCellText(row, ColumnNames.CreditedAs);

                        break;
                    }
            }
        }
    }

    #region Export

    public static string CopyToClipboard(DataGridView dataGridView
        , string title
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage
        , bool embedded)
    {
        var ci = CastCrewExportBuilder.BuildCast(GetRows(dataGridView)
            , title
            , log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , addMessage
            , embedded);

        try
        {
            var xml = Utilities.CopyCastInformationToClipboard(ci, embedded);

            Program.AdapterEventHandler.RaiseCastCompleted(xml);

            return xml;
        }
        catch (ExternalException)
        {
            ShowCopyToClipboardFailed();

            return null;
        }
    }

    public static void CopyExtendedToClipboard(DataGridView dataGridView
        , string title
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage)
    {
        var ci = BuildExtendedInformation(dataGridView
            , title
            , log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , addMessage);

        try
        {
            CopyExtendedInformationToClipboard(ci);
        }
        catch (ExternalException)
        {
            ShowCopyToClipboardFailed();
        }
    }

    internal static ExtendedCastInformation BuildExtendedInformation(DataGridView dataGridView
        , string title
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage)
        => CastCrewExportBuilder.BuildExtendedCast(GetRows(dataGridView)
            , title
            , log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , addMessage);

    internal static void CopyExtendedInformationToClipboard(ExtendedCastInformation castInformation)
    {
        var addTypes = new[] { typeof(ExtendedCastMember), typeof(ExtendedCastDivider) };

        var serializer = new ExtendedSerializer<ExtendedCastInformation>(addTypes, CastInformation.DefaultEncoding);

        var xml = serializer.ToString(castInformation);

        Clipboard.SetDataObject(xml
            , true
            , 4
            , 250);
    }

    #endregion
}
