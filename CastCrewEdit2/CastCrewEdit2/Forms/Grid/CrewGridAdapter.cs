using DoenaSoft.DVDProfiler.CastCrewEdit2.Extended;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Export;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using DoenaSoft.DVDProfiler.DVDProfilerXML.Version400;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid.PersonGridAdapter;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;

/// <summary>
/// Binds a crew <see cref="DataGridView"/> to its <see cref="CrewInfo"/> rows: columns, fill and styling, cell edit → model sync and export.
/// </summary>
internal static class CrewGridAdapter
{
    public static void CreateCrewColumns(this DataGridView dataGridView)
    {
        var creditTypeColumn = CreateColumn<DataGridViewComboBoxColumn>(ColumnNames.CreditType, DataGridViewTexts.CreditType);

        creditTypeColumn.Items.AddRange(CreditTypes.All.ToArray<object>());

        dataGridView.Columns.AddRange(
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
            , creditTypeColumn
            , CreateColumn<DataGridViewComboBoxColumn>(ColumnNames.CreditSubtype, DataGridViewTexts.CreditSubtype)
            , CreateColumn<DataGridViewTextBoxColumn>(ColumnNames.CustomRole, DataGridViewTexts.CustomRole)
            , CreateColumn<DataGridViewTextBoxColumn>(ColumnNames.CreditedAs, DataGridViewTexts.CreditedAs)
            , CreateColumn<DataGridViewLinkColumn>(ColumnNames.Link, DataGridViewTexts.Link)
            , CreateColumn<DataGridViewTextBoxColumn>(ColumnNames.OriginalCredit, DataGridViewTexts.OriginalCredit));
    }

    internal static List<CrewInfo> GetCrewRows(this DataGridView dataGridView)
        => dataGridView.GetRowModels<CrewInfo>();

    #region Fill

    public static void FillCrewRows(this DataGridView dataGridView, List<CrewInfo> crewList)
    {
        dataGridView.RunInFillMode(() => AddRows(dataGridView, crewList));

        dataGridView.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
    }

    private static void AddRows(DataGridView dataGridView, List<CrewInfo> crewList)
    {
        var rows = new List<DataGridViewRow>(crewList.Count + crewList.Count / 10);

        foreach (var crewMember in crewList)
        {
            var row = dataGridView.CreateRow();

            rows.Add(row);

            FormatRow(dataGridView
                , row
                , crewMember);

            dataGridView.SetCellValue(row
                , ColumnNames.FirstName
                , crewMember.FirstName);
            dataGridView.SetCellValue(row
                , ColumnNames.MiddleName
                , crewMember.MiddleName);
            dataGridView.SetCellValue(row
                , ColumnNames.LastName
                , crewMember.LastName);
            dataGridView.SetCellValue(row
                , ColumnNames.BirthYear
                , crewMember.GetDisplayBirthYear());
            dataGridView.SetCellValue(row
                , ColumnNames.CreditType
                , crewMember.CreditType);

            FillCreditSubtypeCell(dataGridView, row);

            dataGridView.SetCellValue(row
                , ColumnNames.CreditSubtype
                , crewMember.CreditSubtype);
            dataGridView.SetCellValue(row
                , ColumnNames.CustomRole
                , crewMember.CustomRole);
            dataGridView.SetCellValue(row
                , ColumnNames.CreditedAs
                , crewMember.CreditedAs);
            dataGridView.SetCellValue(row
                , ColumnNames.Link
                , crewMember.PersonLink);
            dataGridView.SetCellValue(row
                , ColumnNames.OriginalCredit
                , crewMember.OriginalCredit);

            row.Tag = crewMember;
        }

        dataGridView.Rows.AddRange(rows.ToArray());
    }

    private static void FormatRow(DataGridView dataGridView
        , DataGridViewRow row
        , CrewInfo crewMember)
    {
    if (crewMember.FirstName == FirstNames.Title)
    {
        row.DefaultCellStyle.BackColor = Color.LightCyan;
        row.ReadOnly = true;

        dataGridView.GetCell(row
            , ColumnNames.LastName).ReadOnly = false;
    }
    else if (crewMember.FirstName == FirstNames.Divider)
    {
        row.DefaultCellStyle.BackColor = Color.LightBlue;
        row.ReadOnly = true;

        dataGridView.GetCell(row
            , ColumnNames.MiddleName).ReadOnly = false;
        dataGridView.GetCell(row
            , ColumnNames.LastName).ReadOnly = false;
    }
    else if (crewMember.FirstName == FirstNames.GroupDividerStart)
    {
        row.DefaultCellStyle.BackColor = Color.LightSteelBlue;
        row.ReadOnly = true;

        dataGridView.GetCell(row
            , ColumnNames.MiddleName).ReadOnly = false;
    }
    else if (crewMember.FirstName == FirstNames.GroupDividerEnd)
    {
        row.DefaultCellStyle.BackColor = Color.LightSteelBlue;
        row.ReadOnly = true;
    }
    else
    {
        row.DefaultCellStyle.BackColor = Color.White;

        dataGridView.GetCell(row
            , ColumnNames.LastName).ReadOnly = true;
        dataGridView.GetCell(row
            , ColumnNames.MiddleName).ReadOnly = true;
        dataGridView.GetCell(row
            , ColumnNames.BirthYear).Style.BackColor = Color.LightGray;
    }
    }

