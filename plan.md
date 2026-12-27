# DataGridView Remediation & Decoupling Plan

Scope: `CastCrewEdit2` main application (`CastCrewEdit2\CastCrewEdit2\CastCrewEdit2`) and the shared `CastCrewEdit2Library`.
The secondary tools (`CheckForDuplicatesInCastCrewEdit2Cache`, `CompareProfilerXMLAndCastCrewEdit2Cache`,
`EditIMDbToDVDProfilerCrewRoleTransformation`) are only touched where they consume shared library APIs.

## Execution order

1. **Part 0 – Characterization tests** (must be green against the *current* code before any production change).
2. **Part A – Quick fixes** (each fix turns a pending known-bug test green).
3. **Part B – Decoupling** (every phase keeps all Part 0 tests green; intentional behavior changes update the affected test in the same commit).
4. **Part C – Crew role editor grid fixes and remaining UI ↔ logic coupling** (same rules: tests first, one commit per step).

### Status

| Part | State |
|------|-------|
| Part 0 | Done. 133 tests in `UnitTests\DataGridView\` (186 after Phase 7) (`TestCategory=DataGridView`, offline, about 5 s); 9 snapshots approved. |
| Part A | Done (A1.1, A1.2, A1.3, A2 for the main app; A2 for the secondary tools in Phase 7). All T8 tests are enabled and green. |
| Part B | Phases 1–7 done (see below). Pending: manual UI smoke test (B3). |
| Part C | Done (C1–C8; C9 evaluated, not changed). 257 offline tests green; full suite: only the known live-IMDb data differences fail. Pending: manual UI smoke test of the crew role editor and of window size/position restore. |

Phase 1 results (141 tests green, snapshots unchanged):
- The static `_dataFillMode` was replaced by a per-grid depth counter (`ConditionalWeakTable<DataGridView, StrongBox<int>>`).
  `RunInDataFillMode(grid, action)` is nestable and exception-safe; `IsInDataFillMode(grid)` is used by both handlers.
  `FillCrewRows` now also runs in data-fill mode. Retrieving birth years for one grid no longer blocks edits in another.
- Crew edits (`MiddleName`, `LastName`, `CreditType`, `CreditSubtype`, `CustomRole`, `CreditedAs`) are synced to `CrewInfo`.
  A `CreditType` change resets the subtype to `Custom` in the grid **and** the model.
- Both handlers read cells like the export (`value?.ToString()`). A cleared cell (`DBNull`) now syncs as `""` instead of
  throwing `InvalidCastException` in the cast handler.
- Audit: all programmatic cell writes (`BirthYearGetter`, `AdaptDuplicateBirthYearRow`) already update the model and
  only touch the grid they were called for; `EndInvoke` completes inside the suppression scope.

Phase 2 + 3 results (160 tests green; one intentional snapshot change, see below):
- New `Helper\Export\CastCrewExportBuilder` (`BuildCast`/`BuildCrew`/`BuildExtendedCast`/`BuildExtendedCrew`/`FillCast`/`FillCrew`)
  works on `IReadOnlyList<CastInfo/CrewInfo>`. The `DataGridViewHelper.Copy*`/`BuildExtended*` methods are thin UI
  wrappers: collect `row.Tag` (`GetCastRows`/`GetCrewRows`) → builder → clipboard/`MessageBox`/adapter event.
  The cell-based `CreateCastMember`/`CreateCrewMember` are gone. Grid-free builder tests verify against the same approved snapshots.
- Displayed and exported birth year use one rule, `PersonInfoHelper.GetDisplayBirthYear`: the real birth year, or the
  fake birth year if there is no real one (the forced-fake path shows the fake year in the cell while `BirthYear` is `""`).
- New `Helper\Services\DuplicateChecker` (`DuplicateChecker.Cast`/`.Crew`) takes the row model and owns the confirmed-duplicates
  dictionaries (tests no longer use reflection). The lookup person normalizes missing names to `""` like the old row constructor.
- `CreateFakeBirthYearAsString`/`AsInt` and `CreatePersonLinkHtml` moved to the grid-free `Helper\PersonInfoHelper`.
- The `PersonInfo(DataGridViewRow, string)` and `PersonInfoWithoutBirthYear(DataGridViewRow, string)` constructors were
  removed from the library; `PersonInfo.cs` no longer references `System.Windows.Forms`.
- **Intentional change:** `FillCrewRows` now writes the birth year cell like `FillCastRows`, and the export reads the
  birth year from the model. A crew model that already has a birth year when it is filled is now exported with it
  instead of `0` (snapshots `Crew_MovieWithAllCreditTypes` and `Crew_Extended_Sorted`: director `BirthYear="0"` → `"1899"`).
  In the app, parsed crew models start without a birth year, so normal flows are unchanged.
- **Consequence of exporting from the model:** cell edits reach the export only through the cell handlers, which every
  form wires up (`MainForm`, `EpisodeForm`). `Cast_EditedCells_AreExported` now wires the handler like the forms do.
- Known edge case: if a forced fake birth year is removed from the config and "Get birth years" is run again on the same
  rows without finding a real year, the row model keeps the old fake year and the export uses it (before, the cell showed
  and exported nothing). Running the parse again resets the models.

Phase 4 results (170 tests green, no snapshot changes):
- New `Helper\Services\BirthYearService` works on the row models in display order. It groups by `PersonLink`
  (`GroupByPersonLink`, replaces `BirthYearGetter.GetGroupedBirthYears(DataGridView)`), looks up the first row of each
  group, copies the result to the duplicate rows and reports both through callbacks:
  `onBirthYearDetermined(rowIndex, birthYear)` and `onDuplicateAdapted(rowIndex, firstRowIndex)`.
  The per-person logic moved unchanged from `BirthYearGetter` (which now only parses IMDb pages).
- New `Helper\Services\HeadshotService` (same batching, each `PersonLink` once; testable with an injected lookup).
- `DataGridViewHelper.GetBirthYears/GetHeadshots` are thin wrappers: collect `row.Tag` → service → write the birth year
  cell and its style (white unless additional row; duplicates copy value and color of the first row) inside the
  per-grid suppression scope.
- `BeginInvoke`/`EndInvoke`/`InvokeRequired` are gone: the service runs a batch, waits for it and then invokes the
  callbacks on the calling thread. This matches the old effective timing (the queued cell writes ran in `EndInvoke`
  after `Task.WaitAll`).
- Error path difference: if one lookup of a parallel batch throws, the cell updates of the other lookups of that batch
  are no longer applied (before, they were queued and ran later, outside the suppression scope). The models are
  updated in both cases.
- Thread safety: `Log` and the form's message queue already lock; nothing to add.
- **Deferred:** `async`/`await` with `IProgress<T>` and `CancellationToken`. The forms still call the wrappers
  synchronously on the UI thread. Making them asynchronous needs a re-entrancy review of the forms (disable all
  buttons and menus that touch the grids or the caches while running) and is a UI change, not a decoupling step.
  The services are ready for it: only the wrappers would have to move the service call into `Task.Run`.

Phase 5 results (183 tests green, no snapshot changes):
- New library file `CreditTypes.cs` with `CreditTypes` (constants + `All`), `CreditSubtypes` and
  `CreditSubtypeCatalog.GetSubtypes(creditType)` (always ends with `Custom`; unknown/`null` types only get `Custom`).
  Before the old helper was deleted, a temporary test proved the catalog returns exactly what
  `FillCreditSubtypes` put into the combo box for every type, an unknown type and `null`.
- `CreditTypesDataGridViewHelper` was **deleted** instead of being kept as an `[Obsolete]` facade: all consumers are in
  this solution and were migrated (parsers, `DataGridViewHelper`, the `EditIMDbToDVDProfilerCrewRoleTransformation`
  tool, the tests). Each UI fills its combo box from the catalog with a small private `FillCreditSubtypes` helper.
  This is a public API removal from `CastCrewEdit2Library`; external consumers (if any) must switch to the new types.
- `ColumnNames` moved from the library to the main app (`Forms\Grid\ColumnNames.cs`, same namespace); it was only used there.
  `CastCrewEdit2Library` no longer references any `DataGridView*` type.
- `PersonTypes.Cast/Crew` (main app) replace `DataGridViewTexts.Cast/Crew` in `CastInfo`, `CrewInfo`, `Program` and
  `DuplicateChecker`. The values were deliberately **not** turned into constants: `PersonInfo.Type` is `[XmlIgnore]`
  (never persisted) but it is a localized display label (German: `Darsteller`/`Crew`, shown in the cache viewer),
  so `PersonTypes` forwards to the resource to keep behavior identical.
- Search check: in the main app, `DataGridView*` types are only used in `Forms\` and in `Helper\DataGridViewHelper.cs`
  (moved in Phase 6). `Resources\DataGridViewTexts` is a resource name, not a grid type.

Phase 6 results (183 tests green, no snapshot changes):
- `Helper\DataGridViewHelper.cs` was deleted and split into `Forms\Grid\` (namespace `…CastCrewEdit2.Forms.Grid`):
  - `CastGridAdapter` / `CrewGridAdapter`: `CreateColumns`, `FillRows`, `GetRows`, `OnCellValueChanged`,
    `CopyToClipboard`, `CopyExtendedToClipboard`, `BuildExtendedInformation`, `CopyExtendedInformationToClipboard`;
    `CastGridAdapter.IsButtonEnabled(row, column)` replaces the button-cell casts in `CastCrewEdit2ParseBaseForm`.
  - `PersonGridAdapter`: `GetBirthYears`/`GetHeadshots` (service wrappers that refresh the birth year cell of a single
    row), column/row factories and cell helpers shared by both adapters.
  - `GridFillMode` (`Run`/`IsActive`, formerly `RunInDataFillMode`/`IsInDataFillMode`).
  - `DataGridViewDisableButtonColumn` / `DataGridViewDisableButtonCell` (no longer nested).
- Fill, styling, read-only rules and button states were moved unchanged; repeated column definitions use a small factory
  (`CreateColumn<T>`/`CreateButtonColumn`, same property values, pinned by `GridColumnsTests`).
- Search check: in the main app, `DataGridView*` types are only used in `Forms\` (incl. `Forms\Grid\`);
  `CastCrewEdit2Library` has none.
- Decision on the read-only marker rows (see findings): **kept as they are**. Making the caption cells editable is a
  UI feature change, not a decoupling step; the handlers already sync those cells if this is enabled later.
- Skipped optional items: Move/Remove still rebuild the grid (`Rows.Clear()` + refill); the `BindingList`/`CellFormatting`
  rewrite was not done. Both are UI changes without a decoupling benefit now that the model is the single source of truth.

Phase 7 results (186 tests green; full suite 211/215, the 4 failures are the live-IMDb tests that already failed before Part 0):
- `CacheForm` and `EditKnownNamesConfigFileForm` build unattached rows with the new `Forms\Grid\GridRows` extension methods
  (`grid.CreateDetachedRow()` = row template clone + `CreateCells`, `row.SetValue(grid, …)` by column index because unattached rows can't
  resolve column names) and add them with one `Rows.AddRange`. In the known-names editor (`AllowUserToAddRows = true`)
  `AddRange` inserts above the "new row" placeholder like `Rows.Add()`, so the save loop (`Rows.Count - 1`) is unchanged
  (verified on .NET Framework and pinned by `GridRowsTests`). Neither grid handles `CellValueChanged`/`RowsAdded`.
- `CheckForDuplicatesInCastCrewEdit2Cache`: each check collects the rows per grid and calls `AddRange` once per grid
  (same row order and colors). `CompareProfilerXMLAndCastCrewEdit2Cache` already used `AddRange`.
- Optional A2 for the tools: hard-coded column indices replaced by column names / designer column fields in
  `CheckForDuplicatesInCastCrewEdit2Cache` (click handler), `CompareProfilerXMLAndCastCrewEdit2Cache` (row fill and
  click handler) and `EditIMDbToDVDProfilerCrewRoleTransformation` (credit type cell handler). The indices mapped to the
  same columns, so behavior is unchanged.
- Not changed: `EditIMDbToDVDProfilerCrewRoleTransformation` still adds rows one by one because its `CellValueChanged`
  and `DefaultValuesNeeded` handlers depend on the per-row events; `EpisodesForm` and the TV seasons grid in `MainForm`
  only show a handful of rows. `VirtualMode` was not needed.

Findings while characterizing (current behavior is pinned by tests and was **not** changed):
- Title, divider and group-divider-start rows are **entirely read-only** in the UI. `FillCastRows`/`FillCrewRows` set
  `row.ReadOnly = true` and then `cell.ReadOnly = false` on the caption cells, but WinForms ignores this on an
  already read-only row. Pinned by T2/T3 (`*_EntirelyReadOnly*`). Decide in Phase 6 whether to make them editable.
- `FillCrewRows` never wrote the BirthYear cell, so crew exports always contained `BirthYear="0"` unless
  `GetBirthYears` ran first. (Changed intentionally in Phase 2.)
- An empty cast grid exports `Title = ""` (not `null`).

How to run: build `UnitTests.csproj` with `-c UnitTest -p:Platform=x64` (remove the env var
`NoDefaultCurrentDirectoryInExePath` in the same shell or `PostBuild.cmd` fails with 9009), then run `vstest.console.exe
CastCrewEdit2.UnitTests.dll /Platform:x64 /TestCaseFilter:TestCategory=DataGridView` from `bin\x64\UnitTest\net472`.

---

## Part 0 – Characterization tests first

Goal: lock in today's observable behavior of all grid-related code before touching it. The tests describe what the code
**does**, not what it should do. Known bugs get separate tests that assert the **correct** behavior and are marked
`[Ignore("Known bug – fixed by A1.x")]` until the fix lands.

### 0.1 Ground rules

- **Location:** existing `CastCrewEdit2\CastCrewEdit2\UnitTests` project (MSTest 4.5.3, `net472`, `UseWindowsForms`,
  `InternalsVisibleTo("CastCrewEdit2.UnitTests")` already present). New folder `UnitTests\DataGridView\`.
- **Offline and deterministic:** inputs are hand-built `CastInfo`/`CrewInfo` lists. No `CreateMockWebResponse`, no IMDb
  access (the existing parser tests download live pages; the new tests must not depend on them).
  All new classes get `[TestCategory("DataGridView")]` so they can be run on their own.
- **No clipboard, no message boxes:** never call `CopyCastToClipboard`/`CopyCrewToClipboard`/`CopyExtended…` in tests
  (the clipboard is shared with the user and needs STA). `addMessage` is captured into a `List<MessageEntry>`.
- **Headless grids:** `new DataGridView { AllowUserToAddRows = false }` without a form; use `[STATestMethod]`.
  Tests that need the `BeginInvoke` path call `CreateControl()` first.
- **Static state isolation** – `GridTestBase` with `[TestInitialize]`:
  - resets `DataGridViewHelper._dataFillMode` to `false` via reflection (mandatory: bug A1.1 can leave it `true`
    and silently poison later tests),
  - assigns fresh `Program.Settings` (fresh `DefaultValues`), `Program.CastCache`, `Program.CrewCache`,
    `Program.PossibleCastDuplicateCache`, `Program.PossibleCrewDuplicateCache`,
  - clears `_confirmedPossibleCastDuplicates` / `_confirmedPossibleCrewDuplicates` and
    `BirthYearParser.ForcedFakeBirthYears` (restore in `[TestCleanup]`).
- **Test data builder** `CastCrewTestData`: title row, divider, normal member, additional row (`IsAdditionalRow`),
  voice/uncredited, birth year retrieved / not retrieved / fake; crew normal, divider, group divider start/end, every
  credit type, custom role.

### 0.2 Allowed production seams (visibility / pure extract-method only, no logic change)

| Seam | Reason |
|------|--------|
| `DataGridViewHelper.CreateCastMember` / `CreateCrewMember`: `private` → `internal` | Reach export mapping without clipboard |
| Extract `internal static ExtendedCastInformation BuildExtendedCastInformation(DataGridView, …)` (and crew equivalent) out of `CopyExtendedCastToClipboard` / `CopyExtendedCrewToClipboard`; the `Copy…` methods call it and then copy | Factory lambdas for `ImdbLink` live inside the `Copy…` methods today |

The external `Utilities.Copy…InformationToClipboard` (serializer + clipboard) is out of scope. Tests serialize the built
`CastInformation`/`CrewInformation` themselves with `XmlSerializer` for snapshots.

### 0.3 Test catalog

| Id | Class | What is pinned |
|----|-------|----------------|
| T1 | `GridColumnsTests` | `CreateCastColumns`: 13 columns, exact order/names/types (TextBox, CheckBox, Link, disable-button), ReadOnly on First/Middle/Last/BirthYear, sort modes. `CreateCrewColumns`: 10 columns, order/types, CreditType combo items (9, in order). **Pins the indices used as hard-coded numbers today:** Link = 8 (cast and crew); cast MiddleName 1, LastName 2, Role 4, Voice 5, Uncredited 6, CreditedAs 7; crew CreditType 4. Protects A2. |
| T2 | `FillCastRowsTests` | Row count, `Tag` is the same `CastInfo` instance, every cell value mapped. Title: LightCyan, read-only except LastName, all 3 buttons disabled. Divider: LightBlue, Middle/LastName editable, Remove disabled, Up disabled iff `isFirstDivider`, Down disabled iff `isLastDivider`. Normal: White, BirthYear cell LightGray iff `!BirthYearWasRetrieved`, Up disabled for the first member after title rows, Down disabled on the last row. Additional row: LightGreen. `_dataFillMode` is `false` afterwards. `DataGridViewDisableButtonCell.Clone()` keeps `Enabled`. |
| T3 | `FillCrewRowsTests` | Styles for Title, Divider, GroupDividerStart (MiddleName editable), GroupDividerEnd, normal (BirthYear always LightGray). CreditSubtype items populated for the row's CreditType; value equals `CrewInfo.CreditSubtype`. |
| T4 | `CellValueChangedTests` | Cast handler: editing MiddleName/LastName/Role/Voice/Uncredited/CreditedAs updates `CastInfo` (Voice/Uncredited as `"True"`/`"False"` strings); editing FirstName/BirthYear/Link/OriginalCredit does **not**. Crew handler: changing CreditType repopulates subtype items and sets subtype to `Custom`; other crew edits are **not** synced to `CrewInfo` (current behavior – Phase B1 changes this test intentionally). |
| T5 | `ExportCharacterizationTests` | Fill → edit cells → `CreateCastMember`/`CreateCrewMember`/`BuildExtended…` → `XmlSerializer` → compare to approved snapshot `UnitTests\DataGridView\Approved\<test>.approved.xml` (first run writes `.received.xml`, approve by renaming; snapshots are committed). Scenarios: movie cast with title row; cast without title (fallback title); TV cast with episode dividers; voice/uncredited/credited-as; birth year numeric / empty / non-numeric; crew with every credit type, custom role, dividers, group dividers; extended variants (`ImdbLink` per member and on root). Plus explicit asserts (list length, title) for readable failures. **Round-trip scenario:** edit cast cells → simulate Move/Remove (`Rows.Clear()` + `FillCastRows` from the `Tag` list) → edits still exported. |
| T6 | `DuplicateDetectionTests` | `embedded: false` with seeded `PossibleCastDuplicateCache`/`CastCache`: emitted `MessageEntry`s, log content, exported birth year with/without `useFakeBirthYears`. Direct tests for `CreateFakeBirthYearAsString`. Confirmed-duplicates state is reset per test. |
| T7 | `GetBirthYearsTests` (offline paths only) | Title/divider rows and persons with existing BirthYear are skipped. `ForcedFakeBirthYears` entry → fake year in cell and model, cell White. `TakeBirthYearFromLocalCache` with retrieved cache entry → cache value used, no download. Duplicate rows (same `PersonLink`) copy the first row's value and color; additional rows stay green. Executed both with and without a created handle (direct vs. `BeginInvoke` path). Missing `PersonLink` in the cache dictionary → `KeyNotFoundException` propagates (current behavior, active test). |
| T8 | Known-bug tests (`[Ignore]` until fixed) | **A1.1:** after `GetBirthYears` throws (missing cache key), a subsequent cast edit still syncs to `CastInfo`. **A1.2:** the rethrown exception's stack trace contains `BirthYearGetter.GetBirthYear`. **A1.3:** invoking the `CellContentClick` handlers of `CacheForm`, `EpisodesForm` and `CastCrewEdit2ParseBaseForm` (all constructible headless) via reflection with `RowIndex = -1` / `ColumnIndex = -1` does not throw. |

### 0.4 Exit criteria

- All non-ignored Part 0 tests are green against the unmodified logic (only the 0.2 seams applied).
- Approved snapshots are committed.
- Each ignored test references the fix that will enable it (A1.1, A1.2, A1.3).
- The `DataGridView` category runs in seconds and needs no network.

---

## Part A – Quick fixes (low risk, no behavior change intended)

### A1. Robustness fixes

| # | Problem | Location | Fix |
|---|---------|----------|-----|
| A1.1 | Static `_dataFillMode` is set to `true` and reset without `try/finally`. A `WebException` during birth-year/headshot retrieval leaves it stuck at `true`, so cast edits are no longer synced to `CastInfo` and are lost on the next Move/Remove (grid is rebuilt from the model). | `Helper\DataGridViewHelper.cs` lines 39/70 (`GetBirthYears`), 187/214 (`GetHeadshots`), 1228/1320 (`FillCastRows`) | Wrap bodies in `try/finally`. Save and restore the previous value (`var previous = _dataFillMode; _dataFillMode = true; try { … } finally { _dataFillMode = previous; }`) so nested calls do not reset the flag prematurely. |
| A1.2 | `throw ex;` discards the original stack trace of the inner exception. | `Helper\DataGridViewHelper.cs` lines 59 and 205 | Replace with `ExceptionDispatchInfo.Capture(aggrEx.InnerExceptions.First()).Throw();` followed by `throw;` (the second throw is unreachable and only satisfies the compiler). Callers catch `WebException`, so the exception type is unchanged. |
| A1.3 | `CellContentClick` handlers index `grid.Rows[e.RowIndex]` without guarding header clicks (`RowIndex == -1`) or row-header clicks (`ColumnIndex == -1`). | `Forms\CastCrewEdit2ParseBaseForm.cs` line 192, `Forms\CacheForm.cs` line 110, `Forms\EpisodesForm.cs` line 189 | Add `if (e.RowIndex < 0 \|\| e.ColumnIndex < 0) { return; }` at the top of each handler (same guard the secondary tools already use). |

### A2. Replace hard-coded column indices with column names

All main-app grids already define column `Name`s (`ColumnNames.*` in `CastCrewEdit2Library\ColumNames.cs`).

| Location | Current | New |
|----------|---------|-----|
| `Forms\CastCrewEdit2ParseBaseForm.cs` line 196 | `e.ColumnIndex == 8` | `grid.Columns[e.ColumnIndex].Name == ColumnNames.Link` (works for cast and crew; both use `ColumnNames.Link`) |
| `Forms\CacheForm.cs` line 112 | `e.ColumnIndex == 5` | `DataGridView.Columns[e.ColumnIndex].Name == "Link"` (introduce a private const for the local column names, which differ from `ColumnNames`) |
| `Forms\EpisodesForm.cs` line 191 | `e.ColumnIndex == 3` | `DataGridView.Columns[e.ColumnIndex].Name == ColumnNames.Link` (column is already named `"Link"`) |
| `Helper\DataGridViewHelper.cs` `OnCastDataGridViewCellValueChanged` lines 1408–1428 | `e.ColumnIndex == 1/2/4/5/6/7` | `switch (grid.Columns[e.ColumnIndex].Name)` on `MiddleName`, `LastName`, `Role`, `Voice`, `Uncredited`, `CreditedAs` |
| `Helper\DataGridViewHelper.cs` `OnCrewDataGridViewCellValueChanged` line 1439 | `e.ColumnIndex == 4` | `grid.Columns[e.ColumnIndex].Name == ColumnNames.CreditType` |

The mapping was checked against `CreateCastColumns` / `CreateCrewColumns`, so it matches today's column order exactly.

Optional (secondary tools, same pattern): `CheckForDuplicatesInCastCrewEdit2Cache\MainForm.cs` (indices 5/6),
`CompareProfilerXMLAndCastCrewEdit2Cache\MainForm.cs` (`Cells[4]`), `EditIMDbToDVDProfilerCrewRoleTransformation\MainForm.cs` (indices 0/1).

### A3. Verification
1. Build the solution.
2. Remove `[Ignore]` from the T8 test belonging to each fix (A1.1, A1.2, A1.3) in the same commit as the fix; it must turn green.
3. Run the `DataGridView` test category – all T1–T7 tests stay green (T1 and T4 guard the index → name refactoring of A2).
4. Run the full `UnitTests` project (MSTest; the parser tests need network access).
5. Manual smoke test: parse a movie → edit Role/Voice/Uncredited/Credited As → Move Up/Down/Remove a cast row → edits survive; change Credit Type on a crew row → subtype list refreshes; click Link cells in all grids and header cells (no exception); simulate network failure during *Get Birth Years* → edits still survive a subsequent Move/Remove.

---

## Part B – Decouple DataGridView from the logic side

### B0. Current state (why this is needed)

- `DataGridViewHelper` (~1,500 lines) mixes UI (columns, styling, custom button cells, event handlers) with business logic (birth-year/headshot retrieval, fake birth years, duplicate detection, XML export, clipboard, message boxes).
- **Dual source of truth:** values live in grid cells *and* in `row.Tag` (`CastInfo`/`CrewInfo`). Export reads cells; Move/Remove rebuilds from the model. Crew edits are never synced back to `CrewInfo`.
- Logic operates on `DataGridViewRow`: `BirthYearGetter.GetBirthYear(..., DataGridViewRow row)`, `GetGroupedBirthYears(DataGridView)`, `CheckForPossibleDuplicates(..., DataGridViewRow row, ...)`.
- The shared library depends on WinForms grid types: `PersonInfo(DataGridViewRow, string)`, `PersonInfoWithoutBirthYear(DataGridViewRow, string)`, `CreditTypesDataGridViewHelper.FillCreditSubtypes(string, DataGridViewComboBoxCell.ObjectCollection)`.
- Parsers and models reference UI-named types for plain constants: `CreditTypesDataGridViewHelper.CreditTypes/CreditSubtypes` (in `CrewLineProcessor`, `SountrackLineProcessor`, `SoundtrackParser`) and `DataGridViewTexts.Cast/Crew` (in `CastInfo`, `CrewInfo`, `Program`).
- Long-running work blocks the UI thread (`Task.WaitAll` + `BeginInvoke`/`EndInvoke` marshalling).

### B1. Target architecture

```
Logic (no System.Windows.Forms.DataGridView* references)
 ├─ Model:      CastInfo / CrewInfo / PersonInfo      ← single source of truth
 ├─ Constants:  CreditTypes, CreditSubtypes, PersonTypes
 ├─ Services:   BirthYearService, HeadshotService, DuplicateChecker
 └─ Export:     CastCrewExportBuilder  (List<CastInfo>/List<CrewInfo> → CastInformation/CrewInformation → XML)

