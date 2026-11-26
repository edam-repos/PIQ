# PIQ Current Handoff

*Single entry point for resuming work. Updated at the end of every session.*

**Commit practice.** The agent commits its own verified work as part of each increment — build 0/0, both suites green, seam passing, and a message naming the work item (`DEC-048`, `AGENTS.md` §4). `git push`, history rewrites and schema drops still need a human decision. If `git status` is dirty at a handoff, treat that as a defect in the handoff, not as pending approval.

| Field | Value |
| :--- | :--- |
| **Session** | `Session: Stage-1-Wave-1.19` |
| **Wave range covered** | `WAVE-1.19` — one work item (`WI-0039`); the recorded thesis map: assumptions grouped by their recorded validation status, plus the recorded event flow, drawn by a vendored Mermaid engine. Package, no migration, no new route |
| **Work-item range** | `WI-0039`; discoveries `WI-0109`, `WI-0110`, `WI-0111` logged `PROPOSED` |
| **Wave status** | `DONE` — `WAVE-1.19` closed 2026-11-26; `WAVE-1.20` (analyst workbenches) is the next session |
| **Last updated** | 2026-11-26 |
| **Completed in this session** | `WI-0039` the recorded thesis map (Mermaid 12.3.0 MIT, vendored and lazily loaded, one hand-written module, two pure payload builders, one page) · six decisions before the first edit (`DEC-083` … `DEC-088`) · 24 new unit facts · publish **232 files / 45 840 825 B** · secret scan **0 hits** |
| **Next work item** | `WI-0040` (`PROPOSED` → set `READY`) — in a **new** session (`Session: Stage-1-Wave-1.20`, workbenches 1–4: `WI-0040`, `WI-0044`); open with `docs/handoff/Wave-1-20-Kickoff.md`. Order recorded in `DEC-073`: `1.22` → `1.19` → `1.20` |

---

## 1. State of the Delivery

| WI | Title | Status | Evidence |
| :--- | :--- | :--- | :--- |
| `WI-0039` | Mermaid: living-thesis assumption trees and event flow | `DONE` (amended: a recorded status grouping, not a dependency tree) | **The package** (`DEC-083`): Mermaid **12.3.0** (MIT) vendored at `wwwroot/js/vendor/mermaid.min.js` (**5 537 838 B**, SHA-256 in the decision) with its licence, driven by `wwwroot/js/piq-mermaid.js` (**9 213 B**, four exports) and **loaded lazily** from this origin by a same-origin `<script>` on first use — no CDN and no shell tag, so the dashboard pays nothing for it. **The tree question** (`DEC-084`): `PiqThesisDiagram` groups the recorded assumptions by their recorded `ValidationStatus` in `AssumptionValidationStatus.All`'s order and emits **only** root→group edges labelled with the recorded status and count; the source is composed in C# by a tested builder with a tested escaper and the library's SVG is inserted by the module, so no diagram travels as `MarkupString`. **The colour** (`DEC-085`): `PiqScoreScale.ToneFor(confidence)` when `LastEvaluatedDate` is recorded, `Unknown` otherwise — never red for an unmeasured assumption (`DEC-044`). **The flow** (`DEC-086`): only `EventRecalibration.TriggerEventId` (trigger) and `ImpactedAssumptionIdsJson` (implicated), no event→expectation edge because no row records one; the drawing is bounded to the six most recent recalibrations. **The page** (`DEC-087`): `/thesis-map/{id}` carries both diagrams, linked from zone 2 and the header, reading two existing routes. **Evidence** (`DEC-088`): 17 payload + 7 interop-contract facts, a stubbed-engine Node smoke (`render → zoom → clamp → reset → dispose ×2`), host facts (engine **200 / 5 537 838 B**, module **200 / 9 213 B**, deep link **200**), publish **232 files / 45 840 825 B**, secret scan **0 hits**; see `docs/validation/validation-index.md` § `WAVE-1.19` |
| `WI-0109` | The assumption dependency the thesis map cannot draw | `PROPOSED` | `Assumption` is a flat row with no parent/child link, so `WI-0039` groups by recorded status. A dependency tree needs a recorded edge, a migration and a **Significant**-tier `GO` (`DEC-084`) |
| `WI-0110` | Record the event-to-expectation link, or record that the platform has none | `PROPOSED` | `ExpectationRecord` carries no event identifier and `EventRecalibration` carries no expectation identifier, so the flow draws two legs and names the third (`DEC-086`) |
| `WI-0111` | The vendored Mermaid distribution is 5.28 MB (1.13 MB brotli) for two diagram types | `PROPOSED` | `DEC-083` ships the full UMD build lazily; a trimmed build needs a bundler in the delivery chain or a committed artifact |

