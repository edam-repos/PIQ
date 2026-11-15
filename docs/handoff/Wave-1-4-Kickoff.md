# WAVE-1.4 Kickoff · Multi-Factor Analytics, Expectation Governance & Event Intelligence

**Session**: `Session: Stage-1-Wave-1.4` — one wave, one session (`AGENTS.md` §7).
**Wave**: `WAVE-1.4` · **Items**: `WI-0024` … `WI-0029` · **Entry item**: `WI-0024` (`PROPOSED` → set `READY` when you open).
**Predecessor**: `docs/handoff/Wave-1-3.md` (`WAVE-1.3` closed 2026-11-15 with 5 items `DONE`).

## 1. Open the session like this

Read, in this order, before touching anything:

1. `AGENTS.md` — §2 principles, §4 guardrails, §6 workflow, §7 session seam, §9 Definition of Done.
2. `docs/project-specifications.md` — Phase 1 baseline.
3. `docs/backlog/backlog-index.md` § *Wave 1.4* — the six items, criteria and statuses.
4. `docs/handoff/Wave-1-3.md` — what this wave inherits, including the refinement session that closed its four
   logged follow-ups (`WI-0075`–`WI-0078`).
5. `docs/handoff/decisions-log.md` — `DEC-025` … `DEC-034` are its predecessor's, and four of them constrain you
   (`DEC-026` scoring is a pure function and its result is persisted with the evidence it used; `DEC-028` growth is
   a defined comparison, not TTM; `DEC-031` an owned collection's `<type>Id` property *is* its key; `DEC-033` a
   scheduled recalculation is idempotent by evidence fingerprint — copy that property for any score you schedule).
6. `docs/architecture/PIQ-05-Canonical-Data-Model.md` and `docs/architecture/PIQ-01-*.md` if present — the MOIF
   dimensions come from PIQ 01, the fields from PIQ 05.
7. This file.

Declare the session in your first answer: `Session: Stage-1-Wave-1.4` · wave range `WAVE-1.4` · item range
`WI-0024` … `WI-0029` · next item `WI-0024`.

## 2. Scope

| WI | Title | Status on open | Intent |
| :--- | :--- | :--- | :--- |
| `WI-0024` | MOIF 7-dimension scoring algorithms | `PROPOSED` | Seven normalised sub-scores (0–100) from the fundamentals and market data already in the system of record: *Market Structure, Security Strength, Technical Confirmation, Contract Quality, Risk/Reward, Historical Analogue, Thesis Integrity*. Pure functions; no endpoint required to prove them. |
| `WI-0025` | Composite intelligence score calculator | `PROPOSED` | Aggregate the sub-scores into `OpportunityMetrics` (`OpportunityScore`, `RiskScore`, `ConfidenceScore`, `PredictabilityScore`, `EventSensitivityScore`) **and persist them**. |
| `WI-0026` | Expectation governance & scenario analysis | `PROPOSED` | Confidence (evidence depth) vs Predictability (environment stability) across Bull/Base/Bear; `ExpectationRecord` evaluation and forecast variance at outcome. |
| `WI-0027` | Total return performance attribution | `PROPOSED` | Capital appreciation, option premium, dividend yield, risk-adjusted efficiency (Sharpe) across covered calls, cash-secured puts and equity. |
| `WI-0028` | Corporate, industry & macro event ingestion | `PROPOSED` | Earnings, leadership change, M&A, regulation, rate decisions → canonical events with `JSONB` metadata in PostgreSQL. |
| `WI-0029` | Event impact scoring & recalibration | `PROPOSED` | The 4-step event → expectation pipeline, ending in recalibrated scores and a visible notification. |

**Out of scope, already logged** — do not absorb: `WI-0030`+ (`WAVE-1.5` agents/DIM, `WAVE-1.6` workbench), and the
open `PROPOSED` discoveries `WI-0071`–`WI-0074` (`WAVE-1.2`). The `WAVE-1.3` follow-ups (`WI-0075`–`WI-0078`) were
closed by that wave's refinement session, so they are not yours to re-open: scheduled recalculation, the review queue,
end-to-end SEC ingestion coverage and content-revision authorship all exist and are tested. If this wave discovers
something new, add a `PROPOSED` item — never a paragraph.

## 3. What already exists — do not rebuild it

