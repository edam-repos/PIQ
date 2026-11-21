# WAVE-1.5 Kickoff · Microsoft Agent Framework Engine & Digital Investment Memory

**Session**: `Session: Stage-1-Wave-1.5` — one wave, one session (`AGENTS.md` §7).
**Wave**: `WAVE-1.5` · **Items**: `WI-0030` … `WI-0034` · **Entry item**: `WI-0030` (`PROPOSED` → set `READY` when you open).
**Predecessor**: `docs/handoff/Wave-1-4.md` (`WAVE-1.4` closed 2026-11-16 with six items `DONE`; its production-blocking gaps — `WI-0073`, `WI-0079`, `WI-0080`, `WI-0081`, `WI-0083`, `WI-0085`, `WI-0086` and `WI-0089` — were closed by a refinement on 2026-11-21).

## 1. Open the session like this

Read, in this order, before touching anything:

1. `AGENTS.md` — §2 principles, §4 guardrails, §6 workflow, §7 session seam, §9 Definition of Done.
2. `docs/project-specifications.md` — Phase 1 baseline, especially the agent-layer and provider-independence clauses.
3. `docs/backlog/backlog-index.md` § *Wave 1.5* — the five items, criteria and statuses.
4. `docs/handoff/Wave-1-4.md` — what this wave inherits.
5. `docs/handoff/decisions-log.md` — `DEC-035` … `DEC-047` are its predecessor's. Five of them bind you hard:
   `DEC-035` (analytics are pure domain functions), `DEC-036` (derived numbers travel with their evidence),
   `DEC-039` (fingerprints hash evidence, never the clock), `DEC-041` (recalibration points are recorded beside the
   composite, never folded into it) and `DEC-046` (the agent runtime is a package decision, not a default).
6. `docs/architecture/PIQ-02-Search-Metadata-Engine.md` and `docs/architecture/PIQ-05-Canonical-Data-Model.md` — the
   DIM half of this wave lives on both stores.
7. This file.

Declare the session in your first answer: `Session: Stage-1-Wave-1.5` · wave range `WAVE-1.5` · item range
`WI-0030` … `WI-0034` · next item `WI-0030`.

## 2. Scope

| WI | Title | Status on open | Intent |
| :--- | :--- | :--- | :--- |
| `WI-0030` | Microsoft Agent Framework infrastructure + in-process Channels | `PROPOSED` | A host that can run agent turns and route messages between roles with no broker. |
| `WI-0031` | The 8 specialised agent roles | `PROPOSED` | Analyst, Thesis Guardian, Risk, News, Industry, Event, Performance, Historian — each with a prompt contract and tool surface. |
| `WI-0032` | Guardrail middleware | `PROPOSED` | Enforce "AI explains meaning; analytics determine facts" in code, not in a prompt. |
| `WI-0033` | Digital Investment Memory repository | `PROPOSED` | Historical opportunities, assumptions, events, outcomes, post-mortems — searchable through PostgreSQL `tsvector`. |
| `WI-0034` | Forecasting variance analysis engine | `PROPOSED` | Outcome vs original expectation, quantified forecast accuracy, calibration input to future confidence. |

Out of scope, and not to be absorbed: `WAVE-1.6` (`WI-0035`+, the Blazor WASM client) and every `PROPOSED`
discovery logged by `WAVE-1.4` (`WI-0079` … `WI-0088`, of which `WI-0073`, `WI-0079`, `WI-0080`, `WI-0081`, `WI-0083`, `WI-0085`, `WI-0086` and `WI-0089` are now `DONE`). Log new findings as `PROPOSED` items, never as prose here.

## 3. What already exists — do not rebuild it

Everything the agents are supposed to *explain* is already computed, stored and fingerprinted. Build on it:

- **Thesis**: `ThesisService` (submission reconciled by identity), `ThesisLifecycleService` (audited transitions),
  `ThesisHealthCalculator`/`ThesisHealthService` (one health number, idempotent by fingerprint), `ThesisReviewService`
  (`GET /api/thesis/review` reads the recorded flag).
- **Composite intelligence**: `MoifScoringEngine` (seven dimensions), `MoifCompositeCalculator` (opportunity, risk,
  confidence, predictability, event sensitivity), `IOpportunityMetricsService` (`GET …/metrics`,
  `GET …/metrics/dimensions`, `POST …/metrics/assessments`, `GET …/metrics/assessments`), all under
  `Analytics.Execute`/`Opportunity.Read`.
