# WAVE-1.22 Kickoff · Chart Completion — the recorded moving-average line

**Session**: `Session: Stage-1-Wave-1.22` — one wave, one session (`AGENTS.md` §7).
**Wave**: `WAVE-1.22` · **Items**: `WI-0102` · **Entry item**: `WI-0102` (`PROPOSED` → set `READY` when you open).
**Predecessor**: `docs/handoff/Wave-1-21.md` (`WAVE-1.21` closed 2026-11-26: `WI-0100`, `WI-0105` and `WI-0098` `DONE`,
four decisions recorded, one discovery logged).
**Why this wave is next**: `DEC-073` — the line `WI-0037`'s title promised and `DEC-070` refused to compute in the browser
is the one number an analyst has asked for twice. Mermaid (`WAVE-1.19`) and the workbenches (`WAVE-1.20`) follow it.
**Baseline handed over (2026-11-26, verified)**: Release **0 warnings / 0 errors** · unit **437 passed / 0 failed** ·
integration **119 passed / 0 failed** · seam **7 checks passed** · SQL Server **47 tables / 7 migrations** (this wave is
expected to add none) · client publish **225 files / 37 369 717 B (35.64 MB)** · secret scan **0 hits** over 225 files ·
SDK **11.0.100**, pinned by `global.json`.

**Read this first, then declare the session and set `WI-0102` `READY`.** This brief is the whole seed; do not rely on the
predecessor session's memory.

## 1. Open the session like this

1. `AGENTS.md` §2, §4, §6, §7, §9.
2. `docs/backlog/backlog-index.md` § *Wave 1.22* and `WI-0102`, then § *Wave 1.21* (what just closed) and § *Wave 1.19*
   (what follows).
3. `docs/handoff/Wave-1-21.md`, `docs/validation/validation-index.md` § `WAVE-1.21`, and the decisions this item depends
   on: `DEC-035`, `DEC-070`, `DEC-074`, `DEC-075`, `DEC-076`, `DEC-077`.
4. The code the item touches: `src/PIQ.Domain/Analytics/RecordedBarSeries.cs`,
   `src/PIQ.Application/Analytics/OpportunityBarService.cs` and `OpportunityBarSeriesModels.cs`,
   `src/PIQ.WebAPI/Endpoints/BarSeriesEndpoints.cs`, `src/PIQ.Infrastructure/Persistence/Repositories/OpportunityBarRepository.cs`,
   `src/PIQ.Client.Shared/` (the bar contracts and `PiqCandleSeries`), `src/PIQ.Client.Wasm/Components/PiqPriceChart.razor`,
   and `src/PIQ.Client.Wasm/wwwroot/js/piq-price-chart.js`.

Declare the session in your first answer: `Session: Stage-1-Wave-1.22` · wave range `WAVE-1.22` · item range `WI-0102` ·
next item `WI-0102`.

## 2. Scope

`WI-0102` is a **platform analytic**, not a chart task: the platform computes the moving average over recorded bars,
records what it read, serves it, and `PiqPriceChart` draws it as a labelled line beside the candles. The chart may not
average anything (`DEC-035`, `DEC-070`); what it may do is draw a series the API returned.

| Where | What "done" means |
| :--- | :--- |
| Domain | A pure function computes the moving average over `TradeBar` rows for a named window, so `PIQ.UnitTests` can pin the arithmetic and its gaps without a database or a browser |
| Application | The service reads enough history to fill the window (see trap 1) and projects each point with the evidence it was computed from — the platform's own rule (`DEC-026`, `DEC-036`) |
| Web API | The series travels on an existing read: either `GET …/bars` grows a moving-average section, or a sibling route serves it. No new capability is needed (`Opportunity.Read`) |
| Client | `PiqPriceChart` draws the line with its window in the label, keeps the recorded candles, and **replaces** the current "no moving average is drawn" paragraph with what is now true |
| Tests | Unit facts for the arithmetic (window edges, an uncomputable point, an insufficient history), a contract test for whatever the route serves, and an updated interop contract if the JS surface grows a fifth export |

**Right-sizing note.** `WI-0102` is one item and one analytic. If the day-one decision picks **persistence** (a stored
per-session table), the wave acquires a migration, a schema change and the **Significant** change tier — which needs a
human `GO` before it is built (`AGENTS.md` §4, §5). Prefer the recomputed-on-read option unless there is a recorded reason
not to; say which you picked before writing code.

## 3. Day-one decisions, before the first edit

1. **Persisted or recomputed.** A moving average is deterministic over the recorded closes, so recomputing it on read
   yields the same number without a table. Persisting it needs a migration, a write path and a fingerprint story. Decide in
   writing, with a decision id; the schema-tier consequence above is part of the decision, not an afterthought.
2. **The window.** Which window(s), and are they configurable or fixed? A named window (`MA-50`) travelling in the response
   is what makes the label honest; an unnamed "average" is the thing `DEC-070` refused.
