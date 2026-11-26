# WAVE-1.19 Kickoff · Mermaid — Living Thesis Trees & Event Flow

**Sequencing note (`DEC-073`).** This wave keeps its number and its item, but it runs **after** `WAVE-1.18` (the charting
stack), `WAVE-1.21` (hardening) and `WAVE-1.22` (`WI-0102`, the recorded moving-average line). Read its day-one decisions
in that light: the tree question is the one most likely to end in a recorded decline rather than a component. This brief
was regenerated when `WAVE-1.22` closed and carries its numbers.

**Session**: `Session: Stage-1-Wave-1.19` — one wave, one session (`AGENTS.md` §7).
**Wave**: `WAVE-1.19` · **Items**: `WI-0039` · **Entry item**: `WI-0039` (`PROPOSED` → set `READY` when you open).
**Predecessor**: `docs/handoff/Wave-1-22.md` (`WAVE-1.22` closed 2026-11-26: `WI-0102` `DONE`, five decisions recorded
`DEC-078` … `DEC-082`, one discovery logged `WI-0108`).
**Baseline handed over (2026-11-26, verified)**: Release **0 warnings / 0 errors** · unit **451 passed / 0 failed** ·
integration **121 passed / 0 failed** · seam **7 checks passed** · SQL Server **47 tables / 8 applied migrations** (the
standing "7" was one behind — `WI-0108`; this wave is expected to add none) · client publish **225 files /
37 402 706 B (35.67 MB)** measured as every file under `wwwroot`, `.br`/`.gz` included · secret scan **0 hits** over 225
files · SDK **11.0.100**, pinned by `global.json` (`DEC-077`).

**Read this first, then declare the session and set `WI-0039` `READY`.** This brief is the whole seed — do not rely on the
predecessor session's memory, and do not re-open `WAVE-1.18` or `WAVE-1.22`.

## 1. Open the session like this

1. `AGENTS.md` §2, §4, §6, §7, §9.
2. `docs/project-specifications.md` §7 (presentation layer) and §8.4 (how the client is run).
3. `docs/backlog/backlog-index.md` § *Wave 1.19* and its `WI-0039` entry, then § *Wave 1.22* (what was just delivered), §
   *Wave 1.18* (the charting stack) and the open discovery items `WI-0102` … `WI-0108`.
4. `docs/handoff/Wave-1-22.md`, `docs/handoff/Wave-1-18.md` and `docs/validation/validation-index.md` § `WAVE-1.22` and
   § `WAVE-1.18`.
5. `docs/handoff/decisions-log.md` — `DEC-061`, `DEC-066`, `DEC-068` … `DEC-082` (the moving-average decisions
   `DEC-078` … `DEC-082` are the newest precedent for a served series, a named label and an interop that draws it).
6. The client as it now stands: `src/PIQ.Client.Wasm/Components/PiqRiskSurfaces.razor` and `PiqPriceChart.razor` (the two
   patterns to copy — the second now draws a platform-computed line through a second interop argument),
   `wwwroot/js/piq-price-chart.js`, `wwwroot/index.html`, `Pages/Dashboard.razor` zone 2, and
   `src/PIQ.Client.Shared/` (`ThesisContracts`, `PiqScoreScale`, `PiqChartPayloads`).

Declare the session in your first answer: `Session: Stage-1-Wave-1.19` · wave range `WAVE-1.19` · item range `WI-0039` ·
next item `WI-0039`.

## 2. Scope

| WI | Content | What it needs |
| :--- | :--- | :--- |
| `WI-0039` | Mermaid: living-thesis assumption trees with health-coloured nodes (green = valid, amber = strained, red = invalidated) and event-to-expectation flowcharts, interactive and zoomable | Mermaid package approval (unapproved) · recorded assumption health exists · **the "tree" has no recorded parent/child relationship** (see §3 decision 2) |

`WI-0039` is the only item. `WAVE-1.18` deliberately left it alone: it approved three libraries, but Mermaid is a rendering
engine with its own decision, and the wave that executes it records it.

## 3. Day-one decisions, before the first component