- **Expectation governance**: `ExpectationGovernanceCalculator` (anchor, dispersion, Bull/Base/Bear bands, realised
  variance) + `GET/POST …/expectations[/scenarios|/assessments]`.
- **Return attribution**: `PerformanceAttributionCalculator` (capital, premium, dividends, Sharpe, drawdown) +
  `POST/GET …/attribution`.
- **Event intelligence**: `CanonicalIngestionService` writes corporate/industry events **and** a PostgreSQL `jsonb`
  metadata row per event (idempotent by ingestion fingerprint); `EventImpactCalculator` scores impact and implicates
  assumptions; `EventImpactService` recalibrates, writes `EventRecalibrations` and raises `UserNotifications`
  (`POST /api/events/{id}/recalibrate`, `GET …/recalibrations`, `GET /api/notifications`,
  `POST /api/notifications/{id}/read`).
- **Knowledge & search**: `IKnowledgeSearchRepository` over PostgreSQL `tsvector`, `IKnowledgeArtifactRepository`,
  `EventMetadataEntry`/`EventMetadataQuery` over `jsonb`, Edam catalog for binaries.
- **Platform**: `PiqCapabilities` (no agent capability exists yet — see `WI-0032`), local identity/token security,
  Hangfire scheduling with recurring-job identifiers, `PiqWebApplicationFactory` integration host.

## 4. Design constraints that bind this wave

1. **The guardrail is the wave.** `WI-0032` is not a prompt instruction: an agent's output is an *explanation* attached
   to a recorded fact. It may not write `OpportunityMetrics`, `ThesisHealthScore`, `ExpectationRecord` or any other
   analytic field, and it may not issue an order. Enforce it where the write would happen, and prove refusal with a test.
2. **Deterministic tests.** No test may require a live LLM. Put the model behind an interface, inject a stub in tests,
   and pin the guardrail, the routing and the DIM queries without network access.
3. **Package approval first.** `Microsoft Agent Framework` and any LLM client are new external dependencies with
   licensing and platform impact: `AGENTS.md` §4 requires explicit human sign-off *before* adding them. Until that
   sign-off exists, `WI-0030` delivers the channel/routing/role abstraction with a provider-agnostic
   `IAgentModelClient` seam and a deterministic stub (`DEC-046`).
4. **Evidence discipline carries over.** An agent explanation attached to an assessment stores the assessment's
   fingerprint alongside it, so "which explanation explained which number" is answerable forever (`DEC-036`, `DEC-039`).
5. **No second source of truth.** DIM does not copy theses or metrics into a second store; it indexes them and stores
   what has no home elsewhere (post-mortems, lessons learned, outcome narratives) — see `DEC-045` for the rule and
   `WI-0033` for where the boundary falls.

## 5. Configuration & secrets this wave will add

- `PIQ:Agents:*` — enable flag, model client id, per-role temperature ceilings, timeouts. No keys in `appsettings`;
  secrets come from `.env` placeholders resolved into process environment (the pattern `Program.cs` already uses for
  the connection strings).
- If a model provider key is introduced: `PIQ_AGENT_API_KEY` in `.env` and `.env.example` (placeholder only). Never
  commit a real key; `pwsh -File tools/Verify-SessionSeam.ps1` checks `.env` is untracked.
- `PIQ:Agents:Channels:Capacity` — bounded-channel size, so a runaway producer cannot exhaust memory.

## 6. Decisions to take at the start of the session

1. **Agent runtime shape**: `IAgentModelClient` seam + stub (default, no package) versus MAF (requires sign-off).
2. **Channel topology**: one bounded channel per role with a typed envelope, or a single channel with a router.
3. **Where guardrails live**: a middleware around every tool call, an agent contract type that cannot express a write,
   or both (recommended: both, with the refusal tested at the boundary).
4. **DIM storage split**: what is indexed from SQL Server versus what is stored in PostgreSQL, and what is stored in
   neither because the thesis already says it.
5. **Explanation retention**: attached to the assessment (immutable, travels with the number) or a separate table
   (searchable, deletable) — state which and why.
6. **Variance calibration ownership**: does `WI-0034` write a calibrated confidence, and if so is that a *new recorded
   fact* (a versioned calibration table) rather than an edit of a past score.
7. **Agent audit**: every agent turn records role, input fingerprint, output fingerprint, model id and duration — decide
   where that row lives before writing any agent code.