    private static void FillCreditSubtypeCell(DataGridView dataGridView, DataGridViewRow row)
    {
        var creditTypeCell = (DataGridViewComboBoxCell)dataGridView.GetCell(row
            , ColumnNames.CreditType);

        if (creditTypeCell.Value != null)
        {
            var creditSubtypeCell = (DataGridViewComboBoxCell)dataGridView.GetCell(row
                , ColumnNames.CreditSubtype);

            creditSubtypeCell.Value = null;

            FillCreditSubtypes(creditSubtypeCell.Items, creditTypeCell.Value.ToString());

            creditSubtypeCell.Value = CreditSubtypes.Custom;
        }
    }

    private static void FillCreditSubtypes(DataGridViewComboBoxCell.ObjectCollection items, string creditType)
    {
        items.Clear();

        items.AddRange(CreditSubtypeCatalog.GetSubtypes(creditType).ToArray<object>());
    }

    #endregion

    public static void OnCellValueChanged(object sender, DataGridViewCellEventArgs e)
    {
        var dataGridView = (DataGridView)sender;

        if (!dataGridView.IsInFillMode() && e.RowIndex >= 0 && e.ColumnIndex >= 0)
        {
            var row = dataGridView.Rows[e.RowIndex];

            var crewMember = (CrewInfo)row.Tag;

            switch (dataGridView.Columns[e.ColumnIndex].Name)
            {
                case ColumnNames.MiddleName: //episode number for dividers, caption for group dividers
                    {
                        crewMember.MiddleName = row.GetCellText(ColumnNames.MiddleName);

                        break;
                    }
                case ColumnNames.LastName: //title for title rows, caption for dividers
                    {
                        crewMember.LastName = row.GetCellText(ColumnNames.LastName);

                        break;
                    }
                case ColumnNames.CreditType:
                    {
                        crewMember.CreditType = row.GetCellText(ColumnNames.CreditType);

                        //re-raises this handler for the subtype column, which syncs the new subtype
                        FillCreditSubtypeCell(dataGridView, row);

                        break;
                    }
                case ColumnNames.CreditSubtype:
                    {
                        crewMember.CreditSubtype = row.GetCellText(ColumnNames.CreditSubtype);

                        break;
                    }
                case ColumnNames.CustomRole:
                    {
                        crewMember.CustomRole = row.GetCellText(ColumnNames.CustomRole);

                        break;
                    }
                case ColumnNames.CreditedAs:
                    {
                        crewMember.CreditedAs = row.GetCellText(ColumnNames.CreditedAs);

                        break;
                    }
            }
        }
    }

    #region Export

    public static string CopyCrewToClipboard(this DataGridView dataGridView
        , string title
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage
        , bool embedded)
    {
        var ci = CastCrewExportBuilder.BuildCrew(dataGridView.GetCrewRows()
            , title
            , log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , addMessage
            , embedded);

        try
        {
            var xml = Utilities.CopyCrewInformationToClipboard(ci, embedded);

            Program.AdapterEventHandler.RaiseCrewCompleted(xml);

            return xml;
        }
        catch (ExternalException)
        {
            ShowCopyToClipboardFailed();

            return null;
        }
    }

    public static void CopyExtendedCrewToClipboard(this DataGridView dataGridView
        , string title
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage)
    {
        var ci = dataGridView.BuildExtendedCrewInformation(title
            , log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , addMessage);

        try
        {
            ci.CopyExtendedInformationToClipboard();
        }
        catch (ExternalException)
        {
            ShowCopyToClipboardFailed();
        }
    }

    internal static ExtendedCrewInformation BuildExtendedCrewInformation(this DataGridView dataGridView
        , string title
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage)
        => CastCrewExportBuilder.BuildExtendedCrew(dataGridView.GetCrewRows()
            , title
            , log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , addMessage);

    internal static void CopyExtendedInformationToClipboard(this ExtendedCrewInformation crewInformation)
    {
        crewInformation = crewInformation.GetSortedCrew();

        var addTypes = new[] { typeof(ExtendedCrewMember), typeof(ExtendedCrewDivider) };

        var serializer = new ExtendedSerializer<ExtendedCrewInformation>(addTypes, CrewInformation.DefaultEncoding);

        var xml = serializer.ToString(crewInformation);

        Clipboard.SetDataObject(xml
            , true
            , 4
            , 250);
    }

    #endregion
}
