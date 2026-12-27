using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>T1 – column layout of the cast and crew grids.</summary>
[STATestClass]
[TestCategory(Category)]
public sealed class GridColumnsTests : GridTestBase
{
    private static readonly string[] _castColumnNames;

    private static readonly string[] _crewColumnNames;

    static GridColumnsTests()
    {
        _castColumnNames =
        [
            ColumnNames.FirstName,
            ColumnNames.MiddleName,
            ColumnNames.LastName,
            ColumnNames.BirthYear,
            ColumnNames.Role,
            ColumnNames.Voice,
            ColumnNames.Uncredited,
            ColumnNames.CreditedAs,
            ColumnNames.Link,
            ColumnNames.MoveUp,
            ColumnNames.MoveDown,
            ColumnNames.RemoveRow,
            ColumnNames.OriginalCredit,
        ];

        _crewColumnNames =
        [
            ColumnNames.FirstName,
            ColumnNames.MiddleName,
            ColumnNames.LastName,
            ColumnNames.BirthYear,
            ColumnNames.CreditType,
            ColumnNames.CreditSubtype,
            ColumnNames.CustomRole,
            ColumnNames.CreditedAs,
            ColumnNames.Link,
            ColumnNames.OriginalCredit,
        ];
    }

    [TestMethod]
    public void CastColumns_HaveExpectedOrderAndNames()
    {
        var grid = this.CreateCastGrid();

        CollectionAssert.AreEqual(_castColumnNames, grid.Columns.Cast<DataGridViewColumn>().Select(c => c.Name).ToArray());
    }

    [TestMethod]
    public void CastColumns_HaveExpectedTypes()
    {
        var grid = this.CreateCastGrid();

        var expected = new[]
        {
            typeof(DataGridViewTextBoxColumn),
            typeof(DataGridViewTextBoxColumn),
            typeof(DataGridViewTextBoxColumn),
            typeof(DataGridViewTextBoxColumn),
            typeof(DataGridViewTextBoxColumn),
            typeof(DataGridViewCheckBoxColumn),
            typeof(DataGridViewCheckBoxColumn),
            typeof(DataGridViewTextBoxColumn),
            typeof(DataGridViewLinkColumn),
            null,
            null,
            null,
            typeof(DataGridViewTextBoxColumn),
        };

        for (var columnIndex = 0; columnIndex < expected.Length; columnIndex++)
        {
            AssertColumnType(expected[columnIndex], grid.Columns[columnIndex]);
        }
    }

    /// <summary>
    /// A <c>null</c> expected type stands for the internal disable-button column type.
    /// </summary>
    private static void AssertColumnType(Type expected, DataGridViewColumn column)
    {
        if (expected == null)
        {
            Assert.IsInstanceOfType<DataGridViewButtonColumn>(column, column.Name);
            Assert.AreEqual("DataGridViewDisableButtonColumn"
                , column.GetType().Name
                , column.Name);
            Assert.IsInstanceOfType<DataGridViewDisableButtonCell>(column.CellTemplate, column.Name);
        }
        else
        {
            Assert.AreEqual(expected
                , column.GetType()
                , column.Name);
        }
    }

    [TestMethod]
    public void CastColumns_OnlyNameAndBirthYearColumnsAreReadOnly()
    {
        var grid = this.CreateCastGrid();

        var readOnly = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.ReadOnly).Select(c => c.Name).ToArray();

