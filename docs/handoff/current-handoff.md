# PIQ Current Handoff

*Single entry point for resuming work. Updated at the end of every session.*

**Commit practice.** The agent commits its own verified work as part of each increment — build 0/0, both suites green, seam passing, and a message naming the work item (`DEC-048`, `AGENTS.md` §4). `git push`, history rewrites and schema drops still need a human decision. If `git status` is dirty at a handoff, treat that as a defect in the handoff, not as pending approval.

| Field | Value |
| :--- | :--- |
| **Session** | `Session: Stage-1-Wave-1.4-Refinement` |
| **Wave range covered** | `WAVE-1.4` — six work items (`WI-0024` … `WI-0029`), then a refinement closing its recorded gap `WI-0085` |
| **Work-item range** | `WI-0024` … `WI-0029`, refinement `WI-0073`, `WI-0079`, `WI-0080`, `WI-0081`, `WI-0083`, `WI-0085`, `WI-0086`, `WI-0089` |
| **Wave status** | `DONE` — `WAVE-1.4` closed 2026-11-16 and refined 2026-11-21; `WAVE-1.5`, `WAVE-1.6` still ahead |
| **Last updated** | 2026-11-21 |
| **Completed in this session** | `WI-0024` MOIF 7-dimension scoring · `WI-0025` composite intelligence persisted · `WI-0026` expectation governance & scenarios · `WI-0027` total return attribution · `WI-0028` event ingestion with `jsonb` metadata · `WI-0029` event impact scoring & recalibration · `WI-0073` repository-owned gate · `WI-0079` per-opportunity macro identity · `WI-0080` event metadata read surface · `WI-0081` expectation submission · `WI-0083` assessment names its measure · `WI-0089` expectation outcomes · `WI-0085` measured event impact · `WI-0086` industry event route |
| **Next work item** | `WI-0030` (`PROPOSED` → set `READY`) — in a **new** session (`Session: Stage-1-Wave-1.5`); open with `docs/handoff/Wave-1-5-Kickoff.md` |

---

## 1. State of the Delivery

