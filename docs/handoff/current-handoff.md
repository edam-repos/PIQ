# PIQ Current Handoff

*Single entry point for resuming work. Updated at the end of every session.*

**Commit practice.** The agent commits its own verified work as part of each increment — build 0/0, both suites green, seam
passing, and a message naming the work item (`DEC-048`, `AGENTS.md` §4). `git push`, history rewrites and schema drops still
need a human decision. If `git status` is dirty at a handoff, treat that as a defect in the handoff, not as pending approval.

| Field | Value |
| :--- | :--- |
| **Session** | `Session: Stage-3-Wave-3.1..3.2` |
| **Wave range covered** | `WAVE-3.1` … `WAVE-3.2` — grouped range of **2 waves**, grouped up front by `DEC-095` and opened by `DEC-110` on the human lead's "approved. go" (2026-11-26) |
| **Work-item range** | `WI-0140` … `WI-0148` (+ `WI-0149`, `WI-0150` discoveries, `PROPOSED`) — nine items allocated in one block by this session's analysis |
| **Wave status** | **`DONE`** — `WAVE-3.1` (statistical ML engine) and `WAVE-3.2` (calibration loop) closed 2026-11-26. **Stage 3 has one wave left; `Stage-3-Wave-3.3` is `DEFERRED` until its own authorization** |
| **Last updated** | 2026-11-26 |
| **Completed in this session** | The recorded training set and its coverage · the platform's own ridge fit with a time-ordered hold-out · the risk-model read and the analogue search with their routes · the versioned MOIF weight contract · the calibration loop that records a proposal and applies nothing · seven decisions (`DEC-110`…`DEC-116`) · **+25 unit / +8 integration facts** · three routes, no package, no migration, no client page |
| **Next work item** | **`Session: Stage-3-Wave-3.3`** — wave range `WAVE-3.3`, single wave, seed `docs/handoff/Wave-3-3-Kickoff.md`. Status: **`DEFERRED` — it needs a Level-1 authorization decision before it opens, and it is a `Significant` deployment change (database location, identity, secret store).** **Item range: none yet**; its first act is the analysis that allocates `WI-0151` onward. No item is `READY` today; the carry-over list is §5 |

---

## 1. State of the Delivery

