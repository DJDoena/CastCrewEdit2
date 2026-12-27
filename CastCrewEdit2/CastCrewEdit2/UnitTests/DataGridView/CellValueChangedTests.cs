using System.Linq;
using System.Windows.Forms;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.CreditTypesDataGridViewHelper;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid.CastCrewTestData;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>T4 – cell edit synchronization back into the tagged model objects.</summary>
[STATestClass]
[TestCategory(Category)]
public sealed class CellValueChangedTests : GridTestBase
{
    private System.Windows.Forms.DataGridView CreateWiredCastGrid(params CastInfo[] castList)
    {
        var grid = this.CreateFilledCastGrid(castList.ToList());

        grid.CellValueChanged += DataGridViewHelper.OnCastDataGridViewCellValueChanged;

        return grid;
    }

    private System.Windows.Forms.DataGridView CreateWiredCrewGrid(params CrewInfo[] crewList)
    {
        var grid = this.CreateFilledCrewGrid(crewList.ToList());

        grid.CellValueChanged += DataGridViewHelper.OnCrewDataGridViewCellValueChanged;

        return grid;
    }

    [TestMethod]
    public void Cast_TitleLastNameEdit_UpdatesModel()
    {
        var title = CastTitle();

        var grid = this.CreateWiredCastGrid(title);

        grid.Rows[0].Cells[ColumnNames.LastName].Value = "Renamed Movie";

        Assert.AreEqual("Renamed Movie", title.LastName);
    }

    [TestMethod]
    public void Cast_DividerMiddleAndLastNameEdit_UpdatesModel()
    {
        var divider = CastDivider(1, "1", "Pilot", "tt0000011");

        var grid = this.CreateWiredCastGrid(divider);

        grid.Rows[0].Cells[ColumnNames.MiddleName].Value = "1a";
        grid.Rows[0].Cells[ColumnNames.LastName].Value = "Pilot (Extended)";

        Assert.AreEqual("1a", divider.MiddleName);
        Assert.AreEqual("Pilot (Extended)", divider.LastName);
    }

    [TestMethod]
    public void Cast_RoleAndCreditedAsEdit_UpdatesModel()
    {
        var actor = Actor("John", "Doe", "nm0000101", "Hero");

        var grid = this.CreateWiredCastGrid(actor);

        grid.Rows[0].Cells[ColumnNames.Role].Value = "Anti-Hero";
        grid.Rows[0].Cells[ColumnNames.CreditedAs].Value = "Johnny Doe";

        Assert.AreEqual("Anti-Hero", actor.Role);
        Assert.AreEqual("Johnny Doe", actor.CreditedAs);
    }

    [TestMethod]
    [DataRow(true, "True")]
    [DataRow(false, "False")]
    public void Cast_VoiceAndUncreditedEdit_UpdatesModelAsBooleanString(bool cellValue, string expected)
    {
        var actor = Actor("John", "Doe", "nm0000101", "Hero", voice: cellValue ? "False" : "True", uncredited: cellValue ? "False" : "True");

        var grid = this.CreateWiredCastGrid(actor);

        grid.Rows[0].Cells[ColumnNames.Voice].Value = cellValue;
        grid.Rows[0].Cells[ColumnNames.Uncredited].Value = cellValue;

        Assert.AreEqual(expected, actor.Voice);
        Assert.AreEqual(expected, actor.Uncredited);
    }

    [TestMethod]
    public void Cast_EditsOfOtherColumns_AreNotSynced()
    {
        var actor = Actor("John", "Doe", "nm0000101", "Hero", birthYear: "1950", originalCredit: "orig");

        var grid = this.CreateWiredCastGrid(actor);

        var cells = grid.Rows[0].Cells;

        cells[ColumnNames.FirstName].Value = "Johnny";
        cells[ColumnNames.BirthYear].Value = "1951";
        cells[ColumnNames.Link].Value = "nm0000999";
        cells[ColumnNames.OriginalCredit].Value = "changed";

        Assert.AreEqual("John", actor.FirstName);
        Assert.AreEqual("1950", actor.BirthYear);
        Assert.AreEqual("nm0000101", actor.PersonLink);
        Assert.AreEqual("orig", actor.OriginalCredit);
    }

