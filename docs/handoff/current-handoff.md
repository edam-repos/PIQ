# PIQ Current Handoff

*Single entry point for resuming work. Updated at the end of every session.*

**Commit practice.** The agent commits its own verified work as part of each increment — build 0/0, both suites green, seam passing, and a message naming the work item (`DEC-048`, `AGENTS.md` §4). `git push`, history rewrites and schema drops still need a human decision. If `git status` is dirty at a handoff, treat that as a defect in the handoff, not as pending approval.

| Field | Value |
| :--- | :--- |
| **Session** | `Session: Stage-1-Wave-1.5` |
| **Wave range covered** | `WAVE-1.5` — five work items (`WI-0030` … `WI-0034`), one wave, one session |
| **Work-item range** | `WI-0030` … `WI-0034`; discoveries `WI-0091` … `WI-0094` logged `PROPOSED` |
| **Wave status** | `DONE` — `WAVE-1.5` closed 2026-11-21; `WAVE-1.6` is the next session |
| **Last updated** | 2026-11-21 |
| **Completed in this session** | `WI-0030` model seam · deterministic stub · bounded per-role channels · audit row · `WI-0031` eight role contracts over five read tools · `WI-0032` read-only tool surface and the guardrail that refuses a write · `WI-0033` Digital Investment Memory · `WI-0034` forecast variance and calibration |
| **Next work item** | `WI-0035` (`PROPOSED` → set `READY`) — in a **new** session (`Session: Stage-1-Wave-1.6`); open with `docs/handoff/Wave-1-6-Kickoff.md` |

---

## 1. State of the Delivery

| WI | Title | Status | Evidence |
| :--- | :--- | :--- | :--- |
| `WI-0030` | Agent engine infrastructure & in-process Channels | `DONE` | `IAgentModelClient` + `AgentModelRequest`/`AgentModelResponse` (digests over ask and answer, never the clock — `DEC-039`) with `DeterministicAgentModelClient` as the shipped answerer (`DEC-046`); `AgentChannelRouter` gives each role a bounded inbox **and** a bounded replies queue (`FullMode.Wait`) so a full queue holds its producer and an answer cannot be re-read as a turn (`DEC-056`); `AgentTurnExecutor` writes exactly one `AgentTurnRecord` per exit — completed, refused, failed, timed out, cancelled (`DEC-055`); `AgentTurnDispatcher` drains one role's inbox and routes the answer back. 29 unit facts + 2 host facts |
| `WI-0031` | The eight specialised agent roles | `DONE` | `AgentRoleContract` + `AgentRoleCatalog`: a role is data (identity name, purpose, instruction, allowed read tools), the executor attaches the instruction and never the message, and the guardrail refuses a tool the role's contract does not name (`DEC-058`). Five read tools over the existing repositories: `read-thesis`, `read-metrics`, `read-events`, `read-attribution`, `read-memory`. `AgentRoleContractTests` (7) + a host fact that reads an ingested thesis and proves the News Analyst is refused it |
| `WI-0032` | Guardrail middleware | `DONE` | Three locks (`DEC-057`): `IAgentReadTool` has no write member; `ReadOnlyAgentToolbox` is a closed world of read tools; `AgentGuardrail.IsWriteShaped` refuses a write-stating name *before* the registry, and an answer with no evidence fingerprint is refused as ungrounded. Refusals are results, not exceptions. `AgentGuardrailTests` (15, including a theory over seven real write paths proving the registered tool is never reached) + `AgentGuardrailHostTests` (3) |
| `WI-0033` | Digital Investment Memory repository | `DONE` | PostgreSQL `memory_records` (post-mortems, lessons, outcome narratives) with a generated `tsvector`; `piq_search_memory` ranks those records **and** the indexed facts in one `UNION`, returning identifiers rather than copies (`DEC-059`, `DEC-045`). `MemoryRecordRules` (pure) refuse the unfindable and the future-dated; `POST /api/memory/records`, `GET /api/memory/records/{id}`, `GET /api/memory/search`. `MemoryRecordRulesTests` (9) + `MemoryRecordTests` (3), including a lesson surviving its opportunity |
| `WI-0034` | Forecasting variance analysis engine | `DONE` | `ForecastVarianceCalculator` judges the recorded variance (never recomputed), reports mean absolute miss, signed bias, worst miss, realised accuracy and the calibration gap against a ten-point band; `POST …/forecast-variance/calibration` records the analysis as a memory learning log instead of editing a past score (`DEC-060`). `ForecastVarianceCalculatorTests` (10) + `ForecastVarianceTests` (2), which drive expectation → outcome → analysis → learning log over HTTP |