| WI | Title | Status | Evidence |
| :--- | :--- | :--- | :--- |
| `WI-0140` | The recorded training set and its coverage — what the platform can fit on | `DONE` | `src/PIQ.Domain/Analytics/ModelTrainingSet.cs` (`ModelObservation`, `TrainingSetCoverage`, `ModelTrainingSetBuilder.Build`/`Project`); **5 cases** — an absent member naming the 9 sessions it needs, 20 sessions → 12 rows with `TargetStart > WindowEnd`, the three features measured from the window, the projection carrying no outcome, the 4/121/1/61 band refusals |
| `WI-0141` | The deterministic ridge fit, the time-ordered hold-out and its error | `DONE` | `src/PIQ.Domain/Analytics/RidgeRegression.cs`, `RiskModelEvaluation.cs`; **7 cases** — an exact recorded relationship recovered (hold-out MAE < 0.5 vs a baseline far behind), `TrainingEndsBy < HoldOutStartsOn` with the embargo counted, 12 rows refused naming both floors, determinism, bands ordered by the estimate, empty design and negative penalty refused, a constant feature floored |
| `WI-0142` | The recorded risk-estimate read and its route | `DONE` | `RiskModelService`, `GET /api/analytics/risk-model?ids=&window=&horizon=` (`Risk.Execute`); **3 integration facts** — a 2 × 40-session fit with the split read back from the response, a 2-bar record answering `supports 0 window(s)`, an unknown id reported, analyst `403`, tokenless `401` |
| `WI-0143` | The recorded analogue search — similar windows and what followed them | `DONE` | `src/PIQ.Domain/Analytics/AnalogueDiscovery.cs`, `GET /api/opportunities/{id}/analogues` (`Analytics.Execute`); **5 unit + 1 integration** facts; no analogue overlaps the window it is compared to, distances ascending, `count` clamped to 10 |
| `WI-0144` | Prove the engine over the real system of record | `DONE` | 17 unit cases (5 + 7 + 5) and 5 integration facts over the host SQL Server; the 138 pre-existing integration facts still pass |
| `WI-0145` | The versioned MOIF weight set and the read that names it | `DONE` | `src/PIQ.Domain/Analytics/MoifWeightSet.cs`, `MoifCompositeCalculator.Compute(context, weights)` reporting `WeightVersion`/`WeightFingerprint`; **3 cases** — `MOIF-W1` sums to 1 and hashes stably, the band/sum refusals, the version named on the composite while the evidence fingerprint stays put |
| `WI-0146` | The calibration proposal: a bounded move with its evidence | `DONE` | `src/PIQ.Domain/Analytics/MoifCalibrationCalculator.cs`; **7 cases** — exactly two changes at ±2.00 points, the other five untouched, the sum exactly 1, 7 diagnostics of which 2 measure, the pair floor, the flat record, the band with no room, determinism |
| `WI-0147` | The proposal route and the lesson it records | `DONE` | `MoifCalibrationService`, `POST /api/analytics/moif/calibration?ids=` (`Analytics.Execute` + `Thesis.Modify`), a `Lesson` under `MOIF-WEIGHTS`; **3 integration facts** — 8 seeded pairs → `isProposed` + `memoryRecordId`, a cohort with no outcome refused with `holds 0 outcome pair(s)` and nothing recorded, analyst `403`, tokenless `401` |
| `WI-0148` | Prove the loop changes no stored score | `DONE` | The three stored composite scores of all eight members read before and after the proposal and asserted identical; no apply route exists in the host's route table; the constants in force are still `MOIF-W1` |
| `WI-0149` | The `ML.NET` package decision the title names — declined here | `PROPOSED` | `DEC-112` declined the package; referencing it is a `Significant` change needing the `DEC-096` shape and the §4 sign-off |
| `WI-0150` | A durable applied-weights record — the schema an apply path would need | `PROPOSED` | `DEC-115` keeps the weights a reviewed contract; a table, migration, capability and audit row are a `Significant` change of their own |

Full evidence record: `docs/validation/validation-index.md` (`WAVE-3.1..3.2` section). Wave closure: `docs/handoff/Wave-3-1-3-2.md`.
Decisions: `DEC-110` … `DEC-116` in `docs/handoff/decisions-log.md`.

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
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 639 passed / 0 failed → verified
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 146 passed / 0 failed → verified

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
this wave by scanning all **236** published files for each of the **10** non-trivial `.env` values (0 hits). No chart,
diagram or workbench asset comes from a CDN. Deep links are answered by the SPA fallback: `/dashboard/{id}` **200**,
`/surfaces/{id}` **200**, `/thesis-map/{id}` **200**, `/opportunities/{id}` **200**, `/workbench/screening` **200**,
`/workbench/memory` **200**, `/workbench/thesis/{id}` **200**, `/workbench/risk/{id}` **200**.

Database (SQL Server, integrated security, `PIQ_SystemOfRecord` — **47 tables, 8 applied migrations**; this wave added none):

```powershell
dotnet ef migrations list   --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
dotnet ef database update   --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
sqlcmd -S localhost -d PIQ_SystemOfRecord -E -h -1 -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.tables;"
# Do NOT pass a `sa` password: the local system of record accepts no SQL login ("Login failed for user 'sa'").
```

Search engine, memory and the agent bus (the compose group) — **required by the integration tests**:

```bash
docker compose up -d                     # postgres 5432, catalog-mssql 1434, rabbitmq 5672, one-shot PIQ_Catalog init
docker compose ps                        # all long-running services healthy
Get-Content src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql -Raw |
  docker exec -i piq-postgres psql -U postgres -d piq_digital_memory -v ON_ERROR_STOP=1
docker exec piq-rabbitmq rabbitmqctl -q list_queues -p piq name messages   # 16 piq.agent.tests.* queues, 0 messages
```

The statistical and calibration surfaces, end to end (Development; `pm` holds `Risk.Execute` and `Thesis.Modify`, the
analyst holds `Analytics.Execute` only):