| WI | Title | Status | Evidence |
| :--- | :--- | :--- | :--- |
| `WI-0024` | MOIF 7-dimension scoring | `DONE` | Seven pure scorers (`MarketStructure`, `SecurityStrength`, `TechnicalConfirmation`, `ContractQuality`, `RiskReward`, `HistoricalAnalogue`, `ThesisIntegrity`) over `MoifScoringContext`, assembled by `MoifScoringEngine` on the shared arithmetic in `MoifScoring` (`DEC-035`); a dimension that cannot be scored reports `Unavailable(reason)` and drops out of the mean instead of scoring zero. `MoifDimensionScorersTests` (14) pin every path with hand-computed values (56 / 79.58 / 86.59 / 89.81 / 17.19 and thesis 62.5) |
| `WI-0025` | Composite intelligence score, persisted | `DONE` | `MoifCompositeCalculator` weighted mean renormalised over the available dimensions, with `RiskProfileScorer` (upward, `DEC-041`), `EvidenceDepthCalculator` (confidence), `PredictabilityCalculator` (stability, `DEC-040`), `EventSensitivityCalculator` and thesis health; fingerprint over the evidence only (`DEC-039`). `IOpportunityMetricsService` + `OpportunityMetricsRepository` persist `OpportunityMetrics` **and** an `OpportunityMetricAssessments` row (scores, dimension count, rationale, fingerprint, JSON detail, event deltas). `MoifCompositeCalculatorTests` (7) + `OpportunityMetricsTests` (6) |
| `WI-0026` | Expectation governance & scenario analysis | `DONE` | `ExpectationGovernanceCalculator` analyses the latest recorded measure — anchor (mean), dispersion (population σ floored at 5 % of the anchor), Bull/Base/Bear at ±2σ with half-σ bands, realised variance and resolved share (`DEC-042`); confidence and predictability are read off the stored metrics, never recomputed. `ExpectationGovernanceRepository` + `ExpectationGovernanceService` + `/api/opportunities/{id}/expectations` (`GET /`, `GET /scenarios`, `POST /assessments`). `ExpectationGovernanceCalculatorTests` (9) + `ExpectationGovernanceTests` (4) |
| `WI-0027` | Total return attribution | `DONE` | `PerformanceAttributionCalculator` resolves the strategy from the recorded contracts, measures capital gain on `Close` (never `AdjustedClose`), prices premium from recorded mids, sums recorded dividends and returns parts that reconcile by construction; `SharpeRatio` is `null` when undefined (`DEC-044`). `PerformanceAttributionRepository`/service record one row per measurement date, so re-attribution replaces the session. `PerformanceAttributionCalculatorTests` (13) + `PerformanceAttributionTests` (4) |
| `WI-0028` | Event ingestion + `jsonb` metadata | `DONE` | `EventMetadataFactory` + `CanonicalIngestionService` write one PostgreSQL `EventMetadataEntry` per corporate (`Filing`) and industry (`Macroeconomic`) event, identity `DeterministicGuid("event-metadata|" + ingestion fingerprint)` so a replay updates instead of duplicating (`DEC-043`). `EventMetadataIngestionTests` (3) |
| `WI-0029` | Event impact scoring & recalibration | `DONE` | `EventImpactCalculator` (classification precedence, 25-point material band, 40-point notification threshold, assumption matching) + `EventScoreAdjustmentCalculator` (opportunity −magnitude/4 / risk +magnitude/4 / confidence −magnitude/4; positive mirrored at /8) + `EventImpactService` running resolve → assess → classify → recompute through `IOpportunityMetricsService`, recording the deltas beside the composite (`DEC-041`). Routes `POST /api/events/{id}/recalibrate`, `GET /api/opportunities/{id}/recalibrations`, `GET /api/notifications`, `POST /api/notifications/{id}/read`. `EventImpactCalculatorTests` (19) + `EventScoreAdjustmentCalculatorTests` (10) + `EventIntelligenceEndpointTests` (1) + `EventRecalibrationTests` (6) + `NotificationEndpointTests` (2) |
| `WI-0085` | Event impact measured from recorded evidence | `DONE` | `EventReactionMeasurer` (pure): 60-session baseline (20 minimum), 5-session reaction window, baseline drift subtracted, 2 points per percent of abnormal return, capped at one 25-point band (`DEC-047`). `EventImpactService.MeasureReactionAsync` measures only when all three recorded impacts are zero, carries the measurement into the recalibration rationale, and leaves industry events unmeasured by design. `EventReactionMeasurerTests` (8) + `EventReactionMeasurementTests` (2) — the latter ingests 70 quiet sessions and a ten-percent fall, records a filing exactly as the SEC reader would, and drives magnitude 80 and a `Critical` notification over HTTP with no test-written impact. |
| `WI-0086` | Industry event addressed by its own key | `DONE` | `POST /api/events/industry/{eventId:int}/recalibrate` (`Analytics.Execute`) wired to `RecalibrateIndustryEventAsync`; the corporate route points at it instead of promising a `404`. `EventIntelligenceEndpointTests` asserts all five routes and capabilities from endpoint metadata; `IndustryEventRouteTests` recalibrates a recorded `Regulatory` event over HTTP — magnitude 0, recorded `Negative` kept, no adjustments, no notification — and proves both `404`s. Identity unification stayed open as `WI-0088`. |

Full evidence record: `docs/validation/validation-index.md` (`WAVE-1.4` section). Wave closure:
`docs/handoff/Wave-1-4.md`. Decisions taken: `DEC-035` … `DEC-047` in `docs/handoff/decisions-log.md`.

## 2. Verification Commands

