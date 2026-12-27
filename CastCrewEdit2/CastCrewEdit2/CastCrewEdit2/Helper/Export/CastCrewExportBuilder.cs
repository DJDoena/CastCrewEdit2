using DoenaSoft.DVDProfiler.CastCrewEdit2.Extended;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;
using DoenaSoft.DVDProfiler.DVDProfilerXML;
using DoenaSoft.DVDProfiler.DVDProfilerXML.Version400;
using System;
using System.Collections.Generic;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Export;

/// <summary>
/// Builds the DVD Profiler cast/crew XML objects from the row models (<see cref="CastInfo"/>/<see cref="CrewInfo"/>) in display order.
/// </summary>
internal static class CastCrewExportBuilder
{
    #region Cast

    internal static CastInformation BuildCast(IReadOnlyList<CastInfo> rows
        , string fallbackTitle
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage
        , bool embedded)
    {
        var ci = new CastInformation();

        FillCast(ci
            , rows
            , fallbackTitle
            , log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , addMessage
            , embedded
            , _ => new CastMember()
            , _ => new Divider());

        return ci;
    }

    internal static ExtendedCastInformation BuildExtendedCast(IReadOnlyList<CastInfo> rows
        , string fallbackTitle
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage)
    {
        var ci = new ExtendedCastInformation();

        if (rows.Count > 0)
        {
            ci.ImdbLink = rows[0].PersonLink;
        }

        FillCast(ci
            , rows
            , fallbackTitle
            , log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , addMessage
            , false
            , row => new ExtendedCastMember() { ImdbLink = row.PersonLink, }
            , row => new ExtendedCastDivider() { ImdbLink = row.PersonLink, });

        return ci;
    }

    internal static void FillCast(CastInformation ci
        , IReadOnlyList<CastInfo> rows
        , string fallbackTitle
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage
        , bool embedded
        , Func<CastInfo, CastMember> createCastMember
        , Func<CastInfo, Divider> createCastDivider)
    {
        var offset = SetTitle(rows
            , fallbackTitle
            , title => ci.Title = title);

        ci.CastList = new object[rows.Count + offset];

        offset = 0;

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];

            if (row.FirstName == FirstNames.Title)
            {
                offset = -1;

                continue;
            }

