using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>
/// Grid-free tests of <see cref="CreditTypes"/> and <see cref="CreditSubtypeCatalog"/>.
/// </summary>
[TestClass]
[TestCategory(GridTestBase.Category)]
public sealed class CreditSubtypeCatalogTests
{
    [TestMethod]
    public void CreditTypes_All_InDisplayOrder()
    {
        var expected = new[] { "Direction", "Writing", "Production", "Cinematography", "Film Editing", "Music", "Sound", "Art", "Other" };

        CollectionAssert.AreEqual(expected, CreditTypes.All.ToArray());
    }

    [TestMethod]
    [DataRow(CreditTypes.Direction, new[] { "Director" })]
    [DataRow(CreditTypes.Writing, new[] { "Original Material By", "Screenwriter", "Writer", "Original Characters By", "Created By", "Story By", "Developed By" })]
    [DataRow(CreditTypes.Production, new[] { "Producer", "Executive Producer" })]
    [DataRow(CreditTypes.Cinematography, new[] { "Director of Photography", "Cinematographer" })]
    [DataRow(CreditTypes.FilmEditing, new[] { "Film Editor" })]
    [DataRow(CreditTypes.Music, new[] { "Composer", "Song Writer", "Theme By" })]
    [DataRow(CreditTypes.Sound, new[] { "Sound", "Sound Designer", "Supervising Sound Editor", "Sound Editor", "Sound Re-Recording Mixer", "Production Sound Mixer" })]
    [DataRow(CreditTypes.Art, new[] { "Production Designer", "Art Director", "Costume Designer", "Make-up Artist", "Visual Effects", "Make-up Effects", "Creature Design" })]
    [DataRow(CreditTypes.Other, new string[0])]
    [DataRow("Unknown", new string[0])]
    [DataRow(null, new string[0])]
    public void GetSubtypes_EndsWithCustom(string creditType, string[] expectedBeforeCustom)
    {
        var expected = expectedBeforeCustom.Concat(new[] { CreditSubtypes.Custom }).ToArray();

        CollectionAssert.AreEqual(expected, CreditSubtypeCatalog.GetSubtypes(creditType).ToArray());
    }

    [TestMethod]
    public void GetSubtypes_ReturnsANewListEachTime()
    {
        Assert.AreNotSame(CreditSubtypeCatalog.GetSubtypes(CreditTypes.Music), CreditSubtypeCatalog.GetSubtypes(CreditTypes.Music));
    }
}
