# WAVE-1.20 Kickoff · Analyst Workbenches 1–4

**Sequencing note (`DEC-073`).** This wave runs after `WAVE-1.18` (the charting stack), `WAVE-1.21` (hardening),
`WAVE-1.22` (the recorded moving-average line) and `WAVE-1.19` (the thesis map). Those four waves are what the workbenches
compose: the shell, the Category B components, the client state container, three chart engines and two diagrams are all
delivered. **Its day-one decision is the one `DEC-061` left open** — whether a component system (MudBlazor or an
equivalent) is approved — and the answer decides whether the workbenches are built out of what exists or out of a package.

**Session**: `Session: Stage-1-Wave-1.20` — one wave, one session (`AGENTS.md` §7). This wave is **grouped**: `WI-0040` and
`WI-0044` are the same act — composing the shell, the Category B components and the approved charts into four screens —
and splitting them would open two sessions that both begin by reading the same three waves' output (the grouping reason is
in the backlog's `Wave 1.20` section, decided there and not at the end).
**Wave**: `WAVE-1.20` · **Items**: `WI-0040`, `WI-0044` · **Entry item**: `WI-0040` (`PROPOSED` → set `READY` when you open).
**Predecessor**: `docs/handoff/Wave-1-19.md` (`WAVE-1.19` closed 2026-11-26: `WI-0039` `DONE`, six decisions recorded
`DEC-083` … `DEC-088`, three discoveries logged `WI-0109` … `WI-0111`).
**Baseline handed over (2026-11-26, verified)**: Release **0 warnings / 0 errors** · unit **475 passed / 0 failed** ·
integration **121 passed / 0 failed** · seam **7 checks passed** · SQL Server **47 tables / 8 applied migrations** (this
wave is expected to add none) · client publish **232 files / 45 840 825 B (43.72 MB)** measured as every file under
`wwwroot`, `.br`/`.gz` included · secret scan **0 hits** over 232 files · SDK **11.0.100**, pinned by `global.json`
(`DEC-077`).

**Read this first, then declare the session and set `WI-0040` `READY`.** This brief is the whole seed — do not rely on the
predecessor session's memory, and do not re-open `WAVE-1.18`, `WAVE-1.19` or `WAVE-1.22`.

## 1. Open the session like this

1. `AGENTS.md` §2, §4, §6, §7, §9.
2. `docs/project-specifications.md` §7 (presentation layer) and §8.4 (how the client is run).
3. `docs/backlog/backlog-index.md` § *Wave 1.20*, then `WI-0040` and `WI-0044` in `EPIC-113`, then § *Wave 1.19* (what was
   just delivered) and the open items `WI-0109` … `WI-0111`.
4. `docs/handoff/Wave-1-19.md`, `docs/handoff/Wave-1-22.md` and `docs/validation/validation-index.md` § `WAVE-1.19` and
   § `WAVE-1.22`.
5. `docs/handoff/decisions-log.md` — `DEC-061` (the package-free arm and the open procurement question), `DEC-063`,
   `DEC-068` … `DEC-072` (the three chart packages), `DEC-074` … `DEC-077` (the selection, the trim, the SDK pin),
   `DEC-078` … `DEC-082` (a served series, a named label, an interop argument) and `DEC-083` … `DEC-088` (a vendored
   engine loaded lazily, a grouping that is labelled, a colour from the one table, a disposal contract for an SVG string).
6. The client as it now stands: `Pages/Dashboard.razor` (the six zones and the read pattern), `Pages/ThesisMap.razor`
   (two diagrams and their named absences), `Components/` (the whole Category B set plus `PiqPriceChart`,
   `PiqRiskSurfaces`, `PiqMermaidDiagram`), `Shared/` (the layout, the drawer, the breadcrumbs), and
   `src/PIQ.Client.Shared/` (`PiqApiClient`'s 12 read methods, `PiqSessionState`, `PiqScoreScale`, `PiqChartPayloads`,
   `PiqDiagramPayloads`).

Declare the session in your first answer: `Session: Stage-1-Wave-1.20` · wave range `WAVE-1.20` · item range `WI-0040`,
`WI-0044` · next item `WI-0040`.

## 2. Scope

