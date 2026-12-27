using DoenaSoft.DVDProfiler.CastCrewEdit2.Extended;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.DVDProfilerXML.Version400;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid.CastCrewTestData;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>T5 – grid → DVD Profiler XML export (the data that ends up on the clipboard).</summary>
[STATestClass]
[TestCategory(Category)]
public sealed class ExportCharacterizationTests : GridTestBase
{
    #region Cast

    [TestMethod]
    public void Cast_MovieWithTitle()
    {
        var grid = this.CreateFilledCastGrid(MovieCast());

        var ci = this.ExportCast(grid);

        Assert.AreEqual(MovieTitle, ci.Title);
        Assert.AreEqual(grid.Rows.Count - 1, ci.CastList.Length);
        Assert.IsTrue(ci.CastList.All(e => e is CastMember));

        var jane = (CastMember)ci.CastList[1];

        Assert.AreEqual("Jane", jane.FirstName);
        Assert.AreEqual("Q.", jane.MiddleName);
        Assert.AreEqual("Roe", jane.LastName);
        Assert.AreEqual(1960, jane.BirthYear);
        Assert.AreEqual("Villain", jane.Role);
        Assert.IsTrue(jane.Voice);
        Assert.IsFalse(jane.Uncredited);
        Assert.AreEqual("Janie Roe", jane.CreditedAs);

        Assert.IsTrue(((CastMember)ci.CastList[2]).Uncredited);

        Assert.AreEqual(0, this.Messages.Count);

        Snapshot.Verify(Serialize(ci), nameof(Cast_MovieWithTitle));
    }

    [TestMethod]
    public void Cast_WithoutTitle_UsesFallbackTitle()
    {
        var castList = MovieCast().Skip(1).ToList();

        var grid = this.CreateFilledCastGrid(castList);

        var ci = this.ExportCast(grid);

        Assert.AreEqual(FallbackTitle, ci.Title);
        Assert.AreEqual(castList.Count, ci.CastList.Length);

        Snapshot.Verify(Serialize(ci), nameof(Cast_WithoutTitle_UsesFallbackTitle));
    }

