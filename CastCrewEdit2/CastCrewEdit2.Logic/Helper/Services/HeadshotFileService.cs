using System.IO;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;

/// <summary>
/// File work around headshot retrieval: the image folders below <c>{rootPath}\Images</c> and the copy to DVD Profiler's credit photos folder.
/// </summary>
internal static class HeadshotFileService
{
    /// <summary>
    /// Creates the missing image folders. When <paramref name="clean"/> is set, the top-level files of the
    /// <c>DVD Profiler</c> and <c>CCViewer</c> folders are deleted; the <c>CastCrewEdit2</c> image cache is kept.
    /// </summary>
    internal static void PrepareImageFolders(string rootPath, bool clean)
    {
        var castCrewEdit2Folder = rootPath + @"\Images\CastCrewEdit2";

        if (!Directory.Exists(castCrewEdit2Folder))
        {
            Directory.CreateDirectory(castCrewEdit2Folder);
        }

        PrepareSessionFolder(rootPath + @"\Images\DVD Profiler", clean);

        PrepareSessionFolder(rootPath + @"\Images\CCViewer", clean);
    }

    /// <summary>
    /// Copies the files of <c>{rootPath}\Images\DVD Profiler</c> to <paramref name="creditPhotosFolder"/>.
    /// Existing files are only replaced when <paramref name="overwrite"/> is set.
    /// </summary>
    /// <returns><c>false</c> when <paramref name="creditPhotosFolder"/> does not exist; nothing is copied then.</returns>
    internal static bool CopyToCreditPhotosFolder(string rootPath
        , string creditPhotosFolder
        , bool overwrite)
    {
        if (!Directory.Exists(creditPhotosFolder))
        {
            return false;
        }

        var files = Directory.GetFiles(rootPath + @"\Images\DVD Profiler", "*.*");

        foreach (var file in files)
        {
            var sourceFileInfo = new FileInfo(file);

            var targetFileInfo = new FileInfo(Path.Combine(creditPhotosFolder, sourceFileInfo.Name));

            if (!targetFileInfo.Exists || overwrite)
            {
                sourceFileInfo.CopyTo(targetFileInfo.FullName, true);
            }
        }

        return true;
    }

    private static void PrepareSessionFolder(string folder, bool clean)
    {
        if (Directory.Exists(folder))
        {
            if (clean)
            {
                foreach (var file in Directory.GetFiles(folder))
                {
                    File.Delete(file);
                }
            }
        }
        else
        {
            Directory.CreateDirectory(folder);
        }
    }
}
