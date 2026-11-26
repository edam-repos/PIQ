# PIQ Current Handoff

*Single entry point for resuming work. Updated at the end of every session.*

**Commit practice.** The agent commits its own verified work as part of each increment — build 0/0, both suites green, seam
passing, and a message naming the work item (`DEC-048`, `AGENTS.md` §4). `git push`, history rewrites and schema drops still
need a human decision. If `git status` is dirty at a handoff, treat that as a defect in the handoff, not as pending approval.

| Field | Value |
| :--- | :--- |
| **Session** | `Session: Stage-1-Wave-1.20` |
| **Wave range covered** | `WAVE-1.20` — one wave, two work items grouped by decision, not by accident: `WI-0040` and `WI-0044` are the same act (composing the shell, the Category B components and the approved charts into four screens) |
| **Work-item range** | `WI-0040`, `WI-0044`; discoveries `WI-0112`, `WI-0113`, `WI-0114`, `WI-0115` logged `PROPOSED` |
| **Wave status** | `DONE` — `WAVE-1.20` closed 2026-11-26. **It was the last wave of Stage 1's delivery order (`DEC-073`); Stage 1 is complete and Stage 2 (`WAVE-2.1–2.4`) is `DEFERRED`** |
| **Last updated** | 2026-11-26 |
| **Completed in this session** | Four analyst workbenches (`WI-0040`, `WI-0044`) over four pure projections and two client reads of existing routes · six decisions before the first edit (`DEC-089` … `DEC-094`) · 54 new unit facts · publish **232 files / 46 052 732 B** · secret scan **0 hits** · no package, no migration, no new route |
| **Next work item** | **`Session: Stage-2-Wave-2.1..2.2`** (authorized by `DEC-095`) — wave range `WAVE-2.1 … WAVE-2.2`, grouped range of 2 waves, seed `docs/handoff/Wave-2-1-2-2-Kickoff.md`. **Item range: none yet** — that session's first act is the analysis that allocates `WI-0116` onward. Stage 1 has no open item; the carry-over list is §5 |

---

## 1. State of the Delivery

| WI | Title | Status | Evidence |
| :--- | :--- | :--- | :--- |
| `WI-0040` | Workbench 1 — living thesis & expectation workbench | `DONE` (amended: read-only, `DEC-090`; the scenario panel is the recorded assessment, `DEC-092`) | **The page** (`/workbench/thesis/{id}`, `DEC-090`): five sections over six recorded reads — the recorded statement, lifecycle, available transitions and health assessment with its fingerprint; the assumption health meters; the recorded expectation scenario; the merged event/recalibration/notification timeline; the agent drawer with `DEC-065`'s empty state. **The projections**: `PiqAssumptionBoard` (one meter per recorded assumption in route order, the tone from the one threshold table, an unevaluated assumption `Unknown` rather than red, status counts in the platform vocabulary's order) and `PiqExpectationPanel` (a scenario only for a recorded, assessable assessment with all three bands; otherwise the platform's rationale as a named absence). **Evidence** (`DEC-091`): 19 unit cases, deep link **200**, meter styles served. **The write question**: authoring is `WI-0112`; the page says so instead of offering a form that cannot save |
| `WI-0044` | Workbenches 2–4 — explorer, risk and memory | `DONE` (amended: a hand-written grid, `DEC-089`; one recorded page plus one on-demand scorecard, `DEC-093`; the catalogue viewer is a named absence, `DEC-094`) | **Workbench 2** (`/workbench/screening`): one recorded page of `GET /api/opportunities`, its recorded columns only, a text filter over four recorded text columns, five orderings over recorded columns with a deterministic tie-break, and **one** live scorecard read for the row the analyst chooses — never a per-row fan-out. **Workbench 3** (`/workbench/risk/{id}`): the three recorded risk domains through `PiqRiskInventory` (0–3), the recorded chain's Greeks through `PiqOptionChainTable` (route order preserved, counts tallied, unknown type counted in neither), the recorded bands, and the four absences it cannot draw (stress, correlation, live Greeks, ingested chain). **Workbench 4** (`/workbench/memory`): `GET /api/memory/search` through `PiqMemorySearch` (ranking preserved, `<mark>` stripped, entities decoded once so no record's text becomes markup) and `GET /api/memory/records/{id}` for metadata and fingerprints; the catalogue viewer is a named absence (`WI-0113`). **Evidence**: 35 unit cases, three deep links **200**, `/api/memory/search` **200** with 10 hits, `/api/memory/records/{id}` **200** with no narrative field (`WI-0115`); see `docs/validation/validation-index.md` § `WAVE-1.20` |
| `WI-0112` | A thesis-authoring write path for the browser client | `PROPOSED` | Every client read is a `GET` and `DEC-090` kept the workbench read-only. A form that saves needs a reachable write route (or a BFF holding the application credential), a capability, an audit row and `WI-0097`'s deployed-client credential story |
| `WI-0113` | A catalog read for the browser client | `PROPOSED` | The catalogue is composed in the host; no route serves a catalog document or a folder listing, so Workbench 4 draws the absence |
| `WI-0114` | Decide the component system, or record the hand-written arm as the standard | `PROPOSED` | `DEC-061`'s open question survived `DEC-089`; four waves have now shipped hand-written Razor, and every future wave re-litigates it at the open |
| `WI-0115` | The memory record's narrative is recorded and indexed, and no read serves it | `PROPOSED` | `MemoryRecord.Narrative` exists; `MemoryRecordResponse` omits it; the live host confirmed the record read carries metadata and fingerprints only |

