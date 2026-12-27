using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;

/// <summary>
/// <see cref="GridRows"/> builds unattached rows for <c>Rows.AddRange</c> (cache viewer, known names editor).
/// </summary>
[TestClass]
[TestCategory(GridTestBase.Category)]
public sealed class GridRowsTests
{
    [TestMethod]
    public void AddRange_WithNewRowPlaceholder_InsertsAboveIt_LikeRowsAdd()
    {
        using var grid = CreateGrid(allowUserToAddRows: true);

        grid.Rows.AddRange(new[] { CreateRow(grid
            , "a"
            , "1"), CreateRow(grid
                , "b"
                , "2") });

        Assert.AreEqual(3, grid.Rows.Count);
        Assert.AreEqual(2, grid.NewRowIndex);
        Assert.IsTrue(grid.Rows[2].IsNewRow);
        CollectionAssert.AreEqual(new[] { "a", "b" }, Enumerable.Range(0, 2).Select(i => grid.Rows[i].Cells["FullName"].Value).ToArray());
        CollectionAssert.AreEqual(new[] { "1", "2" }, Enumerable.Range(0, 2).Select(i => grid.Rows[i].Cells["LastName"].Value).ToArray());
    }

    [TestMethod]
    public void CreateDetachedRow_ClonesRowTemplate_AndCreatesOneCellPerColumn()
    {
        using var grid = CreateGrid(allowUserToAddRows: false);

        grid.RowTemplate.DefaultCellStyle.BackColor = Color.Khaki;

        var row = grid.CreateDetachedRow();

        Assert.IsNull(row.DataGridView);
        Assert.AreEqual(grid.Columns.Count, row.Cells.Count);
        Assert.IsInstanceOfType(row.Cells[1], typeof(DataGridViewLinkCell));
        Assert.AreEqual(Color.Khaki, row.DefaultCellStyle.BackColor);
        Assert.AreNotSame(grid.RowTemplate, row);
    }

    [TestMethod]
    public void SetValue_UsesTheGridColumnIndex()
    {
        using var grid = CreateGrid(allowUserToAddRows: false);

        var row = grid.CreateDetachedRow();

        row.SetValue(grid
            , "LastName"
            , "Doe");

        Assert.AreEqual("Doe", row.Cells[grid.Columns["LastName"].Index].Value);
        Assert.IsNull(row.Cells[grid.Columns["FullName"].Index].Value);
    }

    private static DataGridView CreateGrid(bool allowUserToAddRows)
    {
        var grid = new DataGridView() { AllowUserToAddRows = allowUserToAddRows };

        grid.Columns.Add(new DataGridViewTextBoxColumn() { Name = "FullName" });
        grid.Columns.Add(new DataGridViewLinkColumn() { Name = "Link" });
        grid.Columns.Add(new DataGridViewTextBoxColumn() { Name = "LastName" });

        return grid;
    }

    private static DataGridViewRow CreateRow(DataGridView grid
        , string fullName
        , string lastName)
    {
        var row = grid.CreateDetachedRow();

        row.SetValue(grid
            , "FullName"
            , fullName);
        row.SetValue(grid
            , "LastName"
            , lastName);

        return row;
    }
}
