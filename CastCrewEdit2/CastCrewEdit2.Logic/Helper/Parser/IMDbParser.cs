using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using DoenaSoft.ToolBox.Generics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;

internal delegate void SetProgress();

internal static class IMDbParser
{
#if DEBUG || UnitTest
    internal const int MaxTasks = 1;
#else
    internal const int MaxTasks = 4;
#endif

    internal const string DomainPrefix = "https?:\\/\\/((akas.)*|(www.)*|(us.)*|(german.)*)imdb.(com|de)\\/([a-z]{2}\\/)?";

    internal const string BaseUrl = @"https://www.imdb.com";

    internal const string TitleUrl = BaseUrl + @"/title/";

    internal static bool IsInitialized { get; private set; }

    internal static Regex BlockEndRegex { get; }

    internal static Regex TitleUrlRegex { get; }

    internal static Regex TitleRegex { get; }

    internal static Regex UncreditedRegex { get; }

    internal static Regex CreditedAsRegex { get; }

    internal static IMDbToDVDProfilerCrewRoleTransformation TransformationData { get; private set; }

    internal static SessionData SessionData { get; set; }

    internal static string PersonHashCount
        => SessionData.BirthYearCache.Count.ToString();

    internal static Dictionary<PersonInfo, string> PersonHash
        => SessionData.BirthYearCache;

    static IMDbParser()
    {
        BlockEndRegex = new Regex("</table>", RegexOptions.Compiled);

        TitleUrlRegex = new Regex(DomainPrefix + "title\\/(?'TitleLink'tt[0-9]+)\\/.*$", RegexOptions.Compiled);

        TitleRegex = new Regex(@"<title>(?'Title'.+?)</title>", RegexOptions.Compiled);

        UncreditedRegex = new Regex(@"\(?uncredited\)?", RegexOptions.Compiled);

        CreditedAsRegex = new Regex(@"\(as (?'CreditedAs'.+?)\)", RegexOptions.Compiled);

        SessionData = new SessionData();

        IsInitialized = false;
    }

    internal static void Initialize(Action<MessageEntry> report)
    {
        var path = AppState.RootPath + @"\Data\";

        NameParser.Initialize(report, path);

        InitList(path + @"IgnoreCustomInIMDbCategory.txt", out var list, false);
        CrewParser.IgnoreCustomInIMDbCreditType = list;

        InitList(path + @"IgnoreIMDbCategoryInOther.txt", out list, false);
        CrewParser.IgnoreIMDbCreditTypeInOther = list;

        InitList(path + @"ForcedFakeBirthYears.txt", out list, false);
        BirthYearParser.ProcessForcedFakeBirthYears(list);

        InitIMDbToDVDProfilerCrewRoleTransformation(report);

        IsInitialized = true;
    }

    internal static void InitIMDbToDVDProfilerCrewRoleTransformation(Action<MessageEntry> report)
    {
        var path = AppState.RootPath + @"\Data\";

        var fileName = path + @"IMDbToDVDProfilerCrewRoleTransformation.xml";

        TransformationData = ReadTransformationData(fileName, report);
    }

    internal static IMDbToDVDProfilerCrewRoleTransformation ReadTransformationData(string fileName, Action<MessageEntry> report)
    {
        if (File.Exists(fileName))
        {
            try
            {
                var result = XmlSerializer<IMDbToDVDProfilerCrewRoleTransformation>.Deserialize(fileName);
                return result;
            }
            catch
            {
                report(new MessageEntry(string.Format(MessageBoxTexts.FileCantBeRead, fileName)
                    , MessageBoxTexts.ErrorHeader
                    , MessageSeverity.Error));
            }
        }
        else
        {
            report(new MessageEntry(string.Format(MessageBoxTexts.FileDoesNotExist, fileName)
                , MessageBoxTexts.WarningHeader
                , MessageSeverity.Warning));
        }

        var emptyTransformation = new IMDbToDVDProfilerCrewRoleTransformation()
        {
            CreditTypeList = [],
        };

        return emptyTransformation;
    }

    internal static void InitList(string fileName
        , FileNameType fileNameType
        , Action<MessageEntry> report)
    {
        switch (fileNameType)
        {
            case FileNameType.FirstnamePrefixes:
            case FileNameType.LastnamePrefixes:
            case FileNameType.LastnameSuffixes:
            case FileNameType.KnownNames:
                {
                    NameParser.InitList(fileName
                        , fileNameType
                        , report);

                    break;
                }
            case FileNameType.IgnoreCustomInIMDbCreditType:
                {
                    InitList(fileName
                        , out var list
                        , report
                        , false);
                    CrewParser.IgnoreCustomInIMDbCreditType = list;

                    break;
                }
            case FileNameType.IgnoreIMDbCreditTypeInOther:
                {
                    InitList(fileName
                        , out var list
                        , report
                        , false);
                    CrewParser.IgnoreIMDbCreditTypeInOther = list;

                    break;
                }
            case FileNameType.ForcedFakeBirthYears:
                {
                    InitList(fileName
                        , out var forcedFakeBirthYears
                        , report
                        , false);

                    BirthYearParser.ProcessForcedFakeBirthYears(forcedFakeBirthYears);

                    break;
                }
        }
    }

    internal static void InitList(string fileName
        , out List<string> list
        , Action<MessageEntry> report
        , bool toLower)
    {
        if (!InitList(fileName, out list, toLower))
        {
            report(new MessageEntry(string.Format(MessageBoxTexts.FileDoesNotExist, fileName)
                , MessageBoxTexts.WarningHeader
                , MessageSeverity.Warning));
        }
    }

    private static bool InitList(string fileName, out List<string> list, bool toLower)
    {
        list = new List<string>(50);

        if (!File.Exists(fileName))
        {
            return false;
        }

        using var sr = new StreamReader(fileName);
        while (!sr.EndOfStream)
        {
            var line = sr.ReadLine();

            if (!string.IsNullOrEmpty(line))
            {
                if (toLower)
                {
                    list.Add(line.ToLower());
                }
                else
                {
                    list.Add(line);
                }
            }
        }

        return true;
    }
}