Full evidence record: `docs/validation/validation-index.md` (`WAVE-1.20` section). Wave closure: `docs/handoff/Wave-1-20.md`.
Decisions taken: `DEC-089` … `DEC-094` in `docs/handoff/decisions-log.md`; discoveries `WI-0112` … `WI-0115`.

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
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 529 passed / 0 failed → verified
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 121 passed / 0 failed → verified

dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj       # http://localhost:5100 (Development)
dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj   # http://localhost:5002
pwsh -File tools/Verify-SessionSeam.ps1                     # 7 checks passed, exit 0
```

**Starting the API under a confined sandbox.** The default logging stack includes the Windows Event Log, whose source write
is denied here, so the host aborts at its first log line with `Win32Exception (5)`. Filter that provider out for a local run:

```powershell
$env:Logging__EventLog__LogLevel__Default='None'; $env:Logging__EventLog__LogLevel__Microsoft='None'
dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj --no-build -c Debug --urls http://localhost:5100
```

The client reads its API address from `wwwroot/appsettings.json` (`PiqApi:BaseAddress`); the API allows
`http://localhost:5002` through `PIQ:Cors:AllowedOrigins` in `appsettings.Development.json` and logs the allowed origins at
startup. Sign in with the application token from `.env` (`PIQ_LOCAL_DEV_APPLICATION_TOKEN`) plus a local identity
(`analyst` / `pm` / `admin` and their `PIQ_DEV_*_PASSWORD` values). Nothing in the bundle carries a secret — verified after
this wave by scanning all **232** published `wwwroot` files for each of the 9 non-trivial `.env` values (0 hits). No chart,
diagram or workbench asset comes from a CDN; the two chart packages load their engines from this application's own origin
(`_content/…`), the vendored candlestick library and the vendored Mermaid engine are served from `js/vendor/`, and the Mermaid
engine is still fetched lazily on the diagram page only. Deep links are answered by the SPA fallback: `/dashboard/{id}` **200**,
`/surfaces/{id}` **200**, `/thesis-map/{id}` **200**, `/opportunities/{id}` **200**, `/workbench/screening` **200**,
`/workbench/memory` **200**, `/workbench/thesis/{id}` **200**, `/workbench/risk/{id}` **200**.

Database (SQL Server, integrated security, `PIQ_SystemOfRecord` — **47 tables, 8 applied migrations**; this wave added none):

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

The intelligence, workbench and agent surfaces, end to end (Development, `analyst` for reads, `pm` for writes):

