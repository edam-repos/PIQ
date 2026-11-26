# PIQ — Investment Intelligence Management

PIQ systematically manages investment understanding, assumptions, expectation governance and digital investment
memory across the opportunity lifecycle. It is **not** a trading bot, prediction engine or execution platform: the
standing guardrail is *"analytics determine facts; AI explains meaning"*, and the platform never fabricates a price
target or a data point.

**Delivery state.** Stage 1 (Knowledge Foundation). Waves `WAVE-1.1`, `WAVE-1.2`, `WAVE-1.3` and
`WAVE-1.7`…`WAVE-1.16` are closed — solution skeleton, security pipeline, hybrid persistence, search engine, content
catalog, container environment, hardening, credential hygiene, the provider-agnostic ingestion gateway with five
free-tier connectors, and the canonical opportunity repository with the living thesis engine — including its
refinement (scheduled health recalculation, the review queue, content-revision authorship and end-to-end SEC
financial ingestion coverage). Next: `WAVE-1.4` (multi-factor analytics, expectation governance and event
intelligence), starting at `WI-0024`; resume from `docs/handoff/current-handoff.md`.

## Prerequisites

| Requirement | Version used | Notes |
| :--- | :--- | :--- |
| .NET SDK | 11.0.100 — pinned | `global.json` fixes the **11.0.1xx** band (`rollForward: latestPatch`, `DEC-077`); a machine without that band fails with *"A compatible .NET SDK was not found."* `net10.0`, C# 13, `TreatWarningsAsErrors` solution-wide |
| Docker Desktop | Compose v2 | `piq-postgres` (5432), `piq-catalog-mssql` (1434) and `piq-rabbitmq` (5672) |
| SQL Server 2025 | host instance on `localhost,1433` | `PIQ_SystemOfRecord`, integrated security — the system of record |
| `dotnet-ef` | 10.0.11 global tool | `dotnet tool update --global dotnet-ef` if migrations misbehave |
| Edam.Data.Catalog | sibling clone at `../Edam` | referenced by project path — the build fails without it |

## Getting started

```bash
# 1. Configuration: names, never values. Fill in every placeholder.
cp .env.example .env

# 2. Container group: search database, relational content catalog, message broker, one-shot catalog init.
docker compose up -d && docker compose ps

# 3. Build gate — a clean build means zero warnings (AGENTS.md §9).
dotnet build PIQ.slnx -c Release -warnaserror

# 4. Tests. Integration tests need the compose group from step 2.
dotnet test PIQ.slnx -c Debug                          # full suite
dotnet test PIQ.slnx -c Debug --filter "Category!=Integration"   # Docker-free inner loop

# 5. Run the API (Development: local dev tokens, mocked Entra issuer).
dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj

# 6. Session boundary check before you write a handoff (AGENTS.md §7, DoD). Must exit 0.
pwsh -File tools/Verify-SessionSeam.ps1
```

`.env` holds every development secret and is git-ignored; tracked JSON carries `${NAME}` placeholders that the host
resolves at startup and refuses to start without (`DEC-015`, `DEC-016`). A fresh clone without `.env` fails loudly by
design.

Smoke test once the API is up. The host reads `.env` itself, so export the same values into your shell first:

```bash
set -a; . ./.env; set +a

curl -s -X POST http://localhost:5100/api/security/development-token \
  -H "X-PIQ-Application-Token: $PIQ_LOCAL_DEV_APPLICATION_TOKEN" \
  -H "Content-Type: application/json" \
  -d "{\"userName\":\"analyst\",\"password\":\"$PIQ_DEV_ANALYST_PASSWORD\"}"
```

## Repository map

```text
src/PIQ.Domain          domain contracts and security vocabulary (no infrastructure dependencies)
src/PIQ.Application     use-case orchestration
src/PIQ.Infrastructure  EF Core, PostgreSQL search, Edam content catalog, security provider
src/PIQ.WebAPI          ASP.NET Core host: security pipeline, endpoints, migrations startup
src/PIQ.Client.Wasm     Blazor WebAssembly client (shell only until WAVE-1.6)
src/PIQ.AgentEngine     agent host shell (eight MAF roles arrive in WAVE-1.5)
tests/                  xUnit unit and integration suites (integration requires the compose group)
docs/                   specifications, architecture, backlog, validation records, handoffs
compose.yaml            the `piq` compose project: PostgreSQL 17, SQL Server 2025 catalog, catalog init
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

Decisions live in `docs/handoff/decisions-log.md` (`DEC-001`…`DEC-017`); evidence lives in
`docs/validation/validation-index.md`.
