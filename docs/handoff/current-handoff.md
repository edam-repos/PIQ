# PIQ Current Handoff

*Single entry point for resuming work. Updated at the end of every session.*

**Commit practice.** The agent commits its own verified work as part of each increment — build 0/0, both suites green, seam passing, and a message naming the work item (`DEC-048`, `AGENTS.md` §4). `git push`, history rewrites and schema drops still need a human decision. If `git status` is dirty at a handoff, treat that as a defect in the handoff, not as pending approval.

| Field | Value |
| :--- | :--- |
| **Session** | `Session: Stage-1-Wave-1.17` |
| **Wave range covered** | `WAVE-1.17` — two work items (`WI-0036`, `WI-0099`); `WI-0099` was pulled into the wave on the day-one decision (`DEC-064`) |
| **Work-item range** | `WI-0036`, `WI-0099`; discoveries `WI-0100`, `WI-0101` logged `PROPOSED`; `WI-0095` amended (`DEC-065`) |
| **Wave status** | `DONE` — `WAVE-1.17` closed 2026-11-22; `WAVE-1.18` is the next session |
| **Last updated** | 2026-11-22 |
| **Completed in this session** | `WI-0036` the six-zone dashboard at `/dashboard/{id}` (hand-written SVG, no package) · `WI-0099` the recorded-bars read route · five decisions before the first component (`DEC-063` … `DEC-067`) · `PiqAgentDrawerState`, `PiqTimeline`, `PiqRadarGeometry`, `PiqSeriesGeometry`, three zone components, five client contract families |
| **Next work item** | `WI-0037` (`PROPOSED` → set `READY`) — in a **new** session (`Session: Stage-1-Wave-1.18`); open with `docs/handoff/Wave-1-18-Kickoff.md` |

---

## 1. State of the Delivery

| WI | Title | Status | Evidence |
| :--- | :--- | :--- | :--- |
| `WI-0036` | Six-zone primary dashboard | `DONE` | `Pages/Dashboard.razor` (`/dashboard/{opportunityId:guid}`), six zones over nine recorded reads, each with its own loading, failure and absence state. Zone 1 summary + expectations, Zone 2 thesis and assumptions, Zone 3 recorded price/volume SVG (`PiqRecordedBarSeries`), Zone 4 MOIF radar with gaps for unscored dimensions (`PiqDimensionRadar`), Zone 5 event timeline (`PiqEventTimeline` + unit-tested `PiqTimeline`), Zone 6 the slide-out drawer opened from the zone via `PiqAgentDrawerState` with its recorded-feed gap named. Geometry proven without a browser (`PiqRadarGeometryTests` 7, `PiqSeriesGeometryTests` 8, `PiqTimelineTests` 7, `PiqAgentDrawerStateTests` 3). **Limit:** no browser instrument, so "renders" rests on build + geometry + host facts (`WI-0096`) |
| `WI-0099` | Recorded bar series read route | `DONE` | `GET /api/opportunities/{opportunityId}/bars?take=` (`Opportunity.Read`): newest `take` sessions returned oldest-first with `totalRecordedBars`; empty series carries `OpportunityBarService.NoBarsRecordedNote`; unknown opportunity `404`. `OpportunityBarRouteTests` (5 integration facts: order/page/total, whole series, empty-with-note, 404, 401). No migration, no write path |

Full evidence record: `docs/validation/validation-index.md` (`WAVE-1.17` section). Wave closure: `docs/handoff/Wave-1-17.md`.
Decisions taken: `DEC-063` … `DEC-067` in `docs/handoff/decisions-log.md`.

## 2. Verification Commands

```powershell
dotnet build PIQ.slnx -c Release                 # 0 warnings, 0 errors                    → verified 2026-11-22

# The gate needs named pipes. Inside a confined sandbox MSBuild reports "MSBuild server unavailable" and then
# "Build FAILED … 0 Error(s)" with no project output — run it where the server can open a pipe.
# `dotnet test` CANNOT start the VSTest host (Win32Exception (5)); the supported gate is tools/Run-PiqTests.ps1
# (WI-0073, DEC-050). It executes tests/<Suite>/bin/Debug/net10.0, so BUILD DEBUG FIRST and read the printed
# build timestamp — a green Release build plus a stale Debug folder reports yesterday's numbers.
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 409 passed / 0 failed → verified
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 115 passed / 0 failed → verified

dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj       # http://localhost:5100 (Development)
dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj   # http://localhost:5002
pwsh -File tools/Verify-SessionSeam.ps1                     # 7 checks passed, exit 0
```

