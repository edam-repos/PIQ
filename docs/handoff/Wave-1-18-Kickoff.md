# WAVE-1.18 Kickoff · Charting Stack — ApexCharts, TradingView, Plotly

**Session**: `Session: Stage-1-Wave-1.18` — one wave, one session (`AGENTS.md` §7).
**Wave**: `WAVE-1.18` · **Items**: `WI-0037`, `WI-0038` · **Entry item**: `WI-0037` (`PROPOSED` → set `READY` when you open).
**Predecessor**: `docs/handoff/Wave-1-17.md` (`WAVE-1.17` closed 2026-11-22: `WI-0036` and `WI-0099` `DONE`, five decisions
recorded, two discoveries logged).
**Baseline handed over (2026-11-22, verified)**: Release **0 warnings / 0 errors** · unit **409 passed / 0 failed** ·
integration **115 passed / 0 failed** · seam **7 checks passed** · SQL Server **47 tables / 7 migrations** (this wave is
expected to add none) · client bundle carries no `.env` value (428 files scanned) · SDK **11.0.100**.

**Read this first, then declare the session and set the entry item `READY`.** This brief is the whole seed — do not rely on
the predecessor session's memory, and do not re-open `WAVE-1.17`.

## 1. Open the session like this

Read, in this order:

1. `AGENTS.md` §2, §4, §6, §7, §9.
2. `docs/project-specifications.md` §7 (presentation layer) and §8.4 (how the client is run).
3. `docs/backlog/backlog-index.md` § *Wave 1.18* (this wave) and § *Wave 1.17* (what was delivered, and the two
   discoveries it left behind).
4. `docs/handoff/Wave-1-17.md` and `docs/validation/validation-index.md` § `WAVE-1.17`.
5. `docs/handoff/decisions-log.md` — `DEC-035`, `DEC-036`, `DEC-042`, `DEC-044`, `DEC-046`, `DEC-061`, `DEC-062`, `DEC-063`,
   `DEC-064`, `DEC-066`, `DEC-067`.
6. The client itself: `src/PIQ.Client.Wasm/Pages/Dashboard.razor`, `Components/PiqRecordedBarSeries.razor`,
   `Components/PiqDimensionRadar.razor`, `Layout/PiqMainLayout.razor`, and `src/PIQ.Client.Shared/` (contracts,
   `PiqChartGeometry`, `PiqApiClient`).

Declare the session in your first answer: `Session: Stage-1-Wave-1.18` · wave range `WAVE-1.18` · item range
`WI-0037`, `WI-0038` · next item `WI-0037`.

## 2. Scope

| WI | Content | What it needs |
| :--- | :--- | :--- |
| `WI-0037` | `PiqPriceChart`: candlesticks, volume, moving averages, return attribution | ApexCharts for Blazor **and** TradingView Lightweight Charts — both unapproved · the bars route exists (`WI-0099`, `DONE`) · **moving averages have no recorded source** (see §3 decision 2) |
| `WI-0038` | Volatility surfaces, correlation matrices, risk heatmaps, scenario distributions | Plotly for Blazor — unapproved · an approved source for the surface inputs |

`WAVE-1.17` deliberately left both items untouched: its chart zones are hand-written SVG over recorded values
(`DEC-063`), and it built the data route (`WI-0099`) so this wave can draw instead of fetch.

**Day-one decisions, before the first component** (`AGENTS.md` §4, precedent `DEC-061`, `DEC-063`):

1. **Packages.** Approve ApexCharts for Blazor, TradingView Lightweight Charts and Plotly — each with its **version**, its
   **licence**, whether it is a Blazor wrapper or a JS-interop surface, and whether the assets are **vendored into
   `wwwroot`** or fetched at run time. A CDN reference is an external runtime dependency and a privacy boundary for a platform
   whose client holds no secret; self-hosting is the default expectation. Record one decision per library, not one for the
   wave. If a library is declined, say which item and which surface move, exactly as `DEC-063` did.
2. **The moving average.** `WI-0037`'s title lists moving averages, and a moving average is **a number the platform did not
   record** — computing it in the browser is the client arithmetic `DEC-035`/`DEC-042` forbid. The honest options are: the
   platform serves a recorded moving-average series (a new read + a recorded-fact decision), the chart draws no moving
   average and says why, or the item is amended to name the source. Decide **before** the chart exists; a line drawn from
   client-side arithmetic is the failure this platform is built to avoid.
