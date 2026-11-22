# WAVE-1.6 Kickoff · Blazor WASM Presentation Layer & Analyst Workbenches

**Session**: `Session: Stage-1-Wave-1.6` — one wave, one session (`AGENTS.md` §7).
**Wave**: `WAVE-1.6` · **Items**: `WI-0035`, `WI-0036`, `WI-0059`, `WI-0037`, `WI-0038`, `WI-0039`, `WI-0040`, `WI-0044`,
`WI-0045` · **Entry item**: `WI-0035` (`PROPOSED` → set `READY` when you open).
**Predecessor**: `docs/handoff/Wave-1-5.md` (`WAVE-1.5` closed 2026-11-21 with five items `DONE` and four discoveries
logged: `WI-0091` … `WI-0094`).
**Baseline handed over (2026-11-21, verified)**: tree clean at `d41d8b1` · `dotnet build PIQ.slnx -c Release` **0 warnings,
0 errors** · unit **347 passed / 0 failed** · integration **105 passed / 0 failed** · seam **7 checks passed** · SQL Server
**47 tables / 7 migrations** (this wave adds no migration) · PostgreSQL script re-applied (`memory_records`,
`piq_search_memory` present). Nothing is uncommitted and nothing is pushed: the branch is local.

**Read this first, then declare the session and set the entry item `READY`.** This brief is the whole seed — do not rely
on the predecessor session's memory, and do not re-open `WAVE-1.5`; if it needs more, that is a
`Session: Stage-1-Wave-1.5-Refinement` with this file as one of its inputs.

## 1. Open the session like this

Read, in this order, before touching anything:

1. `AGENTS.md` — §2 principles, §4 guardrails, §7 session seam, §9 Definition of Done.
2. `docs/project-specifications.md` — §7 (presentation layer: MudBlazor, Tailwind, the four chart libraries), §8.4 (how the
   client is run).
3. `docs/backlog/backlog-index.md` § *Wave 1.6* — nine items, their criteria and statuses.
4. `docs/handoff/Wave-1-5.md` — what this wave inherits, especially the API surfaces it will render.
5. `docs/handoff/decisions-log.md` — `DEC-004` and `DEC-011` (configuration resolved at resolution time), `DEC-016`
   (identities are configuration, not code), `DEC-038` (current price is the latest recorded close), `DEC-044` (`Sharpe`
   may be absent), `DEC-048` (commit your own verified work) and `DEC-055` … `DEC-060` (the agent layer this wave
   displays).
6. `docs/architecture/PIQ-02-Search-Metadata-Engine.md` and `PIQ-05-Canonical-Data-Model.md` — what the client may show
   without recomputing it.
7. This file.

Declare the session in your first answer: `Session: Stage-1-Wave-1.6` · wave range `WAVE-1.6` · item range `WI-0035` …
`WI-0045` · next item `WI-0035`.

## 2. Scope, and a sizing warning to take seriously

| WI | Title | Status on open | Intent |
| :--- | :--- | :--- | :--- |
| `WI-0035` | Blazor WASM shell & navigation (Category A) | `PROPOSED` | `PiqMainLayout`, top app bar, nav drawer, breadcrumbs, slide-out agent drawer, theme, dark palette. |
| `WI-0036` | Primary dashboard, six zones | `PROPOSED` | Summary banner, thesis/assumption monitor, quote panel, MOIF radar, event timeline, agent reasoning panel. |
| `WI-0059` | Category B display components | `PROPOSED` | `PiqScoreBadge`, `PiqMetricTile`, `PiqHealthGauge`, `PiqStatusTag`; threshold colours unit-tested at 49/50 and 74/75. |
| `WI-0037` | Dual charting stack (ApexCharts + TradingView) | `PROPOSED` | Candlesticks, volume, moving averages, return-attribution charts. |
| `WI-0038` | Plotly (advanced analytical surfaces) | `PROPOSED` | Volatility surfaces, correlation matrices, risk heatmaps, scenario distributions. |
| `WI-0039` | Mermaid (thesis trees, event flow) | `PROPOSED` | Interactive thesis dependency trees with health-coloured nodes. |
| `WI-0040` | Workbench 1: living thesis & expectations | `PROPOSED` | Thesis editor, assumption meters, scenario builder, event timeline, agent explanations. |
| `WI-0044` | Workbenches 2–4: explorer, risk, memory | `PROPOSED` | `MudDataGrid` screening, options/Greeks explorer, DIM + analogue search + catalog viewer. |
| `WI-0045` | Client state container & WASM memory hygiene | `PROPOSED` | `AppStateContainer`, cascading security context, `IDisposable` for JS interop and chart subscriptions. |

