using System.Windows.Forms;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Forms;

internal static class LogExtensions
{
    internal static void Show(this Log log, WebBrowser webBrowser)
        => webBrowser.Navigate(log.WriteToFile());
}