Full evidence record: `docs/validation/validation-index.md` (`WAVE-1.19` section). Wave closure: `docs/handoff/Wave-1-19.md`.
Decisions taken: `DEC-083` … `DEC-088` in `docs/handoff/decisions-log.md`; discoveries `WI-0109`, `WI-0110`, `WI-0111`.

## 2. Verification Commands

```powershell
dotnet --version                                 # 11.0.100 — pinned by global.json (DEC-077)
dotnet build PIQ.slnx -c Release                 # 0 warnings, 0 errors                    → verified 2026-11-26

# A build server is not required. If a sandbox denies the pipes the default build servers use, the whole solution
# builds in-process — `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` (verified
# 0/0 on 11.0.100, 2026-11-26). A denied pipe otherwise shows up as MSB3883 or as
# "Build FAILED … 0 Error(s)" with no project output.
# `dotnet test` CANNOT start the VSTest host (Win32Exception (5) at Process.GetOrOpenProcessHandle — a process-handle
# denial, not a pipe); the supported gate is tools/Run-PiqTests.ps1 (WI-0073, DEC-050), which runs the tests in-process.
# It executes tests/<Suite>/bin/Debug/net10.0, so BUILD DEBUG FIRST and read the printed build timestamp — a green
# Release build plus a stale Debug folder reports yesterday's numbers.
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 475 passed / 0 failed → verified
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 121 passed / 0 failed → verified

dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj       # http://localhost:5100 (Development)
dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj   # http://localhost:5002
pwsh -File tools/Verify-SessionSeam.ps1                     # 7 checks passed, exit 0
```

The client reads its API address from `wwwroot/appsettings.json` (`PiqApi:BaseAddress`); the API allows
`http://localhost:5002` through `PIQ:Cors:AllowedOrigins` in `appsettings.Development.json` and logs the allowed origins at
startup. Sign in with the application token from `.env` (`PIQ_LOCAL_DEV_APPLICATION_TOKEN`) plus a local identity
(`analyst` / `pm` / `admin` and their `PIQ_DEV_*_PASSWORD` values). Nothing in the bundle carries a secret — verified after
this wave by scanning all **232** published `wwwroot` files for each of the 9 non-trivial `.env` values (0 hits). The two
chart packages load their engines from this application's own origin (`_content/…`), the vendored candlestick library is
served from `js/vendor/`, the vendored Mermaid engine is fetched lazily from `js/vendor/mermaid.min.js` on the diagram page
only, and no chart or diagram asset comes from a CDN. Deep links are answered by the SPA fallback:
`/dashboard/{id}` **200**, `/surfaces/{id}` **200**, `/thesis-map/{id}` **200**, `/opportunities/{id}` **200**.

Database (SQL Server, integrated security, `PIQ_SystemOfRecord` — **47 tables, 8 applied migrations**; this wave added
none). The standing "7 migrations" figure was one behind and is corrected here and in `WAVE-1.22`'s validation section;
`WI-0108` carries the reconciliation of the older records:

```powershell
dotnet ef migrations list   --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
dotnet ef database update   --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
sqlcmd -S localhost -d PIQ_SystemOfRecord -E -h -1 -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.tables;"
# Do NOT pass a `sa` password: the local system of record accepts no SQL login ("Login failed for user 'sa'").
```

