# DataGridView Decoupling Plan – Open Items

Parts 0, A, B and C1–C9 are done; the full plan with all results is in git history (`plan.md` at commit `c96dd01`).

Current state: 257 offline tests green; full suite 279/283 (the 4 failures are the known live-IMDb tests below).

## 1. Manual UI smoke test

Not covered by the automated tests; must be done by hand in the running app.

- Main form cast and crew grids (B3): fill, move up/down, remove row, edit cells, copy to clipboard (normal and extended).
- Crew role editor (`EditIMDbToDVDProfilerCrewRoleTransformation`): add and delete rows, change the category and role dropdowns, switch the selection between the grids, save.
- Window size, position and state are restored after a restart (all sizable forms and the crew role editor).

## 2. Commit the coding-guidelines pass

- The guideline changes (formatting, constructor initializers, renames, extracted nested methods) are uncommitted.
- They are mixed with an external Visual Studio Code Cleanup (about 120 files, incl. `.vb`: file-scoped namespaces,
  `this.`/`Me.`, sorted usings, no logic changes). Review the diff, then commit as one or split it.

## 3. Optional / deferred

| # | Item | Why deferred |
|---|------|--------------|
| 3.1 | `async`/`await` with `IProgress<T>` and `CancellationToken` for the birth year and headshot lookups. | The forms call the service wrappers synchronously on the UI thread. Needs a re-entrancy review first (disable all buttons and menus that touch the grids or caches while running). The services are ready; only the wrappers would move the call into `Task.Run`. |
| 3.2 | Move/Remove without a full grid rebuild (`Rows.Clear()` + refill); `BindingList`/`CellFormatting` rewrite. | UI change without a decoupling benefit; the model is already the single source of truth. |
| 3.3 | Editable caption cells in the read-only title and divider rows. | Feature change; the handlers already sync those cells if this is enabled. |
| 3.4 | Remaining global settings reads: `WebSiteReader` (`UseBrowserWindow`) and `NameParser` (`ParseFirstNameInitialsIntoFirstAndMiddleName`). | No settings object in scope; `NameParser` is a leaf called from many parsers, so threading the value through is a wide change. |

## 4. Known test failures (not caused by this work)

`CastHotShots`, `CastUchu`, `CrewStarTrek1`, `Grease` compare against live IMDb pages that have changed.
They failed before Part 0; fixing them means updating the expected data.