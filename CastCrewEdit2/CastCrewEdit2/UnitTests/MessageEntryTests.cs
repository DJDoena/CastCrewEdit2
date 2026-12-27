using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests;

/// <summary>Part C3: <see cref="MessageEntry"/> carries a severity, the forms map it to the message box icon.</summary>
[TestClass]
public class MessageEntryTests
{
    [TestMethod]
    public void Equal_WhenMessageHeaderAndSeverityMatch()
    {
        var a = new MessageEntry("text"
            , "header"
            , MessageSeverity.Warning);
        var b = new MessageEntry("text"
            , "header"
            , MessageSeverity.Warning);

        Assert.AreEqual(a, b);
        Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
    }

    [TestMethod]
    public void NotEqual_WhenSeverityDiffers()
    {
        var a = new MessageEntry("text"
            , "header"
            , MessageSeverity.Warning);
        var b = new MessageEntry("text"
            , "header"
            , MessageSeverity.Error);

        Assert.AreNotEqual(a, b);
    }

    [TestMethod]
    public void DuplicateEntries_CollapseInDictionary_LikeTheMessageQueue()
    {
        var dict = new Dictionary<MessageEntry, bool>
        {
            [new MessageEntry("text"
                , "header"
                , MessageSeverity.Warning)] = true,
            [new MessageEntry("text"
                , "header"
                , MessageSeverity.Warning)] = true,
            [new MessageEntry("other"
                , "header"
                , MessageSeverity.Warning)] = true,
        };

        Assert.AreEqual(2, dict.Count);
    }

    [TestMethod]
    [DataRow(MessageSeverity.Information, MessageBoxIcon.Information)]
    [DataRow(MessageSeverity.Warning, MessageBoxIcon.Warning)]
    [DataRow(MessageSeverity.Error, MessageBoxIcon.Error)]
    public void Severity_MapsToMessageBoxIcon(MessageSeverity severity, MessageBoxIcon expected)
        => Assert.AreEqual(expected, severity.ToMessageBoxIcon());
}