Search engine and memory (PostgreSQL 17 container, `piq_digital_memory`) — **required by the integration tests**:

```bash
docker compose up -d                     # postgres + catalog-mssql + one-shot PIQ_Catalog init
Get-Content src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql -Raw |
  docker exec -i piq-postgres psql -U postgres -d piq_digital_memory -v ON_ERROR_STOP=1
# The script is idempotent and also creates memory_records and piq_search_memory (WI-0033).
```

The intelligence and agent surfaces, end to end (Development, `analyst` for reads, `pm` for writes):

```bash
curl -s ... /api/opportunities/{id}/metrics                          # live score, nothing persisted
curl -s -X POST ... /api/opportunities/{id}/metrics/assessments      # Analytics.Execute: persist scores + evidence
curl -s ... /api/opportunities/{id}/metrics/dimensions               # seven sub-scores + AvailableDimensionCount
curl -s ".../api/opportunities/{id}/bars?take=250&window=50"         # recorded sessions + platform MA-50 line (WI-0102)
curl -s ... /api/opportunities/{id}/option-chain                     # recorded contracts + Greeks (WI-0038)
curl -s ... /api/opportunities/{id}/attribution                      # latest + history (read by WI-0037)
curl -s ... /api/opportunities/{id}/expectations                     # governance state
curl -s -X POST ... /api/opportunities/{id}/expectations             # Thesis.Modify: record the measure
curl -s -X POST ... /api/opportunities/{id}/expectations/{eid}/outcome   # Thesis.Modify: record what happened
curl -s ... /api/events/metadata?opportunityId={id}                  # jsonb rows, per opportunity
curl -s -X POST ... /api/events/{eventId}/recalibrate                # Analytics.Execute: four-step pipeline
curl -s ".../api/notifications?opportunityId={id}&take=20"           # Opportunity.Read: scoped (DEC-067)
curl -s -X POST ... /api/memory/records                              # Thesis.Modify: write down a lesson
curl -s ".../api/memory/search?q=covered+call&take=10"               # Opportunity.Read: tsvector over memory + facts
curl -s ... /api/opportunities/{id}/forecast-variance                # Analytics.Execute: what the forecast got right
curl -s -X POST ... /api/opportunities/{id}/forecast-variance/calibration   # records the learning log in DIM
```

## 3. What Exists Now