1. **The package.** Mermaid is a JavaScript library with **no NuGet wrapper** — the same shape as `DEC-069`, and the same
   answer is available: vendor `mermaid` (latest stable **12.3.0**, **MIT**; verify the version and licence again on the
   day) into `wwwroot/js/vendor/` with its licence beside it, load it from this application's own origin, and drive it from
   one hand-written module with an explicit `render`/`dispose` contract. A CDN is not acceptable (`DEC-069`, `DEC-071`).
   Mermaid is a large bundle (several MB with its diagram types); decide whether a trimmed build or the full distribution
   ships, and measure it — `WI-0105` is already the recorded cost of shipping everything a package happens to contain.
2. **What the tree actually has.** `WI-0039`'s title says "thesis dependency trees" and an assumption "tree" implies a
   recorded parent/child relationship. Read `InvestmentThesis`/`ThesisAssumption` before drawing anything: if assumptions are
   a flat list with `ValidationStatus` and `ConfidenceScore` but no edges, then a tree rendered from that data is a
   **structure the platform did not record**. The honest options are a flat node list grouped by recorded status, a
   generated-and-labelled grouping that says it is a grouping, or an amended item that names the missing link (a new domain
   field plus a migration). Decide before the first node; `DEC-070` is the precedent for refusing to compute one.
3. **Health colour, once.** The colour of a node must come from `PiqScoreScale` (the single threshold table delivered in
   `WAVE-1.6`; `DEC-063` used the same rules for the radar). A node whose health was never assessed is **unknown**, not red —
   `DEC-044`.
4. **Event-to-expectation flow.** The second diagram needs recorded events and recorded expectations and a **recorded link**
   between them. Check `GET /api/events/metadata`, `…/recalibrations` and `…/expectations` for a recorded edge before
   promising a flowchart; `EventRecalibration` carries `TriggerEventId` and is the only recorded event→expectation link the
   platform has. If the flow cannot be drawn from recorded edges, log the missing read as a `PROPOSED` item rather than
   inventing an edge.
5. **Render evidence.** `WI-0096` is still `PROPOSED` and Mermaid is exactly the kind of component build + geometry facts
   cannot prove (it produces an SVG string at run time). Decide again whether a component-test package is approved with
   this library, or record once more that the evidence is build + unit + host facts (`DEC-066`). Do not add bUnit before the
   decision is in the log.
6. **Disposal.** `DEC-071` is the inherited contract: one handle, one owner, released once, `dispose` idempotent, teardown
   exceptions swallowed, a named fallback when the library cannot load. Mermaid renders into a container and may register
   its own listeners; decide what "disposed" means for a diagram whose output is a static SVG string.

## 4. What already exists

- **The thesis read (`GET /api/thesis/{opportunityId}`).** `ReadRecordedThesis` binds the statement, the three gauges, the
  assumptions (`Statement`, `ValidationStatus`, `ConfidenceScore`, `LastEvaluatedDate`), risks, catalysts and the latest
  health assessment (`IsAssessable`, `ValidatedCount`, `ChallengedCount`, `ContradictedCount`, `UnverifiedCount`,
  `EvidenceFingerprint`). A `404` means no living thesis is recorded — an absence, not a failure.
- **The single threshold table.** `PiqScoreScale` (`HealthyFloor = 75`, `CautionFloor = 50`) returns tone, CSS class and
  label, and `null` is `Unknown` — never `Critical`. `PiqScoreScaleTests` pin the boundaries.
- **The two working chart patterns.** `PiqPriceChart` (vendored library + one interop module + fallback panel +
  `IAsyncDisposable`, now drawing the served moving-average line from a second payload argument) and `PiqRiskSurfaces`
  (package wrapper + typed trace objects + recorded-column grid). `WI-0039` is the first kind.
- **The newest served-series precedent (`WAVE-1.22`).** A number the platform can compute is computed in
  `PIQ.Domain.Analytics`, served with its window, label and per-point evidence, projected unchanged by a pure payload
  builder (`PiqMovingAverageLine`) and drawn by the component. A Mermaid node, edge and colour are the same shape: the
  payload is built from recorded facts, never from a relationship the client inferred (`DEC-078` … `DEC-082`).
- **The pure-payload pattern.** `PiqCandleSeries`, `PiqAttributionBreakdown`, `PiqSurfaceGrid`, `PiqMovingAverageLine` in
  the package-free `PIQ.Client.Shared`, each unit-tested; `PiqChartPayloadTests` (15 facts) and
  `PiqChartInteropContractTests` (6 facts) are the templates for a Mermaid payload and its interop contract.