Full evidence record: `docs/validation/validation-index.md` (`WAVE-1.5` section). Wave closure:
`docs/handoff/Wave-1-5.md`. Decisions taken: `DEC-055` … `DEC-060` in `docs/handoff/decisions-log.md`.

## 2. Verification Commands

```powershell
dotnet build PIQ.slnx -c Release                 # 0 warnings, 0 errors                    → verified 2026-11-21

# `dotnet test` CANNOT start the VSTest host in this session (Win32Exception (5), and no configuration changes
# that). The supported gate is the in-process runner in tools/ (`WI-0073`, `DEC-050`). It executes
# tests/<Suite>/bin/Debug/net10.0, so BUILD DEBUG FIRST or it reports a stale assembly — the summary prints the
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 347 passed / 0 failed → verified
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 105 passed / 0 failed → verified

dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj   # Development: scheduler on, agents on, local dev tokens enabled
pwsh -File tools/Verify-SessionSeam.ps1                 # 7 checks passed, exit 0
```

Database (SQL Server, integrated security, `PIQ_SystemOfRecord` — **47 tables, 7 migrations**):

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
# The script is idempotent and now also creates memory_records and piq_search_memory (WI-0033).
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
                         Analytics/ ThesisHealthCalculator, ThesisLifecycleTransitions, FinancialGrowthCalculator,
                                    ThesisContentRevisions, ThesisInvariants, MoifScoring(+Contracts, Engine,
                                    DimensionScorers), MoifCompositeCalculator, EvidenceDepthCalculator,
                                    PredictabilityCalculator, RiskProfileScorer, EventSensitivityCalculator,
                                    OpportunityScoringSnapshot, ExpectationGovernanceCalculator(+Snapshot),
                                    ExpectationSubmissionRules, PerformanceAttributionCalculator(+Inputs),
                                    EventImpactCalculator, EventReactionMeasurer, EventScoreAdjustmentCalculator,
                                    MemoryRecordRules, ForecastVarianceCalculator
src/PIQ.AgentEngine/     Model/ (IAgentModelClient, request/response, fingerprints, deterministic stub)
                         Channels/ (envelope, two-queue bounded router)
                         Audit/ (turn record, sink, in-memory sink)
                         Guardrails/ (read tool, toolbox, guardrail recogniser, guardrailed runner, tool names)
                         Roles/ (role contract, the eight contracts, catalog)
                         Tools/ (five read tools + argument helper)
                         Runtime/ (turn executor, dispatcher, result) · AgentOptions · AddPiqAgentEngine
src/PIQ.Infrastructure/  Security/ · Persistence/ (SqlServerDbContext, 23 entity configurations, 7 migrations,
                                     Repositories/ Opportunity, Thesis, FinancialPerformance, OpportunityMetrics,
                                     ExpectationGovernance, PerformanceAttribution, EventRecalibration)
                         Persistence/Scripts/init_postgres_tsvector.sql (knowledge_search, event_metadata,
                                     memory_records, piq_search_documents, piq_search_memory)
                         Search/ (knowledge search, event metadata, memory repository, PostgreSqlDbContext)
                         Catalog/ · Configuration/ · Connectors/ (5 connectors, ingestion, metadata factory, readers)
src/PIQ.Application/     ApplicationServiceCollectionExtensions (AddPiqApplication)
                         Opportunities/ · Financials/ · Thesis/ · Scheduling/
                         Analytics/ (… EventImpactService, ForecastVarianceService)
                         Memory/ (MemoryService)
src/PIQ.WebAPI/          Program.cs · Security/ · Contracts/ · Scheduling/
                         Endpoints/ (Opportunity, Thesis, Analytics, Attribution, Expectation, EventIntelligence,
                                    Memory, ForecastVariance)
