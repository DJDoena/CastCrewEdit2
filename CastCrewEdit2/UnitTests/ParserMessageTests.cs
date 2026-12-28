using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests;

/// <summary>Part C4: parsers and the CastCrewCopyPaste sender report problems through a callback instead of showing a message box.</summary>
[TestClass]
public class ParserMessageTests
{
    private string _folder;

    private List<MessageEntry> _messages;

    [TestInitialize]
    public void TestInitialize()
    {
        _folder = Path.Combine(Path.GetTempPath(), "CastCrewEdit2.ParserMessageTests." + Path.GetRandomFileName());

        Directory.CreateDirectory(_folder);

        _messages = [];
    }

    [TestCleanup]
    public void TestCleanup()
        => Directory.Delete(_folder, true);

    [TestMethod]
    public void InitList_MissingFile_ReportsWarning_AndReturnsEmptyList()
    {
        var fileName = Path.Combine(_folder, "Missing.txt");

        IMDbParser.InitList(fileName
            , out var list
            , _messages.Add
            , false);

        Assert.AreEqual(0, list.Count);
        this.AssertSingleMessage(string.Format(MessageBoxTexts.FileDoesNotExist, fileName)
            , MessageBoxTexts.WarningHeader
            , MessageSeverity.Warning);
    }

    [TestMethod]
    public void InitList_ExistingFile_ReadsLines_WithoutMessage()
    {
        var fileName = Path.Combine(_folder, "List.txt");

        File.WriteAllLines(fileName, ["Van", "DE"]);

        IMDbParser.InitList(fileName
            , out var list
            , _messages.Add
            , true);

        CollectionAssert.AreEqual(new[] { "van", "de" }, list);
        Assert.AreEqual(0, _messages.Count);
    }

    [TestMethod]
    public void ReadTransformationData_MissingFile_ReportsWarning_AndReturnsEmptyData()
    {
        var fileName = Path.Combine(_folder, "Missing.xml");

        var data = IMDbParser.ReadTransformationData(fileName, _messages.Add);

        Assert.AreEqual(0, data.CreditTypeList.Length);
        this.AssertSingleMessage(string.Format(MessageBoxTexts.FileDoesNotExist, fileName)
            , MessageBoxTexts.WarningHeader
            , MessageSeverity.Warning);
    }

    [TestMethod]
    public void ReadTransformationData_BrokenFile_ReportsError_AndReturnsEmptyData()
    {
        var fileName = Path.Combine(_folder, "Broken.xml");

        File.WriteAllText(fileName, "<not xml");

        var data = IMDbParser.ReadTransformationData(fileName, _messages.Add);

        Assert.AreEqual(0, data.CreditTypeList.Length);
        this.AssertSingleMessage(string.Format(MessageBoxTexts.FileCantBeRead, fileName)
            , MessageBoxTexts.ErrorHeader
            , MessageSeverity.Error);
    }

    [TestMethod]
    public void ReadTransformationData_ValidFile_ReturnsData_WithoutMessage()
    {
        var fileName = Path.Combine(_folder, "Valid.xml");

        var expected = new IMDbToDVDProfilerCrewRoleTransformation()
        {
            CreditTypeList =
            [
                new CreditType()
                {
                    IMDbCreditType = "Directed by",
                    DVDProfilerCreditType = "Direction",
                    CreditSubtypeList = [],
                },
            ],
        };

        using (var stream = File.Create(fileName))
        {
            new System.Xml.Serialization.XmlSerializer(typeof(IMDbToDVDProfilerCrewRoleTransformation)).Serialize(stream, expected);
        }

        var data = IMDbParser.ReadTransformationData(fileName, _messages.Add);

        Assert.AreEqual(1, data.CreditTypeList.Length);
        Assert.AreEqual("Directed by", data.CreditTypeList[0].IMDbCreditType);
        Assert.AreEqual(0, _messages.Count);
    }

    [TestMethod]
    public async Task Send_EmptyXml_DoesNothingAsync()
    {
        await CastCrewCopyPasteSender.Send("  ", _messages.Add).ConfigureAwait(false);

        Assert.AreEqual(0, _messages.Count);
    }

    [TestMethod]
    public void CreateFailureMessage_ConnectionRefused_ReportsUnreachable()
    {
        var ex = new Exception("outer", new SocketException((int)SocketError.ConnectionRefused));

        var entry = CastCrewCopyPasteSender.CreateFailureMessage(ex);

        Assert.AreEqual(new MessageEntry(MessageBoxTexts.CastCrewCopyPasteUnreachable
            , MessageBoxTexts.CastCrewCopyPasteUnreachableHeader
            , MessageSeverity.Warning), entry);
    }

    [TestMethod]
    public void CreateFailureMessage_OtherError_ReportsInnermostMessage()
    {
        var ex = new Exception("outer", new InvalidOperationException("middle", new Exception("innermost")));

        var entry = CastCrewCopyPasteSender.CreateFailureMessage(ex);

        Assert.AreEqual(new MessageEntry("innermost"
            , MessageBoxTexts.CastCrewCopyPasteUnreachableHeader
            , MessageSeverity.Warning), entry);
    }

    private void AssertSingleMessage(string message
        , string header
        , MessageSeverity severity)
    {
        Assert.AreEqual(1, _messages.Count);
        Assert.AreEqual(new MessageEntry(message
            , header
            , severity), _messages[0]);
    }
}
