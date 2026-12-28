using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.IO;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests;

/// <summary>Part C6: file work for headshots and the data folder move, outside the forms.</summary>
[TestClass]
public class FileServiceTests
{
    private string _root;

    [TestInitialize]
    public void TestInitialize()
    {
        _root = Path.Combine(Path.GetTempPath(), "CastCrewEdit2.FileServiceTests." + Path.GetRandomFileName());

        Directory.CreateDirectory(_root);
    }

    [TestCleanup]
    public void TestCleanup()
        => Directory.Delete(_root, true);

    [TestMethod]
    public void PrepareImageFolders_CreatesMissingFolders()
    {
        HeadshotFileService.PrepareImageFolders(_root, true);

        Assert.IsTrue(Directory.Exists(Path.Combine(_root, @"Images\CastCrewEdit2")));
        Assert.IsTrue(Directory.Exists(Path.Combine(_root, @"Images\DVD Profiler")));
        Assert.IsTrue(Directory.Exists(Path.Combine(_root, @"Images\CCViewer")));
    }

    [TestMethod]
    public void PrepareImageFolders_Clean_DeletesSessionFiles_ButKeepsCastCrewEdit2Images()
    {
        var cce2 = this.CreateFile(@"Images\CastCrewEdit2\nm1.jpg");
        var dvdProfiler = this.CreateFile(@"Images\DVD Profiler\a.jpg");
        var ccViewer = this.CreateFile(@"Images\CCViewer\b.jpg");
        var subFolderFile = this.CreateFile(@"Images\DVD Profiler\Sub\c.jpg");

        HeadshotFileService.PrepareImageFolders(_root, true);

        Assert.IsTrue(File.Exists(cce2));
        Assert.IsFalse(File.Exists(dvdProfiler));
        Assert.IsFalse(File.Exists(ccViewer));
        Assert.IsTrue(File.Exists(subFolderFile), "only top-level files are removed");
    }

    [TestMethod]
    public void PrepareImageFolders_NoClean_KeepsSessionFiles()
    {
        var dvdProfiler = this.CreateFile(@"Images\DVD Profiler\a.jpg");
        var ccViewer = this.CreateFile(@"Images\CCViewer\b.jpg");

        HeadshotFileService.PrepareImageFolders(_root, false);

        Assert.IsTrue(File.Exists(dvdProfiler));
        Assert.IsTrue(File.Exists(ccViewer));
    }

    [TestMethod]
    public void CopyToCreditPhotosFolder_MissingTarget_ReturnsFalse()
    {
        this.CreateFile(@"Images\DVD Profiler\a.jpg");

        Assert.IsFalse(HeadshotFileService.CopyToCreditPhotosFolder(_root
            , Path.Combine(_root, "Missing")
            , false));
        Assert.IsFalse(HeadshotFileService.CopyToCreditPhotosFolder(_root
            , null
            , false));
    }

    [TestMethod]
    public void CopyToCreditPhotosFolder_NoOverwrite_CopiesOnlyNewFiles()
    {
        this.CreateFile(@"Images\DVD Profiler\new.jpg", "new");
        this.CreateFile(@"Images\DVD Profiler\existing.jpg", "source");
        var target = Path.Combine(_root, "CreditPhotos");
        this.CreateFile(@"CreditPhotos\existing.jpg", "target");

        Assert.IsTrue(HeadshotFileService.CopyToCreditPhotosFolder(_root
            , target
            , false));

        Assert.AreEqual("new", File.ReadAllText(Path.Combine(target, "new.jpg")));
        Assert.AreEqual("target", File.ReadAllText(Path.Combine(target, "existing.jpg")));
    }

    [TestMethod]
    public void CopyToCreditPhotosFolder_Overwrite_ReplacesExistingFiles()
    {
        this.CreateFile(@"Images\DVD Profiler\existing.jpg", "source");
        var target = Path.Combine(_root, "CreditPhotos");
        this.CreateFile(@"CreditPhotos\existing.jpg", "target");

        Assert.IsTrue(HeadshotFileService.CopyToCreditPhotosFolder(_root
            , target
            , true));

        Assert.AreEqual("source", File.ReadAllText(Path.Combine(target, "existing.jpg")));
    }

    [TestMethod]
    public void DataFolderMover_CopyToNewRoot_MovesDataFiles_AndCopiesImages()
    {
        var source = Path.Combine(_root, "Old");
        var target = Path.Combine(_root, "New");
        var dataFile = this.CreateFile(@"Old\Data\Cast.xml", "cast");
        var imageFile = this.CreateFile(@"Old\Images\CastCrewEdit2\nm1.jpg", "image");

        DataFolderMover.CopyToNewRoot(source, target);

        Assert.AreEqual("cast", File.ReadAllText(Path.Combine(target, @"Data\Cast.xml")));
        Assert.AreEqual("image", File.ReadAllText(Path.Combine(target, @"Images\CastCrewEdit2\nm1.jpg")));
        Assert.IsTrue(Directory.Exists(Path.Combine(target, @"Images\CCViewer")));
        Assert.IsTrue(Directory.Exists(Path.Combine(target, @"Images\DVD Profiler")));
        Assert.IsFalse(File.Exists(dataFile), "data files are moved");
        Assert.IsTrue(File.Exists(imageFile), "images are copied; the old folder is deleted afterwards");
    }

    [TestMethod]
    public void DataFolderMover_DeleteOldRoot_RemovesDataAndImages()
    {
        var source = Path.Combine(_root, "Old");
        this.CreateFile(@"Old\Data\Cast.xml");
        this.CreateFile(@"Old\Images\CastCrewEdit2\nm1.jpg");
        this.CreateFile(@"Old\Other.txt");

        DataFolderMover.DeleteOldRoot(source);

        Assert.IsFalse(Directory.Exists(Path.Combine(source, "Data")));
        Assert.IsFalse(Directory.Exists(Path.Combine(source, "Images")));
        Assert.IsTrue(File.Exists(Path.Combine(source, "Other.txt")));
    }

    private string CreateFile(string relativePath, string content = "x")
    {
        var file = Path.Combine(_root, relativePath);

        Directory.CreateDirectory(Path.GetDirectoryName(file));

        File.WriteAllText(file, content);

        return file;
    }
}