```
PIQ.slnx · global.json (SDK 11.0.100 / latestPatch, DEC-077) · Directory.Build.props (C# 13, nullable,
                          warnings-as-errors) · compose.yaml · .env.example
src/PIQ.Domain/          Models (28 canonical files) · Security · Connectors
                         Interfaces (… IOpportunityBarRepository, IOptionChainRepository)
                         Analytics/ (… RecordedBarSeries, RecordedOptionChain, ForecastVarianceCalculator,
                                     MovingAverageSeries (WI-0102: calculator, window bounds, point + evidence))
src/PIQ.Client.Shared/   package-free (DEC-061): Opportunity/Thesis/Metrics/Expectation/Event/Bar/Attribution/
                         OptionChain contracts, PiqClientJson (camelCase + name-only enums), PiqApiClient
                         (12 read methods), PiqResult, PiqCredentials, PiqSessionState (publishes only on a real
                         change, DEC-074/075), PiqAgentDrawerState, PiqScoreScale/PiqScoreTone, PiqChartGeometry
                         (radar + series), PiqChartPayloads (candles, moving-average line, attribution breakdown,
                         surface grid), PiqDiagramPayloads (WI-0039: the thesis status grouping + the recorded event
                         flow, with the label escaper and the four tone classes), PiqTimeline, PiqDimensionLabels
src/PIQ.AgentEngine/     Model/ · Channels/ · Audit/ · Guardrails/ · Roles/ · Tools/ · Runtime/ · AddPiqAgentEngine
src/PIQ.Infrastructure/  Security/ · Persistence/ (SqlServerDbContext, 23 entity configurations, 8 migrations,
                                     WI-0108), Repositories/ …
                                     OpportunityBarRepository, OptionChainRepository)
                         Search/ · Catalog/ · Configuration/ · Connectors/
src/PIQ.Application/     AddPiqApplication · Opportunities/ · Financials/ · Thesis/ · Scheduling/ · Analytics/ · Memory/
                         Analytics/OpportunityBarService (WI-0099, WI-0102: reads take + window - 1, serves the MA
                         section) · OptionChainService (WI-0038)
src/PIQ.WebAPI/          Program.cs (security, CORS policy, persistence, agents, search, catalog, connectors,
                                     scheduler) · Security/ · Contracts/ · Scheduling/
                         Endpoints/ (Opportunity, Thesis, Analytics, Attribution, Expectation, EventIntelligence,
                                    Memory, ForecastVariance, BarSeries, OptionChain)
src/PIQ.Client.Wasm/     Layout/ · Shared/ (top bar, nav drawer, breadcrumbs, agent drawer)
                         Components/ (PiqScoreBadge, PiqMetricTile, PiqHealthGauge, PiqStatusTag,
                                      PiqDimensionRadar, PiqRecordedBarSeries, PiqEventTimeline,
                                      PiqPriceChart (candles + volume + the served MA line), PiqReturnAttribution,
                                      PiqRiskSurfaces, PiqMermaidDiagram (WI-0039: a diagram, zoom, a named fallback))
                         Pages/ (Opportunities, OpportunityDetail, Dashboard, RiskSurfaces, ThesisMap,
                                 CategoryBComponents, SignIn, NotFound)
                         wwwroot/js/piq-price-chart.js (the candlestick interop: 4 exports,
                                                       candles + the served line; DEC-082)
                         wwwroot/js/piq-mermaid.js (the diagram interop: 4 exports, a lazily loaded engine,
                                                    zoom, dispose; DEC-083, DEC-088)
                         wwwroot/js/vendor/lightweight-charts(.LICENSE) · wwwroot/js/vendor/mermaid.min.js(.LICENSE)
                         wwwroot/appsettings.json holds the API base address only; css/app.css carries the
                         zone grid, the chart canvases and the diagram canvas
                         PIQ.Client.Wasm.csproj carries the chart-asset trim (DEC-076)
tests/PIQ.UnitTests/     475 tests (129 client facts: score scale, contracts, api client, session state,
                                      drawer state, radar/series geometry, timeline, chart payloads, interop contract,
                                      chart bundle trim, diagram payloads, mermaid interop contract)
tests/PIQ.IntegrationTests/ 121 tests (7 bars-route incl. the moving-average facts, 6 CORS, 4 option-chain-route,
                                      1 scoped-notification)
docs/architecture/       PIQ-02 (×2), PIQ-04, PIQ-05, PIQ-06, PIQ-07
tools/                   Verify-SessionSeam.ps1 · Run-PiqTests.ps1 (the gate; DEC-050) · piq-test-runner/
docs/handoff/            Wave-1-1 … Wave-1-7, Wave-1-10 … Wave-1-19, Wave-1-21, Wave-1-22 closures;
                         Wave-1-2 … Wave-1-6, Wave-1-17 … Wave-1-20 and Wave-1-21, Wave-1-22 Kickoffs;
                         decisions-log.md (DEC-001 … DEC-088)
```

## 4. Deliberate Scaffold Behaviour (do not mistake for a defect)

- **The client has no data of its own.** Every number on screen came from the API; an empty list is rendered as a named
  empty state, and a failed call as its own reason. There are no fixtures, no samples and no client-side scores.