```bash
curl -s ... /api/opportunities                                        # one recorded page the screening grid binds
curl -s ... /api/opportunities/{id}/metrics                          # live score, nothing persisted
curl -s ... /api/opportunities/{id}/metrics/dimensions               # the one on-demand scorecard read (DEC-093)
curl -s -X POST ... /api/opportunities/{id}/metrics/assessments      # Analytics.Execute: persist scores + evidence
curl -s ... /api/opportunities/{id}/bars?take=250&window=50          # recorded sessions + platform MA-50 line (WI-0102)
curl -s ... /api/opportunities/{id}/option-chain                     # recorded contracts + Greeks (WI-0038, Workbench 3)
curl -s ... /api/opportunities/{id}/attribution                      # latest + history (read by WI-0037)
curl -s ... /api/opportunities/{id}/expectations                     # governance state; the recorded bands (Workbench 1/3)
curl -s -X POST ... /api/opportunities/{id}/expectations             # Thesis.Modify: record the measure (no client path yet: WI-0112)
curl -s -X POST ... /api/opportunities/{id}/expectations/{eid}/outcome   # Thesis.Modify: record what happened
curl -s ... /api/events/metadata?opportunityId={id}                  # jsonb rows, per opportunity
curl -s -X POST ... /api/events/{eventId}/recalibrate                # Analytics.Execute: four-step pipeline
curl -s ".../api/notifications?opportunityId={id}&take=20"           # Opportunity.Read: scoped (DEC-067)
curl -s -X POST ... /api/memory/records                              # Thesis.Modify: write down a lesson
curl -s ".../api/memory/search?q=covered+call&take=10"               # the memory workbench's read (DEC-094)
curl -s ... /api/memory/records/{memoryRecordId}                     # metadata + fingerprints, no narrative (WI-0115)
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
                                     MovingAverageSeries (WI-0102))
src/PIQ.Client.Shared/   package-free (DEC-061): Opportunity/Thesis/Metrics/Expectation/Event/Bar/Attribution/
                         OptionChain contracts, PiqClientJson (camelCase + name-only enums), PiqApiClient
                         (14 read methods: 12 + the two memory reads, DEC-094), PiqResult, PiqCredentials,
                         PiqSessionState (publishes only on a real change, DEC-074/075), PiqAgentDrawerState,
                         PiqScoreScale/PiqScoreTone, PiqChartGeometry, PiqChartPayloads, PiqDiagramPayloads,
                         PiqTimeline, PiqDimensionLabels,
                         PiqWorkbenchPayloads (WI-0040/0044: the assumption board, the recorded scenario, the chain
                                              table, the risk inventory)
                         PiqScreeningPayloads (WI-0044: the screening row + the filter and the five orderings)
                         PiqMemoryPayloads (WI-0044: the memory contracts, the hit projection, the mark stripper)
src/PIQ.AgentEngine/     Model/ · Channels/ · Audit/ · Guardrails/ · Roles/ · Tools/ · Runtime/ · AddPiqAgentEngine
src/PIQ.Infrastructure/  Security/ · Persistence/ (SqlServerDbContext, 23 entity configurations, 8 migrations,
                                     WI-0108), Repositories/ … · Search/ · Catalog/ · Configuration/ · Connectors/
src/PIQ.Application/     AddPiqApplication · Opportunities/ · Financials/ · Thesis/ · Scheduling/ · Analytics/ · Memory/
                         Analytics/OpportunityBarService (WI-0099, WI-0102) · OptionChainService (WI-0038)
src/PIQ.WebAPI/          Program.cs (security, CORS policy, persistence, agents, search, catalog, connectors,
                                     scheduler) · Security/ · Contracts/ · Scheduling/
                         Endpoints/ (Opportunity, Thesis, Analytics, Attribution, Expectation, EventIntelligence,
                                    Memory, ForecastVariance, BarSeries, OptionChain)
src/PIQ.Client.Wasm/     Layout/ · Shared/ (top bar, nav drawer — now listing the two global workbenches,
                                 breadcrumbs, agent drawer)
                         Components/ (PiqScoreBadge, PiqMetricTile, PiqHealthGauge, PiqStatusTag,
                                      PiqDimensionRadar, PiqRecordedBarSeries, PiqEventTimeline,
                                      PiqPriceChart, PiqReturnAttribution, PiqRiskSurfaces, PiqMermaidDiagram)
                         Pages/ (Opportunities, OpportunityDetail, Dashboard, RiskSurfaces, ThesisMap,
                                 WorkbenchThesis (WI-0040), WorkbenchScreening, WorkbenchRisk, WorkbenchMemory
                                 (WI-0044), CategoryBComponents, SignIn, NotFound)
                         wwwroot/js/piq-price-chart.js · wwwroot/js/piq-mermaid.js
                         wwwroot/js/vendor/lightweight-charts(.LICENSE) · wwwroot/js/vendor/mermaid.min.js(.LICENSE)
                         wwwroot/appsettings.json holds the API base address only; css/app.css carries the zone grid,
                         the chart canvases, the diagram canvas and the workbench meter/field styles
                         PIQ.Client.Wasm.csproj carries the chart-asset trim (DEC-076); no package was added
tests/PIQ.UnitTests/     529 tests (183 client facts: score scale, contracts, api client, session state,
                                      drawer state, radar/series geometry, timeline, chart payloads, interop contract,
                                      chart bundle trim, diagram payloads, mermaid interop contract, workbench
                                      payloads, screening and memory projections)
tests/PIQ.IntegrationTests/ 121 tests (7 bars-route incl. the moving-average facts, 6 CORS, 4 option-chain-route,
                                      1 scoped-notification, the memory route and record reads among the rest)
docs/architecture/       PIQ-02 (×2), PIQ-04, PIQ-05, PIQ-06, PIQ-07
tools/                   Verify-SessionSeam.ps1 · Run-PiqTests.ps1 (the gate; DEC-050) · piq-test-runner/
docs/handoff/            Wave-1-1 … Wave-1-7, Wave-1-10 … Wave-1-22 closures; Wave-1-2 … Wave-1-6,
                         Wave-1-17 … Wave-1-20 and Wave-1-21, Wave-1-22 Kickoffs; decisions-log.md
                         (DEC-001 … DEC-094)
```

