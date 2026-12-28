using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>
/// Minimal approval-test helper. Snapshots live in the source tree next to the tests (<c>DataGridView\Approved</c>).
/// A missing or different snapshot writes a <c>.received.xml</c> file and fails; approve it by renaming it to <c>.approved.xml</c>.
/// </summary>
internal static class Snapshot
{
    internal static void Verify(string actual
        , string name
        , [CallerFilePath] string callerFilePath = "")
    {
        var folder = Path.Combine(Path.GetDirectoryName(callerFilePath), "Approved");

        var approvedFile = Path.Combine(folder, name + ".approved.xml");

        var receivedFile = Path.Combine(folder, name + ".received.xml");

        actual = Normalize(actual);

        if (File.Exists(approvedFile) && Normalize(File.ReadAllText(approvedFile)) == actual)
        {
            if (File.Exists(receivedFile))
            {
                File.Delete(receivedFile);
            }

            return;
        }

        Directory.CreateDirectory(folder);

        File.WriteAllText(receivedFile
            , actual
            , new UTF8Encoding(false));

        Assert.Fail($"Snapshot '{name}' does not match. Compare '{receivedFile}' with '{approvedFile}' and rename the received file to approve it.");
    }

    private static string Normalize(string text)
        => text.TrimStart('\uFEFF').Replace("\r\n", "\n").TrimEnd() + "\n";
}
