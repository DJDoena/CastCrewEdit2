using System;
using System.Collections.Generic;
using System.Windows.Forms;
using DoenaSoft.DVDProfiler.CastCrewEdit2;
using DoenaSoft.DVDProfiler.DVDProfilerHelper;

namespace DoenaSoft.DVDProfiler.EditIMDbToDVDProfilerCrewRoleTransformation
{
    internal partial class MainForm : Form
    {
        private static class ColumnNames
        {
            public static string IMDbCreditType = "IMDb Category";
            public static string DVDProfilerCreditType = "DVD Profiler Category";
            public static string IMDbCreditSubtype = "IMDb Role";
            public static string DVDProfilerCreditSubtype = "DVD Profiler Role";
            public static string DVDProfilerCustomRole = "DVD Profiler CustomRole";
            public static string StartsWith = "Starts With";
        }

        private readonly bool SkipVersionCheck;
        private List<CastCrewEdit2.CreditType> CreditTypes;
        private CastCrewEdit2.CreditType ShownCreditType;
        private bool IsInit = false;
        private bool IgnoreCellChange = false;
        private bool NeedToSave = false;

        public MainForm(bool skipVersionCheck)
        {
            SkipVersionCheck = skipVersionCheck;
            InitializeComponent();
            Icon = Properties.Resource.djdsoft;
        }

        internal IReadOnlyList<CastCrewEdit2.CreditType> CreditTypeModels => CreditTypes;

        internal CastCrewEdit2.CreditType[] GetCreditTypesToSave()
        {
            var result = new List<CastCrewEdit2.CreditType>(CreditTypes.Count);
            foreach (var creditType in CreditTypes)
            {
                if ((creditType.CreditSubtypeList != null) && (creditType.CreditSubtypeList.Length > 0))
                {
                    result.Add(creditType);
                }
            }
            return result.ToArray();
        }

        private void OnMainFormLoad(object sender, EventArgs e)
        {
            IsInit = true;
            SuspendLayout();
            if (Program.Settings.MainForm.WindowState == SavedWindowState.Normal)
            {
                Left = Program.Settings.MainForm.Left;
                Top = Program.Settings.MainForm.Top;
                Width = Program.Settings.MainForm.Width;
                Height = Program.Settings.MainForm.Height;
            }
            else
            {
                Left = Program.Settings.MainForm.RestoreBounds.X;
                Top = Program.Settings.MainForm.RestoreBounds.Y;
                Width = Program.Settings.MainForm.RestoreBounds.Width;
                Height = Program.Settings.MainForm.RestoreBounds.Height;
            }
            if (Program.Settings.MainForm.WindowState != SavedWindowState.Minimized)
            {
                WindowState = (FormWindowState)Program.Settings.MainForm.WindowState;
            }
            CreateColumns();
            CreditTypeDataGridView.SelectionChanged += OnCreditTypeDataGridViewSelectionChanged;
            CreditTypeDataGridView.DefaultValuesNeeded += OnCreditTypeDataGridViewDefaultValuesNeeded;
            CreditSubtypeDataGridView.DefaultValuesNeeded += OnCreditSubtypeDataGridViewDefaultValuesNeeded;
            CreditTypeDataGridView.CellValueChanged += OnCreditTypeDataGridViewCellValueChanged;
            CreditTypeDataGridView.CurrentCellDirtyStateChanged += OnCreditTypeDataGridViewCurrentCellDirtyStateChanged;
            CreditTypeDataGridView.UserDeletingRow += OnCreditTypeDataGridViewUserDeletingRow;
            CreditTypeDataGridView.CellBeginEdit += OnDataGridViewCellBeginEdit;
            CreditSubtypeDataGridView.CellBeginEdit += OnCreditSubtypeDataGridViewCellBeginEdit;
            CreditSubtypeDataGridView.RowsRemoved += OnCreditSubtypeDataGridViewRowsRemoved;
            CreditTypes = new List<CastCrewEdit2.CreditType>();
            if (Program.TransformationData.CreditTypeList != null)
            {
                foreach (var creditType in Program.TransformationData.CreditTypeList)
                {
                    DataGridViewRow row;

                    // Tag must be set before the row is added, adding the first row raises SelectionChanged.
                    row = new DataGridViewRow();
                    row.CreateCells(CreditTypeDataGridView);
                    row.Cells[CreditTypeDataGridView.Columns[ColumnNames.IMDbCreditType].Index].Value = creditType.IMDbCreditType;
                    row.Cells[CreditTypeDataGridView.Columns[ColumnNames.DVDProfilerCreditType].Index].Value = creditType.DVDProfilerCreditType;
                    row.Tag = creditType;
                    CreditTypes.Add(creditType);
                    CreditTypeDataGridView.Rows.Add(row);
                }
            }
            ResumeLayout();
            if (SkipVersionCheck == false)
            {
                OnlineAccess.CheckForNewVersion("http://doena-soft.de/dvdprofiler/3.9.0/versions.xml", this, ""
                      , GetType().Assembly, true);
            }
            IsInit = false;
        }