3. **What the chart replaces.** The dashboard's `PiqRecordedBarSeries` already draws the recorded closes and volumes. Decide
   whether `PiqPriceChart` replaces it inside zone 3, sits beside it, or becomes the `WAVE-1.18` component the workbenches
   use — and keep the dashboard honest in the interim (no zone may lose its absence state).
4. **Render evidence.** `WI-0096` is still `PROPOSED`. A chart component is exactly what a build and a geometry test cannot
   prove. Decide whether bUnit (or a browser harness) is approved **with** the chart packages, or record again that the
   evidence is build + unit + host facts (`DEC-066`). Do not add the package before the decision is in the log.
5. **Disposal and JS interop.** `WI-0045` established the disposal discipline and `WAVE-1.17` added `PiqAgentDrawerState`;
   chart libraries register JS handlers and DOM nodes. Decide the contract (what is disposed, in what order, and what a
   re-render does) before the first chart instance, so `WAVE-1.20`'s workbenches inherit it.

## 3. What already exists

- **The bars route (`WI-0099`, `DONE`).** `GET /api/opportunities/{opportunityId}/bars?take=` returns recorded sessions
  oldest-first (open, high, low, close, volume) with `totalRecordedBars` and a note when empty. Client method
  `PiqApiClient.GetBarsAsync(opportunityId, take)` and the `OpportunityBarSeries` / `RecordedBar` contracts already bind it.
  **A candlestick needs no new endpoint.**
- **The dashboard (`WI-0036`, `DONE`).** `Pages/Dashboard.razor` at `/dashboard/{opportunityId:guid}`, six zones, each with
  its own loading/failure/absence state. Zone 3 is `Components/PiqRecordedBarSeries.razor`; zone 4 is
  `Components/PiqDimensionRadar.razor`. Both are PIQ's own SVG and may be replaced behind the same inputs.
- **The presentation core.** `PIQ.Client.Shared` (package-free): the API contracts, `PiqClientJson` (name-only enums),
  `PiqApiClient`, `PiqResult`, `PiqCredentials`, `PiqSessionState`, `PiqAgentDrawerState`, `PiqScoreScale`, and the
  unit-tested geometry (`PiqRadarGeometry`, `PiqSeriesGeometry`) plus `PiqTimeline`. Eight read methods exist; add one per new
  route rather than calling `HttpClient` from a component.
- **Category B components** (`WI-0059`): `PiqScoreBadge`, `PiqMetricTile`, `PiqHealthGauge`, `PiqStatusTag`, thresholds once
  in `PiqScoreScale`.
- **The pattern to copy**: `Pages/Dashboard.razor` — signed-in guard, per-zone result, failure with the platform's reason,
  named empty state, `Dispose` unsubscribing from `Session.Changed`.
- **The route catalogue** (verify before binding): `/api/opportunities`, `/{id}`, `/{id}/metrics`, `/{id}/metrics/dimensions`,
  `/{id}/metrics/assessments`, `/{id}/expectations`, `/{id}/expectations/scenarios`, `/{id}/attribution`,
  `/{id}/forecast-variance`, `/{id}/recalibrations`, **`/{id}/bars`**, `/api/thesis/{opportunityId}`,
  `/api/thesis/{thesisId}/assessments`, `/api/events/metadata`, `/api/notifications?opportunityId=`, `/api/memory/search`.

## 4. Design constraints that bind this wave

1. **The client never computes an analytic number.** A candlestick is recorded OHLC; a volume bar is a recorded volume; a
   plotted vertex is a recorded sub-score. A client-side moving average, return series or correlation is a **new** number and
   is forbidden unless the platform records it (§2 decision 2).
2. **Enums travel as names.** `PiqClientJson` refuses integer enums on purpose; any new contract uses the same options.
3. **Every absence is visible** (`DEC-044`): no bars → the platform's note; an unavailable dimension → a gap with its reason;
   a null Sharpe → "not measured", never `0`.
4. **No secret in the bundle.** The application token and the bearer token are typed at sign-in and held in memory
   (`DEC-062`). A chart library's own configuration must carry no credential.
5. **The origin boundary is configuration** (`DEC-062`): a new port goes into `PIQ:Cors:AllowedOrigins` for that
   environment — never a wildcard. A **CDN** would be a second origin boundary; prefer vendored assets.
6. **Dispose what you subscribe to** (`WI-0045`): every chart instance, JS handler and event subscription is released in
   `Dispose`, and a disposed container publishes nothing.
7. **Do not call `POST /api/agents/execute`** (it is `501`) and do not invent an explanation.

## 5. Configuration & secrets

Nothing secret is expected. Chart asset paths, page sizes and refresh intervals are client constants or `wwwroot/appsettings.json`
keys (`PiqApi:BaseAddress` is currently the only one). A production browser client's application credential is still `WI-0097`.