## 7. Environment & verified commands

```powershell
# Build gate — must stay 0 warnings, 0 errors (TreatWarningsAsErrors is on)
dotnet build PIQ.slnx -c Release

# Test suites. `dotnet test` CANNOT run in this session (Win32Exception (5) in the VSTest host, WI-0073).
# Build Debug first: the runner executes tests/<Suite>/bin/Debug/net10.0 and will report a stale
# assembly's totals if you only built Release.
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 275 passed / 0 failed at the WAVE-1.4 refinement close
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 97 passed / 0 failed at the WAVE-1.4 refinement close

# Schema. The design-time factory defaults to Windows integrated security on localhost,1433 — do NOT pass a
# sa password: the local system of record accepts no SQL login, and `Login failed for user 'sa'` is the symptom.
dotnet ef migrations add <Name> --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext --output-dir Persistence/Migrations
dotnet ef database update --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext

# Session seam
pwsh -File tools/Verify-SessionSeam.ps1
```

The compose group must be up for search, metadata and catalog tests: `piq-postgres` (5432),
`piq-catalog-mssql` (1434). The system of record is the **host** SQL Server on 1433, not a container.

## 8. Traps that have already bitten

1. **VSTest cannot start** (`Win32Exception (5)` at `SetParentProcessExitCallback`) — use the out-of-repo runner
   (`WI-0073` still tracks promoting it to `tools/`). Its `-Filter` switch is a **no-op**: every run executes the whole
   suite.
2. **The runner runs Debug.** A green `-c Release` build plus a stale Debug folder reports yesterday's numbers.
3. **`string.Create(provider, format, args)` does not exist.** The only provider overload takes an interpolated string
   (`string.Create(CultureInfo.InvariantCulture, $"{value}")`); passing a composite format string with positional
   arguments silently binds to the wrong overload family and fails to compile. Use interpolation or `string.Format`.
4. **xUnit analyzers fail the build**, not just warn: `Assert.Single(x.Where(...))` is an error (`xUnit2031`); use the
   predicate overload.
5. **A running suite locks the output folders.** `dotnet build` of the test projects fails with MSB3021/MSB3027 while
   another process is executing the same suite — stop it, or build a different configuration first.
6. **Owned collections key on `<type>Id`** (`DEC-031`): adding a row through the navigation with an id already set
   makes EF issue an UPDATE that affects nothing. Reconcile by identity; let the model mint new ids.
7. **Side tables carry a shadow `OpportunityId`** with no navigation; read it with
   `EF.Property<Guid>(entity, "OpportunityId")` and set it through `db.Entry(entity).Property(...)`. `PerformanceRecords`
   additionally has a shadow auto-increment `Id` key.
8. **Enums are serialized as names** (`JsonStringEnumConverter` in `Program.cs`); integration tests must read them the
   same way.
9. **`TreatWarningsAsErrors` means XML docs on every public member**, no unused usings, no nullable warnings. A missing
   `<param>` is a build failure.

## 9. Definition of Done for this wave

`AGENTS.md` §9, plus the seam-specific list of §7 there: zero-warning build, both suites recorded as numbers, every
work item carrying acceptance evidence in `backlog-index.md`, new discoveries as `PROPOSED` items, a validation section
for `WAVE-1.5`, `current-handoff.md` + `handoff-history.md` updated, a kickoff brief for `WAVE-1.6`, and
`pwsh -File tools/Verify-SessionSeam.ps1` exiting 0.

Wave-specific: the guardrail must be proven by a test that an agent attempt to write an analytic field or place an
order is refused; no test may need a live model; and no new package may be added without the human sign-off recorded
in the decisions log.

## 10. First three moves

1. Read `src/PIQ.Application/Thesis/ThesisHealthService.cs` and `src/PIQ.Domain/Analytics/EventImpactCalculator.cs` to
   see how a fact and its explanation are kept apart here, then write `IAgentModelClient` + a stub model and the
   channel envelope (`WI-0030`) with tests before any role exists.
2. Decide the guardrail's enforcement point and write the refusal test **first** (`WI-0032`): an agent tool surface that
   has no method able to write a score cannot violate the rule. Then the eight roles become prompt contracts over that
   surface (`WI-0031`).
3. Only then start DIM (`WI-0033`): one query that joins a historical opportunity, its original assumptions, the events
   it lived through and the performance it recorded — searched through `tsvector` — before writing the variance engine
   (`WI-0034`) on top of it.