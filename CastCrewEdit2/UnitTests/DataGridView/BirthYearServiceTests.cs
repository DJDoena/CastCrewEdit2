using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid.CastCrewTestData;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>
/// Grid-free tests of <see cref="BirthYearService"/> and <see cref="HeadshotService"/> (offline sources only).
/// </summary>
[STATestClass]
[TestCategory(Category)]
public sealed class BirthYearServiceTests : GridTestBase
{
    private const string MaxLink = "nm0000103";

    private const string ErikaLink = "nm0000104";

    private int _progress;

    private Dictionary<string, PersonInfo> _persons;

    private List<(int RowIndex, string BirthYear, int ThreadId)> _determined;

    private List<(int RowIndex, int FirstRowIndex)> _adapted;

    [TestInitialize]
    public void Initialize()
    {
        _progress = 0;
        _persons = new Dictionary<string, PersonInfo>();
        _determined = new List<(int, string, int)>();
        _adapted = new List<(int, int)>();
    }

    private static PersonInfo Other(string link, string birthYear = "")
        => new()
        {
            FirstName = "Max",
            MiddleName = string.Empty,
            LastName = "Mustermann",
            BirthYear = birthYear,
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

    private static CastInfo Erika()
        => Actor("Erika"
            , "Musterfrau"
            , ErikaLink
            , "Mother"
            , birthYear: string.Empty
            , birthYearWasRetrieved: false);

    private void GetBirthYears(IReadOnlyList<PersonInfo> rows, bool isCast = true)
        => BirthYearService.GetBirthYears(rows
            , _persons
            , AppState.DefaultValues
            , this.Log
            , isCast
            , this.AddMessage
            , () => _progress++
            , (rowIndex, birthYear) => _determined.Add((rowIndex, birthYear, Thread.CurrentThread.ManagedThreadId))
            , (rowIndex, firstRowIndex) => _adapted.Add((rowIndex, firstRowIndex)));

    [TestMethod]
    public void GroupByPersonLink_KeepsOrderOfFirstAppearance()
    {
        var rows = new List<PersonInfo>() { CastTitle(), Max(), Erika(), Max(isAdditionalRow: true), Max() };

        var groups = BirthYearService.GroupByPersonLink(rows);

        CollectionAssert.AreEqual(new[] { MovieLink, MaxLink, ErikaLink }, groups.Keys.ToArray());
        CollectionAssert.AreEqual(new[] { 1, 3, 4 }, groups[MaxLink]);
        CollectionAssert.AreEqual(new[] { 2 }, groups[ErikaLink]);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void GetBirthYears_ReportsLookedUpRowsAndDuplicatesOnTheCallingThread(bool useBrowserWindow)
    {
        AppState.DefaultValues.UseBrowserWindowForDownload = useBrowserWindow;

        this.SeedBirthYearCache(MaxLink, "1985");
        this.SeedBirthYearCache(ErikaLink, "1970");

        _persons[MaxLink] = Other(MaxLink);
        _persons[ErikaLink] = Other(ErikaLink);

        var rows = new List<PersonInfo>() { CastTitle(), Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero"
            , birthYear: "1950"), Max(), Erika(), Max(isAdditionalRow: true) };

        this.GetBirthYears(rows);

        var threadId = Thread.CurrentThread.ManagedThreadId;

        CollectionAssert.AreEqual(new[] { (2, "1985", threadId), (3, "1970", threadId) }, _determined.OrderBy(entry => entry.RowIndex).ToArray());
        CollectionAssert.AreEqual(new[] { (4, 2) }, _adapted);
        Assert.AreEqual("1985", rows[4].BirthYear);
        Assert.AreEqual(rows[2].BirthYearWasRetrieved, rows[4].BirthYearWasRetrieved);
        Assert.AreEqual(rows.Count, _progress);
    }

    [TestMethod]
    public void GetBirthYears_ForcedFakeBirthYear_ReportsTheFakeYear()
    {
        SetForcedFakeBirthYears(new Dictionary<string, ushort>() { { MaxLink, 1234 } });

        _persons[MaxLink] = Other(MaxLink);

        var rows = new List<PersonInfo>() { Max() };

        this.GetBirthYears(rows);

        Assert.AreEqual((0, "1234"), (_determined.Single().RowIndex, _determined.Single().BirthYear));
        Assert.AreEqual(string.Empty, rows[0].BirthYear);
        Assert.AreEqual("1234", rows[0].FakeBirthYear);
    }

    [TestMethod]
    public void GetBirthYears_DuplicatesOfARowWithoutLink_AreNotAdaptedButCounted()
    {
        var rows = new List<PersonInfo>() { CastDivider(1
            , "1"
            , "Pilot"
            , string.Empty), CastDivider(2
                , "2"
                , "Second"
                , string.Empty) };

        this.GetBirthYears(rows);

        Assert.AreEqual(0, _determined.Count);
        Assert.AreEqual(0, _adapted.Count);
        Assert.AreEqual(2, _progress);
    }

    [TestMethod]
    public void GetBirthYear_SkipsMarkerRowsAndKnownBirthYears()
    {
        Assert.IsNull(BirthYearService.GetBirthYear(_persons
            , AppState.DefaultValues
            , this.Log
            , true
            , this.AddMessage
            , CastTitle()));
        Assert.IsNull(BirthYearService.GetBirthYear(_persons
            , AppState.DefaultValues
            , this.Log
            , true
            , this.AddMessage
            , Actor("John"
                , "Doe"
                , "nm0000101"
                , "Hero"
                , birthYear: "1950")));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void GetHeadshots_EachLinkOnce_ProgressPerRow(bool useBrowserWindow)
    {
        var rows = new List<PersonInfo>() { CastTitle(), Max(), Erika(), Max(isAdditionalRow: true), Max() };

        var processed = new List<string>();

        HeadshotService.GetHeadshots(rows
            , useBrowserWindow
            , person =>
            {
                lock (processed)
                {
                    processed.Add(person.PersonLink);
                }
            }
            , () => _progress++);

        CollectionAssert.AreEquivalent(new[] { MovieLink, MaxLink, ErikaLink }, processed);
        Assert.AreEqual(rows.Count, _progress);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void GetHeadshots_Exception_IsUnwrapped(bool useBrowserWindow)
    {
        Assert.ThrowsExactly<KeyNotFoundException>(() => HeadshotService.GetHeadshots(new List<PersonInfo>() { Max() }
            , useBrowserWindow
            , _ => throw new KeyNotFoundException()
            , () => _progress++));
    }
}
