using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using System;
using System.IO;
using System.Text.RegularExpressions;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;

internal static class BirthYearGetter
{
    private static readonly Regex _jsonBirthYearRegex;

    private static readonly Regex _birthYearRegex;

    //private static readonly Regex _bornRegex;

    static BirthYearGetter()
    {
        _jsonBirthYearRegex = new Regex("\"birthDate\":\"(?'BirthYear'[0-9]{4})", RegexOptions.Compiled);

        _birthYearRegex = new Regex("<span class=\".+?\">.*?(?'BirthYear'[0-9]{4})</span>", RegexOptions.Compiled);

        //_bornRegex = new Regex("<span class=\".+?\">Born</span>", RegexOptions.Compiled);
    }

    #region From IMDbParser

    internal static string Get(string personId)
    {
        var webSite = WebSiteReader.GetWebSite($"{PersonLinkParser.PersonUrl}{personId}/");

        using (var sr = new StringReader(webSite))
        {
            while (sr.Peek() != -1)
            {
                var line = sr.ReadLine();

                var indexOfPerson = line.IndexOf($"\"Person\",\"url\":\"https://www.imdb.com/name/{personId}", StringComparison.InvariantCultureIgnoreCase);

                if (indexOfPerson != -1)
                {
                    line = line.Substring(indexOfPerson);

                    while (!line.Contains("</script>"))
                    {
                        line += sr.ReadLine();
                    }

                    var indexOfScript = line.IndexOf("</script>", StringComparison.InvariantCultureIgnoreCase);

                    if (indexOfScript != -1)
                    {
                        line = line.Substring(0, indexOfScript);
                    }

                    var match = _jsonBirthYearRegex.Match(line);

                    if (match.Success)
                    {
                        return match.Groups["BirthYear"].Value;
                    }
                }
                else
                {
                    var indexOfBorn = line.IndexOf(">Born</span>", StringComparison.InvariantCultureIgnoreCase);

                    if (indexOfBorn != -1)
                    {
                        line = line.Substring(indexOfBorn);

                        var birthYear = GetBirthYear(line, sr);

                        return birthYear;
                    }
                }
            }
        }

        return string.Empty;
    }

    private static string GetBirthYear(string line, StringReader sr)
    {
        var rows = 1;

        const int MaxNextRows = 5;

        var match = _birthYearRegex.Match(line);

        if (match.Success)
        {
            return match.Groups["BirthYear"].Value;
        }

        while (sr.Peek() != -1 && rows < MaxNextRows)
        {
            line = sr.ReadLine();

            match = _birthYearRegex.Match(line);

            if (match.Success)
            {
                return match.Groups["BirthYear"].Value;
            }

            rows++;
        }

        return string.Empty;
    }

    #endregion
}