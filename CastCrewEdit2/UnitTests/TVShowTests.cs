using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests;

[TestClass]
public class TVShowTests : TestBase
{
    private const string FerdinandLink = "tt1307254";
    private const string FridayNightLightsLink = "tt0758745";
    private const string RootsLink = "tt4338588";
    private const string TrackerLink = "tt13875494";

    [ClassInitialize]
    public static void ClassInitialize(TestContext _)
    {
        CreateMockWebResponse(IMDbParser.TitleUrl, FerdinandLink, "fullcredits");
        CreateMockWebResponse(IMDbParser.TitleUrl, FerdinandLink, "soundtrack");
        CreateMockWebResponse(IMDbParser.TitleUrl, FridayNightLightsLink, "episodes?season=1");
        CreateMockWebResponse(IMDbParser.TitleUrl, RootsLink, "fullcredits");
        CreateMockWebResponse(IMDbParser.TitleUrl, RootsLink, "soundtrack");
        CreateMockWebResponse(IMDbParser.TitleUrl, TrackerLink, "episodes");
        CreateMockWebResponse(IMDbParser.TitleUrl, TrackerLink, "episodes?season=1");
    }

    [TestMethod]
    public void CrewFerdinand()
    {
        var episodeInfo = new EpisodeInfo
        {
            Link = FerdinandLink,
            SeasonNumber = "1",
            EpisodeNumber = "1",
        };
        Crew(episodeInfo);
        Assert.AreEqual(25, episodeInfo.CrewMatches.Count, "episodeInfo.CrewMatches.Count");
        Assert.AreEqual(32, episodeInfo.CrewList.Count, "episodeInfo.CrewList.Count");
    }

    [TestMethod]
    public void CastFerdinand()
    {
        var episodeInfo = new EpisodeInfo
        {
            Link = FerdinandLink,
            SeasonNumber = "1",
            EpisodeNumber = "1",
        };
        Cast(episodeInfo);
        Assert.AreEqual(30, episodeInfo.CastMatches.Count, "episodeInfo.CastMatches.Count");
        Assert.AreEqual(30, episodeInfo.CastList.Count, "episodeInfo.CastList.Count");
        Assert.AreEqual("True", episodeInfo.CastList[29].Uncredited, "episodeInfo.CastList[29].Uncredited");
    }

    [TestMethod]
    public void CrewRoots()
    {
        var episodeInfo = new EpisodeInfo
        {
            Link = RootsLink,
            SeasonNumber = "1",
            EpisodeNumber = "1",
        };
        Crew(episodeInfo);
        Assert.AreEqual(215, episodeInfo.CrewMatches.Count, "episodeInfo.CrewMatches.Count");
        Assert.AreEqual(330, episodeInfo.CrewList.Count, "episodeInfo.CrewList.Count");
    }

    private static void Crew(EpisodeInfo episodeInfo)
    {
        AppState.Settings.DefaultValues.ParseCrew = true;
        AppState.Settings.DefaultValues.CapitalizeCustomRole = true;
        AppState.Settings.DefaultValues.CreditTypeArt = true;
        AppState.Settings.DefaultValues.CreditTypeCinematography = true;
        AppState.Settings.DefaultValues.CreditTypeDirection = true;
        AppState.Settings.DefaultValues.CreditTypeFilmEditing = true;
        AppState.Settings.DefaultValues.CreditTypeMusic = true;
        AppState.Settings.DefaultValues.CreditTypeOther = true;
        AppState.Settings.DefaultValues.CreditTypeProduction = true;
        AppState.Settings.DefaultValues.CreditTypeSound = true;
        AppState.Settings.DefaultValues.CreditTypeSoundtrack = true;
        AppState.Settings.DefaultValues.CreditTypeWriting = true;
        AppState.Settings.DefaultValues.IncludeCustomCredits = true;
        AppState.Settings.DefaultValues.RetainCrewCreditedAs = true;
        AppState.Settings.DefaultValues.RetainOriginalCredit = true;
        AppState.Settings.DefaultValues.CheckPersonLinkForRedirect = false;

        Parse(episodeInfo);
    }

    private static void Parse(EpisodeInfo episodeInfo)
    {
        var episodes = new List<EpisodeInfo>(1)
        {
            episodeInfo,
        };

        using var episodesForm = new EpisodesForm(episodes);

        episodesForm.ParseIMDb(episodeInfo);
    }

    private static void Cast(EpisodeInfo episodeInfo)
    {
        AppState.Settings.DefaultValues.ParseCast = true;
        AppState.Settings.DefaultValues.IgnoreArchiveFootage = false;
        AppState.Settings.DefaultValues.IgnoreCreditOnly = false;
        AppState.Settings.DefaultValues.IgnoreLanguageVersion = false;
        AppState.Settings.DefaultValues.IgnoreScenesDeleted = false;
        AppState.Settings.DefaultValues.IgnoreUnconfirmed = false;
        AppState.Settings.DefaultValues.IgnoreUncredited = false;
        AppState.Settings.DefaultValues.ParseRoleSlash = true;
        AppState.Settings.DefaultValues.ParseVoiceOf = true;
        AppState.Settings.DefaultValues.RetainCastCreditedAs = true;
        //AppState.Settings.DefaultValues.ParseCrew = true;
        //AppState.Settings.DefaultValues.CapitalizeCustomRole = true;
        //AppState.Settings.DefaultValues.CreditTypeArt = true;
        //AppState.Settings.DefaultValues.CreditTypeCinematography = true;
        //AppState.Settings.DefaultValues.CreditTypeDirection = true;
        //AppState.Settings.DefaultValues.CreditTypeFilmEditing = true;
        //AppState.Settings.DefaultValues.CreditTypeMusic = true;
        //AppState.Settings.DefaultValues.CreditTypeOther = true;
        //AppState.Settings.DefaultValues.CreditTypeProduction = true;
        //AppState.Settings.DefaultValues.CreditTypeSound = true;
        //AppState.Settings.DefaultValues.CreditTypeSoundtrack = true;
        //AppState.Settings.DefaultValues.CreditTypeWriting = true;
        //AppState.Settings.DefaultValues.IncludeCustomCredits = true;
        //AppState.Settings.DefaultValues.RetainCrewCreditedAs = true;
        //AppState.Settings.DefaultValues.RetainOriginalCredit = true;
        AppState.Settings.DefaultValues.CheckPersonLinkForRedirect = false;

        Parse(episodeInfo);
    }
}