- **Where it goes.** Zone 2 of `Pages/Dashboard.razor` is the living thesis and assumption monitor — the natural home for an
  assumption diagram; the dashboard's zone grid is single-column under 900 px. A dedicated page is the alternative if the
  diagram needs the room (`/surfaces/{id}` is the precedent for a component too large for a zone).
- **The route catalogue** (verify before binding): `/api/opportunities`, `/{id}`, `/{id}/metrics`, `/{id}/metrics/dimensions`,
  `/{id}/metrics/assessments`, `/{id}/expectations`, `/{id}/expectations/scenarios`, `/{id}/attribution`,
  `/{id}/forecast-variance`, `/{id}/recalibrations`, `/{id}/bars?take=&window=`, **`/{id}/option-chain`**,
  `/api/thesis/{opportunityId}`, `/api/thesis/{thesisId}/assessments`, `/api/events/metadata`,
  `/api/notifications?opportunityId=`, `/api/memory/search`.

## 5. Design constraints that bind this wave

1. **The client never computes an analytic number, and never invents a structure.** A node is a recorded assumption; an edge
   is a recorded link; a colour is a recorded score through the one threshold table. A layout Mermaid computes is fine; a
   relationship the platform did not record is not.
2. **Enums travel as names** (`PiqClientJson`); any new contract uses the same options.
3. **Every absence is visible** (`DEC-044`): no thesis → "no living thesis is recorded"; an unassessed assumption → unknown,
   not zero; an undrawable flow → the recorded reason.
4. **No secret in the bundle**, and no chart or diagram configuration carries a credential (`DEC-062`, `WAVE-1.18`).
5. **The origin boundary is configuration.** A same-origin vendored asset needs no CORS entry; a CDN would be a second
   origin and is refused (`DEC-069`).
6. **Dispose what you subscribe to** (`WI-0045`, `DEC-071`): every handle, module and event subscription released in
   `Dispose`, and a disposed component publishes nothing.
7. **Do not call `POST /api/agents/execute`** (it is `501`) and do not invent an explanation.

## 6. Configuration & secrets

Nothing secret is expected. The vendored path, the diagram theme and page sizes are client constants or
`wwwroot/appsettings.json` keys (`PiqApi:BaseAddress` remains the only one). A production browser client's application
credential is still `WI-0097`.

## 7. Environment & verified commands

```powershell
dotnet --version                                        # 11.0.100 — pinned by global.json (DEC-077)
dotnet build PIQ.slnx -c Release                        # 0 warnings, 0 errors   → verified 2026-11-26

# A build server is not required. If the sandbox denies the pipes the default build servers use, this builds the whole
# solution in-process: add --disable-build-servers -m:1 -nodeReuse:false (verified 0/0 on 11.0.100, 2026-11-26).
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit           # 451 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration    # 121 passed / 0 failed

dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj            # http://localhost:5100
dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj  # http://localhost:5002
pwsh -File tools/Verify-SessionSeam.ps1                  # 7 checks passed, exit 0
```

The compose group must be up for search, memory and catalog tests: `piq-postgres` (5432), `piq-catalog-mssql` (1434). The
system of record is the **host** SQL Server on 1433. Sign in at `/signin` with `PIQ_LOCAL_DEV_APPLICATION_TOKEN` from
`.env` plus a local identity. Deep links are served by the SPA fallback (`/dashboard/{id}`, `/surfaces/{id}` → **200**).

## 8. Traps that have already bitten

1. **`MSB3883 … \\.\pipe\LOCAL\dotnet_…`** — or, in the sandbox, `MSBuild server unavailable` followed by
   `Build FAILED … 0 Error(s)` with no project output. A build server is not required: `--disable-build-servers -m:1
   -nodeReuse:false` builds the whole solution in-process (verified 0/0, `WAVE-1.22`).
2. **`dotnet test` cannot start the VSTest host** (`Win32Exception (5)`) — use `tools/Run-PiqTests.ps1` (`DEC-050`), and
   build **Debug** first or it reports yesterday's totals (read the printed build timestamp).
