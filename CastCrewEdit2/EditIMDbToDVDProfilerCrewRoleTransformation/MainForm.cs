using DoenaSoft.DVDProfiler.CastCrewEdit2;
using DoenaSoft.DVDProfiler.DVDProfilerHelper;
using System;
using System.Collections.Generic;
using System.Windows.Forms;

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

        private readonly bool _skipVersionCheck;
        private List<CastCrewEdit2.CreditType> _creditTypes;
        private CastCrewEdit2.CreditType _shownCreditType;
        private bool _isInit;
        private bool _ignoreCellChange;
        private bool _needToSave;

        public MainForm(bool skipVersionCheck)
        {
            _skipVersionCheck = skipVersionCheck;
            _isInit = false;
            _ignoreCellChange = false;
            _needToSave = false;
            this.InitializeComponent();
            this.Icon = Properties.Resource.djdsoft;
        }

        internal IReadOnlyList<CastCrewEdit2.CreditType> CreditTypeModels
            => _creditTypes;

        internal CastCrewEdit2.CreditType[] GetCreditTypesToSave()
        {
            var toSave = new List<CastCrewEdit2.CreditType>(_creditTypes.Count);
            foreach (var creditType in _creditTypes)
            {
                if ((creditType.CreditSubtypeList != null) && (creditType.CreditSubtypeList.Length > 0))
                {
                    toSave.Add(creditType);
                }
            }
            var result = toSave.ToArray();
            return result;
        }

        private void OnMainFormLoad(object sender, EventArgs e)
        {
            _isInit = true;
            this.SuspendLayout();
            if (Program.Settings.MainForm.WindowState == SavedWindowState.Normal)
            {
                this.Left = Program.Settings.MainForm.Left;
                this.Top = Program.Settings.MainForm.Top;
                this.Width = Program.Settings.MainForm.Width;
                this.Height = Program.Settings.MainForm.Height;
            }
            else
            {
                this.Left = Program.Settings.MainForm.RestoreBounds.X;
                this.Top = Program.Settings.MainForm.RestoreBounds.Y;
                this.Width = Program.Settings.MainForm.RestoreBounds.Width;
                this.Height = Program.Settings.MainForm.RestoreBounds.Height;
            }
            if (Program.Settings.MainForm.WindowState != SavedWindowState.Minimized)
            {
                this.WindowState = (FormWindowState)Program.Settings.MainForm.WindowState;
            }
            this.CreateColumns();
            CreditTypeDataGridView.SelectionChanged += this.OnCreditTypeDataGridViewSelectionChanged;
            CreditTypeDataGridView.DefaultValuesNeeded += this.OnCreditTypeDataGridViewDefaultValuesNeeded;
            CreditSubtypeDataGridView.DefaultValuesNeeded += this.OnCreditSubtypeDataGridViewDefaultValuesNeeded;
            CreditTypeDataGridView.CellValueChanged += this.OnCreditTypeDataGridViewCellValueChanged;
            CreditTypeDataGridView.CurrentCellDirtyStateChanged += this.OnCreditTypeDataGridViewCurrentCellDirtyStateChanged;
            CreditTypeDataGridView.UserDeletingRow += this.OnCreditTypeDataGridViewUserDeletingRow;
            CreditTypeDataGridView.CellBeginEdit += this.OnDataGridViewCellBeginEdit;
            CreditSubtypeDataGridView.CellBeginEdit += this.OnCreditSubtypeDataGridViewCellBeginEdit;
            CreditSubtypeDataGridView.RowsRemoved += this.OnCreditSubtypeDataGridViewRowsRemoved;
            _creditTypes = new List<CastCrewEdit2.CreditType>();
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
                    _creditTypes.Add(creditType);
                    CreditTypeDataGridView.Rows.Add(row);
                }
            }
            this.ResumeLayout();
            if (_skipVersionCheck == false)
            {
                OnlineAccess.CheckForNewVersion("http://doena-soft.de/dvdprofiler/3.9.0/versions.xml", this, ""
                      , this.GetType().Assembly, true);
            }
            _isInit = false;
        }

        private void OnCreditSubtypeDataGridViewRowsRemoved(object sender, DataGridViewRowsRemovedEventArgs e)
        {
            _needToSave = true;
        }

        private void OnDataGridViewCellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            _needToSave = true;
        }

        private void OnCreditSubtypeDataGridViewCellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            if (_shownCreditType == null)
            {
                // The user may still be typing the name of a new credit type.
                CreditTypeDataGridView.EndEdit();
            }
            if (_shownCreditType == null)
            {
                e.Cancel = true;
                return;
            }
            _needToSave = true;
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

            if ((_isInit) || (_ignoreCellChange) || (e.RowIndex < 0))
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
                this.CreateCreditType(creditTypeRow);
                return;
            }
            if (CreditTypeDataGridView.Columns[e.ColumnIndex].Name == ColumnNames.IMDbCreditType)
            {
                creditType.IMDbCreditType = creditTypeRow.Cells[ColumnNames.IMDbCreditType].Value?.ToString() ?? string.Empty;
            }
            else if (CreditTypeDataGridView.Columns[e.ColumnIndex].Name == ColumnNames.DVDProfilerCreditType)
            {
                this.ChangeDVDProfilerCreditType(creditType, creditTypeRow.Cells[ColumnNames.DVDProfilerCreditType].Value.ToString());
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
                _ignoreCellChange = true;
                creditTypeRow.Cells[ColumnNames.DVDProfilerCreditType].Value = dvdProfilerCreditType;
                _ignoreCellChange = false;
            }
            creditType.DVDProfilerCreditType = dvdProfilerCreditType.ToString();
            creditType.CreditSubtypeList = new CastCrewEdit2.CreditSubtype[0];
            creditTypeRow.Tag = creditType;
            _creditTypes.Add(creditType);
            _needToSave = true;
            if (CreditTypeDataGridView.CurrentCell?.RowIndex == creditTypeRow.Index)
            {
                _shownCreditType = creditType;
                this.SetDropDownValues(creditType);
            }
        }

        private void ChangeDVDProfilerCreditType(CastCrewEdit2.CreditType creditType, string dvdProfilerCreditType)
        {
            creditType.DVDProfilerCreditType = dvdProfilerCreditType;
            if (creditType != _shownCreditType)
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
            this.SetDropDownValues(creditType);
            for (var i = 0; i < CreditSubtypeDataGridView.Rows.Count - 1; i++)
            {
                CreditSubtypeDataGridView.Rows[i].Cells[ColumnNames.DVDProfilerCreditSubtype].Value = CastCrewEdit2.CreditSubtypes.Custom;
            }
        }

        private void OnCreditTypeDataGridViewUserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (e.Row.Tag is CastCrewEdit2.CreditType creditType)
            {
                if (creditType == _shownCreditType)
                {
                    _shownCreditType = null;
                }
                _creditTypes.Remove(creditType);
            }
            _needToSave = true;
        }

        private void OnCreditTypeDataGridViewDefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
        {
            e.Row.Cells[ColumnNames.IMDbCreditType].Value = string.Empty;
            e.Row.Cells[ColumnNames.DVDProfilerCreditType].Value = CastCrewEdit2.CreditTypes.Direction;
        }

        private void OnCreditSubtypeDataGridViewDefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
        {
            e.Row.Cells[ColumnNames.IMDbCreditSubtype].Value = string.Empty;
            if (_shownCreditType != null)
            {
                e.Row.Cells[ColumnNames.DVDProfilerCreditSubtype].Value = CastCrewEdit2.CreditSubtypes.Custom;
            }
            e.Row.Cells[ColumnNames.DVDProfilerCustomRole].Value = string.Empty;
        }

        private void OnCreditTypeDataGridViewSelectionChanged(object sender, EventArgs e)
        {
            DataGridViewRow creditTypeRow;

            this.WriteCreditSubtypeData();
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
                needToSave = _needToSave;
                CreditSubtypeDataGridView.Rows.Clear();
                _needToSave = needToSave;
                _shownCreditType = creditType;
                if (creditType == null)
                {
                    return;
                }
                this.SetDropDownValues(creditType);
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

            if (_shownCreditType == null)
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
            _shownCreditType.CreditSubtypeList = creditSubtypes.ToArray();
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

            this.WriteCreditSubtypeData();
            if (_needToSave)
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
                    Program.TransformationData.CreditTypeList = this.GetCreditTypesToSave();
                    this.DialogResult = DialogResult.Yes;
                }
                else
                {
                    this.DialogResult = DialogResult.No;
                }
            }
            else
            {
                this.DialogResult = DialogResult.No;
            }
            CreditTypeDataGridView.SelectionChanged -= this.OnCreditTypeDataGridViewSelectionChanged;
            CreditTypeDataGridView.DefaultValuesNeeded -= this.OnCreditTypeDataGridViewDefaultValuesNeeded;
            CreditSubtypeDataGridView.DefaultValuesNeeded -= this.OnCreditSubtypeDataGridViewDefaultValuesNeeded;
            CreditTypeDataGridView.CellValueChanged -= this.OnCreditTypeDataGridViewCellValueChanged;
            CreditTypeDataGridView.CurrentCellDirtyStateChanged -= this.OnCreditTypeDataGridViewCurrentCellDirtyStateChanged;
            CreditTypeDataGridView.UserDeletingRow -= this.OnCreditTypeDataGridViewUserDeletingRow;
            CreditTypeDataGridView.CellBeginEdit -= this.OnDataGridViewCellBeginEdit;
            CreditSubtypeDataGridView.CellBeginEdit -= this.OnCreditSubtypeDataGridViewCellBeginEdit;
            CreditSubtypeDataGridView.RowsRemoved -= this.OnCreditSubtypeDataGridViewRowsRemoved;
        }
    }
}