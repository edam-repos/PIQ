# Wave Handoff Record · `WAVE-3.22` — The Diagnostics Group and the Route Row

**Session**: `Stage-3-Wave-3.22` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

The lead read the Workflow trace and asked for two things: *"when tracing a request like archiving a group should be
created for this particular group of tasks instead of just listing a bunch of calls"*, and *"within each API call … the
HTTP request URL/URI is much longer than other text in the line and for readability purposes it should be in a line
below"*. This wave changes the panel's presentation, not what it records: a user action opens an **activity**, its calls
are rendered as one block under a header naming the action, and each API entry's route moves to its own monospaced row.
No route, schema, storage key or package changed.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0197` | Diagnostics groups the calls of one action, and each API entry names its route on its own line | `DONE` |

## What changed

- **`src/PIQ.Client.Shared/PiqDiagnostics.cs`** — `PiqDiagnosticActivity` (label, start, completion, call count, issue
  count, `Duration`, `Failed`), the `PiqActivityScope` handle, `BeginActivity`, `CompleteActivity`, `FindActivity`,
  `CurrentActivity` and `Activities` (bounded at `ActivityCapacity = 50`). `PiqDiagnosticEntry` gains `Route` and
  `ActivityId`; `Report`/`Trace`/`TraceVerbose` take the route; an entry recorded while a scope is open is stamped with it
  and counted into the action; `Clear` forgets the activities too.
- **`src/PIQ.Client.Shared/PiqApiClient.cs`** — the one boundary passes `route: Route(request)` and its message now reads
  `POST answered 200 in 41 ms` without the path. The route is still `AbsolutePath` only, so `DEC-145` point 4 stands;
  `DEC-145` point 3 is amended for presentation.
- **`src/PIQ.Client.Wasm/Components/PiqDiagnosticsEntryView.razor`** (new) — one entry, one markup: time, severity, source
  and message on the first line, then `.piq-diagnostics-route` on its own row when the entry names one, then the collapsed
  detail.
- **`src/PIQ.Client.Wasm/Components/PiqDiagnosticsPanel.razor`** — `Blocks()` groups consecutive entries by activity
  (newest first, ungrouped runs kept as they were); a group renders a header with the label, the call count, the elapsed
  time and `no issues` / `N issues`, plus a caution border when anything failed; `GroupMeta` formats the header; the copy
  action names the action in parentheses and puts the route on its own line. `EntryClass` moved into the entry view.
- **`src/PIQ.Client.Wasm/Pages/Opportunities.razor`** — one scope per action: `Archive <symbol>` / `Restore <symbol>`
  around the call and the reload, `Track <symbol>` around onboarding. Disposed by `using`, so a refusal still closes it.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — the group block (header, indented entries) and `.piq-diagnostics-route`
  as `grid-column: 1 / -1` with a monospace face and `word-break`, so a route can never widen the message column.
- **`tests/PIQ.UnitTests/Client/PiqDiagnosticActivityTests.cs`** (new) — **6 facts**: stamping and its end, the closing
  counts/duration/outcome, nesting, double dispose, the quiet default inside a scope, and `Clear`.
- **`tests/PIQ.UnitTests/Client/PiqDiagnosticsGroupContractTests.cs`** (new) — **5 facts**: the two call sites open one
  scope each, the panel renders a group through one entry view, the route is its own row and never in the message, the API
  boundary passes it separately and path-only, and the two bounds.
- **`tests/PIQ.UnitTests/Client/PiqApiClientTests.cs`** — the three trace facts now assert `entry.Route` and that the
  message does not repeat it.
- **`tools/Invoke-ClientRenderCheck.ps1`** — the archive route runs with Workflow tracing, archives, opens the panel and
  asserts the **Archive SMOKE-ZZ** group, its call count, the `/archive` route inside it, that no message line contains
  `/api/`, and that the route is `below|1|-1`; its restore step then requires a **Restore SMOKE-ZZ** group. The fixture is
  now found **with archived rows and repaired before it is used**, so an interrupted run cannot fall back to another row
  and fail the chart routes for an unrelated reason.
- **`compose.hosted.yaml`**, **`tools/Build-PiqImage.ps1`** — image `piq/webapi:3.3.21`.
- **Documentation** — `DEC-147` accepted, the `WAVE-3.22` backlog section with its master-table row, this record, the
  validation section, and the purge seed renumbered to `WAVE-3.23`/`DEC-149` because this wave took the number.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **741 passed / 0 failed** (730 + 11) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **13 routes / 86 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm -Theme dark` | **13 routes / 86 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **11 routes / 69 assertions**, exit 0 — archive routes skipped by name for the analyst |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.21`, `sha256:2767a8f0…`, **158 120 274 B**, **350 files** |

**Render evidence, in the recorded output:** the group header reads **Archive SMOKE-ZZ** with its call count; the group's
routes include the `/archive` POST; `route-separate` proves no message line contains `/api/`; `below|1|-1` proves the route
element is on the row below the message and spans the entry's grid. The restore step then finds **Restore SMOKE-ZZ** as
the newest group.

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.22`.

## Residual

- **Grouping is presentation.** Levels, the issue counters, the 200-entry bound and its eviction order are unchanged; a
  group is not a new unit of retention.
- **Only the actions that drive calls open a scope** (archive/restore, onboarding). Page loads, navigation and session
  lines stay single lines by decision (`DEC-147` point 3); another action that deserves a group adds one call site.
- **A group's counts are what was recorded**, not what the sink still holds, and the activity list is bounded at 50.
- **A reload forgets every group**, as it forgets every entry: the sink is page-scoped (`DEC-129`).
- **The route is still a path**, never a query value; the change moved it, it did not widen what is traced.
- **The render check repairs the fixture before it uses it** — a stranded archived `SMOKE-ZZ` is restored through the API
  first, so the chart routes bind the fixture the charts need.

## Next

`WI-0196` (purge) remains `PROPOSED` — destructive, administrator-only, two waves, and it needs its own `DEC-149`
(seed: `docs/handoff/Wave-3-32-Kickoff.md`); `WI-0112` (the thesis write path) is the non-destructive alternative.
