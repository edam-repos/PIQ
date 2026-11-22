# PIQ Current Handoff

*Single entry point for resuming work. Updated at the end of every session.*

**Commit practice.** The agent commits its own verified work as part of each increment — build 0/0, both suites green, seam passing, and a message naming the work item (`DEC-048`, `AGENTS.md` §4). `git push`, history rewrites and schema drops still need a human decision. If `git status` is dirty at a handoff, treat that as a defect in the handoff, not as pending approval.

| Field | Value |
| :--- | :--- |
| **Session** | `Session: Stage-1-Wave-1.6` |
| **Wave range covered** | `WAVE-1.6` — three work items (`WI-0035`, `WI-0059`, `WI-0045`); the other six of its nine were re-scoped to `WAVE-1.17` … `WAVE-1.20` on day one (`DEC-061`) |
| **Work-item range** | `WI-0035`, `WI-0059`, `WI-0045`; discoveries `WI-0095` … `WI-0098` logged `PROPOSED` |
| **Wave status** | `DONE` — `WAVE-1.6` closed 2026-11-22; `WAVE-1.17` is the next session |
| **Last updated** | 2026-11-22 |
| **Completed in this session** | `WI-0035` package-free WASM shell over the live API + the CORS policy (`DEC-062`) · `WI-0059` the four Category B components with unit-tested thresholds · `WI-0045` the session container, cascaded security context and disposal · `PIQ.Client.Shared` (new, package-free) |
| **Next work item** | `WI-0036` (`PROPOSED` → set `READY`) — in a **new** session (`Session: Stage-1-Wave-1.17`); open with `docs/handoff/Wave-1-17-Kickoff.md` |

---

## 1. State of the Delivery

| WI | Title | Status | Evidence |
| :--- | :--- | :--- | :--- |
| `WI-0035` | Blazor WASM shell & navigation (Category A) | `DONE` | `PiqMainLayout`, `PiqTopAppBar`, `PiqNavDrawer`, `PiqBreadcrumbs`, slide-out `PiqAgentDrawer`, dark palette; template pages and the vendored Bootstrap distribution removed. Default page lists **real** rows from `GET /api/opportunities` through `PiqApiClient`; detail page reads one recorded opportunity; `/components` renders Category B from recorded data. Sign-in at `/signin` (application token + local user, both typed, held in memory). Served over HTTP: `/` 200, `css/app.css` 200, `appsettings.json` 200, `_framework/PIQ.Client.Shared.wasm` 200. The agent drawer renders an explicit empty state because no route exposes recorded turns (`WI-0095`). **No browser instrument**: "0 runtime errors" rests on the 0/0 build plus the deserialization facts (`WI-0096`) |
| `WI-0059` | Category B display components | `DONE` | `PiqScoreBadge`, `PiqMetricTile`, `PiqHealthGauge`, `PiqStatusTag`; thresholds live once in `PiqScoreScale` (`HealthyFloor = 75`, `CautionFloor = 50`) and are unit-tested at 49/50 and 74/75 (`PiqScoreScaleTests`, 12 facts) including `null` → `Unknown`, never `Critical`. No view holds a threshold literal |
| `WI-0045` | Client state container & WASM memory hygiene | `DONE` | `PiqSessionState` (disposable) holds credentials, the selected opportunity and one `Changed` event; `PiqMainLayout` cascades it once; pages and `PiqBreadcrumbs` unsubscribe in `Dispose`; a disposed container forgets its token and publishes nothing (`PiqSessionStateTests`, 4 facts). No JS interop ships yet, so that half of the item is dormant and inherited by `WAVE-1.18` |

Full evidence record: `docs/validation/validation-index.md` (`WAVE-1.6` section). Wave closure: `docs/handoff/Wave-1-6.md`.
Decisions taken: `DEC-061`, `DEC-062` in `docs/handoff/decisions-log.md`.

## 2. Verification Commands

