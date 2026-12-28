using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;

/// <summary>
/// Per-grid suppression of the cell-changed → model sync while the grid is written programmatically.
/// </summary>
internal static class GridFillMode
{
    /// <summary>
    /// Per-grid nesting depth of programmatic fills. While a grid's depth is > 0, its cell-changed handlers do not sync back into the model.
    /// </summary>
    private static readonly ConditionalWeakTable<DataGridView, StrongBox<int>> _dataFillDepths;

    static GridFillMode()
    {
        _dataFillDepths = new ConditionalWeakTable<DataGridView, StrongBox<int>>();
    }

    internal static void RunInFillMode(this DataGridView dataGridView, Action action)
    {
        var depth = _dataFillDepths.GetValue(dataGridView, _ => new StrongBox<int>());

        Interlocked.Increment(ref depth.Value);

        try
        {
            action();
        }
        finally
        {
            Interlocked.Decrement(ref depth.Value);
        }
    }

    internal static bool IsInFillMode(this DataGridView dataGridView)
        => dataGridView != null
            && _dataFillDepths.TryGetValue(dataGridView, out var depth)
            && Volatile.Read(ref depth.Value) > 0;
}