```bash
curl -s ... /api/analytics/risk-model?ids={id},{id}&window=20&horizon=10   # Risk.Execute: fit, split, error, estimates
curl -s ... /api/opportunities/{id}/analogues?window=20&horizon=10&count=5 # Analytics.Execute: recorded neighbours
curl -s -X POST ... /api/analytics/moif/calibration?ids={id},{id}          # records a proposal; applies nothing
```

## 3. What Exists Now

```
PIQ.slnx · global.json (SDK 11.0.100 / latestPatch, DEC-077) · Directory.Build.props (C# 13, nullable,
                          warnings-as-errors) · compose.yaml (postgres, catalog-mssql, rabbitmq) · .env.example
src/PIQ.Domain/          Models (28 canonical files) · Security · Connectors
                         Interfaces (… IOpportunityBarRepository (ReadRecent/ReadAll), IOptionChainRepository,
                                     IPortfolioRiskRepository)
                         Analytics/ (… RecordedBarSeries, RecordedOptionChain, ForecastVarianceCalculator,
                                     MovingAverageSeries (WI-0102), BacktestRuleSet, RecordedBacktest, BacktestEngine,
                                     CorrelationMatrix (WI-0132), SectorConcentration (WI-0133),
                                     OptionChainExposure (WI-0134), ModelTrainingSet (WI-0140),
                                     RidgeRegression (WI-0141), RiskModelEvaluation (WI-0141), AnalogueDiscovery
                                     (WI-0143), MoifWeightSet (WI-0145), MoifCalibrationCalculator (WI-0146))
src/PIQ.Client.Shared/   package-free (DEC-061): Opportunity/Thesis/Metrics/Expectation/Event/Bar/Attribution/
                         OptionChain contracts, PiqClientJson (camelCase + name-only enums), PiqApiClient
                         (14 read methods), PiqResult, PiqCredentials, PiqSessionState, PiqAgentDrawerState,
                         PiqScoreScale/PiqScoreTone, PiqChartGeometry, PiqChartPayloads, PiqDiagramPayloads,
                         PiqTimeline, PiqDimensionLabels, PiqWorkbenchPayloads, PiqScreeningPayloads, PiqMemoryPayloads
src/PIQ.AgentEngine/     Model/ · Channels/ · Audit/ (turn + collaboration sinks) · Guardrails/ · Roles/ · Tools/ ·
                         Runtime/ · Bus/ (IAgentMessageBus, AgentBusOptions, AgentMessageLedger,
                                    InProcessAgentMessageBus, AgentBusTurnPump) ·
                         Collaboration/ (request, participant, outcome, coordinator) · AddPiqAgentEngine
src/PIQ.Messaging.RabbitMq/  MassTransit 8.5.7 + MassTransit.RabbitMQ 8.5.7 (DEC-096):
                         MassTransitAgentMessageBus · AgentBusWireEnvelope · AgentBusWireCodec ·
                         RabbitMqBusOptions · AddPiqRabbitMqAgentBus
src/PIQ.Infrastructure/  Security/ · Persistence/ (SqlServerDbContext, 23 entity configurations, 8 migrations;
                         Repositories/ … OpportunityBarRepository (6 000-session ReadAll), PortfolioRiskRepository) ·
                         Search/ · Catalog/ · Configuration/ · Connectors/
src/PIQ.Application/     AddPiqApplication · Opportunities/ · Financials/ · Thesis/ · Scheduling/ · Analytics/ ·
                         Memory/  (Analytics/ adds BacktestService (WI-0130), CorrelationService (WI-0132),
                         SectorConcentrationService (WI-0133), OptionExposureService (WI-0134),
                         RiskModelService (WI-0140…WI-0143) and MoifCalibrationService (WI-0145…WI-0148))
src/PIQ.WebAPI/          Program.cs (security, CORS, persistence, agents + bus transport, search, catalog, connectors,
                                     scheduler; the 501 names WI-0092/95/91) · Security/ · Contracts/ · Scheduling/ ·
                         Endpoints/ (Opportunity, Thesis, Analytics, Attribution, Expectation, EventIntelligence,
                                     Memory, ForecastVariance, BarSeries, OptionChain, Backtest,
                                     RiskAnalytics, OptionExposure, RiskModel (WI-0142/0143/0147), CohortQuery)
src/PIQ.Client.Wasm/     Layout/ · Shared/ · Components/ · Pages/ · wwwroot/js (price chart, mermaid, vendored assets)
tests/PIQ.UnitTests/     639 tests (+25 this wave: the training set, the ridge fit and its hold-out, the analogue search
                         and the versioned weight contract with the calibration loop)
tests/PIQ.IntegrationTests/ 146 tests (+8 this wave: the risk-model route, the analogue route, the calibration route)
docs/architecture/       PIQ-02 (×2 + Agent-Message-Bus), PIQ-04, PIQ-05, PIQ-06, PIQ-07
tools/                   Verify-SessionSeam.ps1 · Run-PiqTests.ps1 · piq-test-runner/
docs/handoff/            Wave closures … Wave-2-1-2-2, Wave-2-3-2-4, Wave-3-1-3-2; kickoffs … Wave-3-3;
                         decisions-log (DEC-001 … DEC-116)
```

