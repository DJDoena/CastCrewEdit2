using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid.CastCrewTestData;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>T3 – <see cref="CrewGridAdapter.FillCrewRows"/>.</summary>
[STATestClass]
[TestCategory(Category)]
public sealed class FillCrewRowsTests : GridTestBase
{
    [TestMethod]
    public void Fill_AddsOneRowPerEntry_AndTagsTheSameInstance()
    {
        var crewList = MovieCrew();

        var grid = this.CreateFilledCrewGrid(crewList);

        Assert.AreEqual(crewList.Count, grid.Rows.Count);

        for (var rowIndex = 0; rowIndex < crewList.Count; rowIndex++)
        {
            Assert.AreSame(crewList[rowIndex]
                , grid.Rows[rowIndex].Tag
                , $"row {rowIndex}");
        }

        Assert.IsFalse(IsInDataFillMode(grid));
    }

    [TestMethod]
    public void Fill_MapsEveryCellValue()
    {
        var member = Crew("Wanda"
            , "Writer"
            , "nm0000202"
            , CreditTypes.Writing
            , "Screenwriter"
            , customRole: "Dialogue"
            , creditedAs: "W. Writer"
            , birthYear: "1940"
            , middleName: "W."
            , originalCredit: "Wanda Writer ... screenplay");

        var grid = this.CreateFilledCrewGrid([member]);

        var cells = grid.Rows[0].Cells;

        Assert.AreEqual("Wanda", cells[ColumnNames.FirstName].Value);
        Assert.AreEqual("W.", cells[ColumnNames.MiddleName].Value);
        Assert.AreEqual("Writer", cells[ColumnNames.LastName].Value);
        Assert.AreEqual(CreditTypes.Writing, cells[ColumnNames.CreditType].Value);
        Assert.AreEqual("Screenwriter", cells[ColumnNames.CreditSubtype].Value);
        Assert.AreEqual("Dialogue", cells[ColumnNames.CustomRole].Value);
        Assert.AreEqual("W. Writer", cells[ColumnNames.CreditedAs].Value);
        Assert.AreEqual("nm0000202", cells[ColumnNames.Link].Value);
        Assert.AreEqual("Wanda Writer ... screenplay", cells[ColumnNames.OriginalCredit].Value);
    }

    /// <summary>
    /// Since Phase 2 the crew fill writes the birth year like the cast fill (before, only the birth year download did).
    /// </summary>
    [TestMethod]
    public void Fill_WritesBirthYearCell()
    {
        var grid = this.CreateFilledCrewGrid([Crew("Alfred"
            , "Director"
            , "nm0000201"
            , CreditTypes.Direction
            , "Director"
            , birthYear: "1899")]);

        Assert.AreEqual("1899", grid.Rows[0].Cells[ColumnNames.BirthYear].Value);
    }

    /// <remarks>
    /// Characterizes current behaviour: <c>cell.ReadOnly = false</c> on an already read-only row is a no-op in WinForms,
    /// so the cells intended to be editable are read-only too.
    /// </remarks>
    [TestMethod]
    public void TitleRow_IsLightCyan_EntirelyReadOnly()
    {
        var grid = this.CreateFilledCrewGrid(MovieCrew());

        var row = grid.Rows[0];

        Assert.AreEqual(Color.LightCyan, row.DefaultCellStyle.BackColor);

        foreach (var name in new[] { ColumnNames.FirstName, ColumnNames.MiddleName, ColumnNames.LastName, ColumnNames.CreditType, ColumnNames.CreditSubtype, ColumnNames.CustomRole, ColumnNames.CreditedAs })
        {
            Assert.IsTrue(row.Cells[name].ReadOnly, name);
        }
    }

    [TestMethod]
    public void DividerRow_IsLightBlue_EntirelyReadOnly()
    {
        var grid = this.CreateFilledCrewGrid(TvCrew());

        var row = grid.Rows[1];

        Assert.AreEqual(Color.LightBlue, row.DefaultCellStyle.BackColor);

        foreach (var name in new[] { ColumnNames.FirstName, ColumnNames.MiddleName, ColumnNames.LastName, ColumnNames.CreditType, ColumnNames.CreditSubtype, ColumnNames.CustomRole, ColumnNames.CreditedAs })
        {
            Assert.IsTrue(row.Cells[name].ReadOnly, name);
        }
    }