```powershell
dotnet build PIQ.slnx -c Release                 # 0 warnings, 0 errors                    → verified 2026-11-22

# The gate needs named pipes. Under a confined sandbox MSBuild fails as MSB3883 on \\.\pipe\LOCAL\dotnet_…
# and reports "0 errors" with no project output — run it where the compiler server can open a pipe.
# `dotnet test` CANNOT start the VSTest host (Win32Exception (5)); the supported gate is tools/Run-PiqTests.ps1
# (WI-0073, DEC-050). It executes tests/<Suite>/bin/Debug/net10.0, so BUILD DEBUG FIRST and read the printed
# build timestamp — a green Release build plus a stale Debug folder reports yesterday's numbers.
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 375 passed / 0 failed → verified
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 109 passed / 0 failed → verified

dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj       # http://localhost:5100 (Development)
dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj   # http://localhost:5002
pwsh -File tools/Verify-SessionSeam.ps1                     # 7 checks passed, exit 0
```

The client reads its API address from `wwwroot/appsettings.json` (`PiqApi:BaseAddress`); the API allows
`http://localhost:5002` through `PIQ:Cors:AllowedOrigins` in `appsettings.Development.json` and logs the allowed origins at
startup. Sign in with the application token from `.env` (`PIQ_LOCAL_DEV_APPLICATION_TOKEN`) plus a local identity
(`analyst` / `pm` / `admin` and their `PIQ_DEV_*_PASSWORD` values). Nothing in the bundle carries a secret — verified by
scanning all 428 published files for each `.env` value (0 hits).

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
curl -s ... /api/opportunities/{id}/expectations                     # governance state
curl -s -X POST ... /api/opportunities/{id}/expectations             # Thesis.Modify: record the measure
curl -s -X POST ... /api/opportunities/{id}/expectations/{eid}/outcome   # Thesis.Modify: record what happened
curl -s ... /api/opportunities/{id}/attribution                      # latest + history
curl -s -X POST ... /api/events/{eventId}/recalibrate                # Analytics.Execute: four-step pipeline
curl -s ... /api/notifications?unreadOnly=true                       # Opportunity.Read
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
                         Interfaces (… IMemory, IEventMetadata, IEventRecalibration)
                         Analytics/ (… MemoryRecordRules, ForecastVarianceCalculator)
src/PIQ.Client.Shared/   NEW, package-free (DEC-061): OpportunityPage/OpportunitySummary/ThesisSummary contracts,
                         PiqClientJson (camelCase + name-only enums), PiqApiClient, PiqResult, PiqCredentials,
                         PiqSessionState, PiqScoreScale/PiqScoreTone
src/PIQ.AgentEngine/     Model/ · Channels/ · Audit/ · Guardrails/ · Roles/ · Tools/ · Runtime/ · AddPiqAgentEngine
src/PIQ.Infrastructure/  Security/ · Persistence/ (SqlServerDbContext, 23 entity configurations, 7 migrations,
                                     Repositories/ …) · Persistence/Scripts/init_postgres_tsvector.sql
                         Search/ · Catalog/ · Configuration/ · Connectors/
src/PIQ.Application/     AddPiqApplication · Opportunities/ · Financials/ · Thesis/ · Scheduling/ · Analytics/ · Memory/
src/PIQ.WebAPI/          Program.cs (security, CORS policy, persistence, agents, search, catalog, connectors,
                                     scheduler) · Security/ (incl. PiqCorsPolicy) · Contracts/ · Scheduling/
                         Endpoints/ (Opportunity, Thesis, Analytics, Attribution, Expectation, EventIntelligence,
                                    Memory, ForecastVariance)
src/PIQ.Client.Wasm/     Layout/ (PiqMainLayout) · Shared/ (top bar, nav drawer, breadcrumbs, agent drawer)
                         Components/ (PiqScoreBadge, PiqMetricTile, PiqHealthGauge, PiqStatusTag)
                         Pages/ (Opportunities, OpportunityDetail, CategoryBComponents, SignIn, NotFound)
                         State lives in PIQ.Client.Shared; wwwroot/appsettings.json holds the API base address only