UI (WinForms)
 ├─ CastGridAdapter / CrewGridAdapter   (columns, fill, styling, cell edit → model, refresh model → cell)
 ├─ DataGridViewDisableButtonColumn/Cell
 └─ Forms: call services/export, then copy to clipboard, show message boxes, update grid via adapter
```

Rule: only `Forms\*` and `Forms\Grid\*` may reference `DataGridView*` types.

### B2. Phases

Each phase is shippable on its own and must keep the exported XML byte-identical.

#### Phase 0 – Prerequisites
- Part 0 complete (characterization tests and approved snapshots committed).
- Part A complete (known-bug tests enabled and green).
- Rule for every following phase: new logic classes get their own grid-free unit tests; the Part 0 snapshot tests must
  stay byte-identical. When an existing test is moved from grid-based to model-based input, keep the old test until the
  new one is green against the same snapshot.

#### Phase 1 – Make the model the single source of truth ✅
- Extend `OnCrewDataGridViewCellValueChanged` to sync **all** editable crew columns (`CreditType`, `CreditSubtype`, `CustomRole`, `CreditedAs`, divider `MiddleName`/`LastName`) into `CrewInfo`, mirroring the cast handler.
- Ensure every programmatic cell write in logic code also updates the model (birth year, fake birth year, background color state). Most already do; audit `BirthYearGetter` and `AdaptDuplicateBirthYearRow`.
- Replace the static `_dataFillMode` with a per-grid suppression (detach the `CellValueChanged` handler or keep a flag in the grid adapter) so concurrent forms (`MainForm` + `EpisodeForm`) cannot interfere.
- Tests: update the T4 crew test (crew edits are now synced – intentional change); add a test that two grids filled/edited
  in sequence do not affect each other's sync; the `_dataFillMode` reflection reset in `GridTestBase` is removed together
  with the static field.

#### Phase 2 – Extract export logic ✅
- New `Helper\Export\CastCrewExportBuilder` with:
  - `CastInformation BuildCast(IReadOnlyList<CastInfo> rows, string fallbackTitle, …)`
  - `CrewInformation BuildCrew(IReadOnlyList<CrewInfo> rows, string fallbackTitle, …)`
  - Extended variants via factory delegates taking `CastInfo`/`CrewInfo` instead of `DataGridViewRow`.
- Port `CreateCastMember`/`CreateCrewMember` from cell reads to model reads.
- Move `Clipboard.SetDataObject` and `MessageBox.Show` out to the form layer; the builder returns the object/XML. `Program.AdapterEventHandler.RaiseCastCompleted/RaiseCrewCompleted` stays with the caller.
- `DataGridViewHelper.CopyCastToClipboard(DataGridView, …)` becomes a thin UI wrapper: collect `row.Tag` list → builder → clipboard. Golden tests must pass unchanged.

#### Phase 3 – Extract duplicate detection ✅
- New `Helper\Services\DuplicateChecker` taking `PersonInfo` (from the model) instead of `DataGridViewRow`.
- Replace `new PersonInfo(row, type)` / `new PersonInfoWithoutBirthYear(row, type)` with model-based constructors (e.g. `new PersonInfo(castInfo)` / `new PersonInfoWithoutBirthYear(person)`).
- Remove the `DataGridViewRow` constructors from `CastCrewEdit2Library\PersonInfo.cs` (verify no other tool uses them – currently only `DataGridViewHelper`).
- Keep the static confirmed-duplicates dictionaries inside the service (instance held by `Program` or the form).

#### Phase 4 – Extract birth-year and headshot services ✅
- `BirthYearService.GetBirthYearsAsync(IReadOnlyList<PersonInfo> persons, Dictionary<string, PersonInfo> cache, DefaultValues, Log, bool isCast, Action<MessageEntry> addMessage, IProgress<PersonInfo> personUpdated, CancellationToken)`:
  - Groups by `PersonLink` on the model (replaces `GetGroupedBirthYears(DataGridView)`).
  - Applies results to the model and propagates to duplicate entries (replaces `AdaptDuplicateBirthYearRows`).
  - Reports each updated person through `IProgress<T>`; the grid adapter maps person → row and refreshes the birth-year cell and its style. `IProgress<T>` created on the UI thread marshals automatically, so `BeginInvoke`/`EndInvoke`/`InvokeRequired` disappear from logic code.
- `HeadshotService.GetHeadshotsAsync(...)` analogous (replaces `GetHeadshots(DataGridView, …)`).
- Move `CreateFakeBirthYearAsString` / `CreateFakeBirthYearAsInt` / `CreatePersonLinkHtml` to a non-UI helper (`HeadshotGetter` currently calls them via `DataGridViewHelper`).
- Forms `await` the services instead of blocking on `Task.WaitAll`; disable the relevant buttons while running. Keep the `Program.UseBrowserWindow` sequential path as a service option. Note: `MessageEntry` queue and `Log` must be safe for calls from worker threads – verify and add locking if needed.

#### Phase 5 – Clean up shared constants and the library ✅
- Split `CreditTypesDataGridViewHelper` into:
  - `CreditTypes` / `CreditSubtypes` constant classes (no WinForms reference).
  - `CreditSubtypeCatalog.GetSubtypes(string creditType) : IReadOnlyList<string>` (pure logic).
  - A tiny UI extension in each consuming app: `items.Clear(); items.AddRange(CreditSubtypeCatalog.GetSubtypes(type).ToArray())`.
  - Keep `CreditTypesDataGridViewHelper` temporarily as an `[Obsolete]` facade forwarding to the new types, so `EditIMDbToDVDProfilerCrewRoleTransformation` keeps compiling; migrate it, then delete the facade.
- Update `CrewLineProcessor`, `SountrackLineProcessor`, `SoundtrackParser` to use the new constants.
- Introduce `PersonTypes.Cast` / `PersonTypes.Crew` constants for `CastInfo`, `CrewInfo` and `Program.CreateCache` instead of `DataGridViewTexts.Cast/Crew`. **Caution:** these values are persisted in the person cache files; the constants must equal the current resource values exactly (check all localized `.resx` variants – if they differ per culture, decide on a migration strategy before changing).
- Move `ColumnNames` out of `CastCrewEdit2Library` into the UI layer once `PersonInfo` no longer needs it.

#### Phase 6 – Split the UI helper ✅
- Split the remaining `DataGridViewHelper` into `Forms\Grid\CastGridAdapter`, `Forms\Grid\CrewGridAdapter` and `Forms\Grid\DataGridViewDisableButtonColumn.cs`.
- Adapters own: column creation, row fill (`AddRange`), row styling by row kind (title/divider/group divider/additional/normal), read-only rules, enabled state of Move/Remove buttons, cell edit → model sync, model → cell refresh for a single person.
- Optional: change Move/Remove to swap/remove single rows instead of `Rows.Clear()` + full refill.
- Optional follow-up: replace manual filling with `BindingList<CastInfo>` + `BindingSource` and do styling in `CellFormatting`; evaluate after Phase 6 since `CastInfo` property types (e.g. `Voice` as string) may need adapter properties.

#### Phase 7 – Secondary tools (optional) ✅
- `CacheForm`, `EditKnownNamesConfigFileForm`, `CheckForDuplicatesInCastCrewEdit2Cache`: build rows in a list and use `Rows.AddRange` (or `VirtualMode` for very large caches) instead of per-row `Rows.Add`.

### B3. Verification per phase
- `run_build` for the solution (all projects target `net472`).
- `DataGridView` test category from Part 0 (byte-identical snapshots), plus the new grid-free tests of the phase.
- Full `UnitTests` project.
- Manual smoke-test checklist from A3, plus: TV show episode flow (`EpisodesForm` → `EpisodeForm`), extended cast/crew export, headshot retrieval, cache viewer, and the `EditIMDbToDVDProfilerCrewRoleTransformation` tool after Phase 5.
- Search check after Phase 5: `DataGridView` must not appear outside `Forms\` in the main app, and not at all in `CastCrewEdit2Library`.

### B4. Risks
| Risk | Mitigation |
|------|------------|
| Subtle export differences after switching from cell values to model values | Part 0 snapshot tests (T5) incl. the edit → rebuild round trip; Phase 1 sync audit before Phase 2 |
| Tests leak static state (`_dataFillMode`, `Program` caches, confirmed-duplicates, forced fake birth years) | `GridTestBase` resets all of it per test (Part 0.1) |
| Persisted cache `Type` strings change | Constants must match current resource values exactly; verify with existing cache files |
| Threading changes (async services) introduce races on `Log`/message queue/caches | Keep per-`PersonLink` grouping; add locking where shared; keep the sequential `UseBrowserWindow` path |
| Public API break in `CastCrewEdit2Library` used by other tools | `[Obsolete]` facades during migration; remove after all tools are migrated |

---

## Part C – Crew role editor grid fixes and remaining UI ↔ logic coupling

Same rules as Parts 0–B: write or extend tests first, keep all `DataGridView` tests and snapshots green, one commit per step.

### C0. Findings in `EditIMDbToDVDProfilerCrewRoleTransformation\MainForm.cs` (verified by driving the real form)

| # | Finding | Effect |
|---|---------|--------|
| F1 | `SelectionChanged` reads `CreditTypes[row.Index]` before the new row has a model entry (`DefaultValuesNeeded`/`CellValueChanged` add it later). | `ArgumentOutOfRangeException` when the new row is selected first, e.g. with an empty data file. New credit types can't be added in that case. |
| F2 | The model is mapped to the grid by row index, but the IMDb column can be sorted (`SortMode = Automatic`). | After sorting, selecting a row shows the subtypes of another credit type, and edits are written to the wrong entry. |
| F3 | Entering the new row with the keyboard and leaving it without typing adds an empty model entry (`DefaultValuesNeeded` → `CellValueChanged` on the placeholder row). | Phantom entry without a grid row. Save drops it (no subtypes), but it shifts the index mapping until then. |
| F4 | A changed category dropdown is only committed when the cell is left. | The role dropdown in the subtype grid still lists the roles of the old category until the user leaves the cell. Leaving the row commits before `SelectionChanged`, so the right model entry is updated. |
| F5 | `WriteCreditSubtypeData` reads the subtype cells without committing a pending edit. | A subtype change that is still in edit mode is lost when the selection changes from code; a mouse click on the other grid commits first (focus change), so this is hardening. |
| F6 | `OnMainFormFormClosing` uses `RowsRemoved +=` instead of `-=`; the designer-wired credit type `RowsRemoved` handler is never removed; `RowsRemoved` ignores `e.RowCount`. | Handler leak / double subscription; multi-row removal would desync (grid has `MultiSelect = false`, so not reachable today). |
| F7 | `WriteCreditSubtypeData` calls `.Value.ToString()` on the role combo without a null check. | `NullReferenceException` if the role cell is empty. |

Verified as **working**: deleting a middle or the last row (model `RemoveAt`, subtype grid reloads), adding subtypes through the
subtype new row, deleting subtypes with Del, changing a role dropdown and leaving it, changing the category and leaving the row.

### C1. Crew role editor: model in `row.Tag` (fixes F1–F7) ✅
- Tests first: `UnitTests\CrewRoleEditor\CrewRoleEditorFormTests.cs` drives the real form (project reference to the tool,
  `InternalsVisibleTo`). Characterization tests for the working flows above; regression tests for F1–F5 (ignored until the fix).
- Each credit type row keeps its `CreditType` in `row.Tag`; the subtype grid writes back to the shown `CreditType` instead of `PreviousRow`.
- The new-row placeholder never gets a model; it's created when the row is committed. `SelectionChanged` clears the subtype grid for rows without a model.
- Deletion uses `UserDeletingRow` (row instance instead of index). Save order stays insertion order.
- Category combo commits on `CurrentCellDirtyStateChanged`; `WriteCreditSubtypeData` ends a pending subtype edit first and treats an empty role as `Custom`.
- All handlers are wired in code and unsubscribed in `FormClosing`.

C1 results (203 `DataGridView` tests green, the 7 F1–F5 regression tests are no longer ignored):
- `PreviousRow`, `NewCreditTypeRow` and `CellChangeOnNewCreditTypeRow` are gone. `ShownCreditType` is the `CreditType` whose
  subtypes are in the subtype grid; `WriteCreditSubtypeData` writes back to it (new row skipped, empty cells → `""`/`Custom`).
- Load builds each row detached (cells + `Tag`) before `Rows.Add`, because adding the first row already raises `SelectionChanged`.
- A new credit type is created on the first committed cell change of a non-new row (`CreateCreditType`); the placeholder row never
  creates a model, so F3 can't happen. Rows without a model clear the subtype grid; subtype edits are cancelled while no credit
  type is shown, after an `EndEdit` on the credit type grid commits a name that is still being typed.
- A category change on a credit type that isn't shown resets its roles to `Custom` in the model (same result as before).
- The designer-wired credit type `RowsRemoved` handler was replaced by `UserDeletingRow` (removes the `Tag` model by reference).
- `PickCombo` in the tests now accepts an already committed value, because the category combo commits immediately.
- Re-ran the reflection harness against the Debug build: empty data, sort + select, Down/Up over the new row, delete,
  and the category combo scenarios all keep model and grid in sync.

### C2. TV show season/episode parsing out of `MainForm` (coupling items 8, 9) ✅
- Tests first: parser tests on the existing fixtures (`tt13875494.episodes*.html.txt` new style, `tt0758745.episodes_season=1.html.txt` old style).
- New `Helper\Parser\TVShowParser`: `ParseSeasons(webSite)` (title + season numbers, new style with old-style fallback) and
  `ParseEpisodes(webSite, season)` (new style with old-style fallback). `MainForm` only fills the seasons grid and reads the selection.

C2 results (214 tests green: 203 `DataGridView`, 8 new `TVShowParserTests`, 3 `TVShowTests`):
- All three fixtures turned out to be new style; the old-style paths are covered by small inline HTML samples.
- Expected values were recorded by running the old `MainForm` methods (reflection on the built exe) before the move, so the
  tests pin the old output, including quirks that were **not** changed: "… - Episode list - IMDb" becomes "… - Episode";
  old style keeps duplicate seasons and skips `<option value=…>` with a single space; new-style episodes take the season from
  the page, old-style episodes the requested season.
- The regexes, the `EpisodeParts` flags and the four scan methods moved unchanged (the new-style season `HashSet` became an
  ordered `List` with the same first-seen order). `MainForm.ScanForSeasons` sets `_tvShowTitle` and fills the grid.

### C3. `MessageEntry` without WinForms types (coupling item 4) ✅
- `MessageEntry` gets a `MessageSeverity` (Information/Warning/Error) instead of `MessageBoxButtons`/`MessageBoxIcon`.
  The form maps severity to `MessageBoxIcon` when it shows the queue. Services, `PersonInfoHelper` and the tests no longer need `System.Windows.Forms`.

C3 results (217 tests green, 6 new `MessageEntryTests`):
- All six producers used `OK` + `Warning`; they now pass `MessageSeverity.Warning`. Buttons are always `OK`, so the field was dropped.
- `Forms\MessageEntryExtensions` (`severity.ToMessageBoxIcon()`, `entry.Show(owner)`) is the only place that turns an entry into
  a message box; `ProcessMessageQueue` uses it. Equality/hash (used to collapse duplicates in the queue) now use message, header and severity.
- `PersonInfoHelper`, `BirthYearService` and `DuplicateChecker` no longer reference `System.Windows.Forms`.

### C4. Parsers and sender without `MessageBox` (coupling items 2, 3) ✅
- `IMDbParser.Initialize`/`InitIMDbToDVDProfilerCrewRoleTransformation`/`InitList` and `NameParser` report problems through an
  `Action<MessageEntry>` instead of taking an `IWin32Window`; `Program`/`CastCrewEdit2BaseForm` show them.
- `CastCrewCopyPasteSender.Send` reports the failure through a callback; the forms show it.
- Tests: missing list file and unreadable transformation file report the same text/severity as before.

C4 results (228 tests green, 8 new `ParserMessageTests`):
- `IMDbParser`, `NameParser` and `CastCrewCopyPasteSender` no longer reference `System.Windows.Forms`. Callers pass `entry => entry.Show(owner)`.
- Severities match the old icons: unreadable transformation file → `Error`/`ErrorHeader`, missing files → `Warning`/`WarningHeader`.
- New seam `IMDbParser.ReadTransformationData(fileName, report)` (the init method still reads from `Data\`), so it can be tested with temp files.
- New `CastCrewCopyPasteSender.CreateFailureMessage(Exception)`: an innermost `SocketException` with `ConnectionRefused` → "unreachable" text,
  anything else → innermost message. The forms still show it without an owner window (`entry.Show(null)`), as before.

### C5. Browser fallback and log viewer (coupling items 1, 5) ✅
- `WebSiteReader` gets a `BrowserFallback` hook (`Func<string, string>`), set by `Program` to the `BrowserForm` implementation; the reader no longer references forms.
- `Log.Show(WebBrowser)` becomes `Log.WriteToFile()` (returns the path); forms navigate their browser.

C5 results (234 tests green, 6 new `BrowserFallbackAndLogTests`; the 5 live `DownloadTests` incl. the 4 browser ones pass through the hook):
- The window loop moved unchanged to `BrowserForm.ReadHtml(url)`; `Program.Main` sets `WebSiteReader.BrowserFallback = BrowserForm.ReadHtml`
  right after `IMDbParser.Initialize` (the test assembly runs `Program.Main` too). `WebSiteReader` keeps the catch-all: a throwing
  or empty fallback falls back to the plain web response, as before. `WebSiteReader` and `Log` no longer reference `System.Windows.Forms`.
- `Forms\LogExtensions.Show(log, webBrowser)` navigates to `log.WriteToFile()`, so the 14 `_log.Show(...)` call sites are unchanged.

### C6. Headshot files and data folder move (coupling items 10, 11) ✅
- File work from `CastCrewEdit2ParseBaseForm.GetHeadshots` (create/clean image folders, copy to the credit photos folder) moves to a service; the form keeps the dialogs and the retry.
- Data folder move from `SettingsForm` moves to a service with tests on a temp folder.

C6 results (242 tests green, 8 new `FileServiceTests` on temp folders):
- `Helper\Services\HeadshotFileService`: `PrepareImageFolders(rootPath, clean)` (the form passes `FirstRunGetHeadShots || !StoreHeadshotsPerSession`,
  same as the two old branches) and `CopyToCreditPhotosFolder(rootPath, folder, overwrite)`, which returns `false` for a missing folder so the form shows its message.
  Only top-level files are removed, as before. The 503 retry, progress and dialogs stay in the form.
- `Helper\Services\DataFolderMover`: `CopyToNewRoot(source, target)` (inside the form's try/catch, as before) and `DeleteOldRoot(source)` (after it, as before).
  Moved verbatim, including the existing quirks: subfolders of `Data` are not created in the target, and only the three known `Images` subfolders are.
- `CastCrewEdit2ParseBaseForm` and `SettingsForm` no longer use `System.IO`.

### C7. Settings passed into the services (coupling item 7) ✅
- Services and helpers take their settings as parameters instead of reading `Program.DefaultValues` / `Program.UseBrowserWindow`.
  The forms pass `Program.DefaultValues` (or their clone of it), so the values are the same as before.

C7 results (249 tests green, 7 new `ServiceSettingsTests`; each passes values that differ from the global settings):
- `BirthYearService` uses the `DefaultValues` it already received for `UseBrowserWindowForDownload`, `RetrieveBirthYearWhenLocalCacheEmpty`
  and `UseFakeBirthYears` (birth year changed warning).
- `HeadshotService.GetHeadshots(rows, defaultValues, …)` (and `PersonGridAdapter.GetHeadshots`) take `DefaultValues` like `GetBirthYears`;
  the test overload takes `useBrowserWindow`. `HeadshotGetter.Get` gets `overwriteExistingImages`.
- `DuplicateChecker.Check` gets `disableDuplicatesMessageBox` (threaded through `CastCrewExportBuilder` and the grid adapters' copy methods)
  and uses its `useFakeBirthYears` parameter for the name lists. All callers passed `Program.DefaultValues.UseFakeBirthYears` there before.
- `CastParser`, `CrewParser` and `SoundtrackParser` use the `defaultValues` they already received for the browser window mode.
  Kept as is: `SoundtrackParser` runs tasks when the browser window *is* used (the opposite of cast/crew).
- Remaining global reads: `WebSiteReader` (`UseBrowserWindow`, the global download mode, no settings object in scope)
  and `NameParser` (`ParseFirstNameInitialsIntoFirstAndMiddleName`, a leaf called from many parsers).

### C8. Library window settings and `ColorProgressBar` (coupling item 6) ✅
- Library `Settings` (`FormWindowState`, `Rectangle`) and `ColorProgressBar`: replace the WinForms types with library types that
  serialize to the same XML, and move the control into the app.

C8 results (257 tests green, 8 new `WindowSettingsTests`):
- `SizableForm.WindowState` is a library enum `SavedWindowState` (same names and values as `FormWindowState`), and `RestoreBounds` is a
  `[Serializable] struct WindowBounds { X, Y, Width, Height }`. The settings XML stays compatible in both directions:
  old files (with `Rectangle`'s extra `Location`/`Size` elements, which are ignored) load into the new types, and files written now load in older versions.
- `Forms\WindowSettingsExtensions` converts in the app (`ToSavedWindowState`, `ToFormWindowState`, `ToWindowBounds`); the five sizable forms use it.
  The crew role editor (C# 7.3, only reads the settings) casts. The existing quirk in `EditKnownNamesConfigFileForm` (reads `EditConfigFilesForm.WindowState`) is kept.
- `ColorProgressBar` (and its empty `.resx`) moved to the app's `Forms` folder with the same namespace, so the designers are unchanged;
  the designer-only type names in the three form `.resx` files point to the `CastCrewEdit2` assembly.
- `CastCrewEdit2Library` no longer sets `UseWindowsForms` and has no `System.Windows.Forms`/`System.Drawing` usage. All tools still build.

### C9. Evaluated, not changed
- Logic in the secondary tool forms (item 12): only the crew role editor had defects (C1); the others are small viewers.