## 4. Deliberate Scaffold Behaviour (do not mistake for a defect)

- **The client has no data of its own.** Every number on screen came from the API; an empty list is rendered as a named
  empty state, and a failed call as its own reason. There are no fixtures, no samples and no client-side scores.
- **The workbench cannot write** (`DEC-090`). Every control on the four pages is a link, the drawer button, the screening
  filter/sort or the memory search form; the thesis workbench says in words that authoring is `WI-0112`. That is a recorded
  limit, not a missing form: a form that cannot save would claim a capability the platform does not expose.
- **The scenario panel is recorded, not authored** (`DEC-092`). Bear/base/bull are the platform's arithmetic recorded with an
  evidence fingerprint; there is no slider, no interpolation and never a zero band. An opportunity the platform could not
  assess shows the platform's rationale and the recorded counts.
- **The screening grid is not a screening engine** (`DEC-093`). It reads **one** recorded page and shows the recorded columns
  only; the seven MOIF sub-scores are a **live** read for the single row the analyst chooses. A sub-score column on every row
  would be fifty requests the analyst never asked for, and a client-side ranking over live scores would be the analytic
  number `DEC-035` forbids. Paging carries the platform's own `skip`/`take` and prints the platform's `TotalCount`.
- **The grid's filter and sort are presentation over recorded values** (`DEC-089`). Text match over the four recorded text
  columns, five orderings over recorded columns, tie-broken on symbol then identifier — never a computed column, never a
  dropped row.
- **The memory snippet is text, never markup** (`DEC-094`). `PiqMemorySearch` strips the `<mark>` delimiters and decodes the
  five entities once, so a record whose narrative mentions `<script>` is displayed, not executed. The ranking order is the
  platform's and is never re-sorted.
- **The catalogue viewer is empty on purpose** (`WI-0113`). The platform composes `Edam.Data.Catalog` in the host and serves
  no route for its documents; the page says so instead of inventing a document.
- **A memory record's narrative is not served** (`WI-0115`). The record read carries metadata and evidence fingerprints; the
  search snippet is the only place the record's own words reach the browser (a fragment around the match).
- **Workbench 3's chain is empty on a real opportunity.** `OptionContracts` has no ingestion path yet, so the Greeks table,
  the volatility surface and the heatmap render the platform's empty-chain note. A correct read over an empty table.
- **Workbench 3 draws three recorded domains and no stress test.** No correlation (`WI-0103`), no simulation (`WI-0104`), no
  live Greeks. Each absence is named in the page, not implied by a blank.
- **No other chart line is computed in the browser** (`DEC-035`). The attribution chart draws three recorded columns and the
  platform's recorded total; the surfaces plot recorded implied volatility and Greeks; the price chart draws the platform's
  served MA line and prints the platform's label.
- **The moving average is a platform number, and only one.** `GET …/bars` serves `window`, `label`, `sessionsRead`,
  `computablePoints`, the points with their window and evidence digest, and a note; the first `window - 1` sessions have **no
  point** — a gap, never a zero (`DEC-079`, `DEC-080`).
- **The selection publishes on a real change only** (`DEC-074`, `DEC-075`). `SelectOpportunity` compares
  `(OpportunityId, Symbol)`. The screening page deliberately ignores the change it caused itself so choosing a row costs one
  scorecard read and not a second page read; every other subscriber still hears the selection.
