# PIQ Current Handoff

*Single entry point for resuming work. Updated at the end of every session.*

| Field | Value |
| :--- | :--- |
| **Session** | `Session: Stage-1-Wave-1.16` |
| **Wave range covered** | `WAVE-1.1` … `WAVE-1.16` — sixteen waves, one session (pre-contract; the reason `WAVE-1.16` exists). From `Session: Stage-1-Wave-1.2` onward a session declares its range **before** it starts. |
| **Work-item range** | `WI-0001` … `WI-0070` |
| **Wave status** | `DONE` — `WI-0070` complete; `WAVE-1.1` and `WAVE-1.7`…`WAVE-1.16` closed, `WAVE-1.2`…`WAVE-1.6` still ahead |
| **Last updated** | 2026-11-14 |
| **Completed in this session** | `WAVE-1.1` closure (`WI-0001`…`WI-0009`), `WAVE-1.7` (`WI-0046`…`WI-0048`), `WAVE-1.8` (`WI-0049`…`WI-0053`), `WAVE-1.9` (`WI-0054`, `WI-0055`), `WAVE-1.10` (`WI-0056`…`WI-0058`), `WAVE-1.11` (`WI-0060`), `WAVE-1.12` (`WI-0061`, `WI-0062`), `WAVE-1.13` (`WI-0063`, `WI-0064`), `WAVE-1.14` (`WI-0065`, `WI-0066`), `WAVE-1.15` (`WI-0069`), `WAVE-1.16` (`WI-0070`) |
| **Next work item** | `WI-0010` (`READY`) — in a **new** session (`Session: Stage-1-Wave-1.2`); open with `docs/handoff/Wave-1-2-Kickoff.md` |

---

## 1. State of the Delivery

