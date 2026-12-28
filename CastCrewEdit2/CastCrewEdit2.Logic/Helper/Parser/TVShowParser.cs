using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Web;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;

internal sealed class TVShowSeasons
{
    [DebuggerStepThrough]
    internal TVShowSeasons(string title, List<string> seasonNumbers)
    {
        this.Title = title;
        this.SeasonNumbers = seasonNumbers;
    }

    internal string Title { get; }

    internal IReadOnlyList<string> SeasonNumbers { get; }
}

internal static class TVShowParser
{
    private static readonly Regex _seasonsBeginRegex;

    private static readonly Regex _seasonsEndRegex;

    private static readonly Regex _seasonRegexOldStyle;

    private static readonly Regex _seasonRegexNewStyle;

    private static readonly Regex _episodeStartRegexOldStyle;

    private static readonly Regex _episodeLinkRegexOldStyle;

    private static readonly Regex _episodeNumberRegexOldStyle;

    private static readonly Regex _episodeNameRegexOldStyle;

    private static readonly Regex _episodeEndRegexOldStyle;

    private static readonly Regex _episodeRegexNewStyle;

    static TVShowParser()
    {
        _seasonsBeginRegex = new Regex("<label for=\"bySeason\">Season:</label>", RegexOptions.Compiled);

        _seasonsEndRegex = new Regex("</select>", RegexOptions.Compiled);

        _seasonRegexOldStyle = new Regex("<option( +)(selected=\"selected\")?( +)value=\"(?'SeasonNumber'[0-9]+)\"", RegexOptions.Compiled);

        _episodeStartRegexOldStyle = new Regex("<div class=\"list_item (even|odd)\">", RegexOptions.Compiled);

        _episodeLinkRegexOldStyle = new Regex("href=\"/title/(?'EpisodeLink'[a-z0-9]+)/", RegexOptions.Compiled);

        _episodeNumberRegexOldStyle = new Regex("itemprop=\"episodeNumber\" content=\"(?'EpisodeNumber'[0-9,]+)\"", RegexOptions.Compiled);

        _episodeNameRegexOldStyle = new Regex("itemprop=\"name\">(?'EpisodeName'.*?)</a>", RegexOptions.Compiled);

        _episodeEndRegexOldStyle = new Regex("<div class=\"clear\">&nbsp;</div>", RegexOptions.Compiled);

        _seasonRegexNewStyle = new Regex("\"id\":\"(.*?)\",\"value\":\"(?'SeasonNumber'[0-9,]+)\"", RegexOptions.Compiled);

        _episodeRegexNewStyle = new Regex("\"id\":\"(?'EpisodeLink'[a-z0-9]+)\",\"type\":\"tvEpisode\",\"season\":\"(?'SeasonNumber'[0-9,]+)\",\"episode\":\"(?'EpisodeNumber'[0-9,]+)\",\"titleText\":\"(?'EpisodeName'.*?)\"", RegexOptions.Compiled);
    }

    /// <summary>
    /// Reads the show title and the season numbers from an IMDb episodes page (new page layout first, then the old one).
    /// </summary>
    internal static TVShowSeasons ParseSeasons(string webSite)
    {
        var title = string.Empty;

        var seasons = ParseSeasonsNewStyle(webSite, ref title);

        if (seasons.Count == 0)
        {
            seasons = ParseSeasonsOldStyle(webSite, ref title);
        }

        var result = new TVShowSeasons(title, seasons);
        return result;
    }

    /// <summary>
    /// Reads the episodes of one season from an IMDb episodes page (new page layout first, then the old one).
    /// </summary>
    internal static List<EpisodeInfo> ParseEpisodes(string webSite, string season)
    {
        var episodes = ParseEpisodesNewStyle(webSite);

        if (episodes.Count == 0)
        {
            episodes = ParseEpisodesOldStyle(webSite, season);
        }

        return episodes;
    }