The client reads its API address from `wwwroot/appsettings.json` (`PiqApi:BaseAddress`); the API allows
`http://localhost:5002` through `PIQ:Cors:AllowedOrigins` in `appsettings.Development.json` and logs the allowed origins at
startup. Sign in with the application token from `.env` (`PIQ_LOCAL_DEV_APPLICATION_TOKEN`) plus a local identity
(`analyst` / `pm` / `admin` and their `PIQ_DEV_*_PASSWORD` values). Nothing in the bundle carries a secret — verified by
scanning all 428 published files for each `.env` value (0 hits). A dashboard deep link (`/dashboard/{id}`) is answered by
the SPA fallback with the shell (**200**).

Database (SQL Server, integrated security, `PIQ_SystemOfRecord` — **47 tables, 7 migrations**; this wave added none):

```powershell
dotnet ef migrations list   --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
dotnet ef database update   --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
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
curl -s ... /api/opportunities/{id}/bars?take=250                    # recorded sessions, oldest first (WI-0099)
curl -s ... /api/opportunities/{id}/expectations                     # governance state
curl -s -X POST ... /api/opportunities/{id}/expectations             # Thesis.Modify: record the measure
curl -s -X POST ... /api/opportunities/{id}/expectations/{eid}/outcome   # Thesis.Modify: record what happened
curl -s ... /api/opportunities/{id}/attribution                      # latest + history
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
PIQ.slnx · Directory.Build.props (C# 13, nullable, warnings-as-errors) · compose.yaml · .env.example
src/PIQ.Domain/          Models (27 canonical files, incl. MemoryRecord, MemorySearchResult)
                         Security · Connectors
                         Interfaces (… IMemory, IEventMetadata, IEventRecalibration, IOpportunityBarRepository)
                         Analytics/ (… MemoryRecordRules, ForecastVarianceCalculator, RecordedBarSeries)
src/PIQ.Client.Shared/   package-free (DEC-061): Opportunity/Thesis/Metrics/Expectation/Event/Bar contracts,
                         PiqClientJson (camelCase + name-only enums), PiqApiClient (10 read methods), PiqResult,
                         PiqCredentials, PiqSessionState, PiqAgentDrawerState, PiqScoreScale/PiqScoreTone,
                         PiqChartGeometry (radar + series geometry), PiqTimeline, PiqDimensionLabels
src/PIQ.AgentEngine/     Model/ · Channels/ · Audit/ · Guardrails/ · Roles/ · Tools/ · Runtime/ · AddPiqAgentEngine
src/PIQ.Infrastructure/  Security/ · Persistence/ (SqlServerDbContext, 23 entity configurations, 7 migrations,
                                     Repositories/ … OpportunityBarRepository) · Persistence/Scripts/init_postgres_tsvector.sql
                         Search/ · Catalog/ · Configuration/ · Connectors/
src/PIQ.Application/     AddPiqApplication · Opportunities/ · Financials/ · Thesis/ · Scheduling/ · Analytics/ · Memory/
                         Analytics/OpportunityBarService (WI-0099)
src/PIQ.WebAPI/          Program.cs (security, CORS policy, persistence, agents, search, catalog, connectors,
                                     scheduler) · Security/ (incl. PiqCorsPolicy) · Contracts/ · Scheduling/
                         Endpoints/ (Opportunity, Thesis, Analytics, Attribution, Expectation, EventIntelligence,
                                    Memory, ForecastVariance, BarSeries)
src/PIQ.Client.Wasm/     Layout/ (PiqMainLayout, drawer state) · Shared/ (top bar, nav drawer, breadcrumbs, agent drawer)
                         Components/ (PiqScoreBadge, PiqMetricTile, PiqHealthGauge, PiqStatusTag,
                                      PiqDimensionRadar, PiqRecordedBarSeries, PiqEventTimeline)
                         Pages/ (Opportunities, OpportunityDetail, Dashboard, CategoryBComponents, SignIn, NotFound)
                         wwwroot/appsettings.json holds the API base address only; css/app.css carries the zone grid
tests/PIQ.UnitTests/     409 tests (62 client facts: score scale, contracts, api client, session state,
                                     drawer state, radar/series geometry, timeline)
tests/PIQ.IntegrationTests/ 115 tests (6 CORS facts, 5 bars-route facts, 1 scoped-notification fact)
docs/architecture/       PIQ-02 (×2), PIQ-04, PIQ-05, PIQ-06, PIQ-07
tools/                   Verify-SessionSeam.ps1 · Run-PiqTests.ps1 (the gate; DEC-050) · piq-test-runner/
docs/handoff/            Wave-1-1 … Wave-1-7, Wave-1-10, Wave-1-11, Wave-1-12, Wave-1-17 closures;
                         Wave-1-2 … Wave-1-6, Wave-1-17 and Wave-1-18 Kickoffs;
                         decisions-log.md (DEC-001 … DEC-067)
```

## 4. Deliberate Scaffold Behaviour (do not mistake for a defect)

