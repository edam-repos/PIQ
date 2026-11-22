# WAVE-1.17 Kickoff · Primary Dashboard Six Zones

**Session**: `Session: Stage-1-Wave-1.17` — one wave, one session (`AGENTS.md` §7).
**Wave**: `WAVE-1.17` · **Items**: `WI-0036` · **Entry item**: `WI-0036` (`PROPOSED` → set `READY` when you open).
**Predecessor**: `docs/handoff/Wave-1-6.md` (`WAVE-1.6` closed 2026-11-22 with three items `DONE` and five discoveries
logged: `WI-0095` … `WI-0099`).
**Baseline handed over (2026-11-22, verified)**: Release **0 warnings / 0 errors** · unit **375 passed / 0 failed** ·
integration **109 passed / 0 failed** · seam **7 checks passed** · SQL Server **47 tables / 7 migrations** (this wave adds
no migration) · PostgreSQL unchanged · client bundle carries no `.env` value (428 files scanned) · SDK **11.0.100**.

**Read this first, then declare the session and set the entry item `READY`.** This brief is the whole seed — do not rely on
the predecessor session's memory, and do not re-open `WAVE-1.6`.

## 1. Open the session like this

Read, in this order:

1. `AGENTS.md` §2, §4, §6, §7, §9.
2. `docs/project-specifications.md` §7 (presentation layer) and §8.4 (how the client is run).
3. `docs/backlog/backlog-index.md` § *Wave 1.6* (what was delivered and what was deferred) and § *Wave 1.17* (this wave).
4. `docs/handoff/Wave-1-6.md` and `docs/validation/validation-index.md` § `WAVE-1.6`.
5. `docs/handoff/decisions-log.md` — `DEC-035`, `DEC-036`, `DEC-042`, `DEC-044`, `DEC-046`, `DEC-061`, `DEC-062`.
6. `docs/architecture/PIQ-05-Canonical-Data-Model.md` and `PIQ-02-Search-Metadata-Engine.md`.
7. This file.

Declare the session in your first answer: `Session: Stage-1-Wave-1.17` · wave range `WAVE-1.17` · item range `WI-0036` ·
next item `WI-0036`.

## 2. Scope — and the decision that comes before the first zone

`WI-0036`: the six-zone primary dashboard.

| Zone | Content | Data it needs | Readiness |
| :--- | :--- | :--- | :--- |
| 1 | Opportunity & expectation summary banner | `GET /api/opportunities/{id}`, `…/metrics`, `…/expectations` | **ready** |
| 2 | Living thesis & assumption monitor | `GET /api/thesis/{opportunityId}`, `GET …/thesis/{thesisId}/assessments` | **ready** |
| 3 | Real-time technical quote & volume panel | a bar series | **blocked**: no route serves `TradeBars` (`WI-0099`) |
| 4 | Multi-factor intelligence radar | `GET …/metrics/dimensions` (seven sub-scores, `Available`/`Unavailable(reason)`) | ready as data; needs a chart or a hand-drawn radar |
| 5 | Corporate & macro event timeline | `GET /api/events/metadata`, `GET …/recalibrations`, `GET /api/notifications` | **ready** |
| 6 | Slide-out agent reasoning panel | recorded agent turns | **blocked**: no read route (`WI-0095`); the frame and empty state exist |

**Day-one decision, before any zone is built** (`AGENTS.md` §4):

1. **Packages.** Zone 3 and Zone 4 want a charting library — ApexCharts and/or TradingView, both unapproved. The options are
   the same three `WAVE-1.6` faced: approve the library and record it; approve nothing and deliver zones 1, 2 and 5 plus a
   radar drawn from the recorded dimensions with hand-written SVG (a radar is geometry over recorded values, not a new
   number); or defer the whole wave. `DEC-061` is the precedent: an item's title naming a library is not an authorisation.
2. **Zone 3's data.** Nothing draws a price series until `WI-0099` exists. Decide whether this wave builds the route
   (it is a small read over an existing table and it unblocks both this zone and `WAVE-1.18`) or whether Zone 3 ships with
   an explicit "no recorded series is served yet" state and the route moves to `WAVE-1.18`. Do not query the database from
   the client and do not fabricate bars.
