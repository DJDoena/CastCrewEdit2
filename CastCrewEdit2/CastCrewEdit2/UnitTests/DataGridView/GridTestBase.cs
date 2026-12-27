using DoenaSoft.DVDProfiler.CastCrewEdit2.Extended;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Export;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;
using DoenaSoft.DVDProfiler.DVDProfilerXML.Version400;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>
/// Base class for the offline DataGridView characterization tests.
/// Isolates all static state the grid helpers depend on and restores it afterwards.
/// </summary>
public abstract class GridTestBase
{
    internal const string Category = "DataGridView";

    private const BindingFlags StaticNonPublic = BindingFlags.Static | BindingFlags.NonPublic;

    private readonly List<DataGridView> _grids;

    private readonly List<PersonInfo> _seededBirthYearCacheKeys;

    private DefaultValues _originalDefaultValues;

    private Dictionary<string, PersonInfo> _originalCastCache;

    private Dictionary<string, PersonInfo> _originalCrewCache;

    private Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> _originalPossibleCastDuplicateCache;

    private Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> _originalPossibleCrewDuplicateCache;

    private Dictionary<string, ushort> _originalForcedFakeBirthYears;

    protected GridTestBase()
    {
        _grids = new List<DataGridView>();

        _seededBirthYearCacheKeys = new List<PersonInfo>();
    }

    protected List<MessageEntry> Messages { get; private set; }

    protected Log Log { get; private set; }

    [TestInitialize]
    public void GridTestInitialize()
    {
        Program.Settings ??= new Settings();

        _originalDefaultValues = Program.Settings.DefaultValues;
        Program.Settings.DefaultValues = new DefaultValues();

        _originalCastCache = Program.CastCache;
        _originalCrewCache = Program.CrewCache;
        _originalPossibleCastDuplicateCache = Program.PossibleCastDuplicateCache;
        _originalPossibleCrewDuplicateCache = Program.PossibleCrewDuplicateCache;

        Program.CastCache = new Dictionary<string, PersonInfo>();
        Program.CrewCache = new Dictionary<string, PersonInfo>();
        Program.PossibleCastDuplicateCache = new Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>>();
        Program.PossibleCrewDuplicateCache = new Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>>();

        ConfirmedCastDuplicates.Clear();
        ConfirmedCrewDuplicates.Clear();

        _originalForcedFakeBirthYears = BirthYearParser.ForcedFakeBirthYears;
        SetForcedFakeBirthYears(new Dictionary<string, ushort>());

        this.Messages = new List<MessageEntry>();
        this.Log = new Log();
    }

    [TestCleanup]
    public void GridTestCleanup()
    {
        foreach (var grid in _grids)
        {
            grid.Dispose();
        }

        _grids.Clear();

        foreach (var key in _seededBirthYearCacheKeys)
        {
            BirthYearParser.BirthYearCache.Remove(key);
        }

        _seededBirthYearCacheKeys.Clear();

        SetForcedFakeBirthYears(_originalForcedFakeBirthYears);

        ConfirmedCastDuplicates.Clear();
        ConfirmedCrewDuplicates.Clear();

        Program.CastCache = _originalCastCache;
        Program.CrewCache = _originalCrewCache;
        Program.PossibleCastDuplicateCache = _originalPossibleCastDuplicateCache;
        Program.PossibleCrewDuplicateCache = _originalPossibleCrewDuplicateCache;

        Program.Settings.DefaultValues = _originalDefaultValues;
    }

    internal static bool IsInDataFillMode(System.Windows.Forms.DataGridView grid)
        => GridFillMode.IsActive(grid);

    internal static Dictionary<PersonInfoWithoutBirthYear, bool> ConfirmedCastDuplicates
        => DuplicateChecker.Cast.ConfirmedPossibleDuplicates;

    internal static Dictionary<PersonInfoWithoutBirthYear, bool> ConfirmedCrewDuplicates
        => DuplicateChecker.Crew.ConfirmedPossibleDuplicates;

    internal static void SetForcedFakeBirthYears(Dictionary<string, ushort> value)
        => typeof(BirthYearParser).GetProperty(nameof(BirthYearParser.ForcedFakeBirthYears), StaticNonPublic).SetValue(null, value);

    protected void AddMessage(MessageEntry message)
    {
        lock (this.Messages)
        {
            this.Messages.Add(message);
        }
    }

    protected System.Windows.Forms.DataGridView CreateCastGrid()
    {
        var grid = this.CreateGrid();

        CastGridAdapter.CreateColumns(grid);

        return grid;
    }

    protected System.Windows.Forms.DataGridView CreateCrewGrid()
    {
        var grid = this.CreateGrid();

        CrewGridAdapter.CreateColumns(grid);

        return grid;
    }

    protected System.Windows.Forms.DataGridView CreateFilledCastGrid(List<CastInfo> castList
        , bool isFirstDivider = false
        , bool isLastDivider = false)
    {
        var grid = this.CreateCastGrid();

        CastGridAdapter.FillRows(grid
            , castList
            , isFirstDivider
            , isLastDivider);

        return grid;
    }