- **The client has no data of its own.** Every number on screen came from the API; an empty list is rendered as a named
  empty state, and a failed call as its own reason. There are no fixtures, no samples and no client-side scores.
- **The dashboard is hand-drawn SVG on purpose** (`DEC-063`). Zone 3's price/volume panel and Zone 4's radar are PIQ's own
  SVG over recorded values; no charting package was approved, and the radar plots a vertex only where the platform recorded a
  sub-score. `WAVE-1.18` may replace the drawing behind the same inputs.
- **Zone 3 is not "real-time".** It shows the **latest recorded close** with its session, because the platform holds no live
  quote (`DEC-038`, `WI-0071`).
- **Zone 6 is empty on purpose.** `POST /api/agents/execute` answers **501**, `WI-0092` is the hosted loop, turns live only in
  an in-process sink and no route lists them (`WI-0095`). The drawer says so rather than inventing an explanation.
- **Sign-in needs two credentials.** `PIQ:Security:RequireApplicationToken` is `true` in every environment, so the gateway
  wants the application token *and* the bearer token; the client asks for the application token at `/signin` and keeps it in
  memory. A deployment cannot fix that by compiling the token in — see `WI-0097`.
- **A browser refresh signs you out**, by design: nothing is written to `localStorage` or a cookie.
- **CORS is empty by default.** `appsettings.json` ships `PIQ:Cors:AllowedOrigins: []`; only Development names
  `http://localhost:5002`. An unlisted origin gets no `Access-Control-Allow-Origin` and the browser reports a network error,
  which is why the allowed origins are logged at startup.
- **`/components` is a component preview, not the dashboard.** The dashboard is `/dashboard/{id}`; the preview page survives
  as the Category B showcase.
- **The charting and workbench surfaces do not exist yet.** `WI-0037`–`WI-0040` and `WI-0044` are `PROPOSED` in
  `WAVE-1.18`–`WAVE-1.20`; the nav drawer names them rather than linking nowhere.
- **`GET …/bars` applies its limit to the newest sessions**, so a chart always reads the most recent window; the total recorded
  count travels beside the page so "the last 40 of 400" is distinguishable from "40".
- API behaviours unchanged from earlier waves (all still true): `GET /api/opportunities` answers real rows; `…/metrics` is a
  live read and writes nothing; an unavailable MOIF dimension is absent and `AvailableDimensionCount` says how many were
  scored; `…/expectations` answers `IsAssessable = false` when nothing is recorded; `SharpeRatio: null` is an absence, not
  zero; the two event tables keep two routes (`WI-0086`); `…/forecast-variance/calibration` answers `409` when nothing can
  be judged; `GET /api/memory/search` answers an empty result with a note; the scheduler is off in `appsettings.json` and on
  in Development.

## 5. Next Steps

`WAVE-1.17` is closed. **Do not extend this session** — per `AGENTS.md` §7, open a new session and seed it with `AGENTS.md`,
`project-specifications.md`, the backlog's `Wave 1.17` and `Wave 1.18` sections, `Wave-1-17.md`, `decisions-log.md`
(`DEC-063` … `DEC-067`) and `Wave-1-18-Kickoff.md`.

1. **`WAVE-1.18`** (`Session: Stage-1-Wave-1.18`) — the charting stack: `WI-0037` (`PiqPriceChart`) and `WI-0038` (Plotly
   surfaces). Entry point `WI-0037`. Its first act is the package decision the item's title assumes — versions, licences,
   self-hosted assets, the JS-interop disposal contract, and the moving-average question, which decides what the chart may
   draw without computing a number the platform did not record.
2. **Carry-over candidates** — `WI-0100` (the `SelectOpportunity` reload loop: a real defect in a page that exists),
   `WI-0096` (component-render assertions), `WI-0101` (the domain assembly in the bundle), `WI-0095` (recorded turns — now
   scoped as storage + runtime), `WI-0097` (how a deployed browser client obtains an application credential), `WI-0098` (pin
   the SDK), `WI-0091` (a bound on a role's turn rate), `WI-0092` (a hosted turn loop), `WI-0093` (a deterministic tie-break
   in the metadata page), `WI-0094` (agent capabilities versus the read-only surface), `WI-0082`, `WI-0084`, `WI-0087`,
   `WI-0088`, `WI-0090`, `WI-0071`–`WI-0072`, `WI-0074` and the older `WI-0041`–`WI-0043`.