3. **Zone 6's feed.** `WI-0095` is the read route for recorded turns. Building it is what makes the drawer worth opening;
   leaving it keeps the empty state. Either is honest — inventing a summary is not (`DEC-036`, `DEC-057`).
4. **Render evidence.** `WI-0096` records that this project has no component-render assertion. If the wave wants its zones
   proven rather than compiled, the component-test package is the day-one decision; otherwise say in the validation record
   that the evidence is build + unit + host facts.

A dashboard built before this decision is the failure mode `WAVE-1.6` avoided by asking first.

## 3. What already exists

- **The shell**: `PiqMainLayout`, `PiqTopAppBar`, `PiqNavDrawer` (toggles, overlay under 901 px), `PiqBreadcrumbs`,
  slide-out `PiqAgentDrawer` with an empty state, dark palette in `wwwroot/css/app.css`. The shell cascades
  `PiqSessionState` (`<CascadingValue Value="Session" IsFixed="true">`).
- **The Category B components**: `PiqScoreBadge`, `PiqMetricTile`, `PiqHealthGauge`, `PiqStatusTag` — all parameter-driven,
  with the thresholds in `PiqScoreScale` (`HealthyFloor = 75`, `CautionFloor = 50`) and `null` rendering as `Unknown`, never
  `Critical`. Compose the zones from these; do not re-derive a threshold.
- **The client's seam**: `PIQ.Client.Shared` — `PiqApiClient` (signed-in GET helper), `PiqResult<T>` (failure as a value
  with a reason), `PiqClientJson` (name-only enums), `PiqSessionState`, `PiqCredentials`. Add a read method per new route
  rather than calling `HttpClient` from a page.
- **The pattern to copy**: `Pages/Opportunities.razor` and `Pages/CategoryBComponents.razor` — signed-in guard, loading
  state, failure state with the platform's reason, named empty state, and `Dispose` unsubscribing from `Session.Changed`.
- **The route catalogue** (verify before binding): `/api/opportunities`, `/{id}`, `/{id}/metrics`,
  `/{id}/metrics/dimensions`, `/{id}/metrics/assessments`, `/{id}/expectations`, `/{id}/expectations/scenarios`,
  `/{id}/attribution`, `/{id}/forecast-variance`, `/{id}/recalibrations`, `/api/thesis/{opportunityId}`,
  `/api/thesis/{thesisId}/assessments`, `/api/events/metadata`, `/api/notifications`, `/api/memory/search`.
- **API shapes the client already reads**: `OpportunityPage { items, totalCount, skip, take }` and
  `OpportunitySummary { … thesis: { thesisHealthScore, confidenceScore, predictabilityScore, lifecycleState, … } }`.

## 4. Design constraints that bind this wave

1. **The client never computes an analytic number.** A zone renders what the API recorded, including the reason a number is
   absent. A radar vertex is the recorded sub-score at its recorded angle; the composite is the API's, not a client average.
2. **An explanation travels with its fingerprint** (`DEC-036`). If `WI-0095` lands, the drawer shows each explanation with
   the `EvidenceFingerprint` it is attached to; prose is never presented as a source of numbers.
3. **An unavailable dimension is a state, not a zero.** `…/metrics/dimensions` reports `Available`/`Unavailable(reason)`;
   the radar must show the gap (a missing vertex with its reason), and `AvailableDimensionCount` must be visible because a
   2-dimension composite is not a 7-dimension one.
4. **Absences are values** (`DEC-044`): `null` Sharpe, `payloadParsed: false`, `IsAssessable: false`, an empty timeline.
   Each gets a rendering that says so.
5. **Enums travel as names.** `PiqClientJson` refuses integer enums on purpose; if you add a contract, use the same options.
6. **No secret in the bundle.** `PiqApiClient` carries both credentials from `PiqCredentials`; nothing is compiled in.
7. **The origin boundary is configuration** (`DEC-062`). If the client is served from another port, add it to
   `PIQ:Cors:AllowedOrigins` for that environment — never widen to a wildcard.