| Capability | Where | State |
| :--- | :--- | :--- |
| Canonical contracts | `src/PIQ.Domain/Models` | `OpportunityItem` with `Identity`, `CompanyProfile`, `IndustryProfile`, `Thesis`, `Metrics` and eleven collections. `ExpectationRecord`, `PerformanceRecord`, `OptionContract`, `MarketStatistics`, `EarningsIntelligence` all exist and are mapped. |
| Relational store | `src/PIQ.Infrastructure/Persistence` | **43 tables**, 4 migrations, applied. `OpportunityMetrics` and `InvestmentTheses` are written by ingestion and by `WAVE-1.3`'s thesis services. |
| **Read side** | `src/PIQ.Application/Opportunities`, `.../Financials`, `.../Thesis` | `IOpportunityQueryService`, `IFinancialPerformanceService`, `IThesisService`, `IThesisLifecycleService`, `IThesisHealthService`, `IThesisReviewService`, each registered by `AddPiqApplication`. Repositories: `IOpportunityRepository`, `IThesisRepository`, `IFinancialPerformanceRepository`. |
| **Pure analytics** | `src/PIQ.Domain/Analytics` | `ThesisHealthCalculator`, `ThesisLifecycleTransitions`, `FinancialGrowthCalculator`, `ThesisContentRevisions`, `ThesisInvariants` — the pattern `WI-0024` should follow: a deterministic function, a result record, and a service that persists. |
| Thesis engine | `src/PIQ.Application/Thesis` | Submission (adopting the ingested row and recording who changed what), lifecycle with an audit trail, health scoring with an evidence fingerprint, an idempotent weekly recalculation (`piq-thesis-health-weekly`), the review queue at `GET /api/thesis/review`, and `POST /api/thesis/{id}/assumptions/evidence` as the entry point for contradicting evidence. This is what `WI-0029` recalibrates. |
| Ingestion | `src/PIQ.Infrastructure/Connectors` | `CanonicalIngestionService` is the single writer for facts; five connectors; deterministic fingerprints; run/record provenance. **Never bypass it for a reported number** (`DEC-030`). |
| Search projection | `src/PIQ.Infrastructure/Search` | `IKnowledgeSearchRepository` over PostgreSQL `tsvector` + `JSONB`. `WI-0028`'s event metadata belongs here. |
| Scheduler | `src/PIQ.WebAPI/Scheduling`, `src/PIQ.Application/Scheduling` | Six recurring jobs, including `piq-thesis-health-weekly`. A recalibration job is a registration plus a class. |
| Security | `src/PIQ.Infrastructure/Security`, `src/PIQ.WebAPI/Security` | Capability policies, including `Analytics.Execute` and `Risk.Execute`, which this wave's endpoints want. |
| API surface | `src/PIQ.WebAPI/Endpoints` | `OpportunityEndpoints`, `ThesisEndpoints` — the two files to extend; `Program.cs` maps them. Read models live in `PIQ.Application`, request bodies in `PIQ.WebAPI/Contracts`. |

Conventions that every existing file follows (do the same):

- One `AddPiqXxx(this IServiceCollection, IConfiguration)` per layer; `AddPiqApplication` is already there.
- Contract in `PIQ.Domain.Interfaces`, implementation in `PIQ.Infrastructure`; orchestration and read models in
  `PIQ.Application`; EF types never leave `PIQ.Infrastructure`.
- `ArgumentNullException.ThrowIfNull` in constructors; XML documentation on every public member; `ConfigureAwait(false)`
  in library code and never in tests (`xUnit1030`).
- Tests are hand-written fakes, no mocking library.

## 4. Design constraints that bind this wave

1. **Scores are computed, never narrated.** A model may explain a `MOIF` score; it may not set one (`AGENTS.md` §2,
   §4). `WI-0024`/`WI-0025` must be deterministic pure functions with tests that pin the arithmetic.
2. **A persisted score names its evidence.** `DEC-026` set the pattern for `ThesisHealthScore`: score, rationale and
   an evidence fingerprint in one row. `WI-0025` persisting `OpportunityMetrics` without saying what produced it
   repeats the mistake that decision fixed.
3. **One write path for reported facts.** `WI-0026`/`WI-0027` read `FinancialPeriod`, `PerformanceRecord`,
   `OptionContract` and `MarketStatistics`; they do not become a second writer of them (`DEC-030`).
4. **Confidence ≠ Predictability.** `WI-0026` is meaningless if the two collapse into one number: Confidence is
   evidence depth, Predictability is environment stability. Say which inputs feed which, and why.
5. **An event is a fact; the score it causes is a decision.** `WI-0029` must leave an audit trail for a
   recalibration the same way `WI-0022` did for a lifecycle move (`DEC-027` is the precedent).
6. **Capability-first authorization.** New endpoints carry a policy (`Analytics.Execute`, `Risk.Execute`,
   `Opportunity.Read`), never an inline role check.
7. **No new dependency without a decision.** Sharpe, variance and normalisation are arithmetic; the baseline is fixed
   (`AGENTS.md` §8).
8. **Owned collections have `<type>Id` keys.** Adding an owned row through a navigation with a pre-set key makes EF
   treat it as existing and the save fails (`DEC-031`). Applies directly to `ExpectationRecord`, `PerformanceRecord`
   and the thesis children.

