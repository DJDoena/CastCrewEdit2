using System;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;

/// <summary>
/// IMDb answers downloads that do not originate from a browser with an empty response.
/// </summary>
internal sealed class BrowserWindowRequiredException : Exception
{
    public BrowserWindowRequiredException(string message) : base(message)
    {
    }
}
