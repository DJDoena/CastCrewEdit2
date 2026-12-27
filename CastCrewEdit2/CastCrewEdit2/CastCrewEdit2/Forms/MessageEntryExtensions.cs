using System;
using System.Windows.Forms;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Forms;

internal static class MessageEntryExtensions
{
    internal static MessageBoxIcon ToMessageBoxIcon(this MessageSeverity severity)
        => severity switch
        {
            MessageSeverity.Information => MessageBoxIcon.Information,
            MessageSeverity.Warning => MessageBoxIcon.Warning,
            MessageSeverity.Error => MessageBoxIcon.Error,
            _ => throw new ArgumentOutOfRangeException(nameof(severity), severity, null),
        };

    internal static void Show(this MessageEntry entry, IWin32Window owner)
        => MessageBox.Show(owner, entry.Message, entry.Header, MessageBoxButtons.OK, entry.Severity.ToMessageBoxIcon());
}
