# WAVE-1.3 Kickoff · Canonical Opportunity Repository & Thesis Management Engine

**Session**: `Session: Stage-1-Wave-1.3` — one wave, one session (`AGENTS.md` §7).
**Wave**: `WAVE-1.3` · **Items**: `WI-0019` … `WI-0023` · **Entry item**: `WI-0019` (`PROPOSED` → set `READY` when you open).
**Predecessor**: `docs/handoff/Wave-1-2.md` (`WAVE-1.2` closed 2026-11-15 with 9 items `DONE`).

## 1. Open the session like this

Read, in this order, before touching anything:

1. `AGENTS.md` — §2 principles, §6 workflow, §7 session seam, §9 Definition of Done.
2. `docs/project-specifications.md` — Phase 1 baseline (SQL Server system of record, PostgreSQL search, Edam
   catalog, Hangfire, Blazor WASM).
3. `docs/backlog/backlog-index.md` § *Wave 1.3* — the five items, their criteria and their statuses.
4. `docs/architecture/PIQ-05-Canonical-Data-Model.md` — the canonical entities this wave serves.
5. `docs/handoff/Wave-1-2.md` — what `WAVE-1.2` built, and its six recorded residuals.
6. This file.

Declare the session in your first answer: `Session: Stage-1-Wave-1.3` · wave range `WAVE-1.3` · item range
`WI-0019` … `WI-0023` · next item `WI-0019`.

## 2. Scope

| WI | Title | Status on open | Intent |
| :--- | :--- | :--- | :--- |
| `WI-0019` | `OpportunityRepository` data services | `PROPOSED` | Read/write services over `OpportunityItem` across SQL Server and PostgreSQL; queries by ticker, sector, industry. This is what finally replaces the placeholder `GET /api/opportunities`. |
| `WI-0020` | Financial & segment performance services | `PROPOSED` | History management for `FinancialPeriod` / `SegmentPerformance` plus YoY growth, over the rows `WAVE-1.2` already writes from SEC EDGAR. |
| `WI-0021` | `InvestmentThesis` domain framework | `PROPOSED` | The living thesis: statement, assumptions, risks, catalysts, confidence, predictability, health. The *entity* already exists (see §3); the *framework* — services, invariants, persistence rules — does not. |
| `WI-0022` | Thesis lifecycle state machine | `PROPOSED` | `Created → Validated → Monitored → Challenged → Adjusted → Retired`, with each transition audited. |
| `WI-0023` | Assumption validation & health scoring | `PROPOSED` | Evaluate incoming evidence against explicit assumptions and recompute `ThesisHealthScore`; contradiction must degrade the score and demand human review. |

**Out of scope, already logged** — do not absorb: `WI-0024`–`WI-0029` (MOIF scoring, expectation governance,
events) are `WAVE-1.4`; `WI-0030`+ are `WAVE-1.5`; `WI-0071`–`WI-0074` are the `WAVE-1.2` discoveries
(current-price field, cross-store consistency, VSTest-free runner, provider payload categories). If this wave
discovers something new, add a `PROPOSED` item — never a paragraph.

## 3. What already exists — do not rebuild it

