using System.Collections.Generic;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2
{
    /// <summary>
    /// The DVD Profiler crew credit types.
    /// </summary>
    public static class CreditTypes
    {
        public const string Direction = "Direction";

        public const string Writing = "Writing";

        public const string Production = "Production";

        public const string Cinematography = "Cinematography";

        public const string FilmEditing = "Film Editing";

        public const string Music = "Music";

        public const string Sound = "Sound";

        public const string Art = "Art";

        public const string Other = "Other";

        /// <summary>
        /// All credit types in display order.
        /// </summary>
        public static IReadOnlyList<string> All { get; } = new[]
        {
            Direction,
            Writing,
            Production,
            Cinematography,
            FilmEditing,
            Music,
            Sound,
            Art,
            Other,
        };
    }

    /// <summary>
    /// DVD Profiler crew credit subtypes that are referenced in code.
    /// </summary>
    public static class CreditSubtypes
    {
        public const string Custom = "Custom";

        public const string Music_Composer = "Composer";

        public const string Music_SongWriter = "Song Writer";
    }

    /// <summary>
    /// The DVD Profiler crew credit subtypes per credit type.
    /// </summary>
    public static class CreditSubtypeCatalog
    {
        private static readonly string[] _none = new string[0];

        private static readonly Dictionary<string, string[]> _subtypes = new Dictionary<string, string[]>()
        {
            { CreditTypes.Direction, new[] { "Director" } },
            { CreditTypes.Writing, new[] { "Original Material By", "Screenwriter", "Writer", "Original Characters By", "Created By", "Story By", "Developed By" } },
            { CreditTypes.Production, new[] { "Producer", "Executive Producer" } },
            { CreditTypes.Cinematography, new[] { "Director of Photography", "Cinematographer" } },
            { CreditTypes.FilmEditing, new[] { "Film Editor" } },
            { CreditTypes.Music, new[] { CreditSubtypes.Music_Composer, CreditSubtypes.Music_SongWriter, "Theme By" } },
            { CreditTypes.Sound, new[] { "Sound", "Sound Designer", "Supervising Sound Editor", "Sound Editor", "Sound Re-Recording Mixer", "Production Sound Mixer" } },
            { CreditTypes.Art, new[] { "Production Designer", "Art Director", "Costume Designer", "Make-up Artist", "Visual Effects", "Make-up Effects", "Creature Design" } },
            { CreditTypes.Other, _none },
        };

        /// <summary>
        /// Returns the selectable subtypes of a credit type in display order, always ending with <see cref="CreditSubtypes.Custom"/>.
        /// Unknown (or <c>null</c>) credit types only get <see cref="CreditSubtypes.Custom"/>.
        /// </summary>
        public static IReadOnlyList<string> GetSubtypes(string creditType)
        {
            var subtypes = creditType != null && _subtypes.TryGetValue(creditType, out var known)
                ? known
                : _none;

            var result = new List<string>(subtypes.Length + 1);

            result.AddRange(subtypes);

            result.Add(CreditSubtypes.Custom);

            return result;
        }
    }
}