tests/PIQ.UnitTests/     375 tests (28 client facts: score scale, contracts, api client, session state)
tests/PIQ.IntegrationTests/ 109 tests (4 CORS facts)
docs/architecture/       PIQ-02 (×2), PIQ-04, PIQ-05, PIQ-06, PIQ-07
tools/                   Verify-SessionSeam.ps1 · Run-PiqTests.ps1 (the gate; DEC-050) · piq-test-runner/
docs/handoff/            Wave-1-1 … Wave-1-6.md closures, Wave-1-2 … Wave-1-6 and Wave-1-17 Kickoffs,
                         decisions-log.md (DEC-001 … DEC-062)
```

## 4. Deliberate Scaffold Behaviour (do not mistake for a defect)

- **The client has no data of its own.** Every number on screen came from the API; an empty list is rendered as a named
  empty state, and a failed call as its own reason. There are no fixtures, no samples and no client-side scores.
- **Sign-in needs two credentials.** `PIQ:Security:RequireApplicationToken` is `true` in every environment, so the gateway
  wants the application token *and* the bearer token; the client asks for the application token at `/signin` and keeps it
  in memory. A deployment cannot fix that by compiling the token in — see `WI-0097`.
- **A browser refresh signs you out**, by design: nothing is written to `localStorage` or a cookie.
- **CORS is empty by default.** `appsettings.json` ships `PIQ:Cors:AllowedOrigins: []`; only Development names
  `http://localhost:5002`. An unlisted origin gets no `Access-Control-Allow-Origin` and the browser reports a network
  error, which is why the allowed origins are logged at startup.
- **The agent drawer is empty on purpose.** `POST /api/agents/execute` answers **501**, `WI-0092` is the hosted loop, and
  no route lists recorded turns (`WI-0095`). The drawer says so rather than inventing an explanation.
- **`/components` is a preview page, not the dashboard.** `WI-0059`'s dashboard placement moved with `WI-0036` to
  `WAVE-1.17` (`DEC-061`); the criterion is met by the preview page bound to a recorded opportunity.
- **The charting and workbench surfaces do not exist yet.** `WI-0036`–`WI-0040` and `WI-0044` are `PROPOSED` in
  `WAVE-1.17`–`WAVE-1.20`; the nav drawer names them rather than linking nowhere.
- API behaviours unchanged from `WAVE-1.5` (all still true): `GET /api/opportunities` answers real rows; `…/metrics` is a
  live read and writes nothing; an unavailable MOIF dimension is absent and `AvailableDimensionCount` says how many were
  scored; `…/expectations` answers `IsAssessable = false` when nothing is recorded; `SharpeRatio: null` is an absence, not
  zero; the two event tables keep two routes (`WI-0086`); `…/forecast-variance/calibration` answers `409` when nothing can
  be judged; `GET /api/memory/search` answers an empty result with a note; the scheduler is off in `appsettings.json` and on
  in Development.

## 5. Next Steps

`WAVE-1.6` is closed. **Do not extend this session** — per `AGENTS.md` §7, open a new session and seed it with `AGENTS.md`,
`project-specifications.md`, the backlog's `Wave 1.6` and `Wave 1.17` sections, `Wave-1-6.md`, `decisions-log.md`
(`DEC-061`, `DEC-062`) and `Wave-1-17-Kickoff.md`.

1. **`WAVE-1.17`** (`Session: Stage-1-Wave-1.17`) — the primary dashboard's six zones over the shell and Category B
   components this wave delivered. Entry point `WI-0036`. Its first act is a package decision: zones 3 and 4 need the
   charting stack, so `WAVE-1.18`'s approval is either taken on day one or the wave states which zones ship without a chart.