    /// <summary>
    /// While <c>_dataFillMode</c> is set, edits are ignored. This is the mechanism behind known bug A1.1.
    /// </summary>
    [TestMethod]
    public void Cast_EditWhileDataFillModeIsSet_IsIgnored()
    {
        var actor = Actor("John", "Doe", "nm0000101", "Hero");

        var grid = this.CreateWiredCastGrid(actor);

        DataFillMode = true;

        grid.Rows[0].Cells[ColumnNames.Role].Value = "Anti-Hero";

        Assert.AreEqual("Hero", actor.Role);
    }

    [TestMethod]
    public void Cast_FillDoesNotRaiseSyncForExistingWiredGrid()
    {
        var first = Actor("John", "Doe", "nm0000101", "Hero");

        var grid = this.CreateWiredCastGrid(first);

        var second = Actor("Jane", "Roe", "nm0000102", "Villain");

        DataGridViewHelper.FillCastRows(grid, [second], false, false);

        Assert.AreEqual("Hero", first.Role);
        Assert.AreEqual("Villain", second.Role);
        Assert.AreEqual(2, grid.Rows.Count);
    }

    [TestMethod]
    public void Crew_CreditTypeEdit_RepopulatesSubtypes_AndSelectsCustom()
    {
        var member = Crew("Moe", "Composer", "nm0000206", CreditTypes.Direction, "Director");

        var grid = this.CreateWiredCrewGrid(member);

        grid.Rows[0].Cells[ColumnNames.CreditType].Value = CreditTypes.Music;

        var subtypeCell = (DataGridViewComboBoxCell)grid.Rows[0].Cells[ColumnNames.CreditSubtype];

        CollectionAssert.AreEqual(new object[] { CreditSubtypes.Music_Composer, CreditSubtypes.Music_SongWriter, "Theme By", CreditSubtypes.Custom }, subtypeCell.Items.Cast<object>().ToArray());
        Assert.AreEqual(CreditSubtypes.Custom, subtypeCell.Value);
    }

    /// <summary>
    /// Current behavior: crew edits stay in the grid only and are not written back to <see cref="CrewInfo"/>.
    /// Plan phase B1 changes this intentionally.
    /// </summary>
    [TestMethod]
    public void Crew_Edits_AreNotSyncedToModel()
    {
        var member = Crew("Moe", "Composer", "nm0000206", CreditTypes.Direction, "Director", customRole: "", creditedAs: "");

        var grid = this.CreateWiredCrewGrid(member);

        var cells = grid.Rows[0].Cells;

        cells[ColumnNames.CreditType].Value = CreditTypes.Music;
        cells[ColumnNames.CreditSubtype].Value = CreditSubtypes.Music_Composer;
        cells[ColumnNames.CustomRole].Value = "Orchestrator";
        cells[ColumnNames.CreditedAs].Value = "M. Composer";

        Assert.AreEqual(CreditTypes.Direction, member.CreditType);
        Assert.AreEqual("Director", member.CreditSubtype);
        Assert.AreEqual(string.Empty, member.CustomRole);
        Assert.AreEqual(string.Empty, member.CreditedAs);
    }

    [TestMethod]
    public void Crew_CreditTypeEditWhileDataFillModeIsSet_DoesNotTouchSubtype()
    {
        var member = Crew("Moe", "Composer", "nm0000206", CreditTypes.Direction, "Director");

        var grid = this.CreateWiredCrewGrid(member);

        DataFillMode = true;

        grid.Rows[0].Cells[ColumnNames.CreditType].Value = CreditTypes.Music;

        var subtypeCell = (DataGridViewComboBoxCell)grid.Rows[0].Cells[ColumnNames.CreditSubtype];

        CollectionAssert.AreEqual(new object[] { "Director", CreditSubtypes.Custom }, subtypeCell.Items.Cast<object>().ToArray());
        Assert.AreEqual("Director", subtypeCell.Value);
    }
}
