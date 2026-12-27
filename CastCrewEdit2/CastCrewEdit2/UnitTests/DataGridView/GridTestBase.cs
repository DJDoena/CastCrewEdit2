using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Extended;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using DoenaSoft.DVDProfiler.DVDProfilerXML.Version400;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>
/// Base class for the offline DataGridView characterization tests.
/// Isolates all static state the grid helpers depend on and restores it afterwards.
/// </summary>
public abstract class GridTestBase
{
    internal const string Category = "DataGridView";

    private const BindingFlags StaticNonPublic = BindingFlags.Static | BindingFlags.NonPublic;

    private readonly List<DataGridView> _grids = new();

    private readonly List<PersonInfo> _seededBirthYearCacheKeys = new();

    private DefaultValues _originalDefaultValues;

    private Dictionary<string, PersonInfo> _originalCastCache;

    private Dictionary<string, PersonInfo> _originalCrewCache;

    private Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> _originalPossibleCastDuplicateCache;

    private Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> _originalPossibleCrewDuplicateCache;

    private Dictionary<string, ushort> _originalForcedFakeBirthYears;

    protected List<MessageEntry> Messages { get; private set; }

    protected Log Log { get; private set; }

    [TestInitialize]
    public void GridTestInitialize()
    {
        DataFillMode = false;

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

        ConfirmedPossibleDuplicates("_confirmedPossibleCastDuplicates").Clear();
        ConfirmedPossibleDuplicates("_confirmedPossibleCrewDuplicates").Clear();

        _originalForcedFakeBirthYears = BirthYearParser.ForcedFakeBirthYears;
        SetForcedFakeBirthYears(new Dictionary<string, ushort>());

        Messages = new List<MessageEntry>();
        Log = new Log();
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

        ConfirmedPossibleDuplicates("_confirmedPossibleCastDuplicates").Clear();
        ConfirmedPossibleDuplicates("_confirmedPossibleCrewDuplicates").Clear();

        Program.CastCache = _originalCastCache;
        Program.CrewCache = _originalCrewCache;
        Program.PossibleCastDuplicateCache = _originalPossibleCastDuplicateCache;
        Program.PossibleCrewDuplicateCache = _originalPossibleCrewDuplicateCache;

        Program.Settings.DefaultValues = _originalDefaultValues;

        DataFillMode = false;
    }

    internal static bool DataFillMode
    {
        get => (bool)typeof(DataGridViewHelper).GetField("_dataFillMode", StaticNonPublic).GetValue(null);
        set => typeof(DataGridViewHelper).GetField("_dataFillMode", StaticNonPublic).SetValue(null, value);
    }

    internal static Dictionary<PersonInfoWithoutBirthYear, bool> ConfirmedPossibleDuplicates(string fieldName)
        => (Dictionary<PersonInfoWithoutBirthYear, bool>)typeof(DataGridViewHelper).GetField(fieldName, StaticNonPublic).GetValue(null);

    internal static void SetForcedFakeBirthYears(Dictionary<string, ushort> value)
        => typeof(BirthYearParser).GetProperty(nameof(BirthYearParser.ForcedFakeBirthYears), StaticNonPublic).SetValue(null, value);

    protected void AddMessage(MessageEntry message)
    {
        lock (Messages)
        {
            Messages.Add(message);
        }
    }

    protected System.Windows.Forms.DataGridView CreateCastGrid()
    {
        var grid = this.CreateGrid();

        DataGridViewHelper.CreateCastColumns(grid);

        return grid;
    }

    protected System.Windows.Forms.DataGridView CreateCrewGrid()
    {
        var grid = this.CreateGrid();

        DataGridViewHelper.CreateCrewColumns(grid);

        return grid;
    }

    protected System.Windows.Forms.DataGridView CreateFilledCastGrid(List<CastInfo> castList, bool isFirstDivider = false, bool isLastDivider = false)
    {
        var grid = this.CreateCastGrid();

        DataGridViewHelper.FillCastRows(grid, castList, isFirstDivider, isLastDivider);

        return grid;
    }

    protected System.Windows.Forms.DataGridView CreateFilledCrewGrid(List<CrewInfo> crewList)
    {
        var grid = this.CreateCrewGrid();

        DataGridViewHelper.FillCrewRows(grid, crewList);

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
        => SeedUniquePersons(castList, Program.CastCache, Program.PossibleCastDuplicateCache);

    protected static void SeedUniqueCrewPersons(IEnumerable<CrewInfo> crewList)
        => SeedUniquePersons(crewList, Program.CrewCache, Program.PossibleCrewDuplicateCache);

    private static void SeedUniquePersons(IEnumerable<PersonInfo> persons, Dictionary<string, PersonInfo> cache, Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> possibleDuplicates)
    {
        foreach (var person in persons)
        {
            if (CastCrewTestData.IsMarkerRow(person) || cache.ContainsKey(person.PersonLink))
            {
                continue;
            }

            SeedSameNamePersons(cache, possibleDuplicates, new PersonInfo(person));
        }
    }

    /// <summary>
    /// Registers persons sharing the same name as possible duplicates of each other.
    /// The cache entry and the duplicate list entry are separate instances, like after loading the cache from disk.
    /// </summary>
    protected static void SeedSameNamePersons(Dictionary<string, PersonInfo> cache, Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> possibleDuplicates, params PersonInfo[] sameNamePersons)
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

    protected CastInformation ExportCast(System.Windows.Forms.DataGridView grid, string fallbackTitle = CastCrewTestData.FallbackTitle, bool embedded = true, bool useFakeBirthYears = false)
    {
        var ci = new CastInformation();

        DataGridViewHelper.CreateCastMember(grid, fallbackTitle, Log, useFakeBirthYears, this.AddMessage, embedded, ci, _ => new CastMember(), _ => new Divider());

        return ci;
    }

    protected CrewInformation ExportCrew(System.Windows.Forms.DataGridView grid, string fallbackTitle = CastCrewTestData.FallbackTitle, bool embedded = true, bool useFakeBirthYears = false)
    {
        var ci = new CrewInformation();

        DataGridViewHelper.CreateCrewMember(grid, fallbackTitle, Log, useFakeBirthYears, this.AddMessage, embedded, ci, _ => new CrewMember(), _ => new CrewDivider());

        return ci;
    }

    private protected static DataGridViewHelper.DataGridViewDisableButtonCell ButtonCell(DataGridViewRow row, string columnName)
        => (DataGridViewHelper.DataGridViewDisableButtonCell)row.Cells[columnName];
}