    protected System.Windows.Forms.DataGridView CreateFilledCrewGrid(List<CrewInfo> crewList)
    {
        var grid = this.CreateCrewGrid();

        CrewGridAdapter.FillRows(grid, crewList);

        return grid;
    }

    private System.Windows.Forms.DataGridView CreateGrid()
    {
        var grid = new System.Windows.Forms.DataGridView()
        {
            AllowUserToAddRows = false,
        };

        _grids.Add(grid);

        return grid;
    }

    /// <summary>
    /// Registers every real person of the list as a unique (non-duplicate) entry in the Program caches,
    /// so that <c>embedded: false</c> exports can run the duplicate check without message boxes.
    /// </summary>
    protected static void SeedUniqueCastPersons(IEnumerable<CastInfo> castList)
        => SeedUniquePersons(castList
            , Program.CastCache
            , Program.PossibleCastDuplicateCache);

    protected static void SeedUniqueCrewPersons(IEnumerable<CrewInfo> crewList)
        => SeedUniquePersons(crewList
            , Program.CrewCache
            , Program.PossibleCrewDuplicateCache);

    private static void SeedUniquePersons(IEnumerable<PersonInfo> persons
        , Dictionary<string, PersonInfo> cache
        , Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> possibleDuplicates)
    {
        foreach (var person in persons)
        {
            if (CastCrewTestData.IsMarkerRow(person) || cache.ContainsKey(person.PersonLink))
            {
                continue;
            }

            SeedSameNamePersons(cache
                , possibleDuplicates
                , new PersonInfo(person));
        }
    }

    /// <summary>
    /// Registers persons sharing the same name as possible duplicates of each other.
    /// The cache entry and the duplicate list entry are separate instances, like after loading the cache from disk.
    /// </summary>
    protected static void SeedSameNamePersons(Dictionary<string, PersonInfo> cache
        , Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> possibleDuplicates
        , params PersonInfo[] sameNamePersons)
    {
        var key = new PersonInfoWithoutBirthYear(sameNamePersons[0]);

        if (!possibleDuplicates.TryGetValue(key, out var list))
        {
            list = new List<PersonInfo>();

            possibleDuplicates.Add(key, list);
        }

        foreach (var person in sameNamePersons)
        {
            cache[person.PersonLink] = person;

            list.Add(new PersonInfo(person));
        }
    }

    protected void SeedBirthYearCache(string personLink, string birthYear)
    {
        var key = new PersonInfo() { PersonLink = personLink };

        BirthYearParser.BirthYearCache[key] = birthYear;

        _seededBirthYearCacheKeys.Add(key);
    }

    protected static string Serialize(CastInformation castInformation)
        => new ExtendedSerializer<CastInformation>(Type.EmptyTypes, CastInformation.DefaultEncoding).ToString(castInformation);

    protected static string Serialize(CrewInformation crewInformation)
        => new ExtendedSerializer<CrewInformation>(Type.EmptyTypes, CrewInformation.DefaultEncoding).ToString(crewInformation);

    protected static string Serialize(ExtendedCastInformation castInformation)
        => new ExtendedSerializer<ExtendedCastInformation>(new[] { typeof(ExtendedCastMember), typeof(ExtendedCastDivider) }, CastInformation.DefaultEncoding).ToString(castInformation);

    protected static string Serialize(ExtendedCrewInformation crewInformation)
        => new ExtendedSerializer<ExtendedCrewInformation>(new[] { typeof(ExtendedCrewMember), typeof(ExtendedCrewDivider) }, CrewInformation.DefaultEncoding).ToString(crewInformation);

    /// <summary>
    /// Exports the grid like <see cref="CastGridAdapter.CopyToClipboard"/> does (row models in grid order → builder), without the clipboard.
    /// </summary>
    protected CastInformation ExportCast(System.Windows.Forms.DataGridView grid
        , string fallbackTitle = CastCrewTestData.FallbackTitle
        , bool embedded = true
        , bool useFakeBirthYears = false
        , bool disableDuplicatesMessageBox = false)
        => CastCrewExportBuilder.BuildCast(CastGridAdapter.GetRows(grid)
            , fallbackTitle
            , this.Log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , this.AddMessage
            , embedded);

    protected CrewInformation ExportCrew(System.Windows.Forms.DataGridView grid
        , string fallbackTitle = CastCrewTestData.FallbackTitle
        , bool embedded = true
        , bool useFakeBirthYears = false
        , bool disableDuplicatesMessageBox = false)
        => CastCrewExportBuilder.BuildCrew(CrewGridAdapter.GetRows(grid)
            , fallbackTitle
            , this.Log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , this.AddMessage
            , embedded);

    private protected static DataGridViewDisableButtonCell ButtonCell(DataGridViewRow row, string columnName)
        => (DataGridViewDisableButtonCell)row.Cells[columnName];
}