```powershell
dotnet build PIQ.slnx -c Release                 # 0 warnings, 0 errors                    → verified 2026-11-16

# `dotnet test` CANNOT start the VSTest host in this session (Win32Exception (5), and no configuration changes
# that). The supported gate is the in-process runner in tools/ (`WI-0073`, `DEC-050`). It executes
# tests/<Suite>/bin/Debug/net10.0, so BUILD DEBUG FIRST or it reports a stale assembly — the summary prints the
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 275 passed / 0 failed → verified
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 97 passed / 0 failed → verified

dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj   # Development: scheduler on, local dev tokens enabled
pwsh -File tools/Verify-SessionSeam.ps1                 # 7 checks passed, exit 0
```

Database (SQL Server, integrated security, `PIQ_SystemOfRecord` — **47 tables, 7 migrations**):

```powershell
dotnet ef migrations list   --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
dotnet ef database update   --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
# Do NOT pass a `sa` password: the local system of record accepts no SQL login ("Login failed for user 'sa'").
```

Search engine (PostgreSQL 17 container, `piq_digital_memory`) — **required by the integration tests**:

```bash
docker compose up -d                     # postgres + catalog-mssql + one-shot PIQ_Catalog init
Get-Content src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql -Raw |
  docker exec -i piq-postgres psql -U postgres -d piq_digital_memory -v ON_ERROR_STOP=1
```

The intelligence surfaces, end to end (Development, `analyst` for reads, `pm` for writes):

```bash
curl -s ... /api/opportunities/{id}/metrics                          # live score, nothing persisted
curl -s ... /api/opportunities/{id}/metrics/dimensions               # the seven sub-scores with reasons
curl -s -X POST ... /api/opportunities/{id}/metrics/assessments      # Analytics.Execute: persist scores + evidence
curl -s ... /api/opportunities/{id}/metrics/assessments?take=20      # the recorded history
curl -s ... /api/opportunities/{id}/expectations                     # governance state
curl -s ... /api/opportunities/{id}/expectations/scenarios           # Bull/Base/Bear preview, nothing persisted
curl -s -X POST ... /api/opportunities/{id}/expectations/assessments # Analytics.Execute
curl -s -X POST ... /api/opportunities/{id}/attribution              # decompose the current window
curl -s ... /api/opportunities/{id}/attribution                      # latest + history
curl -s -X POST ".../api/events/{eventId}/recalibrate"               # Analytics.Execute: four-step pipeline
curl -s ... /api/notifications?unreadOnly=true&take=50               # Opportunity.Read
curl -s -X POST ... /api/notifications/{notificationId}/read         # Opportunity.Update
```

## 3. What Exists Now

