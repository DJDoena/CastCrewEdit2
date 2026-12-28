using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Forms;

internal static class LogExtensions
{
    internal static void Show(this Log log, WebBrowser webBrowser)
        => webBrowser.Navigate(log.WriteToFile());
}
