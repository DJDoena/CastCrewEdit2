using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using DoenaSoft.DVDProfiler.DVDProfilerXML;
using DoenaSoft.DVDProfiler.DVDProfilerXML.Version400;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;

/// <summary>
/// Checks an exported person against the possible-duplicates cache (same name, different IMDb link) and
/// assigns real or fake birth years to the exported entry. Works on the model, not on grid rows.
/// </summary>
internal sealed class DuplicateChecker
{
    internal static DuplicateChecker Cast { get; } = new DuplicateChecker(true);

    internal static DuplicateChecker Crew { get; } = new DuplicateChecker(false);

    private readonly bool _isCast;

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
        => _isCast ? DataGridViewTexts.Cast : DataGridViewTexts.Crew;

    private Dictionary<PersonInfoWithoutBirthYear, List<PersonInfo>> PossibleDuplicatesCache
        => _isCast ? Program.PossibleCastDuplicateCache : Program.PossibleCrewDuplicateCache;

    private Dictionary<string, PersonInfo> PersonCache
        => _isCast ? Program.CastCache : Program.CrewCache;

    /// <summary>
    /// Snapshot of the identifying fields of a row model as shown in the grid (missing names become <c>""</c>).
    /// </summary>
    internal static PersonInfo CreateLookupPerson(PersonInfo person, string type)
        => new PersonInfo()
        {
            LastName = person.LastName ?? string.Empty,
            MiddleName = person.MiddleName ?? string.Empty,
            FirstName = person.FirstName ?? string.Empty,
            BirthYear = person.GetDisplayBirthYear() ?? string.Empty,
            PersonLink = person.PersonLink,
            Type = type,
        };

    internal void Check(Log log, PersonInfo person, bool useFakeBirthYears, IPerson clipboardPerson, Action<MessageEntry> addMessage)
    {
        var rowPerson = CreateLookupPerson(person, this.Type);

        var piwby = new PersonInfoWithoutBirthYear(rowPerson);

        var confirmedPossibleDuplicates = this.ConfirmedPossibleDuplicates;

        if (!confirmedPossibleDuplicates.ContainsKey(piwby))
        {
            var personCache = this.PersonCache;

            var list = this.PossibleDuplicatesCache[piwby];

            var newFakeBirthYears = new List<PersonInfo>(list.Count);

            if (list.Count > 1)
            {
                var birthYears = new Dictionary<string, List<PersonInfo>>(list.Count);

                var hasBlankEntries = false;

                foreach (var item in list)
                {
                    var cachePerson = personCache[item.PersonLink];

                    if (!string.IsNullOrEmpty(cachePerson.BirthYear))
                    {
                        item.BirthYear = cachePerson.BirthYear;

                        ConsolidateBirthYears(birthYears, item, item.BirthYear);

                        if (rowPerson.PersonLink == item.PersonLink)
                        {
                            clipboardPerson.BirthYear = int.Parse(item.BirthYear);
                        }
                    }
                    else
                    {
                        if (useFakeBirthYears)
                        {
                            var fakeBirthYear = this.CreateFakeBirthYear(clipboardPerson, newFakeBirthYears, item, cachePerson, rowPerson, addMessage);

                            ConsolidateBirthYears(birthYears, item, fakeBirthYear);
                        }
                        else
                        {
                            hasBlankEntries = true;

                            ConsolidateBirthYears(birthYears, item, string.Empty);

                            if (!string.IsNullOrEmpty(item.FakeBirthYear) && rowPerson.PersonLink == item.PersonLink)
                            {
                                this.ShowBirthYearMessageBox(log, item, addMessage);
                            }
                        }
                    }
                }

                if (newFakeBirthYears.Count > 1)
                {
                    ShowMultipleNamesMessageBox(log, newFakeBirthYears, MessageBoxTexts.NewFakeBirthYears, addMessage, false);
                }

                foreach (var kvp in birthYears)
                {
                    if (kvp.Value.Count > 1)
                    {
                        this.ShowDuplicatesMessageBox(log, piwby, kvp.Value, MessageBoxTexts.PossibleSameYearDuplicates, addMessage, Program.DefaultValues.DisableDuplicatesMessageBox);
                    }
                }

                if (hasBlankEntries && birthYears.Count > 1)
                {
                    this.ShowDuplicatesMessageBox(log, piwby, list, MessageBoxTexts.PossibleDuplicates, addMessage, false);
                }
            }
            else if (useFakeBirthYears)
            {
                var cachePerson = personCache[list[0].PersonLink];

                this.CreateFakeBirthYear(clipboardPerson, newFakeBirthYears, list[0], cachePerson, rowPerson, addMessage);
            }
            else if (!string.IsNullOrEmpty(list[0].FakeBirthYear))
            {
                this.ShowBirthYearMessageBox(log, list[0], addMessage);
            }
        }
    }