- **The moving average is a platform number, and only one.** `GET …/bars` serves `window` (default 50, clamped 2…200),
  `label` (`MA-50`), `sessionsRead`, `computablePoints`, the points with their window and evidence digest, and a note.
  `PiqPriceChart` draws that series and prints that label; it derives no window, no name and no value. The first
  `window - 1` sessions have **no point** — a gap in the line, never a zero — and a short history is a stated absence
  (`DEC-079`, `DEC-080`). One window per read: a chart that wants two asks for a read-shape change, not a client change.
- **The selection publishes on a real change only** (`DEC-074`, `DEC-075`). `SelectOpportunity` compares
  `(OpportunityId, Symbol)` and raises `Changed` only when the pair moves, so a page that selects the opportunity it just
  loaded reads once more and then stops. The shell, breadcrumbs and drawer still hear every real change; nothing about
  the event was silenced.
- **No other chart line is computed in the browser** (`DEC-035`). The attribution chart draws three recorded columns and
  the platform's recorded total; the surfaces plot recorded implied volatility and Greeks at recorded strikes and
  expirations. There is no return series, no volatility, no correlation and no simulation in the client, and each
  absence says why. Correlation (`WI-0103`) and a simulated distribution (`WI-0104`) stay `PROPOSED`.
- **A cell the option chain does not cover is empty.** `PiqSurfaceGrid` leaves it `null` — no zero, no interpolation — and
  two recorded contracts in one cell plot the last one and are counted.
- **Zone 3 is not "real-time".** It shows the **latest recorded close** with its session, because the platform holds no live
  quote (`DEC-038`, `WI-0071`). When the vendored chart library or the interop cannot load, zone 3 falls back to the
  recorded SVG panel with a sentence naming the reason (`DEC-071`) — it never shows an empty box. The fallback panel
  draws the recorded closes only; the served line is a chart-library series.
- **`/surfaces/{id}` shows the platform's empty-chain note on a real opportunity.** `OptionContracts` has no ingestion path
  yet, so the volatility surface and the Greeks heatmap render their absence until options ingestion lands. The read is a
  correct read over a table that is currently empty.
- **Zone 6 is empty on purpose.** `POST /api/agents/execute` answers **501**, `WI-0092` is the hosted loop, turns live only in
  an in-process sink and no route lists them (`WI-0095`). The drawer says so rather than inventing an explanation.
- **Sign-in needs two credentials.** `PIQ:Security:RequireApplicationToken` is `true` in every environment, so the gateway
  wants the application token *and* the bearer token; the client asks for the application token at `/signin` and keeps it in
  memory. A deployment cannot fix that by compiling the token in — see `WI-0097`.
- **A browser refresh signs you out**, by design: nothing is written to `localStorage` or a cookie.
- **CORS is empty by default.** `appsettings.json` ships `PIQ:Cors:AllowedOrigins: []`; only Development names
  `http://localhost:5002`. An unlisted origin gets no `Access-Control-Allow-Origin` and the browser reports a network error,
  which is why the allowed origins are logged at startup.
- **`/components` is a component preview, not the dashboard.** The dashboard is `/dashboard/{id}`.
- **The thesis map is a grouping, not a dependency tree.** `/thesis-map/{id}` draws the recorded assumptions grouped by
  their recorded validation status, plus the recorded event flow; the platform records no parent/child link, so the diagram
  has no dependency edge and says so in its caption and `accDescr` (`DEC-084`, `WI-0109`). The flow has two recorded legs
  and no event→expectation arrow, because no row records one (`DEC-086`, `WI-0110`). The workbench surfaces do not exist
  yet: `WI-0040` and `WI-0044` are `PROPOSED` in `WAVE-1.20`, and the nav drawer names them rather than linking nowhere.
- **The Mermaid engine is lazily loaded.** `js/piq-mermaid.js` appends the same-origin
  `<script src="js/vendor/mermaid.min.js">` the first time a diagram renders, so only `/thesis-map/{id}` pays its
  **1 188 818 B** brotli download; the dashboard pays nothing and `index.html` has no Mermaid tag (`DEC-083`). Its labels
  are HTML entities that decode because the module initialises `htmlLabels: true` — change one and the other must change.
