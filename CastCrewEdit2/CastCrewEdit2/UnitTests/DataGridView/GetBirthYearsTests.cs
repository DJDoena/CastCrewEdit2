using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid.CastCrewTestData;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>
/// T7 – <see cref="PersonGridAdapter.GetBirthYears"/> fed only from offline sources
/// (forced fake birth years, the local person cache and the session birth year cache).
/// </summary>
[STATestClass]
[TestCategory(Category)]
public sealed class GetBirthYearsTests : GridTestBase
{
    private const string MaxLink = "nm0000103";

    private int _progress;

    private Dictionary<string, PersonInfo> _persons;

    [TestInitialize]
    public void Initialize()
    {
        _progress = 0;
        _persons = new Dictionary<string, PersonInfo>();
    }

    private void SetProgress()
        => _progress++;

    private static PersonInfo Other(string link
        , string birthYear = ""
        , bool birthYearWasRetrieved = false
        , string fakeBirthYear = null)
        => new()
        {
            FirstName = "Max",
            MiddleName = string.Empty,
            LastName = "Mustermann",
            BirthYear = birthYear,
            BirthYearWasRetrieved = birthYearWasRetrieved,
            FakeBirthYear = fakeBirthYear,
            PersonLink = link,
        };

    private static CastInfo Max(bool isAdditionalRow = false)
        => Actor("Max"
            , "Mustermann"
            , MaxLink
            , "Sidekick"
            , birthYear: string.Empty
            , birthYearWasRetrieved: false
            , isAdditionalRow: isAdditionalRow);

    private System.Windows.Forms.DataGridView MaxGrid(params CastInfo[] extraRows)
    {
        var castList = new List<CastInfo>() { CastTitle(), Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero"
            , birthYear: "1950"), Max() };

        castList.AddRange(extraRows);

