# Wave Handoff Record · `WAVE-1.3` — Canonical Opportunity Repository & Thesis Management Engine

**Session**: `Stage-1-Wave-1.3` · **Date**: 2026-11-15 · **Status**: `DONE`

## Scope

`WAVE-1.3` existed to make the platform's central object *usable*: read the canonical opportunity, see what it
reports financially, and hold a thesis about it that can be challenged. `WAVE-1.2` had filled the system of record
with ingested facts, but `GET /api/opportunities` still answered an empty collection, `GET /api/thesis/{id}` answered
`404` for everything, and `POST /api/thesis` answered `501` after authorization. The thesis existed as a PIQ 05 data
contract with a score column and no engine behind either.

The binding constraint was that nothing in this wave may become a second write path for a fact. Ingestion stays the
only writer of reported numbers and of the opportunity aggregate; this wave adds the read side, and the one thing it
does write — the thesis and its history — is written by exactly one service per concern, with the state change and
its audit row in one transaction.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0019` | `OpportunityRepository` data services | `DONE` |
| `WI-0020` | Financial & segment performance tracking services | `DONE` |
| `WI-0021` | `InvestmentThesis` domain framework | `DONE` |
| `WI-0022` | Thesis lifecycle state machine | `DONE` |
| `WI-0023` | Assumption validation & health scoring engine | `DONE` |

## What changed

- **Read side (`PIQ.Infrastructure` + `PIQ.Application`).** Three repositories over `SqlServerDbContext` —
  `OpportunityRepository`, `ThesisRepository`, `FinancialPerformanceRepository` — all untracked on the read path and
  reached through shadow foreign keys with `EF.Property<Guid>(…)`, because the canonical contracts carry no surrogate
  keys (`DEC-006`). Above them, five application services and an explicit set of read models
  (`OpportunitySummaryModel`, `OpportunityDetailModel`, `OpportunityPageModel`, `FinancialHistoryModel`,
  `ThesisModel`, `ThesisHealthModel`, `ThesisAssessmentModel`, …). The API serializes the read models; no EF entity
  reaches a response (`DEC-025`).
- **Financial history and growth (`WI-0020`).** `FinancialPerformanceService` returns reported periods oldest-first,
  the segment breakdown largest-first and the latest comparison. `FinancialGrowthCalculator` defines year-over-year
  as the same fiscal quarter a year earlier within 45 days, producing revenue %, gross-margin points, EPS % and FCF %,
  and `null` where the prior base is non-positive (`DEC-028`). The whole path is read-only (`DEC-030`).
- **The living thesis (`WI-0021`).** `InvestmentThesis` gained `LifecycleState`, `RequiresHumanReview` and
  `LastHealthAssessmentAt`; `ThesisVocabulary` holds the three controlled vocabularies with `IsKnown`; and
  `ThesisInvariants` states what a thesis must satisfy — a bounded statement, a known validation status per
  assumption, an evaluation date once an assumption is no longer unverified, a known severity and a bounded
  probability per risk, a known impact and an expected date per catalyst. `ThesisService.SubmitAsync` adopts the
  thesis row ingestion already created rather than inserting a second one, and reconciles assumptions by identity
  (`DEC-031`).
- **Lifecycle (`WI-0022`).** `ThesisLifecycleTransitions` publishes the legal edges as a pure function;
  `ThesisLifecycleService.TransitionAsync` refuses a skipped state (`ThesisLifecycleException` → `409`), refuses a
  transition with no reason (`400`), re-checks the invariants on the way into `Validated`, and writes the new state
  plus a `ThesisLifecycleTransitions` row (who, when, from, to, why) in a **single** `SaveChanges` (`DEC-027`).
  `Retired` is terminal. `GET /api/thesis/{id}/history` reads the trail.
- **Health (`WI-0023`).** `ThesisHealthCalculator` weights evidence (Validated 1.0, Unverified 0.5, Challenged 0.3,
  Contradicted 0), scores the mean of clamped confidence, and demands human review on any contradiction or a score
  below 50. `ThesisHealthService` persists the score, the flag and an append-only `ThesisHealthAssessments` row
  carrying counts, rationale and a SHA-256 evidence fingerprint (`DEC-026`). A degraded score does **not** move the
  lifecycle state: analytics determines the fact, the transition records the decision.
- **Endpoints (`PIQ.WebAPI`).** `GET /api/opportunities` (filter by symbol/sector/industry, skip/take),
  `GET /api/opportunities/{id}`, `/by-symbol/{symbol}`, `/financials`, `/financials/year-over-year`,
  `GET|POST /api/thesis`, `GET /api/thesis/{id}/history`, `POST /api/thesis/{id}/transitions`,
  `POST|GET /api/thesis/{id}/assessments`, `POST /api/thesis/{id}/assumptions/evidence`. Handlers are projections;
  the two domain refusals map to `400`/`409`, a missing aggregate to `404`, and authorization is unchanged
  (`Opportunity.Read`, `Thesis.Read`, `Thesis.Modify`, `Analytics.Execute`).
- **Schema.** Migration `20261115164557_WAVE13_ThesisFrameworkAndRepository`: `InvestmentTheses.LifecycleState`
  (stored as its name, indexed), `RequiresHumanReview`, `LastHealthAssessmentAt`, and two audit tables
  (`ThesisLifecycleTransitions`, `ThesisHealthAssessments`) with cascading foreign keys and
  `(ThesisId, OccurredAt)`/`(ThesisId, AssessedAt)` indexes. The refinement adds one more
  (`20261115171157_WAVE13R_ThesisContentRevisions`): `ThesisContentRevisions`, keyed by `RevisionId`, cascading to
  the thesis, indexed `(ThesisId, OccurredAt)` and `(OpportunityId, OccurredAt)`. Applied: **43** tables,
  **4** migrations.
- **Composition.** `AddPiqApplication` registers the five services scoped and a `TimeProvider`, so the recorded
  instants are testable without touching production wiring. `Program.cs` calls it after persistence and before
  security-dependent endpoints are mapped.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release -warnaserror` | **0 warnings, 0 errors** (all 8 projects, WASM included) |