| WI | Title | Status | Evidence |
| :--- | :--- | :--- | :--- |
| `WI-0001` | .NET 10 solution & project libraries | `DONE` | `PIQ.slnx` with 8 projects; `dotnet build PIQ.slnx -c Release -warnaserror` → 0 warnings / 0 errors |
| `WI-0002` | Core canonical data model contracts | `DONE` | 30 contracts under `src/PIQ.Domain/Models`; `CanonicalModelAlignmentTests` verifies every PIQ 05 property |
| `WI-0003` | `ISecurityProvider` & `DefaultSecurityProvider` | `DONE` | 4 security abstractions + provider; 8 agent identities with least privilege |
| `WI-0004` | Entra ID & JWT middleware, capability policies | `DONE` | Application token gateway + dual JWT bearer + one policy per capability; 401/403 proven by integration tests |
| `WI-0005` | `SqlServerDbContext` & entity mappings | `DONE` | 26 tables, 25 required FKs, 9 unique indexes, explicit precision; `SqlServerModelTests` (9 tests) |
| `WI-0006` | `InitialCreate` migration applied | `DONE` | `20261114210157_InitialCreate` applied to `PIQ_SystemOfRecord`; FK/unique/round-trip probes recorded in the validation index |
| `WI-0007` | PostgreSQL `tsvector`/`JSONB` DDL + GIN indexes | `DONE` | `init_postgres_tsvector.sql` applied (idempotent); GIN plans at 200k/100k rows |
| `WI-0008` | `PostgreSqlDbContext` + search repositories | `DONE` | Ranked search with `<mark>` highlighting proven end to end through `GET /api/search`; JSONB containment isolated |
| `WI-0009` | `Edam.Data.Catalog` integration | `DONE` | `IContentCatalog` over Edam contracts; binary round-trip, addressing isolation, traversal rejection |
| `WI-0046` | PIQ solution container group | `DONE` | `compose.yaml` (`postgres` + `catalog-mssql` + one-shot init); volumes adopted; `.env` gitignored; runbook `PIQ-04-Container-Environment.md` |
| `WI-0047` | Relational catalog provider | `DONE` | `Edam.Data.Catalog.MsSql` as shipped; `PIQ_Catalog` holds the five `dbo.edam_*` tables; `RelationalContentCatalogTests` (2) |
| `WI-0048` | Target switch + revalidation | `DONE` | Development resolves `Target=mssql`; `WI-0009` criteria re-proven on relational storage (branch count 16 → 20, file-system root untouched); file-system arm still covered |
| `WI-0049` | Streaming artifact hash | `DONE` | `HashingReadStream` + rewritten `StoreAsync`; 1 MB forward-only stream hashes in one pass |
| `WI-0050` | Write-order proof | `DONE` | bytes → metadata; a throwing content seam leaves no metadata leaf |
| `WI-0051` | Docker-free unit path | `DONE` | `Category=Integration` trait on 4 classes; `--filter "Category!=Integration"` → 76 passed |
| `WI-0052` | Opportunity purge | `DONE` | `IContentCatalog.PurgeAsync` + `ContentArtifactPurgeResult`; relational purge complete, file-system reports retained branches |
| `WI-0053` | System-of-record position | `DONE` | `PIQ-04-Container-Environment.md` §7: rationale, cost, trigger, switch procedure |
| `WI-0054` | Symmetric purge | `DONE` | `DeleteItem` is on the contract after all — probe removed; both targets report `IsComplete` |
| `WI-0055` | Streaming content seam | `DONE` | Both Edam providers stream (`DEC-014`); 8 MB artifact round-trips through `PIQ_Catalog` |
| `WI-0056` | Streaming reads | `DONE` | `MsSqlContentStream` over `SequentialAccess`; forward-only read proven, connection released on dispose |
| `WI-0057` | Edam catalog suite runnable | `DONE` | MSTest 4 in-process MTP runner; `dotnet test` needs `global.json` opt-in (`WI-0065`) and this sandbox denies the CLI's named pipe, so `dotnet run` stays the local entry point |
| `WI-0058` | Edam suite defect fixes | `DONE` | Scratch-dir fallback, two `MemoryStream` casts removed, `ParseTarget` default restored — suite **12/12** |
| `WI-0060` | Development secrets out of committed JSON | `DONE` | `${NAME}` placeholders + `.env` (git-ignored) + `DotEnvFile`; `DEC-015` |
| `WI-0061` | No compiled credentials | `DONE` | Token and the three identities come from configuration; startup fails when either is missing — `DEC-016` |
| `WI-0062` | Mocked Entra ID issuer | `DONE` | `PIQ.EntraId` proven without a tenant: 200 / 403 / 401; real tenant deferred — `DEC-017` |
| `WI-0063` | Repository entry point | `DONE` | Root `README.md`: prerequisites, `.env`, compose, gate; drift corrected in `PIQ-02` and this handoff |
| `WI-0064` | Artifact templates, honest document tree | `DONE` | `docs/framework/templates.md` (7 shapes); `AGENTS.md` §10 now shows what exists and where the roadmap lives |
| `WI-0065` | `dotnet test` on the Edam catalog project | `DONE` | Edam `global.json` MTP opt-in; residual is the sandbox pipe denial, proven — `dotnet run` runs the same 12/12 |
| `WI-0066` | PIQ 07 architecture document | `DONE` | `docs/architecture/PIQ-07-Data-Gathering-Framework.md`; §8 escalates the prediction-model conflict as `WI-0068` |
| `WI-0069` | `WAVE-1.2` session seed | `DONE` | `docs/handoff/Wave-1-2-Kickoff.md`; `WI-0010` → `READY`; `WI-0017` criteria corrected to `Administration.Manage` |
| `WI-0070` | Session seam contract + mechanical check | `DONE` | `AGENTS.md` §7 close/open contract, §9 DoD, §10 tree; `templates.md` §8–§9; `tools/Verify-SessionSeam.ps1` (7 checks, 3 real defects found on first run) |

Full evidence record: `docs/validation/validation-index.md`. Wave closures: `docs/handoff/Wave-1-1.md`,
`docs/handoff/Wave-1-7.md`, `docs/handoff/Wave-1-10.md`, `docs/handoff/Wave-1-11.md`, `docs/handoff/Wave-1-12.md`.
Relational mapping: `docs/architecture/PIQ-05-Canonical-Data-Model.md`. Search
engine: `docs/architecture/PIQ-02-Search-Metadata-Engine.md`. Content catalog:
`docs/architecture/PIQ-02-Content-Catalog.md`. Environment: `docs/architecture/PIQ-04-Container-Environment.md`.

## 2. Verification Commands

