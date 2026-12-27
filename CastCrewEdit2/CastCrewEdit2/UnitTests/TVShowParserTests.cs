using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests;

/// <summary>
/// Pins the season/episode parsing that used to live in MainForm (Part C2). Expected values were recorded from the old MainForm code.
/// </summary>
[TestClass]
public class TVShowParserTests
{
    private const string OldStyleSeasons = """
        <html><head><title>Old Show &amp; Co - IMDb</title></head>
        <body>
        <label for="bySeason">Season:</label>
        <select id="bySeason">
        <option  value="1">1</option>
        <option selected="selected" value="2">2</option>
        <option value="3">3</option>
        <option  value="2">2</option>
        </select>
        <option  value="9">9</option>
        </body></html>
        """;

    private const string OldStyleEpisodes = """
        <div class="list_item odd">
        <a href="/title/tt0000001/?ref_=ttep_ep1" title="Pilot">
        <meta itemprop="episodeNumber" content="1"/>
        <strong><a href="/title/tt0000001/" itemprop="name">Pilot &amp; More</a></strong>
        <div class="clear">&nbsp;</div>
        <div class="list_item even">
        <a href="/title/tt0000002/?ref_=ttep_ep2" title="Two">
        <strong><a href="/title/tt0000002/" itemprop="name">No Number</a></strong>
        <div class="clear">&nbsp;</div>
        <div class="list_item odd">
        <a href="/title/tt0000003/?ref_=ttep_ep3" title="Three">
        <meta itemprop="episodeNumber" content="3"/>
        <strong><a href="/title/tt0000003/" itemprop="name">Third</a></strong>
        <div class="clear">&nbsp;</div>
        """;

    [TestMethod]
    public void ParseSeasons_NewStyle_Tracker()
    {
        var result = TVShowParser.ParseSeasons(Fixture("tt13875494.episodes.html.txt"));

        // " - Episode list - IMDb" loses " - IMDb" and then the trailing " list".
        Assert.AreEqual("Tracker (TV Series 2024\u2013 ) - Episode", result.Title);
        CollectionAssert.AreEqual(new[] { "1", "2", "3" }, result.SeasonNumbers.ToArray());
    }

    [TestMethod]
    public void ParseSeasons_NewStyle_FridayNightLights()
    {
        var result = TVShowParser.ParseSeasons(Fixture("tt0758745.episodes_season=1.html.txt"));

        Assert.AreEqual("Friday Night Lights (TV Series 2006\u20132011) - Episode", result.Title);
        CollectionAssert.AreEqual(new[] { "1", "2", "3", "4", "5" }, result.SeasonNumbers.ToArray());
    }

    [TestMethod]
    public void ParseSeasons_OldStyle_ReadsOptionsUntilSelectEnd()
    {
        var result = TVShowParser.ParseSeasons(OldStyleSeasons);

        Assert.AreEqual("Old Show & Co", result.Title);
        // Duplicates are kept, an option with a single space before "value" is not matched, options after </select> are ignored.
        CollectionAssert.AreEqual(new[] { "1", "2", "2" }, result.SeasonNumbers.ToArray());
    }

    [TestMethod]
    public void ParseSeasons_NoSeasons_ReturnsTitleOnly()
    {
        var result = TVShowParser.ParseSeasons("<html><head><title>Nothing - IMDb</title></head></html>");

        Assert.AreEqual("Nothing", result.Title);
        Assert.AreEqual(0, result.SeasonNumbers.Count);
    }

    [TestMethod]
    public void ParseEpisodes_NewStyle_Tracker_UsesSeasonFromPage()
    {
        var episodes = TVShowParser.ParseEpisodes(Fixture("tt13875494.episodes_season=1.html.txt"), "9");

        Assert.AreEqual(13, episodes.Count);
        Assert.AreEqual("tt22408116|1|1|Klamath Falls", Format(episodes[0]));
        Assert.AreEqual("tt31092080|1|11|Beyond the Campus Walls", Format(episodes[10]));
        Assert.AreEqual("tt31092086|1|13|The Storm", Format(episodes[12]));
    }

    [TestMethod]
    public void ParseEpisodes_NewStyle_FridayNightLights_DecodesNames()
    {
        var episodes = TVShowParser.ParseEpisodes(Fixture("tt0758745.episodes_season=1.html.txt"), "1");

        Assert.AreEqual(22, episodes.Count);
        Assert.AreEqual("tt0868133|1|1|Pilot", Format(episodes[0]));
        Assert.AreEqual("tt0872912|1|4|Who's Your Daddy", Format(episodes[3]));
        Assert.AreEqual("tt0902589|1|12|What to Do While You're Waiting", Format(episodes[11]));
        Assert.AreEqual("tt0998353|1|22|State", Format(episodes[21]));
    }

    [TestMethod]
    public void ParseEpisodes_OldStyle_UsesGivenSeason_AndSkipsIncompleteEpisodes()
    {
        var episodes = TVShowParser.ParseEpisodes(OldStyleEpisodes, "7");

        CollectionAssert.AreEqual(new[] { "tt0000001|7|1|Pilot & More", "tt0000003|7|3|Third" }, episodes.Select(Format).ToArray());
    }

    [TestMethod]
    public void ParseEpisodes_NoEpisodes_ReturnsEmptyList()
    {
        var episodes = TVShowParser.ParseEpisodes(OldStyleSeasons, "1");

        Assert.AreEqual(0, episodes.Count);
    }

    private static string Fixture(string fileName)
        => File.ReadAllText(Path.Combine("Existing", fileName));

    private static string Format(EpisodeInfo episode)
        => string.Join("|", new List<string> { episode.Link, episode.SeasonNumber, episode.EpisodeNumber, episode.EpisodeName });
}