- **Zone 3 is not "real-time"** (`DEC-038`, `WI-0071`): the latest recorded close, with its session.
- **Zone 6 is empty on purpose.** `POST /api/agents/execute` answers **501**, `WI-0092` is the hosted loop, turns live only in
  an in-process sink and no route lists them (`WI-0095`). Both the dashboard and Workbench 1 say so.
- **The thesis map is a grouping, not a dependency tree** (`DEC-084`, `DEC-086`). No recorded parent/child edge (`WI-0109`),
  no recorded event→expectation edge (`WI-0110`).
- **Sign-in needs two credentials.** `PIQ:Security:RequireApplicationToken` is `true` in every environment, so the gateway
  wants the application token *and* the bearer token. A browser refresh signs you out by design; nothing is written to
  `localStorage` or a cookie. A deployment cannot fix that by compiling the token in — see `WI-0097`.
- **CORS is empty by default.** `appsettings.json` ships `PIQ:Cors:AllowedOrigins: []`; only Development names
  `http://localhost:5002`. An unlisted origin gets no `Access-Control-Allow-Origin`.
- **`/components` is a component preview, not the dashboard.** The dashboard is `/dashboard/{id}`; the workbenches are
  `/workbench/…`.
- **The Mermaid engine is lazily loaded** (`DEC-083`): `js/piq-mermaid.js` appends the same-origin `<script>` on first use.
  The shell has exactly two script tags (`lightweight-charts`, the Blazor runtime); the engine appears in the built shell only
  as an import-map name, which is a mapping, not a fetch.
- **The chart packages publish only what the client can load** (`DEC-076`). The publish is **232 files / 46 052 732 B
  (43.92 MB)** measured as every file under `wwwroot`, `.br`/`.gz` included — up 211 907 B from `WAVE-1.19`'s
  232 / 45 840 825 by this wave's pages and stylesheet, with the file count unchanged because nothing was procured.
  `PiqChartBundleTrimTests` fails if an exclusion disappears.
- **The SDK is pinned** in `global.json` to the 11.0.1xx band (`DEC-077`). A machine without it fails loudly.
- **`GET …/bars` applies its `take` to the newest sessions**; `GET …/option-chain` is bounded at 5 000 recorded contracts and
  ordered by expiration, then strike, then option type — which is why Workbench 3 prints the first 50 rows and names the cut.
- **A local API run needs the Event Log provider filtered out** (see §2): the sandbox denies the source write and the host
  aborts on its first log line. Environment constraint, not a product defect.
- API behaviours unchanged from earlier waves (all still true): `GET /api/opportunities` answers real rows; `…/metrics` is a
  live read and writes nothing; an unavailable MOIF dimension is absent and `AvailableDimensionCount` says how many were
  scored; `…/expectations` answers `IsAssessable = false` when nothing is recorded; `SharpeRatio: null` is an absence, not
  zero; `GET /api/memory/search` answers an empty result with a note; the scheduler is off in `appsettings.json` and on in
  Development.

## 5. Next Steps

**The next session is `Session: Stage-2-Wave-2.1..2.2`.** `DEC-095` (human lead, 2026-11-26) authorized Stage 2 to open, grouped
`WAVE-2.1` (the MassTransit/RabbitMQ message bus) with `WAVE-2.2` (multi-agent collaboration pipelines), and fixed the whole
remaining programme at **four grouped sessions**:

| Session | Waves | State |
| :--- | :--- | :--- |
| `Stage-2-Wave-2.1..2.2` | bus + collaboration pipelines | **authorized — next**; seed `docs/handoff/Wave-2-1-2-2-Kickoff.md` |
| `Stage-2-Wave-2.3..2.4` | backtesting + portfolio risk analytics | `DEFERRED` (may split at `2.3`) |
| `Stage-3-Wave-3.1..3.2` | ML engine + calibration loop | `DEFERRED` |
| `Stage-3-Wave-3.3` | Docker/AKS deployment — the wave that makes the app hosted | `DEFERRED` |

**Stage 2 has no work items.** The backlog holds a wave table per stage and nothing below it, so the next session opens with the
analysis that creates its items — from **`WI-0116`** — and writes the `WAVE-2.1`/`WAVE-2.2` sections *with* their master-table
rows (seam check 4 fails otherwise). Its first three moves are in the kickoff; the first decision is the package and its licence,
because that answer decides whether the wave exists in this form at all.

