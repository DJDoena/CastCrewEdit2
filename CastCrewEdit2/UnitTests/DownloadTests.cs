using DoenaSoft.DVDProfiler.CastCrewEdit2.Extended;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests;

/// <remarks>
/// These tests access the live IMDb website.
/// </remarks>
[TestClass]
[TestCategory("Network")]
public class DownloadTests : TestBase
{
    private const string TitleLink = "tt17526714";

    private const string EmmanuelleEstour = "Emmanuelle Estour";

    private const string CecileVogt = "Cécile Vogt";

    private const string ExpectedCredit = "picture double & stand-in";

    private static string FullCreditsUrl => $"{IMDbParser.TitleUrl}{TitleLink}/fullcredits";

    [TestMethod]
    public void CrewWithoutBrowser()
    {
        var useBrowserWindow = AppState.DefaultValues.UseBrowserWindowForDownload;

        try
        {
            AppState.DefaultValues.UseBrowserWindowForDownload = false;

            IMDbParser.SessionData.WebSites.Remove(FullCreditsUrl);

            // Downloads the page via a plain web request and registers it as the response for the parser
            CreateMockWebResponse(IMDbParser.TitleUrl, TitleLink, "fullcredits");

            // IMDb currently answers plain web requests with an empty response; then the user must be told to use the browser window
            try
            {
                var crewMatches = ParseCrew();

                AssertPersonFound(crewMatches, EmmanuelleEstour);
            }
            catch (BrowserWindowRequiredException ex)
            {
                StringAssert.Contains(ex.Message, "Use Browser Window for Download");
            }
        }
        finally
        {
            AppState.DefaultValues.UseBrowserWindowForDownload = useBrowserWindow;

            IMDbParser.SessionData.WebSites.Remove(FullCreditsUrl);
        }
    }

    [STATestMethod]
    public void CrewWithBrowser()
        => CrewWithBrowserCore(EmmanuelleEstour);

    [STATestMethod]
    public void CrewWithBrowserCecileVogt()
        => CrewWithBrowserCore(CecileVogt);

    private static void CrewWithBrowserCore(string personName)
    {
        var useBrowserWindow = AppState.DefaultValues.UseBrowserWindowForDownload;

        try
        {
            AppState.DefaultValues.UseBrowserWindowForDownload = true;

            IMDbParser.SessionData.WebSites.Remove(FullCreditsUrl);

            // No mock response is registered: if the browser delivers nothing, the fallback web response fails the test
            var crewMatches = ParseCrew();

            AssertPersonFound(crewMatches, personName);
        }
        finally
        {
            AppState.DefaultValues.UseBrowserWindowForDownload = useBrowserWindow;

            IMDbParser.SessionData.WebSites.Remove(FullCreditsUrl);
        }
    }

    [STATestMethod]
    public void CastWithBrowserHillarySukhonos()
        => CastWithBrowserCore("Hillary Sukhonos", "Dancer - New Year's Eve Show", "as Hillary Sukhono");

    [STATestMethod]
    public void CastWithBrowserCedricMartin()
        => CastWithBrowserCore("Cédric Martin", "TV Crew", "uncredited");

    private static void CastWithBrowserCore(string personName, params string[] expectedRoleParts)
    {
        var useBrowserWindow = AppState.DefaultValues.UseBrowserWindowForDownload;

        try
        {
            AppState.DefaultValues.UseBrowserWindowForDownload = true;

            IMDbParser.SessionData.WebSites.Remove(FullCreditsUrl);

            var castMatches = ParseCast();

            Assert.IsNotEmpty(castMatches, "No cast could be parsed");

            var matches = castMatches
                .Where(m => HttpUtility.HtmlDecode(m.Name).Trim() == personName)
                .ToList();

            Assert.IsNotEmpty(matches, $"'{personName}' not found in cast ({castMatches.Count} cast members parsed)");

            Assert.IsTrue(
                matches.Any(m => expectedRoleParts.All(part => HttpUtility.HtmlDecode(m.Role).Contains(part))),
                $"'{personName}' found, but role does not contain {string.Join(" and ", expectedRoleParts.Select(p => $"'{p}'"))}. Found roles: {string.Join(" | ", matches.Select(m => m.Role))}");
        }
        finally
        {
            AppState.DefaultValues.UseBrowserWindowForDownload = useBrowserWindow;

            IMDbParser.SessionData.WebSites.Remove(FullCreditsUrl);
        }
    }

    private static List<CastMatch> ParseCast()
    {
        var castMatches = new List<CastMatch>();
        var castList = new List<CastInfo>();
        var crewMatches = new List<KeyValuePair<CreditTypeMatch, List<CrewMatch>>>();
        var crewList = new List<CrewInfo>();
        var soundtrackMatches = new Dictionary<string, List<SoundtrackMatch>>();

        CastCrewEdit2BaseForm.ParseCastAndCrew(TitleLink
            , true
            , false
            , false
            , false
            , ref castMatches
            , ref castList
            , ref crewMatches
            , ref crewList
            , ref soundtrackMatches);

        return castMatches;
    }

    private static List<KeyValuePair<CreditTypeMatch, List<CrewMatch>>> ParseCrew()
    {
        var castMatches = new List<CastMatch>();
        var castList = new List<CastInfo>();
        var crewMatches = new List<KeyValuePair<CreditTypeMatch, List<CrewMatch>>>();
        var crewList = new List<CrewInfo>();
        var soundtrackMatches = new Dictionary<string, List<SoundtrackMatch>>();

        CastCrewEdit2BaseForm.ParseCastAndCrew(TitleLink
            , false
            , true
            , false
            , false
            , ref castMatches
            , ref castList
            , ref crewMatches
            , ref crewList
            , ref soundtrackMatches);

        return crewMatches;
    }

    private static void AssertPersonFound(List<KeyValuePair<CreditTypeMatch, List<CrewMatch>>> crewMatches, string personName)
    {
        Assert.IsNotEmpty(crewMatches, "No crew could be parsed from the downloaded page (IMDb answers plain web requests with an empty HTTP 202 response)");

        var matches = crewMatches
            .SelectMany(kvp => kvp.Value)
            .Where(m => HttpUtility.HtmlDecode(m.Name).Trim() == personName)
            .ToList();

        Assert.IsNotEmpty(matches, $"'{personName}' not found in crew");

        Assert.IsTrue(
            matches.Any(m => HttpUtility.HtmlDecode(m.Credit).Trim().Trim('(', ')').Trim() == ExpectedCredit),
            $"'{personName}' found, but without credit '{ExpectedCredit}'. Found credits: {string.Join(" | ", matches.Select(m => m.Credit))}");
    }
}