| Capability | Where | State |
| :--- | :--- | :--- |
| Canonical contracts (19 model files) | `src/PIQ.Domain/Models` | `OpportunityItem` owns `Identity`, `CompanyProfile`, `IndustryProfile`, `Thesis`, `Metrics`, and eleven collections (`FinancialHistory`, `ConsensusHistory`, `MarketHistory`, `Events`, `News`, `OptionContracts`, `PerformanceHistory`, `Expectations`, `KnowledgeBase`). |
| `InvestmentThesis`, `Assumption`, `RiskFactor`, `Catalyst` | `src/PIQ.Domain/Models/InvestmentThesis.cs` | `Entities exist` with statement, confidence/predictability/health scores. The three child collections are **owned types** (`OwnsMany`) mapped to `ThesisAssumptions`, `ThesisRiskFactors`, `ThesisCatalysts` — they are not queryable aggregates. What is missing is every service, invariant and transition. |
| Relational store | `src/PIQ.Infrastructure/Persistence` | `SqlServerDbContext` (40 tables after `WAVE-1.2`), explicit configuration per entity, one migration history. `Opportunities`, `InvestmentTheses`, `Assumptions`, `RiskFactors`, `Catalysts` are all mapped. |
| Search projection | `src/PIQ.Infrastructure/Search` | `PostgreSqlDbContext`, `IKnowledgeSearchRepository` (`IndexAsync`, `SearchAsync`, `DeleteByOpportunityAsync`), ranked `tsvector` search with `<mark>` highlighting. |
| Content catalog | `src/PIQ.Infrastructure/Catalog` | `IContentCatalog` over Edam (file system and MS-SQL targets), streaming, purge. |
| **Ingestion writes opportunities** | `src/PIQ.Infrastructure/Connectors/CanonicalIngestionService.cs` | Already creates an `OpportunityItem` (plus `InvestmentThesis` and `SecurityIdentity`) when an unknown symbol arrives, and writes facts with deterministic fingerprints. `WAVE-1.3` reads what this writes; it must not create a second write path. |
| Capability router & connectors | `src/PIQ.Infrastructure/Connectors`, `src/PIQ.Domain/Interfaces/ConnectorProviderInterfaces.cs` | Five connectors, six contracts, one registry. Never name a vendor outside `Connectors/Normalization`. |
| Scheduler | `src/PIQ.WebAPI/Scheduling`, `src/PIQ.Application/Scheduling` | Five recurring jobs, dashboard behind `Administration.Manage`. A new recurring job is a registration plus a class, not new infrastructure. |
| Security | `src/PIQ.Infrastructure/Security`, `src/PIQ.WebAPI/Security` | Application token gateway, dual JWT, one policy per capability (`Opportunity.Read`, `Thesis.Read`, `Thesis.Modify`, `Agent.Execute`, `Administration.Manage`). |
| API surface | `src/PIQ.WebAPI/Program.cs`, `Contracts/` | `/health`, `/api/opportunities` (**placeholder: always empty**), `/api/thesis` (`501` after authorization), `/api/search`, `/api/security/me`, `/hangfire`. |

Conventions to follow, because every existing file does:

- One `AddPiqXxx(this IServiceCollection, IConfiguration)` per layer; options bound in that extension.
- Interface in `PIQ.Domain.Interfaces`, implementation in `PIQ.Infrastructure`; the Application layer holds
  orchestration and owns no vendor or EF type beyond the DbContext it is given.
- `ArgumentNullException.ThrowIfNull` in every constructor; XML documentation on every public member
  (`Directory.Build.props` turns warnings into errors, and the missing-doc warning is one of them).
- Cancellation tokens flow through; `ConfigureAwait(false)` in library code, never in tests (`xUnit1030`).
- Tests are hand-written stubs — the suites carry no mocking library.

## 4. Design constraints that bind this wave

1. **One write path per fact.** `WI-0019` reads and updates; when it must create thesis state it does so through
   a service, not by adding a second `SaveChangesAsync` caller beside `CanonicalIngestionService`
   (`PIQ 07 §5`, `WAVE-1.2` closure).
2. **SQL Server is the system of record.** Anything searchable is projected to PostgreSQL *after* the relational
   commit, and the projection must stay derivable — `WI-0072` exists because that ordering is currently
   one-directional; do not deepen the coupling without recording it.
3. **The thesis is auditable, so transitions are events.** Every lifecycle change carries who, when, from, to and
   why. A transition without an audit record is a defect (`WI-0022` criteria, PIQ 01 lifecycle).
4. **Analytics determine facts; AI explains meaning.** `ThesisHealthScore` is computed from recorded evidence, not
   narrated. A model may explain a score; it may not set one (`AGENTS.md` §2, §4 guardrails).
5. **Contradiction must be visible.** A degraded score is not a silent number change: it flags the thesis for
   human review (`WI-0023`).
6. **Capability-first authorization.** `Thesis.Read` / `Thesis.Modify` already exist; a new endpoint needs a
   policy, never an inline role check (DEC-001, DEC-017).
7. **No new dependency without a decision.** The baseline is fixed (`AGENTS.md` §8). A state-machine library is a
   dependency; a `switch` expression is not.
8. **Placeholders become real, not duplicated.** `GET /api/opportunities` and `GET /api/thesis/{id}` currently
   return empty/`501`; `WI-0019` replaces those bodies and keeps the routes.

## 5. Configuration & secrets this wave will add