2. **Carry-over candidates** — `WI-0091` (a bound on a role's turn rate), `WI-0092` (a hosted turn loop), `WI-0093`
   (a deterministic tie-break in the metadata page), `WI-0094` (agent capabilities versus the read-only surface),
   `WI-0095` (a read route for recorded agent turns), `WI-0096` (component-render assertions), `WI-0097` (how a deployed
   browser client obtains an application credential), `WI-0098` (pin the SDK), `WI-0082`, `WI-0084`, `WI-0087`, `WI-0088`,
   `WI-0090`, `WI-0071`–`WI-0072`, `WI-0074` and the older `WI-0041`–`WI-0043`.
3. **Deferred, not scheduled** — a real Entra ID tenant (`DEC-017`), the PIQ 07 §6 stock-price prediction request
   (`WI-0068`, which contradicts the platform's non-goal and needs a Level-1 decision), the agent runtime (`DEC-046`) and
   the presentation stack itself (MudBlazor, Tailwind, ApexCharts, TradingView, Plotly, Mermaid, bUnit): both are package
   decisions, and `WAVE-1.6` deliberately did not make them.

## 6. Open Risks & Dependencies

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| The build gate needs named pipes, which a confined sandbox denies (`MSB3883` on `\\.\pipe\LOCAL\dotnet_…`) | A build fails with "0 errors" and no project output | Run the gate where the MSBuild/Roslyn servers can open a pipe; an environment constraint, not a code defect (recorded 2026-11-21 and again 2026-11-22) |
| `dotnet test` cannot start the VSTest host (`Win32Exception (5)`) | Gate numbers come from the in-process runner in `tools/` | `tools/Run-PiqTests.ps1` is repository-owned and passes a real `-Filter`; it runs **Debug** output, so build Debug first and read the printed build time |
| The client's "no runtime errors" claim rests on build + unit facts | A rendering defect would not be caught by the suite | `WI-0096` (a component-test package) is the recorded route; the served-bundle and secret-scan checks are the current evidence |
| A deployed browser client cannot hold the application token | The sign-in form asks an analyst for a shared secret | `WI-0097`: BFF, a gateway that separates the credential kinds, or Entra ID client credentials — a recorded architecture/security decision |
| CORS allow-list is configuration | A new client origin fails as a browser network error | `PIQ:Cors:AllowedOrigins` is logged at startup; `ClientCorsTests` pin allow/deny behaviour |
| No `global.json` pins the SDK | The "0-warning" gate runs on whichever SDK the machine has (11.0.100 here, 10.0.404 in earlier records) | `WI-0098` |
| No agent runtime is approved (`DEC-046` open) | A real model cannot be called | The seam, channels, roles, guardrail and audit row are complete and proven against the deterministic stub |
| Nothing runs a role's turn loop in the host (`WI-0092`) | The engine is composed but idle; `POST /api/agents/execute` is still 501 | The dispatcher is a sequence a hosted service can drive |
| Nothing bounds a role's turn *rate* (`WI-0091`) | A real provider would be billed per turn with no ceiling | Queue size is bounded; the rate budget is the next gap before a provider is added |
| Agent identities hold `Analytics.Execute` (`WI-0094`) | The identity layer authorizes a score write the tool boundary refuses | The tool surface refuses it and a test proves the refusal |
| A memory record outlives its opportunity (`DEC-059`) | An `OpportunityId` may name a row that no longer exists | Intended: the symbol travels with the record |
| The PostgreSQL script must be re-applied after a schema change | A host without `memory_records` cannot record a lesson | Idempotent script, documented in §2 |
| Notifications have no recipient (`WI-0087`) | Every user sees every notification | Logged; single-tenant scope would need a recorded decision |
| Edam is patched in place (`DEC-014`) | An upstream upgrade drops streaming | Re-apply the recorded edits or upstream them; the catalog suite is the check |
| Hangfire's serializer is Newtonsoft, pinned at 13.0.4 (`DEC-019`) | Dropping the pin reintroduces `NU1903` | The pin carries a comment naming the decision |

## 7. Discovered Items Logged, Not Executed

`WAVE-1.6` logged four `PROPOSED` items and absorbed none of them: `WI-0095` (no route exposes a recorded agent turn, so the
drawer has a frame and an empty state), `WI-0096` (no component-render assertion without a browser or a component-test
package), `WI-0097` (a deployed browser client cannot keep holding a shared application token) and `WI-0098` (no
`global.json`, so the gate's SDK drifts). Still `PROPOSED` from earlier waves: `WI-0091`–`WI-0094`, `WI-0071`–`WI-0072`,
`WI-0074`, `WI-0082`, `WI-0084`, `WI-0087`, `WI-0088`, `WI-0090` and the older `WI-0041`–`WI-0043`. See
`docs/backlog/backlog-index.md`.