3. **What an uncomputable point reports.** The first `window - 1` points of any series have no window behind them, and a
   recorded session may be missing. Decide: an absent point (`null`, a gap in the line) or the series starting only at the
   first computable session. What is forbidden is a zero, an interpolation, or a line that starts at the first candle and
   pretends.
4. **Where the line lives on the wire.** Extending `OpportunityBarSeriesModel` keeps one read and one page of truth;
   a sibling route keeps the existing contract untouched and its tests unchanged. The second is cheaper to prove, the
   first is harder to make inconsistent. Decide and state it.
5. **The interop surface.** `piq-price-chart.js` currently exposes exactly four exports (`isAvailable`, `render`, `update`,
   `dispose`) and `PiqChartInteropContractTests` pins them. A line needs one more argument (rows + line) or one more
   export — a deliberate act that updates that test, not a silent fifth export.

## 4. What already exists

- **The recorded bars, end to end.** `TradeBars` rows → `IOpportunityBarRepository` / `OpportunityBarRepository` (most
  recent `take` sessions, newest-first then reversed, plus the total) → `OpportunityBarService` →
  `GET /api/opportunities/{opportunityId}/bars?take=` (`Opportunity.Read`, 250 default, clamped 1…2000, `404` for an
  unknown opportunity, an empty series with `NoBarsRecordedNote`) → `PiqApiClient.GetBarsAsync` → `PiqCandleSeries`
  (pure, unit-tested) → `PiqPriceChart` (zone 3).
- **The chart's own machinery.** `PiqPriceChart` renders the recorded candles and the volume strip through
  `wwwroot/js/piq-price-chart.js`, owns the only chart handle (`DEC-071`), and falls back to the recorded SVG panel when
  the library or the interop is unavailable.
- **The honesty text.** The component states, in the panel, that no moving average is drawn and why (`DEC-070`,
  `WI-0102`). That paragraph must change when the line exists — a stale absence statement is a defect in this platform.
- **The analytic precedents.** `ForecastVarianceCalculator`, `PerformanceAttributionCalculator` and `RecordedBarSeries`
  are pure domain functions with unit facts; a moving average belongs beside them, not in a controller.
- **The gate.** `tools/Run-PiqTests.ps1` (the suites; `DEC-050`), `tools/Verify-SessionSeam.ps1` (the seam), and
  `global.json` (`DEC-077`).

## 5. Design constraints that bind this wave

1. **No client-side arithmetic.** Not even "just the line in JS". The average is a platform number or it is not drawn
   (`DEC-035`, `DEC-070`).
2. **A derived number travels with its evidence.** That is the platform's standing rule (`DEC-026`, `DEC-036`): say which
   window, which sessions, and how many points were computable.
3. **The route's `take` applies to the newest sessions.** A 50-window average drawn over a 250-bar page needs 49 more
   sessions than it draws (trap 1). Decide where those come from and prove it with a fact.
4. **No package.** This wave needs no charting library it does not have; if something appears to need one, log it.
5. **A migration is a Significant-tier act.** If persistence is chosen, stop for the human `GO` before the migration.
6. **Do not re-open `WAVE-1.18`'s contract tests to make a shortcut pass.** `PiqChartInteropContractTests` and
   `PiqChartBundleTrimTests` pin real invariants; extend them deliberately.
7. **Every recorded number keeps its home** — the validation record and the backlog evidence, not a chat message.

## 6. Configuration & secrets

Nothing secret. `wwwroot/appsettings.json` keeps `PiqApi:BaseAddress` as its only key. If the window becomes
configuration, it is a `PIQ:` key with a default in `appsettings.json` and no secret; `global.json` stays at the
**11.0.1xx** band (`DEC-077`).

## 7. Environment & verified commands

```powershell
dotnet --version                                   # 11.0.100 — pinned by global.json (DEC-077)
dotnet build PIQ.slnx -c Release                   # 0 warnings, 0 errors

# A build server is a convenience, not a requirement. If a sandbox denies the pipes the default build servers use,
# this builds the whole solution in-process: add --disable-build-servers -m:1 -nodeReuse:false (verified 0/0 on
# 11.0.100). `dotnet test` is a separate problem — it cannot start the VSTest host here (Win32Exception (5)), which
# is why the suites run through the repository runner (DEC-050).
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit           # 437 passed / 0 failed at the wave's open
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration    # 119 passed / 0 failed at the wave's open

# Only if the client bundle changes (it should not this wave) — state the method with the number:
dotnet publish src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj -c Release -o <temp>\piqclient
Get-ChildItem <temp>\piqclient\wwwroot -Recurse -File | Measure-Object Length -Sum   # 225 files at the open

pwsh -File tools/Verify-SessionSeam.ps1                 # 7 checks passed, exit 0
```

The compose group must be up for the integration suite: `piq-postgres` (5432), `piq-catalog-mssql` (1434); the system of
record is the host SQL Server on 1433. Sign in at `/signin` with `PIQ_LOCAL_DEV_APPLICATION_TOKEN` from `.env` plus a
local identity.