**Nine items is more than one session can execute well, and the wave cannot start at all without a signature.** Every item
above needs components from *new external packages* — MudBlazor, the Tailwind toolchain, ApexCharts for Blazor,
TradingView Lightweight Charts (a JS interop library), Plotly and Mermaid — and `AGENTS.md` §4 makes adding a package with
platform, licensing or security impact a **mandatory human sign-off**. That is the same gate `DEC-046` put in front of the
agent runtime. **Take the sizing decision up front, and say it out loud**: either a human records the package approvals on
day one, or this wave delivers what needs no package (a hand-written shell over Bootstrap/Tailwind utilities, with the
API surfaces bound and the components stubbed), and the rest is re-scoped into `WAVE-1.17` … `WAVE-1.20` by the backlog.
Do not discover this in hour six.

## 3. What already exists — the client renders it, it does not recompute it

The API is complete enough to power every zone. Bind to these, and read the note each carries:

- `GET /api/opportunities`, `GET /api/opportunities/{id}` — canonical rows, real data.
- `GET /api/opportunities/{id}/metrics` (live, writes nothing) and `…/metrics/dimensions` (seven sub-scores with
  `Available`/`Unavailable(reason)`); `…/metrics/assessments` (recorded history with `EvidenceFingerprint`).
  **A dimension can be unavailable**: render its reason, never a zero.
- `GET …/expectations` and `…/expectations/scenarios` — anchor, dispersion, Bull/Base/Bear bands, `IsAssessable` false when
  no expectation exists (`DEC-042`); `POST …/expectations` and `POST …/expectations/{eid}/outcome` write.
- `POST/GET …/attribution` — capital/premium/dividend decomposition; **`SharpeRatio` is `null`** when the window never
  dispersed (`DEC-044`) and must not be rendered `0.00`.
- `POST /api/events/{id}/recalibrate`, `GET …/recalibrations`, `GET /api/notifications`, `POST …/notifications/{id}/read`,
  `GET /api/events/metadata` (`payloadParsed` false means the stored text was not valid JSON).
- `POST /api/memory/records`, `GET /api/memory/records/{id}`, `GET /api/memory/search` — the Digital Investment Memory
  (`DEC-059`), which is Workbench 4's search surface.
- `GET …/forecast-variance`, `POST …/forecast-variance/calibration` — the calibration loop (`DEC-060`).
- `POST /api/agents/execute` answers **501** today (`WI-0092` is the hosted loop). The agent drawer has no route to call
  yet; decide whether to render recorded explanations from `AgentTurnRecord`/memory, or to defer the drawer with a
  `PROPOSED` item — do not invent an endpoint.

## 4. Design constraints that bind this wave

1. **The client never computes an analytic number.** It renders what the API recorded, including the reasons a number is
   absent. A client-side MOIF score, a client-side Sharpe, a client-side confidence adjustment — each is a second answer
   to a question the platform already answers, and the second one drifts (`AGENTS.md` §2.4, `DEC-035`, `DEC-042`).
2. **An explanation travels with its fingerprint.** Wherever the drawer shows an agent explanation, show the
   `EvidenceFingerprint` it is attached to, so a reader can tell which recorded number it explains (`DEC-036`). The
   guardrail is a *server* property (`DEC-057`); the client must not soften it by presenting prose as a source of numbers.
3. **Enums travel as names** (`JsonStringEnumConverter` in `Program.cs`): `SourceType`, `MemoryRecordKind`,
   `ThesisLifecycleState`, `PiqAgentRole`, `SearchSourceType`. Deserialize them the same way, or every filter silently
   selects nothing.
4. **Absences are values.** `null` Sharpe, `payloadParsed: false`, `IsAssessable: false`, empty search results with a
   note, `AvailableDimensionCount` — each has a rendering that says so. A blank tile is a lie by omission.
5. **No secrets in the client.** The WASM bundle is public: no API key, no connection string, no token issued at build
   time. The client signs in the way `POST /api/security/development-token` (Development) or Entra ID (production) already
   allow, and carries the bearer token in memory. *(Corrected 2026-11-22: this brief originally named
   `/api/security/login`, which does not exist — `SecurityEndpoints.cs` exposes `/development-token`. The session followed
   the code and recorded the correction in `DEC-062`.)*
6. **CORS is not configured.** `Program.cs` maps no CORS policy, so a WASM client on another origin cannot call the API
   today. Adding one is a security configuration change and needs the §4 sign-off; decide its shape (allowed origins from
   configuration, credentials, exposed headers) before the first fetch.

## 5. Configuration & secrets this wave will add

- `wwwroot/appsettings.json` in `PIQ.Client.Wasm` — the API base address only. Nothing else belongs there.
- `PIQ:Client:*` if the host serves the client (e.g. a base path), resolved the way the API resolves its keys (`DEC-004`).
- A CORS section on the API (`PIQ:Cors:AllowedOrigins`) if the sign-off is given — values from `appsettings`, never a
  wildcard on a credentialed endpoint.
- `.env` stays untouched unless a client secret is genuinely needed; it is not, and `Verify-SessionSeam` checks `.env`
  remains untracked.

## 6. Decisions to take at the start of the session

1. **Packages or no packages** — the approvals above, or the package-free subset and a re-scope. Do not start coding
   components against a library you have not been authorised to add.
2. **Session extent** — nine items in one session, or `WAVE-1.6` (shell + dashboard + Category B) followed by a second wave
   for charting and workbenches. Say which before the first commit.
