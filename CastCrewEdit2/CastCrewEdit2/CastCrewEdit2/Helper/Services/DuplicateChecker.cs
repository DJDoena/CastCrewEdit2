using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using DoenaSoft.DVDProfiler.DVDProfilerXML;
using System;
using System.Collections.Generic;
using System.Text;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;

/// <summary>
/// Checks an exported person against the possible-duplicates cache (same name, different IMDb link) and
/// assigns real or fake birth years to the exported entry. Works on the model, not on grid rows.
/// </summary>
internal sealed class DuplicateChecker
{
    internal static DuplicateChecker Cast { get; }

    internal static DuplicateChecker Crew { get; }

    private readonly bool _isCast;

    static DuplicateChecker()
    {
        Cast = new DuplicateChecker(true);

        Crew = new DuplicateChecker(false);
    }

    private DuplicateChecker(bool isCast)
    {
        _isCast = isCast;

        this.ConfirmedPossibleDuplicates = new Dictionary<PersonInfoWithoutBirthYear, bool>();
    }

    /// <summary>
    /// Names the user has already been warned about in this session.
    /// </summary>
    internal Dictionary<PersonInfoWithoutBirthYear, bool> ConfirmedPossibleDuplicates { get; }

    private string Type
        => _isCast ? PersonTypes.Cast : PersonTypes.Crew;

    private Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> PossibleDuplicatesCache
        => _isCast ? Program.PossibleCastDuplicateCache : Program.PossibleCrewDuplicateCache;

    private Dictionary<string, PersonInfo> PersonCache
        => _isCast ? Program.CastCache : Program.CrewCache;

    /// <summary>
    /// Snapshot of the identifying fields of a row model as shown in the grid (missing names become <c>""</c>).
    /// </summary>
    internal static PersonInfo CreateLookupPerson(PersonInfo person, string type)
        => new()
        {
            LastName = person.LastName ?? string.Empty,
            MiddleName = person.MiddleName ?? string.Empty,
            FirstName = person.FirstName ?? string.Empty,
            BirthYear = person.GetDisplayBirthYear() ?? string.Empty,
            PersonLink = person.PersonLink,
            Type = type,
        };

    internal void Check(Log log
        , PersonInfo person
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , IPerson clipboardPerson
        , Action<MessageEntry> addMessage)
    {
        var rowPerson = CreateLookupPerson(person, this.Type);

        var piwby = new PersonInfoWithoutBirthYear(rowPerson);

        if (this.ConfirmedPossibleDuplicates.ContainsKey(piwby))
        {
            return;
        }

        var personCache = this.PersonCache;

        var list = this.PossibleDuplicatesCache[piwby];

        var newFakeBirthYears = new List<PersonInfo>(list.Count);

        if (list.Count > 1)
        {
            this.CheckPossibleDuplicates(log
                , rowPerson
                , piwby
                , list
                , newFakeBirthYears
                , useFakeBirthYears
                , disableDuplicatesMessageBox
                , clipboardPerson
                , addMessage);
        }
        else if (useFakeBirthYears)
        {
            var cachePerson = personCache[list[0].PersonLink];

            this.CreateFakeBirthYear(clipboardPerson
                , newFakeBirthYears
                , list[0]
                , cachePerson
                , rowPerson
                , addMessage);
        }
        else if (!string.IsNullOrEmpty(list[0].FakeBirthYear))
        {
            this.ShowBirthYearMessageBox(log
                , list[0]
                , addMessage);
        }
    }

