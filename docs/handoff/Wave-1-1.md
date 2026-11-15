# WAVE-1.1 · Wave Handoff Record

**Wave.** Stage 1 · `WAVE-1.1` — Core Infrastructure, Security & Hybrid Persistence  
**Session.** `Session: Stage-1-Wave-1.1`  
**Closed.** 2026-11-14  
**Status.** `DONE` — 9 of 9 planned work items complete, all acceptance criteria validated  
**Authority.** `AGENTS.md` §7 (wave closure), §9 (Definition of Done)

---

## 1. Outcome

Stage 1's foundation is in place: a .NET 10 solution with the canonical domain contracts, a complete
capability-based security pipeline, both persistence engines live and validated, and the unstructured content
catalog wired to `Edam.Data.Catalog`. Nothing in this wave invents data or bypasses authorization.

| # | Work item | Result |
| :--- | :--- | :--- |
| `WI-0001` | .NET 10 solution & project libraries | 8 projects on `PIQ.slnx`; `Directory.Build.props` enforces C# 13, nullable, warnings-as-errors |
| `WI-0002` | Core canonical data model contracts | 30 contracts across 18 PIQ 05 types, 100 % property alignment |
| `WI-0003` | `ISecurityProvider` & `DefaultSecurityProvider` | 4 contracts + provider; 8 agent identities at least privilege |
| `WI-0004` | Entra ID & JWT middleware, capability policies | Application-token gateway, dual JWT bearer, one policy per capability; 401/403 proven end to end |
| `WI-0005` | `SqlServerDbContext` & entity mappings | 26 tables, 25 required FKs, 9 unique indexes, explicit precision (`DEC-006`) |
| `WI-0006` | `InitialCreate` migration | `20261114210157_InitialCreate` applied to `PIQ_SystemOfRecord` |
| `WI-0007` | PostgreSQL `tsvector`/`JSONB` DDL | Idempotent script, generated `tsvector`, 3 GIN indexes, ranking function (`DEC-008`) |
| `WI-0008` | `PostgreSqlDbContext` & search repositories | Ranked search with `<mark>` highlighting and JSONB containment through `GET /api/search` |
| `WI-0009` | `Edam.Data.Catalog` integration | Binary/text artifact round-trip through `IContentCatalog` (`DEC-010`) |

**Gate results.** `dotnet build PIQ.slnx -c Release -warnaserror` → 0 warnings / 0 errors ·
`dotnet test PIQ.slnx` → **92 passed** (72 unit + 20 integration), 0 skipped.

Full per-criterion evidence: `docs/validation/validation-index.md`.

---

## 2. What Now Exists

```
PIQ.slnx · Directory.Build.props
src/PIQ.Domain/          Models (30 contracts) · Security · Search · Content · Interfaces (8 contracts)
src/PIQ.Infrastructure/  Security/ · Persistence/ (SqlServerDbContext + 7 configs + migrations + PostgreSQL scripts)
                         Search/ (PostgreSqlDbContext + repositories) · Catalog/ (EdamContentCatalog)
src/PIQ.WebAPI/          Program.cs pipeline · Security/ · Contracts/
src/PIQ.Application/     (empty — WAVE-1.3)
src/PIQ.AgentEngine/     (empty — WAVE-1.5)
src/PIQ.Client.Wasm/     template shell (WAVE-1.6)
tests/                   PIQ.UnitTests (72) · PIQ.IntegrationTests (20)
docs/architecture/       PIQ-06-Security-Connector · PIQ-05-Canonical-Data-Model
                         PIQ-02-Search-Metadata-Engine · PIQ-02-Content-Catalog
```

**Live endpoints.** `GET /health` (anonymous) · `GET /api/opportunities` (`Opportunity.Read`) ·
`GET /api/thesis/{id}` (`Thesis.Read`) · `GET /api/search` (`Opportunity.Read`) ·
`GET /api/security/me` · `POST /api/security/development-token` ·
`POST /api/thesis` and `POST /api/agents/execute` (authorization probes that return 501).

---

## 3. Decisions Taken

| Id | Decision |
| :--- | :--- |
| `DEC-001` | Security abstractions live in `PIQ.Domain/Interfaces`, implementation in Infrastructure |
| `DEC-002` | `PIQ.slnx` is the canonical solution file (no parallel `PIQ.sln`) |
| `DEC-003` | Solution-wide build baseline in `Directory.Build.props` |
| `DEC-004` | Configuration consumed through bound options at resolution time |
| `DEC-005` | Agent scope = capability allow/deny + tenant binding; resource ACLs deferred to `WI-0043` |
| `DEC-006` | Keyless PIQ 05 entities receive shadow surrogate keys; canonical contracts untouched |
| `DEC-007` | `InvariantGlobalization` removed (it broke the EF Core toolchain) |
| `DEC-008` | PostgreSQL schema is a versioned, idempotent SQL script, not EF migrations |
| `DEC-009` | Local PostgreSQL runs in a dedicated `piq-postgres` container |
| `DEC-010` | Edam catalog consumed via `Contracts` + `FileSystem` provider, not its DI root (128 warnings) |
| `DEC-011` | Configuration resolved at resolution time for every persistence store (extends `DEC-004`) |

