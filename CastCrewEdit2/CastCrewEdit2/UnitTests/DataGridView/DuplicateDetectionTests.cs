using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using DoenaSoft.DVDProfiler.DVDProfilerXML.Version400;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid.CastCrewTestData;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>T6 – duplicate / fake birth year checks that run during a non-embedded export.</summary>
[STATestClass]
[TestCategory(Category)]
public sealed class DuplicateDetectionTests : GridTestBase
{
    private static PersonInfo CachedPerson(string link
        , string birthYear
        , string fakeBirthYear = null
        , string firstName = "John"
        , string lastName = "Doe")
        => new()
        {
            FirstName = firstName,
            MiddleName = string.Empty,
            LastName = lastName,
            BirthYear = birthYear,
            BirthYearWasRetrieved = true,
            FakeBirthYear = fakeBirthYear,
            PersonLink = link,
        };

    private static void SeedCast(params PersonInfo[] sameNamePersons)
        => SeedSameNamePersons(Program.CastCache
            , Program.PossibleCastDuplicateCache
            , sameNamePersons);

    private CastMember ExportSingleActor(string link
        , string cellBirthYear
        , bool useFakeBirthYears)
    {
        var grid = this.CreateFilledCastGrid([Actor("John"
            , "Doe"
            , link
            , "Hero"
            , birthYear: cellBirthYear)]);

        var ci = this.ExportCast(grid
            , embedded: false
            , useFakeBirthYears: useFakeBirthYears);

        var result = (CastMember)ci.CastList[0];
        return result;
    }

    private void AssertSingleWarning(params string[] expectedLinks)
    {
        Assert.AreEqual(1, this.Messages.Count);

        var message = this.Messages[0];

        Assert.AreEqual(MessageBoxTexts.WarningHeader, message.Header);
        Assert.AreEqual(MessageSeverity.Warning, message.Severity);

        foreach (var link in expectedLinks)
        {
            Assert.IsTrue(message.Message.Contains(link), $"'{link}' not found in: {message.Message}");
        }
    }