    [TestMethod]
    public void GroupDividerStartRow_IsLightSteelBlue_EntirelyReadOnly()
    {
        var grid = this.CreateFilledCrewGrid(MovieCrew());

        var row = grid.Rows[10];

        Assert.AreEqual(FirstNames.GroupDividerStart, row.Cells[ColumnNames.FirstName].Value);
        Assert.AreEqual(Color.LightSteelBlue, row.DefaultCellStyle.BackColor);

        foreach (var name in new[] { ColumnNames.FirstName, ColumnNames.MiddleName, ColumnNames.LastName, ColumnNames.CreditType, ColumnNames.CreditSubtype, ColumnNames.CustomRole, ColumnNames.CreditedAs })
        {
            Assert.IsTrue(row.Cells[name].ReadOnly, name);
        }
    }

    [TestMethod]
    public void GroupDividerEndRow_IsLightSteelBlue_AndReadOnly()
    {
        var grid = this.CreateFilledCrewGrid(MovieCrew());

        var row = grid.Rows[12];

        Assert.AreEqual(FirstNames.GroupDividerEnd, row.Cells[ColumnNames.FirstName].Value);
        Assert.AreEqual(Color.LightSteelBlue, row.DefaultCellStyle.BackColor);

        foreach (DataGridViewCell cell in row.Cells)
        {
            Assert.IsTrue(cell.ReadOnly, grid.Columns[cell.ColumnIndex].Name);
        }
    }

    [TestMethod]
    public void NormalRow_IsWhite_NamesReadOnly_BirthYearAlwaysLightGray()
    {
        var crewList = MovieCrew();

        var grid = this.CreateFilledCrewGrid(crewList);

        var row = grid.Rows[1];

        Assert.AreEqual(Color.White, row.DefaultCellStyle.BackColor);
        Assert.AreEqual(Color.LightGray, row.Cells[ColumnNames.BirthYear].Style.BackColor);

        foreach (var name in new[] { ColumnNames.FirstName, ColumnNames.MiddleName, ColumnNames.LastName, ColumnNames.BirthYear })
        {
            Assert.IsTrue(row.Cells[name].ReadOnly, name);
        }

        foreach (var name in new[] { ColumnNames.CreditType, ColumnNames.CreditSubtype, ColumnNames.CustomRole, ColumnNames.CreditedAs })
        {
            Assert.IsFalse(row.Cells[name].ReadOnly, name);
        }
    }

    [TestMethod]
    public void CreditSubtypeItems_ArePopulatedForTheRowsCreditType()
    {
        var grid = this.CreateFilledCrewGrid(MovieCrew());

        var writingRow = grid.Rows[2];

        var subtypeCell = (DataGridViewComboBoxCell)writingRow.Cells[ColumnNames.CreditSubtype];

        var expected = new object[] { "Original Material By", "Screenwriter", "Writer", "Original Characters By", "Created By", "Story By", "Developed By", CreditSubtypes.Custom };

        CollectionAssert.AreEqual(expected, subtypeCell.Items.Cast<object>().ToArray());
        Assert.AreEqual("Screenwriter", subtypeCell.Value);
    }

    [TestMethod]
    public void CreditSubtypeItems_OtherOnlyHasCustom()
    {
        var grid = this.CreateFilledCrewGrid(MovieCrew());

        var subtypeCell = (DataGridViewComboBoxCell)grid.Rows[9].Cells[ColumnNames.CreditSubtype];

        CollectionAssert.AreEqual(new object[] { CreditSubtypes.Custom }, subtypeCell.Items.Cast<object>().ToArray());
        Assert.AreEqual(CreditSubtypes.Custom, subtypeCell.Value);
    }

    [TestMethod]
    public void CreditSubtypeItems_StayEmptyWithoutCreditType()
    {
        var grid = this.CreateFilledCrewGrid(MovieCrew());

        var subtypeCell = (DataGridViewComboBoxCell)grid.Rows[0].Cells[ColumnNames.CreditSubtype];

        Assert.AreEqual(0, subtypeCell.Items.Count);
        Assert.IsNull(subtypeCell.Value);
    }

    [TestMethod]
    public void CreditSubtypeItems_GroupDividerHasMusicItems()
    {
        var grid = this.CreateFilledCrewGrid(MovieCrew());

        var subtypeCell = (DataGridViewComboBoxCell)grid.Rows[10].Cells[ColumnNames.CreditSubtype];

        var expected = new object[] { CreditSubtypes.MusicComposer, CreditSubtypes.MusicSongWriter, "Theme By", CreditSubtypes.Custom };

        CollectionAssert.AreEqual(expected, subtypeCell.Items.Cast<object>().ToArray());
    }
}