    private static List<EpisodeInfo> ParseEpisodesNewStyle(string webSite)
    {
        var episodes = new List<EpisodeInfo>();

        using (var sr = new StringReader(webSite))
        {
            while (sr.Peek() != -1)
            {
                var line = sr.ReadLine();

                var indexOfEpisodes = line.IndexOf("\"episodes\":{\"items\":", StringComparison.InvariantCultureIgnoreCase);

                if (indexOfEpisodes == -1)
                {
                    continue;
                }

                line = ReadScriptBlock(sr
                    , line.Substring(indexOfEpisodes)
                    , "\"total\":");

                var matches = _episodeRegexNewStyle.Matches(line);

                if (matches.Count > 0)
                {
                    AddEpisodes(episodes, matches);

                    break;
                }
            }
        }

        return episodes;
    }

    private static void AddEpisodes(List<EpisodeInfo> episodes, MatchCollection matches)
    {
        foreach (Match match in matches)
        {
            var episodeInfo = new EpisodeInfo()
            {
                Link = match.Groups["EpisodeLink"].Value.ToString(),
                SeasonNumber = match.Groups["SeasonNumber"].Value.ToString(),
                EpisodeNumber = match.Groups["EpisodeNumber"].Value.ToString(),
                EpisodeName = HttpUtility.HtmlDecode(match.Groups["EpisodeName"].Value.ToString()),
            };

            episodes.Add(episodeInfo);
        }
    }

    private static List<EpisodeInfo> ParseEpisodesOldStyle(string webSite, string season)
    {
        var episodes = new List<EpisodeInfo>();

        using (var sr = new StringReader(webSite))
        {
            while (sr.Peek() != -1)
            {
                var line = sr.ReadLine();

                if (!_episodeStartRegexOldStyle.Match(line).Success)
                {
                    continue;
                }

                var episodeInfo = ReadEpisodeOldStyle(sr
                    , line
                    , season);

                if (episodeInfo != null)
                {
                    episodes.Add(episodeInfo);
                }
            }
        }

        return episodes;
    }

    /// <summary>
    /// Reads one episode block of the old page layout up to its end marker.
    /// Returns <c>null</c> if link, number or name are missing.
    /// </summary>
    private static EpisodeInfo ReadEpisodeOldStyle(StringReader sr
        , string line
        , string season)
    {
        var episodeInfo = new EpisodeInfo();

        var parts = EpisodeParts.None;

        while (!_episodeEndRegexOldStyle.Match(line).Success)
        {
            line = sr.ReadLine();

            parts |= ReadEpisodePartOldStyle(line
                , episodeInfo
                , parts);
        }

        episodeInfo.SeasonNumber = season;

        var isComplete = parts == (EpisodeParts.Link | EpisodeParts.Name | EpisodeParts.Number);

        var result = isComplete ? episodeInfo : null;
        return result;
    }

    /// <summary>
    /// Fills the first still missing episode part (link, number, name) found in the line and returns it.
    /// </summary>
    private static EpisodeParts ReadEpisodePartOldStyle(string line
        , EpisodeInfo episodeInfo
        , EpisodeParts parts)
    {
        var foundPart = EpisodeParts.None;

        if ((parts & EpisodeParts.Link) == 0 && TryGetGroup(_episodeLinkRegexOldStyle
            , line
            , "EpisodeLink"
            , out var link))
        {
            episodeInfo.Link = link;

            foundPart = EpisodeParts.Link;
        }
        else if ((parts & EpisodeParts.Number) == 0 && TryGetGroup(_episodeNumberRegexOldStyle
            , line
            , "EpisodeNumber"
            , out var number))
        {
            episodeInfo.EpisodeNumber = number;

            foundPart = EpisodeParts.Number;
        }
        else if ((parts & EpisodeParts.Name) == 0 && TryGetGroup(_episodeNameRegexOldStyle
            , line
            , "EpisodeName"
            , out var name))
        {
            episodeInfo.EpisodeName = HttpUtility.HtmlDecode(name);

            foundPart = EpisodeParts.Name;
        }

        return foundPart;
    }

