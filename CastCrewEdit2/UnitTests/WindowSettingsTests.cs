using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests;

/// <summary>
/// The library window settings use <see cref="SavedWindowState"/> and <see cref="WindowBounds"/> instead of WinForms types.
/// Settings files written with the old types (<see cref="FormWindowState"/>, <see cref="Rectangle"/>) must still load, and the other way round.
/// </summary>
[TestClass]
public sealed class WindowSettingsTests
{
    /// <summary>
    /// The old <c>SizableForm</c> layout (base class fields first, as <see cref="XmlSerializer"/> writes them).
    /// </summary>
    public sealed class LegacySizableForm
    {
        public int Top;

        public int Left;

        public int Height;

        public int Width;

        public FormWindowState WindowState;

        public Rectangle RestoreBounds;

        public LegacySizableForm()
        {
            this.Top = 50;

            this.Left = 50;

            this.Height = 500;

            this.Width = 900;

            this.WindowState = FormWindowState.Normal;
        }
    }

    private static string Serialize<T>(T value)
    {
        using var writer = new StringWriter();

        new XmlSerializer(typeof(T), new XmlRootAttribute(nameof(SizableForm))).Serialize(writer, value);

        var result = writer.ToString();
        return result;
    }

    private static T Deserialize<T>(string xml)
    {
        using var reader = new StringReader(xml);

        var result = (T)new XmlSerializer(typeof(T), new XmlRootAttribute(nameof(SizableForm))).Deserialize(reader);
        return result;
    }

    [TestMethod]
    public void OldSettingsXml_LoadsIntoTheNewTypes()
    {
        var legacy = new LegacySizableForm() { Top = 1, Left = 2, Height = 3, Width = 4, WindowState = FormWindowState.Maximized, RestoreBounds = new Rectangle(5
            , 6
            , 7
            , 8) };

        var xml = Serialize(legacy);

        StringAssert.Contains(xml, "<Location>");

        var form = Deserialize<SizableForm>(xml);

        Assert.AreEqual((1, 2, 3, 4), (form.Top, form.Left, form.Height, form.Width));
        Assert.AreEqual(SavedWindowState.Maximized, form.WindowState);
        Assert.AreEqual((5, 6, 7, 8), (form.RestoreBounds.X, form.RestoreBounds.Y, form.RestoreBounds.Width, form.RestoreBounds.Height));
    }

    [TestMethod]
    public void NewSettingsXml_LoadsIntoTheOldTypes()
    {
        var form = new SizableForm() { Top = 1, Left = 2, Height = 3, Width = 4, WindowState = SavedWindowState.Minimized, RestoreBounds = new WindowBounds() { X = 5, Y = 6, Width = 7, Height = 8 } };

        var xml = Serialize(form);

        StringAssert.Contains(xml, "<WindowState>Minimized</WindowState>");

        var legacy = Deserialize<LegacySizableForm>(xml);

        Assert.AreEqual((1, 2, 3, 4), (legacy.Top, legacy.Left, legacy.Height, legacy.Width));
        Assert.AreEqual(FormWindowState.Minimized, legacy.WindowState);
        Assert.AreEqual(new Rectangle(5
            , 6
            , 7
            , 8), legacy.RestoreBounds);
    }

    [TestMethod]
    public void Defaults_AreUnchanged()
    {
        var form = new SizableForm();

        Assert.AreEqual((50, 50, 500, 900), (form.Top, form.Left, form.Height, form.Width));
        Assert.AreEqual(SavedWindowState.Normal, form.WindowState);
        Assert.AreEqual(default, form.RestoreBounds);
    }

    [TestMethod]
    public void SavedWindowState_HasTheNamesAndValuesOfFormWindowState()
    {
        CollectionAssert.AreEqual(Enum.GetNames(typeof(FormWindowState)), Enum.GetNames(typeof(SavedWindowState)));
        CollectionAssert.AreEqual(Enum.GetValues(typeof(FormWindowState)).Cast<int>().ToArray(), Enum.GetValues(typeof(SavedWindowState)).Cast<int>().ToArray());
    }

    [TestMethod]
    [DataRow(FormWindowState.Normal)]
    [DataRow(FormWindowState.Minimized)]
    [DataRow(FormWindowState.Maximized)]
    public void WindowState_RoundTrips(FormWindowState windowState)
    {
        var saved = windowState.ToSavedWindowState();

        Assert.AreEqual(windowState.ToString(), saved.ToString());
        Assert.AreEqual(windowState, saved.ToFormWindowState());
    }

    [TestMethod]
    public void Rectangle_ToWindowBounds()
    {
        var bounds = new Rectangle(-5
            , 6
            , 700
            , 800).ToWindowBounds();

        Assert.AreEqual((-5, 6, 700, 800), (bounds.X, bounds.Y, bounds.Width, bounds.Height));
    }
}