- **The chart packages now publish only what the client can load** (`DEC-076`). The publish is **232 files /
  45 840 825 B (43.72 MB)** measured as every file under `wwwroot`, `.br`/`.gz` included — up from 225 / 37 402 706 by the
  diagram stack (`WAVE-1.19`); `plotly-basic`, the 49 ApexCharts locale files and the Ignite UI add-on are excluded by a
  `StaticWebAsset` removal in `PIQ.Client.Wasm.csproj`, and the engines the charts and diagrams load are untouched.
  Restoring one of them is a decision, not a config flip — `PiqChartBundleTrimTests` fails if an exclusion disappears.
- **The SDK is pinned.** `global.json` fixes the **11.0.1xx** band; a machine without it fails with *"A compatible .NET SDK
  was not found."*, which is the pin working, not a broken checkout (`DEC-077`).
- **`GET …/bars` applies its `take` to the newest sessions**, so a chart always reads the most recent window; the total
  recorded count travels beside the page. Its moving-average read reaches `window - 1` sessions further back than it
  draws, and `sessionsRead` says how far (`DEC-080`, trap 1 of `WAVE-1.22`). `GET …/option-chain` is bounded at 5 000
  recorded contracts and ordered by expiration, then strike, then option type.
- API behaviours unchanged from earlier waves (all still true): `GET /api/opportunities` answers real rows; `…/metrics` is a
  live read and writes nothing; an unavailable MOIF dimension is absent and `AvailableDimensionCount` says how many were
  scored; `…/expectations` answers `IsAssessable = false` when nothing is recorded; `SharpeRatio: null` is an absence, not
  zero; the two event tables keep two routes (`WI-0086`); `…/forecast-variance/calibration` answers `409` when nothing can
  be judged; `GET /api/memory/search` answers an empty result with a note; the scheduler is off in `appsettings.json` and on
  in Development.

## 5. Next Steps

`WAVE-1.19` is closed. **Do not extend this session** — per `AGENTS.md` §7, open a new session and seed it with `AGENTS.md`,
`project-specifications.md`, the backlog's `Wave 1.20` section, `Wave-1-19.md`, `decisions-log.md`
(`DEC-061`, `DEC-068` … `DEC-088`) and `Wave-1-20-Kickoff.md`.

1. **`WAVE-1.20`** (`Session: Stage-1-Wave-1.20`) — analyst workbenches 1–4, entry item `WI-0040`, second item `WI-0044`,
   seed `Wave-1-20-Kickoff.md`. Its day-one decision is `DEC-061`'s open component-system question, plus what "editor" means
   while the client is read-only. That is the last wave of the current stage's delivery order (`DEC-073`).
2. **Carry-over candidates** — `WI-0109` (the recorded assumption dependency the map cannot draw), `WI-0110` (the recorded
   event→expectation link, or a decision that the platform has none), `WI-0111` (a trimmed Mermaid build), `WI-0108` (the
   stale migration count across older records), `WI-0106` (the 5.08 MB Plotly wrapper assembly), `WI-0107` (the README's
   stale delivery state and test command), `WI-0103` (a recorded correlation),
   `WI-0101` (the domain assembly in the bundle), `WI-0096` (component-render assertions), `WI-0095` (recorded turns),
   `WI-0097` (how a deployed browser client obtains an application credential), `WI-0104` (simulate a distribution, or
   decline it), `WI-0091`, `WI-0092`, `WI-0093`, `WI-0094`, `WI-0082`, `WI-0084`, `WI-0087`, `WI-0088`, `WI-0090`,
   `WI-0071`–`WI-0072`, `WI-0074` and `WI-0041`–`WI-0043`.