## 5. Configuration & secrets this wave will add

Expect none. If a threshold or weight is configurable, it is a *decision* first: domain constants in
`PIQ.Domain.Analytics` (as the health weights are) beat a configuration key nobody reviews. If a section is genuinely
needed, follow the established pattern — `PIQ:<Area>` in `appsettings.json`, a Development override only when
environment-specific, and a **required** secret as a `${NAME}` placeholder resolved by
`EnvironmentPlaceholders.ApplyTo` with the variable declared in `.env.example` (never a value). Optional provider
credentials use `ApplyOptionalTo` (`DEC-024`).

## 6. Decisions to take at the start of the session

1. **Where the MOIF arithmetic lives.** Recommendation: seven pure functions (or one with seven strategies) in
   `PIQ.Domain.Analytics`, each returning a scored result with its inputs, plus a composite calculator. No EF, no
   HTTP, testable without a database.
2. **Whether sub-scores are persisted or recomputed.** Recommendation: persist the composite `OpportunityMetrics`
   with an evidence fingerprint and the calculation instant; leave sub-scores derivable, not stored in seven columns.
3. **What "Thesis Integrity" means now that `ThesisHealthScore` exists.** Either it *is* the health score (and the
   dimension delegates, `DEC-026`), or it is a different measure. Do not compute a second health number.
4. **Which inputs `WI-0024` may use.** `MarketStatistics` has no current price (`WI-0071`) — say explicitly whether a
   technical dimension can be honest without one, and record the gap if it cannot.
5. **Event identity and deduplication.** `WI-0028` ingests events from several sources; the fingerprint approach in
   `CanonicalIngestionService` is the precedent. Decide the natural key per event type before writing the pipeline.
6. **Recalibration trigger.** On ingest, on schedule, or on demand? Recommendation: on demand and on schedule
   (`piq-thesis-health-weekly` is the working precedent), never inside the ingestion transaction.

Record each as `DEC-0nn` in `docs/handoff/decisions-log.md` (next free id is `DEC-035`).

## 7. Environment & verified commands

Verified on 2026-11-15 in this repository; these are the commands that produced the `WAVE-1.3` closure and refinement numbers.

```powershell
# Build gate — must stay 0 warnings, 0 errors
dotnet build PIQ.slnx -c Release -warnaserror

# Unit suite: 181 passed / 0 failed / 0 skipped (WAVE-1.3 refinement close)
dotnet test tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug

# Integration suite: 57 passed / 0 failed / 0 skipped — needs the compose group
docker compose up -d
dotnet test tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug

# Schema lives in PIQ_SystemOfRecord (localhost,1433, integrated security)
sqlcmd -S localhost,1433 -E -C -d PIQ_SystemOfRecord -Q "SELECT COUNT(*) FROM sys.tables"   # 43
dotnet ef migrations list --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
```

**Verified trap, read this before running tests.** In a restricted Windows session `dotnet test` fails at host startup
with `Win32Exception (5): Access is denied` from
`Microsoft.VisualStudio.TestPlatform.TestHost.DefaultEngineInvoker.SetParentProcessExitCallback` — the testhost process
may not watch its parent's exit event. It is not a test defect. `WAVE-1.2` and `WAVE-1.3` produced their numbers with
an in-process reflection runner, which needs three accommodations on top of a plain build:

- publish the suite and run the runner from the **published test output folder** (the ASP.NET test host resolves
  `MvcTestingAppManifest.json` and `PIQ.WebAPI.deps.json` relative to its base directory);
