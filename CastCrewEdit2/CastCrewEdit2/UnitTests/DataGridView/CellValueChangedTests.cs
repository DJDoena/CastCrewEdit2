using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;
using System.Windows.Forms;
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

        grid.CellValueChanged += CastGridAdapter.OnCellValueChanged;

        return grid;
    }

    private System.Windows.Forms.DataGridView CreateWiredCrewGrid(params CrewInfo[] crewList)
    {
        var grid = this.CreateFilledCrewGrid(crewList.ToList());

        grid.CellValueChanged += CrewGridAdapter.OnCellValueChanged;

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
        var divider = CastDivider(1
            , "1"
            , "Pilot"
            , "tt0000011");

        var grid = this.CreateWiredCastGrid(divider);

        grid.Rows[0].Cells[ColumnNames.MiddleName].Value = "1a";
        grid.Rows[0].Cells[ColumnNames.LastName].Value = "Pilot (Extended)";

        Assert.AreEqual("1a", divider.MiddleName);
        Assert.AreEqual("Pilot (Extended)", divider.LastName);
    }

    [TestMethod]
    public void Cast_RoleAndCreditedAsEdit_UpdatesModel()
    {
        var actor = Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero");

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
        var actor = Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero"
            , voice: cellValue ? "False" : "True"
            , uncredited: cellValue ? "False" : "True");

        var grid = this.CreateWiredCastGrid(actor);

        grid.Rows[0].Cells[ColumnNames.Voice].Value = cellValue;
        grid.Rows[0].Cells[ColumnNames.Uncredited].Value = cellValue;

        Assert.AreEqual(expected, actor.Voice);
        Assert.AreEqual(expected, actor.Uncredited);
    }

    [TestMethod]
    public void Cast_EditsOfOtherColumns_AreNotSynced()
    {
        var actor = Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero"
            , birthYear: "1950"
            , originalCredit: "orig");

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
    /// While the grid is in data-fill mode, edits are ignored. This is the mechanism behind known bug A1.1.
    /// </summary>
    [TestMethod]
    public void Cast_EditWhileDataFillModeIsSet_IsIgnored()
    {
        var actor = Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero");

        var grid = this.CreateWiredCastGrid(actor);

        GridFillMode.Run(grid, () => grid.Rows[0].Cells[ColumnNames.Role].Value = "Anti-Hero");

        Assert.AreEqual("Hero", actor.Role);
        Assert.IsFalse(IsInDataFillMode(grid));
    }

    [TestMethod]
    public void DataFillMode_IsPerGrid_OtherGridStillSyncs()
    {
        var suppressedActor = Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero");
        var otherActor = Actor("Jane"
            , "Roe"
            , "nm0000102"
            , "Villain");
        var crewMember = Crew("Moe"
            , "Composer"
            , "nm0000206"
            , CreditTypes.Music
            , CreditSubtypes.MusicComposer);

        var suppressedGrid = this.CreateWiredCastGrid(suppressedActor);
        var otherGrid = this.CreateWiredCastGrid(otherActor);
        var crewGrid = this.CreateWiredCrewGrid(crewMember);

        GridFillMode.Run(suppressedGrid, () =>
        {
            Assert.IsTrue(IsInDataFillMode(suppressedGrid));
            Assert.IsFalse(IsInDataFillMode(otherGrid));
            Assert.IsFalse(IsInDataFillMode(crewGrid));

            suppressedGrid.Rows[0].Cells[ColumnNames.Role].Value = "Anti-Hero";
            otherGrid.Rows[0].Cells[ColumnNames.Role].Value = "Anti-Villain";
            crewGrid.Rows[0].Cells[ColumnNames.CustomRole].Value = "Orchestrator";
        });

        Assert.AreEqual("Hero", suppressedActor.Role);
        Assert.AreEqual("Anti-Villain", otherActor.Role);
        Assert.AreEqual("Orchestrator", crewMember.CustomRole);
    }

    [TestMethod]
    public void DataFillMode_IsNestable_AndResetAfterException()
    {
        var grid = this.CreateCastGrid();

        GridFillMode.Run(grid, () =>
        {
            GridFillMode.Run(grid, () => Assert.IsTrue(IsInDataFillMode(grid)));

            Assert.IsTrue(IsInDataFillMode(grid));
        });

        Assert.IsFalse(IsInDataFillMode(grid));

        Assert.ThrowsExactly<System.InvalidOperationException>(() => GridFillMode.Run(grid, () => throw new System.InvalidOperationException()));

        Assert.IsFalse(IsInDataFillMode(grid));
    }

    /// <summary>
    /// A cleared text cell holds <see cref="System.DBNull"/>. The model receives "" like the export does, instead of the former <see cref="System.InvalidCastException"/>.
    /// </summary>
    [TestMethod]
    public void Cast_ClearedCell_SyncsAsEmptyString()
    {
        var actor = Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero"
            , creditedAs: "Johnny");

        var grid = this.CreateWiredCastGrid(actor);

        grid.Rows[0].Cells[ColumnNames.Role].Value = System.DBNull.Value;
        grid.Rows[0].Cells[ColumnNames.CreditedAs].Value = null;

        Assert.AreEqual(string.Empty, actor.Role);
        Assert.IsNull(actor.CreditedAs);
    }

    [TestMethod]
    public void Cast_FillDoesNotRaiseSyncForExistingWiredGrid()
    {
        var first = Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero");

        var grid = this.CreateWiredCastGrid(first);

        var second = Actor("Jane"
            , "Roe"
            , "nm0000102"
            , "Villain");

        CastGridAdapter.FillRows(grid
            , [second]
            , false
            , false);

        Assert.AreEqual("Hero", first.Role);
        Assert.AreEqual("Villain", second.Role);
        Assert.AreEqual(2, grid.Rows.Count);
    }

    [TestMethod]
    public void Crew_CreditTypeEdit_RepopulatesSubtypes_AndSelectsCustom()
    {
        var member = Crew("Moe"
            , "Composer"
            , "nm0000206"
            , CreditTypes.Direction
            , "Director");

        var grid = this.CreateWiredCrewGrid(member);

        grid.Rows[0].Cells[ColumnNames.CreditType].Value = CreditTypes.Music;

        var subtypeCell = (DataGridViewComboBoxCell)grid.Rows[0].Cells[ColumnNames.CreditSubtype];

        CollectionAssert.AreEqual(new object[] { CreditSubtypes.MusicComposer, CreditSubtypes.MusicSongWriter, "Theme By", CreditSubtypes.Custom }, subtypeCell.Items.Cast<object>().ToArray());
        Assert.AreEqual(CreditSubtypes.Custom, subtypeCell.Value);
    }

    /// <summary>
    /// Plan phase B1: crew edits are written back to <see cref="CrewInfo"/> (formerly they stayed in the grid only).
    /// </summary>
    [TestMethod]
    public void Crew_Edits_AreSyncedToModel()
    {
        var member = Crew("Moe"
            , "Composer"
            , "nm0000206"
            , CreditTypes.Direction
            , "Director"
            , customRole: ""
            , creditedAs: "");

        var grid = this.CreateWiredCrewGrid(member);

        var cells = grid.Rows[0].Cells;

        cells[ColumnNames.CreditType].Value = CreditTypes.Music;
        cells[ColumnNames.CreditSubtype].Value = CreditSubtypes.MusicComposer;
        cells[ColumnNames.CustomRole].Value = "Orchestrator";
        cells[ColumnNames.CreditedAs].Value = "M. Composer";

        Assert.AreEqual(CreditTypes.Music, member.CreditType);
        Assert.AreEqual(CreditSubtypes.MusicComposer, member.CreditSubtype);
        Assert.AreEqual("Orchestrator", member.CustomRole);
        Assert.AreEqual("M. Composer", member.CreditedAs);
    }

    [TestMethod]
    public void Crew_CreditTypeEdit_SyncsCustomSubtypeToModel()
    {
        var member = Crew("Moe"
            , "Composer"
            , "nm0000206"
            , CreditTypes.Direction
            , "Director");

        var grid = this.CreateWiredCrewGrid(member);

        grid.Rows[0].Cells[ColumnNames.CreditType].Value = CreditTypes.Music;

        Assert.AreEqual(CreditTypes.Music, member.CreditType);
        Assert.AreEqual(CreditSubtypes.Custom, member.CreditSubtype);
    }

    [TestMethod]
    public void Crew_MarkerRowCaptionEdits_AreSyncedToModel()
    {
        var title = CrewTitle();
        var divider = CrewDivider("1"
            , "Pilot"
            , "tt0000011");
        var groupStart = GroupStart("Theme Song", CreditTypes.Music);

        var grid = this.CreateWiredCrewGrid(title
            , divider
            , groupStart);

        grid.Rows[0].Cells[ColumnNames.LastName].Value = "Renamed Movie";
        grid.Rows[1].Cells[ColumnNames.MiddleName].Value = "1a";
        grid.Rows[1].Cells[ColumnNames.LastName].Value = "Pilot (Extended)";
        grid.Rows[2].Cells[ColumnNames.MiddleName].Value = "End Theme";

        Assert.AreEqual("Renamed Movie", title.LastName);
        Assert.AreEqual("1a", divider.MiddleName);
        Assert.AreEqual("Pilot (Extended)", divider.LastName);
        Assert.AreEqual("End Theme", groupStart.MiddleName);
    }

    [TestMethod]
    public void Crew_EditsOfOtherColumns_AreNotSynced()
    {
        var member = Crew("Moe"
            , "Composer"
            , "nm0000206"
            , CreditTypes.Music
            , CreditSubtypes.MusicComposer
            , birthYear: "1950"
            , originalCredit: "orig");

        var grid = this.CreateWiredCrewGrid(member);

        var cells = grid.Rows[0].Cells;

        cells[ColumnNames.FirstName].Value = "Larry";
        cells[ColumnNames.BirthYear].Value = "1951";
        cells[ColumnNames.Link].Value = "nm0000999";
        cells[ColumnNames.OriginalCredit].Value = "changed";

        Assert.AreEqual("Moe", member.FirstName);
        Assert.AreEqual("1950", member.BirthYear);
        Assert.AreEqual("nm0000206", member.PersonLink);
        Assert.AreEqual("orig", member.OriginalCredit);
    }

    [TestMethod]
    public void Crew_ClearedCell_SyncsAsEmptyString()
    {
        var member = Crew("Moe"
            , "Composer"
            , "nm0000206"
            , CreditTypes.Music
            , CreditSubtypes.MusicComposer
            , customRole: "Orchestrator"
            , creditedAs: "M. Composer");

        var grid = this.CreateWiredCrewGrid(member);

        grid.Rows[0].Cells[ColumnNames.CustomRole].Value = System.DBNull.Value;
        grid.Rows[0].Cells[ColumnNames.CreditedAs].Value = null;

        Assert.AreEqual(string.Empty, member.CustomRole);
        Assert.IsNull(member.CreditedAs);
    }

    [TestMethod]
    public void Crew_FillDoesNotRaiseSyncForExistingWiredGrid()
    {
        var first = Crew("Moe"
            , "Composer"
            , "nm0000206"
            , CreditTypes.Music
            , CreditSubtypes.MusicComposer);

        var grid = this.CreateWiredCrewGrid(first);

        var second = Crew("Alfred"
            , "Director"
            , "nm0000201"
            , CreditTypes.Direction
            , "Director");

        CrewGridAdapter.FillRows(grid, [second]);

        Assert.AreEqual(CreditSubtypes.MusicComposer, first.CreditSubtype);
        Assert.AreEqual("Director", second.CreditSubtype);
        Assert.AreEqual(2, grid.Rows.Count);
    }

    [TestMethod]
    public void Crew_CreditTypeEditWhileDataFillModeIsSet_DoesNotTouchSubtype()
    {
        var member = Crew("Moe"
            , "Composer"
            , "nm0000206"
            , CreditTypes.Direction
            , "Director");

        var grid = this.CreateWiredCrewGrid(member);

        GridFillMode.Run(grid, () => grid.Rows[0].Cells[ColumnNames.CreditType].Value = CreditTypes.Music);

        var subtypeCell = (DataGridViewComboBoxCell)grid.Rows[0].Cells[ColumnNames.CreditSubtype];

        CollectionAssert.AreEqual(new object[] { "Director", CreditSubtypes.Custom }, subtypeCell.Items.Cast<object>().ToArray());
        Assert.AreEqual("Director", subtypeCell.Value);
        Assert.AreEqual(CreditTypes.Direction, member.CreditType);
    }
}
