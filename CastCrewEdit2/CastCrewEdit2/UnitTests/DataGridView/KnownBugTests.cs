using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using static DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid.CastCrewTestData;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>
/// T8 – regression tests for the bugs fixed in Part A of plan.md (A1.1 – A1.3).
/// </summary>
[STATestClass]
[TestCategory(Category)]
public sealed class KnownBugTests : GridTestBase
{
    private const BindingFlags InstanceNonPublic = BindingFlags.Instance | BindingFlags.NonPublic;

    private static void InvokeCellContentClick(object form
        , object sender
        , int columnIndex
        , int rowIndex)
    {
        var handler = form.GetType().GetMethod("OnDataGridViewCellContentClick", InstanceNonPublic)
            ?? typeof(Forms.CastCrewEdit2ParseBaseForm).GetMethod("OnDataGridViewCellContentClick", InstanceNonPublic);

        try
        {
            handler.Invoke(form, [sender, new DataGridViewCellEventArgs(columnIndex, rowIndex)]);
        }
        catch (TargetInvocationException ex)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
        }
    }

    [TestMethod]
    public void A1_1_GetBirthYearsThrows_DataFillModeIsReset_EditsStillSync()
    {
        var grid = this.CreateFilledCastGrid([Actor("Max"
            , "Mustermann"
            , "nm0000103"
            , "Sidekick"
            , birthYear: string.Empty
            , birthYearWasRetrieved: false)]);

        grid.CellValueChanged += CastGridAdapter.OnCellValueChanged;

        Assert.ThrowsExactly<KeyNotFoundException>(() => PersonGridAdapter.GetBirthYears(grid
            , new Dictionary<string, PersonInfo>()
            , Program.DefaultValues
            , this.Log
            , true
            , this.AddMessage
            , () =>
            {
            }));

        Assert.IsFalse(IsInDataFillMode(grid));

        grid.Rows[0].Cells[ColumnNames.Role].Value = "Anti-Hero";

        Assert.AreEqual("Anti-Hero", ((CastInfo)grid.Rows[0].Tag).Role);
    }

    [TestMethod]
    public void A1_2_TaskPath_RethrowPreservesOriginalStackTrace()
    {
        Program.DefaultValues.UseBrowserWindowForDownload = false;

        var grid = this.CreateFilledCastGrid([Actor("Max"
            , "Mustermann"
            , "nm0000103"
            , "Sidekick"
            , birthYear: string.Empty
            , birthYearWasRetrieved: false)]);

        var ex = Assert.ThrowsExactly<KeyNotFoundException>(() => PersonGridAdapter.GetBirthYears(grid
            , new Dictionary<string, PersonInfo>()
            , Program.DefaultValues
            , this.Log
            , true
            , this.AddMessage
            , () =>
            {
            }));

        Assert.IsTrue(ex.StackTrace.Contains(nameof(BirthYearService) + "." + nameof(BirthYearService.GetBirthYear)), ex.StackTrace);
    }

    [TestMethod]
    [DataRow(5, -1)]
    [DataRow(-1, 0)]
    public void A1_3_CacheForm_HeaderClick_DoesNotThrow(int columnIndex, int rowIndex)
    {
        using var form = new Forms.CacheForm([], "Test");

        InvokeCellContentClick(form
            , form
            , columnIndex
            , rowIndex);
    }

    [TestMethod]
    [DataRow(3, -1)]
    [DataRow(-1, 0)]
    public void A1_3_EpisodesForm_HeaderClick_DoesNotThrow(int columnIndex, int rowIndex)
    {
        using var form = new Forms.EpisodesForm([]);

        InvokeCellContentClick(form
            , form
            , columnIndex
            , rowIndex);
    }

    [TestMethod]
    [DataRow(ColumnNames.Link)]
    [DataRow(ColumnNames.MoveUp)]
    [DataRow(ColumnNames.MoveDown)]
    [DataRow(ColumnNames.RemoveRow)]
    public void A1_3_ParseBaseForm_ColumnHeaderClick_DoesNotThrow(string columnName)
    {
        var grid = this.CreateFilledCastGrid(MovieCast());

        using var form = new Forms.CastCrewEdit2ParseBaseForm();

        InvokeCellContentClick(form
            , grid
            , grid.Columns[columnName].Index
            , -1);
    }

    [TestMethod]
    public void A1_3_ParseBaseForm_RowHeaderClick_DoesNotThrow()
    {
        var grid = this.CreateFilledCastGrid(MovieCast());

        using var form = new Forms.CastCrewEdit2ParseBaseForm();

        InvokeCellContentClick(form
            , grid
            , -1
            , 1);
    }
}
