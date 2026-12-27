using DoenaSoft.DVDProfiler.CastCrewEdit2.Extended;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Export;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using DoenaSoft.DVDProfiler.DVDProfilerXML;
using DoenaSoft.DVDProfiler.DVDProfilerXML.Version400;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;

internal static class DataGridViewHelper
{
    /// <summary>
    /// Per-grid nesting depth of programmatic fills. While a grid's depth is > 0, its cell-changed handlers do not sync back into the model.
    /// </summary>
    private static readonly ConditionalWeakTable<DataGridView, StrongBox<int>> _dataFillDepths = new();

    #region GetBirthYears

    internal static void RunInDataFillMode(DataGridView dataGridView, Action action)
    {
        var depth = _dataFillDepths.GetValue(dataGridView, _ => new StrongBox<int>());

        Interlocked.Increment(ref depth.Value);

        try
        {
            action();
        }
        finally
        {
            Interlocked.Decrement(ref depth.Value);
        }
    }

    internal static bool IsInDataFillMode(DataGridView dataGridView)
        => dataGridView != null
            && _dataFillDepths.TryGetValue(dataGridView, out var depth)
            && Volatile.Read(ref depth.Value) > 0;

    public static void GetBirthYears(DataGridView dataGridView, Dictionary<string, PersonInfo> persons, DefaultValues defaultValues, Log log, bool isCast, Action<MessageEntry> addMessage, SetProgress setProgress)
        => RunInDataFillMode(dataGridView, () => GetBirthYearsCore(dataGridView, persons, defaultValues, log, isCast, addMessage, setProgress));

    private static void GetBirthYearsCore(DataGridView dataGridView, Dictionary<string, PersonInfo> persons, DefaultValues defaultValues, Log log, bool isCast, Action<MessageEntry> addMessage, SetProgress setProgress)
    {
        var groupedBirthYears = BirthYearGetter.GetGroupedBirthYears(dataGridView);

        var maxCount = groupedBirthYears.Count;

        var keys = groupedBirthYears.Keys.ToList();

        for (var keyIndex = 0; keyIndex < maxCount;)
        {
            var progress = 0;

            try
            {
                progress = TryGetBirthYearsInTasks(dataGridView, groupedBirthYears, keys, persons, defaultValues, log, isCast, addMessage, maxCount, ref keyIndex);
            }
            catch (AggregateException aggrEx)
            {
                ExceptionDispatchInfo.Capture(aggrEx.InnerExceptions.First()).Throw();

                throw;
            }

            for (var current = 0; current < progress; current++)
            {
                setProgress();
            }
        }

        AdaptDuplicateBirthYearRows(groupedBirthYears, setProgress);
    }

    private static void AdaptDuplicateBirthYearRows(Dictionary<string, List<DataGridViewRow>> groupedBirthYears, SetProgress setProgress)
    {
        foreach (var rowList in groupedBirthYears.Values)
        {
            if (rowList.Count > 1)
            {
                AdaptDuplicateBirthYearRows(rowList, setProgress);
            }
        }
    }

    private static void AdaptDuplicateBirthYearRows(List<DataGridViewRow> rowList, SetProgress setProgress)
    {
        var firstRow = rowList[0];

        for (var rowIndex = 1; rowIndex < rowList.Count; rowIndex++)
        {
            var row = rowList[rowIndex];

            AdaptDuplicateBirthYearRow(firstRow, row);

            setProgress();
        }
    }

    private static void AdaptDuplicateBirthYearRow(DataGridViewRow firstRow, DataGridViewRow row)
    {
        var firstPerson = (PersonInfo)firstRow.Tag;

        if (!string.IsNullOrEmpty(firstPerson.PersonLink))
        {
            var person = (PersonInfo)row.Tag;

            person.BirthYear = firstPerson.BirthYear;
            person.FakeBirthYear = firstPerson.FakeBirthYear;
            person.BirthYearWasRetrieved = firstPerson.BirthYearWasRetrieved;

            row.Cells[ColumnNames.BirthYear].Value = firstRow.Cells[ColumnNames.BirthYear].Value;

            var ci = person as CastInfo;

            if (ci == null || !ci.IsAdditionalRow)
            {
                row.Cells[ColumnNames.BirthYear].Style.BackColor = firstRow.Cells[ColumnNames.BirthYear].Style.BackColor;
            }
        }
    }