## 4. Deliberate Scaffold Behaviour (do not mistake for a defect)

- **A model output is an estimate with a stated error** (`DEC-111`). `GET /api/analytics/risk-model` fits the platform's own
  linear model over recorded windows and serves the hold-out error beside every estimate. The target is forward realised
  volatility — a risk quantity — and no field is a price target, a rating, a direction or a recommendation.
- **The split is by time and the leakage is designed out** (`DEC-113`). Every training row's forward window ends before the
  hold-out's first forward window begins; the rows in between are embargoed and belong to neither set. There is no shuffle
  and no random seed anywhere in the fit.
- **Too few recorded rows is a named absence** (`DEC-111`, `DEC-113`). Below 26 rows (18 to fit, 8 to judge) the route serves
  `isAssessable = false`, the counts and a reason — not a model with a small sample. The production system of record holds
  **0 `TradeBars` rows**, so that is the answer a reader gets today; `WI-0136` is the procurement that would change it.
- **The engine is the platform's own arithmetic** (`DEC-112`). A closed-form ridge fit and a Gaussian elimination, no
  package: `ML.NET` is declined and logged as `WI-0149`, and the trade — a narrower model surface for arithmetic the
  platform tests — is recorded.
- **The fitted artifact is fingerprinted, not re-derived** (`DEC-113`). The digest covers the rows, the split boundary, the
  standardisation, the coefficients and the penalty; no cross-machine bit-reproducibility is claimed.
- **Analogue discovery is a description of the record** (`DEC-114`). It compares re-based paths by root-mean-square distance,
  never compares a window with itself or its own neighbours, and reports the recorded outcome that followed each neighbour.
  It is not a forecast and it concludes no direction.
- **The MOIF weights are a versioned contract** (`DEC-115`). `MoifWeightSet.Baseline` is `MOIF-W1` — exactly the constants the
  platform shipped — and every composite reports the version it used. A score recorded before a version change is
  reproducible by naming the version again; the old set is kept, never rewritten.
- **The calibration loop proposes and never applies** (`DEC-115`, `DEC-116`). `POST /api/analytics/moif/calibration` records a
  `Lesson` under `MOIF-WEIGHTS` with the version it read and the version it would create. **No route applies a proposal**, and
  the integration suite asserts the stored scores are identical before and after the call. Applying one is a reviewed
  contract version; the schema it would take is `WI-0150`.
- **A refusal is a result, not a lesson** (`DEC-116`). Below 8 recorded outcome pairs, below two measurable dimensions, or
  below a 0.15 coefficient spread, the loop returns its counts and writes nothing to the memory.
- **The proposal's step is bounded** to 2 points of the 0–100 score, the weights stay inside `0.05…0.30`, the other five
  dimensions are untouched and the seven still sum to one.
