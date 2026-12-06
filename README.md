# PIQ — Investment Intelligence Management

PIQ systematically manages investment understanding, assumptions, expectation governance and digital investment
memory across the opportunity lifecycle. It is **not** a trading bot, prediction engine or execution platform: the
standing guardrail is *"analytics determine facts; AI explains meaning"*, and the platform never fabricates a price
target or a data point.

**Delivery state.** Stages 1, 2 and 3 are closed; the latest closed work is the `WAVE-3.37` refinement (the erasure act is an icon that expands, 2026-12-06).
What was delivered, what is deferred and why is in `docs/handoff/Programme-Close.md`; the resume point is
`docs/handoff/current-handoff.md` and the roadmap's single source of truth is the wave table in
`docs/backlog/backlog-index.md`. This paragraph deliberately does not enumerate waves — it did once and drifted by
eight waves behind them (`WI-0107`).

## What runs today

| Surface | How |
| :--- | :--- |
| The API and the Blazor WebAssembly client, in one container image | `pwsh -File tools/Start-HostedGroup.ps1` — groups, schema, image, migrations, nine-claim check |
| The API alone, on the host, for development | `dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj` → `http://localhost:5100` |
| The client alone, for development | `dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj` → `http://localhost:5002` |

## Prerequisites

| Requirement | Version used | Notes |
| :--- | :--- | :--- |
| .NET SDK | 11.0.100 — pinned | `global.json` fixes the **11.0.1xx** band (`rollForward: latestPatch`, `DEC-077`); a machine without that band fails with *"A compatible .NET SDK was not found."* The projects target `net10.0`, C# 13, `TreatWarningsAsErrors` solution-wide |
| Docker Desktop | Compose v2, Docker 28+ | runs the development group (postgres 5432, catalog-mssql 1434, rabbitmq 5672) and the hosted group (system of record 1435, API 5100) |
| SQL Server 2025 | host instance on `localhost,1433` | `PIQ_SystemOfRecord` with integrated security — the **development** default. The hosted group needs no host instance: it carries its own store |
| `dotnet-ef` | 10.0.11 global tool | `dotnet tool update --global dotnet-ef` if migrations misbehave |
| Edam.Data.Catalog | sibling clone at `../Edam` | referenced by project path — the build **and** the image build fail without it |

## Getting started

```powershell
# 1. Configuration: names, never values. Fill in every placeholder.
Copy-Item .env.example .env

# 2. Development container group: search database, relational content catalog, message broker, catalog init.
docker compose up -d
docker compose ps

# 3. Build gate — a clean build means zero warnings (AGENTS.md §9).
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false

# 4. Tests. `dotnet test` CANNOT start the VSTest host in this environment (Win32Exception (5), DEC-050), so the gate is
#    the runner below. It executes tests/<Suite>/bin/Debug/net10.0: BUILD DEBUG FIRST and read the printed timestamp —
#    a green Release build plus a stale Debug folder reports yesterday's numbers.
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit            # 773 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration     # 165 passed / 0 failed (needs the group from step 2)

# 5. Session boundary check — required before a handoff (AGENTS.md §7). Must exit 0.
pwsh -File tools/Verify-SessionSeam.ps1
```

`.env` holds every development secret and is git-ignored; tracked JSON carries `${NAME}` placeholders that the host
resolves at startup and refuses to start without (`DEC-015`, `DEC-016`). A fresh clone without `.env` fails loudly by
design.

### The hosted group

```powershell
pwsh -File tools/Start-HostedGroup.ps1
```

One idempotent command: the development group and its healthchecks, the PostgreSQL `tsvector` schema, the image
(`piq/webapi:3.3.6`, 335 files — API plus client), the containerised system of record, the repository's migrations, the
API, `/health`, then nine claims: `/health` 200, a tokenless 401, the shell at `/`, a deep link, the `/api` 404 as JSON,
the analyst's 403, token issuance 200, the fixture seed and a recorded read. `-SkipSmoke` stops after `/health`.