    private void CheckPossibleDuplicates(Log log
        , PersonInfo rowPerson
        , PersonInfoWithoutBirthYear piwby
        , List<PersonInfo> list
        , List<PersonInfo> newFakeBirthYears
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , IPerson clipboardPerson
        , Action<MessageEntry> addMessage)
    {
        var birthYears = new Dictionary<string, List<PersonInfo>>(list.Count);

        var hasBlankEntries = false;

        foreach (var item in list)
        {
            var isBlankEntry = this.AddCandidateBirthYear(log
                , rowPerson
                , item
                , birthYears
                , newFakeBirthYears
                , useFakeBirthYears
                , clipboardPerson
                , addMessage);

            hasBlankEntries |= isBlankEntry;
        }

        if (newFakeBirthYears.Count > 1)
        {
            ShowMultipleNamesMessageBox(log
                , newFakeBirthYears
                , MessageBoxTexts.NewFakeBirthYears
                , useFakeBirthYears
                , addMessage
                , false);
        }

        foreach (var kvp in birthYears)
        {
            if (kvp.Value.Count > 1)
            {
                this.ShowDuplicatesMessageBox(log
                    , piwby
                    , kvp.Value
                    , MessageBoxTexts.PossibleSameYearDuplicates
                    , useFakeBirthYears
                    , addMessage
                    , disableDuplicatesMessageBox);
            }
        }

        if (hasBlankEntries && birthYears.Count > 1)
        {
            this.ShowDuplicatesMessageBox(log
                , piwby
                , list
                , MessageBoxTexts.PossibleDuplicates
                , useFakeBirthYears
                , addMessage
                , false);
        }
    }

    /// <summary>
    /// Adds the (real, fake or blank) birth year of a duplicate candidate to <paramref name="birthYears"/>.
    /// Returns <c>true</c> if the candidate has no birth year at all.
    /// </summary>
    private bool AddCandidateBirthYear(Log log
        , PersonInfo rowPerson
        , PersonInfo item
        , Dictionary<string, List<PersonInfo>> birthYears
        , List<PersonInfo> newFakeBirthYears
        , bool useFakeBirthYears
        , IPerson clipboardPerson
        , Action<MessageEntry> addMessage)
    {
        var cachePerson = this.PersonCache[item.PersonLink];

        var isBlankEntry = false;

        if (!string.IsNullOrEmpty(cachePerson.BirthYear))
        {
            item.BirthYear = cachePerson.BirthYear;

            ConsolidateBirthYears(birthYears
                , item
                , item.BirthYear);

            if (rowPerson.PersonLink == item.PersonLink)
            {
                clipboardPerson.BirthYear = int.Parse(item.BirthYear);
            }
        }
        else if (useFakeBirthYears)
        {
            var fakeBirthYear = this.CreateFakeBirthYear(clipboardPerson
                , newFakeBirthYears
                , item
                , cachePerson
                , rowPerson
                , addMessage);

            ConsolidateBirthYears(birthYears
                , item
                , fakeBirthYear);
        }
        else
        {
            isBlankEntry = true;

            ConsolidateBirthYears(birthYears
                , item
                , string.Empty);

            if (!string.IsNullOrEmpty(item.FakeBirthYear) && rowPerson.PersonLink == item.PersonLink)
            {
                this.ShowBirthYearMessageBox(log
                    , item
                    , addMessage);
            }
        }

        return isBlankEntry;
    }

    private string CreateFakeBirthYear(IPerson clipboardPerson
        , List<PersonInfo> newFakeBirthYears
        , PersonInfo item
        , PersonInfo cachePerson
        , PersonInfo rowPerson
        , Action<MessageEntry> addMessage)
    {
        string fakeBirthYear;

        if (!string.IsNullOrEmpty(cachePerson.BirthYear)) //If we already have a BY, why not use it
        {
            fakeBirthYear = cachePerson.BirthYear;
        }
        else if (string.IsNullOrEmpty(cachePerson.FakeBirthYear))
        {
            fakeBirthYear = PersonInfoHelper.CreateFakeBirthYearAsString(cachePerson
                , _isCast
                , addMessage);

            item.FakeBirthYear = fakeBirthYear;

            cachePerson.FakeBirthYear = item.FakeBirthYear;

            newFakeBirthYears.Add(item);
        }
        else
        {
            fakeBirthYear = cachePerson.FakeBirthYear;
        }

        if (rowPerson.PersonLink == cachePerson.PersonLink)
        {
            if (!string.IsNullOrEmpty(fakeBirthYear))
            {
                clipboardPerson.BirthYear = int.Parse(fakeBirthYear);
            }
        }

        return fakeBirthYear;
    }

