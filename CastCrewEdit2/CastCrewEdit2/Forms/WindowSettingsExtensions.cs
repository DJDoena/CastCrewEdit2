using System.Drawing;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Forms;

/// <summary>
/// Converts between the WinForms window types and the library's <see cref="SizableForm"/> settings types.
/// </summary>
internal static class WindowSettingsExtensions
{
    internal static SavedWindowState ToSavedWindowState(this FormWindowState windowState)
        => (SavedWindowState)windowState;

    internal static FormWindowState ToFormWindowState(this SavedWindowState windowState)
        => (FormWindowState)windowState;

    internal static WindowBounds ToWindowBounds(this Rectangle rectangle)
        => new()
        {
            X = rectangle.X,
            Y = rectangle.Y,
            Width = rectangle.Width,
            Height = rectangle.Height,
        };
}