3. **CORS and the client's origin** — allowed origins, whether the API serves the client, and whether cookies are used.
4. **How the drawer gets an explanation** — a recorded source it can read today, or `PROPOSED` until `WI-0092` lands.
5. **Testing the client** — `bUnit` is another package with the same sign-off problem; without it, component tests do not
   exist. Decide whether the wave's evidence is API-level (integration facts through `PiqWebApplicationFactory`) plus a
   manual render check, or whether a component-test package is approved.
6. **Chart library boundaries** — which library owns which surface (ApexCharts for KPI/series, TradingView for
   candles/volume, Plotly for surfaces, Mermaid for trees) and where the JS interop disposal lives (`WI-0045`).

## 7. Environment & verified commands

```powershell
# Build gate — must stay 0 warnings, 0 errors (TreatWarningsAsErrors is on)
dotnet build PIQ.slnx -c Release

# Test suites. `dotnet test` CANNOT run in this session (Win32Exception (5) in the VSTest host, WI-0073).
# Build Debug first: the runner executes tests/<Suite>/bin/Debug/net10.0 and will report a stale assembly's
# totals if you only built Release.
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 347 passed / 0 failed at the WAVE-1.5 close
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 105 passed / 0 failed at the WAVE-1.5 close

# The client. It is the untouched template today (Bootstrap, Counter, Weather pages).
dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj

# Session seam
pwsh -File tools/Verify-SessionSeam.ps1
```

The compose group must be up for search, memory and catalog tests: `piq-postgres` (5432), `piq-catalog-mssql` (1434). The
system of record is the **host** SQL Server on 1433, not a container.

PostgreSQL schema — re-apply after any schema edit (idempotent):

```powershell
Get-Content src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql -Raw |
  docker exec -i piq-postgres psql -U postgres -d piq_digital_memory -v ON_ERROR_STOP=1
```

## 8. Traps that have already bitten

1. **The sandbox denies named pipes**, so `dotnet build` fails with `MSB3883 … \\.\pipe\LOCAL\dotnet_…` and reports
   "0 errors" with no project output. Run the gate where MSBuild and the Roslyn compiler server can open a pipe, or the
   build reports a failure it cannot explain (recorded 2026-11-21).
2. **VSTest cannot start** (`Win32Exception (5)`) — use the repository runner (`tools/Run-PiqTests.ps1`, `DEC-050`).
3. **The runner runs Debug.** A green `-c Release` build plus a stale Debug folder reports yesterday's numbers.
4. **`string.Create(provider, format, args)` does not exist** — only the interpolated-string overload.
5. **xUnit analyzers fail the build**: `Assert.Single(x.Where(...))` is an error (`xUnit2031`); use the predicate overload.
6. **A running suite locks the output folders.** Build the other configuration first, or stop the suite.
7. **A canonical PIQ 05 model must not carry a bare `Id`** (`DEC-006`) — `SqlServerModelTests.CanonicalContracts_RemainFreeOfSurrogateKeys`
   scans every class in `PIQ.Domain.Models`, including projections. Name the property for what it identifies
   (`ReferenceId`, `MemoryRecordId`); a search-hit type called `MemorySearchRow` with `Id` fails that test.
8. **Enums are serialized as names** — a filter posted as `"0"` selects nothing.
9. **`TreatWarningsAsErrors` means XML docs on every public member**, no unused usings, no nullable warnings.
10. **The Web API has no CORS policy** — a client on another origin gets a preflight failure that looks like a network
    error, not a 403.

## 9. Definition of Done for this wave

`AGENTS.md` §9, plus the seam-specific list of §7 there: zero-warning build, both suites recorded as numbers, every work item
carrying acceptance evidence in `backlog-index.md`, new discoveries as `PROPOSED` items, a validation section for
`WAVE-1.6`, `current-handoff.md` + `handoff-history.md` updated, a kickoff brief for the next wave, and
`pwsh -File tools/Verify-SessionSeam.ps1` exiting 0. Wave-specific: no package added without a sign-off recorded in the
decisions log, no analytic number computed in the client, and every rendered absence (empty result, unavailable
dimension, null Sharpe) visible as an absence rather than a zero.

## 10. First three moves

1. Read `src/PIQ.Client.Wasm/Program.cs`, `App.razor` and `Layout/MainLayout.razor` and write down what the template does,
   then settle §6.1 and §6.2 with a human **before** the first component: the package decision decides whether this wave is
   one session or four.
2. With the decision made, build `WI-0035`'s shell against the API the platform already has: a layout, a nav drawer and one
   page that lists real opportunities from `GET /api/opportunities` — a shell rendering recorded data is worth more than a
   beautiful shell rendering fixtures, and it proves the CORS decision at the same time.
3. Then `WI-0059` before the dashboard (`WI-0036`): the badge, tile, gauge and status tag are what the six zones are made
   of, their thresholds are the only numbers this wave gets to own, and they are the one part of the client that can be
   unit-tested with no package at all.
