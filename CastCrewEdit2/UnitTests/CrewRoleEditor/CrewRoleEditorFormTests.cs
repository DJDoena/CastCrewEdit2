using DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Editor = DoenaSoft.DVDProfiler.EditIMDbToDVDProfilerCrewRoleTransformation;
using GridView = System.Windows.Forms.DataGridView;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.CrewRoleEditor;

/// <summary>
/// Drives the real form of the EditIMDbToDVDProfilerCrewRoleTransformation tool.
/// Column 0 of the credit type GridView is the IMDb category, column 1 the DVD Profiler category.
/// Column 0 of the subtype GridView is the IMDb role, column 1 the DVD Profiler role.
/// </summary>
[STATestClass]
[TestCategory(GridTestBase.Category)]
public sealed class CrewRoleEditorFormTests
{
    private const string Director = "Director";

    private const string Producer = "Producer";

    private Editor.MainForm _form;

    private GridView _types;

    private GridView _subs;

    [TestCleanup]
    public void Cleanup()
    {
        _form?.Dispose();
        _form = null;
    }

    [TestMethod]
    public void Load_ShowsCreditTypesInDataOrder_AndSubtypesOfFirstRow()
    {
        this.Open(DefaultData());

        CollectionAssert.AreEqual(new[] { "Charlie", "Alpha", "Bravo" }, this.TypeNames());
        Assert.AreEqual("c1=Director,c2=Custom", this.ShownSubtypes());
        Assert.AreEqual("Director,Custom", this.RoleItems());
    }

    [TestMethod]
    public void SelectRow_ShowsItsSubtypes_AndTheRolesOfItsCategory()
    {
        this.Open(DefaultData());

        this.Select(2);

        Assert.AreEqual("b1=Producer,b2=Custom,b3=Custom", this.ShownSubtypes());
        Assert.AreEqual("Producer,Executive Producer,Custom", this.RoleItems());
    }

    [TestMethod]
    public void EditSubtype_ThenSelectOtherRow_WritesBackToModel()
    {
        this.Open(DefaultData());

        PickCombo(_subs
            , 1
            , 1
            , Director);
        _subs.EndEdit();
        this.Select(1);

        Assert.AreEqual("c1=Director,c2=Director", this.ModelSubtypes("Charlie"));
        this.Select(0);
        Assert.AreEqual("c1=Director,c2=Director", this.ShownSubtypes());
    }

    [TestMethod]
    public void AddAndDeleteSubtype_ThenReselect_KeepsChanges()
    {
        this.Open(DefaultData());

        TypeInNewRow(_subs, "c3");
        _subs.CurrentCell = _subs.Rows[0].Cells[0];
        DeleteRow(_subs, 0);
        this.Select(1);
        this.Select(0);

        Assert.AreEqual("c2=Custom,c3=Custom", this.ShownSubtypes());
        Assert.AreEqual("c2=Custom,c3=Custom", this.ModelSubtypes("Charlie"));
    }

    [TestMethod]
    public void DeleteMiddleRow_RemovesItsModel_AndOtherRowsKeepTheirSubtypes()
    {
        this.Open(DefaultData());

        this.Select(1);
        DeleteRow(_types, 1);

        CollectionAssert.AreEqual(new[] { "Charlie", "Bravo" }, this.TypeNames());
        CollectionAssert.AreEqual(new[] { "Charlie", "Bravo" }, _form.CreditTypeModels.Select(c => c.IMDbCreditType).ToArray());
        this.Select(1);
        Assert.AreEqual("b1=Producer,b2=Custom,b3=Custom", this.ShownSubtypes());
        this.Select(0);
        Assert.AreEqual("c1=Director,c2=Custom", this.ShownSubtypes());
    }

    [TestMethod]
    public void DeleteLastRow_RemovesItsModel()
    {
        this.Open(DefaultData());

        this.Select(2);
        DeleteRow(_types, 2);

        CollectionAssert.AreEqual(new[] { "Charlie", "Alpha" }, _form.CreditTypeModels.Select(c => c.IMDbCreditType).ToArray());
        this.Select(1);
        Assert.AreEqual("a1=Custom", this.ShownSubtypes());
    }

    [TestMethod]
    public void ChangeCategory_ThenLeaveRow_UpdatesModel_AndResetsRolesToCustom()
    {
        this.Open(DefaultData());

        PickCombo(_types
            , 0
            , 1
            , CreditTypes.Production);
        this.Select(1);

        var charlie = this.Model("Charlie");
        Assert.AreEqual(CreditTypes.Production, charlie.DVDProfilerCreditType);
        Assert.AreEqual("c1=Custom,c2=Custom", this.ModelSubtypes("Charlie"));
        Assert.AreEqual(CreditTypes.Writing, this.Model("Alpha").DVDProfilerCreditType);
        this.Select(0);
        Assert.AreEqual("Producer,Executive Producer,Custom", this.RoleItems());
    }