```bash
dotnet build PIQ.slnx -c Release -warnaserror    # must report 0 warnings, 0 errors
dotnet test  PIQ.slnx -c Debug                   # 90 unit + 29 integration tests, all passing
dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj   # Development: local dev tokens enabled
```

Database (SQL Server 2025, integrated security, `PIQ_SystemOfRecord`):

```bash
dotnet ef migrations list  --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
dotnet ef database update  --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
sqlcmd -S localhost,1433 -E -C -d PIQ_SystemOfRecord -Q "SELECT COUNT(*) FROM sys.tables"
```

Search engine (PostgreSQL 17 container, `piq_digital_memory`) — **required by the integration tests**:

```bash
docker compose up -d                     # postgres + catalog-mssql + one-shot PIQ_Catalog init
Get-Content src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql -Raw |
  docker exec -i piq-postgres psql -U postgres -d piq_digital_memory -v ON_ERROR_STOP=1
docker exec piq-postgres psql -U postgres -d piq_digital_memory \
  -c "SELECT * FROM piq_search_documents('data center demand', 5, NULL, NULL);"
```

Manual smoke test (Development environment):

```bash
# 1. Platform credential is required before anything else → 401
curl -i http://localhost:5100/api/opportunities

# 2. Obtain a development token (analyst cannot modify theses)
curl -X POST http://localhost:5100/api/security/development-token \
  -H "X-PIQ-Application-Token: $PIQ_LOCAL_DEV_APPLICATION_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"userName":"analyst","password":"$PIQ_DEV_ANALYST_PASSWORD"}'

# 3. Call a secured endpoint with the issued bearer token → 200
curl -i http://localhost:5100/api/opportunities \
  -H "X-PIQ-Application-Token: $PIQ_LOCAL_DEV_APPLICATION_TOKEN" \
  -H "Authorization: Bearer <accessToken>"
```

## 3. What Exists Now

```
PIQ.slnx · Directory.Build.props (C# 13, nullable, warnings-as-errors) · compose.yaml · .env.example
src/PIQ.Domain/          Models (30 canonical contracts) · Security (vocabulary, principals, agents) · Interfaces (security + catalog contracts)
src/PIQ.Infrastructure/  Security/ (DefaultSecurityProvider, options, DI)
                         Persistence/ (SqlServerDbContext, 7 configuration classes, conventions, DI, design-time factory)
                         Persistence/Migrations/ (20261114210157_InitialCreate + snapshot)
                         Persistence/Scripts/init_postgres_tsvector.sql
                         Search/ (PostgreSqlDbContext, 2 repositories, DI)
                         Catalog/ (EdamContentCatalog, options, DI — filesystem + mssql targets)
src/PIQ.Application/     (empty — WAVE-1.3)
src/PIQ.AgentEngine/     (empty — WAVE-1.5)
src/PIQ.WebAPI/          Program.cs (pipeline + secured endpoints) · Security/ (gateway, JWT, policies, dev tokens)
                         Contracts/ (opportunity + knowledge search responses)
src/PIQ.Client.Wasm/     Blazor WASM template shell (unmodified — WAVE-1.6)
tests/PIQ.UnitTests/     Security, canonical model, EF Core (SQL Server + PostgreSQL) model, catalog contract tests
tests/PIQ.IntegrationTests/ Web API host, security pipeline, search engine, content catalog (both targets)
docs/architecture/PIQ-06-Security-Connector.md · PIQ-05-Canonical-Data-Model.md · PIQ-04-Container-Environment.md
                    PIQ-02-Search-Metadata-Engine.md · PIQ-02-Content-Catalog.md
docs/handoff/Wave-1-1.md (wave closure record)
```

## 4. Deliberate Scaffold Behaviour (do not mistake for a defect)

- `POST /api/thesis` returns **501** and `POST /api/agents/execute` returns **501** *after* authorization
  succeeds — the thesis engine (`WAVE-1.3`) and agent engine (`WAVE-1.5`) are not built yet.
- `GET /api/opportunities` returns **200** with an empty collection; no data is fabricated and no repository
  reads the new tables yet (`WAVE-1.3`).
- Local development credentials (`analyst` / `pm` / `admin`) exist only when
  `PIQ:Security:Default:DevelopmentMode` is `true`; `appsettings.json` keeps it `false`.