        var result = this.CreateFilledCastGrid(castList);
        return result;
    }

    private void GetBirthYears(System.Windows.Forms.DataGridView grid, bool isCast = true)
        => PersonGridAdapter.GetBirthYears(grid
            , _persons
            , Program.DefaultValues
            , this.Log
            , isCast
            , this.AddMessage
            , this.SetProgress);

    private static DataGridViewCell BirthYearCell(System.Windows.Forms.DataGridView grid, int rowIndex)
        => grid.Rows[rowIndex].Cells[ColumnNames.BirthYear];

    [TestMethod]
    public void RowsWithBirthYearAndMarkerRows_AreSkipped_NoLookupNeeded()
    {
        var grid = this.CreateFilledCastGrid([CastTitle(), CastDivider(1
            , "1"
            , "Pilot"
            , "tt0000011"), Actor("John"
                , "Doe"
                , "nm0000101"
                , "Hero"
                , birthYear: "1950")]);

        this.GetBirthYears(grid);

        Assert.AreEqual("1950", BirthYearCell(grid, 2).Value);
        Assert.AreEqual(3, _progress);
        Assert.IsFalse(IsInDataFillMode(grid));
        Assert.AreEqual(0, this.Messages.Count);
    }

    [TestMethod]
    public void Crew_RowsWithBirthYearAndMarkerRows_AreSkipped()
    {
        var grid = this.CreateFilledCrewGrid([CrewTitle(), GroupStart("Theme Song", CreditTypes.Music), Crew("Alfred"
            , "Director"
            , "nm0000201"
            , CreditTypes.Direction
            , "Director"
            , birthYear: "1899"), GroupEnd(CreditTypes.Music)]);

        this.GetBirthYears(grid, isCast: false);

        Assert.AreEqual(4, _progress);
        Assert.IsFalse(IsInDataFillMode(grid));
    }

    [TestMethod]
    public void ProgressIsReportedOncePerRow_IncludingDuplicateRows()
    {
        _persons[MaxLink] = Other(MaxLink
            , "1980"
            , birthYearWasRetrieved: true);
        Program.DefaultValues.TakeBirthYearFromLocalCache = true;

        var grid = this.MaxGrid(Max(isAdditionalRow: true), Max());

        this.GetBirthYears(grid);

        Assert.AreEqual(grid.Rows.Count, _progress);
    }

    [TestMethod]
    public void ForcedFakeBirthYear_IsWrittenAsFake()
    {
        SetForcedFakeBirthYears(new Dictionary<string, ushort>() { { MaxLink, 1234 } });

        var other = Other(MaxLink);

        _persons[MaxLink] = other;

        var grid = this.MaxGrid();

        this.GetBirthYears(grid);

        var person = (PersonInfo)grid.Rows[2].Tag;

        Assert.AreEqual("1234", BirthYearCell(grid, 2).Value);
        Assert.AreEqual(Color.White, BirthYearCell(grid, 2).Style.BackColor);
        Assert.AreEqual(string.Empty, person.BirthYear);
        Assert.AreEqual("1234", person.FakeBirthYear);
        Assert.IsFalse(person.BirthYearWasRetrieved);
        Assert.AreEqual(string.Empty, other.BirthYear);
        Assert.AreEqual("1234", other.FakeBirthYear);
        Assert.AreEqual(0, this.Messages.Count);
    }

    [TestMethod]
    [DataRow("1980", null)]
    [DataRow("", "4321")]
    public void ForcedFakeBirthYear_DifferentPreviousYear_Warns(string previousBirthYear, string previousFakeBirthYear)
    {
        SetForcedFakeBirthYears(new Dictionary<string, ushort>() { { MaxLink, 1234 } });

        _persons[MaxLink] = Other(MaxLink
            , previousBirthYear
            , fakeBirthYear: previousFakeBirthYear);

        this.GetBirthYears(this.MaxGrid());

        Assert.AreEqual(1, this.Messages.Count);
        Assert.IsTrue(this.Log.Length > 0);
    }

    [TestMethod]
    public void ForcedFakeBirthYear_SamePreviousFake_DoesNotWarn()
    {
        SetForcedFakeBirthYears(new Dictionary<string, ushort>() { { MaxLink, 1234 } });

        _persons[MaxLink] = Other(MaxLink, fakeBirthYear: "1234");

        this.GetBirthYears(this.MaxGrid());

        Assert.AreEqual(0, this.Messages.Count);
    }

    [TestMethod]
    public void LocalCache_RetrievedBirthYear_IsTaken()
    {
        Program.DefaultValues.TakeBirthYearFromLocalCache = true;

        _persons[MaxLink] = Other(MaxLink
            , "1980"
            , birthYearWasRetrieved: true);

        var grid = this.MaxGrid();

        this.GetBirthYears(grid);

        var person = (PersonInfo)grid.Rows[2].Tag;

        Assert.AreEqual("1980", BirthYearCell(grid, 2).Value);
        Assert.AreEqual(Color.White, BirthYearCell(grid, 2).Style.BackColor);
        Assert.AreEqual("1980", person.BirthYear);
        Assert.IsTrue(person.BirthYearWasRetrieved);
        Assert.AreEqual(0, this.Messages.Count);
    }

    [TestMethod]
    public void LocalCache_RetrievedEmptyBirthYear_IsTakenWithoutDownload()
    {
        Program.DefaultValues.TakeBirthYearFromLocalCache = true;
        Program.DefaultValues.RetrieveBirthYearWhenLocalCacheEmpty = false;

        _persons[MaxLink] = Other(MaxLink
            , string.Empty
            , birthYearWasRetrieved: true);

        var grid = this.MaxGrid();

        this.GetBirthYears(grid);

        var person = (PersonInfo)grid.Rows[2].Tag;

        Assert.AreEqual(string.Empty, BirthYearCell(grid, 2).Value);
        Assert.AreEqual(Color.White, BirthYearCell(grid, 2).Style.BackColor);
        Assert.IsTrue(person.BirthYearWasRetrieved);
        Assert.AreEqual(0, this.Messages.Count);
    }

    [TestMethod]
    public void LocalCache_RetrievedBirthYear_ClearsExistingFakeAndWarns()
    {
        Program.DefaultValues.TakeBirthYearFromLocalCache = true;

        var other = Other(MaxLink
            , "1980"
            , birthYearWasRetrieved: true
            , fakeBirthYear: "12345");

        _persons[MaxLink] = other;

        var grid = this.MaxGrid();

        this.GetBirthYears(grid);

        Assert.AreEqual("1980", BirthYearCell(grid, 2).Value);
        Assert.IsNull(other.FakeBirthYear);
        Assert.IsNull(((PersonInfo)grid.Rows[2].Tag).FakeBirthYear);
        Assert.AreEqual(1, this.Messages.Count);
    }

    [TestMethod]
    public void LocalCache_NotRetrieved_FallsBackToSessionCache()
    {
        Program.DefaultValues.TakeBirthYearFromLocalCache = true;

        this.SeedBirthYearCache(MaxLink, "1985");

        var other = Other(MaxLink);

        _persons[MaxLink] = other;

        var grid = this.MaxGrid();

        this.GetBirthYears(grid);

        Assert.AreEqual("1985", BirthYearCell(grid, 2).Value);
        Assert.AreEqual("1985", other.BirthYear);
        Assert.IsTrue(other.BirthYearWasRetrieved);
    }

    [TestMethod]
    public void Download_TakesBirthYearFromSessionCache()
    {
        this.SeedBirthYearCache(MaxLink, "1985");

        var other = Other(MaxLink);

        _persons[MaxLink] = other;

        var grid = this.MaxGrid();

        this.GetBirthYears(grid);

        Assert.AreEqual("1985", BirthYearCell(grid, 2).Value);
        Assert.AreEqual(Color.White, BirthYearCell(grid, 2).Style.BackColor);
        Assert.AreEqual("1985", ((PersonInfo)grid.Rows[2].Tag).BirthYear);
        Assert.AreEqual("1985", other.BirthYear);
        Assert.IsTrue(other.BirthYearWasRetrieved);
        Assert.AreEqual(0, this.Messages.Count);
        Assert.IsFalse(IsInDataFillMode(grid));
    }

    [TestMethod]
    [DataRow("1980", 1)]
    [DataRow("1985", 0)]
    [DataRow("", 0)]
    public void Download_ChangedPreviousBirthYear_Warns(string previousBirthYear, int expectedMessages)
    {
        this.SeedBirthYearCache(MaxLink, "1985");

        _persons[MaxLink] = Other(MaxLink
            , previousBirthYear
            , birthYearWasRetrieved: true);

        this.GetBirthYears(this.MaxGrid());

        Assert.AreEqual(expectedMessages, this.Messages.Count);
    }

    [TestMethod]
    public void Download_EmptyResultWithPreviousBirthYear_Warns()
    {
        this.SeedBirthYearCache(MaxLink, string.Empty);

        _persons[MaxLink] = Other(MaxLink
            , "1980"
            , birthYearWasRetrieved: true);

        this.GetBirthYears(this.MaxGrid());

        Assert.AreEqual(1, this.Messages.Count);
    }

    [TestMethod]
    public void Download_FoundBirthYear_ClearsExistingFakeAndWarns()
    {
        this.SeedBirthYearCache(MaxLink, "1985");

        var other = Other(MaxLink, fakeBirthYear: "12345");

        _persons[MaxLink] = other;

        this.GetBirthYears(this.MaxGrid());

        Assert.IsNull(other.FakeBirthYear);
        Assert.AreEqual(1, this.Messages.Count);
    }

    [TestMethod]
    public void DuplicateRows_GetTheValueOfTheFirstRow_AdditionalRowKeepsItsStyle()
    {
        this.SeedBirthYearCache(MaxLink, "1985");

        _persons[MaxLink] = Other(MaxLink);

        var grid = this.MaxGrid(Max(isAdditionalRow: true), Max());

        var additionalRowBackColor = BirthYearCell(grid, 3).Style.BackColor;

        Assert.AreEqual(Color.LightGray, BirthYearCell(grid, 4).Style.BackColor);

        this.GetBirthYears(grid);

        for (var rowIndex = 2; rowIndex <= 4; rowIndex++)
        {
            Assert.AreEqual("1985"
                , BirthYearCell(grid, rowIndex).Value
                , $"row {rowIndex}");
            Assert.AreEqual("1985"
                , ((PersonInfo)grid.Rows[rowIndex].Tag).BirthYear
                , $"row {rowIndex}");
        }

        Assert.AreEqual(Color.White, BirthYearCell(grid, 2).Style.BackColor);
        Assert.AreEqual(additionalRowBackColor, BirthYearCell(grid, 3).Style.BackColor);
        Assert.AreEqual(Color.White, BirthYearCell(grid, 4).Style.BackColor);
    }

    [TestMethod]
    [DataRow(false, true)]
    [DataRow(false, false)]
    [DataRow(true, true)]
    [DataRow(true, false)]
    public void AllExecutionPaths_ProduceTheSameResult(bool withHandle, bool useBrowserWindow)
    {
        Program.DefaultValues.UseBrowserWindowForDownload = useBrowserWindow;

        this.SeedBirthYearCache(MaxLink, "1985");
        this.SeedBirthYearCache("nm0000104", "1970");

        _persons[MaxLink] = Other(MaxLink);
        _persons["nm0000104"] = Other("nm0000104");

        var grid = this.MaxGrid(Actor("Erika"
            , "Musterfrau"
            , "nm0000104"
            , "Mother"
            , birthYear: string.Empty
            , birthYearWasRetrieved: false), Max());

        if (withHandle)
        {
            _ = grid.Handle;
        }

        this.GetBirthYears(grid);

        Assert.AreEqual("1985", BirthYearCell(grid, 2).Value);
        Assert.AreEqual("1970", BirthYearCell(grid, 3).Value);
        Assert.AreEqual("1985", BirthYearCell(grid, 4).Value);
        Assert.AreEqual(Color.White, BirthYearCell(grid, 3).Style.BackColor);
        Assert.AreEqual(grid.Rows.Count, _progress);
        Assert.IsFalse(IsInDataFillMode(grid));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void MissingPerson_ThrowsKeyNotFound(bool useBrowserWindow)
    {
        Program.DefaultValues.UseBrowserWindowForDownload = useBrowserWindow;

        var grid = this.MaxGrid();

        Assert.ThrowsExactly<KeyNotFoundException>(() => this.GetBirthYears(grid));
    }
}