```
PIQ.slnx · Directory.Build.props (C# 13, nullable, warnings-as-errors) · compose.yaml · .env.example
src/PIQ.Domain/          Models (25 canonical files, incl. OpportunityMetricAssessment, ExpectationScenarioAssessment,
                         EventRecalibration, UserNotification) · Security · Connectors
                         Interfaces (… I/OpportunityMetrics, ExpectationGovernance, PerformanceAttribution,
                                     EventRecalibration)
                         Analytics/ ThesisHealthCalculator, ThesisLifecycleTransitions, FinancialGrowthCalculator,
                                    ThesisContentRevisions, ThesisInvariants, MoifScoring(+Contracts, Engine,
                                    DimensionScorers), MoifCompositeCalculator, EvidenceDepthCalculator,
                                    PredictabilityCalculator, RiskProfileScorer, EventSensitivityCalculator,
                                    OpportunityScoringSnapshot, ExpectationGovernanceCalculator(+Snapshot),
                                    PerformanceAttributionCalculator(+Inputs), EventImpactCalculator,
                                    EventScoreAdjustmentCalculator
src/PIQ.Infrastructure/  Security/ · Persistence/ (SqlServerDbContext, 23 entity configurations, 7 migrations,
                                     Repositories/ Opportunity, Thesis, FinancialPerformance, OpportunityMetrics,
                                     ExpectationGovernance, PerformanceAttribution, EventRecalibration)
                         Persistence/Scripts/init_postgres_tsvector.sql · Search/ · Catalog/
                         Configuration/ (DotEnvFile, EnvironmentPlaceholders)
                         Connectors/ (ConnectorOptions, ProviderRequestGate, ProviderHttpClient, 5 connectors,
                                     ConnectorProviderRegistry, CanonicalIngestionService, EventMetadataFactory,
                                     Normalization/ 5 readers)
src/PIQ.Application/     ApplicationServiceCollectionExtensions (AddPiqApplication)
                         Opportunities/ · Financials/ · Thesis/ · Scheduling/
                         Analytics/ (OpportunityMetrics*, ExpectationGovernance*, PerformanceAttribution*,
                                     EventImpact*/EventImpactService, EventScoreAdjustmentCalculator consumers)
src/PIQ.AgentEngine/     (empty — WAVE-1.5)
src/PIQ.WebAPI/          Program.cs · Security/ · Contracts/ · Scheduling/
                         Endpoints/ (Opportunity, Thesis, Analytics, Attribution, Expectation, EventIntelligence)
src/PIQ.Client.Wasm/     Blazor WASM template shell (unmodified — WAVE-1.6)
tests/PIQ.UnitTests/     255 tests
tests/PIQ.IntegrationTests/ 82 tests
docs/architecture/       PIQ-02 (×2), PIQ-04, PIQ-05, PIQ-06, PIQ-07
tools/                   Verify-SessionSeam.ps1 · Run-PiqTests.ps1 (the gate; DEC-050) · piq-test-runner/
docs/handoff/            Wave-1-1 … Wave-1-4.md closures, Wave-1-7/1-10/1-11/1-12.md, Wave-1-2 … Wave-1-5 Kickoffs,
                         decisions-log.md (DEC-001 … DEC-046)
```

## 4. Deliberate Scaffold Behaviour (do not mistake for a defect)

- `GET /api/opportunities` answers **real rows**; an empty collection means nothing was ingested yet.
- `GET /api/opportunities/{id}/metrics` is a **live calculation** and writes nothing. Only
  `POST …/metrics/assessments` records scores; until it runs, a stored score is whatever ingestion wrote.
- A dimension that cannot be scored is **absent from the composite**, and the assessment records how many dimensions
  were available. A low score with 2 available dimensions is a thin score, not a bad company — read
  `AvailableDimensionCount` and the rationale before the number.
- `GET …/expectations` returns `IsAssessable = false` with empty scenarios when no `ExpectationRecord` exists. The
  platform still has **no route that records an expectation** (`WI-0081`); the governance engine reads rows only
  ingestion or a fixture can create.
- `POST …/attribution` answers **409 `NotAttributable`** when the recorded window is shorter than two usable bars, and
  a second POST for the same measurement date **replaces** the row instead of appending.
- `SharpeRatio: null` means the window never dispersed enough to define one; it is not zero, and a client must not
  render it as `0.00`.
- The two event tables have two routes because they really do have two keys: `POST /api/events/{id:guid}/recalibrate`
  for a corporate event and `POST /api/events/industry/{id:int}/recalibrate` for an industry one. Each answers **404**
  for an identity belonging to the other table — that is the guard, not a missing feature (`WI-0086`). Unifying the
  identity is `WI-0088`.
- An **immaterial** event (nothing measured, or a neutral classification) still records a recalibration with all three
  adjustments zero and no notification. A filing that records no movement is measured from the sessions around it
  (`DEC-047`), so "nothing moved" now means the reaction was measured as flat — or that it could not be measured yet,
  which the recalibration says in words instead of implying a considered zero.
