using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using System.Collections.Generic;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>
/// Hand-built, deterministic cast/crew inputs shaped like the ones the parsers and forms produce.
/// </summary>
internal static class CastCrewTestData
{
    internal const string MovieTitle = "Test Movie";

    internal const string MovieLink = "tt0000001";

    internal const string FallbackTitle = "Fallback Title";

    internal static bool IsMarkerRow(PersonInfo person)
        => person.FirstName == FirstNames.Title
            || person.FirstName == FirstNames.Divider
            || person.FirstName == FirstNames.GroupDividerStart
            || person.FirstName == FirstNames.GroupDividerEnd;

    #region Cast

    internal static CastInfo CastTitle(string title = MovieTitle, string link = MovieLink)
        => new(-1)
        {
            FirstName = FirstNames.Title,
            MiddleName = string.Empty,
            LastName = title,
            BirthYear = string.Empty,
            Role = string.Empty,
            Voice = "False",
            Uncredited = "False",
            CreditedAs = string.Empty,
            PersonLink = link,
        };

    internal static CastInfo CastDivider(int episodeId
        , string episodeNumber
        , string episodeTitle
        , string link)
        => new(episodeId)
        {
            FirstName = FirstNames.Divider,
            MiddleName = episodeNumber,
            LastName = episodeTitle,
            BirthYear = string.Empty,
            Role = string.Empty,
            Voice = "False",
            Uncredited = "False",
            CreditedAs = string.Empty,
            PersonLink = link,
        };

    internal static CastInfo Actor(string firstName
        , string lastName
        , string link
        , string role
        , string birthYear = ""
        , bool birthYearWasRetrieved = true
        , string voice = "False"
        , string uncredited = "False"
        , string creditedAs = ""
        , string middleName = ""
        , bool isAdditionalRow = false
        , string originalCredit = null)
        => new()
        {
            FirstName = firstName,
            MiddleName = middleName,
            LastName = lastName,
            BirthYear = birthYear,
            BirthYearWasRetrieved = birthYearWasRetrieved,
            Role = role,
            Voice = voice,
            Uncredited = uncredited,
            CreditedAs = creditedAs,
            PersonLink = link,
            IsAdditionalRow = isAdditionalRow,
            OriginalCredit = originalCredit,
        };

    /// <summary>
    /// Title, four regular actors (incl. voice / uncredited / credited-as / missing birth year) and one additional row.
    /// </summary>
    internal static List<CastInfo> MovieCast()
        =>
        [
            CastTitle(),
            Actor("John"
                , "Doe"
                , "nm0000101"
                , "Hero"
                , birthYear: "1950"
                , originalCredit: "John Doe ... Hero"),
            Actor("Jane"
                , "Roe"
                , "nm0000102"
                , "Villain"
                , birthYear: "1960"
                , middleName: "Q."
                , voice: "True"
                , creditedAs: "Janie Roe"),
            Actor("Max"
                , "Mustermann"
                , "nm0000103"
                , "Sidekick"
                , birthYear: ""
                , birthYearWasRetrieved: false
                , uncredited: "True"),
            Actor("Erika"
                , "Musterfrau"
                , "nm0000104"
                , "Mother"
                , birthYear: "1970"),
            Actor("John"
                , "Doe"
                , "nm0000101"
                , "Hero (older)"
                , birthYear: "1950"
                , isAdditionalRow: true),
        ];

    /// <summary>
    /// Title and two episodes, each with an episode divider.
    /// </summary>
    internal static List<CastInfo> TvCast()
        =>
        [
            CastTitle("Test Show", "tt0000002"),
            CastDivider(1
                , "1"
                , "Pilot"
                , "tt0000011"),
            Actor("John"
                , "Doe"
                , "nm0000101"
                , "Hero"
                , birthYear: "1950"),
            Actor("Jane"
                , "Roe"
                , "nm0000102"
                , "Villain"
                , birthYear: "1960"),
            CastDivider(2
                , "2"
                , "The Return"
                , "tt0000012"),
            Actor("John"
                , "Doe"
                , "nm0000101"
                , "Hero"
                , birthYear: "1950"),
            Actor("Max"
                , "Mustermann"
                , "nm0000103"
                , "Sidekick"
                , birthYear: ""
                , birthYearWasRetrieved: false),
        ];

    #endregion

    #region Crew

    internal static CrewInfo CrewTitle(string title = MovieTitle, string link = MovieLink)
        => new()
        {
            FirstName = FirstNames.Title,
            MiddleName = string.Empty,
            LastName = title,
            BirthYear = string.Empty,
            CreditType = null,
            CreditSubtype = null,
            CreditedAs = string.Empty,
            CustomRole = string.Empty,
            PersonLink = link,
        };