    [TestMethod]
    public void AddCreditType_WithKeyboard_AddsModelEntry()
    {
        this.Open(DefaultData());

        this.Select(2);
        this.PressKey("ProcessDownKey", Keys.Down);
        this.TypeText("Delta");
        this.PressKey("ProcessUpKey", Keys.Up);

        CollectionAssert.AreEqual(new[] { "Charlie", "Alpha", "Bravo", "Delta" }, this.TypeNames());
        var delta = this.Model("Delta");
        Assert.AreEqual(CreditTypes.Direction, delta.DVDProfilerCreditType);
        Assert.AreEqual(0, delta.CreditSubtypeList.Length);
    }

    [TestMethod]
    public void AddCreditTypeWithSubtype_IsSaved()
    {
        this.Open(DefaultData());

        this.Select(2);
        this.PressKey("ProcessDownKey", Keys.Down);
        this.TypeText("Delta");
        TypeInNewRow(_subs, "d1");
        this.Select(0);

        var saved = _form.GetCreditTypesToSave();
        CollectionAssert.AreEqual(new[] { "Charlie", "Alpha", "Bravo", "Delta" }, saved.Select(c => c.IMDbCreditType).ToArray());
        Assert.AreEqual("d1=Custom", this.ModelSubtypes("Delta"));
    }

    [TestMethod]
    public void GetCreditTypesToSave_DropsCreditTypesWithoutSubtypes()
    {
        var data = DefaultData();
        data.Add(NewType("Empty", CreditTypes.Music));
        this.Open(data);

        CollectionAssert.AreEqual(new[] { "Charlie", "Alpha", "Bravo" }, _form.GetCreditTypesToSave().Select(c => c.IMDbCreditType).ToArray());
    }

    [TestMethod]
    public void EmptyData_SelectNewRow_DoesNotThrow_AndTypingAddsModelEntry()
    {
        this.Open(new List<CreditType>());

        _types.CurrentCell = _types.Rows[_types.NewRowIndex].Cells[0];
        this.TypeText("Delta");
        _types.EndEdit();

        CollectionAssert.AreEqual(new[] { "Delta" }, _form.CreditTypeModels.Select(c => c.IMDbCreditType).ToArray());
        TypeInNewRow(_subs, "d1");
        _types.CurrentCell = _types.Rows[_types.NewRowIndex].Cells[0];
        Assert.AreEqual("d1=Custom", this.ModelSubtypes("Delta"));
    }

    [TestMethod]
    public void Sort_ThenSelectRow_ShowsItsOwnSubtypes()
    {
        this.Open(DefaultData());

        _types.Sort(_types.Columns[0], ListSortDirection.Ascending);
        this.Select(0);

        CollectionAssert.AreEqual(new[] { "Alpha", "Bravo", "Charlie" }, this.TypeNames());
        Assert.AreEqual("a1=Custom", this.ShownSubtypes());
        Assert.AreEqual("Original Material By,Screenwriter,Writer,Original Characters By,Created By,Story By,Developed By,Custom", this.RoleItems());
    }

    [TestMethod]
    public void Sort_ThenEditSubtypes_WritesToTheShownCreditType()
    {
        this.Open(DefaultData());

        _types.Sort(_types.Columns[0], ListSortDirection.Ascending);
        this.Select(1);
        TypeInNewRow(_subs, "b4");
        this.Select(2);

        Assert.AreEqual("b1=Producer,b2=Custom,b3=Custom,b4=Custom", this.ModelSubtypes("Bravo"));
        Assert.AreEqual("a1=Custom", this.ModelSubtypes("Alpha"));
        Assert.AreEqual("c1=Director,c2=Custom", this.ShownSubtypes());
    }

    [TestMethod]
    public void Sort_ThenDeleteRow_RemovesTheRightModel()
    {
        this.Open(DefaultData());

        _types.Sort(_types.Columns[0], ListSortDirection.Ascending);
        this.Select(0);
        DeleteRow(_types, 0);

        CollectionAssert.AreEqual(new[] { "Charlie", "Bravo" }, _form.CreditTypeModels.Select(c => c.IMDbCreditType).ToArray());
    }

    [TestMethod]
    public void EnterNewRowAndLeave_WithoutTyping_AddsNoModelEntry()
    {
        this.Open(DefaultData());

        this.Select(2);
        this.PressKey("ProcessDownKey", Keys.Down);
        this.PressKey("ProcessUpKey", Keys.Up);

        Assert.AreEqual(3, _form.CreditTypeModels.Count);
        Assert.AreEqual("b1=Producer,b2=Custom,b3=Custom", this.ShownSubtypes());
    }

