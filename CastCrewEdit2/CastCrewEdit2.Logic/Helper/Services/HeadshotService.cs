using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;

/// <summary>
/// Retrieves headshots for cast/crew rows (row models in display order) without any grid reference.
/// </summary>
/// <remarks>
/// Rows are processed in batches of <see cref="IMDbParser.MaxTasks"/>, in parallel or sequentially when
/// <see cref="DefaultValues.UseBrowserWindowForDownload"/> is set. Each <see cref="PersonInfo.PersonLink"/> is processed only once.
/// </remarks>
internal static class HeadshotService
{
    internal static void GetHeadshots(IReadOnlyList<PersonInfo> rows
        , DefaultValues defaultValues
        , bool isCast
        , Action<MessageEntry> addMessage
        , SetProgress setProgress)
        => GetHeadshots(rows
            , defaultValues.UseBrowserWindowForDownload
            , person => HeadshotGetter.Get(defaultValues.UseFakeBirthYears
                , defaultValues.OverwriteExistingImages
                , isCast
                , addMessage
                , person)
            , setProgress);

    internal static void GetHeadshots(IReadOnlyList<PersonInfo> rows
        , bool useBrowserWindow
        , Action<PersonInfo> getHeadshot
        , SetProgress setProgress)
    {
        var maxCount = rows.Count;

        var processedItems = new HashSet<string>();

        for (var rowIndex = 0; rowIndex < maxCount;)
        {
            var progress = 0;

            try
            {
                progress = TryGetHeadshotsInTask(rows
                    , useBrowserWindow
                    , getHeadshot
                    , maxCount
                    , processedItems
                    , ref rowIndex);
            }
            catch (AggregateException aggrEx)
            {
                ExceptionDispatchInfo.Capture(aggrEx.InnerExceptions.First()).Throw();

                throw;
            }

            for (var current = 0; current < progress; current++)
            {
                setProgress();
            }
        }
    }

    private static int TryGetHeadshotsInTask(IReadOnlyList<PersonInfo> rows
        , bool useBrowserWindow
        , Action<PersonInfo> getHeadshot
        , int maxCount
        , HashSet<string> processedItems
        , ref int rowIndex)
    {
        var maxTasks = (rowIndex + IMDbParser.MaxTasks - 1) < maxCount
            ? IMDbParser.MaxTasks
            : maxCount - rowIndex;

        if (!useBrowserWindow)
        {
            var tasks = new List<Task>(maxTasks);

            for (var taskIndex = 0; taskIndex < maxTasks; taskIndex++, rowIndex++)
            {
                var person = rows[rowIndex];

                if (processedItems.Add(person.PersonLink))
                {
                    tasks.Add(Task.Run(() => getHeadshot(person)));
                }
            }

            Task.WaitAll([.. tasks]);
        }
        else
        {
            for (var taskIndex = 0; taskIndex < maxTasks; taskIndex++, rowIndex++)
            {
                var person = rows[rowIndex];

                if (processedItems.Add(person.PersonLink))
                {
                    getHeadshot(person);
                }
            }
        }

        return maxTasks;
    }
}