src/PIQ.Client.Wasm/     Blazor WASM template shell (unmodified — WAVE-1.6)
tests/PIQ.UnitTests/     347 tests
tests/PIQ.IntegrationTests/ 105 tests
docs/architecture/       PIQ-02 (×2), PIQ-04, PIQ-05, PIQ-06, PIQ-07
tools/                   Verify-SessionSeam.ps1 · Run-PiqTests.ps1 (the gate; DEC-050) · piq-test-runner/
docs/handoff/            Wave-1-1 … Wave-1-5.md closures, Wave-1-2 … Wave-1-6 Kickoffs,
                         decisions-log.md (DEC-001 … DEC-060)
```

## 4. Deliberate Scaffold Behaviour (do not mistake for a defect)

- `GET /api/opportunities` answers **real rows**; an empty collection means nothing was ingested yet.
- `GET /api/opportunities/{id}/metrics` is a **live calculation** and writes nothing. Only
  `POST …/metrics/assessments` records scores.
- A dimension that cannot be scored is **absent from the composite**; read `AvailableDimensionCount` and the rationale
  before the number.
- `GET …/expectations` returns `IsAssessable = false` with empty scenarios when no `ExpectationRecord` exists. Recording
  an expectation is now possible (`WI-0081`) and so is recording its outcome (`WI-0089`).
- `POST …/attribution` answers **409 `NotAttributable`** when the recorded window is shorter than two usable bars, and a
  second POST for the same measurement date **replaces** the row. `SharpeRatio: null` is an absence, not zero.
- The two event tables have two routes because they really do have two keys: `POST /api/events/{id:guid}/recalibrate` and
  `POST /api/events/industry/{id:int}/recalibrate`; each answers **404** for the other's identity (`WI-0086`).
- An **immaterial** event still records a recalibration with all three adjustments zero and no notification; a filing
  that records no movement is measured from the sessions around it (`DEC-047`).
- `GET /api/events/metadata` returns the `jsonb` payload as JSON with `payloadParsed`; a `contains` filter that is not a
  JSON object is refused with **400**.
- `POST /api/opportunities/{id}/expectations` answers **201** new, **200** repeat of an unresolved row, **400** with the
  rule's reason, **404** unknown opportunity. The outcome route answers **201** recorded, **200** the same value again,
  **409** a different one (`DEC-054`).
- `POST /api/agents/execute` still answers **501**: the engine is composed (`IAgentModelClient`, channels, executor,
  roles, guardrail) but the route has no role contract to invoke — `WI-0092` is the hosted loop that would run a turn.
  `PIQ:Agents:Enabled` is **false** outside Development and the engine refuses every turn before consulting a model.
- `GET /api/memory/search` answers with `results: []` and a note when there is no query or no match — an empty memory
  result is a fact, not a guess. A memory record is **history**: there is no update route (`DEC-059`).
- `POST …/forecast-variance/calibration` answers **409** when nothing recorded can be judged, and **201** when it wrote a
  learning log; the analysis is a live read and records nothing (`DEC-060`).
- `GET /api/notifications` returns **every** notification: there is no recipient column yet (`WI-0087`).
- The scheduler is **off** in `appsettings.json` and on in `appsettings.Development.json`; test hosts keep it off.
- An unconfigured connector is hidden from `IConnectorProviderRegistry.Resolve` but listed in `Availability` (`DEC-024`).

## 5. Next Steps

`WAVE-1.5` is closed. **Do not extend this session** — per `AGENTS.md` §7, open a new session and seed it with
`AGENTS.md`, `project-specifications.md`, the backlog's `Wave 1.6` section, `Wave-1-5.md`, `decisions-log.md`
(`DEC-046` … `DEC-060`) and `Wave-1-6-Kickoff.md`.

1. **`WAVE-1.6`** (`Session: Stage-1-Wave-1.6`) — the Blazor WASM shell (Category A), the 6-zone dashboard, the dual
   charting stack and the four analyst workbenches. Start at `WI-0035`.
2. **Carry-over candidates** — `WI-0091` (a bound on a role's turn rate), `WI-0092` (a hosted turn loop), `WI-0093`
   (a deterministic tie-break in the metadata page), `WI-0094` (agent capabilities versus the read-only surface),
   `WI-0082` (option-chain and dividend ingestion), `WI-0084`, `WI-0087`, `WI-0088`, `WI-0090`, `WI-0071`–`WI-0072`,
   `WI-0074` and the older `WI-0041`–`WI-0043`.
3. **Deferred, not scheduled** — a real Entra ID tenant (`DEC-017`), the PIQ 07 §6 stock-price prediction request
   (`WI-0068`, which contradicts the platform's non-goal and needs a Level-1 decision) and the agent runtime itself: the
   package decision `DEC-046` is still open and is a human's to make.

## 6. Open Risks & Dependencies

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| `dotnet test` cannot start the VSTest host (`Win32Exception (5)`) | Gate numbers come from the in-process runner in `tools/` | `tools/Run-PiqTests.ps1` is repository-owned, builds the runner on demand and passes a real `-Filter`; it still runs **Debug** output, so build Debug first — the summary prints the assembly build time |
| The build gate needs named pipes, which the confined sandbox denies (`MSB3883` on `\\.\pipe\LOCAL\dotnet_…`) | A build fails with "0 errors" and no project output | Run the gate with full file/process access, or disable the MSBuild/compiler server — an environment constraint, not a code defect (recorded 2026-11-21) |
| No agent runtime is approved (`DEC-046` open) | A real model cannot be called | The seam, channels, roles, guardrail and audit row are complete and proven against the deterministic stub; a runtime is an adapter plus a configuration key |
| Nothing runs a role's turn loop in the host (`WI-0092`) | The engine is composed but idle; `POST /api/agents/execute` is still 501 | The dispatcher is a sequence a hosted service can drive; the gap is logged, not hidden |
| Nothing bounds a role's turn *rate* (`WI-0091`) | A real provider would be billed per turn with no ceiling | Queue size is bounded; the rate budget is the next gap to close before a provider is added |
| Agent identities hold `Analytics.Execute` (`WI-0094`) | The identity layer authorizes a score write the tool boundary refuses | The tool surface refuses it and a test proves the refusal; reconciling the grant is `WI-0094` |
| A memory record outlives its opportunity (`DEC-059`) | An `OpportunityId` may name a row that no longer exists | Intended: the symbol travels with the record so it can still be found |
| The PostgreSQL script must be re-applied after a schema change | A host without `memory_records` cannot record a lesson | Idempotent script, documented in §2; the integration suite fails loudly if it was not applied |
| A score can be recomputed over thin evidence and look authoritative | A 2-dimension composite reads like a 7-dimension one | `AvailableDimensionCount` and the rationale are stored with every assessment |
| Notifications have no recipient (`WI-0087`) | Every user sees every notification | Logged; single-tenant scope would need a recorded decision instead |
| Ingestion commits SQL before the PostgreSQL projection | Search/metadata can lag the system of record | `WI-0072` (outbox or reconciliation); `piq-memory-maintenance-monthly` rebuilds the projection |
| Only one PostgreSQL container can bind 5432 | `piq-postgres`, `edam-postgres`, `aletheia-postgres` conflict | `DEC-012`: `docker compose up -d` owns PostgreSQL |
| Edam is patched in place (`DEC-014`) | An upstream upgrade drops streaming | Re-apply the recorded edits or upstream them; the catalog suite is the check |
| Hangfire's serializer is Newtonsoft, pinned at 13.0.4 (`DEC-019`) | Dropping the pin reintroduces `NU1903` | The pin carries a comment naming the decision |

## 7. Discovered Items Logged, Not Executed

`WAVE-1.5` logged four `PROPOSED` items and absorbed none of them: `WI-0091` (a role's turn rate is unbounded),
`WI-0092` (the turn loop is not hosted), `WI-0093` (the event-metadata page has no tie-break, so `take` is not stable) and
`WI-0094` (agent identities hold a score-writing capability that the tool surface refuses). Still `PROPOSED` from earlier
waves: `WI-0071`–`WI-0072`, `WI-0074`, `WI-0082`, `WI-0084`, `WI-0087`, `WI-0088`, `WI-0090` and the older
`WI-0041`–`WI-0043`. See `docs/backlog/backlog-index.md`.