    [TestMethod]
    public void PickCategory_UpdatesRoleListImmediately()
    {
        this.Open(DefaultData());

        PickCombo(_types
            , 0
            , 1
            , CreditTypes.Production);

        Assert.AreEqual("Producer,Executive Producer,Custom", this.RoleItems());
        Assert.AreEqual(CreditTypes.Production, this.Model("Charlie").DVDProfilerCreditType);
    }

    [TestMethod]
    public void PendingSubtypeEdit_IsKept_WhenSelectionChanges()
    {
        this.Open(DefaultData());

        PickCombo(_subs
            , 1
            , 1
            , Director);
        this.Select(1);

        Assert.AreEqual("c1=Director,c2=Director", this.ModelSubtypes("Charlie"));
    }

    private void Open(List<CreditType> creditTypes)
    {
        Editor.Program.Settings = new Editor.Settings()
        {
            MainForm = new SizableForm() { Width = 600, Height = 800 },
        };
        Editor.Program.TransformationData = new IMDbToDVDProfilerCrewRoleTransformation()
        {
            CreditTypeList = creditTypes.ToArray(),
        };

        _form = new Editor.MainForm(true);
        _types = (GridView)_form.Controls.Find("CreditTypeDataGridView", true).Single();
        _subs = (GridView)_form.Controls.Find("CreditSubtypeDataGridView", true).Single();
        _types.DataError += (s, e) => throw e.Exception;
        _subs.DataError += (s, e) => throw e.Exception;
        _form.Show();
        Application.DoEvents();
    }

    private static List<CreditType> DefaultData()
        =>
        [
            NewType("Charlie"
                , CreditTypes.Direction
                , ("c1", Director)
                , ("c2", CreditSubtypes.Custom)),
            NewType("Alpha"
                , CreditTypes.Writing
                , ("a1", CreditSubtypes.Custom)),
            NewType("Bravo"
                , CreditTypes.Production
                , ("b1", Producer)
                , ("b2", CreditSubtypes.Custom)
                , ("b3", CreditSubtypes.Custom)),
        ];

    private static CreditType NewType(string imdb
        , string dvd
        , params (string Name, string Role)[] subtypes)
        => new()
        {
            IMDbCreditType = imdb,
            DVDProfilerCreditType = dvd,
            CreditSubtypeList = subtypes.Select(s => new CreditSubtype()
            {
                IMDbCreditSubtype = new IMDbCreditSubtype() { Value = s.Name },
                DVDProfilerCreditSubtype = s.Role,
                DVDProfilerCustomRole = string.Empty,
            }).ToArray(),
        };

    private void Select(int rowIndex)
    {
        _types.CurrentCell = _types.Rows[rowIndex].Cells[0];
        Application.DoEvents();
    }

    private void TypeText(string text)
    {
        _types.BeginEdit(true);
        _types.EditingControl.Text = text;
        _types.NotifyCurrentCellDirty(true);
    }

    private static void TypeInNewRow(GridView gridView, string text)
    {
        gridView.CurrentCell = gridView.Rows[gridView.NewRowIndex].Cells[0];
        gridView.BeginEdit(true);
        gridView.EditingControl.Text = text;
        gridView.NotifyCurrentCellDirty(true);
        gridView.EndEdit();
    }

    private static void PickCombo(GridView gridView
        , int rowIndex
        , int columnIndex
        , string value)
    {
        gridView.CurrentCell = gridView.Rows[rowIndex].Cells[columnIndex];
        gridView.BeginEdit(true);
        ((ComboBox)gridView.EditingControl).SelectedItem = value;
        Assert.IsTrue(gridView.IsCurrentCellDirty || Equals(gridView.CurrentCell.Value, value));
    }

    private void PressKey(string method, Keys key)
    {
        typeof(GridView).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_types, [key]);
        Application.DoEvents();
    }

    private static void DeleteRow(GridView gridView, int rowIndex)
    {
        gridView.ClearSelection();
        gridView.Rows[rowIndex].Selected = true;
        typeof(GridView).GetMethod("ProcessDeleteKey", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(gridView, [Keys.Delete]);
        Application.DoEvents();
    }

    private string[] TypeNames()
        => _types.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow).Select(r => r.Cells[0].Value?.ToString()).ToArray();

    private string ShownSubtypes()
        => string.Join(",", _subs.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow).Select(r => $"{r.Cells[0].Value}={r.Cells[1].Value}"));

    private string RoleItems()
        => string.Join(",", ((DataGridViewComboBoxColumn)_subs.Columns[1]).Items.Cast<object>());

    private CreditType Model(string imdb)
        => _form.CreditTypeModels.Single(c => c.IMDbCreditType == imdb);

    private string ModelSubtypes(string imdb)
        => string.Join(",", this.Model(imdb).CreditSubtypeList.Select(s => $"{s.IMDbCreditSubtype.Value}={s.DVDProfilerCreditSubtype}"));
}
