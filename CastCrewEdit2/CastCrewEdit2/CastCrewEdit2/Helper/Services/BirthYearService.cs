using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;

/// <summary>
/// Retrieves birth years for cast/crew rows (row models in display order) without any grid reference.
/// </summary>
/// <remarks>
/// Lookups run in parallel batches of <see cref="IMDbParser.MaxTasks"/> (one per <see cref="PersonInfo.PersonLink"/>),
/// or sequentially when <see cref="DefaultValues.UseBrowserWindowForDownload"/> is set.
/// All settings come from the <see cref="DefaultValues"/> passed in; the service does not read <see cref="Program.DefaultValues"/>.
/// All callbacks are invoked on the calling thread.
/// </remarks>
internal static class BirthYearService
{
    /// <param name="rows">The row models in display order.</param>
    /// <param name="persons">The person cache (<see cref="Program.CastCache"/> / <see cref="Program.CrewCache"/>).</param>
    /// <param name="onBirthYearDetermined">Called with the row index and the birth year to display after a row was looked up.</param>
    /// <param name="onDuplicateAdapted">Called with the row index and the index of the first row with the same <see cref="PersonInfo.PersonLink"/> after the birth year was copied from it.</param>
    internal static void GetBirthYears(IReadOnlyList<PersonInfo> rows
        , Dictionary<string, PersonInfo> persons
        , DefaultValues defaultValues
        , Log log
        , bool isCast
        , Action<MessageEntry> addMessage
        , SetProgress setProgress
        , Action<int, string> onBirthYearDetermined
        , Action<int, int> onDuplicateAdapted)
    {
        var groupedRows = GroupByPersonLink(rows);

        var maxCount = groupedRows.Count;

        var keys = groupedRows.Keys.ToList();

        for (var keyIndex = 0; keyIndex < maxCount;)
        {
            var progress = 0;

            try
            {
                progress = TryGetBirthYearsInTasks(rows
                    , groupedRows
                    , keys
                    , persons
                    , defaultValues
                    , log
                    , isCast
                    , addMessage
                    , onBirthYearDetermined
                    , maxCount
                    , ref keyIndex);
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

        AdaptDuplicateRows(rows
            , groupedRows
            , setProgress
            , onDuplicateAdapted);
    }

    /// <summary>
    /// Groups the row indices by <see cref="PersonInfo.PersonLink"/>, keeping the order of first appearance.
    /// </summary>
    internal static Dictionary<string, List<int>> GroupByPersonLink(IReadOnlyList<PersonInfo> rows)
    {
        var dict = new Dictionary<string, List<int>>(rows.Count);

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var person = rows[rowIndex];

            if (!dict.TryGetValue(person.PersonLink, out var list))
            {
                list = new List<int>(1);

                dict.Add(person.PersonLink, list);
            }

            list.Add(rowIndex);
        }

        return dict;
    }

    private static int TryGetBirthYearsInTasks(IReadOnlyList<PersonInfo> rows
        , Dictionary<string, List<int>> groupedRows
        , List<string> keys
        , Dictionary<string, PersonInfo> persons
        , DefaultValues defaultValues
        , Log log
        , bool isCast
        , Action<MessageEntry> addMessage
        , Action<int, string> onBirthYearDetermined
        , int maxCount
        , ref int keyIndex)
    {
        var maxTasks = (keyIndex + IMDbParser.MaxTasks - 1) < maxCount
            ? IMDbParser.MaxTasks
            : maxCount - keyIndex;

        var rowIndices = new List<int>(maxTasks);

        for (var taskIndex = 0; taskIndex < maxTasks; taskIndex++, keyIndex++)
        {
            rowIndices.Add(groupedRows[keys[keyIndex]].First());
        }

        if (!defaultValues.UseBrowserWindowForDownload)
        {
            GetBirthYearsInParallel(rows
                , rowIndices
                , persons
                , defaultValues
                , log
                , isCast
                , addMessage
                , onBirthYearDetermined);
        }
        else
        {
            GetBirthYearsSequentially(rows
                , rowIndices
                , persons
                , defaultValues
                , log
                , isCast
                , addMessage
                , onBirthYearDetermined);
        }

        return maxTasks;
    }

    private static void GetBirthYearsInParallel(IReadOnlyList<PersonInfo> rows
        , List<int> rowIndices
        , Dictionary<string, PersonInfo> persons
        , DefaultValues defaultValues
        , Log log
        , bool isCast
        , Action<MessageEntry> addMessage
        , Action<int, string> onBirthYearDetermined)
    {
        var tasks = new List<Task<string>>(rowIndices.Count);

        foreach (var rowIndex in rowIndices)
        {
            var person = rows[rowIndex];

            tasks.Add(Task.Run(() => GetBirthYear(persons
                , defaultValues
                , log
                , isCast
                , addMessage
                , person)));
        }

        Task.WaitAll([.. tasks]);

        for (var taskIndex = 0; taskIndex < tasks.Count; taskIndex++)
        {
            NotifyBirthYearDetermined(rowIndices[taskIndex]
                , tasks[taskIndex].Result
                , onBirthYearDetermined);
        }
    }

    private static void GetBirthYearsSequentially(IReadOnlyList<PersonInfo> rows
        , List<int> rowIndices
        , Dictionary<string, PersonInfo> persons
        , DefaultValues defaultValues
        , Log log
        , bool isCast
        , Action<MessageEntry> addMessage
        , Action<int, string> onBirthYearDetermined)
    {
        foreach (var rowIndex in rowIndices)
        {
            var birthYear = GetBirthYear(persons
                , defaultValues
                , log
                , isCast
                , addMessage
                , rows[rowIndex]);

            NotifyBirthYearDetermined(rowIndex
                , birthYear
                , onBirthYearDetermined);
        }
    }

    private static void NotifyBirthYearDetermined(int rowIndex
        , string birthYear
        , Action<int, string> onBirthYearDetermined)
    {
        if (birthYear != null)
        {
            onBirthYearDetermined(rowIndex, birthYear);
        }
    }

    private static void AdaptDuplicateRows(IReadOnlyList<PersonInfo> rows
        , Dictionary<string, List<int>> groupedRows
        , SetProgress setProgress
        , Action<int, int> onDuplicateAdapted)
    {
        foreach (var rowIndices in groupedRows.Values)
        {
            if (rowIndices.Count > 1)
            {
                AdaptDuplicateRowGroup(rows
                    , rowIndices
                    , setProgress
                    , onDuplicateAdapted);
            }
        }
    }

    private static void AdaptDuplicateRowGroup(IReadOnlyList<PersonInfo> rows
        , List<int> rowIndices
        , SetProgress setProgress
        , Action<int, int> onDuplicateAdapted)
    {
        var firstRowIndex = rowIndices[0];

        var firstPerson = rows[firstRowIndex];

        for (var index = 1; index < rowIndices.Count; index++)
        {
            if (!string.IsNullOrEmpty(firstPerson.PersonLink))
            {
                var person = rows[rowIndices[index]];

                person.BirthYear = firstPerson.BirthYear;
                person.FakeBirthYear = firstPerson.FakeBirthYear;
                person.BirthYearWasRetrieved = firstPerson.BirthYearWasRetrieved;

                onDuplicateAdapted(rowIndices[index], firstRowIndex);
            }

            setProgress();
        }
    }

    #region GetBirthYear

    /// <summary>
    /// Looks up the birth year of a single row and updates the row model and the person cache entry.
    /// </summary>
    /// <returns>The birth year to display for the row, or <c>null</c> if the row was skipped (marker row or birth year already known).</returns>
    internal static string GetBirthYear(Dictionary<string, PersonInfo> persons
        , DefaultValues defaultValues
        , Log log
        , bool isCast
        , Action<MessageEntry> addMessage
        , PersonInfo person)
    {
        var castMember = isCast ? (CastInfo)person : null;

        if (person.IsMarkerRow()
            || !string.IsNullOrEmpty(person.BirthYear))
        {
            return null;
        }

        var other = persons[person.PersonLink];

        if (BirthYearParser.ForcedFakeBirthYears.ContainsKey(person.PersonLink))
        {
            UseForcedFakeBirthYear(person
                , other
                , defaultValues
                , log
                , castMember
                , addMessage);

            var result = other.FakeBirthYear;
            return result;
        }
        else if (defaultValues.TakeBirthYearFromLocalCache)
        {
            UseBirthYearFromLocalCache(person
                , other
                , defaultValues
                , log
                , castMember
                , addMessage);
        }
        else
        {
            DownloadBirthYear(person
                , other
                , defaultValues
                , log
                , castMember
                , addMessage);
        }

        var birthYear = person.BirthYear;
        return birthYear;
    }

    private static void UseForcedFakeBirthYear(PersonInfo person
        , PersonInfo other
        , DefaultValues defaultValues
        , Log log
        , CastInfo castMember
        , Action<MessageEntry> addMessage)
    {
        string previousBirthYear = null;

        if (!string.IsNullOrEmpty(other.BirthYear))
        {
            previousBirthYear = other.BirthYear;
        }
        else if (!string.IsNullOrEmpty(other.FakeBirthYear))
        {
            previousBirthYear = other.FakeBirthYear;
        }

        other.BirthYear = string.Empty;
        other.FakeBirthYear = BirthYearParser.ForcedFakeBirthYears[person.PersonLink].ToString();
        other.BirthYearWasRetrieved = false;

        person.BirthYear = other.BirthYear;
        person.FakeBirthYear = other.FakeBirthYear;
        person.BirthYearWasRetrieved = other.BirthYearWasRetrieved;

        if (!string.IsNullOrEmpty(previousBirthYear) && previousBirthYear != other.FakeBirthYear)
        {
            ShowBirthYearMessageBox(log
                , person
                , previousBirthYear
                , defaultValues.UseFakeBirthYears
                , castMember
                , addMessage);
        }
    }

    private static void UseBirthYearFromLocalCache(PersonInfo person
        , PersonInfo other
        , DefaultValues defaultValues
        , Log log
        , CastInfo castMember
        , Action<MessageEntry> addMessage)
    {
        var cacheEntryIsEmpty = string.IsNullOrEmpty(other.BirthYear);

        if (!other.BirthYearWasRetrieved
            || (cacheEntryIsEmpty && defaultValues.RetrieveBirthYearWhenLocalCacheEmpty))
        {
            RetrieveBirthYear(person
                , other
                , defaultValues.UseFakeBirthYears
                , log
                , castMember
                , addMessage);
        }
        else if (cacheEntryIsEmpty)
        {
            person.BirthYear = other.BirthYear;
            person.BirthYearWasRetrieved = other.BirthYearWasRetrieved;
        }
        else
        {
            TakeCachedBirthYear(person
                , other
                , defaultValues
                , log
                , castMember
                , addMessage);
        }
    }

    private static void TakeCachedBirthYear(PersonInfo person
        , PersonInfo other
        , DefaultValues defaultValues
        , Log log
        , CastInfo castMember
        , Action<MessageEntry> addMessage)
    {
        person.BirthYear = other.BirthYear;
        person.BirthYearWasRetrieved = other.BirthYearWasRetrieved;

        if (!string.IsNullOrEmpty(other.FakeBirthYear))
        {
            ShowBirthYearMessageBox(log
                , other
                , person.FakeBirthYear
                , defaultValues.UseFakeBirthYears
                , castMember
                , addMessage);

            person.FakeBirthYear = null;
            other.FakeBirthYear = null;
        }
    }

    private static void DownloadBirthYear(PersonInfo person
        , PersonInfo other
        , DefaultValues defaultValues
        , Log log
        , CastInfo castMember
        , Action<MessageEntry> addMessage)
    {
        var previousBirthYear = other.BirthYear;

        RetrieveBirthYear(person
            , other
            , defaultValues.UseFakeBirthYears
            , log
            , castMember
            , addMessage);

        if (!string.IsNullOrEmpty(person.BirthYear) && !string.IsNullOrEmpty(previousBirthYear))
        {
            if (person.BirthYear != previousBirthYear)
            {
                ShowBirthYearMessageBox(log
                    , person
                    , previousBirthYear
                    , defaultValues.UseFakeBirthYears
                    , castMember
                    , addMessage);
            }
        }
        else if (string.IsNullOrEmpty(person.BirthYear) && !string.IsNullOrEmpty(previousBirthYear))
        {
            ShowBirthYearMessageBox(log
                , person
                , previousBirthYear
                , defaultValues.UseFakeBirthYears
                , castMember
                , addMessage);
        }
    }

    private static void RetrieveBirthYear(PersonInfo person
        , PersonInfo other
        , bool useFakeBirthYears
        , Log log
        , CastInfo castMember
        , Action<MessageEntry> addMessage)
    {
        BirthYearParser.GetBirthYear(person);

        other.BirthYear = person.BirthYear;

        other.BirthYearWasRetrieved = true;

        if (!string.IsNullOrEmpty(other.BirthYear) && !string.IsNullOrEmpty(other.FakeBirthYear))
        {
            ShowBirthYearMessageBox(log
                , other
                , person.FakeBirthYear
                , useFakeBirthYears
                , castMember
                , addMessage);

            person.FakeBirthYear = null;
            other.FakeBirthYear = null;
        }
    }

    private static void ShowBirthYearMessageBox(Log log
        , PersonInfo person
        , string previousBirthYear
        , bool useFakeBirthYears
        , CastInfo castMember
        , Action<MessageEntry> addMessage)
    {
        var old = new PersonInfo(person)
        {
            BirthYear = previousBirthYear,
        };

        var text = castMember != null
            ? string.Format(MessageBoxTexts.BirthYearCastHasChanged
                , old.FormatPersonNameWithoutMarkers()
                , old.FormatActorNameWithBirthYearWithMarkers(useFakeBirthYears)
                , person.FormatActorNameWithBirthYearWithMarkers(useFakeBirthYears)
                , old.PersonLink)
            : string.Format(MessageBoxTexts.BirthYearCrewHasChanged
                , old.FormatPersonNameWithoutMarkers()
                , old.FormatActorNameWithBirthYearWithMarkers(useFakeBirthYears)
                , person.FormatActorNameWithBirthYearWithMarkers(useFakeBirthYears)
                , old.PersonLink);

        var logText = castMember != null
            ? string.Format(MessageBoxTexts.BirthYearCastHasChanged
                , old.FormatPersonNameWithoutMarkers()
                , old.FormatActorNameWithBirthYearWithMarkersAsHtml(useFakeBirthYears, new[] { person })
                , person.FormatActorNameWithBirthYearWithMarkersAsHtml(useFakeBirthYears, new[] { old })
                , PersonInfoHelper.CreatePersonLinkHtml(old))
            : string.Format(MessageBoxTexts.BirthYearCrewHasChanged
                , old.FormatPersonNameWithoutMarkers()
                , old.FormatActorNameWithBirthYearWithMarkersAsHtml(useFakeBirthYears, new[] { person })
                , person.FormatActorNameWithBirthYearWithMarkersAsHtml(useFakeBirthYears, new[] { old })
                , PersonInfoHelper.CreatePersonLinkHtml(old));

        log.AppendParagraph(logText);

        addMessage(new MessageEntry(text
            , MessageBoxTexts.WarningHeader
            , MessageSeverity.Warning));
    }

    #endregion
}
