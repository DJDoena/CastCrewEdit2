using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests.Grid;
using Microsoft.VisualStudio.TestTools.UnitTesting;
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
        Open(DefaultData());

        CollectionAssert.AreEqual(new[] { "Charlie", "Alpha", "Bravo" }, TypeNames());
        Assert.AreEqual("c1=Director,c2=Custom", ShownSubtypes());
        Assert.AreEqual("Director,Custom", RoleItems());
    }

    [TestMethod]
    public void SelectRow_ShowsItsSubtypes_AndTheRolesOfItsCategory()
    {
        Open(DefaultData());

        Select(2);

        Assert.AreEqual("b1=Producer,b2=Custom,b3=Custom", ShownSubtypes());
        Assert.AreEqual("Producer,Executive Producer,Custom", RoleItems());
    }

    [TestMethod]
    public void EditSubtype_ThenSelectOtherRow_WritesBackToModel()
    {
        Open(DefaultData());

        PickCombo(_subs, 1, 1, Director);
        _subs.EndEdit();
        Select(1);

        Assert.AreEqual("c1=Director,c2=Director", ModelSubtypes("Charlie"));
        Select(0);
        Assert.AreEqual("c1=Director,c2=Director", ShownSubtypes());
    }

    [TestMethod]
    public void AddAndDeleteSubtype_ThenReselect_KeepsChanges()
    {
        Open(DefaultData());

        TypeInNewRow(_subs, "c3");
        _subs.CurrentCell = _subs.Rows[0].Cells[0];
        DeleteRow(_subs, 0);
        Select(1);
        Select(0);

        Assert.AreEqual("c2=Custom,c3=Custom", ShownSubtypes());
        Assert.AreEqual("c2=Custom,c3=Custom", ModelSubtypes("Charlie"));
    }

    [TestMethod]
    public void DeleteMiddleRow_RemovesItsModel_AndOtherRowsKeepTheirSubtypes()
    {
        Open(DefaultData());

        Select(1);
        DeleteRow(_types, 1);

        CollectionAssert.AreEqual(new[] { "Charlie", "Bravo" }, TypeNames());
        CollectionAssert.AreEqual(new[] { "Charlie", "Bravo" }, _form.CreditTypeModels.Select(c => c.IMDbCreditType).ToArray());
        Select(1);
        Assert.AreEqual("b1=Producer,b2=Custom,b3=Custom", ShownSubtypes());
        Select(0);
        Assert.AreEqual("c1=Director,c2=Custom", ShownSubtypes());
    }

    [TestMethod]
    public void DeleteLastRow_RemovesItsModel()
    {
        Open(DefaultData());

        Select(2);
        DeleteRow(_types, 2);

        CollectionAssert.AreEqual(new[] { "Charlie", "Alpha" }, _form.CreditTypeModels.Select(c => c.IMDbCreditType).ToArray());
        Select(1);
        Assert.AreEqual("a1=Custom", ShownSubtypes());
    }

    [TestMethod]
    public void ChangeCategory_ThenLeaveRow_UpdatesModel_AndResetsRolesToCustom()
    {
        Open(DefaultData());

        PickCombo(_types, 0, 1, CreditTypes.Production);
        Select(1);

        var charlie = Model("Charlie");
        Assert.AreEqual(CreditTypes.Production, charlie.DVDProfilerCreditType);
        Assert.AreEqual("c1=Custom,c2=Custom", ModelSubtypes("Charlie"));
        Assert.AreEqual(CreditTypes.Writing, Model("Alpha").DVDProfilerCreditType);
        Select(0);
        Assert.AreEqual("Producer,Executive Producer,Custom", RoleItems());
    }

    [TestMethod]
    public void AddCreditType_WithKeyboard_AddsModelEntry()
    {
        Open(DefaultData());

        Select(2);
        PressKey("ProcessDownKey", Keys.Down);
        TypeText("Delta");
        PressKey("ProcessUpKey", Keys.Up);

        CollectionAssert.AreEqual(new[] { "Charlie", "Alpha", "Bravo", "Delta" }, TypeNames());
        var delta = Model("Delta");
        Assert.AreEqual(CreditTypes.Direction, delta.DVDProfilerCreditType);
        Assert.AreEqual(0, delta.CreditSubtypeList.Length);
    }

    [TestMethod]
    public void AddCreditTypeWithSubtype_IsSaved()
    {
        Open(DefaultData());

        Select(2);
        PressKey("ProcessDownKey", Keys.Down);
        TypeText("Delta");
        TypeInNewRow(_subs, "d1");
        Select(0);

        var saved = _form.GetCreditTypesToSave();
        CollectionAssert.AreEqual(new[] { "Charlie", "Alpha", "Bravo", "Delta" }, saved.Select(c => c.IMDbCreditType).ToArray());
        Assert.AreEqual("d1=Custom", ModelSubtypes("Delta"));
    }

    [TestMethod]
    public void GetCreditTypesToSave_DropsCreditTypesWithoutSubtypes()
    {
        var data = DefaultData();
        data.Add(NewType("Empty", CreditTypes.Music));
        Open(data);

        CollectionAssert.AreEqual(new[] { "Charlie", "Alpha", "Bravo" }, _form.GetCreditTypesToSave().Select(c => c.IMDbCreditType).ToArray());
    }

    [TestMethod]
    [Ignore("Known bug C0/F1, fixed in C1")]
    public void EmptyData_SelectNewRow_DoesNotThrow_AndTypingAddsModelEntry()
    {
        Open(new List<CreditType>());

        _types.CurrentCell = _types.Rows[_types.NewRowIndex].Cells[0];
        TypeText("Delta");
        _types.EndEdit();

        CollectionAssert.AreEqual(new[] { "Delta" }, _form.CreditTypeModels.Select(c => c.IMDbCreditType).ToArray());
        TypeInNewRow(_subs, "d1");
        _types.CurrentCell = _types.Rows[_types.NewRowIndex].Cells[0];
        Assert.AreEqual("d1=Custom", ModelSubtypes("Delta"));
    }

    [TestMethod]
    [Ignore("Known bug C0/F2, fixed in C1")]
    public void Sort_ThenSelectRow_ShowsItsOwnSubtypes()
    {
        Open(DefaultData());

        _types.Sort(_types.Columns[0], ListSortDirection.Ascending);
        Select(0);

        CollectionAssert.AreEqual(new[] { "Alpha", "Bravo", "Charlie" }, TypeNames());
        Assert.AreEqual("a1=Custom", ShownSubtypes());
        Assert.AreEqual("Original Material By,Screenwriter,Writer,Original Characters By,Created By,Story By,Developed By,Custom", RoleItems());
    }

    [TestMethod]
    [Ignore("Known bug C0/F2, fixed in C1")]
    public void Sort_ThenEditSubtypes_WritesToTheShownCreditType()
    {
        Open(DefaultData());

        _types.Sort(_types.Columns[0], ListSortDirection.Ascending);
        Select(1);
        TypeInNewRow(_subs, "b4");
        Select(2);

        Assert.AreEqual("b1=Producer,b2=Custom,b3=Custom,b4=Custom", ModelSubtypes("Bravo"));
        Assert.AreEqual("a1=Custom", ModelSubtypes("Alpha"));
        Assert.AreEqual("c1=Director,c2=Custom", ShownSubtypes());
    }

    [TestMethod]
    [Ignore("Known bug C0/F2, fixed in C1")]
    public void Sort_ThenDeleteRow_RemovesTheRightModel()
    {
        Open(DefaultData());

        _types.Sort(_types.Columns[0], ListSortDirection.Ascending);
        Select(0);
        DeleteRow(_types, 0);

        CollectionAssert.AreEqual(new[] { "Charlie", "Bravo" }, _form.CreditTypeModels.Select(c => c.IMDbCreditType).ToArray());
    }

    [TestMethod]
    [Ignore("Known bug C0/F3, fixed in C1")]
    public void EnterNewRowAndLeave_WithoutTyping_AddsNoModelEntry()
    {
        Open(DefaultData());

        Select(2);
        PressKey("ProcessDownKey", Keys.Down);
        PressKey("ProcessUpKey", Keys.Up);

        Assert.AreEqual(3, _form.CreditTypeModels.Count);
        Assert.AreEqual("b1=Producer,b2=Custom,b3=Custom", ShownSubtypes());
    }

    [TestMethod]
    [Ignore("Known bug C0/F4, fixed in C1")]
    public void PickCategory_UpdatesRoleListImmediately()
    {
        Open(DefaultData());

        PickCombo(_types, 0, 1, CreditTypes.Production);

        Assert.AreEqual("Producer,Executive Producer,Custom", RoleItems());
        Assert.AreEqual(CreditTypes.Production, Model("Charlie").DVDProfilerCreditType);
    }

    [TestMethod]
    [Ignore("Known bug C0/F5, fixed in C1")]
    public void PendingSubtypeEdit_IsKept_WhenSelectionChanges()
    {
        Open(DefaultData());

        PickCombo(_subs, 1, 1, Director);
        Select(1);

        Assert.AreEqual("c1=Director,c2=Director", ModelSubtypes("Charlie"));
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
            NewType("Charlie", CreditTypes.Direction, ("c1", Director), ("c2", CreditSubtypes.Custom)),
            NewType("Alpha", CreditTypes.Writing, ("a1", CreditSubtypes.Custom)),
            NewType("Bravo", CreditTypes.Production, ("b1", Producer), ("b2", CreditSubtypes.Custom), ("b3", CreditSubtypes.Custom)),
        ];

    private static CreditType NewType(string imdb, string dvd, params (string Name, string Role)[] subtypes)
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

    private static void TypeInNewRow(GridView GridView, string text)
    {
        GridView.CurrentCell = GridView.Rows[GridView.NewRowIndex].Cells[0];
        GridView.BeginEdit(true);
        GridView.EditingControl.Text = text;
        GridView.NotifyCurrentCellDirty(true);
        GridView.EndEdit();
    }

    private static void PickCombo(GridView GridView, int rowIndex, int columnIndex, string value)
    {
        GridView.CurrentCell = GridView.Rows[rowIndex].Cells[columnIndex];
        GridView.BeginEdit(true);
        ((ComboBox)GridView.EditingControl).SelectedItem = value;
        Assert.IsTrue(GridView.IsCurrentCellDirty || !GridView.IsCurrentCellInEditMode);
    }

    private void PressKey(string method, Keys key)
    {
        typeof(GridView).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_types, [key]);
        Application.DoEvents();
    }

    private static void DeleteRow(GridView GridView, int rowIndex)
    {
        GridView.ClearSelection();
        GridView.Rows[rowIndex].Selected = true;
        typeof(GridView).GetMethod("ProcessDeleteKey", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(GridView, [Keys.Delete]);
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
        => string.Join(",", Model(imdb).CreditSubtypeList.Select(s => $"{s.IMDbCreditSubtype.Value}={s.DVDProfilerCreditSubtype}"));
}
