using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using System;
using System.Text;
using System.Windows.Forms;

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

    internal static int CreateFakeBirthYearAsInt(PersonInfo item)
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

    internal static string CreateFakeBirthYearAsString(PersonInfo item, bool isCast, Action<MessageEntry> addMessage)
    {
        var fakeBirthYearAsInt = CreateFakeBirthYearAsInt(item);

        string fakeBirthYearAsString;
        if (fakeBirthYearAsInt == 0)
        {
            fakeBirthYearAsString = string.Empty;

            string text;
            if (isCast)
            {
                text = string.Format(MessageBoxTexts.FakeBirthYearZeroCast, item.PersonLink, item.FormatActorNameWithBirthYearWithMarkers(true));
            }
            else
            {
                text = string.Format(MessageBoxTexts.FakeBirthYearZeroCrew, item.PersonLink, item.FormatActorNameWithBirthYearWithMarkers(true));
            }

            addMessage(new MessageEntry(text, MessageBoxTexts.WarningHeader, MessageBoxButtons.OK, MessageBoxIcon.Warning));
        }
        else
        {
            fakeBirthYearAsString = fakeBirthYearAsInt.ToString();
        }

        return fakeBirthYearAsString;
    }

    internal static string CreatePersonLinkHtml(PersonInfo person)
    {
        var sb = new StringBuilder("<a href=\"https://www.imdb.com/name/");

        sb.Append(person.PersonLink);
        sb.Append("/\">");
        sb.Append(person.PersonLink);
        sb.Append("</a>");

        return sb.ToString();
    }
}