| WI | Content | What it needs |
| :--- | :--- | :--- |
| `WI-0040` | **Workbench 1** — the living thesis and expectation workbench: thesis statement editor, assumption health meters, expectation scenario builder (bull/base/bear confidence vs predictability), event impact timeline, agent-drawer explanations | The component-system decision (`DEC-061`'s open question) · a write path for the thesis if the editor saves anything (none exists today: the client is read-only) |
| `WI-0044` | **Workbenches 2–4** — multi-factor screening grid, options/Greeks explorer, memory and analogue search with the catalog viewer | A grid (MudDataGrid or hand-written) · `GET /api/memory/search` is ready · the option-chain read is ready but `OptionContracts` is empty until options ingestion lands |

Both items are `PROPOSED`. Neither is a package-free arm by default, so the first decision is whether the
component-system question is answered **with a package** or **declined for a hand-written grid and editor**, and either
answer has to be recorded before the first component (`DEC-061`'s precedent: a title is not an approval).

## 3. Day-one decisions, before the first component

1. **The component system.** `DEC-061` recorded the package-free arm and left MudBlazor/Tailwind/bUnit unapproved. The
   workbenches need a data grid, form controls and layout primitives. Approve a package **with version, licence, delivery
   mechanism and disposal story** (`DEC-068`/`DEC-069`/`DEC-072`/`DEC-083` are the four precedents), or record the decision
   to build the grid and the editor by hand over the existing Category B components. Do not add a package because a title
   names one.
2. **The write question.** Workbench 1's item says analysts "author, edit, monitor, and challenge living investment
   theses", but **every client read is a GET today** — `POST /api/agents/execute` is `501` and the thesis routes that write
   are not exposed to the browser client. Decide what "editor" means in this wave: a read-only workbench that assembles
   what exists, or a write path (a route, a capability, an audit row, and the `X-PIQ-Application-Token` + bearer pair) which
   is its own backlog item and a **Standard**-to-**Significant** decision. Do not half-build a form that cannot save.
3. **Render evidence.** `WI-0096` is still `PROPOSED`. Two waves have now recorded build + unit + contract + host facts
   (`DEC-066`, `DEC-088`). Decide again whether a component-test package ships with this wave, or record once more that the
   evidence is build + unit + host facts. Do not add bUnit before the decision is in the log.
4. **What a "scenario builder" may compute.** The expectation bands are **recorded** (`DEC-042`, `DEC-072`); a bull/base/bear
   builder that lets an analyst *author* an expectation is a write, and a builder that *derives* a band in the browser is the
   arithmetic `DEC-035` forbids. Decide which one the item means before drawing a slider.
5. **The grid's source.** `GET /api/opportunities` serves a page of canonical rows; the seven MOIF sub-scores travel per
   opportunity on `…/metrics/dimensions` and are **live reads**, not recorded columns. Decide whether the screening grid
   reads N live scorecards (a fan-out) or a page of recorded rows plus the columns that exist, and state the choice: a grid
   that silently issues 50 reads is a defect, and a grid that invents a column is worse.

## 4. What already exists

- **The shell.** `PiqMainLayout` cascades `PiqSessionState` once; the top bar, nav drawer and breadcrumbs are live; the
  `/signin` flow holds both credentials in memory; a refresh signs you out by design (`WI-0097` is the deployed-client gap).
- **The Category B components.** `PiqScoreBadge`, `PiqMetricTile`, `PiqHealthGauge`, `PiqStatusTag`, `PiqDimensionRadar`,
  `PiqRecordedBarSeries`, `PiqEventTimeline`, `PiqReturnAttribution`, `PiqRiskSurfaces`, `PiqPriceChart`, `PiqMermaidDiagram`
  — each one renders only recorded columns and states its absences.
- **The one threshold table.** `PiqScoreScale` (`HealthyFloor = 75`, `CautionFloor = 50`), `null` → `Unknown`, never
  `Critical` (`DEC-044`, `DEC-085`).
- **The pure-payload pattern.** `PiqCandleSeries`, `PiqMovingAverageLine`, `PiqAttributionBreakdown`, `PiqSurfaceGrid`,
  `PiqThesisDiagram`, `PiqEventFlowDiagram` in the package-free `PIQ.Client.Shared`, each unit-tested. A workbench that
  needs a projection adds one here, not a computation in a component.
- **The reads** (verify before binding, all `Opportunity.Read` unless noted): `/api/opportunities`, `/{id}`, `/{id}/metrics`,
  `/{id}/metrics/dimensions`, `/{id}/metrics/assessments`, `/{id}/financials`, `/{id}/expectations`,
  `/{id}/expectations/scenarios`, `/{id}/attribution`, `/{id}/forecast-variance`, `/{id}/recalibrations`,
  `/{id}/bars?take=&window=`, `/{id}/option-chain`, `/api/thesis/{opportunityId}`, `/api/thesis/{thesisId}/assessments`,
  `/api/thesis/review`, `/api/events/metadata`, `/api/notifications?opportunityId=`, `/api/memory/search`,
  `/api/memory/records` (POST, `Thesis.Modify`).
- **The pages.** `/dashboard/{id}` (six zones), `/surfaces/{id}`, `/thesis-map/{id}`, `/opportunities/{id}`,
  `/components` (the Category B preview), `/signin`.
- **The nav drawer's note** describes the current state; keep it true if a workbench lands.

## 5. Design constraints that bind this wave

1. **The client never computes an analytic number and never invents a structure** (`DEC-035`, `DEC-070`, `DEC-084`). A grid
   sorts and filters recorded columns; it does not score, average or rank by a number the platform did not record.
2. **Enums travel as names** (`PiqClientJson`); any new contract uses the same options.
3. **Every absence is visible** (`DEC-044`): no thesis, no assessment, an empty option chain, a failed read and a missing
   capability each get their own sentence; `null` is never `0`.
4. **No secret in the bundle** (`DEC-062`). The application token is typed at `/signin`; nothing is compiled in.
5. **Dispose what you subscribe to** (`WI-0045`, `DEC-071`): every handle, module, listener and `Session.Changed`
   subscription released in `Dispose`, and a disposed component publishes nothing.
6. **`SelectOpportunity` publishes only on a real change** (`DEC-074`, `DEC-075`): do not restore the unconditional publish
   to force a re-render, and do not add a page-level select in a new page without knowing a page that selects what it
   loaded settles after one extra read.
7. **Do not call `POST /api/agents/execute`** (it is `501`) and do not invent an explanation.
8. **A read the workbench needs but the platform does not serve is a decision, not a client computation** — `DEC-064` (the
   bars route) and `DEC-072` (the option-chain read) are the precedent: build the read inside the wave, or log the missing
   read as a `PROPOSED` item and draw the absence.

## 6. Configuration & secrets

Nothing secret is expected. `wwwroot/appsettings.json` holds `PiqApi:BaseAddress` and nothing else; a component system's
theme or locale settings are client constants. A production browser client's application credential is still `WI-0097`.

## 7. Environment & verified commands

```powershell
dotnet --version                                        # 11.0.100 — pinned by global.json (DEC-077)
dotnet build PIQ.slnx -c Release                        # 0 warnings, 0 errors   → verified 2026-11-26

# A build server is not required. If the sandbox denies the pipes the default build servers use, this builds the whole
# solution in-process: add --disable-build-servers -m:1 -nodeReuse:false (verified 0/0 on 11.0.100, 2026-11-26).
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit           # 475 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration    # 121 passed / 0 failed

dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj            # http://localhost:5100
dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj  # http://localhost:5002
pwsh -File tools/Verify-SessionSeam.ps1                  # 7 checks passed, exit 0
```

The compose group must be up for search, memory and catalog tests: `piq-postgres` (5432), `piq-catalog-mssql` (1434). The
system of record is the **host** SQL Server on 1433. Sign in at `/signin` with `PIQ_LOCAL_DEV_APPLICATION_TOKEN` from
`.env` plus a local identity (`analyst` / `pm` / `admin` and their `PIQ_DEV_*_PASSWORD` values). Deep links are served by
the SPA fallback (`/dashboard/{id}`, `/surfaces/{id}`, `/thesis-map/{id}` → **200**).

## 8. Traps that have already bitten

1. **`MSB3883 … \\.\pipe\LOCAL\dotnet_…`** — or, in the sandbox, `MSBuild server unavailable` followed by
   `Build FAILED … 0 Error(s)` with no project output. A build server is not required: `--disable-build-servers -m:1
   -nodeReuse:false` builds the whole solution in-process (verified 0/0, every wave since `WAVE-1.22`).
2. **`dotnet test` cannot start the VSTest host** (`Win32Exception (5)`) — use `tools/Run-PiqTests.ps1` (`DEC-050`), and
   build **Debug** first or it reports yesterday's totals (read the printed build timestamp).
3. **`@page` is a directive, not a variable** (`RZ2005`): name a model `recorded`, `pageModel`, etc.
4. **`<text>` is Razor's markup pseudo-element** (`RZ1023`): an SVG `<text>` element written directly fails to compile —
   `PiqDimensionRadar` and `PiqMermaidDiagram` keep their markup out of Razor or in the library's string.
5. **Attribute binding of `null`**: `<PiqScoreBadge Score="null" />` is a string, not a null decimal. Use a typed field, and
   give a non-nullable parameter a non-nullable field (`string.Empty`, not `string?`).
6. **`EditorRequired` parameters**: a Category B component requires its `Label`-equivalent; omitting it is an analyzer
   warning, and warnings are errors here.
7. **Razor nullability**: bind through `else if (item is { } value)`, and capture a nullable parameter into a local before a
   lambda. `string.Create(provider, $"a" + $"b")` does not compile — one interpolated string or `string.Format`.
8. **`catch` order**: `ObjectDisposedException` derives from `InvalidOperationException`, so it must come first or the
   compiler rejects the block (`CS0160`, found in `WAVE-1.19`).
9. **`ApexChart<TItem>` requires a reference type** — a record struct fails `CS0452`.
10. **A `<script>` whose `src` starts with `http` fails the interop contract test** — that is the point (`DEC-069`).
11. **The vendored Mermaid engine is 5.28 MB** and is loaded **lazily** by `piq-mermaid.js`; do not add it to
    `index.html`. Its labels are HTML entities that decode only because the module initialises `htmlLabels: true` — the
    initialisation is pinned by an interop fact, so change it and the escaper together (`DEC-083`, `WAVE-1.19`).
12. **The client publish is trimmed and measured** (`DEC-076`, `WAVE-1.19`): **232 files / 45 840 825 B (43.72 MB)** measured
    as every file under `wwwroot`, `.br`/`.gz` included — `plotly-basic`, the 49 ApexCharts locales and the Ignite UI add-on
    are excluded by `StaticWebAsset` removals. Measure before and after if you touch a client reference; a new package adds
    to that number, and `PiqChartBundleTrimTests` fails if an exclusion disappears.
13. **A canonical PIQ 05 model must not carry a bare `Id`** (`DEC-006`); name any new client projection for what it
    identifies.
14. **The `dotnet` on PATH is 11.0.100 and `global.json` pins the 11.0.1xx band** (`DEC-077`); record the version you
    actually built with.
15. **A running dev server locks the client's output folder** — stop it before `dotnet build`, or build the API project
    first.
16. **A publish file count is not comparable across waves** unless the method matches: state "all files under `wwwroot`
    including `.br`/`.gz`" beside any number (`WAVE-1.21`'s trap, restated every wave since).
17. **`OptionContracts` has no ingestion path**: the Greeks explorer shows the platform's empty-chain note on a real
    opportunity. That is a correct read over an empty table, not a defect — and options ingestion is a separate item.

## 9. Definition of Done for this wave

`AGENTS.md` §9 and the seam list in §7 there: zero-warning Release build, both suites recorded as numbers, evidence per work
item in `backlog-index.md`, new discoveries as `PROPOSED` items, a validation section for `WAVE-1.20`, `current-handoff.md` +
`handoff-history.md` updated, a kickoff brief for the next wave, and `pwsh -File tools/Verify-SessionSeam.ps1` exiting 0.
Wave-specific: the component-system question has a **recorded** answer naming version, licence and delivery mechanism (or a
recorded decision to build by hand); whether the workbench can write is decided and the item's wording matches; no analytic
number is computed in the client and no column is invented; every workbench screen has a named empty state and a named
failure state for each read it binds; the bundle's secret scan stays clean and its growth is measured; and any read the
workbench needs but the platform does not serve is a logged `PROPOSED` item or a read built inside the wave.

## 10. First three moves

1. Declare the session, set `WI-0040` `READY`, and take the five decisions in §3 **in writing** (`DEC-089` onward) before
   the first component — starting with the component system and the write question, because together they decide what
   "workbench" means here.
2. Build the smallest workbench that is honest: Workbench 1 over the reads that exist (thesis, expectations, events,
   recalibrations, the thesis map), with the editor's write path either recorded as out of scope or built as its own item —
   and one pure projection in `PIQ.Client.Shared` per new screen, unit-tested, before the component reads it.
3. Then Workbenches 2–4, each bound to a read that exists, with the screening grid's source decided in writing (§3.5) rather
   than discovered when it issues its fiftieth request.