`docker compose -f compose.hosted.yaml down -v` destroys the **fixture store only** — the development volumes are in
the other compose project and are not touched. That split is deliberate (`DEC-118`, `DEC-125`).

The hosted group is **not a production deployment**: it runs the development identity model, borrows the development
search, catalog and broker (named at startup), and nothing is pushed anywhere (`DEC-119`, `DEC-120`, `DEC-125`).

## Smoke test once the API is up

The host reads `.env` itself, so export the same values into your shell first:

```bash
set -a; . ./.env; set +a

curl -s -X POST http://localhost:5100/api/security/development-token \
  -H "X-PIQ-Application-Token: $PIQ_LOCAL_DEV_APPLICATION_TOKEN" \
  -H "Content-Type: application/json" \
  -d "{\"userName\":\"analyst\",\"password\":\"$PIQ_DEV_ANALYST_PASSWORD\"}"
```

## What is deliberately not here

The platform is a delivered, tested reference implementation, not a production service. These are recorded gaps, not
oversights (`docs/handoff/Programme-Close.md` lists all 38 open items with their triggers):

- **No cloud deployment.** No registry push, ingress, TLS, Key Vault or Entra tenant (`WI-0158`, `DEC-017`).
- **No browser-usable credential.** Sign-in needs the platform application token typed in; a real user cannot be given
  one safely (`WI-0097`).
- **No market data.** The system of record holds no recorded bars, so the statistical model answers a named absence and
  the exposure reads are empty until `WI-0136` (bulk history) lands.
- **The agent layer is composed but idle.** The eight roles, bus, turn executor and audit row exist; nothing drives a
  turn, so `POST /api/agents/execute` answers `501` with the reason (`WI-0092`, `DEC-046`).
- **The client is read-only** by decision (`DEC-090`): authoring a thesis is `WI-0112`, a catalogue read is `WI-0113`.
- **No CI.** The gates are workstation commands (`DEC-050`).

## Repository map

```text
src/PIQ.Domain          domain contracts and security vocabulary (no infrastructure dependencies)
src/PIQ.Application     use-case orchestration
src/PIQ.Infrastructure  EF Core, PostgreSQL search, Edam content catalog, security provider, connectors
src/PIQ.WebAPI          ASP.NET Core host: security pipeline, endpoints, the served client bundle, migrations
src/PIQ.Client.Wasm     Blazor WebAssembly client (read-only; served by the API in the image)
src/PIQ.Client.Shared   package-free client contracts and the API client
src/PIQ.AgentEngine     eight agent roles, bus, turn executor, guardrails, audit
src/PIQ.Messaging.RabbitMq  the broker transport behind the PIQ-owned bus contract (DEC-096)
tests/                  xUnit unit and integration suites (integration requires the development group)
docs/                   specifications, architecture, backlog, validation records, handoffs, decisions
compose.yaml            the `piq` development project: PostgreSQL, SQL Server catalog, RabbitMQ
compose.hosted.yaml     the `piq-hosted` check: containerised system of record + the API image
deploy/Dockerfile       the runtime image: API at the root, client under wwwroot, non-root, port 8080
tools/                  seam check, in-process test runner, image build, hosted bring-up and smoke test
```

## Working in this repository

Read these first, in order: `AGENTS.md` (governance and Definition of Done), `docs/project-specifications.md`
(technology baseline), `docs/backlog/backlog-index.md` (the single source of truth for work — its wave table **is** the
roadmap; there is no separate roadmap file), `docs/handoff/current-handoff.md` (resume point). Artifact shapes for
backlog items, wave records, validation sections and decisions are in `docs/framework/templates.md`.

Two rules that shape every change:

1. **Backlog before code.** No code, schema or configuration change without a work item; conflicts between documents
   are reported, never silently resolved.
2. **One wave, one session.** Work stays inside the active wave's boundary; anything discovered outside it is logged
   as a new backlog item rather than absorbed into the session.

Decisions live in `docs/handoff/decisions-log.md` (`DEC-001`…`DEC-126`); evidence lives in
`docs/validation/validation-index.md`; the programme's closing record is `docs/handoff/Programme-Close.md`.