- `appsettings.json` carries a documented `sa` template connection string; `appsettings.Development.json`
  overrides it with Windows integrated security. No secret is committed.

## 5. Next Steps

`WAVE-1.1` and `WAVE-1.7` are closed; their records are `docs/handoff/Wave-1-1.md` and
`docs/handoff/Wave-1-7.md`. **Do not extend this session** — per `AGENTS.md` §7, open a new session and seed it
with `AGENTS.md`, `project-specifications.md`, `backlog-index.md`, `PIQ-07-Data-Gathering-Framework.md` and `Wave-1-2-Kickoff.md`.

1. **`WAVE-1.2`** (`Session: Stage-1-Wave-1.2`) — start at `WI-0010` (`READY`; provider-agnostic connector interfaces),
   then `WI-0011`+ free-tier connectors and the canonical normalisation pipeline. All three storage sinks exist
   and are proven: canonical rows (host, 1433), searchable text (container, 5432), artifacts (container, 1434).
   Ingest through `IContentCatalog.StoreAsync` — it hashes and stores in one pass; use
   `--filter "Category!=Integration"` for a container-free inner loop. The seeded brief is `Wave-1-2-Kickoff.md`.
2. **Carry-over candidates** — `WI-0041`, `WI-0042` and `WI-0043` (FEAT-1013) are logged `PROPOSED`. Entra ID
   runs against a mocked issuer in development and testing (`DEC-017`); a real tenant is deferred, not scheduled.

> **PIN (2026-11-14) — CLOSED the same day.** `PIN-001` (purge asymmetry) turned out to be a PIQ adapter defect,
> not a provider gap, and was fixed in `WI-0054`. `PIN-002` (payload buffering) was fixed in `WI-0055` by patching
> both Edam providers to stream (`DEC-014`), and `WI-0056` removed the last residual — MS-SQL **reads** no longer
> materialise a `byte[]` (`SequentialAccess` + `MsSqlContentStream`). History in `docs/handoff/catalog-residuals-pin.md`.

## 6. Open Risks & Dependencies

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| Only one PostgreSQL container can bind port 5432 | `piq-postgres`, `edam-postgres` and `aletheia-postgres` conflict | `DEC-012`: `docker compose up -d` owns PostgreSQL; the other two stacks stay stopped |
| Integration tests require the compose group | `dotnet test` fails without Docker | `docker compose up -d`; search tests fail with an actionable message, relational catalog tests likewise |
| SQL Server container needs ~2 GB RAM and ~40 s to become healthy | first `compose up` looks stalled | healthcheck `start_period: 40s`; see `PIQ-04-Container-Environment.md` §5 |
| `dotnet-ef` 10.0.11 vs EF Core runtime 10.0.15 | Benign tooling warning today; future scaffold drift | Developer runs `dotnet tool update --global dotnet-ef` (machine-level change, deliberately not automated) |
| No real Entra ID tenant (authority, audience, app roles) | Production SSO unverified | The mocked Entra issuer exercises routing, validation and capability authorization (DEC-017); tenant onboarding is deferred with an explicit trigger, not an open task |
| `TradeBars.[Open]`/`[High]`/`[Close]` are T-SQL keywords | Hand-written SQL fails without brackets | EF Core quotes them automatically; bracketed access documented in `PIQ-05-Canonical-Data-Model.md` §5 |
| Development credentials are configuration, not secrets in code | An unset variable stops startup | `` placeholders resolved from the git-ignored `.env` (DEC-015); no credential in any tracked file |
| Edam catalog DI root cannot be referenced | Provider selection is PIQ-owned code (~20 lines) | `DEC-010`; adding a back-end is one project reference plus one registration arm |
| Edam is patched in place (`DEC-014`) | An upstream Edam upgrade silently drops streaming and the test-runner fixes | Re-apply the recorded edits or upstream them; the catalog suite is the check |

## 7. Discovered Items Logged, Not Executed

`WI-0041` (ILicenseProvider/IAuditProvider + durable Security Event Repository), `WI-0042` (connector and
service managed identities), `WI-0043` (resource-scope ACLs). See `docs/backlog/backlog-index.md` FEAT-1013.