3. **Deferred, not scheduled** — a real Entra ID tenant (`DEC-017`), the PIQ 07 §6 stock-price prediction request (`WI-0068`,
   a Level-1 decision), the agent runtime (`DEC-046`), and the rest of the presentation stack (MudBlazor, Tailwind, bUnit).
   Mermaid is `WAVE-1.19`'s recorded decision (`DEC-083`); the component system is `WAVE-1.20`'s.

## 6. Open Risks & Dependencies

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| The default `dotnet build` uses out-of-process helpers (MSBuild server, `VBCSCompiler`, MSBuild worker nodes above `/m:1`) that talk over named pipes, which a confined sandbox can deny | The failure surfaces as `MSB3883` or as "Build FAILED … 0 Error(s)" with no diagnostic | No server is required: `dotnet build … --disable-build-servers -m:1 -nodeReuse:false` builds the whole solution in-process — verified **0 warnings / 0 errors** on 11.0.100 (2026-11-26). Otherwise run the gate where pipes are permitted |
| `dotnet test` cannot start the VSTest host (`Win32Exception (5)` at `Process.GetOrOpenProcessHandle` — a process-handle denial, **not** a pipe) | VSTest aborts before running a single test | `tools/Run-PiqTests.ps1` runs the tests in-process (`DEC-050`); it runs **Debug** output, so build Debug first and read the printed build time |
| The client's "the charts and diagrams render" claim rests on build + payload + interop + host facts and a stubbed Node smoke, not a browser | A rendering defect would not be caught by the suite (no browser instrument) | `WI-0096` (a component-test package) is the recorded route; the served-asset, deep-link, trim and secret-scan checks are the current evidence (`DEC-066`, `DEC-088`) |
| The vendored Mermaid engine is **5 537 838 B** raw / **1 188 818 B** brotli | The diagram page downloads ~1.13 MB before it draws; the 232-file publish grew by 8.4 MB | Intended and measured (`DEC-083`): the engine is loaded lazily on the diagram page only. `WI-0111` records a trimmed build as the way to a smaller one |
| The diagram's escaping is coupled to one engine setting (`htmlLabels: true`) | A Mermaid upgrade that changed the label path could print entities literally | The initialisation is pinned by an interop fact; change the escaper and the setting together (`DEC-083`, `WAVE-1.19`'s limit) |
| The moving average is recomputed, so a corrected bar moves the line and its digest on the next read | An analyst comparing two reads sees a different number | Intended (`DEC-078`): the number is the platform's arithmetic over today's record, and the digest changes with the evidence. A durable line is a migration and a **Significant**-tier decision |
| The line covers one window per read | A second window needs a read-shape change | Intended (`DEC-079`); the label is already served, so the change is the section's shape, not the arithmetic |
| The migration count in older validation sections says 7 where the database has 8 | An older record can be read as describing a different schema | `WI-0108` (`PROPOSED`) reconciles the historical sections; this baseline and `WAVE-1.19`'s section carry the measured 8 with the command |
| `OptionContracts` has no ingestion path | `/surfaces/{id}` shows the empty-chain note on a real opportunity, and Workbench 3 has no real chain to explore | The read is correct over an empty table; options ingestion is a separate item (not yet logged — log it when a wave needs a real chain) |
| The Plotly wrapper assembly is **5 082 393 B** (852 728 brotli) of the client — larger than the engine it wraps | Every analyst downloads ~0.85 MB compressed so three trace types can be declared in C# | `WI-0106` (`PROPOSED`): a `DEC-069`-style interop module, or a recorded decision to keep the wrapper |
| The chart trim is an exclusion of package assets by name | A package upgrade that renames a file restores the weight without failing the build | `PiqChartBundleTrimTests` fails when an exclusion disappears; re-measure at the next wave that touches the chart stack (`DEC-076`) |
| No recorded correlation or simulation | The two `WI-0038` surfaces that would imply one are absent | Logged as `WI-0103` and `WI-0104`; the recorded bands are drawn instead, labelled as recorded bands |
| No recorded assumption dependency and no recorded event→expectation link | The thesis map groups by status and draws two flow legs; a dependency tree and an expectation arrow are not drawn | Logged as `WI-0109` and `WI-0110`; the diagrams say what they cannot draw (`DEC-084`, `DEC-086`) |
| A deployed browser client cannot hold the application token | The sign-in form asks an analyst for a shared secret | `WI-0097`: BFF, a gateway that separates the credential kinds, or Entra ID client credentials |
| CORS allow-list is configuration | A new client origin fails as a browser network error | `PIQ:Cors:AllowedOrigins` is logged at startup; `ClientCorsTests` pin allow/deny behaviour |
| The SDK pin refuses a machine without an 11.0.1xx SDK | A new checkout fails loudly instead of building on 10.x | Intended (`DEC-077`): install the band, or record a decision to move the pin — do not delete `global.json` |
| No agent runtime is approved (`DEC-046` open) | A real model cannot be called | The seam, channels, roles, guardrail and audit row are complete and proven against the deterministic stub |
| Nothing runs a role's turn loop in the host (`WI-0092`) | The engine is composed but idle; `POST /api/agents/execute` is still 501 | The dispatcher is a sequence a hosted service can drive; turns are not durable either (`WI-0095`) |
| Nothing bounds a role's turn *rate* (`WI-0091`) | A real provider would be billed per turn with no ceiling | Queue size is bounded; the rate budget is the next gap before a provider is added |
| Agent identities hold `Analytics.Execute` (`WI-0094`) | The identity layer authorizes a score write the tool boundary refuses | The tool surface refuses it and a test proves the refusal |
| The bundle publishes `PIQ.Domain` (`WI-0101`) | ~328 KB plus a `.pdb` downloaded so two enums can be named; a client contract is coupled to a domain change | Logged; either client-side enums or a recorded rationale |
| A memory record outlives its opportunity (`DEC-059`) | An `OpportunityId` may name a row that no longer exists | Intended: the symbol travels with the record |
| The PostgreSQL script must be re-applied after a schema change | A host without `memory_records` cannot record a lesson | Idempotent script, documented in §2 |
| Notifications have no recipient (`WI-0087`) | Every user sees every notification | Logged; single-tenant scope would need a recorded decision. The opportunity filter is a scope, not a recipient |
| Edam is patched in place (`DEC-014`) | An upstream upgrade drops streaming | Re-apply the recorded edits or upstream them; the catalog suite is the check |
| Hangfire's serializer is Newtonsoft, pinned at 13.0.4 (`DEC-019`) | Dropping the pin reintroduces `NU1903` | The pin carries a comment naming the decision |