## 8. Traps that have already bitten

1. **A moving average needs `window - 1` sessions the page does not show.** The route returns the *newest* `take` sessions,
   so the oldest point of the page has no predecessor inside the page. Read `take + window - 1` from the repository (or
   accept a gap and say so), and prove the choice with a fact — this is the trap most likely to produce a line that starts
   at the wrong place.
2. **`MSB3883 … \\.\pipe\LOCAL\dotnet_…`**, or in a sandbox `MSBuild server unavailable` then `Build FAILED … 0 Error(s)`
   with no project output. **A build server is not required to build this solution.** The default `dotnet build` uses
   out-of-process helpers — the MSBuild server, the Roslyn compiler server (`VBCSCompiler`) and, above `/m:1`, MSBuild
   worker nodes — which talk over named pipes; where pipes are denied, the failure arrives as a pipe path or, worse, as a
   build error carrying no diagnostic. Remedy, verified on SDK 11.0.100 at `WAVE-1.21`'s close:
   `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` builds the whole solution in the entry
   process — a **full** rebuild measured **0 warnings / 0 errors in 26 s**, with no `VBCSCompiler` and no lingering
   `dotnet` process afterwards. Same Roslyn, same analyzers, so the zero-warning gate is unchanged; only speed is. If the
   environment still refuses pipes, run the gate where it does not.
3. **`dotnet test` cannot start the VSTest host** (`Win32Exception (5)`). This is **not** the pipe problem and
   `--disable-build-servers` does not fix it: the test host asks the OS for a handle to its parent process
   (`Process.GetOrOpenProcessHandle` → access denied) and aborts before running a single test, in under two seconds.
   The supported gate is `tools/Run-PiqTests.ps1` (`DEC-050`), which runs the tests in the entry process; it executes the
   **Debug** output, so build Debug first and read the printed build timestamp.
4. **A running dev server locks the client's output folder** — stop it before `dotnet build`/`dotnet publish`.
5. **A machine without an 11.0.1xx SDK now fails loudly** with *"A compatible .NET SDK was not found."* (`DEC-077`). That
   is the pin working; install the band or record a decision to move it, do not delete `global.json`.
6. **The chart publish is trimmed on purpose.** `PIQ.Client.Wasm.csproj` carries a
   `PiqExcludeChartAssetsTheClientCannotLoad` target and `PiqChartBundleTrimTests` fails if an exclusion disappears or if
   a component sets `UseBasicVersion` or a chart locale (`DEC-076`). Do not "tidy" that target away.
7. **`PiqSessionState.SelectOpportunity` publishes only on a real change** (`DEC-074`, `DEC-075`). A page that selects what
   it loaded settles after one extra read; do not restore the unconditional publish to force a re-render, and do not add a
   page-level select in a new component without knowing that.
8. **Razor nullability**: bind through `else if (item is { } value)`, and capture a nullable parameter into a local before a
   lambda.
9. **A publish file count is not comparable across waves** unless the method matches: `WAVE-1.21` counted all files
   including `.br`/`.gz` (225); state the method beside any number.
10. **The seam script's checks are cheap and easy to break**: a new wave section needs a master-table row, a `DONE` wave
    needs its closure record or a validation section, and `current-handoff.md` must name the newest history row's session.

## 9. Definition of Done for this wave

`AGENTS.md` §9 and the seam list in §7 there: zero-warning Release build, both suites recorded as numbers, evidence per
work item in `backlog-index.md`, new discoveries as `PROPOSED` items, a validation section for `WAVE-1.22`,
`current-handoff.md` + `handoff-history.md` updated, a kickoff brief for `WAVE-1.19` (regenerated with this wave's
numbers), and `pwsh -File tools/Verify-SessionSeam.ps1` exiting 0.

Wave-specific: the moving average is computed **on the platform** and pinned by a unit fact for each edge (a full window,
the leading uncomputable points, an insufficient history, a gap in the recorded sessions); the served point carries the
window and its evidence; `PiqPriceChart` draws the line labelled with that window and **no longer says the line does not
exist**; the secret scan stays clean; and if a migration was taken, the human `GO` is on the record.

## 10. First three moves

1. Declare the session, set `WI-0102` `READY`, take the five decisions in §3 **in writing** (`DEC-078` onward) before the
   first edit — starting with persisted-vs-recomputed, because it decides whether this wave needs a human `GO`.
2. Build the arithmetic first, in `PIQ.Domain.Analytics`, with its unit facts — including the leading gap and the
   `window - 1` history it needs. Then the service, then the route, then the chart; the line is drawn last.
3. Close the wave: replace the absence paragraph with the line and its window, re-run the gate, record the numbers in
   `docs/validation/validation-index.md` § `WAVE-1.22`, and seed `WAVE-1.19` (Mermaid, `WI-0039`).
