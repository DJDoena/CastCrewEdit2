using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using DoenaSoft.DVDProfiler.DVDProfilerHelper;
using DoenaSoft.ToolBox.Generics;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2;

/// <summary>
/// The process-wide state (settings, person caches, paths) that is independent of the UI.
/// Problems are reported through <see cref="Report"/>, which the application sets to show a message.
/// </summary>
public static class AppState
{
    internal static Settings Settings;

    internal static Dictionary<string, PersonInfo> CastCache;

    internal static Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> PossibleCastDuplicateCache;

    internal static Dictionary<string, PersonInfo> CrewCache;

    internal static Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> PossibleCrewDuplicateCache;

    internal static string RootPath { get; set; }

    internal static string LogFile { get; set; }

    internal static bool DebugMode { get; set; }

    internal static Action<MessageEntry> Report { get; set; }

    internal static string DataPath { get; private set; }

    internal static string SettingsFile { get; private set; }

    internal static string CastCacheFile { get; private set; }

    internal static string CrewCacheFile { get; private set; }

    internal static DefaultValues DefaultValues
        => Settings.DefaultValues;

    internal static bool UseBrowserWindow
        => DefaultValues.UseBrowserWindowForDownload;

    internal static int PersonCacheCount
        => CastCache.Values.Count + CrewCache.Values.Count;

    internal static string PersonCacheCountString
        => PersonCacheCount.ToString("#,##0");

    static AppState()
    {
        RegistryAccess.Init("Doena Soft.", "CastCrewEdit2");

        Report = _ => { };

        DebugMode = false;

        RootPath = GetRootPath();

        InitDataPaths();
    }

    internal static string GetRootPath()
    {
        var rootPath = RegistryAccess.DataRootPath;

        if (string.IsNullOrEmpty(rootPath))
        {
            using var process = Process.GetCurrentProcess();

            rootPath = Path.GetDirectoryName(process.MainModule.FileName);
        }

        return rootPath;
    }

    /// <remarks>
    /// This method is neccessary for external callers that want ot use the Adapter library
    /// </remarks>
    internal static void InitDataPaths()
    {
        DataPath = Path.Combine(RootPath, "Data");

        SettingsFile = Path.Combine(DataPath, "CastCrewEdit2Settings.xml");

        CastCacheFile = Path.Combine(DataPath, "Cast.xml");

        CrewCacheFile = Path.Combine(DataPath, "Crew.xml");

        LogFile = Path.Combine(DataPath, "Log.html");
    }

    internal static void CreateSettings()
    {
        if (Settings == null)
        {
            Settings = new Settings();
        }

        if (Settings.DefaultValues == null)
        {
            Settings.DefaultValues = new DefaultValues();
        }
    }

    internal static void CreateCaches()
    {
        CreateCache(CastCacheFile
            , ref CastCache
            , ref PossibleCastDuplicateCache
            , PersonTypes.Cast);

        CreateCache(CrewCacheFile
            , ref CrewCache
            , ref PossibleCrewDuplicateCache
            , PersonTypes.Crew);
    }

    private static void CreateCache(string cacheFile
        , ref Dictionary<string, PersonInfo> cache
        , ref Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> possibleDuplicateCache
        , string type)
    {
        PersonInfos personInfoList = null;

        CreateBackup(cacheFile);

        if (File.Exists(cacheFile))
        {
            try
            {
                personInfoList = PersonInfos.Deserialize(cacheFile);
            }
            catch
            {
                ReportError(MessageBoxTexts.FileCantBeRead, cacheFile);
            }
        }

        if (personInfoList != null
            && personInfoList.PersonInfoList != null
            && personInfoList.PersonInfoList.Length > 0)
        {

            cache = new Dictionary<string, PersonInfo>(personInfoList.PersonInfoList.Length + 1000);

            possibleDuplicateCache = new Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>>(personInfoList.PersonInfoList.Length + 1000);

            foreach (var personInfo in personInfoList.PersonInfoList)
            {
                personInfo.Type = type;

                var piwby = new PersonInfoWithoutBirthYear(personInfo);

                cache.Add(personInfo.PersonLink, personInfo);

                //For existing files
                //TODO: Remove next next major release.
                if (!personInfo.BirthYearWasRetrieved && !string.IsNullOrEmpty(personInfo.BirthYear))
                {
                    personInfo.BirthYearWasRetrieved = true;
                }

                if (!possibleDuplicateCache.ContainsKey(piwby))
                {
                    var list = new List<PersonInfo>(1)
                    {
                        personInfo,
                    };

                    possibleDuplicateCache.Add(piwby, list);
                }
                else
                {
                    possibleDuplicateCache[piwby].Add(personInfo);
                }
            }
        }
        else
        {
            cache = new Dictionary<string, PersonInfo>(1000);

            possibleDuplicateCache = new Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>>(1000);
        }
    }

    private static void CreateBackup(string cacheFile)
    {
        var fileBaseName = cacheFile.Substring(0, cacheFile.LastIndexOf("."));

        try
        {
            var fileName = fileBaseName + ".5.xml";

            if (File.Exists(fileName))
            {
                File.Delete(fileName);
            }

            for (var backupNumber = 4; backupNumber > 0; backupNumber--)
            {
                var fileName2 = fileBaseName + "." + backupNumber.ToString() + ".xml";

                if (File.Exists(fileName2))
                {
                    File.Move(fileName2, fileName);
                }

                fileName = fileName2;
            }

            if (File.Exists(cacheFile))
            {
                File.Copy(cacheFile, fileName);
            }
        }
        catch (IOException)
        { }
    }

    internal static void FlushPersonCache()
    {
        FlushPersonCache(CastCache, CastCacheFile);
        FlushPersonCache(CrewCache, CrewCacheFile);
    }

    private static void FlushPersonCache(Dictionary<string, PersonInfo> cache, string cacheFile)
    {
        try
        {
            var personInfoList = new PersonInfos();

            var list = new List<PersonInfo>(cache.Values);

            list.Sort(new Comparison<PersonInfo>(PersonInfo.CompareForSorting));

            personInfoList.PersonInfoList = list.ToArray();
            personInfoList.Serialize(cacheFile);
        }
        catch
        {
            ReportError(MessageBoxTexts.FileCantBeWritten, cacheFile);
        }
    }

    internal static void WriteError(Exception ex, bool forceWrite = false)
    {
        if (forceWrite || DebugMode)
        {
            var xml = new ExceptionXml(ex);

            var now = DateTime.Now;

            var filename = new StringBuilder();

            filename.Append(now.Year);
            filename.Append("-");
            filename.Append(now.Month);
            filename.Append("-");
            filename.Append(now.Day);
            filename.Append("_");
            filename.Append(now.Hour);
            filename.Append("-");
            filename.Append(now.Minute);
            filename.Append("-");
            filename.Append(now.Second);
            filename.Append(".xml");

            if (!Directory.Exists("errors"))
            {
                Directory.CreateDirectory("errors");
            }

            XmlSerializer<ExceptionXml>.Serialize(@"errors\" + filename.ToString(), xml);
        }
    }

    internal static void ReportError(string messageFormat, string fileName)
    {
        var entry = new MessageEntry(string.Format(messageFormat, fileName)
            , MessageBoxTexts.ErrorHeader
            , MessageSeverity.Error);

        Report(entry);
    }
}