        private void OnCreditSubtypeDataGridViewRowsRemoved(object sender, DataGridViewRowsRemovedEventArgs e)
        {
            NeedToSave = true;
        }

        private void OnDataGridViewCellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            NeedToSave = true;
        }

        private void OnCreditSubtypeDataGridViewCellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            if (ShownCreditType == null)
            {
                // The user may still be typing the name of a new credit type.
                CreditTypeDataGridView.EndEdit();
            }
            if (ShownCreditType == null)
            {
                e.Cancel = true;
                return;
            }
            NeedToSave = true;
        }

        private void OnCreditTypeDataGridViewCurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if ((CreditTypeDataGridView.IsCurrentCellDirty)
                && (CreditTypeDataGridView.CurrentCell.OwningColumn.Name == ColumnNames.DVDProfilerCreditType))
            {
                CreditTypeDataGridView.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void OnCreditTypeDataGridViewCellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            DataGridViewRow creditTypeRow;
            CastCrewEdit2.CreditType creditType;

            if ((IsInit) || (IgnoreCellChange) || (e.RowIndex < 0))
            {
                return;
            }
            creditTypeRow = CreditTypeDataGridView.Rows[e.RowIndex];
            if (creditTypeRow.IsNewRow)
            {
                return;
            }
            creditType = creditTypeRow.Tag as CastCrewEdit2.CreditType;
            if (creditType == null)
            {
                CreateCreditType(creditTypeRow);
                return;
            }
            if (CreditTypeDataGridView.Columns[e.ColumnIndex].Name == ColumnNames.IMDbCreditType)
            {
                creditType.IMDbCreditType = creditTypeRow.Cells[ColumnNames.IMDbCreditType].Value?.ToString() ?? string.Empty;
            }
            else if (CreditTypeDataGridView.Columns[e.ColumnIndex].Name == ColumnNames.DVDProfilerCreditType)
            {
                ChangeDVDProfilerCreditType(creditType, creditTypeRow.Cells[ColumnNames.DVDProfilerCreditType].Value.ToString());
            }
        }

        private void CreateCreditType(DataGridViewRow creditTypeRow)
        {
            CastCrewEdit2.CreditType creditType;
            object dvdProfilerCreditType;

            creditType = new CastCrewEdit2.CreditType();
            creditType.IMDbCreditType = creditTypeRow.Cells[ColumnNames.IMDbCreditType].Value?.ToString() ?? string.Empty;
            dvdProfilerCreditType = creditTypeRow.Cells[ColumnNames.DVDProfilerCreditType].Value;
            if (dvdProfilerCreditType == null)
            {
                dvdProfilerCreditType = CastCrewEdit2.CreditTypes.Direction;
                IgnoreCellChange = true;
                creditTypeRow.Cells[ColumnNames.DVDProfilerCreditType].Value = dvdProfilerCreditType;
                IgnoreCellChange = false;
            }
            creditType.DVDProfilerCreditType = dvdProfilerCreditType.ToString();
            creditType.CreditSubtypeList = new CastCrewEdit2.CreditSubtype[0];
            creditTypeRow.Tag = creditType;
            CreditTypes.Add(creditType);
            NeedToSave = true;
            if (CreditTypeDataGridView.CurrentCell?.RowIndex == creditTypeRow.Index)
            {
                ShownCreditType = creditType;
                SetDropDownValues(creditType);
            }
        }

        private void ChangeDVDProfilerCreditType(CastCrewEdit2.CreditType creditType, string dvdProfilerCreditType)
        {
            creditType.DVDProfilerCreditType = dvdProfilerCreditType;
            if (creditType != ShownCreditType)
            {
                foreach (var creditSubtype in creditType.CreditSubtypeList ?? new CastCrewEdit2.CreditSubtype[0])
                {
                    creditSubtype.DVDProfilerCreditSubtype = CastCrewEdit2.CreditSubtypes.Custom;
                }
                return;
            }
            for (var i = 0; i < CreditSubtypeDataGridView.Rows.Count - 1; i++)
            {
                CreditSubtypeDataGridView.Rows[i].Cells[ColumnNames.DVDProfilerCreditSubtype].Value = null;
            }
            SetDropDownValues(creditType);
            for (var i = 0; i < CreditSubtypeDataGridView.Rows.Count - 1; i++)
            {
                CreditSubtypeDataGridView.Rows[i].Cells[ColumnNames.DVDProfilerCreditSubtype].Value = CastCrewEdit2.CreditSubtypes.Custom;
            }
        }

        private void OnCreditTypeDataGridViewUserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (e.Row.Tag is CastCrewEdit2.CreditType creditType)
            {
                if (creditType == ShownCreditType)
                {
                    ShownCreditType = null;
                }
                CreditTypes.Remove(creditType);
            }
            NeedToSave = true;
        }

        private void OnCreditTypeDataGridViewDefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
        {
            e.Row.Cells[ColumnNames.IMDbCreditType].Value = string.Empty;
            e.Row.Cells[ColumnNames.DVDProfilerCreditType].Value = CastCrewEdit2.CreditTypes.Direction;
        }

        private void OnCreditSubtypeDataGridViewDefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
        {
            e.Row.Cells[ColumnNames.IMDbCreditSubtype].Value = string.Empty;
            if (ShownCreditType != null)
            {
                e.Row.Cells[ColumnNames.DVDProfilerCreditSubtype].Value = CastCrewEdit2.CreditSubtypes.Custom;
            }
            e.Row.Cells[ColumnNames.DVDProfilerCustomRole].Value = string.Empty;
        }

        private void OnCreditTypeDataGridViewSelectionChanged(object sender, EventArgs e)
        {
            DataGridViewRow creditTypeRow;

            WriteCreditSubtypeData();
            creditTypeRow = null;
            if (CreditTypeDataGridView.SelectedRows.Count == 1)
            {
                creditTypeRow = CreditTypeDataGridView.SelectedRows[0];
            }
            if (CreditTypeDataGridView.SelectedCells.Count == 1)
            {
                creditTypeRow = CreditTypeDataGridView.Rows[CreditTypeDataGridView.SelectedCells[0].RowIndex];
            }
            if (creditTypeRow != null)
            {
                CastCrewEdit2.CreditType creditType;
                bool needToSave;

                creditType = creditTypeRow.Tag as CastCrewEdit2.CreditType;
                needToSave = NeedToSave;
                CreditSubtypeDataGridView.Rows.Clear();
                NeedToSave = needToSave;
                ShownCreditType = creditType;
                if (creditType == null)
                {
                    return;
                }
                SetDropDownValues(creditType);
                foreach (var creditSubtype in creditType.CreditSubtypeList)
                {
                    DataGridViewRow creditSubtypeRow;

                    creditSubtypeRow = CreditSubtypeDataGridView.Rows[CreditSubtypeDataGridView.Rows.Add()];
                    if (creditSubtype.IMDbCreditSubtype != null)
                    {
                        creditSubtypeRow.Cells[ColumnNames.IMDbCreditSubtype].Value = creditSubtype.IMDbCreditSubtype.Value;
                    }
                    else
                    {
                        creditSubtypeRow.Cells[ColumnNames.IMDbCreditSubtype].Value = string.Empty;
                    }
                    creditSubtypeRow.Cells[ColumnNames.DVDProfilerCreditSubtype].Value = creditSubtype.DVDProfilerCreditSubtype;
                    if (creditSubtype.DVDProfilerCustomRole != null)
                    {
                        creditSubtypeRow.Cells[ColumnNames.DVDProfilerCustomRole].Value = creditSubtype.DVDProfilerCustomRole;
                    }
                    else
                    {
                        creditSubtypeRow.Cells[ColumnNames.DVDProfilerCustomRole].Value = string.Empty;
                    }
                    if (creditSubtype.IMDbCreditSubtype != null)
                    {
                        creditSubtypeRow.Cells[ColumnNames.StartsWith].Value = creditSubtype.IMDbCreditSubtype.StartsWith;
                    }
                    else
                    {
                        creditSubtypeRow.Cells[ColumnNames.StartsWith].Value = false;
                    }
                }
            }
        }

        private void SetDropDownValues(CastCrewEdit2.CreditType creditType)
        {
            DataGridViewComboBoxColumn creditSubtypeColumn;

            creditSubtypeColumn =
                (DataGridViewComboBoxColumn)(CreditSubtypeDataGridView.Columns[ColumnNames.DVDProfilerCreditSubtype]);
            FillCreditSubtypes(creditSubtypeColumn.Items, creditType.DVDProfilerCreditType);
        }

        private static void FillCreditSubtypes(DataGridViewComboBoxCell.ObjectCollection items, string creditType)
        {
            items.Clear();

            foreach (var creditSubtype in CreditSubtypeCatalog.GetSubtypes(creditType))
            {
                items.Add(creditSubtype);
            }
        }

        private void WriteCreditSubtypeData()
        {
            List<CastCrewEdit2.CreditSubtype> creditSubtypes;

            if (ShownCreditType == null)
            {
                return;
            }
            CreditSubtypeDataGridView.EndEdit();
            creditSubtypes = new List<CastCrewEdit2.CreditSubtype>();
            foreach (DataGridViewRow creditSubtypeRow in CreditSubtypeDataGridView.Rows)
            {
                CastCrewEdit2.CreditSubtype creditSubtype;
                object startsWith;

                if (creditSubtypeRow.IsNewRow)
                {
                    continue;
                }
                creditSubtype = new CastCrewEdit2.CreditSubtype();
                creditSubtype.IMDbCreditSubtype = new IMDbCreditSubtype();
                creditSubtype.IMDbCreditSubtype.Value
                    = creditSubtypeRow.Cells[ColumnNames.IMDbCreditSubtype].Value?.ToString() ?? string.Empty;
                creditSubtype.DVDProfilerCreditSubtype
                    = creditSubtypeRow.Cells[ColumnNames.DVDProfilerCreditSubtype].Value?.ToString()
                        ?? CastCrewEdit2.CreditSubtypes.Custom;
                creditSubtype.DVDProfilerCustomRole
                    = creditSubtypeRow.Cells[ColumnNames.DVDProfilerCustomRole].Value?.ToString() ?? string.Empty;
                startsWith = creditSubtypeRow.Cells[ColumnNames.StartsWith].Value;
                if (startsWith != null)
                {
                    creditSubtype.IMDbCreditSubtype.StartsWith = bool.Parse(startsWith.ToString());
                    creditSubtype.IMDbCreditSubtype.StartsWithSpecified = creditSubtype.IMDbCreditSubtype.StartsWith;
                }
                creditSubtypes.Add(creditSubtype);
            }
            ShownCreditType.CreditSubtypeList = creditSubtypes.ToArray();
        }

        private void CreateColumns()
        {
            DataGridViewTextBoxColumn imdbCreditTypeDataGridViewTextBoxColumn;
            DataGridViewComboBoxColumn dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn;
            DataGridViewTextBoxColumn imdbCreditSubtypeDataGridViewTextBoxColumn;
            DataGridViewComboBoxColumn dvdProfilerCreditSubtypeDataGridViewComboBoxBoxColumn;
            DataGridViewTextBoxColumn dvdProfilerCustomRoleDataGridViewTextBoxColumn;
            DataGridViewCheckBoxColumn startsWithDataGridViewCheckBoxColumn;

            imdbCreditTypeDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn();
            imdbCreditTypeDataGridViewTextBoxColumn.Name = ColumnNames.IMDbCreditType;
            imdbCreditTypeDataGridViewTextBoxColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            imdbCreditTypeDataGridViewTextBoxColumn.Resizable = DataGridViewTriState.True;
            CreditTypeDataGridView.Columns.Add(imdbCreditTypeDataGridViewTextBoxColumn);
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn = new DataGridViewComboBoxColumn();
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn.Name = ColumnNames.DVDProfilerCreditType;
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn.Resizable = DataGridViewTriState.True;
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn.Items.Add(CastCrewEdit2.CreditTypes.Direction);
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn.Items.Add(CastCrewEdit2.CreditTypes.Writing);
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn.Items.Add(CastCrewEdit2.CreditTypes.Production);
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn.Items.Add(CastCrewEdit2.CreditTypes.Cinematography);
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn.Items.Add(CastCrewEdit2.CreditTypes.FilmEditing);
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn.Items.Add(CastCrewEdit2.CreditTypes.Music);
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn.Items.Add(CastCrewEdit2.CreditTypes.Sound);
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn.Items.Add(CastCrewEdit2.CreditTypes.Art);
            dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn.Items.Add(CastCrewEdit2.CreditTypes.Other);
            CreditTypeDataGridView.Columns.Add(dvdProfilerCreditTypeDataGridViewComboBoxBoxColumn);
            imdbCreditSubtypeDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn();
            imdbCreditSubtypeDataGridViewTextBoxColumn.Name = ColumnNames.IMDbCreditSubtype;
            imdbCreditSubtypeDataGridViewTextBoxColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            imdbCreditSubtypeDataGridViewTextBoxColumn.Resizable = DataGridViewTriState.True;
            CreditSubtypeDataGridView.Columns.Add(imdbCreditSubtypeDataGridViewTextBoxColumn);
            dvdProfilerCreditSubtypeDataGridViewComboBoxBoxColumn = new DataGridViewComboBoxColumn();
            dvdProfilerCreditSubtypeDataGridViewComboBoxBoxColumn.Name = ColumnNames.DVDProfilerCreditSubtype;
            dvdProfilerCreditSubtypeDataGridViewComboBoxBoxColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            dvdProfilerCreditSubtypeDataGridViewComboBoxBoxColumn.Resizable = DataGridViewTriState.True;
            CreditSubtypeDataGridView.Columns.Add(dvdProfilerCreditSubtypeDataGridViewComboBoxBoxColumn);
            dvdProfilerCustomRoleDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn();
            dvdProfilerCustomRoleDataGridViewTextBoxColumn.Name = ColumnNames.DVDProfilerCustomRole;
            dvdProfilerCustomRoleDataGridViewTextBoxColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            dvdProfilerCustomRoleDataGridViewTextBoxColumn.Resizable = DataGridViewTriState.True;
            CreditSubtypeDataGridView.Columns.Add(dvdProfilerCustomRoleDataGridViewTextBoxColumn);
            startsWithDataGridViewCheckBoxColumn = new DataGridViewCheckBoxColumn();
            startsWithDataGridViewCheckBoxColumn.Name = ColumnNames.StartsWith;
            startsWithDataGridViewCheckBoxColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            startsWithDataGridViewCheckBoxColumn.Resizable = DataGridViewTriState.True;
            CreditSubtypeDataGridView.Columns.Add(startsWithDataGridViewCheckBoxColumn);
        }

        private void OnMainFormFormClosing(object sender, FormClosingEventArgs e)
        {
            DialogResult result;

            WriteCreditSubtypeData();
            if (NeedToSave)
            {
                result
                    = MessageBox.Show(this, "Save Data?", "Save Data?", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (result == DialogResult.Cancel)
                {
                    e.Cancel = true;
                    return;
                }
                else if (result == DialogResult.Yes)
                {
                    Program.TransformationData.CreditTypeList = GetCreditTypesToSave();
                    DialogResult = DialogResult.Yes;
                }
                else
                {
                    DialogResult = DialogResult.No;
                }
            }
            else
            {
                DialogResult = DialogResult.No;
            }
            CreditTypeDataGridView.SelectionChanged -= OnCreditTypeDataGridViewSelectionChanged;
            CreditTypeDataGridView.DefaultValuesNeeded -= OnCreditTypeDataGridViewDefaultValuesNeeded;
            CreditSubtypeDataGridView.DefaultValuesNeeded -= OnCreditSubtypeDataGridViewDefaultValuesNeeded;
            CreditTypeDataGridView.CellValueChanged -= OnCreditTypeDataGridViewCellValueChanged;
            CreditTypeDataGridView.CurrentCellDirtyStateChanged -= OnCreditTypeDataGridViewCurrentCellDirtyStateChanged;
            CreditTypeDataGridView.UserDeletingRow -= OnCreditTypeDataGridViewUserDeletingRow;
            CreditTypeDataGridView.CellBeginEdit -= OnDataGridViewCellBeginEdit;
            CreditSubtypeDataGridView.CellBeginEdit -= OnCreditSubtypeDataGridViewCellBeginEdit;
            CreditSubtypeDataGridView.RowsRemoved -= OnCreditSubtypeDataGridViewRowsRemoved;
        }
    }
}