- `GET /api/events/metadata` returns the `jsonb` payload as JSON, with `payloadParsed` false meaning the stored text was not valid JSON and travels as a string. A `contains` filter that is not a JSON object is refused with **400** — the store can only serve an object predicate, and answering "matched nothing" would hide that.
- `POST /api/opportunities/{id}/expectations` answers **201** for a new row, **200** when the submission repeats an unresolved expectation (the same row comes back and nothing is written — a duplicate would move the governance anchor), **400** with the rule`s reason, **404** for an unknown opportunity. It needs `Thesis.Modify`, so an `analyst` can read the record but not set it.
- `POST /api/opportunities/{id}/expectations/{expectationId}/outcome` answers **201** recorded, **200** for a retry of the same value and **409** for a different one: a recorded outcome is history, and a correction trail is still `PROPOSED` (`WI-0090`). The status names the direction of the value, not whether the outcome was good — an above-plan cost is `Exceeded`.
- `GET /api/notifications` returns **every** notification in the system: there is no recipient column yet
  (`WI-0087`). Acknowledging needs `Opportunity.Update`, so an `analyst` can read the list and is refused the ack.
- `POST /api/agents/execute` still answers **501** — the agent engine is `WAVE-1.5`.
- The scheduler is **off** in `appsettings.json` and on in `appsettings.Development.json`; test hosts keep it off
  (`PIQ:Scheduling:Enabled = false`), so no suite starts a job server.
- An unconfigured connector is hidden from `IConnectorProviderRegistry.Resolve` but listed in `Availability`, and the
  startup log names it (`DEC-024`).

## 5. Next Steps

`WAVE-1.4` is closed. **Do not extend this session** — per `AGENTS.md` §7, open a new session and seed it with
`AGENTS.md`, `project-specifications.md`, the backlog's `Wave 1.5` section, `Wave-1-4.md`, `decisions-log.md`
(`DEC-035`–`DEC-046`) and `Wave-1-5-Kickoff.md`.

1. **`WAVE-1.5`** (`Session: Stage-1-Wave-1.5`) — start at `WI-0030` (in-process Channels + the `IAgentModelClient`
   seam and a deterministic stub), then `WI-0032` (**guardrail first**: an agent surface that cannot express a score
   write), `WI-0031` (the eight roles over that surface), `WI-0033` (DIM indexing, not copying — `DEC-045`) and
   `WI-0034` (forecast variance). `DEC-046` gates the runtime: no package until a human records the decision.
2. **Carry-over candidates** — `WI-0071`–`WI-0074` (`WAVE-1.2`), `WI-0080`–`WI-0084`, `WI-0087` and `WI-0088` (this wave; `WI-0082` and
   `WI-0085` are the two that block production behaviour, not comfort) and the older `WI-0041`–`WI-0043`.
3. **Deferred, not scheduled** — a real Entra ID tenant (`DEC-017`) and the PIQ 07 §6 stock-price prediction request
   (`WI-0068`), which contradicts the platform's non-goal and needs a Level-1 decision.

## 6. Open Risks & Dependencies

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| `dotnet test` cannot start the VSTest host (`Win32Exception (5)` at `SetParentProcessExitCallback`) | Gate numbers come from the in-process runner in `tools/` | `tools/Run-PiqTests.ps1` is repository-owned, builds the runner on demand and passes a real `-Filter`; it still runs **Debug** output, so build Debug or get stale totals — the summary prints the assembly build time |
| A score can be recomputed over thin evidence and look authoritative | A 2-dimension composite reads like a 7-dimension one | `AvailableDimensionCount` and the rationale are stored with every assessment; the scorecard marks unavailable dimensions with their reason |
| The measured reaction and the composite read the same closes | One event can influence both the composite and its recorded delta | The delta is capped at one material band, every part is recorded, and `DEC-047` names the interaction as a future decision to narrow |
| Industry-event identity changed with `DEC-049` | An opportunity that ingested macro data before the change records one extra row on its next ingest of the same observation | Dev data only; the alternative was a key that silently dropped facts. Any shared-series table (`WI-0088`) would revisit it |
| Notifications have no recipient | Every user sees every notification | `WI-0087`; single-tenant scope would need a recorded decision instead |
| Expectations cannot be recorded through the API | Governance reads a record only a fixture creates | `WI-0081`; the engine is complete and awaits one submission path |
| Re-attribution replaces the measurement for a date | An edited or late-arriving bar silently changes a recorded return | The row carries `MeasurementDate` as its key and one strategy; a correction is a new attribution, recorded as an assessment would be |
| A provider key is absent or expired | A category silently narrows | Startup availability log + `piq-connector-audit-weekly`; `DEC-024` keeps the host starting |
| Ingestion commits SQL before the PostgreSQL projection | Search/metadata can lag the system of record | `WI-0072` (outbox or reconciliation); `piq-memory-maintenance-monthly` rebuilds the projection |
| Only one PostgreSQL container can bind 5432 | `piq-postgres`, `edam-postgres`, `aletheia-postgres` conflict | `DEC-012`: `docker compose up -d` owns PostgreSQL |
| `dotnet-ef` 10.0.11 vs runtime 10.0.15 | Benign tooling warning; future scaffold drift | `dotnet tool update --global dotnet-ef` (machine-level, deliberately manual) |
| A scaffolded non-nullable string defaults to `""` | An enum-backed column would be unreadable | Check every scaffolded default by hand (`WAVE-1.3` set `LifecycleState`; this wave bounded `Strategy`) |
| An owned collection's `<type>Id` is its key (`DEC-031`) | An owned row added with a pre-set key fails to save | Reconcile by identity; let the model mint new ids |
| An industry event's `int` identity does not match its metadata row's `Guid` | One identifier cannot reach both stores for the same event | Both are reachable today through their own routes; `WI-0088` proposes the shared key |
| No real Entra ID tenant | Production SSO unverified | The mocked Entra issuer exercises routing, validation and capability authorization (`DEC-017`) |
| `TradeBars.[Open]`/`[High]`/`[Close]` are T-SQL keywords | Hand-written SQL fails without brackets | EF Core quotes them; documented in `PIQ-05-Canonical-Data-Model.md` §5 |
| Edam is patched in place (`DEC-014`) | An upstream upgrade drops streaming and the runner fixes | Re-apply the recorded edits or upstream them; the catalog suite is the check |
| Hangfire's serializer is Newtonsoft, pinned at 13.0.4 (`DEC-019`) | Dropping the pin reintroduces `NU1903` | The pin carries a comment naming the decision |

## 7. Discovered Items Logged, Not Executed

`WAVE-1.4` logged twelve `PROPOSED` items; the refinement session delivered `WI-0073` (the gate moved into the
repository, `DEC-050`), `WI-0079` (per-opportunity identity for a macro observation, `DEC-049`), `WI-0080` (a read
surface for the `jsonb` event metadata, `DEC-051`), `WI-0081` (expectation submission, `DEC-052`), `WI-0083` (an
assessment names its measure, `DEC-053`), `WI-0085` (measured event impact, `DEC-047`), `WI-0086` (an industry event
route) and `WI-0089` (expectation outcomes, `DEC-054`).
Still `PROPOSED`: `WI-0090` (a recorded outcome cannot be corrected), `WI-0082` (no option-chain or dividend
ingestion, so premium and dividend attribution is fixture-only — `P1` in effect), `WI-0084` (a zero anchor collapses
the dispersion floor), `WI-0087` (notifications have no recipient) and `WI-0088` (one identity for an industry event
across both stores).
Still open from earlier waves: `WI-0071`–`WI-0072` (`P1` quote instant and cross-store consistency), `WI-0074` (a dedicated artifact category for provider payloads) and `WI-0041`–`WI-0043` (security identities and ACLs). `WI-0073` was delivered by the refinement session. See `docs/backlog/backlog-index.md`.