    private static int TryGetBirthYearsInTasks(DataGridView dataGridView
        , Dictionary<string, List<DataGridViewRow>> groupedBirthYears
        , List<string> keys
        , Dictionary<string, PersonInfo> persons
        , DefaultValues defaultValues
        , Log log
        , bool isCast
        , Action<MessageEntry> addMessage
        , int maxCount
        , ref int keyIndex)
    {
        var maxTasks = (keyIndex + IMDbParser.MaxTasks - 1) < maxCount
            ? IMDbParser.MaxTasks
            : maxCount - keyIndex;

        if (!Program.UseBrowserWindow)
        {
            var tasks = new List<Task<List<IAsyncResult>>>(maxTasks);

            for (var taskIndex = 0; taskIndex < maxTasks; taskIndex++, keyIndex++)
            {
                var key = keys[keyIndex];

                var row = groupedBirthYears[key].First();

                var task = Task.Run(() => BirthYearGetter.GetBirthYear(persons, defaultValues, log, isCast, addMessage, row));

                tasks.Add(task);
            }

            Task.WaitAll([.. tasks]);

            foreach (var task in tasks)
            {
                foreach (var invokeResult in task.Result)
                {
                    dataGridView.EndInvoke(invokeResult);
                }
            }
        }
        else
        {
            for (var taskIndex = 0; taskIndex < maxTasks; taskIndex++, keyIndex++)
            {
                var key = keys[keyIndex];

                var row = groupedBirthYears[key].First();

                var invokeResults = BirthYearGetter.GetBirthYear(persons, defaultValues, log, isCast, addMessage, row);

                foreach (var invokeResult in invokeResults)
                {
                    dataGridView.EndInvoke(invokeResult);
                }
            }
        }

        return maxTasks;
    }

    #endregion

    #region GetHeadshots

    public static void GetHeadshots(DataGridView dataGridView, bool useFakeBirthYears, bool isCast, Action<MessageEntry> addMessage, SetProgress setProgress)
        => RunInDataFillMode(dataGridView, () => GetHeadshotsCore(dataGridView, useFakeBirthYears, isCast, addMessage, setProgress));

    private static void GetHeadshotsCore(DataGridView dataGridView, bool useFakeBirthYears, bool isCast, Action<MessageEntry> addMessage, SetProgress setProgress)
    {
        var maxCount = dataGridView.Rows.Count;

        var processedItems = new HashSet<string>();

        for (var rowIndex = 0; rowIndex < maxCount;)
        {
            var progress = 0;

            try
            {
                progress = TryGetHeadshotsInTask(dataGridView, useFakeBirthYears, isCast, addMessage, maxCount, processedItems, ref rowIndex);
            }
            catch (AggregateException aggrEx)
            {
                ExceptionDispatchInfo.Capture(aggrEx.InnerExceptions.First()).Throw();

                throw;
            }

            for (var current = 0; current < progress; current++)
            {
                setProgress();
            }
        }
    }

    private static int TryGetHeadshotsInTask(DataGridView dataGridView
        , bool useFakeBirthYears
        , bool isCast
        , Action<MessageEntry> addMessage
        , int maxCount
        , HashSet<string> processedItems
        , ref int rowIndex)
    {
        var maxTasks = (rowIndex + IMDbParser.MaxTasks - 1) < maxCount
            ? IMDbParser.MaxTasks
            : maxCount - rowIndex;

        if (!Program.UseBrowserWindow)
        {
            var tasks = new List<Task>(maxTasks);

            for (var taskIndex = 0; taskIndex < maxTasks; taskIndex++, rowIndex++)
            {
                var row = dataGridView.Rows[rowIndex];

                var person = (PersonInfo)row.Tag;

                if (processedItems.Add(person.PersonLink))
                {
                    var task = Task.Run(() => HeadshotGetter.Get(useFakeBirthYears, isCast, addMessage, person));

                    tasks.Add(task);
                }
            }

            Task.WaitAll([.. tasks]);
        }
        else
        {
            for (var taskIndex = 0; taskIndex < maxTasks; taskIndex++, rowIndex++)
            {
                var row = dataGridView.Rows[rowIndex];

                var person = (PersonInfo)row.Tag;

                if (processedItems.Add(person.PersonLink))
                {
                    HeadshotGetter.Get(useFakeBirthYears, isCast, addMessage, person);
                }
            }
        }

        return maxTasks;
    }

