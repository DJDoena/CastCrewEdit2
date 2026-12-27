using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Forms;

internal partial class CacheForm : Form
{
    private const string LinkColumnName = "Link";

    private readonly List<PersonInfo> _persons;

    public CacheForm(List<PersonInfo> persons, string cacheName)
    {
        _persons = persons;

        this.InitializeComponent();

        this.Text = cacheName;
        this.Icon = Properties.Resource.djdsoft;
    }

    private void OnFormLoad(object sender, EventArgs e)
    {
        this.UseWaitCursor = true;
        this.Cursor = Cursors.WaitCursor;

        var lastNameColumn = new DataGridViewTextBoxColumn()
        {
            HeaderText = "Last Name",
            Name = "LastName",
            ReadOnly = true,
        };

        var firstNameColumn = new DataGridViewTextBoxColumn()
        {
            HeaderText = "First Name",
            Name = "FirstName",
            ReadOnly = true,
        };

        var middleNameColumn = new DataGridViewTextBoxColumn()
        {
            HeaderText = "Middle Name",
            Name = "MiddleName",
            ReadOnly = true,
        };

        var birthYearColumn = new DataGridViewTextBoxColumn()
        {
            HeaderText = "Birth Year",
            Name = "BirthYear",
            ReadOnly = true,
        };

        var fakeBirthYearColumn = new DataGridViewTextBoxColumn()
        {
            HeaderText = "Fake Birth Year",
            Name = "FakeBirthYear",
            ReadOnly = true,
        };

        var linkColumn = new DataGridViewLinkColumn()
        {
            HeaderText = "Link",
            Name = LinkColumnName,
            ReadOnly = true,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.Automatic,
        };

        var personTypeColumn = new DataGridViewTextBoxColumn()
        {
            HeaderText = "Type",
            Name = "Type",
            ReadOnly = true,
        };

        DataGridView.Columns.AddRange(firstNameColumn, middleNameColumn, lastNameColumn, birthYearColumn, fakeBirthYearColumn, linkColumn, personTypeColumn);

        var rows = new List<DataGridViewRow>(_persons.Count);

        foreach (var person in _persons)
        {
            var row = GridRows.CreateDetached(DataGridView);

            GridRows.SetValue(DataGridView, row, LinkColumnName, person.PersonLink);
            GridRows.SetValue(DataGridView, row, "LastName", person.LastName);
            GridRows.SetValue(DataGridView, row, "MiddleName", person.MiddleName);
            GridRows.SetValue(DataGridView, row, "FirstName", person.FirstName);

            if (person.BirthYearWasRetrieved)
            {
                GridRows.SetValue(DataGridView, row, "BirthYear", person.BirthYear);
            }
            else
            {
                GridRows.SetValue(DataGridView, row, "BirthYear", DataGridViewTexts.NotRetrievedYet);
            }

            GridRows.SetValue(DataGridView, row, "FakeBirthYear", person.FakeBirthYear);
            GridRows.SetValue(DataGridView, row, "Type", person.Type);

            rows.Add(row);
        }

        DataGridView.Rows.AddRange(rows.ToArray());

        DataGridView.CellContentClick += this.OnDataGridViewCellContentClick;

        this.Cursor = Cursors.Default;
        this.UseWaitCursor = false;
    }

    private void OnDataGridViewCellContentClick(object sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0)
        {
            return;
        }

        if (DataGridView.Columns[e.ColumnIndex].Name == LinkColumnName)
        {
            Process.Start(PersonLinkParser.PersonUrl + DataGridView.Rows[e.RowIndex].Cells[LinkColumnName].Value.ToString());
        }
    }

    private void OnCloseButtonClick(object sender, EventArgs e) => this.Close();
}