Expect none: `WAVE-1.3` is repository and domain work. If a section is genuinely needed, follow the established
pattern — `PIQ:<Area>` in `appsettings.json`, an override in `appsettings.Development.json` only when the value is
environment-specific, and a **required** secret as a `${NAME}` placeholder resolved by
`EnvironmentPlaceholders.ApplyTo` with the variable declared in `.env.example` (never a value). Optional provider
credentials use `ApplyOptionalTo`, which resolves to empty instead of failing startup — `WAVE-1.2` learned that
the hard way (DEC-024).

## 6. Decisions to take at the start of the session

1. **Repository shape.** One `IOpportunityRepository` over the aggregate, or one contract per read model
   (detail, list, timeline)? Decide before writing queries: the answer fixes whether the API layer sees EF
   entities or DTOs. Recommendation: read models in `PIQ.Application`, aggregate repository in
   `PIQ.Infrastructure` — the API must not leak navigations.
2. **`ThesisHealthScore` computation boundary.** Is the score a pure function of recorded evidence inside the
   repository service (deterministic, testable) or a separate scoring service? Recommendation: pure function in
   `PIQ.Domain`, applied by an application service that persists the result and the evidence version it used.
3. **Lifecycle enforcement point.** State machine in the entity (`TryTransition`) or in a service? The audit
   requirement argues for the service, because writing the audit row is transactional with the transition.
4. **What "YoY growth" means** in `WI-0020` (same fiscal quarter a year earlier versus trailing twelve months) —
   pick one, write it in the acceptance evidence, and do not compute both.
5. **Whether `WI-0019` reads PostgreSQL** (e.g. a symbol search) or stays SQL-only for Phase 1. Recommendation:
   SQL-only reads in this wave; PostgreSQL is reached through `IKnowledgeSearchRepository`, which already exists.

Record each as `DEC-0nn` in `docs/handoff/decisions-log.md` (next free id is `DEC-025`).

## 7. Environment & verified commands

Verified on 2026-11-15 in this repository; these are the commands that produced the closure numbers, not a wish
list.

```powershell
# Build gate — must stay 0 warnings, 0 errors
dotnet build PIQ.slnx -c Release -warnaserror

# Unit suite: 137 passed / 0 failed / 0 skipped (WAVE-1.2 close)
dotnet test tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug

# Integration suite: 38 passed / 0 failed / 0 skipped — needs the compose group
docker compose up -d
dotnet test tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug

# Schema and scheduler storage live in PIQ_SystemOfRecord (localhost,1433, integrated security)
sqlcmd -S localhost,1433 -E -C -d PIQ_SystemOfRecord -Q "SELECT COUNT(*) FROM sys.tables"   # 40
```

**Verified trap, read this before running tests.** In a restricted Windows session `dotnet test` fails at host
startup with `Win32Exception (5): Access is denied` raised from
`Microsoft.VisualStudio.TestPlatform.TestHost.DefaultEngineInvoker.SetParentProcessExitCallback` — the testhost
process may not watch its parent's exit event. It is not a test defect. `WAVE-1.2` produced its numbers with an
in-process reflection runner, which requires two accommodations on top of a plain build:

- publish the suite and run the runner from the **published test output folder** (the ASP.NET test host looks for
  `MvcTestingAppManifest.json` and `PIQ.WebAPI.deps.json` relative to its base directory);