## 7. Discovered Items Logged, Not Executed

`WAVE-1.19` logged three `PROPOSED` items and absorbed nothing else. **`WI-0109`** — the assumption dependency the thesis
map cannot draw: `Assumption` is a flat row, so a dependency tree needs a recorded parent/child column (or an edge table), a
migration and a **Significant**-tier decision. **`WI-0110`** — the event→expectation link: `ExpectationRecord` carries no
event identifier and `EventRecalibration` carries no expectation identifier, so the flow draws two recorded legs and names
the third; either record the link or record that the platform does not model it. **`WI-0111`** — the vendored Mermaid
distribution is **5 537 838 B** (**1 188 818 B** brotli) for two diagram types; a trimmed build needs a bundler in the
delivery chain or a committed artifact, and this wave chose the full distribution and measured the cost. Still `PROPOSED`
from earlier waves: `WI-0108`, `WI-0106`, `WI-0107`, `WI-0103`, `WI-0104`, `WI-0101`, `WI-0096`, `WI-0095`, `WI-0097`,
`WI-0091`, `WI-0092`, `WI-0093`, `WI-0094`, `WI-0071`, `WI-0072`, `WI-0074`, `WI-0082`, `WI-0084`, `WI-0087`, `WI-0088`,
`WI-0090` and the older `WI-0041`–`WI-0043`. See `docs/backlog/backlog-index.md`.