- **The new routes have no screen** (`DEC-108`'s precedent). They are HTTP reads proved by unit and host facts; a
  statistical surface waits for `WI-0114`/`WI-0096`.
- **A backtest is a replay, not a forecast** (`DEC-103`). `GET /api/opportunities/{id}/backtest` evaluates a moving-average
  crossover over the recorded bars and serves the coverage, the trades and the closed-trade statistics. It carries no
  rating, target or recommendation, and a rule set that cannot be evaluated answers `400` with the reason rather than a
  clamped approximation.
- **A signal never fills at its own session** (`DEC-105`). The signal reads a close; the trade executes at the next recorded
  open. A signal on the last recorded session opens nothing, and a trade still open when the window ends is served open —
  no exit price, no return, excluded from every ratio.
- **The platform evaluates the history it holds** (`DEC-104`). The read is bounded at 6 000 sessions and reports the true
  total; there is no "10+ years" claim and no bulk history: `WI-0136` is the procurement.
- **There is no portfolio** (`DEC-106`). The correlation, concentration and exposure reads take a **cohort** of 2 to 10
  opportunity ids; concentration weights are **equal weight**, Greek exposure is recorded Greek × recorded open interest,
  and neither is a portfolio number.
- **A correlation pair below 20 shared return sessions is absent** (`DEC-107`), with a reason, never zero; the diagonal is
  not served.
- **The risk reads require `Risk.Execute`** (`DEC-109`): the analyst can run a backtest and the analogue search
  (`Analytics.Execute`) but receives `403` for a cohort read. That is the capability model, not a routing accident. The
  calibration route needs `Analytics.Execute` **and** `Thesis.Modify`, because it computes a scoring proposal and writes the
  lesson that records it.
- **No options ingestion path exists.** `OptionContracts` has a reader and an exposure aggregate but no connector writer, so
  a production chain is empty and the exposure names the absence (`WI-0138`).
- **The bus is a transport, not a runtime.** `IAgentMessageBus` carries envelopes; `AgentBusTurnPump` runs a role's turns
  and must be driven. Nothing starts it in the API, so the engine is composed but idle and `POST /api/agents/execute` is
  `501` — with the true reason (`WI-0092`/`WI-0095`/`WI-0091`, `DEC-100`).
- **The in-process path is the default and needs no broker.** `PIQ:Agents:Bus:Transport` is `inprocess` in
  `appsettings.json`; Development configures `rabbitmq`, which connects lazily on first use.
- **Delivery is at-least-once** (`DEC-097`). A repeated `MessageId` is admitted once per process within a 4 096-entry window;
  beyond it a redelivery runs again and writes a second audit row with the same correlation. No exactly-once claim exists.
- **Queue topology is durable only.** Non-durable/auto-delete/exclusive receive endpoints break every later send with
  MassTransit 8.5.7 + RabbitMQ.Client 7.2.0 (`ObjectDisposedException: SemaphoreSlim`); the test host reuses
  `piq.agent.tests` (`PIQ-02-Agent-Message-Bus.md` §11).
- **The client has no data of its own.** Every number on screen came from the API; an empty list is a named empty state,
  a failed call its own reason. No fixtures, no samples, no client-side scores (`DEC-035`). The new statistical routes have
  no client path yet.
- **The workbench cannot write** (`DEC-090`). Every control is a link, the drawer button, the screening filter/sort or the
  memory search form; the thesis workbench says authoring is `WI-0112`.
- **Sign-in needs two credentials.** `PIQ:Security:RequireApplicationToken` is `true` in every environment, so the gateway
  wants the application token *and* the bearer token; a refresh signs you out by design; no token in `localStorage`.
- **The integration host starts Hangfire** (`WI-0127`, `PROPOSED`) because `AddPiqScheduling` reads configuration at
  registration, before the test host's override is composed. It is a real defect, not a property of the suite's design.
- **The system of record was empty during the host checks.** The integration suite seeds and cleans its own data; a proposal
  run leaves one `MOIF-WEIGHTS` lesson behind because the memory has no erasure route on this surface.
- **A local API run needs the Event Log provider filtered out** (see §2): the sandbox denies the source write and the host
  aborts on its first log line. Environment constraint, not a product defect.

## 5. Next Steps

**The next session is `Session: Stage-3-Wave-3.3`**, and it is **`DEFERRED`**: it opens only when a human decision records its
Level-1 authorization, as `DEC-110` did for this session. Its seed is `docs/handoff/Wave-3-3-Kickoff.md`.

| Session | Waves | State |
| :--- | :--- | :--- |
| `Stage-3-Wave-3.3` | Containerized microservices infrastructure | **`DEFERRED`** — next; seed `docs/handoff/Wave-3-3-Kickoff.md`; a `Significant` deployment change (database location, identity, secret store) |

**`WAVE-3.3` has no work items.** Its session opens with the analysis that creates them from **`WI-0151`** (this session's
blocks ended at `WI-0150`) and writes the section *with* its master-table row.

**It is the last wave the backlog defines.** There is no Stage 4 and no `WAVE-3.4`; when `WAVE-3.3` closes, the next session is
a human decision — a new stage, a `-Refinement` session over a closed wave, or one of the carry-overs — and it needs its own
recorded authorization. The seed for `WAVE-3.3` states this at its head so a reader cannot mistake it for a stop in the
middle of a roadmap.

Carry-over candidates, unchanged and still `PROPOSED` (not in the completed sessions' scope): `WI-0149` (the `ML.NET`
package decision), `WI-0150` (a durable applied-weights record), `WI-0136` (bulk historical EOD ingestion), `WI-0137` (a
recorded portfolio/position model), `WI-0138` (an options ingestion path), `WI-0139` (a risk surface over the cohort reads),
`WI-0127` (the test-host scheduler override), `WI-0112` (the thesis write path), `WI-0113` (a catalog read), `WI-0115` (the
memory narrative), `WI-0114` (the component-system procurement), `WI-0109`, `WI-0110`, `WI-0111`, `WI-0108`, `WI-0107`,
`WI-0106`, `WI-0104`, `WI-0101`, `WI-0097`, `WI-0096`, `WI-0091`–`WI-0095`, `WI-0082`, `WI-0084`, `WI-0087`, `WI-0088`,
`WI-0090`, `WI-0071`–`WI-0072`, `WI-0074` and `WI-0041`–`WI-0043`.

Deferred, not scheduled: a real Entra ID tenant (`DEC-017`), the PIQ 07 §6 stock-price prediction request (`WI-0068`), the
agent runtime (`DEC-046`), and the rest of the presentation stack (MudBlazor, Tailwind, bUnit — `DEC-061`/`DEC-089`/`WI-0114`).

## 6. Open Risks & Dependencies

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| The system of record holds **no recorded bars** | The risk model answers a named absence in production; only a seeded fixture is fitted | The coverage read is the honest input; `WI-0136` (bulk history) is the prerequisite for a model claim (`DEC-104`, `DEC-113`) |
| The next wave is a `Significant` deployment change | Database location, identity and secret store each need a human sign-off before the first manifest | The kickoff makes them day-one decisions; `AGENTS.md` §4/§5 put the sign-off before the work |
| A deployed browser client cannot hold the application token | The sign-in form asks an analyst for a shared secret | `WI-0097`; the tenant is `DEC-017` |
| `ML.NET` is declined but the title names it (`WI-0149`) | A later reader may read the decline as an omission | `DEC-112` records the trade; the package needs its own `DEC-096`-shaped decision |
| A weight proposal is recorded but cannot be applied (`WI-0150`) | The loop informs a human; it cannot change the contract itself | `DEC-115`: applying is a reviewed version; the stored record is `WI-0150` |
| The calibration loop's sample is a fixture | The production system of record holds no outcome pairs, so the loop refuses | The refusal carries its counts; the floors are `DEC-116`; eight seeded pairs are the integration fact |
| The analogue search reads one opportunity's own record | A cross-opportunity "similar setups" question is unanswered | `DEC-114` scopes it; a cross-name search is its own decision |
| The model's target is one risk quantity | A reader may over-read "risk score" as a verdict | The result states the target, the error and the non-goal in its own note (`DEC-111`) |
| `WI-0136`–`WI-0139` carry the group's honest absences | History, portfolio, options ingestion and surfaces stay missing | Every result names its absence; each is its own authorized change |
| The domain assembly in the bundle grew again (+132 027 B) | Every client download carries analytics code it does not use yet | Known and logged; `WI-0101` is the fix, and the file count is unchanged |
| The MassTransit 8.5.7 package decision awaits human ratification (`AGENTS.md` §4) | A package with licensing impact is in the build before a signature | `DEC-096` records version, licence, delivery and disposal; reversible by one project reference and one compose service |
| Delivery is at-least-once, not exactly-once | A redelivery beyond the 4 096-entry window runs a turn twice | `DEC-097`; the duplicate is visible as a second audit row with the same correlation |
| Nothing pumps the bus in the host (`WI-0092`) | The bus runs no turn until a pump is driven | `AgentBusTurnPump` is the loop a hosted service will drive (`DEC-100`); the route stays `501` with the true reason |
| A real model cannot be called (`DEC-046` open) | Agent explanations remain the deterministic stub's placeholder | The seam, bus, pump, guardrail and audit row are complete and proven; a provider is an adapter plus a decision |
| The integration host still starts Hangfire (`WI-0127`) | Slower hosts, shared-DB job writes, a base factory comment that is false | Logged `PROPOSED`; the fix changes production registration, so it is its own item |
| No component system is approved (`DEC-061`, restated by `DEC-089`) | Every future screen is hand-written and each wave re-litigates the procurement | `WI-0114` asks for an approval or a decision that the hand-written arm is the standard |
| `dotnet test` cannot start the VSTest host under this sandbox | VSTest aborts before a test runs | `tools/Run-PiqTests.ps1` (`DEC-050`); build Debug first and read the timestamp |
| The default `dotnet build` uses named-pipe helpers the sandbox can deny | `MSB3883` or "Build FAILED … 0 Error(s)" with no diagnostic | `--disable-build-servers -m:1 -nodeReuse:false` — verified 0/0 |
| The API cannot start with the default logging stack under this sandbox | `Win32Exception (5)` before the host listens | Filter the Event Log provider for a local run (§2); the integration suite is unaffected |
| The vendored Mermaid engine is 5 537 838 B raw / 1 188 818 B brotli | The diagram page downloads ~1.13 MB before it draws | Intended and measured (`DEC-083`), loaded lazily; `WI-0111` is the smaller build |
| The Plotly wrapper assembly is 5 082 393 B (852 728 brotli) | Every analyst downloads ~0.85 MB compressed | `WI-0106` (`PROPOSED`) |
| A deployed browser client cannot hold the application token | The sign-in form asks an analyst for a shared secret | `WI-0097` |
| CORS allow-list is configuration | A new client origin fails as a browser network error | Logged at startup; `ClientCorsTests` pin allow/deny |
| Edam is patched in place (`DEC-014`) | An upstream upgrade drops streaming | Re-apply the recorded edits or upstream them; the catalog suite is the check |
| Hangfire's serializer is Newtonsoft, pinned at 13.0.4 (`DEC-019`) | Dropping the pin reintroduces `NU1903` | The pin carries a comment naming the decision |

## 7. Discovered Items Logged, Not Executed

`WAVE-3.1..3.2` logged two `PROPOSED` items and absorbed nothing else. **`WI-0149`** — the `ML.NET` package decision the wave
title names, declined for this session and waiting for a `DEC-096`-shaped record and the `AGENTS.md` §4 sign-off.
**`WI-0150`** — a durable, versioned applied-weights record: table, migration, capability, audit row and the read the scorer
would use, so that a reviewed proposal could become the weights in force without a code change. Still `PROPOSED` from
earlier waves: `WI-0136`, `WI-0137`, `WI-0138`, `WI-0139`, `WI-0127`, `WI-0112`, `WI-0113`, `WI-0114`, `WI-0115`, `WI-0111`,
`WI-0110`, `WI-0109`, `WI-0108`, `WI-0107`, `WI-0106`, `WI-0104`, `WI-0101`, `WI-0097`, `WI-0096`, `WI-0095`, `WI-0094`,
`WI-0093`, `WI-0092`, `WI-0091`, `WI-0090`, `WI-0088`, `WI-0087`, `WI-0084`, `WI-0082`, `WI-0074`, `WI-0071`–`WI-0072` and
`WI-0041`–`WI-0043`. See `docs/backlog/backlog-index.md`.