        CollectionAssert.AreEqual(new[] { ColumnNames.FirstName, ColumnNames.MiddleName, ColumnNames.LastName, ColumnNames.BirthYear }, readOnly);
    }

    [TestMethod]
    public void CastColumns_AreNotSortable()
    {
        var grid = this.CreateCastGrid();

        foreach (DataGridViewColumn column in grid.Columns)
        {
            Assert.AreEqual(DataGridViewColumnSortMode.NotSortable
                , column.SortMode
                , column.Name);
        }
    }

    [TestMethod]
    public void CastColumns_ButtonColumnsUseColumnText()
    {
        var grid = this.CreateCastGrid();

        foreach (var name in new[] { ColumnNames.MoveUp, ColumnNames.MoveDown, ColumnNames.RemoveRow })
        {
            var column = (DataGridViewButtonColumn)grid.Columns[name];

            Assert.AreEqual(name, column.Text);
            Assert.IsTrue(column.UseColumnTextForButtonValue, name);
        }
    }

    /// <summary>
    /// These indices are hard-coded in the cell event handlers today (see plan A2).
    /// </summary>
    [TestMethod]
    public void CastColumns_PinHardCodedIndices()
    {
        var grid = this.CreateCastGrid();

        Assert.AreEqual(1, grid.Columns[ColumnNames.MiddleName].Index);
        Assert.AreEqual(2, grid.Columns[ColumnNames.LastName].Index);
        Assert.AreEqual(4, grid.Columns[ColumnNames.Role].Index);
        Assert.AreEqual(5, grid.Columns[ColumnNames.Voice].Index);
        Assert.AreEqual(6, grid.Columns[ColumnNames.Uncredited].Index);
        Assert.AreEqual(7, grid.Columns[ColumnNames.CreditedAs].Index);
        Assert.AreEqual(8, grid.Columns[ColumnNames.Link].Index);
    }

    [TestMethod]
    public void CrewColumns_HaveExpectedOrderAndNames()
    {
        var grid = this.CreateCrewGrid();

        CollectionAssert.AreEqual(_crewColumnNames, grid.Columns.Cast<DataGridViewColumn>().Select(c => c.Name).ToArray());
    }

    [TestMethod]
    public void CrewColumns_HaveExpectedTypes()
    {
        var grid = this.CreateCrewGrid();

        var expected = new[]
        {
            typeof(DataGridViewTextBoxColumn),
            typeof(DataGridViewTextBoxColumn),
            typeof(DataGridViewTextBoxColumn),
            typeof(DataGridViewTextBoxColumn),
            typeof(DataGridViewComboBoxColumn),
            typeof(DataGridViewComboBoxColumn),
            typeof(DataGridViewTextBoxColumn),
            typeof(DataGridViewTextBoxColumn),
            typeof(DataGridViewLinkColumn),
            typeof(DataGridViewTextBoxColumn),
        };

        CollectionAssert.AreEqual(expected, grid.Columns.Cast<DataGridViewColumn>().Select(c => c.GetType()).ToArray());
    }

    [TestMethod]
    public void CrewColumns_OnlyNameAndBirthYearColumnsAreReadOnly()
    {
        var grid = this.CreateCrewGrid();

        var readOnly = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.ReadOnly).Select(c => c.Name).ToArray();

        CollectionAssert.AreEqual(new[] { ColumnNames.FirstName, ColumnNames.MiddleName, ColumnNames.LastName, ColumnNames.BirthYear }, readOnly);
    }

    [TestMethod]
    public void CrewColumns_AreNotSortable()
    {
        var grid = this.CreateCrewGrid();

        foreach (DataGridViewColumn column in grid.Columns)
        {
            Assert.AreEqual(DataGridViewColumnSortMode.NotSortable
                , column.SortMode
                , column.Name);
        }
    }

    [TestMethod]
    public void CrewColumns_CreditTypeComboHasAllCreditTypesInOrder()
    {
        var grid = this.CreateCrewGrid();

        var column = (DataGridViewComboBoxColumn)grid.Columns[ColumnNames.CreditType];

        var expected = new object[]
        {
            CreditTypes.Direction,
            CreditTypes.Writing,
            CreditTypes.Production,
            CreditTypes.Cinematography,
            CreditTypes.FilmEditing,
            CreditTypes.Music,
            CreditTypes.Sound,
            CreditTypes.Art,
            CreditTypes.Other,
        };

        CollectionAssert.AreEqual(expected, column.Items.Cast<object>().ToArray());
    }

    [TestMethod]
    public void CrewColumns_CreditSubtypeComboStartsEmpty()
    {
        var grid = this.CreateCrewGrid();

        var column = (DataGridViewComboBoxColumn)grid.Columns[ColumnNames.CreditSubtype];

        Assert.AreEqual(0, column.Items.Count);
    }

    /// <summary>
    /// These indices are hard-coded in the cell event handlers today (see plan A2).
    /// </summary>
    [TestMethod]
    public void CrewColumns_PinHardCodedIndices()
    {
        var grid = this.CreateCrewGrid();

        Assert.AreEqual(4, grid.Columns[ColumnNames.CreditType].Index);
        Assert.AreEqual(8, grid.Columns[ColumnNames.Link].Index);
    }

    [TestMethod]
    public void ColumnNames_HaveExpectedValues()
    {
        Assert.AreEqual("First Name", ColumnNames.FirstName);
        Assert.AreEqual("Middle Name", ColumnNames.MiddleName);
        Assert.AreEqual("Last Name", ColumnNames.LastName);
        Assert.AreEqual("Birth Year", ColumnNames.BirthYear);
        Assert.AreEqual("Link", ColumnNames.Link);
        Assert.AreEqual("Up", ColumnNames.MoveUp);
        Assert.AreEqual("Down", ColumnNames.MoveDown);
        Assert.AreEqual("Remove Row", ColumnNames.RemoveRow);
    }

    [TestMethod]
    public void CreateColumns_DoesNotTouchDataFillMode()
    {
        var castGrid = this.CreateCastGrid();
        var crewGrid = this.CreateCrewGrid();

        Assert.IsFalse(IsInDataFillMode(castGrid));
        Assert.IsFalse(IsInDataFillMode(crewGrid));
    }
}
