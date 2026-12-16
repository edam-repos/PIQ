# PIQ Validation Index

*Authoritative record of validation evidence per work item. Referenced by the backlog and handoff.*

## Counting conventions (`WI-0108`)

Two numbers appear in almost every wave record and they are **not interchangeable**:

| Figure | Command that produces it | What it counts |
| :--- | :--- | :--- |
| `sys.tables` | `sqlcmd -S localhost -d PIQ_SystemOfRecord -E -h -1 -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.tables;"` | every table in that store, **including** the runtime tables a scheduled host creates (Hangfire's 11) |
| applied migrations | `sqlcmd … "SELECT COUNT(*) FROM __EFMigrationsHistory"`, or `dotnet ef migrations list --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext` | the migrations **applied** to that store |

Sections that record **47 tables / 7 migrations** measured the database on the day of that wave:
`20261121203637_WAVE14_ExpectationAssessmentMeasure` was applied on **2026-11-21**, after `WAVE-1.4` had recorded seven,
and later records copied the older number. They are evidence of what each wave measured, not a live count, and they are
left as written. The current baseline is **47 tables / 8 applied migrations** on the host instance (which starts the
scheduler), and **36 tables / 8 migrations** in a freshly migrated store with no scheduler — the difference is exactly
Hangfire's eleven, proved by a table-by-table diff in `§ WAVE-3.3`.

---

## WAVE-1.1 · Work Items `WI-0001` – `WI-0004` (validated 2026-11-14)

**Environment.** .NET SDK 10.0.404 · Windows · `PIQ.slnx`

### Build gate

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Debug` | Build succeeded — 0 warnings, 0 errors |
| `dotnet build PIQ.slnx -c Release -warnaserror` | Build succeeded — 0 warnings, 0 errors |

### Test gate

| Suite | Result |
| :--- | :--- |
| `tests/PIQ.UnitTests` | 53 passed, 0 failed |
| `tests/PIQ.IntegrationTests` | 14 passed, 0 failed |
| **Total** | **67 passed, 0 failed, 0 skipped** |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0001` | Solution compiles with 0 errors/warnings on `dotnet build PIQ.slnx` | Build gate above; 8 projects in `PIQ.slnx` (`PIQ.Domain`, `PIQ.Infrastructure`, `PIQ.AgentEngine`, `PIQ.Application`, `PIQ.WebAPI`, `PIQ.Client.Wasm`, `PIQ.UnitTests`, `PIQ.IntegrationTests`) |
| `WI-0002` | Models align 100% with PIQ 05 canonical specification | `CanonicalModelAlignmentTests.CanonicalContracts_ExposeEveryPropertyDefinedByPIQ05` asserts the full property inventory of all 18 PIQ 05 contracts; supporting types (`ProductLine`, `ServiceLine`, `IndustryTrend`, `IndustryRisk`, `IndustryEvent`, `Assumption`, `RiskFactor`, `Catalyst`, plus `SegmentPerformance`, `EarningsIntelligence`, `MarketStatistics`) are present |
| `WI-0003` | Local agent and user identity tokens validate successfully without external IDP dependencies | `DefaultSecurityProviderTests` (23 tests): application token validation, local credential authentication, 8 agent identities, capability authorization, denial precedence, audit sink. `PiqAgentIdentitiesTests` (9 tests): least privilege, stable identifiers |
| `WI-0004` | Secure endpoints enforce capability claims and return HTTP 401/403 appropriately | `SecurityPipelineTests` (14 tests): 401 without/with invalid application token, 401 without bearer, 200 with `Opportunity.Read`, 403 without `Thesis.Modify`/`Agent.Execute`, 501 after authorization succeeds, agent-token principal projection, development token issuance gating |

### Behavioural evidence (integration host, Development environment)

| Scenario | Expected | Observed |
| :--- | :--- | :--- |
| `GET /health` without credentials | 200 | 200 |
| `GET /api/opportunities` without application token | 401 | 401 |
| `GET /api/opportunities` with application token, no bearer | 401 | 401 |
| `GET /api/opportunities`, analyst bearer (`Opportunity.Read`) | 200 | 200 |
| `GET /api/opportunities`, tampered bearer | 401 | 401 |
| `POST /api/thesis`, analyst bearer (no `Thesis.Modify`) | 403 | 403 |
| `POST /api/thesis`, portfolio-manager bearer (`Thesis.Modify`) | authorized | 501 (engine deferred to WAVE-1.3) |
| `POST /api/agents/execute`, analyst bearer (no `Agent.Execute`) | 403 | 403 |
| `POST /api/agents/execute`, portfolio-manager bearer | authorized | 501 (engine deferred to WAVE-1.5) |
| `GET /api/security/me`, agent bearer (`RiskAnalyst`) | 200, `PrincipalType=Agent` | 200 |
| `POST /api/security/development-token` without application token | 401 | 401 |
| `POST /api/security/development-token` with wrong password | 401 | 401 |

### Scope notes

- Persistence (`WI-0005`–`WI-0009`) is **not** validated here: no SQL Server or PostgreSQL instance was
  contacted in this session.
- `POST /api/thesis` and `POST /api/agents/execute` return 501 by design; they are authorization probes,
  not working features.

---

## WAVE-1.1 · Work Items `WI-0005` – `WI-0006` (validated 2026-11-14)

**Environment.** .NET SDK 10.0.404 · EF Core 10.0.15 · `dotnet-ef` 10.0.11 · SQL Server 2025
(17.0.1155.3, `localhost,1433`) · Windows integrated security (`openk-mini-04\esobr`) · database
`PIQ_SystemOfRecord`

### Build and test gate

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release -warnaserror` | Build succeeded — 0 warnings, 0 errors |
| `dotnet test PIQ.slnx -c Debug` | **76 passed**, 0 failed, 0 skipped (62 unit + 14 integration) |
| `dotnet ef migrations add InitialCreate` | Migration + snapshot generated, no model warnings |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0005` | `SqlServerDbContext` exists with Fluent API mappings for the relational domains | `src/PIQ.Infrastructure/Persistence/SqlServerDbContext.cs` (14 `DbSet`s) + 7 `IEntityTypeConfiguration` classes in `Persistence/Configurations`; DI via `AddPiqSqlServerPersistence` |
| `WI-0005` | Primary keys defined | `SqlServerModelTests.EveryEntityType_DeclaresAPrimaryKey` (26 tables, incl. 12 owned/collection tables). Canonical keys used where PIQ 05 defines them; shadow keys elsewhere (`DEC-006`) |
| `WI-0005` | Foreign key constraints defined | `SqlServerModelTests.NonRootEntityTypes_ReferenceTheirAggregateOrThesis`; migration emits **25 foreign keys**, all `ON DELETE CASCADE`, all **required** (`OpportunityId`/`ThesisId` non-nullable — 23 required `OpportunityId` columns, 0 nullable) |
| `WI-0005` | Indexes defined | `SqlServerModelTests.SecurityIdentity_HasOneAuthoritativeSymbolIndex`, `MarketDataAndThesisRows_AreUniquePerOpportunity`; **9 unique** non-PK indexes plus 11 supporting indexes |
| `WI-0005` | Precision settings defined | `SqlServerModelTests.EveryDecimalProperty_DeclaresPrecisionAndScale` + `EveryStringProperty_DeclaresLengthOrColumnType`; money `decimal(18,4)`, ratios/Greeks `decimal(18,6)`, strings `nvarchar(256)`/`nvarchar(max)` |
| `WI-0005` | Canonical contracts unaltered | `SqlServerModelTests.CanonicalContracts_RemainFreeOfSurrogateKeys` |
| `WI-0006` | `InitialCreate` migration generated | `src/PIQ.Infrastructure/Persistence/Migrations/20261114210157_InitialCreate.cs` (26 `CreateTable`, `Down()` drops them symmetrically) |
| `WI-0006` | Migration applies cleanly to SQL Server | `dotnet ef database update` → `Applying migration '20261114210157_InitialCreate'` / `Done.`; `__EFMigrationsHistory` contains `20261114210157_InitialCreate` |

### Database schema evidence (queried from `PIQ_SystemOfRecord`)

| Probe | Expected | Observed |
| :--- | :--- | :--- |
| Tables | 26 + history | 27 (`sys.tables`) |
| Foreign keys | 25 | 25 (`sys.foreign_keys`) |
| User unique indexes | 9 | 9 |
| Insert + read back `Opportunities` → `TradeBars` / `FinancialPeriods` | rows stored | `roundtrip_rows=1` |
| Orphan `TradeBars` row with unknown `OpportunityId` | rejected | rejected (FK enforced) |
| Duplicate `(OpportunityId, TradingDate)` bar | rejected | rejected (unique index enforced) |
| Rollback of the probe transaction | database left empty | `after_rollback=0` |
| Decimal precision spot-check | `18,4` money, `18,6` Greeks | `OpportunityMetrics.* = 18,4`; `OptionContracts.Delta/Gamma = 18,6` |

### Scope notes

- No canonical contract was modified (`DEC-006`); the `WI-0002` alignment tests still pass unchanged.
- `Directory.Build.props` lost `InvariantGlobalization` because it broke the EF Core toolchain (`DEC-007`).
- PostgreSQL validation (`WI-0007`, `WI-0008`) is **not** covered: no listener on port 5432 in this
  environment. That is now the blocking dependency for the remainder of `WAVE-1.1`.
- `dotnet-ef` 10.0.11 emits a benign version-skew warning against runtime 10.0.15; migrations generated
  correctly. Upgrading the global tool is a machine-level task left to the developer.
- Full EF round-trip through repositories is deferred to `WAVE-1.3` (`WI-0019`/`WI-0020`); the probes above
  use T-SQL against the EF-generated schema.

---

## WAVE-1.1 · Work Items `WI-0007` – `WI-0008` (validated 2026-11-14)

**Environment.** PostgreSQL 17.11 (`postgres:17-alpine`, container `piq-postgres`, host port 5432, database
`piq_digital_memory`) · Npgsql.EntityFrameworkCore.PostgreSQL 10.0.3 · EF Core 10.0.15

### Build and test gate

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release -warnaserror` | Build succeeded — 0 warnings, 0 errors |
| `dotnet test PIQ.slnx -c Debug` | **83 passed**, 0 failed, 0 skipped (66 unit + 17 integration) |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0007` | DDL creates `tsvector` full-text tables and `JSONB` payload tables | `knowledge_search` (generated `SearchVector`) and `event_metadata` (`Payload jsonb`) created by `init_postgres_tsvector.sql` |
| `WI-0007` | GIN indexes on `tsvector` and `JSONB` columns | `ix_knowledge_search_vector`, `ix_knowledge_search_metadata`, `ix_event_metadata_payload` |
| `WI-0007` | Script executes cleanly | applied twice; second run produced only `already exists, skipping` notices, no error |
| `WI-0007` | GIN indexes accelerate text search | 200 000 rows → `Bitmap Index Scan on ix_knowledge_search_vector`, 400 rows, 3.157 ms index / 4.334 ms total |
| `WI-0007` | GIN indexes accelerate JSON attribute queries | 100 000 rows → `Bitmap Index Scan on ix_event_metadata_payload`, 100 rows, 2.120 ms |
| `WI-0008` | `PostgreSqlDbContext` implemented | `src/PIQ.Infrastructure/Search/PostgreSqlDbContext.cs`; `PostgreSqlModelTests` (4 tests: tables, `jsonb` columns, generated vector never written, `SourceType` as text) |
| `WI-0008` | Search repositories implemented | `PostgreSqlKnowledgeSearchRepository`, `PostgreSqlEventMetadataRepository` behind `IKnowledgeSearchRepository` / `IEventMetadataRepository` in `PIQ.Domain.Interfaces` |
| `WI-0008` | Phrase queries return ranked matches with keyword highlighting | API round trip: `rank > 0`, `Headline` contains `<mark>`; SQL side: `News` rank `1.0000` outranks `Transcript` `0.7792` |
| `WI-0008` | JSONB payload queries isolate matches | `EventMetadata_ContainmentQuery_ReturnsOnlyMatchingPayloads` returns exactly the `{"severity":"high"}` entry |

### Behavioural evidence

| Scenario | Expected | Observed |
| :--- | :--- | :--- |
| `GET /api/search` without application token | 401 | 401 |
| `GET /api/search?q=…` with `Opportunity.Read` after indexing a document | 200, ranked match with `<mark>` snippet | 200, 1 match, `rank > 0`, `<mark>` present |
| `GET /api/search?q=…` with no matching document | 200, empty array plus explanatory `note` | 200 with `note` (absence reported, not invented) |
| Empty query string (`q` missing) | 200, empty array plus guidance `note` | 200 with guidance `note` |
| Ranked ordering | title (weight A) outranks body (weight B) | `1.0000` vs `0.7792` |
| Index left clean after tests | 0 rows | `knowledge=0`, `events=0` |

### Scope notes

- PostgreSQL schema is a versioned SQL script, not EF migrations (`DEC-008`); the local instance runs in a
  dedicated container (`DEC-009`) whose password appears only in `appsettings.Development.json`.
- Ingestion/normalisation is **not** implemented here — `WI-0008` delivers storage and search only; connectors
  arrive in `WAVE-1.2`.
- Tests require the PostgreSQL container; without it they fail with an actionable message rather than a silent
  skip. (Superseded operationally by `WAVE-1.7`: start it with `docker compose up -d`, not `docker start`.)
- GIN plan evidence was produced with synthetic rows inside a rolled-back transaction. No synthetic or seed
  data is persisted, and none ships in the repository.

---

## WAVE-1.1 · Work Item `WI-0009` (validated 2026-11-14)

**Environment.** `Edam.Data.Catalog` (`../Edam/src/Edam.Data.Catalog`, `net10.0`) referenced as project
references to `Edam.Data.Catalog.Contracts` + `Edam.Data.Catalog.FileSystem`; file-system catalog root isolated
per test host.

### Build and test gate

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release -warnaserror` | Build succeeded — 0 warnings, 0 errors |
| `dotnet test PIQ.slnx -c Debug` | **92 passed**, 0 failed, 0 skipped (72 unit + 20 integration) |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0009` | `Edam.Data.Catalog` referenced from `PIQ.Infrastructure` | `<ProjectReference>` to `Edam.Data.Catalog.Contracts` and `Edam.Data.Catalog.FileSystem` (`DEC-010`) |
| `WI-0009` | Catalog store abstractions implemented | `IContentCatalog` + `EdamContentCatalog` over `ICatalogStore` (container, branches, metadata leaves) and `IContentStore` (bytes); `AddPiqContentCatalog` DI |
| `WI-0009` | Binary artifacts store and retrieve correctly | `BinaryArtifact_RoundTripsThroughCatalogContracts`: 4 096-byte PDF-like payload stored, read back byte-identical, size + SHA-256 verified, `ExistsAsync`/`GetInfoAsync`/`DeleteAsync` all correct |
| `WI-0009` | Unstructured text artifacts likewise | `Artifacts_AreScopedPerOpportunityAndCategory` stores UTF-8 transcripts for two opportunities under the same file name and reads each back distinctly |

### Behavioural evidence

| Scenario | Expected | Observed |
| :--- | :--- | :--- |
| Store + read 4 KB binary filing | byte-identical payload | identical; `SizeBytes = 4096` |
| Metadata after store | SHA-256, content type, catalog path | all present; path ends `/Filing/10-K-2026.pdf` |
| Same file name, two opportunities | no collision | each opportunity reads its own bytes |
| Same file name, different category | absent | `ExistsAsync(ResearchReport)` = `false` |
| Re-store the same artifact | payload and metadata replaced | `v2-longer` bytes and updated hash |
| Delete | payload and metadata gone | `ExistsAsync` = `false`, `GetInfoAsync` = `null` |
| `../escape.pdf`, `a/b`, `a\b`, `..` file names | rejected | `ArgumentException` (6 unit cases) |
| Catalog write location | configured `PIQ:Content:Root` | temp test root used; default root absent |

### Defect found and fixed during validation

The catalog initially wrote to the developer's default root because `AddPiqContentCatalog` read
`PIQ:Content:Root` at **registration** time, while the test host composes configuration afterwards. The same
latent defect affected both database connection strings. All three registrations now resolve configuration
when the service is built (`DEC-011`), the polluted default root was removed, and the tests were re-run to
confirm isolation. This is exactly the failure mode `DEC-004` documented for JWT.

### Scope notes

- `Edam.Data.Catalog.DependencyInjection` is deliberately not referenced: it drags `Edam.Data.CatalogModel`
  and 128 warnings, which would fail the zero-warning gate (`DEC-010`).
- Only the file-system provider shipped in this wave; `WAVE-1.7` added the relational target.
- Upload endpoints, OCR/text extraction and `KnowledgeArtifact` cross-linking are `WAVE-1.2`/`WAVE-1.3`.

---

## WAVE-1.7 · Work Items `WI-0046`, `WI-0047` (validated 2026-11-14)

**Environment.** Docker Compose v2.38.1; `postgres:17-alpine` (adopted volume `piq_pgdata`) and
`mcr.microsoft.com/mssql/server:2025-latest` (volume `piq_catalog_mssql`, host port 1434).

### Container group

| Command | Result |
| :--- | :--- |
| `docker compose config` | valid (`.env` present) |
| `docker compose up -d` | `piq-postgres` **healthy**, `piq-catalog-mssql` **healthy**, `piq-catalog-db-init` **Exited (0)** |
| `docker compose logs catalog-db-init` | `created` — `PIQ_Catalog` did not exist and was created |
| `SELECT name FROM sys.databases` | `master, model, msdb, PIQ_Catalog, tempdb` |
| host → `localhost,1434` (`sa`, `-C`) | connected |
| pre-existing PostgreSQL data | `knowledge_search`, `event_metadata` and `piq_search_documents` all survived the container swap |

### Relational catalog target

| Claim | Evidence |
| :--- | :--- |
| Provider referenced and warning-clean | `Edam.Data.Catalog.MsSql` project reference; Release gate **0 warnings / 0 errors** |
| Schema created lazily by the provider | `PIQ_Catalog` now holds `dbo.edam_container`, `dbo.edam_item`, `dbo.edam_item_data`, `dbo.edam_content`, `dbo.edam_content_type`; PIQ ships no catalog migration |
| Binary round-trip on the relational target | `RelationalContentCatalogTests.BinaryArtifact_RoundTripsThroughTheRelationalTarget` — 2 048 random bytes, byte-identical read-back, size + SHA-256 verified |
| Per-opportunity isolation | `RelationalTarget_KeepsPerOpportunityIsolation` — same file name, two opportunities, distinct payloads |
| Actionable failure when the container is down | both tests fail with a `docker compose up -d` message instead of a raw socket error |
| Full suite | **94 passed** (72 unit + 22 integration), 0 failed, 0 skipped |

### Observed characteristics

- The relational target leaves the `PIQ.Content` container row plus one branch per (opportunity, category) in
  `PIQ_Catalog`; artifacts themselves are deleted by the tests. This is disposable dev storage —
  `docker compose down -v` purges it.
- PIQ resolves `Microsoft.Data.SqlClient` 6.1.7 (via EF Core 10) while Edam pins 5.1.6, so NuGet unifies
  upward and SqlClient 6 encrypts by default. The catalog DSN therefore carries
  `TrustServerCertificate=True`; without it the connection fails on the self-signed certificate.

### `WI-0048` — the configured default target is now relational

| Claim | Evidence |
| :--- | :--- |
| Development resolves the relational target | `PIQ:Content:Target=mssql` in `appsettings.Development.json`; `ConnectionStrings:PiqCatalog` present in both appsettings files |
| `WI-0009` criteria pass on that target | `ContentCatalogTests` (3) resolve `IContentCatalog` from the application container and pass unchanged |
| The flip is real, not incidental | branch count in `PIQ_Catalog.dbo.edam_item` grew **16 → 20** during a run of only those three tests |
| The file-system default was not used | `%LOCALAPPDATA%\PIQ\catalog` was never created during the run |
| Offline arm still covered | `EdamContentCatalogTests.FileSystemTarget_StoresReadsAndDeletesArtifacts` round-trips on the file-system provider with no database |
| Actionable failure | `SqlException` → `Assert.Fail("… docker compose up -d …")` in both catalog test classes |
| Full suite | **95 passed** (73 unit + 22 integration), 0 failed, 0 skipped; Release gate 0 warnings / 0 errors |

---

## WAVE-1.8 · Work Items `WI-0049`…`WI-0053` (validated 2026-11-14)

Five refinements accepted from the `WAVE-1.7` review. No existing behaviour changed; each item adds proof or a
capability that was missing.

| WI | Claim | Evidence |
| :--- | :--- | :--- |
| `WI-0049` | Artifacts hash in one streaming pass | `StoreAsync_HashesAForwardOnlyStreamInOnePass` — 1 MB through a non-seekable `ForwardOnlyStream`; size and SHA-256 match `SHA256.HashData` |
| `WI-0050` | Bytes-before-metadata ordering holds | `StoreAsync_WhenTheContentWriteFails_LeavesNoMetadata` — throwing `IContentStore`; failure propagates, `GetInfoAsync`/`ExistsAsync` both null/false |
| `WI-0051` | The suite has a Docker-free path | `[Trait("Category", "Integration")]` on 4 integration classes; `dotnet test --filter "Category!=Integration"` → **76 passed** |
| `WI-0052` | Opportunity purge works and tells the truth | `PurgeAsync` deletes payloads + leaves on both targets; branch removal was initially MS-SQL only — corrected in `WI-0054` |

---

## WAVE-1.9 · `WI-0054`, `WI-0055` — pins closed (validated 2026-11-14)

| Claim | Evidence |
| :--- | :--- |
| `PIN-001` was a PIQ defect, not a provider gap | `ICatalogItem.DeleteItem`, `ICatalogItemData.DeleteData/DeleteItemData` exist on the contract; `FileSystemCatalogStore` implements all three (`lines 241/282/289`). The adapter's `MsSqlCatalogStore`-only probe was the bug |
| Purge is symmetric | `PurgeAsync_RemovesTheWholeOpportunitySubtree` → 2 payloads / 2 leaves / **0 retained**, `IsComplete`; relational equivalent already complete |
| File-system provider streams | `FileSystemContentStore.WriteAsync` copies into a `FileStream`; `OpenReadAsync` returns a `FileStream` (`FileShare.ReadWrite \| FileShare.Delete`) |
| MS-SQL provider streams on write | `@body` is `SqlParameter(VarBinary, -1)` fed the caller's stream |
| Large artifacts survive the round-trip | `LargeArtifact_StreamsIntoAndOutOfTheRelationalTarget` — **8 MB** stored in `PIQ_Catalog`, read back byte-identical, size + SHA-256 verified |
| Delete-while-reading still works | streaming reads originally broke `DeleteAsync` on Windows (`IOException: being used by another process`); `FileShare.Delete` restored the previous semantics, then re-tested |
| Edam still builds clean | `Edam.Data.Catalog.FileSystem` and `Edam.Data.Catalog.MsSql` → 0 warnings / 0 errors |
| PIQ suite | **100 passed** (76 unit + 24 integration), 0 skipped; Release gate 0 warnings / 0 errors |

**Not claimed at the time.** `Edam.Data.Catalog.Tests` built but its test host aborted with `Win32Exception (5)`
before executing anything — closed in `WAVE-1.10`.

**Residual at the time.** MS-SQL reads still materialised a `byte[]` via `ExecuteScalarAsync` — closed in
`WAVE-1.10`.
| `WI-0053` | Containerization position recorded | `PIQ-04-Container-Environment.md` §7 — rationale, cost, trigger conditions, switch procedure; no DSN changes |

**Full suite.** **99 passed** (76 unit + 23 integration), 0 failed, 0 skipped · Release gate 0 warnings / 0 errors.

**Deviations reported rather than hidden.**

- `PurgeAsync` is symmetric on both targets: the Edam contract carries `DeleteItem`, `DeleteData` and
  `DeleteItemData`, and the file-system store implements all three. The adapter deletes payloads, then leaves, then
  branches — `PurgeAsync_RemovesTheWholeOpportunitySubtree` asserts **0** retained and `IsComplete`. (An earlier
  version of this note claimed the contract had no deletion API; that was wrong — the defect was the adapter's
  `MsSqlCatalogStore`-only probe, fixed in `WAVE-1.9`.)
- The memory ceiling is bounded by the providers: `HashingReadStream` removed PIQ's copy on write, and
  `WAVE-1.10` removed the providers' buffering in both directions, so no whole-payload buffer remains.
- `WI-0053` is documentation only — `PIQ_SystemOfRecord` stays on the host on purpose.

---

## WAVE-1.10 · `WI-0056`, `WI-0057`, `WI-0058` (validated 2026-11-14)

| Claim | Evidence |
| :--- | :--- |
| MS-SQL reads are streamed | `OpenReadAsync` uses `CommandBehavior.SequentialAccess` and returns `MsSqlContentStream`; PIQ `ReadStream_IsForwardOnlyOverTheRelationalTarget` asserts `CanSeek == false` on a 1 MB artifact and reads it byte-identically |
| The connection is released by disposal | the same test opens a second stream after disposing the first — succeeds, so no handle is pinned |
| Large artifacts still round-trip | `LargeArtifact_StreamsIntoAndOutOfTheRelationalTarget` — 8 MB through `PIQ_Catalog`, byte-identical |
| Edam catalog suite is green | `dotnet run --project src/Edam.Data.Catalog/Edam.Data.Catalog.Tests` → **12 total, 12 passed, 0 failed** (MTP runner, `MSTest` 4.0.2) |
| Scratch dirs survive a locked temp path | `TestPaths.NewDir` falls back to `AppContext.BaseDirectory`; nine fixtures previously died in `Directory.CreateDirectory(Path.GetTempPath() …)` |
| Streaming reads broke two `MemoryStream` casts | `CatalogScenario` and `FileSystemCatalogStoreTests` now copy the opened stream (`ReadAll`/`CopyTo`) instead of casting |
| `ParseTarget("unknown")` returned `Unknown` | `Enum.TryParse` matched the enum member before the alias switch ran; guarded with `parsed != ContainerType.Unknown` → documented `PostgreSql` default restored |
| Root cause of the old crash | VSTest testhost → `ProcessHelper.SetExitCallback(parentProcessId)` → `Process.EnableRaisingEvents` → `OpenProcess` on the parent, refused here; SDK version irrelevant (17.12 / 17.14 / 18.8 all fail) |
| PIQ suite | **101 passed** (76 unit + 25 integration), 0 skipped; Release gate 0 warnings / 0 errors |

**Correction recorded.** The first pass of this wave reported 10 failures in the Edam suite and attributed 9 of them
to a sandbox temp-ACL restriction. That was wrong: a probe project creating directories under both `%TEMP%` and its
output folder, run through `dotnet test` *and* the in-process runner, succeeded. The failures were real
test-infrastructure and provider-consumer defects, and all three were fixed (`WI-0058`).

---

## WAVE-1.12 · `WI-0061`, `WI-0062` (validated 2026-11-14)

| Claim | Evidence |
| :--- | :--- |
| No credential is compiled in | `DefaultSecurityOptions.ApplicationToken` → `string.Empty`; `DefaultSecurityUser.Defaults` deleted; `ResolveUsers()` returns configured users only. New test `ApplicationToken_HasNoCompiledDefault` asserts both. |
| A missing secret stops startup | `ValidateOnStart` on `DefaultSecurityOptions`; `MissingApplicationToken_FailsValidation` asserts the message names `ApplicationToken` and `PIQ_LOCAL_DEV_APPLICATION_TOKEN`; `DevelopmentTokenIssuanceWithoutUsers_FailsValidation` asserts the `Users` message. |
| Configuration is the only identity source | `ConfiguredTokenAndUsers_Resolve` binds token + user + capabilities; `AuthenticateAsync_WhenNoUsersAreConfigured_RejectsTheOldBuiltInCredentials` proves the retired built-in `analyst` credentials no longer authenticate without configuration. |
| The developer loop still works | live smoke: `POST /api/security/development-token` for `analyst` → token; `/api/security/me` → `Development Analyst`, 3 capabilities; `/api/opportunities` → **200**. Identities came from `.env` placeholders only. |
| The integration suite owns its identities | `PiqWebApplicationFactory` supplies both users in memory, so CI needs no `.env` users; `AnalystDisplayName`/`PortfolioManagerDisplayName` constants keep the assertions honest. |
| The Entra branch is exercised without a tenant | `MockEntraWebApplicationFactory` enables `PIQ.EntraId` with a local symmetric key and no `Authority` (no OIDC discovery); `EntraIdPipelineTests` — capability → **200**, missing capability → **403**, tampered signature → **401**, `/api/security/me` returns the mocked principal with its capabilities. |
| Issuer routing still separates providers | the mocked issuer (`login.microsoftonline.com/piq-mock-tenant/v2.0`) differs from `PIQ.LocalDevelopment`, so the policy scheme selects `PIQ.EntraId`; the local-issuer tests in `SecurityPipelineTests` still pass unchanged. |
| PIQ suite | **119 passed** (90 unit + 29 integration), 0 failed / 0 skipped; Release gate **0 warnings / 0 errors**. |
| Edam suite (external, user-run) | user synced the upstream Edam repository and ran every Edam test project, catalog included: green. Locally re-confirmed here after the sync: `dotnet run --project src/Edam.Data.Catalog/Edam.Data.Catalog.Tests` → **12 total, 12 passed, 0 failed**, and the eight `DEC-014` edits survived the sync (now committed upstream as `3be4b3c`). |
---

## WAVE-1.13 · `WI-0063` (validated 2026-11-14)

| Claim | Evidence |
| :--- | :--- |
| The repository is runnable from its root | `README.md` states prerequisites with versions (.NET 10.0.404, Compose v2, `dotnet-ef` 10.0.11, Edam sibling clone), the `.env` step, the compose group, the `-warnaserror` gate, the suite, and the API start command. |
| Every documented command was executed here | `dotnet build PIQ.slnx -c Release -warnaserror` → 0/0; `dotnet test` → 119 passed; `dotnet test --filter "Category!=Integration"` → 90 passed; `docker compose ps` → both services healthy, `piq-catalog-db-init` exited 0. |
| No tracked file carries a real credential | tracked-file scan for the retired development passwords, `Piq-Dev-Catalog`, `sa_password=` → no hits. Test fixtures now use `piq-test-*-password`. |
| The `.env` contract is complete | every `${NAME}` in tracked JSON appears in `.env.example` (7 of 7) and in the local `.env`; no extra keys in either direction. |
| The solution references every project on disk | `dotnet sln PIQ.slnx list` and `Get-ChildItem src,tests -Recurse -Filter *.csproj` return the same 8 projects. |
| Documentation drift corrected | `current-handoff.md` §2 count (66 + 17 → 90 + 29) and §1 closure list; `PIQ-02-Content-Catalog.md` unit count; one broken `PIQ-02-Search-Metadata-Engine.md` link (`../src/…sql` → `../../src/…sql`); retired passwords removed from `Wave-1-11.md` and `validation-index.md` prose. Historical wave records were left as written — they are dated evidence, not live claims. |
| `AGENTS.md` promised templates that did not exist | `docs/framework/templates.md` written (7 shapes, derived from records in use); `AGENTS.md` §10 tree replaced with the real tree plus `[*]` markers, and states that the backlog wave table is the roadmap (`WI-0064`). |---

## WAVE-1.14 · `WI-0065`, `WI-0066` (validated 2026-11-14)

| Claim | Evidence |
| :--- | :--- |
| `dotnet test` reaches the MTP runner instead of refusing | `../Edam/global.json` (`{"test": {"runner": "Microsoft.Testing.Platform"}}`); the "opt in to the new dotnet test experience" error is gone and the CLI launches the test application. |
| The residual failure is the sandbox, not the project | the CLI passes `--server dotnettestcli --dotnet-test-pipe testingplatform.pipe.<guid>`; `NamedPipeClientStream.TryConnect` fails with `UnauthorizedAccessException` in that process. Reproduced by launching `Edam.Data.Catalog.Tests.exe --server dotnettestcli --dotnet-test-pipe <own-pipe>` — dies in `TryConnect`. The same exe run standalone: **12/12 passed**. |
| The legacy bridge is not a fallback | setting `TestingPlatformDotnetTestSupport=true` and dropping the opt-in makes the SDK refuse with "Testing with VSTest target is no longer supported… on .NET 10 SDK and later" — verified, then reverted. |
| Both entry points run one suite | `dotnet run --project src/Edam.Data.Catalog/Edam.Data.Catalog.Tests` → **12 total, 12 passed**; the standalone exe → same 12. `dotnet test` on an unrestricted shell takes the same path. |
| PIQ 07 has an architecture document | `docs/architecture/PIQ-07-Data-Gathering-Framework.md`, derived from the 27-paragraph + 1-table source: collection modes, `ProviderProfile` capabilities (with the source's Alpaca indicative-vs-OPRA caveat), the four supplemental categories as data categories, normalizer contract, sinks, quality controls, security/scheduling. |
| The prediction recommendation is not silently adopted | §8 records the Level-3 conflict (PIQ 07 §6 vs `AGENTS.md` §1/§4 and `project-specifications.md`) and tracks it as `WI-0068` (`PROPOSED`); no code emits a directional forecast. |
| Deferred documents have triggers | `DEC-018` + `WI-0067`: PIQ 01 before `WAVE-1.3`, PIQ 03 before `WAVE-1.5`, PIQ 08 before `WAVE-1.6`. |
| PIQ suite unaffected | gate 0 warnings / 0 errors; **119 passed** (90 unit + 29 integration). |
---

## WAVE-1.15 · `WI-0069` (validated 2026-11-14)

| Claim | Evidence |
| :--- | :--- |
| `WAVE-1.2` is startable from documents alone | `docs/handoff/Wave-1-2-Kickoff.md` — load order, scope table with statuses, inventory of what already exists, seven design constraints, secrets pattern, four up-front decisions, verified commands, nine known traps, DoD checklist, first three moves. |
| The inventory matches the code | every entity named in §3 was verified present in `src/PIQ.Domain/Models` (`OpportunityItem`, `TradeBar`, `MarketStatistics`, `FinancialPeriod`, `SegmentPerformance`, `NewsItem`, `OptionContract`, `IndustryProfile.IndustryEvents`); the five connector contracts and `CanonicalDataNormalizer` were verified absent, which is what `WI-0010`/`WI-0011` exist to add. |
| The two stale criteria were corrected, not carried | `WI-0017` now requires `Administration.Manage` with 401/403/200 criteria satisfiable by the mocked and local issuers (was: "Entra ID admin authorization", impossible under `DEC-017`); `WI-0010` promoted to `READY` with its design input and existing entities named. |
| No scope change | `WAVE-1.2` still holds nine items `WI-0010`…`WI-0018`; only the entry status and one acceptance-criteria set changed. |
| Suite unaffected | gate 0 warnings / 0 errors; **119 passed** (90 unit + 29 integration). |
---

## WAVE-1.16 · `WI-0070` (validated 2026-11-14)

| Claim | Evidence |
| :--- | :--- |
| The boundary is stated as conditions, not a slogan | `AGENTS.md` §7 *Session Seam Contract*: six close conditions (numbers-not-adjectives evidence, `PROPOSED` for out-of-scope findings, handoff fields, validation evidence, kickoff brief, script exits 0) and one open condition (seed = kickoff brief, start at the `READY` entry item). `AGENTS.md` §9 DoD now requires the check. |
| Both mandated artifacts have templates | `docs/framework/templates.md` §8 (ten-section kickoff brief, with the rule that it states facts and carries no work the backlog lacks) and §9 (seam close checklist, with what the script cannot judge). |
| The check is executable and part of the gate | `tools/Verify-SessionSeam.ps1` — 7 checks; `README.md` step 6; exits non-zero with a per-check diff list. |
| It finds real defects rather than passing vacuously | first run: 5 problems over 3 checks. (1) `handoff-history.md` rows out of order — `1.15, 1.14, 1.13` inserted above 1.13's anchor, so the resume pointer disagreed with the newest row; (2) `WAVE-1.8`/`1.9`/`1.10` sections used `## …` headings the index parser could not see; (3) the status check matched `WI-0055` inside a table cell. Fixed in this wave; re-run 7/7 passed. |
| The fixes are durable, not cosmetic | history rows re-sorted ascending by session and the "next session" note now names the kickoff seed; three wave headings normalised to `### Wave X.Y: … (`WAVE-X.Y`)`; the script tolerates either heading shape and ignores id-shaped status cells, so the check does not become brittle and get deleted. |
| Governance is not duplicated | the contract lives once in `AGENTS.md` §7; `templates.md` holds shapes; `validation` holds evidence; `backlog` holds work. No fact is restated in two places. |
| Suite unaffected | gate 0 warnings / 0 errors; **119 passed** (90 unit + 29 integration). |

---

## WAVE-1.2 · `WI-0010` … `WI-0018` (validated 2026-11-15)

| Claim | Evidence |
| :--- | :--- |
| Application services depend on connector contracts only, and vendors are named in one folder | `src/PIQ.Domain/Interfaces/ConnectorProviderInterfaces.cs` (5 contracts + capability router); the four vendor payload shapes appear only under `src/PIQ.Infrastructure/Connectors/Normalization`; `ProviderRegistryTests` (6) resolve by category + capability and answer `null` for an undeclared capability. |
| Capability profiles express mode, freshness and quota, not just a dataset list | `src/PIQ.Domain/Connectors/ProviderVocabulary.cs` — 6 categories, 4 modes, 6 freshness grades, 8 `[Flags]` capabilities, `ProviderQuota.Unlimited`/`IsRateLimited`/`AllowsRows`; each connector publishes a concrete profile (`yahoo`, `finnhub`, `sec-edgar`, `fred`, `news-rss`). |
| Raw payloads from any connector normalise into canonical entities | `CanonicalDataNormalizer` + five `IProviderPayloadReader` implementations; `CanonicalFingerprintTests` (6); integration `ConnectorIngestionTests` (4). |
| Ingestion writes all three sinks, and re-delivery is harmless | `ConnectorIngestionTests.Ingest_WritesCanonicalRowsCatalogArtifactAndSearchDocuments` (2 bars inserted, 2 facts, catalogue artifact present, 2 `TradeBars` in SQL) and `ReDeliveringTheSamePayload_WritesNothingNew` (0 inserted / 0 updated / 0 facts, same opportunity id, still 2 fact rows). |
| A correction is a new fact, not a lost one | `ConnectorIngestionTests.ACorrectedValue_UpdatesTheCanonicalRowAndRecordsANewFact` — 1 row updated, 1 fact recorded, stored close `191.5` on 2025-11-14, two `ConnectorIngestionRecords` for that natural key. |
| Searchable text reaches PostgreSQL with its provenance | `ConnectorIngestionTests.NewsPayload_IsIndexedInThePostgreSqlProjection` — `SearchDocumentsIndexed = 1`, and `IKnowledgeSearchRepository.SearchAsync` returns one document of type `News` scoped to the opportunity with the matched term highlighted. |
| Yahoo delivers bars, quotes and identity | `YahooConnectorTests` (6). |
| Finnhub cannot be throttled into a 429 | `FinnhubConnectorTests` (5) + `ConnectorTransportTests` (6): once the 60 req/min window is spent no HTTP call is made; the `X-Finnhub-Token` header is injected; news is trimmed to `MaxItems`. |
| SEC EDGAR yields statements and segments | `SecEdgarConnectorTests` (4): CIK resolution, `FinancialPeriod` mapping (derived COGS = 210 352 000 000), `SegmentPerformance` mapping, deliberate skip of `_cal`/`_def`/`_lab`/`_pre`/`_htm.xml`, explicit refusal without a contact user agent. |
| FRED and RSS map into canonical observations and news | `FredAndRssConnectorTests` (7): series → observations/industry events with `api_key` redacted, RSS 2.0 and Atom both parsed, a DOCTYPE payload rejected under `DtdProcessing.Prohibit`. |
| Unconfigured providers narrow the platform instead of stopping it | Missing provider keys resolve to empty through `EnvironmentPlaceholders.ApplyOptionalTo` (`EnvironmentPlaceholdersTests` 8, two of them new); `ConnectorProviderRegistry` hides them from `Resolve` and reports them in `Availability`; `Program.cs` logs each availability and warns when none is configured. |
| Hangfire runs on the system of record and its dashboard is capability-guarded | `SchedulingDashboardTests` (5): `/hangfire` → 401 with no application token, 401 with the token and no bearer, 403 for `analyst`, 200 for a principal holding `Administration.Manage`; storage tables installed into `PIQ_SystemOfRecord` (`Hangfire.SqlServer` 1.8.25). |
| Recurring jobs are registered on a real schedule | `SchedulingDashboardTests.RecurringJobs_AreRegisteredInStorage` reads `piq-market-data-hourly`, `piq-news-hourly`, `piq-eod-indexing-daily`, `piq-connector-audit-weekly`, `piq-memory-maintenance-monthly` back from storage; `RecurringJobTests` (5) pin the ids and prove fan-out, per-symbol failure isolation and the no-provider gap. |
| Schema change is applied, not merely generated | migration `20261115161751_Wave12ConnectorIngestion` applied to `PIQ_SystemOfRecord`; `FK_ConnectorIngestionRuns_Opportunities_OpportunityId` (`ON DELETE SET NULL`) and `FK_ConnectorIngestionRecords_ConnectorIngestionRuns_RunId` (cascade) present in `sys.foreign_keys`; unique index on `Fingerprint`. |
| The gate is clean and both suites pass | `dotnet build PIQ.slnx -c Release -warnaserror` → **0 warnings, 0 errors**; unit **137 passed / 0 failed / 0 skipped**; integration **38 passed / 0 failed / 0 skipped**. |

**Environment deviation recorded.** `dotnet test` could not start the VSTest host in this session:
`System.ComponentModel.Win32Exception (5): Access is denied` from
`Microsoft.VisualStudio.TestPlatform.TestHost.DefaultEngineInvoker.SetParentProcessExitCallback`, reproduced
with `--no-build`, a solution-level run, `-nodeReuse:false`, a direct `vstest.console.dll` invocation and a
background job. A cross-process parent-exit watch on an ordinary child process succeeds, so the denial is
specific to the VSTest host, not to this machine's process model. The numbers above are therefore produced by an
in-process reflection runner: the same xunit test code, executed by reflection, with `[Fact]`, `[Theory]`,
`IClassFixture<T>` and `Skip` honoured. The runner is not in the repository — `WI-0073` exists to make it one.
Two details were needed and are worth keeping: the suite must run from its **published** output folder (the
ASP.NET test host resolves `MvcTestingAppManifest.json` and `PIQ.WebAPI.deps.json` relative to its base
directory), and `runtimes\win-x64\native\Microsoft.Data.SqlClient.SNI.dll` must sit next to the executable
because a framework-dependent runner does not probe the test suite's `runtimes/` tree.

**Correction recorded.** This file previously reported `WAVE-1.15`'s suite as **119 passed (90 unit + 29
integration)**. Those figures were accurate for that wave; the totals now read 137 + 38 = 175 because
`WAVE-1.2` added 47 unit tests and 9 integration tests (130 → 137 includes `RecurringJobTests` and two
placeholder tests; 29 → 38 includes `ConnectorIngestionTests` and `SchedulingDashboardTests`).

**Residual recorded, not fixed.** Four discoveries are `PROPOSED` in `docs/backlog/backlog-index.md`
(`WI-0071` current price absent from `MarketStatistics`, `WI-0072` cross-store ingestion consistency,
`WI-0073` VSTest-free suite runner, `WI-0074` provider-payload artifact category); the recurring job bodies are
proven at orchestration level and their registration in storage, but no test observes Hangfire firing one.

**Correction recorded (seam check).** `tools/Verify-SessionSeam.ps1` check 3 compared session rows as
`[version]` triples, so a truthful history could not be recorded: the backlog has inserted waves ahead of earlier
ones more than once (revision 2.1 put `WAVE-1.7` ahead of `WAVE-1.2`), which makes the delivery order `1.1`, `1.7`
… `1.16`, `1.2`. The first closure attempt therefore failed with "out of order: Stage-1-Wave-1.2 follows
Stage-1-Wave-1.16" while the history was correct. The check now enforces what the seam actually requires — rows
are append-only, dates never go backwards, a session appears once, and the newest row is the session the handoff
claims to be — instead of an ordering the project's own scheduling has already invalidated. `WAVE-1.16`'s claim of
"7 checks" still holds; check 3 changed its rule, not its intent, and re-running the script after the fix reports
7/7 passed, exit 0.
## WAVE-1.3 · `WI-0019` … `WI-0023` (validated 2026-11-15)

| Claim | Evidence |
| :--- | :--- |
| The canonical repository answers filtered, paged queries and reports the total the filter matched | `OpportunityRepository` (untracked reads over `SqlServerDbContext`) + `OpportunityQueryService`; `OpportunityDataServicesTests.ListAsync_ReturnsTheIngestedOpportunity_AndCountsWhatTheFilterMatched` — one item by symbol, `TotalCount = 1`, and a non-matching filter returns zero items and zero total. |
| A detail view assembles the aggregate without leaking an entity | `OpportunityReadModels` (`OpportunitySummaryModel`, `CompanyBriefModel`, `IndustryBriefModel`, `FinancialPeriodModel`, `OpportunityDetailModel`) projected by the service; `OpportunityDataServicesTests.GetAsync_ReturnsTheCanonicalDetail` asserts the projection and `null` for an unknown id and symbol. |
| Read models live in the application layer and repositories in infrastructure | `src/PIQ.Application` holds the five services and the read models, `src/PIQ.Infrastructure/Persistence/Repositories` holds the three repositories, and `AddPiqApplication` registers them scoped (`DEC-025`). |
| Financial history links to the opportunity across all three tables | `FinancialPerformanceRepository` reads `FinancialPeriods` and `SegmentPerformances` through their shadow foreign key; `OpportunityDataServicesTests.FinancialHistory_ReportsSegmentsAndYearOverYearGrowth` reads back two periods oldest-first and one segment. |
| Year-over-year growth is computed, not assumed | `FinancialGrowthCalculator` (same fiscal quarter a year earlier, ±45 days; `null` against a non-positive base, `DEC-028`); `FinancialGrowthCalculatorTests` (6) cover the calendar quarter, a 53-week calendar, the undefined base, a short history and ordering; the integration test observes 30 % revenue, +5 margin points, 25 % EPS and 30 % FCF against seeded rows. |
| A submitted thesis is the ingestion-created row, not a second one | `ThesisService.SubmitAsync` adopts the existing thesis; `ThesisFrameworkTests.SubmittingAThesis_AdoptsTheIngestionRowAndStoresItsEvidence` asserts the same `ThesisId`, exactly one row per opportunity, two assumptions and one risk and catalyst stored. |
| A submission that breaks an invariant writes nothing | `ThesisInvariants` + `ThesisDraft.Validate()`; `ThesisInvariantsTests` (9) cover each refusal and `ThesisFrameworkTests.AnInvalidSubmission_IsRefusedAndWritesNothing` confirms the stored thesis is untouched after a `ThesisValidationException`. |
| Assumption identity survives an edit | Reconciliation by identity (`DEC-031`); `ThesisFrameworkTests.ResubmittingAThesis_ReconcilesItsAssumptionsByIdentity` — a resent id keeps its row and takes the new evidence, a removed id disappears, a new assumption receives a model-generated id. |
| The lifecycle sequence is enforced and audited | `ThesisLifecycleTransitions` + `ThesisLifecycleService`; `ThesisLifecycleTransitionsTests` (8) pin the legal edges, the terminal state, self-transition and the exception message; `ThesisFrameworkTests.TransitioningAThesis_RecordsWhoWhenFromToAndWhy` reads two audit rows (who, when, from, to, why) and the stored state back out of SQL Server. |
| An illegal or unexplained move is refused, and nothing is written | `ThesisFrameworkTests.AnIllegalMove_IsRefusedAndWritesNothing` (`Created → Monitored` throws, state stays `Created`, no audit row) and `ThesisEndpoints_MapDomainRefusalsToHttpStatusCodes` (`409` for the skip, `400` for a blank reason, `404` for an unknown thesis, `200` for a legal move). |
| A thesis cannot be validated without evidence | `ThesisInvariants.ValidateForValidation` re-checked by the service on the way into `Validated`; `ThesisFrameworkTests.AThesisWithoutAssumptions_CannotBeValidated` observes `ThesisValidationException` and an unchanged state. |
| Contradictory evidence degrades the score and flags human review | `ThesisHealthCalculator` + `ThesisHealthService`; `ThesisHealthCalculatorTests` (7) cover weighting, degradation, the 50-point threshold, clamping and fingerprint stability; `ThesisFrameworkTests.Contradiction_DegradesTheHealthScore_AndRaisesTheReviewFlag` records a contradiction and observes 90 → 45, `RequiresHumanReview`, a raised flag, two assessment rows and an unchanged lifecycle state. |
| Health assessments are history, not a mutable column | `ThesisHealthAssessments` is append-only with counts, rationale and a SHA-256 evidence fingerprint (`DEC-026`); the integration test reads both assessments back newest-first and asserts the fingerprints differ. |
| The schema change is applied, not merely generated | Migrations `20261115164557_WAVE13_ThesisFrameworkAndRepository` and, after the refinement, `20261115171157_WAVE13R_ThesisContentRevisions` applied to `PIQ_SystemOfRecord`: `InvestmentTheses.LifecycleState` (+ index), `RequiresHumanReview`, `LastHealthAssessmentAt`, the two audit tables with their foreign keys and indexes, and `ThesisContentRevisions` with its cascade and both indexes — `sys.tables` now reports **43** tables and `__EFMigrationsHistory` **4** rows. |
| The model tests still guard the mapping | `SqlServerModelTests.ExpectedTables` extended with `ThesisLifecycleTransitions` and `ThesisHealthAssessments`; the PK/FK, decimal-precision, string-length and surrogate-key checks all still pass. |
| The gate is clean and both suites pass | `dotnet build PIQ.slnx -c Release -warnaserror` → **0 warnings, 0 errors**; unit **181 passed / 0 failed / 0 skipped**; integration **57 passed / 0 failed / 0 skipped** (closure numbers were 170 / 51; the refinement added 11 unit and 6 integration cases). |

**Environment deviation repeated.** `dotnet test` still cannot start the VSTest host in this session
(`Win32Exception (5)` at `DefaultEngineInvoker.SetParentProcessExitCallback`, `WI-0073`). The numbers above come from
the same in-process reflection runner used at the `WAVE-1.2` close, run against each suite's published output folder
with the compose group up (`piq-postgres`, `piq-catalog-mssql`) and `.env` loaded into the process environment. The
test code is ordinary xUnit; only the host differs.

**Trap recorded (new, `DEC-031`).** EF's `<type>Id` convention makes `Assumption.AssumptionId` the key of the owned
assumption collection. Adding an owned row through the navigation with an already-set key makes EF treat it as an
existing row: it issues an `UPDATE`, affects no rows and the save fails with `DbUpdateConcurrencyException`. The first
thesis submission in this wave failed exactly that way. Submissions now reconcile assumptions by identity and let the
model mint ids for new ones, and `ResubmittingAThesis_ReconcilesItsAssumptionsByIdentity` pins it.

**Scope note.** `WI-0019`'s acceptance text says "full CRUD". Create, read and update are delivered; delete is not,
because ingestion is the single write path and a second delete path would break provenance (`DEC-029`, `DEC-030`).
That reading is stated in the backlog evidence rather than left implicit.

### Refinement · `WI-0075` … `WI-0078` (validated 2026-11-15)

The closure recorded four gaps instead of closing them. A refinement session (`Session: Stage-1-Wave-1.3-Refinement`)
delivered all four; a closed wave is never re-opened (`AGENTS.md` §7).

| Claim | Evidence |
| :--- | :--- |
| A thesis whose evidence did not move is not re-assessed | `ThesisHealthService.RecalculateAsync` compares the computed evidence fingerprint with the one on the latest assessment and returns `Unchanged` without writing (`DEC-033`); `ThesisRefinementTests.RecalculatingAThesis_WithoutNewEvidence_WritesNoAssessment` observes one row after the first run, still one after the second, and exactly two after contradicting evidence — plus `NotFound` for an unknown id. `ThesisHealthRecalculationJobTests` (4) cover the counts, the deduplication of the id list, a per-thesis failure and an empty run. |
| The recalculation is scheduled and observable | `PiqRecurringJobIds.ThesisHealthWeekly = "piq-thesis-health-weekly"`, registered by `SchedulingServiceCollectionExtensions` with `Cron.Weekly(Sunday, 04:00)`; `RecurringJobTests` pins the identifier and `SchedulingDashboardTests` finds it in Hangfire storage. |
| Theses needing a decision are listed, worst first, in one query | `IThesisRepository.ListRequiringReviewAsync` + `ThesisReviewService` + `GET /api/thesis/review?take=` under `Thesis.Read` (`DEC-034`); `ThesisRefinementTests.TheReviewQueue_ListsTheFlaggedThesis_WithItsContradiction` proves a healthy thesis is absent, then reads the flagged entry back over HTTP with `RequiresHumanReview`, `ContradictedCount = 2`, score `0` and the ticker. Selecting on the recorded flag (not a re-derived score) is what keeps an unassessed thesis out of the queue. |
| SEC company facts reach SQL Server through the single write path | `CanonicalSeed.IngestCompanyFactsAsync` → `ICanonicalIngestionService`; `SecFinancialIngestionTests.CompanyFacts_ArriveThroughIngestion_AndAreReadBackWithDerivedFacts` asserts two inserted periods and the derived gross profit (50 %), COGS (`revenue − gross profit`), margin and free cash flow (`operating cash flow − capex`); `CompanyFacts_FeedTheYearOverYearComparison` observes 30 % revenue, +5 margin points and 25 % EPS through `IFinancialPerformanceService`; `ReIngestingTheSameCompanyFacts_WritesNothingNew` proves the replay records zero facts and leaves two periods. |
| A content edit records who changed which section | `ThesisContentRevisions` (SHA-256 per section, canonical ordering, `created`/`unchanged`/section list) + `ThesisContentRevisions` table (`DEC-032`); `ThesisContentRevisionsTests` (7) pin the first revision, an unchanged body, single- and multi-section summaries, reordering, evidence movement and the counts; `ThesisRefinementTests.SubmittingAThesis_RecordsWhoChangedWhat_AndAnIdenticalSubmissionRecordsNothing` reads the `created` row with `AssumptionCount = 2`, `RiskCount = 1`, `CatalystCount = 1` and its author, proves an identical resubmission adds no row, and observes `statement` after the statement is edited. |
| The mapping tests still guard the new table | `SqlServerModelTests.ExpectedTables` extended with `ThesisContentRevisions`; the PK/FK, decimal-precision, string-length and surrogate-key checks all still pass. |
| The gate is clean after the refinement | `dotnet build PIQ.slnx -c Release -warnaserror` → **0 warnings, 0 errors**; unit **181 passed / 0 failed / 0 skipped**; integration **57 passed / 0 failed / 0 skipped**. |

**Seam tooling corrected.** `tools/Verify-SessionSeam.ps1` matched a history row only when the backticked session id was
exactly `Stage-<X>-Wave-<a>.<b>`, so a `-Refinement` row — the name `AGENTS.md` §7 prescribes — was invisible to the
check and the handoff could not name it. The pattern now accepts the optional suffix, and the check still proves what
it proved before: rows append, dates never go backwards, a session appears once, and the newest row is the session the
handoff claims. Verified: **7 checks passed**, exit 0, with the refinement row as the newest.

**What the refinement deliberately did not do.** `WI-0019`'s "full CRUD" still delivers create/read/update only: no
delete endpoint was added, because a destructive capability needs explicit human sign-off (`AGENTS.md` §4) and
ingestion is the single write path (`DEC-029`, `DEC-030`). That is a governed hold, not an open gap.

---

---

## WAVE-1.4 · `WI-0024` … `WI-0029` (validated 2026-11-16)

Session `Session: Stage-1-Wave-1.4`. Six items turned the canonical repository into an intelligence platform: seven
MOIF dimensions became arithmetic, the arithmetic became one composite with four companion scores persisted beside
the evidence it used, expectations became scenarios with a measured variance, a return became a decomposition, and an
event became a recalibration with a notification. Gate at close: `dotnet build PIQ.slnx -c Release` **0 warnings,
0 errors**; unit suite **255 passed / 0 failed / 0 skipped**; integration suite **82 passed / 0 failed / 0 skipped**;
`pwsh -File tools/Verify-SessionSeam.ps1` **7 checks passed, exit 0**; schema at **47 tables / 7 migrations** across
both stores.

| Claim | Evidence |
| :--- | :--- |
| Each MOIF dimension is scored by a pure function that either answers with its evidence or declines with a reason | `MoifDimensionScorers`, `MoifScoringEngine`, `MoifScorecard` (`DEC-035`). `MoifDimensionScorersTests` (14) pin every available path with a hand-computed value — Market Structure 56 on a market-only context, Security Strength 79.58, Technical Confirmation 86.59 on 25 rising bars, Contract Quality 89.81 on a 2.00 premium / 100 strike / 29-day contract, Historical Analogue 17.19 over 32 analogues of a 120-bar sawtooth — and every unavailable path with its reason, plus the band boundaries and the thesis delegate (62.5). A dimension whose inputs are missing reports `Unavailable(reason)` and drops out of the mean rather than scoring zero. |
| The composite is persisted into `OpportunityMetrics` with the evidence and the four companion scores | `MoifCompositeCalculator` + `IOpportunityMetricsService.AssessAsync` + `OpportunityMetricsRepository`; the weighted mean renormalises over the available dimensions (`DEC-036`), confidence measures evidence depth while predictability measures stability (`DEC-040`), risk scores upward (`DEC-041`), and the fingerprint hashes the evidence and never the clock (`DEC-039`). `MoifCompositeCalculatorTests` (7) pin the renormalisation, the companions, the not-assessable case and fingerprint stability; `OpportunityMetricsTests` (6) prove against SQL Server that a market-only context scores 32.4 with confidence 10 and risk 39.33, that a thesis at 62.5 lifts the composite to 43.69, that one event raises event sensitivity to 33.85, that recomputing unchanged evidence writes nothing, that moving evidence moves the fingerprint, and that the live score records nothing. |
| Expectations are governed as scenarios without pretending confidence and predictability are one number | `ExpectationGovernanceCalculator` (`DEC-042`) analyses the latest recorded measure: anchor = mean, dispersion = population σ floored at 5 % of the anchor, Bull/Base/Bear = anchor ±2σ with half-σ bands, realised variance and resolved share beside them. Confidence and predictability are read off the stored `OpportunityMetrics`, never recomputed. `ExpectationGovernanceCalculatorTests` (9) pin the bands for `{100,110,120}` (110 / 8.16 / 126.32–122.24 / 93.68–89.60 / 105.92–114.08), the floor, the resolved share, the zero-base variance, the zero-expected exclusion and determinism; `ExpectationGovernanceTests` (4) prove the not-assessable record, the stored row read back over HTTP, that the eight stored metric scores are byte-identical before and after assessing, the `404`s and the fingerprint stability. |
| A return is decomposed into parts that add up, and re-attribution replaces the session rather than appending | `PerformanceAttributionCalculator` (`DEC-044`) resolves the strategy from the recorded contracts, measures capital gain on the recorded `Close` so a dividend is never counted twice, prices premium from the recorded mids, and sums already-rounded parts so the decomposition reconciles by construction; `SharpeRatio` is `null` when the window never dispersed. `PerformanceAttributionCalculatorTests` (13) cover the covered call, the cash-secured put, dividends only, a below-entry exit, permuted input order, a too-short window, zero-premium contracts and the deliberate non-use of `AdjustedClose`; `PerformanceAttributionTests` (4) prove a 200 → 240 window attributes 20.00 % from capital alone, a written call paying 2.00 adds 1.00 % for a 21.00 % total, a second POST leaves one row and one history entry, and an unknown opportunity reports `404`. |
| Ingested events land in PostgreSQL `jsonb` exactly once per piece of evidence | `EventMetadataFactory` + `CanonicalIngestionService`; identity is `DeterministicGuid("event-metadata|" + ingestion fingerprint)`, so a replay updates the row it wrote (`DEC-043`). `EventMetadataIngestionTests` (3) prove the corporate projection and reader round-trip, that a replay leaves one row, and that a corporate filing and a macro observation land under distinct event classes with the three impacts recorded as JSON `null` for the event that measured none. |
| A material event recalibrates scores, records the deltas beside them and raises one visible notification | `EventImpactCalculator` (classification precedence, 25-point material band, 40-point notification threshold, assumption matching) + `EventScoreAdjustmentCalculator` (negative: opportunity −magnitude/4, risk +magnitude/4, confidence −magnitude/4; positive mirrored at /8) + `EventImpactService` running resolve → assess → classify → recompute (`DEC-041`). `EventImpactCalculatorTests` (19) and `EventScoreAdjustmentCalculatorTests` (10) pin the arithmetic; `EventRecalibrationTests` (6) prove a strong-negative event at magnitude 80 records `OpportunityAdjustment −20`, `RiskAdjustment +20`, `ConfidenceAdjustment −20` on the assessment it triggered, writes one recalibration linked to that assessment and one unread `Critical` notification, marks the read idempotently, reports `NotFound` without writing for an unknown event, records two independent recalibrations when the same event is replayed, and resolves an industry event through its own table. |
| The analytics own the numbers; the event pipeline cannot invent them | The recalibration asks `IOpportunityMetricsService` to recompute through the same composite path an analyst uses, and stores its deltas in `RiskAdjustment` / `ConfidenceAdjustment` / `OpportunityAdjustment` beside the composite with `TriggerEventId` naming the cause; `OpportunityMetricsTests` and `ExpectationGovernanceTests` both assert the stored scores are unchanged when a wave-adjacent action runs over them. No agent, connector or endpoint writes a score directly — the four write paths are `OpportunityMetricsService`, `ThesisHealthService`, `ExpectationGovernanceService` and `EventImpactService`, and each one recomputes from evidence. |

### Items closed by this wave

| Item | Title | Result |
| :--- | :--- | :--- |
| `WI-0024` | MOIF 7-dimension scoring | `DONE` — seven pure scorers, engine, 14 unit facts. |
| `WI-0025` | Composite intelligence score, persisted | `DONE` — composite + 4 companions, assessment row, 4 routes, 7 unit + 6 integration facts; migration `WAVE14_CompositeIntelligence`. |
| `WI-0026` | Expectation governance & scenarios | `DONE` — calculator, repository, service, 3 routes, 9 unit + 4 integration facts. |
| `WI-0027` | Total return attribution | `DONE` — calculator, repository, service, 2 routes, 13 unit + 4 integration facts; migration `WAVE14_PerformanceAttribution`. |
| `WI-0028` | Corporate / industry / macro event ingestion with `jsonb` metadata | `DONE` — projection into `EventMetadataEntry`, idempotent by ingestion fingerprint, 3 integration facts. |
| `WI-0029` | Event impact scoring & recalibration | `DONE` — impact + adjustment calculators, service, 4 routes, 30 unit + 8 integration facts; migration `WAVE14_ExpectationAndEventIntelligence`. |

### Discoveries logged, not absorbed

`WI-0079` (macro fingerprints are not opportunity-scoped, so a second opportunity records nothing),
`WI-0080` (event metadata has no HTTP reader), `WI-0081` (no write path for `ExpectationRecord`),
`WI-0082` (no option-chain or dividend ingestion, so premium and dividend attribution is fixture-only),
`WI-0083` (the stored scenario assessment cannot name its measure), `WI-0084` (a zero anchor collapses the
dispersion floor), `WI-0085` (no connector records a measured event impact, so the notification path was unreachable
from live ingestion), `WI-0086` (`IndustryEvent` is keyed by `int`, so it cannot be addressed by the `Guid`-shaped
route), `WI-0087` (a notification has no recipient) and `WI-0088` (`IndustryEvent`'s `int` key does not match its
`jsonb` metadata row's `Guid`). All ten were logged `PROPOSED` rather than folded into this wave; the refinement
session below then delivered `WI-0079`, `WI-0085` and `WI-0086`, and the other seven remain `PROPOSED`.

### Refinement · `WI-0073`, `WI-0079`, `WI-0080`, `WI-0081`, `WI-0083`, `WI-0085`, `WI-0086`, `WI-0089` — the reproducibility, reachability and expectation gaps (validated 2026-11-21)

Session `Session: Stage-1-Wave-1.4-Refinement`. The wave closed with event intelligence able to move scores and tell a
person about it, yet nothing the platform ingested could ever reach the notification threshold: the SEC reader
records every filing as `Unclassified` with zero movement and the FRED reader records none. The refinement closed that
gap without letting anything invent an opinion — the impact is measured from the sessions the record already holds — and then closed the
silent data loss the wave had also found: the second opportunity to ingest a macro observation recorded nothing (`WI-0079`).
Gate at close: `dotnet build PIQ.slnx -c Release` **0 warnings, 0 errors**; unit **275 passed / 0 failed**; integration
**97 passed / 0 failed**; seam **7 checks passed, exit 0**.

| Claim | Evidence |
| :--- | :--- |
| A recorded impact is never replaced; one that was not recorded is measured from the recorded closes | `EventImpactService.MeasureReactionAsync` returns the recorded signal untouched when any of the three impacts is non-zero, and otherwise measures `EventReactionMeasurer` over `GetReactionBarsAsync` (`DEC-047`). `EventReactionMeasurerTests.ANegativeReaction…` and `APositiveReaction…` pin −10 % → −20 / +20 / −20 and +10 % → +20 / −20 / +20; `TheBaselineDrift_IsSubtractedFromTheRawMove` pins a flat window over a half-percent-a-session baseline at exactly one point of decline. |
| An event that cannot be measured says so instead of reporting zero | `WithoutAMonthOfSessions_IsNotMeasuredAndNamesTheShortfall` (10 baseline sessions, 20 required) and `WithoutASessionOnOrAfterTheEvent…` both return `IsMeasured = false` with empty evidence and a rationale naming the gap; `EventReactionMeasurementTests.AnEventWithNoRecordedReactionAndNoSessionsAfterIt…` proves the recalibration then records magnitude 0, `Neutral`, no notification, and a rationale that says the reaction could not be measured. |
| A measured movement is bounded, so a crash cannot be counted as several bands of event impact | `AMoveLargerThanOneBand_IsCappedAtTheBand`: a 40 % fall (−40 % abnormal, 80 points of the scale) is reported as exactly ±25. |
| The movement reaches the notification path from ingested rows alone | `EventReactionMeasurementTests.AnUnclassifiedEvent_WhoseReactionWasMeasured…` ingests 70 quiet sessions at 100 followed by a ten-percent fall, records a filing exactly as the SEC reader would (`Unclassified`, no impacts), recalibrates over HTTP and reads back magnitude 80, `Strong Negative`, `RequiresNotification`, `−20 / +20 / −20` and one unread `Critical` notification whose `RecalibrationId` names the recalibration. No test writes an impact. |
| The row explains where its magnitude came from | The recalibration's rationale carries the measurement's own sentence — the entry and exit closes, the baseline drift, the abnormal move and the points — so `measured rather than recorded` and `abnormal move is -10` are asserted on the stored row, not inferred from the response. |
| An industry event is reachable over HTTP by the identity its table actually has | `POST /api/events/industry/{eventId:int}/recalibrate` (`Analytics.Execute`) is wired to the existing `RecalibrateIndustryEventAsync`, and the corporate route's summary names it instead of promising a `404` (`WI-0086`). `EventIntelligenceEndpointTests` asserts all five routes, their verbs and their capabilities from endpoint metadata; `IndustryEventRouteTests` recalibrates a recorded `Regulatory` event over HTTP and reads back magnitude 0, the recorded `Negative` kept as evidence, `RequiresNotification` false, all three adjustments 0 and **no** notification, then proves the corporate route still answers `404` for that row and this route answers `404` for an identity that does not exist. |
| A macro observation is recorded for every opportunity that ingests it, and still deduplicated for each | The industry event's natural key now names its owning opportunity (`{opportunityId:N}|{series}|{date}|{title}`), so the fingerprint — and the uniquely indexed ingestion record and the `jsonb` metadata identifier derived from it — follows the record rather than the observation (`DEC-049`). `MacroIngestionSharingTests.TheSameMacroObservation_IsRecordedForEveryOpportunityThatIngestsIt` ingests one FRED observation for two opportunities and asserts one canonical row each, identical title and summary, and two ingestion records; run against the pre-fix key it fails with `CanonicalRowsInserted = 0` for the second opportunity, which is the defect it pins. `ReplayingTheSameObservation_ForTheSameOpportunity_WritesNothingTwice` proves the deduplication still holds for one owner. |

| The gate is reproducible from a clean clone, not from a folder in `%TEMP%` | `tools/piq-test-runner/` (`Program.cs`, `Piq.TestRunner.csproj`) and `tools/Run-PiqTests.ps1` are repository code (`DEC-050`); the script derives the repository root from `$PSScriptRoot`, builds the runner on demand, refuses a suite that has not been built in the requested configuration, and prints the suite assembly's build timestamp in its summary. The runner is absent from `PIQ.slnx` on purpose and builds clean under `TreatWarningsAsErrors` with no exemption. A filtered run reports what it excluded: `-Filter MacroIngestionSharingTests` ran 2 of 87 and said `excluded 85`, which retires the filter that used to be silently ignored. Both suites were re-run from the new location: unit 263 passed / 0 failed, integration 87 passed / 0 failed. |
| The `jsonb` event metadata is readable, with the filters the store can serve | `GET /api/events/metadata` (`Opportunity.Read`) by `opportunityId`, `eventType` and a `contains` containment predicate; `EventMetadataQueryService` refuses a filter that is not a JSON object with `400` before SQL sees it, and returns the payload as a `JsonElement` with `payloadParsed` so a malformed row cannot fail the list (`DEC-051`). `EventMetadataQueryTests.IngestedEventMetadata_IsReadableAndFilterableOverHttp` ingests one FRED observation through the single write path and reads it back three ways — by opportunity, by class and by ``@>`` containment — asserting `eventClass` as a JSON property and a non-empty fingerprint; `AContainmentFilterThatIsNotAJsonObject_IsTheCallersMistake` proves the `400` and the unauthenticated refusal. |
| A recorded assessment names the measure it analysed | `ExpectationScenarioAssessment.ExpectationType` is written from the analysis result and exposed on the read model (`DEC-053`); migration `WAVE14_ExpectationAssessmentMeasure` adds it with an empty default so an older row reports an unknown measure instead of a guessed one. `ExpectationSubmissionTests.ASubmittedExpectation_IsRecordedAndThenGoverned` assesses over HTTP and reads `Revenue` back both from the response and from the reloaded state. |
| An expectation can be resolved, and the governance then reports the outcome | `POST /api/opportunities/{id}/expectations/{expectationId}/outcome` under `Thesis.Modify`; `ExpectationSubmissionRules.ApplyOutcome` derives variance and status from the realised value (`DEC-054`). `ExpectationOutcomeTests.ARecordedOutcome_ResolvesTheExpectationAndTheGovernanceReportsIt` records 104 against 110 and reads back `−6`/`Missed`, then a governance preview at 100 % resolved and `−5.45 %` realised variance. `RepeatingTheSameOutcome_WritesNothingAndADifferentOneIsRefused` proves the `200`/`409` split, `AResolvedExpectation_CanBeExpectedAgainForTheNextCycle` proves the duplicate rule interacts correctly with resolution, and `AnUnknownOutcomeTarget_AndAnUnauthorisedCaller_AreRefused` proves the `404` and the `403`. `ExpectationSubmissionRulesTests` (+4) pin the three directions, the variance sign and a zero outcome resolved by its status. |
| An expectation can be recorded, and the governance engine then governs it | `POST /api/opportunities/{id}/expectations` under `Thesis.Modify` (`DEC-052`); the platform supplies the instant, the open status and the empty outcome, and `ExpectationSubmissionRules` decides validity and repetition from the same snapshot the write commits against. `ExpectationSubmissionTests.ASubmittedExpectation_IsRecordedAndThenGoverned` records 110 and 130 and reads back an anchor of **120** from the scenarios endpoint — the mean the duplicate rule exists to protect; `RepeatingAnUnresolvedExpectation_WritesNothingAndAnswersWithTheRecordedRow` proves the repeat is a `200` with the same row and one row on file; `RecordingAnExpectation_NeedsTheThesisModifyCapability` proves an `analyst` may read but not write; `AMalformedOrMisplacedSubmission_IsRefusedWithItsReason` proves the `400` and the `404`. `ExpectationSubmissionRulesTests` (8) pin the rules, including that a resolved row makes the same expectation a new cycle. |

## WAVE-1.5 · `WI-0030` … `WI-0034` (in progress — `WI-0030` validated 2026-11-21)

Session `Session: Stage-1-Wave-1.5`. Wave range `WAVE-1.5`, item range `WI-0030` … `WI-0034`. The wave exists because the
platform can price an opinion but cannot yet *explain* it: the agent layer is where "analytics determine facts; AI
explains meaning" stops being a slogan and becomes a type. `DEC-046` gates the runtime itself, so the first item
delivers the seam, the channels and the audit row — the shape an approved runtime plugs into — not the package.

Gate after `WI-0030`: `dotnet build PIQ.slnx -c Release` **0 warnings, 0 errors**; unit **304 passed / 0 failed /
0 skipped** (275 before this item); integration **97 passed / 0 failed / 0 skipped** (unchanged — this item adds no
route); `pwsh -File tools/Verify-SessionSeam.ps1` **7 checks passed, exit 0**.

Gate after `WI-0032`: `dotnet build PIQ.slnx -c Release` **0 warnings, 0 errors**; unit **318 passed / 0 failed /
0 skipped**; integration **99 passed / 0 failed / 0 skipped** (two host-level guardrail facts); seam **7 checks passed,
exit 0**.

Gate after `WI-0031`: `dotnet build PIQ.slnx -c Release` **0 warnings, 0 errors**; unit **327 passed / 0 failed /
0 skipped**; integration **100 passed / 0 failed / 0 skipped**; seam **7 checks passed, exit 0**.

Gate after `WI-0033`: `dotnet build PIQ.slnx -c Release` **0 warnings, 0 errors**; unit **337 passed / 0 failed /
0 skipped**; integration **103 passed / 0 failed / 0 skipped**; seam **7 checks passed, exit 0**. Schema: PostgreSQL
`memory_records` created by re-applying `init_postgres_tsvector.sql` (one table, six indexes, two search functions).

**Closure gate (all five items):** `dotnet build PIQ.slnx -c Release` **0 warnings, 0 errors**; unit **347 passed /
0 failed / 0 skipped**; integration **105 passed / 0 failed / 0 skipped**; `pwsh -File tools/Verify-SessionSeam.ps1`
**7 checks passed, exit 0**; SQL Server schema unchanged at **47 tables / 7 migrations** (this wave adds no migration);
PostgreSQL schema **+1 table, +3 indexes, +1 function**.

| Claim | Evidence |
| :--- | :--- |
| A model is reached only through a provider-agnostic seam, and the shipped implementation needs no network, key or package | `IAgentModelClient` + `AgentModelRequest`/`AgentModelResponse` (`DEC-046`); `DeterministicAgentModelClient` composes its answer from `AgentModelRequest.Fingerprint`, reports `piq-deterministic-stub`, and says in words that it read no evidence, set no number and called no model. `AgentModelSeamTests` (4): the same ask answers identically twice (`TheStubAnswersTheSameQuestionWithTheSameWords`), different evidence answers differently (`TheStubAnswersDifferentEvidenceWithDifferentWords`), the text names the role and the evidence it did not read (`TheStubSaysWhatItIsAndNamesTheEvidenceItDidNotRead`), and the ask digest covers the evidence rather than the moment (`TheAskDigestCoversTheEvidenceAndNotTheMomentItWasAsked`). No test opens a socket. |
| An explanation is attached to the recorded fact it explains, not to an instant | `AgentModelRequest` carries `EvidenceFingerprint` and hashes `role\|prompt\|input\|evidence\|opportunity\|ceiling\|bound` with no clock (`DEC-039`); `AgentMessageEnvelope` repeats it on the request **and** the reply; `AgentTurnRecord` stores it beside the request and response digests (`DEC-055`). `AgentTurnExecutorTests.ATurnRecordsTheExplanationItProducedAgainstTheEvidenceItRead` asserts the stored `EvidenceFingerprint` and `RequestFingerprint`, and recomputes the response digest by hand: `SHA-256("agent-model-response\|piq-test-model\|test answer for RiskAnalyst")` equals the recorded `ResponseFingerprint`. |
| Messages route asynchronously between roles with no broker, and an answer cannot be mistaken for a new turn | `AgentChannelRouter` provisions a bounded inbox and a bounded replies queue for each of the eight roles (`DEC-056`); `AgentTurnDispatcher` drains one role's inbox and enqueues the reply on the sender's replies queue. `AgentChannelRouterTests` (6): every role starts with two empty queues (`EveryRoleHasAnEmptyInboxAndRepliesQueueBeforeAnyAgentExists`), a request lands on the recipient's inbox and nowhere else (`ARequestLandsOnTheRecipientsInboxAndNowhereElse`), a reply lands on the sender's replies queue leaving both inboxes untouched (`AReplyLandsOnTheSendersRepliesQueueSoItCannotBeMistakenForATurn`), a completed router refuses new envelopes but still drains what it held (`ACompletedRouterStopsAcceptingAndRefusesFurtherMessages`), and a zero capacity is refused at construction (`AZeroCapacityIsRefusedRatherThanDeadlocking`). `AgentTurnDispatcherTests` (2) drive the whole path: a request from `Historian` to `ThesisGuardian` is executed and its answer arrives on `Historian`'s replies queue with the correlation intact, and two queued requests produce exactly two audit rows in queue order. |
| A full queue holds its producer instead of dropping a turn | `AgentChannelRouterTests.AFullQueueHoldsTheProducerInsteadOfDroppingTheEnvelope`: with capacity **2**, two envelopes queue and `QueuedRequests` reports **2**; the third `EnqueueAsync` returns an incomplete `ValueTask` (`FullMode.Wait`), and it completes only after one envelope is drained — the queue then holds exactly 2 again. `FullMode.Wait` is set in `AgentChannelRouter` with the reason recorded: a dropped turn is a loss nothing reports. |
| Every turn writes exactly one audit row, and every non-answer says which non-answer it was | `AgentTurnExecutor` records `Completed`, `Refused`, `Failed` (client threw, or the turn overran `PIQ:Agents:TurnTimeoutSeconds`) and `Cancelled`, always with `CancellationToken.None` so a cancellation cannot suppress its own record (`DEC-055`). `AgentTurnExecutorTests` (7): a completed turn stores role, sender, correlation, model id, evidence and both digests with the pinned `StartedAtUtc`; the reply is addressed back to the sender and keeps the correlation; a disabled engine refuses **without consulting the model** (`Assert.Empty(client.Requests)`, `Refused`, no reply); a throwing client is recorded `Failed` with `InvalidOperationException: the provider refused the call` in the detail and no reply; a hanging client with a 1-second bound is recorded `Failed` with `timed out after 1 second`; a pre-cancelled turn is recorded `Cancelled` **and** the `OperationCanceledException` still propagates; and the ask carries the role's ceiling — `Historian` at 0.05 stays 0.05 while `NewsAnalyst` configured at 0.9 is clamped to the platform's 0.2. |
| The engine initializes from the composition root and refuses configuration it cannot honour | `AddPiqAgentEngine` registers options, clock, seam + stub, audit sink, router, executor and dispatcher (`TryAdd*`, so a host or test can replace any of them); `Program.cs` wires it and logs the state, model client, queue count, capacity, timeout and ceiling at startup. `AgentEngineRegistrationTests` (5): the container resolves with `PIQ:Agents:Channels:Capacity=7` → `IAgentChannelRouter.Capacity == 7` and the stub as `IAgentModelClient`; defaults hold with no section at all; a capacity of `0` is refused with `Channels:Capacity` in the message rather than silently defaulted; a per-role ceiling of `0.05` tightens the platform's `0.2` while `0.9` cannot raise it; and a ceiling naming `Quarterback` is refused. |
| An agent cannot execute an order, alter a MOIF score or dress a claim as an explanation — and the refusal is structural, not a prompt (`WI-0032`) | Three locks (`DEC-057`). **The type:** `IAgentReadTool` exposes one method, `ReadAsync`, returning evidence and the fingerprint of the record it read; there is no write member to implement. **The registry:** `ReadOnlyAgentToolbox` runs only the read tools it holds and refuses every other name. **The recogniser:** `AgentGuardrail.IsWriteShaped` refuses a write-stating name *before* the registry, and `GuardrailedAgentToolRunner` refuses an `Answered` result with no evidence fingerprint. `AgentGuardrailTests` (15): the theory `AnAgentCannotNameItsWayToAWrite` registers a tool named `OpportunityMetrics.Assess` / `Moif.Score.Set` / `Thesis.Health.Override` / `Expectation.Record.Create` / `Orders.Place` / `Trade.Execute` / `SqlServerDbContext.Database.ExecuteSql` and proves each is refused with `Calls == 0` on the registered tool and `Analytics determine facts` in the reason — a composition-root mistake cannot become a writable agent. `AnUnregisteredToolIsRefusedAndTheReasonSaysEveryToolOnlyReads`, `ARegisteredReadToolAnswersWithItsEvidenceAndItsFingerprint`, `AnAnswerWithoutTheFingerprintOfWhatItReadIsRefusedAsUngrounded`, `AToolThatFoundNothingIsAnAnswerRatherThanARefusal`, `ARoleMayNotBorrowAnotherRolesTool` and `TwoToolsCannotShareAName` pin the rest of the boundary; `TheToolSurfaceHasNoMemberThatStatesAWrite` (reflection over `IAgentReadTool` and `IAgentToolbox`: no write-shaped member, every method returns `ValueTask<AgentToolResult>`) and `TheContractsAnAgentSpeaksThroughCannotExpressAWrite` (reflection over the envelope, the ask, the answer and the tool call: no property names a score, an order, a position or a target) guard the future. `AgentGuardrailHostTests` (3) prove the same thing in the host the API actually boots: the container resolves the stub as `IAgentModelClient`, the configured capacity, and a runner that refuses `OpportunityMetrics.Assess`, `Thesis.Health.Set` and `Orders.Place`, and whose closed world is exactly the five read tools. |
| The eight baseline roles exist as contracts, and a sender cannot write another role's instruction (`WI-0031`) | `AgentRoleContract` + `AgentRoleCatalog` (one contract per role, duplicates and blank instructions refused) carry the role, the identity name, the purpose (what it is for), the instruction and the read tools it may call; the executor attaches that instruction to every ask rather than reading one from the message (`DEC-058`). `AgentRoleContractTests` (7): the catalog holds exactly eight contracts, in `PiqAgentRole` order, whose names equal `PiqAgentIdentities.Get(role).AgentName` — the prompt layer and the identity layer cannot drift; every prompt contains the rule, `Never state a score`, `never present a figure the evidence does not contain` and the fingerprint requirement; every tool a contract names is in `AgentToolNames.All` and none is write-shaped; `MayCall` is case-insensitive and refuses a null, a blank and a tool the contract does not name; and the three catalog refusals (two contracts for one role, one tool named twice, a blank instruction). `AgentTurnExecutorTests.TheAskCarriesTheRolesPromptContractNotOneTheSenderCouldWrite` asserts the ask the model received carries the `ThesisGuardian` contract's prompt verbatim. Five read tools — `read-thesis`, `read-metrics`, `read-events`, `read-attribution`, `read-memory` — read through the repositories the platform already has and answer with the record's own `EvidenceFingerprint` where it has one; `AgentGuardrailHostTests.ARoleReadsTheRecordItIsContractedToReadAndCannotBorrowAnotherRolesTool` proves it against SQL Server: the Historian reads an ingested thesis with non-empty evidence, the News Analyst is refused the same tool by name, and a call naming no opportunity is `NotFound` rather than a refusal. |
| The Digital Investment Memory stores what has no other home and searches it beside the indexed facts (`WI-0033`) | `memory_records` (PostgreSQL) holds the post-mortems, lessons and outcome narratives with a generated `SearchVector`; `piq_search_memory` ranks those records **and** `knowledge_search` in one `UNION` and returns identifiers, a source kind, a `<mark>` snippet and a rank (`DEC-059`, `DEC-045`). `MemoryRecordRules` (pure) refuse a record with no title, no narrative, no opportunity and no symbol, more than twenty citations, an undefined kind, or an occurrence after its recording; the accepted record is normalised (symbol upper-cased, text trimmed, citations de-duplicated, blank author `unattributed`, omitted occurrence defaulting to the recording instant). `MemoryRecordRulesTests` (9) pin every refusal and the normalisation; `MemoryRecordTests` (3) prove over HTTP against both stores that a recorded lesson comes back by identity and by a `tsvector` search of a token that appears only in its narrative (rank > 0, `<mark>` in the snippet, no note), that a `kind` filter that does not match reports nothing with `An empty result is a fact` as the note, that the lesson still answers after the opportunity it names has been deleted, and that an `analyst` is refused the write (`403`) while a blank title is refused with its reason (`400`) and a query-less search answers with what to supply rather than the whole table. |

### `WI-0034` · forecast variance

| Claim | Evidence |
| :--- | :--- |
| The forecast is quantified from the variance the platform recorded, and calibrating it is a new fact rather than an edit (`WI-0034`) | `ForecastVarianceCalculator` (pure) reads the recorded `Variance` and reports counts, mean absolute miss, signed bias, worst miss, realised accuracy (`100 − mean absolute miss`, floored at zero) and the calibration gap against a ten-point band (`DEC-060`). `ForecastVarianceCalculatorTests` (10): no expectation, no resolved expectation and only-zero expectations are each `IsAssessable = false` with the reason that fits; the 110 → 104 row measures 5.45 % miss / −5.45 % bias / 94.55 % accuracy and suggests 94.55; a pair that misses by six in both directions keeps a 5.45 % mean absolute miss while the bias cancels to 0; a zero expectation is resolved but carries no percentage while one measured 100 → 95 stays at 5 %; a 40 % miss against a stated 90 is 30 points of over-confidence (`OverConfident`, suggested 60) and a perfect forecast against a stated 40 is 60 points of under-confidence; the fingerprint is stable across identical observations and moves when a variance does; and the calculator mutates none of the rows it read. `ForecastVarianceTests` (2) drive the whole path over HTTP: expectation 110, outcome 104, `GET …/forecast-variance` answering 5.45 / −5.45 / 94.55 / 94.55, `POST …/forecast-variance/calibration` answering `201`, and the learning log then found by `GET /api/memory/search?q=Forecast variance` with `MemoryRecord` as its source; an opportunity with no expectation answers `409` with `no expectation has been recorded`, an unauthenticated caller is refused, and an unknown opportunity answers `404`. |

### Wave closure

All five items are `DONE` with evidence in `docs/backlog/backlog-index.md` and above. Four discoveries are `PROPOSED` and
were deliberately not absorbed: `WI-0091` (nothing bounds a role's turn *rate*, and a real provider bills every turn),
`WI-0092` (`AgentTurnDispatcher.RunAsync` is a sequence nothing in the host enumerates yet, so the engine is composed but no
role runs turns without a caller driving the loop), `WI-0093` (`FindAsync` orders by `EventTimestamp` alone, so rows tied
on one observation date page arbitrarily — `EventMetadataQueryTests` now combines the opportunity filter because its claim
is about predicates, not pagination) and `WI-0094` (agent identities still hold `Analytics.Execute`, which the tool
boundary refuses but the identity layer authorizes). The wave closure record is `docs/handoff/Wave-1-5.md`; the next
session's seed is `docs/handoff/Wave-1-6-Kickoff.md`.


---

## WAVE-1.6 · `WI-0035`, `WI-0059`, `WI-0045` (validated 2026-11-22)

**Environment.** .NET SDK **11.0.100** (`dotnet --version`; 10.0.404 is also installed and no `global.json` pins either —
recorded as `WI-0098`) · Windows · `PIQ.slnx` · SQL Server 2025 on `localhost,1433` · compose group `piq-postgres` +
`piq-catalog-mssql` healthy.

**Scope.** The wave was **re-scoped on day one** before any code: no package was approved, so it delivered the
package-free arm (`DEC-061`) — three items, not nine. The other six (`WI-0036`, `WI-0037`, `WI-0038`, `WI-0039`,
`WI-0040`, `WI-0044`) are `PROPOSED` in `WAVE-1.17` … `WAVE-1.20`, each with its dependency named.

### Build gate

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release` | Build succeeded — **0 warnings, 0 errors** |
| `dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug` | Build succeeded — 0 warnings, 0 errors |
| `dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug` | Build succeeded — 0 warnings, 0 errors |

The Release gate needs named pipes: under the confined sandbox MSBuild fails as `MSB3883 … \\.\pipe\LOCAL\dotnet_…` and
reports "0 errors" with no project output. The numbers above were taken with pipe access, as `WAVE-1.6` §8 trap 1 requires.

### Test gate

| Suite | Result |
| :--- | :--- |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **375 passed / 0 failed / 0 skipped** (347 at the wave's open; +28 client facts) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **109 passed / 0 failed / 0 skipped** (105 at the wave's open; +4 CORS facts) |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0035` | WASM client loads in a browser with dark-mode theme, responsive navigation drawer, sliding agent drawer, 0 runtime errors | Shell implemented: `PiqMainLayout`, `PiqTopAppBar`, `PiqNavDrawer` (toggles; overlay under 901 px), `PiqBreadcrumbs`, `PiqAgentDrawer` (transform-based slide, `aria-hidden` when closed), dark palette in `wwwroot/css/app.css`. **Load fact, verified over HTTP:** `dotnet run --project src/PIQ.Client.Wasm` serves `/` **200** with `<title>PIQ · Investment Intelligence</title>`, `css/app.css` **200** (13 310 bytes, `--piq-bg` present), `appsettings.json` **200**, `_framework/PIQ.Client.Shared.wasm` **200**. **Honest limit:** there is no browser instrument in this session, so "0 runtime errors" is supported by the zero-warning build and the deserialization facts below, not by a rendered page; `WI-0096` records the gap. |
| `WI-0035` | The shell binds recorded data rather than fixtures | `GET /api/opportunities` is the page's only source (`Pages/Opportunities.razor` → `PiqApiClient.GetOpportunitiesAsync`); `PiqApiClientTests.ASignedInClientSendsBothCredentialsToTheOpportunityRoute` pins the route and the two credentials, `ClientCorsTests.ARealReadFromTheConfiguredOriginCarriesTheAllowanceAndTheRecordedPage` pins the response shape (`totalCount`, `items[0].symbol`) against a real ingested opportunity. No fixture, sample or seed value exists in the client. |
| `WI-0035` | The agent drawer exists and does not invent an endpoint | `Shared/PiqAgentDrawer.razor` renders the frame and an explicit empty state naming `501` and `WI-0095`; no client code calls `/api/agents/execute`. `grep` for that route in `src/PIQ.Client.*` returns nothing. |
| `WI-0059` | Typed parameters only; no inline threshold literals in views | The four components (`PiqScoreBadge`, `PiqMetricTile`, `PiqHealthGauge`, `PiqStatusTag`) take `decimal?`/`string?` parameters and ask `PiqScoreScale` for the tone and the CSS class. Thresholds exist once, as `PiqScoreScale.HealthyFloor = 75` and `CautionFloor = 50`, in the package-free `PIQ.Client.Shared`. |
| `WI-0059` | Threshold colours unit-tested at 49/50 and 74/75 | `PiqScoreScaleTests` (12 facts): the theory pins 0/49/49.99 → `Critical`, 50/62/74/74.99 → `Caution`, 75/100 → `Healthy`; `AnAbsentScoreIsUnknownRatherThanCritical` pins `null` → `Unknown`; `EachToneCarriesItsOwnClassAndLabel` proves the four tones map to four distinct classes and labels; `TheFloorsAreTheOnesTheItemStates` pins 75/50. |
| `WI-0059` | Components shown from a real opportunity (criterion amended from "dashboard zones 1, 2 and 4", `DEC-061`) | `Pages/CategoryBComponents.razor` (`/components`) renders all four over the first recorded opportunity, and renders the absence state (`Score="noScore"`, `ChangePercent="noChange"`) rather than a zero when nothing is recorded. |
| `WI-0045` | Central state container, cascading security context, no leaks | `PiqSessionState` (package-free, disposable) owns the credentials, the selected opportunity and the `Changed` event; `PiqMainLayout` cascades it once (`<CascadingValue Value="Session" IsFixed="true">`); `Pages/Opportunities.razor` consumes that cascade as a `[CascadingParameter]` — the cascade has a consumer, not just a provider — and it plus `PiqBreadcrumbs` **unsubscribe** in `Dispose`. `PiqSessionStateTests` (4) prove one event per selection, sign-out clears both, a disposed container holds no token and publishes nothing, and a credential change reaches the container. |

### Behavioural evidence (integration host, Development environment)

| Scenario | Expected | Observed |
| :--- | :--- | :--- |
| `OPTIONS /api/opportunities` from `http://localhost:5002` with `Access-Control-Request-*` | Policy answers the preflight, echoes the origin, no credentials | **204**, `Access-Control-Allow-Origin: http://localhost:5002`, no `Access-Control-Allow-Credentials` |
| Same preflight from `http://attacker.example` | Not echoed | No `Access-Control-Allow-Origin` header |
| Authenticated `GET /api/opportunities?symbol=…` from the client origin | **200** + allowance + the recorded page | 200, origin echoed, `totalCount = 1`, `items[0].symbol` = the ingested ticker |
| `GET /api/opportunities` from the allowed origin with **no** application token | **401** + allowance | 401 with the origin echoed: CORS is a boundary, not an exemption |

### Constraint evidence

| Claim | Evidence |
| :--- | :--- |
| Enums travel as names, and the client reads them that way | The API registers `JsonStringEnumConverter`; the client's `PiqClientJson` registers `JsonStringEnumConverter(allowIntegerValues: false)` so a numeric enum is **refused** rather than defaulted to the member at that index. `PiqClientContractTests.TheLifecycleStateArrivesAsAName` reads `"Monitored"` into `ThesisLifecycleState.Monitored`; `ANumberWhereANameBelongsIsRefusedRatherThanSilentlyDefaulted` proves `"lifecycleState": 2` throws `JsonException`; `TheClientSpeaksTheSameJsonDialectAsTheApi` pins the camelCase, case-insensitive dialect. |
| Every absence is visible as an absence | `PiqScoreScale.ToneFor(null) == Unknown` and `NotEqual(Critical)`; `PiqScoreBadge`/`PiqHealthGauge` render `—` and "Not recorded" for a null score; `PiqMetricTile` says "Change not recorded" / "No series recorded"; `Opportunities.razor` renders a named empty state for `totalCount == 0`; `ClientCorsTests` and `PiqResult` keep a failure as a value carrying its reason. `PiqClientContractTests.AnAbsentAssessmentStaysAbsent` pins `lastHealthAssessmentAt: null` surviving deserialization. (`SharpeRatio` null rendering belongs to the attribution surface, which moved with `WI-0037` to `WAVE-1.18`; it is not claimed here.) |
| The client never computes an analytic number | The client's only arithmetic is presentation geometry — the SVG arc length in `PiqHealthGauge` and the sparkline coordinates in `PiqMetricTile` — over values it was handed; `PIQ.Client.Shared` exposes no scoring, averaging, ranking or adjustment function, and no page adds two recorded numbers. The scores displayed are the API's `ThesisHealthScore`, `ConfidenceScore` and `PredictabilityScore` verbatim (`PiqClientContractTests.ARecordedScoreIsReadExactlyAsThePlatformStoredIt`: 81.5 / 64.0 / 49.0 read back unchanged). |
| No secret in the WASM bundle | After a Release build, all **428** files under `src/PIQ.Client.Wasm/bin/Release/net10.0/wwwroot` were scanned for each of the nine non-trivial `.env` values; **0 hits**. `wwwroot/appsettings.json` holds one key, `PiqApi:BaseAddress`. The two credentials are typed at sign-in, kept in `PiqCredentials` (memory only), and sent as headers. |
| The app token checkpoint was not weakened to make the browser work | `RequireApplicationToken` remains `true` in `appsettings.json` **and** `appsettings.Development.json`; the client asks for the application token at sign-in (`DEC-062` addendum) and `ClientCorsTests.TheApplicationTokenCheckpointStillRefusesARequestThatCarriesNoCredential` proves an uncredentialed request from an allowed origin is still `401`. |
| The client's origin boundary is configuration, not code | `AddPiqClientCors` reads `PIQ:Cors:AllowedOrigins`, trims and de-duplicates it, allows any header/method, and never calls `AllowCredentials`; an empty list leaves the policy with no origin. `appsettings.json` ships `[]`; `appsettings.Development.json` lists `http://localhost:5002`; `Program.cs` logs the allowed origins at startup. |

### Discoveries logged, not absorbed

`WI-0095` (no read route for recorded agent turns, so the drawer has a frame and an empty state), `WI-0096` (no
component-render assertion without a browser or a component-test package), `WI-0097` (a deployed browser client cannot
keep holding a shared application token, so the production mechanism is an open architecture/security decision) and
`WI-0098` (no `global.json`, so the SDK the gate runs on drifts with the machine — this session built with 11.0.100 while
the earlier wave records 10.0.404).

---

## WAVE-1.17 · `WI-0036`, `WI-0099` (validated 2026-11-22)

**Environment.** .NET SDK **11.0.100** (`dotnet --version`; 10.0.404 is also installed and no `global.json` pins either —
`WI-0098`) · Windows · `PIQ.slnx` · SQL Server 2025 on `localhost,1433` · compose group `piq-postgres` (5432) and
`piq-catalog-mssql` (1434) reported **healthy**.

**Scope.** Two items, both `DONE`: `WI-0036` (the six-zone dashboard) and `WI-0099` (the recorded-bars read route, built
here by `DEC-064`). The wave opened with five decisions before the first component (`DEC-063` … `DEC-067`):
no charting package was approved, so zones 3 and 4 are hand-written SVG over recorded values (`DEC-063`); Zone 3's route
was built rather than deferred (`DEC-064`); Zone 6 keeps its empty state because a turn route needs a durable sink and a
runner (`DEC-065`); render evidence stays build + unit + host facts (`DEC-066`); and the two opportunity-scoped read
surfaces (a notification filter, the recorded dimension count) moved to the platform's side of the wire (`DEC-067`).

### Build gate

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --no-restore` | Build succeeded — **0 warnings, 0 errors** |
| `dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug` | Build succeeded — 0 warnings, 0 errors |
| `dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug` | Build succeeded — 0 warnings, 0 errors |

The Release gate needs named pipes: run inside the confined sandbox, MSBuild reported `MSBuild server unavailable` and then
`Build FAILED … 0 Error(s)` with no project output — the `WAVE-1.6` §8 trap 1 recurrence. The numbers above are from the same
command run where the MSBuild/Roslyn servers can open a pipe.

### Test gate

| Suite | Result |
| :--- | :--- |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **409 passed / 0 failed / 0 skipped** (375 at the wave's open; +34 facts: 7 radar geometry, 8 series geometry, 7 timeline, 3 drawer state, 3 API-route pins, 6 contract reads) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **115 passed / 0 failed / 0 skipped** (109 at the wave's open; +5 bars-route facts, +1 scoped-notification fact) |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0036` | The six zones render responsively with dynamic data bindings to canonical models | `Pages/Dashboard.razor` renders one `<section>` per zone over recorded reads: `GET /api/opportunities/{id}`, `…/metrics`, `…/expectations`, `/api/thesis/{opportunityId}`, `GET …/bars`, `GET …/metrics/dimensions`, `/api/events/metadata`, `…/recalibrations`, `/api/notifications?opportunityId=`. Responsiveness is CSS (`grid-template-columns: repeat(auto-fit, minmax(26rem, 1fr))`, single column under 900 px), not a claim about a rendered page. **Honest limit:** there is no browser instrument in this session (`WI-0096`), so "renders" rests on the zero-warning build, the geometry facts and the host facts below. |
| `WI-0036` | Zone 3 is the recorded quote and volume panel | `PiqRecordedBarSeries` plots the recorded closes as an SVG polyline and the recorded volumes as bars (`PiqSeriesGeometry`), heads the panel with the **latest recorded close and the session it belongs to**, and states that it is not a live quote (`DEC-038`). With no bars it renders the platform's own note instead of an axis. |
| `WI-0036` | Zone 4 keeps absence visible and never computes a sub-score | `PiqDimensionRadar` plots a vertex only where `IsAvailable` is true; an unavailable dimension breaks the outline into a second run and is listed with its recorded `Rationale`. `PiqRadarGeometryTests.AMissingDimensionBreaksTheOutlineInsteadOfClosingThroughTheCentre` and `ADimensionThatCannotBeScoredContributesNoOutlineAtAll` pin it. The platform's `AvailableDimensionCount` is displayed as recorded (`DEC-067`). |
| `WI-0036` | Zone 5 is a recorded event timeline | `PiqTimeline` merges event metadata, recalibrations and notifications newest-first with a deterministic tie-break; `PiqTimelineTests.AnUnparsedPayloadIsReportedAsUnparsedRatherThanSummarised` proves an unreadable payload is never summarised; per-source states say "could not be read" rather than vanishing. |
| `WI-0036` | Zone 6 is the slide-out reasoning panel, without an invented feed | `PiqAgentDrawerState` (package-free, disposal-tested by `PiqAgentDrawerStateTests`) lets the zone open the existing `PiqAgentDrawer`; the drawer keeps its empty state naming `501`, the in-process sink and `WI-0095` (`DEC-065`). No client code calls `POST /api/agents/execute`. |
| `WI-0099` | A read route returns recorded bars, ordered deterministically with a page limit | `GET /api/opportunities/{opportunityId}/bars?take=` → `OpportunityBarRouteTests.TheRouteReturnsTheMostRecentSessionsOldestFirstAndReportsTheTotalItHolds`: page of 3 from 7 recorded sessions, closes `[103, 104, 105]`, ascending `TradingDate`, last session 2025-12-05. |
| `WI-0099` | An opportunity with no recorded bars answers an empty series **with a note**, not an error | `OpportunityBarRouteTests.AnOpportunityWithNoRecordedBarAnswersAnEmptySeriesWithANoteRatherThanAnError`: **200**, `bars: []`, `totalRecordedBars: 0`, `note` == `OpportunityBarService.NoBarsRecordedNote`. |
| `WI-0099` | The order, the emptiness and the capability are pinned | `AnUnknownOpportunityIsReportedAsNotFound` (**404**) and `TheRouteRequiresTheOpportunityReadCapability` (**401** with the application token but no bearer token) complete the set. |

### Behavioural evidence (host facts, Development environment)

| Scenario | Expected | Observed (2026-11-22) |
| :--- | :--- | :--- |
| `dotnet run --project src/PIQ.Client.Wasm --no-build --urls http://localhost:5002` then `GET /` | The shell is served | **200** (3 801 bytes, `<title>PIQ · Investment Intelligence</title>`) |
| `GET /dashboard/{opportunityId}` (a deep link, not an in-app navigation) | The SPA fallback answers the shell | **200** (3 801 bytes) — the client router can resolve a dashboard URL directly |
| `GET /opportunities/{opportunityId}`, `GET /components` | Shell | **200** (3 801 bytes) each |
| `GET /css/app.css` | The palette, including the new dashboard styles | **200** (19 022 bytes; was 13 310 bytes before this wave) |
| `GET /appsettings.json`, `GET /_framework/PIQ.Client.Shared.wasm` | Configuration only; the shared library | **200** (66 bytes; 122 645 bytes) |
| Secret scan of the published bundle | No `.env` value reaches the browser | **428 files** searched for each of the **9** non-trivial `.env` values → **0 hits** |

### Constraint evidence

| Claim | Evidence |
| :--- | :--- |
| A radar vertex is a recorded sub-score at its recorded angle, never a client average | `PiqRadarGeometry.Vertex` maps `score / 100 × radius` at `AngleDegrees(index, count)`; `PiqRadarGeometryTests.ARecordedScoreSetsTheRadiusAndAFullScoreReachesTheOuterRing` and `TheFirstDimensionPointsStraightUpAndTheSeventhIsEvenlySpacedFromIt` pin the map. No averaging, weighting or normalisation function exists in `PIQ.Client.Shared`; the composite shown beside the radar is `OpportunityScorecard.OpportunityScore`, read verbatim. |
| An unavailable dimension is a state, not a zero, and `AvailableDimensionCount` stays visible | The radar plots no vertex for `IsAvailable = false` (`AMissingDimensionBreaksTheOutline…`), lists its recorded reason, and captions the platform's count. The count itself is now projected by the API (`DEC-067`) and pinned twice: `OpportunityMetricsTests.ScoringDimensions_AnswersWithoutRecordingAnAssessment` (scorecard) and `AssessingAnOpportunity_PersistsTheScoresAndTheEvidenceThatProducedThem` (recorded assessment) assert it equals the number of available dimensions. `PiqClientContractTests.ANumberWhereANameBelongsIsRefused…` keeps the enum dialect honest. |
| Enums travel as names | New contracts reuse the platform's `ThesisLifecycleState` and `MoifDimension`; `PiqClientContractTests.AnUnscoredDimensionKeepsItsReasonAndThePlatformCountIsNotRetalliedHere` reads `"ContractQuality"` as a name and `ARecordedThesisReadsItsAssumptionsAndItsAssessment` reads `"Monitored"`. `PiqClientJson` still refuses integer enums. |
| Every absence is visible as an absence | Zone 1: `null` `ThesisHealthScore` → `PiqScoreBadge` "—"; no assessment row → "no assessment row explains them yet". Zone 2: `404` → "no living thesis is recorded"; `IsAssessable = false` → the unassessable sentence, never a zero. Zone 3: empty series → the platform's note. Zone 4: gaps with reasons. Zone 5: an empty timeline is a named absence; an unparsed payload says so. |
| The client renders recorded numbers and computes none | The only new arithmetic is geometry: `PiqRadarGeometry` (angle, radius, clamping) and `PiqSeriesGeometry` (linear map, bar heights) — both documented as geometry and unit-tested. No page adds, averages or re-bases a recorded value; Zone 1's band values and Zone 4's composite are printed as received. |
| The notification filter belongs to the platform (`DEC-067`) | `NotificationEndpointTests.TheListCanBeScopedToOneOpportunitySoTheDashboardReadsWhatItClaimsToRead` records one notification on each of two opportunities and proves the scoped read returns only the named one (and an unknown scope returns an empty list). |
| No package was added | `git diff` for this wave touches no `.csproj` package reference: `PIQ.slnx` and the project files are unchanged; every new client type is package-free Razor/`PIQ.Client.Shared`. |
| No migration was added | The bars route reads `TradeBars` and its existing `IX_TradeBars_OpportunityId_TradingDate` index; the two projection fields read columns that already exist. SQL Server stays **47 tables / 7 migrations**. |

### Discoveries logged, not absorbed

`WI-0100` — `PiqSessionState.SelectOpportunity` publishes on every call, so `OpportunityDetail.razor` (which selects what
it loaded while subscribed to `Changed`) issues an unbounded sequence of reads; found while wiring Zone 6, not fixed here
and not absorbed. `WI-0101` — the client bundle publishes the canonical domain assembly (`PIQ.Domain.*.wasm`, **326 933**
bytes / 117 297 gzipped, plus an 83 900-byte `.pdb`) so two enums can travel as names. Both stay `PROPOSED` in
`backlog-index.md`.

## WAVE-1.18 · `WI-0037`, `WI-0038` (validated 2026-11-26)

**Environment.** .NET SDK **11.0.100** (`dotnet --version`; no `global.json` pins it — `WI-0098`) · Windows · `PIQ.slnx` ·
SQL Server 2025 on `localhost,1433` · compose group `piq-postgres` (5432) and `piq-catalog-mssql` (1434) up, which the
integration suite requires. The gate was run where the MSBuild/Roslyn servers can open a named pipe; inside the confined
sandbox the same command fails as `MSB3883` / "MSBuild server unavailable" (the recorded environment constraint, not a code
defect).

**Scope.** Two items, both `DONE`: `WI-0037` (the dual charting stack and `PiqPriceChart`) and `WI-0038` (Plotly risk
surfaces, plus the option-chain read the item needed, built inside the wave like `WI-0099` in `WAVE-1.17`). Five decisions
were recorded **before the first component**: `DEC-068` ApexCharts for Blazor 8.0.0 (MIT, self-hosted), `DEC-069`
TradingView Lightweight Charts 5.3.0 (Apache-2.0, vendored) behind one hand-written interop module, `DEC-070` no moving
average (the platform records none; `WI-0102`), `DEC-071` the one-handle disposal contract, `DEC-072` Plotly.Blazor 7.2.0
(MIT) with two surfaces from recorded columns and two deferred (`WI-0103`, `WI-0104`).

### Package sign-off (every package added names its version and licence)

| Library | Version | Licence | Delivery | Evidence |
| :--- | :--- | :--- | :--- | :--- |
| ApexCharts for Blazor (`Blazor-ApexCharts`) | **8.0.0** (`lib/net10.0`) | **MIT** — ApexCharts.js 8.8.1 core MIT; premium modules unused, no key, no watermark | Package static web assets, served from this app's origin (`_content/Blazor-ApexCharts/…`) | `DEC-068`; `/ _content/Blazor-ApexCharts/js/blazor-apexcharts.js` **200** (58 088 B) |
| TradingView Lightweight Charts (`lightweight-charts`) | **5.3.0** | **Apache-2.0** | **Vendored** `wwwroot/js/vendor/lightweight-charts.standalone.production.js` (198 600 B) + `lightweight-charts.LICENSE` | `DEC-069`; served **200**; `PiqChartInteropContractTests` pins file, licence and the absence of an absolute script origin |
| Plotly for Blazor (`Plotly.Blazor`) | **7.2.0** (`lib/net10.0`) | **MIT** — plotly.js 3.7.0 MIT | Package static web assets, served from this app's origin (`_content/Plotly.Blazor/…`) | `DEC-072`; `/ _content/Plotly.Blazor/plotly-3.7.0.min.js` **200** (4 851 164 B) |

No CDN, no external script origin, and no credential in any chart configuration: the vendored asset is loaded by a
same-origin `<script>`, the two packages load their engines through their own ES modules, and
`PiqChartInteropContractTests.TheShellLoadsTheChartLibraryFromItsOwnOriginAndNamesNoExternalScript` fails if an absolute
`src="http…"` or a `cdn.` reference appears in `index.html`.

### Build gate

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release` | Build succeeded — **0 warnings, 0 errors** |
| `dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug` | Build succeeded — 0 warnings, 0 errors |
| `dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug` | Build succeeded — 0 warnings, 0 errors |

### Test gate

| Suite | Result |
| :--- | :--- |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **429 passed / 0 failed / 0 skipped** (409 at the wave's open; **+20** facts: 13 candle/attribution/surface payload, 4 interop contract, 3 recorded-contract reads) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **119 passed / 0 failed / 0 skipped** (115 at the wave's open; **+4** option-chain route facts) |

### What is proven, per item

**`WI-0037` — the chart is two recorded surfaces, not a computation.**
`PiqCandleSeries` maps one recorded session to one candle, preserves the route's order, carries OHLCV unchanged, marks the
volume tone from the recorded `Close >= Open`, produces no candle for an empty series, and formats the session as the
library's business day — 5 facts. `PiqAttributionBreakdown` returns exactly the platform's three recorded components, and a
deliberately unreconciled total is neither recomputed nor hidden — 2 facts. `PiqPriceChart` disposes what it subscribes to
(`DEC-071`): one module reference and one handle, cleared before the awaits, `dispose(handle)` → `chart.remove()` +
`replaceChildren()`, module disposed last, teardown exceptions swallowed as a teardown in progress. When the library or the
interop fails, the component renders `PiqRecordedBarSeries` and a sentence naming the reason, so zone 3 never loses its
drawn series. The four JS exports, the disposal calls, the vendored file and its licence are pinned by
`PiqChartInteropContractTests` (4 facts).

**`WI-0038` — the surface plots recorded columns and leaves the rest empty.**
`OPTION CHAIN` `GET /api/opportunities/{id}/option-chain` (`Opportunity.Read`) returns the contracts recorded against the
opportunity, ordered by expiration → strike → option type, with the total beside them; an empty chain carries
`OptionChainService.NoContractsRecordedNote`; an unknown opportunity is `404`. `PiqSurfaceGrid` sorts the recorded strikes
and expirations ascending, places each recorded value at its recorded cell, keeps an uncovered cell `null` (never `0`, never
interpolated), plots the last of two contracts that share a cell and counts the collision, and filters by recorded option
type — 6 facts, including every measure reading its own column. Four integration facts prove the route against the real
system of record: recorded values and order, another opportunity's contracts are **not** returned, the empty chain carries
the platform's note, `404` for an unknown id, `401` uncredentialed. No migration was added (the `OptionContracts` table and
its cascading foreign key already existed).

### Host facts (HTTP, Development client served on `http://localhost:5002`)

| Path | Status | Bytes |
| :--- | :--- | :--- |
| `/` | **200** | 7 416 |
| `/dashboard/{id}` (deep link, SPA fallback) | **200** | 7 416 |
| `/surfaces/{id}` (deep link, SPA fallback) | **200** | 7 416 |
| `/css/app.css` | **200** | 20 046 |
| `/appsettings.json` | **200** | 66 |
| `/js/vendor/lightweight-charts.standalone.production.js` | **200** | 198 600 |
| `/js/piq-price-chart.js` | **200** | 4 086 |
| `/_content/Blazor-ApexCharts/js/blazor-apexcharts.js` | **200** | 58 088 |
| `/_content/Blazor-ApexCharts/js/apexcharts.full.min.js` | **200** | 1 362 629 |
| `/_content/Plotly.Blazor/plotly-interop-7.2.0.js` | **200** | 10 472 |
| `/_content/Plotly.Blazor/plotly-3.7.0.min.js` | **200** | 4 851 164 |
| `/_framework/PIQ.Client.Shared.wasm` | **200** | 150 293 |
| `/_framework/PIQ.Client.Wasm.wasm` | **200** | 155 413 |

### Secret scan

Published client: **381 files**, each searched for each of the **9** non-trivial `.env` values → **0 hits**. Nothing in the
bundle carries a secret, and no chart configuration carries a credential — the chart libraries take data and styling only.

### Bundle weight (recorded, not assumed)

The publish folder is **37.52 MB over 381 files** (including `.br`/`.gz` variants). The chart engines account for **10 primary
files / 7.27 MB**: `plotly-3.7.0.min.js` 4 851 164 B, `plotly-basic-3.7.0.min.js` 1 119 926 B (only one is loaded),
`apexcharts.full.min.js` 1 362 629 B plus 62 locale files and an unused `ignite-ui` script, and the vendored
`lightweight-charts` 198 600 B. Logged as `WI-0105` (`PROPOSED`) — the same class of cost as `WI-0101`, an order of
magnitude larger.

### Schema

SQL Server unchanged — **47 tables / 7 migrations**; this wave adds no migration and no write path. PostgreSQL unchanged.

### Seam

`pwsh -File tools/Verify-SessionSeam.ps1` → **7 checks passed, exit 0**.

### Honest limits

* **No browser instrument** (`WI-0096` unchanged). No test paints a canvas: "the chart renders" rests on the zero-warning
  build, the payload and grid facts, the interop contract test and the served-asset facts above. A rendering defect would
  not be caught by this suite.
* **The `OptionContracts` table has no ingestion path.** The route and the surfaces are correct over recorded rows; a real
  chain renders the platform's empty-chain note until options ingestion lands. The integration suite seeds the rows directly.
* **No moving average**, by decision (`DEC-070`), and **no correlation matrix** or **simulated distribution**
  (`WI-0103`, `WI-0104`): each would be a number the platform did not record.

## WAVE-1.21 · `WI-0100`, `WI-0105`, `WI-0098` (validated 2026-11-26)

*Session*: `Session: Stage-1-Wave-1.21` · *No package, no migration, no route* — three closure items: a live defect, a
measured cost and a standing ambiguity in the gate. Decisions taken before the first edit: `DEC-074` … `DEC-077`.

### Gate (run once, against the `global.json` pin)

| Check | Command | Result |
| :--- | :--- | :--- |
| SDK | `dotnet --version` (repository root) | **11.0.100** (`global.json`, `DEC-077`) |
| Release build | `dotnet build PIQ.slnx -c Release` | **0 warnings / 0 errors** |
| Unit suite | `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` (Debug, built 07:37:03) | **437 passed / 0 failed** (429 at the wave's open + 8 new facts) |
| Integration suite | `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` (Debug) | **119 passed / 0 failed** (unchanged) |
| Session seam | `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |

### `WI-0100` — the reload loop is closed in the container, not in the page

**Before.** `SelectOpportunity` assigned the selection and raised `Changed` on **every** call, changed or not.
`Pages/OpportunityDetail.razor` subscribes to `Changed` and selects the opportunity it just loaded, so every successful
load published a change and scheduled the next load — an unbounded read sequence for as long as the page was open.

**After.** The container compares the selection `(SelectedOpportunityId, SelectedSymbol)` before it publishes — the
identifier as `Guid?`, the symbol with `StringComparison.Ordinal`, a blank symbol stored as `null` (`DEC-075`). A
repeated identical selection stores nothing and raises nothing. Five new facts in `PiqSessionStateTests` (the four
`WI-0045` facts pass **unchanged**):

| Fact | What it pins |
| :--- | :--- |
| `RepeatingTheSameSelectionPublishesNothing` | Three identical selections → **one** event |
| `ARenamedSymbolWithTheSameIdentifierIsARealChange` | Same identifier, new symbol → **two** events |
| `ADifferentIdentifierIsARealChange` | New identifier → **two** events |
| `ClearingAnEmptySelectionAndABlankSymbolPublishNothingNew` | Clearing nothing → no event; `"  "` stores `null`; a later `null` raises nothing |
| `APageThatSelectsWhatItLoadedLoadsOnceMoreAndStops` | A loop shaped like `OpportunityDetail.razor` performs **2** loads, not an unbounded sequence |

**Disposal.** The `_disposed` early return is still the first statement, so a disposed container neither stores a
selection nor publishes; `Dispose` still drops the credential subscription, forgets the token and clears `Changed`. The
existing `ADisposedContainerHoldsNoTokenAndPublishesNothing` fact passes unchanged.

**Caller audit** (`DEC-074`) — every `SelectOpportunity` in the client:

| Caller | Behaviour | Verdict |
| :--- | :--- | :--- |
| `Pages/SignIn.razor` | Selects `null` after a successful sign-in | Correct — a real change when something was selected |
| `Pages/OpportunityDetail.razor` | Selects the opportunity it loaded | The trigger; now bounded to one extra read per navigation |
| `Pages/Dashboard.razor` | Selects when the analyst opens the agent drawer | Correct — a user action |

`PiqNavDrawer`, `PiqBreadcrumbs` and `PiqAgentDrawer` read `SelectedOpportunityId` / `SelectedSymbol` and never select.
**No page markup changed**, so no closed wave's component was re-opened.

### `WI-0105` — the publish is trimmed, and the numbers are measured not assumed

`DEC-076` removes three `StaticWebAsset` families from `PIQ.Client.Wasm.csproj` because no state of the client can reach
them. Method (the same shape `WAVE-1.18` used): `dotnet publish src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj -c Release -o
<dir>`, then every file under `wwwroot`, **including** the `.br`/`.gz` variants the publish generates.

| Measure | Before | After | Removed |
| :--- | ---: | ---: | ---: |
| Files under `wwwroot` | **381** | **225** | **156** (−41 %) |
| Total bytes | **39 343 143** (37.52 MB) | **37 369 717** (35.64 MB) | **1 973 426** (1.88 MB) |

The 156 removed files are exactly the three families, and nothing else:

| Family | Why it cannot be loaded | Files | Bytes |
| :--- | :--- | ---: | ---: |
| `plotly-basic-3.7.0.min.js` (+ br/gz) | `PlotlyChart` loads it only when `UseBasicVersion` is true — no component sets it — and the basic build cannot draw the surface or heatmap traces the risk surfaces need | 3 | 1 810 249 |
| `Blazor-ApexCharts/locales/*.json` (+ br/gz) | The engine carries its locales inside `apexcharts.full.min.js`; no PIQ chart sets a locale path | 147 | 135 260 |
| `ignite-ui` feature script + stylesheet (+ br/gz) | Imported lazily by `loadIgniteUI()` only when the add-on is used | 6 | 27 917 |

**Kept**, because the client loads it: `plotly-3.7.0.min.js` (4 851 164 B), `apexcharts.full.min.js` (1 362 629 B) with
its ES-module entry (238 B) and wrapper (58 088 B), `apexcharts.css` (53 815 B), `plotly-interop-7.2.0.js` (10 472 B), and
the vendored `lightweight-charts` (198 600 B) — **7 primary chart files / 6 535 006 B (6.23 MB)** after the trim, against
the 10 primary files / 7.27 MB `WAVE-1.18` recorded. No package version changed, nothing was downgraded or re-vendored.

**Correction to the earlier record.** `WAVE-1.18` recorded "62 locale JSON files"; the package ships **49**, and the
publish confirms 147 locale files only when the `.br`/`.gz` variants are counted (49 × 3). The earlier number was wrong and
is corrected in `WI-0105`'s evidence and `DEC-076`.

### Host facts (Development client on `http://localhost:5002`)

The trim is only safe if every asset the client loads is still served and the excluded paths are gone. Both directions
measured:

| Path | Status | Bytes |
| :--- | ---: | ---: |
| `/` | **200** | 6 678 |
| `/dashboard/{id}` (deep link, SPA fallback) | **200** | 6 678 |
| `/surfaces/{id}` (deep link, SPA fallback) | **200** | 6 678 |
| `/opportunities/{id}` (deep link, SPA fallback) | **200** | 6 678 |
| `/appsettings.json` | **200** | 66 |
| `/css/app.css` | **200** | 20 046 |
| `/js/vendor/lightweight-charts.standalone.production.js` | **200** | 198 600 |
| `/js/piq-price-chart.js` | **200** | 4 086 |
| `/_content/Blazor-ApexCharts/js/blazor-apexcharts.js` | **200** | 58 088 |
| `/_content/Blazor-ApexCharts/js/apexcharts.esm.js` | **200** | 238 |
| `/_content/Blazor-ApexCharts/js/apexcharts.full.min.js` | **200** | 1 362 629 |
| `/_content/Blazor-ApexCharts/css/apexcharts.css` | **200** | 53 815 |
| `/_content/Plotly.Blazor/plotly-interop-7.2.0.js` | **200** | 10 472 |
| `/_content/Plotly.Blazor/plotly-3.7.0.min.js` | **200** | 4 851 164 |
| `/_content/Plotly.Blazor/plotly-basic-3.7.0.min.js` | **404** | — |
| `/_content/Blazor-ApexCharts/locales/en.json` | **404** | — |
| `/_content/Blazor-ApexCharts/js/features/ignite-ui.js` | **404** | — |
| `/_content/Blazor-ApexCharts/css/apexcharts-ignite-ui.css` | **404** | — |

The `/` byte count differs from `WAVE-1.18`'s 7 416 because this measurement is the **Debug** dev server's `index.html`
(no Release fingerprint substitution); the file count method and the asset paths are the comparable part.

### `WI-0098` — the SDK is pinned and the pin bites

`global.json` pins `11.0.100` with `rollForward: latestPatch` and `allowPrerelease: false` (`DEC-077`), so the validated
**11.0.1xx** feature band is what builds. `dotnet --version` from the repository root answers **11.0.100**. The pin was
proved to fail closed, not open: with the version temporarily set to an absent band (`10.0.999`) the same command answers
*"A compatible .NET SDK was not found."* instead of building on the installed 10.0.404 — the silence `WI-0098` described is
gone. The gate above was then run once against the restored pin.

### Bundle tests

`PiqChartBundleTrimTests` (3 facts) pins the trim so it cannot be undone quietly: the three exclusions are present as
`<StaticWebAsset Remove=` items, the engines the client loads (`plotly-3.7.0.min.js`, `apexcharts.full.min.js`, the
vendored `lightweight-charts`) are **not** excluded, and no `.razor` file sets `UseBasicVersion` or a chart locale — the
two facts the trim's safety rests on. The test reads the project's markup with XML comments stripped, so an explanatory
comment cannot impersonate an exclusion.

### Secret scan

Published client after the trim: **225 files**, each searched for each of the **9** non-trivial `.env` values → **0 hits**.
The trim removed only package assets, and `wwwroot/appsettings.json` (66 B) still carries `PiqApi:BaseAddress` and nothing
else.

### Schema

SQL Server unchanged — **47 tables / 7 migrations**; PostgreSQL unchanged. This wave adds no migration, no write path and
no route.

### Honest limits

* **No browser instrument** (`WI-0096` unchanged). The host facts above prove the assets are served, not that a chart
  paints. The trim's browser-level claim is therefore "every asset the components load answers 200" plus the
  `PiqChartBundleTrimTests` facts — not a painted canvas.
* **The publish was measured on this machine only**, and a publish file count is not comparable across waves unless the
  method matches: this section states "all files under `wwwroot` including `.br`/`.gz`", the same method as `WAVE-1.18`.
* **The trim is an exclusion of package assets**, so a package upgrade that renames a file silently restores the weight
  rather than failing the build; `PiqChartBundleTrimTests` fails on the exclusions disappearing, but a renamed asset is
  caught only by re-measuring at the next wave that touches the chart stack.
* **The Plotly wrapper assembly is now the largest single download** (5 082 393 B / 852 728 B brotli) and is **not**
  touched by this wave: logged as `WI-0106` (`PROPOSED`) rather than bundled into a cost item that had already decided its
  scope.
* The `Plotly.Blazor` and `Blazor-ApexCharts` versions are unchanged, so `DEC-068` and `DEC-072` still describe the stack
  exactly; only what is published from them changed.


## WAVE-1.22 · `WI-0102` — the recorded moving-average line (validated 2026-11-26)

*Session*: `Session: Stage-1-Wave-1.22` · *Wave*: `WAVE-1.22` · *Item*: `WI-0102` (`DONE`).
**Change tier: Standard.** A pure domain analytic, a read projection, an additive wire section, one client payload and
one interop argument — **no package, no migration, no schema change, no new route**. Five decisions were recorded
**before the first edit** (`DEC-078` … `DEC-082`), starting with persisted-vs-recomputed, which is what keeps the tier
here: recomputation on read needs no table and therefore no human `GO`, and none was sought.

### Gate

| Check | Command | Result |
| :--- | :--- | :--- |
| SDK | `dotnet --version` (repository root) | **11.0.100** (`global.json`, `DEC-077`) |
| Release build | `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| Unit suite | `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` (Debug, built 07:56:04) | **451 passed / 0 failed** (437 at the wave's open + **14** new facts) |
| Integration suite | `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` (Debug) | **121 passed / 0 failed** (119 at the wave's open + **2** new facts) |
| Session seam | `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Hidden history | the integration fact reads `take=3&window=4` and asserts `sessionsRead = 6` | the `window - 1` extra sessions were really read (trap 1) |

The gate ran through the repository runner (`DEC-050`), against the pinned SDK. `dotnet build` used
`--disable-build-servers -m:1 -nodeReuse:false` — the in-process build `WAVE-1.21` verified; the zero-warning claim is
about the same Roslyn and analyzer set as every record before it.

### What the platform computes (`WI-0102`, `DEC-078`, `DEC-080`)

`PIQ.Domain.Analytics.MovingAverageSeriesCalculator.Compute(RecordedBarSeries, window)` is the whole analytic: a sliding
sum over the recorded closes, emitting one point per session that has a **full window** behind it and no point before
that. `MovingAverageWindows` fixes the bounds (`Default 50`, `Minimum 2`, `Maximum 200`) and names the window
(`MA-50`). A point carries the window's first and last recorded session, the session count it spanned, and a SHA-256
digest of exactly those sessions and closes (`DEC-039`: the digest hashes the evidence, never the clock).

**Nine unit facts** (`MovingAverageSeriesCalculatorTests`) pin the arithmetic and every edge:

| Fact | What it pins |
| :--- | :--- |
| `TheDefaultWindowIsFiftyRecordedSessionsAndItsLabelNamesThem` | `Default = 50`, `MA-50` is the platform's name (`DEC-079`) |
| `AFullWindowAveragesTheRecordedClosesAndIsPlottedOnItsNewestSession` | one window → the mean of the recorded closes, on the window's newest session, with first/last session and count |
| `TheLeadingSessionsHaveNoPointBecauseNoFullWindowSitsBehindThem` | the first `window - 1` sessions are **absent**, never zero (`DEC-080`) |
| `ASeriesShorterThanTheWindowProducesNoLineAndSaysHowManySessionsItNeeds` | an insufficient history is a stated absence with the `MA-50` shortfall |
| `ACalendarGapInTheRecordedSessionsWidensTheWindowAndIsRecordedInsteadOfVoidingThePoint` | the window is recorded sessions, so a missing calendar day widens the span and is named, not interpolated (`DEC-080`) |
| `TheValueIsRoundedToFourDecimalPlacesAwayFromZero` | 5/3 is served as `1.6667`, a stated rounding, not an endless division |
| `EachPointCarriesADigestOfItsOwnWindowAndNotOfTheClock` | same closes → same 64-hex digest; a changed close or window → a different one |
| `AWindowIsClampedIntoThePlatformsBoundsAndNamedAfterWhatIsServed` | `1` → `MA-2`, `5 000` → `MA-200` |
| `AWindowThatFitsExactlyProducesOnePoint` | exactly `window` sessions produce exactly one point |

### What the wire serves (`DEC-081`)

`GET /api/opportunities/{id}/bars?take=&window=` keeps its contract and adds the `movingAverage` section: `window`,
`label`, `sessionsRead`, `computablePoints`, `points[]` (`tradingDate`, `value`, `windowFirstSession`,
`windowLastSession`, `windowSessions`, `evidenceFingerprint`) and `note`. The route stays `Opportunity.Read`; nothing was
added, renamed or moved. **Two integration facts** prove it over HTTP against the real system of record:

* `TheRouteServesThePlatformMovingAverageWithTheHistoryThePageDoesNotShow` — twelve recorded sessions, `take=3&window=4`:
  three candles (closes 108, 109, 110), three points (**106.5, 107.5, 108.5**) aligned to them, `sessionsRead = 6` for
  three drawn sessions, every point's `windowFirstSession` older than the page's first candle, three distinct digests.
* `ASeriesShorterThanTheWindowAnswersAStatedAbsenceInsteadOfAZero` — two recorded sessions, default window: `MA-50`,
  `computablePoints = 0`, empty points, a note naming the shortfall, and the candles still served.

### What the chart draws (`DEC-082`)

`PiqChartPayloads.PiqMovingAverageLine.From` projects the served section one-to-one (two unit facts: no section or no
point → `null`, the explicit absence; the label and values cross unchanged). `PiqPriceChart` passes it as a second
argument to `render`/`update`, and the panel's stale **"No moving average is drawn"** paragraph is replaced by a
sentence built from what the read carried — the `MA-{window}` label, how many drawn sessions carry a point, the first
point's window dates, and the server's note when the line is short. `piq-price-chart.js` still exposes exactly **four
exports**; it draws a `LineSeries` titled with the served label, maps `value` straight through, and removes the series
when the read carries no line. Two interop-contract facts pin that (four export names, payload value passthrough, no
`.reduce(`, `title: line.label`, `removeSeries` on absence).

A one-off **Node smoke** over a stubbed library/DOM (in `.tmp`, not committed) exercised `render → update → update(null)
→ dispose → dispose`: candles drawn, `MA-2` line from the payload, label replaced by `MA-3`, line removed on the
null read, chart removed once and a second `dispose` safe. It is a check of the module's control flow, **not** a browser
instrument — `WI-0096` is unchanged.

### Client publish and secret scan

Published with `dotnet publish src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj -c Release -o .tmp\piqclient-w122`, measured
as **all files under `<publish>\wwwroot`, including `.br`/`.gz`** (`WAVE-1.21`'s method):

| Measure | `WAVE-1.21` | `WAVE-1.22` | Delta |
| :--- | ---: | ---: | ---: |
| Files | 225 | **225** | 0 |
| Bytes | 37 369 717 | **37 402 706** (35.67 MB) | **+32 989** |

The growth is the changed code, not a new asset: `wwwroot/js/piq-price-chart.js` **4 086 → 5 635 B** (**+1 549**), and the
recompiled `PIQ.Client.Wasm` / `PIQ.Client.Shared` assemblies carry the rest. No package, no locale and no engine
returned; the `DEC-076` trim is untouched. Secret scan: **225 files**, the **9** non-trivial `.env` values → **0 hits**.

### Schema — and one corrected figure

No migration was taken (`DEC-078`), and the schema is unchanged: `sys.tables` reports **47** tables. The standing
baseline's "**7** migrations" is one behind the database — `dotnet ef migrations list` and `__EFMigrationsHistory` both
show **8** applied migrations, the eighth being `20261121203637_WAVE14_ExpectationAssessmentMeasure` (2026-11-21, applied
after `WAVE-1.4` recorded 7 and copied by every later record). Recorded here rather than silently carried forward; the
table count is the unchanged part, and this wave adds neither a table nor a migration.

### Honest limits

* **No browser instrument** (`WI-0096`). The rendered line is evidenced by the domain facts, the route facts, the client
  payload/contract facts, the interop-contract facts and the ad-hoc Node smoke — not by a painted canvas.
* **The publish is machine-specific.** The file count matches `WAVE-1.21`, but the byte figure is comparable only under
  the stated method (all `wwwroot` files, compressed variants included).
* **A recomputed line changes when the record changes** (`DEC-078`): a corrected bar moves the value and its fingerprint
  on the next read. That is the chosen behaviour, not a defect; a durable history is a migration and a Significant-tier
  decision for a later wave.
* **One window per read** (`DEC-079`): the label is the platform's, but a chart that wants two windows needs a read-shape
  change, not a client change.

## WAVE-1.19 · `WI-0039` — Mermaid: the recorded thesis map (validated 2026-11-26)

*Session*: `Session: Stage-1-Wave-1.19` · *Wave*: `WAVE-1.19` · *Item*: `WI-0039` (`DONE`).
**Change tier: Standard for the client, with one package decision.** A vendored JavaScript engine, one hand-written
interop module, two pure payload builders, one component and one page — **no migration, no schema change, no new route**.
Six decisions were recorded **before the first edit** (`DEC-083` … `DEC-088`), including the one that decided what the
item is allowed to draw. The package decision is `DEC-069`'s shape (vendor, do not link a CDN) with a new element: the
engine is **5 537 838 B**, so *when* it loads is part of the decision.

### Gate

| Check | Command | Result |
| :--- | :--- | :--- |
| SDK | `dotnet --version` (repository root) | **11.0.100** (`global.json`, `DEC-077`) |
| Release build | `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| Unit suite | `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` (Debug, built 10:08:36) | **475 passed / 0 failed** (451 at the wave's open + **24** new facts) |
| Integration suite | `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` (Debug, built 10:03:52) | **121 passed / 0 failed** (no new fact: no route was added) |
| Session seam | `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |

The gate ran through the repository runner (`DEC-050`), against the pinned SDK, with the in-process build flags
`WAVE-1.21` verified. The integration suite is unchanged in number **on purpose**: this wave adds a client composition of
two reads that already existed, and a test that asserted nothing new would be a number pretending to be evidence.

### The package: Mermaid 12.3.0, vendored and lazily loaded (`DEC-083`)

`wwwroot/js/vendor/mermaid.min.js` — **5 537 838 B**, SHA-256
`336DF803D87A38B70A01E736E666C8F7601D2CE42F5E47C8FAFE5D721074B9A3`, **MIT** (copyright Knut Sveidqvist), licence beside it
at `wwwroot/js/vendor/mermaid.LICENSE` (**1 089 B**). The full UMD distribution ships; a trimmed build was refused because
it means a bundler in the delivery chain or a hand-built artifact, and was logged as **`WI-0111`** with the numbers
attached.

The engine is fetched **only when a diagram is rendered**: `piq-mermaid.js` appends a same-origin
`<script src="js/vendor/mermaid.min.js">` on first use. This is also a correctness point, not only a cost one: the bundle
assigns `globalThis.mermaid` from a top-level `var`, which only resolves in a classic script — verified against the
distribution while writing the module. No Mermaid `<script>` tag is in `index.html`, and no asset is fetched from a CDN.

### What the assumption diagram draws (`DEC-084`, `DEC-085`)

`PIQ.Client.Shared.PiqThesisDiagram.From(RecordedThesis)` is a pure projection: it groups the recorded assumptions by
their recorded `ValidationStatus`, in `AssumptionValidationStatus.All`'s own order, and emits the Mermaid source. **The
only edge it can emit is the grouping** — a root→group arrow labelled with the recorded status and count — because the
platform records no parent/child link between assumptions. **Seventeen unit facts** (`PiqDiagramPayloadTests`) pin it:

| Fact | What it pins |
| :--- | :--- |
| `AThesisWithNoRecordedAssumptionDrawsNoDiagram` | no thesis or no assumption → `null`; the view states the absence, no empty root |
| `OneGroupPerRecordedStatusInThePlatformVocabularyOrder` | groups follow the platform's vocabulary, and an empty group is absent rather than drawn |
| `EveryRecordedAssumptionBecomesExactlyOneNodeWithAUniqueKey` | one node per recorded row, stable keys |
| `TheGroupingIsTheOnlyEdgeTheAssumptionDiagramEmits` | every `-->` starts at the root and ends at a `g` group; no edge between two assumptions (`DEC-084`) |
| `ANodeColourIsTheRecordedConfidenceThroughTheOneThresholdTable` | 82 → Healthy, 60 → Caution, 20 → Critical, and 74/75 fall either side of `PiqScoreScale.HealthyFloor` |
| `AnAssumptionNobodyEvaluatedIsUnknownRatherThanCritical` | `LastEvaluatedDate` absent → Unknown, and the label says "not evaluated" instead of printing the stored 0 (`DEC-044`) |
| `AStatementWithQuotesAnglesAndAmpersandsIsEscapedIntoTheGrammar` | `&quot; &lt; &gt; &amp;`; exactly two raw quotes remain on the node line |
| `AStatementWithANewlineStaysOneLineOfText` | whitespace collapsed, so a multi-line statement stays one node |
| `EveryDiagramCarriesAnAccessibleTitleAndTheStatementAboutWhatTheEdgesMean` | `accTitle`/`accDescr` name the grouping and say no parent/child link is recorded |
| `TheFourToneClassesAreDistinctIdentifierSafeNamesWithAColourEach` | four distinct `classDef`s, identifier-safe for Mermaid's own tokeniser |

The colour rule is `PiqScoreScale`'s answer for the recorded confidence and nothing else — no second threshold table — and a
node's recorded **status** stays legible as its group and in its label (`DEC-085`). A "Contradicted" assumption recorded at
82 confidence is drawn green *in the confidence reading* and sits in the Contradicted group: two recorded facts, shown as
two recorded facts.

### What the event flow draws (`DEC-086`)

`PiqEventFlowDiagram.From(recalibrations, thesis)` emits **exactly the two edges recorded columns back**:
`event → recalibration` where `EventRecalibration.TriggerEventId` is recorded, and `recalibration → assumption` for each
`ImpactedAssumptionIdsJson` entry that names an assumption of this thesis. **No event→expectation edge exists in the
schema** — `ExpectationRecord` has no event identifier and the recalibration has no expectation identifier — so none is
drawn and the page says so; the missing read is **`WI-0110`**. Six further facts pin it: a recalibration with no recorded
trigger is drawn alone and counted; an implicated identifier that names no recorded assumption is counted, never labelled;
the flow reuses the assumption graph's node keys; the drawing is bounded to the six most recent recalibrations and says
when it truncated; and the edge-kind enum has exactly two members, so a third kind needs a third recorded column.

### The interop surface and its disposal (`DEC-088`)

`wwwroot/js/piq-mermaid.js` — **9 213 B**, four exports: `isAvailable()`, `render(elementId, source)`, `zoom(handle,
factor)`, `dispose(handle)`. The module forwards the source unchanged, initialises the engine
`securityLevel: 'strict'` + `htmlLabels: true` (so the escaper's entities decode into text rather than printing
literally), and inserts the SVG the library produced — **no `MarkupString` carries a diagram anywhere in the client**.
**Seven interop-contract facts** (`PiqMermaidInteropContractTests`) pin the four exports and the component's calls to them,
the lazy same-origin path and the absent shell tag, the vendored file and licence, the strict/`htmlLabels` initialisation,
disposal (`diagrams.delete`, `detachListeners`, `replaceChildren`) with **every** `addEventListener` matched by a
`removeEventListener`, that the only markup inserted is `result.svg`, and that the module never rewrites the source or
grows a `MarkupString`.

A one-off **Node control-flow smoke** over a stubbed engine and DOM (in `%TEMP%`, not committed) exercised the whole
surface: `isAvailable()` true and initialised strict with HTML labels; `render` returned handle 1 and sized the SVG
**400 × 200 px** from its `viewBox`; `zoom(1.2)` → **480 px**, `zoom(100)` clamped at **1 600 px** (4×), `zoom(0)` reset to
**400 px**; `dispose` cleared the container and returned every listener count to **0**; a second `dispose` was safe; an
empty source and a missing element both returned **0**. It is a check of the module's control flow, **not** a browser
instrument — `WI-0096` is unchanged, and Mermaid's own layout engine cannot run in a headless DOM without SVG measurement
it does not provide.

**The grammar was proved against the engine itself.** Both sources the builders produce for a recorded fixture — a thesis
with three assumptions (one containing a quote, an angle bracket, an ampersand and a newline; one never evaluated) and one
recalibration with a trigger and two implicated ids, one of them not recorded — were parsed by the vendored engine's own
parser under a real DOM (`mermaid.parse`, jsdom, `securityLevel: 'strict'`, `htmlLabels: true`): both reported
**`flowchart-v2`**, parse **OK**. That is evidence the rendered grammar is valid — quoted subgraph titles, entity-escaped
labels, `classDef`s, edge labels and an `accDescr` containing a colon all survive — without which "the diagram draws" would
rest on the builder's intent alone. It does not prove layout or paint; nothing without a browser does.

### Where it lives (`DEC-087`) and the host facts

`Pages/ThesisMap.razor` at `/thesis-map/{opportunityId:guid}`, linked from zone 2 and from the dashboard header. It reads
`GET /api/thesis/{id}` and `GET …/recalibrations?take=` and computes nothing. Development, `http://localhost:5002`:

| Check | Result |
| :--- | :--- |
| `GET /js/vendor/mermaid.min.js` | **200 · 5 537 838 B · text/javascript** |
| `GET /js/piq-mermaid.js` | **200 · 9 213 B** |
| `GET /thesis-map/{id}` (deep link) | **200** (SPA fallback) |
| The source shell's script tags | **no Mermaid tag**: the engine is fetched on the diagram page, not on every page |

The built shell does list the engine in its **import map** — Blazor fingerprints every JavaScript asset under `wwwroot`
into one — but an import-map entry is a name mapping, not a fetch, and the module loads the engine through a classic
same-origin `<script>`, which the import map does not intercept.

### Client publish and secret scan

Published with `dotnet publish src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj -c Release -o .tmp\piqclient-w119`, measured as
**all files under `<publish>\wwwroot`, including `.br`/`.gz`** (`WAVE-1.21`'s method):

| Measure | `WAVE-1.22` | `WAVE-1.19` | Delta |
| :--- | ---: | ---: | ---: |
| Files | 225 | **232** | **+7** |
| Bytes | 37 402 706 | **45 840 825** (43.72 MB) | **+8 438 119** |

The growth is the diagram stack and is itemised: the vendored engine with its two compressed variants **8 340 128 B**
(`5 537 838` raw, **`1 188 818` brotli**, `1 613 472` gzip), the licence **1 089 B**, the interop module with its variants
**15 072 B**; the remaining **81 830 B** is the stylesheet and the recompiled assemblies. The brotli figure is the cost an
analyst pays **once, on the diagram page** — the dashboard and every other page still download nothing for it. Secret scan:
**232 files**, the same **9** non-trivial `.env` values → **0 hits**.

### Schema

No migration was taken and the schema is unchanged: **47 tables**, `__EFMigrationsHistory` **8** rows (the figure
`WAVE-1.22` corrected and `WI-0108` reconciles across the older records). This wave adds neither a table nor a migration.

### Honest limits

* **No browser instrument** (`WI-0096`). The rendered diagram is evidenced by the payload facts, the interop-contract
  facts, the Node control-flow smoke and the host facts — not by a painted page. Mermaid's layout engine needs SVG
  measurement a stubbed DOM does not provide, so the Node smoke stubs the engine rather than rendering with it.
* **The diagram is a grouping, not a dependency tree** (`DEC-084`). The item's title is amended, not the data; the recorded
  parent/child edge is **`WI-0109`**, a Significant-tier schema change.
* **The event flow has two legs, not three** (`DEC-086`). No row records an event→expectation link; the missing recorded
  relationship is **`WI-0110`**.
* **The publish carries a 5.28 MB engine** (`WI-0111`). It is lazy and compressed to 1.13 MB on the wire, but a trimmed
  build is the recorded route to a smaller one.
* **Escaping is coupled to one engine setting.** The labels are HTML entities, which decode because the module initialises
  Mermaid with `htmlLabels: true`; an upgrade that changed the label path would need the escaper re-checked, which is why
  the initialisation is pinned by an interop fact.

## WAVE-1.20 · `WI-0040`, `WI-0044` — the four analyst workbenches (validated 2026-11-26)

*Session*: `Session: Stage-1-Wave-1.20` · *Wave*: `WAVE-1.20` · *Items*: `WI-0040`, `WI-0044` (both `DONE`).
**Change tier: Standard, with two decisions that would otherwise have been procurement and schema items.** Four Blazor
pages, four pure projections, two client read methods over routes that already existed — **no package, no migration, no new
route, no secret**. Six decisions were recorded **before the first edit** (`DEC-089` … `DEC-094`): the component system was
declined, the workbench was fixed as read-only, render evidence was fixed again, the scenario panel was fixed as the recorded
assessment, the grid's source was fixed as one recorded page plus one on-demand scorecard, and the catalogue's missing read
was fixed as an absence.

### Gate

| Check | Command | Result |
| :--- | :--- | :--- |
| SDK | `dotnet --version` (repository root) | **11.0.100** (`global.json`, `DEC-077`) |
| Release build | `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| Unit suite | `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` (Debug, built 10:30:06) | **529 passed / 0 failed** (475 at the wave's open + **54** new facts) |
| Integration suite | `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` (Debug, built 10:30:17) | **121 passed / 0 failed** (unchanged: no route was added) |
| Session seam | `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Schema | `sqlcmd … SELECT COUNT(*) FROM sys.tables` / `__EFMigrationsHistory` | **47 tables**, **8 applied migrations**, no migration added |

The integration suite is unchanged in number **on purpose**: this wave adds a client composition of reads that already
existed, and it adds no route. The two new client methods were exercised against the live host (§ *Host facts*) as well as by
unit facts over their paths.

### No component system: the grid is a projection and a table (`DEC-089`)

The wave's first question was `DEC-061`'s open procurement decision, and the answer is **no package**. The four workbenches
are composed from the components `WAVE-1.6`/`WAVE-1.18`/`WAVE-1.19` already delivered plus hand-written Razor and the existing
stylesheet. The published file count is the evidence that nothing was added: **232 files before and 232 files after** — the
growth is 211 907 B of assembly code, not a second visual system.

`PiqChartBundleTrimTests` is untouched and passes, because no client reference changed.

### The workbench is read-only, and says so (`DEC-090`)

`WI-0040`'s acceptance criterion was amended, not stretched: analysts **monitor and challenge** from recorded facts, and
authoring is **`WI-0112`**. Every control on the four pages is a link, the drawer button, the screening filter/sort or the
memory search form; no control edits a recorded fact, and each page that could have offered an editor states why it does
not. That is the difference between a read-only workbench and a form that fails on submit.

### What each workbench binds

| Workbench | Route | Reads | Projection |
| :--- | :--- | :--- | :--- |
| 1 — living thesis & expectations | `/workbench/thesis/{id}` | `/api/opportunities/{id}`, `/api/thesis/{id}`, `…/expectations`, `/api/events/metadata`, `…/recalibrations`, `/api/notifications` | `PiqAssumptionBoard`, `PiqExpectationPanel` |
| 2 — screening | `/workbench/screening` | `/api/opportunities?skip=&take=` (one page) + one `…/metrics/dimensions` on demand | `PiqScreeningGrid` |
| 3 — risk & volatility | `/workbench/risk/{id}` | `/api/thesis/{id}`, `…/option-chain`, `…/expectations` | `PiqOptionChainTable`, `PiqRiskInventory` |
| 4 — memory & analogues | `/workbench/memory` | `/api/memory/search`, `/api/memory/records/{id}` | `PiqMemorySearch` |

**Workbench 1** renders the recorded statement, lifecycle and available transitions, the recorded health assessment's
counts and fingerprint, one meter per recorded assumption, the recorded expectation scenario, and the merged
event/recalibration/notification timeline. **Workbench 2** renders one recorded page with its recorded columns only, filters
on the four recorded text columns, orders on one recorded column with a deterministic tie-break, and reads **one** live
scorecard for the row the analyst chooses — the grid never fans out (`DEC-093`). **Workbench 3** inventories the three
recorded risk domains (0–3), prints the recorded chain's Greeks, and draws the recorded bands; it names what it cannot draw:
no stress run, no correlation, no live Greeks, no ingested chain. **Workbench 4** searches the `tsvector` index through the
existing route and can read one record's metadata and evidence fingerprints.

### The scenario panel is the recorded assessment (`DEC-092`)

The bull/base/bear section is not a builder. `PiqExpectationPanel.From` returns a scenario **only** when the platform
recorded the assessment as assessable *and* all three bands are present; otherwise it returns `null` and the page prints the
platform's own rationale and the recorded counts. There is no slider, no interpolation and no zero band: an absent band is an
absence (`DEC-042`, `DEC-044`).

### The snippet is text, never markup (`DEC-094`)

`PiqMemorySearch.PlainSnippet` removes the `<mark>` delimiters the route uses for its highlight and decodes the five XML
entities **in one pass**, so `&amp;lt;` becomes `&lt;` rather than `<`. A record whose narrative mentions `<script>` is
rendered by Razor as text. The ranking is the platform's and the projection re-sorts nothing. The live host answered
`/api/memory/search?q=forecast%20variance&take=10` with 10 hits whose first was a `MemoryRecord` at rank **0.991**.

### 54 new unit facts

| File | Facts | What they pin |
| :--- | :--- | :--- |
| `PiqWorkbenchPayloadTests` | **27** (20 facts + one 7-case theory) | one meter per recorded assumption in route order; the tone is the recorded confidence through `PiqScoreScale` (74/75 and 49/50 fall either side); an unevaluated assumption is `Unknown`, not `Critical`, even at a stored 95; groups follow the platform vocabulary order and an unknown status keeps its text; group counts sum to the meter count; no assessment / not assessable / a missing band all produce **no** scenario rather than a zero; the recorded bands and fingerprint travel unchanged; the chain keeps the route order and counts calls/puts/expirations/strikes, with an unknown type counted in neither; every Greek travels unchanged; the risk inventory counts 0, 1 and 3 domains and an empty chain with a note counts as nothing recorded |
| `PiqExplorerPayloadTests` | **24** | one row per recorded opportunity in the route's order with every value recorded; the lifecycle travels as its name; a blank filter keeps every row; the filter is case-insensitive over the four recorded text columns and requires all tokens; no match returns nothing rather than the page; sorts are ascending, total, tie-broken on symbol then identifier, and never drop or duplicate a row; `DefaultPageSize` is 50; the memory projection keeps the served ranking order, strips `<mark>` case-insensitively, decodes entities once (no double decode into markup), keeps `<script>` as text, labels two sources and three kinds, and keeps an absent opportunity absent |
| `PiqApiClientTests` | **3** | `/api/memory/search?q=…&take=…&opportunityId=…&kind=…`, the unscoped search (`take=20`, no scope parameters), and `/api/memory/records/{id}` with its metadata and fingerprints |

The seven-case theory is the threshold test: `PiqScoreScale` is the *only* table the meters consult.

### Host facts

Development, client at `http://localhost:5002` (Debug, dev server) and API at `http://localhost:5100` (`analyst`):

| Check | Result |
| :--- | :--- |
| `/workbench/screening` (deep link) | **200** |
| `/workbench/memory` (deep link) | **200** |
| `/workbench/thesis/{id}` (deep link) | **200** |
| `/workbench/risk/{id}` (deep link) | **200** |
| `/dashboard/{id}`, `/thesis-map/{id}`, `/surfaces/{id}` | **200** each (the earlier pages are unchanged) |
| `GET /css/app.css` | **200 · 23 221 B**, and the served text contains `.piq-meter-fill` and `tr.is-selected` |
| `GET /js/piq-mermaid.js`, `/js/vendor/mermaid.min.js` | **200 · 9 213 B**, **200 · 5 537 838 B** (untouched) |
| The shell's script tags | **two** (`lightweight-charts`, the Blazor runtime) — no Mermaid tag; the engine still appears only as an import-map name, as `WAVE-1.19` recorded |
| `GET /api/memory/search?q=forecast%20variance&take=10` | **200**, 10 ranked hits, first hit `MemoryRecord` rank **0.991** |
| `GET /api/memory/records/{referenceId}` | **200**, kind `OutcomeNarrative`, 1 evidence fingerprint, **no `narrative` field** (`WI-0115`) |
| `GET /api/opportunities?skip=0&take=3` | **200** with `totalCount: 0` — the integration suite's cleanup leaves the system of record empty, so the grid's named absence is what a live host currently renders |

The API was started with the Windows Event Log provider filtered out (`Logging__EventLog__LogLevel__Default=None`): the
sandbox denies the Event Log source write, and without the filter the host aborts at the first log line
(`Win32Exception (5)`). That is an environment note, not a product defect.

### Client publish and secret scan

Published with `dotnet publish src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj -c Release -o .tmp/piqclient-w120`, measured as
**all files under `<publish>\wwwroot`, including `.br`/`.gz`** (`WAVE-1.21`'s method):

| Measure | `WAVE-1.19` | `WAVE-1.20` | Delta |
| :--- | :--- | :--- | :--- |
| Files | **232** | **232** | **0** — no package, no new asset |
| Bytes | **45 840 825** | **46 052 732** (43.92 MB) | **+211 907 B** (+0.20 MB), the four pages and the stylesheet in the assemblies |

Secret scan over the whole publish: **232 files**, the **9** non-trivial `.env` values, **0 hits**. Nothing in the bundle
carries a credential; the memory workbench keeps the application token in memory, exactly as every other page does.

### Limits

* **No browser instrument** (`WI-0096`). "The workbenches render" is build + unit + host evidence (`DEC-091`), stated as
  such for the third wave running. The four pages have no rendered-output assertion.
* **The workbench cannot write** (`DEC-090`, `WI-0112`). Authoring a thesis, an assumption or a scenario needs a route, a
  capability, an audit row and the deployed-client credential story (`WI-0097`).
* **The screening grid is not a screening engine** (`DEC-093`). It finds a recorded row; the seven sub-scores are a live
  read for one row. A sub-score column would be a read-shape change on the platform, not a client change.
* **The catalogue viewer is a named absence** (`WI-0113`). No route serves `Edam.Data.Catalog` documents.
* **A memory record's narrative is not served** (`WI-0115`). The record read carries metadata and fingerprints; the body
  that was written down and indexed is not returned by any route.
* **The system of record was empty during the host checks.** The integration suite seeds and cleans its own data, so the live
  pages rendered their absence states; the populated path is evidenced by the projections' unit facts and the routes'
  integration facts.

---

## WAVE-2.1..2.2 · Work Items `WI-0116` – `WI-0126` (validated 2026-11-26)

**Session**: `Session: Stage-2-Wave-2.1..2.2` — grouped range of 2 waves (`WAVE-2.1` bus, `WAVE-2.2` collaboration
pipelines), authorized by `DEC-095`. **Environment**: .NET SDK **11.0.100** (`DEC-077`) · Windows · `PIQ.slnx` · compose
group with `rabbitmq:4.1.8-alpine` healthy on 5672.

### Build gate

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **Build succeeded — 0 warnings, 0 errors** |
| `dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug` | 0 warnings, 0 errors |
| `dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug` | 0 warnings, 0 errors |

### Test gate

| Suite | Before | After | Delta |
| :--- | :--- | :--- | :--- |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | 529 passed / 0 failed | **570 passed / 0 failed** | **+41** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | 121 passed / 0 failed | **125 passed / 0 failed** | **+4** |
| Total | 650 | **695 passed, 0 failed, 0 skipped** | +45 |

The eight pre-existing agent test files are unchanged and green: the deterministic in-process path still runs with no
broker.

### Container and secret gate

| Check | Result |
| :--- | :--- |
| `docker compose up -d` | `piq-postgres` healthy, `piq-catalog-mssql` healthy, **`piq-rabbitmq` healthy** (5672) |
| Broker users/vhost | user `piq` (administrator) on vhost `piq`; credentials only in the git-ignored `.env` |
| `compose.yaml` image | **`rabbitmq:4.1.8-alpine`**, exact patch; healthcheck `rabbitmq-diagnostics -q ping`; volume `piq_rabbitmq` |
| `.env.example` | carries `RABBITMQ_DEFAULT_USER` / `RABBITMQ_DEFAULT_PASS` / `RABBITMQ_DEFAULT_VHOST` with **placeholders only** |
| Client publish | **232 files / 46 052 928 B (43.92 MB)**; file count unchanged, no client package added this wave |
| Secret scan over the publish | **232 files × 10 non-trivial `.env` values → 0 hits** (the RabbitMQ password included) |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0116` | Contract, options, bounded ledger and in-process adapter exist; no broker package in `PIQ.AgentEngine`; duplicate admitted once; unknown transport fails with a named error | `src/PIQ.AgentEngine/Bus/` (`IAgentMessageBus`, `AgentBusOptions`, `AgentMessageLedger`, `InProcessAgentMessageBus`). **18 cases** in `AgentMessageBusTests`: request delivery, replies queued on the replies queue and not the inbox, duplicate admitted once, ledger eviction at capacity, zero-capacity refusal, transport parse/default theory (6), unknown transport message, queue naming per role/kind, unusable bus values theory (4), in-process state. `PIQ.AgentEngine.csproj` lists no broker package |
| `WI-0117` | MassTransit 8.5.7 pinned with licence recorded; broker types only in the transport project; codec round-trips every field and refuses a tampered id, unknown role, unknown version; disposal stops the bus | `src/PIQ.Messaging.RabbitMq/` (`MassTransitAgentMessageBus`, `AgentBusWireEnvelope`, `AgentBusWireCodec`, `RabbitMqBusOptions`, registration); `PIQ.AgentEngine.csproj` and `PIQ.Application` reference no MassTransit type (only `PIQ.Messaging.RabbitMq` does). **9 cases** in `AgentBusWireCodecTests`: request/reply round trip, roles and kinds as names, tampered identity, numeric role name, unknown version, self-addressed message, response without text, and the envelope's closed property set. `DEC-096` quotes the licence from the package manifests |
| `WI-0118` | Broker in the container group with a pinned image, healthcheck and credentials only in `.env`; runbook documented | `compose.yaml` (`rabbitmq`, `piq_rabbitmq`, port 5672, healthcheck), `.env.example`, `docs/architecture/PIQ-04-Container-Environment.md` §1–§3, this session's `docker compose ps` above; secret scan 0 hits |
| `WI-0119` | Duplicate recognised; full subscription applies backpressure; disposal completes subscriptions; limits recorded | Ledger and both transports share `AgentMessageLedger`; duplicate facts in `AgentMessageBusTests` (in-process) and `RabbitMqAgentBusHostTests.TheSameEnvelopeDeliveredTwiceIsAdmittedOnceOverTheBroker` (broker); bounded channel with `BoundedChannelFullMode.Wait` in both transports; `DisposeAsync` completes the channels and stops the bus; `DEC-097` and `PIQ-02-Agent-Message-Bus.md` §6 record the limits |
| `WI-0120` | One broker round trip proven with one audit row and the guardrail intact; broker absent fails loudly | `RabbitMqAgentBusHostTests.ARequestCrossesTheBrokerAndComesBackAsARecordedTurn` **passed**: request published → consumed → executed → reply published → consumed, correlation/evidence/text/fingerprint preserved, exactly one `AgentTurnRecord` for the correlation, and the same host refuses `Analytics.Execute` while its toolbox is the five read tools. `ABusWithoutABrokerSaysWhatToRunRatherThanPassingSilently` proves the named `docker compose up -d` / `RABBITMQ_DEFAULT_*` reason |
| `WI-0121` | `501` detail names the real gap; startup log reports transport without a credential | `Program.cs` detail names `WI-0092`/`WI-0095`/`WI-0091` and no `WI-0031`/`WI-0032`; `SecurityPipelineTests.ExecuteAgent_WithAgentExecuteCapability_PassesAuthorization` asserts the detail (`501` + `WI-0092`/`WI-0095`/`WI-0091`, no stale ids); startup log reports transport, queue prefix, duplicate window and lazy-connect state |
| `WI-0122` | The pump runs one role's bus inbox through the executor and publishes the reply; no hosted service; cancellation ends it | `AgentBusTurnPump`; **2 cases** in `AgentBusTurnPumpTests` (one request → one audit row + one reply with preserved fingerprints; a cancelled token ends the pump). `DEC-100` records that `WI-0092`/`WI-0095`/`WI-0091` stay `PROPOSED` and no hosted service is registered |
| `WI-0123` | Request/participant/outcome contracts validate their inputs and fingerprint content without a clock; no write field | `AgentCollaborationRequest`, `AgentCollaborationParticipant`, `AgentCollaborationOutcome`; **8 cases** across `AgentCollaborationTests`: one participant refused, initiator among participants refused, repeated participant refused, blank evidence refused, more than two rounds refused, quorum above the participant count refused, participants sorted, outcome fingerprint stable/changed with content. No field can carry a score, stance, target or order |
| `WI-0124` | Two rounds: grounded answers accepted, ungrounded/missing challenged once, statuses `Consensus`/`QuorumOnly`/`NoQuorum`, no prose parsed | `AgentCollaborationCoordinator`; facts `TwoRolesThatAnswerAboutTheRecordedEvidenceReachConsensus` (round 1), `AnUngroundedAnswerIsChallengedOnceAndRecoveryEndsInConsensus` (round 2 recovery), `AnAnswerThatNeverGroundsDecidesTheOutcomeByTheQuorum` theory (2 cases: `QuorumOnly` at quorum 1, `NoQuorum` at quorum 2), plus the protocol's bounds. `DEC-101` records the rule |
| `WI-0125` | Every completed negotiation writes one outcome; a cancelled one is not recorded; the row carries status, rounds, grounding and fingerprint | `IAgentCollaborationAuditSink` + `InMemoryAgentCollaborationAuditSink`, registered once in `AddPiqAgentEngine`; consensus and quorum facts assert exactly one recorded outcome; `ACancelledNegotiationIsNotRecordedAsAnOutcome` asserts zero outcomes and zero turn rows |
| `WI-0126` | Broker end to end with two pumps; in-process path still works; correlation on every turn row | `RabbitMqAgentBusHostTests.ATwoRoleNegotiationReachesConsensusOverTheBroker` **passed**: two pumps, `Consensus`, two completed turn rows for the correlation, one recorded outcome. The unit facts run the same protocol over the in-process bus; the eight pre-existing agent files are unchanged and green |

### Broker facts (measured)

| Fact | Result |
| :--- | :--- |
| Round trip through the compose broker | **passed** — request and reply preserved (`MessageId`, `CorrelationId`, `EvidenceFingerprint`, `Fingerprint`) |
| Audit row on the bus path | **1** completed `AgentTurnRecord` for the correlation; role `ThesisGuardian`, sender `OpportunityAnalyst` |
| Guardrail on the bus host | `Analytics.Execute` **refused** with `Analytics determine facts`; `IAgentToolbox.ToolNames` = the five read tools |
| Redelivery of one envelope | **admitted once** over the broker; the second read times out with no message |
| Two-role negotiation | **`Consensus`**, 2 participants grounded, 2 round-one replies, 1 recorded outcome, 2 turn rows |
| Broker absent (port 5679, 1 s bound) | `InvalidOperationException` naming `docker compose up -d` and `RABBITMQ_DEFAULT_*`; `IsStarted == false`; a reason is reported |
| Queue state after the run | the 16 `piq.agent.tests.*` queues exist, **all with 0 messages** |
| Transport constraint | durable, non-exclusive, non-auto-delete is the only topology MassTransit 8.5.7 + RabbitMQ.Client 7.2.0 can declare on the send path; non-durable/auto-delete/exclusive endpoints fail every later send with `ObjectDisposedException: SemaphoreSlim` (bisected in a throwaway host, recorded in `PIQ-02-Agent-Message-Bus.md` §11) |

### 41 new unit facts

| File | Cases | What they pin |
| :--- | :--- | :--- |
| `AgentMessageBusTests` | **18** | publish/subscribe both kinds over the in-process bus; replies never land on an inbox; duplicate `MessageId` admitted once; bounded ledger eviction; transport parse/default theory; unknown transport is a named defect; queue naming; options bounds theory; in-process availability |
| `AgentBusWireCodecTests` | **9** | every envelope field survives the wire; roles/kinds as names; tampered identity refused; numeric role refused; unknown version refused; self-addressed message refused; response without text refused; the envelope's public property set is the documented closed set |
| `AgentBusTurnPumpTests` | **2** | one bus request → one audit row + one reply with preserved fingerprints; cancellation ends the pump |
| `AgentCollaborationTests` | **12** | consensus in one round; round-two recovery; `QuorumOnly`/`NoQuorum`; cancellation records nothing; fingerprint stability/content; participant sorting; six validation failures |

### Limits

* **No hosted loop.** `WI-0092` (hosted turn loop), `WI-0095` (durable turns) and `WI-0091` (rate budget) remain
  `PROPOSED`; `POST /api/agents/execute` is still `501` with the true reason.
* **At-least-once, not exactly-once.** Beyond the 4 096-entry per-process window, a redelivery runs again and writes a
  second audit row with the same correlation. No distributed idempotency store ships.
* **Durable queues only.** Non-durable/auto-delete/exclusive receive endpoints are unusable with the pinned transport
  (`PIQ-02-Agent-Message-Bus.md` §11); the test host reuses a fixed namespace and consumes what it publishes.
* **Consensus is evidence grounding, not agreement.** A semantic stance needs a structured-output runtime (`DEC-046`).
* **A participant's prose is recorded, never parsed.** No route and no score depends on the negotiation outcome.
* **Discovered, not executed: `WI-0127`.** The integration host's `PIQ:Scheduling:Enabled=false` override is composed
  after `AddPiqScheduling` reads configuration at registration, so a test host still starts Hangfire (observed during the
  filtered bus run). Pre-existing and outside this wave; logged `PROPOSED`.

## WAVE-2.3..2.4 · Work Items `WI-0128` – `WI-0135` (validated 2026-11-26)

**Session**: `Session: Stage-2-Wave-2.3..2.4` — grouped range of 2 waves (`WAVE-2.3` Historical Backtesting Engine,
`WAVE-2.4` Multi-Domain Portfolio Risk Analytics), opened on the human lead's direction (`DEC-102`). **Environment**: .NET
SDK **11.0.100** (`DEC-077`) · Windows · `PIQ.slnx` · compose group with `postgres` 5432, `catalog-mssql` 1434 and
`rabbitmq` 5672 healthy · host SQL Server `PIQ_SystemOfRecord`.

### Build gate

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **Build succeeded — 0 warnings, 0 errors** |
| `dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug` | 0 warnings, 0 errors |
| `dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug` | 0 warnings, 0 errors |

### Test gate

| Suite | Before | After | Delta |
| :--- | :--- | :--- | :--- |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | 570 passed / 0 failed | **614 passed / 0 failed** | **+44** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | 125 passed / 0 failed | **138 passed / 0 failed** | **+13** |
| Total | 695 | **752 passed, 0 failed, 0 skipped** | +57 |

The integration suite ran against the compose group and the host SQL Server; the 13 new facts seed their own recorded
opportunities through `ICanonicalIngestionService` and remove them in `finally`.

### Container, bundle and secret gate

| Check | Result |
| :--- | :--- |
| `docker compose ps` | `piq-postgres` healthy, `piq-catalog-mssql` healthy, **`piq-rabbitmq` healthy** |
| Client publish (`dotnet publish src/PIQ.Client.Wasm -c Release`) | **232 `wwwroot` files / 46 151 102 B (44.01 MB)**; published directory 236 files / 46 743 849 B. File count **unchanged** — no client page and no package — and **+98 174 B** over the hand-over, which is the `PIQ.Domain` assembly the bundle carries (`WI-0101`) |
| Secret scan over the publish | **236 files × 10 non-trivial `.env` values → 0 hits** (`wwwroot`: 232 files × 10 → 0 hits) |
| Schema | **47 tables / 8 applied migrations** — none added |
| New routes | **4** — backtest, correlation, sector concentration, option exposure — and **0** new packages |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0128` | The rule set validates its windows with a named reason; every trade names its signal and execution sessions; the result carries coverage and a fingerprint; no forecast field exists | `src/PIQ.Domain/Analytics/BacktestRuleSet.cs`, `RecordedBacktest.cs`. **5 cases**: the labelled default (`MA-20/MA-50 long-only crossover`, 50 sessions needed) and the four refusals (fast < 2, fast = slow, fast > slow, slow > 200), `Create` throwing the same reason. The contracts' property sets contain no score, target, rating or recommendation |
| `WI-0129` | No trade executes at or before its signal; an open trade has no exit or return and no ratio includes it; the statistics are exact; empty and short histories are named; the fingerprint is stable and changes with a close | `src/PIQ.Domain/Analytics/BacktestEngine.cs`. **12 cases**: the next-open fixture (signal on session 2, entry at session 3's open 13.5, exit 12.5, −7.4074%), a last-session signal opening nothing, an open trade excluded from every ratio, the exact −75% compounded / 75% drawdown fixture, coverage 13 sessions / 12 days / 11 evaluated, `NoBarsNote`, the short-history note, a flat series, fingerprint stability and change, per-trade fingerprints, the no-look-ahead invariant over 12+ crossings, and the truncation note |
| `WI-0130` | The whole recorded history is read under a bound; the route serves the result under `Analytics.Execute`; `400` names an invalid rule set, `404` an unknown opportunity, `200` an empty history with its note | `IOpportunityBarRepository.ReadAllAsync` + `OpportunityBarRepository.MaximumHistorySessions = 6000`; `BacktestService`; `Endpoints/BacktestEndpoints.cs`. **5 integration facts**: 32 recorded sessions → 30 evaluated, trades present, every entry/exit strictly after its signal, identical fingerprint on a second call; `fast=50&slow=20` → **400** naming the fast window; bars removed → **200** + `BacktestEngine.NoBarsNote`; unknown id → **404**; no token → **401** |
| `WI-0131` | The analytic is proved over the system of record, not only in memory | 17 unit cases over the pure engine + 5 integration facts seeded through the ingestion path; the 125 pre-existing integration facts still pass |
| `WI-0132` | Pearson over aligned daily returns; a pair below the 20-session floor is absent with a reason; off-diagonal only; members sorted; a constant series has no coefficient; the fingerprint is stable and content-derived; missing ids reported; cohort of one refused; `Risk.Execute` required | `src/PIQ.Domain/Analytics/CorrelationMatrix.cs` (**9 cases**: 1.0000 identical, −1.0000 opposite returns, absent pair at 9 sessions naming the floor, session alignment with a skipped date → 28 sessions, off-diagonal ordinal pairs, single member, constant series, fingerprint stability and change, the bounds). `CorrelationService` + route; **4 integration facts** (matrix over a 3-member cohort with a 1.0000 pair, missing id reported, cohort of one → **400**, analyst → **403**) |
| `WI-0133` | Recorded sectors grouped and weighted on a stated basis; a group exactly at the limit does not breach; unclassified counted and able to breach; nothing dropped; empty cohort named; limit clamped and reported; fingerprint stable and content-derived | `src/PIQ.Domain/Analytics/SectorConcentration.cs` (**10 cases**: 50/25/25 against a 30% limit with one breach, the unclassified group breaching and no member dropped, the 25% boundary, the clamp −10/0/500 → 1/1/100, the empty cohort, the stated basis, fingerprint stability and change, ordering). `SectorConcentrationService` + route; **2 integration facts**: Technology 66.6667 / Energy 33.3333 at limit 50 → **1** breach; a member with no recorded sector → **Unclassified 33.3333**, `IsClassified = false` |
| `WI-0134` | Each bucket sums recorded Greek × recorded open interest; an unrecognised type is counted not dropped; an empty chain is a named absence; a zero-open-interest chain says why; the fingerprint ignores order and changes with a Greek; expirations oldest first; the basis says no position is recorded | `src/PIQ.Domain/Analytics/OptionChainExposure.cs` (**8 cases**: calls 17 / puts −6 delta over 60 open interest, the `Strangle` bucket, `NoContractsNote`, `NoOpenInterestNote`, the exact ×open-interest arithmetic, the basis text, order-independent fingerprint, expirations). `OptionExposureService` + route; **2 integration facts**: a seeded 3-contract chain → 17 / −6 / 60 and the basis text; an empty chain → the named absence |
| `WI-0135` | The group's analytics are proved over the real system of record | 27 unit cases (9 + 10 + 8) and 8 integration facts; the sector fixtures ingest a Yahoo **ticker-profile** payload so the concentration groups a sector the write path recorded; `OptionContracts` rows are appended directly because no ingestion path exists (`WI-0138`) |

### The measured data answer

| Measurement | Value |
| :--- | :--- |
| The backtest fixture's recorded window | **32 sessions over 31 calendar days** (two aggregate bars plus 30 ingested) |
| Sessions that could carry a signal at `MA-2/MA-3` | **30** |
| The platform's claim about "10+ years" | **none** — the result reports the coverage it read; `WI-0136` is the bulk-history decision |
| A pair's correlation floor | **20** aligned return-bearing sessions; below it the pair is `null` with a reason |
| A risk cohort's bounds | **2 … 10** distinct opportunity ids |
| The concentration's default limit | **25%**, clamped to 1 … 100, on an **equal-weight** basis |
| The exposure's weight | recorded **open interest**; no position, quantity or notional is recorded |

### 44 new unit facts

| File | Cases | What they pin |
| :--- | :--- | :--- |
| `BacktestEngineTests` | **17** | the labelled rule set and four refusals; next-open execution separated from the signal close; a last-session signal opening nothing; an open trade excluded from every ratio; the exact two-loss statistics; coverage; empty, short, flat and truncated histories; fingerprint stability and change; per-trade fingerprints; the no-look-ahead invariant across many crossings |
| `CorrelationMatrixCalculatorTests` | **9** | perfect and inverse correlation; the 20-session floor; alignment by session rather than position; ordinal members and off-diagonal pairs only; a single member; a constant series; fingerprint stability and change; the bounds |
| `SectorConcentrationCalculatorTests` | **10** | equal-weight shares and the breach; the unclassified group; the exact-limit boundary; the clamp theory (3); the empty cohort; the stated basis; fingerprint stability and change; slice ordering |
| `OptionChainExposureCalculatorTests` | **8** | separate call/put sums; the unclassified bucket; the empty chain; the zero-open-interest chain; Greek × open interest; the basis text; order-independent fingerprint; expiration ordering |

### Limits

* **No bulk historical data.** The platform evaluates the `TradeBars` rows it recorded and reports the coverage; the
  6 000-session read ceiling is the only expansion, and "10+ years" is **`WI-0136`** (`PROPOSED`), a data-source decision.
* **One rule set.** A moving-average crossover, long only, fully invested, no cost, no borrowing and no benchmark. A second
  strategy is a new recorded parameter set plus a decision (`DEC-103`).
* **A backtest is not a forecast.** The result replays the recorded window; no field is a rating, a target or a
  recommendation (`AGENTS.md` §1, §4).
* **No portfolio and no position.** `WAVE-2.4` serves **cohort** analytics: equal-weight concentration, a chain's
  open-interest-weighted Greeks. A recorded portfolio is **`WI-0137`** (`PROPOSED`), a `Significant` change with its own
  migration and write path (`DEC-106`).
* **No options ingestion.** `OptionContracts` still has no connector writer, so a production chain is empty and the
  exposure is a named absence; the integration suite appends rows directly (`WI-0138`, `PROPOSED`).
* **No screen.** The four routes have no page; a risk surface is **`WI-0139`** (`PROPOSED`), behind `WI-0114` and
  `WI-0096` (`DEC-108`).
* **The correlation matrix has no diagonal and no claim.** Off-diagonal pairs only, a 20-session floor, and the sessions
  used are served so a reader can judge the cell (`DEC-107`).
* **`WI-0104` is not consumed.** A simulated distribution or a recorded decline remains `PROPOSED`; `WAVE-2.4` declined to
  simulate one (`DEC-106`).
* **The bundle grew by 98 174 B** with no client change: the `PIQ.Domain` assembly the bundle carries (`WI-0101`) gained the
  new analytics types. The file count is unchanged.

## WAVE-3.1..3.2 · Work Items `WI-0140` – `WI-0148` (validated 2026-11-26)

**Session**: `Session: Stage-3-Wave-3.1..3.2` — grouped range of 2 waves (`WAVE-3.1` Statistical Machine Learning Engine,
`WAVE-3.2` Automated Strategy Calibration Engine), opened on the human lead's Level-1 direction "approved. go" and recorded
as `DEC-110`. **Environment**: .NET SDK **11.0.100** (`DEC-077`) · Windows · `PIQ.slnx` · compose group with `postgres`
5432, `catalog-mssql` 1434 and `rabbitmq` 5672 healthy · host SQL Server `PIQ_SystemOfRecord`.

### Build gate

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **Build succeeded — 0 warnings, 0 errors** |
| `dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug` | 0 warnings, 0 errors |
| `dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug` | 0 warnings, 0 errors |

### Test gate

| Suite | Before | After | Delta |
| :--- | :--- | :--- | :--- |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | 614 passed / 0 failed | **639 passed / 0 failed** | **+25** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | 138 passed / 0 failed | **146 passed / 0 failed** | **+8** |
| Total | 752 | **785 passed, 0 failed, 0 skipped** | +33 |

The integration suite ran against the compose group and the host SQL Server; the 8 new facts seed their own recorded
opportunities through `ICanonicalIngestionService` and remove them in `finally`.

### Container, bundle and secret gate

| Check | Result |
| :--- | :--- |
| `docker compose ps` | `piq-postgres` healthy, `piq-catalog-mssql` healthy, **`piq-rabbitmq` healthy** |
| Client publish (`dotnet publish src/PIQ.Client.Wasm -c Release`) | **232 `wwwroot` files / 46 283 129 B (44.14 MB)**; published directory 236 files / 46 875 876 B. File count **unchanged** — no client page and no package — and **+132 027 B** over the hand-over, which is the `PIQ.Domain` assembly the bundle carries: the four new analytics types (`WI-0101`) |
| Secret scan over the publish | **236 files × 10 non-trivial `.env` values → 0 hits** |
| Schema | **47 tables / 8 applied migrations** — none added |
| New routes | **3** — the risk model, the analogue search and the MOIF calibration proposal — and **0** new packages |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0140` | The training set is built from recorded windows only, with the documented band, a forward window that never overlaps its feature window, and a named absence per member that cannot contribute a row | `src/PIQ.Domain/Analytics/ModelTrainingSet.cs`. **5 cases**: a 3-session member contributes an absence naming the 9 sessions it would need; 20 sessions at a 5/3 window leave 12 rows, the oldest window start and the newest window end are reported, `TargetStart > WindowEnd` and the outcome spans exactly 3 sessions; the features are the window's own volatility, drawdown and momentum (a monotone rise has zero drawdown, a flat series has all three at zero); the projection is the last window and carries no outcome; the band refuses 4/121/1/61 |
| `WI-0141` | The fit is the platform's own closed-form ridge, deterministic, judged on a hold-out that begins after every training outcome ends, with the baseline error served beside it | `src/PIQ.Domain/Analytics/RidgeRegression.cs`, `RiskModelEvaluation.cs`. **7 cases**: an exact recorded relationship is recovered (hold-out MAE < 0.5 points, baseline far behind); the split satisfies `TrainingEndsBy < HoldOutStartsOn` with the overlapping rows embargoed and `training + hold-out + embargoed = rows`; 12 rows is a named absence naming both floors; the same rows reproduce coefficients and fingerprint (a different fixture does not); the bands are ordered by the model's own estimate and sum to the hold-out; an empty design and a negative penalty are refused; a constant feature is floored rather than dividing by zero |
| `WI-0142` | The route serves the coverage, split, coefficients, errors, bands and one estimate per member with the error beside it; `400` names a bad window; `403`/`401` are the vocabulary's | `src/PIQ.Application/Analytics/RiskModelService.cs`, `src/PIQ.WebAPI/Endpoints/RiskModelEndpoints.cs`. **3 integration facts**: two 40-session members → `isAssessable`, coverage 2/2, split invariant read back from the response, 3 coefficients, 2 estimates each carrying `holdOutMeanAbsoluteError`, note naming "not a forecast of price", identical fingerprint on a second call; a 2-bar record → `isAssessable = false` naming `supports 0 window(s)` with one absence per member; an unknown id reported in `missingOpportunityIds`; the analyst `403`, a tokenless caller `401` |
| `WI-0143` | No analogue overlaps the window it is compared to, neighbours are ordered by distance and carry their recorded outcomes, the count is bounded, and a short series is a named absence | `AnalogueDiscoveryTests` **5 cases** + **1 integration fact**: 40 sessions at a 5/2 window → every analogue ends before the asked-about window starts and its outcome ends after it; the repeating cycle fixture finds a zero-distance analogue; 4 sessions is an absence naming the 14 it needs; the same record reproduces the same analogues and fingerprint; `count=99` is clamped to 10. Over the real store: 4 analogues, distances ascending, the note saying "not a forecast" |
| `WI-0144` | The engine is proved over the real system of record, not only in memory | 17 unit cases (5 + 7 + 5) and 5 integration facts; the 138 pre-existing integration facts still pass |
| `WI-0145` | The weights are a named, fingerprinted contract; the composite reports the version it used; a set outside the band or the sum is refused; baseline scores do not change | `src/PIQ.Domain/Analytics/MoifWeightSet.cs`, `MoifCompositeCalculator.Compute(context, weights)`. **3 cases** in `MoifCalibrationTests`: the baseline is `MOIF-W1`, sums to 1, hashes stably and advances to `MOIF-W2`; a set of seven 0.10s, a 0.50 outside the band and a two-element set are refused; the composite names its version, the contract fingerprint moves with the weights and the evidence fingerprint does not. The baseline path is the same arithmetic, so `MoifCompositeCalculatorTests` is unchanged and passing |
| `WI-0146` | The proposal moves at most two points from the weakest to the strongest dimension, keeps the band and the sum, and refuses a thin, flat or banded record with its counts | `src/PIQ.Domain/Analytics/MoifCalibrationCalculator.cs`. **7 cases**: 8 pairs with a rising and a falling dimension → exactly 2 changes at ±2.00 points, `0.10 → 0.12` and `0.25 → 0.23`, the other five untouched, the sum exactly 1, 7 diagnostics of which 2 carry a coefficient; 7 pairs refused naming the floor; a flat record refused for having fewer than two measurable dimensions; a dimension already on the 0.05 floor refused for having no room inside the band; the same pairs reproduce the same proposal and fingerprint |
| `WI-0147` | The loop records a proposal in the memory and nothing else; a refusal is not recorded; the analyst may not write it | `src/PIQ.Application/Analytics/MoifCalibrationService.cs`, `src/PIQ.WebAPI/Endpoints/RiskModelEndpoints.cs`. **3 integration facts**: 8 seeded opportunities (40 bars and reported statements each, one recorded forecast and outcome each, one stored assessment each) → `pairCount = 8`, 7 diagnostics, `MOIF-W1 → MOIF-W2`, `isProposed`, a recorded `memoryRecordId`, every change exactly ±2.00 points, and the memory holds a `MOIF-WEIGHTS` lesson; a cohort with no recorded outcome → `holds 0 outcome pair(s)` refused, `isRecorded = false`, `recordReason` naming that a refusal is not a lesson; the analyst `403` (no `Thesis.Modify`), a tokenless caller `401` |
| `WI-0148` | Running the loop changes no stored score, and no route applies a weight | `MoifCalibrationRouteTests` reads the three stored composite scores of all eight members **before and after** the proposal and asserts they are identical; the host's route table has no calibration apply route; `MoifWeightSet.NextVersion` is the only proposal-side naming and the constants in force are still `MOIF-W1` |

### The measured data answer

| Measurement | Value |
| :--- | :--- |
| `TradeBars` rows in the system of record when the session opened | **0** (`Opportunities` 0, `OpportunityMetrics` 0, `ExpectationRecords` 0, `OptionContracts` 0) |
| The model fixture's recorded window | **40 sessions per member**, 2 members, at a 10/5 window/horizon |
| The fit's floors | **26** rows (18 to train, **8** to judge), hold-out **30%**, every training outcome ending **before** the hold-out's first outcome starts |
| The model's target | recorded **forward annualised volatility**, percentage points — never a price |
| The calibration loop's floors | **8** recorded outcome pairs, **2** measurable dimensions, a **0.15** coefficient spread |
| The proposal's bound | **2** points of the 0–100 score, weights kept inside **0.05 … 0.30** and summing to **1.0000** |
| The weight versions | **`MOIF-W1`** in force; the proposal would create **`MOIF-W2`**; nothing applies it |
| The bundle's growth | **+132 027 B** with no client change (the `PIQ.Domain` assembly, `WI-0101`) |

### 25 new unit facts

| File | Cases | What they pin |
| :--- | :--- | :--- |
| `ModelTrainingSetTests` | **5** | the absent member and its counts; twelve rows from twenty sessions with the window/target invariant; volatility, drawdown and momentum measured from the window; the projection carrying no outcome; the window/horizon band |
| `RiskModelCalculatorTests` | **7** | an exact relationship recovered with the baseline behind it; the time-ordered split with the embargo and the row accounting; the thin record refused with both floors named; identical coefficients and fingerprint on the same rows; bands ordered by the model's estimate; empty design and negative penalty refused; a constant feature floored |
| `AnalogueDiscoveryTests` | **5** | no analogue overlaps the window; nearest first with the recorded outcome attached; a zero-distance analogue in a repeating cycle; the short series absence with its counts; the neighbour bound |
| `MoifCalibrationTests` | **7** | the baseline contract and its fingerprint; the band/sum refusals; the version named on the composite; the bounded two-point proposal; the pair floor; the flat record; the band refusal with no room; determinism |

### Limits

* **The model is one target and one family.** Forward volatility from three trailing features, linear, ridge-penalised. A
  second target, a second family, a package (`ML.NET`, **`WI-0149`**) or a longer history (`WI-0136`) are their own
  decisions (`DEC-111`, `DEC-112`, `DEC-113`).
* **It is not a forecast.** The served number is an estimate of risk with the hold-out error beside it; no field is a price
  target, a rating, a direction or a recommendation (`AGENTS.md` §1, §4).
* **The fingerprint is over the inputs and the artifact, not a recomputation.** The fit is deterministic on this runtime,
  but no cross-machine bit-reproducibility is claimed (`DEC-113`).
* **The analogue search reads one opportunity's own record.** It compares shapes and reports recorded outcomes; it says
  nothing about the market and does not cross opportunities (`DEC-114`).
* **The weights still change only by a reviewed contract.** No route applies a proposal; a durable applied-weights record is
  **`WI-0150`** (`PROPOSED`), a `Significant` schema change (`DEC-115`).
* **The loop's sample is a fixture.** Eight opportunities seeded by the suite satisfy the floors; the production system of
  record holds no such pairs today, so the loop answers a refusal in practice — which is the same honesty `WAVE-2.3` applied
  to a 32-session backtest.
* **A proposal leaves a lesson in the memory.** The memory has no erasure route on this surface, so each integration run
  appends one `MOIF-WEIGHTS` record; the suite's canonical deletion removes the opportunities, not the lesson.
* **No screen.** The three routes have no page; a statistical surface would follow `DEC-108`'s precedent and needs
  `WI-0114`/`WI-0096`.

---

## WAVE-3.3 · Work Items `WI-0151` – `WI-0157` (validated 2026-11-26)

*Session*: `Stage-3-Wave-3.3` — single wave, opened by `DEC-117` (the human lead's Level-1 direction: the **image-only
arm**) · *Tier*: `Significant` (`AGENTS.md` §5) · *Scope*: the API runs as a container against a containerised system
of record. **No environment was created, nothing was pushed, no migration, route, package or client file changed.**

### The gates, as numbers

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** (20.8 s) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **639 passed / 0 failed / 0 skipped** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **146 passed / 0 failed / 0 skipped** (105.5 s) |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| `dotnet ef migrations list … --context SqlServerDbContext` | **8** migrations, unchanged |
| Client publish (no source change) | **232 files / 46 283 414 B** — see the correction below |
| Image | **`piq/webapi:3.3.0`**, id `sha256:e0f6cac1aa3e80f708461b07f5e0082138bbe73bc5f6339111a68e1f7677aa9b`, **131 339 416 B** |
| Image `/app` | **103 files / 97 929 219 B** — identical to the publish output it was built from |
| Secret scan over that output | **103 files × 8 credential values → 0 hits** |

### The deployment facts `DEC-122` fixed

`pwsh -File tools/Invoke-HostedSmokeTest.ps1` (run twice; the second run printed `present`, `items=1`):

| Claim | Expected | Actual | Body / detail |
| :--- | ---: | ---: | :--- |
| `GET /health` | 200 | **200** | `{"status":"healthy","environment":"Development","service":"PIQ.WebAPI"}` |
| `GET /api/opportunities` — no credential | 401 | **401** | `title='Application token validation failed'` — the application-token checkpoint answers first |
| `GET /api/analytics/correlation?ids=…` — analyst | 403 | **403** | the analyst holds `Analytics.Execute`, not `Risk.Execute` (`DEC-109`) |
| `POST /api/security/development-token` — analyst | 200 | **200** | the development issuer is enabled (`DEC-119`) |
| seed the `SMOKE-ZZ` fixture | 0 | **0** | `seeded` on the first run, `present` on the second |
| `GET /api/opportunities?symbol=SMOKE-ZZ` — pm | 200 | **200** | `items=1 totalCount=1 symbol=SMOKE-ZZ` |

Container facts: `piq-hosted-sor` **healthy** on 1435, `piq-hosted-api` **running** on 5100→8080; the API's own log
names the environment, the bus transport, the disabled scheduler and the connector set (`docker logs piq-hosted-api`).

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0151` | An image built from this repository by one documented command, carrying the publish output and nothing else | `deploy/Dockerfile` + `tools/Build-PiqImage.ps1`: publish **103 files / 97 929 219 B** → `docker build` → `piq/webapi:3.3.0`. Inside the image: **103 files / 97 929 219 B** in `/app`, **0** `*.cs`, **0** SDKs (`dotnet --list-sdks` empty, 2 runtimes), no `.env`, `USER app` (non-root), 2 `appsettings*.json` holding **12** `${…}` placeholders |
| `WI-0152` | The hosted group starts with the development group up and the API answers on it | `docker compose -f compose.hosted.yaml up -d` → `system-of-record` **healthy**, `api` **running**; `/health` **200**; `docker compose -f compose.hosted.yaml config` resolves every `${KEY:?}` with **0** unresolved placeholders and carries **no** literal secret in the committed file |
| `WI-0153` | The hosted store is the migration's schema, applied by the operator, not at startup | `dotnet ef database update` with `PIQ_SQLSERVER_CONNECTION` applied **8** migrations to `piq-hosted-sor`; `sys.tables` **36**, `__EFMigrationsHistory` **8**; a table-by-table diff against the host instance returns exactly the **11** Hangfire tables and nothing else. No `Database.Migrate` call exists in the host |
| `WI-0154` | Four claims recorded as numbers, idempotent, failing loudly | The table above: **200 / 401 / 403 / 200**, six claims, exit 0; a second run seeded nothing (`present`, `items=1`); with the group down the script polls and exits **1** naming `/health` |
| `WI-0155` | No secret in the image | **103 files × 8 credential values → 0 hits** (the publish output the image copies byte-for-byte); `/app/.env` **absent**; `appsettings*.json` carry `${NAME}` placeholders only; the image's `/app` is the same 103 files / 97 929 219 B the scan covered |
| `WI-0156` | The runbook and the architecture record match what was run | `docs/architecture/PIQ-04-Container-Environment.md` §7 (the switch, taken) and §8 (the hosted group: first run, migration, smoke, image, secrets, what is not there); every command in §8 was executed in this session |
| `WI-0157` | The deployment changed no platform fact | Release **0/0**; unit **639/0**; integration **146/0**; migrations **8**; **no** file under `src/` or `tests/` changed (`git status`: docs, `.gitignore`, the new `deploy/`, `compose.hosted.yaml` and two `tools/` scripts only); client publish still **232 files** |

### Corrections recorded

Two claims made when the wave was planned were wrong, and the measurements are kept visible rather than quietly
fixed.

* **"The deployed database reports the same 47 tables as the gate."** It does not, and it should not. The host
  instance reports **47** because it carries **36** migration tables plus Hangfire's **11** runtime tables; a fresh
  migrated store carries the **36**. The hosted group disables the scheduler (`WI-0160`), so its store is the
  migration's schema without a job runner's — which is the stronger claim the DoD wanted ("the schema is the one the
  migrations produce"). `WI-0153`'s acceptance criterion was corrected from 47 to **36 + the diff**, and `DEC-122`'s
  consequence carries the correction.
* **"The client publish is unchanged at 46 283 129 B."** A rebuild in this session reports **46 283 414 B** — the
  same **232 files**, +285 B. No client source changed (`git status` lists none); the delta is the PDB's embedded
  output path, which follows the `-o` directory. The file count is the gate; the size is recorded with its cause.

### Limits

* **No environment exists.** No subscription, no registry push, no ingress, no TLS, no Key Vault and no tenant. The
  image is a **local** tag; the digest recorded above is the image id, not a registry digest (`DEC-121`, `WI-0158`).
* **The identity model is the development one** — the locally signed issuer and three development users — and the
  compose file, the runbook and this record all say non-production (`DEC-119`). A real tenant is `WI-0158`.
* **The system of record is a fixture.** `sa` from `.env`, a disposable volume, no backup and no production data
  (`DEC-118`). Its schema is proved; its operation is not.
* **One replica, no scheduler.** Scaling out needs `WI-0160`; Hangfire in N replicas would enqueue N copies.
* **The client has no host.** The image serves the API only; the 232-file bundle is published and not served by this
  group (`WI-0159`).
* **The base image is not hardened or scanned for CVEs.** `aspnet:10.0` is pinned by tag and resolved digest, and a
  vulnerability policy is part of `WI-0158`.
* **The fixture row is not data.** `SMOKE-ZZ` exists to prove a read returns a recorded row; its company name says
  so, and `down -v` deletes it.

---

## WAVE-3.3-Refinement · Work Items `WI-0161` – `WI-0164` (validated 2026-11-26)

*Session*: `Stage-3-Wave-3.3-Refinement` — a refinement session of its own (`AGENTS.md` §7), opened by `DEC-123` after
the human lead saw that the container ran the API only. *Scope*: the WebAssembly client joins the image and the API
serves it from the same origin (`DEC-124`). **No package, no migration, no new port, no CDN, no new service.**

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** (21.6 s) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **639 passed / 0 failed** (unchanged — the change is host behaviour) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **152 passed / 0 failed** — the 146 of the wave plus **6 new facts** |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.0`**, id `sha256:0ee9d3c4565080ef80a95bf54b0723e0a4e894b611fac49d3b7a410a4a472fab`, **157 973 174 B** |
| Image `/app` | **335 files** — **103** API + **232** `wwwroot`; `index.html` present; `appsettings.json` inside the bundle `{"PiqApi":{"BaseAddress":"/"}}`; **0** `.cs`; no `.env` |
| Secret scan over the staged output | **335 files × 8 credential values → 0 hits** |

### The refined deployment facts

`pwsh -File tools/Invoke-HostedSmokeTest.ps1` — **nine claims**, run twice (the second run printed `present`, `items=1`):

| Claim | Expected | Actual | Body / detail |
| :--- | ---: | ---: | :--- |
| `GET /health` | 200 | **200** | `{"status":"healthy","environment":"Development","service":"PIQ.WebAPI"}` |
| `GET /api/opportunities` — no credential | 401 | **401** | the application-token checkpoint answers first |
| `GET /` — no credential | 200 | **200** | `content-type=text/html`, the shell (`<div id="app">`, `<base href="/" />`) |
| `GET /dashboard/{id}` — deep link | 200 | **200** | `content-type=text/html`, the same shell via the SPA fallback |
| `GET /api/does-not-exist` | 404 | **404** | `content-type=application/problem+json`, "No API route matches this path" — never the shell |
| `GET /api/analytics/correlation` — analyst | 403 | **403** | `Risk.Execute` is absent from the identity (`DEC-109`) |
| `POST /api/security/development-token` — analyst | 200 | **200** | the development issuer (`DEC-119`) |
| seed the `SMOKE-ZZ` fixture | 0 | **0** | `seeded` first run, `present` second |
| `GET /api/opportunities?symbol=SMOKE-ZZ` — pm | 200 | **200** | `items=1 totalCount=1 symbol=SMOKE-ZZ` |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0161` | The host serves the bundle, a deep link gets the shell, `/api` stays JSON, a host without a bundle says so | `src/PIQ.WebAPI/ClientHosting/ClientBundleHosting.cs` (+ `Program.cs`: static files before the gateway, fallback last, startup report). **6 integration facts** in `ClientBundleHostingTests` / `ClientBundleAbsenceTests`: `/` **200** `text/html` with no credential; a deep link serves the shell; `/api/does-not-exist` **404** `application/problem+json` naming the path; `/api/opportunities` still **401** without a credential; `/dashboard/{id}` on a host with no `wwwroot` is the named absence **404**; `/health` still **200** there |
| `WI-0162` | The bundle calls the API on the origin that served it, and development is unchanged | `src/PIQ.Client.Wasm/Program.cs` resolves the configured value against `HostEnvironment.BaseAddress`; `tools/Build-PiqImage.ps1` stages `appsettings.json` as `{"PiqApi":{"BaseAddress":"/"}}`; the image's bundle carries it (verified by reading the file inside the image); the committed `wwwroot/appsettings.json` still says `http://localhost:5100/`; no package and no CDN |
| `WI-0163` | The image carries both publishes, scanned | Build script prints **103 API + 232 client** files; image `/app` **335 files**; `wwwroot` **232**; index present; **335 × 8 → 0 hits**; new id and **157 973 174 B** recorded |
| `WI-0164` | Nine claims, gates green, records updated | The table above; Release **0/0**, unit **639/0**, integration **152/0**, seam **7/0**; `PIQ-04` §8.4 and §8.6 updated; closure `docs/handoff/Wave-3-3-Refinement.md`; this section |

### Correction recorded

`WAVE-3.3`'s record states that the image "does not carry the WASM payload" and that serving it is `WI-0159`
(`PROPOSED`). **That is superseded here, not rewritten:** the wave's own section keeps the earlier statement visible,
and the refinement adds the bundle. The reason for the miss is recorded in `DEC-123` — the option offered at the
wave's open never mentioned the client, and the kickoff's "the WASM payload it serves" assumed a host that did not
exist.

### Limits

* **No browser claim.** The facts above are HTTP: status, content type and body. Whether the shell renders in a
  browser is still not evidence this repository accepts (`DEC-091`).
* **One server host is the only host.** A CDN or a static host would reintroduce an origin boundary and needs its own
  decision; `DEC-124` is the single-origin record.
* **CORS is now a development-topology setting.** The served client is same-origin, so `PIQ:Cors:AllowedOrigins` is
  only exercised by the 5002 → 5100 development pair (`DEC-062`'s tests are unchanged).
* **The client's own gaps are unchanged.** It still holds no token in storage, still asks for two credentials, and a
  deployed browser still cannot hold the application token (`WI-0097`, open).
* **The image is still local, unhardened and unpushed** — `WI-0158`, unchanged by this session.

---

## WAVE-3.4 · Work Items `WI-0165`, `WI-0166` (validated 2026-11-26)

*Session*: `Stage-3-Wave-3.4` — single wave, opened by `DEC-125`. *Scope*: the hosted group keeps its two-project shape
(the one that makes `down -v` destroy only the fixture store) and loses its two costs — a start order a reader had to
know, and a borrowed dependency only the compose file revealed. **No new container, no topology change, no change to
what the check claims.**

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** (22.1 s) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **643 passed / 0 failed** — the 639 of the wave plus **4 new facts** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **152 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |

### The one command, from nothing and again

`pwsh -File tools/Start-HostedGroup.ps1`:

| Run | What it printed |
| :--- | :--- |
| **from an empty store** — after `docker compose -f compose.hosted.yaml down -v` | development group healthy · `knowledge_search is present` (**the development volumes survived the destructive command**) · store healthy · **all 8 migrations applied** · `/health` 200 · seed `seeded` · **9 claims held** · exit **0** |
| **again, everything already up** | `knowledge_search is present` · `No migrations were applied. The database is already up to date.` · seed `present` · **9 claims held** · exit **0** |

Two facts are proved together there. The command takes a group from *nothing* to a verified deployment check — image,
schema, migrations, API, nine claims — and it converges on a second run without re-seeding or re-migrating. And the
`down -v` in the first row removed **only** `piq_sor_mssql`: the development `postgres` came back healthy with its
`knowledge_search` table intact, which is the property `DEC-118` designed the split for.

### The startup line that names what is borrowed

`docker logs piq-hosted-api`:

```
Client bundle hosted from this origin: 232 file(s) under /app/wwwroot
Backing services: system of record system-of-record,1433/PIQ_SystemOfRecord; search postgres/piq_digital_memory;
catalog catalog-mssql,1433/PIQ_Catalog; agent bus rabbitmq at rabbitmq:5672
```

Host and database only — the two configured passwords do not appear, because `BackingServiceSummary` reads no other key.

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0165` | One invocation takes a stopped group to nine claims held; a second converges; `-SkipSmoke` stops after `/health`; a failed step is named | `tools/Start-HostedGroup.ps1`. From an empty store (`down -v` first): healthy group → schema present → image → store → **8 migrations applied** → `/health` 200 → seed `seeded` → **9 claims**, exit 0. Second run: `No migrations were applied`, seed `present`, **9 claims**, exit 0. The script takes `-SkipSmoke` and throws a message naming the step on any failure (`missing …`, `timed out … waiting for …`, `docker compose up failed …`) |
| `WI-0166` | The host names its four backing services, host and database only, and `PIQ-04` says so | `src/PIQ.WebAPI/Configuration/BackingServiceSummary.cs` + one `Program.cs` log line (quoted above); `PIQ-04` §8.8 states the borrowing and the trigger. **4 unit facts** in `BackingServiceSummaryTests`: the SQL shape, the PostgreSQL shape, an absent value reads `?`, an absent string reads `(not configured)`, and a password in the input never appears in the output |

### Correction recorded

The earlier records stated that the backlog defines **no `WAVE-3.4`** — true of the roadmap as it was written, false
from `DEC-125` onward. `current-handoff.md` and `docs/handoff/Post-Stage-3-Decision.md` are corrected to say what is
now true: Stage 3 has a fourth wave, it is closed, and any further session still needs its own decision.

### Limits

* **The check still borrows.** Search, catalog and broker belong to the development group; the line above is the proof
  and `PIQ-04` §8.8 records the three triggers that would justify self-containment. None is true today.
* **The command needs Docker, the .NET SDK and the `dotnet-ef` global tool** (10.0.11 here); it is a workstation command,
  not a pipeline step, and there is no CI to run it in.
* **Idempotency is demonstrated on one machine, twice.** It is not a concurrency claim: two simultaneous runs would
  contend for the migration lock.
* **Nothing about the wave changed the platform.** No route, migration, package or client file; the new code is one
  pure helper, one log line and one script.

---

## WAVE-3.5 · Work Items `WI-0107`, `WI-0108`, `WI-0167` (validated 2026-11-26)

*Session*: `Stage-3-Wave-3.5` — the programme close, opened by `DEC-126`. *Scope*: documents only. **No code, no schema,
no container and no topology changed**, so the platform's behaviour at close is the behaviour `WAVE-3.4` proved.

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **643 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **152 passed / 0 failed** |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0107` | The README cannot drift behind the waves; its gate is the runner, not `dotnet test`; its figures match `global.json` and the newest validation | `README.md`: *"the latest closed wave is `WAVE-3.5` … the resume point is `docs/handoff/current-handoff.md`"* and the paragraph says explicitly that it does not enumerate waves because it drifted by eight once; getting-started builds both test projects in **Debug** then runs `tools/Run-PiqTests.ps1` with the timestamp warning and `DEC-050`; prerequisites pin `11.0.100` (`DEC-077`) and the `../Edam` clone; counts **643 / 152** equal this section's |
| `WI-0108` | The schema figures cannot be read as a different schema than the database's, and the forward baseline names the command | `docs/validation/validation-index.md` § *Counting conventions*: the two figures, both commands, the 2026-11-21 date of `20261121203637_WAVE14_ExpectationAssessmentMeasure`, the note that the historical sections are evidence and are left as written, and the baseline **47 / 8** scheduled vs **36 / 8** freshly migrated (diff in § `WAVE-3.3`) |
| `WI-0167` | One record names the delivered scope, the evidence, the 40 deferred items under themes with triggers, the accepted risks and the next tracks; every item keeps its id and status; the PIN is current | `docs/handoff/Programme-Close.md`: §1 (three stages, totals **31 waves · 31 sessions · 126 decisions · 127 `DONE` · 40 `PROPOSED`**), §2 (the six commands), §3 (six themes, every id `PROPOSED` in the backlog), §4 (nine accepted risks and their containment), §5 (read order, the Level-1 rule, the three tracks); the backlog PIN now reads 2026-11-26 and keeps only the two closed `WAVE-1.8` residuals |

### The README's claims, checked

| Claim | Checked by |
| :--- | :--- |
| "643 unit / 152 integration, 0 failed" | the two runner invocations in this section |
| "SDK 11.0.100 pinned" | `global.json` (`dotnet --version` → 11.0.100) |
| "`dotnet test` cannot start the VSTest host" | `DEC-050`, and the runner's own comment |
| "one command brings the group up" | `tools/Start-HostedGroup.ps1` — run from an empty store in `WAVE-3.4` (**8 migrations, 9 claims, exit 0**) |
| "image carries the API and the client, 335 files" | `tools/Build-PiqImage.ps1`, and a file count inside the built image (335) recorded in `WAVE-3.3-Refinement` |
| "no cloud deployment, no browser credential, no market data, idle agents, read-only client, no CI" | `WI-0158`, `WI-0097`, `WI-0136`, `WI-0092`, `DEC-090`, `DEC-050` — each an open backlog item, none marked delivered |

### Corrections recorded

`WAVE-3.5` is itself the correction of three stale documents: the README (thirty waves behind, and a gate command that
cannot run), the backlog's `2026-11-14` PIN ("ready for `WAVE-1.2`", "suite 99 passed"), and the schema figures. All
three are corrected in place with the reason recorded in `WI-0107`, `WI-0108` and `WI-0167` — and the historical
validation sections are deliberately **not** rewritten.

### Limits

* **Closing is not finishing.** 40 items remain `PROPOSED`; `Programme-Close.md` §3 is the register and §5 names the
  three tracks. The deliverable of this wave is a truthful record, not new capability.
* **The README's figures will date.** They are the close's numbers, and the convention it names — "the newest validation
  section" — is what keeps them honest; the next wave that changes them owns them.
* **The release marker is `v0.3.0-stage3`** — an annotated tag on the programme-close commit, created on the human lead's
  direction after this record was written. It is local and reversible (`DEC-126`); nothing is pushed.

---

## WAVE-3.6 · Work Items `WI-0169`, `WI-0168` (validated 2026-11-26)

*Session*: `Stage-3-Wave-3.6` — a defect fix opened on the human lead's report that `http://localhost:5100` showed
Blazor's *"An unhandled error has occurred"*. *Scope*: the served bundle's asset layer and the status code for a missing
asset. **No route, migration, package or client source changed.**

### The defect, in three parts

| Part | Cause | Proof it was real |
| :--- | :--- | :--- |
| The boot blocker | `UseStaticFiles` skips an extension with no registered media type; `.dat` is one, so `_framework/icudt_EFIGS.tptq2av103.dat` fell through to the application-token checkpoint and was answered **401** | `docker logs` showed `Application token validation failed for GET /_framework/icudt_EFIGS.tptq2av103.dat`; the file exists (550 832 B) |
| The honest-404 defect (`WI-0168`) | the fallback's default pattern is `{*path:nonfile}`, so no file-like path matched an endpoint and the gateway refused it as unauthenticated | `/missing.js` answered **401**; every unfingerprinted asset name did too |
| The ordering trap | static files were registered after `UseRouting`; a catch-all endpoint is selected during routing, and the static middleware defers to a selected endpoint | the first fix attempt answered **404** for the `.dat` file — the file was never reached |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **643 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** — the 152 of the close plus **2 new facts** |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **10 claims held**, exit 0 (was 9) |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.6`**, id `sha256:a8064a32d5b121063146ba7e938522a26bad08d72c1d9992b4c5edd8d2539680`, **157 975 512 B** |

### The bundle, served completely

One file per extension found in the image's `wwwroot`, requested without a credential against the running container:

| Extension | Status | Content type |
| :--- | ---: | :--- |
| `.dat` (ICU data — the boot blocker) | **200** | `application/octet-stream` |
| `.wasm` | **200** | `application/wasm` |
| `.js` | **200** | `text/javascript` |
| `.css` | **200** | `text/css` |
| `.json` | **200** | `application/json` |
| `.html` | **200** | `text/html` |
| `.png` | **200** | `image/png` |
| `.br` / `.gz` | **200** | `application/octet-stream` / `application/x-gzip` |

And the misses are honest now: `/missing.js` → **404** `application/problem+json` ("No static file matches this path"),
`/api/does-not-exist` → **404** (unchanged), a navigation path → **200** the shell.

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0169` | The ICU data file is served without a credential; every extension in the bundle is served; the shell and a real framework script still answer 200; the smoke proves it | `BundleContentTypeProvider` serves a known type with its media type and anything else as `application/octet-stream`; `Program.cs` registers the bundle **before** `UseRouting`; the table above; **2 new integration facts** (`AFrameworkDataFileIsServedWithoutAPlatformCredential` pins the 200 and the octet-stream type over a `.dat` fixture); smoke claim 6 fetches the first `_framework/*.js` referenced by the served shell → **200** |
| `WI-0168` | A file-like path with no file answers 404; `/api/*` keeps its JSON 404; a navigation path still answers the shell; pinned by an integration fact | `MapPiqClientFallback` uses the explicit `{*path}` pattern and answers a problem 404 naming the absence; `AMissingAssetIsA404AndNotAnAuthenticationFailure`; `/missing.js` and `/api/does-not-exist` both **404** in the container; a deep link **200** |

### Correction recorded

`WAVE-3.3-Refinement`'s record says the served client was proved by HTTP facts and that no browser claim was made —
both still true, and both were true of a client that could not boot. `DEC-124` is corrected in place (additive note) so
the decision now states the two rules the fix established: static files before routing, and every bundle file served
whatever its extension. The limits of the refinement record are left as written.

### Limits

* **The boot is now proved by its asset layer, not by a browser.** The ICU file that stopped it answers 200 and the
  runtime script the shell names is served; whether the page renders is still `DEC-091`'s open question (`WI-0096`).
* **A dotted client route would be answered 404.** The fallback treats a path with an extension as an asset; no current
  route has a dot in its last segment, and a future one would need the rule revisited.
* **The tag `piq/webapi:3.3.6` is a rebuild of the same deliverable**, not a new feature line; the id above is the
  artefact that was proved.

---

## WAVE-3.7 · Work Items `WI-0171`, `WI-0172` (validated 2026-11-26)

*Session*: `Stage-3-Wave-3.7` — opened by `DEC-127` on the human lead's direction: offer a light theme in addition to the
dark one, and make light the default. *Scope*: presentation only. **No route, migration, package or recorded number
changed**; the palette, the shell's default and two JavaScript engines moved.

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **648 passed / 0 failed** — 643 plus **5 theme-contract facts** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **11 claims held**, exit 0 — the shell reports `light-default=True` and `/js/piq-theme.js` answers **200** |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.6`**, id `sha256:a0cc9044ba815534cb29cb9821088ec4341bc2edf005b97be9e7df3435079fa0`, **157 994 549 B**, **338 files** (`wwwroot` **235**) |

### What is proved, and how

| Claim | Evidence |
| :--- | :--- |
| Light is the default with no script and with empty storage | `index.html` carries `<html lang="en" data-theme="light">` and `theme-color #f6f8fa`; the inline script defaults anything that is not `dark` to light. `PiqThemeContractTests.TheShellDefaultsToLightAndAppliesAStoredChoiceBeforeTheFirstPaint` |
| A stored choice is applied before the first paint | the inline script precedes the stylesheet link in the document; the same fact asserts the order |
| Both palettes define the same colour tokens | 28 colour tokens in each block, compared as sets; `BothPalettesDefineExactlyTheSameColourTokens` |
| No token silently drops a colour | `NoPaletteTokenRefersToItself` — written after the mechanical rewrite briefly produced `--piq-accent-weak: var(--piq-accent-weak)` in the dark block, which the test then caught and the palette repaired |
| The toggle persists and announces | `js/piq-theme.js` sets the attribute, writes `piq-theme` and dispatches `piq-theme-changed`; `TheModuleOwnsTheAttributeAndAnnouncesEveryChange` |
| The price chart follows the theme | reads `--piq-chart-*`, `--piq-healthy`, `--piq-critical`; listens for the event; applies options to the chart and its series; disposal removes its listener (`BothChartEnginesReadThePaletteFromTheStylesheetAndFollowAChange`, and the unchanged four-export contract) |
| The diagram engine follows the theme | `diagramTheme()` reads the document attribute; `configure()` re-initialises; `repaint` re-renders each diagram from its stored source, keeping the zoom; no `theme: 'dark'` remains |
| The deployed bundle is the one described | `/` **200** with `data-theme="light"`; `/js/piq-theme.js` **200** `text/javascript`; `/css/app.css` contains the light background and the dark block with its literal tint values |
| No package | no `PackageReference` added; the theme is CSS, one 60-line module and an inline default |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0171` | Light by default, dark by toggle, remembered, pre-paint, both palettes complete, no package | the five unit facts above; the deployed shell and module fetched from the running container; `DEC-127` |
| `WI-0172` | Neither engine keeps a private palette or writes the attribute; both follow the event | the source facts above; the interop contract suites still pass unchanged (**13 facts**), so the four-export surface each component calls is intact |

### Limits

* **No browser assertion.** The render is not proved — `DEC-091` and `WI-0096` are unchanged. What is proved is the
  document default, the palette contract, the event wiring and the served files.
* **Two panels keep their library palettes.** ApexCharts and Plotly are light by default and unchanged in dark mode;
  that is `WI-0170`, not a regression this wave introduced.
* **The OS preference is deliberately ignored.** A dark-OS user who has never toggled gets light, because the direction
  was "light by default"; `DEC-127` records that so it is not "fixed" silently later.
* **A colour added to one palette only is a defect.** The contract test compares the colour-token sets, so a future
  colour must be added in both blocks.

---

## WAVE-3.8 · Work Items `WI-0173`, `WI-0174` (validated 2026-11-28)

*Session*: `Stage-3-Wave-3.8` — opened by `DEC-128` on the human lead's report that `admin` would not sign in and that
the session was not kept, with a direction that a session may expire after about a month rather than every time.
*Scope*: the **development** session only — no route, migration, package or recorded number changed.

### The report, checked before the change

| Identity | `POST /api/security/development-token` | Capabilities | `/api/security/me` |
| :--- | ---: | :--- | :--- |
| `analyst` | **200** | `Opportunity.Read`, `Thesis.Read`, `Analytics.Execute` | **200** |
| `pm` | **200** | those plus `Opportunity.Update`, `Thesis.Modify`, `Risk.Execute`, `Agent.Execute` | **200** |
| `admin` | **200** | all eleven, including `Administration.Manage`, `User.Create`, `License.Modify` | **200** |

No identity-list defect exists: the credentials handed over authenticate. The "not kept" half was real — the client kept
both tokens in memory (`DEC-062`) and the platform issued a **60-minute** token — and this wave fixes it.

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **653 passed / 0 failed** — 648 plus **5 session facts** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **13 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed** |
| Image | **`piq/webapi:3.3.6`**, id `sha256:187bb69945501df944d17d283bbf058d7a902e32658393987737b21033c61b97`, **158 006 128 B**, **341 files** (`wwwroot` **238**) |

### The session facts

| Claim | Evidence |
| :--- | :--- |
| The platform issues a thirty-day development token | smoke claim **`session lifetime (seconds)` = 2592000** (was 3600) |
| A refresh restores the session | `PiqSessionPersistence.InitializeAsync` reads `piq-session`, restores into `PiqCredentials`, validates once against `/api/security/me`, then subscribes to every later change; the record carries the platform's own expiry |
| An expired or half-written record is refused | `PiqStoredSession.IsUsable` requires the current shape, both tokens and a future expiry — the boundary is a refusal; **4 facts** cover the round-trip, the boundary, the missing tokens and an older shape; `PiqCredentials.IsSignedIn` honours `IsExpired` (**1 more fact**) |
| Signing out clears it | `PiqSessionState.SignOut` → `Credentials.Forget` → `Changed` → the persistence layer removes the record |
| The storage module is served | `/js/piq-session.js` **200** `text/javascript` |
| The drawer note is gone | `PiqNavDrawer.razor` holds only the links; no `.piq-nav-note` rule remains in `app.css` |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0173` | Thirty-day lifetime, restore on load, refused/expired/cleared sessions end in a sign-in, sign-out removes the record | the six claims above; `PiqSessionContractTests` (**5 unit facts**); the smoke's lifetime claim |
| `WI-0174` | The drawer holds only the links and the note's rule is gone | `PiqNavDrawer.razor`, `app.css`; the client rebuilds clean (**0/0**) |

### Limits

* **No browser test of the restore.** The record, its expiry and its refusal are unit facts and the lifetime is a
  deployment claim; that a browser keeps the record across a reload is not something this suite can observe (`DEC-091`,
  `WI-0096`).
* **The trade is recorded, not hidden.** `localStorage` is readable by any script on this origin, so the record is a
  month-long development session; `DEC-128` supersedes `DEC-062` for the development identity model only and says
  production must not copy it (`DEC-017`, `WI-0097`).
* **The `admin` symptom has no defect behind it here.** The exact credentials authenticate. If a browser still refuses
  them, the red callout carries the platform's reason — that message is the next thing to report.
* **The token is still a bearer token.** A month-long session means a month-long token; there is no refresh-token flow,
  and rotating `PIQ_LOCAL_DEV_SIGNING_KEY` invalidates every stored session at once (which is the intended revocation).

---

## WAVE-3.9 · Work Items `WI-0176`, `WI-0177` (validated 2026-11-28)

*Session*: `Stage-3-Wave-3.9` — opened on the human lead's report that signing in as `admin` was not recognised, with no
error, and the top banner stayed on "Not signed in". *Scope*: the shell's display of the session, and the duplicate
sign-in entry in the drawer. **No route, migration, package or recorded number changed.**

### The report, and the defect behind it

| Checked | Result |
| :--- | :--- |
| `POST /api/security/development-token` as `admin` | **200**, `name = Development Administrator`, all eleven capabilities, `expiresIn = 2592000` |
| `/api/security/me` with that token | **200** |
| What the shell did | the sign-in succeeded and navigated; `PiqTopAppBar` displayed `Session` but **never subscribed** to it, and `PiqMainLayout` (which owns the banner) survives the navigation — so the banner kept its first render forever |

The banner was a snapshot, not a subscription: the session was signed in and pages that read it showed data, while the
one component whose whole job is to report the session never repainted. That is why there was no error and no feedback.

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **656 passed / 0 failed** — 653 plus **3 shell facts** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **13 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed** |
| Image | **`piq/webapi:3.3.6`**, id `sha256:84711a5c4559dd546ff885321b81b2d94235a8855c5867584a005397b0321074`, **158 004 229 B** |

### The facts

| Claim | Evidence |
| :--- | :--- |
| A credential change raises the event the shell needs | `TheSessionAnnouncesCredentialChangesSoTheShellCanRepaint`: one `Changed` on `Remember`, a second on `Forget` |
| The banner subscribes and disposes | `TheBannerSubscribesToTheSessionItDisplaysAndDisposesTheSubscription`: `@implements IDisposable`, `Session.Changed += / -=`, `InvokeAsync(StateHasChanged)` |
| Sign-in is not offered twice | `TheDrawerDoesNotDuplicateTheSignInAction`: no `href="signin"` in the drawer |
| The token is a month, not an hour | smoke claim `session lifetime (seconds) = 2592000`; the admin call above reports the same |

### Acceptance criteria verification

| WI | Acceptance criterion | Evidence |
| :--- | :--- | :--- |
| `WI-0176` | Signing in turns the banner into "Signed in as …" with **Sign out**; signing out reverts; the component disposes its handler | the three facts above; the banner reads `Session.Credentials.IsSignedIn` on every render, so the subscription is the whole fix |
| `WI-0177` | The drawer carries no sign-in entry; sign-in stays reachable from the banner and by URL | `PiqNavDrawer.razor` holds four links; the banner holds the button; `/signin` still routes |

### Limits

* **The repaint is not observed by this suite.** There is no browser here: what is proved is the event, the subscription
  and the disposal — the wiring the report identified as missing — not the painted pixel (`DEC-091`, `WI-0096`).
* **A stale session is still possible.** If the token expires while the tab is open, the banner shows the session until
  the next render; the first API call answers 401 and asks for a sign-in. `DEC-128` records the lifetime and the trade.
* **The token's hour was never an app decision.** A one-hour access token is right for an API and wrong for an app; the
  development issuer has no refresh endpoint, so its lifetime is the session's (43200 minutes). Production must refresh,
  not stretch — `DEC-128`'s addendum.

---

## WAVE-3.10 · Work Items `WI-0178`, `WI-0179` (validated 2026-11-28)

*Session*: `Stage-3-Wave-3.10` — opened on the human lead's report that clicking `SMOKE-ZZ` answered a deserialization
message instead of the opportunity, with a direction to surface diagnostics in an expandable panel that stays collapsed
until an issue is found. *Scope*: the detail binding and a client-side diagnostics sink with its panel. **No route,
migration or package changed.**

### The click, and the fix

The API's detail answer — captured from the running container — roots at `summary`, `company`, `industry` (an object),
`metrics`, `market`, `recentFinancials`. The client deserialized that envelope as `OpportunitySummary`, whose `industry`
is a string, so the serializer refused on `$.industry` and the page rendered the message.

| Fact | Evidence |
| :--- | :--- |
| The envelope binds and yields the summary | `TheDetailPayloadBindsItsSummaryAndIgnoresTheBlocksTheClientDoesNotRender`: `symbol = SMOKE-ZZ`, `industry = Software`, `sector = Technology` from a payload that carries an `industry` object beside them |
| The old read is the error the lead saw, and it stays named | `ReadingTheDetailAsASummaryIsTheErrorTheLeadSaw`: the same payload throws `JsonException` when bound as `OpportunitySummary` |
| Every consumer keeps its signature | `GetOpportunityAsync` still returns `PiqResult<OpportunitySummary>` — it reads `OpportunityDetail` and returns `body.Summary`; the four pages compile unchanged |

### The diagnostics sink and panel (`DEC-129`)

| Claim | Evidence |
| :--- | :--- |
| One bounded sink, newest first, counters that follow what it drops | `PiqDiagnostics` keeps **200**; `TheSinkKeepsNewestFirstAndCountsWhatWentWrong`, `TheSinkIsBoundedAndItsCountersFollowWhatItDrops` |
| Every failed API call reports | `PiqApiClient.SendAsync` reports network/5xx as `Error`, a 4xx refusal as `Warning`, an unreadable payload as `Error` with the serializer message, a body-less 200 as `Warning` |
| The browser's own errors report | `piq-diagnostics.js` forwards `error` and `unhandledrejection` to `[JSInvokable] ReportBrowserIssue`; the pair is removed on disposal |
| The panel is collapsed until something is wrong | `private bool expanded;` with no initialiser; `if (issues > lastIssueCount) expanded = true;`; a quiet page is a thin bar with "no issues" |
| The panel can be read, copied and cleared | *Copy* renders one line per entry with its detail through `navigator.clipboard`; *Clear* empties the sink; the empty state says nothing has been recorded |
| No package | no `PackageReference`; the sink is a class, the panel a component, the browser bridge one module |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **662 passed / 0 failed** — 656 plus **6 facts** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 — the browser bridge is served at `/js/piq-diagnostics.js` |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed** |
| Image | **`piq/webapi:3.3.6`**, id `sha256:184ecc44fdb714ed0b9c8ec318bdb0ba55acd4945e492a02cec43f1b5ebbd4a8`, **158 027 002 B**, **344 files** (`wwwroot` **241**) |

### Limits

* **The panel is not observed rendering.** Its default state, its expansion rule, its subscription and its disposal are
  source facts and its data is a unit-tested sink; the painted panel is not (`DEC-091`, `WI-0096`). The next report from
  the browser is the confirmation.
* **Nothing leaves the browser.** This is a diagnostic panel, not telemetry upload; a sink that reports outward would be
  its own decision and its own consent question.
* **The panel cannot be present before the client boots.** An error raised between the page load and the first render is
  not in the sink; the browser bridge attaches when the shell renders.
* **The detail page shows the summary block only.** The envelope's company, industry, metrics and history are served and
  unbound; binding them is a page change, not a contract change.

## WAVE-3.11 · Work Items `WI-0096`, `WI-0170`, `WI-0114`, `WI-0180` (validated 2026-11-28)

*Session*: `Stage-3-Wave-3.11` — opened by `DEC-130` on the human lead's scope (the render evidence, the two library
panels, the component-system decision) and the lead's second decision for the evidence route (`DEC-131`, the
package-free harness). *Scope*: the client's presentation, interaction and diagnostics. **No route, migration or package
reference under `src/` changed.**

### The decision, and the measurement behind it

`DEC-091` refuses a render claim without evidence, and the gate has no browser. The seed offered Playwright, a recorded
standard that HTTP and unit facts are the ceiling, or a narrower harness; the lead chose the narrower, package-free arm.
The measurements that made that the honest choice: Node **24.19.0** and npm **12.0.2** installed; **Chrome
158.0.8127.37** and **Edge 158.0.4370.45** installed; Playwright's browser binaries cached but `playwright-core` only in a
transient `_npx` cache (1.57.0, 1.62.0); and the **npm registry unreachable from this workstation** (TLS failure). A
package that cannot be installed is not a decision a session can take.

### `WI-0096` — the render instrument (`DEC-131`)

| Claim | Evidence |
| :--- | :--- |
| One command turns "it paints" into numbers | `pwsh -File tools/Invoke-ClientRenderCheck.ps1` → **6 routes, 21 assertions**, exit 0; `-Theme dark` → **6 routes, 21 assertions**, exit 0. Each assertion prints its route, description and the value it read |
| It signs in the way the app does | `POST /api/security/development-token` with the `.env` application token and a development identity; the `piq-session` record (`DEC-128`) is written to the page's storage before the asserted navigation; the shell assertion reads **"Signed in as Development Analyst"** |
| It drives the installed browser over the DevTools protocol | `check.mjs` launches the browser with `--headless=new --remote-debugging-port=0` and a throwaway profile, reads `DevToolsActivePort`, and speaks CDP over Node's global `WebSocket`; `Browser.getVersion` reports **Chrome/158.0.8127.37** |
| No package, no CDN, no second origin | no `PackageReference` added anywhere; the driver imports only `node:child_process`, `node:fs`, `node:os`, `node:path`; the client bundle and the image reference the tool nowhere |
| A missing browser is a named absence | `Find-Browser` searches `PIQ_RENDER_BROWSER`, then Chrome and Edge under `Program Files`, `Program Files (x86)` and `LOCALAPPDATA`; `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -BrowserPath 'C:\does\not\exist.exe'` observed: `ABSENT …`, the paths searched, **exit 2** — never 0 |
| The page is recorded, not just asserted | six PNGs per theme in `artifacts/render-check/<theme>/`, **1280×1200**, 52 276–103 702 B, beside `result.json` (the job and the numbers). The directory is **git-ignored**: the evidence is the command and the numbers, and a reviewer regenerates the PNGs |
| Every absence is visible in the output | a route that fails prints its name, path and screenshot path and the script exits **1** |

### `WI-0180` — what the instrument found before it proved anything

The first run against the served bundle rendered the dashboard's attribution section as the word *attributionProblem*.
`Dashboard.razor` passed `AttributionProblem="attributionProblem"` — a **string literal**, not the field — so the
parameter was never null, the absence paragraph always rendered, and `PiqReturnAttribution` never drew.

| Claim | Evidence |
| :--- | :--- |
| The page binds the field, and the panel draws | `AttributionProblem="@attributionProblem"`; the dashboard route asserts `.apexcharts-canvas` **1**, and the labels and grid are the palette's |
| The defect stays named as the class it is | it compiled with **0 warnings** and every unit fact passed: only a rendered page showed it, which is the case for `DEC-131` in one defect |

### `WI-0170` — the two library panels follow the palette

| Claim | Evidence |
| :--- | :--- |
| The palette is the stylesheet's, read once per page | `js/piq-chart-theme.js` reads `--piq-chart-text`, `--piq-chart-grid`, `--piq-chart-axis`, `--piq-chart-line`, `--piq-surface`, `--piq-border` and `--piq-text`; `PiqChartTheme` (scoped) holds it and raises `Changed` on the existing `piq-theme-changed` event |
| The light fallback is the stylesheet's light palette, not a second one | `TheLightFallbackIsTheStylesheetsOwnLightPalette` — every field equals its `:root` token |
| Both palettes define every token the module reads | `EveryTokenTheModuleReadsIsDefinedInBothPalettes` |
| A blank or partial read never becomes an empty colour | `ABlankReadIsFilledFromTheFallbackAndNeverBecomesAnEmptyColour`, `APartiallyReadDarkPaletteKeepsItsValuesAndFillsOnlyTheGaps` |
| Neither component carries a literal colour, and both follow a change | `NeitherChartComponentCarriesAColourOfItsOwnAndBothFollowAThemeChange` (no `#rrggbb` or `rgb(...)`; subscription and disposal present) |
| The module owns no colour and does not write the attribute | `TheModuleReadsTokensAndAnnouncesTheChangeButOwnsNoColour` |
| The Apex panel is the light palette in light | dashboard route: `.apexcharts-text` fill **`rgb(91, 103, 115)`**, `.apexcharts-gridline` stroke **`rgba(91, 103, 115, 0.16)`** |
| The Apex panel is the dark palette in dark | same selectors: **`rgb(148, 163, 184)`**, **`rgba(148, 163, 184, 0.12)`** |
| The Apex panel repaints on a toggle, both directions | after `module.set('dark')` the labels read `rgb(148, 163, 184)`; after `module.set('light')`, `rgb(91, 103, 115)` |
| The Plotly figures are the palette in both themes | `.plotly text` fill `rgb(91, 103, 115)` in light, `rgb(148, 163, 184)` in dark; **2** figures draw |
| The Plotly figures repaint on a toggle, both directions | the same selector moves to the other palette's value after `module.set(...)` in each run |
| The charts are recreated rather than updated in place | a palette key (`@key`) on each library chart; neither library repaints from a changed options object alone — asserted by the toggle moving the colours, which it did not before the key was added |
| One registration for the page | `AddScoped<PiqChartTheme>()` in `Program.cs` |

### `WI-0114` — the component system (`DEC-132`)

| Claim | Evidence |
| :--- | :--- |
| The hand-written arm is the delivery standard | `DEC-132` — `Accepted`; the client's set is the Razor components over the 28 tokens, and `/components` is the gallery |
| `DEC-061`'s open procurement question is closed | `DEC-061`'s status line records **closed by `DEC-132`** |
| No component system was procured | no `PackageReference` added; the only third-party client libraries remain the two vendored chart engines (`DEC-068`, `DEC-072`), and both now follow the palette |
| A future system has a route back | `DEC-132` requires a new Level-1 decision in the `DEC-069`/`DEC-096` shape, naming the screens it replaces |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **669 passed / 0 failed** — 662 plus **7 facts** (`PiqChartThemeContractTests`) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** — unchanged; this wave touched no API, route or schema |
| `pwsh -File tools/Seed-RenderFixture.ps1` | `bars=8 attributions=1 contracts=6` on the disposable fixture (`DEC-118`'s posture: fixture rows, not data) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **6 routes / 21 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **6 routes / 21 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 (`present` — the fixture already existed) |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | **`piq/webapi:3.3.9`**, id `sha256:bb60cde60fd41428651f9339c0318fe9c242dc9a4f1a3cb9149c3ba645ca96eb`, **158 049 761 B**, **347 files** |

### Limits

* **The gate is not hermetic.** It needs an installed browser; a CI host would have to provision Chrome, and the command
  says so instead of passing quietly. `DEC-131` records the trade.
* **The PNGs are not committed.** `artifacts/` is git-ignored, so the evidence is the recorded command, the numbers and
  the `result.json` the run writes; the PNGs are regenerable, not archival.
* **The fixture is not data.** Eight bars, one reconciling attribution and six contracts on the disposable container's
  `SMOKE-ZZ` row; `down -v` destroys them, and nothing was written to any other store.
* **A chart is recreated on a theme change.** That is how the new palette is guaranteed to be drawn; any interaction
  state inside the library chart (a zoom, a hover) does not survive the repaint, and the figure is redrawn from the same
  recorded payload.
* **The dashboard logs one expected 404.** The fixture has no living thesis, so `GET /api/thesis/{id}` answers 404 and
  the diagnostics panel opens with **1 warning**; the page names the absence and the render check tolerates that one
  route deliberately. A real opportunity with a thesis does not produce it.
* **The harness is not a suite.** `Run-PiqTests.ps1` does not run it, so a `dotnet test`-only gate still cannot see a
  page; the wave's Definition of Done now names the two render commands.

## WAVE-3.12 · Work Item `WI-0181` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.12` — opened by `DEC-133` on the human lead's direction that the diagnostics panel must not
float at the bottom or the right, and must be an expandable panel the reader opens and closes as needed. *Scope*: the
panel's placement in the shell. **No route, package, migration or recorded number changed.**

### What was wrong

`DEC-129`'s panel was delivered as a fixed overlay: `position: fixed; right: 0.75rem; bottom: 0.75rem; z-index: 40;
width: min(48rem, 96vw)`. It covered the chart or table it was reporting on, never joined the reading column, and read
as a browser notification. The lead asked for the opposite shape: part of the page, expandable and collapsible.

### The panel in the page (`DEC-133`)

| Claim | Evidence |
| :--- | :--- |
| It renders inside the page's column, below the content | `PiqMainLayout.razor`: `<PiqDiagnosticsPanel />` is inside `<main class="piq-main">`, after `<article class="piq-content">`; `ThePanelIsPartOfThePageAndNotAFloatingOverlay` fails if it moves out |
| It is not an overlay | computed `position` is **`static`** and its nearest `main.piq-main` ancestor is the page's — the shell route asserts the literal `static|in-main` |
| The rule carries no floating geometry | `.piq-diagnostics` has no `position: fixed`/`absolute`, no `z-index`, no `right`/`bottom`, and `max-width: 78rem` instead of a viewport-relative width |
| A quiet page shows the collapsed bar | the shell route reads `.piq-diagnostics-counts` = **"no issues"**; `PiqDiagnosticsTests` keeps `private bool expanded;` and the growth rule |
| The reader expands it | clicking `.piq-diagnostics-toggle` yields `aria-expanded="true"` and renders `.piq-diagnostics-list` or `.piq-diagnostics-empty` — observed in both themes |
| The reader collapses it again | the check clicks the same control a second time (the restore step) and the next route starts collapsed; no reload |
| It still opens itself on a new issue, and Copy/Clear still work | unchanged code path (`OnDiagnosticsChanged`, `issues > lastIssueCount`); `PiqDiagnosticsTests` (7 facts) |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **670 passed / 0 failed** — 669 plus **1 fact** (the panel's placement contract) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** — unchanged; no API, route or schema touched |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **6 routes / 24 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **6 routes / 24 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | **`piq/webapi:3.3.10`**, id `sha256:522072b96acf844b9bb628188953d0ff7ddc5fa88811f30bd3eedc259854ab6f`, **158 049 558 B**, **347 files** |

### Limits

* **The panel now reflows the page when it opens.** That is the trade the direction asked for: an in-flow panel pushes
  the end of the column down while open, where an overlay hid the surface instead.
* **It sits at the end of the content.** On a long page a reader scrolls to it; it does not follow the viewport. A
  sticky or docked variant would be a new decision (`DEC-133`).
* **The screenshot still shows the collapsed bar** — the render check captures after it has asserted the expanded state
  and collapsed it again, so the recorded image is the quiet default rather than the open list.

### Discovered by the same conversation

* **`WI-0182`** (logged `PROPOSED`, not absorbed): an analyst cannot add an opportunity — there is no route, no screen,
  and the ingestion job only enriches opportunities that already have a row. The answer is recorded in the backlog, not in prose.

## WAVE-3.13 · Work Items `WI-0183`, `WI-0184` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.13` — opened by `DEC-134` and `DEC-135` on the human lead's two directions: the diagnostics
panel must fully dock at the bottom of the main window (it still floated a little), and the settings/configuration must
sit at the bottom of the left drawer and open a modal. *Scope*: the shell's layout and its settings surface. **No route,
package, new storage key or schema changed.**

### The dock (`WI-0183`, `DEC-134`)

| Claim | Evidence |
| :--- | :--- |
| The panel's bottom edge is the main panel's | shell route computes both rects: the literal **`docked`**, i.e. the difference is ≤ 1 px |
| It spans the main panel | the same probe reports **`full`** — the widths differ by ≤ 1 px |
| It is part of the layout, not an overlay | the probe appends the computed `position`: **`static`**; `TheDiagnosticsPanelIsDockedToTheBottomEdgeOfTheMainColumn` fails if a `position` returns to the rule |
| The page scrolls above it | `main.piq-main` is a two-row flex column; `.piq-main-scroll` owns `overflow-y: auto`; the shell is viewport-height with no page scroll |
| It is flush, not a card | the rule has `flex: 0 0 auto`, `border-top`, `border-radius: 0` and **no margin** |
| It still expands and collapses, and still auto-opens on an issue | the shell route clicks the chevron: `aria-expanded="true"` and the entries/empty state render, then restores; `PiqDiagnosticsTests` keeps the growth rule |

### The settings modal (`WI-0184`, `DEC-135`)

| Claim | Evidence |
| :--- | :--- |
| Settings is pinned to the bottom of the drawer | `PiqNavDrawer` renders the action after the four links; `.piq-nav-settings` has `margin-top: auto` and a top border; `.piq-nav.is-open` is a flex column |
| It opens a modal over the page | the settings route observes `[role="dialog"][aria-modal="true"]` after clicking the entry |
| The modal has its three sections | the same route reads `Appearance`, `Session` and `About` from the rendered dialog |
| The theme choice works and the page follows | choosing the other theme sets `html[data-theme]` to it — observed **dark** in the light run and **light** in the dark run — and the top bar/`PiqChartTheme` subscription carries it to the charts |
| It can be dismissed | Escape, the backdrop and Close are wired; the route closes it through the header button and the next route starts with no dialog |
| No second storage key | the dialog contains no `localStorage`; the only preference is the existing `piq-theme` (`PiqShellSurfacesTests`) |
| Session facts are real | the modal prints the principal, the granted capabilities (`Analytics.Execute, Opportunity.Read, Thesis.Read`) and the expiry (`2026-12-29 07:25` local) from the restored session |
| Host configuration is not editable | the About section says connector keys, the scheduler and CORS live in the API's configuration files |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **672 passed / 0 failed** — 670 plus **2 facts** (`PiqShellSurfacesTests`) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** — unchanged; no API, route or schema touched |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **7 routes / 31 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **7 routes / 31 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | **`piq/webapi:3.3.11`**, id `sha256:179cef263478ba65946ccb71c0ef093f601ed46000b4cf01ba8d8bec7029a54f`, **158 064 353 B**, **347 files** |

### Limits

* **The modal is same-page.** It has no route, so it cannot be linked to or opened from a URL; a settings *page* would be
  its own decision.
* **Theme is per browser.** The modal edits the same `piq-theme` record the top-bar toggle owns; there is no per-user
  server-side preference, and none is claimed.
* **The client version reads the assembly version** (`1.0.0.0` today), which is honest but not informative; a release
  stamp would be its own change.
* **The dock reserves height when expanded.** The content scroll area shrinks while the panel is open — the intended
  trade of docking over overlaying.
* **`WI-0182` (add an opportunity) remains `PROPOSED`.** This wave answered the settings and dock directives; the
  symbol-onboarding plan is recorded in the backlog item and awaits its own decision.

## WAVE-3.14 · Work Items `WI-0185`, `WI-0186` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.14` — opened by `DEC-136` and `DEC-137` on the human lead's two directions: the "Dark theme"
button on the top banner is no longer needed now that Settings carries the theme, and the diagnostics docked panel could
not be found. *Scope*: the panel's discoverability and the theme control's single home. **No route, package, storage key
or schema changed.**

### The panel was there — and unfindable (`WI-0185`, `DEC-137`)

Measured before changing anything, against the running image: the docked panel occupied `[276, 1162, 1004, 38]` in a
1280×1200 viewport — flush with the bottom edge, full width — and `elementFromPoint` at the centre of its bar returned
`BUTTON.piq-diagnostics-toggle`. It worked; a 38-pixel strip at the extreme bottom of the window simply does not read as
the diagnostics surface.

| Claim | Evidence |
| :--- | :--- |
| The drawer offers Diagnostics, above Settings, with a count when there are issues | `PiqNavDrawer` renders `.piq-nav-diagnostics` before `.piq-nav-settings`; the badge appears only while `HasIssues` |
| Activating it opens the docked panel without navigating | the diagnostics route clicks the entry and observes `aria-expanded="true"` and the entries/empty state — both themes |
| The bar says what it does | the collapsed bar reads **Show**, the expanded one **Hide**; the route reads **Hide** after opening |
| One state behind both controls | `PiqDiagnosticsView` (scoped) is read by the panel and written by the drawer and the auto-expand rule; the panel's private `expanded` field is gone; `TheDiagnosticsPanelIsReachableFromTheDrawerAndSharesOneState` |
| A new issue still opens it | the growth rule calls `View.Expand()`; `PiqDiagnosticsTests` keeps the rule |
| No new storage key | the view is per page; the only browser key remains `piq-theme` |

### One theme control (`WI-0186`, `DEC-136`)

| Claim | Evidence |
| :--- | :--- |
| The top bar has no theme control | the shell route asserts the bar's text does not match `/theme/i` — observed `false`; `TheTopBarNoLongerCarriesAThemeControl` |
| The theme still changes, and the charts still follow | the settings route flips `html[data-theme]` inside the modal (dark in the light run, light in the dark run); the Apex and Plotly colour assertions are unchanged and green |
| The bar no longer depends on the theme service | `PiqTopAppBar` injects only the session and navigation; no `piq-theme.js` import, no `PiqChartTheme` |
| `DEC-127` is amended, not reversed | the palette, the light default, the `piq-theme` key and the pre-paint script are untouched |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **674 passed / 0 failed** — 672 plus **2 facts**, with the collapsible-panel fact updated to the shared state |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** — unchanged; no API, route or schema touched |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **8 routes / 37 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **8 routes / 37 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | **`piq/webapi:3.3.12`**, id `sha256:7c2277671b3cee0a12fddc9bfc567a9199e9f660599ccd9623098fa763171df1`, **158 063 829 B**, **347 files** |

### Limits

* **The panel is still at the bottom edge.** This wave makes it findable and labelled; it does not move it again.
* **The count badge is a live subscription** in the drawer (`Diagnostics.Changed`), which is why the drawer now implements
  `IDisposable`; a drawer left mounted across a session keeps the subscription until it is disposed with the page.
* **Discoverability is not reach.** The entry is in the drawer; a keyboard shortcut or a top-bar status chip would still
  be a new decision.

## WAVE-3.15 · Work Items `WI-0187`, `WI-0188`, `WI-0189` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.15` — opened by `DEC-138`, `DEC-139` and `DEC-140` on the human lead's directions: dock the
diagnostics panel to the **right side of the window** and take it out of the drawer; put a **user button at the far
right** of the top banner with sign-in/out inside and the account as one short word; keep the agent-reasoning control to
the areas it applies to. *Scope*: the shell's right dock and its top bar. **No route, package, storage key or schema
changed.**

### The right dock (`WI-0187`, `DEC-138`)

| Claim | Evidence |
| :--- | :--- |
| It is docked to the window's right edge | the shell route computes the panel's right edge against `main.piq-main` and its top/bottom against it: the literal **`right|full-height|static`** |
| Collapsed, it is a rail | `.piq-diagnostics` is `2.75rem` wide, a flex column with `border-left`, no margin and no `position`; the rail renders the dot, a vertical **Diagnostics** label, the counts and a chevron |
| The rail opens it | the diagnostics route clicks `.piq-diagnostics-rail` and observes `aria-expanded="true"`, the entries/empty state and the header's **Hide** |
| It left the tray | the shell route asserts the drawer holds **no** `.piq-nav-diagnostics`; `TheDiagnosticsPanelIsDockedToTheRightEdgeAndNotInTheDrawer` fails if it comes back |
| The page keeps its own scroll | `.piq-main` is a row; `.piq-main-scroll` owns `overflow-y: auto`; expanded, the panel takes `min(24rem, 40vw)` and the page narrows |
| A new issue still opens it | the growth rule calls `View.Expand()`; `PiqDiagnosticsTests` keeps the rule |

### The user menu (`WI-0188`, `DEC-139`)

| Claim | Evidence |
| :--- | :--- |
| The account is one short word | the shell route reads the far-right button's text as **Analyst**; `PiqDisplayName.Short` has **7 theory cases** (`Development Analyst` → Analyst, `Development PM` → PM, `Development Admin` → Admin, `Analyst` → Analyst, `Jane Doe` → Jane, blank and null → Account) |
| Sign-out is inside, not on the bar | the popover (`role="menu"`) holds the full display name, the capability summary and **Sign out**; the bar has no Sign out button and no full-sentence label (`TheTopBarEndsInAOneWordUserMenuWithSignOutInside`) |
| It closes deliberately | Escape, the transparent backdrop and sign-out all close it; focus moves into it when it opens |
| Signed out, the same control signs in | the same class is a Sign in link when no credential is held (source fact; the render check runs signed in) |
| No new storage key | nothing is persisted; the label is derived from the session the platform issued |

### The agent control (`WI-0189`, `DEC-140`)

| Claim | Evidence |
| :--- | :--- |
| It is disabled when nothing is selected | the shell route asserts `button.disabled` is **true** on the list page before a selection; the title says "Select an opportunity to ask for its reasoning" |
| A selection enables it | `disabled="@(Session.SelectedOpportunityId is null)"`, and the session's `Changed` (raised on a selection) repaints the bar |
| The drawer is unchanged | `DEC-065`'s named empty state remains; the platform still exposes no recorded turns (`WI-0095`) |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **682 passed / 0 failed** — 674 plus **8 cases** (7 display-name theory cases + 1 shell fact; the bottom-dock and drawer facts were replaced) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** — unchanged; no API, route or schema touched |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **8 routes / 39 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **8 routes / 39 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | **`piq/webapi:3.3.13`**, id `sha256:a9f4d59336b2559332a371afb399c56df054862625d98e25f84e8ebe01b2635f`, **158 069 061 B**, **347 files** |

### Limits

* **The rail is permanently 44 pixels** of the window: the cost of "always addressable without a tray".
* **Expanded, the panel takes up to 40% of the width** and the page narrows; at a narrow viewport that is a real squeeze
  and a width breakpoint for the rail/panel is the next refinement if it bites.
* **No keyboard shortcut** focuses the panel; it is reachable by tabbing to the rail.
* **The signed-out state of the user control is a source fact**, not a rendered observation: the render check signs in to
  prove the pages, and signing out would empty them.
* **`WI-0182` (add an opportunity) remains `PROPOSED`** with its plan and its recommendation.

## WAVE-3.16 · Work Item `WI-0190` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.16` — opened by `DEC-141` on the human lead's repeated direction: dock the expandable
diagnostics panel to the **far right of the browser window**. *Scope*: the dock's anchoring. **No route, package,
storage key or schema changed.**

### The window-edge dock (`DEC-141`)

`DEC-138` had docked the panel to the right edge of the *main panel*, which is the far right of the page column, one
layout box in from the window edge and starting below the banner. This wave anchors it to the viewport:

| Claim | Evidence |
| :--- | :--- |
| It is at the window's right edge, full height | the shell route asserts the literal **`window-right|window-height|fixed`**: right edge = `window.innerWidth`, top = `0`, bottom = `innerHeight`, computed `position: fixed` |
| The shell reserves its width | `.piq-shell` carries `padding-right: 3rem` closed and `min(22rem, 40vw)` open; the banner, drawer and page end at the rail |
| The user menu is not covered | the route hit-tests the user button's centre and finds the button itself |
| It opens and closes from the rail | the diagnostics route clicks `.piq-diagnostics-rail`, observes `aria-expanded="true"` with the entries/empty state and Hide, then restores |
| It still opens on a new issue | the growth rule calls `View.Expand()`; the shell repaints to reserve the wider dock |
| No new storage key, no package | the open state is per page (`PiqDiagnosticsView`); no `PackageReference` added |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **681 passed / 0 failed** — 682 minus the superseded in-layout placement fact |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** — unchanged |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **8 routes / 40 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **8 routes / 40 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.14`**, id `sha256:ecee98a70c1adc8edeed4cb3db9cea4b8343ee881ac8982a69f418ad6f7cffa2`, **158 069 226 B**, **347 files** |

### Limits

* **The rail reserves 3rem of the window permanently** and the open panel up to 40% of the width; the page narrows by
  that amount while it is open.
* **The dock sits above the page** (`z-index: 25`) but below the agent drawer (30) and the settings modal (60), so those
  two can cover it while they are open.
* **No keyboard shortcut** focuses the dock; it is reachable by tabbing.
* **`WI-0182` (add an opportunity) remains `PROPOSED`** with its plan and its recommendation.

## WAVE-3.17 · Work Item `WI-0191` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.17` — opened by `DEC-142` on the human lead's direction: keep the dock at the far right, start
it **below the main banner**, title it **"Diagnostics" only**, and give the button padding so the dot does not sit
against the border. *Scope*: the dock's anchoring, its label and its spacing. **No route, package, storage key or schema
changed.**

### The dock below the banner (`DEC-142`)

| Claim | Evidence |
| :--- | :--- |
| It starts below the banner, at the window's right edge, down to the bottom | the shell route asserts the literal **`window-right|below-banner|to-bottom|absolute`**: right = `window.innerWidth`, top = the top bar's bottom, bottom = `innerHeight`, computed `position: absolute` |
| The page reserves its width | `.piq-main` has `padding-right: 3rem` closed; `.piq-shell.has-diagnostics-open .piq-main` widens it to `min(22rem, 40vw)`; the route asserts the scroll area ends left of the dock |
| The title is one word | the rail's `.piq-diagnostics-rail-label` text is exactly **Diagnostics**; the counts left the rail and render as a `.piq-diagnostics-status` line only when open |
| The dot clears the border | the rail is a `3rem` column with `padding: 1.4rem 0.6rem` and a `1.1rem` gap; the open header has `padding: 0.5rem 0.75rem` |
| It opens and closes from the rail, and reports its status when open | the diagnostics route clicks the rail, asserts `aria-expanded`, the entries/empty state and Hide; the shell's expand step asserts the status line ("no issues") |
| No new storage key, no package | the open state stays in the scoped `PiqDiagnosticsView` |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **681 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** — unchanged |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **8 routes / 41 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **8 routes / 41 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.15`**, id `sha256:b4727e86ffd266fb69dc36ab800d6ddbf38a01552ca98cbf25e7ce6fa8f81bab`, **158 070 289 B**, **347 files** |

### Limits

* **The rail still reserves 3rem of the workbench width**; open, the page narrows by `min(22rem, 40vw)`.
* **The counts are only visible when the panel is open** — the rail is the single word plus the severity dot.
* **The dock starts below the banner**, so the banner's right end is free for the user menu; the two do not overlap.
* **`WI-0182` (add an opportunity) remains `PROPOSED`** with its plan and its recommendation.

## WAVE-3.18 · Work Item `WI-0192` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.18` — opened by `DEC-143` on the human lead's requirement: the panel must **not hide or
overlap anything** and must sit **below the top banner**. *Scope*: the dock's layout participation. **No route, package,
storage key or schema changed.**

### The dock in the layout (`DEC-143`)

`DEC-142` had anchored the dock absolutely and compensated with page padding — a reservation, not a layout: any surface
that did not honour the padding could still meet the panel. This wave makes it a **column of the workbench**.

| Claim | Evidence |
| :--- | :--- |
| It cannot cover the page | the panel is `flex: 0 0 auto` in the workspace row with **no `position`, `z-index` or offsets**; the shell route asserts computed `position` **`static`** and the literal **`window-right|below-banner|to-bottom|static`** |
| It sits below the banner | its top equals the top bar's bottom (same assertion) |
| It is at the window's right edge | its right equals `window.innerWidth` (same assertion) |
| The page is never covered, closed or open | the page's scroll area ends left of the dock before and after expanding — the expand step returns `true|true` |
| It still opens and closes from the rail, titled Diagnostics | the diagnostics route clicks the rail, observes `aria-expanded`, the entries/empty state and Hide; the rail label is exactly **Diagnostics** |
| No new storage key, no package | the open state stays in the scoped `PiqDiagnosticsView`; no `PackageReference` added |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **681 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** — unchanged |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **8 routes / 42 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **8 routes / 42 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.16`**, id `sha256:f16dc76aaf0518952001cbfbb93ff708bc6ad4c02c6c2b79bde6d9edaadd6bbc`, **158 069 466 B**, **347 files** |

### Limits

* **The rail reserves 3rem of the workbench width** and the open panel `min(22rem, 40vw)`; the page reflows by exactly
  that amount.
* **The agent-reasoning drawer and the settings modal are overlays** and can cover the dock while open — they are
  transient surfaces, not the page.
* **`WI-0182` (add an opportunity) remains `PROPOSED`** with its plan and its recommendation.

## WAVE-3.19 · Work Item `WI-0193` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.19` — opened by `DEC-144` on the human lead's report that there is no clear path to onboard a
symbol, and recording the lead's request for a diagnostics trace level as `WI-0194` (`DEC-145`, proposed). *Scope*: the
one onboarding route and the one client write. **No migration, no package.**

### Tracking a ticker (`DEC-144`)

| Claim | Evidence |
| :--- | :--- |
| A ticker becomes a tracked opportunity through the existing single write path | `OpportunityOnboardingService` resolves `GetSecurityIdentityAsync` and calls `ICanonicalIngestionService.IngestAsync` with `OpportunityId = Guid.Empty`, the documented create-on-resolve mode — no second way to mint a row |
| The form is where a reader looks | the **Track a new opportunity** panel at the top of the opportunities page (symbol field + button); the screening workbench carries a signpost to it |
| It works against the running host | `POST /api/opportunities {"symbol":"MSFT"}` → **201**, `{"outcome":"Created","symbol":"MSFT","barsRecorded":63,"note":"63 recorded sessions were read."}`; the list now reads **MSFT — Microsoft Corporation / Technology** |
| Refusals are refusals | 409 with the existing identifier for a tracked symbol (checked before any provider call); 400 for a malformed symbol; 403 for `analyst` (no `Opportunity.Update`); 401 without the application token; 503 when no provider is configured; 422 when the provider refuses — integration facts cover 401/403/400/409 |
| The actor is recorded | the ingestion job id is `onboarding:{principal}`; provenance names who asked for the row, and no new table was needed |
| The client has exactly one write | `PiqApiClient.AddOpportunityAsync`; `DEC-090`'s read-only posture is amended for that call only |
| Empty input never reaches the platform | the render check clicks **Add opportunity** with a blank field and reads the client's own refusal |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **695 passed / 0 failed** — 681 plus **14 onboarding cases** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **158 passed / 0 failed** — 154 plus **4 route facts** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **8 routes / 47 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **8 routes / 47 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.18`**, id `sha256:8a209fc7bb7b0fc88cfd5e42eb8629efcbb44393d5f6379077ecb3a617fc5a76`, **158 071 356 B**, **347 files** |

### Limits

* **The onboarding route needs a configured market-data provider.** The hosted group has Yahoo configured; a host
  without one answers 503 with the named absence rather than failing silently.
* **The 201 path was proved against the running host, not in the integration suite**, because the suite must not depend
  on a network call. The suite proves the four deterministic refusals.
* **The provider is the authority on the symbol.** The shape check only refuses what no provider could resolve.
* **No new audit table.** The actor travels in the ingestion job id; a dedicated audit table would be a migration and its
  own decision.
* **`WI-0194` (trace level) is `PROPOSED`**, with `DEC-145` drafted: Failures / Workflow / Verbose, stored under
  `piq-trace`. *(Delivered by `WAVE-3.20` on 2026-11-29; see the `WAVE-3.20` section.)*

## WAVE-3.20 · Work Item `WI-0194` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.20` — opened by `DEC-145` on the human lead's request for "a setting option to define the
level of traceability … to see the workflow of any work that is being performed". *Scope*: the client's diagnostics
trace level — a display preference, stored per browser, admitted by the one sink. **No route, migration, package,
schema or server-side change.**

### The trace level (`DEC-145`)

| Claim | Evidence |
| :--- | :--- |
| The default is Failures only and behaves exactly as today | `PiqDiagnostics.TraceLevel` starts at `PiqTraceLevel.Failures`; `PiqDiagnosticsTests.TheDefaultIsFailuresOnlySoInformationIsNotRecordedAtAll` proves an Info report returns `null` and publishes nothing, while a warning is recorded. The render check's `settings` route reads **Failures only \| Workflow \| Verbose** with the first selected; the `shell` route's opened panel still reads **no issues** |
| Workflow records one information entry per successful call | `PiqApiClientTests.ASuccessfulCallAtWorkflowRecordsExactlyOneInformationEntry`: a `GET /api/opportunities` at Workflow yields **one** `Info` entry containing the method, path, **200** and `ms`; the render check's `trace` route (a fresh load with `piq-trace = workflow`) shows `GET /api/opportunities answered 200 in 36 ms` and `GET /api/security/me answered 200 in 24 ms` |
| Information is never an issue and never opens the panel | `PiqDiagnosticsTests.WorkflowAdmitsInformationAndStillCountsOnlyIssues` (counters stay 0, `HasIssues` false). The render check's `trace` route leaves the panel **collapsed** (the rail is asserted) after two traced calls, the dot class is `piq-diagnostics-dot is-quiet`, and the opened status line reads **no issues** — `DEC-129`'s issue-driven auto-expand did not fire |
| Verbose adds navigation and session lifecycle lines | `PiqDiagnosticsTests.VerboseIsTheOnlyLevelThatAdmitsALifecycleLine` (`TraceVerbose` is null at Failures and Workflow, recorded at Verbose). The `trace-verbose` route (fresh load with `piq-trace = verbose`) shows `Info Navigation Opened /`, `Info Session Restored the stored session for Development Analyst.` and the API entries, beside **no issues**; the `trace` route proves a Workflow load records **zero** navigation lines |
| The choice survives a reload | `settings-trace` chooses **Workflow** in the modal and observes `localStorage.getItem('piq-trace') === 'workflow'`; `trace` is a **new page load** in the same browser that reads the stored value during startup and records its calls at Workflow. `PiqTraceContractTests.TheLevelIsReadBeforeTheFirstTraceAndBeforeTheSessionRestore` pins the read before the session restore |
| Failures are recorded at every level | `PiqDiagnosticsTests.FailuresAreRecordedAtEveryLevel`: a warning and an error are admitted at Failures, Workflow and Verbose. `AFailedCallIsStillOneEntryAndItCarriesItsElapsedTime` proves a refusal is one warning entry (not an Info duplicate) carrying `404 … ms` |
| The sink keeps its 200-entry bound | `PiqDiagnosticsTests.TheSinkIsBoundedAndItsCountersFollowWhatItDrops`, `InformationIsBoundedWhenItIsTheOnlyThingHeld`; **200** is `PiqDiagnostics.Capacity` |
| Information never evicts a failure | `PiqDiagnosticsTests.InformationNeverEvictsAFailureAndIsDroppedWhenThereIsNoRoom` (full of errors → the Info report returns `null`, 200 errors remain) and `InformationSharesTheBoundAndIsEvictedBeforeAnyFailure` (an issue displaces the oldest Info first) |
| `piq-trace` is the only new stored preference | `PiqTraceContractTests.OneModuleOwnsTheThirdKeyAndTheQuietDefault` (`const StorageKey = 'piq-trace'`), `TheSettingsModalOffersTheThreeExactLabelsAndWritesThroughOneService` (the modal has no `localStorage`), `TheLevelIsReadBeforeTheFirstTraceAndBeforeTheSessionRestore` (one service, one module). The only new client files are `piq-trace.js`, `PiqTraceStorage.cs`, `PiqTracePreference.cs` and `PiqTraceLevel.cs` |
| The trace is at the one boundary and carries no credential or query value | `PiqTraceContractTests.TheTraceHappensOnceAtTheApiBoundaryAndNeverNamesAQueryValue` (one `_diagnostics.Trace(` call, `AbsolutePath`, no `PathAndQuery`); `PiqApiClientTests.TheTraceAndTheFailureNameThePathAndNeverAQueryValue` proves a `covered call` search never appears in the entry and no message contains `?` |
| No package and no API change | no `PackageReference` changed; `git diff --stat` touches only the client, its tests, the render tool and documentation; the integration suite is unchanged at **158** |
| It survives the browser build and the served image | image `piq/webapi:3.3.19` carries the new module (the render check ran against the served bundle); hosted smoke **14 claims**; seam **7 checks** |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **713 passed / 0 failed** — 695 plus **18** trace-level facts |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **158 passed / 0 failed** — unchanged |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **11 routes / 69 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **11 routes / 69 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.19`**, id `sha256:715d91151af029e57e18d8285b99f2ab0de5b542aebe641259626b47d5329e86`, **158 092 061 B**, **350 files** |

### Limits

* **Information is bounded, not guaranteed.** It shares the 200-entry capacity, is the first eviction candidate, and is
  dropped rather than evicting a failure when the sink is full of issues. A page already holding 200 failures records no
  workflow lines — by decision (`DEC-145` point 5).
* **Workflow traces successful calls only.** A refusal keeps the one warning/error entry it always had, now carrying its
  elapsed time; it is not duplicated as Information.
* **The route is the path only.** Two calls to the same route with different query values are indistinguishable in the
  trace, deliberately: a search phrase is not a diagnostic surface (`DEC-145` point 4).
* **The level is per browser and per origin**, not per principal; it travels in `localStorage` with no server record, so
  another browser or another origin starts at the quiet default.
* **Nothing leaves the browser.** No telemetry, no server-side log and no cross-tab synchronisation; the sink is the same
  page-scoped sink `WAVE-3.10` introduced.
* **The render check gained a `route.storage` hook** so a route can be loaded with a stored level; that is tooling, not
  a client feature.
* **The image default tag in `tools/Build-PiqImage.ps1` was stale (`3.3.6`)** and is now `3.3.19`, matching
  `compose.hosted.yaml`; the command in the kickoff therefore builds the tag the group runs.

## WAVE-3.21 · Work Item `WI-0195` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.21` — opened by `DEC-146` (accepted: points 4 and 9 settled by the human lead) on the lead's
request "I need to be able to remove or archive a ticker (symbol)". *Scope*: a ticker can be **archived** — it leaves the
default list and its count, every scheduled ingestion job stops polling it, its history stays readable — and **restored**,
with the same identifier. Two nullable columns on `Opportunities`, one filtered list contract, two routes under
`Opportunity.Update`, restore-on-re-onboard, two readers that skip archived rows, one client action with a confirmation and
a **Show archived** filter. **No package, no new table, no new capability, no security configuration, no purge.**

### The archive lifecycle (`DEC-146`)

| Claim | Evidence |
| :--- | :--- |
| The default list excludes archived rows and its total agrees | `OpportunityArchiveRouteTests.AnArchivedTickerLeavesTheListAndItsTotalAndStaysReadableById` reads the seeded symbol through the route: after the archive the same query answers **0 items / totalCount 0**. The filter is applied once, in `OpportunityRepository.Apply`, which `QueryAsync` and `CountAsync` share — a page and its total cannot disagree about what "the tracked list" holds |
| `includeArchived=true` includes them | the same fact: `?symbol=…&includeArchived=true` answers **1 item / totalCount 1** with `archivedAt` and `archivedBy`; `OpportunityArchiveTests.TheOrdinaryListDoesNotAskForArchivedRowsAndTheFilterDoes` pins that the client sends `includeArchived=true` only when asked (`/api/opportunities?skip=0&take=50` vs `…&includeArchived=true`) |
| An archived ticker stays readable by id and by symbol | the same integration fact: `GET /api/opportunities/{id}` **200** and `GET /api/opportunities/by-symbol/{symbol}` **200** while archived. `FindByIdAsync`/`FindBySymbolAsync` carry no archive filter — that is what lets onboarding find the row to restore (`DEC-146` point 5) |
| Restore returns it to the list with the same identifier | the same fact: `POST …/restore` answers `Restored`, `changed = true`, the same GUID, `archivedAt` null, and the default query answers **1 item** again. `OpportunityArchiveTests.RestoringAnArchivedTickerReportsTheRestoreAndKeepsTheIdentifier` pins the mapping |
| Re-onboarding an archived symbol restores it and never inserts a second identity | `OpportunityArchiveRouteTests.OnboardingAnArchivedSymbolRestoresItWithTheSameIdentifier`: after the archive, `POST /api/opportunities` answers **200** with outcome `Restored` and the seeded id (not 201, not 409), the list holds it again, and the store holds **1** row for that symbol. `OpportunityArchiveTests.ReOnboardingAnArchivedSymbolRestoresItWithoutResolvingAProviderOrIngesting` uses a registry and an ingestion service that throw if reached: a restore needs neither a provider nor a canonical write |
| A repeat call is a 200 no-op that reports the state | `OpportunityArchiveRouteTests.ARepeatedArchiveIsANoOpThatReportsTheStateItFound`: second archive `AlreadyArchived` / `changed = false` with the **first** instant and principal intact; second restore `AlreadyTracked`. `OpportunityArchiveTests.ARepeatArchiveIsANoOpThatReportsTheStateRatherThanAnError` pins the same rule in the service |
| Ingestion stops: the two readers skip archived rows | `OpportunityArchiveRouteTests.TheScheduledReaderStopsSeeingAnArchivedTicker` resolves `ITrackedOpportunityReader` from the host: the archived symbol is absent, a second tracked symbol is present. `TrackedOpportunitiesTests` (**3 facts**) pins the one shared predicate `Tracked()` that the reader and `MemoryMaintenanceJob` both apply |
| The capability is the existing one; only an unknown id is a 404 | `OpportunityArchiveRouteTests` proves **401** without the application token, **403** for `analyst` (which holds `Opportunity.Read`, not `Opportunity.Update`) and **404** for an unknown identifier on both routes. No capability was added |
| `IsActive` is not overloaded | `OpportunityArchiveTests.TheListSummaryCarriesTheArchiveStateAndIsActiveStaysTheMarketValue`: an archived summary reports `IsArchived`, keeps the **market's** `IsActive = true`, and the ingestion path is unchanged — a provider fetch can no longer flip an archive flag, because the flag is not `IsActive` (`DEC-146` point 8) |
| Two columns, one migration, no table | `20261129201125_WAVE21_OpportunityArchive` adds `ArchivedAt datetimeoffset null` and `ArchivedBy nvarchar(128) null`; `dotnet ef migrations list` shows **9**; the migrated schema is **36** tables (the local store's **47** = 36 + Hangfire's 11; the hosted store, whose scheduler is disabled, is **36 / 9** with **0** archived rows after the run) |
| The client gains the action, the confirmation and the filter — and no storage key | render check `opportunities-archive` and `opportunities-restored` (below): the row action is **Archive**, **no control on the page says Delete**, the confirmation names the consequence, the archived row leaves the default list, and the filter brings it back with `Tracked` again after the restore. No `localStorage` call or key was added; `piq-theme`, `piq-session` and `piq-trace` remain the only three |
| The second client write is a recorded decision | `DEC-146` point 4 and point 9, and the **Amended 2026-11-29** paragraph inside `DEC-090`: two writes, each with its own decision, neither implied by the code |
| Nothing was purged | no `DELETE` route, no cascade, no catalog or search deletion: the row keeps its history and the PostgreSQL projection is left as it stands. Erasure remains `WI-0196`, `PROPOSED` |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **730 passed / 0 failed** — 713 plus **17** archive facts (14 + 3) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** — 158 plus **7** route facts |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **13 routes / 80 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm -Theme dark` | **13 routes / 80 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the default `analyst`) | **11 routes / 69 assertions**, exit 0 — the two archive routes are **skipped by name**, because the analyst holds no `Opportunity.Update` |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.20`**, id `sha256:8c9ff325a66bbfbe3c4b5134b41bd4d3679ebe8f99401f6284b63901653fbf70`, **158 100 211 B**, **350 files** |

**Render evidence, in the recorded output:** `opportunities-archive` asserts the **Show archived** filter, a tracked row
offering **Archive** and **0** controls saying Delete; its action clicks `Archive`, confirms, and waits until the row is
gone (the route fails with `the archived ticker is still in the default list` if it is not); its assertions then prove the
row left the list, the note reads "… is archived … nothing was deleted", and the ordinary read did not ask for archived
rows. Its restore step turns the filter on, waits for the row with `data-archived="true"`, clicks **Restore**, confirms,
and waits until `data-archived="false"` with the filter off again. `opportunities-restored` re-reads the page: the row is
in the default list, its state reads **Tracked**, **Archive** is offered and **Restore** is not.

### Limits

* **Archive is not erasure.** The row, its thesis, its bars, its news and its search documents are kept; only polling and
  reindexing stop. Removing the evidence is `WI-0196` (purge), which is destructive and needs its own authorization.
* **The two columns are a state, not an audit trail.** A second archive does not rewrite the first instant or principal,
  and no history of archives is kept — a lifecycle audit table would be its own migration and decision (`DEC-146` point 2).
* **Restore does not backfill.** New bars arrive on the next scheduled run, not on the restore call; the recorded history
  simply resumes.
* **The unique symbol index owns restore.** An archived ticker still owns its symbol, so it can never be re-created as a
  second identity; "add it again" restores, and a 409 is reserved for a symbol that is currently tracked.
* **The render check's archive routes need `pm` or `admin`.** The default `analyst` run names the absence and skips them
  rather than asserting a refusal and calling it the feature; the fixture repair (before and after the run) keeps
  `SMOKE-ZZ` tracked even if a route fails midway.
* **`ArchivedBy` is a principal name, bounded at 128 characters**, truncated by the writer. It is not a foreign key and
  there is no per-archive record.

## WAVE-3.22 · Work Item `WI-0197` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.22` — opened by `DEC-147` (accepted) on the human lead's request that "when tracing a request
like archiving a group should be created for this particular group of tasks instead of just listing a bunch of calls", and
that "the HTTP request URL/URI … should be in a line below" inside each API call. *Scope*: the diagnostics panel's
presentation of what it already records — an action's calls become one group, and each call's route moves to its own row.
**Client only: no route, no schema, no storage key, no package.**

### The group and the route row (`DEC-147`)

| Claim | Evidence |
| :--- | :--- |
| An action's calls are one group, named for the action | `OpportunityArchiveTests` drives the page's archive through the API; the render check's `opportunities-archive` route (Workflow tracing on) clicks **Archive**, confirms, and waits for `.piq-diagnostics-group`; it then asserts the group's label reads **Archive SMOKE-ZZ**, that its header counts the calls (`… call …`), that the group holds the `/archive` POST, and that a **Restore SMOKE-ZZ** group appears after the restore step (the step fails unless it does) |
| The scope stamps exactly what happened inside it | `PiqDiagnosticActivityTests.EntriesRecordedDuringAnActionCarryItsIdentifierAndLaterOnesDoNot` (two entries stamped, the next one after the scope closes unstamped); `ANestedScopeStampsTheInnermostActionAndTheOuterOneResumes` (nesting, and the outer action resumes) |
| A group closes with its counts, duration and outcome | `TheActivityClosesWithItsCallCountItsDurationAndWhetherItFailed` (`2` calls, `1` issue, `IsComplete`, `Failed`, a non-negative `Duration`); `ADisposedScopeClosesItsActivityOnce` (a double dispose closes once) |
| A refused action still closes its group | the same fact: the warning recorded inside the scope is the action's issue, and the group reports `Failed`; the panel styles a failed group with the caution border |
| Grouping changes nothing about levels, counters or the bound | `TheQuietDefaultRecordsNothingInsideAnActionEither` (at Failures an Info trace inside a scope records nothing and the group's count is `0`; `HasIssues` false); `PiqDiagnosticsGroupContractTests.TheSinkKeepsOneBoundForEntriesAndOneForActions` (`Capacity = 200`, `ActivityCapacity = 50`); the WAVE-3.20 facts for eviction and counters are unchanged and still green |
| The route is its own row, never part of the message | render check `opportunities-archive`: **no message line repeats the route** (`route-separate`), the route is `below` the message row and spans the entry's grid (`below|1|-1`), and the group carries the call routes; `PiqDiagnosticsGroupContractTests.TheRouteIsItsOwnRowInsideTheEntryAndNeverPartOfTheMessageLine` pins the markup (`Entry.Route` in `.piq-diagnostics-route`, absent from the message span, `grid-column: 1 / -1`, `word-break`), and `TheApiBoundaryPassesTheRouteSeparatelyAndKeepsItPathOnly` pins `route: Route(request)` and the absence of `{Route(request)}` from the message |
| The route is still the path only | `PiqApiClientTests.TheTraceAndTheFailureNameThePathAndNeverAQueryValue`: the trace's `Route` is `/api/memory/search` with no `covered call` and no `?`; the refusal's is `/api/opportunities` with no `skip=`; neither message carries `/api/`. `DEC-145` point 4 stands |
| Ungrouped entries still render as single lines | `PiqDiagnosticsGroupContractTests.ThePanelRendersAnActionAsOneBlockThroughOneEntryView` (one entry view used by both branches — `2` usages, so two markups cannot drift); the render check's `trace` route still reads the page-load calls, and `opportunities-restored` still finds the tracked row |
| The labels are written by the call site | `TheActionsThatDriveCallsOpenOneScopeEach`: `Diagnostics.BeginActivity($"Track {symbol}")` and `Diagnostics.BeginActivity($"{(request.Restore ? "Restore" : "Archive")} {request.Symbol}")`, each disposed by a `using` declaration |
| No storage key, no server change, no package | `git diff` touches the client, its tests, the render tool and documentation only; `piq-theme`, `piq-session` and `piq-trace` remain the only keys; the integration suite is unchanged at **165** |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **741 passed / 0 failed** — 730 plus **11** facts (6 activity + 5 contract) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** — unchanged |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **13 routes / 86 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm -Theme dark` | **13 routes / 86 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the default `analyst`) | **11 routes / 69 assertions**, exit 0 — the two archive routes are skipped by name (no `Opportunity.Update`) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.21`**, id `sha256:2767a8f0691e6295c7eaf5bff49c3f56163e1e7737d755ef5475b2ed3103e417`, **158 120 274 B**, **350 files** |

**Render evidence, in the recorded output:** with Workflow tracing on, the archive route's group header reads
**Archive SMOKE-ZZ** with `… call(s) …`, its entries carry the `/api/opportunities/…/archive` POST and the list reload;
`route-separate` proves no message line contains `/api/`, and `below|1|-1` proves the route element sits on the row below
the message and spans the entry's grid columns. After the restore step the first group is **Restore SMOKE-ZZ**, so both
directions of the action are grouped.

### Limits

* **Grouping is presentation.** The sink still records only what the level admits, the counters still measure issues, the
  200-entry bound and its eviction order are unchanged, and Information still never opens the panel.
* **Only the actions that drive calls open a scope** — archive/restore and onboarding. A page load, a navigation and a
  session line are not one action and stay single lines (`DEC-147` point 3).
* **Nesting stamps the innermost scope**; the panel groups by the stamped identifier, so an inner action renders as its own
  block inside the outer one's run of lines.
* **A group's counts are what the sink recorded**, not what it still holds: an evicted entry does not rewrite the header.
* **The activity list is bounded at 50** and in memory; a reload forgets every group, as it forgets every entry.
* **The route stays a path**, never a query value — the readability change moved it, it did not widen what is traced.
* **No new storage key, no server change, no package.**

### Refinement · Copying one group, or the whole panel (`WI-0198`, `DEC-148`)

*Session*: `Stage-3-Wave-3.22-Refinement` — opened 2026-11-29 on the lead's request that "each group can be copied
individually or all of them". *Scope*: the panel's copy path only; the grouping, the trace levels and the sink are
untouched. **Client only: no route, no schema, no storage key, no package.**

| Claim | Evidence |
| :--- | :--- |
| A group's Copy copies that action and nothing else | `PiqDiagnosticsTextTests.OneGroupCopiesItsHeaderAndItsOwnEntriesOnly`: the **Archive PIQX** block's text starts with `Archive PIQX · `, holds its own two calls and the `/archive` route, and contains **neither** the neighbouring `Restore PIQX` header **nor** its `/restore` route. `BothCopyControlsShareOneTextOwnerAndOneBridge` pins the per-group control in the header (`data-action="copy-group"`, `CopyGroupAsync(block)`) |
| Copy all copies the panel as it is shown | `TheDocumentWalksTheBlocksInTheOrderThePanelShowsThem` (newest first, one blank line between blocks, both headers present); `ThePanelRendersAnActionAsOneBlockThroughOneEntryView` and `BlocksSplitWhenTheActionChangesAndKeepEachRunTogether` (the panel and the copy read the same `Blocks`) |
| An entry keeps its route on its own line when copied | `AnEntryPutsItsRouteOnItsOwnLineAndKeepsItsDetail` (three lines: message without `/api/`, `    /api/opportunities/x/archive`, the detail); `AnUngroupedEntryIsCopiedAsAPlainLineWithoutAHeader` (no header line, the route still beneath) |
| One text owner, one browser bridge | `BothCopyControlsShareOneTextOwnerAndOneBridge`: the panel holds exactly **one** `InvokeAsync<bool>("copy"`, and both controls call `PiqDiagnosticsText.Group` / `PiqDiagnosticsText.All`; the owner exposes `Entry`, `Group`, `All` and `Meta` |
| The confirmation names what was copied, and a refusal is reported | the same fact pins `Copied {what}.` and `block.Activity?.Label`; the render check asserts the confirmation **is** `Copied Archive SMOKE-ZZ.` (the check grants the origin the clipboard write so the path is observable, and a browser that refuses still reports its refusal) |
| Nothing but the panel's text is copied | `DEC-148` point 5; the text is built from the sink's entries and their `Route`/`Detail` only — no credential, no body, no query value (the route stays `AbsolutePath`, `DEC-145` point 4) |
| The controls exist and work in the served bundle | render check `opportunities-archive`: **each group offers its own Copy**, the bar offers **Copy all**, and the group's Copy reports `Copied Archive SMOKE-ZZ.`; **13 routes / 89 assertions** per theme as `pm`; the analyst run is unchanged at **11 / 69** |

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **748 passed / 0 failed** — 741 plus **7** (6 text + 1 contract) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** — unchanged |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **13 routes / 89 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm -Theme dark` | **13 routes / 89 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the default `analyst`) | **11 routes / 69 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| Image | **`piq/webapi:3.3.22`**, id `sha256:da5f541735508e4b71973b50807ea2149ce38300ae17af3895af6a4d91fa81b9`, **158 120 048 B**, **350 files** |

**Limits.** The copy is text, not a file: no download, no JSON export. A group's copy is the group **as currently held** —
an evicted entry is not invented back into it. The clipboard is the browser's: a refusal is reported as a refusal. The
render check grants the origin the clipboard write so the path is observable in a headless browser; that is tooling, not a
client behaviour.

## WAVE-3.23 · Work Item `WI-0199` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.23` — opened by `DEC-149` (accepted) on the human lead's request that the line below an API
entry be "the whole `GET ... + URI`", and that "the whole URI with query parameters keys and values" be displayed there.
*Scope*: what the trace carries about a call — the whole request line, method and query included — in the panel and in the
copy. **Client only: no route, no schema, no storage key, no package.**

### The whole request line (`DEC-149`)

| Claim | Evidence |
| :--- | :--- |
| The first line carries neither the method nor the URI | `PiqApiClientTests.ASuccessfulCallAtWorkflowRecordsExactlyOneInformationEntry`: the message is `answered 200 in 41 ms`, with no `/api/` and no `GET` in it; the render check's `request-separate` proves no message line in the group carries a method or a path |
| The second line is the whole request line, method first | `PiqApiClientTests` asserts `entry.Request == "GET /api/opportunities?skip=0&take=25"`; the render check's `below\|1\|-1\|method` proves the element sits below the message, spans the entry's grid, and starts with a method, and its text assertion requires `GET /api/opportunities?skip=0&take=50` |
| Query keys **and values** are shown | the same assertions: `?skip=0&take=25`, `?skip=0&take=50`, and the memory search's `?q=covered%20call&take=20` — the phrase the reader searched is in the request line (`DEC-149` point 2, superseding `DEC-145` point 4 for this line) |
| A refusal carries the same request line | `TheTraceNamesTheWholeRequestLineWithItsQueryAndNoCredential`: the refused call's `Request` is `GET /api/opportunities?skip=0&take=50`, its message carries neither the method nor the path, and one call is still one entry |
| No credential is traced | the same fact rejects `bearer` and `app-token` in the request line; `PiqTraceContractTests` and `PiqDiagnosticsGroupContractTests` reject `Authorization` inside `SendAsync` — a token is a header, and a URI never carries one |
| The copied text carries the same line | `PiqDiagnosticsTextTests.AnEntryPutsItsWholeRequestLineOnItsOwnRowAndKeepsItsDetail`: three lines — the message (`answered 403 in 12 ms`, no `/api/`), `    POST /api/opportunities/x/archive`, the detail; `OneGroupCopiesItsHeaderAndItsOwnEntriesOnly` keeps the neighbouring action's request line out of the group |
| Grouping, levels, counters, bound and copy controls unchanged | the WAVE-3.22 and refinement facts are unchanged and still green; the render check's "each group offers its own Copy" and "Copy all" assertions still pass; `PiqDiagnosticsGroupContractTests.TheSinkKeepsOneBoundForEntriesAndOneForActions` |
| The standing decisions are amended, not silently broken | `DEC-145` point 4 carries the amendment inline, and `DEC-147` point 5 too: the path-only rule is superseded **for the request line only**, and the rest of both decisions stands |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **748 passed / 0 failed** — the facts reworded for the request line, no new item |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** — unchanged |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **13 routes / 89 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm -Theme dark` | **13 routes / 89 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the default `analyst`) | **11 routes / 69 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.23`**, id `sha256:7e147a883de1c895dea0cdf2c0218bb4b0dac903e28d087de621beccf2fb432b`, **158 120 278 B**, **350 files** |

**Render evidence, in the recorded output, for one archive:** the group header reads **Archive SMOKE-ZZ · 2 calls · 37 ms ·
no issues**; the group's first request line is **`GET /api/opportunities?skip=0&take=50`**, on the row below the message
(`below|1|-1|method`); `request-separate` proves no message repeats it; the group's Copy still reports **copied**.

### Limits

* **The query is now visible.** A memory search's phrase or an identifier appears in the panel and in a copied report; this
  is the lead's direction (`DEC-149` point 2), bounded by where the sink already lives — the page's own memory, no
  telemetry, nothing leaving the browser.
* **The request line is what the client sent**, not a server-side log: a redirect or a retry is shown as the call the
  client made.
* **No body, header or credential is traced**; the tokens are headers, and they never enter a URI.
* **No new storage key, no server change, no package.**

### Refinement · The action is offered only when the account may use it (`WI-0200`)

*Session*: `Stage-3-Wave-3.21-Refinement` — opened 2026-11-29 on the lead's report that archiving "keeps showing up". *Scope*:
the archive feature's own UI gate and its actor attribution. **No route, schema, storage key or package beyond the fix.**

| Claim | Evidence |
| :--- | :--- |
| Archiving was never broken on the server | host probe: as `pm`, `POST …/archive` → **200** `change=Archived`, `archivedBy = Development Portfolio Manager`; the default list → **totalCount 0**; `restore` → **200** `Restored`. The 403 for `analyst` is `DEC-146` point 3 working |
| An account without the capability is offered no action | render check `opportunities-read-only` (the analyst run): the row answers **0** Archive/Restore controls and `.piq-archive-readonly` names the capability — **12 routes / 71 assertions**, exit 0 |
| The page asks its own session, and the capability is named once | `OpportunityArchiveUiTests` (**3 facts**): `PiqClientCapabilities.OpportunityUpdate == "Opportunity.Update"`, the page calls `Session.Credentials.Can(PiqClientCapabilities.OpportunityUpdate)`, and both action buttons sit inside `@if (CanChangeTracking)` with **Read only** and the explanation in its place |
| A principal who holds it still archives, and the row leaves the list | the pm run is unchanged at **13 routes / 89 assertions**, including the archive group and the restore; `AnArchivedTickerLeavesTheListAndItsTotalAndStaysReadableById` asserts the archived row is absent from the default read and present under `includeArchived` |
| The archive names the account, not `unknown` | `OpportunityArchiveRouteTests` asserts `ArchivedBy == "Development Portfolio Manager"` in the route's answer **and** in the `includeArchived` read; the endpoint now reads `http.User.ToSecurityPrincipal().Name`, whose fallback covers `unique_name` (`DEC-146` point 2) |
| Onboarding's provenance had the same hole and is fixed with it | the same helper is used by `Actor(http)` for the onboarding route, so `onboarding:{principal}` now names the account; observed before the fix: `onboarding:unknown` on every run row |
| The standing decisions are executed, not rewritten | `DEC-146` points 1–3 already required `Opportunity.Update` and the principal's name; no new `DEC-` was taken, and the token/validation configuration was not touched |

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **751 passed / 0 failed** — 748 plus **3** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** — with the principal assertion |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **13 routes / 89 assertions**, exit 0 (light) and in dark |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **12 routes / 71 assertions**, exit 0 — `opportunities-read-only` added |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| Image | **`piq/webapi:3.3.24`**, id `sha256:507ed2c4a2e12493cd4a59590dc11b4ca1189bb21e55ccbf217ee5cb263034dc`, **158 118 570 B**, **350 files** |

**Limits.** An analyst still cannot archive — the capability model, now stated rather than discovered. `ArchivedBy` is the
display name, not the principal id, and there is still no per-archive audit row (`DEC-146` point 2). A browser holding the
previous bundle must hard-refresh after the image bump.

## WAVE-3.24 · Work Item `WI-0201` (validated 2026-11-29)

*Session*: `Stage-3-Wave-3.24` — opened by `DEC-150` (accepted) after the lead asked for the logical next step, chose the
thesis path and started it. *Scope*: the first increment of `WI-0112` — the decision, the capability gate, and a statement
you can save from the workbench. **No new table, migration, package, capability or BFF; `DEC-090` amended a third time,
narrowly.** The lifecycle, evidence and expectation writes were **split into `WAVE-3.25`** at the boundary (the budget
rule, said out loud).

### A thesis you can state (`DEC-150`)

| Claim | Evidence |
| :--- | :--- |
| A principal holding `Thesis.Modify` can state or edit the thesis | render check `workbench-thesis` as `pm`: `[data-role=thesis-editor]`, `#thesis-statement` and `[data-action=save-thesis]` each **1** (light and dark, **14 routes / 92 assertions**). Host probe: `pm` posted SMOKE-ZZ's statement — **200**, `thesisId` returned, `GET /api/thesis/{id}` read the same statement back with `confidence 45` |
| Every save is a revision against the principal | the probe's `GET …/revisions` answered **1** row whose `actorName` is *Development Portfolio Manager* — the route writes `ThesisContentRevisions` (`DEC-150` point 4), so no audit table was added |
| A save never drops a recorded assumption, risk or catalyst | `ThesisAuthoringTests.TheSubmissionCarriesTheRecordedChildrenThrough`: the submission from a recorded thesis keeps the assumption's **id**, statement, status, confidence and date, and the risk's and catalyst's recorded fields, while the statement and scores are replaced (`DEC-150` point 3) |
| An opportunity with no thesis can be given one | `ThesisSubmission.Draft` sends no children; the probe's symbol had no thesis and the route created it. The editor renders after both the read and the absence branches (`TheEditorIsRenderedForAnOpportunityWithNoRecordedThesis`) |
| A principal without the capability is offered no form, and is told why | render check `workbench-thesis` as `analyst`: **0** editor or Save controls and `.piq-thesis-readonly` naming `Thesis.Modify` (**13 routes / 73 assertions**); `analyst` POST to `/api/thesis` answered **403** in the probe |
| An empty statement is refused before the call, and a platform refusal is shown | `Enter the thesis statement` in the form's guard; a refusal path sets the platform's problem detail (`SaveThesisAsync`), the same shape as onboarding's |
| The write goes through the one boundary, traced as one action | `TheClientPostsTheWholeThesisThroughTheOneBoundary` (`HttpMethod.Post, "api/thesis"`, `JsonContent.Create(submission…)`, `request: RequestLine(request)`); the save opens one diagnostics activity, so its calls are one group (`DEC-147`) |
| Nothing wider changed | `DEC-090`'s amendment paragraph is the record of the third write; no route, schema, storage key or package beyond the client and its page |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **756 passed / 0 failed** — 751 plus **5** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** — unchanged |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **14 routes / 92 assertions**, exit 0 (light and dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **13 routes / 73 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.25`**, id `sha256:c5521d0931bfae78ecaad83afe5585bc26480d47dd30a781dd2aca329cd2f11b`, **158 139 406 B**, **350 files** |

### Limits

* **The statement and the two scores only.** Assumptions, risks and catalysts travel through unchanged; editing their lists,
  and the lifecycle, evidence and expectation controls, are `WAVE-3.25`.
* **`Thesis.Modify` is pm/admin.** An analyst reads and may recompute the health assessment (`Analytics.Execute`); drafting
  would need a new capability, which is a security-configuration change and was not taken.
* **The credential story is unchanged.** The write relies on the browser holding the application token (`DEC-128`), which a
  deployed browser cannot (`WI-0097`); the workbench states the limit rather than hiding it.

## WAVE-3.25 · Work Item `WI-0202` (validated 2026-12-05)

*Session*: `Stage-3-Wave-3.25` — opened on the lead's "work on WI-0202 now". *Scope*: the lifecycle move from the page —
the recorded available transitions become a control with the reason the platform requires, and the platform's refusals are
shown as their reasons. **Authorized by `DEC-150`**; no new decision. Split from `WAVE-3.24` at its close, and the
evidence/expectation surfaces remain `WAVE-3.26`.

### The move (`DEC-150`)

| Claim | Evidence |
| :--- | :--- |
| A principal holding `Thesis.Modify` moves a thesis along a recorded transition | host probe: `pm` moved the fixture thesis `Created → Validated` — **200**, `lifecycleState = Validated`, available now `Monitored, Challenged, Retired`, `transitions = 1` |
| The move is recorded with who, when, from, to and why | probe: `GET …/history` reads `Created -> Validated by Development Portfolio Manager: Every recorded assumption carries evidence.` |
| A forbidden move shows the platform's own 409 | probe: `Created → Monitored` answered **409** with *"A thesis cannot move from 'Created' to 'Monitored'. Allowed from 'Created': Validated, Retired."* — the control offers only the recorded available states, so this is the path for a stale page |
| An invalid move shows the platform's own 400 | probe: `Created → Validated` on a thesis with no assumption answered **400**: *"A thesis cannot be validated without at least one explicit assumption."* The form shows that detail; it does not invent a rule |
| An `analyst` is offered no control and is refused | render check `workbench-thesis` as `analyst`: **0** lifecycle controls, `.piq-thesis-transition-readonly` naming `Thesis.Modify`; the probe's analyst move answered **403** |
| The control offers only the recorded moves, and the reason is required | `ThesisLifecycleUiTests.ThePageOffersTheMoveOnlyInsideTheCapabilityCheck` (the `<select id="thesis-transition-target">` binds `recordedThesis.AvailableTransitions`; the control sits inside the capability check and the read-only sentence names the capability); `AnUnexplainedMoveIsRefusedBeforeTheCallAndThePlatformsRefusalIsShown` (`Enter the reason`, `transitionProblem = answer.ProblemDetail`) |
| The target travels as the name the platform speaks | `ThesisLifecycleUiTests.TheTargetStateTravelsAsTheNameThePlatformSpeaks`: `{"targetState":"Validated",…}` through `PiqClientJson.Options`, whose enum converter refuses numbers |
| The write goes through the one boundary, traced as one action | `TheClientPostsTheMoveToTheTransitionRoute` (`api/thesis/{thesisId}/transitions`, `new ThesisTransitionSubmission(...)`); the page opens one diagnostics activity for the move (`DEC-147`) |
| The workbench has something to move in any run | `tools/Invoke-ClientRenderCheck.ps1` creates the fixture's thesis once if the store has none, so the route does not depend on an earlier session's probe |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **760 passed / 0 failed** — 756 plus **4** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** — unchanged (the route's 200/400/409 facts were already pinned in `ThesisFrameworkTests`) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **14 routes / 95 assertions**, exit 0 (light and dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **13 routes / 75 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.26`**, id `sha256:72b92907580d1b90145400cfbfbe4fead952cff14a6437ed9995c3a1baa1e93f`, **158 142 738 B**, **350 files** |

### Limits

* **Only the moves the platform reports.** The select is built from `AvailableTransitions`; a state the sequence forbids is
  never offered, and a stale page that asks for one receives the **409** and its detail.
* **A move is not an assessment.** It records the transition; `POST …/assessments` (`Analytics.Execute`) is what recomputes
  health, and an analyst may drive that while being unable to move the thesis.
* **The fixture thesis is now `Validated` with one recorded assumption**, left by the probe; `down -v` deletes it, and the
  render check recreates a bare one when the store has none.
* **Assumption evidence and expectations remain `WAVE-3.26`** (`WI-0203` … `WI-0205`), authorized by the same decision.

## WAVE-3.26 · Work Items `WI-0203`, `WI-0204`, `WI-0205` (validated 2026-12-05)

*Session*: `Stage-3-Wave-3.26` — the wave split out of `WAVE-3.24`/`WAVE-3.25`, opened on the lead's "next?". *Scope*: the
rest of the thesis document — assumption evidence, the expectation submit/outcome forms, and the proof pass — all
**authorized by `DEC-150`** with no new decision. **No new table, migration, package, capability or BFF.**

### Assumption evidence (`WI-0203`)

| Claim | Evidence |
| :--- | :--- |
| Evidence is recorded against one recorded assumption | host probe: `pm` posted to `POST /api/thesis/{id}/assumptions/evidence` and the thesis answered with that assumption `Unverified/55 → Challenged/35` |
| The status needs an evaluation date, and the form says so first | `ThesisEvidenceAndExpectationsTests.AnEvaluationWithNoDateIsRefusedBeforeTheCallOnceTheStatusIsNotUnverified` (the client guard and the platform's refusal path); the control seeds its date from the recorded evaluation |
| Only recorded assumptions get a control | `TheEvidenceControlSitsInsideTheCapabilityCheckAndOnlyOverRecordedAssumptions` (`@foreach (var meter in board.Meters)`); an empty board shows no form at all |
| An `analyst` is offered none and is refused | probe: analyst evidence **403**; render check as `analyst`: **0** evidence controls and `.piq-thesis-evidence-readonly` naming `Thesis.Modify` |
| The meter and the flag follow the recorded rule | the probe's answer carried the new status and confidence, and the page replaces the thesis with it (the board is rebuilt from the answer) |

### Expectations (`WI-0204`)

| Claim | Evidence |
| :--- | :--- |
| An expectation is recorded with its measure and value | probe: `pm` posted `Revenue / 100` to `POST /api/opportunities/{id}/expectations`; the answer is `status = Open`, `expectationId` returned |
| An outcome records the realised value, variance and status | probe: `pm` posted `105` to `…/{id}/outcome`; the answer is `actual = 105`, `variance = 5`, `status = Exceeded` |
| Only an open expectation offers an outcome control | `AnOutcomeIsOfferedOnlyForAnExpectationStillOpen` (`Status == "Open"` filter); a resolved row is history and the platform refuses a different value with **409** |
| A blank measure is refused before the call, the platform's refusal is shown otherwise | `AnExpectationIsSubmittedWithItsMeasureAndValueThroughTheOpportunityRoute` (`Enter the measure the expectation is about`), and both handlers assign `ProblemDetail` |
| An `analyst` is offered none and is refused | probe: analyst expectation **403**; render check: **0** submit/outcome controls and `.piq-thesis-expectation-readonly` naming the capability |
| The bands stay the platform's | the panel still binds `PiqExpectationPanel.From` and re-reads the governance state after each write (`ReloadExpectationsAsync`); the client derives no band |

### The proof pass (`WI-0205`)

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **766 passed / 0 failed** — 760 plus **6** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** — unchanged (the routes' 401/403/400/409 facts are already pinned) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **14 routes / 100 assertions**, exit 0 (light and dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **13 routes / 77 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.27`**, id `sha256:c606db8db44c382a3ebc47644546e335ac4f87b4561a84eff78663573aca4ef7`, **158 168 904 B**, **350 files** |

### Limits

* **The health score follows the next assessment**, not the evidence call: `POST …/assessments` (`Analytics.Execute`) is
  what recomputes it; the evidence call records the facts the assessment reads.
* **The expectation forms offer the platform's own vocabulary** — a measure name is free text and stored normalised; the
  datalist suggests common measures rather than inventing a closed list.
* **An outcome on a resolved expectation is the platform's 409**, shown as its reason; the client does not offer the control
  for one that is no longer `Open`.
* **The fixture thesis now records `Challenged/35` evidence and one resolved `Revenue` expectation** (the probe);
  `down -v` deletes them, and the render check recreates a bare thesis with one assumption when the store has none.
* **No new table, migration, package, capability or BFF**; the credential limit (`WI-0097`) is unchanged.

## WAVE-3.27 · Work Item `WI-0206` (validated 2026-12-05)

*Session*: `Stage-3-Wave-3.27` — opened by `DEC-151` (accepted) on the lead's "next?" after refresh was recommended. *Scope*:
one tracked ticker's record can be filled on request through the existing connectors and the single ingestion path, because
the hosted group runs no scheduler and onboarding reads only the identity and the bars. **No new table, migration, package
or capability.**

### The refresh (`DEC-151`)

| Claim | Evidence |
| :--- | :--- |
| A principal holding `Opportunity.Update` refreshes one ticker and sees what each source wrote | host probe: `pm` posted `/api/opportunities/{MSFT}/refresh` — **200** with `profileRows = 1`, `barRows = 5`, `statementRows = 0`, `statisticsRows = 0` and the two refusals below |
| The write goes through ingestion and is attributed to the actor | `OpportunityRefreshService` hands every payload to `ICanonicalIngestionService` with `JobId = "refresh:{principal}"`; the probe's five bars are canonical rows, not a side write |
| An unconfigured source is a stated absence, not a failed refresh | the same answer's `refused`: *"the market snapshot was refused: Provider 'yahoo' answered 401 Unauthorized…"* and *"No financial-statement provider is configured on this host."* — the profile and bars were still written |
| News is not claimed | `DEC-151` point 2 and the service's comment: the RSS request carries no ticker, so the refresh does not pretend to collect it |
| The route is refused to the wrong caller | `OpportunityRefreshRouteTests`: anonymous **401**, `analyst` **403**, unknown id **404** (integration **168**) |
| The client offers the action only to an account that can track | `OpportunityRefreshTests` (three facts: the POST with both credentials and no body, the unsigned refusal, and the page's `data-action="refresh-ticker"` inside `CanRefresh`); render check as `pm` **15 routes / 101 assertions** with the control, as `analyst` **14 / 78** without it |
| The note distinguishes what was written from what was not | the page prints the per-source counts and appends `Not covered:` with the refusals |

### The two discoveries (logged, not executed)

| WI | Finding |
| :--- | :--- |
| `WI-0207` | The hosted group carries no `SEC_USER_AGENT`, so `SecEdgarConnector` is unregistered by configuration — the refresh's financial half needs an operator's contact identity. Compose now forwards the key, empty by default. |
| `WI-0208` | The Yahoo v7 quote endpoint answers **401**, so the market snapshot is never recorded and every market-dependent score reports its absence. |

### The gates

| Gate | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings / 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **769 passed / 0 failed** — 766 plus **3** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **168 passed / 0 failed** — 165 plus **3** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **15 routes / 101 assertions**, exit 0 (light and dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **14 routes / 78 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | **`piq/webapi:3.3.28`**, id `sha256:4231cbef2391c0021271af1329c1807424c2e14b74edf55ed3a19d1e3e73c6f5`, **158 174 698 B**, **350 files** |

### Limits

* **The statement half needs configuration, not code.** The route asks the provider; with no `SEC_USER_AGENT` there is no
  provider to ask, and it says so (`WI-0207`).
* **The market snapshot is refused by the provider itself** (`WI-0208`); the refresh reports it rather than retrying silently.
* **News is out of scope** — it is not per-symbol.
* **A refresh is idempotent by the ingestion fingerprints**: a second run of an unchanged payload writes nothing.

### Refinement · The host names its data sources, and every connector reaches the router (`WI-0209`)

*Session*: `Stage-3-Wave-3.27-Refinement` — opened on the lead's "work on WI-0207". It executes `DEC-151`'s honesty rule (a
source that is not configured is a stated absence) and closes the composition defect it exposed.

| Claim | Evidence |
| :--- | :--- |
| The app lists every data source with a configured flag | render check `settings` as `pm`: **3** `.piq-data-source` rows or more, Yahoo `data-configured=true`, and **SEC `data-configured=false`** — the missing statements are visible as a missing source, not a broken feature (**15 routes / 104 assertions**; **14 / 81** as `analyst`) |
| The read is a reader's, and names no credential | `ConnectorAvailabilityRouteTests`: **401** anonymous, **200** as `analyst` (integration **170**); the payload carries provider ids, categories, a configured flag and the provenance feed only |
| **Every connector now reaches the router** | `ConnectorRegistrationTests`: six connectors over five vendors resolve through `IConnectorProvider` — the SEC, FRED, Finnhub (market and news) and the RSS feed included, SEC unconfigured. Before the fix `TryAdd` kept **one** registration, so the router saw Yahoo alone |
| Setting the SEC's contact identity flips it to configured, and removing it flips back | controlled probe on the running container: with `SEC_USER_AGENT` set (a synthetic value, no SEC request made) `sec-edgar` read `configured=True`; with it removed it read `configured=False` — the state was restored afterwards |
| The client binds the read | `ConnectorAvailabilityTests`: the JSON's categories and configured flag bind, the route is `/api/connectors`, and the Settings section names `SEC_USER_AGENT` and says it lists no credential |
| What the fix changes beyond this surface | the scheduled jobs resolve through the same router: `EndOfDayIndexingJob` can now see the financial provider, `NewsIngestionJob` the news providers, and FRED the macro provider — previously only the market-data connector was reachable |

**Gates**: Release **0 / 0**; unit **773** (772 + 1 registration fact); integration **170** (168 + 2); render **15 / 104** as
`pm` (light and dark) and **14 / 81** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.29`; seam **7**.

### Operational check · `WI-0207` and the first configured refresh (2026-12-05)

*The lead asked to execute `WI-0207`.* `SEC_USER_AGENT` was set to the operator's contact identity (this machine's git
identity: **Eduardo Sobrino esobrino@openk.com**) in the untracked `.env`; compose forwards it; the API was recreated.

| Check | Result |
| :--- | :--- |
| The source is configured | `GET /api/connectors` as `pm`: `sec-edgar configured=True` — and **all six** connectors are now listed (`yahoo`, `finnhub` ×2, `sec-edgar`, `fred`, `news-rss`) |
| The refresh reaches the SEC | the first configured refresh no longer says *"no financial-statement provider"*; it fails at the ingestion step, which proves the provider, the request and the parse |
| Defect fixed on the way (1) | the shared `HttpClient` had no automatic decompression: the SEC answers **gzip**, and the payload died on `'0x1F' is an invalid start of a value`. `SocketsHttpHandler { AutomaticDecompression = All }` |
| Defect fixed on the way (2) | each `IngestAsync` left its entities tracked, so the second payload in one request (segments after statements) collided with the first; the service now clears the change tracker per payload |
| Defect remaining | one SEC company-facts payload yields two `FinancialPeriod` rows with the same deterministic key — EF refuses to attach them: *"another instance with the same key value for {'FinancialPeriodId'} is already being tracked"*. Logged as **`WI-0210`** |
| Suites after the fixes | unit **773 / 0**, integration **170 / 0** |

**No statement row was written.** The honest state: the provider is reachable and configured; the remaining defect is in the
period mapping, not the configuration.

### `WI-0210` and the first reported periods (2026-12-05)

*After `WI-0207` configured the SEC, the first call failed at the period mapping.* The reader keyed periods by
`(end, fiscal year, fiscal quarter)` while a `FinancialPeriod`'s identity is `DeterministicGuid("sec-edgar|statement|{symbol}|{end}")`
— so a payload repeating an end date produced two rows with one key and EF refused to attach them.

| Claim | Evidence |
| :--- | :--- |
| A repeated end date is one period | `SecEdgarPayloadReaderTests.ARepeatedEndDateBecomesOnePeriodCarryingTheMostRecentlyFiledFacts`: two `Revenues` facts and two `GrossProfit` facts for one end date yield **one** period, with the later filed value (1200/600) and the fiscal label `2026`/`Q4` — a concept without a label no longer erases it |
| The statements reach the store | first configured refresh after the fix: `statementRows = 77`; the store holds **77** `FinancialPeriods` for MSFT (FY2026 revenue **331 839 000 000**, EPS **17.95**; 2027 Q1 92 279 000 000 / 4.92) |
| The API serves them | `GET /api/opportunities/{MSFT}/financials`: **77 periods**, 1 year-over-year comparison, 0 segments |
| A second refresh is idempotent | it answered `statementRows = 5` (the five rows whose fiscal label changed) and wrote no duplicate: still **77** periods |
| The transport and the tracker fixes hold | `SEC_USER_AGENT` configured; the SEC payload parses (gzip decompression) and statements-then-segments in one request no longer collide (the tracker is cleared per payload) |
| Suites | unit **774 / 0** (773 + the reader fact), integration **170 / 0**, smoke **14 claims** |
| Remaining | the market snapshot: Yahoo's v7 quote endpoint answers **401** (`WI-0208`); segments: the SEC's segment request yields nothing this reader maps, so `segmentRows = 0` |

**Images**: `piq/webapi:3.3.31` (decompression, per-payload tracker, end-date period mapping).

### Operational check · `WI-0208`: the crumb flow (2026-12-05)

The Yahoo quote endpoint no longer answers anonymous calls. The endpoint now needs a **crumb bound to a cookie**: the consent
host sets the cookie even though it answers 404, `/v1/test/getcrumb` names the token, and the quote carries it.

| Claim | Evidence |
| :--- | :--- |
| The flow is implemented | the shared handler keeps cookies (`CookieContainer`, `UseCookies`), `YahooConnector` obtains the crumb once per process (cached, lock-guarded) and one refusal (`401`/`403`) drops it and retries once |
| It is pinned | `YahooConnectorTests`: the quote URI carries `crumb=crumb-1` after the consent 404 and the getcrumb call; a refused pair is refreshed and retried (`crumb-2`), and the existing snapshot test now queues the flow — unit **776 / 0** |
| It worked when the endpoint would answer | from a shell with a browser-ish agent, cookie jar, getcrumb and `v7/finance/quote?symbols=MSFT&crumb=…` returned **200** with the full quote payload |
| The provider then refused | the first refreshes after the change answered a snapshot refusal of **429 TooManyRequests** on `…/v1/test/getcrumb` — Yahoo''s rate limit on that endpoint for this address, not a platform error |
| What is unchanged | the refresh still reports per-source counts; statements still land (77 periods for MSFT); integration **170 / 0**; smoke **14 claims** |
| Remaining | no `MarketStatistics` row yet. Either wait for Yahoo''s window (the crumb is cached once obtained) or add a free Finnhub key and decide to prefer it for quotes |

**Image**: `piq/webapi:3.3.32`.

### Operational check · `WI-0208`, options 1 and 2 (2026-12-05)

The lead chose **both**: retry Yahoo, and prepare a second source.

| Check | Result |
| :--- | :--- |
| 1 — retry Yahoo | retried ~40 minutes later: still **429 TooManyRequests** on `/v1/test/getcrumb`, so no snapshot. The crumb flow itself remains implemented and unit-tested |
| 2 — the second source | `FINNHUB_API_KEY` is now forwarded by `compose.hosted.yaml` (empty by default) and the key is already the placeholder in `appsettings.json`; the data-source page shows `finnhub configured=False` until a key is set |
| 2 — the snapshot is no longer all-or-nothing | the refresh asks **every configured market-data provider in turn** for the snapshot and takes the first that writes, recording each refusal — so a configured Finnhub serves the snapshot while Yahoo is rate-limited, without naming a vendor in the application (`DEC-151` point 3) |
| What is unchanged | statements still land (77 periods for MSFT); the refresh reports per source; unit **776 / 0**, integration **170 / 0**, smoke **14 claims** |
| Remaining | the key itself: `FINNHUB_API_KEY=<key>` in `.env`, recreate, refresh. Nothing else is needed |

**Image**: `piq/webapi:3.3.33`.

### Operational check · `WI-0208` closed: the first market snapshot (2026-12-05)

With a free Finnhub key in the untracked `.env` (`FINNHUB_API_KEY`), the API was recreated and MSFT refreshed.

| Check | Result |
| :--- | :--- |
| The second source is configured | `GET /api/connectors`: **finnhub configured=True** (two entries, market data and news) |
| The failover did what it was built for | the refresh answered **`statisticsRows = 1`**; its only refusal is Yahoo's **429** on `getcrumb` — the snapshot came from Finnhub, which was tried after Yahoo |
| The row | **1** `MarketStatistics` row: previous close **467.11**, open **457.95** recorded from Finnhub's quote |
| What the quote does not carry | bid, ask, 52-week high/low, market cap, beta, P/E, EPS, yield and target are **0**, which is this model's "not recorded" — and the scorers guard on it: `market.YearHigh <= market.YearLow` leaves the position unscored, `market.Beta > 0m` leaves volatility unscored with the reason *"no beta is recorded"*. No score is computed from a zero |
| Yahoo remains limited | its crumb endpoint still answers **429** from this address; the crumb flow stays implemented, so Yahoo serves the snapshot again when the limit lifts |
| Gates | render **15 / 104** as `pm` (light and dark), **14 / 81** as `analyst`; smoke **14 claims** |

**Image**: `piq/webapi:3.3.33`. The key is untracked; if this transcript is shared, rotate it in the Finnhub dashboard and replace the `.env` line.

### Operational check · `WI-0211`: the segment read (2026-12-05)

The refresh reported `segmentRows = 0` with no refusal: the payload was fetched and parsed, and mapped nothing.

| Claim | Evidence |
| :--- | :--- |
| The cause | `FindInstanceDocumentAsync` skipped `*_htm.xml` and returned the first other `.xml` — the SEC index lists **`FilingSummary.xml`** first, which is XML with no facts. The reader's warning was the only trace |
| The fix | the instance is preferred by name (`*_htm.xml`) and `FilingSummary.xml` is excluded; the reader picks **one** axis (business segment, else product/service) so levels are never mixed |
| The facts | `SecEdgarPayloadReaderTests` (**+2**): both axes present → the business segment wins; only product → the product is used |
| The outcome | refresh **`segmentRows = 12`**; the store holds **12** `SegmentPerformances` for MSFT and `GET …/financials` serves **77 periods / 12 segments** (largest `ServiceOther` 77 648 000 000, `AgentsAndInfra` 76 795 000 000, `Azure` 33 165 000 000) |
| Gates | unit **778 / 0**, integration **170 / 0**, smoke **14 claims** |

**Image**: `piq/webapi:3.3.34`.

## WAVE-3.28 · Work Item `WI-0136` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.28` — opened by `DEC-152` (accepted) on the lead's "work on WI-0136". *Scope*: years of daily
history for one tracked ticker, read from the provider that already declares a **backfill** capability and written through the
single ingestion path, one calendar year per request. **No new vendor, licence, table, migration, package or capability.**

| Claim | Evidence |
| :--- | :--- |
| A principal holding `Opportunity.Update` backfills a ticker and sees each year | host probe: `pm` posted `/api/opportunities/{MSFT}/backfill?years=5` — **200** with `rowsWritten = 1168` and no refusal: 2022 **251**, 2023 **250**, 2024 **252**, 2025 **250**, 2026 **165** (to the session date) |
| The history is in the store, through ingestion | `TradeBars` for MSFT went from 68 to **1236**; the provenance names `backfill:{principal}` |
| A refused year costs one year, not the run | the service catches per window, records the reason in that year's row and continues; unit facts pin the windows and the clamp |
| The span is bounded | `years` outside 1–10 is **400** with the reason; 0/absent means five; unit facts: 0 → 5, −3 → 5, 99 → 10, 1 → 1 |
| The route is refused to the wrong caller | `BarBackfillRouteTests`: anonymous **401**, `analyst` **403**, unknown id **404**, `years=99` **400** (integration **174**) |
| The client offers the action only to an account that can track | `BarBackfillTests`: the POST path with `?years=3`, no body, the per-year binding; render **15 routes / 105 assertions** as `pm` (light and dark) with the control, **14 / 81** as `analyst` without it |
| Idempotency | the write is the ingestion fingerprints; a second backfill of an unchanged range writes nothing |

### Limits

* **The provider's own history bound is the limit**: the chart endpoint decides how far back it serves; a year it refuses is
  named in the answer rather than assumed.
* **No coverage bookmark**: what is covered is what the rows say; there is no stored range to drift from the facts.
* **History is bars only** — statements, segments and the snapshot remain the refresh's (`DEC-151`).
* **`WI-0212` (cadence by subscription) is the natural follow-on**: a backfill is exactly the act a free-tier budget must bound.

## WAVE-3.29 · Work Item `WI-0212` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.29` — opened by `DEC-154` (accepted) on the lead's "work on wi-0212". *Scope*: one policy that maps a
subscription tier to a daily and monthly ceiling on refresh calls and a cadence, the **free tier by default**, enforced before
a provider is contacted and reported in the app. **No new table, migration, package or capability.**

| Claim | Evidence |
| :--- | :--- |
| Absent or unknown tier ⇒ the free defaults | `RefreshPolicyTests`: no `Refresh:Subscription` ⇒ `Developer`, `IsDefaulted`, 10/day, 100/month, 24 h; `"Platinum"` ⇒ the same, not a failure |
| A named tier raises the ceiling and shortens the cadence | `RefreshPolicyTests`: `professional` ⇒ 500/day, 5 000/month, 1 h; `Refresh:Tiers:Developer:CallsPerDay=42` overrides the named tier |
| The ceiling is enforced before a provider is asked | the free-tier probe refused a ten-year backfill: *"The Developer tier allows 10 refresh calls a day and 10 are recorded; this act needs 10 and the day's budget renews at 2026-12-07 00:00:00Z."* — and a one-year request was refused for the same spent budget |
| Raising the tier admits the act | recreated with `REFRESH_SUBSCRIPTION=Professional`: the policy read `tier=Professional (not defaulted), day 10/500, month 66/5000, cadence 1 h`, and a one-year backfill wrote **72 rows** with no refusal |
| The budget is counted from what is recorded | `RefreshPolicyService` counts `ConnectorIngestionRuns` inside the UTC day and month windows — no new table |
| It is reported to a reader | `RefreshPolicyRouteTests`: anonymous **401**, `analyst` **200** with `subscription`/`callsPerDay`/`allowed` (integration **176**); the Settings **Data sources** dialog shows `Refresh tier` with `data-tier` (render **15 / 106** as `pm`, **14 / 82** as `analyst`) |
| The host can be told its tier | `compose.hosted.yaml` forwards `REFRESH_SUBSCRIPTION` (empty ⇒ free); `appsettings.json` carries `"Refresh": { "Subscription": "Developer" }` |

### Limits

* **Cadence is reported, not yet scheduled**: the hosted group runs no scheduler; deriving the Hangfire schedule from
  `Cadence` is the follow-on (`WI-0160`).
* **The budget counts provider calls, not refresh acts**: a backfill of five years spends five.
* **A tier change needs a restart** — configuration, not a live toggle.
* **The free tier is `Developer`** (the lowest level): a host that says nothing behaves like it, deliberately.

## WAVE-3.30 · Work Item `WI-0160` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.30` — opened by `DEC-155` (accepted) on the lead's "work on wi-0160". *Scope*: a scaled deployment
may run the scheduler on every replica because the job entry points are guarded; the scheduler stays opt-in. **No leader
election, no dedicated worker, no new package, no table change.**

| Claim | Evidence |
| :--- | :--- |
| Every scheduled entry point carries the guard | `SchedulingGuardTests`: **6** public `Run*` methods on `PiqScheduledJobs`, each with `[DisableConcurrentExecution]` — so Hangfire's SQL storage admits one run per job id across replicas |
| Registration is idempotent | the six ids are distinct (`SchedulingGuardTests`) and registered with `AddOrUpdate`, so a replica joining writes the same records rather than adding jobs |
| The scheduler still starts and registers everything | probe with `SCHEDULING_ENABLED=true`: log *"Ingestion scheduler enabled: dashboard at /hangfire, recurring jobs …"*; `HangFire.Set` holds the six ids under `recurring-jobs`; `HangFire.Hash` for the EOD job reads `Cron 30 22 * * *`, `Job {"t":"PIQ.WebAPI.Scheduling.PiqScheduledJobs","m":"RunEndOfDayAsync"}`, `TimeZoneId UTC`, `Queue default`, and a `NextExecution` |
| The host returns to its documented posture | recreated with the variable unset: *"Ingestion scheduler disabled (PIQ:Scheduling:Enabled=false); no jobs will be enqueued by this host"* |
| The application layer stays scheduler-agnostic | no Hangfire reference added to `PIQ.Application`; the guard lives in `PIQ.WebAPI.Scheduling` |

### Limits

* **The lock is per job id**, so two *different* jobs can still run at once — which is intended.
* **A crashed replica holds the lock until the timeout** (600 s); jobs are idempotent by ingestion fingerprints, so a retry is safe.
* **The tier cadence is not yet scheduled**: `DEC-154` reports it and `WI-0213` (`PROPOSED`) is the job that would act on it.
* **The hosted group still runs one replica**; the change removes the *reason* it could not scale, it does not deploy a cluster.

## WAVE-3.31 · Work Item `WI-0213` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.31` — opened by `DEC-156` (accepted) on the lead's "WORK on wi-0213". *Scope*: a recurring job that
refreshes every tracked ticker on the cadence the subscription prescribes and stops at the tier's budget. **No new table,
migration, package or capability.**

| Claim | Evidence |
| :--- | :--- |
| A cadence becomes a cron | `TierRefreshJobTests`: 24 h ⇒ `0 6 * * *`, 12 h ⇒ `0 */12 * * *`, 6 h ⇒ `0 */6 * * *`, 1 h ⇒ `0 */1 * * *`, 15 min ⇒ `*/15 * * * *`, 1 min ⇒ `*/5 * * * *` (never below five) |
| The run refreshes every tracked ticker in order and sums the rows | `TierRefreshJobTests`: two tickers, one refresh each, rows summed, every call carrying `JobId = "scheduler:tier-refresh"` |
| A spent budget stops the run before a provider is asked | `TierRefreshJobTests`: allowance of one ⇒ one refresh performed, the refusal recorded, the second ticker never asked |
| The schedule follows the tier | probe with `SCHEDULING_ENABLED=true`: free tier registered `piq-tier-refresh` with **`Cron 0 6 * * *`**, `Job {PiqScheduledJobs, RunTierRefreshAsync}`; with `REFRESH_SUBSCRIPTION=Professional` the same hash read **`Cron 0 */1 * * *`** |
| The host returns to its defaults | recreated with both variables unset: *"Ingestion scheduler disabled …"* and the policy reads the free tier again |
| The job is actually resolvable by Hangfire | the job types are now registered in `AddPiqScheduling` (`TierRefreshJob`, `TrackedTickerReader`, `PiqScheduledJobs`) — previously they were resolved but never registered |

### Limits

* **It only runs where the scheduler runs**: the hosted group keeps the button and the scheduler off (`DEC-155` keeps that safe).
* **One refresh per ticker per run**, in symbol order; a large watch list spends the budget in order and stops honestly.
* **A provider failure is recorded, not retried** in the same run — the next cadence tick is the retry.
* **Cadence changes need a restart**, because the cron is registered at startup.

## WAVE-3.32 · Work Item `WI-0214` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.32` — opened by `DEC-157` (accepted) on the lead's "yes, work on #1". *Scope*: the refresh asks for the
ticker's company news and records it against the opportunity. **No new table, migration, package, capability or connector.**

| Claim | Evidence |
| :--- | :--- |
| The news is read for the ticker and recorded against it | probe: a `pm` refresh of MSFT answered **`newsRows = 20`** with no news refusal; the store held **20** `NewsItems` for that opportunity, e.g. *"Kevin O'Leary Says He 'Got Slaughtered' Before He Capped Eve…"* and *"I Wouldn't Sell Vanguard's Tech ETF Now…"* |
| The answer reports it beside the other sources | `OpportunityRefreshResult.NewsRows`; `OpportunityRefreshTests` binds `newsRows: 7` and the page note names "*{6} news row(s)*" |
| A provider that refuses is a stated absence | the same `Refused` vocabulary; the news step is best effort like the others |
| The window and cap bound the write | the request asks for seven days and twenty items, so one refresh cannot flood the store |
| The last "no data" surface has data | the news rows are attached to the opportunity and readable by the workbench's news view |
| Gates | release **0/0**, unit **792 / 0**, integration **176 / 0**, render **15 / 106** as `pm` (**14 / 82** as `analyst`), smoke **14 claims**, seam **7** |

### Limits

* **Seven days and twenty items** per refresh: it is a freshness window, not an archive.
* **The news job still asks only the general feed** (`WI-0215`): without a refresh or a scheduled fan-out, company news is not collected.
* **`Sentiment` stays `Unclassified`**: no scoring is claimed for a headline.
* **A rate-limited provider refuses one source**, not the refresh — Yahoo's 429 for the snapshot was still reported alongside the news success.

## WAVE-3.33 · Work Item `WI-0215` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.33` — opened on the lead's "work on wi-0215", executing `DEC-157`'s stated follow-on. *Scope*: the scheduled
news refresh fans out per tracked ticker through symbol-scoped providers. **No new vendor, table, migration, package or capability.**

| Claim | Evidence |
| :--- | :--- |
| A company-news provider is asked once per tracked ticker | `NewsFanOutTests`: one market-wide call plus one per ticker, with `Symbols = ["AAA"]` then `["BBB"]` |
| Each payload is recorded against its opportunity | the same fact asserts the ingestion carried the two opportunity ids (the market-wide call carries none) |
| A general-feed-only provider is skipped | the marker interface `ICompanyNewsProvider` is the membership test; the RSS feed does not implement it |
| A spent budget stops the fan-out before the next call | `NewsFanOutTests`: allowance of one ⇒ the first company call happens, the second is never asked, the reason is recorded |
| The job's totals include the fan-out | the same fact: **3** runs and **3** canonical rows (one market-wide, two company) |
| The market-wide refresh is unchanged | the general pass runs first with `Since = now − 24 h`, `MaxItems = 50` |
| Gates | release **0/0**, unit **794 / 0**, integration **176 / 0**, smoke **14 claims**, seam **7** |

### Limits

* **The job's fan-out is proved by unit facts, not by waiting an hour**: the hourly cron is the scheduler's business (`DEC-155`), and the
  hosted group keeps the scheduler off.
* **One call per ticker per run**, so a large watch list spends the tier's budget in order and stops honestly.
* **`Sentiment` stays `Unclassified`** — a headline is recorded, not scored.

## WAVE-3.34 · Work Items `WI-0216` / `WI-0217` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.34` — opened on the lead's "work on 2". *Scope*: a second replica and an operator trigger, then the
observation. **The claim was falsified**; the harness and the finding are the deliverables. No table, migration, package or
capability changes.

| Claim | Evidence |
| :--- | :--- |
| Two replicas run and register **two** Hangfire servers | `api` on 5100 and `api-b` on 5101 both answered `/health` **200**; `[HangFire].[Server]` held **2** rows |
| Registration stays idempotent | the recurring set held **7** ids, not 14 |
| The trigger is an administration act | `SchedulerTriggerRouteTests`: **401** anonymous, **403** for the portfolio manager (integration **178**) |
| **Two replicas do not serialise the same job** | `piq-eod-indexing-daily` triggered on both: `10004` Processing 11:41:51.307 → 11:41:53.057 and `10005` Processing 11:41:51.520 → 11:41:54.410 — an **overlap of ~1.5 s**, so `[DisableConcurrentExecution]` did not take effect across replicas |
| The finding is recorded, not hidden | `DEC-155` is marked falsified in that respect; `DEC-159` records the finding; `WI-0217` is `PROPOSED` with the timeline as its acceptance evidence |
| The host was restored | one replica, scheduler disabled (`"Ingestion scheduler disabled …"`), smoke **14 claims** |

### Limits

* **The probe proves a negative**: the guard did not serialise in this configuration; why is `WI-0217`'s first step.
* **The overlap was ~1.5 s** because the job is short; a longer job gives a wider window and the same result.
* **The harness is opt-in**: `up -d api` starts one replica, `up -d api api-b` starts two.

## WAVE-3.35 · Work Item `WI-0217` (in progress, 2026-12-06)

*Session*: `Stage-3-Wave-3.35` — opened on the lead's "work on wi-0217". *Scope*: a guard the probe can see. **No table, migration,
package or capability change.**

| Claim | Evidence |
| :--- | :--- |
| A second holder of the same job is refused | `SchedulerJobLockTests` against the real system of record: acquire → second acquisition returns **null** → release → acquisition succeeds again |
| A replica that loses does no work and says so | `SchedulerJobGuardTests`: the loser never invokes the job and returns *"Another replica is running '…'; this replica skipped its run."* |
| The return code cannot fail open | the lock reads `sp_getapplock`'s code as a **value** (`DECLARE @code; EXEC @code = …; SELECT @code`), not as a defaulted ReturnValue parameter |
| Every entry point is guarded | the seven `PiqScheduledJobs` methods route through `SchedulerJobGuard` |
| **The end-to-end path is not proven** | two triggers of `piq-eod-indexing-daily` on two replicas still overlapped (`10006` 11:55:20.380–11:55:24.287; `10007` 11:55:20.670–11:55:28.317) and **neither replica logged the skip line** |
| Gates | unit **796 / 0**, integration **179 / 0**, smoke **14 claims**, seam **7** |

### Open finding

The lock is correct in isolation; the probe does not yet show the deployed entry point using it. Next: log at the start of the guarded
path and read the executing `ServerId`, then decide whether the guard is bypassed or the two triggers are being executed by one
process in a way that escapes the session lock.

### `WI-0217` measurement, second pass (2026-12-06, `WAVE-3.36`)

The guard and the lock now log their measurements (`piq/webapi:3.3.44`), and the two triggers were repeated with two replicas.

| Observed | Value |
| :--- | :--- |
| Does the deployed entry point enter the guard? | **Yes, on both replicas**: *"Scheduled job 'piq-eod-indexing-daily' is entering the replica guard on this host"* on `api` and on `api-b` |
| What did the lock answer? | **both granted**: `api` session **52**, answer **0**; `api-b` session **54**, answer **0** — different sessions, same resource, both grante |
| What does the database think is held? | `sys.dm_tran_locks` during the run shows **one** `APPLICATION` lock `0:[piq-scheduler:piq-eod-indexing-d]:(…)` **GRANT**, plus Hangfire's own `0:[Hangfire:PiqScheduledJobs.RunEnd…]` — and after the second trigger the list is unchanged |
| Did both jobs do work? | **yes**: both `Succeeded` states carry `Runs: 24`; neither result carries the skip reason |
| The primitive itself is correct | a two-session `sqlcmd` test: the second `sp_getapplock` on the same name returned **-1** while the first held it |
| The earlier "overlap" was partly a measurement artefact | Hangfire marks a job **Processing** when a worker picks it up, *before* the filter/lock runs, so overlapping `Processing` timestamps do not by themselves prove concurrent *work*; the duplicate `Runs: 24` does |

**What this leaves.** The guard is entered and the lock call returns "granted" on both replicas for the same name, while the database holds only one
row — so the two calls are not naming the same lock, even though the logged job id is identical. The next measurement is the **full resource
string and `DB_NAME()` on each call, plus a release log**, which distinguishes a name/database difference from a driver behaviour.

**The host was restored** to one replica with the scheduler off; **do not run two replicas with the scheduler** until this is answered.

### `WI-0217` measurement, third pass — closed (2026-12-06, `WAVE-3.36`)

The lock now logs the full resource, the database, the session, the answer and the release (`piq/webapi:3.3.45`), and it is
**transaction-scoped**.

| Measurement | Value |
| :--- | :--- |
| The guard is entered | yes, on both replicas |
| The lock's answer | `piq-scheduler:piq-eod-indexing-daily` (36 chars), database **PIQ_SystemOfRecord**, sessions **58** and **59**, both `0 / granted`, each followed by its own `released with 0` |
| The runs | both `Succeeded` with their own runs — **sequential**, so no contention occurred |
| Contention is refused | `SchedulerJobLockTests`: while one transaction holds the lock, a second acquisition returns **null**, and it is granted again after release |
| The skip path | `SchedulerJobGuardTests`: a replica that loses does no work and returns *"Another replica is running '…'; this replica skipped its run."* |
| The earlier "overlap" | a **`Processing`-timestamp artefact**: Hangfire sets Processing when a worker picks the job up, before the filter runs; the work was sequential (`DEC-161`) |

**Conclusion**: the guard is real and proven where it can be proven (contention), and the scheduler's own queueing keeps the two
triggers sequential in practice. `WI-0217` is `DONE`; a deployment may run the scheduler on more than one replica.

## WAVE-3.37 · Work Item `WI-0196` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.37` — opened by `DEC-153` (accepted) on the lead's "work on wi-0196, dec-153". *Scope*: the administrator's
erasure act across the three stores, confirmed by the ticker. **No new table, package or security-configuration change.**

| Claim | Evidence |
| :--- | :--- |
| An administrator purges a ticker and sees what was destroyed | host probe: AAPL onboarded (63 bars), then `DELETE …?confirm=AAPL` as `admin` → **200 `Purged`**, `catalogArtifactsPurged = 2` |
| The record is gone from every store | afterwards `GET /api/opportunities/{id}` → **404**, and **0** rows in `Opportunities`, `TradeBars` and `SecurityIdentities` for the ticker |
| A wrong confirmation destroys nothing | `OpportunityPurgeRouteTests`: `?confirm=NOT-THE-TICKER` → **400**, and the record still reads **200** afterwards |
| Only an administrator may erase | **401** anonymous, **403** for `pm` (archive is the portfolio manager's reversible act); the client's panel is gated on `Administration.Manage` and the render check asserts it is **absent** for `pm` |
| The client sends the typed ticker | `OpportunityPurgeTests`: `DELETE /api/opportunities/{id}?confirm=PIQX`, no body; an unsigned client is refused before the call |
| The act is audited | one warning statement naming actor, ticker, identifier and counts (`OpportunityPurgeService`) |
| Gates | release **0/0**, unit **799 / 0**, integration **183 / 0**, render **15 / 107** as `pm` (**14 / 82** as `analyst`), smoke **14 claims**, seam **7** |

### Limits

* **The memory projection is not purged**: memory records have no delete-by-opportunity (`WI-0072`), so summaries may outlive the row.
* **No undo**: the answer distinguishes `Purged`, `NotFound` and `ConfirmationMismatch`; there is no restore-from-purge.
* **Cascades do the child work**: the twenty `OnDelete(Cascade)` configurations remove the aggregate's children, and
  `ConnectorIngestionRun` keeps its deliberate `SetNull`, so run provenance outlives the opportunity by design.

## WAVE-3.38 · Work Item `WI-0072` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.38` — opened by `DEC-162` (accepted) on the lead's "work on wi-0072". *Scope*: the purge takes the
digital-memory records with it. **No table, migration, package or capability change.**

| Claim | Evidence |
| :--- | :--- |
| The memory records of one opportunity are deleted | `MemoryPurgeTests`: two records added against one opportunity → **2** deleted, then **0** on a second call |
| No other opportunity's records are touched | the same fact: a third record against another opportunity is still there and is deleted by its own call |
| The purge reports and audits the count | probe: AMZN onboarded, a lesson recorded, `DELETE …?confirm=AMZN` → **`memoryRecordsDeleted = 1`**, and the memory read returned **404** afterwards |
| The purge still takes the other stores | the same probe answered `catalogArtifactsPurged = 2` and the opportunity read **404** |
| Gates | release **0/0**, unit **799 / 0**, integration **184 / 0**, render **15 / 107** as `pm` (**14 / 82** as `analyst`), smoke **14 claims**, seam **7** |

### Limits

* **Records with no opportunity attachment are not deleted**: the field is nullable and such a record is not this opportunity's.
* **The deletion is by opportunity**, not by symbol: a memory that named only a ticker string is not matched — the attachment is the
  identity the purge can trust.
* **No undo**, as with the purge itself.

## WAVE-3.37 refinement · Work Item `WI-0218` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.37-Refinement` — opened on the lead's request to make the purge an icon that expands the panel.

| Claim | Evidence |
| :--- | :--- |
| The panel is collapsed by default | render check as `admin`: `[data-action=purge-panel]` count **0** on load |
| The icon expands it | the same route clicks `[data-action=purge-toggle]` and then asserts the panel and its destructive button exist |
| Only an administrator sees the icon | render as `pm` **15 / 107** and `analyst` **14 / 82** carry no icon and no panel; the page gates on `Administration.Manage` |
| The panel can be closed again | a close control (`data-action=purge-collapse`) collapses it |
| The confirmation and the destructive button are unchanged | `OpportunityPurgeTests`: `PurgeConfirmed`, `PurgeOpportunityAsync`, "It cannot be undone" |
| Gates | unit **799 / 0**, integration **184 / 0**, render **admin 16 / 110**, `pm` **15 / 107**, `analyst` **14 / 82**, smoke **14 claims**, seam **7** |

## WAVE-3.39 · Work Item `WI-0219` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.39` — opened by `DEC-163` (accepted) on the lead's "for collapsible panels - it should be everywere".

| Claim | Evidence |
| :--- | :--- |
| Every zone and panel gets a toggle without page markup changing | the module enhances `section.piq-zone`/`section.piq-panel`; `CollapsiblePanelsTests` pins the selector |
| Sections start open | render check on the dashboard: `[data-piq-collapsed=true]` count **0** on load |
| A section collapses when the toggle is used | the same route clicks the first toggle: one section collapsed and `aria-expanded=false` |
| Collapsed keeps the title | `section.piq-zone[data-piq-collapsed="true"] > :not(.piq-zone-header)` hides the body only; `CollapsiblePanelsTests` pins it |
| The state is remembered per reader and page | `localStorage` key `piq.collapse:{path}|{title}`; pinned by the module fact |
| Print opens everything | the `@media print` rule restores bodies and hides toggles; pinned |
| It survives Blazor re-renders | `MutationObserver` re-applies the enhancement; the shell restarts it on navigation |
| Gates | unit **802 / 0**, integration **184 / 0**, render **admin 17 / 113**, `pm` **16 / 110**, `analyst` **15 / 85**, smoke **14 claims**, seam **7** |

### Limits

* **The toggle is a small chevron**: the accessible name carries the words; a section without an `h2` is left uncollapsed rather than given a
  nameless control.
* **State is per browser**: clearing site data reopens everything, which is the least surprising default.
* **A section whose header is rewritten by a page** is re-enhanced by the observer, but its state is keyed by title — renaming a section
  forgets its collapse.

## WAVE-3.40 · Work Item `WI-0220` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.40` — opened by `DEC-164` (accepted) on the lead's "do 2".

| Claim | Evidence |
| :--- | :--- |
| A reader sees every artifact the catalog recorded | probe: MSFT lists **6** — SEC filings JSON 185 698 B, segments XML 7 251 916 B, companyfacts JSON 4 938 072 B, Yahoo chart JSON 3 365 B, … newest first |
| One artifact's bytes match its record | the first downloads **200**, **185 698 B**, `application/json` — the size the list stated |
| "None recorded" is an array, not a failure | `ArtifactViewerRouteTests`: a known opportunity answers **`[`**-prefixed JSON |
| The refusals | **401** anonymous, **404** unknown opportunity, **404** unknown category (integration **188**) |
| Nothing is rendered inline | the byte route sets `Content-Disposition: attachment`; the client previews text as `<pre>` under **32 KB** and caps a single read at **25 MB** |
| The panel exists for a reader | render **16 / 111** as `pm` (asserts `data-action=artifacts-panel`), **17 / 114** as `admin`, **15 / 85** as `analyst` |
| Gates | unit **803 / 0**, integration **188 / 0**, smoke **14 claims**, seam **7** |

### Limits

* **A read is capped at 25 MB**: larger payloads are refused with the size, rather than pulled into the browser.
* **Previews are text only** (JSON/XML/text/CSV), truncated at 32 KB with the truncation stated; binary artifacts are downloads.
* **No delete here**: removing one artifact is `WAVE-3.41` (`DEC-165`), destructive and separately authorised.
* **The list is the catalog's**, not a projection: an artifact the catalog no longer holds cannot appear.

## WAVE-3.41 · Work Item `WI-0221` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.41` — opened by `DEC-165` (accepted) on the lead's "do 3".

| Claim | Evidence |
| :--- | :--- |
| An administrator sees the catalog across opportunities | host probe: `GET /api/catalog/artifacts` as `admin` listed **20** entries with their tickers; the throwaway ticker (TSLA) showed **2** |
| A wrong confirmation deletes nothing | `DELETE …?confirm=WRONG` → **400** |
| The right confirmation removes exactly one artifact | `DELETE …?confirm=yahoo-chart-TSLA.json` → `removed=True`, **7 861 B**; the opportunity's artifacts went **2 → 1** |
| Only an administrator may list or delete | **401** anonymous, **403** for `pm` (integration **193**); the nav link and the page are gated on `Administration.Manage`; render as `pm` **17 / 112** and `analyst` **16 / 86** assert the panel is absent |
| The act is audited | one warning statement names the actor, ticker, category, file and size (`CatalogEndpoints`) |
| Gates | release **0/0**, unit **805 / 0**, integration **193 / 0**, render **admin 18 / 116**, smoke **14 claims**, seam **7** |

### Limits

* **The list walks the tracked opportunities** and asks the catalog for each: bounded by the ticker count, which is what a development
  deployment tracks; a large estate would want a catalog-level query.
* **Deletion is one artifact**; the whole-record act remains the purge (`DEC-153`), and the page says so.
* **No upload or edit**: the catalog is a record of what was fetched, not a file manager.

## WAVE-3.42 · Work Items `WI-0222` / `WI-0223` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.42` — defect fixes from the lead's report on the collapse control and table styling.

| Claim | Evidence |
| :--- | :--- |
| The control is an icon at the far right of the title line | render assertion: the toggle's right edge is within **28 px** of its section's right edge and its top within **28 px** of the title's line — `placed` |
| Clicking it collapses the panel | the route resets every section open, clicks the first toggle, and asserts the section is marked collapsed, its body element's computed display is `none`, and `aria-expanded=false` |
| A re-render cannot orphan the control | the module binds **one delegated** `document` click listener and re-enhances on mutations (`CollapsiblePanelsTests`) |
| Every table keeps the shared styling | render assertions on the administrator's catalog: header `text-transform: uppercase`, letter-spacing set, header background not transparent, `border-collapse: collapse`, non-zero cell padding |
| The styles that were dropped are restored | `.piq-icon-danger`, `.piq-purge-heading`, `.piq-artifact-preview*`, `.piq-button-quiet`, `.piq-artifact-actions` are back in `app.css` (brace count balanced) |
| Gates | unit **805 / 0**, integration **193 / 0**, render **admin 18 / 120**, `pm` **17 / 114**, `analyst` **16 / 88**, smoke **14 claims**, seam **7** |

### Limits

* **The placement assertion is geometric**, not visual: it proves the control sits on the title line at the right edge, not that a reader
  finds it beautiful.
* **A section without an `h2` is not enhanced**: a control with no name would be worse than none.

## WAVE-3.43 · Work Item `WI-0224` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.43` — the lead reported the collapse control unchanged after `WAVE-3.42`; the defect was in delivery, not code.

| Claim | Evidence |
| :--- | :--- |
| The bundle is served no-cache | live host: `GET /` , `GET /css/app.css`, `GET /js/piq-collapse.js` all answer `Cache-Control: no-cache, must-revalidate` (with an ETag) |
| The previous image served no cache directive | `WAVE-3.42`'s responses carried none, so a browser could keep the old build |
| The old module survives in-app navigation | a Blazor WebAssembly tab keeps the loaded module until the page reloads; `WAVE-3.42` verified a fresh context only |
| The code itself is unchanged and green | unit **805 / 0**, integration **193 / 0**, render **admin 18 / 120**, `pm` 17 / 114, `analyst` 16 / 88, smoke **14 claims**, seam **7** |
| The fix is documented as an operational rule | after a deploy, **reload the page**; in-app navigation is not a reload |

### Limits

* **No service worker exists**, so a hard reload is sufficient once the header is in place; the trap was the absent cache directive and
  the long-lived tab, not an offline cache.
* **The assets stay unversioned**: cache-busting by query string is the alternative if a future host wants long-lived caching.

## WAVE-3.44 · Work Item `WI-0225` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.44` — the lead reported the control still misplaced and inert on "Screening workbench · 1 Recorded opportunities".

| Claim | Evidence |
| :--- | :--- |
| The deployed control is an icon at the panel's right edge on the title line | fresh-browser diagnostic on `/workbench/screening`: `pos=relative`, `togglePos=absolute`, `top=9.6px`, `right=9.6px`, `rightGap=11`, `topGap=11`, title *"Recorded opportunities"* |
| It collapses the panel | the same diagnostic clicked it: `state=true`, `aria=false`, and the body children collapsed to `0` height |
| The shell says which bundle it is | served shell carries `data-piq-build="3.3.57"`; the stylesheet is `css/app.css?v=3.3.57`; Settings → About shows **Bundle build** |
| A stale tab is now distinguishable | `PiqThemeContractTests` asserts the marker and the theme attribute; the record tells the reader to compare the About build with the image tag |
| Gates | unit **805 / 0**, integration **193 / 0**, render **admin 18 / 120**, `pm` 17 / 114, `analyst` 16 / 88, smoke **14 claims**, seam **7** |

### Limits

* **A stale tab cannot be fixed from the server**: a loaded Blazor WebAssembly app keeps its module until the page reloads. The marker makes
  that visible; it does not force it.
* **The diagnostic route was temporary** and was removed after its numbers were recorded.

## WAVE-3.45 · Work Item `WI-0226` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.45` — the lead reported that a collapsed panel lost its control, so it could not be reopened.

| Claim | Evidence |
| :--- | :--- |
| The control survives a collapse | render `dashboard-reopen`: collapses the first section, then asserts `getComputedStyle(toggle).display !== 'none'` while collapsed |
| The panel reopens | the same route clicks the control again and asserts `data-piq-collapsed="false"` and the body visible — the action records **`reopenable`** and the assertion reads it |
| The rule cannot regress silently | `CollapsiblePanelsTests` asserts both hide rules exclude `.piq-collapse-toggle` and that an explicit `inline-flex` rule keeps it visible |
| The cause is recorded | the toggle is a direct child of the section (needed for corner placement), so a `> :not(...)` hide rule matched it; the rules now exclude it |
| Gates | unit **805 / 0**, integration **193 / 0**, render **admin 19 / 122**, `pm` 18 / 116, `analyst` 17 / 90, smoke **14 claims**, seam **7**; image `piq/webapi:3.3.58` |

### Limits

* **The reopen check runs on the dashboard** (the densest page); the same rules govern every zone and panel, and the catalog/detail routes
  exercise their own panels.
* **The build marker is `3.3.58`** and must equal the image tag for the reader to be sure the tab is current.

## WAVE-3.46 · Work Item `WI-0227` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.46` — the lead reported that a few panels with long tables kept a fixed width.

| Claim | Evidence |
| :--- | :--- |
| The overflowing table is recognised | render `screening-wide-table`: the section carries `piq-long-table` — **`marked`** |
| It uses the panel's full width | the same route: table **860 px** inside a **862 px** wrap, panel **899 px** of a **899 px** parent — **`full-width`** |
| The margin is the panel's own | the table wrap inherits the panel padding (`1 rem 1.15 rem`), the same on both sides; no extra margin is introduced |
| Compact tables are untouched | the marker is applied only when `table.scrollWidth > wrap.clientWidth + 8`; nothing else gains the class |
| A cell can be read | cells wrap (`white-space: normal`, `overflow-wrap: anywhere`) and the table is `table-layout: fixed` at `width: 100%` |
| Gates | unit **805 / 0**, integration **193 / 0**, render **admin 20 / 124**, `pm` 19 / 118, `analyst` 18 / 92, smoke **14 claims**, seam **7**; image `piq/webapi:3.3.60` |

### Limits

* **A control inside a cell keeps its own width**, so a table with buttons may still need a small horizontal scroll (measured 94 px on the
  screening page) — the panel itself is full width and the cells wrap.
* **The marker is computed**, not authored: a table that fits gains nothing, which is what keeps compact panels compact.

## WAVE-3.47 · Work Item `WI-0228` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.47` — the lead clarified that the table's containing panel is **inner** to the page's form/panel; `WAVE-3.46` had
stretched the outer one.

| Claim | Evidence |
| :--- | :--- |
| Every panel in the chain is stretched | render `screening-wide-table`: **`stretched`** — each `.piq-panel`/`.piq-zone` between the table and `.piq-content` is within 0–1 px of its parent's width |
| The table still fits and wraps | the same route: **`full-width`** (table ≤ wrap + 2 px, panel = parent width) |
| Only overflowing tables are touched | `markLongTables()` clears the class from every element first, then marks the ancestors of a table only when `scrollWidth > clientWidth + 8` |
| Compact tables are untouched | the same rule: no overflow, no marking |
| Gates | unit **805 / 0**, integration **193 / 0**, render **admin 20 / 125**, `pm` 19 / 119, `analyst` 18 / 93, smoke **14 claims**, seam **7**; image `piq/webapi:3.3.61` |

### Limits

* **The stretch stops at the page content**: nothing wider than `.piq-content` is forced, so the shell's own columns are respected.
* **A control inside a cell keeps its width**, so a table with buttons may still scroll a little horizontally.

## WAVE-3.48 · Work Item `WI-0229` (validated 2026-12-06)

*Session*: `Stage-3-Wave-3.48` — the lead: the screening panel should use **all available width**; it was not.

| Claim | Evidence |
| :--- | :--- |
| A long-table page is no longer capped at the reading measure | render `screening-wide-table`: **`unbounded`** — `.piq-content` carries `piq-content-wide` and its computed `max-width` is `none` |
| The panel and the table reach that width | the same route: **`full-width`** (table ≤ wrap + 2 px, panel = parent width) and **`stretched`** (every panel in the chain within 0–1 px of its parent) |
| A page of prose keeps its measure | the class is toggled only when a table overflows (`table.scrollWidth > wrap.clientWidth + 8`) |
| Why not `:has()` | the layout's `max-width` lives in `PiqMainLayout.razor.css` as `.piq-content[b-…]`; the first rule lost in the check's browser and was replaced by a class + element selector, which wins on every browser |
| Gates | unit **805 / 0**, integration **193 / 0**, render **admin 20 / 126**, `pm` 19 / 120, `analyst` 18 / 94, smoke **14 claims**, seam **7**; image `piq/webapi:3.3.63` |

### Limits

* **The cap is only lifted where a table overflows**: the reading measure still governs pages that are mostly text, which is its purpose.
* **The check's window is 1280 px**, where 78rem was not binding; the assertion proves the **rule** (computed `max-width: none`), and the lead's
  wider window is where the extra space appears.

## WAVE-3.49 · Work Item `WI-0230` (validated 2026-12-07)

*Session*: `Stage-3-Wave-3.49` — the lead: the 8-K entry was "not that informative"; every entry must be practical.

| Claim | Evidence |
| :--- | :--- |
| The exact live 8-K now reads as an event | `FilingEventTimelineTests` uses the recorded MSFT payload (outer `CorporateEvent`, payload `eventType: Filing`): headline **"8-K — Current report (material event)"**, sentence **"A current report (8-K) was filed on 5 Nov 2026."**, chips carry the form's meaning |
| Identifiers move out of the sentence | the same fact asserts `accession 0001193125-26-448357` and `document d177209d8k.htm` in **Details**, and that the sentence no longer contains "SEC EDGAR filing 8-K" |
| "Unclassified" is not printed as a finding | the same fact asserts **"Impact not yet measured."** and that neither detail nor impact contains "Unclassified"; the render check asserts no page prints `Classified Unclassified` |
| A date-only fact stops pretending to a time | the entry carries `DateOnly`, and the timeline renders "5 Nov 2026" |
| A record captured before the enrichment is not invented for | the same fact asserts **"items were not recorded in this capture"** in the details |
| An enriched filing carries its items and its link | `FilingEventTimelineTests`: chips `2.02 Results of operations and financial condition`, `9.01 Financial statements and exhibits`, and the SEC filing URL |
| Every surface is treated alike | recalibrations read as "A recorded recalibration of … moved opportunity −4, risk +6 and confidence −2 points"; notifications carry severity and read state as chips |
| Gates | unit **811 / 0**, integration **193 / 0**, render **admin 20 / 127**, `pm` 19 / 121, `analyst` 18 / 95, smoke **14 claims**, seam **7**; image `piq/webapi:3.3.64` |

### Limits

* **Old rows cannot gain items**: the capture did not record them; the entry says so and keeps the identifiers it has.
* **A filing link needs a URL**: rows captured before the enrichment carry no `filingUrl`, so the link is absent until a fresh capture.
* **No impact is computed here**: the timeline reports what the record says; measuring the reaction remains the impact calculator's job.

## WAVE-3.50 · Work Items `WI-0231` / `WI-0232` (validated 2026-12-07)

*Session*: `Stage-3-Wave-3.50` — the lead: "work on a, and b" (re-capture the filing index; state the market's reaction).

| Claim | Evidence |
| :--- | :--- |
| The filing index can be re-captured on demand | live: `POST /api/opportunities/{MSFT}/refresh/filings` wrote **85** filing rows; the same call under the Developer tier is refused with the budget's own reason (100 calls/month, 251 recorded) |
| A re-captured filing states its subject | live payload: the 2026-11-05 8-K reads *"It covers 5.02 Departure or appointment of directors or officers"* |
| A re-captured filing carries its address | live payload: `…/000119312526448357/d177209d8k.htm`; `PiqTimeline` composes it as the entry's link (unit fact) |
| An event states the measured reaction | `PiqEventReactionTests`: first session after the event, signed change, volume ratio, and `null` when no session follows |
| The reaction reaches the entry | `PiqEventReactionTests.TheTimelineShowsTheReactionOnAFilingEntry`: `Next session: +2% · volume 2× the 4-session average` |
| The live reaction matches the arithmetic | probe: the 2026-11-05 8-K → **2026-11-06**, **−0.99%**, volume **1.07×** the 20-session average (bars 250, baseline 20) |
| A re-captured filing is one entry | `TwoCapturesOfOneFilingCollapseToTheRicherOne`: one entry, the enriched chips and the SEC link |
| The action is offered to the right principal | render: `[data-action=refresh-filings]` present for `Opportunity.Update` (pm) and absent for the analyst |
| Gates | unit **817 / 0**, integration **193 / 0**, render **admin 20 / 127**, `pm` 19 / 122, `analyst` 18 / 95, smoke **14 claims**, seam **7**; image `piq/webapi:3.3.66` |

### Limits

* **Repeated captures write a new event row per payload version** (identity is the payload fingerprint): the store now holds more filing
  rows than filings. The timeline collapses them; purging superseded rows is a destructive act that needs its own decision.
* **The probe required the Professional tier** because the Developer budget was spent (251/100 recorded); the free default was restored.
* **The reaction is the first session's answer, not a study**: no benchmark adjustment, no window, no significance claim.

## WAVE-3.51 · Work Items `WI-0233` / `WI-0234` (validated 2026-12-08)

*Session*: `Stage-3-Wave-3.51` — the lead: a tracked ticker (AMZN) held no events and the radar reported nothing; what fills a record?

| Claim | Evidence |
| :--- | :--- |
| One action fills a record | live: `POST /api/opportunities/{AMZN}/fill?years=5` returned three steps (refresh, five years of history, filing index) — and on an already-filled record it reported **0** rows per step rather than pretending to write |
| The fill reports each step's refusals | the probe's first step names the refused source: *"the market snapshot from Yahoo Finance was refused: … 429 TooManyRequests"* |
| A record can go from empty to usable | AMZN before: **0 bars**, no statements, no segments, no news, no filings; after: **1 175 bars**, **75** periods, **3** segments, **20** news rows, **87** filing rows |
| The radar reports only what an assessment recorded | before the act `latestAssessment` was **null** and every score **0**; after `POST …/metrics/assessments`: opportunity **47.33**, risk **100**, confidence **55**, predictability **18.9**, **3 of 7** dimensions, fingerprint `4abb9908…`, and `/metrics` reports them with `latestAssessment` set |
| The two acts are offered where a reader needs them | render: `[data-action=fill-record]` on the detail page (`Opportunity.Update`); `[data-action=run-assessment]` on the dashboard, offered **whether or not** an aggregate exists |
| The fill is one act, not a hidden summary | `OpportunityFillServiceTests`: three steps, each with its own rows and refusals, and the total equals their sum; an unknown opportunity is **404**, not an empty report |
| Gates | unit **819 / 0**, integration **193 / 0**, render **admin 20 / 130**, `pm` 19 / 124, `analyst` 18 / 96, smoke **14 claims**, seam **7**; image `piq/webapi:3.3.68` |

### Limits

* **The tier budget gates a fill**: the Developer tier allows 100 calls a month and this environment has recorded 253, so a fill is refused
  until the window renews (2027-01-01) unless the host is configured with `REFRESH_SUBSCRIPTION=Professional`.
* **The snapshot remains refused by the upstream** (Yahoo 429): the fill reports it; the record is still usable from statements, bars and news.
* **An assessment is a record, not a refresh**: it stores the score the evidence supports and never invents a dimension it could not score.

## WAVE-3.52 · Work Item `WI-0235` (validated 2026-12-08)

*Session*: `Stage-3-Wave-3.52` — the lead: make the fill work within each subscription's capabilities and limits instead of being refused.

| Claim | Evidence |
| :--- | :--- |
| The plan is readable without spending a call | `GET /api/opportunities/{AMZN}/fill/plan?years=5` answered every step's decision and cost with **no** provider call (`Opportunity.Read`) |
| A filled, fresh record costs nothing | free tier: refresh **SkipFresh**, filings **SkipFresh** (captured within a week), history **SkipFresh** (1 175 sessions ≥ 5 years) — **planned 0** |
| A spent budget attempts nothing instead of being refused | `POST …/fill` on the spent tier returned **no refusal**: each step reported *deferred* or *already current*, rows **0** |
| The renewal named is the binding one | with the month spent the plan names **2027-01-01**, not the day window; `BindingRenewal` prefers the later window when both are spent |
| A budget that fits runs the steps it can pay | Professional (476 remaining): history planned **5** calls, ran, spent 5 of 5 |
| Freshness never asks a provider | `FillStateReader` reads counts and timestamps from SQL Server and the event store only |
| Tight budgets shrink history rather than fail | `FillPlannerTests.ATightBudgetShrinksHistoryRatherThanFailing`: 3 calls → refresh, filings, history reduced to **1** year |
| Gates | unit **822 / 0**, integration **193 / 0**, render **admin 20 / 130**, `pm` 19 / 124, `analyst` 18 / 96, smoke **14 claims**, seam **7**; image `piq/webapi:3.3.71` |

### Limits

* **A fresh record is skipped by design**: the rule trades a possible short history (200 sessions a year) for not re-reading a covered window —
  the cheaper error, and the reason a filled record now costs zero calls.
* **The budget still caps the month**: on the Developer tier this environment remains at 253/100 until 2027-01-01; the plan says so instead of
  failing a call.
* **The snapshot remains refused upstream** (Yahoo 429); the plan cannot buy a provider that refuses.

## WAVE-3.53 · Work Item `WI-0236` (validated 2026-12-12)

*Session*: `Stage-3-Wave-3.53` — the lead: "work on this" (show the fill plan on the detail page before the button is pressed).

| Claim | Evidence |
| :--- | :--- |
| The plan is on the page before the act | render: `[data-action=fill-plan]` present on the detail route (`pm` **19 / 125**), carrying `data-piq-plan-cost` |
| It describes the act as it would run now | the page reads `/fill/plan` with the record and again when the history span changes (`@bind:after="LoadFillPlanAsync"`) |
| A reader sees the cost and the reason | live AMZN plan: **planned 0**, **remaining 0**; refresh **deferred — "renews at 2027-01-01"**; filings and history **already current** |
| The block is empty only when the read fails | a failed read shows `fillPlanProblem` instead of an empty block |
| The dependency gate is green without suppression | Release build **0 warnings / 0 errors** with `TreatWarningsAsErrors` and `NuGetAudit` on; `DEC-170` records the two pins (family 10.0.16, `Microsoft.Bcl.Cryptography` 10.0.16) |
| Gates | unit **822 / 0**, integration **193 / 0**, render **admin 20 / 131**, `pm` 19 / 125, `analyst` 18 / 96, smoke **14 claims**, seam **7**; image `piq/webapi:3.3.73` |

### Limits

* **The plan is a snapshot**: it is read with the page and on span change; a long-open tab may show a stale remaining-calls figure until the
  page reloads (the fill itself re-plans server-side, so the act is never decided by the stale copy).
* **The deferred step still names a date a month away** on the Developer tier in this environment; that is the recorded truth, not a defect.
* **Two advisories were remediated in this wave**, not suppressed: the family bump and the cryptography pin are part of the delivery record
  (`DEC-170`).

## WAVE-3.54 · Work Item `WI-0237` (validated 2026-12-12)

*Session*: `Stage-3-Wave-3.54` — the lead: "work on the tier-aware fill schedule" (spend the day's calls across tickers).

| Claim | Evidence |
| :--- | :--- |
| The schedule is readable without spending a call | `GET /api/opportunities/fill/schedule` answered 7 entries with need ranks, decisions and reasons; no provider was called |
| Need orders the queue | free-tier probe: AAPL and *SEC PRESS RELEASES* **190**, SMOKE-ZZ and TSM **115**, NVDA **35**, AMZN and MSFT **25** — no bars outranks no statements, which outranks a stale series |
| The budget is allocated, not consumed by the first click | Professional probe: planned **36** calls across 7 tickers; AMZN and MSFT needed **1** call each, AAPL/TSM/others **7** |
| Nothing is attempted that does not fit | free tier: every entry **deferred** with *"the budget cannot pay for 1 call(s); it renews at 2027-01-01"*, planned **0**, run filled **0** with **no refusals** |
| A zero-cost ticker cannot starve the next | `FillSchedulePlannerTests.AFreshTickerCostsNothingAndDoesNotStarveTheNext`: the fresh ticker plans 0 calls and the next still runs |
| The run fills what it planned | Professional run: **7** tickers filled, **4 001** rows written, each ticker's refusals named (Yahoo snapshot 429; the fixture and the non-security feed refused) |
| The run is an administrator act | render route gated on `Administration.Manage`; the route requires the capability |
| A missing registration cannot take the host down again | `ITrackedTickerReader` moved to the application registrations after a startup DI validation failure was caught and fixed in this wave |
| Gates | unit **827 / 0**, integration **193 / 0**, render **admin 20 / 132**, `pm` 19 / 126, `analyst` 18 / 97, smoke **14 claims**, seam **7**; image `piq/webapi:3.3.74` |

### Limits

* **The schedule spends budget on rows that cannot be filled**: the smoke fixture (`SMOKE-ZZ`) and a news-feed symbol (`SEC PRESS RELEASES`)
  are tracked opportunities and consumed calls before their providers refused them. A follow-up item is proposed rather than a silent filter.
* **The order is by data need, not by investment priority**: it queues captures; it does not rank opportunities.
* **The plan is a snapshot**; the run re-plans per ticker, so the act never relies on the stale copy.

## WAVE-3.55 · Work Item `WI-0238` (validated 2026-12-12)

*Session*: `Stage-3-Wave-3.55` — the lead: *"I agree work on WI-0238 now"* (the schedule must not pay for rows that cannot be filled).

| Claim | Evidence |
| :--- | :--- |
| The fixture is excluded, explicitly | live schedule: `SMOKE-ZZ` → **Excluded**, *"the symbol is the platform's render fixture, not a security (DEC-118); the smoke and render gates own it"* |
| A row that is not a ticker is excluded on its name | live schedule: `SEC PRESS RELEASES` → **Excluded**, *"'SEC PRESS RELEASES' is not a ticker: the symbol carries whitespace or is too long to be one"* |
| An unresolved identity is excluded on evidence | rule: no exchange recorded, no bar, and an ingestion run exists (the provider was asked) — `SEC PRESS RELEASES` has an empty exchange and 0 bars; `AMZN` has `NASDAQ` and 1 179 |
| A structural provider refusal excludes on its own words | rule matches *"carries no quotes element"*, *"does not list ticker"*, *"no timeseries data"*; rate limits and outages never match |
| An excluded row costs nothing | the schedule's planned cost ignores it (probe: 6 entries after the archive, **planned 0** on the spent tier); a zero-cost plan is constructed for it, never a priced one |
| The archive is a reversible, audited act | `POST /api/opportunities/{id}/archive` → `archivedAt=2026-12-12 07:23:58`, `archivedBy=Development Administrator`, reason recorded; the schedule then listed **6** entries |
| A new ticker is not excluded | the rule requires the *identity never resolved* (no exchange, no bar, a run exists); a resolved identity with no bars yet is eligible |
| Gates | unit **829 / 0** (2 exclusion facts), integration **193 / 0**, render **admin 20 / 132**, `pm` 19 / 126, `analyst` 18 / 97, smoke **14 claims**, seam **7**; image `piq/webapi:3.3.76` |

### Limits

* **`ConnectorIngestionRuns.Detail` was null for the feed row**, so the structural-refusal rule could not fire on this data; the symbol-shape
  and unresolved-identity rules did. The rule stays because the refusal text is what a future connector records.
* **The ticker-shape rule is a heuristic** (no whitespace, ≤ 12 characters): it is deliberately narrow, and the two stronger rules cover the
  cases it misses.
* **`SMOKE-ZZ` remains in the store** by design: the smoke and render gates depend on it, and it is excluded rather than removed.

---

## WAVE-4.1 · Work Items `WI-0239` / `WI-0240` (validated 2026-12-12)

*Session*: `Stage-4-Wave-4.1` — opened by `DEC-173` on the lead's *"how can we get Multiples, DDM, and Asset-based fully supported, lets try to get those methods supported"*, answered *"all three sessions — approve the migration too"*.

| Claim | Evidence |
| :--- | :--- |
| The input read answers 200 with the recorded aggregates and a verdict per method | integration `ValuationRouteTests.TheInputReadServesTheRecordedAggregatesAndAVerdictPerMethod`; live probe `AAPL`: 13 inputs, 4 methods, DCF / PeerMultiples / DDM **true**, AssetBased **false** with *"the record carries no total assets or total liabilities"* |
| Every input carries a value or a non-empty reason, never a zero | integration (absence asserted for the dividend and the six balance-sheet rows); unit `ARecordWithNoStatementsSaysSoRatherThanReturningZeros` |
| The trailing twelve months are never "the last four rows" | unit `AQuarterlySeriesWithAGapIsNotSummedAsATrailingYear`, `AStaleAnnualPeriodIsNotUsedWhenLaterQuartersAreRecorded`; delivered rule `TrySelectStub` with unit `AFiscalYearIsRolledForwardWithTheQuarterThatFollowsIt` and `AStubWithoutItsPriorYearQuarterIsRefusedRatherThanApproximated` |
| The share count exists only where net income and EPS are both positive | unit `SharesAreDerivedFromNetIncomeOverEps`, `ALossMakingYearYieldsNoShareCount` |
| Dividends are summed over the year ending at the last recorded session | unit `DividendsAreSummedOverTheYearEndingAtTheLastRecordedSession`; live probe `AAPL` DPS **0.80**, `MSFT` **3.71** |
| A non-payer is an absence, not a zero, and the model is not applied to it | unit `ANonPayerIsAbsentRatherThanZeroAndTheModelIsNotAppliedToIt`; live probe `AMZN` DividendDiscount **false** |
| The recorded dividend is now readable by any arithmetic | integration `TheBarsReadNowServesTheRecordedDividend`; `RecordedBarModel.Dividend` and the client's `RecordedBar.Dividend` |
| A peer with no computable multiple is listed and counted as excluded | unit `APeerWithNoComputableMultipleIsCountedAsExcludedNotAsZero`; live probe: `TSM` listed with its reason, `excluded=1` |
| Below three assessable peers there is no median | unit `BelowThreeAssessablePeersThereIsNoMedianAndTheReasonSaysWhy`, `ACohortOfExclusionsAloneIsNotAMedian`; live probe: Technology cohort **n = 2** and no median |
| The median convention is right for odd and even cohorts | unit `AnOddCohortTakesTheMiddleValue`, `AnEvenCohortTakesTheMeanOfTheTwoMiddleValues` |
| An explicit cohort is accepted and the subject is never its own peer | integration `TheCohortIsTakenOverTheRecordedSectorAndExcludesTheSubjectAndTheFixture` (named cohort + malformed cohort 400); live probe `AMZN?peers=AAPL,MSFT,NVDA` → **P/E median 22.97**, **P/S median 9.46**, n = 3 |
| Both routes are guarded like every other opportunity-scoped read | integration `AnUnknownOpportunityAnswers404OnBothRoutes`, `BothRoutesAreGuardedLikeEveryOtherOpportunityRead` |
| Gates | Release **0 warnings / 0 errors**; unit **847 / 0**; integration **198 / 0**; seam **7**; **no migration, no package, no capability** |

**Correction recorded.** `EventMetadataIngestionTests` expected the filing title `"10-K filed 2025-10-31"`. `WAVE-3.49`
(`WI-0230`, `DEC-166`) replaced that mechanical title with the form's meaning — `"10-K — Annual report"` — and moved the
filing date into `eventDate` and the event timestamp. The expectation predated that change and the assertion (not the
reader) was corrected here; the suite's first run in this session reported it as the one failure against **198** tests.

### Limits

* **No Technology ticker reaches three assessable peers on this record.** `AAPL`, `MSFT` and `NVDA` are measurable and
  `TSM` is not (zero statements), so a sector cohort yields **n = 2** and no median for every one of them; the explicit
  `?peers=` cohort is what makes the method usable until the universe widens (`WI-0136`).
* **`TSM`'s absence is a reader gap, not a data gap** — it files a `20-F` tagged in `ifrs-full`, which the SEC reader
  does not accept. `DEC-174` / `WAVE-4.2` widens both; until then the absence is named rather than approximated.
* **The stub rule refuses when the prior-year quarter is missing**, so a recently listed company with a year and two
  quarters of history gets no trailing twelve months. That is deliberate: eleven months dressed as a year is a different
  measurement.
* **The render gate was not re-run**: no page markup changed, and the one client-side change is an additive property on
  `RecordedBar` (`Dividend`), which nothing in the shell reads yet. The served bundle is still the previous image's, so a
  render run would have exercised the old build and proved nothing about this wave.

---

## WAVE-4.2 · Work Item `WI-0241` (validated 2026-12-12)

*Session*: `Session: Stage-4-Wave-4.2` — `DEC-174` (accepted at the `WAVE-4.1` open) authorizes the canonical model change.

| Claim | Evidence |
| :--- | :--- |
| The seven facts are nullable columns, at the platform's money precision | migration `20261212201117_WAVE42_StatementBalanceFacts`: seven `AddColumn<decimal>(type: "decimal(18,4)", nullable: true)`; the configuration declares `HasPrecision(18, 4)` per column because `ApplyDefaultDecimalPrecision` matches `typeof(decimal)` only |
| The migration applies on the host instance and on the hosted store | `dotnet ef database update` → **10** applied in both (`__EFMigrationsHistory` lists `WAVE42_StatementBalanceFacts` last); `Down` drops exactly the seven |
| The reader maps every fact, with the debt as the sum of what was filed | unit `TheSevenFactsAreMappedAndTheDebtIsTheSumOfWhatWasFiled` (assets 4 000, liabilities 2 500, debt 900 + 100, cash 500, D&A 300, shares 7 500 000, DPS 0.83) |
| An absent fact stays `null`, never zero | unit `AFactTheFilingDoesNotCarryStaysNullRatherThanBecomingZero` |
| A foreign private issuer's statements are read at all | unit `AForeignPrivateIssuersIfrsFactsAreReadAtAll` — an `ifrs-full` payload with no `us-gaap` block, `form: 20-F`, mapped through `ConceptBlock`'s taxonomy order |
| Existing rows keep reading | the columns are additive and nullable; the `WAVE-4.1` input read still reports the balance-sheet inputs as `absent` with their reason on a store whose rows predate the fill |
| The idempotent update path carries the new facts | `CanonicalIngestionService`'s `FinancialPeriod` existing-row copy assigns all seven |
| Gates | Release **0 warnings / 0 errors**; unit **850 / 0** (847 → +3); integration **198 / 0**; seam **7**; no package, no capability, no route |

### Limits

* **No live row carries a value in the new columns yet.** The only way to fill them is a refresh or fill, and the tier's
  daily budget is spent — the refusal reads *"The Developer tier allows 10 refresh calls a day and 89 are recorded"*. The
  mapping is therefore proved against payloads, not against a filled store; `WI-0256` records the budget defect and
  `WI-0242` opens once one ticker has been re-read.
* **The concept map is the taxonomy's common core**, not its whole surface: 24 slugs across `us-gaap` and `ifrs-full`.
  A filer that tags a fact under a name outside that set reads as absent, which is the honest outcome.
* **`ApplyDefaultDecimalPrecision`'s blind spot was not fixed**, only worked around: six existing nullable decimal columns
  remain `decimal(18,2)`. Widening them is its own item and its own migration.
* **The image was not rebuilt**: the change is server-side only, the schema is applied by an operator, and the served
  bundle is unchanged.

---

## WAVE-4.2-Refinement · Work Item `WI-0256` (validated 2026-12-13)

*Session*: `Stage-4-Wave-4.2-Refinement` — the lead: *"lets work on WI-0256 now"*, after the defect's premise was re-measured.

| Claim | Evidence |
| :--- | :--- |
| The day window was never the defect | measured 2026-12-13: **0** runs started that day, so the budget had renewed as designed |
| The basis was: the harness spends the tier's day | dev store, 2026-12-12: **1 604** runs labelled `integration-test` against **6** real ones; the hosted store's rows were all real acts (`refresh:…`, `backfill:…`, `piq-eod-indexing-daily`) |
| A harness run is not billable, and an unlabelled one is | unit `AHarnessRunIsNotATierCallAndAnUnlabelledOneIs` — a theory over `integration-test`, `smoke-test`, `render-fixture`, `seed`, three real labels, `null` and empty |
| Fifty harness rows move the day by zero; two real calls move it by two | integration `TheHarnessRunsDoNotSpendTheDayButAPrincipalsCallDoes` (before/after on `IRefreshPolicy.DecideAsync`, rows removed in `finally`) |
| A refusal names what consumed the day, biggest first, and says the harness does not count | integration `ARefusalNamesWhatConsumedTheDayAndLeavesTheHarnessOut`: forced one-call ceiling, the reason contains `refresh:{marker}` and *"Harness runs do not count"*, and does **not** contain `integration-test` |
| The existing budget rules still hold | `RefreshPolicyRouteTests` and the refresh/fill routes pass unchanged; unit **859 / 0**, integration **200 / 0** |
| Gates | Release **0 warnings / 0 errors**; seam **7**; no migration, no package, no capability |

### Limits

* **The monthly window counts the same basis**, and its refusal does not yet carry the breakdown the daily one now does.
  The day is where the operator hits the wall first, so the month keeps its one-line sentence.
* **A new harness label must be added to `HarnessJobIds`** or it will count. The set is deliberately explicit and small:
  a label the platform does not recognise is treated as a real call, which is the safe direction for a budget.
* **The dev store still holds 1 604 harness rows** from 2026-12-12 and thousands from earlier days. They are excluded from
  the budget by label, and they are the record of what the suite ingested; nothing prunes them (a retention item, if the
  store ever needs one).
* **The hosted store's budget is spent by real acts** — 79 refreshes by one principal on one day — which is the tier
  working, not a defect. `WI-0136` (a wider provider tier) is the procurement that changes it.

---

## WAVE-4.4 (partial) · Work Item `WI-0242` (validated 2026-12-13)

*Session*: `Stage-4-Wave-4.4`, the derived quantities — the item `WAVE-4.2` carried and `WI-0256` unblocked.

| Claim | Evidence |
| :--- | :--- |
| Market capitalisation is the last close × the recorded share count, and says the provider snapshot is not read | unit `TheEnterpriseValueAddsRecordedDebtAndSubtractsRecordedCash` (1 425) and the basis text asserted in the same fact |
| Enterprise value adds recorded debt and subtracts recorded cash | unit (2 025); integration **1 900** market cap and **2 500** EV from the seeded record |
| A missing debt or cash figure leaves EV **absent**, naming the component — never a smaller or larger number | unit `AMissingCashFigureLeavesEnterpriseValueAbsentRatherThanLarger`, `AMissingDebtFigureLeavesEnterpriseValueAbsentRatherThanSmaller` |
| EBITDA is the trailing twelve months of operating income plus depreciation | unit `EbitdaAddsDepreciationToTheTrailingTwelveMonthsOperatingIncome` (560); integration **560**; absent without D&A (`AMissingDepreciationFigureLeavesEbitdaAbsent`) |
| Balance-sheet facts are **stocks** from the latest period; flows are summed | unit `BalanceSheetFactsAreStocksAndFlowsAreSummed` (assets 5 000 from the last quarter, D&A 80 from four) |
| A filed share count beats the net-income ÷ EPS derivation, and the source travels | unit `TheStatementShareCountBeatsTheNetIncomeDerivationAndSaysSo`, `WithoutAStatementShareCountTheDerivationIsUsed`; integration share status **derived** |
| A per-share figure names the source it divided by, and is absent without a count | unit `APerShareFigureNamesTheSourceItDividedBy` (13.3333), `APerShareFigureIsAbsentWithoutAShareCountAndNamesWhy` |
| The asset floor becomes assessable when the latest period carries both sides and a share count | unit `TheAssetFloorBecomesAssessableWhenTheLatestPeriodCarriesBothSides`; integration asserts it **true** |
| The read exposes every input with provenance | input read 13 → **16** rows; dividends resolve to the statement's line (**2.00**) with its source in the basis |
| Gates | Release **0 warnings / 0 errors**; unit **859 → 870**; integration **200 / 0**; seam **7**; no migration, no package |

**Live evidence.** A refresh on the hosted store brought **TSM** from **0 to 12 statement periods, 10 carrying total
assets** — the `20-F`/`ifrs-full` widening proved on the real record. The four older tickers still read `absent`.

### Limits

* **A re-read does not backfill** (`WI-0276`): ingestion deduplicates by fact fingerprint, so re-reading a statement whose
  rows exist writes nothing and leaves the new columns `null`. 315 periods, 10 with total assets, all ten from rows
  written after `WAVE-4.2`. `DEC-174`'s claim that a fill re-reads and fills them is **false as implemented**; the
  correction is in the backlog item.
* **`TotalDebt` is null on every row** (`WI-0277`): the concept map holds names the filers do not use for borrowings, so
  enterprise value stays absent even where assets landed. The absence is named, not faked.
* **The live probe needed the Professional tier**: the scheduler had already spent the day's ten developer calls
  (`piq-eod-indexing-daily 19`, `piq-market-data-hourly 10`, `piq-news-hourly 2`) — the corrected refusal named them,
  which is `WI-0256` doing its job, and a scheduling-versus-operator headroom question that is not yet an item.
* **The image was not rebuilt** — server-side change, no client, no schema.

---

## WAVE-4.4 (partial) · Work Item `WI-0276` (validated 2026-12-13)

*Session*: `Stage-4-Wave-4.4`, continued — the backfill the derived quantities needed.

| Claim | Evidence |
| :--- | :--- |
| A redelivery re-applies the canonical row instead of being skipped | integration `StatementBackfillTests.ReReadingARecordedStatementFillsTheFactsTheModelGained`: same payload twice, columns nulled in between, the row is filled again |
| The provenance ledger still records the fact once | the same fact asserts `FactsRecorded == 0` on the second delivery |
| An unchanged redelivery still writes nothing | a third delivery asserts `CanonicalRowsUpdated == 0`, `CanonicalRowsInserted == 0`, `FactsRecorded == 0` — the idempotency `DEC-176` keeps |
| A row counts as updated only when it changed | EF's change tracker decides it, so "re-applied" and "changed" are different answers |
| A statement re-read fills the columns the model gained | live: `POST …/refresh` on `AMZN` reports **75** rows re-applied and the read serves total assets **1 243 390 M**, debt **179 952 M**, cash **55 783 M**, D&A **79 353 M**, shares **10 811 M** |
| The derived figures work on real data as a result | market capitalisation **2 728 588 M**, **enterprise value 2 852 757 M**, **EBITDA 183 719 M** for `AMZN` |
| Gates | Release **0 warnings / 0 errors**; unit **870 / 0**; integration **200 → 201**; seam **7**; no migration, no package |

### Limits

* **`Total liabilities` remains absent for `AMZN`** — its payload carries no `Liabilities` concept — so the asset floor
  stays unassessable there. The absence names it.
* **`WI-0277` narrowed rather than closed**: the us-gaap filers now compute enterprise value; the IFRS filer does not,
  because its borrowings are tagged under a name the map does not hold.
* **Every redelivery now re-writes its rows** instead of skipping them. Ingestion is a scheduled, low-frequency path and
  the provenance ledger is unchanged, but a payload with thousands of facts costs more on a re-read than it did.

---

## WAVE-4.4 (partial) · Work Item `WI-0277` (validated 2026-12-13)

*Session*: `Stage-4-Wave-4.4-Refinement`, continued — the IFRS names, and the currency they arrive in.

| Claim | Evidence |
| :--- | :--- |
| The IFRS borrowings sum into total debt | unit `TheIfrsBorrowingsConceptsSumIntoTotalDebt` (`LongtermBorrowings` 900 + `CurrentPortionOfLongtermBorrowings` 100 = 1 000) |
| IFRS splits depreciation from amortisation, and both count | unit `TheIfrsSplitDepreciationAndAmortisationAreSummed` (300 + 50 = 350) |
| The IFRS operating result feeds the same flow as the us-gaap one | unit `TheIfrsOperatingResultFeedsTheSameFlowAsTheUsGaapOne` (40) |
| The traded currency wins when a fact carries two | unit `TheTradedCurrencyWinsWhenOneFactCarriesTwo` (TWD 3 000 / USD 90 → 90; assets 16 500 / 500 → 500) |
| A real foreign filer now reads its whole balance sheet in USD | live `POST …/refresh` on `TSM`: revenue **88 268 M**, operating income **40 318.8 M**, D&A **20 213.4 M**, assets **204 079.4 M**, liabilities **73 574 M**, **debt 2 796 M**, cash **64 886.5 M** |
| EBITDA is a real sum, not depreciation alone | live `TSM` **60 532.2 M** — it read **20 213.4 M** when the operating result was unmapped and defaulted to zero |
| Enterprise value follows the debt line | live `AMZN` **2 852 757 M** (`WI-0276`'s probe); `TSM`'s stays absent for the ADR reason below |
| Gates | Release **0 warnings / 0 errors**; unit **873 → 874**; integration **201 / 0**; seam **7**; no migration, no package |

### Limits

* **`TSM`'s market capitalisation and enterprise value remain absent** — deliberately. Its payload reports `25 932 524 521`
  common shares while the NYSE line is an **ADR of five common shares**, so price × common count overstates the company
  fivefold. `WI-0278` registers the ratio as an authored fact; until then the refusal is the honest answer.
* **The 50/200-day and RSI context is untouched by this**; it belongs to `WAVE-4.11`.
* **A flow a filing omits still reads as zero** for the canonical columns that are not nullable (`OperatingIncome`,
  `NetIncome`, `EPS`), which is how `TSM`'s EBITDA first equalled its depreciation. The IFRS name is now mapped, but the
  nullability gap remains for a filing that genuinely omits the concept — a model change, not a mapping one.
* **Every redelivery re-writes its rows** (`DEC-176`); a 20-F payload is larger than a 10-K's, so a re-read costs more.

---

## WAVE-4.4 (partial) · Work Item `WI-0278` (validated 2026-12-13)

*Session*: `Stage-4-Wave-4.4-Refinement`, continued — the ADR ratio.

| Claim | Evidence |
| :--- | :--- |
| A ratio divides the share count before it meets a price | unit `ADepositaryRatioDividesTheShareCountBeforeItMeetsAPrice`: 25 932 524 521 common ÷ 5 = 5 186 504 904.2, and the market capitalisation is price × that, not price × common |
| The source travels with the count | the same fact asserts `SharesSource` contains both "depositary ratio" and the recorded source text |
| A foreign filer's shares come from its cover page | unit `AForeignFilersCoverPageShareCountIsRead`: `dei:EntityCommonStockSharesOutstanding`, latest end date wins |
| A security without a ratio is unchanged | the ratio parameter is optional; every existing fact passes unchanged and unit **874 → 876** with no expectation moved |
| The live record computes | `TSM` shares **5 186 504 904**, market capitalisation **1 716 577 528 143**, enterprise value **1 654 487 028 143** at a last close of **330.97**, against recorded assets of **204 079.4 M** |
| Gates | Release **0 warnings / 0 errors**; unit **876 / 0**; integration **201 / 0**; seam **7**; no migration, no package |

### Limits

* **The ratio is configuration, not a database fact.** It is authored and sourced
  (`Valuation:DepositaryRatios:<symbol>` plus a source string) but changing it needs a deployment, and it cannot be
  administered from the UI. The column-and-route variant the item sketched remains available as its own item; it was not
  taken because it needs a migration and a new write surface for one security's arithmetic.
* **Only the latest period receives the cover count**, because a cover date is not a period end. That is what the
  aggregates read as "now", and older periods keep their own record rather than a back-dated guess.
* **A security with no ratio and no statement-level shares still reads absent** — the deliberate outcome, never a count
  five times the truth.

---

## WAVE-4.13 (partial) · Work Items `WI-0265`, `WI-0266` (validated 2026-12-13)

*Session*: `Stage-4-Wave-4.13` — the lead: *"users want to see symbols that exist and are useful nothing else, don't ever show those anywhere."*

| Claim | Evidence |
| :--- | :--- |
| One rule, in one place | `OpportunityVisibility` (Domain): `Visible` (the expression the repository queries with) and `IsVisible`/`Ineligibility` (the in-memory form), plus a unit fact that runs both over the same 11 cases and fails if they ever disagree |
| The clauses | unit theory: a ticker with an exchange is visible; the fixture prefix, a symbol with a space, a symbol over 12 characters, an empty symbol and an empty exchange are not |
| A new ticker with no history is visible | unit `ATickerWithNoHistoryIsVisibleBecauseAnAbsentSeriesIsNotAnAbsentSecurity` |
| The list excludes hidden rows and its total agrees | integration `TheListServesOnlyUsableSecuritiesAndItsTotalAgrees`: every row has an exchange, the total equals the page, the created visible ticker is present and the created hidden one is not |
| A hidden row is not reachable by link | integration `AHiddenRowIsNotReachableByIdentifierUnlessTheGateAsks`: **404** by id, **200** with `includeHidden=true`, and **0** by symbol without it |
| A visible ticker is unaffected | integration `AVisibleTickerIsUnaffectedByTheRule` |
| The gates can still do their job | `includeHidden` on the list **and** the detail route; `tools/Invoke-HostedSmokeTest.ps1` and `tools/Invoke-ClientRenderCheck.ps1` pass it on every fixture read |
| Gates | Release **0 warnings / 0 errors**; unit **876 → 889**; integration **201 → 204**; seam **7**; no migration, no package |

### Limits

* **The two forms are two forms.** EF cannot execute an arbitrary method inside a query, so the rule exists as an
  expression and as a method; the unit fact that runs both over one table is what keeps them one rule. A future clause
  must be added to both, and that fact will fail if it is not.
* **The gate tools were not re-run.** The smoke test reads the hosted image — the previous build — and the render check
  needs the served bundle, so both are the next session's first move once the image is rebuilt. Until then the hosted
  claims are unverified against this rule, which is why `WI-0267` (purge `UNKNOWN`) and the image rebuild are next.
* **Rows recorded before this change are hidden**, including any that were never securities, so the store's list shrank by
  design. `WI-0267` removes the junk row; the rest are the fixture and the archived feed.
* **The harness keeps one visible opportunity (`PIQAMBIENT`)** for suites that read the list ambiently — a test fixture in
  the integration store, not product behaviour.

---

## WAVE-4.13 (partial) · Work Item `WI-0267` (validated 2026-12-13)

| Claim | Evidence |
| :--- | :--- |
| A payload that names no security is refused, with the reason | unit `APayloadThatNamesNoSecurityIsRefusedWithItsReason`: "carries no symbol", "nothing was written", `WI-0267` |
| A blank or padded symbol cannot slip through | unit `ABlankSymbolIsRefusedAsWellAsAMissingOne`, `ARecordedSymbolIsAcceptedAndTrimmed` |
| The `"unknown"` fallback is gone | `RequireSymbol` replaced `FirstNonEmpty(…, "unknown")` in `IngestAsync`; the constant no longer appears on the write path |
| The junk row is purged through the audited route | live, as administrator: `Purged`, `confirmation: UNKNOWN`, **60** documents deleted, **8** catalog artifacts purged, 0 memory records |
| The store holds only useful securities afterwards | live: **7 → 6** rows with `includeHidden=true`, and no `UNKNOWN` at all |
| Gates | Release **0 warnings / 0 errors**; unit **889 → 894**; integration **204 / 0**; seam **7**; no migration, no package |

### Limits

* **The smoke and render gates are still unrun against `WI-0265`'s rule**: the hosted image is the previous build, so the
  rebuilt image is the next move before `WAVE-4.13` can close.
* **The refusal is pinned at the decision, not end to end.** `RequireSymbol` is the exact call the ingestion makes, and
  the three facts cover it; an ingestion-level fact would need a payload the normalizer accepts with no symbol at all,
  which the seeded payloads cannot express.
* **`UNKNOWN`'s 60 search documents and 8 artifacts are gone with it** — the purge is the destructive act `DEC-153`
  authorizes, and it was performed on the disposable hosted store.

---

### Result of the gate run (2026-12-13, image `3.3.77`)

| Gate | Result |
| :--- | :--- |
| `tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.77` | id `sha256:ef6458b3…`, **158 482 735 B** |
| `tools/Invoke-HostedSmokeTest.ps1` | **14/14 claims**, including `?symbol=SMOKE-ZZ&includeHidden=true` → `items=1` |
| `tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 118 assertions, 8 routes failed** — every failure is an assertion that expects `SMOKE-ZZ` on a *page* (list, detail, dashboard, workbench, archive, restore). Exit **1** |

The render failures are the rule working: a hidden row cannot appear on a page, and `includeHidden` is an API flag. The
gate's subject must move to a visible ticker (`WI-0279`), and until it does, `WAVE-4.13` cannot close.

---

## WAVE-4.13 · Work Items `WI-0265`, `WI-0266`, `WI-0267`, `WI-0279` (validated 2026-12-13)

### The gates, on image `piq/webapi:3.3.77`

| Gate | Result |
| :--- | :--- |
| `tools/Invoke-HostedSmokeTest.ps1` | **14/14 claims**, including `?symbol=SMOKE-ZZ&includeHidden=true` → `items=1` |
| `tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 132 assertions**, exit 0 |
| `-Identity pm` | **19 / 126**, exit 0 |
| analyst (default) | **18 / 97**, exit 0 |

### What closed the render gate

The gate drives every data page from one opportunity. It used the platform fixture because `WAVE-3.11` needed seeded bars;
`WI-0265` hides that fixture, so eight routes failed on its absence. The subject is now the **first visible ticker**
(`?take=1`), `tools/Seed-RenderFixture.ps1` seeds that subject's bars, attribution and contracts (`-Symbol` defaults to
`AAPL`), and the workbench thesis is given its assumption when the subject's thesis carries none — every tracked ticker
owns an empty thesis from onboarding, so "no thesis" was never the case for a visible subject.

---

## WAVE-4.15 · Work Items `WI-0270`, `WI-0271` (validated 2026-12-13)

| Claim | Evidence |
| :--- | :--- |
| A group is created with a name, a description and an active state | live: `POST /api/ticker-groups` → **201**, `name="Banks 78092"`, `state=Active` |
| The name is unique case-insensitively | integration `AGroupIsCreatedNamedUniquelyAndFilledWithTrackedTickers`: a second create with the name upper-cased answers **409** and names it; live probe agrees |
| One ticker sits in many groups, a group holds many, and adding twice is one membership | integration: two add requests for the same ticker, `MemberOpportunityIds` has **one**; live probe: `AAPL` and `AMZN` in one group, `members: 2` |
| A member must be a security a reader could see | service refuses with **404** and the reason when `OpportunityVisibility` hides the row |
| Retiring needs a reason and makes the group read-only | integration: **400** without a reason, **200** with one; a rename afterwards answers **409** naming the state; live probe agrees |
| Restoring returns the state it held before | integration: retired from `Inactive`, restored → **`Inactive`**; live probe: retired from `Active`, restored → **`Active`** |
| Retired groups leave the list and come back with the flag | integration: `?includeRetired=true` contains it |
| An analyst reads and cannot write | integration: `GET` **200**, `POST` **403** |
| The schema lands | migration `20261213192256_WAVE415_TickerGroups` applied on the host instance and on the hosted store (**11** in both) |
| Gates | Release **0/0**; unit **894 / 0**; integration **204 → 207**; seam **7** |

### Limits

* **The editor is not built.** `WAVE-4.16` (`WI-0272`, `WI-0273`) is the icon, the modal and the reads that take a group;
  until it lands a group is reachable by API only, which is why the answer to "where do I find it" is still "nowhere in the
  UI".
* **The image was not rebuilt** for these routes; the hosted container still serves `3.3.79`, which predates them. The
  probe ran on a locally started API against the hosted store.
* **A group is not scoped yet**: the list, the schedule and the board do not accept a `groupId` (`WI-0272`), so the only
  thing a group does today is exist and be maintained.

---

## WAVE-4.16 (partial) · Work Item `WI-0273` (validated 2026-12-13)

| Claim | Evidence |
| :--- | :--- |
| The editor is an icon, not a panel | `Opportunities.razor`: a 16 px folder glyph in the archive toolbar (`data-action="ticker-groups"`, `aria-label`, `title`); the working area is still the tabulation |
| It opens a modal | `data-action="ticker-groups-dialog"`, the `piq-modal` classes, closed by backdrop and by **Close** |
| Groups are created and listed | create field + `Create` (Opportunity.Update only); the modal lists each group with its state and member count |
| Membership is edited from the modal | a checkbox per visible ticker adds or removes it; the platform refuses a row it would not show (WAVE-4.13) |
| The lifecycle is editable | Pause / Activate / Retire, with the reason the retire needs; a retired group's controls are disabled |
| An account without the capability reads and is told so | the modal names `Opportunity.Update` instead of offering a button the server would refuse |
| Gates on image `piq/webapi:3.3.80` | Release **0/0**; smoke **14 claims**; render admin **20 routes / 133 assertions**, exit 0 |

### Limits

* **`WI-0272` is not delivered**: the list, the schedule, the board and the cohorts do not yet take a `groupId`, so a
  group is maintained but does not yet scope a read. That is the remaining half of the wave.
* **The gate does not assert the groups icon yet** — the page passes, but nothing holds the icon in place; an assertion is
  owed with `WI-0272`.
* **The modal has the same keyboard gap as Settings**: no Escape, no focus trap.
* **Unit and integration counts are unchanged** (894 / 207): this item is client and contract only, and the API it calls
  was proved in `WAVE-4.15`.

---

## WAVE-4.16 (completed) · Work Item `WI-0272` (validated 2026-12-13)

| Claim | Evidence |
| :--- | :--- |
| The list read takes a group | `OpportunityQueryFilter.GroupId` → the repository restricts the page **and its count** in the same predicate; `GET /api/opportunities?groupId=` |
| The scoped read is right | live on the hosted store: **5** tickers unfiltered, group *"Banks 78092"* holds **2**, the scoped read answers `totalCount=2 symbols=AAPL,AMZN`, and an unknown group answers **0** |
| A reader chooses the group where they work | a `<select data-action="group-filter">` in the toolbar — *All tracked tickers* then one option per group with its member count — reloads the page through the same read |
| The editor keeps working | `WI-0273`'s folder icon and modal are unchanged; the two controls sit together in the toolbar |
| The gate holds both | two new assertions: `[data-action=ticker-groups]` ≥ 1 and `[data-action=group-filter]` ≥ 1; render **admin 20 routes / 135 assertions**, exit 0, on image `piq/webapi:3.3.81` |
| Gates | Release **0/0**; unit **894 / 0**; integration **207 / 0**; smoke **14 claims**; seam **7** |

### Limits

* **The schedule, the board and the cohorts do not take a group yet.** The list does; the schedule still plans across the
  whole store, and the valuation board is not built (`WI-0262`). Registered as `WI-0283` with criteria rather than left as
  prose.
* **The selector is a toolbar control, not a saved preference**: it resets on reload, which is deliberate — a view is not a
  fact.
* **The keyboard gaps remain** (no Escape, no focus trap) in both modals.

---

## `WI-0283` — The schedule takes a group (validated 2026-12-13)

| Claim | Evidence |
| :--- | :--- |
| The reader every consumer shares filters by group | `ITrackedTickerReader.ReadTickersAsync(ct, groupId)` restricts its query to the members of the group, so no caller can forget |
| The schedule read and run take it | `IOpportunityFillScheduleService.PlanAsync`/`RunAsync` and `GET`/`POST /api/opportunities/fill/schedule` accept `groupId`; the run plans through the same path |
| It is scoped in practice | live on image `3.3.82`: the whole store plans **6** entries, group *"Banks 78092"* plans **2** (`AAPL,AMZN`) |
| A reader sees the scope | the page passes the selected group to both the schedule read and the run |
| Gates | Release **0/0**; unit **894 / 0**; integration **207 / 0**; render **admin 20 routes / 135 assertions**; smoke **14 claims**; seam **7**; image **`piq/webapi:3.3.82`** |

### Limits

* **The board and the cohort reads do not exist to take a group yet.** The valuation board is `WI-0262` (not built) and the
  cohort read takes explicit peers by design; both inherit the reader when they land.
* **An empty group plans nothing** — the schedule answers with no entries rather than refusing, which is the truthful
  answer for a group no ticker joined.
* **The schedule modal's own copy does not yet name the scope**; it shows the counts the scoped read returned.

---

## WAVE-4.17 · Work Items `WI-0274`, `WI-0275` (validated 2026-12-13)

| Claim | Evidence |
| :--- | :--- |
| A panel carries a stable key, unique and non-empty | `PiqPanelCatalog.Registered` (six panels, keyed `area.name`); unit `EveryPanelCarriesAUniqueNonEmptyKey` asserts uniqueness, non-emptiness, the `.` and the area prefix |
| An unregistered key composes nothing | unit `AnUnregisteredKeyResolvesToNothing`: `Find` answers `null` for an unknown key, `null` and whitespace — there is no descriptor to compose a panel with |
| The gate fails closed | unit theory `TheGateFailsClosed`: visible → everyone; draft → administrator only; unrecognised state → treated as draft; **retired → nobody, not even the administrator**; unknown key → nothing |
| The state is recorded, not decided by markup | `PanelRegistrations` (key is the primary key) with state, `PreviousState`, principal, instant and reason; migration `20261213195106_WAVE417_PanelRegistry` applied on the host instance **and** the hosted store |
| Promotion and demotion are audited acts | live: `POST /api/panels/opportunities.groups/state` → `Visible`, recorded by **`Development Administrator`** at 14:56:12 with its reason; a promotion without a reason answers **400** |
| Only the administrator may promote | live: the portfolio manager's attempt answers **403**; its read of the registry answers **200** |
| A retired panel reads as such and is offered nowhere | live: `Retired` recorded; the gate answers `false` for it regardless of reader |
| Gates | Release **0/0**; unit **894 → 904**; integration **207 / 0**; seam **7**; migration **13** |

### Limits

* **The gate is not yet wired into the pages.** The catalog, the rule and the audited promotion exist and are tested, but
  no page composes through `PiqPanelCatalog.IsRenderable` yet — so today a draft panel is still rendered. That is the one
  remaining half, registered as `WI-0284` rather than claimed.
* **The registry is read-only from the UI**: promotion is an API act (`Administration.Manage`) with no panel-management
  screen; `D15` makes the administrator and developer the same principal.
* **A panel with no row is a draft by convention**, which is what lets a build ship a panel before anyone promotes it.

---

## `WI-0284` — The pages compose through the gate (validated 2026-12-13)

| Claim | Evidence |
| :--- | :--- |
| The page reads the registry | `PiqApiClient.GetPanelsAsync` → `GET /api/panels`, called with the page's own load so the states are known before a panel is composed |
| A panel is composed only when the gate says so | `Opportunities.razor` asks `CanShowPanel(key)` — the catalog decides whether the build contains it, the registry whether it is promoted, and the gate fails closed — around the fill-schedule control and modal and the groups modal |
| The administrator is the only reader of a draft | the capability check is `Administration.Manage`, the same principal `D15` makes administrator and developer |
| A promoted panel appears without a deployment | both panels were **promoted on the running image** (`POST /api/panels/{key}/state` → `Visible`, recorded by *Development Administrator*), and the very next runs rendered them: **admin 20 routes / 135 assertions**, `pm` **19 / 129**, `analyst` **18 / 100**, all exit 0 |
| Gates | Release **0/0**; unit **904 / 0**; integration **207 / 0**; smoke **14 claims**; seam **7**; image **`piq/webapi:3.3.83`** |

### Limits

* **The negative case is not yet proved by the gate.** The positive path is: promote on the live image, render, pass. The
  proof that a **retired** panel leaves the DOM and its read is not called needs one run with a panel retired and one with
  it restored; that is the step owed, named here rather than implied.
* **The groups icon is gated only by its modal, not by the toolbar button** — the button renders for every reader and the
  modal then refuses; the schedule icon is gated at the button. Making the two consistent is a one-line change, and it was
  not taken because the page's markup balance broke on the first attempt and the working state was kept.
* **`opportunities.list` is deliberately not gated**: if the list itself were a draft, the page would have nothing to show.

---

## `WI-0284` (completed) · The retired panel leaves the DOM (validated 2026-12-13)

The negative case is **proved by falsification**, not by assertion:

| Step | Evidence |
| :--- | :--- |
| Retire the panel on the running image | `POST /api/panels/opportunities.fill-schedule/state` → `Retired`, reason *"negative gate proof: a retired panel must leave the DOM"*, image `3.3.84` |
| The gate must **fail** | `Invoke-ClientRenderCheck.ps1 -Identity pm` exited **1**: `the opportunities page offers the fill schedule as one control … | actual=0 element(s)` — the panel left the DOM for a reader who is not the administrator |
| Restore it | `→ Visible`, reason *"restored after the negative gate proof"*, image `3.3.85` |
| The gate must pass again | `pm` **19 routes / 129 assertions**, `admin` **20 / 135**, `analyst` **18 / 100**, smoke **14/14**, all exit 0 |

That sequence also caught a real defect the earlier runs had hidden: the schedule icon was **never gated** (a silently
missed replacement), so the admin and pm runs passed with a retired panel still on the page. The pm run is what exposed it —
an administrator cannot distinguish "the gate works" from "the states never loaded", because a draft is visible to them.

### Also fixed

* **The groups toolbar button is gated like the schedule's**, so both icons disappear together when their panel is not
  composable — the inconsistency named in the previous record is closed.
* Both panels are `Visible` on the hosted store, promoted and restored through the registry with a recorded author and
  reason (`Development Administrator`).

---

## WAVE-4.3 · Work Items `WI-0243`, `WI-0244`, `WI-0261` (validated 2026-12-13)

*Session*: `Stage-4-Wave-4.3` — opened on its own kickoff (`docs/handoff/Wave-4-3-Kickoff.md`), the wave that gates the
whole valuation chain. *Tier*: `Significant` (a new recorded aggregate and a migration). *Decision*: `DEC-179`.

| Claim | Evidence |
| :--- | :--- |
| The migration count the kickoff carried was **one ahead** | before this wave `dotnet ef migrations list --no-build` printed **12** migrations with no pending marker and `__EFMigrationsHistory` held **12** rows; `sys.tables` was **50**. Recorded rather than inherited: the new migration is the **13th**, not the 14th |
| One aggregate, three tables | migration `20261213202757_WAVE43_ValuationAssumptions`: `ValuationAssumptionSets`, `ValuationScenarios` (unique per set and kind), `ValuationPeerReferences` (unique per set, symbol and metric) |
| One current set is the database's rule | **filtered unique index** `IX_ValuationAssumptionSets_Opportunity_Current` on `OpportunityId` where `[SupersededAt] IS NULL`, plus unique `IX_ValuationAssumptionSets_Opportunity_Version` on `(OpportunityId, Version)` — a second current row or a reused ordinal is refused by SQL Server, not only by the service |
| The schema lands on both stores | `dotnet ef database update` → `Applying migration '20261213202757_WAVE43_ValuationAssumptions'` on the host instance (**13** migrations, **53** tables) and on the hosted store (`Server=localhost,1435`, **13 / 53**, latest id `20261213202757_WAVE43_ValuationAssumptions`) |
| A create writes version 1, a replacement version 2 | live on the hosted store (`AAPL`): `POST` → **201** `version=1` author *Development Portfolio Manager*, fingerprint `68a54ee1…`, 3 scenarios, 3 peers; a second `POST` with a changed margin → **201** `version=2`, `margin=0.25`, `intangibles=125000000`, fingerprint `febfee57…` |
| The earlier version stays readable, and the version is part of the answer | live: `GET …/assumptions` → `version=2`, **2** versions, `SupersededBy=Development Portfolio Manager`; `GET …/assumptions?version=1` → `version=1`, `margin=0.2`, its original reason. The second probe run wrote v3/v4 and v3 carries **v1's fingerprint**, because the fingerprint names the content and not the version |
| Every blank parameter is refused naming it | live: a body without `preferredEquity` → **400**, `errors.preferredEquity[0]` = *"A set must state its preferred equity, even if the answer is zero: an absent term and a stated zero are different claims."* Unit: 14 blank-parameter cases, one per parameter path |
| Probabilities are refused naming the sum | live: **400**, `errors.probabilities[0]` = *"The three probabilities sum to 1.100000, not 1 (the tolerance is 0.000100)."* |
| A discount rate at or below terminal growth is refused naming both rates | live: **400**, `errors['scenarios[Base].discountRate'][0]` = *"…Base discounts at 0.100000 against a terminal growth of 0.100000, and a terminal value divides by the difference."* |
| A non-positive horizon and a probability outside (0, 1] have their own reasons | unit theory: horizons **0**, **−3**, **16** answer `horizonYears` with its own sentence; probabilities **0**, **−0.5**, **1.25** answer `scenarios[Bear].probability` with *"above 0 and at most 1"* |
| The weights are the analyst's and must sum to 1 | unit: 0.4/0.5/0.3 → `methodWeights` naming **1.200000**; the workbook's PSA weighting **0.7/0/0.3** is accepted (a zero weight is a stated number) |
| The read is `Opportunity.Read`, the write `Thesis.Modify` | live: analyst `GET` **200**, analyst `POST` **403**; integration: anonymous `GET` and `POST` **401**; unknown opportunity **404** on both |
| No route calls a provider | the routes read and write the system of record only; the live probe ran with the SEC and Yahoo facts untouched, and the cohort read answered from the authored references |
| The authored peers are the cohort, and the read says so | live (`AAPL` v4): `basis` names *"assumption set version 4 (Development Portfolio Manager, 2026-12-13)"* and *"The tracked cohort was not used"*; 3 authored peers; **P/E median 22.5** over n = 3 (18.00 – 31.25); the WING caveat verbatim; the tracked `pe` answered *not assessable* with *"The tracked cohort was not read…"* |
| A peer reference must be traceable | unit: no source, no as-of, a non-positive multiple and an unknown metric are each refused at `peers[0].<field>`; a duplicate is refused naming the peer; the symbol is recorded upper-cased and the metric normalised |
| The client binds the set and its scenarios | `ValuationAssumptionContracts.cs`; **3 unit facts** bind a two-version payload, its three scenarios and its peer caveat, and bind the **named absence** rather than an empty set |
| Gates | Release **0 warnings / 0 errors**; unit **904 → 952** (45 rules + 3 contract facts); integration **207 → 213**; render **admin 20 routes / 135 assertions**, exit 0; smoke **14 claims**, exit 0; seam **7**; image **`piq/webapi:3.3.86`** (id `sha256:4e55272e…`, **158 640 228 B**), which the hosted group runs (`compose.hosted.yaml` pinned from 3.3.85 to 3.3.86) |

### Limits

* **No screen binds the set yet.** The routes, the refusals and the client contract exist; the valuation panel is
  `WAVE-4.7` (`WI-0251`), and the client has no assumption read method because nothing on a page calls it (`DEC-108`'s
  precedent).
* **A version's numbers are read one at a time.** `?version=N` serves any recorded version; there is no route that lists
  every version's numbers in one answer, because nothing has needed one yet — the assessment records the version it used.
* **The composite does not read the set yet.** `WAVE-4.4` computes the four methods and `WAVE-4.5` composes them; this wave
  records the inputs and proves their refusals, and claims nothing about a value.
* **The hosted store now carries real authored sets** (`AAPL` versions 1–4 from the probe) beside the `SMOKE-ZZ` fixture.
  `docker compose -f compose.hosted.yaml down -v` destroys them; they are evidence, not data.
* **The depositary ratio remains configuration** (`WI-0278`): an authored ratio is not part of this set, and a set cannot
  state one.

---

## WAVE-4.16-Refinement · Work Item `WI-0285` (validated 2026-12-13)

*Session*: `Stage-4-Wave-4.16-Refinement` — a refinement of a closed wave rather than a re-opening (`AGENTS.md` §7), opened
on the lead's report: *"in the 'Ticker groups' I see the list of candidate to add or remove for a group by clicking on a
checkbox, the issue here is that when I have one hundred or more tickers this static list is unusable, it must be a combo-box
or search area where I can browse through the tickers with their expanded name."* *Tier*: `Standard` (an optional read
filter and a hand-written control). *Decision*: `DEC-180`. **No migration, no package, no new capability.**

| Claim | Evidence |
| :--- | :--- |
| The defect was a read, not a layout | the editor rendered `visibleItems` — the list page's loaded rows (first fifty, filtered by the toolbar's group) — one checkbox each, so a ticker past page one could not be added and a hundred rows were unusable |
| The term matches the symbol **or** the company name, case-insensitively | `OpportunityQueryFilter.Search` → `OpportunityRepository.Apply`: `Symbol.Contains(term) || Identity.CompanyName.Contains(term)`; integration `ATermMatchesTheSymbolOrTheCompanyNameCaseInsensitively` searches `widgets` (lower case) and finds the row named *Contoso Widgets Group*, asserting every returned row carries the term |
| A term that matches nothing is an empty page, not the store | integration `ATermThatMatchesNothingAnswersAnEmptyPageRatherThanTheWholeStore`: `items` empty, `totalCount` **0** |
| It composes with a group, and a page agrees with its total | integration `TheTermComposesWithAGroup`: two members, one term, one row, `Items.Count == TotalCount` |
| A hidden row stays hidden | integration `TheTermNeverSurfacesARowTheVisibilityRuleHides`: a row whose exchange was cleared is **not** served for `search=hidden contoso` (total **0**) and **is** served with `includeHidden=true` — the search is applied after the one visibility predicate, so it cannot bypass it |
| The picker is bounded and says so | the result list takes **20**; the count line reads *"20 of N matching — refine the search to see the rest"* when the store holds more, and *"N tracked tickers"* when it does not |
| A group's read carries its members' names | `TickerGroupView.Members` (identifier, symbol, company name) resolved in one query; integration `AGroupReadCarriesEachMembersSymbolAndName` asserts `AAPL`-style symbol **and** *Contoso Widgets Group*; `MemberOpportunityIds`/`MemberCount` are projections, so the earlier readers are unchanged |
| Typing is debounced and a stale answer is discarded | 250 ms with the previous read cancelled (`memberSearchCancellation`), so a keystroke burst is one read and an older answer cannot overwrite a newer one |
| The client sends one encoded query value | unit `ThePickerSearchTravelsInTheQueryAndIsEncoded`: `GetOpportunitiesAsync(0, 20, search: "  Contoso Widgets  ")` asks for `/api/opportunities?skip=0&take=20&search=Contoso%20Widgets` |
| The picker round trip works in a browser | render `opportunities-groups` (**admin**): the editor opens, a throwaway group is created and selected, the fixture's symbol is typed, the match is **ticked** (the member appears in *In this group* **with its name**), then **removed** and the group reads empty — each step writes a `data-verdict` the assertion compares, so a silent no-op fails |
| A reader without the capability gets no picker | render `opportunities-groups-read-only` (**analyst**): the editor opens, the search field is **absent** and the modal names `Opportunity.Update` (`WI-0200`'s precedent) |
| Gates | Release **0/0**; unit **952 → 959**; integration **213 → 218**; render **admin 21 routes / 140 assertions**, **analyst 19 / 103**; smoke **14 claims**; seam **7**; image **`piq/webapi:3.3.87`** (id `sha256:41106128…`, **158 663 786 B**), run by the hosted group (`compose.hosted.yaml` 3.3.86 → 3.3.87); migration **13** unchanged on both stores |

### Defects found while proving it

* **A `@bind` field is not driven by an `input` event.** The render script's first run set the *New group name* field and
  dispatched `input`, which Blazor's plain `@bind` does not listen to — the Create button stayed disabled and the verdict was
  `no-group`. The script now dispatches `change` and waits for the button to enable; the **picker** itself is `@bind:event="oninput"`,
  which is why typing worked and creation did not. A page control that must react per keystroke has to say so.
* **`[InlineData(null)]` breaks the in-process runner.** xunit binds a lone `null` to the `params object[]` itself, so the row
  arrives as a null array; the runner then throws a `NullReferenceException` while *reporting* the failure instead of naming
  it (`tools/piq-test-runner/Program.cs:108`). Written as a separate fact instead. The runner's own reporting is now a known
  trap (it is a tool, not a suite; `DEC-050`).

### Limits

* **The hosted store accumulates throwaway groups.** Each admin render run creates one empty group named `Render <timestamp>`
  (two so far) so the round trip is deterministic and cannot disturb an analyst's group. They are harmless and empty;
  `docker compose -f compose.hosted.yaml down -v` destroys them, and a group with no members scopes nothing.
* **The picker renders twenty matches, not a virtualised list.** At a thousand tickers the reader refines the term; there is
  no paging control inside the picker, because the search is the paging.
* **The member list renders every member of the selected group** (it scrolls past 12rem). A group with hundreds of members
  would still be one long list — bounded by what an analyst put in it, not by what the store holds.

---

## WAVE-4.4 · Work Item `WI-0245` — the discounted cash flow and its measured grid (validated 2026-12-13)

*Session*: `Stage-4-Wave-4.4` — opened on the lead's *"OK, work on wi-0245"*, the entry item of the wave that turns the
authored parameters into arithmetic. *Tier*: `Standard` (pure calculators, no table, no route, no package). *Decision*:
`DEC-181`. **No migration** (13 on both stores, unchanged).

| Claim | Evidence |
| :--- | :--- |
| One input record, four methods | `ValuationMethodInputs` (aggregates + the three authored scenarios + the set-level parameters + the set's version and fingerprint); `DiscountedCashFlowCalculator` is a pure function of it — no service, no clock, no configuration, so the same numbers come out of a unit fact and out of the real store |
| The arithmetic is the document's | `FCF₀ × (1 + g)^t` discounted at the scenario's rate, plus a Gordon terminal value `FCF_n × (1 + g_term) / (r − g_term)` discounted to today, divided by the share count; the discount factors are a **repeated decimal multiplication**, not a floating-point exponent |
| A hand-computed example | unit `TheDiscountedCashFlowMatchesAHandComputedExample`: free cash flow **200**, growth **8%**, discount **10%**, three years, terminal **2.5%**, ten shares → final flow **251.9424**, present value of the forecast **578.4451**, terminal value **3443.2128** worth **2586.9367** today, enterprise value **3165.3818**, per share **316.5382** |
| The grid is nine cells and the base is the reported value | unit `TheGridHoldsNineCellsAndTheBaseCellIsTheReportedValue`: nine cells in discount-major order, one base cell at (0, 0) whose value **equals** the scenario's, a higher discount rate worth less and a higher terminal growth worth more |
| The document's claim is measured, not repeated | unit `TheDocumentsSpreadClaimIsMeasuredAndTheFourSingleMovesAreReported`: **+15.5278%** at r − 100 bp, **−11.8716%** at r + 100 bp, **+6.2647%** at g + 50 bp, **−5.4816%** at g − 50 bp; the note says *"PIQ 09 §3.1 claims such a move changes the value by 20% to 30%; that is a claim about one input set, and this is what this record measured."* |
| `r ≤ g_term` is an absence, not a large number | unit: the scenario is absent naming **0.025000** against **0.025000**; a grid cell whose rate reaches the terminal growth is absent with its own reason, and a scenario at 3% against 2.5% has **5 of 9** cells assessable (the whole −100 bp column plus the cell at equality) |
| Every other absence names its fact | unit: a non-positive base names the free cash flow; no share count names the share count; a horizon of 0, −2 or 16 names the 1–15 band |
| Rounded once, at the boundary | unit `TheValueIsRoundedOnceAtTheBoundaryAndNeverBefore`: a seven-year projection at 11.3% growth and 8.7% discount is served with at most four decimals and equals its own four-decimal round; every served component likewise |
| The record's facts and the set's version travel | unit `EveryScenarioIsComputedAndTheVersionTravelsWithTheAnswer` (three scenarios, version 3 and its fingerprint in the basis) and integration: `version 1`, then `version 2` after a restatement |
| It computes on the real store | integration `TheDcfComputesOnTheRecordedTickerAndTheAuthoredSet`: four seeded quarters (free cash flow **200**, derived shares **10**) and an authored set at growth 8%, discount 10%, three years, terminal 2.5% produce **exactly** the hand-computed numbers, live, through `IValuationMethodInputService` |
| A second version is the one the methods read | integration `ASecondVersionIsTheOneTheMethodsRead`: a higher base discount rate is read as `version 2` and values the same flows lower |
| No set is a named absence | integration `NoAuthoredSetIsANamedAbsenceRatherThanAFigure` (names `Thesis.Modify`), and an unknown identifier is not a read at all |
| The document's simplification is named | `SimplificationNote` travels in every answer: *"divides the firm's discounted free cash flow by the share count directly … with no net-debt bridge"* — the platform implements the formula as written and says so |
| Gates | Release **0/0**; unit **959 → 973**; integration **218 → 222**; render **admin 21 routes / 140 assertions** (unchanged: no page changed); smoke **14 claims**; seam **7**; image **`piq/webapi:3.3.88`** (id `sha256:a7fd0fa8…`, **158 695 090 B**), run by the hosted group; migration **13** unchanged |

### A finding, recorded rather than tuned

The document's "20% to 30%" is a claim that a ±1% move in the discount rate or a ±0.5% move in terminal growth changes the
value by that much. On this input set the measured moves are **+15.5% / −11.9%** on the discount rate and **+6.3% / −5.5%** on
terminal growth — smaller. The platform reports what it measured and does not tune an input to reach the document's range; a
different input set (a longer horizon, a lower discount rate) would produce a different spread, and the grid is the evidence
either way.

### Limits

* **No route.** The four methods are served together by the assessment route (`WAVE-4.5`); this wave ships calculators and
  their facts, so the only way to exercise them today is a suite or the assembler through the container.
* **The per-share value has no net-debt bridge** (`SimplificationNote`): a DCF values the firm, and the document divides that
  by the share count. Adding the bridge is a different method and would need its own decision.
* **Sensitivity is computed per scenario**, so the assessment will have three grids. The base case's is the one a surface
  shows; the other two are free because the same function produced them.
* **`WAVE-4.4` is not closed.** `WI-0246` (the multiples over the authored cohort) and `WI-0247` (the dividend discount and
  the asset floor) continue in `Session: Stage-4-Wave-4.4-Refinement`, the split the kickoff declared at the start.

---

## WAVE-4.18 · Work Item `WI-0286` — the group editor rebuilt (validated 2026-12-13)

*Session*: `Stage-4-Wave-4.18` — opened on the lead's report that the editor was *"horrible … very difficult to understand;
styling is a disaster … the static list is still there"*, with the direction that **every** decision for the ticker groups be
based on ease of use and proper styling consistent with the current framework. *Tier*: `Standard` (client + one route). *Decision*:
`DEC-182`. **No migration, no package, no new capability.**

| Claim | Evidence |
| :--- | :--- |
| Two tabs, one working group | `role="tablist"` with two `role="tab"` controls, `aria-selected`, `aria-controls`, roving `tabindex` and Arrow/Home/End handling (`OnTabKey`); render asserts exactly **2** tabs, exactly **one** selected, and that the panel rendered is the Members one |
| Tab 1 is *which group* | a name filter, the create field, a *Show retired* toggle, a `role="listbox"` of groups (name, state, member count) and the lifecycle row (Pause / Activate / Retire + reason); the two `Render <timestamp>` junk groups are **retired** with a written reason and hidden behind the toggle |
| Tab 2 is *which tickers* | a two-pane split: the picker on the left (search over the store, **20** bounded matches with the matched count, a checkbox per ticker showing symbol **and** company name) and the group on the right (symbol, name, Remove), both panes scrolling; render asserts **2** panes |
| Membership is staged, then saved once | tick/untick change a local set; `PendingText` names `N to add · M to remove`; **one Save** is the only write and is disabled when nothing is pending; render asserts one Save control and that it is disabled after the round trip, with the footer reading *Membership matches the record.* |
| One call writes the whole membership | `PUT /api/ticker-groups/{id}/members` → `ITickerGroupService.SetMembersAsync` reconciles the list in one `SaveChangesAsync`; integration `OneCallSetsTheMembershipInBothDirections` opens with two tickers, swaps to another pair in **one** call (adds one, removes one), repeats it as a no-op, and empties the group with an empty list |
| Nobody loses work silently | selecting another group, or creating one, while the selection is dirty is refused with a note; Discard restores the record; switching tabs keeps the selection |
| A row nobody may see cannot join | integration `AMembershipThatNamesARowNobodyMaySeeIsRefused`: **404** naming the symbol (the visibility rule, `WAVE-4.13`) |
| A retired group is read-only; an unknown one is absent | integration `ARetiredGroupsMembershipIsReadOnlyAndAnUnknownGroupIsNotFound`: **409** and **404** |
| A reader without the capability gets no picker | render `opportunities-groups-read-only` (**analyst**): no `group-member-search`, no Save, and the panel names `Opportunity.Update` |
| The gate leaves no junk | the route reuses one group named `Render fixture` (creating it only if absent), clears it on entry and leaves it **empty**; the earlier per-run groups are retired; the store now holds `Banks 78092` (2 members) plus one retired fixture line per old run |
| The styling is the framework's | `.piq-groups-*` in `app.css` from the 28 tokens: tab bar with an accent underline, hover/selected list rows, accent-soft staged rows, dashed lifecycle divider, footer with the status left and actions right, a count badge, and one column under 44rem |
| Gates | Release **0/0**; unit **973 / 0**; integration **222 → 225**; render **admin 21 routes / 146 assertions**, **analyst 19 / 104**; smoke **14 claims**; seam **7**; image **`piq/webapi:3.3.89`** (id `sha256:8f91be43…`, **158 711 609 B**); migration **13** unchanged |

### Limits

* **The list is not paged, it is filtered.** A store of thousands would still render one row per match up to the filter; the
  group list renders every group (bounded in practice by how many an analyst makes) inside a scrolling pane.
* **A retired group cannot be deleted.** There is no delete route and none is offered; retiring is the reversible act, which
  is why the gate must reuse its group rather than create one per run.
* **`Banks 78092` remains** from the earlier group probes. It holds two tickers and demonstrates the filter; it is not junk
  in the same sense as the timestamps were, and it is retired-able in one click.
* **The Save is one call, but the reload is two** (the group read and, on entry, the picker's first read); the diagnostics
  panel groups them under one action label.

---

## WAVE-4.18-Refinement · Work Item `WI-0287` — one control style (validated 2026-12-13)

*Session*: `Stage-4-Wave-4.18-Refinement` — opened on the lead's report that *"the input boxes are just plain rectangles and not
styled, those should be consistent with the styling of other rendered UI controls"*, the day after `WAVE-4.18` rebuilt the
editor. *Tier*: `Trivial` (one stylesheet rule and one render assertion).

| Claim | Evidence |
| :--- | :--- |
| The fields had no style of their own | `.piq-input` — the class every text field, search box and filter on the page uses — had **no rule at all**, so the group editor's filter, create field and search box rendered as browser-default rectangles beside fully styled buttons |
| One rule now serves every field | `.piq-input, .piq-field input, .piq-field select, .piq-field-input` share one rule: `--piq-surface-2`, `1px solid var(--piq-border)`, `8px` radius, `min-height: 1.9rem`, `0.35rem 0.6rem` padding, `0.85rem` font, `box-sizing: border-box`, a 120 ms transition |
| It behaves like a control, not a box | `:hover` → `--piq-accent-strong`; `:focus` → accent border plus `0 0 0 3px var(--piq-accent-tint)` with no browser outline; `::placeholder` in `--piq-muted`; `:disabled` on `--piq-row-alt`; the browser's native search decoration suppressed; a checkbox takes `accent-color` everywhere |
| It is the same height as the button beside it | render assertion `styled\|same-height\|8px`: solid border, `8px` radius, real padding, a minimum height, and a height within **4 px** of the Save button in the same footer |
| The old rules are gone, not layered | the two `.piq-field` blocks (one on `--piq-surface`, one on `--piq-surface-2`, two places in the file) are **deleted** and folded into the one rule — a second definition is how the drift started |
| The form pages did not change appearance | their values are the ones the folded rule carries; the render gate's form and settings routes still pass |
| Gates | Release **0/0**; unit **973 / 0**; integration **225 / 0**; render **admin 21 routes / 147 assertions**, **analyst 19 / 104**; smoke **14 claims**; seam **7**; image **`piq/webapi:3.3.90`**; migration **13** unchanged |

### Limits

* **The control rule is one file's worth of consistency, not a design system.** Every future control must use `.piq-input`
  (or one of the folded selectors); the render assertion pins the group picker's field, not every field in the application.
* **Native `select` arrows differ per platform.** The rule suppresses the native appearance on text and search inputs; a
  `select` keeps its platform arrow because replacing it would need a drawn icon and that is a component decision.

---

## WAVE-4.19 · Work Item `WI-0288` — the UI styling standard, written once (validated 2026-12-13)

*Session*: `Stage-4-Wave-4.19` — opened on the lead's direction: *"keep a note on the used styling here so it should be applied
consistently in other forms, panels and windows."* **`Trivial`**: documentation only. **No source change**, so no image and no
re-run: the gates recorded for `piq/webapi:3.3.90` still hold.

| Claim | Evidence |
| :--- | :--- |
| The standard exists in one place | `docs/architecture/PIQ-08-UI-Styling-Standard.md` — 13 sections, from the four rules to the new-surface checklist |
| It carries the actual tokens | a 32-token table (light and dark share the names) with each token's use, extracted from `app.css` rather than paraphrased |
| It carries the actual control rule | the `.piq-input` / `.piq-field` rule verbatim, with its hover, focus, placeholder, disabled, search-chrome and checkbox states, and the height discipline against `.piq-button` |
| It carries the shells | the window (`.piq-modal` / `.piq-modal-wide`, header, footer, Escape/backdrop/Close, no nested dialog) and the tab pattern (`role`/`aria`/roving `tabindex`/arrow keys) |
| It carries the growth patterns | picker (debounced, bounded to twenty, names, `data-symbol`), selection pane (`data-member`, Remove, scroll, badge), record list (`listbox`/`option`), staging (delta, one Save, refused switch) |
| It carries the states and the accessibility checklist | empty, loading, refused, read-only (control absent, not disabled), focus visible; labels, dialog/tab ARIA, text-not-colour, keyboard reachability |
| It carries the proof rules | computed-style and height-parity assertions, the boolean-attribute pitfall, `atLeast`+`atMost`, one fixture per gate |
| It carries the anti-patterns, each with its cost | no rule at all, a second rule for one control, inline styles, invented colour, a whole store in a panel, CSS hiding a panel, `title` as the only label, a nested dialog |
| It is discoverable | `AGENTS.md` §10 carries a one-sentence pointer (authority level 1's own document), and `current-handoff.md` and the next kickoff name it |
| Gates | Release **0/0**; unit **973 / 0**; integration **225 / 0**; render **admin 21 / 147**, `analyst` 19 / 104; smoke **14 claims**; seam **7**; image `piq/webapi:3.3.90` unchanged; migration **13** unchanged |

### Limits

* **A document cannot enforce itself.** The render gate proves the group editor's controls; a new screen is held to the standard
  by review, and the checklist in §12 is the review.
* **`MudBlazor`/`Tailwind` are named in `AGENTS.md` §8 but not used.** The delivered client is the hand-written arm (`DEC-132`);
  the standard documents what exists, and adopting a component system remains its own Level-1 decision.
* **`.piq-groups-*` is named after its first user.** It is the editor's workspace pattern in practice; a second user should
  either reuse it or be renamed by the same decision.

---

## WAVE-4.4-Refinement · Work Items `WI-0246`, `WI-0247` (validated 2026-12-14)

*Session*: `Stage-4-Wave-4.4..4.4-Refinement` — the second half of `WAVE-4.4`, whose split was declared before it opened. *Tier*:
`Standard` (two calculators and one cohort extension; **no table, no migration, no route, no package**). *Decision*: `DEC-183`.

| Claim | Evidence |
| :--- | :--- |
| Three measures, one cohort, no pooling | `PeerMultiplesCalculator` (`src/PIQ.Domain/Analytics/`): P/E, P/S and EV/EBITDA per scenario; the unit fact pins the hand-computed example — net income 400 × the 20 median = **8 000** (**800**/share), revenue 800 × 5 = **4 000** (**400**/share), EBITDA 560 × 12 = **6 720** of enterprise value (**612**/share after the bridge) — and that P/S does not converge on P/E |
| The applied multiple is the cohort's; the analyst's travels beside it | the P/E row serves the median **20**, the authored **22.5** and the **12.5%** deviation, and the value is computed from 20; a measure with no median is an **absence** naming the measure *and* the analyst's 22.5, because "a multiple nobody else's record supports is not a peer multiple" |
| A median below three peers is not applied | the two-peer `PeerMultipleMedian` (`IsAssessable: false`) produces an absence carrying the median's own reason |
| The enterprise value crosses to equity by a **named** bridge | `total debt − cash` is served as `Bridge` (900 − 300 = 600) and the per-share figure divides the **equity** value by the shares (6 120 ÷ 10 = 612); a period lacking either term answers an absence naming it, while the enterprise value itself is still served |
| The cohort grew an EV/EBITDA of its own kind | the cohort read derives it per tracked peer — `(close × shares) + (debt − cash)` over `operating income + D&A` — and returns its median (`ValuationCohortModel.Ebitda`); `EV/EBITDA` is admitted as an authored peer metric, and `PeerMultipleSetBuilder` hands the calculator the **medians**, not the peers |
| Every multiple says its window | every label contains *trailing twelve months*; the method note states the backward-looking construction and the equity/enterprise asymmetry ("never averaged together") |
| It computes on the real store | integration `TheThreeMeasuresComputeOnTheRecordedCohort`: three seeded peers give medians P/E **4.75**, P/S **2.375**, EV/EBITDA **4.4643**; the subject's values are **2 375**, **2 850** and **3 125.01** of enterprise value, and **237.5 / 285 / 252.501** per share after the recorded 600 of net debt. Without a cohort the measure is an absence (`WithoutACohortTheMultipleIsAnAbsenceAndNotAFigure`) |
| The dividend value is Gordon growth over the recorded dividend | `DividendDiscountCalculator`: a trailing 2.00 grown at 3% and discounted at 10% is **29.4286**; a **non-payer is an absence** ("a non-payer is not a zero"), and `r ≤ g_div` is an absence naming both rates |
| The floor is the balance sheet less the authored deductions | `AssetFloorCalculator`: (5 000 − 3 000 − 100 − 400) ÷ 10 = **150**, labelled **Liquidation floor**; every missing term is named (assets, liabilities, a share count); a stated zero deduction is an authored zero, not an absence |
| Both compute on the real store | integration `TheDividendValueAndTheFloorComputeOnTheRecordedTicker`: the same numbers live, with the authored 100/400 taken from the set; `ANonPayerIsAnAbsenceOnTheRealRecord` shows the dividend method absent while the floor still computes |
| Gates | Release **0/0**; unit **973 → 990** (11 + 6 new facts); integration **225 → 229** (2 + 2); render **admin 21 / 147** and `analyst` 19/104 (unchanged: no page changed); smoke **14 claims**; seam **7**; image **`piq/webapi:3.3.92`** (id `sha256:9bb41b4d…`, **158 756 377 B**); migration **13** unchanged on both stores |

### Limits

* **Two calculators in one item.** `WI-0247` delivered the dividend discount and the floor together because the floor has no
  scenario dimension; a later change to either is its own item.
* **The floor does not enter the composite.** The ledger keeps it beside the others (`PIQ 09` §3.4 calls it a floor, and the
  set's three weights cover peer/DCF/DDM only), which `WAVE-4.5` must honour.
* **The analyst's multiple is compared only with the P/E median.** The authored field is a single price multiple per scenario;
  comparing it with a P/S or EV/EBITDA median would be comparing different measures, so those rows carry no analyst figure.
* **A measured EV/EBITDA exists only where the balance sheet does.** A peer whose latest period lacks debt or cash is
  excluded from that measure's count and named by the row's note.

---

## WAVE-4.5 · Work Items `WI-0248`, `WI-0249` (+ `WI-0289`, discovered) (validated 2026-12-14)

*Session*: `Stage-4-Wave-4.5`. *Tier*: **`Significant`** (a new recorded table and **migration 14**). *Decisions*: `DEC-184` (the
weighting rule, the dispersion and the disagreement, the fingerprint's scope, the floor outside, re-record not recompute).

| Claim | Evidence |
| :--- | :--- |
| The composite is a weighted mean over the methods that produced a value, and the count travels | `Compose` over four readings (values 100/200/50/150 at 0.4/0.3/0.2/0.1) gives **125** with count **4** and share **1.0**; over two (100 and 200 at 0.4/0.4, a third weighted method absent) gives **150**, count **2**, share **0.8**; over one (300 at 0.4) gives **300**, count **1**, share **0.4**. A mean over nothing is **null with its reason**, never zero |
| A negative method value is a value | 100 and −20 at half each compose **40** with count 2: what excludes a method is an absence or a zero weight, never the sign of what it computed (`DEC-184` point 11) |
| The floor is measured and not weighted | the base scenario's four readings carry the floor at `200` with **weight 0**, `CountsInComposite` false; the answer's note says a liquidation floor averaged with going-concern values would be a fourth opinion |
| The weighted value is the probability-weighted composite, and a missing scenario renormalises openly | 80/100/120 at ¼/½/¼ gives **100** with mass 1.0 and count 3; with the bull case absent the value is **(0.25 × 80 + 0.5 × 100) ÷ 0.75 = 93.3333** with mass **0.75** and count **2** |
| Dispersion is the *weighted* standard deviation about it | 100 and 200 at 0.6/0.4 give **140** and a dispersion of **48.9898**; an unweighted deviation would be 50, so the number proves the weights are in the arithmetic. A single scenario has dispersion **0**, not an absence |
| The base-case disagreement is measured with its count | base methods 90/100/110 at 0.2/0.6/0.2 compose **100** and span **20** = **20%**, count **3**; a single-method base case gives **0** over count **1** |
| A malformed authored contract cannot reach the calculation | weights 0.5/0.5/0.5 → `Refusal` names **1.5**; probabilities 0.25/0.50/0.50 → names **1.25**; `Compute` then answers `IsAssessable: false`, no scenarios, no floor, and a note saying no arithmetic was performed |
| The four calculators feed one spectrum, once per method | the base composite equals `0.4 × 800 (P/E at a median of 20) + 0.4 × 316.5382 (the DCF) + 0.2 × 25.50 (the DDM)`, count 3, share 1.0; the multiples appear as **one** reading, labelled `P/E (trailing twelve months)` |
| The fingerprint is reproducibility, not a clock | two runs over the same inputs give one 64-character digest; a changed cohort median changes it; the last close is outside it by construction |
| A recorded assessment is one immutable row naming the set **and** its version | `ValuationAssessment` + `ValuationAssessmentConfiguration` + **migration 14** (`20261214111835_WAVE45_ValuationAssessments`); the set is recorded by id and version **without** a foreign key (no second cascade path; a set is superseded, never deleted), and `SpectrumJson` carries every recorded method reading so the read serves what was computed |
| It computes and records on the real store | integration `TheAssessmentIsComputedFromTheAuthoredSetAndRecorded`: four seeded quarters (revenue 800, net income 400, free cash flow 200, dividends 2.00, ten derived shares) and an authored set naming three P/E peers (18 / 22.5 / 31.25) give the hand-computed base case **491.7153** (0.4 × **900** + 0.4 × **316.5382** + 0.2 × **25.50**), a floor of **200**, three composing methods and four readings — read back with the set version |
| A re-run records a second row, never an edit | integration `ASecondRunRecordsASecondRowWithTheSameFingerprintAndTheReadServesTheLatest`: two rows, the same evidence fingerprint, the same composite, and the read serves the later one — `ValuationAssessments` holds **2** |
| No set means no assessment | integration `AnOpportunityWithNoAuthoredSetIsRefusedWithTheReasonRatherThanGivenAnAssessment`: **409** naming *No authored assumption set*; the read still answers the named absence |
| The write moves no score and no expectation | integration `TheAssessmentWritesItsOwnRowAndMovesNoScore`: the aggregate's `OpportunityScore` and its expectation count read before and after are unchanged. The acceptance criterion calls this a unit fact; it is proved on the store because the claim is about what was written |
| The routes are guarded and the refusals named | a blank rationale → **400** naming `rationale`; an unknown identifier → **404** on both routes; no application token → **401** on both |
| Gates | Release **0/0**; unit **990 → 1011** (21 new facts); integration **229 → 234** (5 new facts); render **admin 21 routes / 147 assertions**, exit 0; smoke **14 claims**; seam **7**; image **`piq/webapi:3.3.93`** (id `sha256:26ec72b2…`, **158 813 753 B**); migration **14** on both stores — development **54** tables / **14** migrations, hosted **54** / **14**, neither carrying a Hangfire table |
| The gate repair the wave found | `RefreshBudgetBasisTests` read the real day's budget and asserted its own label appeared in a refusal that names only the **three largest** labels of the day; on a day whose store held three busier labels the assertion failed for a reason the code never had (**233 passed, 1 failed** on the first run). Both facts now take a `ProbeTimeProvider` fixed at `2031-03-04T12:00Z` and seed at it, so the window is the test's own: **2 passed** in isolation and **234 passed / 0 failed** in the full suite. `WI-0289`, no `src/` change |

### Limits

* **No client, no route surface.** The assessment is reachable by API only; the board and the thesis panel that read it are
  `WAVE-4.7` and `WAVE-4.11`. The client's `PiqApiClient` gained no method: nothing in the browser calls it yet.
* **The multiples' single entry is a choice, not a measurement.** P/E is preferred, then P/S, then EV/EBITDA. A reader who
  wants the other measures sees them in the cohort read and in the recorded detail; the composite takes one.
* **The dispersion assumes the authored probabilities.** It answers "how far are the scenarios from the value a reader takes
  away", not "how likely is the bear case" — that is the author's number, not the platform's.
* **A weight or probability set recorded before the rule changed** is refused at assessment time with a 409 rather than
  repaired. Nothing rewrites a recorded set (`DEC-179`).
* **The last close is not in the fingerprint.** A new session therefore does not invalidate an assessment; it changes the
  maximum price's distance in `WAVE-4.6`, which records its own close.



## WAVE-4.6 · Work Items `WI-0250`, `WI-0251` (validated 2026-12-14)

*Session*: `Stage-4-Wave-4.6`. *Tier*: **`Significant`** (a new recorded table and **migration 15**). *Decision*: `DEC-185`
(the maximum price per scenario and as one headline, where the distance stops being arithmetic, the bands as text, one plan
table with two shapes, ladder prices as discounts **and** absolutes, what the plan names, the margin's band, the charter
boundary).

| Claim | Evidence |
| :--- | :--- |
| The maximum price is `composite × (1 − margin)`, per scenario and for the weighted value | `ValuationMaximumPriceCalculator` (`src/PIQ.Domain/Analytics/ValuationMaximumPrice.cs`): the recorded weighted value **491.7153** at 20% gives **393.3722**, and the recorded composites 400 / 491.7153 / 600 give **320.0000 / 393.3722 / 480.0000**, each carrying the composite it multiplied. A 25% margin gives **368.7865** from 368.786475 — rounded once, away from zero, at four decimals |
| The distance is arithmetic, labelled a distance, and never a signal | against a last close of **400** the maximum price sits **6.6278 below** it — **1.6570%** — with the direction served as the word `below`; against **350** it sits **43.3722 above** — **12.3921%** — and equal numbers are `level`. The sentence says *distance* and *not a signal*; a close of **0** or none leaves the distance **absent** with its reason, never zero |
| A margin outside `(0, 1)` is a **400** | `ValuationAssumptionRules.CheckMargin` refuses **0, 1, 1.25 and −0.1** with their own reason naming `marginOfSafety` (`DEC-185` point 7, narrowing `DEC-179`'s `[0, 1)`); the calculator refuses the same band a second time, because a set recorded before the rule still exists, and the read serves that refusal rather than repairing or re-pricing anything |
| The document's bands are guidance text, never a default | the answer carries the 10–15% / 25–35% sentence as a **string**, no property of the answer is a numeric band, and the constant itself is a `string` — a caller cannot read a low and a high bound out of it |
| The set names the margin the multiplication used | the read takes the margin from the set the **assessment names** (read by id, without the supersede filter), never the current set's, so a re-authored margin cannot re-price a recorded value; the basis sentence names the version and the fingerprint |
| Every valuation answer carries the disclosure and none names a target | the read now carries `Disclosure` (present even when no assessment is recorded) and the maximum-price answer carries it too — *the multiplication of the analyst's own inputs* and *the platform recommends nothing*; a reflection fact over `ValuationMaximumPriceModel`, its inputs and outputs, and both read models finds no property named target, recommendation or rating |
| The read serves it on the real store | integration `TheReadServesTheMaximumPriceAtTheAuthoredMarginAndTheDistanceFromTheClose`: the recorded weighted value at the authored **0.20** gives the served headline `round(weighted × 0.8, 4)`, the recorded close **400** travels with it, the direction word agrees with the sign of the amount, the percentage is the amount over the close, and the bands and the disclosure are present; the base scenario's price is `round(base composite × 0.8, 4)` |
| One plan table with two shapes | `ValuationExecutionPlan` + `ValuationExecutionPlanConfiguration` + **migration 15** (`20261214115921_WAVE46_ValuationExecutionPlans`): `Shape` ∈ {`Tranches`, `Instalments`}, the ladder as `TranchesJson` (allocation, absolute price, authored discount), the instalment terms as columns that are `null` for the other shape, the stored `NotAnOrderStatement`, and the named inputs (assessment, set id and version, weighted value, margin, last close and session). Every decimal declares its precision explicitly, nullable included — money `18,4`, margin `18,6` |
| The ladder's allocations sum to 100% and its prices descend | the workbook's 20/25/30% ladder on a 500 weighted value gives **400 / 375 / 350** with allocations 33/33/34 = **100**; a 33/33/24 ladder is refused naming **90** and **100**; ascending rungs are refused naming the pair; a rung's allocation, price and discount must each be inside its own bounds |
| A rung's discount and its absolute price are one fact | each rung's price must equal `weighted value × (1 − discount)` within **0.0001**: a price of **401** where 20% implies **400** is refused naming the rung and the implied price (*one fact, not two claims*); a ladder with no recorded weighted value is refused rather than checked against nothing |
| A cadence is named and a count is positive | `Monthly` / `Quarterly` / `SemiAnnual` / `Annual` only, normalised case-insensitively (`quarterly` → `Quarterly`); an unnamed cadence, a non-positive count and a non-positive amount each answer with their own field; the two shapes never mix |
| The plan names what it was built from, and re-records rather than edits | the row records the assessment id, the set id and version, the weighted value, the margin, the last close **and its session**, the author, the instant and the reason; an assessment that is not the **latest** is a **409** naming both ids, no assessment at all is a **409** naming the absence, and a second plan is a **second row** (the read serves the latest, the table holds **2**) |
| No order, no broker, no fill, no position — as a field | the row and the payload carry the not-an-order statement as a stored value (*places no order, routes nothing to a broker, holds no position and simulates no fill*); a reflection fact over the plan's entity, draft, values, rules and served models finds no property named or typed as a broker, an order, a fill or a position — `NotAnOrderStatement` is the denial of one. There is no route that executes and no client that calls the write |
| The plan records on the real store | integration `APlanIsRecordedOnTheRealStoreAndReadBackWithItsInputsAndTheNotAnOrderField`: the ladder is recorded against the latest assessment (set version **1**, margin **0.20**, close **400**) with prices `round(weighted × (1 − discount), 4)` and read back with the same id and inputs; the 90% ladder is a **400** and records nothing; the unknown and the absent assessment are **409** |
| The routes are guarded | `POST …/valuation/plan` requires `Thesis.Modify` (analyst **403**), `GET …/valuation/plan` requires `Opportunity.Read` (analyst **200** with the named absence), anonymous **401** on both, unknown opportunity **404** on both — no new capability (`D6`) |
| Gates | Release **0/0**; unit **1011 → 1029** (`WI-0250`, 18 new facts) **→ 1051** (`WI-0251`, 22 new facts); integration **234 → 240** (6 new facts: the maximum-price read and the five plan facts); render **admin 21 routes / 147 assertions**, exit 0; smoke **14 claims**, exit 0; seam **7 checks**, exit 0; image **`piq/webapi:3.3.94`** (id `sha256:3c9c9278…`, **158 889 433 B**), `compose.hosted.yaml` re-pinned and the container recreated; migration **15** on both stores — development **55** tables / **15** migrations, hosted **55** / **15** |

### Limits

* **The maximum price is derived, not recorded.** Only the composites are recorded (`WAVE-4.5`); the arithmetic is re-derived on
  every read from the recorded row, the margin of the set it names and the current close. A later session moves the *distance*
  and never the recorded value, and the plan records the close **it** used so a plan is not re-priced either.
* **The bands are text by design.** A reader who wants a default margin will not find one: the platform applies no band, and
  `DEC-185` point 3 records why.
* **The margin's band was narrowed.** `DEC-179` recorded `[0, 1)`; the wave's binding constraint requires `(0, 1)` and the
  authoring rule now refuses a margin of exactly zero with a **400**. A set recorded before this change that carries zero is
  served a named refusal on the maximum-price read rather than repaired — nothing rewrites a recorded set.
* **No client, no panel.** The write and the read are API-only; the workbench and detail panels are `WAVE-4.7` (`WI-0252`,
  `WI-0253`) and the board is `WAVE-4.11`. The client's `PiqApiClient` gained nothing this wave.
* **The ladder is authored in descending order.** The rule refuses an ascending ladder rather than sorting it: the record states
  what the analyst meant, and the platform does not choose which rung is bigger.
* **A plan is not a quantity.** It records allocation **percent** at a price level, or an amount per instalment — never a share
  count or a position, because a position is not this system's to hold (`D9`).

## WAVE-4.7 · Work Items `WI-0252`, `WI-0253` (+ `WI-0290`, discovered) (validated 2026-12-14)

*Session*: `Stage-4-Wave-4.7`. *Tier*: **`P3` surface work — no table, no migration, no package**. *Decisions*: `DEC-035` (the
client computes nothing), `DEC-131` (a style claim is a measurement), `DEC-063`/`DEC-132` (the strip is hand-written SVG over
the tokens), `DEC-185` (the disclosure and the plan's field).

| Claim | Evidence |
| :--- | :--- |
| The workbench panel renders from the recorded spectrum | `PiqValuationPanel` binds the assessment's per-scenario rows (kind, probability, composite, method count, weighted share) and each method's reading, weight and value; the render gate counts **three scenario rows** on the seeded three-scenario set |
| The margin arithmetic and the distance travel beside it | the panel serves the authored margin, the headline maximum price, the last recorded close and the **distance as a direction word**, with the document's bands as text and the refusal when a recorded margin is outside `(0, 1)`; the gate asserts the margin block and the distance field |
| The range strip is a hand-written SVG over the tokens | `.piq-range-strip` is an inline `<svg>` with `.piq-range-rail`, `.piq-range-band` and `.piq-range-marker` filled from `--piq-border`, `--piq-accent-soft`, `--piq-accent` and `--piq-caution`; the gate asserts the SVG is present, and the publish carries **no new package** |
| The sensitivity grid draws its nine cells | the served grid is bound into `.piq-sensitivity` — **9 cells, exactly one base cell**, each labelled with its basis-point moves and its measured change; the gate asserts both facts (`[data-cell]` atLeast/atMost 9, `[data-cell][data-base=true]` exactly 1) |
| The grid is served, not computed in the browser | `WI-0290`: `ValuationSensitivityModel` is derived on read from the record and **the set version the assessment names**; the integration fact asserts nine cells and that the **base cell equals the recorded discounted cash flow's own value** |
| The ladder and the not-an-order field render | the panel draws one row per recorded rung (index, allocation, discount, absolute price) or the instalment terms, then the **stored** not-an-order statement; the gate asserts three rungs and the statement's text |
| The provenance footer names each input | the panel lists every input with its value, status, as-of date and kind from `GET …/valuation/inputs`; the gate asserts **at least five** entries with `data-input` |
| The assumption form is gated on `Thesis.Modify` | an author sees `[data-role=valuation-form]` with every field seeded from the recorded set, and Save posts the whole version; a reader is offered **no form** (`0` form controls) and is told which capability it needs (`WI-0200`'s precedent) |
| The client computes nothing | **3 unit facts**: the read binds every number and the disclosure; the client's contracts carry exactly the server's fields across **eight types**; and no method on a client valuation type returns a number other than a property accessor — there is nowhere for a second calculation |
| The detail page carries the compact block | `OpportunityDetail` renders the base composite, the maximum price, the last close and the distance with the disclosure, and links to the workbench; the gate asserts the block, **three facts** and the link |
| The render evidence is routes and assertions, not a screenshot | **admin 23 routes / 162 assertions**, exit 0; **analyst 21 routes / 111 assertions**, exit 0; a PNG per route under `artifacts/render-check/light` (git-ignored) |
| The fixture is seeded through the platform's own routes | `tools/Seed-RenderFixture.ps1` gained one recorded fiscal year (fixture numbers) so the methods have a base; `Invoke-ClientRenderCheck.ps1` authors the set, records the assessment and the plan through the API when the identity holds the capabilities, with the plan's prices the **recorded weighted value less the authored discounts** |
| Gates | Release **0/0**; unit **1051 → 1054** (3 new contract facts); integration **240 passed / 0 failed** (the maximum-price read fact extended with the grid's assertions); render **admin 23 / 162**, **analyst 21 / 111**; smoke **14 claims**; seam **7 checks**; image **`piq/webapi:3.3.96`** (id `sha256:f985ba36…`, **158 966 330 B**), pin bumped and the container recreated; migration **15** / **55** tables on both stores, unchanged — no migration in this wave |

### Limits

* **No new table, no migration, no package.** The wave is a reading surface: the recorded rows already carried the numbers, and
  the one number that was not served (the grid) is derived on read (`WI-0290`).
* **The grid's base cell can move with the record.** It is derived from the current aggregates and the named set version; the
  integration fact proves the two agree on the seeded record, and the panel labels the grid as derived. A statement refilled
  between the assessment and the read is the case that would move it — the same caveat the maximum price's distance carries.
* **The form authors a whole version.** The route replaces the set and supersedes the current one (`DEC-179`); the panel seeds
  every field from the record, but it does not offer to edit a superseded version.
* **The strip is geometry, not an opinion.** Its marker positions are proportions over the recorded range, the rule
  `PiqHealthGauge` already follows (`DEC-035`); it draws no band the platform did not record.
* **The image was built twice.** `3.3.95` was rendered and failed its own new assertion (`data-base="True"` rather than
  `true`), so the attribute was corrected and `3.3.96` carries the fix; the recorded image is the one the gate passed on.
* **The board and the workbook are not here.** `WAVE-4.11` and `WAVE-4.12` read the same routes; this wave proves the workbench
  and the detail page only.

## WAVE-4.8 · Work Items `WI-0254`, `WI-0255` (validated 2026-12-14)

*Session*: `Stage-4-Wave-4.8`. *Tier*: **`P3`**, with **one column addition — migration 16** (the close each assessment saw).
*Decisions*: `DEC-186` (the comparison over two recorded rows, the fingerprint as the input test, the close recorded, the
parameter-by-parameter diff, *nothing changed* as an answer, the external figure's provenance, the refined name contract).

| Claim | Evidence |
| :--- | :--- |
| The comparison reads two recorded rows and says what moved | `ValuationComparisonCalculator` joins every method reading by scenario and method: a discounted cash flow **316.5382 → 320.0000** is one moved reading with delta **3.4618**, and the peer multiple beside it is reported as unchanged rather than dropped. It is derived on every read from the latest two rows and the set versions they name — never stored |
| The price move that moved nothing is named as such | with the evidence fingerprint identical (it covers the aggregates and the cohort, not the close), a close of **400 → 420** gives **20** and **5.0000%**, direction `up`, and the sentence says *no method's value changed … a price move is not a reason to reassess (PIQ 09 §5.6)*. The integration fact proves it on the real store with two recorded rows |
| *Nothing changed* is an answer, not an empty list | equal fingerprints, equal set numbers and an equal close produce `NothingChanged = true` and the explicit statement; the fact asserts the sentence, not an empty collection |
| An assumption replacement is listed parameter by parameter | the two versions are diffed field by field: `marginOfSafety 0.15 → 0.2` and `scenarios[Base].discountRate 0.1 → 0.11` in the unit fact; the integration fact re-authors the set at a **0.25** margin and reads **versions 1 → 2** with `marginOfSafety` in the list. A version that repeats the same numbers reports *not re-authored* with an empty list |
| The close has both ends because it is recorded | `ValuationAssessments.LastClose`/`LastSession` + **migration 16** (`20261214133758_WAVE48_AssessmentClose`), written from the aggregates the recording route already read; they stay **outside** the evidence fingerprint, so no recorded value changed. A row recorded before the migration has a `null` close and the comparison says the distance is absent rather than zero |
| It watches nothing | there is no subscription, no job, no notification and no alert: the comparison is a read. The note says so, and no payload field is named alert, notification or signal |
| The external figure is external, attributable and outside the arithmetic | `ExternalTargetModel` serves `MarketStatistics.TargetPrice` with the **source** and **retrieval instant** read from the ingestion record that wrote the snapshot (`fixture-provider / consensus`, `2026-01-06T12:00Z` in the integration fact) and one label — *External: … it never enters the composite*. The composite cannot read it: `ValuationAggregates` and `ValuationMethodInputs` carry no target field (unit fact), and recording a snapshot beside the assessment **changes neither the weighted value nor the evidence fingerprint** (integration fact) |
| An absent target is a named absence | with no snapshot the read answers `IsPresent: false` and *No market snapshot is recorded…*; a non-positive target has its own reason. Neither is a zero |
| The name contract is refined, not abandoned | `WAVE-4.6`'s fact is now: the word *target* may appear only with the word *external*, and no field may be named recommendation or rating. It is enforced by the unit test over every valuation answer type |
| Both are rendered | the panel binds the comparison (summary, moved methods table, set changes, price statement) and the external block (value, source, as-of, or the absence), apart from the platform's arithmetic; **4 render assertions** each as admin and analyst |
| Gates | Release **0/0**; unit **1054 → 1063** (9 new facts); integration **240 → 243** (3 new facts); render **admin 23 routes / 166 assertions**, **analyst 21 / 115**; smoke **14 claims**; seam **7 checks**; image **`piq/webapi:3.3.97`** (id `sha256:fdcc99d3…`, **159 043 884 B**), pin bumped and the container recreated; migration **16** on both stores — **55** tables / **16** migrations each |

### Limits

* **The comparison reads the latest two rows.** It accepts no pair from a caller; comparing an arbitrary pair is a smaller
  addition, not something the wave needed.
* **A recorded close is only as old as the row.** Rows written before migration 16 have no close, and the comparison says the
  price move is absent rather than reconstructing one.
* **The external target's provenance is the ingestion record, not a column.** If a snapshot was written without an ingestion
  record the source falls back to *the recorded market snapshot* and the date is absent — named, not guessed.
* **The Yahoo quote endpoint is still 401 on this host** (`WI-0208`), so in the deployment the external figure is the
  named-absence path; the present path is proved by the integration fact's own snapshot.
* **No alert, and that is the design.** §5.6's "reassess when the business changes" is a question a reader asks, not a watcher
  the platform runs (`D9`).

## WAVE-4.9 · Work Items `WI-0257`, `WI-0258`, `WI-0259` (validated 2026-12-14)

*Session*: `Stage-4-Wave-4.9`. *Tier*: **`P2` analytics + one read route** — no schema, no migration, no package, no provider
call, no new capability. *Decision*: `DEC-187` (the attributed rule set, the window, the forming states, the first failed
condition, the projections' band, the structural boundary).

| Claim | Evidence |
| :--- | :--- |
| Every tolerance is attributed, and the document's four are its own | `CupAndHandleRuleSet`: identity `cup-and-handle`, version 1, a content fingerprint and **16** tolerances each with a source. The `document` five are exact — retracement **0.33 / 0.50**, breakout volume **1.40**, stop **0.05 / 0.08**; the eleven the document leaves open are `platform` and say so |
| An override is a new rule set, and the answer names what it used | `With(name, value)` returns a new rule set with a different fingerprint; the detection carries every tolerance it applied, and a name that is not a tolerance is refused |
| The four states are measurable over a hand-built series | **15 unit facts**: `PivotCleared` (left rim **100**, bottom **88**, depth **12**, handle **94.5**, close **101**), `HandleForming` (no clearing close), `CupForming` (no handle yet), and `NotAPattern` |
| The first failed condition is named, in a fixed order | a V-shaped base → `uShape` (*Only 1 session … a spike*); a 60% retracement → `handleRetracement` (*retraces 0.6 … outside the document's band*); rising handle volume → `handleVolume` (*not declining*); a shallow base → `depth`; a rim that does not recover → `rimSymmetry`; no prior uptrend → `priorUptrend`; a breakout close whose volume is short → `HandleForming` with `breakoutVolume` |
| A short series is an absence, not a verdict | 20 sessions with a 40-session minimum → a named absence (*at least 40 … absence, not a verdict*), no geometry, no projections — **not** `NotAPattern` |
| The target is pivot + depth exactly, and the stop is reported, not adjusted | the unit fact and the integration fact assert the identity against the served geometry (**112 = 100 + 12**); a 0.055 stop is *inside* the band, a 0.10 stop is *outside* it and says *reported as out of band rather than adjusted*; the statement says *not an instruction* |
| Every detection names its rule set and its bars | the answer carries the rule-set identity, version and fingerprint, every tolerance, a **bars fingerprint** and the session count |
| The boundary is structural | a reflection fact asserts no property of `ValuationAggregates`/`ValuationMethodInputs` is a cup-and-handle type and that no valuation calculator takes or returns one; the service reads bars only and the route has no valuation dependency |
| The route serves it on the real store | **3 integration facts**: a 120-session series ingested through the platform's chart reader → **200**, `HandleForming`, `breakoutVolume`, rims **100/100**, bottom **88**, depth **12**, cup **90** sessions, handle **94.5** over **18**, target **112**, stop **0.055** in band, rule-set fingerprint 64 chars; a two-session record → **200** with the absence at **2** sessions; unknown **404**, anonymous **401** |
| Gates | Release **0/0**; unit **1063 → 1078** (15 new facts); integration **243 → 246** (3 new facts); render **admin 23 routes / 166 assertions** (no page changed); smoke **14 claims**; seam **7 checks**; image **`piq/webapi:3.3.98`** (id `sha256:8d9f4c4f…`, **159 087 592 B**), pin bumped and the container recreated; **no migration** — **16** / **55** tables on both stores |

### Limits

* **The right rim excludes a bar that has already closed above the left rim.** Without that rule the breakout bar becomes the
  rim and can never clear it; the rule is stated in the detector and in the item's evidence, not hidden.
* **The window is the rule set's 120 sessions.** A shape longer than the window is measured over its most recent 120 sessions
  only, and the answer says how many it read (`SessionsRead`).
* **"Within 15% of the bottom" is read against the depth**, not the price: the price reading would include almost every session
  and a V-shaped base would pass. The reading is a platform choice, stated in `DEC-187` and in the code.
* **The pivot's volume average is the 50 sessions before the clearing close**, which is the document's "50-session average"
  read literally.
* **No overlay yet.** The chart draws the bars; the geometry is drawn on them in `WAVE-4.10`, with no package and no
  client-side arithmetic (`DEC-035`).
* **Fixture series, not a market.** The integration series is ingested through the platform's chart reader so the route is
  proved end to end; it is a shape, not a recommendation, and it is deleted with its opportunity.

## WAVE-4.10 · Work Item `WI-0260` (validated 2026-12-14)

*Session*: `Stage-4-Wave-4.10`. *Tier*: **`P3` surface** — no package, no migration, no client-side arithmetic.

| Claim | Evidence |
| :--- | :--- |
| The overlay draws exactly the served points | `PiqCupAndHandleOverlayProjection` produces four points — left rim, bottom, right rim, handle low — each the served session and price, and two levels — the pivot and the projected target. The unit fact asserts the kinds, the sessions and the values against the served detection |
| Nothing is drawn without a pattern | `NotAPattern` and a named absence both project to **null**; the unit fact asserts both, and the chart then draws nothing and says why |
| The client binds the server's shape | parity facts over the detection, geometry, projections, tolerance and read types; the interop still exports **four** names, with the overlay as a third payload |
| It is drawn over the recorded bars | `piq-price-chart.js` adds a dashed line series with point markers for the measured points and price lines for the pivot and the target, in `--piq-caution`, and removes both when the detection is not a pattern; a theme change redraws it |
| The gate proves it on a measured series | the render fixture gained a **120-session qualifying series** (2027-01-01 onward: rims 100, bottom 88, handle 94.5, clearing close 101 on 3× volume); **admin 23 routes / 169 assertions**, exit 0, with `data-pattern="true"` and `data-state="PivotCleared"` |
| No package | the publish gained no dependency; the drawing is the vendored library and the theme tokens (`DEC-063`, `DEC-132`) |
| Gates | Release **0/0**; unit **1078 → 1082** (4 new facts); integration **246** (the route was proved in `WAVE-4.9`); render **admin 23/169**; smoke **14**; image **`piq/webapi:3.3.99`** (id `sha256:38272683…`, **159 123 088 B**); **no migration** (16 / 55) |

### Limits

* **The overlay is a dashed polyline plus markers**, not a filled cup: it draws the measured points and the two levels, and the
  shape between them is implied by the recorded candles, never by an interpolated curve.
* **The fixture series is a shape, not a market.** It lives in the disposable hosted store from 2027-01-01 and is destroyed with
  the volume; the gate asserts it, the platform does not claim it.
* **A detection older than the drawn window** is still drawn over the latest bars: the overlay uses the sessions the detection
  served, so a point outside the current window is clipped by the library rather than moved.

## WAVE-4.11 · Work Items `WI-0262`, `WI-0263` (validated 2026-12-14)

*Session*: `Stage-4-Wave-4.11`. *Tier*: **`P2`/`P3` read and page** — no package, no migration, no new capability.

| Claim | Evidence |
| :--- | :--- |
| One payload answers the cross-company question | `GET /api/valuation/board` returns one row per tracked ticker: the latest assessment, the current set, the latest plan, the aggregates and the recorded sessions — in one read. Integration fact: the seeded ticker's row is present with its close and valued block |
| Every cell is a number or its named absence | `BoardCell(Value, Absence)` on all fifteen numeric columns and the three technical cells; a ticker with no assessment carries *No assessment is recorded* and no maximum (integration fact) |
| The two derived cells are the workbook's arithmetic | maximum entry = `weighted × (1 − margin)` and required change = `maximum ÷ close − 1` as a percentage; the integration fact asserts both exactly against the recorded weighted value and the 400 close |
| A malformed set is reviewed, not valued | a set whose weights or probabilities do not sum to 1 yields `Review` naming **both sums**, and the valuation cells are absent — the sample workbook's own Review row |
| The technical context is context | the 50- and 200-session distances, the **14-session relative strength index** (a new pure Wilder calculator, its edges stated: no loss → 100, flat → 50) and the cup-and-handle state, labelled *context, not a signal*; **4 unit facts** on the index |
| The page computes nothing | `Pages/ValuationBoard.razor` binds the served cells; the only geometry is the strip's proportions over recorded composites (the `PiqHealthGauge` rule); **1 parity fact** over the five board types |
| The render gate proves the page | **admin 24 routes / 175 assertions** and **analyst 22 / 124**, both exit 0: one row per ticker, the disclosure, the 16 columns, a strip, a context row and the tiers |
| Gates | Release **0/0**; unit **1082 → 1087**; integration **246 → 248**; smoke **14**; image **`piq/webapi:3.4.0`** (id `sha256:ee10fe36…`, **159 155 724 B**); **no migration** (16 / 55) |

### Limits

* **The board reads per ticker.** The aggregates and the sessions are read once per row (and the cohort once per row when the
  set names no peers); for the handful of tracked tickers that is a bounded read, not a scalable one.
* **The peer median is the cohort read's P/E**, not a per-metric median; the other measures stay in the cohort read.
* **The strip is the composites' range**, not a price axis: it places bear/bull/weighted on one rail so a reader sees the spread.
* **The tiers come from the latest recorded plan**; a ticker with no plan shows none, and the page says so.

## WAVE-4.12 · Work Item `WI-0264` (validated 2026-12-14)

*Session*: `Stage-4-Wave-4.12`. *Tier*: **`P3` export** — no package, no migration. *Path taken*: **CSV**, the one `D12` accepts,
so the runtime gained no spreadsheet dependency.

| Claim | Evidence |
| :--- | :--- |
| The six sections exist and every value is the platform's | `ValuationWorkbookService` builds Summary, Inputs, Peers, Scenarios, Calculations and Sources from the recorded assessment, the current set, the inputs read and the peers; the integration fact asserts every section is present in a `text/csv` answer for a recorded assessment |
| Every numeric cell traces to a served value | Summary's weighted value, margin and maximum entry are the read's; the inputs carry their own value/absence, kind and as-of; the calculations carry each method's value and weight per scenario; the sources name the assessment, the set version, both fingerprints and the external figure |
| The scenario block states the sums and refuses otherwise | the Scenarios section carries `Method weights sum` and `Probabilities sum` rows; a set that does not sum to 1 is **refused with both sums named** (409), as the sample workbook's Review row does |
| Two exports are byte-identical | the writer uses invariant formatting, a fixed section order and RFC 4180 quoting; the unit fact writes the same rows twice and compares, and the integration fact fetches the export twice and compares |
| No package | the route serves `text/csv` from the application's own strings; the publish gained nothing |
| Gates | Release **0/0**; unit **1087 → 1090** (3 CSV facts); integration **248** (the board suite extended with the export facts: `text/csv`, six sections, byte-identical, 409 without an assessment); render **admin 24/175** and **analyst 22/124** (not re-run: no page changed); smoke **14**; image **`piq/webapi:3.4.1`** (id `sha256:f2dd8c5e…`, **159 162 065 B**); **no migration** (16 / 55) |

### Limits

* **One CSV, six sections in one sheet.** The reader filters on the `Section` column; six separate files would be a packaging
  decision, and `D12` has not approved one.
* **No client download control.** The route is the export; a browser button that saves the file is a surface item the wave did
  not need, and the page could not carry the bearer token in a plain link.
* **The cup-and-handle geometry is not in the workbook.** It is not a valuation input; the Sources section says so.

## WAVE-4.14 · Work Items `WI-0269`, `WI-0280` (validated 2026-12-14)

*Session*: `Stage-4-Wave-4.14`. *Tier*: **`P3` styling** — no package, no new component, no migration.

| Claim | Evidence |
| :--- | :--- |
| One rule, applied to every audited cluster | `.piq-actions` is defined once, with `gap: var(--piq-control-gap)` and `margin-block: var(--piq-block-rhythm)`; `.piq-sample-row`, `.piq-detail-tags`/`.piq-detail-facts` and the settings dialog's `.piq-theme-choice`/`.piq-trace-choice` now take the token instead of their own decimals (0.6rem and 0.5rem) |
| The gap is measured, not eyeballed | the render gate reads the cluster's computed `gap` and asserts **8px** — 0.5rem at the root size — on the dashboard; the detail page's action cluster asserts **8px** too |
| The separation between two controls is measured | the gate finds a cluster with at least two visible children and asserts the horizontal space between the first two is **8px** |
| The cluster is separated from the text above it | the gate asserts the cluster's `marginBlockStart` is **16px** — 1rem at the root size |
| Both identities | **admin 24 routes / 179 assertions** and **analyst 22 / 128**, both exit 0 |
| Gates | Release **0/0**; unit **1090** (the CSS change adds no test); integration **248**; smoke **14**; image **`piq/webapi:3.4.3`** (id `sha256:dd4da9e7…`, **159 162 061 B**); **no migration** (16 / 55) |

### Limits

* **The tokens are asserted at the root font size** (0.5rem = 8px, 1rem = 16px). A reader who changes the browser's base font size
  changes the pixels; the tokens, not the pixels, are the rule.
* **The audited clusters are the ones the audit named**; a new control row must take `.piq-actions` or the token, and the
  render gate only measures the clusters it visits.
* **No inline margins were found** by the audit and none were introduced; a future inline `style` would escape this measurement.

## WAVE-5.0 · Work Item `WI-0326` (validated 2026-12-14)

*Session*: `Stage-5-Wave-5.0`. *Tier*: **records only** — no source file, no migration, no image. *Decision*: `DEC-188`.

| Claim | Evidence |
| :--- | :--- |
| Every one of the close's 40 deferred items has a verdict | the register in the backlog's Stage 5 section: 35 **OPEN** with fresh ids `WI-0291` … `WI-0325` and their triggers, 4 **DELIVERED** (`WI-0096`, `WI-0112`, `WI-0114`, `WI-0160`, each with its evidence) and 1 **DECLINED** (`WI-0068`, `DEC-188` point 3) |
| No open item carries an id the backlog already uses | the close's reused ids (`WI-0136`, `WI-0072`, `WI-0160`) keep their existing meaning; the open items take ids from `WI-0291`, the highest previously allocated being `WI-0290` |
| The five stale blocks are reconciled | `WI-0270`, `WI-0271`, `WI-0274`, `WI-0275` and `WI-0279` now read `DONE`, the line itself noting that its evidence is the wave table and closure — not repeated here |
| The prediction recommendation is refused, not dropped | `WI-0068` is registered as **DECLINED** with `DEC-188` naming the `AGENTS.md` §1 / `PIQ 07 §6` conflict and resolving it toward the charter |
| Stage 5 exists as three waves | master rows `WAVE-5.0` (DONE, `EPIC-501`), `WAVE-5.1` (PROPOSED, `EPIC-502`, 6 items), `WAVE-5.2` (PROPOSED, `EPIC-503`, 8 items); the agent runtime is `EPIC-504` and Stage 6's |
| Nothing else moved | Release **0/0**, unit **1090**, integration **248**, render **admin 24/179** and **analyst 22/128**, smoke **14**, seam **7/7** — the Stage 4 close's numbers, unchanged because the wave changes only the record; image stays `piq/webapi:3.4.3`, schema **16 migrations / 55 tables** |

### Limits

* **The register is an index, not a second backlog.** Each open item's block and acceptance criteria are written by the wave that
  opens it (`DEC-188` point 2); until then the register carries the title, the theme and the trigger.
* **`WAVE-5.1` is not authorized yet.** It is `Significant` and needs the hosting decision (`WAVE-5.1`'s first move), so the
  register's items stay `PROPOSED` even though they have ids.
* **The programme close is left as written.** It is the record of 2026-11-26; `DEC-188` and this register are the correction, not
  a rewrite of that record.

## WAVE-5.2 · Work Item `WI-0297` (validated 2026-12-14)

*Session*: `Stage-5-Wave-5.2` (first increment; the wave stays `IN PROGRESS`). *Tier*: **`Standard`** — a new read path, no
schema, no package. *Decision*: `DEC-189` (the data wave first, the Yahoo chart as the bulk source).

| Claim | Evidence |
| :--- | :--- |
| The plan states its cost before anything is spent | `BulkHistoryPlanner`: one window per ticker-year, oldest first, the current year ending today; two tickers × three years = **6** windows and **6** requests; the span clamps to **10** by default and **15** at the top; `Describe` says the count in one sentence |
| A run over its ceiling is refused, not half-done | `BulkHistoryService.RunAsync` compares the plan's request count with the ceiling (default **100**) and answers **409** naming the count it would have made — proved by the integration fact with `maximumRequests=1` |
| An admitted run writes through the one ingestion path | the service resolves the market provider from `IConnectorProviderRegistry` (delayed, then real-time) and calls `ICanonicalIngestionService.IngestAsync` per window with the job id `bulk-history`; there is no second write path and no provider named by hand |
| A failed window leaves the rest intact | each window is wrapped, its failure recorded with the exception's sentence, and the report counts written/failed with the totals |
| It is proved without a live provider | the integration fact constructs the service with a **seeded chart payload** and the real ingestion path: the seeded ticker's window is `written` and its **2025-01-02 / 300** bar is read back from `/bars`; every other window fails with its reason |
| No clock, no hidden "today" | the plan's current year comes from the injected `TimeProvider`; the unit facts pass a fixed day (2026-12-14) |
| Gates | Release **0/0**; unit **1090 → 1094** (4 planner facts); integration **248 → 251** (3 route/run facts); render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.4`** (id `sha256:dcb86525…`, **159 183 412 B**); no migration (16 / 55) |

### Limits

* **The run is not scheduled.** It is an on-demand operation; a recurring bulk refresh would be the scheduler's decision, not this
  item's.
* **The window is calendar years.** Two runs over the same year re-deliver the same facts and the ingestion fingerprint makes the
  replay harmless, but the read does not skip a year it already holds.
* **The quote gap is untouched.** `WI-0298` remains open: the chart can backfill, not quote.

## WAVE-5.2 · Work Item `WI-0298` (validated 2026-12-14)

*Session*: `Stage-5-Wave-5.2` (second increment). *Tier*: **`Significant`** — a column pair and **migration 17**. *Decision*:
`DEC-190`.

| Claim | Evidence |
| :--- | :--- |
| The snapshot carries a price **and** its session | `MarketStatistics.Price` (`decimal?`, `18,4` declared explicitly) and `QuotedAt` (`DateTimeOffset?`); migration **17** applied on both stores; the detail envelope serves both under `Opportunity.Read` with no new route |
| The newest recorded session wins | `MarketSnapshotRule.FromBars` takes the newest session with a positive close — a batch of 2026-01-05/400 and 2025-12-01/300 yields **400 at 2026-01-05** |
| The price never moves backwards | an older batch against a recorded session is refused, and the integration fact re-delivers **2025-12-01/300** after **2026-01-05/400** and reads the same pair back |
| The same session is not a refresh | a batch at the recorded session returns no point, so a replay changes nothing |
| A non-positive close is not a price | a zero or negative close is skipped, and a batch holding only those changes nothing |
| The quote endpoint stays a named gap | no provider call is made to fill the column; the `401` is recorded in `DEC-190` and the item; a quote payload that carries a price updates the row, one that does not leaves the recorded session alone |
| The fact is fingerprinted | the MarketStatistics fingerprint now includes `Price` and `QuotedAt`, so a moved price is a new fact and a replay is not |
| Gates | Release **0/0**; unit **1094 → 1099** (5 rule facts); integration **251 → 252** (1 store fact, with the valuation suite's external-target assertion updated to the new absence sentence); smoke **14**; image **`piq/webapi:3.4.5`** (id `sha256:cf3f996a…`, **159 193 558 B**); migration **17** on both stores — **55** tables / **17** migrations each |

### Limits

* **The price is a close, not a quote.** It is the last recorded session's close, served with its date; a live quote needs the
  provider path that answers `401` (`WI-0208`).
* **The snapshot row now exists for every ticker with bars**, so the "no snapshot" absence became a "no target price" absence.
  The valuation suite's external-target fact was updated to assert the fact rather than one sentence.
* **A bar's session is midnight UTC.** The instant names the session, not a time of day.

## WAVE-5.2 · Work Item `WI-0299` (validated 2026-12-14)

*Session*: `Stage-5-Wave-5.2` (third increment). *Tier*: **`Standard`** — a read and the run's own accounting; no schema change.

| Claim | Evidence |
| :--- | :--- |
| A run accounts for both stores | `CanonicalIngestionService` sets the run's `CanonicalRowsWritten`, `SearchDocumentsWritten`, `Outcome` and `Detail`; the projection is indexed inside a guard, so a short write is recorded instead of surfacing as an exception after the canonical commit |
| A shortfall is a sentence, not a silence | `IngestionProjectionRule`: every document written → `Succeeded` with no detail; 2 of 3 → `PartiallySucceeded` naming *wrote 2 of 3 document(s) … the two stores disagree*; a failure names its reason and says the canonical rows stand; no documents is not a partial success |
| The canonical rows stand and the caller learns both facts | the projection failure is caught and returned in `IngestionResult.Warnings`, not rethrown; the run row is saved again with the outcome and detail |
| The disagreement is detectable | `GET /api/connectors/ingestion-runs/{opportunityId}` (`Opportunity.Read`) serves the recent runs with both counts and the search repository's current document count (`CountByOpportunityAsync`) |
| It is proved on the store | integration: a bars ingestion records a `Succeeded` run with rows written and zero documents, the read serving it with a zero projection count; unknown **404**, anonymous **401** |
| Gates | Release **0/0**; unit **1099 → 1103** (4 rule facts); integration **252 → 254** (2 read facts); render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.6`** (id `sha256:6553a4f6…`, **159 201 061 B**); no migration (17 / 55) |

### Limits

* **The read reports; it does not repair.** A projection that fell short is visible with its counts; rebuilding it from the
  canonical rows is a separate item, and the projection stays rebuildable by design.
* **The projection's current count is the whole store's** for the opportunity, not per run: a later run or a purge changes it, and
  the run's own detail is what says what that run wrote.
* **No forced failure in a test.** The failure path is unit-fact territory (the rule) and the catch is reviewed rather than
  integration-proved; a broken search store is not something a suite should simulate on the shared host.

## WAVE-5.2 · Work Item `WI-0300` (validated 2026-12-14)

*Session*: `Stage-5-Wave-5.2` (fourth increment). *Tier*: **`Standard`** — an enum value and the readers that emit it; no schema,
no route.

| Claim | Evidence |
| :--- | :--- |
| A payload has a category of its own | `ContentArtifactCategory.ProviderPayload = 4`, documented as *a payload, not a document* |
| Every raw payload the readers emit is filed under it | the chart reader (`YahooPayloadReader`), the market-news reader and the SEC company-facts reader emit `ProviderPayload` — the last two were `Other`, the SEC one `Filing` |
| The catalog serves it by name and as a filter | the list maps `Category.ToString()`; `?category=ProviderPayload` parses and answers **200** |
| Nothing is misfiled | the integration fact asserts the `yahoo-chart-*` artifact is under `ProviderPayload` and that no `Other` entry with that name remains; the pre-existing ingestion fact's `Other` assertion was updated to the new truth |
| Gates | Release **0/0**; unit **1103** (3 existing facts gained the category assertion); integration **254 → 255**; render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.7`** (id `sha256:63cd3375…`, **159 201 865 B**); no migration (17 / 55) |

### Limits

* **The category is a filing decision, not a migration.** Existing artifacts stay where they were recorded; a re-ingest files a new
  payload under the new category.
* **No filing document exists yet.** `Filing` now means an actual filing document; the company-facts JSON is a payload, which is
  why it moved.
* **The client's dossier list shows the string as it is.** A reader sees `ProviderPayload`; a nicer label is presentation work, not
  this item's.

## WAVE-5.2 · Work Item `WI-0301` (validated 2026-12-14)

*Session*: `Stage-5-Wave-5.2` (fifth increment). *Tier*: **`Standard`** — a contract, a provider method and a reader; no schema, no
route, no package.

| Claim | Evidence |
| :--- | :--- |
| A chain arrives through a contract, not a vendor | `IOptionChainProvider` with `OptionChainRequest(SecurityLookup, DateOnly? Expiration)`; a consumer asks the capability router, never Yahoo |
| The provider serves it | `YahooConnector.GetOptionChainAsync` calls `/v7/finance/options/{symbol}`, adds `?date=` for a named expiry, and names the `option-chain` dataset; DI registers the connector as `IOptionChainProvider` |
| The payload becomes canonical contracts | `YahooPayloadReader.ReadOptionChain` maps `calls`/`puts` to `OptionContract` — identity, type, strike, expiry, bid/ask/last, volume, open interest, implied volatility — and warns rather than dropping silently when an expiry is absent |
| Dividends ride their session | the chart reader's existing mapping is proved: **0.24** on 2023-11-16, **0** on the session before |
| No live provider in a test | the connector fact uses the stub transport and asserts the URI and dataset; the reader facts use a seeded payload |
| Gates | Release **0/0**; unit **1103 → 1106** (3 facts); integration **255** unchanged (the write path is `WI-0302`); render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.8`** (id `sha256:4e6c5920…`, **159 197 187 B**); no migration (17 / 55) |

### Limits

* **The chain is read, not yet stored.** `WI-0302` is the canonical write path and the integration fact over a recorded chain; until it
  lands, a chain is normalized but not persisted.
* **Greeks are absent from this provider.** Yahoo does not publish them in this payload, so the contract's Greek columns stay at zero
  rather than being estimated — the platform does not price an option (`AGENTS.md` §2, `DEC-035`).
* **One expiry per call.** A full ladder needs one request per expiry; the contract allows it, the wave does not schedule it.

## WAVE-5.2 · Work Item `WI-0302` (validated 2026-12-14)

*Session*: `Stage-5-Wave-5.2` (sixth increment). *Tier*: **`Standard`** — two cases in the one write path; no schema, no package, no
route.

| Claim | Evidence |
| :--- | :--- |
| A contract is a canonical fact, not an appended row | `BuildDrafts` emits `OptionContract` drafts keyed `symbol|contractId`, effective at the expiry, fingerprinted over every field; `ApplyAsync` is the only writer |
| A re-delivery updates rather than duplicates | the integration fact re-ingests with a new bid (**5.5**) and reads back two contracts (never three), with the new bid in place |
| The exposure read computes over the recorded chain | after ingestion, `IOptionExposureService` reports **2** contracts and **15000** open interest (**8000** calls / **7000** puts) from the rows the ingestion wrote |
| The read estimates nothing | the provider publishes no Greek, so the weighted delta is **0** — the platform does not price an option (`DEC-035`) |
| The key is the provider's own | the unique `(OpportunityId, ContractId)` index does the deduplication; no second write path exists |
| Gates | Release **0/0**; unit **1106** (unchanged — the proof is an end-to-end store fact); integration **255 → 256**; render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.9`** (id `sha256:f762504b…`, **159 198 482 B**); no migration (17 / 55) |

### Limits

* **The chain is a snapshot, not a history.** A contract's row is updated in place; a provider's changing quotes over time are not
  kept as a series, and a contract that disappears from the chain is not removed.
* **Greeks stay zero** until a provider publishes them; the exposure read weights what is recorded and says so.
* **One request per expiry** remains the caller's job; the ingestion path accepts whatever chain it is handed.

## WAVE-5.2 · Work Item `WI-0303` (validated 2026-12-14)

*Session*: `Stage-5-Wave-5.2` (seventh increment). *Tier*: **`Standard`** — one integration fact pinning an existing read; no code path
added, no schema change.

| Claim | Evidence |
| :--- | :--- |
| The correlation is the platform's arithmetic | `CorrelationMatrixCalculator` computes returns, alignment and Pearson from recorded bars; the route only delegates; nothing is computed in the browser (`DEC-035`) |
| The read is reproducible | the same cohort read twice answers an identical matrix `EvidenceFingerprint`, identical pair fingerprints, coefficients and session counts — the new fact |
| An absent pair is named, not zeroed | below **20** aligned return sessions the coefficient is `null` with the shortfall in its note; the existing facts assert it |
| The diagonal is a definition, not a measurement | the calculator emits off-diagonal pairs only, and the existing route fact asserts it |
| The register row was stale, and this is said plainly | the item was delivered by `WAVE-2.4` (`WI-0132`, `DEC-107`); the register marked it open, and this closure points at the delivery rather than claiming new work |
| Gates | Release **0/0**; unit **1106** (unchanged); integration **256 → 257** (the reproducibility fact); render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.10`** (id `sha256:41a0d516…`, **159 197 652 B**); no migration (17 / 55) |

### Limits

* **Recomputed on read, not stored as a row.** Reproducibility comes from the recorded bars and the fingerprint, not from a persisted
  matrix; a bar corrected later changes the next read and its fingerprint, which is the intended honesty of a derived read.
* **The evidence fingerprint is content-derived, not a timestamp.** Two reads agree because nothing about them is time-dependent; a
  reader comparing fingerprints across a data change will see the change.

## WAVE-5.2 · Work Item `WI-0304` (validated 2026-12-14)

*Session*: `Stage-5-Wave-5.2` (eighth and last increment). *Tier*: **`Standard`** — a rationale sentence and the decision; no schema, no
route, no contract change.

| Claim | Evidence |
| :--- | :--- |
| A zero anchor never invents a scale | the floor stays **5% of the absolute anchor**, so at zero it is zero; no fallback constant is introduced (`DEC-191` point 1) |
| The recorded spread still stands | **−10 / 0 / +10** gives anchor **0**, dispersion **> 0**, and a band straddling the anchor |
| An all-agreeing set collapses, and the read says so | the all-zero set gives anchor **0**, dispersion **0**, three scenarios at **0** with zero-width bands, and a rationale naming the collapse |
| The read says which side of the floor it fell on | non-zero anchors keep the existing *floored at X (5% of the anchor)* sentence; a zero anchor gets the new degeneration sentence |
| Determinism is unchanged | the fingerprint digests facts and the derived anchor/dispersion, not the rationale; the two facts assert the same fingerprint shape |
| Gates | Release **0/0**; unit **1106 → 1108**; integration **257** unchanged; render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.11`** (id `sha256:ad4ba948…`, **159 198 977 B**); no migration (17 / 55) |

### Limits

* **The band is a statement about the record, not a forecast.** A collapsed band says the record agrees; it does not say the future
  will.
* **A zero anchor is not an absence.** Zero is a recorded expectation and counts towards the assessable minimum; only a percentage
  against a zero base is unmeasurable, which the realised-variance field already names.

## WAVE-6.1 · Work Item `WI-0305` (validated 2026-12-14)

*Session*: `Stage-6-Wave-6.1` (first increment). *Tier*: **`Standard`** — a hosted service and its registration; no schema, no package,
no route behaviour change.

| Claim | Evidence |
| :--- | :--- |
| The loop runs in the host and covers every role | `AgentTurnLoopService` registered with `AddHostedService`; `Roles(catalog)` returns all **8** roles; the hosted container logs *"draining 8 role(s) with model client piq-deterministic-stub"* |
| A turn actually runs | the enabled-loop fact publishes a request from **Historian** to **OpportunityAnalyst** over the in-process bus and receives the answer on Historian's reply queue with the same correlation and non-empty text |
| Disabled means idle | the disabled-loop fact starts the service and its `ExecuteTask` completes successfully without touching the bus |
| A failing turn does not stop a role | the drain catches, logs and restarts after a bounded backoff (1 s doubling to 30 s); shutdown cancels every drain |
| The route's `501` is deliberate and truthful | the detail says the loop runs, that the route has no host identity to publish from, and names `WI-0327` |
| No package, no framework reference, no schema | the engine project is untouched; migration count stays **17** / **55** tables |
| Gates | Release **0/0**; unit **1108 → 1111**; integration **257** (the host boots with the service registered); render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.12`** (id `sha256:3743d409…`, **159 198 805 B**) |

### Limits

* **Nothing publishes a request yet.** The loop drains; the only publisher would be the execute route, which waits for a host identity
  (`WI-0327`). The hosted deployment therefore runs eight idle consumers — harmless, and visible in its log.
* **The loop is not rate-budgeted.** `WI-0307` is the per-role budget; a burst of published requests would run at whatever pace the bus
  delivers.
* **No durable turn identity.** `WI-0306` is the reader-facing record; the audit row exists, but a surface over it does not.

## WAVE-6.1 · Work Item `WI-0306` (validated 2026-12-14)

*Session*: `Stage-6-Wave-6.1` (second increment). *Tier*: **`Standard`** — a reader seam, a route, a client contract and the drawer;
no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| The record carries the explanation, not only its fingerprint | `AgentTurnRecord.AnswerText`, set by the executor from the response envelope on a completed turn |
| The read exists and is newest-first | `IAgentTurnReader.ReadRecentAsync` (clamped to **100**), implemented by the in-process sink and registered beside the writer |
| The route is served and guarded | `GET /api/agents/turns?take=` under `Agent.Execute`, returning `AgentTurnPage` with the note that the sink is in-process; anonymous **401** |
| The drawer reads it | `PiqAgentDrawer` loads once when opened, renders role, outcome, instant, duration, model, the answer text and the evidence fingerprint, and keeps a named absence when nothing is recorded; the client binds only |
| The turn is proved end to end | the loop fact's recorded turn has a non-empty `AnswerText`; the route fact records a turn and reads it back with its explanation and evidence |
| The engine can be enabled without the loop | `PIQ:Agents:TurnLoop` gates the hosted service, so a test host that owns the broker's queues is not competed with — the RabbitMQ facts pass |
| Gates | Release **0/0**; unit **1111 → 1112**; integration **257 → 259**; render **admin 24/179**, **analyst 22/128**, both exit 0; smoke **14**; image **`piq/webapi:3.4.13`** (id `sha256:6e409e5c…`, **159 221 744 B**); no migration (17 / 55) |

### Limits

* **The sink is in-process.** A restart forgets the turns; `WI-0033` is the durable writer, and the reader contract is what it will
  implement, so neither the route nor the drawer changes when it arrives.
* **The drawer shows no turn until one is recorded.** Nothing publishes a request yet (`WI-0327`), so on a fresh host the drawer shows
  the named absence rather than an example.
* **The explanation is the model's text, rendered as received.** No summary, no rewrite, no number derived from it (`DEC-035`).

## WAVE-6.1 · Work Item `WI-0307` (validated 2026-12-14)

*Session*: `Stage-6-Wave-6.1` (third increment). *Tier*: **`Standard`** — a bound in the engine; no schema, no package, no route.

| Claim | Evidence |
| :--- | :--- |
| A role is bounded per interval | `AgentTurnBudget` (fixed per-role window, default **60 turns / 60 s**), registered from `PIQ:Agents:TurnBudget` and spent by the executor before the model is consulted |
| A spent window refuses, and the refusal is recorded | the executor records **`Refused`** with the budget's detail (role, allowance, window) and consults no model; the fact asserts both rows in the sink and a null response |
| The next window admits again | the fact spends the allowance at one instant, is refused one second before the boundary, and is admitted at the boundary |
| Allowances are per role and only tighten | `AllowanceFor` takes a role allowance only when it is smaller than the default; another role keeps the default; the fact asserts both |
| A misconfigured budget is refused at composition | `TurnBudget:WindowSeconds` or `:Turns` not positive throws when the options are read, not on the first turn |
| Gates | Release **0/0**; unit **1112 → 1117** (5 facts); integration **259** unchanged; render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.14`** (id `sha256:b9423e5c…`, **159 223 943 B**); no migration (17 / 55) |

### Limits

* **The counters are per process.** A restart resets a role's window; that is acceptable for a one-minute bound and is stated, not implied.
* **A refusal is not a retry.** The request is refused, not queued: a producer that wants the turn must publish it again in the next window.
* **The default is generous.** Sixty turns a minute per role bounds a runaway loop; it does not make a cost claim about a real model.

## WAVE-6.1 · Work Item `WI-0308` (validated 2026-12-14)

*Session*: `Stage-6-Wave-6.1` (fourth increment). *Tier*: **`Standard`** — a rule and a read; no schema, no package, no new write.

| Claim | Evidence |
| :--- | :--- |
| The two lists are compared, not assumed | `AgentCapabilitySurface.Reconcile` walks every contract and reports the declared names the toolbox does not hold, per role and as a union |
| The default surface is read-only and consistent | **8** roles, **5** tools (`read-thesis`, `read-metrics`, `read-events`, `read-attribution`, `read-memory`), no unavailable name, and the note says a role cannot ask for a write because no writable tool exists (`DEC-099`) |
| A drift is reported where a reader sees it | reducing the surface to `read-thesis` reports the other four as unavailable for every declaring role, with a note that says the lists must be reconciled |
| The read is guarded | anonymous **401**; as the portfolio manager, **200** with the page |
| Gates | Release **0/0**; unit **1117 → 1119** (2 facts); integration **259 → 260**; render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.15`** (id `sha256:0e763a85…`, **159 226 366 B**); no migration (17 / 55) |

### Limits

* **The reconciliation reads the toolbox, not the tool implementations.** A tool that exists but misbehaves is a different question; this
  item answers only whether a role may *ask* for what the platform holds.
* **A role may declare fewer tools than the surface holds.** That is allowed and not reported: a narrower role is a choice, not drift.
* **The read is a check, not a gate.** A mismatched contract is reported; the guardrail still refuses at run time, so a drift cannot
  become a capability by being unreported.

## WAVE-6.1 · Work Item `WI-0327` (validated 2026-12-14)

*Session*: `Stage-6-Wave-6.1` (fifth and last increment). *Tier*: **`Standard`** — a role identity, a route and its waits; no schema,
no package.

| Claim | Evidence |
| :--- | :--- |
| The platform has an identity to raise a request from | `PiqAgentRole.Platform`: no contract, no tools, no turn; the loop never drains it (the loop fact asserts *and never the platform*) |
| The route runs a turn | with the engine and loop on and the in-process bus, `POST /api/agents/execute` answers **200** with a `Completed` turn, its explanation text, evidence fingerprint and duration |
| Every refusal is named | platform-as-role **400**; engine or loop off **503** with the setting named; a refused turn **409** with its budget detail; a failed turn **502**; no record within the wait **504** naming the wait |
| The answer is awaited as a recorded fact | the route polls `IAgentTurnReader` by correlation rather than sharing a reply queue, so two concurrent callers cannot receive each other's answers |
| Authorization is unchanged | still `Agent.Execute`; the security suite's fact now asserts the loop-off **503** (the retired `501`), proving the capability gate passes |
| No credential, no tool in the envelope | the envelope carries no token and no tool name (`DEC-099`), and the platform role cannot be a recipient |
| Gates | Release **0/0**; unit **1119**; integration **260 → 262**; render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.16`** (id `sha256:6afb261b…`, **159 229 889 B**); no migration (17 / 55) |

### Limits

* **The wait is bounded by the turn timeout.** A slow model would answer after the route has given up; the turn is still recorded and the
  drawer still shows it.
* **One turn per request.** No batching and no streaming; a caller who needs many turns publishes them or waits.
* **A shared broker namespace is a real hazard.** Two hosts on the same prefix compete for the same queues; the test that runs a real turn
  uses the in-process bus for that reason.

## WAVE-6.2 · Work Item `WI-0328` (validated 2026-12-15)

*Session*: `Stage-6-Wave-6.2`. *Tier*: **`Standard`** — a store, a seam, an adapter and a scripted table; no EF migration, no package, no
engine contract change. *Decision*: `DEC-194`.

| Claim | Evidence |
| :--- | :--- |
| A turn is durable, not remembered | the fact writes an entry through one scope and reads it back through another: the answer text and identity come from the database, not from a record list |
| The row is typed and queryable | `agent_turns` (keyed by `TurnId`, indexed by correlation and by the instant), mapped in `PostgreSqlDbContext`; the reader orders by the instant and clamps to **100** |
| The engine keeps its contracts | `IAgentTurnAuditSink`/`IAgentTurnReader` unchanged; the host's adapter maps record ↔ entry and scopes each call |
| The schema has one authority | the DDL lives in the idempotent init script (PostgreSQL is scripted, not migrated) and was applied to the running store; `SELECT count(*)` on `agent_turns` answers |
| Nothing claims the old truth | the route's note and the drawer's absence now say the turns are kept in the search store |
| Gates | Release **0/0**; unit **1119** (unchanged); integration **262 → 263**; render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.17`** (id `sha256:fc8432cb…`, **159 234 467 B**); SQL Server still **17** migrations / **55** tables |

### Limits

* **The script must be applied to a store.** A fresh database gets the table from the init script; an existing one needs the script run
  (it is idempotent). That is a deployment step, stated in the script's usage comment, not a migration the app performs.
* **The store is not purged with an opportunity.** A ticker's erasure removes its artifacts and memory; the turn history is platform
  operational history and is not cascaded. That is a retention decision still owed.
* **No streaming read.** The drawer reads a bounded page; a year of turns would need paging, which nothing asks for yet.

## WAVE-6.3 · Work Item `WI-0329` (validated 2026-12-15)

*Session*: `Stage-6-Wave-6.3`. *Tier*: **`Significant`** — a schema change (**migration 18**), a store, a service and two routes.
*Decision*: `DEC-195`.

| Claim | Evidence |
| :--- | :--- |
| An applied set is durable and versioned | `ScoringWeightProfiles` (unique version, seven weights with explicit precision, indexed applied instant); **migration 18** on both stores — **56** tables / **18** migrations |
| The newest applied set is what scores | `OpportunityMetricsService` computes under `GetAsync().Active`; the composite's rationale names it, and the fresh-scorecard fact asserts `Weights MOIF-Wn` for the version just applied |
| Applying is reviewed, reading is a read | apply requires `Administration.Manage` (a portfolio manager is **403**), read requires `Opportunity.Read` |
| An invalid set is refused by the contract | seven weights summing to **0.9** answer **400** with `MoifWeightSet.Create`'s sentence; a version on record answers **409** |
| The baseline is named, not invented | before an application the read serves `MOIF-W1` with the reason; the fact asserts a `MOIF-W` version and a non-empty note |
| Gates | Release **0/0**; unit **1119** (unchanged); integration **263 → 266**; render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image **`piq/webapi:3.4.18`** (id `sha256:5e8e7a7f…`, **159 252 006 B**) |

### Limits

* **Apply takes the next version; it does not name one.** The sequence is the audit trail; an operator who needs a specific identifier gets it
  from the read.
* **The metrics read the active set on every score.** One extra read per scorecard; correct, and cheap while the scoring surface is small.
* **A calibration proposal is still a record, not an application.** Nothing applies a proposal automatically: the operator applies, which is the
  reviewed act `DEC-115` wanted.

## WAVE-6.4 · Work Items `WI-0330`, `WI-0331` (validated 2026-12-15)

*Session*: `Stage-6-Wave-6.4`. *Tier*: **records only** — no code, no schema, no package, no image. *Decision*: `DEC-196`.

| Claim | Evidence |
| :--- | :--- |
| The three missing architecture documents exist | `PIQ-01-Investment-Intelligence-LMP.md`, `PIQ-03-Solution-Architecture.md`, `PIQ-08-UI-Taxonomy-and-Workbench.md`, each naming its source `.docx`, its companions and its status table |
| Each is reconciled with what was built | every pillar, component, zone and taxonomy category is mapped to where it lives and marked delivered or `PROPOSED`; the papers' anticipations (portfolio model, automated discovery, a real model provider) are named as gaps |
| No fact is duplicated | the styling contract stays in `PIQ-08-UI-Styling-Standard.md`, the canonical model in `PIQ-05-…`, the plan in the backlog; each document points rather than restates |
| The `ML.NET` question is decided | `DEC-196`: not adopted now, with the three criteria that would reopen it; `WI-0149`/`WI-0322` close as **declined** |
| Gates | Release **0/0** (unchanged); unit **1119**, integration **266** (unchanged); render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; seam **7**; no migration (18 / 56); image unchanged at **`piq/webapi:3.4.18`** because nothing in the build changed |

### Limits

* **Derived documents, not the papers.** Each says what the paper says and where the solution put it; it does not restate the paper.
* **Status is as of this wave.** A capability named `PROPOSED` here may be delivered later; the backlog remains the authority, and the document
  points at it rather than holding a second, drifting plan.
* **`DECLINED` is not a deletion.** The `ML.NET` row stays in the register with its verdict and the decision that closed it.

## WAVE-6.5 · Work Item `WI-0332` (validated 2026-12-15)

*Session*: `Stage-6-Wave-6.5`. *Tier*: **`Standard`** — two presentation components and twelve call sites; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| A cell no longer repeats its header | **12** cells lost the label: `Dashboard` assumptions grid (2), `Opportunities` list (4, including the lifecycle and tracking cells), `WorkbenchMemory` search hits (1), `WorkbenchRisk` risks and chain (2), `WorkbenchScreening` (4) |
| The label is still there where it is the caption | header chips (`piq-detail-tags`, `piq-detail-facts`), scorecard tile groups (`Dashboard`, `WorkbenchScreening`, `WorkbenchThesis`), the gallery, and every `aria-label` — an accessible name is not visible text |
| The components decide, not each screen | `PiqScoreBadge`/`PiqStatusTag` take an optional `Label`; without one they render the value alone and keep a tooltip that names what is measured |
| The rule is measured, not asserted in prose | the render gate asserts that **no** `.piq-badge-label`/`.piq-status-label` sits inside a `.piq-table` cell: **admin 24/180**, **analyst 22/129**, both exit 0 |
| The rule is recorded | `PIQ-08-UI-Styling-Standard.md` §10a (header names the column, cell carries the value; the exceptions listed) |
| Gates | Release **0/0**; unit **1119**; integration **266** (unchanged); render **admin 24/180**, **analyst 22/129**; smoke **14**; image **`piq/webapi:3.4.19`** (id `sha256:1fcae49b…`, **159 252 939 B**); no migration (18 / 56) |

### Limits

* **The tooltip still names the measure.** A badge with no visible label keeps `title="Predictability: High"` for a pointer and a screen reader; the
  visible cell is the value alone.
* **The assertion covers `.piq-table`.** A future table that does not use the class is outside the measurement, which is why the styling standard names
  the class as the rule's carrier.
* **The gallery keeps its labels on purpose.** It exists to show the components, so a caption there is the content.

## WAVE-6.6 · Work Item `WI-0333` (validated 2026-12-15)

*Session*: `Stage-6-Wave-6.6`. *Tier*: **`Standard`** — one cell, one header, one icon style, one assertion; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| A row action is a look, not a sentence | the cell is a `.piq-icon-button` holding a hand-written eye `svg.piq-icon`; the visible text is empty |
| It stays accessible | `title` and `aria-label` read *Read the live scorecard for {symbol}*; the SVG is `aria-hidden` |
| The header drops the word *Live* | the column says **Scorecard**; *live* survives where it carries meaning — the accessible name and the section heading that explains the read |
| The gate proves it | the screening route asserts an icon-only cell whose `aria-label` starts *Read the live scorecard*: **admin 24/181**, **analyst 22/130**, both exit 0 |
| The action is unchanged | `InspectAsync(row)` still reads the scorecard for that row only; the page's one-read discipline is untouched |
| Gates | Release **0/0**; unit **1119**; integration **266**; smoke **14**; image **`piq/webapi:3.4.20`** (id `sha256:9a8dc372…`, **159 253 418 B**); no migration (18 / 56) |

### Limits

* **The icon is a familiar shape, not a label.** A reader who has never seen an eye must hover or use a screen reader; that is the trade the user asked
  for, and the `title` covers it.
* **The gate matches the action's `data-action`.** A future control that reuses the eye without that attribute is outside the assertion.

## WAVE-6.7 · Work Item `WI-0334` (validated 2026-12-15)

*Session*: `Stage-6-Wave-6.7`. *Tier*: **`Standard`** — one row header and one assertion; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| The cell is the ticker | the row header's visible text is `row.Symbol` alone (no space), and the `piq-muted` name element is gone |
| The name is the hover | the link carries `title="@row.CompanyName"`, and `aria-label="SYMBOL — Company"` for assistive technology |
| The column stops sizing to the longest name | the first column now measures the ticker, not *Taiwan Semiconductor Manufacturing Company Limited* |
| The gate proves it | the board route asserts the ticker cell has no space, a non-empty title, and no name element beside it: **admin 24/182**, **analyst 22/131**, both exit 0 |
| Links still work | the row header remains an `<a>` to the opportunity, with `data-role="board-ticker"` for the gate |
| Gates | Release **0/0**; unit **1119**; integration **266**; smoke **14**; image **`piq/webapi:3.4.21`** (id `sha256:c4d64bef…`, **159 252 302 B**); no migration (18 / 56) |

### Limits

* **A hover is not visible on touch.** A phone reader gets the ticker and the `aria-label`; the name is not printed. That is the trade the user asked for.
* **The gate selects the first ticker.** Every row uses the same markup, and the first row proves the shape; a row that diverged would need its own
  assertion.

## WAVE-6.8 · Work Item `WI-0335` (validated 2026-12-15)

*Session*: `Stage-6-Wave-6.8`. *Tier*: **`Standard`** — a service, two routes, client bindings and a board control; no schema, no package.
*Decision*: `DEC-197`.

| Claim | Evidence |
| :--- | :--- |
| The scope is the group, not a typed list | the plan and the run resolve the group''s membership at run time; no group means every tracked opportunity, `ArchivedAt == null` unless `includeArchived` |
| The plan writes nothing and states readiness | `GET /api/valuation/pass/plan` reads the assumptions per ticker and returns ready/skipped counts; the facts assert ready + skipped == targets |
| A ticker without inputs is skipped and named | the run records `skipped` with the readiness sentence; the fact asserts a detail on every item and assessed + skipped + failed == items |
| The pass reuses the existing writes | `IOpportunityMetricsService.AssessAsync` and `IValuationAssessmentService.RecordAsync(…, draft: null, author)` — no second write path |
| The board offers it | the **Assess** picker (*All tracked* + each group) and **Run** control, the plan/run sentence, and a reload; two render assertions prove the control and the picker |
| Guarded | plan `Opportunity.Read`; run `Opportunity.Update`; unknown group **404**; anonymous **401** |
| Gates | Release **0/0**; unit **1119**; integration **266 → 269**; render **admin 24/184**, **analyst 22/133**; smoke **14**; image **`piq/webapi:3.4.22`** (id `sha256:c3e6790f…`, **159 272 214 B**); no migration (18 / 56) |

### Limits

* **A skipped ticker stays skipped.** The pass does not author assumptions: the analyst still records them in the valuation panel, then runs the pass again.
* **Every ready ticker is assessed on every run.** Re-running re-records the assessments; that is deliberate (the assessment is a snapshot) but it means a
  run is not free at scale.
* **No run record of its own.** The assessments it writes carry the principal and instant; the pass itself is not stored as a row, so "which tickers did
  the last pass touch" is answered by the report a caller kept.

## WAVE-6.9 · Work Item `WI-0336` (validated 2026-12-15)

*Session*: `Stage-6-Wave-6.9`. *Tier*: **`Standard`** — one filter, one route parameter, one client call and one handler; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| The empty scope is the default scope | `?groupId=&includeArchived=false` answers **200** with the all-tracked plan; the client no longer sends an empty parameter |
| A malformed scope is the caller''s error | `?groupId=not-a-guid` answers **400** with *"''not-a-guid'' is not a ticker group identifier"* |
| A binding failure anywhere is a 400 | `PiqExceptionHandler` maps `BadHttpRequestException` to **400** with the binding detail; anything else falls through to the platform''s default **500** |
| The fault the lead saw cannot recur | the exact call (`GET /api/valuation/pass/plan?groupId=&includeArchived=false`) is the fact''s first assertion |
| Gates | Release **0/0**; unit **1119**; integration **269 → 270**; render **admin 24/184**, **analyst 22/133**; smoke **14**; image **`piq/webapi:3.4.23`** (id `sha256:fe56deff…`, **159 275 239 B**); no migration (18 / 56) |

### Limits

* **The handler reports the binding message as it is.** It is written for a developer; a friendlier sentence per parameter is a later refinement.
* **Only `BadHttpRequestException` is remapped.** A JSON body that cannot be deserialized may still surface as a 500 from another exception type; the
  fact covers the query case the lead hit.

## WAVE-6.10 · Work Item `WI-0337` (validated 2026-12-15)

*Session*: `Stage-6-Wave-6.10`. *Tier*: **`Standard`** — two predicates and a rationale; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| Readiness is the authored set | the plan now reads `inputs.Inputs`; a ticker with bars but no assumptions is `no-assumptions`, not `ready` |
| The pass states why it assessed | `new ValuationAssessmentDraft(PassRationale)` on every row it writes; the refusal *"Every assessment records why it was made"* can no longer occur |
| The plan and the run agree | the fact walks every target: a ready one is never skipped for missing assumptions or an unstated reason; a not-ready one is skipped with its reason |
| The live behaviour matches | the hosted run reports `AAPL assessed …`, five `skipped — no-assumptions`, `1 assessed, 5 skipped, 0 failed of 6` |
| Gates | Release **0/0**; unit **1119**; integration **270 → 271**; render **admin 24/184**, **analyst 22/133**; smoke **14**; image **`piq/webapi:3.4.24`** (id `sha256:255e775e…`, **159 275 040 B**); no migration (18 / 56) |

### Limits

* **A skipped ticker still has no valuation.** The fix makes the pass honest, not omniscient: AMZN, MSFT, NVDA, TSM and the smoke ticker genuinely have
  no authored assumptions, so their board cells stay absent until an analyst records them in the valuation panel.
* **The pass still does not record the composite for a skipped ticker.** The MOIF assessment needs no assumptions, so assessing it would fill part of the
  board; that is a behaviour change, offered as the next item rather than made here.

## WAVE-6.11 · Work Item `WI-0338` (validated 2026-12-15)

*Session*: `Stage-6-Wave-6.11`. *Tier*: **`Standard`** — a label, a guard and a style; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| The 400 the lead saw was the reason | reproduced against the live API: the same body with an empty `reason` answers `400` with *"Every version records why it exists…"* under `errors.reason`; the same body with a reason answers `201` |
| The field is visibly required | the label carries a `required` marker over the caution token; the placeholder says what to write |
| An empty reason never reaches the API | `SaveAsync` refuses it with the same sentence and returns before the call |
| The server is still the authority | the route's validation is unchanged; the client guard only anticipates it |
| The form's defaults are otherwise valid | a seed-default body with a reason and a DDM weight of 0.2 over a non-payer was accepted (201), so the reason was the only refusal |
| Gates | Release **0/0**; unit **1119**; integration **271**; render **admin 24/184**, **analyst 22/133**; smoke **14**; image **`piq/webapi:3.4.25`** (id `sha256:1decca1c…`, **159 276 664 B**); no migration (18 / 56) |

### Limits

* **The guard is client-side.** A caller posting directly still gets the server's 400, which is correct.
* **The reason is free text.** No minimum length beyond non-blank; a reviewer reads the sentence.

## WAVE-6.12 · Work Item `WI-0339` (validated 2026-12-15)

*Session*: `Stage-6-Wave-6.12`. *Tier*: **`Standard`** — one sentence and an assertion; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| The page says which save the pass needs | the valuation form's scope line names the valuation parameters as this form's record, the thesis as a separate one, and readiness as a property of a saved set |
| The thesis save is unchanged | it records the thesis; the pass still reports *no-assumptions* for a ticker whose parameters are not saved — proved by MSFT before its set was authored |
| The ticker fills once the set exists | MSFT after authoring: close **439.91**, DCF **167.36**, weighted **186.30**, maximum entry **149.04**, required change **−66.12%** |
| The gate sees the line | the board route asserts the scope line appears at most once |
| Gates | Release **0/0**; unit **1119**; integration **271**; render **admin 24/185**, **analyst 22/134**; smoke **14**; image **`piq/webapi:3.4.26`** (id `sha256:a064b889…`, **159 276 345 B**); no migration (18 / 56) |

### Limits

* **The two records stay separate by design.** A thesis statement is not a discount rate; merging the saves would hide which record a number belongs to.
* **The line is prose, not a gate.** A caller can still save either record in any order; the pass reports what is missing.

## WAVE-6.13 · Work Item `WI-0340` (validated 2026-12-15)

*Session*: `Stage-6-Wave-6.13`. *Tier*: **`Standard`** — three call sites and a formatter; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| The percentages are scaled once | the distances and the tier allocation render through `PercentCell` (served value + `%`); the margin still renders 0.2 as 20.00% through `Percent` |
| The index is a level, not a percentage | the RSI renders at one decimal, no sign and no scaling |
| The numbers now read as the record | AAPL: **5.94%** and **-47.44%** (served 5.9366 and -47.4427), index **83.3** (served 83.3179) |
| The gate catches a double scale | the board route asserts both distance formats and that each magnitude is ≤ 100; the first version of the assertion, misplaced in the opportunities block, failed and was moved to the board block |
| Gates | Release **0/0**; unit **1119**; integration **271**; render **admin 24/186**, **analyst 22/135**; smoke **14**; image **`piq/webapi:3.4.27`** (id `sha256:a1d2b371…`, **159 275 791 B**); no migration (18 / 56) |

### Limits

* **The line is still one sentence per row.** It is context by design (`D11`, "context, not a signal"); a reader who wants it out of the table would
  need the row moved into a disclosure, which is a presentation decision rather than a defect.
* **The magnitude bound is 100%.** A legitimate distance beyond that would fail the gate rather than pass silently — deliberate for a context line.

## WAVE-6.14 · Work Item `WI-0341` (validated 2026-12-16)

*Session*: `Stage-6-Wave-6.14`. *Tier*: **`Significant`** — a schema change (**migration 19**), a behaviour change in the pass and new markings.
*Decision*: `DEC-198`.

| Claim | Evidence |
| :--- | :--- |
| A ticker without a set is filled by the run | the plan now reports `withSet` / `needDefault`; the run records a provisional default before assessing. A ticker with any set is never overwritten |
| The default is the form's starting values | `ValuationPassService.PlatformDefaults()` — horizon 5, terminal 2.5%, margin 20%, DCF 0.4 / peers 0.4 / dividend 0.2, Bear/Base/Bull from the form's seeded draft, no peers; a unit fact proves the draft is a valid `ValuationAssumptionRules` submission |
| It is marked as a default | `IsPlatformDefault` column (**migration 19**, 56 tables / 19 migrations on both stores); reason says *"Platform provisional default … not a recommendation. Review and supersede."*; version model and client contracts carry the flag |
| The board and the panel say so | the board row shows a **default** mark and `isPlatformDefault`; the panel shows the provisional-default sentence |
| The mark follows the numbers | the board reads the set named on the assessment, so a superseded default stays marked until a new assessment runs under the analyst's set |
| The facts | **1 unit fact** (the defaults are a valid draft with the right reason); **1 integration fact**: a fresh ticker scoped to a group is planned as platform-default, run → provisional default recorded (version 1) and assessed or refused on the record; the assumption read says `IsPlatformDefault`; the board marks the row; an analyst set is 201 and supersedes (version 2, not default); after the next run the board mark is gone. Stale role tests (Platform enum) and the absence-note assertion were reconciled |
| Gates | Release **0/0**; unit **1119 → 1120**; integration **271 → 272**; render **admin 24/186**, **analyst 22/135**; smoke **14**; image **`piq/webapi:3.4.28`** (id `sha256:53df2b11…`, **159 285 901 B**); migration **19** (56 tables) on both stores |

### Limits

* **The default is the form's starting point, not a valuation view.** The reader must review and supersede it; the mark stays until the assessment runs under their set.
* **A hidden fixture ticker** (`SMOKE-ZZ`, hidden by WI-0265) is included in the all-tracked scope and gets a default; its assessment is then refused by the valuation method read (the record is hidden). Recorded rather than hidden.
* **No per-role default sets.** The same starting values apply to every ticker; an analyst's set is the way to differ.

## WAVE-6.15 · Work Item `WI-0342` (validated 2026-12-16)

*Session*: `Stage-6-Wave-6.15`. *Tier*: **`Standard`** — a scope filter and three sentences; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| Fixtures and unresolved rows are out of scope | the pass scopes by `OpportunityVisibility.Visible`: the `SMOKE-*` prefix, a symbol whose exchange never resolved (such as `UNKNOWN`), and a malformed symbol are excluded |
| They get no default and no assessment | the fact creates a `SMOKE-*` row and an exchange-cleared row; after a run neither is a plan target or a report item, and neither has an assumption set |
| The rule is stated where a reader meets it | the plan note and the report note carry `ExcludedNote`; the board note names the excluded rows |
| Visible tickers still work | the same fact runs the pass with the visible tracked tickers and they are assessed as before |
| Gates | Release **0/0**; unit **1120**; integration **272 → 273**; render **admin 24/186**, **analyst 22/135**; smoke **14**; image **`piq/webapi:3.4.29`** (id `sha256:db1e9524…`, **159 286 279 B**); no migration (19 / 56) |

### Limits

* **A group may still name a hidden ticker.** The visibility filter applies to the group scope too, so such a member is silently left out of a group
  pass; the membership editor does not offer hidden rows, but a direct API call could add one.
* **A leftover provisional default on the hidden fixture `SMOKE-ZZ`** was recorded by the earlier run (before this exclusion); the row is not shown and
  the pass no longer touches it. Removing it is a one-line data change awaiting the lead's word.

## WAVE-6.16 · Work Item `WI-0343` (validated 2026-12-16)

*Session*: `Stage-6-Wave-6.16`. *Tier*: **`Standard`** — a table row, an icon and its styles; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| The second line is gone | no `tr[data-context]` remains; a context row is emitted only when a `Review` or an `Absence` exists to show |
| One icon per row, no visible header | the last header cell is visually hidden text; every `tr[data-symbol]` carries `[data-role=board-technical]` |
| The sentence travels with the icon | `TechnicalSentence(row)` is the `title` and the `aria-label`; the formatting assertion still reads 50-session distance / 200-session distance / 14-session index at the same scales |
| It is reachable | the icon is focusable (`tabindex=0`) and has `role="img"` with the sentence as its name; the cell carries no text |
| Gates | Release **0/0**; unit **1120**; integration **273**; render **admin 24/186**, **analyst 22/135**; smoke **14**; image **`piq/webapi:3.4.30`** (id `sha256:3eed2731…`, **159 285 736 B**); no migration (19 / 56) |

### Limits

* **A hover tooltip does not open on touch.** The icon is focusable and its accessible name is the sentence, but a touch reader sees the ⓘ, not the text until they focus it (and a native `title` is not guaranteed to show on tap).
* **An absence row still appears** where a ticker has no assessment yet; it is the honest absence, not the technical line.

## WAVE-6.17 · Work Item `WI-0344` (validated 2026-12-16)

*Session*: `Stage-6-Wave-6.17`. *Tier*: **`Standard`** — two CSS rules and two render assertions; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| The button lines up with the control | measured on the board: the Run button's bottom is within 1.5px of the scope select's and its height within 1.5px; measured on the opportunity add form too |
| It applies wherever a cluster holds a field | the rule keys on `.piq-actions`/`.piq-sample-row` with `:has(> .piq-field)`, so the board, the opportunity add form and the thesis transition row are covered without naming each page (the valuation form's fields sit in their own rows, and the existing `.piq-thesis-editor` rule already aligned its rows) |
| The gate holds it | two expression assertions added; **admin 24/188**, **analyst 22/137**, both exit 0 |
| The rule is stated | `PIQ-08-UI-Styling-Standard.md` §10b |
| Gates | Release **0/0**; unit **1120**; integration **273**; smoke **14**; image **`piq/webapi:3.4.31`** (id `sha256:e76e712f…`, **159 286 453 B**); no migration (19 / 56) |

### Limits

* **`:has()` needs a modern browser.** The render browser supports it; an older engine would fall back to the centred alignment (misaligned, never broken).
* **The assertion measures one cluster per page.** The CSS rule is shared; a page that invents a new container outside these classes would need its own rule and assertion.

## WAVE-6.18 · Work Item `WI-0345` (validated 2026-12-16)

*Session*: `Stage-6-Wave-6.18`. *Tier*: **`Standard`** — one cell and one assertion; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| The cell no longer repeats its column | the **Workbench** column's link reads **Thesis**; the gate asserts every `.piq-table` link to `workbench/thesis` says exactly *Thesis* |
| It is only the table cell that changed | the standalone *Thesis workbench* buttons (dashboard header, thesis map, risk workbench) still name the destination, because no column header does |
| Gates | Release **0/0**; unit **1120**; integration **273**; render **admin 24/189**, **analyst 22/138**; smoke **14**; image **`piq/webapi:3.4.32`** (id `sha256:6d2a9d18…`, **159 286 509 B**); no migration (19 / 56) |

### Limits

* **The gate looks at `.piq-table` links.** A future table naming the workbench differently in a non-table link is outside it.

## WAVE-6.19 · Work Item `WI-0346` (validated 2026-12-16)

*Session*: `Stage-6-Wave-6.19`. *Tier*: **`Standard`** — a constructor's inputs and one integration fact; no schema, no package.

| Claim | Evidence |
| :--- | :--- |
| A first add is recorded, not refused | a profile payload for an unrecorded symbol creates the opportunity and writes the identity; the new fact asserts at least one canonical row was written |
| The cause was the pre-filled identity | live log of the 422 shows *Created canonical opportunity 5c46eba0… for symbol 'MCD'* and the catalogued artifact before the refusal; the DB holds MCD with an identity and 0 bars |
| Other ingestion counts are unchanged | `ConnectorIngestionTests` (5 facts) passes, including inserted/updated counts and re-delivery writes nothing |
| Gates | Release **0/0**; unit **1120**; integration **273 → 274**; render **admin 24/189**, **analyst 22/138**; smoke **14**; image **`piq/webapi:3.4.33`** (id `sha256:1a880220…`, **159 286 524 B**); no migration (19 / 56) |

### Limits

* **MCD is left half-recorded** by the failed request. Retrying answers *already tracked*; backfill is refused by the provider's monthly refresh quota (100 calls; 544 recorded; renews 2027-01-01). Removing the incomplete row is a destructive action awaiting sign-off, after which the fixed add records the 90-day series.
* **The route success path still has no network-free integration test.** The onboarding route needs a live market-data provider; the ingestion fact covers the defect, and the live log plus DB row cover the symptom.

## WAVE-6.20 · Work Item `WI-0347` (validated 2026-12-16)

*Session*: `Stage-6-Wave-6.20`. *Tier*: **`Significant`** — onboarding changes from best-effort to all-or-nothing; a new outcome and error status. *Decision*:
`DEC-199`.

| Claim | Evidence |
| :--- | :--- |
| A retry never finds a half-recorded ticker | both provider answers are read before any write; any failure after the identity is written discards the new opportunity. Integration fact: a valid profile plus a series payload that fails ingestion leaves **no** row |
| A provider failure is an error, not a warning | `OnboardingOutcome.NotRecorded` → **502**, title *"The ticker was not added"*, detail says what failed and *"Nothing was kept; try again."* The client classifies 5xx as **Error**; an unresolvable symbol stays 422 (warning) because that is the caller's input |
| A complete add still works | integration fact: a profile and a one-session series create the ticker, write the identity fields (NASDAQ, Technology) and record **1** bar |
| The MCD row is cleaned up | opportunity `5c46eba0…`, its failed ingestion run `af079d8a…` and its record were deleted; no `MCD` row remains; its raw payload in the content catalog is the only internal artifact left (no SQL row, no search document) |
| Gates | Release **0/0**; unit **1120**; integration **274 → 276**; render **admin 24/189**, **analyst 22/138**; smoke **14**; image **`piq/webapi:3.4.34`** (id `sha256:95836f17…`, **159 287 209 B**); no migration (19 / 56) |

### Limits

* **No session within 90 days means no add.** A brand-new ticker whose provider returns no session is refused and rolled back until it has one — the cost of no partial rows.
* **A cleanup failure is logged, not retried.** If the discard itself fails (database or catalog error), the original refusal is still returned and an error is logged; the row could remain until noticed.
* **MCD's raw payload artifact** remains in the Edam content catalog; it is not visible to any reader and was left rather than reaching into the catalog's internals.
* **The onboarding route success path still has no network-free HTTP test.** The service facts cover the flow against the real ingestion and stores; the route's 502 mapping is covered by code review and the client's status-based diagnostics.

## WAVE-6.21 · Work Item `WI-0348` (validated 2026-12-16)

*Session*: `Stage-6-Wave-6.21`. *Tier*: **`Standard`** — a returned trace record, a detail sentence and assertions; no schema, no package. *Decision*:
`DEC-200`.

| Claim | Evidence |
| :--- | :--- |
| The failure detail names the rollback | `Rolled back: the new opportunity {id} and its identity were removed; N search document(s) and M artifact(s) were removed; … no ticker was kept` |
| The trace tells the truth | counts come from `DiscardNewOpportunityAsync`'s `IngestionRollback`; branches retained or an artifact-purge failure are stated; nothing written says *no rollback was needed*; a failed rollback says so and logs an error |
| The server log agrees | `Discarded opportunity … {SearchRemoved} search document(s) removed, {ArtifactsRemoved} artifact(s) removed, {BranchesRetained} catalog branch(es) retained` |
| The gate | the failed-series integration fact asserts *"Rolled back:"*, *"and its identity were removed"*, *"no ticker was kept"*; unit **1120**, integration **276**, render **admin 24/189**, **analyst 22/138**, smoke **14** |
| Release | **0/0**; image **`piq/webapi:3.4.35`** (id `sha256:f6914546…`, **159 292 407 B**); no migration (19 / 56) |

### Limits

* **The trace is in the `detail` line.** The diagnostics entry shows it as *Detail*; there is still no per-rollback event row in the diagnostics drawer.
* **The raw artifact purge is reported, not guaranteed.** A catalog failure is stated in the detail and logged, but the row is still removed.