- copy `runtimes\win-x64\native\Microsoft.Data.SqlClient.SNI.dll` next to the executable when the suite touches
  SQL Server (a framework-dependent host does not probe `runtimes/` for the runner's own deps file).

`WI-0073` exists to turn that into `tools/Run-PiqTests.ps1`. Until then, say which entry point produced the number.

## 8. Traps that have already bitten

| Trap | What to do |
| :--- | :--- |
| **Navigation properties are partially shadow-mapped.** `OpportunityItem.MarketStatistics` in the database is a one-to-one with a shadow `OpportunityId`; there is no `MarketStatistics` navigation on the aggregate. | Query `db.MarketStatistics` with `EF.Property<Guid>(entity, "OpportunityId")`, or read through `OpportunityItem` collections that *are* mapped. `WAVE-1.2` lost an hour to this. |
| **A scoped service cannot be a singleton.** Registering a repository as a singleton over `SqlServerDbContext` breaks host validation only at resolution time (`Cannot consume scoped service…`). | `TryAddScoped` for anything holding the context; verify with one integration host start, not just a build. |
| **A fact row without its run row violates a foreign key.** `ConnectorIngestionRecords.RunId` is required. | Create the run entity first and stamp its id on every child before `SaveChangesAsync`; `WAVE-1.2` shipped this bug for twenty minutes. |
| **A failed attempt is still in the change tracker.** Saving an error row after a failed attempt re-triggers the same violation. | `_db.ChangeTracker.Clear()` before writing the failure record. |
| **`dotnet ef migrations add` needs the startup project.** Running it on `PIQ.Infrastructure` fails with "does not reference Microsoft.EntityFrameworkCore.Design"; two DbContexts also demand `--context`. | `dotnet ef migrations add <Name> --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext`. |
| **`SqlServerModelTests` fails when a new entity has no owner.** The test asserts every non-root entity references its aggregate or thesis. | Add the foreign key in a configuration class, then `migrations remove --force` and re-add — the snapshot drifts otherwise. |
| **The Windows Event Log aborts test hosts.** A `Warning`-level log in Development is written to the Event Log, which a restricted token cannot open; the logging failure surfaces as an unrelated startup exception. | The integration factory silences `Logging:EventLog`; keep that setting when you add a test host. |
| **`WAVE-1.2` already creates the thesis row.** Creating an `InvestmentThesis` in `WI-0021` means deciding how the ingestion-created row is adopted, not inserting a second one. | Read `CanonicalIngestionService.ResolveOpportunityAsync` before writing thesis creation. |
| **The thesis children are owned collections.** `Assumptions`, `Risks` and `Catalysts` are `OwnsMany` tables (`ThesisAssumptions`, `ThesisRiskFactors`, `ThesisCatalysts`) keyed by a shadow `ThesisId`. They cannot be queried on their own, and EF rewrites an owned collection as delete-and-insert on save — fatal for an audit trail that must show an assumption's history. | For `WI-0022`, decide explicitly: keep ownership for the *current* state and write transitions to a separate audit table, or promote an entity to an aggregate with its own identity. Say which in the evidence. |
| **Test-runner details leak into evidence.** The `xUnit1030` analyzer rejects `ConfigureAwait(false)` in test methods, and `Assert.Equal` with a collection expression needs an explicit `new[] { … }`. | Write tests the analyzers accept; do not disable them. |

## 9. Definition of Done for this wave

`AGENTS.md` §9 applies in full. For this wave specifically:

- `dotnet build PIQ.slnx -c Release -warnaserror` → **0 warnings, 0 errors**.
- Both suites run and are recorded **as numbers**, with the entry point named (`dotnet test` or the runner).
- `GET /api/opportunities` returns real rows read through `WI-0019`'s services, and the integration suite proves
  a round trip: ingest a payload → read the opportunity back → read its thesis.
- Each of `WI-0019`…`WI-0023` carries acceptance evidence in `backlog-index.md` (a named test, a quoted command,
  or a live check), and its status moves to `DONE` only when that evidence exists.
- The thesis lifecycle records an audit row per transition, and a transition that violates the sequence is
  rejected by a test, not by convention.
- A score that degrades on contradictory evidence is covered by a test that shows the flag, not just the number.
- Out-of-scope discoveries are `PROPOSED` items (`WI-0075`+), never prose in the handoff.
- `docs/handoff/Wave-1-3.md`, the `WAVE-1.3` section of `docs/validation/validation-index.md`,
  `docs/handoff/Wave-1-4-Kickoff.md`, `current-handoff.md` and `handoff-history.md` are updated.
- `pwsh -File tools/Verify-SessionSeam.ps1` exits 0.

## 10. First three moves

1. **Read the ingestion path, then write the read model.** Open
   `src/PIQ.Infrastructure/Connectors/CanonicalIngestionService.cs` (`ResolveOpportunityAsync`,
   `PrepareDocument`) and `src/PIQ.WebAPI/Program.cs` (`/api/opportunities`, `/api/thesis`). Then define the list
   and detail read models and the `IOpportunityRepository` contract, and prove them with a test that ingests a
   payload through the existing service and reads it back — the smallest end-to-end that replaces the
   placeholder. Riskiest integration first.
2. **Make the thesis a first-class aggregate.** Services to create/load/update a thesis against the opportunity
   created by ingestion (`WI-0021`), with the invariants (assumptions carry a validation status; risks carry a
   severity; catalysts carry an expected date) enforced in one place. Prove with tests before adding the
   lifecycle.
3. **Add the lifecycle and the audit trail** (`WI-0022`), then the health score (`WI-0023`) as a pure function
   over recorded evidence, applied and persisted by a service. Only after those exist should the API endpoints
   stop returning `501`.