## 5. Configuration & secrets

Nothing new is expected. If a zone needs a refresh interval or a page size, it is a client constant or an
`appsettings.json` key in `wwwroot` — never a credential. A production browser client's application credential is `WI-0097`
and is not this wave's to solve.

## 6. Environment & verified commands

```powershell
dotnet build PIQ.slnx -c Release                        # 0 warnings, 0 errors   → 2026-11-22

# The build gate needs named pipes; a confined sandbox fails as MSB3883 with "0 errors".
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit           # 375 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration    # 109 passed / 0 failed

dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj            # http://localhost:5100
dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj  # http://localhost:5002
pwsh -File tools/Verify-SessionSeam.ps1                  # 7 checks passed, exit 0
```

The compose group must be up for search, memory and catalog tests: `piq-postgres` (5432), `piq-catalog-mssql` (1434). The
system of record is the **host** SQL Server on 1433. Sign in at `/signin` with `PIQ_LOCAL_DEV_APPLICATION_TOKEN` from
`.env` plus a local identity.

## 7. Traps that have already bitten

1. **`MSB3883 … \\.\pipe\LOCAL\dotnet_…`** — the sandbox denies named pipes and the build reports "0 errors" with no project
   output. Run the gate where the compiler server can open a pipe.
2. **`dotnet test` cannot start the VSTest host** (`Win32Exception (5)`) — use `tools/Run-PiqTests.ps1` (`DEC-050`), and
   build **Debug** first or it reports yesterday's totals.
3. **`@page` is a directive, not a variable.** A render fragment or local variable named `page` inside markup parses as the
   directive and the build fails with `RZ2005`. `WAVE-1.6` hit this; name the model `recorded`, `pageModel`, etc.
4. **Attribute binding of `null`**: `<PiqScoreBadge Score="null" />` is a string, not a null decimal. Use a typed field
   (`private readonly decimal? noScore = null;`) as the preview page does.
5. **`EditorRequired` parameters**: every Category B component requires its `Label`; omitting it is an analyzer warning, and
   warnings are errors here.
6. **Razor nullability**: in an `else` after `else if (item is null)`, the compiler may still treat `item` as nullable in the
   generated class — bind through `else if (item is { } opportunity)`.
7. **A canonical PIQ 05 model must not carry a bare `Id`** (`DEC-006`); name any new client projection for what it
   identifies.
8. **The `dotnet` on PATH is 11.0.100** while the wave records were taken on 10.0.404; there is no `global.json`
   (`WI-0098`). Record the version you actually built with.
9. **A running dev server locks the client's output folder** — stop it before `dotnet build`, or build the API project first.
10. **The agent drawer has no feed yet.** Do not call `POST /api/agents/execute` (it is `501`) and do not write a
    fixture explanation.

## 8. Definition of Done for this wave

`AGENTS.md` §9 and the seam list in §7 there: zero-warning Release build, both suites recorded as numbers, evidence per
work item in `backlog-index.md`, new discoveries as `PROPOSED` items, a validation section for `WAVE-1.17`,
`current-handoff.md` + `handoff-history.md` updated, a kickoff brief for `WAVE-1.18`, and
`pwsh -File tools/Verify-SessionSeam.ps1` exiting 0. Wave-specific: no package added without a recorded sign-off, no
analytic number computed in the client, every absent dimension and empty zone rendered as an absence, and no zone bound to
a route that does not exist.

## 9. First three moves

1. Declare the session, set `WI-0036` `READY`, and take the four day-one decisions in §2 **in writing** before the first
   component (`DEC-063` onward). If the charting package is declined, say which zones ship and which move.
2. Build Zone 1 and Zone 2 from the recorded endpoints using the Category B components; they need no new dependency and they
   prove the page composition the other zones reuse.
3. Then the two blocked zones, in the order the decision allows: `WI-0099` (bars route) before Zone 3, `WI-0095` (turns
   route) before Zone 6. A zone whose route does not exist ships as a named empty state, never as a fixture.