    private string CreateFakeBirthYear(IPerson clipboardPerson, List<PersonInfo> newFakeBirthYears, PersonInfo item, PersonInfo cachePerson, PersonInfo rowPerson, Action<MessageEntry> addMessage)
    {
        string fakeBirthYear;

        if (!string.IsNullOrEmpty(cachePerson.BirthYear)) //If we already have a BY, why not use it
        {
            fakeBirthYear = cachePerson.BirthYear;
        }
        else if (string.IsNullOrEmpty(cachePerson.FakeBirthYear))
        {
            fakeBirthYear = PersonInfoHelper.CreateFakeBirthYearAsString(cachePerson, _isCast, addMessage);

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

    private void ShowDuplicatesMessageBox(Log log, PersonInfoWithoutBirthYear piwby, List<PersonInfo> list, string messageId, Action<MessageEntry> addMessage, bool ignoreMesssageBox)
    {
        ShowMultipleNamesMessageBox(log, list, messageId, addMessage, ignoreMesssageBox);

        if (!this.ConfirmedPossibleDuplicates.ContainsKey(piwby))
        {
            this.ConfirmedPossibleDuplicates.Add(piwby, true);
        }
    }

    private static void ShowMultipleNamesMessageBox(Log log, List<PersonInfo> list, string messageId, Action<MessageEntry> addMessage, bool ignoreMesssageBox)
    {
        var nameList = new StringBuilder();

        var nameListLog = new StringBuilder();

        var useFakeBirthNames = Program.DefaultValues.UseFakeBirthYears;

        foreach (var item in list)
        {
            nameList.Append(item.PersonLink);
            nameList.Append(": ");
            nameList.AppendLine(item.FormatActorNameWithBirthYearWithMarkers(useFakeBirthNames, true));

            nameListLog.Append(PersonInfoHelper.CreatePersonLinkHtml(item));
            nameListLog.Append(": ");
            nameListLog.AppendLine(item.FormatActorNameWithBirthYearWithMarkersAsHtml(useFakeBirthNames, true, list));
        }

        var messageText = string.Format(messageId, nameList.ToString());

        var logText = string.Format(messageId, nameListLog.ToString());

        log.AppendParagraph(logText);

        if (!ignoreMesssageBox)
        {
            addMessage(new MessageEntry(messageText, MessageBoxTexts.WarningHeader, MessageBoxButtons.OK, MessageBoxIcon.Warning));
        }
    }

    private void ShowBirthYearMessageBox(Log log, PersonInfo person, Action<MessageEntry> addMessage)
    {
        string text;
        string logText;
        if (_isCast)
        {
            text = string.Format(MessageBoxTexts.BirthYearCastHasChanged, person.FormatPersonNameWithoutMarkers(), person.FormatActorNameWithBirthYearWithMarkers(true), person.FormatActorNameWithBirthYearWithMarkers(false), person.PersonLink);

            logText = string.Format(MessageBoxTexts.BirthYearCastHasChanged, person.FormatPersonNameWithoutMarkers(), person.FormatActorNameWithBirthYearWithMarkersAsHtml(true, null), person.FormatActorNameWithBirthYearWithMarkersAsHtml(false, null), PersonInfoHelper.CreatePersonLinkHtml(person));
        }
        else
        {
            text = string.Format(MessageBoxTexts.BirthYearCrewHasChanged, person.FormatPersonNameWithoutMarkers(), person.FormatActorNameWithBirthYearWithMarkers(true), person.FormatActorNameWithBirthYearWithMarkers(false), person.PersonLink);

            logText = string.Format(MessageBoxTexts.BirthYearCrewHasChanged, person.FormatPersonNameWithoutMarkers(), person.FormatActorNameWithBirthYearWithMarkersAsHtml(true, null), person.FormatActorNameWithBirthYearWithMarkersAsHtml(false, null), PersonInfoHelper.CreatePersonLinkHtml(person));
        }

        log.AppendParagraph(logText);

        addMessage(new MessageEntry(text, MessageBoxTexts.WarningHeader, MessageBoxButtons.OK, MessageBoxIcon.Warning));
    }

    private static void ConsolidateBirthYears(Dictionary<string, List<PersonInfo>> birthYears, PersonInfo item, string birthYear)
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
