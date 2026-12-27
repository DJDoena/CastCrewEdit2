using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid.CastCrewTestData;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>T2 – <see cref="CastGridAdapter.FillRows"/>.</summary>
[STATestClass]
[TestCategory(Category)]
public sealed class FillCastRowsTests : GridTestBase
{
    [TestMethod]
    public void Fill_AddsOneRowPerEntry_AndTagsTheSameInstance()
    {
        var castList = MovieCast();

        var grid = this.CreateFilledCastGrid(castList);

        Assert.AreEqual(castList.Count, grid.Rows.Count);

        for (var rowIndex = 0; rowIndex < castList.Count; rowIndex++)
        {
            Assert.AreSame(castList[rowIndex]
                , grid.Rows[rowIndex].Tag
                , $"row {rowIndex}");
        }
    }

    [TestMethod]
    public void Fill_AppendsToExistingRows()
    {
        var grid = this.CreateFilledCastGrid([CastTitle()]);

        CastGridAdapter.FillRows(grid
            , [Actor("John"
                , "Doe"
                , "nm0000101"
                , "Hero")]
            , false
            , false);

        Assert.AreEqual(2, grid.Rows.Count);
        Assert.AreEqual(FirstNames.Title, grid.Rows[0].Cells[ColumnNames.FirstName].Value);
        Assert.AreEqual("John", grid.Rows[1].Cells[ColumnNames.FirstName].Value);
    }

    [TestMethod]
    public void Fill_MapsEveryCellValue()
    {
        var actor = Actor("Jane"
            , "Roe"
            , "nm0000102"
            , "Villain"
            , birthYear: "1960"
            , middleName: "Q."
            , voice: "True"
            , uncredited: "True"
            , creditedAs: "Janie Roe"
            , originalCredit: "Jane Roe ... Villain");

        var grid = this.CreateFilledCastGrid([actor]);

        var cells = grid.Rows[0].Cells;

        Assert.AreEqual("Jane", cells[ColumnNames.FirstName].Value);
        Assert.AreEqual("Q.", cells[ColumnNames.MiddleName].Value);
        Assert.AreEqual("Roe", cells[ColumnNames.LastName].Value);
        Assert.AreEqual("1960", cells[ColumnNames.BirthYear].Value);
        Assert.AreEqual("Villain", cells[ColumnNames.Role].Value);
        Assert.AreEqual("True", cells[ColumnNames.Voice].Value);
        Assert.AreEqual("True", cells[ColumnNames.Uncredited].Value);
        Assert.AreEqual("Janie Roe", cells[ColumnNames.CreditedAs].Value);
        Assert.AreEqual("nm0000102", cells[ColumnNames.Link].Value);
        Assert.AreEqual("Jane Roe ... Villain", cells[ColumnNames.OriginalCredit].Value);
    }

    [TestMethod]
    public void Fill_ResetsDataFillMode()
    {
        var grid = this.CreateFilledCastGrid(MovieCast());

        Assert.IsFalse(IsInDataFillMode(grid));
    }

    /// <remarks>
    /// Characterizes current behaviour: the production code tries to make LastName editable via
    /// <c>cell.ReadOnly = false</c>, but on a row that is already <c>ReadOnly</c> this is a no-op in WinForms.
    /// </remarks>
    [TestMethod]
    public void TitleRow_IsLightCyan_EntirelyReadOnly_AndAllButtonsDisabled()
    {
        var grid = this.CreateFilledCastGrid(MovieCast());

        var row = grid.Rows[0];

        Assert.AreEqual(Color.LightCyan, row.DefaultCellStyle.BackColor);

        foreach (var name in new[] { ColumnNames.FirstName, ColumnNames.MiddleName, ColumnNames.LastName, ColumnNames.BirthYear, ColumnNames.Role, ColumnNames.Voice, ColumnNames.Uncredited, ColumnNames.CreditedAs, ColumnNames.Link, ColumnNames.OriginalCredit })
        {
            Assert.IsTrue(row.Cells[name].ReadOnly, name);
        }

        Assert.IsFalse(ButtonCell(row, ColumnNames.MoveUp).Enabled);
        Assert.IsFalse(ButtonCell(row, ColumnNames.MoveDown).Enabled);
        Assert.IsFalse(ButtonCell(row, ColumnNames.RemoveRow).Enabled);
    }

    /// <remarks>Episode number/name are meant to be editable but are not (see title row remark).</remarks>
    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public void DividerRow_IsLightBlue_EntirelyReadOnly_UpDownFollowFlags(bool isFirstDivider, bool isLastDivider)
    {
        var grid = this.CreateFilledCastGrid([CastDivider(1
            , "1"
            , "Pilot"
            , "tt0000011")]
            , isFirstDivider
            , isLastDivider);

        var row = grid.Rows[0];

        Assert.AreEqual(Color.LightBlue, row.DefaultCellStyle.BackColor);

        foreach (var name in new[] { ColumnNames.FirstName, ColumnNames.MiddleName, ColumnNames.LastName, ColumnNames.BirthYear, ColumnNames.Role, ColumnNames.Voice, ColumnNames.Uncredited, ColumnNames.CreditedAs })
        {
            Assert.IsTrue(row.Cells[name].ReadOnly, name);
        }

        Assert.AreEqual(!isFirstDivider, ButtonCell(row, ColumnNames.MoveUp).Enabled);
        Assert.AreEqual(!isLastDivider, ButtonCell(row, ColumnNames.MoveDown).Enabled);
        Assert.IsFalse(ButtonCell(row, ColumnNames.RemoveRow).Enabled);
    }

