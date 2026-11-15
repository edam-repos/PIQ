# PIQ Validation Index

*Authoritative record of validation evidence per work item. Referenced by the backlog and handoff.*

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