    private void ShowDuplicatesMessageBox(Log log
        , PersonInfoWithoutBirthYear piwby
        , List<PersonInfo> list
        , string messageId
        , bool useFakeBirthYears
        , Action<MessageEntry> addMessage
        , bool ignoreMesssageBox)
    {
        ShowMultipleNamesMessageBox(log
            , list
            , messageId
            , useFakeBirthYears
            , addMessage
            , ignoreMesssageBox);

        if (!this.ConfirmedPossibleDuplicates.ContainsKey(piwby))
        {
            this.ConfirmedPossibleDuplicates.Add(piwby, true);
        }
    }

    private static void ShowMultipleNamesMessageBox(Log log
        , List<PersonInfo> list
        , string messageId
        , bool useFakeBirthYears
        , Action<MessageEntry> addMessage
        , bool ignoreMesssageBox)
    {
        var nameList = new StringBuilder();

        var nameListLog = new StringBuilder();

        foreach (var item in list)
        {
            nameList.Append(item.PersonLink);
            nameList.Append(": ");
            nameList.AppendLine(item.FormatActorNameWithBirthYearWithMarkers(useFakeBirthYears, true));

            nameListLog.Append(PersonInfoHelper.CreatePersonLinkHtml(item));
            nameListLog.Append(": ");
            nameListLog.AppendLine(item.FormatActorNameWithBirthYearWithMarkersAsHtml(useFakeBirthYears
                , true
                , list));
        }

        var messageText = string.Format(messageId, nameList.ToString());

        var logText = string.Format(messageId, nameListLog.ToString());

        log.AppendParagraph(logText);

        if (!ignoreMesssageBox)
        {
            addMessage(new MessageEntry(messageText
                , MessageBoxTexts.WarningHeader
                , MessageSeverity.Warning));
        }
    }

    private void ShowBirthYearMessageBox(Log log
        , PersonInfo person
        , Action<MessageEntry> addMessage)
    {
        string text;
        string logText;
        if (_isCast)
        {
            text = string.Format(MessageBoxTexts.BirthYearCastHasChanged
                , person.FormatPersonNameWithoutMarkers()
                , person.FormatActorNameWithBirthYearWithMarkers(true)
                , person.FormatActorNameWithBirthYearWithMarkers(false)
                , person.PersonLink);

            logText = string.Format(MessageBoxTexts.BirthYearCastHasChanged
                , person.FormatPersonNameWithoutMarkers()
                , person.FormatActorNameWithBirthYearWithMarkersAsHtml(true, null)
                , person.FormatActorNameWithBirthYearWithMarkersAsHtml(false, null)
                , PersonInfoHelper.CreatePersonLinkHtml(person));
        }
        else
        {
            text = string.Format(MessageBoxTexts.BirthYearCrewHasChanged
                , person.FormatPersonNameWithoutMarkers()
                , person.FormatActorNameWithBirthYearWithMarkers(true)
                , person.FormatActorNameWithBirthYearWithMarkers(false)
                , person.PersonLink);

            logText = string.Format(MessageBoxTexts.BirthYearCrewHasChanged
                , person.FormatPersonNameWithoutMarkers()
                , person.FormatActorNameWithBirthYearWithMarkersAsHtml(true, null)
                , person.FormatActorNameWithBirthYearWithMarkersAsHtml(false, null)
                , PersonInfoHelper.CreatePersonLinkHtml(person));
        }

        log.AppendParagraph(logText);

        addMessage(new MessageEntry(text
            , MessageBoxTexts.WarningHeader
            , MessageSeverity.Warning));
    }

    private static void ConsolidateBirthYears(Dictionary<string, List<PersonInfo>> birthYears
        , PersonInfo item
        , string birthYear)
    {
        if (birthYears.TryGetValue(birthYear, out var sameYearList))
        {
            sameYearList.Add(item);
        }
        else
        {
            sameYearList = new List<PersonInfo>(4)
            {
                item,
            };

            birthYears.Add(birthYear, sameYearList);
        }
    }
}