Carry-over candidates, unchanged and still `PROPOSED` (not in the four sessions' scope): `WI-0112` (the thesis write path),
`WI-0113` (a catalog read), `WI-0115` (the memory narrative), `WI-0114` (the component-system procurement), `WI-0109` (the
recorded assumption dependency), `WI-0110` (the recorded event→expectation link), `WI-0111` (a trimmed Mermaid build), `WI-0108`
(the stale migration count across older records), `WI-0106` (the 5.08 MB Plotly wrapper assembly), `WI-0107` (the README's stale
delivery state and test command), `WI-0103` (a recorded correlation), `WI-0104` (a simulated distribution, or a decision to
decline it), `WI-0101` (the domain assembly in the bundle), `WI-0096` (component-render assertions), `WI-0095` (recorded turns),
`WI-0097` (how a deployed browser client obtains an application credential), `WI-0091`, `WI-0092`, `WI-0093`, `WI-0094`,
`WI-0082`, `WI-0084`, `WI-0087`, `WI-0088`, `WI-0090`, `WI-0071`–`WI-0072`, `WI-0074` and `WI-0041`–`WI-0043`. `WI-0092` (the
hosted turn loop) is the one the next session is most likely to pull in, because a bus with nothing pumping it demonstrates
nothing.

Deferred, not scheduled: a real Entra ID tenant (`DEC-017`), the PIQ 07 §6 stock-price prediction request (`WI-0068`), the
agent runtime (`DEC-046`), and the rest of the presentation stack (MudBlazor, Tailwind, bUnit — `DEC-061`/`DEC-089`/`WI-0114`).

## 6. Open Risks & Dependencies

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| The workbench is read-only, so "analyst workbench" is a monitoring surface, not an authoring one | An analyst cannot record a thesis, an assumption, a scenario or a lesson from the browser client | Recorded in `DEC-090` and named on the page; the write path is `WI-0112`, which has to decide the route shape and the credential story (`WI-0097`) |
| The catalogue viewer has no read to bind | Workbench 4's catalogue section is a sentence, not a viewer | `WI-0113` records what a catalog read would need; the memory search still reaches indexed documents as ranked pointers |
| A memory record's narrative is never served | The one field a lesson is written in cannot be read back through the API | `WI-0115`; the search snippet shows the matched fragment and the record read shows metadata and fingerprints |
| The screening grid shows no MOIF sub-score column | A reader who expects seven factors per row sees recorded thesis figures instead | Intended (`DEC-093`): the sub-scores are a live read for one selected row. A sub-score column is a platform read-shape change |
| No component system is approved (`DEC-061`'s question, restated by `DEC-089`) | Every future screen is hand-written, and each wave re-litigates the procurement | `WI-0114` asks for either an approval with version/licence/delivery or a decision that the hand-written arm is the standard |
| The client's "the workbenches render" claim rests on build + unit + host facts, not a browser | A rendering defect would not be caught by the suite (no browser instrument) | `WI-0096` is the recorded route; the deep-link, served-asset and secret-scan checks are the current evidence (`DEC-091`) |
| The default `dotnet build` uses out-of-process helpers that talk over named pipes, which a confined sandbox can deny | The failure surfaces as `MSB3883` or as "Build FAILED … 0 Error(s)" with no diagnostic | `--disable-build-servers -m:1 -nodeReuse:false` builds the whole solution in-process — verified **0 warnings / 0 errors** (2026-11-26) |
| `dotnet test` cannot start the VSTest host (`Win32Exception (5)`, a process-handle denial) | VSTest aborts before running a single test | `tools/Run-PiqTests.ps1` runs the tests in-process (`DEC-050`); build **Debug** first and read the printed build time |
| The API cannot start with the default logging stack under this sandbox | `Win32Exception (5)` from the Windows Event Log source, before the host listens | Filter the provider for a local run (§2). The integration suite is unaffected |
| The vendored Mermaid engine is **5 537 838 B** raw / **1 188 818 B** brotli | The diagram page downloads ~1.13 MB before it draws | Intended and measured (`DEC-083`), loaded lazily; `WI-0111` is the route to a smaller one |
| The diagram's escaping is coupled to `htmlLabels: true` | A Mermaid upgrade could print entities literally | Pinned by an interop fact; change the escaper and the setting together (`DEC-083`) |
| The migration count in older validation sections says 7 where the database has 8 | An older record can be read as describing a different schema | `WI-0108` (`PROPOSED`); this baseline and the newest validation sections carry the measured 8 with the command |
| `OptionContracts` has no ingestion path | `/surfaces/{id}` and Workbench 3 show the empty-chain note on a real opportunity | The read is correct over an empty table; options ingestion is a separate item |
| The Plotly wrapper assembly is **5 082 393 B** (852 728 brotli) of the client | Every analyst downloads ~0.85 MB compressed so three trace types can be declared in C# | `WI-0106` (`PROPOSED`) |
| The chart trim is an exclusion of package assets by name | A package upgrade that renames a file restores the weight without failing the build | `PiqChartBundleTrimTests` fails when an exclusion disappears (`DEC-076`) |
| No recorded correlation or simulation | The two `WI-0038` surfaces that would imply one are absent | `WI-0103`, `WI-0104`; the recorded bands are drawn instead, labelled as recorded |
| No recorded assumption dependency and no recorded event→expectation link | The thesis map groups by status and draws two flow legs | `WI-0109`, `WI-0110`; the diagrams say what they cannot draw |
| A deployed browser client cannot hold the application token | The sign-in form asks an analyst for a shared secret | `WI-0097`: BFF, a gateway that separates the credential kinds, or Entra ID client credentials |
| CORS allow-list is configuration | A new client origin fails as a browser network error | Logged at startup; `ClientCorsTests` pin allow/deny behaviour |
| The SDK pin refuses a machine without an 11.0.1xx SDK | A new checkout fails loudly instead of building on 10.x | Intended (`DEC-077`) |
| No agent runtime is approved (`DEC-046` open) | A real model cannot be called | The seam, channels, roles, guardrail and audit row are complete and proven against the deterministic stub |
| Nothing runs a role's turn loop in the host (`WI-0092`) | The engine is composed but idle; `POST /api/agents/execute` is still 501 | The dispatcher is a sequence a hosted service can drive; turns are not durable either (`WI-0095`) |
| Nothing bounds a role's turn *rate* (`WI-0091`) | A real provider would be billed per turn with no ceiling | Queue size is bounded; the rate budget is the next gap before a provider is added |
| Agent identities hold `Analytics.Execute` (`WI-0094`) | The identity layer authorizes a score write the tool boundary refuses | The tool surface refuses it and a test proves the refusal |
| The bundle publishes `PIQ.Domain` (`WI-0101`) | ~328 KB plus a `.pdb` so two enums can be named; a client contract couples to a domain change | Logged; either client-side enums or a recorded rationale |
| A memory record outlives its opportunity (`DEC-059`) | An `OpportunityId` may name a row that no longer exists | Intended: the symbol travels with the record |
| Notifications have no recipient (`WI-0087`) | Every user sees every notification | Logged; the opportunity filter is a scope, not a recipient |
| Edam is patched in place (`DEC-014`) | An upstream upgrade drops streaming | Re-apply the recorded edits or upstream them; the catalog suite is the check |
| Hangfire's serializer is Newtonsoft, pinned at 13.0.4 (`DEC-019`) | Dropping the pin reintroduces `NU1903` | The pin carries a comment naming the decision |

## 7. Discovered Items Logged, Not Executed

`WAVE-1.20` logged four `PROPOSED` items and absorbed nothing else. **`WI-0112`** — the thesis-authoring write path: a route,
a capability, an audit row and the deployed-client credential story (`DEC-090`). **`WI-0113`** — a catalog read for the
browser client, so the catalogue viewer has something to bind (`DEC-094`). **`WI-0114`** — the component-system procurement
decision `DEC-061` left open, now three waves old. **`WI-0115`** — the memory record's narrative is written down and indexed
and no read serves it; confirmed against the live host. Still `PROPOSED` from earlier waves: `WI-0109`, `WI-0108`, `WI-0110`,
`WI-0111`, `WI-0106`, `WI-0107`, `WI-0103`, `WI-0104`, `WI-0101`, `WI-0096`, `WI-0095`, `WI-0097`, `WI-0091`, `WI-0092`,
`WI-0093`, `WI-0094`, `WI-0071`, `WI-0072`, `WI-0074`, `WI-0082`, `WI-0084`, `WI-0087`, `WI-0088`, `WI-0090` and the older
`WI-0041`–`WI-0043`. See `docs/backlog/backlog-index.md`.
