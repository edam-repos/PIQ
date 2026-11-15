# WAVE-1.7 · Wave Handoff Record

**Wave.** Stage 1 · `WAVE-1.7` — Containerized Solution Environment & Relational Catalog  
**Session.** `Session: Stage-1-Wave-1.7`  
**Closed.** 2026-11-14  
**Status.** `DONE` — 3 of 3 work items complete and validated  
**Authority.** `AGENTS.md` §7 (wave closure), §9 (Definition of Done)

---

## 1. Outcome

The local back-end is now one reproducible environment instead of a remembered `docker run`, and the content
catalog has left the file system for a dedicated relational database. Both changes are configuration-level for
callers: `IContentCatalog` never changed.

| # | Work item | Result |
| :--- | :--- | :--- |
| `WI-0046` | PIQ solution container group | `compose.yaml`: `postgres` + `catalog-mssql` + `catalog-db-init` on one `piq` network; existing volumes adopted; `.env` gitignored; runbook |
| `WI-0047` | Relational catalog provider | `Edam.Data.Catalog.MsSql` referenced as shipped; `mssql` arm in `AddPiqContentCatalog`; `PIQ_Catalog` populated by Edam's lazy schema |
| `WI-0048` | Target switch + revalidation | Development now resolves `Target=mssql`; all `WI-0009` criteria re-proven on relational storage; file-system arm kept covered |

**Gates.** `dotnet build PIQ.slnx -c Release -warnaserror` → 0 warnings / 0 errors ·
`dotnet test PIQ.slnx` → **95 passed** (73 unit + 22 integration), 0 skipped.

Evidence: `docs/validation/validation-index.md` (WAVE-1.7 section).

---

## 2. The Environment

| Service | Image | Port | Volume | Purpose |
| :--- | :--- | ---: | :--- | :--- |
| `piq-postgres` | `postgres:17-alpine` | 5432 | `piq_pgdata` | `knowledge_search`, `event_metadata`, `piq_search_documents` |
| `piq-catalog-mssql` | `mcr.microsoft.com/mssql/server:2025-latest` | **1434** | `piq_catalog_mssql` | `PIQ_Catalog` |
| `piq-catalog-db-init` | same SQL Server image | — | — | one-shot `CREATE DATABASE PIQ_Catalog`, exits 0 |

Unchanged and intentionally outside the group: **`PIQ_SystemOfRecord` on the host SQL Server 2025 (1433,
integrated security)**. Port 1434 keeps the two instances apart, so nothing from `WAVE-1.1` was renegotiated.

```powershell
Copy-Item .env.example .env     # once
docker compose up -d            # every day
docker compose down             # stop, keep data
docker compose down -v          # destroy local data (irreversible)
```

Operational detail: `docs/architecture/PIQ-04-Container-Environment.md`.

---

## 3. Decisions Taken

| Id | Decision |
| :--- | :--- |
| `DEC-012` | One Compose solution group replaces the standalone `piq-postgres` container (supersedes the mechanics of `DEC-009`) |
| `DEC-013` | The relational catalog uses Edam's MSSQL provider **exactly as shipped** — `dbo.edam_*` inside the isolated `PIQ_Catalog`; no fork, no PIQ-owned schema, no upstream naming change |

`DEC-013` was settled after two rejected variants (PIQ-owned `CatalogDbContext`; an upstream schema/prefix
change). Both were abandoned as cosmetic: the database is catalog-only, so the vendor prefix has no collision
scope, and the provider is already warning-clean.

---

## 4. Deviations Reported (not silent)

1. **Schema/naming requirement withdrawn** — you asked for schema `Catalog` with unprefixed tables, then agreed
   the isolated database makes it unnecessary. Recorded in backlog revision 2.2 and `DEC-013`; the draft fix
   sheet for the Edam repo was deleted so it cannot mislead later.
2. **`Microsoft.Data.SqlClient` unification** — PIQ resolves 6.1.7 (EF Core 10) while the Edam project pins
   5.1.6. NuGet unifies upward; SqlClient 6 encrypts by default, so the catalog DSN carries
   `TrustServerCertificate=True`. Verified working; a machine-level pin was deliberately not introduced.
3. **Test residue in `PIQ_Catalog`** — the `PIQ.Content` container row and one branch per
   (opportunity, category) persist between runs (artifacts are deleted). Accepted for disposable dev storage;
   `docker compose down -v` purges it.

---

## 5. Open Risks

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| SQL Server container needs ~2 GB RAM and ~40 s to become healthy | First `compose up` looks stalled; low-memory machines struggle | `start_period: 40s` healthcheck; documented in the runbook §5 |
| Only one PostgreSQL may bind 5432 | `edam-postgres` / `aletheia-postgres` conflict | Keep those stacks stopped; the group owns the port |
| Two SQL Server instances in play (host 1433, container 1434) | Confusing DSNs | Documented in `PIQ-04` §4 and `PIQ-02-Content-Catalog` §4.1 |
| Entra ID tenant still not provisioned | Production SSO unverified | Unchanged carry-over to `WAVE-1.2` |
| `dotnet-ef` 10.0.11 vs EF Core runtime 10.0.15 | Benign warning today | Developer-run `dotnet tool update --global dotnet-ef` |
| Development secrets in `appsettings.Development.json` and `.env` | Local-only credentials in the tree | `.env` gitignored; appsettings holds local-only values; production uses Entra ID and a secret store |

---

## 6. Next Session Entry Point

**Open `Session: Stage-1-Wave-1.2`** (Data Ingestion Gateway & Free-Tier Connectors), seeded with `AGENTS.md`,
`project-specifications.md`, `backlog-index.md` (WAVE-1.2) and this record. Start at **`WI-0010`**
(provider-agnostic connector interfaces + canonical normalisation).

Every storage sink an ingestion connector needs now exists and is proven:

| Sink | Surface | Proven by |
| :--- | :--- | :--- |
| canonical rows | `SqlServerDbContext` (host, 1433) | `WAVE-1.1` migration + model tests |
| searchable text | `IKnowledgeSearchRepository.IndexAsync` (container, 5432) | `SearchEngineTests`, GIN plan evidence |
| binary / unstructured artifacts | `IContentCatalog.StoreAsync` (container, 1434) | `ContentCatalogTests`, `RelationalContentCatalogTests` |

Nothing in `WAVE-1.2` needs to revisit a `WAVE-1.7` decision.
