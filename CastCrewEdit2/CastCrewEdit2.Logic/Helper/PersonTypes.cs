using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;

/// <summary>
/// The values of <see cref="PersonInfo.Type"/>.
/// </summary>
/// <remarks>
/// These are localized display labels (shown in the cache viewer). They are not persisted (<see cref="PersonInfo.Type"/> is <c>[XmlIgnore]</c>).
/// </remarks>
internal static class PersonTypes
{
    internal static string Cast
        => DataGridViewTexts.Cast;

    internal static string Crew
        => DataGridViewTexts.Crew;
}