---

## 4. Environment Requirements (for the next session)

| Dependency | State | Command |
| :--- | :--- | :--- |
| .NET SDK 10.0.404 | installed | `dotnet --version` |
| SQL Server 2025, `localhost,1433` | running, integrated security | `sqlcmd -S localhost,1433 -E -C -Q "SELECT 1"` |
| `PIQ_SystemOfRecord` database | migrated | `dotnet ef database update --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext` |
| `piq-postgres` container, `piq_digital_memory` | running | `docker start piq-postgres` *(superseded by `WAVE-1.7`: `docker compose up -d`, `DEC-012`)* |
| `tsvector`/`JSONB` schema | applied | `Get-Content src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql -Raw \| docker exec -i piq-postgres psql -U postgres -d piq_digital_memory -v ON_ERROR_STOP=1` |
| `../Edam/src/Edam.Data.Catalog` | present | project references in `PIQ.Infrastructure.csproj` |

Integration tests require the SQL Server instance only indirectly (no connectivity at boot) but **do** require
`piq-postgres` for the three search tests and a writable catalog root for the three catalog tests (the host
redirects it to a temp directory).

---

## 5. Deviations Reported (not silent)

1. **`DEC-006` key strategy** — PIQ 05 defines identifiers for only four contracts; shadow surrogate keys were
   chosen after human sign-off, leaving the canonical model byte-identical.
2. **`DEC-007` `InvariantGlobalization`** — a `WI-0001` hardening default removed because it broke
   `dotnet ef migrations remove` ("Globalization Invariant Mode is not supported").
3. **`WI-0003` wording** — interfaces were placed in `PIQ.Domain/Interfaces` rather than
   `PIQ.Infrastructure.Security` (`DEC-001`), per the dependency rule in `project-specifications.md` §3.1.
4. **`DEC-010` Edam DI root** — not referenced because its dependency graph fails the zero-warning gate.
5. **`DEC-011` configuration timing** — all persistence registrations read configuration at resolution, not
   registration, after a real test-isolation defect was found.

---

## 6. Carried Forward

**Discovered items logged, deliberately not executed** (see `FEAT-1013`):

| Id | Title | Why deferred |
| :--- | :--- | :--- |
| `WI-0041` | `ILicenseProvider` & `IAuditProvider` + durable Security Event Repository | Needs a schema decision; in-memory audit sink suffices for Phase 1 bootstrap |
| `WI-0042` | Connector and service managed identities | Belongs with the `WAVE-1.2` connectors and Hangfire jobs |
| `WI-0043` | Explicit resource-scope ACLs | Needs the opportunity repository (`WAVE-1.3`) to scope against |

**Open risks.**

| Risk | Impact | Owner / next action |
| :--- | :--- | :--- |
| Entra ID tenant not provisioned (authority, audience, app roles) | Production SSO unverified | `WAVE-1.2` environment task |
| `dotnet-ef` 10.0.11 vs EF Core runtime 10.0.15 | Benign warning; possible scaffold drift | Developer: `dotnet tool update --global dotnet-ef` |
| Only one PostgreSQL container can bind 5432 | Provider instances conflict | Keep `piq-postgres` running; others stopped (`DEC-009`) |
| Development credentials in `appsettings.Development.json` | Local-only secrets in the tree | Never deployed; production uses Entra ID and a secret store |
| `AGENTS.md` modified in the working tree (pre-existing) | Traceability noise | Review and commit or revert deliberately |

---

## 7. Next Session Entry Point

**Open `Session: Stage-1-Wave-1.2`** (`WAVE-1.2`: Data Ingestion Gateway & Free-Tier Connectors).

Start with `WI-0010` — provider-agnostic connector interfaces (`IMarketDataProvider`,
`IFinancialDataProvider`, `INewsProvider`, `IMacroDataProvider`) plus provider capability profiles. Both
storage sinks already exist and are validated:

- canonical rows → `SqlServerDbContext` (`WAVE-1.1`)
- searchable text → `IKnowledgeSearchRepository.IndexAsync` (`WI-0008`)
- binary filings/transcripts → `IContentCatalog.StoreAsync` (`WI-0009`)

Nothing in `WAVE-1.2` needs to renegotiate a `WAVE-1.1` decision; the seams are in place.
