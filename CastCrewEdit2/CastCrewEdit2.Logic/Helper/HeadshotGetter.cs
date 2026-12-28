using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using DoenaSoft.DVDProfiler.DVDProfilerHelper;
using System;
using System.IO;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;

internal static class HeadshotGetter
{
    private static readonly object _profilerLock;

    private static readonly object _ccViewerLock;

    static HeadshotGetter()
    {
        _profilerLock = new object();

        _ccViewerLock = new object();
    }

    internal static void Get(bool useFakeBirthYears
        , bool overwriteExistingImages
        , bool isCast
        , Action<MessageEntry> addMessage
        , PersonInfo person)
    {
        if (person.FirstName != FirstNames.Title
            && person.FirstName != FirstNames.Divider
            && person.FirstName != FirstNames.GroupDividerStart
            && person.FirstName != FirstNames.GroupDividerEnd)
        {
            var target = ProfilePhotoHelper.FileNameFromCreditName(person.FirstName, person.MiddleName, person.LastName, 0);

            if (!string.IsNullOrEmpty(person.BirthYear))
            {
                var birthYear = int.Parse(person.BirthYear);

                target = ProfilePhotoHelper.FileNameFromCreditName(person.FirstName, person.MiddleName, person.LastName, birthYear);
            }
            else if (useFakeBirthYears)
            {
                var fakeBirthYear = person.CreateFakeBirthYearAsString(isCast
                    , addMessage);

                if (!string.IsNullOrEmpty(fakeBirthYear))
                {
                    var birthYear = int.Parse(fakeBirthYear);

                    target = ProfilePhotoHelper.FileNameFromCreditName(person.FirstName, person.MiddleName, person.LastName, birthYear);
                }
            }

            FileInfo source = CanGetPhoto(overwriteExistingImages
                , person.PersonLink
                , out source)
                ? person.GetHeadshot()
                : source;

            if (source == null)
            {
                return;
            }

            try
            {
                lock (_profilerLock)
                {
                    source.CopyTo(AppState.RootPath + @"\Images\DVD Profiler\" + target + source.Extension, true);
                }
            }
            catch (IOException)
            { }

            target = person.FirstName;

            if (!string.IsNullOrEmpty(person.MiddleName))
            {
                target += " " + person.MiddleName;
            }

            target += " " + person.LastName;

            target = ProfilePhotoHelper.CleanupFilename(target);

            try
            {
                lock (_ccViewerLock)
                {
                    source.CopyTo(AppState.RootPath + @"\Images\CCViewer\" + target + source.Extension, true);
                }
            }
            catch (IOException)
            {
            }
        }
    }

    private static bool CanGetPhoto(bool overwriteExistingImages
        , string personLink
        , out FileInfo existingFile)
    {
        if (overwriteExistingImages)
        {
            existingFile = null;

            return true;
        }

        var jpg = new FileInfo(AppState.RootPath + @"\Images\CastCrewEdit2\" + personLink + ".jpg");

        if (jpg.Exists)
        {
            existingFile = jpg;

            return false;
        }

        var gif = new FileInfo(AppState.RootPath + @"\Images\CastCrewEdit2\" + personLink + ".gif");

        if (gif.Exists)
        {
            existingFile = gif;

            return false;
        }

        var png = new FileInfo(AppState.RootPath + @"\Images\CastCrewEdit2\" + personLink + ".png");

        if (png.Exists)
        {
            existingFile = png;

            return false;
        }

        existingFile = null;

        return true;
    }
}