    [TestMethod]
    public void Embedded_SkipsDuplicateCheck()
    {
        var grid = this.CreateFilledCastGrid([Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero")]);

        var ci = this.ExportCast(grid, embedded: true);

        Assert.AreEqual(1, ci.CastList.Length);
        Assert.AreEqual(0, this.Messages.Count);
    }

    [TestMethod]
    public void MissingPossibleDuplicateEntry_Throws()
    {
        var grid = this.CreateFilledCastGrid([Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero")]);

        Assert.ThrowsExactly<KeyNotFoundException>(() => this.ExportCast(grid, embedded: false));
    }

    [TestMethod]
    public void SingleEntry_WithoutFakeBirthYears_NoMessage_CellBirthYearExported()
    {
        SeedCast(CachedPerson("nm0000101", "1950"));

        var member = this.ExportSingleActor("nm0000101"
            , "1950"
            , useFakeBirthYears: false);

        Assert.AreEqual(1950, member.BirthYear);
        Assert.AreEqual(0, this.Messages.Count);
        Assert.AreEqual(0, this.Log.Length);
    }

    [TestMethod]
    public void SingleEntry_UseFake_CacheWithoutBirthYear_CreatesFakeBirthYearFromLink()
    {
        var cached = CachedPerson("nm0012345", string.Empty);

        SeedCast(cached);

        var member = this.ExportSingleActor("nm0012345"
            , string.Empty
            , useFakeBirthYears: true);

        Assert.AreEqual(12345, member.BirthYear);
        Assert.AreEqual("12345", cached.FakeBirthYear);
        Assert.AreEqual("12345", Program.PossibleCastDuplicateCache[new PersonInfoWithoutBirthYear(cached)][0].FakeBirthYear);
        Assert.AreEqual(0, this.Messages.Count);
    }

    [TestMethod]
    public void SingleEntry_UseFake_CacheWithBirthYear_UsesRealBirthYear()
    {
        var cached = CachedPerson("nm0012345", "1970");

        SeedCast(cached);

        var member = this.ExportSingleActor("nm0012345"
            , string.Empty
            , useFakeBirthYears: true);

        Assert.AreEqual(1970, member.BirthYear);
        Assert.IsNull(cached.FakeBirthYear);
        Assert.AreEqual(0, this.Messages.Count);
    }

    [TestMethod]
    public void SingleEntry_UseFake_ExistingFakeBirthYear_IsReused()
    {
        var cached = CachedPerson("nm0012345"
            , string.Empty
            , fakeBirthYear: "4321");

        SeedCast(cached);

        var member = this.ExportSingleActor("nm0012345"
            , string.Empty
            , useFakeBirthYears: true);

        Assert.AreEqual(4321, member.BirthYear);
        Assert.AreEqual(0, this.Messages.Count);
    }

    [TestMethod]
    public void SingleEntry_WithoutFakeBirthYears_ExistingFakeBirthYear_Warns()
    {
        SeedCast(CachedPerson("nm0012345"
            , string.Empty
            , fakeBirthYear: "12345"));

        var member = this.ExportSingleActor("nm0012345"
            , string.Empty
            , useFakeBirthYears: false);

        Assert.AreEqual(0, member.BirthYear);
        this.AssertSingleWarning("nm0012345");
        Assert.IsTrue(this.Log.Length > 0);
    }

    /// <summary>
    /// After the first warning the name is "confirmed" and the whole check (incl. taking the cached birth year) is skipped.
    /// </summary>
    [TestMethod]
    public void TwoEntries_SameBirthYear_WarnsOnce_ThenIsConfirmed()
    {
        SeedCast(CachedPerson("nm0000101", "1950"), CachedPerson("nm0000105", "1950"));

        var first = this.ExportSingleActor("nm0000101"
            , string.Empty
            , useFakeBirthYears: false);

        Assert.AreEqual(1950, first.BirthYear);
        this.AssertSingleWarning("nm0000101", "nm0000105");
        Assert.IsTrue(this.Log.ToString().Contains("https://www.imdb.com/name/nm0000105/"));
        Assert.AreEqual(1, ConfirmedCastDuplicates.Count);

        var second = this.ExportSingleActor("nm0000101"
            , string.Empty
            , useFakeBirthYears: false);

        Assert.AreEqual(0, second.BirthYear);
        Assert.AreEqual(1, this.Messages.Count);
    }

    [TestMethod]
    public void TwoEntries_SameBirthYear_DisabledMessageBox_OnlyLogs()
    {
        SeedCast(CachedPerson("nm0000101", "1950"), CachedPerson("nm0000105", "1950"));

        var grid = this.CreateFilledCastGrid([Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero"
            , birthYear: string.Empty)]);

        _ = this.ExportCast(grid
            , embedded: false
            , disableDuplicatesMessageBox: true);

        Assert.IsFalse(Program.DefaultValues.DisableDuplicatesMessageBox);
        Assert.AreEqual(0, this.Messages.Count);
        Assert.IsTrue(this.Log.Length > 0);
        Assert.AreEqual(1, ConfirmedCastDuplicates.Count);
    }

    [TestMethod]
    public void TwoEntries_DifferentBirthYears_NoMessage_RowGetsItsCachedBirthYear()
    {
        SeedCast(CachedPerson("nm0000101", "1950"), CachedPerson("nm0000105", "1960"));

        var member = this.ExportSingleActor("nm0000105"
            , string.Empty
            , useFakeBirthYears: false);

        Assert.AreEqual(1960, member.BirthYear);
        Assert.AreEqual(0, this.Messages.Count);
        Assert.AreEqual(0, this.Log.Length);
        Assert.AreEqual(0, ConfirmedCastDuplicates.Count);
    }

    [TestMethod]
    public void TwoEntries_OneWithoutBirthYear_WarnsPossibleDuplicates()
    {
        SeedCast(CachedPerson("nm0000101", "1950"), CachedPerson("nm0000105", string.Empty));

        _ = this.ExportSingleActor("nm0000101"
            , string.Empty
            , useFakeBirthYears: false);

        this.AssertSingleWarning("nm0000101", "nm0000105");
        Assert.AreEqual(1, ConfirmedCastDuplicates.Count);
    }

    [TestMethod]
    public void TwoEntries_BothWithoutBirthYear_UseFake_CreatesFakes_AndWarnsAboutNewFakes()
    {
        var a = CachedPerson("nm0012345", string.Empty);
        var b = CachedPerson("nm0054321", string.Empty);

        SeedCast(a, b);

        var member = this.ExportSingleActor("nm0012345"
            , string.Empty
            , useFakeBirthYears: true);

        Assert.AreEqual(12345, member.BirthYear);
        Assert.AreEqual("12345", a.FakeBirthYear);
        Assert.AreEqual("54321", b.FakeBirthYear);
        this.AssertSingleWarning("nm0012345", "nm0054321");
        Assert.AreEqual(0, ConfirmedCastDuplicates.Count);
    }

    [TestMethod]
    public void Crew_SingleEntry_UseFake_CreatesFakeBirthYearFromLink()
    {
        var cached = CachedPerson("nm0012345"
            , string.Empty
            , firstName: "Alfred"
            , lastName: "Director");

        SeedSameNamePersons(Program.CrewCache
            , Program.PossibleCrewDuplicateCache
            , cached);

        var grid = this.CreateFilledCrewGrid([Crew("Alfred"
            , "Director"
            , "nm0012345"
            , CreditTypes.Direction
            , "Director")]);

        var ci = this.ExportCrew(grid
            , embedded: false
            , useFakeBirthYears: true);

        Assert.AreEqual(12345, ((CrewMember)ci.CrewList[0]).BirthYear);
        Assert.AreEqual("12345", cached.FakeBirthYear);
        Assert.AreEqual(0, this.Messages.Count);
    }

    [TestMethod]
    public void Crew_ConfirmedDuplicates_AreTrackedSeparatelyFromCast()
    {
        var cached1 = CachedPerson("nm0000101", "1950");
        var cached2 = CachedPerson("nm0000105", "1950");

        SeedSameNamePersons(Program.CrewCache
            , Program.PossibleCrewDuplicateCache
            , cached1
            , cached2);

        var grid = this.CreateFilledCrewGrid([Crew("John"
            , "Doe"
            , "nm0000101"
            , CreditTypes.Direction
            , "Director")]);

        _ = this.ExportCrew(grid, embedded: false);

        Assert.AreEqual(1, ConfirmedCrewDuplicates.Count);
        Assert.AreEqual(0, ConfirmedCastDuplicates.Count);
    }

    [TestMethod]
    [DataRow("nm0012345", "12345")]
    [DataRow("nm0065535", "65535")]
    [DataRow("nm0065536", "5536")]
    [DataRow("nm0099999", "9999")]
    [DataRow("nm0000042", "42")]
    public void CreateFakeBirthYearAsString_UsesTheLastDigitsOfTheLink(string link, string expected)
    {
        var result = PersonInfoHelper.CreateFakeBirthYearAsString(new PersonInfo() { PersonLink = link }
            , true
            , this.AddMessage);

        Assert.AreEqual(expected, result);
        Assert.AreEqual(0, this.Messages.Count);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void CreateFakeBirthYearAsString_Zero_ReturnsEmptyAndWarns(bool isCast)
    {
        var result = PersonInfoHelper.CreateFakeBirthYearAsString(new PersonInfo() { FirstName = "Zero", LastName = "Hero", PersonLink = "nm1200000" }
            , isCast
            , this.AddMessage);

        Assert.AreEqual(string.Empty, result);
        this.AssertSingleWarning("nm1200000");
    }
}
