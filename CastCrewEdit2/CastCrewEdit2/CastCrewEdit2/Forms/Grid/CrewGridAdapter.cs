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
    public static void CreateColumns(DataGridView dataGridView)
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

    internal static List<CrewInfo> GetRows(DataGridView dataGridView)
        => GetRowModels<CrewInfo>(dataGridView);

    #region Fill

    public static void FillRows(DataGridView dataGridView, List<CrewInfo> crewList)
    {
        GridFillMode.Run(dataGridView, () => AddRows(dataGridView, crewList));

        dataGridView.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
    }

    private static void AddRows(DataGridView dataGridView, List<CrewInfo> crewList)
    {
        var rows = new List<DataGridViewRow>(crewList.Count + crewList.Count / 10);

        foreach (var crewMember in crewList)
        {
            var row = CreateRow(dataGridView);

            rows.Add(row);

            FormatRow(dataGridView
                , row
                , crewMember);

            SetCellValue(dataGridView
                , row
                , ColumnNames.FirstName
                , crewMember.FirstName);
            SetCellValue(dataGridView
                , row
                , ColumnNames.MiddleName
                , crewMember.MiddleName);
            SetCellValue(dataGridView
                , row
                , ColumnNames.LastName
                , crewMember.LastName);
            SetCellValue(dataGridView
                , row
                , ColumnNames.BirthYear
                , crewMember.GetDisplayBirthYear());
            SetCellValue(dataGridView
                , row
                , ColumnNames.CreditType
                , crewMember.CreditType);

            FillCreditSubtypeCell(dataGridView, row);

            SetCellValue(dataGridView
                , row
                , ColumnNames.CreditSubtype
                , crewMember.CreditSubtype);
            SetCellValue(dataGridView
                , row
                , ColumnNames.CustomRole
                , crewMember.CustomRole);
            SetCellValue(dataGridView
                , row
                , ColumnNames.CreditedAs
                , crewMember.CreditedAs);
            SetCellValue(dataGridView
                , row
                , ColumnNames.Link
                , crewMember.PersonLink);
            SetCellValue(dataGridView
                , row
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

        GetCell(dataGridView
            , row
            , ColumnNames.LastName).ReadOnly = false;
    }
    else if (crewMember.FirstName == FirstNames.Divider)
    {
        row.DefaultCellStyle.BackColor = Color.LightBlue;
        row.ReadOnly = true;

        GetCell(dataGridView
            , row
            , ColumnNames.MiddleName).ReadOnly = false;
        GetCell(dataGridView
            , row
            , ColumnNames.LastName).ReadOnly = false;
    }
    else if (crewMember.FirstName == FirstNames.GroupDividerStart)
    {
        row.DefaultCellStyle.BackColor = Color.LightSteelBlue;
        row.ReadOnly = true;

        GetCell(dataGridView
            , row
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

        GetCell(dataGridView
            , row
            , ColumnNames.LastName).ReadOnly = true;
        GetCell(dataGridView
            , row
            , ColumnNames.MiddleName).ReadOnly = true;
        GetCell(dataGridView
            , row
            , ColumnNames.BirthYear).Style.BackColor = Color.LightGray;
    }
    }

    private static void FillCreditSubtypeCell(DataGridView dataGridView, DataGridViewRow row)
    {
        var creditTypeCell = (DataGridViewComboBoxCell)GetCell(dataGridView
            , row
            , ColumnNames.CreditType);

        if (creditTypeCell.Value != null)
        {
            var creditSubtypeCell = (DataGridViewComboBoxCell)GetCell(dataGridView
                , row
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

        if (!GridFillMode.IsActive(dataGridView) && e.RowIndex >= 0 && e.ColumnIndex >= 0)
        {
            var row = dataGridView.Rows[e.RowIndex];

            var crewMember = (CrewInfo)row.Tag;

            switch (dataGridView.Columns[e.ColumnIndex].Name)
            {
                case ColumnNames.MiddleName: //episode number for dividers, caption for group dividers
                    {
                        crewMember.MiddleName = GetCellText(row, ColumnNames.MiddleName);

                        break;
                    }
                case ColumnNames.LastName: //title for title rows, caption for dividers
                    {
                        crewMember.LastName = GetCellText(row, ColumnNames.LastName);

                        break;
                    }
                case ColumnNames.CreditType:
                    {
                        crewMember.CreditType = GetCellText(row, ColumnNames.CreditType);

                        //re-raises this handler for the subtype column, which syncs the new subtype
                        FillCreditSubtypeCell(dataGridView, row);

                        break;
                    }
                case ColumnNames.CreditSubtype:
                    {
                        crewMember.CreditSubtype = GetCellText(row, ColumnNames.CreditSubtype);

                        break;
                    }
                case ColumnNames.CustomRole:
                    {
                        crewMember.CustomRole = GetCellText(row, ColumnNames.CustomRole);

                        break;
                    }
                case ColumnNames.CreditedAs:
                    {
                        crewMember.CreditedAs = GetCellText(row, ColumnNames.CreditedAs);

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
        var ci = CastCrewExportBuilder.BuildCrew(GetRows(dataGridView)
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

    internal static ExtendedCrewInformation BuildExtendedInformation(DataGridView dataGridView
        , string title
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage)
        => CastCrewExportBuilder.BuildExtendedCrew(GetRows(dataGridView)
            , title
            , log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , addMessage);

    internal static void CopyExtendedInformationToClipboard(ExtendedCrewInformation crewInformation)
    {
        crewInformation = ExtendedCrewSorter.GetSortedCrew(crewInformation);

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