- run it with the suite's own dependency manifest (`dotnet exec --depsfile PIQ.IntegrationTests.deps.json
  --runtimeconfig PIQ.IntegrationTests.runtimeconfig.json <runner>.dll PIQ.IntegrationTests.dll`), or a type used
  only by a transitive package (Hangfire's `Microsoft.Data.SqlClient`) fails to load;
- load `.env` into the process environment first — the PostgreSQL connection string contains
  `${POSTGRES_PASSWORD}` and the host refuses to start without it.

`WI-0073` exists to turn that into `tools/Run-PiqTests.ps1`. Until then, say which entry point produced the number.

## 8. Traps that have already bitten

| Trap | What to do |
| :--- | :--- |
| **An owned row added with a pre-set key is treated as an existing row.** EF's `<type>Id` convention makes `AssumptionId` the key; adding such a row through the navigation produced an `UPDATE` affecting 0 rows and a `DbUpdateConcurrencyException` on the first thesis submission of `WAVE-1.3`. | Reconcile by identity, leave the key unset for new rows and let the model mint it (`DEC-031`). |
| **A shadow one-to-one has no navigation.** `MarketStatistics`, `FinancialPeriod`, `SegmentPerformance`, `TradeBar`, `ExpectationRecord`, `PerformanceRecord` carry a shadow `OpportunityId`. | Read/write them through `EF.Property<Guid>(entity, "OpportunityId")` (or stamp the entry's shadow property), never through a path the model does not expose. |
| **Ingestion already created the aggregate.** Every opportunity in the database arrived through `CanonicalIngestionService`, including its thesis row. | Adopt and update; never insert a second one — the unique foreign key will reject it. |
| **`SqlServerModelTests` fails when a new entity has no owner** (every non-root entity must reference its aggregate or thesis), when a decimal lacks precision/scale, when a string lacks a length, and when a `Domain.Models` type declares an `Id` property. | Add the configuration, then `dotnet ef migrations remove --force` and re-add; the snapshot drifts otherwise. |
| **`dotnet ef migrations add` needs the startup project and the context.** | `dotnet ef migrations add <Name> --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext`; a scaffolded non-nullable string column defaults to `""`, so set a truthful default when the column is an enum name. |
| **A scoped service cannot be a singleton.** A repository registered as a singleton over `SqlServerDbContext` breaks host validation only at resolution time. | `TryAddScoped` for anything holding the context; verify with one integration host start. |
| **The Windows Event Log aborts test hosts.** | The integration factory silences `Logging:EventLog`; keep that when you add a host. |
| **Test fixtures must not invent canonical rows.** `CanonicalSeed` creates opportunities through `ICanonicalIngestionService` and, since `WI-0077`, also delivers financial statements that way (`IngestCompanyFactsAsync`). | Ingest what ingestion produces; seed only what has no write path, and say so in a comment. |
| **The API serializes enums as names.** `Program.cs` adds `JsonStringEnumConverter`, so a test client that deserializes a read model with the default options fails on the first enum property (`ThesisReviewItemModel.LifecycleState` did exactly that). | Build `JsonSerializerOptions` with `JsonStringEnumConverter` when a test reads a typed response. |
| **A bulk `string.Replace` on a Markdown table destroys it.** Replacing a single `\|` character with a space turned every table in this brief into prose once. | Edit prose with the editor, not with ad-hoc replaces; when scripting, print the match count and target a unique, punctuation-safe substring. |
| **`dotnet test` numbers are not reproducible here.** | Record the entry point with the number, always. |

## 9. Definition of Done for this wave

`AGENTS.md` §9 applies in full. For this wave specifically:

- `dotnet build PIQ.slnx -c Release -warnaserror` → **0 warnings, 0 errors**.
- Both suites run and are recorded **as numbers**, with the entry point named.
- `WI-0024`'s seven sub-scores are pure functions with tests that pin arithmetic and boundaries (0 and 100 clamp,
  missing input, division by a non-positive base).
- `WI-0025` persists `OpportunityMetrics` with the evidence it used, and a test reads the values back out of SQL
  Server.
- `WI-0026` states and tests the Confidence/Predictability distinction rather than asserting it in prose.
- `WI-0027` attributes a return to its sources such that the parts sum to the total, to a stated tolerance.
- `WI-0028` ingests at least two event classes idempotently, with `JSONB` metadata in PostgreSQL, proven by an
  integration test.
- `WI-0029` leaves an audit trail for each recalibration and a test observes a high-impact negative event degrading
  the affected scores.
- Each of `WI-0024`…`WI-0029` carries acceptance evidence in `backlog-index.md`, and its status moves to `DONE` only
  when that evidence exists.
- Out-of-scope discoveries are `PROPOSED` items (`WI-0079`+), never prose in the handoff.
- `docs/handoff/Wave-1-4.md`, the `WAVE-1.4` section of `docs/validation/validation-index.md`,
  `docs/handoff/Wave-1-5-Kickoff.md`, `current-handoff.md` and `handoff-history.md` are updated.
- `pwsh -File tools/Verify-SessionSeam.ps1` exits 0.

## 10. First three moves

1. **Read the analytics precedent, then write the first dimension.** Open `src/PIQ.Domain/Analytics`
   (`ThesisHealthCalculator`, `FinancialGrowthCalculator`), `src/PIQ.Application/Financials` and
   `src/PIQ.Application/Thesis/ThesisHealthService`. Write `MOIF` dimension one (`Market Structure`) as a pure
   function over `MarketStatistics` plus `TradeBar` history, with its result record and its tests — before any
   persistence, and before deciding the other six.
2. **Decide what "Thesis Integrity" is** (decision 3 in §6) and wire it to `ThesisHealthCalculator` if it delegates.
   Two health numbers for one thesis is the failure to avoid.
3. **Then persist the composite** (`WI-0025`) with its fingerprint, and only after that start `WI-0028`'s event
   pipeline — the recalibration in `WI-0029` consumes both, and building it last is what keeps the scores explainable.