    private static List<string> ParseSeasonsNewStyle(string webSite, ref string title)
    {
        using var sr = new StringReader(webSite);
        while (sr.Peek() != -1)
        {
            var line = sr.ReadLine();

            if (string.IsNullOrEmpty(title) && TryReadTitle(line, out var pageTitle))
            {
                title = TrimListSuffix(pageTitle);

                continue;
            }

            var indexOfSeasons = line.IndexOf("\"seasons\":[{\"id\":", StringComparison.InvariantCultureIgnoreCase);

            if (indexOfSeasons == -1)
            {
                continue;
            }

            line = ReadScriptBlock(sr
                , line.Substring(indexOfSeasons)
                , "\"years\":");

            var matches = _seasonRegexNewStyle.Matches(line);

            if (matches.Count > 0)
            {
                var seasons = GetDistinctSeasons(matches);

                return seasons;
            }
        }

        var result = new List<string>();
        return result;
    }

    private static List<string> GetDistinctSeasons(MatchCollection matches)
    {
        var seasons = new List<string>();

        foreach (Match match in matches)
        {
            var season = match.Groups["SeasonNumber"].Value.ToString();

            if (!seasons.Contains(season))
            {
                seasons.Add(season);
            }
        }

        return seasons;
    }

    private static List<string> ParseSeasonsOldStyle(string webSite, ref string title)
    {
        var seasons = new List<string>();

        using (var sr = new StringReader(webSite))
        {
            while (sr.Peek() != -1)
            {
                var line = sr.ReadLine();

                if (string.IsNullOrEmpty(title) && TryReadTitle(line, out var pageTitle))
                {
                    title = pageTitle;

                    continue;
                }

                if (_seasonsBeginRegex.Match(line).Success && ReadSeasonsOldStyle(sr, seasons))
                {
                    return seasons;
                }
            }
        }

        return seasons;
    }

    /// <summary>
    /// Adds the season options of the old page layout up to the end of the select list.
    /// Returns <c>true</c> if the end of the list was found.
    /// </summary>
    private static bool ReadSeasonsOldStyle(StringReader sr, List<string> seasons)
    {
        while (sr.Peek() != -1)
        {
            var line = sr.ReadLine();

            if (_seasonsEndRegex.Match(line).Success)
            {
                return true;
            }

            var seasonMatch = _seasonRegexOldStyle.Match(line);

            if (seasonMatch.Success)
            {
                seasons.Add(seasonMatch.Groups["SeasonNumber"].Value.ToString());
            }
        }

        return false;
    }

    /// <summary>
    /// Appends lines until the closing script tag and cuts the text at the script end and at <paramref name="cutOffMarker"/>.
    /// </summary>
    private static string ReadScriptBlock(StringReader sr
        , string line
        , string cutOffMarker)
    {
        while (!line.Contains("</script>"))
        {
            line += sr.ReadLine();
        }

        var indexOfScript = line.IndexOf("</script>", StringComparison.InvariantCultureIgnoreCase);

        if (indexOfScript != -1)
        {
            line = line.Substring(0, indexOfScript);
        }

        var indexOfCutOff = line.IndexOf(cutOffMarker, StringComparison.InvariantCultureIgnoreCase);

        if (indexOfCutOff != -1)
        {
            line = line.Substring(0, indexOfCutOff);
        }

        return line;
    }

    private static bool TryReadTitle(string line, out string title)
    {
        var titleMatch = IMDbParser.TitleRegex.Match(line);

        title = titleMatch.Success
            ? HttpUtility.HtmlDecode(titleMatch.Groups["Title"].Value).Replace(" - IMDb", string.Empty).Replace(" - Episodes", string.Empty).Trim()
            : null;

        var success = titleMatch.Success;
        return success;
    }

    private static string TrimListSuffix(string title)
    {
        var trimmed = title.EndsWith(" list")
            ? title.Substring(0, title.Length - 5)
            : title;

        return trimmed;
    }

    private static bool TryGetGroup(Regex regex
        , string line
        , string groupName
        , out string value)
    {
        var match = regex.Match(line);

        value = match.Success
            ? match.Groups[groupName].Value
            : null;

        var success = match.Success;
        return success;
    }

    [Flags]
    private enum EpisodeParts
    {
        None = 0,
        Link = 1,
        Name = 2,
        Number = 4,
    }
}