    #endregion

    public static void CreateCastColumns(DataGridView dataGridView)
    {
        var firstNameDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.FirstName,
            HeaderText = DataGridViewTexts.FirstName,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var middleNameDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.MiddleName,
            HeaderText = DataGridViewTexts.MiddleName,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var lastNameDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.LastName,
            HeaderText = DataGridViewTexts.LastName,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var birthYearDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.BirthYear,
            HeaderText = DataGridViewTexts.BirthYear,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var roleDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.Role,
            HeaderText = DataGridViewTexts.Role,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var voiceDataGridViewTextBoxColumn = new DataGridViewCheckBoxColumn()
        {
            Name = ColumnNames.Voice,
            HeaderText = DataGridViewTexts.Voice,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var uncreditedDataGridViewTextBoxColumn = new DataGridViewCheckBoxColumn()
        {
            Name = ColumnNames.Uncredited,
            HeaderText = DataGridViewTexts.Uncredited,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var creditedAsDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.CreditedAs,
            HeaderText = DataGridViewTexts.CreditedAs,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var linkDataGridViewLinkColumn = new DataGridViewLinkColumn()
        {
            Name = ColumnNames.Link,
            HeaderText = DataGridViewTexts.Link,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var moveUpColumn = new DataGridViewDisableButtonColumn()
        {
            Name = ColumnNames.MoveUp,
            HeaderText = DataGridViewTexts.MoveUp,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            Text = ColumnNames.MoveUp,
            UseColumnTextForButtonValue = true,
        };

        var moveDownColumn = new DataGridViewDisableButtonColumn()
        {
            Name = ColumnNames.MoveDown,
            HeaderText = DataGridViewTexts.MoveDown,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            Text = ColumnNames.MoveDown,
            UseColumnTextForButtonValue = true,
        };

        var removeRowColumn = new DataGridViewDisableButtonColumn()
        {
            Name = ColumnNames.RemoveRow,
            HeaderText = DataGridViewTexts.RemoveRow,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            Text = ColumnNames.RemoveRow,
            UseColumnTextForButtonValue = true,
        };

        var originalCreditDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.OriginalCredit,
            HeaderText = DataGridViewTexts.OriginalCredit,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        dataGridView.Columns.AddRange(firstNameDataGridViewTextBoxColumn, middleNameDataGridViewTextBoxColumn, lastNameDataGridViewTextBoxColumn, birthYearDataGridViewTextBoxColumn, roleDataGridViewTextBoxColumn, voiceDataGridViewTextBoxColumn, uncreditedDataGridViewTextBoxColumn, creditedAsDataGridViewTextBoxColumn, linkDataGridViewLinkColumn, moveUpColumn, moveDownColumn, removeRowColumn, originalCreditDataGridViewTextBoxColumn);
    }

    public static void CreateCrewColumns(DataGridView dataGridView)
    {
        var firstNameDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.FirstName,
            HeaderText = DataGridViewTexts.FirstName,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var middleNameDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.MiddleName,
            HeaderText = DataGridViewTexts.MiddleName,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var lastNameDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.LastName,
            HeaderText = DataGridViewTexts.LastName,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var birthyearDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.BirthYear,
            HeaderText = DataGridViewTexts.BirthYear,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var creditTypeDataGridViewComboBoxBoxColumn = new DataGridViewComboBoxColumn()
        {
            Name = ColumnNames.CreditType,
            HeaderText = DataGridViewTexts.CreditType,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        creditTypeDataGridViewComboBoxBoxColumn.Items.Add(CreditTypesDataGridViewHelper.CreditTypes.Direction);
        creditTypeDataGridViewComboBoxBoxColumn.Items.Add(CreditTypesDataGridViewHelper.CreditTypes.Writing);
        creditTypeDataGridViewComboBoxBoxColumn.Items.Add(CreditTypesDataGridViewHelper.CreditTypes.Production);
        creditTypeDataGridViewComboBoxBoxColumn.Items.Add(CreditTypesDataGridViewHelper.CreditTypes.Cinematography);
        creditTypeDataGridViewComboBoxBoxColumn.Items.Add(CreditTypesDataGridViewHelper.CreditTypes.FilmEditing);
        creditTypeDataGridViewComboBoxBoxColumn.Items.Add(CreditTypesDataGridViewHelper.CreditTypes.Music);
        creditTypeDataGridViewComboBoxBoxColumn.Items.Add(CreditTypesDataGridViewHelper.CreditTypes.Sound);
        creditTypeDataGridViewComboBoxBoxColumn.Items.Add(CreditTypesDataGridViewHelper.CreditTypes.Art);
        creditTypeDataGridViewComboBoxBoxColumn.Items.Add(CreditTypesDataGridViewHelper.CreditTypes.Other);

        var creditSubtypeDataGridViewComboBoxColumn = new DataGridViewComboBoxColumn()
        {
            Name = ColumnNames.CreditSubtype,
            HeaderText = DataGridViewTexts.CreditSubtype,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var customRoleDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.CustomRole,
            HeaderText = DataGridViewTexts.CustomRole,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var creditedasDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.CreditedAs,
            HeaderText = DataGridViewTexts.CreditedAs,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var linkDataGridViewLinkColumn = new DataGridViewLinkColumn()
        {
            Name = ColumnNames.Link,
            HeaderText = DataGridViewTexts.Link,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var originalCreditDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = ColumnNames.OriginalCredit,
            HeaderText = DataGridViewTexts.OriginalCredit,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        dataGridView.Columns.AddRange(firstNameDataGridViewTextBoxColumn, middleNameDataGridViewTextBoxColumn, lastNameDataGridViewTextBoxColumn, birthyearDataGridViewTextBoxColumn, creditTypeDataGridViewComboBoxBoxColumn, creditSubtypeDataGridViewComboBoxColumn, customRoleDataGridViewTextBoxColumn, creditedasDataGridViewTextBoxColumn, linkDataGridViewLinkColumn, originalCreditDataGridViewTextBoxColumn);
    }

    internal static List<CastInfo> GetCastRows(DataGridView dataGridView)
        => dataGridView.Rows.Cast<DataGridViewRow>().Select(row => (CastInfo)row.Tag).ToList();

    internal static List<CrewInfo> GetCrewRows(DataGridView dataGridView)
        => dataGridView.Rows.Cast<DataGridViewRow>().Select(row => (CrewInfo)row.Tag).ToList();

    public static string CopyCastToClipboard(DataGridView dataGridView, string title, Log log, bool useFakeBirthYears, Action<MessageEntry> addMessage, bool embedded)
    {
        var ci = CastCrewExportBuilder.BuildCast(GetCastRows(dataGridView), title, log, useFakeBirthYears, addMessage, embedded);

        try
        {
            var xml = Utilities.CopyCastInformationToClipboard(ci, embedded);

            Program.AdapterEventHandler.RaiseCastCompleted(xml);

            return xml;
        }
        catch (ExternalException)
        {
            MessageBox.Show(MessageBoxTexts.CopyToClipboardFailed, MessageBoxTexts.ErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);

            return null;
        }
    }

    public static void CopyExtendedCastToClipboard(DataGridView dataGridView, string title, Log log, bool useFakeBirthYears, Action<MessageEntry> addMessage)
    {
        var ci = BuildExtendedCastInformation(dataGridView, title, log, useFakeBirthYears, addMessage);

        try
        {
            CopyExtendedCastInformationToClipboard(ci);
        }
        catch (ExternalException)
        {
            MessageBox.Show(MessageBoxTexts.CopyToClipboardFailed, MessageBoxTexts.ErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
        }
    }

    internal static ExtendedCastInformation BuildExtendedCastInformation(DataGridView dataGridView, string title, Log log, bool useFakeBirthYears, Action<MessageEntry> addMessage)
        => CastCrewExportBuilder.BuildExtendedCast(GetCastRows(dataGridView), title, log, useFakeBirthYears, addMessage);

    public static void CopyExtendedCastInformationToClipboard(ExtendedCastInformation castInformation)
    {
        var addTypes = new[] { typeof(ExtendedCastMember), typeof(ExtendedCastDivider) };

        var serializer = new ExtendedSerializer<ExtendedCastInformation>(addTypes, CastInformation.DefaultEncoding);

        var xml = serializer.ToString(castInformation);

        Clipboard.SetDataObject(xml, true, 4, 250);
    }

    public static string CopyCrewToClipboard(DataGridView dataGridView, string title, Log log, bool useFakeBirthYears, Action<MessageEntry> addMessage, bool embedded)
    {
        var ci = CastCrewExportBuilder.BuildCrew(GetCrewRows(dataGridView), title, log, useFakeBirthYears, addMessage, embedded);

        try
        {
            var xml = Utilities.CopyCrewInformationToClipboard(ci, embedded);

            Program.AdapterEventHandler.RaiseCrewCompleted(xml);

            return xml;
        }
        catch (ExternalException)
        {
            MessageBox.Show(MessageBoxTexts.CopyToClipboardFailed, MessageBoxTexts.ErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);

            return null;
        }
    }

    public static void CopyExtendedCrewToClipboard(DataGridView dataGridView, string title, Log log, bool useFakeBirthYears, Action<MessageEntry> addMessage)
    {
        var ci = BuildExtendedCrewInformation(dataGridView, title, log, useFakeBirthYears, addMessage);

        try
        {
            CopyExtendedCrewToClipboard(ci);
        }
        catch (ExternalException)
        {
            MessageBox.Show(MessageBoxTexts.CopyToClipboardFailed, MessageBoxTexts.ErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
        }
    }

    internal static ExtendedCrewInformation BuildExtendedCrewInformation(DataGridView dataGridView, string title, Log log, bool useFakeBirthYears, Action<MessageEntry> addMessage)
        => CastCrewExportBuilder.BuildExtendedCrew(GetCrewRows(dataGridView), title, log, useFakeBirthYears, addMessage);

    public static void CopyExtendedCrewToClipboard(ExtendedCrewInformation crewInformation)
    {
        crewInformation = ExtendedCrewSorter.GetSortedCrew(crewInformation);

        var addTypes = new[] { typeof(ExtendedCrewMember), typeof(ExtendedCrewDivider) };

        var serializer = new ExtendedSerializer<ExtendedCrewInformation>(addTypes, CrewInformation.DefaultEncoding);

        var xml = serializer.ToString(crewInformation);

        Clipboard.SetDataObject(xml, true, 4, 250);
    }

    public static void FillCastRows(DataGridView dataGridView, List<CastInfo> castList, bool isFirstDivider, bool isLastDivider)
    {
        RunInDataFillMode(dataGridView, () => AddCastRows(dataGridView, castList, isFirstDivider, isLastDivider));

        dataGridView.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
    }

    private static void AddCastRows(DataGridView dataGridView, List<CastInfo> castList, bool isFirstDivider, bool isLastDivider)
    {
        var offset = 0;

        var rows = new List<DataGridViewRow>(castList.Count + castList.Count / 10);

        for (var castIndex = 0; castIndex < castList.Count; castIndex++)
        {
            var castMember = castList[castIndex];

            var row = new DataGridViewRow();

            for (var columnIndex = 0; columnIndex < dataGridView.Columns.Count; columnIndex++)
            {
                var column = dataGridView.Columns[columnIndex];

                var cell = (DataGridViewCell)column.CellTemplate.Clone();

                row.Cells.Add(cell);
            }

            rows.Add(row);

            if (castMember.FirstName == FirstNames.Title)
            {
                row.DefaultCellStyle.BackColor = Color.LightCyan;
                row.ReadOnly = true;
                row.Cells[dataGridView.Columns[ColumnNames.LastName].Index].ReadOnly = false;

                ((DataGridViewDisableButtonCell)(row.Cells[dataGridView.Columns[ColumnNames.MoveUp].Index])).Enabled = false;
                ((DataGridViewDisableButtonCell)(row.Cells[dataGridView.Columns[ColumnNames.MoveDown].Index])).Enabled = false;
                ((DataGridViewDisableButtonCell)(row.Cells[dataGridView.Columns[ColumnNames.RemoveRow].Index])).Enabled = false;

                offset++;
            }
            else if (castMember.FirstName == FirstNames.Divider)
            {
                row.DefaultCellStyle.BackColor = Color.LightBlue;
                row.ReadOnly = true;

                row.Cells[dataGridView.Columns[ColumnNames.MiddleName].Index].ReadOnly = false;
                row.Cells[dataGridView.Columns[ColumnNames.LastName].Index].ReadOnly = false;

                if (isFirstDivider)
                {
                    ((DataGridViewDisableButtonCell)row.Cells[dataGridView.Columns[ColumnNames.MoveUp].Index]).Enabled = false;
                }
                if (isLastDivider)
                {
                    ((DataGridViewDisableButtonCell)row.Cells[dataGridView.Columns[ColumnNames.MoveDown].Index]).Enabled = false;
                }

                ((DataGridViewDisableButtonCell)row.Cells[dataGridView.Columns[ColumnNames.RemoveRow].Index]).Enabled = false;
            }
            else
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
                        row.Cells[dataGridView.Columns[ColumnNames.BirthYear].Index].Style.BackColor = Color.LightGray;
                    }
                }

                row.Cells[dataGridView.Columns[ColumnNames.LastName].Index].ReadOnly = true;
                row.Cells[dataGridView.Columns[ColumnNames.MiddleName].Index].ReadOnly = true;

                ((DataGridViewDisableButtonCell)row.Cells[dataGridView.Columns[ColumnNames.MoveUp].Index]).Enabled = (castIndex != offset);
                ((DataGridViewDisableButtonCell)row.Cells[dataGridView.Columns[ColumnNames.MoveDown].Index]).Enabled = (castIndex != castList.Count - 1);
            }

            row.Cells[dataGridView.Columns[ColumnNames.FirstName].Index].Value = castMember.FirstName;
            row.Cells[dataGridView.Columns[ColumnNames.MiddleName].Index].Value = castMember.MiddleName;
            row.Cells[dataGridView.Columns[ColumnNames.LastName].Index].Value = castMember.LastName;
            row.Cells[dataGridView.Columns[ColumnNames.BirthYear].Index].Value = castMember.GetDisplayBirthYear();
            row.Cells[dataGridView.Columns[ColumnNames.Role].Index].Value = castMember.Role;
            row.Cells[dataGridView.Columns[ColumnNames.Voice].Index].Value = castMember.Voice;
            row.Cells[dataGridView.Columns[ColumnNames.Uncredited].Index].Value = castMember.Uncredited;
            row.Cells[dataGridView.Columns[ColumnNames.CreditedAs].Index].Value = castMember.CreditedAs;
            row.Cells[dataGridView.Columns[ColumnNames.Link].Index].Value = castMember.PersonLink;
            row.Cells[dataGridView.Columns[ColumnNames.OriginalCredit].Index].Value = castMember.OriginalCredit;

            row.Tag = castMember;
        }
        dataGridView.Rows.AddRange(rows.ToArray());
    }

    public static void FillCrewRows(DataGridView dataGridView, List<CrewInfo> crewList)
    {
        RunInDataFillMode(dataGridView, () => AddCrewRows(dataGridView, crewList));

        dataGridView.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
    }

    private static void AddCrewRows(DataGridView dataGridView, List<CrewInfo> crewList)
    {
        var rows = new List<DataGridViewRow>(crewList.Count + crewList.Count / 10);

        foreach (var crewMember in crewList)
        {
            var row = new DataGridViewRow();

            for (var columnIndex = 0; columnIndex < dataGridView.Columns.Count; columnIndex++)
            {
                var column = dataGridView.Columns[columnIndex];

                var cell = (DataGridViewCell)column.CellTemplate.Clone();

                row.Cells.Add(cell);
            }

            rows.Add(row);

            if (crewMember.FirstName == FirstNames.Title)
            {
                row.DefaultCellStyle.BackColor = Color.LightCyan;
                row.ReadOnly = true;

                row.Cells[dataGridView.Columns[ColumnNames.LastName].Index].ReadOnly = false;
            }
            else if (crewMember.FirstName == FirstNames.Divider)
            {
                row.DefaultCellStyle.BackColor = Color.LightBlue;
                row.ReadOnly = true;

                row.Cells[dataGridView.Columns[ColumnNames.MiddleName].Index].ReadOnly = false;
                row.Cells[dataGridView.Columns[ColumnNames.LastName].Index].ReadOnly = false;
            }
            else if (crewMember.FirstName == FirstNames.GroupDividerStart)
            {
                row.DefaultCellStyle.BackColor = Color.LightSteelBlue;
                row.ReadOnly = true;

                row.Cells[dataGridView.Columns[ColumnNames.MiddleName].Index].ReadOnly = false;
            }
            else if (crewMember.FirstName == FirstNames.GroupDividerEnd)
            {
                row.DefaultCellStyle.BackColor = Color.LightSteelBlue;
                row.ReadOnly = true;
            }
            else
            {
                row.DefaultCellStyle.BackColor = Color.White;

                row.Cells[dataGridView.Columns[ColumnNames.LastName].Index].ReadOnly = true;
                row.Cells[dataGridView.Columns[ColumnNames.MiddleName].Index].ReadOnly = true;
                row.Cells[dataGridView.Columns[ColumnNames.BirthYear].Index].Style.BackColor = Color.LightGray;
            }

            row.Cells[dataGridView.Columns[ColumnNames.FirstName].Index].Value = crewMember.FirstName;
            row.Cells[dataGridView.Columns[ColumnNames.MiddleName].Index].Value = crewMember.MiddleName;
            row.Cells[dataGridView.Columns[ColumnNames.LastName].Index].Value = crewMember.LastName;
            row.Cells[dataGridView.Columns[ColumnNames.BirthYear].Index].Value = crewMember.GetDisplayBirthYear();
            row.Cells[dataGridView.Columns[ColumnNames.CreditType].Index].Value = crewMember.CreditType;

            FillCreditSubtypeCell(dataGridView, row);

            row.Cells[dataGridView.Columns[ColumnNames.CreditSubtype].Index].Value = crewMember.CreditSubtype;
            row.Cells[dataGridView.Columns[ColumnNames.CustomRole].Index].Value = crewMember.CustomRole;
            row.Cells[dataGridView.Columns[ColumnNames.CreditedAs].Index].Value = crewMember.CreditedAs;
            row.Cells[dataGridView.Columns[ColumnNames.Link].Index].Value = crewMember.PersonLink;
            row.Cells[dataGridView.Columns[ColumnNames.OriginalCredit].Index].Value = crewMember.OriginalCredit;

            row.Tag = crewMember;
        }

        dataGridView.Rows.AddRange(rows.ToArray());
    }

    // Cell values are read like the export does (value?.ToString()), so a cleared cell (DBNull) becomes "" instead of throwing.
    private static string GetCellText(DataGridViewRow row, string columnName)
        => row.Cells[columnName].Value?.ToString();

    public static void OnCastDataGridViewCellValueChanged(object sender, DataGridViewCellEventArgs e)
    {
        var dataGridView = (DataGridView)sender;

        if (!IsInDataFillMode(dataGridView) && e.RowIndex >= 0 && e.ColumnIndex >= 0)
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

    public static void OnCrewDataGridViewCellValueChanged(object sender, DataGridViewCellEventArgs e)
    {
        var dataGridView = (DataGridView)sender;

        if (!IsInDataFillMode(dataGridView) && e.RowIndex >= 0 && e.ColumnIndex >= 0)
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

    private static void FillCreditSubtypeCell(DataGridView dataGridView, DataGridViewRow row)
    {
        var creditTypeCell = (DataGridViewComboBoxCell)(row.Cells[dataGridView.Columns[ColumnNames.CreditType].Index]);

        if (creditTypeCell.Value != null)
        {
            var creditSubtypeCell = (DataGridViewComboBoxCell)(row.Cells[dataGridView.Columns[ColumnNames.CreditSubtype].Index]);

            creditSubtypeCell.Value = null;

            CreditTypesDataGridViewHelper.FillCreditSubtypes(creditTypeCell.Value.ToString(), creditSubtypeCell.Items);

            creditSubtypeCell.Value = CreditTypesDataGridViewHelper.CreditSubtypes.Custom;
        }
    }

    #region Nested Classes

    private class DataGridViewDisableButtonColumn : DataGridViewButtonColumn
    {
        public DataGridViewDisableButtonColumn()
        {
            this.CellTemplate = new DataGridViewDisableButtonCell();
        }
    }

    internal class DataGridViewDisableButtonCell : DataGridViewButtonCell
    {
        public bool Enabled { get; set; }

        // By default, enable the button cell.
        public DataGridViewDisableButtonCell()
        {
            this.Enabled = true;
        }

        // Override the Clone method so that the Enabled property is copied.
        public override object Clone()
        {
            var cell = (DataGridViewDisableButtonCell)(base.Clone());

            cell.Enabled = this.Enabled;

            return cell;
        }

        protected override void Paint(Graphics graphics, Rectangle clipBounds, Rectangle cellBounds, int rowIndex, DataGridViewElementStates elementState, object value, object formattedValue, string errorText, DataGridViewCellStyle cellStyle, DataGridViewAdvancedBorderStyle advancedBorderStyle, DataGridViewPaintParts paintParts)
        {
            // The button cell is disabled, so paint the border,  
            // background, and disabled button for the cell.
            if (!this.Enabled)
            {
                // Draw the cell background, if specified.
                if ((paintParts & DataGridViewPaintParts.Background) == DataGridViewPaintParts.Background)
                {
                    var cellBackground = new SolidBrush(cellStyle.BackColor);

                    graphics.FillRectangle(cellBackground, cellBounds);

                    cellBackground.Dispose();
                }

                // Draw the cell borders, if specified.
                if ((paintParts & DataGridViewPaintParts.Border) == DataGridViewPaintParts.Border)
                {
                    this.PaintBorder(graphics, clipBounds, cellBounds, cellStyle, advancedBorderStyle);
                }

                // Calculate the area in which to draw the button.
                var buttonArea = cellBounds;

                var buttonAdjustment = this.BorderWidths(advancedBorderStyle);

                buttonArea.X += buttonAdjustment.X;
                buttonArea.Y += buttonAdjustment.Y;
                buttonArea.Height -= buttonAdjustment.Height;
                buttonArea.Width -= buttonAdjustment.Width;

                // Draw the disabled button.
                ButtonRenderer.DrawButton(graphics, buttonArea, PushButtonState.Disabled);

                // Draw the disabled button text. 
                if (this.FormattedValue is string)
                {
                    TextRenderer.DrawText(graphics, (string)(this.FormattedValue), this.DataGridView.Font, buttonArea, SystemColors.GrayText);
                }
            }
            else
            {
                // The button cell is enabled, so let the base class 
                // handle the painting.
                base.Paint(graphics, clipBounds, cellBounds, rowIndex, elementState, value, formattedValue, errorText, cellStyle, advancedBorderStyle, paintParts);
            }
        }
    }

    #endregion
}