    internal static CrewInfo CrewDivider(string episodeNumber
        , string episodeTitle
        , string link)
        => new()
        {
            FirstName = FirstNames.Divider,
            MiddleName = episodeNumber,
            LastName = episodeTitle,
            BirthYear = string.Empty,
            CreditType = null,
            CreditSubtype = null,
            CreditedAs = string.Empty,
            CustomRole = string.Empty,
            PersonLink = link,
        };

    internal static CrewInfo GroupStart(string caption, string creditType)
        => new()
        {
            FirstName = FirstNames.GroupDividerStart,
            MiddleName = caption,
            LastName = string.Empty,
            CreditType = creditType,
            CreditSubtype = CreditSubtypes.Custom,
        };

    internal static CrewInfo GroupEnd(string creditType)
        => new()
        {
            FirstName = FirstNames.GroupDividerEnd,
            MiddleName = string.Empty,
            LastName = string.Empty,
            CreditType = creditType,
            CreditSubtype = CreditSubtypes.Custom,
        };

    internal static CrewInfo Crew(string firstName
        , string lastName
        , string link
        , string creditType
        , string creditSubtype
        , string customRole = ""
        , string creditedAs = ""
        , string birthYear = ""
        , string middleName = ""
        , string originalCredit = null)
        => new()
        {
            FirstName = firstName,
            MiddleName = middleName,
            LastName = lastName,
            BirthYear = birthYear,
            CreditType = creditType,
            CreditSubtype = creditSubtype,
            CustomRole = customRole,
            CreditedAs = creditedAs,
            PersonLink = link,
            OriginalCredit = originalCredit,
        };

    /// <summary>
    /// Title, one member per credit type (incl. custom roles), a music group and a credited-as entry.
    /// </summary>
    internal static List<CrewInfo> MovieCrew()
        =>
        [
            CrewTitle(),
            Crew("Alfred"
                , "Director"
                , "nm0000201"
                , CreditTypes.Direction
                , "Director"
                , birthYear: "1899"
                , originalCredit: "Alfred Director ... director"),
            Crew("Wanda"
                , "Writer"
                , "nm0000202"
                , CreditTypes.Writing
                , "Screenwriter"
                , creditedAs: "W. Writer"),
            Crew("Peter"
                , "Producer"
                , "nm0000203"
                , CreditTypes.Production
                , CreditSubtypes.Custom
                , customRole: "Line Producer"),
            Crew("Carl"
                , "Camera"
                , "nm0000204"
                , CreditTypes.Cinematography
                , "Director of Photography"),
            Crew("Edith"
                , "Editor"
                , "nm0000205"
                , CreditTypes.FilmEditing
                , "Film Editor"),
            Crew("Moe"
                , "Composer"
                , "nm0000206"
                , CreditTypes.Music
                , CreditSubtypes.MusicComposer),
            Crew("Sam"
                , "Sound"
                , "nm0000207"
                , CreditTypes.Sound
                , "Sound Designer"),
            Crew("Art"
                , "Artist"
                , "nm0000208"
                , CreditTypes.Art
                , "Costume Designer"
                , middleName: "J."),
            Crew("Otto"
                , "Other"
                , "nm0000209"
                , CreditTypes.Other
                , CreditSubtypes.Custom
                , customRole: "Stunt Coordinator"),
            GroupStart("Theme Song", CreditTypes.Music),
            Crew("Sally"
                , "Singer"
                , "nm0000210"
                , CreditTypes.Music
                , CreditSubtypes.MusicSongWriter),
            GroupEnd(CreditTypes.Music),
        ];

    /// <summary>
    /// Title and two episodes with episode dividers.
    /// </summary>
    internal static List<CrewInfo> TvCrew()
        =>
        [
            CrewTitle("Test Show", "tt0000002"),
            CrewDivider("1"
                , "Pilot"
                , "tt0000011"),
            Crew("Alfred"
                , "Director"
                , "nm0000201"
                , CreditTypes.Direction
                , "Director"),
            Crew("Wanda"
                , "Writer"
                , "nm0000202"
                , CreditTypes.Writing
                , "Writer"),
            CrewDivider("2"
                , "The Return"
                , "tt0000012"),
            Crew("Wanda"
                , "Writer"
                , "nm0000202"
                , CreditTypes.Direction
                , "Director"),
        ];

    #endregion
}