| Unit suite (`PIQ.UnitTests`) | **181 passed**, 0 failed, 0 skipped (`WAVE-1.2` close: 137; the wave added 33, its refinement 11) |
| Integration suite (`PIQ.IntegrationTests`, compose group up) | **57 passed**, 0 failed, 0 skipped (`WAVE-1.2` close: 38; the wave added 13, its refinement 6) |
| `dotnet ef database update --context SqlServerDbContext` | `20261115164557_WAVE13_ThesisFrameworkAndRepository` and, after the refinement, `20261115171157_WAVE13R_ThesisContentRevisions`; `sys.tables` 40 → **43**, `__EFMigrationsHistory` **4** |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |

The suites ran through the in-process reflection runner again, because `dotnet test` still cannot start the VSTest
host in this session (`Win32Exception (5)` at `DefaultEngineInvoker.SetParentProcessExitCallback`, `WI-0073`). The
test code and assertions are ordinary xUnit; only the host differs. Acceptance evidence per work item is in
`docs/backlog/backlog-index.md` (`WAVE-1.3`, one `*Evidence*` line each); the per-claim record is the `WAVE-1.3`
section of `docs/validation/validation-index.md`.

## Refinement (`Session: Stage-1-Wave-1.3-Refinement`, 2026-11-15)

The closure recorded four gaps rather than fixing them. They were closed in a refinement session — a closed wave is
never re-opened (`AGENTS.md` §7) — and all four are now delivered:

- **Scheduled recalculation (`WI-0075`).** `ThesisHealthService.RecalculateAsync` compares the evidence fingerprint it
  computes with the one recorded on the latest assessment and writes nothing when they match (`DEC-033`), so the new
  `piq-thesis-health-weekly` job (Sunday 04:00 UTC) can run forever without turning the assessment history into a
  heartbeat. The run reports considered/assessed/unchanged/flagged and isolates per-thesis failures. `AssessAsync`
  keeps its always-record behaviour for an explicit request.
- **Review queue (`WI-0076`).** `GET /api/thesis/review?take=` (`Thesis.Read`) returns the flagged, non-retired
  theses worst score first, with the ticker and the latest contradiction count, from one projection query
  (`DEC-034`). It selects on the recorded flag rather than a re-derived threshold, so an unassessed thesis never
  appears.
- **SEC ingestion proven end to end (`WI-0077`).** `CanonicalSeed.IngestCompanyFactsAsync` now delivers a
  company-facts payload through `ICanonicalIngestionService`, and `SecFinancialIngestionTests` reads the periods back
  with derived gross profit, COGS and free cash flow, the 30 %/5-point/25 % year-over-year comparison, and an
  idempotent replay. The fixture no longer appends financial rows directly.
- **Content-revision authorship (`WI-0078`).** A submission writes a `ThesisContentRevisions` row — actor, instant,
  per-section SHA-256 digest and counts — in the same `SaveChanges` as the body (`DEC-032`), and `POST /api/thesis`
  takes the actor from the authenticated principal. A resubmission that reproduces the recorded body writes nothing;
  `GET /api/thesis/{id}/revisions` reads the trail back.

Still true after the refinement, and deliberately so:

- **"Full CRUD" in `WI-0019` is delivered as create/read/update through ingestion.** No delete endpoint exists:
  ingestion is the single write path and a second deletion path would break provenance (`DEC-029`, `DEC-030`). A
  destructive capability needs explicit human sign-off (`AGENTS.md` §4), so it is a governed hold, not an omission
  to rediscover.
- **The MOIF scores remain the values ingestion wrote.** `OpportunityScore`, `RiskScore`, `ConfidenceScore`,
  `PredictabilityScore` and `EventSensitivityScore` are computed by `WAVE-1.4` (`WI-0024`/`WI-0025`), and
  `POST /api/agents/execute` still answers `501` after authorization.

## Next

`WAVE-1.4` — Multi-Factor Analytics, Expectation Governance & Event Intelligence (`WI-0024` … `WI-0029`), in a new
session seeded with `docs/handoff/Wave-1-4-Kickoff.md`. Do not extend this session: per `AGENTS.md` §7 a closed wave
is never re-opened; refinements start `Session: Stage-1-Wave-1.3-Refinement`.
