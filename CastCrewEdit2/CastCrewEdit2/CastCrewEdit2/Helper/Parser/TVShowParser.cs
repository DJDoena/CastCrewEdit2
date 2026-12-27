using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Web;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;

internal sealed class TVShowSeasons
{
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

        return new TVShowSeasons(title, seasons);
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

                if (indexOfEpisodes != -1)
                {
                    line = line.Substring(indexOfEpisodes);

                    while (!line.Contains("</script>"))
                    {
                        line += sr.ReadLine();
                    }

                    var indexOfScript = line.IndexOf("</script>", StringComparison.InvariantCultureIgnoreCase);

                    if (indexOfScript != -1)
                    {
                        line = line.Substring(0, indexOfScript);
                    }

                    var indexOfTotal = line.IndexOf("\"total\":", StringComparison.InvariantCultureIgnoreCase);

                    if (indexOfTotal != -1)
                    {
                        line = line.Substring(0, indexOfTotal);
                    }

                    var matches = _episodeRegexNewStyle.Matches(line);

                    if (matches.Count > 0)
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

                        break;
                    }
                }
            }
        }

        return episodes;
    }

    private static List<EpisodeInfo> ParseEpisodesOldStyle(string webSite, string season)
    {
        var episodes = new List<EpisodeInfo>();

        using (var sr = new StringReader(webSite))
        {
            while (sr.Peek() != -1)
            {
                var line = sr.ReadLine();

                var episodeStartMatch = _episodeStartRegexOldStyle.Match(line);

                if (episodeStartMatch.Success)
                {
                    var episodeLinkFound = false;

                    var episodeNumberFound = false;

                    var episodeNameFound = false;

                    var episodeInfo = new EpisodeInfo();

                    var parts = EpisodeParts.None;

                    while (!_episodeEndRegexOldStyle.Match(line).Success)
                    {
                        line = sr.ReadLine();

                        if (!episodeLinkFound)
                        {
                            var match = _episodeLinkRegexOldStyle.Match(line);

                            if (match.Success)
                            {
                                episodeInfo.Link = match.Groups["EpisodeLink"].Value.ToString();

                                parts |= EpisodeParts.Link;

                                episodeLinkFound = true;

                                continue;
                            }
                        }

                        if (!episodeNumberFound)
                        {
                            var match = _episodeNumberRegexOldStyle.Match(line);

                            if (match.Success)
                            {
                                episodeInfo.EpisodeNumber = match.Groups["EpisodeNumber"].Value.ToString();

                                parts |= EpisodeParts.Number;

                                episodeNumberFound = true;

                                continue;
                            }
                        }

                        if (!episodeNameFound)
                        {
                            var match = _episodeNameRegexOldStyle.Match(line);

                            if (match.Success)
                            {
                                episodeInfo.EpisodeName = HttpUtility.HtmlDecode(match.Groups["EpisodeName"].Value.ToString());

                                parts |= EpisodeParts.Name;

                                episodeNameFound = true;

                                continue;
                            }
                        }
                    }

                    episodeInfo.SeasonNumber = season;

                    if (parts == (EpisodeParts.Link | EpisodeParts.Name | EpisodeParts.Number))
                    {
                        episodes.Add(episodeInfo);
                    }
                }
            }
        }

        return episodes;
    }

    private static List<string> ParseSeasonsNewStyle(string webSite, ref string title)
    {
        using var sr = new StringReader(webSite);
        while (sr.Peek() != -1)
        {
            var line = sr.ReadLine();

            if (string.IsNullOrEmpty(title))
            {
                var titleMatch = IMDbParser.TitleRegex.Match(line);

                if (titleMatch.Success)
                {
                    title = HttpUtility.HtmlDecode(titleMatch.Groups["Title"].Value);

                    title = title.Replace(" - IMDb", string.Empty).Replace(" - Episodes", string.Empty).Trim();

                    if (title.EndsWith(" list"))
                    {
                        title = title.Substring(0, title.Length - 5);
                    }

                    continue;
                }
            }

            var indexOfSeasons = line.IndexOf("\"seasons\":[{\"id\":", StringComparison.InvariantCultureIgnoreCase);

            if (indexOfSeasons != -1)
            {
                line = line.Substring(indexOfSeasons);

                while (!line.Contains("</script>"))
                {
                    line += sr.ReadLine();
                }

                var indexOfScript = line.IndexOf("</script>", StringComparison.InvariantCultureIgnoreCase);

                if (indexOfScript != -1)
                {
                    line = line.Substring(0, indexOfScript);
                }

                var indexOfYears = line.IndexOf("\"years\":", StringComparison.InvariantCultureIgnoreCase);

                if (indexOfYears != -1)
                {
                    line = line.Substring(0, indexOfYears);
                }

                var matches = _seasonRegexNewStyle.Matches(line);

                if (matches.Count > 0)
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
            }
        }

        return new List<string>();
    }

    private static List<string> ParseSeasonsOldStyle(string webSite, ref string title)
    {
        var seasons = new List<string>();

        using (var sr = new StringReader(webSite))
        {
            while (sr.Peek() != -1)
            {
                var line = sr.ReadLine();

                if (string.IsNullOrEmpty(title))
                {
                    var titleMatch = IMDbParser.TitleRegex.Match(line);

                    if (titleMatch.Success)
                    {
                        title = HttpUtility.HtmlDecode(titleMatch.Groups["Title"].Value);

                        title = title.Replace(" - IMDb", string.Empty).Replace(" - Episodes", string.Empty).Trim();

                        continue;
                    }
                }

                var seasonsMatch = _seasonsBeginRegex.Match(line);

                if (seasonsMatch.Success)
                {
                    while (sr.Peek() != -1)
                    {
                        line = sr.ReadLine();

                        seasonsMatch = _seasonsEndRegex.Match(line);

                        if (seasonsMatch.Success)
                        {
                            return seasons;
                        }

                        var seasonMatch = _seasonRegexOldStyle.Match(line);

                        if (seasonMatch.Success)
                        {
                            seasons.Add(seasonMatch.Groups["SeasonNumber"].Value.ToString());
                        }
                    }
                }
            }
        }

        return seasons;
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
