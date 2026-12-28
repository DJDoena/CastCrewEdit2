using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Threading;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid.CastCrewTestData;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>
/// The services take their settings from the parameters, not from <see cref="AppState.DefaultValues"/>.
/// Each test passes values that differ from the (reset) global settings.
/// </summary>
[STATestClass]
[TestCategory(Category)]
public sealed class ServiceSettingsTests : GridTestBase
{
    private const string MaxLink = "nm0000103";

    private static PersonInfo Cached(string link
        , string birthYear
        , bool birthYearWasRetrieved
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

    private static CastInfo Max()
        => Actor("Max"
            , "Mustermann"
            , MaxLink
            , "Sidekick"
            , birthYear: string.Empty
            , birthYearWasRetrieved: false);

    [TestMethod]
    public void BirthYear_RetrieveWhenLocalCacheEmpty_ComesFromTheParameter()
    {
        AppState.DefaultValues.TakeBirthYearFromLocalCache = false;
        AppState.DefaultValues.RetrieveBirthYearWhenLocalCacheEmpty = false;

        var defaultValues = new DefaultValues() { TakeBirthYearFromLocalCache = true, RetrieveBirthYearWhenLocalCacheEmpty = true };

        var persons = new Dictionary<string, PersonInfo>() { { MaxLink, Cached(MaxLink
            , string.Empty
            , birthYearWasRetrieved: true) } };

        this.SeedBirthYearCache(MaxLink, "1985");

        var birthYear = BirthYearService.GetBirthYear(persons
            , defaultValues
            , this.Log
            , true
            , this.AddMessage
            , Max());

        Assert.AreEqual("1985", birthYear);
        Assert.AreEqual("1985", persons[MaxLink].BirthYear);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void BirthYear_ChangedWarning_UsesUseFakeBirthYearsFromTheParameter(bool useFakeBirthYears)
    {
        AppState.DefaultValues.UseFakeBirthYears = !useFakeBirthYears;

        var defaultValues = new DefaultValues() { TakeBirthYearFromLocalCache = true, UseFakeBirthYears = useFakeBirthYears };

        var persons = new Dictionary<string, PersonInfo>() { { MaxLink, Cached(MaxLink
            , "1980"
            , birthYearWasRetrieved: true
            , fakeBirthYear: "12345") } };

        _ = BirthYearService.GetBirthYear(persons
            , defaultValues
            , this.Log
            , true
            , this.AddMessage
            , Max());

        Assert.AreEqual(1, this.Messages.Count);
        Assert.AreEqual(useFakeBirthYears
            , this.Messages[0].Message.Contains("(12345)")
            , this.Messages[0].Message);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Headshots_UseBrowserWindow_ComesFromTheParameter(bool useBrowserWindow)
    {
        AppState.DefaultValues.UseBrowserWindowForDownload = !useBrowserWindow;

        var callingThreadId = Thread.CurrentThread.ManagedThreadId;

        var threadIds = new List<int>();

        HeadshotService.GetHeadshots(new List<PersonInfo>() { Max() }
            , useBrowserWindow
            , _ =>
            {
                lock (threadIds)
                {
                    threadIds.Add(Thread.CurrentThread.ManagedThreadId);
                }
            }
            , () =>
            {
            });

        Assert.AreEqual(1, threadIds.Count);
        Assert.AreEqual(useBrowserWindow, threadIds[0] == callingThreadId);
    }

    [TestMethod]
    public void DuplicateCheck_NewFakesWarning_UsesUseFakeBirthYearsFromTheParameter()
    {
        AppState.DefaultValues.UseFakeBirthYears = false;

        SeedSameNamePersons(AppState.CastCache
            , AppState.PossibleCastDuplicateCache
            , Cached("nm0012345"
                , string.Empty
                , birthYearWasRetrieved: true)
            , Cached("nm0054321"
                , string.Empty
                , birthYearWasRetrieved: true));

        var grid = this.CreateFilledCastGrid([Actor("Max"
            , "Mustermann"
            , "nm0012345"
            , "Hero"
            , birthYear: string.Empty)]);

        _ = this.ExportCast(grid
            , embedded: false
            , useFakeBirthYears: true);

        Assert.AreEqual(1, this.Messages.Count);
        Assert.IsTrue(this.Messages[0].Message.Contains("(12345)"), this.Messages[0].Message);
        Assert.IsTrue(this.Messages[0].Message.Contains("(54321)"), this.Messages[0].Message);
    }

    [TestMethod]
    public void DuplicateCheck_DisableDuplicatesMessageBox_ComesFromTheParameter()
    {
        AppState.DefaultValues.DisableDuplicatesMessageBox = true;

        SeedSameNamePersons(AppState.CastCache
            , AppState.PossibleCastDuplicateCache
            , Cached("nm0000101"
                , "1950"
                , birthYearWasRetrieved: true)
            , Cached("nm0000105"
                , "1950"
                , birthYearWasRetrieved: true));

        var grid = this.CreateFilledCastGrid([Actor("Max"
            , "Mustermann"
            , "nm0000101"
            , "Hero"
            , birthYear: string.Empty)]);

        _ = this.ExportCast(grid
            , embedded: false
            , disableDuplicatesMessageBox: false);

        Assert.AreEqual(1, this.Messages.Count);
    }
}