            FillCastEntry(ci.CastList
                , rowIndex + offset
                , row
                , log
                , useFakeBirthYears
                , disableDuplicatesMessageBox
                , addMessage
                , embedded
                , createCastMember
                , createCastDivider);
        }
    }

    private static void FillCastEntry(object[] castList
        , int index
        , CastInfo row
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage
        , bool embedded
        , Func<CastInfo, CastMember> createCastMember
        , Func<CastInfo, Divider> createCastDivider)
    {
        if (row.FirstName == FirstNames.Divider)
        {
            var divider = createCastDivider(row);

            castList[index] = divider;

            divider.Caption = GetEpisodeCaption(row);
            divider.Type = DividerType.Episode;
        }
        else
        {
            var castMember = createCastMember(row);

            castList[index] = castMember;

            SetName(castMember, row);

            if (row.Role != null)
            {
                castMember.Role = row.Role;
            }

            if (row.Voice != null)
            {
                castMember.Voice = bool.Parse(row.Voice);
            }

            if (row.Uncredited != null)
            {
                castMember.Uncredited = bool.Parse(row.Uncredited);
            }

            if (row.CreditedAs != null)
            {
                castMember.CreditedAs = row.CreditedAs;
            }

            if (!embedded)
            {
                DuplicateChecker.Cast.Check(log
                    , row
                    , useFakeBirthYears
                    , disableDuplicatesMessageBox
                    , castMember
                    , addMessage);
            }
        }
    }

    #endregion

    #region Crew

    internal static CrewInformation BuildCrew(IReadOnlyList<CrewInfo> rows
        , string fallbackTitle
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage
        , bool embedded)
    {
        var ci = new CrewInformation();

        FillCrew(ci
            , rows
            , fallbackTitle
            , log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , addMessage
            , embedded
            , _ => new CrewMember()
            , _ => new CrewDivider());

        return ci;
    }

    internal static ExtendedCrewInformation BuildExtendedCrew(IReadOnlyList<CrewInfo> rows
        , string fallbackTitle
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage)
    {
        var ci = new ExtendedCrewInformation();

        if (rows.Count > 0)
        {
            ci.ImdbLink = rows[0].PersonLink;
        }

        FillCrew(ci
            , rows
            , fallbackTitle
            , log
            , useFakeBirthYears
            , disableDuplicatesMessageBox
            , addMessage
            , false
            , row => new ExtendedCrewMember() { ImdbLink = row.PersonLink, }
            , row => new ExtendedCrewDivider() { ImdbLink = row.PersonLink, });

        return ci;
    }

    internal static void FillCrew(CrewInformation ci
        , IReadOnlyList<CrewInfo> rows
        , string fallbackTitle
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage
        , bool embedded
        , Func<CrewInfo, CrewMember> createCrewMember
        , Func<CrewInfo, CrewDivider> createCrewDivider)
    {
        var offset = SetTitle(rows
            , fallbackTitle
            , title => ci.Title = title);

        ci.CrewList = new object[rows.Count + offset];

        offset = 0;

        for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];

            if (row.FirstName == FirstNames.Title)
            {
                offset = -1;

                continue;
            }

            FillCrewEntry(ci.CrewList
                , rowIndex + offset
                , row
                , log
                , useFakeBirthYears
                , disableDuplicatesMessageBox
                , addMessage
                , embedded
                , createCrewMember
                , createCrewDivider);
        }
    }

    private static void FillCrewEntry(object[] crewList
        , int index
        , CrewInfo row
        , Log log
        , bool useFakeBirthYears
        , bool disableDuplicatesMessageBox
        , Action<MessageEntry> addMessage
        , bool embedded
        , Func<CrewInfo, CrewMember> createCrewMember
        , Func<CrewInfo, CrewDivider> createCrewDivider)
    {
        if (row.FirstName == FirstNames.Divider)
        {
            var divider = createCrewDivider(row);

            crewList[index] = divider;

            divider.Caption = GetEpisodeCaption(row);
            divider.Type = DividerType.Episode;
        }
        else if (row.FirstName == FirstNames.GroupDividerStart)
        {
            var divider = createCrewDivider(row);

            crewList[index] = divider;

            divider.Caption = row.MiddleName != null
                ? (row.MiddleName.Trim() + " ").Trim()
                : string.Empty;

            if (row.CreditType != null)
            {
                divider.CreditType = row.CreditType;
            }

            divider.Type = DividerType.Group;
        }
        else if (row.FirstName == FirstNames.GroupDividerEnd)
        {
            var divider = createCrewDivider(row);

            crewList[index] = divider;

            if (row.CreditType != null)
            {
                divider.CreditType = row.CreditType;
            }

            divider.Type = DividerType.EndDiv;
        }
        else
        {
            var crewMember = createCrewMember(row);

            crewList[index] = crewMember;

            SetName(crewMember, row);

            if (row.CreditType != null)
            {
                crewMember.CreditType = row.CreditType;
            }

            if (row.CreditSubtype != null)
            {
                crewMember.CreditSubtype = row.CreditSubtype;
            }

            if (row.CustomRole != null)
            {
                crewMember.CustomRole = row.CustomRole;

                if (!string.IsNullOrEmpty(crewMember.CustomRole))
                {
                    crewMember.CustomRoleSpecified = true;
                }
            }

            if (row.CreditedAs != null)
            {
                crewMember.CreditedAs = row.CreditedAs;
            }

            if (!embedded)
            {
                DuplicateChecker.Crew.Check(log
                    , row
                    , useFakeBirthYears
                    , disableDuplicatesMessageBox
                    , crewMember
                    , addMessage);
            }
        }
    }

    #endregion

    /// <summary>
    /// Sets the title from a leading title row (or the fallback) and returns the list size offset.
    /// An empty list leaves the title untouched.
    /// </summary>
    private static int SetTitle<T>(IReadOnlyList<T> rows
        , string fallbackTitle
        , Action<string> setTitle)
        where T : PersonInfo
    {
        if (rows.Count == 0)
        {
            return 0;
        }

        var first = rows[0];

        if (first.FirstName == FirstNames.Title)
        {
            setTitle(first.LastName ?? fallbackTitle);

            return -1;
        }

        setTitle(fallbackTitle);

        return 0;
    }

    private static string GetEpisodeCaption(PersonInfo row)
    {
        var name = string.Empty;

        if (row.MiddleName != null)
        {
            name = row.MiddleName.Trim() + " ";
        }

        if (row.LastName != null)
        {
            name += row.LastName.Trim();
        }

        var result = name.Trim();
        return result;
    }

    private static void SetName(IPerson exported, PersonInfo row)
    {
        if (row.FirstName != null)
        {
            exported.FirstName = row.FirstName;
        }

        if (row.MiddleName != null)
        {
            exported.MiddleName = row.MiddleName;
        }

        if (row.LastName != null)
        {
            exported.LastName = row.LastName;
        }

        if (int.TryParse(row.GetDisplayBirthYear(), out var birthYear))
        {
            exported.BirthYear = birthYear;
        }
    }
}
