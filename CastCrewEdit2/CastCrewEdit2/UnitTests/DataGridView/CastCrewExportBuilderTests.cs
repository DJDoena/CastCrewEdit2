using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Export;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;
using DoenaSoft.DVDProfiler.DVDProfilerXML.Version400;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Linq;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid.CastCrewTestData;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>
/// Grid-free tests of <see cref="CastCrewExportBuilder"/>, <see cref="DuplicateChecker"/> and <see cref="PersonInfoHelper"/>.
/// The builder tests reuse the snapshots approved for the grid-based export, so both paths must stay identical.
/// </summary>
[STATestClass]
[TestCategory(Category)]
public sealed class CastCrewExportBuilderTests : GridTestBase
{
    [TestMethod]
    public void BuildCast_FromModels_MatchesGridSnapshot()
    {
        var ci = CastCrewExportBuilder.BuildCast(MovieCast()
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage
            , true);

        Snapshot.Verify(Serialize(ci), nameof(ExportCharacterizationTests.Cast_MovieWithTitle));
    }

    [TestMethod]
    public void BuildCast_TvFromModels_MatchesGridSnapshot()
    {
        var ci = CastCrewExportBuilder.BuildCast(TvCast()
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage
            , true);

        Snapshot.Verify(Serialize(ci), nameof(ExportCharacterizationTests.Cast_TvWithEpisodeDividers));
    }

    [TestMethod]
    public void BuildCrew_FromModels_MatchesGridSnapshot()
    {
        var ci = CastCrewExportBuilder.BuildCrew(MovieCrew()
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage
            , true);

        Snapshot.Verify(Serialize(ci), nameof(ExportCharacterizationTests.Crew_MovieWithAllCreditTypes));
    }

    [TestMethod]
    public void BuildExtendedCast_FromModels_MatchesGridSnapshot()
    {
        var castList = TvCast();

        SeedUniqueCastPersons(castList);

        var ci = CastCrewExportBuilder.BuildExtendedCast(castList
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage);

        Assert.AreEqual(0, this.Messages.Count);

        Snapshot.Verify(Serialize(ci), nameof(ExportCharacterizationTests.Cast_Extended_HasImdbLinksOnRootAndEntries));
    }

    [TestMethod]
    public void BuildExtendedCrew_FromModels_MatchesGridSnapshot()
    {
        var crewList = TvCrew();

        SeedUniqueCrewPersons(crewList);

        var ci = CastCrewExportBuilder.BuildExtendedCrew(crewList
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage);

        Snapshot.Verify(Serialize(ci), nameof(ExportCharacterizationTests.Crew_Extended_HasImdbLinksOnRootAndEntries));
    }

    [TestMethod]
    public void BuildCast_EmptyList_KeepsDefaultTitle()
    {
        var ci = CastCrewExportBuilder.BuildCast(new List<CastInfo>()
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage
            , true);

        Assert.AreEqual(new CastInformation().Title, ci.Title);
        Assert.AreEqual(0, ci.CastList.Length);
    }

    [TestMethod]
    public void BuildExtendedCrew_EmptyList_HasNoImdbLink()
    {
        var ci = CastCrewExportBuilder.BuildExtendedCrew(new List<CrewInfo>()
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage);

        Assert.IsNull(ci.ImdbLink);
        Assert.AreEqual(0, ci.CrewList.Length);
    }

    [TestMethod]
    public void BuildCast_ForcedFakeBirthYear_IsExported()
    {
        var actor = Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero");
        actor.FakeBirthYear = "1234";

        var ci = CastCrewExportBuilder.BuildCast([actor]
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage
            , true);

        Assert.AreEqual(1234, ((CastMember)ci.CastList[0]).BirthYear);
    }

    [TestMethod]
    public void BuildCrew_GroupDividerCaption_IsTrimmed()
    {
        var ci = CastCrewExportBuilder.BuildCrew([GroupStart("  Theme Song  ", CreditTypes.Music), GroupStart(null, CreditTypes.Music)]
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage
            , true);

        CollectionAssert.AreEqual(new[] { "Theme Song", string.Empty }, ci.CrewList.Cast<CrewDivider>().Select(d => d.Caption).ToArray());
    }

    [TestMethod]
    public void BuildCast_DoesNotChangeTheModels()
    {
        var castList = MovieCast();

        var before = castList.Select(c => (c.Role, c.Voice, c.Uncredited, c.CreditedAs, c.BirthYear, c.FakeBirthYear)).ToList();

        _ = CastCrewExportBuilder.BuildCast(castList
            , FallbackTitle
            , this.Log
            , false
            , false
            , this.AddMessage
            , true);

        CollectionAssert.AreEqual(before, castList.Select(c => (c.Role, c.Voice, c.Uncredited, c.CreditedAs, c.BirthYear, c.FakeBirthYear)).ToList());
    }

    [TestMethod]
    [DataRow("1950", null, "1950")]
    [DataRow("1950", "1234", "1950")]
    [DataRow("", "1234", "1234")]
    [DataRow(null, "1234", "1234")]
    [DataRow("", null, "")]
    [DataRow(null, null, null)]
    [DataRow(null, "", null)]
    public void GetDisplayBirthYear(string birthYear
        , string fakeBirthYear
        , string expected)
    {
        var person = new PersonInfo() { BirthYear = birthYear, FakeBirthYear = fakeBirthYear };

        Assert.AreEqual(expected, person.GetDisplayBirthYear());
    }

    [TestMethod]
    public void CreateLookupPerson_NormalizesMissingNames()
    {
        var lookup = DuplicateChecker.CreateLookupPerson(new CastInfo() { FirstName = "John", LastName = null, MiddleName = null, BirthYear = null, PersonLink = "nm0000101" }, "Cast");

        Assert.AreEqual("John", lookup.FirstName);
        Assert.AreEqual(string.Empty, lookup.MiddleName);
        Assert.AreEqual(string.Empty, lookup.LastName);
        Assert.AreEqual(string.Empty, lookup.BirthYear);
        Assert.AreEqual("nm0000101", lookup.PersonLink);
        Assert.AreEqual("Cast", lookup.Type);
    }

    [TestMethod]
    public void IsMarkerRow()
    {
        Assert.IsTrue(CastTitle().IsMarkerRow());
        Assert.IsTrue(CastDivider(1
            , "1"
            , "Pilot"
            , "tt0000011").IsMarkerRow());
        Assert.IsTrue(GroupStart("Theme", CreditTypes.Music).IsMarkerRow());
        Assert.IsTrue(GroupEnd(CreditTypes.Music).IsMarkerRow());
        Assert.IsFalse(Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero").IsMarkerRow());
    }
}
