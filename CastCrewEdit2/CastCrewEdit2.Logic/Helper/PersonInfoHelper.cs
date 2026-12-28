using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using System;
using System.Text;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;

/// <summary>
/// Grid-free helpers for <see cref="PersonInfo"/> rows (birth year display, fake birth years, log links).
/// </summary>
internal static class PersonInfoHelper
{
    internal static bool IsMarkerRow(this PersonInfo person)
        => person.FirstName == FirstNames.Title
            || person.FirstName == FirstNames.Divider
            || person.FirstName == FirstNames.GroupDividerStart
            || person.FirstName == FirstNames.GroupDividerEnd;

    /// <summary>
    /// The birth year shown in the grid and exported: the real birth year, or the (forced) fake birth year if there is no real one.
    /// </summary>
    internal static string GetDisplayBirthYear(this PersonInfo person)
        => string.IsNullOrEmpty(person.BirthYear) && !string.IsNullOrEmpty(person.FakeBirthYear)
            ? person.FakeBirthYear
            : person.BirthYear;

    internal static int CreateFakeBirthYearAsInt(this PersonInfo item)
    {
        var fakeBirthYearString = item.PersonLink.Substring(item.PersonLink.Length - 5);

        var fakeBirthYear = int.Parse(fakeBirthYearString);

        if (fakeBirthYear > ushort.MaxValue)
        {
            fakeBirthYearString = item.PersonLink.Substring(item.PersonLink.Length - 4);

            fakeBirthYear = int.Parse(fakeBirthYearString);
        }

        return fakeBirthYear;
    }

    internal static string CreateFakeBirthYearAsString(this PersonInfo item
        , bool isCast
        , Action<MessageEntry> addMessage)
    {
        var fakeBirthYearAsInt = item.CreateFakeBirthYearAsInt();

        string fakeBirthYearAsString;
        if (fakeBirthYearAsInt == 0)
        {
            fakeBirthYearAsString = string.Empty;

            var text = string.Format(isCast ? MessageBoxTexts.FakeBirthYearZeroCast : MessageBoxTexts.FakeBirthYearZeroCrew
                , item.PersonLink
                , item.FormatActorNameWithBirthYearWithMarkers(true));

            addMessage(new MessageEntry(text
                , MessageBoxTexts.WarningHeader
                , MessageSeverity.Warning));
        }
        else
        {
            fakeBirthYearAsString = fakeBirthYearAsInt.ToString();
        }

        return fakeBirthYearAsString;
    }

    internal static string CreatePersonLinkHtml(this PersonInfo person)
    {
        var sb = new StringBuilder("<a href=\"https://www.imdb.com/name/");

        sb.Append(person.PersonLink);
        sb.Append("/\">");
        sb.Append(person.PersonLink);
        sb.Append("</a>");

        var result = sb.ToString();
        return result;
    }
}