## 6. Environment & verified commands

```powershell
dotnet build PIQ.slnx -c Release                        # 0 warnings, 0 errors   → 2026-11-22

# The build gate needs named pipes; a confined sandbox fails as MSB3883 with "0 errors".
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit           # 409 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration    # 115 passed / 0 failed

dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj            # http://localhost:5100
dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj  # http://localhost:5002
pwsh -File tools/Verify-SessionSeam.ps1                  # 7 checks passed, exit 0
```

The compose group must be up for search, memory and catalog tests: `piq-postgres` (5432), `piq-catalog-mssql` (1434). The
system of record is the **host** SQL Server on 1433. Sign in at `/signin` with `PIQ_LOCAL_DEV_APPLICATION_TOKEN` from
`.env` plus a local identity. A dashboard deep link is served by the SPA fallback (`/dashboard/{id}` → **200**).

## 7. Traps that have already bitten

1. **`MSB3883 … \\.\pipe\LOCAL\dotnet_…`** — or, in the sandbox, `MSBuild server unavailable` followed by
   `Build FAILED … 0 Error(s)` with no project output. Run the gate where the compiler server can open a pipe (`WAVE-1.17`
   hit this again).
2. **`dotnet test` cannot start the VSTest host** (`Win32Exception (5)`) — use `tools/Run-PiqTests.ps1` (`DEC-050`), and
   build **Debug** first or it reports yesterday's totals.
3. **`@page` is a directive, not a variable** (`RZ2005`): name a model `recorded`, `pageModel`, etc.
4. **`<text>` is Razor's markup pseudo-element** (`RZ1023`): an SVG `<text>` element written directly in a component fails to
   compile. `PiqDimensionRadar` emits its label layer as escaped `MarkupString`; copy that or use `<foreignObject>`.
5. **Attribute binding of `null`**: `<PiqScoreBadge Score="null" />` is a string, not a null decimal. Use a typed field.
6. **`EditorRequired` parameters**: every Category B component requires its `Label`; omitting it is an analyzer warning, and
   warnings are errors here.
7. **Razor nullability**: in an `else` after `else if (item is null)` the generated class may still treat `item` as nullable —
   bind through `else if (item is { } value)`, and capture a nullable parameter into a local before a lambda.
8. **`PiqSessionState.SelectOpportunity` publishes on every call** (`WI-0100`): a page that selects what it loaded while
   subscribed to `Changed` reloads forever (`Pages/OpportunityDetail.razor` does exactly that today). Select **only** in
   response to a user action, or fix the container first.
9. **A canonical PIQ 05 model must not carry a bare `Id`** (`DEC-006`); name any new client projection for what it identifies.
10. **The `dotnet` on PATH is 11.0.100** while older wave records were taken on 10.0.404; there is no `global.json`
    (`WI-0098`). Record the version you actually built with.
11. **A running dev server locks the client's output folder** — stop it before `dotnet build`, or build the API project first.
12. **The client bundle publishes `PIQ.Domain`** (`PIQ.Domain.*.wasm`, ~327 KB, `WI-0101`) so two enums can travel as names.
    Adding a domain type to a client contract grows it; measure before and after if you touch the reference.

## 8. Definition of Done for this wave

`AGENTS.md` §9 and the seam list in §7 there: zero-warning Release build, both suites recorded as numbers, evidence per work
item in `backlog-index.md`, new discoveries as `PROPOSED` items, a validation section for `WAVE-1.18`, `current-handoff.md` +
`handoff-history.md` updated, a kickoff brief for `WAVE-1.19`, and `pwsh -File tools/Verify-SessionSeam.ps1` exiting 0.
Wave-specific: every package added has a recorded sign-off naming its version and licence; no analytic number is computed in
the client (including moving averages); every chart has a named empty state; every JS interop surface is disposed; and the
bundle's secret scan stays clean.

## 9. First three moves

1. Declare the session, set `WI-0037` `READY`, and take the five decisions in §2 **in writing** (`DEC-068` onward) before the
   first component — including the moving-average question, which decides what `PiqPriceChart` is allowed to draw.
2. Build `PiqPriceChart` from `GET …/bars` for the recorded candlesticks and volume, disposing its JS surface, and render it
   beside or inside the dashboard's zone 3 without losing the recorded panel's absence state.
3. Then `WI-0038` — and if the Plotly surfaces need data no route serves, log that as a `PROPOSED` item rather than
   fabricating a source, exactly as `WI-0099` was logged and then built.