    [TestMethod]
    public void Cast_TitleRowWithoutLastName_UsesFallbackTitle()
    {
        var title = CastTitle();
        title.LastName = null;

        var grid = this.CreateFilledCastGrid([title, Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero")]);

        var ci = this.ExportCast(grid);

        Assert.AreEqual(FallbackTitle, ci.Title);
        Assert.AreEqual(1, ci.CastList.Length);
    }

    [TestMethod]
    public void Cast_EmptyGrid_HasEmptyTitleAndEmptyList()
    {
        var grid = this.CreateCastGrid();

        var ci = this.ExportCast(grid);

        Assert.AreEqual(string.Empty, ci.Title);
        Assert.AreEqual(0, ci.CastList.Length);
    }

    [TestMethod]
    public void Cast_TvWithEpisodeDividers()
    {
        var grid = this.CreateFilledCastGrid(TvCast()
            , isFirstDivider: true
            , isLastDivider: true);

        var ci = this.ExportCast(grid);

        Assert.AreEqual("Test Show", ci.Title);
        Assert.AreEqual(6, ci.CastList.Length);

        var firstDivider = (Divider)ci.CastList[0];

        Assert.AreEqual("1 Pilot", firstDivider.Caption);
        Assert.AreEqual(DividerType.Episode, firstDivider.Type);

        var secondDivider = (Divider)ci.CastList[3];

        Assert.AreEqual("2 The Return", secondDivider.Caption);

        Snapshot.Verify(Serialize(ci), nameof(Cast_TvWithEpisodeDividers));
    }

    [TestMethod]
    public void Cast_DividerCaption_IsTrimmed()
    {
        var grid = this.CreateFilledCastGrid([CastDivider(1
            , "  3 "
            , "  Spaced Out  "
            , "tt0000013"), CastDivider(2
                , null
                , "No Number"
                , "tt0000014"), CastDivider(3
                    , "4"
                    , null
                    , "tt0000015")]);

        var ci = this.ExportCast(grid);

        CollectionAssert.AreEqual(new[] { "3 Spaced Out", "No Number", "4" }, ci.CastList.Cast<Divider>().Select(d => d.Caption).ToArray());
    }

    [TestMethod]
    [DataRow("1950", 1950)]
    [DataRow("", 0)]
    [DataRow("19xx", 0)]
    [DataRow(null, 0)]
    public void Cast_BirthYearVariants(string birthYear, int expected)
    {
        var grid = this.CreateFilledCastGrid([Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero"
            , birthYear: birthYear)]);

        var ci = this.ExportCast(grid);

        Assert.AreEqual(expected, ((CastMember)ci.CastList[0]).BirthYear);
    }

    /// <summary>
    /// Edits made in the grid are exported. Since Phase 2 the export reads the row models, so the edits reach it through the
    /// cell handler that every form wires up.
    /// </summary>
    [TestMethod]
    public void Cast_EditedCells_AreExported()
    {
        var grid = this.CreateFilledCastGrid(MovieCast());

        grid.CellValueChanged += CastGridAdapter.OnCellValueChanged;

        var cells = grid.Rows[1].Cells;

        cells[ColumnNames.Role].Value = "Anti-Hero";
        cells[ColumnNames.Voice].Value = true;
        cells[ColumnNames.Uncredited].Value = true;
        cells[ColumnNames.CreditedAs].Value = "Johnny Doe";

        grid.Rows[0].Cells[ColumnNames.LastName].Value = "Renamed Movie";

        var ci = this.ExportCast(grid);

        var john = (CastMember)ci.CastList[0];

        Assert.AreEqual("Renamed Movie", ci.Title);
        Assert.AreEqual("Anti-Hero", john.Role);
        Assert.IsTrue(john.Voice);
        Assert.IsTrue(john.Uncredited);
        Assert.AreEqual("Johnny Doe", john.CreditedAs);
    }

    /// <summary>
    /// MainForm moves and removes rows by clearing the grid and refilling it from the tagged <see cref="CastInfo"/> list.
    /// Edits survive because the cast cell handler writes them back to the model.
    /// </summary>
    [TestMethod]
    public void Cast_RoundTrip_EditThenMoveAndRemove_KeepsEdits()
    {
        var grid = this.CreateFilledCastGrid(MovieCast());

        grid.CellValueChanged += CastGridAdapter.OnCellValueChanged;

        grid.Rows[1].Cells[ColumnNames.Role].Value = "Anti-Hero";
        grid.Rows[2].Cells[ColumnNames.CreditedAs].Value = "J. Roe";
        grid.Rows[3].Cells[ColumnNames.Voice].Value = true;
        grid.Rows[4].Cells[ColumnNames.Uncredited].Value = true;

        var castList = grid.Rows.Cast<System.Windows.Forms.DataGridViewRow>().Select(r => (CastInfo)r.Tag).ToList();

        (castList[1], castList[2]) = (castList[2], castList[1]);

        castList.RemoveAt(5);

        grid.Rows.Clear();

        CastGridAdapter.FillRows(grid
            , castList
            , false
            , false);

        var ci = this.ExportCast(grid);

        Assert.AreEqual(4, ci.CastList.Length);

        var jane = (CastMember)ci.CastList[0];
        var john = (CastMember)ci.CastList[1];
        var max = (CastMember)ci.CastList[2];
        var erika = (CastMember)ci.CastList[3];

        Assert.AreEqual("Roe", jane.LastName);
        Assert.AreEqual("J. Roe", jane.CreditedAs);
        Assert.AreEqual("Anti-Hero", john.Role);
        Assert.IsTrue(max.Voice);
        Assert.IsTrue(erika.Uncredited);

        Snapshot.Verify(Serialize(ci), nameof(Cast_RoundTrip_EditThenMoveAndRemove_KeepsEdits));
    }

    [TestMethod]
    public void Cast_Extended_HasImdbLinksOnRootAndEntries()
    {
        var castList = TvCast();

        SeedUniqueCastPersons(castList);

        var grid = this.CreateFilledCastGrid(castList);

        var ci = CastGridAdapter.BuildExtendedInformation(grid
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage);

        Assert.AreEqual("tt0000002", ci.ImdbLink);
        Assert.AreEqual("Test Show", ci.Title);
        Assert.AreEqual("tt0000011", ((ExtendedCastDivider)ci.CastList[0]).ImdbLink);
        Assert.AreEqual("nm0000101", ((ExtendedCastMember)ci.CastList[1]).ImdbLink);
        Assert.AreEqual(0, this.Messages.Count);

        Snapshot.Verify(Serialize(ci), nameof(Cast_Extended_HasImdbLinksOnRootAndEntries));
    }

    [TestMethod]
    public void Cast_Extended_EmptyGrid_HasNoImdbLink()
    {
        var grid = this.CreateCastGrid();

        var ci = CastGridAdapter.BuildExtendedInformation(grid
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage);

        Assert.IsNull(ci.ImdbLink);
        Assert.AreEqual(0, ci.CastList.Length);
    }

    #endregion

    #region Crew

    [TestMethod]
    public void Crew_MovieWithAllCreditTypes()
    {
        var grid = this.CreateFilledCrewGrid(MovieCrew());

        var ci = this.ExportCrew(grid);

        Assert.AreEqual(MovieTitle, ci.Title);
        Assert.AreEqual(grid.Rows.Count - 1, ci.CrewList.Length);

        var producer = (CrewMember)ci.CrewList[2];

        Assert.AreEqual(CreditTypes.Production, producer.CreditType);
        Assert.AreEqual(CreditSubtypes.Custom, producer.CreditSubtype);
        Assert.AreEqual("Line Producer", producer.CustomRole);
        Assert.IsTrue(producer.CustomRoleSpecified);

        var director = (CrewMember)ci.CrewList[0];

        Assert.AreEqual(string.Empty, director.CustomRole);
        Assert.IsFalse(director.CustomRoleSpecified);
        Assert.AreEqual(1899
            , director.BirthYear
            , "the export reads the birth year from the model");

        var groupStart = (CrewDivider)ci.CrewList[9];

        Assert.AreEqual(DividerType.Group, groupStart.Type);
        Assert.AreEqual("Theme Song", groupStart.Caption);
        Assert.AreEqual(CreditTypes.Music, groupStart.CreditType);

        var groupEnd = (CrewDivider)ci.CrewList[11];

        Assert.AreEqual(DividerType.EndDiv, groupEnd.Type);
        Assert.AreEqual(CreditTypes.Music, groupEnd.CreditType);

        Snapshot.Verify(Serialize(ci), nameof(Crew_MovieWithAllCreditTypes));
    }

    [TestMethod]
    public void Crew_TvWithEpisodeDividers()
    {
        var grid = this.CreateFilledCrewGrid(TvCrew());

        var ci = this.ExportCrew(grid);

        Assert.AreEqual("Test Show", ci.Title);
        Assert.AreEqual(5, ci.CrewList.Length);

        var divider = (CrewDivider)ci.CrewList[0];

        Assert.AreEqual("1 Pilot", divider.Caption);
        Assert.AreEqual(DividerType.Episode, divider.Type);

        Snapshot.Verify(Serialize(ci), nameof(Crew_TvWithEpisodeDividers));
    }

    [TestMethod]
    public void Crew_WithoutTitle_UsesFallbackTitle()
    {
        var crewList = MovieCrew().Skip(1).ToList();

        var grid = this.CreateFilledCrewGrid(crewList);

        var ci = this.ExportCrew(grid);

        Assert.AreEqual(FallbackTitle, ci.Title);
        Assert.AreEqual(crewList.Count, ci.CrewList.Length);
    }

    [TestMethod]
    public void Crew_EditedCells_AreExported()
    {
        var grid = this.CreateFilledCrewGrid(MovieCrew());

        grid.CellValueChanged += CrewGridAdapter.OnCellValueChanged;

        var cells = grid.Rows[1].Cells;

        cells[ColumnNames.CreditType].Value = CreditTypes.Music;
        cells[ColumnNames.CustomRole].Value = "Orchestrator";
        cells[ColumnNames.CreditedAs].Value = "A. Director";

        var ci = this.ExportCrew(grid);

        var member = (CrewMember)ci.CrewList[0];

        Assert.AreEqual(CreditTypes.Music, member.CreditType);
        Assert.AreEqual(CreditSubtypes.Custom, member.CreditSubtype);
        Assert.AreEqual("Orchestrator", member.CustomRole);
        Assert.IsTrue(member.CustomRoleSpecified);
        Assert.AreEqual("A. Director", member.CreditedAs);
    }

    [TestMethod]
    public void Crew_BirthYear_IsExportedWhenNumeric()
    {
        var grid = this.CreateFilledCrewGrid([Crew("Alfred"
            , "Director"
            , "nm0000201"
            , CreditTypes.Direction
            , "Director"
            , birthYear: "1899"), Crew("Wanda"
                , "Writer"
                , "nm0000202"
                , CreditTypes.Writing
                , "Writer"
                , birthYear: "n/a")]);

        var ci = this.ExportCrew(grid);

        Assert.AreEqual(1899, ((CrewMember)ci.CrewList[0]).BirthYear);
        Assert.AreEqual(0, ((CrewMember)ci.CrewList[1]).BirthYear);
    }

    [TestMethod]
    public void Crew_Extended_HasImdbLinksOnRootAndEntries()
    {
        var crewList = TvCrew();

        SeedUniqueCrewPersons(crewList);

        var grid = this.CreateFilledCrewGrid(crewList);

        var ci = CrewGridAdapter.BuildExtendedInformation(grid
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage);

        Assert.AreEqual("tt0000002", ci.ImdbLink);
        Assert.AreEqual("tt0000011", ((ExtendedCrewDivider)ci.CrewList[0]).ImdbLink);
        Assert.AreEqual("nm0000201", ((ExtendedCrewMember)ci.CrewList[1]).ImdbLink);
        Assert.AreEqual(0, this.Messages.Count);

        Snapshot.Verify(Serialize(ci), nameof(Crew_Extended_HasImdbLinksOnRootAndEntries));
    }

    /// <summary>
    /// <see cref="CrewGridAdapter.CopyExtendedInformationToClipboard(ExtendedCrewInformation)"/> sorts before serializing.
    /// </summary>
    [TestMethod]
    public void Crew_Extended_Sorted()
    {
        var crewList = MovieCrew();

        SeedUniqueCrewPersons(crewList);

        var grid = this.CreateFilledCrewGrid(crewList);

        var ci = CrewGridAdapter.BuildExtendedInformation(grid
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage);

        var sorted = ExtendedCrewSorter.GetSortedCrew(ci);

        Assert.AreEqual(ci.CrewList.Length, sorted.CrewList.Length);

        Snapshot.Verify(Serialize(sorted), nameof(Crew_Extended_Sorted));
    }

    #endregion

    [TestMethod]
    public void Export_DoesNotChangeTaggedModels()
    {
        var castList = MovieCast();

        var snapshot = castList.Select(c => (c.Role, c.Voice, c.Uncredited, c.CreditedAs, c.BirthYear)).ToList();

        var grid = this.CreateFilledCastGrid(castList);

        _ = this.ExportCast(grid);

        CollectionAssert.AreEqual(snapshot, castList.Select(c => (c.Role, c.Voice, c.Uncredited, c.CreditedAs, c.BirthYear)).ToList());
    }
}
