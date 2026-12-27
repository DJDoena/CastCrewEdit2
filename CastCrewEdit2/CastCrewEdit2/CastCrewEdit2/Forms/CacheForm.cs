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
            Name = SecondaryColumnNames.LastName,
            ReadOnly = true,
        };

        var firstNameColumn = new DataGridViewTextBoxColumn()
        {
            HeaderText = "First Name",
            Name = SecondaryColumnNames.FirstName,
            ReadOnly = true,
        };

        var middleNameColumn = new DataGridViewTextBoxColumn()
        {
            HeaderText = "Middle Name",
            Name = SecondaryColumnNames.MiddleName,
            ReadOnly = true,
        };

        var birthYearColumn = new DataGridViewTextBoxColumn()
        {
            HeaderText = "Birth Year",
            Name = SecondaryColumnNames.BirthYear,
            ReadOnly = true,
        };

        var fakeBirthYearColumn = new DataGridViewTextBoxColumn()
        {
            HeaderText = "Fake Birth Year",
            Name = SecondaryColumnNames.FakeBirthYear,
            ReadOnly = true,
        };

        var linkColumn = new DataGridViewLinkColumn()
        {
            HeaderText = "Link",
            Name = ColumnNames.Link,
            ReadOnly = true,
            Resizable = DataGridViewTriState.True,
            SortMode = DataGridViewColumnSortMode.Automatic,
        };

        var personTypeColumn = new DataGridViewTextBoxColumn()
        {
            HeaderText = "Type",
            Name = SecondaryColumnNames.PersonType,
            ReadOnly = true,
        };

        DataGridView.Columns.AddRange(firstNameColumn, middleNameColumn, lastNameColumn, birthYearColumn, fakeBirthYearColumn, linkColumn, personTypeColumn);

        var rows = new List<DataGridViewRow>(_persons.Count);

        foreach (var person in _persons)
        {
            var row = DataGridView.CreateDetachedRow();

            row.SetValue(DataGridView
                , ColumnNames.Link
                , person.PersonLink);
            row.SetValue(DataGridView
                , SecondaryColumnNames.LastName
                , person.LastName);
            row.SetValue(DataGridView
                , SecondaryColumnNames.MiddleName
                , person.MiddleName);
            row.SetValue(DataGridView
                , SecondaryColumnNames.FirstName
                , person.FirstName);

            if (person.BirthYearWasRetrieved)
            {
                row.SetValue(DataGridView
                    , SecondaryColumnNames.BirthYear
                    , person.BirthYear);
            }
            else
            {
                row.SetValue(DataGridView
                    , SecondaryColumnNames.BirthYear
                    , DataGridViewTexts.NotRetrievedYet);
            }

            row.SetValue(DataGridView
                , SecondaryColumnNames.FakeBirthYear
                , person.FakeBirthYear);
            row.SetValue(DataGridView
                , SecondaryColumnNames.PersonType
                , person.Type);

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

        if (DataGridView.Columns[e.ColumnIndex].Name == ColumnNames.Link)
        {
            Process.Start(PersonLinkParser.PersonUrl + DataGridView.Rows[e.RowIndex].Cells[ColumnNames.Link].Value.ToString());
        }
    }

    private void OnCloseButtonClick(object sender, EventArgs e) => this.Close();
}