3. **Deferred, not scheduled** — a real Entra ID tenant (`DEC-017`), the PIQ 07 §6 stock-price prediction request
   (`WI-0068`, which contradicts the platform's non-goal and needs a Level-1 decision), the agent runtime (`DEC-046`) and the
   presentation stack itself (MudBlazor, Tailwind, ApexCharts, TradingView, Plotly, Mermaid, bUnit): the chart libraries are
   `WAVE-1.18`'s decision, Mermaid is `WAVE-1.19`'s, and the component system is `WAVE-1.20`'s.

## 6. Open Risks & Dependencies

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| The build gate needs named pipes, which a confined sandbox denies (`MSB3883`, or "MSBuild server unavailable" then "0 Errors" with no output) | A build fails with no diagnostic | Run the gate where the MSBuild/Roslyn servers can open a pipe; an environment constraint, not a code defect (recorded 2026-11-21, 2026-11-22 twice) |
| `dotnet test` cannot start the VSTest host (`Win32Exception (5)`) | Gate numbers come from the in-process runner in `tools/` | `tools/Run-PiqTests.ps1` is repository-owned and passes a real `-Filter`; it runs **Debug** output, so build Debug first and read the printed build time |
| `PiqSessionState.SelectOpportunity` publishes on every call (`WI-0100`) | `OpportunityDetail.razor` re-reads the opportunity in a loop while open; a browser shows a request storm | Select only on a user action (the dashboard does), or fix the container: publish only when the selection changes |
| The client's "the zones render" claim rests on build + geometry + host facts | A rendering defect would not be caught by the suite | `WI-0096` (a component-test package) is the recorded route; the served-bundle, deep-link and secret-scan checks are the current evidence |
| A moving average would be a client-computed number (`WI-0037`) | A chart line the platform never recorded — the exact failure `DEC-035` forbids | `WAVE-1.18` decides: a recorded series served by the platform, or no moving average and a stated reason |
| A deployed browser client cannot hold the application token | The sign-in form asks an analyst for a shared secret | `WI-0097`: BFF, a gateway that separates the credential kinds, or Entra ID client credentials |
| CORS allow-list is configuration | A new client origin fails as a browser network error | `PIQ:Cors:AllowedOrigins` is logged at startup; `ClientCorsTests` pin allow/deny behaviour |
| No `global.json` pins the SDK | The "0-warning" gate runs on whichever SDK the machine has (11.0.100 here) | `WI-0098` |
| No agent runtime is approved (`DEC-046` open) | A real model cannot be called | The seam, channels, roles, guardrail and audit row are complete and proven against the deterministic stub |
| Nothing runs a role's turn loop in the host (`WI-0092`) | The engine is composed but idle; `POST /api/agents/execute` is still 501 | The dispatcher is a sequence a hosted service can drive; turns are not durable either (`WI-0095`) |
| Nothing bounds a role's turn *rate* (`WI-0091`) | A real provider would be billed per turn with no ceiling | Queue size is bounded; the rate budget is the next gap before a provider is added |
| Agent identities hold `Analytics.Execute` (`WI-0094`) | The identity layer authorizes a score write the tool boundary refuses | The tool surface refuses it and a test proves the refusal |
| The bundle publishes `PIQ.Domain` (`WI-0101`) | ~327 KB plus a `.pdb` downloaded so two enums can be named; a client contract is coupled to a domain change | Logged; either client-side enums or a recorded rationale |
| A memory record outlives its opportunity (`DEC-059`) | An `OpportunityId` may name a row that no longer exists | Intended: the symbol travels with the record |
| The PostgreSQL script must be re-applied after a schema change | A host without `memory_records` cannot record a lesson | Idempotent script, documented in §2 |
| Notifications have no recipient (`WI-0087`) | Every user sees every notification | Logged; single-tenant scope would need a recorded decision. The opportunity filter is a scope, not a recipient |
| Edam is patched in place (`DEC-014`) | An upstream upgrade drops streaming | Re-apply the recorded edits or upstream them; the catalog suite is the check |
| Hangfire's serializer is Newtonsoft, pinned at 13.0.4 (`DEC-019`) | Dropping the pin reintroduces `NU1903` | The pin carries a comment naming the decision |

## 7. Discovered Items Logged, Not Executed

`WAVE-1.17` logged two `PROPOSED` items and absorbed neither: `WI-0100` (a page that selects what it loaded reloads forever,
because `SelectOpportunity` publishes on every call) and `WI-0101` (the client bundle publishes the canonical domain assembly
so two enums can travel as names). It also *amended* `WI-0095` (recorded agent turns need a durable sink and a runner, not a
route) and left `WI-0096` (component-render assertions) `PROPOSED`; `WI-0099` was pulled into the wave and is `DONE`. Still
`PROPOSED` from earlier waves: `WI-0091`, `WI-0092`, `WI-0093`, `WI-0094`, `WI-0095`, `WI-0096`, `WI-0097`, `WI-0098`,
`WI-0071`, `WI-0072`, `WI-0074`, `WI-0082`, `WI-0084`, `WI-0087`, `WI-0088`, `WI-0090` and the older `WI-0041`–`WI-0043`. See
`docs/backlog/backlog-index.md`.