3. **`@page` is a directive, not a variable** (`RZ2005`): name a model `recorded`, `pageModel`, etc.
4. **`<text>` is Razor's markup pseudo-element** (`RZ1023`): an SVG `<text>` element written directly fails to compile —
   `PiqDimensionRadar` emits its label layer as escaped `MarkupString`. A Mermaid diagram is an HTML/SVG **string**, so it
   will need `MarkupString` too — and that string must be produced by the library from recorded input, never assembled from
   user text without encoding.
5. **Attribute binding of `null`**: `<PiqScoreBadge Score="null" />` is a string, not a null decimal. Use a typed field.
6. **`EditorRequired` parameters**: every Category B component requires its `Label`; omitting it is an analyzer warning, and
   warnings are errors here.
7. **Razor nullability**: bind through `else if (item is { } value)`, and capture a nullable parameter into a local before a
   lambda. `string.Create(provider, $"a" + $"b")` does not compile — the concatenation is a `string`, so use
   `string.Format(provider, "...{0}...", args)` or one interpolated string (found in `WAVE-1.22`).
8. **`PiqSessionState.SelectOpportunity` publishes only on a real change** (`DEC-074`, `DEC-075`). The old trap ("publishes
   on every call") is fixed in the container; do not restore the unconditional publish to force a re-render, and do not add
   a page-level select in a new component without knowing that a page selecting what it loaded settles after one extra read.
9. **A canonical PIQ 05 model must not carry a bare `Id`** (`DEC-006`); name any new client projection for what it
   identifies.
10. **The `dotnet` on PATH is 11.0.100 and `global.json` pins the 11.0.1xx band** (`DEC-077`); a machine without it fails
    loudly. Record the version you actually built with.
11. **A running dev server locks the client's output folder** — stop it before `dotnet build`, or build the API project first.
12. **The client publish is trimmed and measured** (`DEC-076`, `WAVE-1.22`): **225 files / 37 402 706 B (35.67 MB)** measured
    as every file under `wwwroot`, `.br`/`.gz` included — `plotly-basic`, the 49 ApexCharts locales and the Ignite UI add-on
    are excluded by `StaticWebAsset` removals. Measure before and after if you touch a client reference; Mermaid will add
    to that number, and `PiqChartBundleTrimTests` fails if an exclusion disappears.
13. **`ApexChart<TItem>` requires a reference type** — a record struct fails `CS0452`. If a Mermaid wrapper ever needs a
    generic item type, use a class.
14. **A `<script>` whose `src` starts with `http` fails the interop contract test** — that is the point (`DEC-069`).
15. **A publish file count is not comparable across waves** unless the method matches: state "all files under `wwwroot`
    including `.br`/`.gz`" beside any number (`WAVE-1.21`'s trap, restated in `WAVE-1.22`).

## 9. Definition of Done for this wave

`AGENTS.md` §9 and the seam list in §7 there: zero-warning Release build, both suites recorded as numbers, evidence per work
item in `backlog-index.md`, new discoveries as `PROPOSED` items, a validation section for `WAVE-1.19`, `current-handoff.md` +
`handoff-history.md` updated, a kickoff brief for `WAVE-1.20`, and `pwsh -File tools/Verify-SessionSeam.ps1` exiting 0.
Wave-specific: the Mermaid package has a recorded sign-off naming version and licence; no analytic number **and no
relationship** is invented in the client; every diagram has a named empty state and a named failure state; the interop
surface is disposed (`DEC-071`); the bundle's secret scan stays clean and its growth is measured; and any missing recorded
edge or read is a logged `PROPOSED` item, not a drawn line.

## 10. First three moves

1. Declare the session, set `WI-0039` `READY`, and take the six decisions in §3 **in writing** (`DEC-083` onward) before the
   first component — including the tree question, which decides what `WI-0039` is allowed to draw.
2. Build the recorded diagram payload as a pure function in `PIQ.Client.Shared` (nodes from assumptions, colour from
   `PiqScoreScale`, no invented edges) and unit-test it, then the component and its interop module, with the `DEC-071`
   disposal contract and a fallback that names its reason.
3. Only then the second diagram — and if the event-to-expectation edge is not recorded, log it as a `PROPOSED` item rather
   than connecting two nodes because they happened near each other, exactly as `WI-0103` and `WI-0104` were logged in
   `WAVE-1.18`.