    [TestMethod]
    public void NormalRow_IsWhite_NamesReadOnly_RoleColumnsEditable()
    {
        var grid = this.CreateFilledCastGrid(MovieCast());

        var row = grid.Rows[1];

        Assert.AreEqual(Color.White, row.DefaultCellStyle.BackColor);

        foreach (var name in new[] { ColumnNames.FirstName, ColumnNames.MiddleName, ColumnNames.LastName, ColumnNames.BirthYear })
        {
            Assert.IsTrue(row.Cells[name].ReadOnly, name);
        }

        foreach (var name in new[] { ColumnNames.Role, ColumnNames.Voice, ColumnNames.Uncredited, ColumnNames.CreditedAs })
        {
            Assert.IsFalse(row.Cells[name].ReadOnly, name);
        }

        Assert.IsTrue(ButtonCell(row, ColumnNames.RemoveRow).Enabled);
    }

    [TestMethod]
    public void NormalRow_BirthYearCellIsLightGray_OnlyWhenBirthYearWasNotRetrieved()
    {
        var castList = MovieCast();

        var grid = this.CreateFilledCastGrid(castList);

        Assert.IsTrue(castList[1].BirthYearWasRetrieved);
        Assert.AreEqual(Color.Empty, grid.Rows[1].Cells[ColumnNames.BirthYear].Style.BackColor);

        Assert.IsFalse(castList[3].BirthYearWasRetrieved);
        Assert.AreEqual(Color.LightGray, grid.Rows[3].Cells[ColumnNames.BirthYear].Style.BackColor);
    }

    [TestMethod]
    public void AdditionalRow_IsLightGreen_AndBirthYearCellIsNotGrayed()
    {
        var additional = Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero (older)"
            , birthYearWasRetrieved: false
            , isAdditionalRow: true);

        var grid = this.CreateFilledCastGrid([Actor("Jane"
            , "Roe"
            , "nm0000102"
            , "Villain"), additional]);

        var row = grid.Rows[1];

        Assert.AreEqual(Color.LightGreen, row.DefaultCellStyle.BackColor);
        Assert.AreEqual(Color.Empty, row.Cells[ColumnNames.BirthYear].Style.BackColor);
    }

    [TestMethod]
    public void MoveButtons_FirstMemberAfterTitleCannotMoveUp_LastRowCannotMoveDown()
    {
        var castList = MovieCast();

        var grid = this.CreateFilledCastGrid(castList);

        var upEnabled = grid.Rows.Cast<System.Windows.Forms.DataGridViewRow>().Select(r => ButtonCell(r, ColumnNames.MoveUp).Enabled).ToArray();
        var downEnabled = grid.Rows.Cast<System.Windows.Forms.DataGridViewRow>().Select(r => ButtonCell(r, ColumnNames.MoveDown).Enabled).ToArray();

        CollectionAssert.AreEqual(new[] { false, false, true, true, true, true }, upEnabled);
        CollectionAssert.AreEqual(new[] { false, true, true, true, true, false }, downEnabled);
    }

    [TestMethod]
    public void MoveButtons_WithoutTitle_FirstRowCannotMoveUp()
    {
        var grid = this.CreateFilledCastGrid([Actor("John"
            , "Doe"
            , "nm0000101"
            , "Hero"), Actor("Jane"
                , "Roe"
                , "nm0000102"
                , "Villain")]);

        Assert.IsFalse(ButtonCell(grid.Rows[0], ColumnNames.MoveUp).Enabled);
        Assert.IsTrue(ButtonCell(grid.Rows[0], ColumnNames.MoveDown).Enabled);
        Assert.IsTrue(ButtonCell(grid.Rows[1], ColumnNames.MoveUp).Enabled);
        Assert.IsFalse(ButtonCell(grid.Rows[1], ColumnNames.MoveDown).Enabled);
    }

    /// <summary>
    /// Divider rows do not count as offset, so the first actor after the first episode divider can move up.
    /// </summary>
    [TestMethod]
    public void MoveButtons_TvCast_DividersDoNotShiftTheUpOffset()
    {
        var grid = this.CreateFilledCastGrid(TvCast()
            , isFirstDivider: true
            , isLastDivider: false);

        Assert.IsTrue(ButtonCell(grid.Rows[2], ColumnNames.MoveUp).Enabled);
        Assert.IsFalse(ButtonCell(grid.Rows[6], ColumnNames.MoveDown).Enabled);

        Assert.IsFalse(ButtonCell(grid.Rows[1], ColumnNames.MoveUp).Enabled);
        Assert.IsFalse(ButtonCell(grid.Rows[4], ColumnNames.MoveUp).Enabled);
    }

    [TestMethod]
    public void DisableButtonCell_CloneKeepsEnabled()
    {
        var cell = new DataGridViewDisableButtonCell() { Enabled = false };

        var clone = (DataGridViewDisableButtonCell)cell.Clone();

        Assert.IsFalse(clone.Enabled);
        Assert.IsTrue(new DataGridViewDisableButtonCell().Enabled);
    }

    [TestMethod]
    public void Fill_EmptyList_AddsNoRows()
    {
        var grid = this.CreateFilledCastGrid(new List<CastInfo>());

        Assert.AreEqual(0, grid.Rows.Count);
        Assert.IsFalse(IsInDataFillMode(grid));
    }
}
