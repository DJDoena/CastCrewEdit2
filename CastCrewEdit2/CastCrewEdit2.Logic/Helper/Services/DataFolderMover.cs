using System.IO;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;

/// <summary>
/// Moves the <c>Data</c> and <c>Images</c> folders to a new data root path.
/// </summary>
internal static class DataFolderMover
{
    /// <summary>
    /// Creates the target folders, moves all files of <c>{sourceRoot}\Data</c> and copies all files of <c>{sourceRoot}\Images</c>.
    /// </summary>
    internal static void CopyToNewRoot(string sourceRoot, string targetRoot)
    {
        CreateIfMissing(targetRoot + @"\Data");
        CreateIfMissing(targetRoot + @"\Images");
        CreateIfMissing(targetRoot + @"\Images\CastCrewEdit2");
        CreateIfMissing(targetRoot + @"\Images\CCViewer");
        CreateIfMissing(targetRoot + @"\Images\DVD Profiler");

        var files = Directory.GetFiles(sourceRoot + @"\Data"
            , "*.*"
            , SearchOption.AllDirectories);

        foreach (var file in files)
        {
            var newFile = file.Replace(sourceRoot + @"\Data", targetRoot + @"\Data");

            File.Copy(file
                , newFile
                , true);
            File.Delete(file);
        }

        files = Directory.GetFiles(sourceRoot + @"\Images"
            , "*.*"
            , SearchOption.AllDirectories);

        foreach (var file in files)
        {
            var newFile = file.Replace(sourceRoot + @"\Images", targetRoot + @"\Images");

            File.Copy(file
                , newFile
                , true);
        }
    }

    /// <summary>Deletes <c>{sourceRoot}\Data</c> and <c>{sourceRoot}\Images</c> after <see cref="CopyToNewRoot"/> succeeded.</summary>
    internal static void DeleteOldRoot(string sourceRoot)
    {
        Directory.Delete(sourceRoot + @"\Data", true);
        Directory.Delete(sourceRoot + @"\Images", true);
    }

    private static void CreateIfMissing(string folder)
    {
        if (!Directory.Exists(folder))
        {
            Directory.CreateDirectory(folder);
        }
    }
}
