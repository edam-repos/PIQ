# PIQ Decisions Log

Architecture and delivery decisions that constrain future work. One entry per decision; superseded
entries stay in place with an explicit status.

---

## DEC-001 · Security abstractions live in `PIQ.Domain/Interfaces`

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.1` (`WI-0003`) |
| **Status** | Accepted |
| **Authority** | `AGENTS.md` §8 (architecture integrity), `docs/project-specifications.md` §3.1 |

**Context.** `backlog-index.md` `WI-0003` says to implement the security interfaces "in
`PIQ.Infrastructure.Security`", while `project-specifications.md` §3.1 places provider abstractions in
`PIQ.Domain/Interfaces` (e.g. `IMarketDataProvider`, `IFinancialDataProvider`).

**Decision.** Contracts (`ISecurityProvider`, `IAuthenticationProvider`, `IAuthorizationProvider`,
`IAgentSecurityProvider`, `IDevelopmentTokenIssuer`) live in `src/PIQ.Domain/Interfaces`; the
implementation (`DefaultSecurityProvider`, options, DI) lives in `src/PIQ.Infrastructure/Security`.

**Consequences.** The dependency rule `WebAPI → Infrastructure → Domain` holds and application code never
references the implementation. Deviation from the literal `WI-0003` wording is recorded here and in
`docs/architecture/PIQ-06-Security-Connector.md` §8.

---

## DEC-002 · `PIQ.slnx` is the canonical solution file

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.1` (`WI-0001`) |
| **Status** | Accepted |
| **Authority** | Explicit human direction (Level 1) |

**Context.** The repository already contained an empty `PIQ.slnx` (.NET 10 SLNX format) while every
documented CLI command referenced `PIQ.sln`.

**Decision.** Keep `PIQ.slnx`, add all project libraries to it, and update every CLI reference in
`docs/project-specifications.md` to `PIQ.slnx`. No parallel `PIQ.sln` is maintained.

---

## DEC-003 · Solution-wide build baseline in `Directory.Build.props`

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.1` (`WI-0001`) |
| **Status** | Accepted |
| **Authority** | `docs/project-specifications.md` §2.1, `AGENTS.md` §9 (DoD) |

**Decision.** `Directory.Build.props` sets `net10.0`, `LangVersion 13.0`, `Nullable enable`,
`ImplicitUsings enable` and `TreatWarningsAsErrors true` for every project under `src/` and `tests/`.

**Consequences.** The Definition-of-Done "zero warnings" gate is enforced by the compiler rather than
by review. Any new warning fails the build and must be fixed, not suppressed.

---

## DEC-004 · Configuration is consumed through bound options at resolution time

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.1` (`WI-0004`) |
| **Status** | Accepted |

**Context.** The first implementation read `Authentication:LocalDevelopment` via
`configuration.GetSection(...).Get<>()` during service registration. Integration tests that supplied
configuration through the web-host factory produced 401 responses because the bearer handler captured an
earlier configuration value than the token issuer did.

**Decision.** JWT validation parameters and development-token settings are configured through
`IOptions<T>` / `AddOptions<JwtBearerOptions>(scheme).Configure<...>` so resolution happens after all host
configuration sources are composed. Scheme selection also resolves options from `HttpContext.RequestServices`.

**Consequences.** Environment variables, test overrides and future secret stores take effect. This is
verified by `PIQ.IntegrationTests.Security.SecurityPipelineTests`.

---

## DEC-005 · Agent "scope restrictions" expressed as capability sets plus tenant binding

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.1` (`WI-0003`) |
| **Status** | Accepted (revisit with `WI-0043`) |

**Context.** PIQ 06 §3.4 lists *scope restrictions* as an agent identity attribute but does not define a
resource-scope schema, and the opportunity repository (WAVE-1.3) does not exist yet.

**Decision.** Phase 1 expresses agent scope as granted/denied capabilities plus tenant binding. No
resource-level ACL schema is invented.

**Consequences.** Fine-grained scoping (per opportunity, portfolio or sector) is deferred to `WI-0043`.

---

## DEC-006 · Keyless PIQ 05 entities receive shadow surrogate keys

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.1` (`WI-0005`) |
| **Status** | Accepted (human sign-off obtained before implementation) |
| **Authority** | PIQ 05 (Level 3), `AGENTS.md` §2.5 / §9 (canonical model alignment) |

**Context.** PIQ 05 assigns identifiers to only four contracts — `OpportunityItem.OpportunityId`,
`FinancialPeriod.FinancialPeriodId`, `InvestmentThesis.ThesisId`, `KnowledgeArtifact.ArtifactId` — and one
natural key (`OptionContract.ContractId`). Every other canonical contract (`TradeBar`, `NewsItem`,
`CorporateEvent`, `ConsensusPeriod`, `PerformanceRecord`, `ExpectationRecord`, `SegmentPerformance`,
`EarningsIntelligence`, `MarketStatistics`, plus the owned profile sub-entities) has no identifier, so
relational mapping requires a key. `WI-0002` delivered the contracts as a 100%-aligned projection of PIQ 05.

**Options considered.** (a) shadow surrogate keys with the contracts untouched, (b) an explicit `Guid Id` on
every keyless entity, (c) composite natural keys only.

**Decision.** Option (a). EF Core shadow keys (`uniqueidentifier` primary keys generated by
`newsequentialid()`) and shadow foreign keys are configured in `Configuration` classes and never appear in
the canonical contracts. Natural business identities are enforced where PIQ 05 defines them (9 unique
indexes, e.g. `(OpportunityId, TradingDate)`).

**Consequences.** PIQ 05 and the `WI-0002` alignment test remain byte-identical, which keeps the canonical
model the single source of truth. Shadow keys are queryable through EF but are not part of the published
contracts, so future migrations can re-key a table without a domain-model change. Composite natural keys
were rejected because `NewsItem` and `CorporateEvent` have no stable identifying field pair.

Verified by `SqlServerModelTests.CanonicalContracts_RemainFreeOfSurrogateKeys`.

---

## DEC-007 · `InvariantGlobalization` removed from `Directory.Build.props`

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.1` (`WI-0006`) |
| **Status** | Accepted |
| **Authority** | `AGENTS.md` §9 (Development Gate: EF Core migrations verified) |

**Context.** `WI-0001` added `InvariantGlobalization=true` to `Directory.Build.props` as a hardening
default. It broke the EF Core toolchain: `dotnet ef migrations remove` failed with
`Globalization Invariant Mode is not supported`, which would also block migration scaffolding in CI.

**Decision.** Remove the property. Globalization invariance is not a PIQ requirement, and the EF Core
migration tooling must remain usable.

**Consequences.** Culture-sensitive formatting is available. `TreatWarningsAsErrors`, nullable enforcement
and the `net10.0`/C# 13 baseline are unchanged.

---

## DEC-008 · The PostgreSQL search schema is a versioned SQL script, not EF migrations

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.1` (`WI-0007`, `WI-0008`) |
| **Status** | Accepted |
| **Authority** | `docs/project-specifications.md` §8.2 (documents `psql -f init_postgres_tsvector.sql`) |

**Context.** The search schema depends on constructs that EF Core migrations model poorly or not at all: a
`tsvector` **generated always … stored** column, GIN indexes with a chosen opclass (`jsonb_path_ops`), CHECK
constraints on `jsonb_typeof`, and a `ts_rank`/`ts_headline` SQL function. `project-specifications.md` §8.2
already prescribes a `psql` script for this database.

**Decision.** Keep `src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql` as the single
source of truth for the PostgreSQL schema. It must stay **idempotent** (`CREATE … IF NOT EXISTS`,
`CREATE OR REPLACE`, and explicit `DROP FUNCTION IF EXISTS` when a signature changes) so re-running it is a
safe upgrade. EF Core is used only for querying, never for creating this schema.

**Consequences.** SQL Server keeps `__EFMigrationsHistory`; PostgreSQL has no migration ledger and relies on
script idempotency. Any destructive change must be an explicit, reviewed statement — the script must never
silently drop or truncate data.

---

## DEC-009 · Local PostgreSQL runs in a dedicated `piq-postgres` container

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.1` (`WI-0007`) |
| **Status** | Accepted (human sign-off: option A) |
| **Authority** | Explicit human direction (Level 1) |

**Context.** No PostgreSQL server is installed on the development machine. Docker was available with two
existing stopped PostgreSQL containers, including `edam-postgres` (`postgres:17-alpine`, database/role
`edam`), which belongs to another project and whose superuser role name would have forced the PIQ connection
string to deviate from `project-specifications.md` §4.2 (`Username=postgres`).

**Decision.** Run a dedicated container: `postgres:17-alpine`, host port 5432, `POSTGRES_DB=piq_digital_memory`,
`POSTGRES_USER=postgres`, named volume `piq_pgdata`, `--restart unless-stopped`. The development password is
recorded only in `appsettings.Development.json`; `appsettings.json` keeps the documented template.

**Consequences.** The local connection string matches the specification exactly, PIQ data is isolated from
the Edam catalog instance, and the data volume survives container restarts. Only one PostgreSQL container can
bind port 5432, so `edam-postgres` and `aletheia-postgres` must stay stopped while PIQ's container runs.
Integration tests fail with an actionable message (`docker start piq-postgres`) when it is not running.

---

## DEC-010 · `Edam.Data.Catalog` is consumed through its contracts and provider, not its DI root

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.1` (`WI-0009`) |
| **Status** | Accepted |
| **Authority** | `AGENTS.md` §9 (zero-warning gate), `AGENTS.md` §4 (dependency approval) |

**Context.** `WI-0009` asks PIQ to reference `../Edam/src/Edam.Data.Catalog`. That folder contains several
projects. Referencing `Edam.Data.Catalog.DependencyInjection` seemed natural (it is Edam's single composition
root), but it transitively pulls `Edam.Data.CatalogModel` and `Edam.Data.CatalogServiceClient`, which produce
**128 compiler warnings** (`CatalogTreeBuilder`, `CatalogBaseClient`, `Edam.System.Security.Encryptor`, …).
Those warnings are compiled by the same build invocation, so `dotnet build PIQ.slnx -warnaserror` failed with
2 errors — an upstream-code problem that PIQ cannot fix without editing another repository.

**Decision.** Reference `Edam.Data.Catalog.Contracts` (the interfaces and value records) and
`Edam.Data.Catalog.FileSystem` (the durable offline provider). Both compile with **zero warnings**. PIQ
composes them in `AddPiqContentCatalog`, which is exactly what Edam's own DI root does internally
(`new FileSystemCatalogStore(root)` / `new FileSystemContentStore(root)`), so no behaviour is lost.

**Consequences.** PIQ keeps its zero-warning gate intact and depends only on the pure contract + one provider,
with no legacy EF model in the dependency graph. Additional back-ends (MS-SQL, PostgreSQL, HTTP service) are a
project reference plus one registration arm; those projects are warning-clean and can be added without
renegotiating this decision. The trade-off is that PIQ maintains ~20 lines of provider selection that Edam's
DI root would otherwise own.

---

## DEC-011 · Configuration is resolved at resolution time for every persistence store

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.1` (`WI-0009`) |
| **Status** | Accepted (extends `DEC-004`) |

**Context.** `AddPiqSqlServerPersistence`, `AddPiqPostgreSqlSearch` and `AddPiqContentCatalog` originally read
their settings from `IConfiguration` **at registration**. The integration host composes its in-memory
configuration after registration, so `PIQ:Content:Root` was ignored and the catalog test wrote into the
developer's real catalog root (`%LOCALAPPDATA%\PIQ\catalog`) instead of the test root. The same latent defect
affected both database connection strings — they only worked because `appsettings.Development.json` happened
to hold the right values.

**Decision.** All three registration methods resolve configuration when the context/service is **built**
(`AddDbContext((serviceProvider, options) => …)` and factory delegates), never when it is registered. Missing
settings still fail loudly, but at first resolution instead of at startup.

**Consequences.** Test hosts, environment variables and future secret stores take effect regardless of the
order in which configuration sources are composed — the rule `DEC-004` established for JWT now holds for
persistence too. The integration host sets `PIQ:Content:Root` to a temp directory, and the developer's default
catalog root stays untouched.

---

## DEC-012 · One Compose solution group replaces the standalone `piq-postgres` container

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.7` (`WI-0046`) |
| **Status** | Accepted — supersedes the container mechanics of `DEC-009` |
| **Authority** | Human direction (dedicated environment group) |

**Context.** `DEC-009` provisioned a single container (`piq-postgres`) with a bare `docker run`. More
infrastructure is coming — a catalog database today, service hosts and workers later — and hand-run containers
cannot express ordering, healthchecks, networks or a reproducible reset.

**Decision.** A `compose.yaml` at the repository root defines the PIQ **solution group** on one `piq` network:
`postgres` (PostgreSQL 17, adopting the existing `piq_pgdata` volume) and `catalog-mssql` (SQL Server 2025 on
host port **1434**, volume `piq_catalog_mssql`, SA password from a gitignored `.env`). The standalone container
is retired; `docker compose up -d` becomes the only supported start command.

**Consequences.** The environment is reproducible from one command and grows by adding services instead of by
remembering command lines. Port 1434 keeps the host SQL Server 2025 instance on 1433 (which holds
`PIQ_SystemOfRecord`) untouched. `aletheia-postgres` and `edam-postgres` must still stay stopped: a Compose
network does not remove the port-5432 collision.

---

## DEC-013 · The relational catalog uses Edam's MSSQL provider exactly as shipped

| Field | Value |
| :--- | :--- |
| **Date** | 2026-11-14 |
| **Wave** | `WAVE-1.7` (`WI-0047`) |
| **Status** | Accepted (supersedes the draft `Catalog`-schema variants of this decision — neither was implemented) |
| **Authority** | Human direction (isolate the database, keep vendor naming) |

**Context.** Edam's `Edam.Data.Catalog.MsSql` provider hardcodes its vocabulary in literal SQL — `dbo.edam_container`,
`edam_item`, `edam_item_data`, `edam_content`, `edam_content_type` in `MsSqlSchema.Batches` and in both stores.
Making that configurable would mean editing another repository (`MsSqlCatalogNaming`, a naming-aware DDL factory and
~21 rewritten statements) to buy cosmetics. An earlier draft proposed instead that PIQ implement
`ICatalogStore`/`IContentStore` itself over an EF `CatalogDbContext`. Both routes were re-examined against the real
requirement: *get the catalog out of the host file system and into a dedicated database*.

**Decision.** Use the provider as shipped. The catalog lives in its own database, `PIQ_Catalog`, on the
`catalog-mssql` service of the Compose group, and Edam's tables keep their `dbo.edam_*` names. `PIQ_SystemOfRecord`
stays in a **separate database on a separate instance**, so the vendor prefix has no collision scope and no
audience outside this one database. PIQ owns no catalog schema, no catalog migration, and no fork.

**Verification (2026-11-14).** Referencing `Edam.Data.Catalog.MsSql` from `PIQ.Infrastructure` keeps
`dotnet build PIQ.slnx -c Release -warnaserror` at **0 warnings / 0 errors**; the reference was then removed
pending `WI-0047` because adding it is a code change without an executed work item.

**Consequences.** Zero maintenance surface for catalog persistence, and future Edam upgrades apply unchanged —
the schema and the provider evolve together. The accepted cost is vendor naming inside `PIQ_Catalog`
(`dbo.edam_item`, …) and a dependency on Edam's lazy `EnsureSchemaAsync` for schema creation. If the naming ever
matters, it becomes a cosmetic rename migration in one isolated database with no callers to touch:
`IContentCatalog` is the only surface PIQ code knows.

**Watch item.** PIQ resolves `Microsoft.Data.SqlClient` **6.1.7** (through EF Core 10) while the Edam project pins
5.1.6, so NuGet unifies upward at runtime. SqlClient 6 encrypts by default, therefore the container DSN must carry
`TrustServerCertificate=True` (and `Encrypt=False` if the certificate is not trusted) or connections fail.

---

## DEC-014 · Edam providers are patched in place for streaming I/O

**Date.** 2026-11-14 · **Status.** Accepted · **Supersedes.** The "exactly as shipped" clause of `DEC-013` for the
two content providers only.

**Context.** `WAVE-1.8`/`WAVE-1.9` review found both content providers materialising whole artifacts in memory:
`FileSystemContentStore` copied into a `MemoryStream` and called `File.WriteAllBytes` (writes) or
`File.ReadAllBytes` (reads); `MsSqlContentStore` copied into a `MemoryStream` and passed `ToArray()` as a
parameter. PIQ's own single-pass hashing (`WI-0049`) removed one copy; the provider copy remained, so the ceiling
on artifact size was Edam's, not PIQ's.

While preparing the fix, the premise of `PIN-001` proved **wrong**: `ICatalogItem.DeleteItem` and
`ICatalogItemData.DeleteData/DeleteItemData` exist on the contract and the file-system store implements all three,
so the purge asymmetry was a PIQ adapter defect, not a provider gap. It was corrected inside PIQ (`WI-0054`) with
no upstream change.

**Decision.** Edam is consumed as shipped **except** where a functional defect blocks PIQ — here, whole-payload
buffering. Such exceptions are (a) minimal, (b) recorded here with the exact files, (c) verified by building the
affected Edam projects at 0 errors and by PIQ tests exercising real payload sizes. Cosmetic differences (naming,
schema prefixes) are still **not** grounds for patching — that distinction is what `DEC-013` protects.

**Changes made (`../Edam/src/Edam.Data.Catalog`).**

| File | Change |
| :--- | :--- |
| `Edam.Data.Catalog.FileSystem/FileSystemContentStore.cs` | `WriteAsync` streams into a `FileStream`; `OpenReadAsync` returns the file with `FileShare.ReadWrite \| FileShare.Delete` instead of a buffered `MemoryStream` |
| `Edam.Data.Catalog.MsSql/MsSqlContentStore.cs` | `@body` is a `SqlParameter(SqlDbType.VarBinary, -1)` fed the caller's stream; `OpenReadAsync` uses `CommandBehavior.SequentialAccess` and hands back an `MsSqlContentStream` |
| `Edam.Data.Catalog.MsSql/MsSqlContentStream.cs` *(new)* | Forward-only stream that owns the reader, command and connection and disposes all three — the payload is never materialised as `byte[]` |
| `Edam.Data.Catalog.Conformance/CatalogScenario.cs` | reads the opened stream generically (`ReadAll`) instead of casting it to `MemoryStream` |
| `Edam.Data.Catalog.DependencyInjection/CatalogServices.cs` | `ParseTarget` no longer lets `Enum.TryParse` capture the literal `"unknown"`; unrecognised targets reach the documented `PostgreSql` default |
| `Edam.Data.Catalog.Tests/Edam.Data.Catalog.Tests.csproj` | `MSTest` 4.0.2 + `EnableMSTestRunner` + `OutputType=Exe` — the VSTest testhost cannot start here (`WI-0057`) |
| `Edam.Data.Catalog.Tests/TestPaths.cs` *(new)* | scratch directories fall back to the test output folder when the OS temp path is refused |
| `Edam.Data.Catalog.Tests/FileSystemCatalogStoreTests.cs` | same generic read; scratch dirs via `TestPaths` |

`FileShare.Delete` preserves the previous semantics: a payload may be deleted while it is being read (the handle
keeps the bytes readable until it closes). Without it, streaming reads broke delete-on-Windows — observed and fixed
during validation.

**Verification.** `Edam.Data.Catalog.FileSystem` and `Edam.Data.Catalog.MsSql` build 0 warnings / 0 errors; PIQ
suite **101 passed** (76 unit + 25 integration) with an 8 MB artifact streamed both ways through `PIQ_Catalog` and a
1 MB forward-only read stream; Release gate 0/0. The Edam catalog suite runs green — **12 total, 12 passed, 0
failed** — via the MTP runner (`dotnet run --project src/Edam.Data.Catalog/Edam.Data.Catalog.Tests`), after fixing
three genuine defects it exposed: nine fixtures that wrote scratch directories into an unwritable temp path, two
`(MemoryStream)` casts that streaming reads invalidated, and `ParseTarget("unknown")` returning `Unknown` instead
of the documented default.

**Consequences.** The artifact ceiling is now the disk/`varbinary(max)` capacity rather than available memory, in
both directions. Future Edam upgrades must re-apply these four edits or take them upstream. `dotnet test` on the
Edam catalog test project now prints an actionable "opt in to the new dotnet test experience" message instead of
crashing the host; use `dotnet run --project …` there.

### DEC-015 — Development secrets live in `.env`, never in committed JSON

*Date*: 2026-11-14 · *Status*: Accepted

**Context.** `src/PIQ.WebAPI/appsettings.Development.json` carried the PostgreSQL and catalogue SA passwords, the
local JWT signing key and the development application token. `.env` — already read by the compose group and already
git-ignored — held the same database passwords, so each secret lived in two places and one of them was versioned.

**Decision.** A tracked JSON file names a secret but never contains it: the value is a `${NAME}` placeholder.
`EnvironmentPlaceholders` resolves placeholders from the process environment and registers the results as the
highest-precedence configuration source, so a shell export or a CI secret always wins. `DotEnvFile` loads the nearest
`.env` walking up from the working directory at startup and never overwrites a variable that is already set.
`.env.example` documents the shape with placeholders only.

**Rationale.** One owner per secret; the compose group and the API read the same value; a missing variable throws
with the variable name instead of connecting with an empty password; and the repository can carry a version-control
baseline with no credentials in its history.

**Consequences.** `dotnet run` and the integration tests need either `.env` or the variables exported beforehand.
`appsettings.json` keeps non-functional placeholders for Production, where the environment supplies real values.
Rotating a development password is a one-file edit plus `docker compose up -d`.

### DEC-016 — No credential is compiled into the assembly

*Date*: 2026-11-14 · *Status*: Accepted (on explicit human sign-off to clear `DefaultSecurityOptions`)

**Context.** `DefaultSecurityOptions` carried a literal application token and a `DefaultSecurityUser.BuiltIn` list with
`analyst`/`pm`/`admin` and their passwords. Any clone therefore started with working gateway and identity credentials
that no configuration file mentioned: invisible to `.env` (`DEC-015`), identical on every machine, and impossible to
rotate without a rebuild.

**Decision.** `DefaultSecurityOptions.ApplicationToken` defaults to `string.Empty` and `DefaultSecurityUser.Defaults`
is gone; `DefaultSecurityProvider.ResolveUsers` returns only configured users. `AddPiqDefaultSecurity` validates the
options with `ValidateOnStart`, failing with a message that names `PIQ_LOCAL_DEV_APPLICATION_TOKEN` (gateway) or
`PIQ:Security:Default:Users` (identities). Development values live in `appsettings.Development.json` as `${NAME}`
placeholders, resolved from the git-ignored `.env`.

**Rationale.** A missing secret must stop the process, not silently authenticate; the shipped defaults were the last
place where a credential and the code that reads it lived together. The rule is now uniform: tracked files name
secrets, `.env` or the environment owns them, secrets stores own them in production.

**Consequences.** A fresh clone without `.env` refuses to start — deliberately, and with an actionable message;
`.env.example` is the setup contract. The integration suite supplies its own two identities in memory, so it neither
depends on nor mutates a developer's `.env`. Production stays as `DEC-015` describes.

### DEC-017 — Entra ID runs against a mocked issuer; no real tenant in development or testing

*Date*: 2026-11-14 · *Status*: Accepted (direct human direction)

**Context.** The `PIQ.EntraId` JWT scheme was registered but never authenticated anything: no tenant, no authority
discovery, no audience. The Entra half of the pipeline — issuer-based scheme routing, signature validation, capability
authorization — was consequently unverified, and the backlog carried "tenant onboarding" as a standing environment
task that blocked nothing but promised everything.

**Decision.** Development and testing authenticate through a mocked Entra issuer: `MockEntraWebApplicationFactory`
enables the scheme against a local symmetric key, clears `Authority`/`MetadataAddress` so no discovery call is made,
and mints tokens under a distinct issuer. `EntraIdPipelineTests` proves 200 / 403 / 401 and capability extraction.
`WI-0041`–`WI-0043` stay provider-neutral and unblocked. Entra ID tenant onboarding is **deferred and un-scheduled** —
it will be raised as its own work item if and when an accountable human provisions a tenant.

**Rationale.** Verifying the provider-neutral pipeline does not require a tenant; pretending we will onboard one soon
was worse than recording that we will not. Mocking at the scheme boundary exercises the real routing and authorization
code (only the token issuer is substituted) without network stubs inside the security pipeline.

**Consequences.** Production SSO remains unverified, and the risk register says so explicitly (`current-handoff.md`
§6). A real tenant means: register the app, set `Authentication:EntraId:Authority`/`Audience`, and replace the mock
factory with a tenant-backed configuration in the onboarding work item.

---

**Addendum (2026-11-14, `WI-0065`).** Edam also carries a root `global.json` opting in to the .NET 10 test runner
(`{"test": {"runner": "Microsoft.Testing.Platform"}}`). Without it the SDK refuses `dotnet test` for any MTP project
("Testing with VSTest target is no longer supported…"), so it belongs with the MTP move in `WI-0057` rather than being
a PIQ-side workaround. It is the ninth in-place Edam edit and must survive the same future re-apply.
### DEC-018 — Architecture-document coverage is scheduled, not aspirational

*Date*: 2026-11-14 · *Status*: Accepted

**Context.** `docs/architecture/` holds five documents against nine source specifications. PIQ 01, PIQ 03 and PIQ 08
have no architecture Markdown, and the `requirements/` tree named in the earlier `AGENTS.md` structure does not exist.
Nothing was broken by that, but `AGENTS.md` §6 step 1 ("check roadmap…") and §10 ("document discovery") implied a
completeness the repository did not have, and a newcomer could not tell "not written yet" from "lost".

**Decision.** Architecture Markdown is written **when a wave consumes it**, which is what `AGENTS.md` §10 rule 3
already says; this decision makes the schedule explicit:

| Document | State | Written when |
| :--- | :--- | :--- |
| `PIQ-02-Content-Catalog.md`, `PIQ-02-Search-Metadata-Engine.md` | present | — |
| `PIQ-04-Container-Environment.md` | present | — |
| `PIQ-05-Canonical-Data-Model.md` | present | — |
| `PIQ-06-Security-Connector.md` | present | — |
| `PIQ-07-Data-Gathering-Framework.md` | present (`WI-0066`) | before `WAVE-1.2` builds connectors |
| `PIQ-01` Lifecycle Platform | `WI-0067` (`PROPOSED`) | before `WAVE-1.3` (thesis engine) |
| `PIQ-03` Solution Architecture | `WI-0067` (`PROPOSED`) | before the first cross-layer change in `WAVE-1.5` |
| `PIQ-08` UI Taxonomy & Workbench | `WI-0067` (`PROPOSED`) | before `WAVE-1.6` (workbenches) |
| `requirements/…` | not planned | requirements trace through backlog items to PIQ 00–08; a separate tree would duplicate them |

**Rationale.** A document written before its wave is a guess that the wave then contradicts; a document written by the
wave is a design the code can be checked against. Recording the trigger in the backlog means "deferred" is a schedule
entry, not a forgotten intention.

**Consequences.** `AGENTS.md` §10 now lists only documents that exist, with `[*]` markers and a note that the backlog
wave table is the roadmap. Writing `PIQ-01`, `PIQ-03` or `PIQ-08` without moving its work item means the trigger was
ignored; either write it with the wave or record why the trigger moved.

### DEC-019 — Hangfire runs on the system of record, with the serializer it needs pinned

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** `Hangfire.AspNetCore` and `Hangfire.SqlServer` 1.8.25 are the baseline scheduler (`AGENTS.md` §8). Adding
them pulled `Newtonsoft.Json` 12.x transitively, which raised `NU1903` against GHSA-5crp-9r3c-p9vr — a known
high-severity advisories failure in an otherwise clean restore. Hangfire 1.8 has no `System.Text.Json` serializer
of its own; its storage contract expects the Newtonsoft types.

**Decision.** Pin `Newtonsoft.Json` **13.0.4** explicitly in `PIQ.WebAPI.csproj`, next to the Hangfire packages, with
a comment naming this decision. Job storage lives on `PIQ_SystemOfRecord` — the same SQL Server that holds the
canonical model — so a job row and the facts it produced can be read in one connection. The server is registered
only when `PIQ:Scheduling:Enabled` is true (`appsettings.json` false, `appsettings.Development.json` true).

**Rationale.** One database for jobs and canonical data means one backup, one restore point and one set of
`sqlcmd` probes; a separate job database would be a second thing to lose. Pinning is cheaper than a serializer
adapter, and a transitive advisory is not negotiable.

**Consequences.** Newtonsoft stays in the dependency graph for as long as Hangfire does — a future move to a
different scheduler can retire it. `dotnet restore` must stay clean; `NU1903` reappearing means the pin was
dropped.

### DEC-020 — Quotas are enforced by a sliding-window gate, not by a retry policy

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** The free tiers are the binding financial constraint: Finnhub 60 req/min, SEC EDGAR ~10 req/s, FRED
1200 req/min, Yahoo and RSS unkeyed. A `429` is a failed ingestion, not a slow one, and a retry storm is worse.
Polly would be the reflex answer.

**Decision.** `ProviderRequestGate` implements a per-provider sliding window sized from `ProviderQuota` on the
capability profile and is applied inside `ConnectorProviderBase` before any HTTP call. No Polly, no retry policy,
no circuit breaker: `ConnectorOptions.RetryAttempts` exists but is used for idempotent transport retries only, and
the window is checked first. The quota is *declared by the profile*, so the limiter cannot drift from the
documented entitlement.

**Rationale.** A retry policy hides a budget error behind latency; a gate makes the budget explicit and testable
(`ConnectorTransportTests` proves no call is made once the window is spent). It is ~60 lines with no dependency,
and its behaviour is visible in a unit test instead of a policy DSL.

**Consequences.** A connector whose quota is mis-declared will either under-collect or hit `429`; the profile is
therefore part of the review. Batch sizing (`RowsPerCall`) is honoured through `ProviderQuota.AllowsRows` rather
than by trial.

### DEC-021 — RSS and Atom are parsed with `System.Xml.Linq` under a DTD prohibition

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** Public financial feeds come in two dialects (RSS 2.0 and Atom) and are the one ingestion source with
no vendor schema to lean on. `SyndicationFeed` would pull `System.ServiceModel.Syndication`; `AngleSharp` or
`HtmlAgilityPack` would pull a parser with an HTML error model.

**Decision.** `RssPayloadReader` parses both dialects with `System.Xml.Linq`, configured with
`DtdProcessing.Prohibit` and no resolver, and maps to `NewsItem`. A payload carrying a DOCTYPE is rejected as a
matter of policy, not as a parse failure.

**Rationale.** External XML is untrusted input; DTD processing is the classic XXE surface and RSS needs no DTD. The
BOM framework already ships `System.Xml.Linq`, so the cost is zero dependencies and the security posture is a
one-line configuration that a test can pin.

**Consequences.** A feed that embeds a DOCTYPE will be skipped with a recorded warning; that is deliberate. Any
future HTML-in-XML trick will be handled at the mapping layer, not by loosening the parser.

### DEC-022 — Provenance is two tables and one deterministic fingerprint per fact

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** "Idempotent ingestion" has to mean something checkable. Three candidate designs were on the table: a
`LastSeen` timestamp per row, a hash column on every canonical table, or a separate fact ledger.

**Decision.** `ConnectorIngestionRuns` records one row per ingestion attempt (provider, dataset, category, job id,
opportunity, counts, outcome, detail) and `ConnectorIngestionRecords` records one row per fact, keyed by
`CanonicalFingerprint.Create(providerId, entityType, naturalKey, effectiveDate, contentHash)` — a SHA-256 over
those five components, with a unique index on `Fingerprint`. Re-delivery is a fingerprint hit and writes nothing; a
correction changes the content hash, so it writes a **new** fact row and updates the canonical row. Run rows carry
`ON DELETE SET NULL` to the opportunity, so purging an opportunity keeps its ingestion history; fact rows cascade
from their run.

**Rationale.** Canonical tables stay clean (no bookkeeping columns), the ledger answers "what did this provider
tell us, when, and which schedule asked for it", and the fingerprint makes a duplicate physically impossible
rather than merely unlikely. Corrections stay visible instead of overwriting history.

**Consequences.** The ledger grows with every delivery; `MemoryMaintenanceJob` owns retention. A change to a
natural-key format invalidates the fingerprints of that entity type — a deliberate, visible migration rather than
a silent duplicate row. Cross-store consistency is not solved by this table (`WI-0072`).

### DEC-023 — Scheduler wiring lives in `PIQ.WebAPI`; jobs live in `PIQ.Application` and know no Hangfire type

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** `WI-0017`'s description said "configure Hangfire in `PIQ.Application` and `PIQ.WebAPI`". Hangfire's
storage, dashboard and server are hosting concerns; the ingestion jobs are application logic. Putting
`[AutomaticRetry]`/`[DisableConcurrentExecution]` attributes on the jobs would tie `PIQ.Application` to the
scheduler package.

**Decision.** `AddPiqScheduling`, `MapPiqSchedulerDashboard` and `RegisterPiqRecurringJobs` live in
`src/PIQ.WebAPI/Scheduling`. The five job classes live in `src/PIQ.Application/Scheduling`, take interfaces
(`IConnectorProviderRegistry`, `ICanonicalIngestionService`, `ITrackedOpportunityReader`, `TimeProvider`,
`ILogger<T>`), expose a plain `RunAsync`, and register only when the scheduler is enabled. Dashboard authorization
is the ASP.NET policy (`Administration.Manage`); Hangfire's own filter is a deliberate pass-through so the two
cannot disagree.

**Rationale.** The Application layer stays runnable and testable without a scheduler (`RecurringJobTests` construct
a job by hand), and a future scheduler swap touches one folder. Enabling the dashboard through the capability
pipeline keeps one identity system (DEC-001, DEC-017).

**Consequences.** A Hangfire-specific attribute (retry, concurrency, queue) must be applied at registration instead
of on the job; if one is ever needed, it is a change in the WebAPI layer. The dashboard requires
`Administration.Manage` even in Development.

### DEC-024 — Required secrets fail startup; provider credentials do not

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** `${NAME}` placeholders (`DEC-015`) were fail-fast by construction: a missing variable stopped the host
with a named error. That is correct for a connection string and wrong for a free-tier API key — a developer without
a Finnhub account could no longer start the platform, and `WAVE-1.2`'s own integration suite failed exactly that
way the first time it ran.

**Decision.** `EnvironmentPlaceholders` offers two strengths. `ApplyTo` stays fail-fast for the connection strings,
the signing key, the application token and the three local-development passwords. `ApplyOptionalTo` resolves
`ApiKeys:Finnhub`, `ApiKeys:Fred` and `PIQ:Connectors:Sec:UserAgent` to **empty** when the variable is unset, so the
connector reports itself unconfigured instead of the host refusing to start. `TryExpand` is the non-throwing
primitive both share. All three variables are declared, empty, in `.env.example`.

**Rationale.** A missing capability is a state the platform already models (`ConnectorAvailability`,
`ProviderCapabilityProfile`), so inventing a startup failure for it contradicts the design. A missing password or
connection string is not a state — there is nothing meaningful the platform can do.

**Consequences.** Startup no longer proves that a provider key is present; the availability log line and
`ConnectorAuditJob` do. `.env.example` is the contract for variable names: adding an optional provider means adding
a line there and a key in `ApplyOptionalTo`.

### DEC-025 — Read models live in `PIQ.Application`; repositories live in `PIQ.Infrastructure`

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** `WI-0019` asked for an "`OpportunityRepository` service in `PIQ.Application`". A repository is a
persistence concern and `PIQ.Application` has no EF dependency; a *service* that returns EF-tracked aggregates to
the endpoint layer would leak navigations, shadow keys and change-tracking into the wire contract.

**Decision.** Three repositories (`IOpportunityRepository`, `IThesisRepository`, `IFinancialPerformanceRepository`)
live in `src/PIQ.Domain/Interfaces` and are implemented in `src/PIQ.Infrastructure/Persistence/Repositories`, on
`SqlServerDbContext`. Read models (`OpportunitySummaryModel`, `OpportunityDetailModel`, `FinancialPeriodModel`,
`ThesisModel`, `ThesisHealthModel`, …) live in `src/PIQ.Application` and are what the API serializes; no EF entity
and no `Domain.Models` navigation reaches a response. `AddPiqApplication` registers the five services scoped.

**Rationale.** The projection is the boundary: a canonical model change must not silently change the API contract,
and a query change must not require a contract review. It also keeps `PIQ.Application` testable without a database
and `PIQ.Infrastructure` replaceable without touching a handler.

**Consequences.** Every new field the UI needs is a read-model change plus a mapping, never a navigation left on
the entity. `CanonicalModelAlignmentTests` keeps guarding the entity side; the read models are covered by the
integration suites.

### DEC-026 — Thesis health is a pure function; a service persists it and names the evidence it used

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** `WI-0023` asks for a "dynamic" `ThesisHealthScore` computed from incoming evidence. Scoring inside an
entity or a handler makes the number unverifiable: two callers would compute it two ways, and nothing would say
*which* evidence produced it.

**Decision.** `ThesisHealthCalculator` (in `PIQ.Domain.Analytics`) is a pure function from recorded assumptions to a
`ThesisHealthResult`: weights Validated 1.0, Unverified 0.5, Challenged 0.3, Contradicted 0; the score is the mean of
`clamp(ConfidenceScore) × weight`; `RequiresHumanReview` is true when any assumption is contradicted or the score is
below 50. `ThesisHealthService` applies it, writes the score and the review flag to the thesis, and inserts a
`ThesisHealthAssessment` row carrying the counts, the rationale and a SHA-256 fingerprint of the evidence, in one
`SaveChanges`. Assessment history is append-only — a score is never overwritten without a row that says what it was.

**Rationale.** Determinism is what makes the score auditable: the same evidence produces the same number, and the
stored fingerprint proves the number was not hand-set. A model may explain a score (`AGENTS.md` §2, §4); nothing in
the platform may assign one.

**Consequences.** The weights and the 50-point review threshold are domain constants and change through a decision,
not a query. A degraded score does **not** move the lifecycle state — analytics determines the fact, the transition
records the decision (`DEC-027`).

### DEC-027 — Lifecycle state is a column; the audit trail is its own table; both commit together

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** `WI-0022` requires *Created → Validated → Monitored → Challenged → Adjusted → Retired* with an audit
entry per transition. `InvestmentThesis`'s assumptions, risks and catalysts are EF owned collections, which are
rewritten on save, so they cannot hold a trail; and a state machine on the entity itself would make the audit
optional for any caller that sets the property.

**Decision.** The current state is `InvestmentThesis.LifecycleState` (stored as its name, indexed). Every move goes
through `ThesisLifecycleService.TransitionAsync`, which checks `ThesisLifecycleTransitions.IsAllowed`, re-checks the
invariants on the way into `Validated`, writes `ThesisLifecycleTransitions` (who, when, from, to, why) and calls
`SaveChanges` once. A transition without a reason is a validation failure. `Retired` is terminal; skipping a state
is a conflict (`409`), not a silent correction.

**Rationale.** One `SaveChanges` is the only way a state the trail cannot explain is never persisted. Putting the
rule in a service rather than on the entity keeps the entity a data contract (PIQ 05) and keeps the check impossible
to bypass.

**Consequences.** A second writer of `LifecycleState` would be a defect with no compile-time guard; the seam check and
the repository shape are the guard. The audit tables cascade from the thesis, so purging an opportunity purges its
trail — deliberate, and the reason `OpportunityId` is also stored on the row.

### DEC-028 — Year-over-year compares the same fiscal quarter a year earlier, within a 45-day tolerance

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** `WI-0020` requires "YoY growth metrics". Reported periods do not fall on calendar quarter ends (52/53-week
fiscal calendars), and trailing-twelve-month arithmetic over quarterly rows silently mixes periods.

**Decision.** For each period, `FinancialGrowthCalculator` picks the period whose end date is closest to
`PeriodEndDate.AddYears(-1)` and within `ToleranceDays = 45`; that pair yields revenue growth, gross-margin change in
percentage points, EPS growth and free-cash-flow growth. Growth against a non-positive base is `null`
("not computable"), never a fabricated percentage. No TTM, no annualisation, no interpolation.

**Rationale.** A stated tolerance keeps a 53-week calendar comparable without pretending dates are exact, and the
"compare like with like" rule is what a reader of the number assumes it means. Returning `null` for an undefined
ratio is honest; returning `0` or `100%` would be a fact the data does not support.

**Consequences.** Growth is available only where twelve months of history exists; the API says so with
`HasComparison = false` rather than an empty object. A different definition would be a new calculator, not a flag.

### DEC-029 — `WI-0019` reads SQL Server only; PostgreSQL stays a projection

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** The work item's description names both stores ("SQL Server (structured data) and PostgreSQL (search
text/event metadata)"). Reading both from one query service would give the API two sources of truth and a
cross-store consistency problem it cannot solve (see `WI-0072`).

**Decision.** `OpportunityRepository` reads SQL Server exclusively. Searchable text stays reachable through
`IKnowledgeSearchRepository` and `GET /api/search`, which is where a text query belongs. No read model joins the two
stores.

**Rationale.** The system of record answers "what is true"; the projection answers "what mentions it". Merging them
in a read model would make a projection lag look like a data loss, and the search index already has its own contract.

**Consequences.** A UI that wants "opportunity plus its documents" composes two calls. If a future requirement needs
a single joined view, it is a new read model with a stated staleness budget, not a change of repository.

### DEC-030 — `WI-0020` is read-only: ingestion remains the single write path

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** `WI-0020` says "build services to manage historical `FinancialPeriod` statements and
`SegmentPerformance` breakdowns". "Manage" invites a second writer for reported facts, which is exactly what
`WAVE-1.2` established there must not be: `CanonicalIngestionService` computes a fingerprint per fact, records
provenance and archives the raw payload.

**Decision.** `FinancialPerformanceRepository` is read-only (`AsNoTracking`, no `Add`/`Update`/`Remove`), and
`FinancialPerformanceService` derives growth from what was ingested. A reported fact enters the platform through
`ICanonicalIngestionService` or not at all.

**Rationale.** Two writers for the same filing is how a platform ends up with two revenues for one quarter and no
way to say which is right. Provenance only means something if it is complete.

**Consequences.** There is no `POST /api/opportunities/{id}/financials`. If a manual correction is ever required, it
enters as a *new ingestion record with provenance* — a work item in its own right.

### DEC-031 — Assumptions are reconciled by identity, not cleared and re-added

*Date*: 2026-11-15 · *Status*: Accepted

**Context.** EF's `<type>Id` convention makes `Assumption.AssumptionId` the key of the owned collection, so a new
owned row added through the navigation **with an already-set key** is read as an *existing* row: EF issues an
`UPDATE` that affects no rows and the save fails with `DbUpdateConcurrencyException`. Discovered the hard way in this
wave, on the first submit of a thesis with two assumptions.

**Decision.** A submission *reconciles* the assumption set: an assumption whose id is already recorded is updated in
place (its identity is what evidence is recorded against), an assumption without a recorded id enters with an
**unset** key so the model mints one, and a recorded assumption absent from the submission is removed. Risks and
catalysts (shadow integer keys, no identity in the contract) keep replace semantics. The service reads the generated
ids back from the saved aggregate, so the response is usable immediately.

**Rationale.** Identity is what makes `WI-0023` possible: "record evidence against assumption X" needs X to survive
an edit. Replacing the whole set would rewrite every assumption on every submit and orphan its evidence history.

**Consequences.** A caller may omit ids for new assumptions and must reuse ids to edit; sending an unknown id is an
add, not an error. An integration test (`ResubmittingAThesis_ReconcilesItsAssumptionsByIdentity`) pins the behaviour
because the failure mode is a save-time exception, not a wrong value.

### DEC-032 — Content revisions are their own trail, keyed by digest rather than by copied text

*Date*: 2026-11-15 (refinement of `WAVE-1.3`) · *Status*: Accepted

**Context.** `WAVE-1.3` audited lifecycle transitions (who, when, from, to, why) and deliberately left content edits
unaudited: the first draft of `IThesisService` said a second table "would duplicate the trail without a requirement
behind it". The gap was real — two different edits of the statement were indistinguishable, and a thesis could be
rewritten without the platform recording who did it. `WI-0078` closes it.

**Decision.** A submission writes a `ThesisContentRevisions` row carrying the actor, the instant, and a SHA-256 digest
of each of the four body sections (statement, assumptions, risks, catalysts) plus their counts. The text itself is not
copied: the thesis remains the single record of what it says, and the trail proves *that* something changed, *which*
sections moved, and *who* moved them. A submission whose four digests match the latest revision writes nothing. The
actor is required — `POST /api/thesis` takes it from the authenticated principal, so an unauthenticated caller cannot
produce an unattributable edit.

**Rationale.** Duplicating the statement into an audit table would create a second version of the truth that could
drift, and comparing full copies to detect change is a poor way to answer "did anything move". Digests make
`created` / `statement, assumptions` / `unchanged` a fact of the data rather than a judgement, and the identity rule
from `DEC-031` means an edited assumption is still the same assumption with a changed digest.

**Consequences.** A resubmission that reproduces the recorded body is a non-event: no row, no history noise.
The trail cannot reconstruct a past version's wording (it never stored it), so "show me what the thesis said on
Tuesday" is out of scope by design; if retention ever requires that, it is a new decision with a retention policy,
not a column added quietly.

### DEC-033 — Health recalculation is idempotent by evidence fingerprint

*Date*: 2026-11-15 (refinement of `WAVE-1.3`) · *Status*: Accepted

**Context.** `WI-0023` scored a thesis only when someone asked. `WI-0075` adds a weekly job, and a job that appends an
assessment every run turns the assessment history into a heartbeat — thirty identical rows per thesis per year, with
the contradiction that mattered buried among them.

**Decision.** `ThesisHealthService.RecalculateAsync` computes the score, compares the resulting evidence fingerprint
with the fingerprint recorded on the latest assessment, and writes **nothing** when they match, returning
`Unchanged`. A new assessment is written only when the evidence moved, and the on-demand `AssessAsync` keeps its
always-record behaviour so a caller asking for an assessment gets one. The job reports assessed / unchanged / flagged
counts, isolates per-thesis failures, and skips `Retired` theses.

**Rationale.** An assessment history is valuable exactly because each row marks a change. Making the schedule
idempotent is what lets it run weekly without an operator needing to prune it, and the fingerprint is already the
thing that proves a score was computed from specific evidence (`DEC-026`).

**Consequences.** The job is safe to run as often as the platform likes. `LastHealthAssessmentAt` moves only when an
assessment was actually recorded, so it means "when we last learned something", not "when the job last woke up".

### DEC-034 — The review queue reads the recorded flag, never a re-derived threshold

*Date*: 2026-11-15 (refinement of `WAVE-1.3`) · *Status*: Accepted

**Context.** `RequiresHumanReview` is stored on the thesis and indexed. A queue could instead be defined by
`ThesisHealthScore < 50`, which would also return every never-assessed thesis — all of them have a default score of
zero — and would bypass the assessment that produced the number.

**Decision.** `GET /api/thesis/review` selects theses whose recorded `RequiresHumanReview` is true and whose lifecycle
state is not `Retired`, worst score first, joining the opportunity for its ticker and the latest assessment for the
contradiction count. `POST /api/thesis/{id}/assessments` and the weekly job are what set the flag.

**Rationale.** The flag is the recorded decision of an assessment; the score is an input to it. Selection by the
decision keeps "unassessed" distinguishable from "assessed and found wanting", which is the difference a reviewer
cares about.

**Consequences.** A thesis that has never been assessed never appears in the queue — it appears once an assessment
runs, which the schedule now guarantees. Changing what counts as "needs review" is a change to
`ThesisHealthCalculator`, not to the query.


### DEC-035 — The seven MOIF dimensions are pure domain functions that name their evidence

*Date*: 2026-11-16 (WAVE-1.4) · *Status*: Accepted

**Context.** `WI-0024` scores an opportunity on seven dimensions — market structure, security strength, technical
confirmation, contract quality, risk/reward, historical analogue and thesis integrity. They could have been LINQ over
`IQueryable` inside a service, or a scoring view over `OpportunityMetrics`.

**Decision.** Each dimension is a `static` scorer in `PIQ.Domain.Analytics` taking a `MoifScoringContext` record and
returning `MoifSubScore` — a value that is either unavailable *with a reason* or available *with a score, a rationale
and the evidence lines it read*. The engine (`MoifScoringEngine`) only assembles the seven; `MoifScoring` holds the
shared arithmetic (clamp, scale, weighted mean over available components, annualised volatility, maximum drawdown).
No scorer takes a repository, a clock or a logger: the caller supplies `AsOf` and the recorded facts.

**Rationale.** The guardrail is that analytics determine facts and AI explains meaning (`AGENTS.md` §2, §4). A pure
function is the only shape that makes that checkable: the same facts always produce the same number, a test can
pin the arithmetic without a database, and a scoring failure is a typed "unavailable + reason" rather than a silent
zero that a model might later narrate as a judgement. Returning the evidence lines with the score is what lets a
reader answer "why 56?" without re-running the calculation.

**Consequences.** The scorers cannot query, cache or page; a new dimension is a new pure function plus a context field.
`MoifSubScore.Unavailable` is the difference between "we looked and it is zero" and "there was nothing to look at",
and callers are expected to keep that distinction in what they display.

### DEC-036 — The sub-scores are derived: only the composite and its assessment row are stored

*Date*: 2026-11-16 (WAVE-1.4) · *Status*: Accepted

**Context.** `OpportunityMetrics` has eight decimal columns and could easily have grown seven more for the MOIF
dimensions. A column is a standing invitation for other code to read it as a fact of its own.

**Decision.** The seven sub-scores are **not** persisted. `OpportunityMetrics` keeps the five composite scores the
platform already defines; each calculation writes one `OpportunityMetricAssessments` row carrying the five scores in
force, the number of dimensions the evidence could score, the composite rationale, the evidence fingerprint, the
three recalibration adjustments, and the seven sub-scores **as JSON detail with their explanations**.

**Rationale.** The composite is the platform's answer; the sub-scores are how it got there. Storing them as columns
would freeze today's decomposition into the schema and make a later, better decomposition a migration. Keeping them
as JSON inside the assessment keeps the explanation of a stored number exactly as long as the number's audit trail
— no longer, no shorter — and mirrors `DEC-026`'s rule that derived values travel with their evidence.

**Consequences.** Reading a dimension means reading the latest assessment (or scoring live through
`GET …/metrics/dimensions`), not a column. A query cannot filter by a sub-score; a report that needs that asks for a
recorded assessment field instead, which is a decision about what the platform exposes, not a schema shortcut.

### DEC-037 — Thesis integrity is the thesis health score — there is no second health number

*Date*: 2026-11-16 (WAVE-1.4) · *Status*: Accepted

**Context.** The MOIF dimension "thesis integrity" and the thesis health score introduced in `WAVE-1.3` both answer
"how well does the thesis hold up". Two implementations would drift, and a thesis showing two different health
numbers is worse than showing none.

**Decision.** `ThesisIntegrityScorer` does **not** implement its own arithmetic: it calls
`ThesisHealthCalculator.Compute(thesis.Assumptions)` and reports the same score, availability and evidence lines the
health service records. The dimension is unavailable exactly when the thesis is unassessable (no recorded
assumption), never zero.

**Rationale.** One definition, one number, wherever it is asked for. Delegation also means the dimension inherits
every later refinement of the health formula for free, and the composite cannot disagree with the health assessment
about the same thesis.

**Consequences.** Changing the health formula changes the composite — deliberately, and visibly, because both are
recorded with fingerprints. A caller that wants thesis health does not have to know which of two calculators the
number came from.

### DEC-038 — "Current price" is the latest recorded close, not a live quote

*Date*: 2026-11-16 (WAVE-1.4) · *Status*: Accepted

**Context.** Five dimensions need a price. `MarketStatistics` has `PreviousClose`, `Bid`, `Ask` and the 52-week range
but no quote instant, so nothing in the record says *when* `PreviousClose` was true (`WI-0071` tracks that gap).

**Decision.** The current price is the `Close` of the latest recorded `TradeBar`; when no bar exists it falls back to
`MarketStatistics.PreviousClose`; when neither exists the dimensions that need a price report themselves
unavailable. No dimension invents a price, and `Bid`/`Ask` are never averaged into a mark.

**Rationale.** The bar series carries its own dates, so a score can say which session it read; `PreviousClose` cannot.
Choosing the recorded fact with a timestamp over the recorded fact without one is the only option that keeps a score
reproducible. `WI-0071` stays open as the fix for the missing quote instant.

**Consequences.** On a day when ingestion has not run, the scores are computed against a stale close — visibly, since
the technical dimension states the session it ended on. Any future live quote must arrive as a recorded bar, not as a
new provider call inside a calculator.

### DEC-039 — The composite fingerprint hashes the evidence, never the clock

*Date*: 2026-11-16 (WAVE-1.4) · *Status*: Accepted

**Context.** `WI-0025` has to answer "did this change, or did we just look again?" — the same question `DEC-033`
answered for thesis health.

**Decision.** `MoifCompositeCalculator` builds a canonical string from the seven sub-scores, the four companion scores,
every bar's date/close/volume, every period's end date/revenue/margin/cash flow, every contract's identity and quotes,
every event's date/type/title, the thesis identity and assumptions, and the counts of news, expectations, performance
rows and knowledge artifacts — and hashes it with SHA-256. `AsOf` is deliberately **excluded**: the calculation
instant is metadata, not evidence.

**Rationale.** A fingerprint that included the clock would make every recalculation look like a change and would
destroy the property the assessment history exists for. Evidence-based fingerprints let a caller distinguish "the
scores were recomputed from what we already had" from "the facts moved", without comparing decimals.

**Consequences.** Two assessments with the same fingerprint and different scores indicate a defect, not a change in
the world. Adding a fact to the canonical string changes every future fingerprint; that is a reviewed change, exactly
like changing the arithmetic.

### DEC-040 — Confidence measures evidence depth; predictability measures environment stability

*Date*: 2026-11-16 (WAVE-1.4) · *Status*: Accepted

**Context.** The platform reports `ConfidenceScore` and `PredictabilityScore` and both can sound like "how sure are
we". If each surface defined them for itself, the composite and the expectation engine (`WI-0026`) would disagree
about the same opportunity.

**Decision.** `EvidenceDepthCalculator` defines confidence as *how much was recorded and how widely* — dimension
coverage, reported periods, bar depth, assumption depth, expectation depth and knowledge items — and reads zero when
nothing is recorded, because that is an honest statement about the evidence. `PredictabilityCalculator` defines
predictability as *how stable the environment has been* — annualised volatility, margin dispersion, growth dispersion
and event quietness — and is **not measurable** when nothing has been observed, because quietness alone would score an
empty opportunity 100. Both are computed once, stored on `OpportunityMetrics`, and reused by every consumer; neither
is recomputed by a reader.

**Rationale.** Conflating the two is how "we know little" becomes "the business is unpredictable". Splitting them also
makes the asymmetry defensible: zero evidence is a measurable fact (confidence 0), while zero observations cannot
support a stability judgement (predictability unmeasurable).

**Consequences.** `PredictabilityScore` of an opportunity with no recorded price or financial history reads zero and
its rationale says the stability could not be measured — callers must show the rationale, not just the number.

### DEC-041 — Risk runs upward, and recalibration points are recorded beside the composite

*Date*: 2026-11-16 (WAVE-1.4) · *Status*: Accepted

**Context.** Composite scores are aggregates of several partial readings, and `WI-0029` moves them when a material
event lands. If the adjustment were folded into the arithmetic, the stored score could no longer be reproduced from
the evidence fingerprint — the one property the assessment row exists to guarantee.

**Decision.** `RiskScore` is oriented so that **higher means riskier**, and that orientation is stated wherever the
number is used. An event recalibration does not alter the calculation: it passes an `OpportunityScoreAdjustment`
(opportunity, risk and confidence points plus the triggering event id), the service clamps the sum into 0–100, and the
assessment row stores the composite *and* the three adjustments *and* the trigger. Stored score = composite +
adjustment, with both parts on the record.

**Rationale.** Reproducibility is worth more than a single tidy number. A reader can recompute the composite from the
fingerprint, see the adjustment that was applied, and read why in the recalibration row; a folded adjustment would
leave a score that matches no evidence at all.

**Consequences.** Score history is explainable as "the evidence moved" plus "an event moved it" — two different
causes that stay distinguishable. Any future automatic adjustment must go through the same three columns.

### DEC-042 — Scenarios are bands the record supports, not forecasts

*Date*: 2026-11-16 (WAVE-1.4) · *Status*: Accepted

**Context.** `WI-0026` asks for scenario analysis. PIQ is explicitly not a prediction engine (`AGENTS.md` §1), so a
bull/base/bear that pretends to forecast a price would corrupt the platform's single non-goal.

**Decision.** The scenario engine reads the recorded expectations for the measure with the latest recorded vintage,
takes their mean as the anchor and their dispersion — floored at five percent of the anchor — as the range, and
reports base at the anchor, bull at +2σ and bear at −2σ, each with a half-sigma band. Realised variance (how the
recorded expectations actually resolved) is reported beside them, as is the share of expectations that have resolved.
An opportunity whose expectations cannot support a range reports not assessable with nulls, and the rationale says so.

**Rationale.** This is what the record says the expectation was and how far apart the recorded expectations stood —
a fact about our expectations, not a claim about the future. The floor is deliberate: an expectation set that agrees
perfectly still carries a range, and a zero-width band would claim certainty nobody has. Reporting realised variance
next to the scenarios keeps the platform honest about its own track record.

**Consequences.** The engine cannot be asked for a target price; that would require a documented target-price source,
which the platform does not have (`WI-0071` and the MOIF `MarketStructure` dimension read only recorded values).
A scenario whose anchor is negative (an expected loss) inverts the labels' *values* but not their order — bear stays
the lower number, and the rationale names the anchor so the reading is unambiguous.

### DEC-043 — An ingested event owns exactly one metadata row, keyed by its ingestion fingerprint

*Date*: 2026-11-16 (WAVE-1.4) · *Status*: Accepted

**Context.** `WI-0028` writes semi-structured event metadata into PostgreSQL `jsonb`. The same filing can be fetched
again by the next poll, and a poller that appends every time turns the metadata store into a log of our own polling.

**Decision.** Every ingested corporate or industry event writes one `EventMetadataEntry` whose `Id` is derived
deterministically from the same `CanonicalFingerprint` digest the ingestion already records on
`ConnectorIngestionRecord`. The event class (`CorporateEvent`, `IndustryEvent`, with the finer classification —
`Filing`, `Macroeconomic`, … — inside the payload) names the row's `EventType`; the payload carries title, summary,
impact classification, the three recorded impacts, the canonical opportunity id, the natural key and the fingerprint.
A replay addresses the same primary key, so it updates the row it wrote before instead of adding a second one.

**Rationale.** `DEC-026`/`DEC-033` established that identity follows evidence, not arrival order. The fingerprint
already exists, already names the fact, and is already what idempotency is defined against — deriving a second identity
scheme for the metadata store would be two answers to one question.

**Consequences.** Deleting the SQL Server event row does not delete its metadata; the payload keeps the natural key so
a reader can tell an orphaned metadata row from a live one. Changing what the ingestion hashes changes the identity of
every future event — a reviewed change, exactly like `DEC-039`.

### DEC-044 — An attribution records the strategy it resolved, and Sharpe is null when it is undefined

*Date*: 2026-11-16 (WAVE-1.4) · *Status*: Accepted

**Context.** `WI-0027` decomposes a return into capital, premium and dividends. Which source can exist depends on how
the position is built (equity, covered call, cash-secured put) — a fact the calculation resolves from the recorded
contracts. `PerformanceRecord` had no place to keep it, so a stored decomposition could not say where its premium came
from. Its `SharpeRatio` was also non-nullable, so a window that cannot define one had to be written as zero.

**Decision.** `PerformanceRecords` gains a bounded `Strategy` column (`ShortCodeLength`) holding the
`PositionStrategy` name, and `SharpeRatio` becomes nullable. A window whose returns never dispersed has no Sharpe
ratio; the row records `null` and the API reports it as absent, rather than recording `0`, which is a measured value
meaning "exactly the risk-free return".

**Rationale.** Both changes follow the same rule the wave applies everywhere: a stored number must be explainable, and
"we could not measure it" is not the same fact as "it measured zero" (`DEC-036`, `DEC-042`). The strategy is part of
the explanation of the numbers next to it, so it belongs on the row that carries them.

**Consequences.** Consumers of `SharpeRatio` must handle `null`; a flat series no longer produces a fabricated zero.
The measurement date remains the key of the window, so re-attributing a session replaces the row — one attribution per
session, never two opinions.

### DEC-045 — Digital investment memory indexes facts; it does not become a second copy of them

*Date*: 2026-11-16 (WAVE-1.4) · *Status*: Accepted

**Context.** `WI-0033` asks for a memory repository that accumulates historical opportunities, assumptions, events,
outcomes, post-mortems and lessons. Every one of those except the last two already lives in the relational system of
record, already carries provenance, and is already reachable by identity.

**Decision.** The memory layer indexes what exists (opportunity, thesis, assumption, event, performance and assessment
rows projected into PostgreSQL for `tsvector` search) and *stores* only what has no home elsewhere: post-mortems,
lessons learned and outcome narratives. It never re-hosts a thesis statement, a score or a recorded event as an
independent copy that could drift.

**Rationale.** `AGENTS.md` §2.5 — documentation minimalism, single source of truth. A memory store that duplicates
facts creates a second answer to "what did we believe", and the duplicate is always the one that goes stale. Indexing
answers the question memory exists to answer — "have we seen something like this before" — without owning the facts.

**Consequences.** A search result returns an identifier and a projection, and the reader loads the live fact. Deleting
an opportunity removes its projections and leaves any post-mortem attached to the identifier, which is deliberate: a
lesson learned outlives the position that taught it.

### DEC-046 — The agent runtime is a package and procurement decision, not a default

*Date*: 2026-11-16 (WAVE-1.4) · *Status*: Accepted

**Context.** `WAVE-1.5`'s first item names the Microsoft Agent Framework. Adding it (and any model client) is a new
external dependency with licensing, security and platform impact, which `AGENTS.md` §4 makes a mandatory human
sign-off — not something a coder agent adopts because an item's title mentions it.

**Decision.** The agent layer is built behind a provider-agnostic seam — `IAgentModelClient` plus a deterministic stub —
and a bounded-channel router that owns role isolation. No package is added, and no test requires a live model, until a
recorded human decision names the runtime and the provider. `DEC-046` is that gate; it is closed by a decision entry,
not by a build succeeding.

**Rationale.** The guardrail work (`WI-0032`) and the role contracts (`WI-0031`) do not depend on which model answers:
they depend on the *shape* of what an agent may do. Building that shape first keeps the dependency decision reversible
and keeps the test suite honest, because a suite that needs a network call is a suite nobody runs.

**Consequences.** `WI-0030` is delivered against the seam and is proven with the stub; swapping in a real runtime later
is an adapter plus a configuration key. Any future agent feature that cannot be expressed through the seam is a signal
that the seam is wrong, not that the package is needed.

### DEC-047 — An event that records no movement has its movement measured from the sessions it already has

*Date*: 2026-11-21 (WAVE-1.4 refinement) · *Status*: Accepted

**Context.** `WI-0029` decides whether an event is material from the three impact points recorded on it, and
`WI-0085` found that no connector records any: the SEC filings reader writes `Unclassified` with zero movement and the
FRED reader records none at all. Event intelligence therefore worked end to end and could never fire in production —
the notification threshold was unreachable, and only a test fixture writing impacts directly could prove the path.

**Decision.** When a corporate event records no measured movement, the recalibration measures one from the sessions
already in the system of record (`EventReactionMeasurer`, `WI-0085`): the baseline is the last sixty sessions before
the event date (at least twenty are required), the reaction window is the first five sessions on or after it, the
baseline's mean daily drift is subtracted from the window's raw return, and the abnormal return is worth two points
per percent — a 12.5 % abnormal move is one full 25-point material band — capped at that one band. The confidence and
expectation movements take the sign of the abnormal return and the risk movement mirrors it. A recorded impact always
wins: a derived movement never overwrites one the connector or an analyst recorded. When the reaction cannot be
measured, the recalibration records that it could not and why, which is a different fact from recording zero.
Industry and macro events are not measured this way: their effect is on a sector, and one ticker's move after a rate
decision is at least as likely to be that company's own news.

**Rationale.** A connector cannot measure what an event did to a score; the market can, and the closes are already in
the record. Measuring keeps `AGENTS.md` §2 intact — the number is arithmetic over recorded evidence, reproducible from
the same rows, and it makes no claim about what the event *meant*. The alternative, letting the AI layer or a
hand-tuned table assign the impact, would have put an opinion into the score. The band cap is what keeps the
measurement honest: a stock that halves on a restatement is an event whose effect the composite already reflects, not
five bands of event impact.

**Consequences.** A filing can now be material without anyone measuring it by hand, so the notification path is
reachable from ingested evidence. The measurement is a snapshot: re-running the recalibration after more sessions
arrive records a new row with a new magnitude, exactly as re-assessing a thesis records a new assessment. Because the
composite reads the same closes, one event's reaction can influence both the composite and the event delta; that
interaction is bounded by the one-band cap, every part of it is recorded, and a future decision may narrow it by
excluding the reaction window from the composite.

### DEC-048 — The agent commits its own verified work; a signature is not the gate

*Date*: 2026-11-21 · *Status*: Accepted (human lead)

**Context.** Every wave of this project has closed with its work uncommitted, its gate numbers quoted from a working
tree, and a "not committed" caveat in the handoff. The delivery loop therefore ended at *review me later*, and the
record on disk was only ever as good as the next session's diligence — a `git status` full of `M` and `??` was the
normal state at every wave boundary.

**Decision.** Committing the agent's own verified work is pre-authorized and is part of the increment, not a request:
the agent commits when the build is 0/0, both suites are green and the seam passes, with a message that names the work
item. `AGENTS.md` §4 records the exception; §4's sign-off list is otherwise unchanged, which means `git push`, history
rewrites, branch deletion, schema drops and data deletion still need a human decision.

**Rationale.** A commit is reversible, reviewable after the fact and cheap to amend; asking permission for it trades a
reversible act for a stalled session, and the person who would sign it is the same person who would review the diff.
The risk a commit carries is *unreviewed* code on a branch, not lost work — and the working tree already carried that
risk, unrecorded, for the whole session.

**Consequences.** Each increment ends with a commit and a clean tree, so the handoff's "verified" numbers name a real
revision. The agent must still be able to say what it committed: messages name the work item and the decision, and a
commit containing unrelated work is a defect to report rather than a convenience to hide. Pushing remains a separate,
human-directed action — nothing leaves this machine without being asked.

### DEC-049 — A macro observation is shared, but its recorded row is identified with its owner

*Date*: 2026-11-21 (WAVE-1.4 refinement) · *Status*: Accepted

**Context.** `WI-0079` found a silent data loss: a macro observation ingested for a second opportunity wrote nothing.
The canonical row is an owned `IndustryEvent` of one opportunity, but its fingerprint was built from a natural key of
`{series}|{date}|{title}` — for a FRED payload the "symbol" is the series identifier, not a ticker, so two
opportunities produced byte-identical keys and therefore one fingerprint. `ConnectorIngestionRecords.Fingerprint` is
unique across the database, so the second opportunity's record was skipped as a replay of the first, and the run
reported a complete ingestion.

**Decision.** The industry event's natural key names its owning opportunity:
`{opportunityId:N}|{series}|{date}|{title}`. Corporate events are unchanged — their key already carries the
opportunity's own ticker. Nothing else moves: the deduplication is still "same fingerprint, same fact", the `jsonb`
metadata row still derives its identifier from the fingerprint, and no schema changes.

**Rationale.** Two facts are in play and they differ. The *observation* (`DFF` on 2025-09-01 = 4.33) is the same for
every holder; the *record* of it is per-opportunity, because the canonical model owns industry events under one
opportunity and the ingestion record that proves the write is itself per-opportunity. Identity must follow the record
it identifies, not the observation it came from. The alternative — deduplicate per opportunity while keeping the
fingerprint — cannot work while `Fingerprint` is uniquely indexed, and would have made the metadata row ambiguous
between the two owners.

**Consequences.** A second opportunity now records its own row, and the same evidence for the same opportunity is
still a replay. Because identity changed, an opportunity that ingested macro data *before* this decision will record
one additional row when it next ingests the same observation: dev data only, and preferable to a rule that silently
drops facts. Any future shared-series table (`WI-0088` territory) would revisit this, since a shared row would then be
the thing identified.

### DEC-050 — The gate tool lives in the repository, and the solution does not build it

*Date*: 2026-11-21 (WAVE-1.4 refinement) · *Status*: Accepted

**Context.** `dotnet test` cannot start the VSTest host in this environment (`Win32Exception (5)` at
`SetParentProcessExitCallback`), so the gate numbers were produced by a small in-process reflection runner that I kept
in `%TEMP%`. Every handoff then quoted numbers that depended on a folder outside version control: a temp cleanup, a
different machine or a fresh clone left the suites unrunnable, and nobody could reproduce a claim already made.

**Decision.** The runner is repository code — `tools/piq-test-runner/` (the invoker and its project) and
`tools/Run-PiqTests.ps1` (the entry point). It is deliberately **not** in `PIQ.slnx`: the solution builds the platform,
and a tool that runs the tests should not be built by the build it is judging. The script resolves the repository root
from its own location, builds the runner on demand, loads `.env` without overwriting the ambient environment, copies
the native SQL client beside the output, refuses a suite that has not been built in the configuration asked for, and
passes a real `-Filter` (the old one was silently ignored).

**Rationale.** The evidence rule in `AGENTS.md` §9 is not "tests passed somewhere"; it is "the gate can be reproduced".
A tool outside the repository makes every recorded number unverifiable in a way no reviewer would notice. Keeping it
out of the solution keeps the shipped build's contract clean — a developer tool does not belong to the platform — while
`tools/` is exactly where `/tools/Verify-SessionSeam.ps1` already lives.

**Consequences.** A clean clone can run both suites (`pwsh -File tools/Run-PiqTests.ps1 -Suite Unit`). The runner builds
under the repository's analyzers with no exemption, so it cannot rot into unbuildable code. It still executes the
*built* suite rather than rebuilding it, so the script refuses to run when the suite is missing and prints the
assembly's build timestamp — a stale run is visible instead of silent. `dotnet test` remains unusable here; the day it
works, this tool retires and the script becomes a thin wrapper.

### DEC-051 — The `jsonb` metadata store has a read surface, and its payload travels as JSON

*Date*: 2026-11-21 (WAVE-1.4 refinement) · *Status*: Accepted

**Context.** Ingestion has written semi-structured event payloads into PostgreSQL `jsonb` since `WAVE-1.4`
(`EventMetadataEntry`, `EventMetadataQuery`, `PostgreSqlEventMetadataRepository`), and nothing outside the process could
read them: no route, no read model, no client. A store nobody can query is a store nobody can trust — `WI-0080`.

**Decision.** `GET /api/events/metadata` (`Opportunity.Read`) exposes the rows, filtered by `opportunityId`,
`eventType` and a `contains` JSON containment predicate that the GIN index serves, newest first, with `take` clamped by
the repository. The payload is returned as a `JsonElement`, not as an escaped string, plus `payloadParsed` indicating
whether the stored text was valid JSON — when it was not, the raw text travels as a JSON string and the flag says so.
A `contains` value that is not a JSON object is refused with `400` before it reaches SQL.

**Rationale.** The payload is schema-less by design; projecting it into a C# model would create a contract the
providers would have to keep in step, which is exactly what `jsonb` exists to avoid. Returning JSON keeps the
schema-less promise without making a client parse a string it cannot see the shape of. Validating the containment
filter is the same principle applied to input: the store can only serve an object predicate, so a caller that supplies
something else is told, rather than silently matching nothing.

**Consequences.** A malformed stored payload no longer poisons the whole list: it is reported as a row whose payload is
raw text. The route is read-only; nothing in this surface can write, and the ingestion remains the only writer.
`WI-0088` (one identity across the two stores) would let this route join to the relational event row directly, which
today it cannot — the payload carries the join keys instead.

### DEC-052 — An expectation is recorded as an open row, and a repeat of an open row is not recorded twice

*Date*: 2026-11-21 (WAVE-1.4 refinement) · *Status*: Accepted

**Context.** Expectation governance (`WI-0026`) reads `ExpectationRecord` rows and centres its scenarios on their mean,
and no path in the platform could create one: the rows came from fixtures. `WI-0081` asked for the write path, which
forced three decisions the engine had been able to ignore while its input was fiction — who may record an expectation,
what a submission may say, and what a repeat means.

**Decision.** `POST /api/opportunities/{id}/expectations` records one expectation from `{ expectationType,
expectedValue }` under `Thesis.Modify`. The platform supplies everything else: the recorded instant from the clock, an
empty outcome, zero variance and the `Open` status. The category is trimmed and bounded at 64 characters and compared
case-insensitively. A submission that matches an **unresolved** row on the same opportunity is answered with that row
and writes nothing (`200`); a submission that matches a row whose outcome is recorded is a new cycle and is recorded
(`201`). "Resolved" is not redefined here: the submission rules call `ExpectationGovernanceCalculator.IsResolved`, which
became public for exactly that reason.

**Rationale.** The capability follows from what an expectation *is*: the yardstick a thesis is later measured against,
so recording one is a thesis-level act, not a read — the analyst who may inspect the record cannot quietly move the
anchor. The duplicate rule exists because the anchor is a mean: recording the same number twice would change what we
expect without anyone changing their mind, and the distortion would be invisible in the scenarios. Restricting the
duplicate rule to unresolved rows is what keeps a repeated miss recordable across quarters.

**Consequences.** The governance engine now has a real producer, so its suites can seed through the API instead of
inserting rows. Two expectations for the same measure stay legitimate — they are two views, and the mean is the
consequence — so the duplicate rule is narrow on purpose. Recording the *outcome* of an expectation is still unbuilt
(`PROPOSED`, logged as `WI-0089`): until it exists, the resolved half of the governance analysis is fixture-fed.

### DEC-053 — A stored scenario assessment names the measure it analysed

*Date*: 2026-11-21 (WAVE-1.4 refinement) · *Status*: Accepted

**Context.** `ExpectationScenarioAssessments` stored the anchor, the dispersion, the three scenarios and the counts, but
not which expectation category they described. The calculus analyses the *latest recorded measure* only, so a row could
not answer "what is this about" without parsing its own rationale — and the preview did answer it, so the persisted
record said less than the live one (`WI-0083`).

**Decision.** The row carries `ExpectationType` (bounded like every other classification), written from the analysis
result and exposed on the read model. Existing rows keep an empty string: their measure is unknown and inventing it from
the rationale would be a guess dressed as a column.

**Rationale.** An audit row that cannot name its own subject is not an audit row. The value was already computed by the
calculator and dropped on the floor at the persistence boundary — the defect was the gap, not the arithmetic.

**Consequences.** A recorded assessment is self-describing, and the read model no longer has to be trusted for something
the stored row lacked. A consumer that needs the measure for an older row must re-assess rather than infer.

### DEC-054 — A recorded outcome is history: a retry is a no-op and a different value is refused

*Date*: 2026-11-21 (WAVE-1.4 refinement) · *Status*: Accepted

**Context.** `WI-0089` gave expectations an outcome path, which forced the question every write path eventually asks:
what happens on the second write. An outcome is not a preference that may be revised — it is the fact the expectation is
judged against — and the platform has no table in which a replacement could be recorded beside the original.

**Decision.** `POST /api/opportunities/{id}/expectations/{expectationId}/outcome` records the realised value, from which
the variance (`actual − expected`) and a status follow: `Exceeded`, `Missed` or `Realized`. The status names the
**direction of the value**, not whether the outcome was good — a cost that came in above plan is `Exceeded` and bad
news, and the variance carries the sign. A repeat of the same value answers `200` and writes nothing; a different value
answers `409` with the reason. The capability is `Thesis.Modify`, the same one that sets the expectation.

**Rationale.** Silently overwriting an outcome destroys the only record of what happened, which is precisely what an
expectation-governance system exists to keep. Refusing is honest and cheap; recording a correction properly needs a
history table, and inventing one inside this item would have been a schema decision taken in a hurry.

**Consequences.** Callers must treat `409` as "you are trying to rewrite history" rather than as a transient failure.
A zero realised value resolves the expectation because its status says so — the resolved predicate cannot rest on the
value alone. The missing correction trail is logged as `PROPOSED` `WI-0090`.

### DEC-055 — Every agent turn writes one audit row, and the row outlives the process by joining the memory projection

*Date*: 2026-11-21 (WAVE-1.5) · *Status*: Accepted

**Context.** The `WAVE-1.5` kickoff asks where an agent turn is recorded *before* any agent code is written, because the
answer decides the type. An explanation attached to an assessment is only worth keeping if the platform can say which
role asked, what it asked, which model answered and what came back — otherwise "the AI said so" is the whole record.
`DEC-046` also keeps the runtime open, so the row must not name a provider.

**Decision.** One `AgentTurnRecord` per turn, written through `IAgentTurnAuditSink`, whatever the outcome: `Completed`,
`Failed`, `Refused` (engine disabled), `Cancelled`. It carries the correlation, the role that ran and the role that
asked, the model identifier, the fingerprints of the ask, the answer and the evidence, the instant and the duration.
Fingerprints hash content and never the clock (`DEC-039`); the clock appears only as facts about the turn. The sink
shipped in `WI-0030` is in memory; the durable writer is the memory repository (`WI-0033`), which indexes facts rather
than copying them (`DEC-045`). The row is written with a token of its own, so a cancelled turn still records that it was
cancelled.

**Rationale.** A turn that produced nothing is still a fact the platform must be able to report: "the engine was off",
"the provider threw", "the turn overran its bound" and "the caller gave up" are four different statements, and silence
would report all four as the same thing. Making the sink a seam rather than a table keeps the choice of where turns
live reversible — the same reason `DEC-046` keeps the runtime reversible — while fixing the shape now, because a row
designed after the fact always lacks the field the question needs.

**Consequences.** Every future role, tool call and runtime adapter must record through this contract, so an agent
feature that cannot be expressed in a turn record is a signal that the seam is wrong. Until `WI-0033`, turns are visible
only in process: a restart forgets them, which is recorded here rather than discovered later. `WI-0091` (no bound on
turn *rate*) and `WI-0092` (no hosted turn loop) are the two gaps this item deliberately left open.

### DEC-056 — Two bounded queues per role, because one queue cannot tell a turn from the answer to one

*Date*: 2026-11-21 (WAVE-1.5) · *Status*: Accepted

**Context.** `project-specifications.md` §5.2 fixes in-process communication on native
`System.Threading.Channels`. That leaves the topology open. A single channel per role carrying both requests and
replies reads well until a role's turn loop drains it: the loop then picks up an answer addressed *to* that role and
executes it as a fresh request, and the answer loops back as another request. The alternative — one queue with two
readers filtering by kind — is worse, because whichever reader arrives first consumes the envelope the other one
needed.

**Decision.** Each role owns two bounded queues: an **inbox** of turns it must run and a **replies** queue of answers to
turns it raised. `EnqueueAsync` routes by kind and recipient; `ReadRequestsAsync` drains an inbox and
`ReadRepliesAsync` drains a replies queue. Every queue is bounded at `PIQ:Agents:Channels:Capacity` with
`FullMode = Wait`: a full queue holds its producer instead of dropping an envelope, so back-pressure is per role and a
stalled consumer is visible in `QueuedRequests` rather than inferred from missing turns. A role may not address a
request to itself, and a conversation must carry a correlation identifier.

**Rationale.** "Who consumes this" belongs to the queue, not to the consumer's filter. Splitting the queues makes the
loop impossible by construction instead of by a documented calling convention, and per-role bounds mean one slow role
cannot starve a fast one — the single-queue design would have needed a router that is a switch over `PiqAgentRole`
anyway, which is what the queue array already is.

**Consequences.** The topology has sixteen queues rather than eight, and a role that answers a question must be given a
reader for its replies — today that is the caller, in `WI-0092` it will be a hosted loop per role. A full queue blocks
its producer, so a caller that never drains an inbox eventually blocks the roles writing to it: correct, and the reason
`QueuedRequests` exists. Envelopes already queued stay readable after `CompleteAll`, so a shutdown drains rather than
discards.

### DEC-057 — The agent's tool surface is read-only by type, and a name that states a write is refused before the registry

*Date*: 2026-11-21 (WAVE-1.5) · *Status*: Accepted

**Context.** `WI-0032` asks for guardrails that enforce "analytics determine facts; AI explains meaning" — no order
execution, no score override, no statistical fabrication — and the tempting implementation is a sentence in every role's
prompt. An instruction is a suggestion to a model; the platform's non-goals are not suggestions. The enforcement point
therefore has to be the boundary a tool call crosses, and the question was how many independent locks to put on it.

**Decision.** Three, at different layers, and none of them in prose:

1. **The type.** `IAgentReadTool` has one method, `ReadAsync`, which returns evidence and the fingerprint of the record it
   read. There is no write member to implement, so a tool that could set a score cannot be written against the contract
   at all. `AgentToolResult` distinguishes `Answered`, `NotFound` and `Refused`, so "the record does not exist" is not
   confused with "you may not look".
2. **The registry.** `ReadOnlyAgentToolbox` is a closed world of read tools keyed by name; a name it does not hold is
   refused with the rule, which is what an agent asking for `Orders.Place` or `OpportunityMetrics.Assess` receives.
3. **The recogniser.** `AgentGuardrail.IsWriteShaped` refuses a name that *states* a write **before** the registry is
   consulted, so a composition-root mistake — a write tool registered by hand — still cannot run, and the refusal says
   why rather than "unknown tool". An answer that reports evidence without an evidence fingerprint is refused as
   ungrounded. A refusal is returned as a result, never thrown: "you may not do that" is a fact worth handing back to the
   agent and recording, not a turn failure.

**Rationale.** The guardrail has to hold when the model ignores every instruction, when a role is misconfigured, and when
a future engineer registers the wrong tool — so the locks are placed where those three things happen. The capability
layer is *not* the guard: `PiqAgentIdentities` grants `Analytics.Execute`, which can persist an assessment, so a
capability check would authorize exactly the write the rule forbids. The keyword recogniser is deliberately a second
lock and not the first: on its own it is a heuristic over names, and the missing write surface is what actually makes
the rule true.

**Consequences.** The eight role contracts (`WI-0031`) attach `IAgentReadTool` implementations; a read tool must be named
as a read (`ReadTradeHistory`, not `TradeHistory`), because a name that opens with a write verb is refused — a false
positive costs a rename, and the failure surfaces in a test rather than in a score. Refusals are returned, not persisted:
the audit trail records a *turn*, and a role loop that receives a refusal is expected to carry it into its turn's detail,
which `WI-0092` builds. The tension between the identity grants and this rule is logged as `WI-0094`.

### DEC-058 — A role is a stored prompt contract and a tool allow-list; the executor attaches it, the message never does

*Date*: 2026-11-21 (WAVE-1.5) · *Status*: Accepted

**Context.** `WI-0031` asks for eight specialised agent classes with prompt contracts and tool interfaces. Eight classes
with a method each would have been the obvious reading, and the wrong one: what actually differs between the roles is
*the instruction* and *what each may read*, while the execution path — a turn, an audit row, a refusal — is identical. A
class per role would have duplicated that path eight times and made the instruction impossible to fingerprint or test.

**Decision.** A role is data. `AgentRoleContract` carries the role, the name its default identity already has, a purpose,
the instruction and the names of the read tools it may call; `AgentRoleCatalog` holds one contract per role and refuses
duplicates. `AgentTurnExecutor` attaches the contract's prompt to every ask — never the message, so a sender cannot write
another role's instruction — and because the request digest covers the prompt, an explanation can be traced to the exact
contract that produced it. `GuardrailedAgentToolRunner` refuses a call to a tool the calling role's contract does not
name, so the News Analyst cannot read the thesis, and no role can borrow another's reach by naming its tool. Five read
tools ship over the repositories the platform already has — `read-thesis`, `read-metrics`, `read-events`,
`read-attribution`, `read-memory` — and each answers with the *record's* fingerprint where the record has one (an
assessment's `EvidenceFingerprint`) and a digest of the facts it read where it does not.

**Rationale.** The behaviour that must differ between eight roles is which rows they read and what they are told about
them; the behaviour that must not differ is that a turn is recorded and a write is refused. Data keeps the differences
visible in one file a reviewer can read, keeps the identical parts in one place, and lets a test enumerate the eight
instead of instantiating them. Attaching the prompt in the executor rather than the envelope is the same argument as
`DEC-057`'s: the instruction is the platform's, not the caller's.

**Consequences.** Adding a role is a contract plus, at most, a new read tool; removing one is deleting its entry, and the
catalog refuses a role with two contracts rather than picking one. A contract naming a tool nobody registered gets a
refusal at call time rather than a startup failure — deliberate, because an engine whose tools are missing is still an
engine that records turns. The five tools are scoped, so a tool reads through the request's unit of work; that makes the
toolbox and the guardrail runner scoped too, which the host resolves per request. `read-metrics` reads the *recorded*
assessment and says so when there is none: attaching an explanation to a live calculation would produce a paragraph no
later reader could tie to a row.

### DEC-059 — The memory stores what has no other home, and one query ranks that beside the facts

*Date*: 2026-11-21 (WAVE-1.5) · *Status*: Accepted

**Context.** `WI-0033` asks for a repository that accumulates historical opportunities, original assumptions, events,
outcomes, post-mortems and lessons, searchable through PostgreSQL `tsvector`. Five of those six already live in SQL Server
with their provenance and are already reachable by identity, and `DEC-045` had already decided that the memory indexes
facts rather than copying them. What remained was the sixth — the interpretation a person writes down — and the question
of what a search actually returns.

**Decision.** A PostgreSQL table `memory_records` holds only what has no other home: post-mortems, lessons learned and
outcome narratives, with kind, an optional opportunity identifier, the symbol, title, narrative, the fingerprints of the
facts the narrative explains, the author and the two instants (occurred, recorded). Its `SearchVector` is generated from
title (weight A) and narrative (weight B). One function, `piq_search_memory`, ranks those records **and** the indexed
documents in a single `UNION`, returning an identifier, a source kind, a highlighted snippet, a rank, the opportunity and
the instant. `PostgreSqlMemoryRepository` returns those as `MemorySearchResult` — a projection, never a copy of the fact —
so a caller loads the live row from the store that owns it. `OpportunityId` is nullable on purpose: deleting an
opportunity removes its indexed projections and leaves the lesson attached to the identifier, because a lesson outlives
the position that taught it. A record that names neither an opportunity nor a symbol is refused (nobody could find it
again), and a record dated after the instant it was recorded is refused: that is a forecast, and the platform keeps no
forecast here.

**Rationale.** "Have we seen something like this before" is answered by ranking both halves together — a lesson the
platform wrote and a filing it ingested are competing answers to the same question. Returning identifiers rather than
rows is what keeps the single source of truth intact: the search can never be the place a stale number is read from, and
a fact that moves in SQL Server is never contradicted by a copy in PostgreSQL. Storing only the interpretation is the
narrowest possible reading of `DEC-045` that still makes the memory worth having.

**Consequences.** The table and the function ship in the versioned SQL script (`DEC-008`), so an environment must re-apply
`init_postgres_tsvector.sql` before it can store a lesson — the same step the search projection already needs. A memory
record is history: the routes record and read, and there is no update, because a lesson that can be quietly rewritten
teaches nothing; a correction is a new record. An `OpportunityId` may name a row that no longer exists, which is the
intended state rather than a dangling reference — the symbol travels with the record so it can still be found.

### DEC-060 — The variance engine judges the variance the platform recorded, and its calibration is a new fact in the memory

*Date*: 2026-11-21 (WAVE-1.5) · *Status*: Accepted

**Context.** `WI-0034` asks for an engine that compares actual outcomes against original expectations and "generates
post-mortem learning metrics to calibrate future confidence scores". Two questions had to be answered before the code:
what number is being judged, and whether calibrating writes a score. `DEC-054` had already made the recorded outcome
history — a retry is a no-op and a different value is refused — and `DEC-041`/`DEC-042` had already established that the
analytics own the numbers.

**Decision.** `ForecastVarianceCalculator` reads the expectations the platform recorded and, for the resolved ones, the
`Variance` **as recorded** — it never recomputes it, because an engine that recalculates the number it judges can
disagree with the row on file without saying so. It reports: how many expectations exist, how many are resolved, how many
carry a non-zero expectation and can therefore carry a percentage; the mean absolute miss, the signed bias and the worst
miss; realised accuracy as `100 − mean absolute miss`, floored at zero; and, when the stored confidence is supplied,
the calibration gap against a ten-point band with the verdict `OverConfident`, `UnderConfident`, `Calibrated` or
`Uncalibrated`. Unresolved expectations are not misses, and an expectation of zero is resolved but excluded from the
percentage arithmetic. Calibration does not touch `OpportunityMetrics.ConfidenceScore`, a thesis health score or any past
assessment: it records a Digital Investment Memory learning log (`MemoryRecordKind.OutcomeNarrative`, `DEC-059`) whose
narrative carries the arithmetic and the confidence the record would support next time, and whose evidence fingerprint is
the analysis's own.

**Rationale.** A score that the thing measuring it can edit is not a measurement — it is an opinion with a version number
that nobody can audit. Recording the proposal as a new row keeps every past confidence readable and makes the lesson
searchable, which is what "institutional learning" means once the memory exists. Reporting the signed bias beside the
absolute miss is what keeps "we were wrong by 5 %" apart from "we were consistently 5 % high": one is noise, the other is
a systematic error worth correcting next cycle.

**Consequences.** The loop is advisory and stays that way until a decision says otherwise: nothing automatically applies
the suggested confidence to the next assessment, because that would be a versioned calibration trail and an explicit
change to how a score is formed. The analysis is live on `GET /api/opportunities/{id}/forecast-variance` and records
nothing; `POST …/forecast-variance/calibration` records the learning log and answers `409` when nothing recorded can be
judged, because filling the memory with "we cannot tell yet" would defeat it.

### DEC-061 — `WAVE-1.6` ships the package-free client arm; the presentation stack stays an open procurement decision

*Date*: 2026-11-22 (WAVE-1.6) · *Status*: Accepted (human lead, session open) · **closed by `DEC-132`** (2026-11-28): the hand-written arm is the standard and no component system is procured

**Context.** Every item in `WAVE-1.6` as backlogged needs new external packages — MudBlazor, the Tailwind toolchain,
ApexCharts for Blazor, TradingView Lightweight Charts, Plotly, Mermaid, and bUnit if components are to be tested. `AGENTS.md`
§4 makes a package with licensing, security or platform impact a mandatory human sign-off, and `DEC-046` had already set the
precedent: an item's title naming a library is not an authorization to add it. The wave also arrived with nine items, and
`AGENTS.md` §7 forbids stretching one session across them.

**Decision.** No package is added in `WAVE-1.6`. The wave delivers the package-free arm — a hand-written shell bound to the
live API, the Category B components as typed Razor over the client's own dark palette, and the client's pure presentation
logic in a package-free `PIQ.Client.Shared` library so the score thresholds are genuinely unit-tested. The scope of the
session is **three items**: `WI-0035` (shell), `WI-0059` (Category B) and `WI-0045` (state container and disposal). The
six package-dependent items are re-scoped out of this session into four new waves —
`WAVE-1.17` (the six-zone dashboard, `WI-0036`), `WAVE-1.18` (ApexCharts + TradingView, `WI-0037`, and Plotly, `WI-0038`),
`WAVE-1.19` (Mermaid, `WI-0039`) and `WAVE-1.20` (workbenches `WI-0040` and `WI-0044`). The presentation stack itself
(MudBlazor version, Tailwind toolchain, each chart library, bUnit) remains unapproved and needs its own recorded decision
when a session actually executes those waves. The agent drawer ships as a frame with an explicit empty state: no route
exposes a recorded `AgentTurnRecord` (`POST /api/agents/execute` is `501` until `WI-0092`), so the feed arrives with that
item (`WI-0095`) and no endpoint is invented.

**Rationale.** The value of the wave is a client that renders recorded facts, and that value does not depend on which
component library draws the border: the hard constraints — no client-side analytic number, enums as names, every absence
visible as an absence, no secret in the bundle — are provable with no package at all. Approving five libraries at once to
spend a two-item session would also invert the procurement question: the licence, the version on .NET 10 and the Node
toolchain are cheapest to review when the wave that needs them is the wave being opened.

**Consequences.** `WI-0059`'s acceptance criterion "the components appear in the primary dashboard zones 1, 2 and 4" cannot
be met while `WI-0036` is deferred; it is amended to a preview page rendered from the same typed components, and the
dashboard criterion returns with `WAVE-1.17`. `PIQ.Client.Shared` is a new package-free project in `PIQ.slnx`, referenced by
the client and by `PIQ.UnitTests` — that reference is what makes the thresholds testable without bUnit. Component rendering
is not browser-automated in this session (no browser instrument exists), so the evidence is the zero-warning build, unit
facts over the shared library and integration facts over the same routes the client calls; that limit is recorded rather
than papered over. A later wave that approves bUnit adds rendering assertions, not new claims.

### DEC-062 — The WASM client reaches the API through a configured origin allow-list, and signs in with a typed-in development token

*Date*: 2026-11-22 (WAVE-1.6) · *Status*: Accepted (human lead, session open)

**Context.** `PIQ.WebAPI` maps no CORS policy, and `UsePiqSecurity` requires a bearer token on every business route. A Blazor
WASM client served from `http://localhost:5002` calling `http://localhost:5100` therefore fails twice — the preflight is
refused, and even a permitted request would be `401`. Adding a CORS policy is a security configuration change under
`AGENTS.md` §4; changing the host so the API serves the client would be a larger architectural step and would change how
the client is run (`project-specifications.md` §8.4).

**Decision.** The API gains a named policy fed by configuration (`PIQ:Cors:AllowedOrigins`), resolved at resolution time the
way every other PIQ key is (`DEC-004`, `DEC-011`). Development lists exactly `http://localhost:5002`; any other environment
lists nothing, so an unconfigured host allows no cross-origin caller rather than all of them. The policy allows any header
and any method — the client sends `Authorization` and `Content-Type` and needs `OPTIONS` — and **does not** allow
credentials: the token is a bearer value, no cookie is used, so `AllowCredentials` would widen the boundary for no gain. No
wildcard origin is ever valid. The client obtains its token from `POST /api/security/development-token` with a user name and
password typed at run time (the route the code actually exposes; the kickoff's `/api/security/login` was wrong), keeps it in
memory only — never in `localStorage`, never in `wwwroot/appsettings.json` — and production remains Entra ID.

**Rationale.** An allow-list is the narrowest policy that lets the two processes the developer actually runs talk to each
other, and configuration is what keeps the boundary deployable: the same assembly ships to an environment that allows
nothing. Refusing credentials is what makes the policy auditable — a credentialed wildcard is the classic CORS defect, and
this policy cannot express one. Keeping the token in memory matches the bundle's public nature (`AGENTS.md` §4, §8): the
WASM payload is downloadable, so anything compiled into it is published.

**Consequences.** A deployment that hosts the client on another origin must add that origin to `PIQ:Cors:AllowedOrigins`, and
a missing entry looks like a network failure in the browser dev tools, which is why the policy is logged at startup. A
refresh of the browser tab drops the token and the analyst signs in again; that is the intended cost of not persisting a
credential in a downloadable application. The development-token route stays Development-only (`Authentication:LocalDevelopment`),
so the production path is unchanged and no new authentication mechanism is introduced.

**Addendum — the second credential (`WI-0035`, same day).** Implementing the sign-in exposed a second checkpoint the decision
above had not accounted for: `PIQ:Security:RequireApplicationToken` is `true` in Development too, so the gateway demands a
per-request application token *as well as* the bearer token, and the development-token route itself is behind that
checkpoint. A WASM bundle cannot hold that token (constraint 5), so the client's sign-in form asks for it as a **typed**
credential alongside the user name and password, keeps it in the same in-memory store, and sends it as
`X-PIQ-Application-Token`. The checkpoint is left exactly as it is: no security configuration was weakened to make the
browser work, and the test host still proves an uncredentialed request is refused even from an allowed origin. How a
*production* browser client should obtain an application credential (a BFF, or a gateway that distinguishes the two token
kinds) is a real open question, logged as `WI-0097` rather than answered by widening this policy.

### DEC-063 — `WAVE-1.17` draws its chart zones as hand-written SVG; the charting stack stays unapproved until `WAVE-1.18`

*Date*: 2026-11-22 (WAVE-1.17) · *Status*: Accepted (human lead, session open)

**Context.** `WI-0036` names six zones and two of them look like chart work: Zone 4 (multi-factor intelligence radar) and
Zone 3 (quote and volume). `AGENTS.md` §8's baseline names ApexCharts, TradingView Lightweight Charts and Plotly, and the
backlog item's title names none of them — but `DEC-046` and `DEC-061` already settled what a title is worth: an item that
mentions a library is not an authorisation to add one, because a package with licensing, security or platform impact needs
a human sign-off (`AGENTS.md` §4). `WAVE-1.6` faced the same question with seven packages and delivered the package-free
arm; `WAVE-1.18` is the wave that exists to approve and integrate the charting stack.

**Decision.** No package is added in `WAVE-1.17`. Zone 4 is drawn as a hand-written SVG radar over the seven recorded
sub-scores: seven axes at fixed angles, one vertex per *recorded* sub-score, and a dimension the evidence could not score
is a **gap with its recorded reason** rather than a vertex at the centre. Zone 3 is drawn as a hand-written SVG price line
and volume strip over the recorded bars (see `DEC-064`). ApexCharts, TradingView, Plotly and Mermaid remain unapproved;
`WI-0037`, `WI-0038` and `WI-0039` keep their `WAVE-1.18` / `WAVE-1.19` scope.

**Rationale.** A radar is geometry over numbers that are already recorded: the angle is the dimension's position in the
platform's own order and the radius is the recorded sub-score mapped linearly into the canvas. Nothing in that needs a
charting library, and nothing in it computes an analytic number — which is the constraint a library would not have
relieved (`DEC-035`, `DEC-042`). Delaying the zones until a library is approved would delay the *dashboard* to protect the
*dependencies*, when the dashboard's value is that it shows what the platform recorded.

**Consequences.** The radar and the price panel are PIQ's own SVG and therefore PIQ's own accessibility, scaling and
disposal obligations; the geometry is a pure function in the package-free `PIQ.Client.Shared` library so it is unit-tested
without a browser (`DEC-066`). `WAVE-1.18` still owns the approved chart components (`PiqPriceChart` and the analytical
surfaces), and it is free to replace PIQ's SVG with a library behind the same recorded inputs. The dashboard does not
become the place a library is chosen.

### DEC-064 — Zone 3 reads a new recorded-bars route and reports the latest recorded close, not a live quote

*Date*: 2026-11-22 (WAVE-1.17) · *Status*: Accepted (human lead, session open)

**Context.** Zone 3 is "real-time technical quote and volume", and no route served `TradeBars` at all: the table is
recorded, the technical and historical dimensions read it, and `WI-0099` logged the gap while the `WAVE-1.17` seed was
written. Nothing in the platform holds a live quote — `MarketStatistics` carries `PreviousClose`, `Bid` and `Ask` but no
quote instant (`WI-0071`), which is why `DEC-038` made "current price" mean *the close of the latest recorded bar*.

**Decision.** `WAVE-1.17` builds `WI-0099` here: `GET /api/opportunities/{opportunityId}/bars` returns the recorded daily
bars (trading date, open, high, low, close, volume) ordered by trading date, with a `take` page limit applied to the most
recent sessions and the total recorded count beside them, so a caller can tell "the last 40 bars of 400" from "40 bars".
An opportunity with no recorded bar answers an **empty series with a note**, not an error, and an unknown opportunity
answers `404` like every other opportunity-scoped read. Zone 3 draws that series and labels its headline value the
**latest recorded close**, with the session it belongs to, rather than a quote.

**Rationale.** Building the route here is what makes the zone honest: the alternative — an empty state naming a missing
route — leaves the panel unable to show the one price record the platform actually holds, and `WAVE-1.18` would then have
to build both the route and the chart before it could draw a candlestick. The route is a read over an existing table with
an existing `(OpportunityId, TradingDate)` unique index, so it adds no migration and no write path.

**Consequences.** `WAVE-1.18` inherits a served series instead of owing one. The zone's copy says "recorded" everywhere and
names the last session it read, because a panel titled "real-time" would be a claim the platform cannot support
(`DEC-038`); `WI-0071` remains the item that would give the platform a quote instant. The route is a read capability
(`Opportunity.Read`) and is pinned by a test for its order, its page limit, its empty-series answer and its refusal.

### DEC-065 — Zone 6 keeps its empty state; `WI-0095` is re-scoped onto the durable sink and the runner it actually needs

*Date*: 2026-11-22 (WAVE-1.17) · *Status*: Accepted (human lead, session open)

**Context.** Zone 6 is the slide-out agent reasoning panel, and the drawer shipped in `WAVE-1.6` already renders a frame
and an explicit empty state. Reading the source narrows the gap: `AgentTurnRecord` is written only to
`InMemoryAgentTurnAuditSink`, whose own documentation says it "is not a claim that turns are persisted"; nothing in
`PIQ.WebAPI` enumerates turns; and `POST /api/agents/execute` answers `501`, so the host process records no turn at all.
A read route added on top of that would answer `[]` forever and would lose every row on restart — "recorded turns" is a
word that shape cannot honour.

**Decision.** `WAVE-1.17` does not build the turn route. The drawer keeps the empty state that names the gap, and the
dashboard's Zone 6 card names it too, with the same facts. `WI-0095` is amended in `backlog-index.md` to state its real
prerequisites — a durable turn sink (the Digital Investment Memory, per `DEC-045`) and the runner that actually executes
turns (`WI-0092`) — so the item is not picked up again as "a small read route".

**Rationale.** `DEC-036` and `DEC-057` forbid presenting an explanation without the recorded fact it explains, and an
in-process queue is not a recorded fact. Making turns durable is a storage decision (PostgreSQL writer, identity, retention)
and running turns is a runtime decision (`DEC-046` gates the model runtime, `WI-0092` the loop); packing either into a
dashboard wave would be the scope stretch `AGENTS.md` §7 forbids.

**Consequences.** Zone 6 ships as a real zone with an honest absence, and the wave's claim is narrower than its title:
the panel exists, the feed does not. `WI-0095` keeps `P2` and gains the dependency chain, so the wave that takes it knows
it is taking a storage and runtime item, not a controller action.

### DEC-066 — `WAVE-1.17`'s render evidence is the build, unit facts over the SVG geometry, and host facts over the routes

*Date*: 2026-11-22 (WAVE-1.17) · *Status*: Accepted (human lead, session open)

**Context.** `WI-0096` records that this project cannot assert that a component *renders*: no browser instrument exists in
the session and no component-test package is approved, so `WAVE-1.6`'s evidence was the zero-warning build plus unit facts
over `PIQ.Client.Shared` plus integration facts over the routes the client calls. A six-zone dashboard makes that limit
more uncomfortable, because the thing being claimed is visual.

**Decision.** No component-test package is added in this wave. Instead the parts of the rendering that can be *proven*
without a renderer are moved into the package-free `PIQ.Client.Shared` library as pure functions — radar vertex
coordinates, the gap an unavailable dimension leaves, the linear map from a recorded value to a canvas coordinate, the
volume strip's heights, the polyline a series produces — and unit-tested there, including the empty and single-value
cases. The validation record states plainly that the evidence is build + unit + host facts, and `WI-0096` stays `PROPOSED`
with bUnit and a browser harness named as its two routes.

**Rationale.** `DEC-061` established that the honest answer to "we cannot render it" is a recorded limit, not a package
adopted mid-wave to make a claim look stronger. Geometry in a pure function is genuinely testable: a radar vertex for a
recorded 56 at dimension index 2 is arithmetic a test can pin, and that is where the mistakes in a hand-drawn chart
actually live. What remains unproven — that the markup reaches the DOM — is exactly what `WI-0096` is for.

**Consequences.** The wave's tests grow in `PIQ.Client.Shared`, not in a new test project. If `WI-0036`'s acceptance
criterion is read as "prove the six zones render", this wave cannot meet it and does not claim to; the criterion it meets
is that every zone is bound to a recorded route, that every absence is rendered as a named absence in code a reader can
inspect, and that the geometry is proven. A later wave that approves bUnit adds rendering assertions, not new claims.

### DEC-067 — The dashboard's zones read opportunity-scoped surfaces, so the notification route gains a filter and the scorecard carries its recorded count

*Date*: 2026-11-22 (WAVE-1.17) · *Status*: Accepted (human lead, session open)

**Context.** Two of the dashboard's zones wanted to do platform work in the browser. Zone 5 reads
`GET /api/notifications`, which returned a global page ordered unread-first: filtering that page by `opportunityId` in the
client would silently show "none" whenever other opportunities filled the window, which is the class of dishonesty the
binding constraints forbid. Zone 4 must keep `AvailableDimensionCount` visible because a two-dimension composite is not a
seven-dimension one (`DEC-036`), and the scorecard projection did not carry the count at all — the client would have had to
count `IsAvailable` flags, duplicating arithmetic the platform already performs in `MoifScorecard.AvailableCount`.

**Decision.** Two additive read-surface changes, both recorded here because they touch routes rather than zones.
`GET /api/notifications` accepts an optional `opportunityId` and filters in the store, so the zone reads what it claims to
read. `OpportunityScorecardModel` and the recorded-assessment model each expose `AvailableDimensionCount`, projected from
the platform's own count (`composite.Scorecard.AvailableCount`, and the column the assessment row already stores), so the
client renders the count instead of deriving it.

**Rationale.** Both are the same principle from opposite sides: a number or a filter that the platform owns belongs on the
platform's side of the wire. Neither adds a migration, neither changes a write path, and both are additive — an existing
caller that omits the filter or ignores the field behaves exactly as before.

**Consequences.** The notification route's tests gain the scoped case: a notification for another opportunity is not
returned when the filter is supplied. The scorecard's tests pin that the count equals the number of `IsAvailable`
dimensions *and* equals the count stored on the assessment, so the two surfaces cannot drift. The client's contract tests
read both fields and prove the client never computes either.





### DEC-068 — ApexCharts for Blazor 8.0.0 (MIT) is approved for recorded breakdown series, served from the application's own origin

*Date*: 2026-11-26 (WAVE-1.18) · *Status*: Accepted (human lead, 2026-11-26; taken at `WAVE-1.18` session open, approved after delivery)

**Context.** `WI-0037` names ApexCharts for Blazor for return attribution breakdowns, and `WAVE-1.17` declined every chart package because none had been approved (`DEC-063`). `AGENTS.md` §4 makes an external dependency with licensing, security or platform impact a sign-off, and `DEC-061` fixed the precedent that a title is not an approval. The wave therefore had to decide the package before writing the component, with a version, a licence, a delivery mechanism and a disposal story it can actually honour.

**Decision.** `Blazor-ApexCharts` **8.0.0** is approved and referenced by `PIQ.Client.Wasm`. Its licence is **MIT** (the wrapper) and the bundled engine is **ApexCharts.js 8.8.1 core, also MIT**; ApexCharts 6.0's premium interaction modules (history, perspectives, link, ink, measure, contextMenu, storyboard) are **not referenced and not licensed here**, so no `LicenseKey` is configured, no premium feature is used and no watermark or commercial obligation is introduced. The package ships a first-class `lib/net10.0` build, so no compatibility shim is involved. Its JavaScript is delivered as **static web assets served from this application's own origin** — the wrapper's `blazor-apexcharts.js` is an ES module that imports its engine, and `PiqPriceChart` reaches it through the package's own module, so `index.html` carries no `<script>` for it and no CDN is involved. The optional `IApexChartService` is registered (`AddApexCharts()`) so the component's injected service resolves.

**Rationale.** The library draws what the platform recorded and nothing else: an attribution breakdown is three recorded percentages, and the chart's only job is to make them legible side by side. Self-hosting is what keeps the origin boundary unchanged — a CDN reference would be a second origin and a third party that observes every analyst's page load, which is unacceptable for a client that holds no secret but does hold a session (`DEC-062`, WAVE-1.18 constraint 5). Choosing the version with a `net10.0` target avoids a wrapper compiled for an older framework silently binding to a newer runtime.

**Consequences.** The client bundle grows by the engine plus its locale files; the published size is measured and recorded in the wave's validation rather than assumed. The wrapper owns its own chart instance and disposes it as a component, so this decision adds no interop surface of ours — the one hand-written surface belongs to `DEC-069`. `WAVE-1.20`'s workbenches may use the same service; any chart that needs a number the platform did not record is still forbidden (`DEC-035`, `DEC-070`).

### DEC-069 — TradingView Lightweight Charts 5.3.0 (Apache-2.0) is vendored into `wwwroot` behind one hand-written interop module

*Date*: 2026-11-26 (WAVE-1.18) · *Status*: Accepted (human lead, 2026-11-26; taken at `WAVE-1.18` session open, approved after delivery)

**Context.** `WI-0037` names TradingView Lightweight Charts for candlesticks, volume and moving averages. Unlike ApexCharts there is **no NuGet wrapper**: it is a JavaScript library, so approving it means choosing a version, a licence, a delivery mechanism and the C#↔JS contract that will dispose it. `AGENTS.md` §4 treats a vendored third-party asset as the same procurement question as a package.

**Decision.** `lightweight-charts` **5.3.0** is approved, **Apache-2.0**, and is **vendored** as `wwwroot/js/vendor/lightweight-charts.standalone.production.js` (198 600 bytes) with its licence beside it (`lightweight-charts.LICENSE`) and a comment in `index.html` naming version, licence and decision. It is loaded by a same-origin `<script>` tag and driven by **one** hand-written module, `wwwroot/js/piq-price-chart.js`, whose entire surface is `isAvailable()`, `render(elementId, rows) -> handle`, `update(handle, rows)` and `dispose(handle)`. The module maps one recorded row to one library shape and changes no value; the candle direction flag it colours volume with is the recorded `Close >= Open` comparison, computed in C# (`PiqCandleSeries`), not in JavaScript.

**Rationale.** Vendoring is the only mechanism that keeps the privacy boundary intact: a CDN would tell a third party which opportunities an analyst opened. One small module rather than a wrapper dependency keeps the disposal contract auditable — `DEC-071` — and keeps the chart's arithmetic in C#, where a unit test can reach it. Pinning the version and the file in the repository means a rebuild cannot silently change what draws the analyst's price history.

**Consequences.** Upgrading the library is a deliberate act — replace the vendored file, update the number in `index.html` and this decision, and re-run the interop contract test. `PiqChartInteropContractTests` pins the four exports, the disposal calls, the presence of the vendored file and its licence, and that no chart script is loaded from an absolute origin. The library is only as good as the rows it is given: no moving average is drawn (`DEC-070`).

### DEC-070 — The price chart draws no moving average: the platform records no moving-average series

*Date*: 2026-11-26 (WAVE-1.18) · *Status*: Accepted (human lead, 2026-11-26; taken at `WAVE-1.18` session open, approved after delivery)

**Context.** `WI-0037`'s title lists moving averages, and `WAVE-1.18`'s seed named the question the title hides: a moving average is **a number the platform did not record**. Computing it in the browser from recorded closes is exactly the client arithmetic `DEC-035` and `DEC-042` forbid — it would put a line on an analyst's screen that no recorded fact supports and that the API cannot reproduce. The honest options were a recorded series, no line with a stated reason, or an amendment naming a source the platform has.

**Decision.** **No moving average is drawn.** `PiqCandleSeries` projects recorded OHLCV only, `PiqPriceChart` states in the panel why the line is absent, and the recorded series the platform would need is logged as `WI-0102` (`PROPOSED`) — a moving average computed **on the platform**, with its own recorded rationale and evidence, the way every other derived number in PIQ travels with its evidence (`DEC-026`, `DEC-036`). The same rule governs the rest of the chart: no return series, no correlation, no volatility, no resampling. Every number plotted is a column the API returned.

**Rationale.** The wave exists to draw recorded facts, not to compute new ones; a chart library does not relieve the constraint, it only makes the violation look professional. `DEC-063` already refused a package for this reason, and refusing the *number* while accepting the *library* is the same principle applied one level down.

**Consequences.** `WI-0037`'s title overstates what the wave delivers, and the backlog records that (`WI-0037` is amended in its evidence). `WI-0102` is the item that would add the line, platform-side. A future workbench that wants an overlay asks the platform for a recorded series first.

### DEC-071 — One chart handle, one owner, released once: the JS-interop disposal contract `WAVE-1.20` inherits

*Date*: 2026-11-26 (WAVE-1.18) · *Status*: Accepted (human lead, 2026-11-26; taken at `WAVE-1.18` session open, approved after delivery)

**Context.** `WI-0045` established the client's disposal discipline for event subscriptions and `WAVE-1.17` added `PiqAgentDrawerState`; both were C#-only. A chart library registers a DOM node, a canvas, a resize observer and its own event handlers in the browser, and a Blazor component can be torn down mid-render — a navigation, a re-read, a session change. `WAVE-1.20`'s workbenches will host many chart instances, so the contract had to be decided once, before the first one.

**Decision.** **One handle, one owner, released once.**
*Ownership.* `PiqPriceChart` is the only place that holds an `IJSObjectReference` and the only place that holds a chart handle; no other component receives either. The JS module keeps the mapping and hands back a numeric handle, and it never stores a .NET reference.
*Re-render.* A parameter change (a new bar page, a re-read after a session change) calls `update(handle, rows)` through the existing handle. A second chart is never created for the same component instance; the element id is generated once per instance.
*Disposal.* `DisposeAsync` calls `dispose(handle)` and then disposes the module, clearing both fields **before** the awaits so a torn-down component cannot publish or update anything afterwards. `dispose` is idempotent and safe with a stale handle: it deletes the mapping, calls `chart.remove()`, and clears the container's children. `JSDisconnectedException`, `ObjectDisposedException` and `JSException` during teardown are treated as a teardown already in progress, not as defects.
*Failure.* If the vendored library is absent or the module throws, the component renders the **recorded SVG panel** (`PiqRecordedBarSeries`) and a sentence naming the reason. Zone 3 therefore keeps a drawn series and a named absence even when JavaScript does not cooperate, and it never shows an empty box.
*Zone 3.* `PiqPriceChart` replaces `PiqRecordedBarSeries` as zone 3's panel; the older panel survives as that failure fallback, so the dashboard's absence states are unchanged (`DEC-044`).

**Rationale.** The classic WASM chart leak is a handler or a chart that outlives its renderer; the second classic is a double dispose that throws during navigation. One owner, cleared fields before the awaits, and an idempotent JS dispose removes both. Deciding it in prose before the first instance is what lets `WAVE-1.20` add ten charts without re-litigating it.

**Consequences.** A component that needs a second chart owns a second handle and releases it the same way. The contract is pinned by `PiqChartInteropContractTests` (exports and disposal calls) and by inspection of `PiqPriceChart.DisposeAsync`; the browser behaviour itself remains build + unit + host evidence (`DEC-066`, `WI-0096`).

### DEC-072 — Plotly.Blazor 7.2.0 (MIT) is approved for the recorded risk surfaces; two of the four surfaces move to recorded sources and two are deferred with their read named

*Date*: 2026-11-26 (WAVE-1.18) · *Status*: Accepted (human lead, 2026-11-26; taken at `WAVE-1.18` session open, approved after delivery)

**Context.** `WI-0038` asks for an option volatility surface, a Greeks exposure heatmap, a correlation matrix and a Monte Carlo scenario distribution. The first three need numbers; the fourth needs a simulation the platform does not run. Reading the system of record changes the shape of the item: `OptionContracts` **is** a recorded table carrying `Strike`, `ExpirationDate`, `ImpliedVolatility`, `Delta`, `Gamma`, `Theta`, `Vega` and `Rho`, scoped to an opportunity by a shadow `OpportunityId` with a cascading foreign key — but no route served it, exactly as no route served `TradeBars` before `WI-0099`. The correlation matrix has no recorded source at all, and computing one in the browser is the forbidden arithmetic.

**Decision.** `Plotly.Blazor` **7.2.0** is approved and referenced by `PIQ.Client.Wasm` — **MIT**, bundling **plotly.js 3.7.0 (MIT)** as static web assets served from this application's own origin, with a `net10.0` build. `WI-0038` is amended to build the read it needs: **`GET /api/opportunities/{opportunityId}/option-chain`**, a read over the existing `OptionContracts` table with no migration and no write path (`IOptionChainRepository` → `OptionChainService` → `OptionChainEndpoints`, `Opportunity.Read`), exactly as `DEC-064` built the bars route inside its wave. `PiqRiskSurfaces` plots, from that read: a **volatility surface** and a **Greeks heatmap**, one recorded column at a time, one recorded option type at a time, with an unrecorded cell left empty and duplicate cells counted rather than averaged. The **scenario distribution** is rendered as the **recorded** bear/base/bull bands from `GET …/expectations`, labelled as recorded bands with no probability implied; a simulated distribution is deferred to `WI-0104`. The **correlation matrix** is deferred to `WI-0103`: it needs a correlation the *platform* computes and records over many opportunities' bars, which is a new domain analytic and a new read, not a client-side sum of squares.

**Rationale.** Two surfaces can be drawn honestly today and two cannot, and the difference is whether the platform recorded the number. Plotting a recorded implied volatility at its recorded strike and expiration is the same act as plotting a recorded sub-score on the radar (`DEC-063`); drawing a correlation from prices the client fetched is a different act entirely. Approving Plotly is justified by the two surfaces it can draw from recorded columns, and the library's 3D and heatmap traces are exactly those two — the deferred pair does not need a different library, it needs data.

**Consequences.** The option-chain route joins the route catalogue and is pinned by `OptionChainRouteTests` (order, scope, recorded values, empty-with-note, `404`, `401`). `PiqSurfaceGrid` owns the placement arithmetic and is unit-tested, including the gap and the collision, so "no interpolation" is a test rather than a comment. The scenario panel ships as recorded bands and says so in the interface; `WI-0103` and `WI-0104` name the two surfaces a later wave must earn. The bundle grows by plotly.js, measured in the validation record.

### DEC-073 — The roadmap order changes: hardening and the chart's missing line run before Mermaid

*Date*: 2026-11-26 · *Status*: Accepted (human lead, 2026-11-26)

**Context.** `WAVE-1.18` closed with the charting stack approved and integrated, and it left three things visible. First, reading
the domain while planning `WAVE-1.19` shrank that wave's honest scope: `Assumption` carries no parent/child link (a flat
`AssumptionId` / `Statement` / `ValidationStatus` / `ConfidenceScore` / `LastEvaluatedDate`) and the only recorded
event→expectation edge is `EventRecalibration.TriggerEventId`, so Mermaid can draw a status-grouped graph and a one-hop flow and
nothing more — a session whose likeliest outcomes are a small diagram or a recorded decline. Second, `WI-0100` is a **live
defect**: `Pages/OpportunityDetail.razor` selects the opportunity it just loaded while subscribed to `Session.Changed`, so it
issues an unbounded sequence of reads for as long as the page is open. Third, `WAVE-1.18` measured a cost it created — **10 primary
chart files / 7.27 MB** published, including a `plotly` build and 62 locale files the client never loads (`WI-0105`) — and the
gate still runs on whichever SDK the machine happens to have (`WI-0098`).

**Decision.** The delivery order becomes … `WAVE-1.17` → `WAVE-1.18` → **`WAVE-1.21` (Hardening & Cost Closure)** →
**`WAVE-1.22` (the recorded moving-average line, `WI-0102`)** → `WAVE-1.19` (Mermaid) → `WAVE-1.20` (workbenches). `WAVE-1.21` is
added as a hardening wave on the `WAVE-1.8` precedent (a wave inserted ahead of earlier-numbered ones); `WAVE-1.22` gives
`WI-0102` a wave of its own because a recorded analytic is not a chart task. No existing wave is renumbered and no closed
record is rewritten: the wave table is the roadmap, and its order is delivery order.

**Rationale.** Three of these four items are closure of something already delivered or already broken, and closure belongs
immediately after the wave that created it: a defect in a page an analyst uses outranks a diagram whose recorded inputs do not
exist, and a cost measured this week is cheapest to pay this week. `WI-0102` is the one number an analyst has now asked for twice
— the line `WI-0037`'s title promised — and it is a platform analytic, so it is the honest way to complete the chart. Mermaid
keeps its item and its wave; it simply stops occupying the front of the queue while it has less to draw than its title implies.
Ordering by what is recorded, not by the numeric label, is the rule `AGENTS.md` §7 already applies when it says the backlog's
wave table *is* the roadmap.

**Consequences.** `docs/handoff/Wave-1-21-Kickoff.md` is the next seed and `WI-0100` the entry item; `Wave-1-19-Kickoff.md` stays
valid and says it now follows `WAVE-1.21` and `WAVE-1.22`. `WAVE-1.21` adds no package, no migration and no route, so its
evidence is a defect fixed (one event per real change, none for a repeat, pages audited), a recorded decision on the bundle's
unused weight, and a pinned SDK the gate is re-measured against. If `WI-0105` cannot be trimmed without loosening the package,
the wave records the accepted cost rather than pretending it is zero.

### DEC-074 — The `SelectOpportunity` reload loop is fixed in the container; the pages are audited and left in place

*Date*: 2026-11-26 (WAVE-1.21) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `WI-0100` is a live defect: `PiqSessionState.SelectOpportunity` raises `Changed` on every call, changed or not,
and `Pages/OpportunityDetail.razor` subscribes to `Changed`, loads the opportunity, and then selects the one it just
loaded — so every successful load schedules another read, unbounded, for as long as the page is open. Two places can carry
the fix: the container (publish only on a real change) or the pages (never select what you loaded). The item's acceptance
criterion is the container's behaviour, but the caller audit is owed either way.

**Decision.** The fix is **in the container**; the pages keep their markup and their calls. `SelectOpportunity` publishes
only when the selection actually changes (`DEC-075`). Every caller in the client was audited, and the result is the
authority for "the pages that select what they loaded":

| Caller | What it does | Verdict |
| :--- | :--- | :--- |
| `Pages/SignIn.razor` `SubmitAsync` | Selects `null` after a successful sign-in, so a new session starts with nothing selected | Correct — a real change when something was selected, silent when nothing was. Keep. |
| `Pages/OpportunityDetail.razor` `LoadAsync` | Selects the opportunity it just loaded, while subscribed to `Changed` | **The defect's trigger.** With the container fixed the first selection is a real change (a deep link still updates the shell, the breadcrumbs and the drawer) and the second load publishes nothing, so the page settles after one extra read. Keep: on a deep link the page is the only place that knows the canonical identifier and symbol. |
| `Pages/Dashboard.razor` `OpenAgentDrawer` | Selects only when the analyst opens the agent drawer | Correct — a user action. Keep. |

`Shared/PiqNavDrawer.razor`, `Shared/PiqBreadcrumbs.razor` and `Shared/PiqAgentDrawer.razor` are **readers** of
`SelectedOpportunityId` / `SelectedSymbol` and never select; they are unaffected and keep receiving the event.

**Rationale.** The defect is the container publishing a non-change, and a page-level rule ("never select what you loaded")
leaves that contract wrong for the next caller while making the fix depend on every future page remembering a rule — the
class of defect that recurs. Fixing the container closes the class for every caller, present and future, and keeps the
event in its `WI-0045` role: one publish per real change, which is what the shell, the breadcrumbs and the drawer consume.
The page must keep selecting because it is the only component that knows the canonical identifier behind a route
parameter; without it a refresh would leave the shell showing nothing selected. What the fix removes is only the *unbounded*
part — the page costs at most one redundant read per navigation, and it stops there.

**Consequences.** `PiqSessionStateTests` gains facts that pin one event per real change and none for a repeat, so the loop
cannot be reintroduced silently. A page that selects what it loaded may read once more after a navigation; a page that
wants a re-render without a selection change asks the renderer, not the container. No page markup changed, so
`WAVE-1.18`'s components are untouched.

### DEC-075 — "The same selection" is the `(OpportunityId, Symbol)` pair, and a disposed container stays silent

*Date*: 2026-11-26 (WAVE-1.21) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `DEC-074` decides *where* the dedupe lives; this decides *what counts as a change*. An identifier alone is not
enough: a symbol can change while the identifier does not (a ticker rename, a corrected record), and a selection that
redraws the shell for a renamed ticker is a real change the analyst must see. The container also forgets its credentials
and stops publishing once `Dispose` runs (`WI-0045`), and the fix must not resurrect that path.

**Decision.** The selection is the tuple `(SelectedOpportunityId, SelectedSymbol)` and a call publishes **iff** the
incoming pair differs from the stored one — the identifier as `Guid?`, the symbol with `StringComparison.Ordinal`. In
full:

* A symbol that is `null` or whitespace is stored as `null`: "no symbol" and "an empty symbol" are the same absence, and
  `PiqAgentDrawer` already renders `SelectedSymbol is { Length: > 0 }`.
* A repeated identical selection publishes nothing and stores nothing; both properties keep their values.
* A clear (identifier `null`, symbol `null`) when nothing is selected publishes nothing; when something is selected it
  publishes once.
* The `_disposed` early return stays the **first** statement, so a disposed container neither stores nor publishes;
  `Dispose` still drops `Credentials.Changed`, forgets the token and clears the event.
* `SignOut` keeps its single publish through `Credentials.Forget()`: it clears both fields before the credentials raise,
  so the one event the drawer receives already sees the cleared selection.
* The four existing facts in `PiqSessionStateTests` keep passing **unchanged**.

**Rationale.** Publishing on a non-change is the defect; publishing on a real change is the contract every consumer
already assumes, and both halves of the pair are values the shell displays. Comparing the pair is the smallest rule that
cannot hide a visible change. Treating a blank symbol as absent keeps one representation of "nothing selected", so a
`null` and an `""` cannot make the container publish a change no user can see.

**Consequences.** `PiqSessionState` becomes the single answer to "did the selection change", and a future caller cannot
reintroduce the loop by selecting what it read. A consumer that needs a nudge regardless of change must ask for a render,
not for a selection. The disposal contract is unchanged and pinned by the existing facts.

### DEC-076 — The chart publish is trimmed: three artefacts the client cannot load leave the static web assets

*Date*: 2026-11-26 (WAVE-1.21) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `WAVE-1.18` measured the cost it created — **10 primary chart files / 7.27 MB** in a **381-file / 37.52 MB**
publish — and `WI-0105` asks whether that weight is trimmed or accepted. Reading the two packages decides it: what ships
is not what the wrapper can load. `Plotly.Blazor`'s `PlotlyChart` loads exactly **one** build, `plotly-3.7.0.min.js`
(**4 851 164** B, the full build, which is what a 3D surface and a heatmap trace need) or `plotly-basic-3.7.0.min.js`
(**1 119 926** B, scatter/bar/pie only) according to `UseBasicVersion`, which defaults to `false` and which **no PIQ
component sets**. `Blazor-ApexCharts`' wrapper is an ES module that imports `apexcharts.esm.js`, which imports
`apexcharts.full.min.js` — so that **1 362 629**-byte file *is* loadable and stays. The **49** locale JSON files (the
`WAVE-1.18` record says 62; the package ships 49) are not fetched by any PIQ chart: the engine carries its locales inside
the minified build, so only a configured locale path — and no PIQ chart sets one — reaches the files.
`js/features/ignite-ui.js` is imported lazily by `loadIgniteUI()` and only when the Ignite UI add-on is used, and
`css/apexcharts-ignite-ui.css` is referenced by nothing (`index.html` loads `css/app.css` and the styles bundle only).

**Decision.** **Trim**, by removing those `StaticWebAsset` items from the client project, with a comment naming this
decision. The removals are exactly three families:

* `plotly-basic-3.7.0.min.js` — the build the wrapper is not told to load and could not draw a surface with;
* `Blazor-ApexCharts/locales/*.json` — the 49 files nothing fetches;
* `Blazor-ApexCharts` `ignite-ui` — the feature script and its stylesheet.

Everything else the chart packages ship **stays**: the plotly full build, `apexcharts.full.min.js` with its ES-module entry
and wrapper, `apexcharts.css`, `plotly-interop`, and the vendored `lightweight-charts` with its licence. No package
version changes, nothing is downgraded, nothing is forked or re-vendored, and no chart behaviour changes.

**Rationale.** Trimming only what the client structurally cannot load leaves the approved packages (`DEC-068`, `DEC-069`,
`DEC-072`) untouched and removes a cost with no story. The alternative — accepting the whole distribution — was allowed by
the item, but "we ship a build we cannot load" is the one part of the 7.27 MB that is neither an engine nor a licence
question. What remains after the trim is two engines the client genuinely loads: plotly's full build (surface and heatmap)
and the ApexCharts engine, which are the price of the two surfaces and the attribution chart.

**Consequences.** The before/after count and size are measured and recorded in `docs/validation/validation-index.md`
(§ `WAVE-1.21`), not assumed. `PiqChartBundleTrimTests` pins the three exclusions, that the kept engines are *not*
excluded, and that no component sets `UseBasicVersion` or a chart locale — so restoring an artefact is a visible act with
a failing test, not a quiet config flip. A later wave that wants the basic build, a locale or the Ignite UI add-on removes
the corresponding exclusion and records why. `DEC-068`'s note that "the client bundle grows by the engine plus its locale
files" is superseded on the locale point by this decision.

### DEC-077 — `global.json` pins the 11.0.100 SDK feature band with `rollForward: latestPatch`

*Date*: 2026-11-26 (WAVE-1.21) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** The repository has no `global.json` and two SDKs are installed (**10.0.404**, **11.0.100**), so `dotnet build`
resolves the newest and the "zero-warning Release build" that gates every wave runs on whichever SDK the machine happens to
have. Older wave records were taken on 10.0.404; every gate since `WAVE-1.6`, including `WAVE-1.18`'s baseline and this
wave's, was measured on 11.0.100.

**Decision.** A repository-root `global.json` pins SDK **11.0.100** with `rollForward: latestPatch` and
`allowPrerelease: false`. That fixes the feature band to **11.0.1xx**: a later 11.0.1xx patch is accepted, and a different
feature band (11.0.2xx+) or a different major is refused with a message naming the pinned version. Pinning 10.0.404 was
rejected in this record: it would silently change the compiler and the analyzer set the "zero warnings" claim refers to, and
a rollback to 10.x is a bigger decision than this item.

**Rationale.** A gate is only a gate if the tool it measures with is the tool the record names. `latestPatch` is the
narrowest roll-forward that still accepts security and bug-fix patches of the validated band, so a rebuild next month does
not silently become a different compiler; a machine with only a different band fails loudly at the command line instead of
quietly producing a different warning set. The trade is deliberate: installing a newer feature band means editing the pin,
which is the act this item exists to require.

**Consequences.** `dotnet --version` from the repository root reports **11.0.100**, and the gate is re-run once against the
pin and recorded in the validation index. A machine without an 11.0.1xx SDK now fails with the SDK resolver's message
rather than building on 10.x; the fix is to install the band, and a future band bump is a recorded decision.

### DEC-078 — The moving average is recomputed on read; each served point carries its own evidence fingerprint

*Date*: 2026-11-26 (WAVE-1.22) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `WI-0102` leaves the storage question open — a stored per-session series or a recomputation over the recorded
bars — and the answer decides the change tier. A table, a write path and a stored fingerprint make this a **Significant**
change needing a human `GO` before the migration (`AGENTS.md` §4, §5); a read-only projection keeps it **Standard**. The
arithmetic is deterministic over recorded closes: one window and one set of recorded rows produce one number.

**Decision.** **Recomputed on read.** `MovingAverageSeriesCalculator` (in `PIQ.Domain.Analytics`) is a pure function over
`RecordedBarSeries`; `OpportunityBarService` calls it and serves its points; `TradeBars` stays the only table involved. No
migration, no schema change, no persisted row — therefore **no human `GO` is required** and the tier does not move. What
travels is the **evidence**, not a stored copy of the result: each point carries the window it read, the first and last
recorded session behind it, how many recorded sessions the window spanned, and a SHA-256 fingerprint of exactly those
sessions and closes (`DEC-039`: the digest hashes the evidence, never the clock). Two reads of the same rows produce the
same value **and** the same fingerprint, so a point can be checked against the bars without the platform having stored it.

**Rationale.** Persisting a deterministic function's output buys nothing an analyst can use unless it is also a
*recording* — a row saying "on this date the platform averaged these sessions" — and a recording needs a write path, a
schedule to run it, and a rule for a bar corrected after the row was written. None of those is in this item. The item's
guardrail is that the number be the platform's rather than the browser's, and a pure function served by the platform
satisfies it; the price of the alternative is a table, a migration and a standing "which row is current" question. The
fingerprint keeps the *recorded* part of the promise without the row.

**Consequences.** If a recorded bar is corrected, a later read's line changes and its fingerprint changes with it — the
honest behaviour for a derived number. `DEC-036` stores the composite's decomposition because the composite *is* stored;
the moving average is not stored, so nothing can go stale against the bars except a caller's own cache. A future item that
wants a durable moving-average history is a new `WI`, a migration and a **Significant**-tier decision; `WI-0102` does not
take that path, and no `GO` appears on the record because none was needed.

### DEC-079 — The window is named and served: MA-50 by default, `?window=` clamped 2…200, the label travels with the series

*Date*: 2026-11-26 (WAVE-1.22) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `DEC-070` refused "an average" that names nothing, and the kickoff names the same risk: an unnamed average is
the thing that decision refused. A window living only in the JavaScript would make the label a client fact, which is the
client arithmetic `DEC-035` forbids in another costume.

**Decision.** **A named window.** The platform default is **50 recorded sessions**
(`MovingAverageWindows.Default = 50`); the read accepts `window` and clamps it to **2…200** (`Minimum = 2` — one session is
not an average; `Maximum = 200`, beyond which the bounded read cannot fill the window). The response carries `Window` and
`Label` = `MA-{window}`, both computed **on the platform**, so the chart renders a name the API produced. One line per
read: several windows on one chart is a read-shape change, not an arithmetic one, and no analyst has asked for it.

**Rationale.** The name is what makes the line falsifiable — `MA-50` states how many sessions were read, and the same
read reports those sessions' dates. Configurability is bounded rather than free because the route's page limit and the
repository's 2 000-session ceiling already bound how much history can fill a window. The label is the one thing a future
workbench can print without inventing a number, which is why it belongs on the wire and not in the component.

**Consequences.** `PiqPriceChart` prints `MovingAverage.Label` and derives no window, no name and no count. A deployment
that wants a different default changes one platform constant and re-runs the gate, not the client. The label is part of
the API contract, pinned by the route test and by the client contract test. `DEC-070` is superseded **only** for the named,
platform-computed line; the rest of it (no return series, no correlation, no volatility, no resampling in the browser)
stands unchanged.

### DEC-080 — An uncomputable point is absent: no zero, no interpolation, and a session gap widens the window rather than voiding it

*Date*: 2026-11-26 (WAVE-1.22) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** The first `window - 1` sessions have no full window behind them, a series may be shorter than the window, and
recorded sessions may not be contiguous (ingestion can miss a day). Each case needs a stated answer, because the
forbidden ones are a zero and a line that starts at the first candle and pretends.

**Decision.** The domain emits a point **only** where `window` recorded closes exist behind it: the line starts at the
session whose index is `window - 1` and never earlier. A series shorter than the window produces **zero** points and a
note naming the shortfall; a read whose extra history was capped produces points from the first computable session and
says how many drawn sessions carry one. **A calendar gap does not void the average:** the window is `window` *recorded*
sessions, not `window` calendar days, so the point still averages recorded closes, and the gap stays visible because the
point carries the window's first and last recorded session dates and the session count it spanned. Nothing is
interpolated across a gap, no missing session is invented, and no point borrows a neighbour's close.

**Rationale.** Recorded sessions are the platform's unit of market history — `RecordedBarSeries` and the MOIF scorers read
the same rows — so turning a missing calendar day into a missing average would make the line vanish for a reason the
analyst cannot see, and filling it with zero would be the fabrication `DEC-035` forbids. Carrying the window's date span
is what makes "this average spans an unusually long period" legible instead of hidden.

**Consequences.** A reader of the wire can tell three absences apart: no section (nothing served), a section with zero
points and a note (not enough history), and a first point later than the first candle (the leading gap). The chart draws
exactly those and never a point of its own. Unit facts pin the full window, the leading gap, the short history and the
gap-in-sessions case; `PiqChartInteropContractTests` pins that the JS line takes its values from the payload unchanged.

### DEC-081 — The line travels on the existing bars read as an additive section, not on a sibling route

*Date*: 2026-11-26 (WAVE-1.22) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** A sibling `…/moving-average` route leaves `OpportunityBarSeriesModel` and its tests untouched; extending the
existing read keeps one page of truth. The kickoff states the trade: the second is cheaper to prove, the first is harder
to make inconsistent.

**Decision.** **Extend the existing read.** `GET /api/opportunities/{id}/bars?take=&window=` answers
`OpportunityBarSeriesModel` with an added `MovingAverage` section: `Window`, `Label`, `SessionsRead`,
`ComputablePoints`, `Points[]` and `Note`. `Bars` keeps its current meaning and every existing field keeps its wire
position. The capability is unchanged (`Opportunity.Read`); no route is added, renamed or moved.

**Rationale.** The line is a function of the bars on the same page. A sibling route would be asked with the same `take`
and would answer a second, independently-taken page, so the line and the candles could silently describe different
windows; one read makes "the line over these candles" a single fact. That is the cheaper *consistency* proof, and the
test cost is one extended contract assertion rather than a second route's worth of tests. `SessionsRead` is reported
separately from `Bars.Count` so the `take + window - 1` history the read used is visible (trap 1).

**Consequences.** Every consumer of the bars read receives a section it may ignore; the integration facts that predate
this wave keep passing unchanged because the addition is additive. A surface that needs a moving average without the
candles still pays for the bars read, which is a page of rows already indexed — not a second query. If a second window is
ever needed, the section becomes a list in one place rather than a second route.

### DEC-082 — The interop surface grows an argument, not an export: `render(id, rows, line)` and `update(handle, rows, line)`

*Date*: 2026-11-26 (WAVE-1.22) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `piq-price-chart.js` exposes exactly four exports (`isAvailable`, `render`, `update`, `dispose`) and
`PiqChartInteropContractTests` pins them. The line needs either another argument on the two drawing calls or a fifth
export, and the kickoff requires that be a deliberate act rather than a silent addition.

**Decision.** **An argument.** `render(elementId, rows, line)` and `update(handle, rows, line)` take the platform's series
as a second payload — `{ label, points: [{ time, value }] }` — and the module draws it as the library's line series,
labelled with `label`, or draws none when the series is absent or empty. The four export names are unchanged.
`PiqChartInteropContractTests` is **extended deliberately** with facts that the line is built from the payload's values
unchanged and that its label comes from the payload. `PiqChartPayloads` gains `PiqMovingAverageLine.From(...)`,
unit-tested, so the C# half of the payload is proven without a browser.

**Rationale.** A fifth export would make C# learn a second call *and* a second disposal path for the same chart
(`DEC-071`), and would let a caller draw candles and forget the line. One call taking both is a smaller surface and a
smaller chance of divergence. The JS still computes nothing: it maps `row.value` straight into the line's data, which is
the one place a browser could quietly average, so the contract fact pins exactly that.

**Consequences.** Any other caller of `render`/`update` must move in the same commit; there is one (`PiqPriceChart`).
`line` may be `null`, which is how "no line" is expressed — an explicit absence rather than an empty series that could
be mistaken for a computed one. `DEC-071`'s disposal contract (one handle, one owner, released once) is unchanged, and
the line shares the chart's single handle, so teardown still releases everything once.

### DEC-083 — Mermaid 12.3.0 (MIT) is vendored and lazily loaded from this application's own origin, behind one hand-written interop module

*Date*: 2026-11-26 (WAVE-1.19) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `WI-0039` names Mermaid and no Mermaid decision exists: `DEC-061` left the package question open, `DEC-063`
declined every chart package, and `WAVE-1.18` approved three engines *without* this one because a rendering engine is its
own decision (`DEC-068`, `DEC-069`, `DEC-072` are the precedent). Mermaid is a JavaScript library with no NuGet wrapper, so
the question is `DEC-069`'s shape — vendored file or CDN, and how it reaches the browser — plus one this wave adds: the
distribution ships every diagram type in a single **5 537 838 B** file, so *when* it loads is a decision of its own.

**Decision.** **Mermaid 12.3.0** (**MIT**, copyright Knut Sveidqvist) is vendored at `wwwroot/js/vendor/mermaid.min.js`
(SHA-256 `336DF803D87A38B70A01E736E666C8F7601D2CE42F5E47C8FAFE5D721074B9A3`), with its licence at
`wwwroot/js/vendor/mermaid.LICENSE` beside it, and driven by one hand-written module, `wwwroot/js/piq-mermaid.js`, with
four exports: `isAvailable()`, `render(elementId, source)`, `zoom(handle, factor)` and `dispose(handle)`. The engine is
loaded **lazily**: the module appends a same-origin `<script src="js/vendor/mermaid.min.js">` the first time a diagram is
rendered, so the 5.28 MB engine is fetched on the diagram page and nowhere else. No Mermaid `<script>` tag goes into
`index.html` and no CDN is used — a CDN is a second origin and a third party that observes every analyst's page load
(`DEC-069`, `WAVE-1.18` constraint 5). The **full UMD distribution** ships rather than a trimmed build: a trim means either
a bundler in the delivery chain or a hand-built, unreviewable artifact in the repository, and neither is honest at this
wave; the measured cost is recorded in the wave's validation and a trimmed build is logged as `WI-0111`.

**Rationale.** The library renders a string the platform composed from recorded rows; it computes nothing. Vendoring keeps
the origin boundary exactly where `DEC-069` put it, and one small module rather than a wrapper dependency keeps the
disposal contract auditable (`DEC-071`). Lazy loading is what makes a 5.28 MB engine acceptable at all: the dashboard and
every other page pay nothing for a diagram they do not draw, and the cost lands on the one page that asks for it, where it
is measured. Refusing a trim today is not a refusal to trim — it is a refusal to ship an artifact this repository cannot
rebuild, and `WI-0111` keeps the option open with a number attached.

**Consequences.** Upgrading is a deliberate act: replace the vendored file, update the version, hash and licence reference
in this decision, and re-run the interop contract test. `PiqMermaidInteropContractTests` pins the four exports, the vendored
file and its licence, the lazy same-origin script path, and that no script in the shell points at another origin. The
client publish grows by the engine plus its `.br`/`.gz` variants; the before/after figures are measured under the standing
method (`WAVE-1.21`'s rule) rather than assumed.

### DEC-084 — The assumption "tree" is the recorded status grouping, labelled as a grouping; the dependency edge is logged, not drawn

*Date*: 2026-11-26 (WAVE-1.19) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** The item's title says "thesis dependency trees", which implies a recorded parent/child relationship. The domain
records none: `Assumption` is a flat row — `AssumptionId`, `Statement`, `ValidationStatus`, `ConfidenceScore`,
`LastEvaluatedDate` — hanging off `InvestmentThesis.Assumptions` with no self-reference, and `GET /api/thesis/{opportunityId}`
serves exactly those five fields through `RecordedAssumption`. A tree drawn from that data is a structure the platform never
recorded — the same failing `DEC-070` refused for a number, and the one `DEC-073` recorded while planning this wave.

**Decision.** The diagram is a **status-grouped graph and it says so**. One root node stands for the living thesis (labelled
with its recorded health score); one Mermaid `subgraph` is emitted per **recorded** `ValidationStatus` value, in
`AssumptionValidationStatus.All`'s own order (`Unverified`, `Validated`, `Challenged`, `Contradicted`); one node sits inside
its group per recorded assumption; and one root→group edge per group is drawn, **labelled with the recorded status and its
recorded count**. That edge is the grouping and nothing else — the diagram's `accTitle`/`accDescr`, the sentence above the
canvas and this decision all state that the platform records no parent/child link between assumptions, so no dependency
edge is drawn. The Mermaid **source text is composed in C#** by a pure, unit-tested function with a tested label escaper;
the library's SVG output is inserted by the interop module, so no `MarkupString` ever carries a diagram and no recorded
statement is ever spliced into HTML by hand. A status outside the vocabulary cannot be stored (`ThesisInvariants` rejects
it) and would group under its own recorded name rather than be dropped.

**Rationale.** The kickoff allows exactly three honest answers — a flat list grouped by recorded status, a
generated-and-labelled grouping, or an amended item naming the missing link — and the second is the one that both draws
something and tells the truth. Drawing a plausible tree over a flat list is the failure mode the kickoff names, and a
decline would leave `WI-0039` with no evidence at all. Building the source in C# rather than in JavaScript is what makes
"no invented edge" a unit fact instead of a code-review opinion: the builder is the only thing that emits `-->`, and a test
asserts every edge it emits terminates at a group.

**Consequences.** "Thesis dependency trees" is amended in the item, not in the data. A real dependency tree needs a recorded
parent/child column, a migration and a **Significant**-tier decision; `WI-0109` carries the discovery with its acceptance
criterion. The grouping is deterministic, so the same thesis always produces the same source and the same picture.

### DEC-085 — A node's colour is its recorded confidence through `PiqScoreScale`, and an unassessed assumption is unknown, not red

*Date*: 2026-11-26 (WAVE-1.19) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** The item names green = valid, amber = strained, red = invalidated; the kickoff binds the colour to the one
threshold table (`PiqScoreScale`, `HealthyFloor = 75`, `CautionFloor = 50`) and to `DEC-044`'s rule that "never assessed" is
`Unknown`, not `Critical`. `ConfidenceScore` is a non-nullable column, so an assumption nobody evaluated stores `0` — which
the scale alone would paint red, claiming the platform measured something and found it wanting.

**Decision.** The **node class is `PiqScoreScale`'s answer for the recorded confidence**, and only when the assumption was
assessed: `LastEvaluatedDate is not null` → `PiqScoreScale.ToneFor(ConfidenceScore)` and
`PiqScoreScale.CssClass(tone)`; `LastEvaluatedDate is null` → `PiqScoreTone.Unknown`. No second threshold table is written:
the Mermaid `classDef` block uses the same four palette values the stylesheet already defines (`--piq-healthy`,
`--piq-caution`, `--piq-critical`, `--piq-unknown`). The recorded status stays fully legible — it is the group the node sits
in and it is printed in the node's label together with the recorded confidence — but it does not choose a colour.

**Rationale.** One answer to "what colour is 74" is worth more than two, and `DEC-063`/`DEC-070` already refused a second
numeric rule in the client. A status→colour map would be a second table with its own boundaries, its own tests and its own
way of disagreeing with the gauge beside it. The item's green/amber/red reading survives as text: the Contradicted group is
where every invalidated assumption visibly sits.

**Consequences.** An assumption recorded "Contradicted" with a confidence of 82 is drawn green *in the confidence reading* and
sits in the Contradicted group — two recorded facts shown as two recorded facts, and the panel says which is which. An
assumption recorded "Validated" with no `LastEvaluatedDate` is grey: the platform has no measurement to colour.

### DEC-086 — The event flow draws the two recorded edges and names the third that no row records

*Date*: 2026-11-26 (WAVE-1.19) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** The item asks for event-to-expectation flowcharts. Reading the schema and the reads settles what exists:
`EventRecalibration` records `TriggerEventId` (the event), `ImpactedAssumptionIdsJson` (the assumptions the event's text
implicated) and `AssessmentId` (the composite assessment it produced); `ExpectationRecord` records `CreatedDate`,
`ExpectationType`, `ExpectedValue`, `ActualValue`, `Variance` and `Status` and **no event identifier**, and the
recalibration row carries **no expectation identifier**. There is therefore no recorded event→expectation edge: the
kickoff's reading of `TriggerEventId` as an event→expectation link is not borne out — it supplies event→*recalibration*.
`GET /api/events/metadata` and `GET …/recalibrations?take=` serve those rows as they stand.

**Decision.** The flow draws **exactly the recorded edges**: `event → recalibration`, only where `TriggerEventId` is
recorded (`e0 -->|triggered| r0`), and `recalibration → assumption`, only for an impacted id that names an assumption in this
thesis's recorded list (`r0 -->|implicated| a3`). Assumption node keys are the keys the assumption graph uses, so the two
diagrams name the same recorded assumption identically. **No event→expectation edge is drawn**; the page states that no row
records one; and the missing read is logged as **`WI-0110`**. A recalibration with no recorded trigger is drawn alone and
counted; an impacted id that matches no recorded assumption is counted and stated, never given an invented label; and the
drawing is bounded to the **six most recent recalibrations**, a limit the page states beside the diagram.

**Rationale.** `DEC-070` refused a number the platform did not compute for the same reason the kickoff refuses a line
between two things that merely happened near each other: a flowchart's whole claim is that the arrow means something. The
two edges that *are* recorded are strong enough to be worth drawing — they answer "which event moved this score, and which
assumption did it implicate" from the audit row alone — and the third leg becomes a named absence and a backlog item rather
than a plausible arrow.

**Consequences.** When `WI-0110` lands a recorded event→expectation edge, the diagram grows one edge kind and its builder one
branch; nothing in this wave has to be undone. The bound of six keeps the diagram legible and is a presentation limit, not a
data limit — the route still serves twenty.

### DEC-087 — Both diagrams live on a dedicated page; zone 2 keeps its table and gains a link

*Date*: 2026-11-26 (WAVE-1.19) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** The kickoff calls zone 2 the natural home for an assumption diagram and names `/surfaces/{id}` as the
alternative. The dashboard's zone grid is `repeat(auto-fit, minmax(26rem, 1fr))`: a zone is a ~26rem column, and zone 2
already carries the thesis statement, three gauges, the assessment paragraph, the assumption table, risks and catalysts.
A Mermaid graph of `n` assumptions laid out in 26rem is either unreadable or a horizontal scrollbar inside a table-width
column, and two diagrams would double that.

**Decision.** A dedicated page, `Pages/ThesisMap.razor` at **`/thesis-map/{opportunityId:guid}`**, carries both diagrams at
full width. It reads two **existing** routes — `GET /api/thesis/{id}` and `GET …/recalibrations?take=` — and computes
nothing. Zone 2 of the dashboard gains a link to it beside the assumption table, the dashboard header gains one beside
"Risk surfaces", and the nav drawer's stale note (which still says the charting stack is pending) is corrected to describe
what exists. The page does not call `SelectOpportunity`.

**Rationale.** `/surfaces/{id}` is the precedent the kickoff names for "a component too large for a zone", and this is
larger: two diagrams, each of which needs the width of the page and a zoom control. Splitting the diagrams between the
dashboard and a page would make the flow unreachable from the graph and double the read surface; one page keeps both
diagrams, both absences and one sentence about what was recorded in the same place. The zone keeps the table it already
has — the table is the readable list of full statements, and the diagram is the shape.

**Consequences.** No new route and no new read: the page is a client composition of three reads that already exist, so the
integration surface is unchanged. Deep links are answered by the SPA fallback (`/thesis-map/{id}` → `200`), and the page's
empty states are its own: no thesis (`404`) → "no living thesis is recorded"; a thesis with no assumption → the named
absence; no recalibration → the flow's named absence.

### DEC-088 — Render evidence stays build + unit + contract + host facts, and "disposed" for a static SVG means node, listeners and handle gone

*Date*: 2026-11-26 (WAVE-1.19) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** Mermaid produces an SVG string at run time, which is exactly the kind of output build + geometry facts cannot
prove; `WI-0096` (a component-test package) is still `PROPOSED`, and the kickoff asks for the choice again. `DEC-071`'s
disposal contract already fixes one handle, one owner, released once — but its subject was a chart object with its own
`remove()`; a diagram whose output is a static SVG string has no such object, so "disposed" needs a definition before the
module is written.

**Decision.** **No bUnit and no new test package**; `WI-0096` is unchanged. The evidence is (1) **unit facts** over the
source builder — grouping, ordering, escaping, the absence of invented edges, colours and the unassessed rule; (2)
**interop contract facts** over `piq-mermaid.js` and the shell — the four exports, the vendored file and licence, the lazy
same-origin path, no CDN, and the disposal calls; (3) **host facts** — the published asset served from this origin with its
measured bytes, the deep link answering `200`; (4) a one-off **Node smoke** over a stubbed DOM (not committed), as
`WAVE-1.22` did for its interop. **"Disposed"** means: the handle is forgotten, the SVG node is removed from the container,
the appended `<script>` is left in place (the engine is process-wide and re-usable) but every listener the module attached —
wheel, pointer, keyboard — is removed, and the module reference is released. `dispose` is idempotent, safe with a stale
handle, swallows a library teardown failure, and a disposed component publishes nothing. The fallback names its reason and
renders the recorded list instead of an empty box.

**Rationale.** A component-test package would be a dependency decision of its own, and this wave has one package decision
already; adding a second because one component would be nicer to test is how procurement decisions get made by accident.
Defining "disposed" as *everything the module created* — node, listeners, handle — is `DEC-071`'s contract restated for an
output that has no object to call `remove()` on.

**Consequences.** Whether the diagrams paint remains build + unit + contract + host evidence (`DEC-066`). If `WI-0096` is
taken up, these two components are the natural first assertions: a container that receives an `<svg>` after render, and a
container that is empty after dispose.

### DEC-089 — No component system is approved for `WAVE-1.20`; the four workbenches are hand-written over the Category B set

*Date*: 2026-11-26 (WAVE-1.20) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `DEC-061` shipped the package-free arm and left MudBlazor, the Tailwind toolchain and bUnit unapproved. The
workbenches need a data grid, form controls and layout primitives, and `WI-0044`'s description names `MudDataGrid`. `DEC-046`
and `DEC-061` settled that an item's title naming a library is not an authorization; `DEC-063`, `DEC-069`, `DEC-072` and
`DEC-083` are the four precedents that did approve a package, each at the wave that needed it and each with a version, a
licence, a delivery mechanism and a disposal story.

**Decision.** **No package is added.** The four workbenches are composed from the components the client already has
(`PiqScoreBadge`, `PiqHealthGauge`, `PiqMetricTile`, `PiqStatusTag`, `PiqDimensionRadar`, `PiqEventTimeline`,
`PiqRiskSurfaces`, `PiqPriceChart`, `PiqMermaidDiagram`) plus hand-written Razor and the existing stylesheet. The screening
grid is a `<table>` over a pure projection (`PiqScreeningGrid`) whose filter and sort move recorded columns only; the memory
search is a form and a table over a pure projection (`PiqMemorySearch`). No MudBlazor, no Tailwind toolchain, no NuGet
reference, and therefore no new licence, delivery or disposal surface.

**Rationale.** The only two things the wave lacks are a table and a form, and adding a second visual system to draw them
would replace six working components, buy a procurement review nobody asked for, and grow a publish already measured at
232 files / 45 840 825 B. `DEC-061`'s test still holds: the hard constraints — no client-side analytic number, enums as
names, every absence visible, no secret in the bundle — do not depend on which library draws the border. A later wave that
wants MudBlazor opens with the `DEC-069` shape (version, licence, delivery, disposal) and that item is `WI-0114`.

**Consequences.** `WI-0044`'s description is amended: "with `MudDataGrid` screening" becomes a hand-written screening grid
over recorded columns. Sorting and filtering are presentation over recorded values and are unit-tested; a column the platform
does not record is absent, not invented. `/components` and the Category B palette remain the visual baseline, and
`PiqChartBundleTrimTests` is untouched because no client reference changed.

### DEC-090 — The workbench is read-only this wave: "editor" assembles recorded facts, and the write path is its own item

*Date*: 2026-11-26 (WAVE-1.20) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `WI-0040` says analysts "author, edit, monitor, and challenge living investment theses". Every client read is a
`GET`; `POST /api/agents/execute` answers `501`; the thesis write routes exist on the API but no client path carries them, and
a write needs a capability check, an audit row and the application-token + bearer pair the gateway requires. The kickoff
warns specifically against half-building a form that cannot save.

**Decision.** Workbench 1 ships **read-only**. It assembles the recorded thesis statement, lifecycle state and available
transitions, the assumption health meters, the recorded expectation assessment, the event and recalibration timeline and the
agent drawer's named empty state, and it says in words that authoring is not exposed to this client and why. No control on
the page edits a recorded fact: the controls are links, the drawer button, and the screening grid's filter and sort. The
write path is logged as **`WI-0112`** — a thesis-authoring route for the browser client: route shape, capability, audit row
and the credential story (`WI-0097` is the deployed-client half of the same gap).

**Rationale.** A form that cannot save claims a capability the platform does not expose, and the analyst discovers the lie
at the moment of submission. A read-only screen that names the absence is both smaller and truer, and it does not pre-empt
the route decision that `WI-0112` has to make on its own tier.

**Consequences.** `WI-0040`'s acceptance criterion is amended from "analysts can author, edit, monitor and challenge" to
"monitor and challenge from recorded facts; authoring is `WI-0112`". The page states the limit, so a read-only workbench
cannot be mistaken for a broken one, and the drawer's empty state is inherited rather than invented (`DEC-065`).

**Amended 2026-11-29 — two writes, each recorded by its own decision.** The read-only posture stands for every other
surface. The client carries exactly two writes, and neither is implied by the code: `POST /api/opportunities` (onboarding
a ticker, `DEC-144`, `WAVE-3.19`) and `POST /api/opportunities/{id}/archive` / `…/restore` (archiving and restoring one,
`DEC-146`, `WAVE-3.21`). Both are the platform's own routes under `Opportunity.Update`, both are reversible, and the
client still holds no credential, no cache and no storage key beyond `piq-theme`, `piq-session` and `piq-trace`. Every
other edit — authoring a thesis (`WI-0112`) and purging a ticker (`WI-0196`) — remains out of the client's reach.

### DEC-091 — Render evidence stays build + unit + host facts; no component-test package ships with this wave

*Date*: 2026-11-26 (WAVE-1.20) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `WI-0096` (a component-test package) is still `PROPOSED`, and the kickoff asks the question for the third wave
running. `DEC-066` and `DEC-088` recorded the same answer for charts and diagrams.

**Decision.** **No bUnit and no new test package**; `WI-0096` is unchanged. The evidence is (1) **unit facts** over the four
new projections and the two new client reads — which is where composition decisions actually live (which recorded column a
column shows, what an absent read becomes, what a filter may touch); (2) **host facts** — every workbench deep link answers
`200` from the SPA fallback and the served assets are the published ones; (3) the **zero-warning Release build** and both
suites recorded as numbers; (4) a **secret scan** over the whole publish.

**Rationale.** A workbench is composition, and composition is exactly what the projections can pin without a renderer: "the
grid shows the recorded value and sorts it" is a fact about `PiqScreeningGrid`, not about a browser. bUnit would prove that
Razor emits a `<td>`, which the compiler already guarantees, and would be a dependency decision taken to answer a question
this wave does not have. Adding it here would also make three waves' recorded limits inconsistent at once.

**Consequences.** "The workbenches render" remains build + unit + host evidence, stated as such (`DEC-066`, `DEC-088`). If
`WI-0096` is taken up, the workbench pages are the natural first assertions: a page that receives a named absence for each
failed read, and a grid row count equal to the recorded page's.

### DEC-092 — The bull/base/bear panel draws the recorded assessment; nothing is authored and no band is derived

*Date*: 2026-11-26 (WAVE-1.20) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `WI-0040` names an "expectation scenario builder (bull/base/bear confidence vs. predictability)". The platform
already computes and records those bands (`DEC-042`: `ExpectationGovernanceCalculator` records anchor, dispersion and the
three scenarios against an evidence fingerprint), and `DEC-035` forbids the client from deriving an analytic number. A
builder that lets an analyst *author* a scenario is a write, which `DEC-090` puts out of scope.

**Decision.** The scenario section is a **recorded-assessment panel**, not a builder. It renders the platform's recorded
anchor, dispersion, bear/base/bull, resolved share, expectation counts and rationale exactly as `GET …/expectations`
serves them, with the assessment's calculation instant and evidence fingerprint; when `IsAssessable` is false it renders the
platform's own rationale and the recorded counts as the named absence. There is no slider, no input, and no arithmetic: no
band is interpolated, widened or labelled here.

**Rationale.** A builder with three editable numbers would have to do one of two forbidden things — recompute a band in the
browser (`DEC-035`) or persist an authored one through a route the client does not have (`DEC-090`) — and a third,
subtler one: imply that the panel's numbers depend on the slider. The recorded panel is the honest half, and "author a
scenario" belongs with the write path.

**Consequences.** The page's caption says a scenario is what the platform recorded, names the recorded counts it was built
from, and points at `WI-0112` for authoring. `PiqExpectationPanel` is a pure projection and its facts pin that an absent
band stays absent and that "not assessable" is never rendered as a zero band.

### DEC-093 — The screening grid reads one recorded page, and exactly one live scorecard when the analyst asks for it

*Date*: 2026-11-26 (WAVE-1.20) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `GET /api/opportunities` serves a page of canonical rows whose thesis figures (health, confidence,
predictability, counts, lifecycle) are recorded columns. The seven MOIF sub-scores are *not* on that read: they travel per
opportunity on `…/metrics/dimensions`, which is a live computation and records nothing. A screening grid that showed seven
sub-score columns would have to issue one read per row — fifty requests the analyst never asked for — and a column the
platform does not record would be worse still.

**Decision.** Workbench 2 reads **one recorded page** (`skip`/`take`, default 50) and renders exactly its recorded columns.
Selecting a row publishes the selection through `PiqSessionState.SelectOpportunity` (`DEC-074`) and reads **one** live
scorecard for that row on demand, with its own loading state, its own absence and a sentence saying the scorecard is live
and records nothing. The grid never fans out: the page's request count is one page read plus, at most, one scorecard read
for the row on screen. `AvailableDimensionCount` in the detail is the platform's count, printed, never recomputed.

**Rationale.** "Screening" here means *finding a recorded row*, and the recorded page is the platform's own filter over its
own canonical rows; inventing a client-side ranking over live scores would be the analytic number `DEC-035` forbids and the
fifty-request defect the kickoff names. Reading one scorecard for the row the analyst chose is what the dashboard already
does, and it keeps the latency and the request count legible.

**Consequences.** The grid's filter and sort are presentation over recorded values (text match, ordering) and are pinned by
unit facts, including the tie-break and a missing date sorting last. The paging controls carry `skip`/`take` and print the
platform's `TotalCount` beside the page size. A column for the seven sub-scores would be a read-shape change and is not made.

### DEC-094 — Workbench 4 searches the memory through the existing route and draws the catalogue's missing read as an absence

*Date*: 2026-11-26 (WAVE-1.20) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** `GET /api/memory/search` exists, requires `Opportunity.Read`, and answers
`{ query, results, note }` where each hit carries `referenceId`, `source` (`MemoryRecord` or `IndexedDocument`), `title`,
`snippet`, `rank`, `opportunityId` and `occurredAt`; the snippet's matched fragment is delimited with `<mark>` tags.
`GET /api/memory/records/{id}` exists too. **No API route serves `Edam.Data.Catalog` documents**: the catalog is composed in
the host, so the workbench's "catalogue viewer" has no read to bind.

**Decision.** The client gains **two read methods over routes that already exist** — `SearchMemoryAsync(q, take,
opportunityId, kind)` binding the route's own four parameters, and `GetMemoryRecordAsync(id)` — and **no route is added**.
Hits are projected by a pure `PiqMemorySearch` that strips the `<mark>` delimiters, decodes the five XML entities, labels
the source kind in words and never returns markup: the snippet is rendered by Razor as text, so a record whose own narrative
contains `<script>` is shown, not executed. The catalogue viewer states that the platform composes the catalog in the host
and serves no read for it, and the missing read is logged as **`WI-0113`**.

**Rationale.** Two methods over existing routes are a client read, not a route change, and the precedent runs the other way:
`DEC-064` built a route when the client needed one, and `DEC-072` built the chain read; here the read exists and only the
client path is missing. The snippet is the one place in this wave where server-side text could become markup, so the
projection owns the rule and a unit fact pins it rather than leaving it to whichever component happens to render it.

**Consequences.** `PiqApiClient` carries 14 read methods; `PiqApiClientTests` pins the two new paths and their query shape.
The catalogue absence is a sentence with the reason and a link to the memory search that *does* work — not an empty box — and
`WI-0113` records what a catalog read would need (a route, a projection, and Edam's own identity rules).

### DEC-095 — Stage 2 and Stage 3 run as four grouped sessions, and Stage 2 is authorized to open

*Date*: 2026-11-26 · *Status*: Accepted (human lead, explicit direction) · *Authority*: Level 1

**Context.** `AGENTS.md` §7 fixes one Wave per session, and Stage 1 held that boundary for 22 waves over 23 sessions (two of
them refinements). Stage 2 (`EPIC-201`–`EPIC-204`, 16 items across four waves) and Stage 3 (`EPIC-301`–`EPIC-303`, 12 items
across three waves) are `DEFERRED` and have **no work-item breakdown at all** — the backlog holds a wave table per stage and
nothing below it. The human lead proposed running each *stage* as one session to reduce session count. A stage-sized session is
the monolith §7 was written against: Stage 2 alone carries four package decisions (MassTransit, RabbitMQ, ML.NET, Docker/AKS),
each **Significant**-tier under `AGENTS.md` §4/§5, and a session that runs 16 items would write its own closure from a context
that has moved on.

**Decision.** Stage 2 and Stage 3 are delivered in **four grouped sessions**, each covering coupled neighbour waves, each
grouped **up front** in the backlog's stage section (never discovered at the end):

| Session | Wave range | Waves | Why grouped |
| :--- | :--- | :--- | :--- |
| `Stage-2-Wave-2.1..2.2` | `WAVE-2.1` … `WAVE-2.2` | 2 | The bus exists for the pipelines; one architecture decision (transport, envelope, security) covers both |
| `Stage-2-Wave-2.3..2.4` | `WAVE-2.3` … `WAVE-2.4` | 2 | Both consume recorded history; each is independently shippable, so the session may split if the first outgrows its budget |
| `Stage-3-Wave-3.1..3.2` | `WAVE-3.1` … `WAVE-3.2` | 2 | The calibration loop consumes the ML engine's scores; the engine's contract is the loop's input |
| `Stage-3-Wave-3.3` | `WAVE-3.3` | 1 | Deployment touches security, configuration and infrastructure; it is a `Significant` change on its own |

`Stage-2-Wave-2.1..2.2` is **authorized to open** (this decision is that Level-1 authorization, `AGENTS.md` §4). Its seed is
`docs/handoff/Wave-2-1-2-2-Kickoff.md`; `WAVE-2.1` and `WAVE-2.2` move from `DEFERRED` to `PROPOSED` in the master table, and
the remaining three groups stay `DEFERRED` until their own authorization. **Each group opens with an analysis that creates its
work items** — Stage 2/3 have none — allocating from **`WI-0116`** onward in one block, so two groups cannot collide on ids.
`AGENTS.md` is not amended: §7's right-sizing clause already permits a grouped range, and this decision is the recording it
requires.

**Rationale.** Grouping saves the per-wave closing ceremonies (validation section, closure record, kickoff, handoff) — four of
those instead of seven — while keeping a hand-off point between architecture shifts. Running a whole stage as one session would
save three more documents and lose the two things that make the seam work: a closure written while the wave's context is still
live, and a next session that starts from a document rather than from the previous session's memory. The package decisions are
the real cost in Stage 2/3, and each one needs its own recorded answer; a stage-sized session would batch them, which is exactly
how `DEC-061`'s procurement question stayed open for three waves.

**Consequences.** Stage 2/3 waves gain **session-plan blocks** in `backlog-index.md` §4 and §5 and per-wave master-table rows
**when** their analysis writes the wave sections (the rows and the sections must land in the same edit, or
`Verify-SessionSeam.ps1` check 4 fails). Each group still closes the full seam: a validation section or closure record, the
handoff and history row, and a kickoff for the next group. A group that outgrows its budget splits mid-session and says so
(`AGENTS.md` §7), which is why `2.3..2.4` is the first candidate for a split. `WI-0116` is reserved as the start of the Stage-2
item block.

### DEC-096 — MassTransit 8.5.7 (Apache-2.0) with the RabbitMQ transport is the agent bus; MassTransit 9 is declined on its licence

*Date*: 2026-11-26 (WAVE-2.1) · *Status*: Accepted — taken at session open on the human lead's authorization to open
`WAVE-2.1..2.2` (`DEC-095`), with the package facts recorded for the `AGENTS.md` §4 sign-off; reversible by removing one
project reference and one compose service

**Context.** `EPIC-201` names MassTransit and RabbitMQ, and `DEC-046`/`DEC-061` settled that a title is not an
authorization. MassTransit's licensing changed at the 9.x line: `MassTransit` **9.3.0** carries no SPDX expression, only
`licenseUrl https://massient.com/license`, and its copyright reads "Massient, Inc." — a commercial licence under a
different vendor. **8.5.7** carries `<license type="expression">Apache-2.0</license>` in its own manifest and ships a
first-class `net10.0` target. The transport package `MassTransit.RabbitMQ` **8.5.7** is Apache-2.0 too, and pulls
`RabbitMQ.Client` **7.2.0**, whose manifest offers `Apache-2.0 OR MPL-2.0` (PIQ takes Apache-2.0). The broker image is
`rabbitmq:4.1.8-alpine` (RabbitMQ server is MPL-2.0).

**Decision.** The agent bus uses **`MassTransit` 8.5.7** and **`MassTransit.RabbitMQ` 8.5.7**, both pinned exactly, in a
new `PIQ.Messaging.RabbitMq` project that implements the PIQ-owned `IAgentMessageBus`. MassTransit 9 is **declined** for
this wave: a commercial licence is a procurement decision with a cost and a contract, not a version bump, and nothing this
wave needs exists only in 9.x. Delivery is NuGet from nuget.org, plus the pinned compose image; disposal is
`StopAsync` + `DisposeAsync` on the bus, plus the container's own singleton disposal.

**Rationale.** The bus is a transport, and the platform's value is not in which broker library carries an envelope. The
8.x line is the last Apache-2.0 line, targets .NET 10, and is the version whose licence can actually be read from the
package the build restores. Pinning the patch and recording the transitive client's licence keeps the dependency
reviewable; choosing 9.x would have required a commercial agreement this session cannot sign. The abstraction is the
durable part: `MassTransitAgentMessageBus` is one class behind one interface, so replacing it is a project, not a rewrite.

**Consequences.** `PIQ.AgentEngine` and every consumer name only `IAgentMessageBus`; `MassTransit` appears in
`PIQ.Messaging.RabbitMq` and nowhere else (the composition root names the registration extension). Upgrading to the 9.x
line later is a recorded procurement decision and a one-project change. The package sign-off `AGENTS.md` §4 requires is
recorded here as pending human ratification; the change is reversible without touching an application write path.

### DEC-097 — The bus coexists with the in-process channels; delivery is at-least-once with a bounded duplicate window

*Date*: 2026-11-26 (WAVE-2.1) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** Phase 1's `System.Threading.Channels` transport is delivered and unit-tested: `AgentChannelRouter` owns a
bounded inbox and a bounded replies queue per role, and the eight agent test files are written against it. A broker
changes the delivery semantics the router was written for — a message can arrive twice, and a consumer that dies after
handling but before acknowledging sees it again. The kickoff names the failure to design out: a second delivery path that
silently bypasses the guardrails.

**Decision.** The bus **coexists** with the channels; it does not replace them. `PIQ:Agents:Bus:Transport` selects
`inprocess` (the default) or `rabbitmq`, and both implementations satisfy the same `IAgentMessageBus`, so the publisher,
the pump and the collaboration coordinator are transport-independent. The broker does not get its own turn path: a
bus-delivered request is executed by the same `AgentTurnExecutor`, which is the only place a model is consulted and the
only place an audit row is written, and tools are reachable only through `GuardrailedAgentToolRunner`. Delivery is
**at-least-once**; the platform admits a content-derived `MessageId` once per process within a bounded ledger window
(`PIQ:Agents:Bus:DedupeWindow`, default 4096). The ledger is not a distributed exactly-once claim and this decision does
not make one: beyond the window a redelivery runs again and writes a second audit row with the same correlation, which is
visible rather than hidden.

**Rationale.** Replacing the channels would break the premise of eight test files and the deterministic path that runs
without Docker; wrapping them would leave one transport untested. Two implementations of one interface is the shape the
connectors already use for providers (`AGENTS.md` §8, priority 5), and it keeps "which transport" a configuration fact.
The dedupe window is the honest half of exactly-once: it catches the broker's ordinary duplicate within a process, and it
does not pretend to solve the distributed case.

**Consequences.** `InProcessAgentMessageBus` decorates `IAgentChannelRouter` and applies the same ledger, so a duplicate
fact is written once for either transport. A future durable idempotency store is a separate item if the platform ever
needs it; no table, no migration and no distributed lock ships here.

### DEC-098 — The broker is the compose group's, and a suite that cannot reach it fails loudly

*Date*: 2026-11-26 (WAVE-2.1) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** The integration suite already requires the compose group (PostgreSQL, the catalog MSSQL instance). The
alternatives were a Testcontainers-style package — a second package decision, and a Docker-socket dependency the suite
does not otherwise have — or the compose broker the developer already starts. A suite that silently passes because
nothing was listening is worse than one that fails, which the kickoff states plainly.

**Decision.** Bus facts run against the **compose broker**, on `localhost:5672` with the credentials in the git-ignored
`.env`. No Testcontainers package is added. The integration host sets `PIQ:Agents:Bus:Transport=rabbitmq` and a fixed
test queue prefix (`piq.agent.tests`); the broker facts catch an unreachable broker and fail with the
`docker compose up -d` instruction and the underlying reason, exactly as the catalog facts do. The queues are **durable**
with a fixed test namespace, and every fact consumes what it publishes. Autodelete and non-durable receive endpoints are
not available here: MassTransit 8.5.7 + RabbitMQ.Client 7.2.0 fail every later send with a disposed channel when a
receive endpoint is non-durable or auto-deleted, so a per-run prefix would leave sixteen queues behind on every run while
a fixed namespace reuses them. That constraint is recorded in the architecture document, not worked around silently.

**Rationale.** Consistency is the argument: the suite already fails when PostgreSQL or the catalog is absent, and the
broker is now part of the same solution group. Testcontainers would add a package, a socket mount and a second lifecycle
to manage, to reach a container the compose file already defines. Failing loudly is the only honest gate: a skipped bus
fact would let the wave claim a round trip it never made.

**Consequences.** `docker compose up -d` is a prerequisite for the full integration suite, documented in the README, the
handoff and the architecture document. Production defaults to `inprocess`, so a host without a broker still starts and
answers; only a host configured for `rabbitmq` attempts a connection, and it does so on first use, not at startup.

### DEC-099 — The envelope is the whole bus contract: names on the wire, identity verified on receive, no tool and no credential

*Date*: 2026-11-26 (WAVE-2.1) · *Status*: Accepted (taken at session open, before the first edit)

**Context.** HTTP carries the application token plus the bearer pair and a capability check; a broker message carries
neither. The kickoff asks what an envelope must assert and where it is validated, and the trap list warns that Newtonsoft
and System.Text.Json can disagree about an agent role's name. The guardrail must still refuse a score write on the bus
path (`DEC-046`, `WI-0094`).

**Decision.** The bus contract is the existing `AgentMessageEnvelope` and nothing more: `MessageId`, `CorrelationId`,
`Sender`, `Recipient`, `Kind`, `Input`, `EvidenceFingerprint`, `OpportunityId`, `Text`. Role and kind cross the wire as
**names** (the enum member names), mapped explicitly by a PIQ-owned codec, so no serializer setting can change the wire
shape and an unknown name is refused rather than guessed. On receive, `AgentMessageEnvelope.Restore` recomputes the
content-derived `MessageId` and refuses a mismatch, an empty correlation, two equal roles, a blank input or an undefined
kind. **No credential travels on the bus** and no broker credential is read from the envelope: the broker connection is
host configuration from `.env`, and the application token/bearer pair never leaves HTTP. **No tool name, capability or
write field exists on the envelope** — a message cannot express a tool call, so the bus cannot become a second path to
one. The turn's authority is the role's contract, read from `IAgentRoleCatalog` by the executor, not from the message.

**Rationale.** Identity that is derived from content is verifiable by the receiver; identity assigned by a broker is not.
Keeping the envelope closed is what makes "the bus does not bypass the guardrail" structural rather than a promise: there
is no field to carry a write. The serializer decision is made by not depending on a serializer's enum policy at all.

**Consequences.** A wire-compatibility break is a contract change and needs a version field (the codec carries `Version`
= 1 and refuses an unknown value). `AgentMessageEnvelope`'s public property set is pinned by a unit fact, so adding a
write-shaped field to it becomes a test failure rather than a quiet widening of the bus contract.

### DEC-100 — The pump is `AgentBusTurnPump`, driven explicitly; `WI-0092` is not pulled into this group

*Date*: 2026-11-26 (WAVE-2.2) · *Status*: Accepted (taken at session start for the group, before the first bus edit)

**Context.** Nothing runs a role's turn loop in the host: `POST /api/agents/execute` answers `501`, `WI-0092` is the
hosted loop, `WI-0095` the durable turn store and `WI-0091` the rate budget. A bus with no pump never demonstrates
anything; the kickoff asks whether to pull `WI-0092` in (the `DEC-064` precedent) or prove the bus through a test host.

**Decision.** Neither extreme. This group delivers **`AgentBusTurnPump`**, a cancellable sequence that drains one role's
bus subscription, executes each request through the same `AgentTurnExecutor` and publishes the reply — the loop `WI-0092`
will host. It does **not** register a hosted service, so no turn loop starts by itself in the API, and `WI-0092` stays
`PROPOSED` with its durability (`WI-0095`) and rate (`WI-0091`) dependencies named. The bus and the pipelines are proven
by driving pumps in the integration host and in the unit facts.

**Rationale.** Pulling `WI-0092` in would mean deciding hosted lifetime, per-role concurrency, durable turn identity and a
rate budget inside a wave whose subject is the transport — three of those are their own items. Leaving the bus unpumped
would make the wave's central claim untestable. A sequence is the common denominator: a test can drive two pumps, and a
future hosted service can drive the same method without changing the pump.

**Consequences.** The `501` route keeps telling the truth (`WI-0121`). The pump is the only new loop and it is opt-in; a
host configured for `rabbitmq` still runs no turn until something drives a pump, which the startup log states.

### DEC-101 — Consensus is evidence reconciliation over two rounds; no model's prose is parsed into an agreement

*Date*: 2026-11-26 (WAVE-2.2) · *Status*: Accepted (taken at session start for the group, before the first collaboration edit)

**Context.** `EPIC-202` asks for "cross-agent negotiation workflows and automated multi-agent consensus protocols". The
platform's non-goal is explicit: analytics determine facts, AI explains meaning. A consensus that parsed a stance out of
an agent's sentence would turn prose into a platform conclusion — the fabrication the guardrail and `DEC-046` exist to
prevent — and the deterministic stub's text is a placeholder, so any semantic judgement would be a judgement about the
stub.

**Decision.** A negotiation is a **two-round evidence reconciliation**, not a vote on opinions. Each participant is asked
to explain the same recorded fact, carrying its evidence fingerprint. A participant is **grounded** when its reply is
attached to that fingerprint and carries an explanation; round two challenges each ungrounded participant once with the
majority evidence fingerprint. The outcome is `Consensus` (every participant grounded), `QuorumOnly` (at least the
declared quorum), or `NoQuorum`, and it is recorded with each participant's rounds, grounding, evidence and reply, plus a
content-derived fingerprint. The coordinator never reads a number or a stance out of the prose; the prose is recorded as
the agent's explanation.

**Rationale.** "Did every consulted role answer about the same recorded evidence?" is a question the platform can answer
without judging language, and it is the question that matters before a human reads the explanations. It also makes a
disagreement visible as a fact — a participant that never grounded is named — instead of averaging two sentences into a
confidence no one can audit. A semantic vote becomes possible only when a runtime with structured output is approved, and
that is `DEC-046`'s decision, not this wave's.

**Consequences.** The deterministic stub grounds every participant, so the broker fact records `Consensus`; dissent and
`QuorumOnly`/`NoQuorum` are pinned by unit facts with a bus double that returns a tampered evidence fingerprint or no
reply. The consensus status is advisory: no route and no score depends on it, and no capability is granted by it.


### DEC-102 — This session opens on the human lead's Level-1 direction; `WAVE-2.3` and `WAVE-2.4` open together and may split at `2.3`

*Date*: 2026-11-26 (WAVE-2.3..2.4) · *Status*: Accepted (Level-1 direction, human lead — recorded at session open, before the first edit)

**Context.** `docs/handoff/Wave-2-3-2-4-Kickoff.md` was written `DEFERRED`: it said the group opens "only when a human decision records its Level-1 authorization, as `DEC-095` did for `WAVE-2.1..2.2`". The human lead then opened `Session: Stage-2-Wave-2.3..2.4` with that session's declaration — the grouped range, both waves, and the entry act ("the analysis that creates `WI-0128`…"). `DEC-095` already grouped the four Stage-2 waves into two sessions and authorised Stage 2 to open; it did not allocate this group's items.

**Decision.** The session is **authorized** by the human lead's opening direction of 2026-11-26, recorded here rather than inferred from silence. It covers `WAVE-2.3` (`EPIC-203`) and `WAVE-2.4` (`EPIC-204`) as one grouped range of two waves, and it **may split at `2.3`** if the first wave consumes the session's budget — the split `DEC-095` anticipated, decided at the open, not discovered at the end. The work-item block is allocated from **`WI-0128`** in one act, so it cannot collide with the completed `WI-0116`…`WI-0126` block or the `WI-0127` discovery.

**Rationale.** `AGENTS.md` §7 asks the session to state its extent and §3 puts explicit human direction above every derived artifact. A kickoff brief that waits for a decision it does not name is a brief nobody can open; the human's opening message is the direction, and recording it keeps the seam checkable — the handoff, the history row and the backlog all name the same session and the same range.

**Consequences.** The wave sections land **with** their master-table rows (seam check 4). If the session splits, `WAVE-2.4` closes with its own session and seed rather than inheriting `2.3`'s leftovers. No scope beyond the two waves is opened by this decision.

### DEC-103 — A backtest is a recorded rule set replayed over recorded bars, not a prediction and not a recommendation

*Date*: 2026-11-26 (WAVE-2.3) · *Status*: Accepted (taken at session open, before the first backtest edit)

**Context.** `EPIC-203` asks for "a historical backtesting engine validating strategy setups against 10+ years of EOD data". Two words in that title are traps: "validating" could mean "the platform declares a strategy good", and "strategy" could mean an arbitrary computation supplied by a caller. `AGENTS.md` §1 forbids PIQ becoming a prediction engine, and §4 forbids fabricated performance claims; `DEC-035` forbids a number a screen computes.

**Decision.** A backtest is **a deterministic replay of a recorded rule set over recorded bars**, and its result is exactly: the rule set evaluated, the recorded coverage it read, the trades the window supports, statistics over the **closed** trades, and a content-derived evidence fingerprint. "Validated" means the rule set was evaluated over every recorded session in the window with no look-ahead and the inputs are recorded — it does **not** mean the strategy is good, and no field in the result is a rating, a target, a forecast or a recommendation. The rule set is a **recorded parameter set** (fast window, slow window), never a code callback: a delegate would make the result unreproducible and would let a caller smuggle an arbitrary computation behind a route that claims to replay recorded data. Two assumptions are stated in the result's own documentation rather than hidden: the equity path puts the whole notional into one long position at a time, and it compounds each closed trade's recorded price move — no cost, no borrowing, no position sizing and no benchmark is modelled.

**Rationale.** The platform may replay what it recorded and must not conclude from it. A narrow, named rule set keeps the claim as small as the evidence: the reader sees the two windows, the trades, the coverage and the digest, and can disagree with the rule instead of arguing with a score. Compounding an unnamed notional is the classic way a backtest reports a number nobody can reproduce; stating the assumption is cheaper than pretending there is none.

**Consequences.** `WAVE-2.3` ships one rule set (a moving-average crossover, long only) and no strategy-authoring surface. A second rule set is a new recorded parameter set plus a decision, not a plugin. The non-goal is restated in the route summary and the wave section so a reader cannot mistake the result for advice.

### DEC-104 — The history is what the platform recorded; the wave ingests no bulk archive and makes no ten-year claim

*Date*: 2026-11-26 (WAVE-2.3) · *Status*: Accepted (taken at session open, before the first read)

**Context.** The kickoff's §2 states the honest problem: "10+ years" is a **data-availability and procurement** question, not a loop. There is no bulk-history ingestion path; `TradeBars` holds whatever the connectors recorded, and the system of record is empty after the suite's cleanup. A backtest that promised a decade would either fabricate a series or silently evaluate two months.

**Decision.** `WAVE-2.3` evaluates **the `TradeBars` rows the platform recorded**, read whole through a bounded full-history read (`ReadAllAsync`, ceiling **6 000** sessions, the most recent kept when the table holds more). The result carries the coverage it actually read — first and last session, sessions held, calendar span, sessions that could carry a signal — and the served route says the window is a replay, not a decade. **No bulk historical ingestion lands in this wave**, and the platform makes no "10+ years" claim anywhere. The connector capability that would change that answer is logged as **`WI-0136`** (`PROPOSED`): a provider-agnostic historical-EOD dataset, its data-source decision, its backfill and its provenance — a procurement decision, not a loop.

**Rationale.** A number is only as good as the rows behind it. Reporting coverage makes the data question impossible to skip: a reader sees 32 sessions and reads "32 sessions". Buying or backfilling history is a `Significant` data-source decision that `AGENTS.md` §4 puts in a human's hands; it cannot be smuggled into an analytic wave.

**Consequences.** The read is bounded, so a corrupted table cannot make the host materialise it; when the ceiling bites, the result says how many of how many sessions it evaluated. `WI-0136` is the only path to a longer window, and it needs its own authorization and terms.

### DEC-105 — A signal executes at the next recorded open, and a trade that cannot execute is reported open, never filled from a price the platform did not record

*Date*: 2026-11-26 (WAVE-2.3) · *Status*: Accepted (taken at session open, before the first engine edit)

**Context.** The single way a backtest lies is look-ahead: computing a signal from a session's close and then "buying" at that same close, which no trader could have done. The recorded data has a second hazard: a session can exist with no usable open, and the end of the series always arrives with a position still on.

**Decision.** A signal is read from the recorded **close** of session `t` and executed at the recorded **open** of session `t + 1`. There is no other fill price. When the signal falls on the last recorded session there is no session to execute in, so **no trade is reported**; when the session that would execute a trade has no positive recorded open, the trade is **left open** rather than filled from a fabricated price. A trade still open when the window ends is served with `IsOpen = true`, no exit session, no exit price and no return, and it is **excluded** from every closed-trade statistic: the platform does not mark it to the final close and call that realised.

**Rationale.** The rule is checkable: every trade's entry and exit sessions are strictly later than the signals that produced them, and the prices are the recorded opens. An open position is a fact about the window; marking it to market would silently import a result the rule set never produced. Reporting zero closed trades as zero — not "100% of nothing" — is the same honesty applied to the ratios.

**Consequences.** A trade can be one session long. The tests pin the invariant across many crossings rather than one lucky fixture, and a unit fact pins the open-trade case. The route returns the recorded open it used, so a reader can re-derive the return from the bars.

### DEC-106 — No portfolio or position model is created: `WAVE-2.4` serves cohort analytics on a stated equal-weight basis, and the portfolio is its own decision

*Date*: 2026-11-26 (WAVE-2.4) · *Status*: Accepted (taken at session open, before the first risk edit)

**Context.** `EPIC-204` asks for "portfolio-level correlation heatmaps, sector concentration alerts, and Greeks exposure analysis". The platform records **no portfolio, no position, no quantity and no market value** — `OptionContracts` carries Greeks but no position either, and its table has no ingestion path. The kickoff calls the portfolio model "the largest decision in the group" and explicitly allows `2.4` to deliver "only the analytics its recorded inputs allow".

**Decision.** **No portfolio entity, no position table and no migration land in this wave.** `WAVE-2.4` serves three analytics over a **cohort** the caller names by opportunity id (2 to 10 distinct ids): a recorded correlation matrix, a recorded sector concentration on an **equal-weight** basis with the basis stated in every response, and a recorded option-chain exposure weighted by **recorded open interest**. Every result says what it is not: a cohort concentration is not a portfolio concentration, and an open-interest-weighted chain aggregate is not a portfolio exposure. A recorded portfolio/position model is logged as **`WI-0137`** (`PROPOSED`) with its `Significant` assessment — schema, migration, capability and write path are exactly the four things this wave would have had to decide in a hurry.

**Rationale.** Inventing a position to make a "portfolio" number appear is the fabrication `AGENTS.md` §4 forbids, and a migration is a `Significant` change that deserves its own analysis rather than a corner of an analytics wave. Equal weight is deterministic and honest: it is a property of the named cohort, and the reader is told so. Open interest is the only size the chain records; multiplying by it is arithmetic over recorded facts, not an estimate of exposure.

**Consequences.** `WI-0103` (a recorded correlation) is consumed and closed by this decision. Value-weighted concentration, true Greek exposure and any "my portfolio" surface wait for `WI-0137`. The unclassified sector group is counted and can breach: a risk the platform cannot attribute is not one it may drop.

### DEC-107 — Correlation is the platform's Pearson coefficient over aligned daily returns, with a floor and a named absence

*Date*: 2026-11-26 (WAVE-2.4) · *Status*: Accepted (taken at session open, before the first correlation edit)

**Context.** A correlation heatmap is exactly the surface `DEC-035` was written about: two series, a coefficient, and an obvious place to compute it in the browser. `WI-0103` has been `PROPOSED` since `WAVE-1.18` because the platform recorded no correlation and `DEC-072` refused to draw a number it could not reproduce.

**Decision.** The platform computes **pairwise Pearson coefficients over simple daily returns** (`close_t / close_t-1 - 1`), each series' returns computed on its **own consecutive recorded sessions** and then intersected on `TradingDate`, so a session only one series recorded is absent from the calculation rather than shifting the other series by a day. A pair with fewer than **20** aligned return-bearing sessions is served with a `null` coefficient and a reason — never zero, which would claim the series are unrelated. The **diagonal is not served**: it is a definition, not a measurement. The matrix is recomputed on read from the recorded bars, carries a per-pair and a whole-matrix content-derived fingerprint, and no coefficient is computed in the client.

**Rationale.** Correlating closes rather than returns reports two trending series as correlated because both trend; aligning by array position reports a coefficient about the calendar. The floor exists to keep a two-point "correlation" out of the platform. Serving the sessions used, the aligned window and the digest lets a reader check the cell instead of trusting it.

**Consequences.** `WI-0103` is `DONE` by this wave. A cohort of 2 to 10 members keeps one request bounded; a heatmap is a client of this read, not a second computation. A semantic claim about diversification still needs a portfolio (`WI-0137`) — the matrix describes the recorded series, not a position.

### DEC-108 — The group delivers reads and recorded analytics, proved by unit and integration facts; the screen is its own item

*Date*: 2026-11-26 (WAVE-2.3..2.4) · *Status*: Accepted (taken at session open, before the first route)

**Context.** The kickoff's §3.5 asks whether `2.3`/`2.4` add only a read plus a recorded analytic, or also a client page — and notes that `WI-0114` (the component-system procurement) and `WI-0096` (component-render assertions) are still open, while `DEC-091` limits "it renders" to build + unit + host facts. The workbench is read-only (`DEC-090`) and every absence must be named (`DEC-094`).

**Decision.** This group delivers **the platform reads and analytics on HTTP**, proved by unit facts over the pure calculators and integration facts over the real system of record: the backtest route, the correlation route, the sector-concentration route and the option-exposure route. **No client page is added** in this wave. A surface that draws these reads is logged as **`WI-0139`** (`PROPOSED`), where `WI-0114`'s component-system question and `WI-0096`'s render evidence can be answered together instead of being settled by a chart.

**Rationale.** The failure this ordering prevents is a screen over a number the platform cannot reproduce. Once the numbers are recorded, served, fingerprinted and proved, a screen is composition — and composition is what `DEC-069`/`DEC-072` already govern. Adding a fifth hand-written page in a wave whose subject is analytics would grow the client's unproved surface without a render gate.

**Consequences.** The client publish is unchanged by this wave (no package, no page). The routes are usable by a future page and by any analyst with a token; the absence of a screen is stated in the backlog and the closure record, not left to be discovered.

### DEC-109 — Each route is guarded by the capability whose vocabulary names it: backtest is `Analytics.Execute`, cohort risk is `Risk.Execute`

*Date*: 2026-11-26 (WAVE-2.3..2.4) · *Status*: Accepted (taken at session open, before the first authorization attribute)

**Context.** The new routes compute numbers over recorded facts, so none of them is a plain `Opportunity.Read` projection. The platform's capability vocabulary already separates "execute analytics, scoring and expectation governance computations" (`Analytics.Execute`) from "perform risk analysis across position, portfolio, thesis and event domains" (`Risk.Execute`), and the development identities hold them differently: the analyst holds `Analytics.Execute`, the portfolio manager holds both.

**Decision.** The backtest route requires **`Analytics.Execute`** — it is a computation over one opportunity's recorded history, the same grant the forecast-variance read uses. The correlation, sector-concentration and option-exposure routes require **`Risk.Execute`** — they are the risk analysis the vocabulary names, and a read-only analyst must not be able to call them merely because they are `GET`s. Both facts are pinned by integration tests that expect `403` for a valid identity without the grant and `401` without a token.

**Rationale.** A capability that is never exercised is a comment. Splitting the grants keeps the analyst's read-only surface read-only and makes the risk reads a deliberate entitlement, which is what `PIQ 06`'s capability model is for.

**Consequences.** The analyst can run a documented backtest but cannot pull a cohort correlation; the portfolio manager can do both. A future screen inherits the same grants by calling the same routes.

### DEC-110 — This session opens on the human lead's Level-1 direction; `WAVE-3.1` and `WAVE-3.2` open together and may split at `3.1`

*Date*: 2026-11-26 (WAVE-3.1..3.2) · *Status*: Accepted (Level-1 direction, human lead — recorded at session open, before the first edit)

**Context.** `docs/handoff/Wave-3-1-3-2-Kickoff.md` was written `DEFERRED`: it said the group opens "only when a human decision records its Level-1 authorization, as `DEC-095`/`DEC-102` did". The human lead then answered the kickoff's three-way question with **"approved. go"** — the first option, *open as scoped, package deferred to day one* — and that is the Level-1 direction this decision records rather than infers (`AGENTS.md` §3, §4). At the moment of the direction the repository held no `WAVE-3.1`/`WAVE-3.2` sections, no work items below `WI-0139`, no `DEC-110`, an empty system of record (`TradeBars` 0 rows) and a clean tree at `887e2f2`; none of that is authorization, and none of it was treated as any.

**Decision.** The session is **authorized**. It covers `WAVE-3.1` (`EPIC-301`) and `WAVE-3.2` (`EPIC-302`) as one grouped range of two waves, and it **may split at `3.1`** if the package decision or the modelling outgrows the session's budget — decided at the open, said out loud, not discovered at the end (`AGENTS.md` §7). The work-item block is allocated from **`WI-0140`** in one act, so it cannot collide with the closed `WI-0128`…`WI-0139` block. The **package question is deferred to day one inside the session**, which is what "as scoped" meant: `WAVE-3.1`'s title names `ML.NET`, and a package is a `Significant` change whose `AGENTS.md` §4 sign-off this direction did not give. Day one therefore answers it in `DEC-112`.

**Rationale.** The approval policy under which the agent runs (no interactive approval prompts) is a property of the harness, not a source of authority; the seam checks the record, not the absence of a prompt. A session that opened itself would be an agent authorizing its own scope and its own package, which is the one act `AGENTS.md` §3 and §4 reserve for a person. Recording the human's own words keeps the handoff, the history row and the backlog naming the same session and the same range, exactly as `DEC-102` did for `WAVE-2.3..2.4`.

**Consequences.** The wave sections land **with** their master-table rows (seam check 4). If the session splits, `WAVE-3.2` closes as its own session with its own seed rather than inheriting `3.1`'s leftovers. No scope beyond the two waves is opened by this decision: the client page stays out (`DEC-108`'s precedent), the bulk history stays `WI-0136`, the portfolio stays `WI-0137`, and the options ingestion path stays `WI-0138`.

### DEC-111 — A model output is an estimate with a stated error over recorded rows; "predictive" never becomes a price target

*Date*: 2026-11-26 (WAVE-3.1) · *Status*: Accepted (taken at session open, before the first model edit)

**Context.** `EPIC-301` asks for "predictive risk scoring, confidence calibration, and analogue pattern discovery". `AGENTS.md` §1 makes "PIQ is not a prediction engine" a core non-goal, and §4 forbids fabricated price targets; `DEC-035` forbids a number a screen computes. The kickoff's §2 says what the title can and cannot mean: a score with stated error, never a price forecast. The system of record holds **0 `TradeBars` rows** at this session's open, so the first honest question is not "what will this security do" but "what does the record support a model saying at all".

**Decision.** A model output is **an analytic the platform computes over recorded rows and serves with its inputs, its training window, its validation method and its error**. This wave fits one model — a linear estimate of **forward realised volatility**, a risk quantity — over windows of recorded sessions; the served estimate carries the hold-out mean absolute error beside it and is labelled an estimate. "Predictive" therefore means *a risk statement with a measured error*, and **no field in any result is a target price, a rating, a direction or a recommendation**. "Confidence calibration" is the hold-out in bands ordered by the model's own estimate, not a claim that the platform is right; "analogue pattern discovery" is the recorded neighbours and what the record shows happened after them (`DEC-114`). Too few recorded rows is a **named absence with its counts**, never a model with a small sample.

**Rationale.** The narrow reading keeps the claim as small as the evidence and keeps the platform inside its own guardrail: a reader sees the twelve features and rows behind the number, the period it was fitted on, the period it was judged on and how wrong it was there. The alternative — calling a 32-session fixture a forecast of the market — is exactly the fabrication §4 forbids, and it would be indistinguishable on screen from a real result.

**Consequences.** The route states the non-goal in its own summary and every response carries the note. `WI-0136` (bulk historical EOD ingestion) remains the prerequisite for a claim that outlives the test data, and no "10+ years" language exists anywhere in the wave. A second target, a second model family or a real package are their own decisions.

### DEC-112 — The engine is the platform's own closed-form ridge regression; `ML.NET` is declined for this session and waits for its own sign-off

*Date*: 2026-11-26 (WAVE-3.1) · *Status*: Accepted (package decision taken at day one, before the first model edit)

**Context.** The kickoff made the package question the group's largest day-one decision, and the human lead's "as scoped, package deferred to day one" direction left it to be answered here. `AGENTS.md` §4/§5 make an external NuGet dependency with licensing or platform impact a `Significant` change needing explicit human sign-off, and `DEC-096` fixed the shape such a record must take: version, licence, delivery, disposal, reversibility. `ML.NET` is MIT at the versions the platform could restore, but it is a runtime, a model-file format (`.zip`), a training pipeline abstraction and a several-megabyte dependency in a client bundle that already carries analytics code it does not use (`WI-0101`). Nothing the wave needs requires it: three standardised features, a fixed set of recorded rows and a hold-out error.

**Decision.** `WAVE-3.1` **does not take a package**. The model is the platform's own arithmetic: standardisation on the training means and population deviations, a ridge penalty on the normal equations, and a Gaussian elimination with partial pivoting in `RidgeRegression` — roughly the two hundred lines the kickoff anticipated. `ML.NET` is **declined for this session**: it is not referenced, not restored and not shipped, and proposing it again is a new `AGENTS.md` §4 package decision with the `DEC-096` record (version from the manifest, licence, delivery, disposal), logged as **`WI-0149`** (`PROPOSED`). The trade is stated rather than hidden: a package would bring a wider model surface, and this brings arithmetic the platform must test — **25 new unit facts and 5 integration facts** are that test.

**Rationale.** A dependency is a contract with a vendor and a supply chain; a closed-form fit over three features is a formula with a test. Reversibility is total: replacing `RidgeRegression` with a package later is one class behind the existing `RiskModelCalculator` boundary plus the sign-off the package always needed. The client does not reference the domain arithmetic it does not call, so the bundle does not grow.

**Consequences.** The `ML.NET` title is answered by a decision rather than a reference, and the decline is recorded so the next session does not re-litigate it silently. A future neural or gradient-boosted model is its own decision with its own evidence; the recorded artifact (coefficients, standardisation, penalty, row count, fingerprint) is the contract any replacement must also satisfy.

### DEC-113 — The training set is the recorded windows, the split is time-ordered, and the fingerprint covers the inputs and the artifact

*Date*: 2026-11-26 (WAVE-3.1) · *Status*: Accepted (taken at session open, before the first training-set edit)

**Context.** A model is only as honest as its split. The recorded history is thin (`WAVE-2.3` measured 32 sessions in its own fixture; production `TradeBars` was empty at this session's open), a random shuffle leaks the future into training, and a floating-point fit is not bit-reproducible across machines. `DEC-104` established that the platform reports the coverage it actually read and `DEC-039` that an identity never carries a clock.

**Decision.** The training set is **windows of recorded sessions and the outcome the record already holds after them**: a trailing window of `window` sessions measures volatility, drawdown and momentum, and the next `horizon` sessions measure forward volatility. No session is invented, a non-positive close skips its row rather than being repaired, and a member whose record is too short contributes a **named absence**. The split is **by time**: rows are ordered by the date their forward window opens; the hold-out is the last 30 % (at least 8 rows); every training row's forward window must **end before** the hold-out's first forward window begins; rows in between are an **embargo** and belong to neither set. Floors: 26 rows, 18 to fit, 8 to judge; below them the result is a named absence. The fingerprint digests **the rows, the split boundary, the coefficients, the standardisation and the penalty** — the inputs and the artifact — and not a recomputation, so no claim of cross-runtime bit-reproducibility is made.

**Rationale.** The time-ordered split with an embargo is the only split that cannot be right by construction: a training row whose outcome overlaps the hold-out period shares an outcome with it, which is leakage whether or not the shuffle looks random. Digesting the artifact rather than a re-run keeps the identity honest on a machine whose floating-point order could differ, and it still lets a reader tell "the same rows and model" from "the evidence moved".

**Consequences.** The served estimate names its window and carries the hold-out error. A longer history (`WI-0136`) does not change the method, only the sample. A model that cannot beat the always-predict-the-mean baseline says so in the result, because the baseline error is served beside it.

### DEC-114 — Analogue discovery reports recorded neighbours and their recorded outcomes; it is not a forecast

*Date*: 2026-11-26 (WAVE-3.1) · *Status*: Accepted (taken at session open, before the first analogue edit)

**Context.** "Analogue pattern discovery" invites the oldest over-read in technical analysis: find three similar charts, announce what happens next. `AGENTS.md` §1 forbids the conclusion, and §4 forbids presenting a small sample as evidence.

**Decision.** The platform searches **one opportunity's own recorded history** for earlier windows whose path resembles its most recent one, comparing **re-based paths** (each window divided by its own first close) by root-mean-square distance, so the comparison is about shape and not price level. A candidate must **end before the asked-about window begins** and must have its **whole forward outcome recorded**, so the search cannot compare a window with itself or with its own neighbours. Each neighbour reports the recorded forward move and forward volatility over the sessions that followed it, the sample size and the spread; the result says in its own note that it describes the record and is not a forecast, and no field is a direction, a target or a recommendation.

**Rationale.** The reader may read the cluster however they like; the platform's job is to make the sample visible and to refuse the step from "these looked alike" to "this will happen". Re-basing removes the price-level artefact that makes a $400 stock "similar" to nothing and a $12 stock "similar" to everything, and excluding overlapping windows removes the trivial neighbour that would make any window look like itself.

**Consequences.** A member with fewer than `2·window + horizon + 2` recorded sessions is a named absence. Overlap with the target window is the defect the integration fact pins, not a hyper-parameter. A cross-opportunity analogue search is a different question (whose record?) and is not built here.

### DEC-115 — The MOIF weights are a versioned contract the read names; the loop proposes and never applies

*Date*: 2026-11-26 (WAVE-3.2) · *Status*: Accepted (taken at session open, before the first scoring edit)

**Context.** The seven MOIF weights were `public const decimal` inside `MoifCompositeCalculator`: a scoring contract hidden in a build. `WAVE-3.2`'s title — "automatically refining MOIF scoring weights based on DIM outcomes" — is the one wave whose title reads as permission to change a number every other score depends on. `AGENTS.md` §3 puts business and domain integrity at priority 3, §4 forbids an agent overriding quantitative MOIF scores, and the kickoff says plainly that "a loop that does it silently is the same act with a scheduler". The kickoff allows either reading: a recorded proposal a human applies, or weights that become recorded, versioned and reversible.

**Decision.** The weights become **a named, fingerprinted value** (`MoifWeightSet`, version `MOIF-W1` = the current constants), the composite computes under a set it reports, and **every read names the version it used**. The loop **proposes and never applies**: `POST /api/analytics/moif/calibration` records a proposal in the Digital Investment Memory as a lesson under the symbol `MOIF-WEIGHTS` and returns it with the version it was computed from (`MOIF-W1`) and the version it would create (`MOIF-W2`); **no route applies a proposal**, because applying one changes what every stored score means — a reviewed contract version with a new `MoifWeightSet`, not a request. The version is kept, never rewritten, so reverting is naming the earlier version again; `WI-0150` (`PROPOSED`) records what a stored, applied-weights table would take if a future wave is to apply one without a code change.

**Rationale.** Versioning answers the two questions the constants could not: *what did this score mean when it was recorded*, and *who changed it*. Proposal-only keeps the authority where §4 puts it and still makes the loop real: it reads recorded outcomes, does arithmetic, and records something a person can act on. A schema change to persist an applied set is a `Significant` change that deserves its own assessment, not a corner of a calibration wave.

**Consequences.** The scorecard and every stored assessment rationale name the weight version; the evidence fingerprint is unchanged by a weight change, the contract fingerprint is not. Nothing in the wave writes `OpportunityMetrics` from the loop. The five dimensions the record cannot separate keep their weight.

### DEC-116 — The calibration loop's evidence is the recorded outcome pairs, its move is bounded, and its sample floor is a refusal

*Date*: 2026-11-26 (WAVE-3.2) · *Status*: Accepted (taken at session open, before the first loop edit)

**Context.** A weight is only defensible if the evidence behind it is *recorded* and *paired with an outcome*. The platform holds two recorded halves: a stored assessment's seven sub-scores (`OpportunityMetricAssessments.DimensionDetailJson`, written by the assessment route) and the accuracy the record now shows for that opportunity (`ForecastVarianceCalculator`, from resolved expectations). The kickoff warned that the recorded DIM rows are thin and that `WAVE-2.3`'s 32-session fixture is not the market. A loop that re-fit all seven weights from eight rows would rewrite the scoring contract on noise.

**Decision.** The loop reads **recorded outcome pairs** — one opportunity's stored assessment beside its realised forecast accuracy — and computes each dimension's Pearson coefficient against that accuracy. With fewer than **8 pairs**, or fewer than two measurable dimensions, or a coefficient spread below **0.15**, it **refuses with its counts** (a refusal is a result and carries the evidence). Otherwise it moves **at most two points of weight** from the dimension the record separates least to the one it separates most, clamps every weight to the documented `0.05…0.30` band, leaves the other five untouched, keeps the seven summing to one, and names the version it would create. The proposal is recorded only when it is a proposal: a refusal is not written to the memory, exactly as `DEC-060` refuses to record a non-lesson.

**Rationale.** The bounded step makes the proposal reviewable, reversible and obviously derived from the counts beside it. The refusal thresholds make "not yet" a first-class answer instead of a licence to move numbers: a coefficient over eight rows describes the sample, and the platform says so. Recording the proposal as a lesson makes it findable afterwards, which is what institutional learning means in this repository.

**Consequences.** The route needs `Analytics.Execute` (it computes scoring) **and** `Thesis.Modify` (it writes the lesson) — the analyst may compute analytics but may not record the proposal, and the integration fact pins that `403`. The integration fixture builds eight opportunities whose evidence differs so a proposal is produced over the real system of record, and asserts that **every stored score is byte-identical before and after** the call.

### DEC-117 — This session opens on the human lead's Level-1 direction; `WAVE-3.3` runs as the image-only arm and the cloud target is declined for now

*Date*: 2026-11-26 (WAVE-3.3) · *Status*: Accepted (Level-1 direction, human lead — recorded at session open, before the first edit)

**Context.** `docs/handoff/Wave-3-3-Kickoff.md` was written `DEFERRED`: it said the wave "opens only when a human decision records its Level-1 authorization, as `DEC-110` did for `WAVE-3.1..3.2`", and its §3 made the hosting target the first day-one decision. The human lead was asked which scope to authorize and selected **"Authorize, image-only arm"** — the first of three options: *build a reproducible image and prove it locally, record the cloud arm as declined-for-now*. That is the Level-1 direction this decision records rather than infers (`AGENTS.md` §3, §4). At the moment of the direction the repository was clean at `31d7c12`, carried no `Dockerfile`, no manifest, no pipeline and no IaC (`git ls-files` → `compose.yaml` only), had Docker **28.3.0** with the compose group healthy on 5432/1434/5672, and had **no `az` CLI**; none of that is authorization, and none of it was treated as any. The change of the harness approval policy in the same turn is a property of the harness, not a source of authority — `DEC-110`'s rationale already says so, and it is repeated here because it was the second thing a reader might mistake for permission.

**Decision.** The session is **authorized** for `WAVE-3.3` (`EPIC-303`) **as the image-only arm**. It delivers: an API image built from this repository with pinned base images; a hosted compose group in which the system of record is a container; the repository's own migrations applied to that store; and a smoke test recorded as status codes, bodies and counts. The work-item block is allocated from **`WI-0151`** in one act, so it cannot collide with the closed `WI-0140`…`WI-0150` block. **Declined for this session**, each logged as its own `PROPOSED` item rather than absorbed: the AKS/Azure Container Apps target, a registry push, ingress and TLS, Key Vault, per-service managed identities and a real Entra tenant (**`WI-0158`**); serving the WASM client from the hosted host (**`WI-0159`**); a single scheduler in a multi-replica deployment (**`WI-0160`**). The six day-one decisions the kickoff required are taken as `DEC-118` … `DEC-122`, before the first manifest.

**Rationale.** The image is the part of "package the solution into containers" that is reversible, reproducible and provable on this machine; the cloud target is the part that needs a subscription, a registry, a tenant and an identity model that do not exist here. Choosing the reversible half first means the platform gets a container that is *known to run*, and the environment decisions get taken on evidence (a working image) instead of on a manifest drafted in the dark. The alternative — starting with AKS YAML and no image — would have produced artefacts nobody could run and a scope that quietly grew to include the whole cloud estate.

**Consequences.** No environment is created and nothing is pushed: the wave ends with a local image, a local hosted group and recorded numbers, and `AGENTS.md` §4's sign-off for altering the deployment architecture is exactly this direction and no more. The cloud arm is a named item with its own assessment. The client keeps its current story: a separate publish artefact with no host (verified absence of static-file middleware), which is why `WI-0159` exists rather than a silent gap.

### DEC-118 — The hosted group carries its own system of record on 1435; the development instance keeps integrated security and is untouched

*Date*: 2026-11-26 (WAVE-3.3) · *Status*: Accepted (taken before the first manifest)

**Context.** The API opens the system of record with **Windows integrated security** on the host (`Server=localhost,1433;Trusted_Connection=True`), and the host instance refuses every SQL login (recorded: `Login failed for user 'sa'`). A Linux container has no Windows identity to present, so the kickoff's trap 1 is a structural problem, not a connection-string detail. `docs/architecture/PIQ-04-Container-Environment.md` §7 already prescribed the switch: a `system-of-record-mssql` service on **1435**, its own volume, the `sa` credential from `.env`, `TrustServerCertificate=True`, then `dotnet ef database update`. The base `appsettings.json` had meanwhile been written for exactly that shape (`User Id=sa;Password=${MSSQL_SA_PASSWORD}` at `localhost,1433`), so no new credential and no new configuration key is invented here.

**Decision.** The **hosted** group (`compose.hosted.yaml`) runs the system of record as a container — image `mcr.microsoft.com/mssql/server:2025-latest`, port **1435**, volume `piq_sor_mssql`, `MSSQL_SA_PASSWORD` from `.env`, `TrustServerCertificate=True` — and the API container reaches it by service name. The **development** group (`compose.yaml`) and the host instance are unchanged: `dotnet run` keeps integrated security and the backed-up database. Migrations are applied **by the operator from the repository** with `PIQ_SQLSERVER_CONNECTION` set to the hosted DSN (`SqlServerDbContextDesignTimeFactory` already honours it), and the host never migrates at startup, so a failed or skipped migration leaves the API serving the previous schema and the first smoke read fails loudly rather than silently writing into a schema nobody planned.

**Rationale.** The alternative — provisioning a SQL login on the host instance — was refused the first time it was tried, and it would put a password next to the catalog password for a database that is backed up and works. A container is disposable, which is what a deployment check needs: `docker compose -f compose.hosted.yaml down -v` destroys the fixture and nothing else. `sa` is acceptable *here only* because the store is a local fixture with no data of value; it is explicitly not the production decision, and managed identity on Azure SQL is part of `WI-0158`.

**Consequences.** Two systems of record now exist on one machine — the host's (development, integrated security) and the container's (hosted, 1435) — and the runbook must say which command touches which. The hosted schema is proved to be the migration's (47 tables / 8 migrations), so it is the same system of record, not a second model. Production database placement, backup and failover are not decided by this record.

### DEC-119 — The hosted group runs the development identity model, explicitly non-production, and the image serves no browser

*Date*: 2026-11-26 (WAVE-3.3) · *Status*: Accepted (taken before the first manifest)

**Context.** `PIQ:Security:RequireApplicationToken` is `true` in every environment; `DEC-017` deferred the Entra tenant and Development mocks the issuer; `WI-0042` (per-service managed identities) and `WI-0097` (a deployed browser's application credential) are `PROPOSED`. A deployment needs identities. The kickoff allowed either a real tenant or "an explicit, time-boxed decision to deploy with the mocked issuer in a non-production environment".

**Decision.** The hosted group runs the **Development identity model** — the locally signed issuer, the `analyst`/`pm`/`admin` development users from `.env`, and the application token still required on every request — and it is labelled **non-production** in the compose file, the runbook and the smoke script's own output. No Entra tenant is created, no managed identity is assigned, and no production identity is claimed. The image itself carries **no user, no password, no signing key and no application token**: the identities arrive as environment variables at run time (`DEC-120`). Because the image serves the API only (no static-file middleware, `DEC-121`), no browser is exposed by this arm, so `WI-0097` is neither solved nor made worse by it.

**Rationale.** A real tenant is an administrative act with a cost, a domain and an owner, and it is not answerable inside a session that was authorized for a local image. Mocking the issuer in a disposable group is the same posture the test host has used since `WAVE-1.12`, and saying so in the artefact is what keeps it from being mistaken for a production identity model. The alternative — inventing a tenant — would have been a security change nobody signed off.

**Consequences.** Any reader of the hosted group sees "non-production" before they see a host name. A production deployment remains blocked on `WI-0158` (tenant, managed identities, secret store) and on `WI-0042`. The smoke test still proves the capability model end to end — `401` without the application token, `403` for a capability the identity lacks — which is the part of identity a container can actually exercise.

### DEC-120 — A secret reaches the container as an environment variable read from the git-ignored `.env`; nothing is baked into the image or the compose file

*Date*: 2026-11-26 (WAVE-3.3) · *Status*: Accepted (taken before the first image build)

**Context.** `DEC-062` put values in a git-ignored `.env` and placeholders in JSON; the compose group already consumes that file. A container introduces two new ways for a secret to leak that the repository did not have: into an image layer (baked at build) and into a tracked manifest (written literally). The kickoff's constraint 2 forbids both, and `DEC-096` fixed the shape a configuration decision must take.

**Decision.** The image is built from a context that excludes `.env` (`.dockerignore`), the `Dockerfile` copies source and publish output only, and the hosted group declares every secret as `KEY: ${KEY:?}` so compose refuses to start rather than starting with a blank. The only holder of a value at run time is the container's environment. Rotation is edit `.env` + `docker compose -f compose.hosted.yaml up -d --force-recreate api`; absence is a compose error, not a silent default. **Key Vault, a Kubernetes secret or container-app configuration are declined for this arm** and belong to `WI-0158`; `.env` is explicitly not the production path — it is the local arm's delivery, recorded as such.

**Rationale.** The two leak paths are closed mechanically rather than by discipline: the build context cannot see `.env`, and an unset variable stops the group. The alternative — mounting `.env` into the container — would have put the file in the running filesystem where a future `docker cp` or a careless `--env-file` could surface it, and would have made the image's behaviour depend on a file that does not exist in any other environment.

**Consequences.** Starting the hosted group requires a filled `.env`; that is now a documented first-run step (`compose` says which key is missing). The image's published output is scanned for each non-trivial `.env` value as part of the wave's evidence. A real secret store, its rotation policy and its access model are `WI-0158` and not decided here.

### DEC-121 — The image is a pinned multi-stage build of the publish output; `piq/webapi:3.3.0`, no registry push, no client payload

*Date*: 2026-11-26 (WAVE-3.3) · *Status*: Accepted (taken before the first image build)

**Context.** `global.json` pins SDK **11.0.100** (`DEC-077`) and the projects target **net10.0**, so the build and runtime images are not the same tag. The kickoff asked for a pinned base image, "the published output only, no SDK, no source". The WASM client is a separate publish (232 files / 46 283 129 B) and the API has **no** static-file or fallback middleware (`grep UseStaticFiles|MapFallback` over `src/PIQ.WebAPI` → no match), so an image that "serves the client" would need a product change, not a `COPY`.

**Decision.** One `deploy/Dockerfile`, two stages: `mcr.microsoft.com/dotnet/sdk:11.0.100` restores the graph and publishes `src/PIQ.WebAPI` in Release; `mcr.microsoft.com/dotnet/aspnet:10.0` receives **only** the publish output, runs as the image's non-root `APP_UID` and listens on `8080`. Both tags are exact (no `latest`, no rolling major), following `DEC-096`'s exact-pin precedent. The image is tagged **`piq/webapi:3.3.0`**, kept local: **no registry push** — publishing an artefact to a registry is an external, credentialed act outside this authorization. The image **does not carry the WASM payload**; the client keeps its own publish path and its missing host is `WI-0159`.

**Rationale.** The SDK stage is where the pinned compiler lives; the runtime stage is where nothing but the app should live. Copying the client bundle into an image that cannot serve it would inflate the artefact and imply a capability the host does not have. A local tag is enough to prove the build is reproducible from the repository, which is the claim this arm makes.

**Consequences.** Rebuilding requires Docker and network access to the two Microsoft images and to NuGet; the restore is the slow step and is cached as its own layer keyed on the project files. The digest of the built image is recorded in the validation evidence so "the image that was proved" is a specific artefact. Registry, signing, vulnerability scanning and the production base-image policy are `WI-0158`.

### DEC-122 — "Deployed" is proved by four HTTP facts, the migration counts and the image scan; a running container is not evidence

*Date*: 2026-11-26 (WAVE-3.3) · *Status*: Accepted (the claims were written before the first run)

**Context.** `DEC-091` limits "it renders" to build + unit + host facts, and the kickoff's DoD asks for "the command, the status code and the body for `/health`, a `401`, a `403` and one recorded read". A container that prints "started" proves that the process started, which is the weakest possible fact.

**Decision.** The wave's deployment claim is exactly these, recorded as numbers by `tools/Invoke-HostedSmokeTest.ps1`: `/health` **200** with its body naming the environment and service; `/api/opportunities` without a credential **401** with the problem body; the **analyst** token on `/api/analytics/correlation` **403** (no `Risk.Execute`); the **pm** token on `/api/opportunities` **200** returning the seeded fixture row with its symbol. Beside those: the hosted store reports the **same 47 tables / 8 applied migrations** as the gate, and the image's application directory holds **0** non-trivial `.env` values. A green build, a healthy container or a log line is not accepted as any of them, and no browser claim is made (`DEC-091`).

**Rationale.** These are the facts a reviewer can re-run and a future session can compare against without trusting prose. The four HTTP checks also exercise the two checkpoints the platform actually owns — the application token before authentication, and the capability model after it — rather than a health route that bypasses both. The seeded row is a transparent fixture (one opportunity named as a deployment-check fixture) in a disposable database, not a claim about the market.

**Consequences.** The validation record quotes commands and bodies. A future change that breaks the hosted group breaks the script, which is the point. What remains unproved by design — TLS, ingress, a real tenant, scale-out, monitoring, backups — is named in `WI-0158` rather than implied by a green check.

**Correction (same session, at measurement).** One number in the decision above was wrong and is corrected here rather than quietly edited: the hosted store reports **36** tables, not the gate's 47 — the host instance's 47 is those **36 migration tables plus Hangfire's 11 runtime tables**, and the hosted group does not create the eleven because it disables the scheduler (`WI-0160`). The claim that survived is the stronger one the DoD wanted: the hosted schema is the migration's, proved by a table-by-table diff that returns exactly the eleven Hangfire tables and nothing else. `WI-0153`'s acceptance criterion was corrected from 47 to 36 + the diff.

### DEC-123 — The refinement session is authorized: the WebAssembly client joins the image and the host serves it

*Date*: 2026-11-26 (`WAVE-3.3-Refinement`) · *Status*: Accepted (Level-1 direction, human lead — recorded before the first edit)

**Context.** `WAVE-3.3` closed and was committed (`6d19ba0`) with the container running the **API only**. The human lead looked at it and said, in substance, *"I still don't see the Web-Assembly app in the container"*, and when offered the three options — open the refinement now, fold it into the cloud arm, or leave it out — selected **"Open the refinement now"**. The miss is the record's, not the tooling's: the option this session offered at its open never mentioned the client, the kickoff's parenthetical ("an image for the API and the WASM payload it serves") assumed the API already served it, and the discovery that it did not was written down as `WI-0159` instead of closed. `AGENTS.md` §7 forbids re-opening the closed wave, so this is a **new session** — `Session: Stage-3-Wave-3.3-Refinement` — and the work-item block starts at **`WI-0161`** (the last allocated id is `WI-0160`).

**Decision.** The refinement is **authorized**. It puts the Blazor WebAssembly bundle into the runtime image and has the API serve it from its own origin, proved by HTTP facts and the existing gates. In scope: the staging of both publishes into one image, the static-file and fallback behaviour, the same-origin client configuration, six new integration facts, the extended smoke test, the image scan and the records. **Not in scope**: the cloud arm and its registry, ingress, TLS, tenant, secret store and identities (`WI-0158` stays `PROPOSED`), any CDN (`DEC-083` stays), and any claim about how the client renders in a browser (`DEC-091` still forbids it). `WI-0159` is closed by this session rather than left as an intention.

**Rationale.** "Package the solution into containers" cannot mean "package the half that happens to be a server": the client is the application's interface, and an image that carries only the API leaves a 232-file bundle with no host in the very deployment the wave was about. The correction is cheap because the bundle is static files and the API is already the origin the client talks to — one origin, no second artefact to operate, no new origin boundary to police.

**Consequences.** The image grows to **335 files** and a new id; `WAVE-3.3`'s statements that the image carries no client payload are superseded by this record and by `DEC-124` (the validation record keeps them visible as history, with a note). The hosted smoke test now asserts the shell as well as the API. The development topology is unchanged: the client on 5002 still calls the API on 5100 through CORS.

### DEC-124 — One origin: the API serves the bundle, `/api` is never answered with the shell, and the bundle's address is rewritten at build time

*Date*: 2026-11-26 (`WAVE-3.3-Refinement`) · *Status*: Accepted (before the hosting change)

**Context.** The API mapped no `wwwroot`, no `UseStaticFiles` and no fallback — verified by `grep UseStaticFiles|MapFallback` over `src/PIQ.WebAPI`, which returned nothing — so a bundle placed beside it would have been dead weight. The client also resolved `PiqApi:BaseAddress` as an **absolute** URI (`new Uri(value, UriKind.Absolute)`) with `http://localhost:5100/` committed in `wwwroot/appsettings.json`, which is right for the development topology (client 5002, API 5100) and wrong for a host serving both. Two shapes were available: a second static server (an nginx container, or the client on its own host) or the API serving the bundle.

**Decision.** The **API is the only host of the bundle** in the image:

1. `UseDefaultFiles()` + `UseStaticFiles()` are registered **before** the application-token checkpoint, because an asset download carries no platform credential — the same reasoning that answers a CORS preflight before the gateway (`DEC-062`).
2. The SPA fallback answers a navigation path with `index.html` and is anonymous; a path under **`/api`** (or `/hangfire`) is answered with a **problem-document 404**, never with the shell, so a JSON caller cannot receive HTML.
3. A host whose web root holds no `index.html` answers a **named absence** at the first navigation and reports it at startup (`DEC-090`, `DEC-094`).
4. The bundle's `PiqApi:BaseAddress` is rewritten to **`/`** by `tools/Build-PiqImage.ps1` as it stages the image, and the client resolves a **relative** value against the document base (`builder.HostEnvironment.BaseAddress`). The committed development `appsettings.json` keeps its absolute `http://localhost:5100/`, so `dotnet run` on 5002 is untouched.
5. No package, no new service, no new port, no CDN (`DEC-083`).

**Rationale.** One origin removes a CORS boundary, a second deployable and a second thing to keep in sync with the API; a static bundle served by the process that already owns the origin is the smallest honest shape. The `/api` exclusion is the part that is easy to get wrong and expensive to miss: a fallback registered over everything turns a mistyped route into an HTML page that a client tries to parse as JSON and reports as a mysterious deserialization failure. Rewriting the address at build time keeps one repository artefact valid on both topologies instead of asking a deployment to remember a manual edit.

**Consequences.** The served client is same-origin, so `PIQ:Cors:AllowedOrigins` remains a development-topology setting rather than a production one. `ClientBundleHostingTests` pins the shell, the deep link, the static-asset path, the JSON 404 and the named absence (**6 integration facts**); the smoke test adds the shell, the deep link and the `/api` 404 (**9 claims**). A future decision to serve the client from a CDN or a static host would have to replace this record, not bolt onto it.

**Correction (`WAVE-3.6`, 2026-11-26).** This record's hosting shape was right and its proof was incomplete: the shell was served, but the client could not boot, because two rules were missing and one order was wrong.

1. **Every file in the bundle is served, whatever its extension.** `UseStaticFiles` skips a file whose media type is not registered; `.dat` is the ICU data the WebAssembly runtime loads, so it was skipped and the request fell through to the application-token checkpoint as a 401. The bundle now uses a content-type provider that serves a known type with its real media type and anything else as `application/octet-stream` (`WI-0169`).
2. **Static files are registered before routing.** A catch-all fallback is an endpoint selected during `UseRouting`, and the static-file middleware defers to a selected endpoint — so once the fallback covered file-like paths, static files stopped serving them altogether.
3. **A file-like path with no file is a 404, not a 401** (`WI-0168`): the fallback's default `{*path:nonfile}` pattern let missing assets reach the gateway, where a missing file was reported as a missing credential.

The smoke test grew the claim this exposed: it now reads a framework script out of the served shell and fetches it (**10 claims**). The original consequence — "no browser claim" — still stands; what changed is that the asset layer is proved file by file, not inferred from the shell.

### DEC-125 — The hosted group keeps two projects; the friction is fixed with one command and one honest log line, and self-containment waits for its trigger

*Date*: 2026-11-26 (`WAVE-3.4`) · *Status*: Accepted (Level-1 direction, human lead — "go" on the recommended option)

**Context.** The human lead asked why the hosted group is a separate compose project rather than part of `compose.yaml`. The reasons were real and are kept: `down -v` on the hosted project must destroy only the disposable fixture volume (`piq_sor_mssql`) and never the development volumes (`piq_pgdata`, `piq_catalog_mssql`, `piq_rabbitmq`) — a profile in the same file would still make `down -v` project-wide; the development group keeps the host SQL instance with integrated security (`DEC-118`); and the two lifecycles are independent. The cost was also real: two commands whose order matters, and a hosted group that **borrows** the development search, catalog and broker across the external `piq` network. The lead asked for the option that makes sense; the recommendation was to keep the topology and remove the friction, and the lead said **"go"**.

**A second touch cannot be a second refinement.** `Session: Stage-3-Wave-3.3-Refinement` is closed and recorded, and `AGENTS.md` §7 defines "a new wave or a `-Refinement` session with a new item" as the re-entry forms; the session-name and history checks admit one `-Refinement` per wave, so the sanctioned route here is a new wave. This decision therefore opens **`WAVE-3.4`** (Stage 3, `EPIC-303`) with two items, and the earlier statements that "there is no `WAVE-3.4`" are corrected rather than quietly left in place — they described the *defined* roadmap, which now has one more wave.

**Decision.** `WAVE-3.4` delivers exactly two things and changes no topology:

1. **`WI-0165` — one command.** `tools/Start-HostedGroup.ps1` brings the whole check up in the only order that works (development group and its healthchecks → the PostgreSQL `tsvector` schema if the volume lacks it → the image through `tools/Build-PiqImage.ps1` → the system of record → the repository's migrations → the API and `/health` → the nine-claim smoke test), idempotently, with `-SkipSmoke` for a deliberate partial start.
2. **`WI-0166` — visible dependencies.** The API logs the backing services it is bound to at startup — system of record, search, catalog and agent bus, **host and database only** (`BackingServiceSummary` reads nothing else, so a password cannot reach the line) — and `PIQ-04` §8 says in its first paragraph that the hosted group borrows the development services.

**Declined, with a written trigger.** Making the hosted group self-contained (its own postgres, catalog and broker on their own ports and volumes) is the right answer **when** any of these becomes true: CI runs the hosted check with no developer group to borrow from; a second machine must reproduce the check without the development group; or the check starts carrying data that must not mix with the development index or catalog. None is true today, and `WI-0158`'s cloud arm will use managed services rather than three more local containers.

**Rationale.** The wrapper removes the only friction that actually cost a reader anything (two commands, and an order that is not obvious) for about a hundred lines and no new container. The log line is the honest half of the same work: it makes the borrowed dependency an artefact fact instead of something a reader must reconstruct from a compose file. Duplicating three backing services now would cost roughly 4 GB of workstation memory and be deleted by the decision that replaces them with managed ones.

**Consequences.** The "no `WAVE-3.4`" statements in `current-handoff.md` and `docs/handoff/Post-Stage-3-Decision.md` are corrected to say what is now true: Stage 3 has four waves, the roadmap's *defined* set ended at 3.3, and any further session still needs its own decision. The unit suite grows by **4** facts (643) and no integration fact changes. The check still claims exactly what it claimed; it now also says what it borrows.

### DEC-126 — The programme closes on the delivered scope; the remaining work is a deferral register with triggers, not an omission

*Date*: 2026-11-26 (`WAVE-3.5`) · *Status*: Accepted (Level-1 direction, human lead — `go` on the close-out recommendation)

**Context.** Stages 1, 2 and 3 are closed: the platform builds clean, the suites pass (**643 unit + 152 integration**), the schema is the migrations' (**8** applied), the container image carries the API and the client (**335 files**) and a nine-claim check proves it runs, and the seam verifies (**7 checks**). The roadmap's defined waves are finished; `WAVE-3.4` and `WAVE-3.5` were added for the operability follow-up and this close. The repository nevertheless held **42 `PROPOSED` items** and no document saying what the programme accepts as delivered and what it does not — a reader could not tell an accepted scope from an unfinished one, and `README.md` still described Stage 1 as the delivery state (`WI-0107`).

**Decision.** The programme **closes** on the scope it delivered, and the rest is a **deferral register**: `docs/handoff/Programme-Close.md` records the delivered scope with its evidence, the **40** items still open after this wave closes `WI-0107` and `WI-0108`, each under a theme with the trigger that would make it worth doing, the risks accepted, and the three candidate tracks for a next session — in this order: **deployability and browser identity** (`WI-0158`, `WI-0097`), **real data** (`WI-0136`, with the two `P1` items `WI-0071`/`WI-0072`), and **the agent runtime** (`WI-0092`, `WI-0095`, `WI-0091`, `DEC-046`). Nothing is marked `DONE` that was not delivered, and nothing is dropped: every deferred item keeps its backlog id and its status.

**Rationale.** A programme that stays open indefinitely has no baseline to hand to the next owner; a close that says "this is what exists, this is what does not, and here is what would change that" is falsifiable and cheap to audit. The alternative — calling the open items "out of scope" without recording them — would be the same list with less information, and the alternative of implementing all 40 is not a wrap-up, it is a new programme with decisions this one does not own (an Azure subscription and tenant, a market-data source, a model provider, a component system).

**Consequences.** `Programme-Close.md` becomes the first document a new owner reads after the README. The backlog remains the single source of truth for the 40 items and their statuses; the close does not change them. Any further session still needs its own Level-1 `DEC-`, and re-opening a delivered wave still takes a new wave or a `-Refinement` (`AGENTS.md` §7). The closing commit may be tagged as the release marker; a tag is local and reversible, and a push is not part of this decision.

### DEC-127 — The client ships a light theme and it is the default; the theme is one attribute and one palette of variables

*Date*: 2026-11-26 (`WAVE-3.7`) · *Status*: Accepted (Level-1 direction, human lead — "offer a light theme in addition to the dark theme, and make the light theme the default") · **amended by `DEC-136`** (2026-11-29): the theme control lives in Settings; the top bar no longer carries a toggle

**Context.** The client shipped one palette, dark, hard-coded in the `:root` block of `app.css` plus a handful of colours inside the two JavaScript chart modules. The human lead asked for a light theme **in addition**, with light as the default. A second stylesheet would double every rule; the palette variables were already the whole theme for the hand-written SVG and tables, so the cheap and honest shape was to make the variables the contract and let the attribute choose.

**Decision.** The client ships **two palettes of the same tokens**: light in `:root` (the default, with `color-scheme: light` and a light `theme-color`), dark under `html[data-theme="dark"]`. A **toggle in the top app bar** switches them and names the theme it switches *to*. The choice is remembered per browser in `localStorage` under `piq-theme` — a display preference, not a credential (`DEC-062` keeps credentials in memory) — and an inline script in `index.html` applies it **before the stylesheet paints**, so a reload does not flash the default. `js/piq-theme.js` owns the attribute and announces every change with one document event, `piq-theme-changed`. The price chart and the diagram engine read the palette from CSS at render and **repaint themselves** on that event; ApexCharts and Plotly keep their library defaults for now (`WI-0170`). No package, no second stylesheet, no CDN.

**Rationale.** A workbench is a reading surface for recorded numbers: a report-like light palette is the safer default in daylight and on a shared screen, and dark remains one click away for a low-light desk. Making the variables the contract means a panel cannot be "forgotten" — `PiqThemeContractTests` pins that both palettes define the same colour tokens, that no token refers to itself, and that neither chart module writes the attribute or keeps a private palette. Ignoring the operating system's preference is deliberate: the direction was "light by default", and a dark-OS user who has chosen nothing gets light.

**Consequences.** Every colour added from now on must be a token defined in **both** palettes; a hard-coded colour in `app.css` or a chart module is a defect the contract tests catch. The two library-drawn panels (ApexCharts, Plotly) are light-friendly by default and stay as they were in dark mode — that inconsistency is recorded as `WI-0170`, not hidden. The chart engines repaint on a toggle; a diagram is re-rendered from its stored source, which keeps its zoom.

### DEC-128 — A development session survives a refresh and lasts thirty days; production still needs the Entra flow

*Date*: 2026-11-28 (`WAVE-3.8`) · *Status*: Accepted (Level-1 direction, human lead — the session should not ask again every day, and may expire after about a month)

**Context.** The lead reported two things: the `admin` sign-in "does not work", and the session is not kept. The first was checked against the running API before anything changed — `analyst`, `pm` and `admin` all answer **200** at `POST /api/security/development-token`, `admin` comes back with all eleven capabilities, and `/api/security/me` with that token answers 200 — so the credentials that were handed over are valid and the refusal (if any) is not the identity list. The second is architectural: `DEC-062` kept both tokens **in memory only**, so a refresh signed the analyst out by design, and the bearer token itself lived **60 minutes**, so even an unrefreshed tab went stale within the hour.

**Decision.** The **development** session is durable:

1. `Authentication:LocalDevelopment:TokenLifetimeMinutes` is **43200** (30 days) in `appsettings.Development.json` — the platform issues a month-long dev token and reports its expiry in `expiresIn`.
2. The client keeps **one record** in `localStorage` under `piq-session` (`PiqStoredSession`): both tokens, the display name, the granted capabilities and the expiry the platform reported. It is restored on load, **validated once** against `/api/security/me`, and cleared on an HTTP refusal, on expiry, on sign-out, or when the record cannot be parsed. A server that cannot be reached keeps the session (a restart is not a refusal).
3. `PiqCredentials.IsSignedIn` now honours the expiry, so a token past its month reads as signed out everywhere the shell asks.

This **supersedes `DEC-062`'s "nothing in browser storage" for the development identity model only**. Production is unchanged: the Entra ID flow and the browser-credential question remain `DEC-017`/`WI-0097`, and a deployment must not copy this record shape.

**Rationale.** Persistence without a longer lifetime lasts an hour; a longer lifetime without persistence dies at the first refresh. The two are one decision. The trade is stated plainly: `localStorage` is readable by any script running on this origin, so a stolen browser profile yields a month-long development session — acceptable for a non-production identity model on a client that loads no third-party script and no CDN (`DEC-083`), and unacceptable for production, which is exactly why the record says so.

**Consequences.** The sign-in page no longer claims a refresh signs you out, and the credentials type no longer says "in memory only". `PiqSessionContractTests` pins the record's round-trip, its expiry boundary, the refusal of half-written records and the store's expiry handling (**5 unit facts**), and the deployment check now asserts the issued lifetime (**13 claims**). The reported `admin` failure has no defect behind it in this repository: the exact strings authenticate, so if the browser still refuses them the callout carries the platform's reason and that is what to report next.

**Addendum (`WAVE-3.9`, 2026-11-28).** A one-hour bearer token is right for an **API** and wrong for an **app** that stays open. PIQ is both: the token endpoint is an API, where a short-lived access token is the correct default, and the workbench is an app, which must not ask hourly. The two are reconciled by the session record above, plus — in production — the identity provider's refresh/silent flow. The development issuer has no refresh endpoint, so its token lifetime **is** the session length: **43200 minutes**, confirmed from the running container as `expiresIn = 2592000`. A production deployment must not stretch an access token to a month; it must refresh (`WI-0097`).

### DEC-129 — Diagnostics are one client-side sink, shown in a panel that stays collapsed until something is wrong

*Date*: 2026-11-28 (`WAVE-3.10`) · *Status*: Accepted (Level-1 direction, human lead — "all telemetry and diagnostics sent to a UI panel that shows issues as those are found", expandable, collapsed until an issue)

**Context.** The lead clicked the `SMOKE-ZZ` opportunity and got a deserialization message instead of a page, and saw it only as a line on the page. The same class of failure — a call refused, a payload the client cannot read, a browser error — was previously visible only where the page happened to render it, or in a console nobody has open. `../Edam`'s `DiagnosticsLogControl` (WinUI, a view model over a list) was offered as the reference. This client cannot reuse a WinUI control, and a package for a log panel would be the dependency this repository has refused four times.

**Decision.** One **client-side sink**, and one panel:

1. `PiqDiagnostics` (in `PIQ.Client.Shared`, DI scoped) holds at most **200** entries, newest first, with a severity (`Info`/`Warning`/`Error`), the source (`API`/`Browser`/`Client`), a one-line message and an optional detail. It counts errors and warnings separately, raises `Changed` on every report and clear, and holds **no payload and no credential**.
2. **Every failed API call reports into it** from the one place all calls pass through (`PiqApiClient.SendAsync`): a network failure or a 5xx is an `Error`, a 4xx refusal is a `Warning`, an unreadable payload is an `Error` with the serializer's message — which is exactly the line the lead saw.
3. **The browser's own errors report into it** through `piq-diagnostics.js`: `error` and `unhandledrejection` are forwarded to `[JSInvokable] ReportBrowserIssue`, one listener pair per page, removed on disposal.
4. **The panel** (`PiqDiagnosticsPanel`, in the shell) is **collapsed until an issue is found**: it renders a thin bar with a severity dot and the counts, and expands itself when the issue count grows. It can be collapsed again by hand, and offers *Copy* (all entries as text, for a report) and *Clear*.

**Rationale.** The Edam shape — a view model plus a control — is right; what this wave does differently is put the sink where the failures already are (the client's one API boundary and the browser's two window events) and keep it framework-free, so there is no package, no second state container and no console-only diagnostic. Collapsed-by-default is the whole ergonomic point: a quiet page stays quiet, and a failure opens the thing that explains it. Bounded capacity and counters are what keep a failed poll from becoming a memory leak or a permanently open panel.

**Consequences.** A page no longer needs its own error surface for a failed call — it still shows its own message, and the panel holds the evidence beside it. `PiqDiagnosticsTests` pins the sink (newest-first, the bound and its counters, blank naming, clear) and the panel's collapsed default and subscription (**6 facts**). The panel is inside the shell, so it is present on every page, signed in or not. A future telemetry *upload* would be a separate decision: nothing leaves this browser today.

### DEC-130 — The UI session opens as `WAVE-3.11`: the render evidence first, then the two library panels, then the component-system decision

*Date*: 2026-11-28 (`WAVE-3.11`) · *Status*: Accepted (Level-1 direction, human lead — the session is opened, with the scope "render evidence + dark-mode panels + component-system decision")

**Context.** The programme closed on 2026-11-26 (`DEC-126`) with the client's presentation and diagnostics seeded as a session of their own (`docs/handoff/UI-Session-Kickoff.md`), and that seed has been `DEFERRED` since: `WAVE-3.10` closed the detail page and the diagnostics panel, and no wave was defined ahead. The seed listed ten open UI items but named the one that must be decided first — how rendering is proved (`WI-0096`, `DEC-091`) — because it changes what "done" means for every other item. The API, schema and analytics are closed; this session may not re-scope them.

**Decision.** The session opens as **`Session: Stage-3-Wave-3.11`**, one wave (`WAVE-3.11`), `EPIC-111`, with three work items in this order:

1. **`WI-0096`** — the render-evidence gate: a recorded answer to how rendering is proved, and the instrument that answer requires (`DEC-131`).
2. **`WI-0170`** — the ApexCharts and Plotly panels follow the dark palette instead of keeping their library defaults.
3. **`WI-0114`** — the component-system decision: record whether hand-written components are the delivery standard, or name what would reopen procurement.

New work-item identifiers are allocated **from `WI-0180`**. The session's boundary is the client's presentation, interaction and diagnostics only: **no route, no migration, no package reference under `src/`, no recorded number, no API or schema change**. Declined and left `PROPOSED` rather than absorbed: thesis authoring (`WI-0112`), a catalog read (`WI-0113`), the memory narrative (`WI-0115`), the risk workbench surface (`WI-0139`), the bundle-size items (`WI-0101`, `WI-0106`, `WI-0111`), the scenario-distribution absence (`WI-0104`), the small honest gaps (`WI-0109`, `WI-0110`, `WI-0088`, `WI-0093`) and the screens for the risk-model, analogue and calibration routes.

**Rationale.** The three items are one coherent unit: the gate must exist before a visual claim can be made, `WI-0170` is the smallest real visual defect with which to prove the gate, and `WI-0114` is a decision that unblocks every later screen and costs no code. Anything larger would mix a first visual proof with new-screen composition, which `DEC-108` reserves for its own decision. The alternative — the component-system decision first — would produce a document whose first line ("every new screen re-litigates this") is tested by nothing this session.

**Consequences.** The wave section and its master-table row are written in the same revision as this decision, before the first edit. Every discovery becomes a `PROPOSED` item from `WI-0180` rather than scope. The wave closes only with the render decision recorded, the harness's numbers in the validation record, and `Verify-SessionSeam.ps1` at exit 0.

### DEC-131 — Rendering is proved by a package-free harness that drives the installed Chrome; a named DOM assertion and a PNG are the evidence

*Date*: 2026-11-28 (`WAVE-3.11`) · *Status*: Accepted (Level-1 direction, human lead — the package-free arm, chosen over Playwright and over recording HTTP-and-unit facts as the ceiling)

**Context.** `DEC-091` refuses a render claim without evidence, and `WAVE-3.11`'s first item is to make such evidence possible. Three shapes were offered in the seed (§5): a pinned Playwright harness, a recorded standard that HTTP and unit facts are the ceiling, or a narrower harness. The measured facts on this workstation decide between them: **Node 24.19.0** and **npm 12.0.2** are installed, **Chrome 158.0.8127.37** and **Edge 158.0.4370.45** are installed, the Playwright **browser binaries** are cached — but `playwright-core` exists only in a transient `_npx` cache (1.57.0, 1.62.0), no package is referenced by the repository, and the **npm registry is unreachable from here** (a TLS failure). A package that cannot be installed is not a decision this session can take.

**Decision.** Rendering is proved by **`tools/Invoke-ClientRenderCheck.ps1`** and **`tools/client-render-check/check.mjs`**:

1. **No package.** The driver uses Node's built-in modules only (`node:fs`, `node:child_process`, and the global `WebSocket`) and speaks the **Chrome DevTools Protocol** to a headless Chrome launched with `--headless=new --remote-debugging-port=0` and a throwaway profile. No npm dependency, no CDN, no second origin.
2. **It signs in the way the app does.** The script obtains a development token from `POST /api/security/development-token` with the `.env` application token and a named development identity, then writes the **`piq-session` record** (`DEC-128`) into the page's `localStorage` before navigation — the same shape the client restores — so the asserted page is the signed-in page and not the sign-in screen.
3. **Evidence is a route, an assertion and a PNG.** For each named route the check records the HTTP status of the shell, waits for the client's own render marker, asserts a named DOM fact (a selector's text or an element's computed colour), and writes a screenshot to `artifacts/render-check/`; the browser's version, the route and the assertion are printed as numbers.
4. **A missing browser is a named absence, not a pass.** If no supported browser is found the command exits **2** with the paths it looked for; it never exits 0 without a rendered page.

It is a **tool, not a bundle asset**: nothing under `src/` references it, no image carries it, and no chart, font or script is fetched from it. Its licence position is therefore "the workstation's browser and the repository's own script": nothing is redistributed and nothing is procured.

**Rationale.** This is the `DEC-096` shape applied to a test tool — what is used (Chrome, already installed; Node built-ins; the repository's script), its licence (none newly granted), its delivery (two files in `tools/`, no feed — which is also why Playwright was refused today), its disposal (delete the two paths; the client and the image are untouched). It keeps the repository's standing posture — no package, no CDN, one origin — while turning "the page paints" from a claim into a recorded observation. Playwright's richer waiting would be nicer; a dependency that cannot currently be installed would be worse than a smaller instrument that runs.

**Consequences.** `DEC-091` is **amended, not reversed**: "it compiles" is still not "it paints", and a claim that "it paints" now must cite the harness's route, assertion and PNG. The gate is deliberately **non-hermetic** — it needs an installed browser — and the harness says so in its output; a CI host would have to provision Chrome. The harness is **not** part of `Run-PiqTests.ps1`'s suites (it is not a test framework), so its numbers travel into `docs/validation/validation-index.md` as a command and its output. A later Playwright driver may replace `check.mjs` without changing what "done" means.

### DEC-132 — The hand-written component arm is the delivery standard; no component system is procured

*Date*: 2026-11-28 (`WAVE-3.11`) · *Status*: Accepted (the component-system decision is part of this session's authorized scope, `DEC-130`)

**Context.** `DEC-061` shipped `WAVE-1.6` as the **package-free client arm** and left the presentation stack as "an open procurement decision"; `DEC-089` declined MudBlazor, the Tailwind toolchain and bUnit again for `WAVE-1.20`, because the four workbenches needed a table and a form and the hand-written arm could carry them. Eight waves later every screen is hand-written Razor over the 28 colour tokens, and the open question has cost a paragraph at the open of every wave: `WI-0114` exists to stop that, and its own text says the question is no longer "can the client be built without a package" but whether a component system will ever be procured.

**Decision.** The **hand-written arm is the delivery standard**. The client's component set is the Razor components under `src/PIQ.Client.Wasm/Components`, `Shared` and `Layout`, styled by the tokens in `wwwroot/css/app.css`; the component gallery at `/components` is its visual index and the place a new primitive is shown. A new screen **composes** those; a shape the set does not have becomes **a component in this repository**, never a package. No component library is procured: MudBlazor, the Tailwind toolchain and bUnit stay unapproved, and `DEC-061`'s procurement question is **closed**. The two chart libraries remain the approved, vendored exceptions (`DEC-068` ApexCharts for Blazor, `DEC-072` Plotly) because they render recorded numbers the platform cannot draw in SVG by hand. A future component system would need a **new Level-1 decision** in the `DEC-069`/`DEC-096` shape — what is used, its licence, its delivery, its disposal — and it must name the screens it replaces and what happens to the tokens, the gallery and the render check.

**Rationale.** The work this client does is to render recorded figures honestly, with an explicit absence for every gap; the primitives that matter for that — the panel, the score tile, the health gauge, the status tag, the diagnostics panel, the four chart shells — already exist, are pinned by facts, and are small enough to read. A component library would be a **second design system** beside the token palette and the two chart palettes, so every theme change (`DEC-127`) and every dark-mode panel (`WI-0170`) would need a bridge between two owners of colour; it would add a bundle the analyst downloads, a supply-chain surface this repository has declined five times, and a dependency whose upgrade could re-style a screen nobody was looking at. The decision is also cheap to reverse: no code is deleted to take it, and the cost of *not* taking it — re-litigating the same question wave after wave — is the cost `WI-0114` names.

**Consequences.** `WI-0114` closes `DONE` and `DEC-061`'s status records that its procurement question is closed by this decision; `DEC-089` stands as the precedent for the workbenches. A screen that needs a widget not in the set gets a component and, where it is reusable, a line in the gallery. The bundle keeps its two approved chart engines and no third design language, and the render check (`DEC-131`) now asserts the theme behaviour of both of them, so "a panel was forgotten" is a measurable defect rather than a review opinion.

### DEC-133 — The diagnostics panel is part of the page: in-flow below the content, opened and closed by the reader

*Date*: 2026-11-29 (`WAVE-3.12`) · *Status*: Accepted (Level-1 direction, human lead — "don't put the diagnostics panel floating on the bottom or the right side, there should be an expandable panel so user can expand or collapse it as needed")

**Context.** `DEC-129` put the panel in the shell and kept it collapsed until something was wrong, but the implementation made it an overlay: `position: fixed; right: 0.75rem; bottom: 0.75rem; z-index: 40; width: min(48rem, 96vw)`. It covers the page it reports on, never aligns with the reading column, and reads as a browser notification rather than as part of the workbench. The human lead asked for an **expandable panel** a reader opens and closes as needed, and explicitly not one floating at the bottom or the right.

**Decision.** The panel is a **part of the shell's reading column**:

1. It renders inside `main.piq-main`, **below** the page content and above the end of the column — normal flow, no fixed positioning, no stacking index, the same maximum width as `.piq-content`.
2. The collapsed state is the bar (severity dot, title, counts, chevron). The chevron button **expands** it to the entry list or the empty state and **collapses** it again.
3. It still expands itself when a new issue arrives (`DEC-129`) and still offers *Copy* and *Clear* while expanded.

**Rationale.** A diagnostics view is read *beside* the failure, so it must not cover the failure: an overlay that sits on the analyst's chart is the wrong shape for a panel an analyst opens to understand why the chart is empty. In-flow placement also means it reflows the page only while open, it cannot obscure a table or a chart at any window size, and it matches the workbench idiom every other panel follows (a bordered surface in the reading column). The alternative — keeping the overlay and adding a dock/undock control — would add state and a second placement without answering the request.

**Consequences.** `PiqDiagnosticsPanel` moves inside `<main>` in `PiqMainLayout.razor`; `.piq-diagnostics` loses `position`, `right`, `bottom`, `z-index`, its viewport-relative width and its floating shadow. The render check asserts the panel's computed `position` is `static`, that it is inside `main.piq-main`, and that the reader can expand it (`aria-expanded="true"`, contents rendered) and collapse it again. An overlay or docked variant would be a new decision.

### DEC-134 — The diagnostics panel is docked to the bottom edge of the main panel, full width and flush

*Date*: 2026-11-29 (`WAVE-3.13`) · *Status*: Accepted (Level-1 direction, human lead — "the diagnostics panel must fully dock in the bottom of the main window/panel … right now still floating a bit to the bottom")

**Context.** `DEC-133` took the panel out of the corner and put it in the flow, but kept the card: `margin-top`, a border on all four sides, rounded corners and a maximum width. On a short page it sits a little above the bottom of the window with the page's own spacing beneath it, which is the "floating a bit" the lead reported; on a long page it is simply the last thing after the content. A **dock** is a different shape: attached to the edge of the work surface, spanning it, with the content scrolling above it rather than past it.

**Decision.** The shell's main panel becomes two rows: a **scrolling content area** (`.piq-main-scroll`, holding the breadcrumbs and the page) and the **diagnostics panel docked to its bottom edge**:

1. The panel is the last child of `main.piq-main`, `flex: 0 0 auto`, **full width** of the column, **no margin**, **no rounded corners**, no all-round border — a single `border-top` where it meets the content.
2. Its **bottom edge is the main panel's bottom edge**; the page content scrolls above it, so the collapsed bar is always reachable at the bottom of the window.
3. Expanded, the panel grows upward (bounded list height) and the content area shrinks; collapsed, it is one bar. `DEC-129`'s behaviour — collapsed by default, opens on a new issue, *Copy* and *Clear* — is unchanged.

The docked side is **bottom**. Docking right is a legitimate alternative the lead named, but it is a different layout with a different set of consequences, and choosing it now would be a second change to the same panel; a later direction can move it with its own decision.

**Rationale.** "Docked" has to mean attached: the previous card kept the panel at arm's length from the edge, which is what the lead saw. Making the content area scroll rather than the window is what lets the bar stay at the bottom edge without `position: fixed` — the panel is still part of the layout, so it cannot cover content, and the page can still be read to its last line because the scroll area reserves the panel's height.

**Consequences.** `.piq-shell` becomes viewport-height with the workspace filling it, `.piq-main` a flex column, and the page's padding moves to `.piq-main-scroll` (the media query follows it). The render check asserts the panel's bottom edge equals the main panel's (`docked`), that it spans its width (`full`), and still asserts expand/collapse. The panel remains non-overlay: a computed `position` of `fixed` or `absolute` would fail.

### DEC-135 — Settings live at the bottom of the navigation drawer and open a modal; the only client preference is the theme

*Date*: 2026-11-29 (`WAVE-3.13`) · *Status*: Accepted (Level-1 direction, human lead — "the settings/configuration/options should be on the left drawer on the bottom as is typically is found; upon click a modal window should be provided to work with those")

**Context.** The client has no settings surface at all. The only thing a reader can change is the theme, from the top bar; everything else called "configuration" is host-side (connector keys, the scheduler, CORS, token lifetime) and lives in the API's configuration files, not in the browser. A settings entry that pretended to edit those in a modal would be a lie about where they live, and `DEC-108` makes a new surface its own decision regardless.

**Decision.** The navigation drawer gains a **Settings** entry **pinned to its bottom**, visually separated from the four pages, and it opens a **modal dialog** over the page:

1. **Appearance** — Light / Dark, the only preference a browser can honestly hold. It is the same `piq-theme` key `DEC-127` defined; **no new storage key** is introduced.
2. **Session** — who is signed in, the capabilities the platform granted, the expiry, and **Sign out** (or a Sign in link when signed out).
3. **About** — the API origin the client is configured with and the client assembly's version, read from configuration rather than hard-coded.
4. The dialog is a same-page overlay: `role="dialog"`, `aria-modal="true"`, dismissible by Escape, backdrop click and a Close button, with focus moved into it when it opens. **No package, no route, no new state container** — the drawer raises `OnOpenSettings` and the shell owns one boolean.

It is **not** a host-configuration editor, and the modal says so: connector keys, the scheduler and CORS are changed in the API's configuration, not here.

**Rationale.** A settings entry at the bottom of the drawer is where readers look for it, and a modal keeps it available signed in or out without adding a route. Theme is the only preference the client legitimately owns; the rest is either the platform's (read-only facts about the session and the build) or the host's (configuration files). Presenting the latter as editable would invite an analyst to expect a browser change to move a server setting.

**Consequences.** The top bar's theme label and the modal's choice must not disagree, so both read the one theme service (`PiqChartTheme`, which already follows `piq-theme-changed`) and a change from either repaints the charts and relabels the bar. The render check asserts the drawer entry, the modal and its sections, a theme change made inside the modal (`html[data-theme="dark"]`), and the close. A unit fact pins the dialog's modal semantics, its Escape path and the absence of a second storage key; another pins the drawer entry and the shell's ownership of the open state.

### DEC-136 — The theme control lives only in Settings; the top bar no longer carries a toggle

*Date*: 2026-11-29 (`WAVE-3.14`) · *Status*: Accepted (Level-1 direction, human lead — "we don't need the 'Dark theme' button on the top banner any more since is on settings")

**Context.** `DEC-127` put a theme toggle in the top app bar because that was the only place a display preference could live. `DEC-135` has since added the Settings modal, whose Appearance section is a better home: the top bar now carries two controls for one preference, and its button labelled "Dark theme" reads as an action on the page rather than a setting.

**Decision.** The **Settings modal is the only theme control**. The top bar keeps the navigation toggle, the brand, the session label, Sign in / Sign out and the agent-reasoning button; its theme button, its theme module import and its theme subscription are removed. `DEC-127`'s palette, default, storage key and pre-paint script are unchanged — only the control's location moves.

**Rationale.** One preference, one control: two writers for the same `piq-theme` value invite a label that disagrees with the page, and the bar is a status region, not a settings surface. The Settings modal is where the lead asked settings to live, and it already shows the current choice with both options visible.

**Consequences.** `PiqTopAppBar` loses its `PiqChartTheme` dependency; the chart repaint path is unaffected because the settings modal changes the theme through `js/piq-theme.js` and `PiqChartTheme` still listens. The render check asserts that no theme control is left in the top bar, and the theme-change evidence moves entirely to the settings route. A keyboard shortcut or a bar toggle would be a new decision.

### DEC-137 — The diagnostics panel is reachable from the drawer, and its expanded state is one shared state

*Date*: 2026-11-29 (`WAVE-3.14`) · *Status*: Accepted (Level-1 direction, human lead — "I don't have access to the diagnostics dockable and expandable panel! where it is?")

**Context.** The docked panel is present and clickable — a 38-pixel bar at the very bottom edge of the main panel (measured: `[276, 1162, 1004, 38]` in a 1280×1200 viewport, `elementFromPoint` hits its toggle). But the lead could not find it: a thin strip at the extreme bottom of the window looks like a status line, not the diagnostics surface, and nothing else in the shell points to it. Discoverability is a defect even when the element is technically visible.

**Decision.** The panel gains a **second, explicit way in**, and one state behind both:

1. The navigation drawer gains a **Diagnostics** entry, immediately **above Settings** at its bottom, showing an issue count when there is one. Activating it **expands** the docked panel (and leaves the drawer alone, since the panel is on the page, not in the drawer).
2. The panel's collapsed bar **says what it does**: the chevron is joined by a **Show** / **Hide** word, so the strip reads as a control rather than a footer.
3. The expanded state moves into **one scoped state** (`PiqDiagnosticsView`) that the bar, the drawer entry and the auto-expand-on-new-issue rule all use, so the two controls cannot disagree. It is not a second storage key: the state is per page.

**Rationale.** The docked shape is right (the panel belongs at the bottom edge), so the fix is not to move it again but to make it addressable from where a reader looks — the drawer — and to label the bar. One shared state keeps "expanded" honest across the two entry points; a local flag per control would drift the moment the auto-expand rule fired.

**Consequences.** `PiqDiagnosticsView` is registered scoped in `Program.cs`; `PiqDiagnosticsPanel` reads `View.IsExpanded` instead of its own field, and `PiqNavDrawer` injects the sink for the count and the view for the action (so the drawer becomes `IDisposable`). The render check adds a route that opens the panel from the drawer, asserts `aria-expanded="true"` with the entries/empty state, and restores; a unit fact pins the drawer entry, the shared state and the Show/Hide label.

### DEC-138 — The diagnostics panel docks to the right edge of the window and leaves the drawer

*Date*: 2026-11-29 (`WAVE-3.15`) · *Status*: Accepted (Level-1 direction, human lead — "Just dock the diagnostic panel to the window right side as I have been asking for a while and remove it from the tray") · **superseded in part by `DEC-141`** (2026-11-29): the right side stands; the in-layout placement does not

**Context.** The panel has moved twice: into the page (`DEC-133`) and to the bottom edge (`DEC-134`), and `DEC-137` added a drawer entry because the bottom bar was not findable. The lead's direction is unambiguous and has not changed: the panel belongs on the **right side of the window**, and it must not be a drawer item. A bottom dock consumes vertical reading space and competes with the page's own footer; a right dock is a rail beside the workbench, which is the shape the lead has asked for repeatedly.

**Decision.** The panel is a **right-hand dock** of the main workspace:

1. `main.piq-main` becomes a **row**: the scrolling page (`.piq-main-scroll`) on the left, the diagnostics panel on the right, flush against the window's right edge and **full height** from the top bar to the bottom.
2. **Collapsed** it is a narrow rail (`2.75rem`) with the severity dot, a vertical **Diagnostics** label, the counts and a chevron — always present, always clickable.
3. **Expanded** it is a panel (`min(24rem, 40vw)`) with the header (title, counts, **Hide**), *Copy* / *Clear*, and the scrollable entries or the empty state. The page keeps its own scroll; the panel has its own.
4. The drawer's **Diagnostics entry is removed** (`DEC-137`'s second way in is withdrawn); **Settings stays** in the drawer. An overlay, a bottom dock or a drawer item would be a new decision.

**Rationale.** "Dock to the right" means a rail attached to the window edge, not a strip in the content column and not a menu entry. The rail keeps the panel permanently addressable without a tray and without covering anything; expanding it steals horizontal space while it is open, which is the correct trade for reading a failure beside the page.

**Consequences.** `.piq-main` changes from a column to a row; `.piq-diagnostics` loses its bottom-edge geometry and gains `border-left`, the rail width and a full-height flex column; the expanded header replaces the always-horizontal bar. The render check asserts the panel's right edge equals the main area's right edge, that its height equals it, that it is `static`, and that the rail opens it; the unit facts that pinned the bottom dock and the drawer entry are replaced by the right-dock facts.

### DEC-139 — The top bar ends in a compact user menu; the account is one short word and sign-in/out lives inside

*Date*: 2026-11-29 (`WAVE-3.15`) · *Status*: Accepted (Level-1 direction, human lead — a user button at the far right, the sign-in/out option inside it, and the account message as a single short word such as Analyst or Admin)

**Context.** The banner printed "Signed in as Development Analyst" and a separate **Sign out** button, so the bar carried a full sentence and a destructive action permanently. The lead asked for a **user button at the far right** with the sign-in/out option **inside** it, and for the account to be **one short word**.

**Decision.** The top bar's last element is a **user menu**:

1. Signed in, it is a compact button whose label is a **single short word** derived from the principal — `Development Analyst` → **Analyst**, `Development PM` → **PM**, `Development Admin` → **Admin**, a person's name → its first word. The derivation is one pure function in `PIQ.Client.Shared`, pinned by facts.
2. Activating it opens a small menu with the **full display name**, the granted capability count and **Sign out**. Signed out, the same control is a **Sign in** link; no menu is rendered.
3. The menu closes on Escape, on a click outside it and on sign-out; it is `aria-haspopup="menu"` / `aria-expanded`, and focus moves into it when it opens.
4. The permanent "Sign out" button and the "Signed in as …" sentence leave the bar.

**Rationale.** The bar is a status region: one compact identity control at its right edge is the pattern a reader expects, and it keeps a destructive action one deliberate click away instead of permanently on the chrome. A single word is enough to answer "who am I here?"; the full name is one click away.

**Consequences.** `PiqCredentials` is unchanged; the short label is a presentation function, not a stored value. `PiqTopAppBar` renders the menu inline (it already subscribes to the session, and the menu must repaint with it). The render check's shell assertion changes from "Signed in as …" to the short label; a unit fact pins the derivation and the menu's presence.

### DEC-140 — The agent-reasoning control follows the selection

*Date*: 2026-11-29 (`WAVE-3.15`) · *Status*: Accepted (Level-1 direction, human lead — "the Agent Reasoning button is OK but it may not apply to all selected areas as selected from the tray")

**Context.** The agent-reasoning button is always enabled, but the drawer it opens is about an *opportunity*: on a page with no selection — the memory workbench, the component gallery, an empty list — it opens a frame with nothing to reason about. The lead noticed the mismatch.

**Decision.** The button is **enabled only when an opportunity is selected** (`PiqSessionState.SelectedOpportunityId` is not null). With no selection it is disabled and its `title` says why ("Select an opportunity to ask for its reasoning"). The session already raises `Changed` on a selection, so the bar repaints with the pages. Nothing else about the drawer changes: the platform still exposes no recorded turns (`WI-0095`), and the drawer keeps its named empty state.

**Rationale.** A control that cannot act should say so rather than open an empty frame; disabling is the smallest honest expression of "this applies to a selected opportunity". Hiding it would move the chrome around per page and make the bar unstable.

**Consequences.** The bar's `PiqSessionState` subscription now serves two facts — the session and the selection — and the render check asserts the disabled state on the list page before any row is opened, and the enabled state on a page that selects an opportunity. A future agent surface that is *not* opportunity-scoped would revisit this decision.

### DEC-141 — The diagnostics dock is fixed to the browser window's right edge, and the shell reserves its width

*Date*: 2026-11-29 (`WAVE-3.16`) · *Status*: Accepted (Level-1 direction, human lead — dock the expandable diagnostics panel to the far right of the **browser window**) · **amended by `DEC-142`** (2026-11-29): the far-right anchor stands; the dock starts below the banner

**Context.** `DEC-138` docked the panel to the right edge of the main panel, in the layout, below the banner. That is the far right of the *page column*, not of the *window*: the rail is one layout box in from the window edge and starts below the banner, so the lead — who had asked for the far right of the browser window — did not see it there. The direction is literal and has been repeated.

**Decision.** The panel is a **window-edge dock**:

1. `position: fixed; top: 0; right: 0; bottom: 0;` — full window height from the very top, flush with the right edge, `z-index: 25` (above the page, below the agent drawer and the settings modal).
2. The **shell reserves the dock's width**: `.piq-shell` carries `padding-right: 3rem` while the rail is closed and `min(22rem, 40vw)` while it is open, so the banner, the drawer and the page all end where the dock begins. Nothing is hidden behind it and the user menu is never covered.
3. Closed it is a **3rem rail** with the severity dot, the vertical Diagnostics label, the counts and a chevron; open it is the panel with Hide, Copy, Clear and the entries or the empty state. The toggle is the same.

`DEC-138`'s **right side stands**; its in-layout placement is superseded by this decision.

**Rationale.** "Far right of the browser window" is a position on the viewport, not on a content column. A fixed full-height rail is the only shape that is unambiguously at the window edge whatever the page, the drawer or the scroll position; reserving its width in the shell is what keeps it a dock rather than an overlay that covers the chrome. The earlier objection to a "floating" panel was to a small bottom-right card with margins and a shadow; this rail touches the top and bottom edges and has square corners, so it reads as part of the window frame.

**Consequences.** The shell repaints when the dock opens or closes (it subscribes to `PiqDiagnosticsView.Changed`) so the reserved width follows. The panel leaves the `<main>` column and sits beside the workspace. The render check asserts the panel's right edge equals `window.innerWidth`, its top is `0` and its bottom `innerHeight`, its computed position is `fixed`, and that the user menu is not covered by it; the unit fact that pinned the in-layout dock is replaced.

### DEC-142 — The dock sits below the banner, its label is "Diagnostics" alone, and its button keeps clear of the border

*Date*: 2026-11-29 (`WAVE-3.17`) · *Status*: Accepted (Level-1 direction, human lead — keep the dock at the far right, start it **below the main banner**, title it **"Diagnostics" only**, and give the button padding so the dot does not touch the border) · **superseded in part by `DEC-143`** (2026-11-29): the dock is an in-flow column, not absolutely positioned

**Context.** `DEC-141` fixed the dock to the window's right edge from `top: 0`, so the rail also ran beside the banner. The lead wants it to begin **below the banner**, to be titled **"Diagnostics"** alone (the rail was showing the counts under the label, reading as "Diagnostics no issues"), and to have padding around the button so the severity dot does not sit against the edge.

**Decision.** The dock stays at the far right, with three adjustments:

1. It is anchored in the **workspace**, which begins below the banner: `position: absolute; top: 0; right: 0; bottom: 0` inside a relatively positioned `.piq-workspace`, so its top is the banner's bottom and its bottom is the window's.
2. The **title is exactly "Diagnostics"** in both states. The counts leave the rail entirely; when the panel is open they are a separate muted status line above the entries, not part of the heading.
3. The button gets **room to breathe**: the rail is a `3rem` column with `padding: 1.25rem 0.6rem` and a gap between dot, label and chevron; the open header has `padding: 0.5rem 0.75rem`. The dot is never flush with a border.

The shell's reserved width moves from `padding-right` on the shell to `padding-right` on `.piq-main`'s content, since the dock now lives inside the workspace rather than beside it.

**Rationale.** A rail that also runs beside the banner reads as a window frame rather than a panel attached to the workbench; starting it below the banner puts it with the page it reports on. "Diagnostics" alone is the title the lead asked for — the counts are a status, not the name. And a dot pressed against the border looks like a rendering fault, not a severity marker.

**Consequences.** The layout repaints on the dock's state so the content's reserved width follows. The render check asserts the panel's top equals the top bar's bottom, its right equals `window.innerWidth`, its bottom `innerHeight`, its position `absolute`, that the rail's text is exactly **Diagnostics**, and that the main content's right edge stays left of the dock. `DEC-141`'s far-right anchor stands; its `top: 0` and full-window height do not.

### DEC-143 — The dock is a column of the workbench, in the layout, so it can never hide or overlap the page

*Date*: 2026-11-29 (`WAVE-3.18`) · *Status*: Accepted (Level-1 direction, human lead — the panel must not hide or overlap anything and must sit below the top banner)

**Context.** `DEC-142` anchored the dock in the workspace with `position: absolute` and compensated with `padding-right` on the page. That is a reservation, not a layout: anything that does not honour the padding — a fixed drawer, a future full-bleed surface, the window scrollbar — can still meet the panel. The lead's requirement is stronger than "no overlap in the measurements I took": **the panel must not be able to hide or overlap anything**, and it must sit below the banner.

**Decision.** The panel is a **flex column of the workbench**, in normal flow:

1. `.piq-workspace` is a row of three: the navigation drawer, the page (`flex: 1 1 auto`, its own scroll), and the diagnostics dock (`flex: 0 0 auto`, `3rem` closed / `min(22rem, 40vw)` open, `border-left`).
2. The dock has **no `position`, no `z-index`, no offsets**. It cannot cover the page because it is not over it; opening it takes width from the page, which reflows.
3. Its top is the banner's bottom and its bottom is the window's, because the workspace is the row below the banner.

**Rationale.** An in-flow column cannot overlap anything by construction, while `absolute` + reserved padding only works as long as every other surface cooperates. The earlier worry — that an in-flow dock is not at the window's edge — does not hold here: the workspace spans the full width under the banner, so its last column ends at the window's right edge.

**Consequences.** `.piq-main` loses its `padding-right` reservation and the shell no longer needs the open/closed class or a subscription to the dock's state; the dock's own width change reflows the row. The render check asserts the panel's top equals the top bar's bottom, its right equals `window.innerWidth`, its bottom `innerHeight`, its computed position `static`, and that the page's scroll area ends left of it — closed **and** open. `DEC-142`'s below-banner anchor and single-word title stand; its absolute anchoring is superseded.

### DEC-144 — An analyst can add a ticker through one onboarding route, and ingestion remains the only hand that creates the row

*Date*: 2026-11-29 (`WAVE-3.19`) · *Status*: Accepted (Level-1 direction, human lead — "I don't see a clear path for a new symbol on-boarding … where this begin"; the plan was recorded in `WI-0182` and the lead has now asked for it)

**Context.** `IOpportunityRepository` is explicit: *"This contract does not create opportunities. Ingestion is the single write path for a new canonical row."* An analyst could therefore track only what a connector had already ingested, and nothing in the client or the API offered a way to say "track this ticker". `WI-0182` recorded the gap; this decision builds the first half of its plan — the onboarding route and the one client write — while leaving the provider enrichment to the ingestion path that already exists.

**Decision.** One route and one form:

1. **`POST /api/opportunities`**, guarded by **`Opportunity.Update`** (which `pm` and `admin` already hold), body `{ "symbol": "AAPL" }`. A duplicate answers **409** with the existing identifier; a malformed symbol **400**; no configured market-data provider **503**; a provider that refuses the symbol **422** with its reason.
2. The **application service** normalises the symbol, asks the configured market-data provider for the security identity (`GetSecurityIdentityAsync`), and hands the payload to **`ICanonicalIngestionService` with `OpportunityId = Guid.Empty`** — the documented mode in which ingestion resolves the symbol and **creates the opportunity**. It then makes a best-effort read of the last 90 days of daily bars and ingests them against the new identifier; a failure there is a stated note, not a failed onboarding.
3. The **actor** is recorded by passing `JobId = "onboarding:{principal}"` to the ingestion path, so provenance names who asked for the row. No new table and no migration in this wave.
4. The **client** gains exactly one write: `PiqApiClient.AddOpportunityAsync`, called from an **Add opportunity** form on the opportunities page (symbol input, a refusal shown as a refusal, the list refreshed on success). `DEC-090`'s read-only posture is **amended for this write only**.

**Rationale.** The architecture already has the right write path — ingestion creates an opportunity when the identifier is empty — so onboarding is a thin application service and an endpoint, not a second way to mint rows. A typed symbol is the smallest honest input; the provider decides whether it exists, and the platform says so when it does not. Putting the form on the opportunities page answers "where does this begin" at the place the list already lives.

**Consequences.** `IOpportunityOnboardingService` is registered in `AddPiqApplication`; `OpportunityEndpoints` gains the POST. The client's read-only posture is amended in `DEC-090`, and the production credential gap (`WI-0097`) still applies to a deployed browser. The provider call means the route needs a configured market-data connector; the hosted group has Yahoo configured, and a host without one answers the named absence rather than failing silently. Integration facts cover 401/403/400/409 without a network call; the 201 path is proved against the running host.

### DEC-145 — The diagnostics panel has a trace level, chosen in Settings and remembered per browser under `piq-trace`

*Date*: 2026-11-29 (`WAVE-3.20`) · *Status*: Accepted (Level-1 direction, human lead — the session handover declares `Session: Stage-3-Wave-3.20` with `DEC-145` and `WI-0194` as its entry items; the five points the draft left open in `WAVE-3.19` are settled below)

**Context.** The sink records failures; an analyst troubleshooting a workflow also needs to see the work that *succeeded* — which call, to which route, how long it took, in what order. `DEC-129` deliberately kept the sink quiet and expands the panel on an issue, and `DEC-137` kept the panel collapsible, so a trace level has to be opt-in and must not change the quiet default. The draft recorded in `WAVE-3.19` named three levels and a new key; this session accepts it and settles what is traced, what is never traced and how the bound is shared.

**Decision.**

1. **Three levels, exact labels.** **Failures only** is the default and behaves exactly as today (warnings and errors only; the panel stays quiet). **Workflow** adds one `Info` entry per successful API call. **Verbose** adds those entries and the navigation and session-lifecycle lines below. The stored values are `failures`, `workflow` and `verbose`; an absent, unknown or refused value reads as `failures` — a display preference never stops the client from loading.

2. **One new key, one module.** The level lives per browser under **`piq-trace`**, owned by `wwwroot/js/piq-trace.js` (`get`/`set`) and reached from C# through one service (`PiqTraceStorage`), on the pattern `piq-theme` and `piq-session` established. It is read once at startup **before the first trace and before the session restore**, so a restored session's lines are admitted at the stored level; the settings modal writes it through the same service. It is a display preference, not a credential: no token, password or principal secret is stored with it. This is the client's **third** browser key (`DEC-062`, `DEC-128`) and is recorded here deliberately.

3. **What is traced — the API boundary, once.** Every call passes `PiqApiClient.SendAsync`, which is the only place a call is traced: a **successful** call records one `Info` entry with the method, the route **path** (no query string), the status and the elapsed milliseconds — for example `GET /api/opportunities answered 200 in 41 ms`. A **failed** call keeps its single warning/error entry (always recorded at every level) and that entry carries the same elapsed time; it is **not** duplicated as an Info line, so one call is one entry. `Verbose` additionally records, as `Info` entries, navigation (`LocationChanged`, the path navigated to, and the location the shell opened on) and the session lifecycle (the restore outcome, a sign-in, a sign-out). No other component traces; a read method must not trace its own call.

4. **What is never traced.** The application token, the bearer token, passwords, request and response bodies, and headers. The route was `AbsolutePath` only at the time — *amended 2026-11-29 by `DEC-149`*: the request line now carries the method, the path and the query string, because the lead asked to see the whole request including its parameters. Session lines name the display name and the outcome, never a credential. *Superseded for the request line only; the rest of this point stands.*

5. **Retention — one 200-entry bound, and information is the first thing evicted.** The sink keeps its 200 entries, newest first, and Info entries share that capacity with failures. An Info entry is the **first eviction candidate**: when the sink is full and an issue arrives, the oldest Info entry is dropped before any issue; when the sink is full of issues and an Info entry arrives, the Info entry is dropped instead of evicting an issue. Failures are never removed to make room for information. `ErrorCount` and `WarningCount` count issues only, so Info never opens the panel (`DEC-129`'s auto-expand listens to the issue count) and never reddens the severity dot.

**Rationale.** It is the observability the lead asked for without turning the default panel into a log firehose: the default is byte-for-byte today's behaviour, the trace is opt-in, the counts still measure issues rather than volume, and the bound cannot be flooded into losing failures. Tracing at the single API boundary keeps one entry per call and one place to change; the path-only route is the smallest route that still answers "which call" without carrying a search phrase into a panel a reader may paste into a report.

**Consequences.** `PiqDiagnostics.Report` returns `null` when the level does not admit an entry or when there is no room for information; failures are unaffected at every level. `PiqApiClient` measures elapsed time around `SendAsync`; `PiqMainLayout` subscribes to `LocationChanged` and unsubscribes on dispose; `PiqSessionPersistence` and the sign-in/sign-out call sites emit the Verbose lines. The settings modal gains a **Traceability** section with the three choices, the selected one marked `aria-pressed`, and a sentence that names `piq-trace` and says it is not a credential. The render check asserts the section, a Workflow level stored by a previous page, and that a Workflow load's Info entries sit beside a panel that still reads **no issues**; unit facts pin the level gating, the eviction order and the counters. No package, no schema, no API change.

### DEC-146 — "Remove a ticker" means archive; purging it is a separate administrative act

*Date*: 2026-11-29 · *Status*: Accepted (Level-1 direction, human lead — "I need to be able to remove or archive a ticker (symbol)"; the lead accepted the draft on 2026-11-29 while opening `Session: Stage-3-Wave-3.21`, settling the two points it left open: **re-onboarding an archived symbol restores it** (point 4) and **a repeat call answers 200 with the current state** (point 9, added below). `WI-0195` is authorized; `WI-0196` (purge) stays `PROPOSED`)

**Context.** The platform can add a ticker and read it, but it cannot retire one. There is no archive flag: `SecurityIdentity.IsActive` is the *market's* "currently active and tradable" value — the Yahoo reader sets it true and `CanonicalIngestionService` ORs it into the stored row — so using it as "archived" would be overwritten by the next provider fetch. The unique index on `SecurityIdentities.Symbol` means a row that stays in the table keeps ownership of its ticker. `TrackedOpportunityReader` feeds every ingestion job from *all* opportunities, and `MemoryMaintenanceJob` reindexes *all* of them, so a row left in place would keep being polled unless the readers exclude it. Hard deletion is not a small act: 20 configurations cascade on the opportunity (`OnDelete(Cascade)`), which would take the thesis audit, the expectation history, the notifications and the ingestion provenance with it; `ConnectorIngestionRun` is deliberately `SetNull`. Across stores, PostgreSQL can delete its search documents (`DeleteByOpportunityAsync`) but has no delete-by-opportunity for memory records, and the catalog has `PurgeAsync`. The client has exactly one write (`DEC-144`, amending `DEC-090`), so a remove action is a second write and another amendment.

**Decision.**

1. **Archive is what "remove" means.** An archived ticker leaves the tracked list and its counts, stops being polled by every ingestion job, keeps its history readable by id, and can be restored. Nothing is deleted.
2. **Storage is two columns, not a table.** `Opportunities` gains `ArchivedAt` (`datetimeoffset`, null = tracked) and `ArchivedBy` (the principal name, bounded). No new table and no new migration beyond these columns; a full opportunity-lifecycle audit table is its own decision if one is ever wanted.
3. **The capability is the existing one.** Archive and restore require `Opportunity.Update`, which `pm` and `admin` already hold and `analyst` does not. **Purge** requires `Administration.Manage`. No new capability and no security-configuration change.
4. **Re-onboarding an archived symbol restores it.** `OpportunityOnboardingService`'s duplicate check already finds the row; when it is archived, the route clears the archive fields, records the new actor and answers a distinct `Restored` outcome with the existing identifier, rather than `409`. The symbol is never duplicated (the unique index is the guarantee), and history resumes rather than restarting. An explicit **Restore** action does the same thing from the row.
5. **Reads change in one composable place.** `OpportunityQueryFilter` gains `includeArchived` (default `false`); `OpportunityRepository.Apply` filters `ArchivedAt == null` unless it is set, so the list and its count agree. `GET /api/opportunities` passes the flag through. Detail by id and by symbol still resolve an archived opportunity, and the client shows it as archived; the workbench reads are unchanged.
6. **Ingestion skips archived rows.** `TrackedOpportunityReader` and `MemoryMaintenanceJob` filter `ArchivedAt == null`, so the three scheduled jobs stop polling the ticker and the projection stops rebuilding it.
7. **Purge is separate.** `DELETE /api/opportunities/{id}` under `Administration.Manage`, with the typed symbol as confirmation in the client, is `WI-0196`. It must delete SQL rows and verify the cascade per table, delete PostgreSQL search documents **and** add the missing memory-record cleanup, purge the catalog artifacts, and state that the audit trail is destroyed. It is destructive and irreversible: it needs its own authorization (`AGENTS.md` §4) and does not travel with the archive change.
8. **`IsActive` is not overloaded.** It stays the market's tradable flag, and the read model keeps reporting it as such. "Archived" is its own fact.
9. **A repeat call is a no-op that reports the state.** Archiving an already-archived ticker, and restoring a tracked one, both answer **200** with the row's current archive state and a `changed` flag rather than 409. The write is idempotent, a retried or double-clicked action is harmless, and the client renders the state it now reads. Only an unknown identifier is a 404 — "nothing was archived twice" is not an error.

**Rationale.** The request has two meanings and only one of them is routine. Archiving is reversible, preserves the record the platform exists to keep, and is the smallest change that actually stops the work — a row in the table is what the jobs read. Purging is an erasure act that removes the evidence of past decisions; bundling it with archive would make the dangerous operation the easy one. Two columns and a filter are cheaper than a soft-delete table, and the unique symbol index turns "add it again" into a restore rather than a second identity.

**Consequences.** One migration (the 9th) adds two nullable columns; the list contract gains an optional query parameter (additive); the client gains a second write and `DEC-090` is amended again, narrowly, for archive and restore; the onboarding result gains a `Restored` outcome and its route a 200 beside 201; the render check gains an archived row and the **Show archived** filter; `WI-0072`'s cross-store consistency becomes a dependency of the purge only. Restoring keeps the recorded history; new bars arrive on the next scheduled run, not on the restore call.

### DEC-147 — The diagnostics panel groups the calls of one action, and an API entry names its route on its own line

*Date*: 2026-11-29 (`WAVE-3.22`) · *Status*: Accepted (Level-1 direction, human lead — "in diagnostics when tracing a request like archiving a group should be created for this particular group of tasks instead of just listing a bunch of calls, also within each API call in the diagnostics the HTTP request URL/URI is much longer that other text in the line and for readability purposes it should be in a line below")

**Context.** Workflow tracing (`DEC-145`) records one `Info` entry per successful call, and the panel renders a flat, newest-first list whose fourth column is the message `METHOD /path answered STATUS in N ms`. One user action is several calls — archiving a ticker is the `POST`, the list reload and sometimes the detail read — so the trace mixes the action's calls with the page-load calls and a reader cannot tell which lines belong to what they just did. And a route carrying an identifier (`/api/opportunities/0f8fad5b-d9cb-469f-a165-70867728950e/archive`) is several times the width of the rest of the line, so the grid either widens or the message wraps mid-word.

**Decision.**

1. **A group is an explicit activity around a user action** — not a time window and not a heuristic. `PiqDiagnostics.BeginActivity(label)` returns a disposable scope; while it is open, every entry the sink records is stamped with the activity's identifier. The scope is closed in a `finally`, so a refusal still closes it and the group reports what happened.
2. **The label names the action and its subject** — `Archive PIQX`, `Restore PIQX`, `Track MSFT` — written by the call site, because that is the only place that knows what the reader just did.
3. **The actions that drive calls open a scope**: the archive and restore action and the onboarding form. Page loads, navigation and the session lines stay ungrouped — they are not one action.
4. **The panel renders a group as a block**: a header (label, call count, elapsed time and whether anything failed) above its entries, which keep their own time, severity and source and are indented under it. Entries with no activity render as they do today. A group is **presentational**: the sink still records only what the level admits, `ErrorCount`/`WarningCount` still measure issues, and Information still never opens the panel.
5. **An API entry names its request on its own line.** *Amended 2026-11-29 by `DEC-149`*: the first line carries the outcome and the elapsed time (`answered 200 in 41 ms`), and the second carries the whole request line — `GET /api/opportunities?skip=0&take=50`, method and query included — in a monospace row that spans the entry's grid and wraps. The field is `Request`; it replaced the path-only `Route`, so the ban on query values in `DEC-145` point 4 no longer applies to this line.
6. **No new storage key, no server change, no package.** The activity list is in memory and bounded like the sink (50 activities).

**Rationale.** The reader thinks in actions, not in calls: "what did the archive do" is answered by a block, and a flat list forces them to reconstruct it from timestamps. An activity scope is the honest grouping key because the call site knows the action, whereas a time window would merge two quick actions and split a slow one. Moving the route to its own row keeps the first line scannable and stops a GUID from setting the column width; it changes no fact the trace carries.

**Consequences.** `PiqDiagnosticEntry` gains `Route` and `ActivityId`; the sink gains `BeginActivity`, records each activity's label, duration, call count and issue count, and stamps entries; `PiqApiClient` passes the route as its own argument and its message no longer repeats it — `DEC-145` point 3 is amended **for presentation only** (the route is still traced, once per call, path only). The opportunities page opens a scope around archive/restore and around onboarding; the panel groups consecutive entries by activity and renders `.piq-diagnostics-route` on its own grid row. Unit facts pin the scope's lifetime, the stamping, the group's counts and the route field; the render check asserts a group named for the action and asserts that the route sits below the message row.

### DEC-148 — One group's diagnostics can be copied on its own, and the whole panel copied as it is shown

*Date*: 2026-11-29 (`WAVE-3.22` refinement) · *Status*: Accepted (Level-1 direction, human lead — "also can you add to make sure that each group can be copied individually or all of them")

**Context.** `DEC-147` renders a user action as one block — a header naming it, its call count, duration and outcome, then its entries — but the panel's Copy still emits one flat list of every entry. A reader investigating one archive has to copy everything and cut the action out of it, and the copied text does not carry the group header at all.

**Decision.**

1. **Two copy controls, one text owner.** `PiqDiagnosticsText` (in `PIQ.Client.Shared`) owns every string the panel copies — one entry, one group, the whole document — and both controls use it through one browser bridge. The panel builds no copy text of its own, so the clipboard cannot drift from what is on screen.
2. **A group's Copy sits in its header** and copies that action alone: the header line (`Archive PIQX · 2 calls · 33 ms · no issues`) followed by its entries. Another group's entries never travel with it, and an ungrouped line never does.
3. **Copy all copies the panel document**: every block in the order the panel shows it — a header and its entries for a group, a plain line for something recorded outside an action, its route on its own line, its detail included.
4. **The confirmation names what was copied** (`Copied Archive PIQX.`) or says the browser refused the clipboard; `piq-diagnostics.js`'s `copy` is unchanged and its `false` is reported, never claimed as success.
5. **The copy is the panel's own text and nothing else** — no credential, no request or response body, no query value (the route stays `AbsolutePath`, `DEC-145` point 4). No new storage key, no server change, no package.

**Rationale.** The action is the unit a reader pastes into a report: an archive's calls are evidence about the archive, and copying the whole panel to extract them is the friction the lead named. One text owner is what stops the two controls from describing the same entries differently.

**Consequences.** `PiqDiagnosticBlock` and `PiqDiagnosticsText` (`Blocks`, `Meta`, `Entry`, `Group`, `All`) join `PIQ.Client.Shared`; the panel's grouping and header text move there, the bar's button reads **Copy all**, and each group header gains a **Copy** button (`data-action="copy-group"`). Unit facts pin one group's text against another's, the document's order and route rows, and the confirmation wording; the render check asserts both controls exist and that a group's Copy reports an outcome.

### DEC-149 — A diagnostic call is shown as its whole request line: the method and the URI, query included

*Date*: 2026-11-29 (`WAVE-3.23`) · *Status*: Accepted (Level-1 direction, human lead — "not only the uri on the next line it should be the whole "GET ... + URI" in the next line, ideally the whole URI with query parameters keys and values will be displayed there also")

**Context.** `DEC-147` moved an API entry's route to its own row and left the method on the first line (`POST answered 200 in 41 ms`), and `DEC-145` point 4 deliberately kept query values out of the panel — a query can carry a search phrase or an identifier. The lead has now asked for the opposite: the row below should be the *whole* request line, method included, and it should show the query's keys and values. A trace that says `POST answered 200` above `/api/opportunities/…/archive` makes a reader join two lines to learn which call it was, and hides the parameters that often explain the result (`?includeArchived=true`, `?skip=0&take=50`).

**Decision.**

1. **The second row is the request line**: `GET /api/opportunities?skip=0&take=50` — the method, the path and the query string as sent. The first line keeps the outcome: `answered 200 in 41 ms` (and, for a refusal, the same shape), so the method appears once.
2. **Query keys and values are shown verbatim**, because they are part of the request the reader is investigating. This **supersedes `DEC-145` point 4** for the request line: the route is no longer path-only.
3. **Nothing else widens.** No request or response body, no header, no bearer or application token is traced — a token travels in a header, never in a URI. The sink stays page-scoped, bounded at 200 entries, and prints no telemetry (`DEC-129`, `DEC-145`).
4. **The copy carries the same request line**, so a pasted report is the whole request, not a fragment (`DEC-148`'s one text owner).
5. **Failures show the same request line** as successes: one call, one entry, with its method, URI and query.
6. **No new storage key, no server change, no package.** The panel is the only reader of the sink.

**Rationale.** The request line is the identity of a call; splitting the method from the URI made the reader reassemble it, and dropping the query made two calls to one route indistinguishable in exactly the cases the panel is used for. The exposure is bounded by where the sink already lives: the page's own memory, shown to the person who made the call, copied only when they press Copy.

**Consequences.** `PiqDiagnosticEntry.Route` becomes `PiqDiagnosticEntry.Request` carrying `METHOD path?query`; `PiqApiClient` builds it from `AbsolutePath` + `QueryString` (`PathAndQuery` is no longer forbidden) and its message loses the method; the entry view renders `.piq-diagnostics-request`; `PiqDiagnosticsText` prints it on its own line; the panel's header and grouping are unchanged. The WAVE-3.20 fact that asserted "the trace never names a query value" is replaced by one that asserts the query **is** named and that no credential is. The render check asserts a request line containing `?skip=0&take=50`. Docs that described the path-only rule are amended (`DEC-145`, `DEC-147`, `current-handoff`).

### DEC-150 — A thesis is authored from the client through the existing write routes, under Thesis.Modify, and every save is a revision

*Date*: 2026-11-29 (`WAVE-3.24`) · *Status*: Accepted (Level-1 direction, human lead — the session opened on "so WI-0201 is next? if so … go", after the wave plan was put to them)

**Context.** `WI-0112` has been `PROPOSED` since `DEC-090` made the workbench read-only. The server already carries the whole write surface — `POST /api/thesis` (statement, scores, assumptions, risks, catalysts, with a content revision against the principal), `POST /api/thesis/{id}/transitions`, `POST /api/thesis/{id}/assumptions/evidence`, `POST /api/opportunities/{id}/expectations` and `…/{id}/outcome` — and the client carries none of it, so the three theses ingestion created sit with empty statements and the workbench says authoring is not exposed. The lead asked what the logical next step was, chose the thesis path, and started the session.

**Decision.**

1. **The shape is a client write per route**, the pattern `DEC-144` and `DEC-146` already set — not a BFF holding the application credential. The client gains one method per write, all through the one `SendAsync` boundary, and `DEC-090` is amended a third time, narrowly.
2. **The capability is `Thesis.Modify`** — `pm` and `admin` hold it, `analyst` does not. No new capability is invented and the security configuration is untouched. An analyst keeps monitor/challenge and may still recompute the health assessment (`Analytics.Execute`), which is a different act.
3. **The submission is the whole thesis document.** `POST /api/thesis` replaces the draft, so the form carries the recorded assumptions, risks and catalysts through unchanged rather than dropping them; editing their lists is a later increment. A statement save must never silently delete a recorded assumption.
4. **The revision is the audit row.** `ThesisSubmitService` already writes `ThesisContentRevisions` against the principal, so this wave adds no audit table and no migration.
5. **No new table, no package, no BFF, no purge.** The client's write relies on the browser holding the application token — the development identity model (`DEC-128`), not a deployed browser (`WI-0097`); that limit is unchanged and is stated in the workbench.
6. **The page offers authoring only to a principal that holds the capability** and names it otherwise — the rule `WI-0200` established for archive.

**Rationale.** The platform exists to hold a living thesis; a reader could monitor one but never state one. The server surface is already there and already records who changed what, so the client path is a small, non-destructive wave rather than a new capability. Posting the whole document is the route's own contract; making the client carry the recorded children through is what keeps a statement edit from becoming a silent deletion.

**Consequences.** `PiqClientCapabilities.ThesisModify`; a `ThesisSubmission` contract with a `From(recorded, …)` factory that preserves assumption ids and the recorded children; `PiqApiClient.SaveThesisAsync`; the workbench's section 1 becomes a form for an author and a capability sentence for everyone else; the lifecycle, evidence and expectation writes follow as `WAVE-3.24`'s later items. Unit facts pin the factory and the gate; the wave's proof includes an integration fact that a save writes a revision and that an analyst is refused.

### DEC-151 — A tracked ticker can be refreshed: its statements, bars and snapshot arrive through the ingestion path on request

*Date*: 2026-12-05 (`WAVE-3.27`) · *Status*: Accepted (Level-1 direction, human lead — the session opened on "next?" after the lead was told the store holds no financial periods or news and that refresh was the recommended next step)

**Context.** The hosted group runs no scheduler (`PIQ__Scheduling__Enabled=false`), and onboarding reads only the security identity and 90 days of bars. The store therefore holds bars and an identity per ticker and **no reported financial periods, no segments, no market snapshot**: the dashboard, the workbench and every composite say "no recorded period". The connectors and the ingestion path for all of it already exist — `EndOfDayIndexingJob` and `MarketDataIngestionJob` do exactly these reads for every tracked symbol on a schedule — so the gap is that a host without a scheduler has no way to ask for one ticker's record to be filled.

**Decision.**

1. **A refresh is an explicit action on one tracked ticker**, not a scheduler: `POST /api/opportunities/{id}/refresh` reads the opportunity, resolves the configured providers, and hands each payload to `ICanonicalIngestionService` with `JobId = "refresh:{principal}"` — the same single write path onboarding uses, so provenance names who asked.
2. **It covers what can be targeted at a symbol**: the security profile and market statistics, 90 days of daily bars when the provider serves adjusted series, the reported statement periods (`10-K`/`10-Q`) and the segment breakdown. **News is not per-symbol** — the RSS request has no ticker, so the refresh does not claim it; the news feed remains a scheduled or separate act.
3. **Each source is best effort and reports what it wrote.** A provider that is not configured, or refuses one payload, does not fail the others: the answer carries per-source row counts and the reasons that were refused, the `IngestionBatchResult` vocabulary the jobs already use.
4. **The capability is `Opportunity.Update`** — the same one that tracks and archives a ticker. No new capability, no security-configuration change.
5. **The route writes through ingestion only.** It adds no table, no migration and no package; the write is idempotent by the ingestion fingerprints, so a second refresh of an unchanged payload writes nothing.

**Rationale.** The platform's analytics are honest but empty without reported facts; a single explicit refresh turns a bare ticker into a documented one through the code that already exists, without turning the scheduler on in a group that is a deployment check rather than a deployment (`DEC-118`, `WI-0160`). Making it a route rather than a config flag keeps the act visible and attributable.

**Consequences.** `IOpportunityRefreshService` and its result model join `PIQ.Application`; `OpportunityEndpoints` gains the route; the client gains `RefreshOpportunityAsync` and a **Refresh this ticker** action on the opportunity detail page for a principal holding `Opportunity.Update`. The integration suite proves 401/403/404 without a network call; the 200 path is proved against the running host, where it should finally put reported periods and segments in the store. `DEC-090`'s write posture is unchanged — the client already writes onboarding, the archive lifecycle and the thesis.

### DEC-152 — Bulk history is a backfill through the provider the platform already holds, chunked by year

*Date*: 2026-12-06 (`WAVE-3.28`) · *Status*: Accepted (Level-1 direction, human lead — "work on WI-0136" after the store was shown holding 90 days of bars against 77 reported periods)

**Context.** `WI-0136` was written as a **procurement**: "10+ years of EOD needs a dataset the platform does not procure today … a data-source decision (terms, licence, cost, retention)". It has since become clear that the connector the platform already runs declares a **backfill** capability: the Yahoo chart endpoint answers any date range under the terms version already recorded (`yahoo-public-terms-2026-11`), and the platform's own ingestion, fingerprints and provenance need no new source. Procuring a second vendor would add licence and cost before the existing one has been used for what it declares.

**Decision.**

1. **No new vendor and no new licence.** Bulk history is read from the market-data providers that declare `ProviderCapability.Backfill`, through `GetDailyBarsAsync(TradeBarRequest(from, to))` — the same request, path and terms the end-of-day job uses.
2. **A backfill is chunked by calendar year**, one ingest per year, so a refusal costs one year rather than the run, the request count is visible, and each year's rows are counted and returned. A chunk that fails is reported and the backfill continues.
3. **It is an explicit action on one tracked ticker**: `POST /api/opportunities/{id}/backfill?years=N` under `Opportunity.Update`, `years` 1–10 (default 5). It is not a scheduler, and it does not fill statements, segments or the snapshot — those belong to the refresh (`DEC-151`).
4. **The write is the single ingestion path**, with `JobId = "backfill:{principal}"`; idempotency is the ingestion fingerprints, so a second backfill of an unchanged range writes nothing.
5. **No new table, migration, package or capability.** Coverage is a consequence of the rows, not a stored bookmark; the answer names the years and the counts it wrote.

**Rationale.** `WI-0136`'s blocker was procurement, and procurement was the wrong answer while a declared capability sat unused. Chunking keeps the free tier safe without a scheduler and keeps the operator's request visible: five years is five calls, five numbers and five refusals at worst.

**Consequences.** `IBarBackfillService`/`BarBackfillResult` join `PIQ.Application`; `OpportunityEndpoints` gains the route; the client gains `BackfillHistoryAsync` and a **Backfill history** control on the detail page gated on `Opportunity.Update`. Unit facts pin the chunking and the empty-provider refusal; integration pins 401/403/404/400; the host probe proves five years of bars land in the store. `WI-0136` becomes `DONE` when that evidence exists, and `WI-0212` (cadence by subscription) is the natural follow-on because a backfill is exactly the act a tier budget must bound.

### DEC-154 — The refresh budget follows the subscription tier, and the free tier is the default

*Date*: 2026-12-06 (`WAVE-3.29`) · *Status*: Accepted (Level-1 direction, human lead — "work on wi-0212", after the request to make the refresh cadence depend on the subscription with the free tier as the base)

**Context.** A refresh or backfill spends provider calls, and a free tier is a ceiling that arrives as an HTTP 429 when it is discovered rather than designed against. The platform already knows a subscription level, a per-provider quota and a request gate; what it did not have was the policy between them: how many calls a tier allows a day and a month, and how often a host under that tier should refresh.

**Decision.**

1. **One policy, in configuration**: `Refresh:Subscription` names the tier; `Refresh:Tiers:<tier>` may override `CallsPerDay`, `CallsPerMonth` and `CadenceHours`. An **absent or unrecognised** tier falls back to the **free** defaults (`Developer`: 10 a day, 100 a month, daily cadence) rather than failing the host — a deployment that says nothing about its subscription behaves like the cheapest one.
2. **The tier sets a ceiling and the cadence**: `Community` 25/250/12 h, `Standard` 100/1 000/6 h, `Professional` 500/5 000/1 h, `Enterprise` unlimited/15 min. Zero means unlimited, and it is reported rather than implied.
3. **The ceiling is enforced where the act starts**: the refresh asks for one call, the backfill for one per calendar year, *before* any provider is contacted. A refusal names the tier, the ceiling, the calls recorded in the window and the instant it renews.
4. **Usage is counted from what the platform already records**: `ConnectorIngestionRuns` inside the day and month windows — no new table, no counter that can drift from the facts.
5. **It is reported, not hidden**: `GET /api/refresh/policy` and the Settings **Data sources** dialog name the tier in force, whether it is defaulted, the budget consumed and the cadence. Raising the tier is a configuration change and a restart, and the next act shows the larger ceiling.

**Rationale.** The lead asked for a cadence that follows the subscription and for the free tier to be the initial default. Both are satisfied by one readable policy object that the act consults, with the limits written down where an operator can find them — instead of an error message from a vendor.

**Consequences.** `IRefreshPolicy`/`RefreshPolicy`/`RefreshBudget`/`RefreshDecision` join `PIQ.Domain.Interfaces`; `RefreshPolicyService` implements them over configuration and the recorded runs; the refresh and the backfill consult it and report the refusal as their own refusal (so the answer vocabulary does not grow); `Refresh:Subscription` reaches the hosted group through `REFRESH_SUBSCRIPTION` in `compose.hosted.yaml` (empty means free). No table, migration, package or capability. Scheduling a refresh at the tier's cadence remains the scheduler's job (`WI-0160`) and is the natural follow-on.

### DEC-155 — One scheduler across replicas: the concurrent-execution guard, not a leader election

*Date*: 2026-12-06 (`WAVE-3.30`) · *Status*: **Claim falsified** by the two-replica probe in `WAVE-3.34` — two concurrent triggers of one job ran at the same time (`10004` Processing 11:41:51.307–11:41:53.057, `10005` Processing 11:41:51.520–11:41:54.410). The decision's reasoning about registration is sound; its claim about serialisation is not, and a working guard is `WI-0217`. Superseded in that respect by `DEC-159`.

**Context.** Hangfire runs inside the API host and writes to the system of record. Recurring jobs are stored by **id**, so N
replicas registering them write the same six records — registration is idempotent. Execution is what duplicates: with N job
servers, the same due job can be picked up by more than one, and the run's provider calls and canonical writes happen twice. The
hosted group sidestepped this by disabling the scheduler, which is honest for one replica and false for a scaled one.

**Decision.**

1. **Guard the entry point, not the job.** A thin `PiqScheduledJobs` class in `PIQ.WebAPI.Scheduling` carries one method per
   recurring job, each annotated `[DisableConcurrentExecution(600)]`, and delegates to the application's job. Hangfire takes a
   **distributed lock in the SQL Server storage** for the job id, so one replica runs it at a time and the other waits; the lock
   expires only after the timeout, never while a run holds it. The application's jobs stay unaware of the host that runs them —
   no Hangfire reference is added to `PIQ.Application`.
2. **No leader election, no dedicated worker role, no new package.** Hangfire's own storage is the coordination point the
   platform already has; a leader-election mechanism would duplicate that with more moving parts.
3. **Registration stays `AddOrUpdate` of six fixed ids**, so a replica joining or leaving neither duplicates a job nor removes
   one; the ids are pinned by a fact so a rename cannot silently orphan a schedule.
4. **The scheduler stays opt-in** (`PIQ:Scheduling:Enabled`, now `${SCHEDULING_ENABLED:-false}` in compose): one host runs it by
   default, and a scaled deployment may enable it on every replica because the guard makes that safe.

**Rationale.** `WI-0160` asked for one scheduler in a multi-replica deployment. The cheapest honest answer is the one the
scheduler already supports: an idempotent registration plus a per-job distributed lock. It removes the single-replica
limitation without adding an election service, and it keeps the "off by default" posture the hosted group relies on.

**Consequences.** `PiqScheduledJobs` is the only type Hangfire invokes; `SchedulingServiceCollectionExtensions` targets it;
`SchedulingGuardTests` proves every entry point carries the guard and that the six ids are distinct. The cadence a tier
prescribes (`DEC-154`) is still reported and not yet scheduled — a policy-driven refresh job is the follow-on (`WI-0213`).
No table, migration, package or capability changes.

### DEC-156 — The scheduled refresh runs on the tier's cadence and spends the tier's budget

*Date*: 2026-12-06 (`WAVE-3.31`) · *Status*: Accepted (Level-1 direction, human lead — "WORK on wi-0213")

**Context.** `DEC-154` gave the refresh a budget and a cadence; nothing acted on the cadence, because the hosted group runs no scheduler and the refresh was only ever pressed by hand. The scheduler itself became safe to enable on every replica in `DEC-155` (`WAVE-3.30`). What was missing is the job that closes the loop: a refresh that runs when the tier says so and stops when the tier's budget is spent.

**Decision.**

1. **One recurring job, `piq-tier-refresh`**, refreshes every **tracked** ticker once, in symbol order, through `IOpportunityRefreshService` — the same path the button and the route use, so provenance and idempotency are unchanged.
2. **Its cron is derived from the policy's cadence**, not configured separately (`0 6 * * *` for a day or more, `0 */N * * *` for N hours, `*/M * * * *` for M minutes, never below five), so the tier and the schedule cannot disagree. It is guarded like every other job (`DEC-155`).
3. **The budget still governs the run**: the job asks the policy before each ticker and stops at the first refusal, recording the reason; a provider failure on one ticker does not stop the others.
4. **It is off unless the scheduler is on** (`PIQ:Scheduling:Enabled`, default false): the hosted group keeps the button, a deployment that runs the scheduler gets an unattended refresh at the cadence it is paying for.
5. **No new table, migration, package or capability**; the job adds one id to the scheduler and one entry point to the guarded class.

**Rationale.** The lead's request two waves ago was that the cadence follow the subscription. `DEC-154` made the cadence a fact and `DEC-155` made the scheduler safe; this decision makes the platform act on it, so "the free tier refreshes daily" is a behaviour rather than a sentence in a document.

**Consequences.** `TierRefreshJob`/`TierRefreshBatchResult`, `ITrackedTickerReader`/`TrackedTickerReader` and `RefreshCadence` join `PIQ.Application.Scheduling`; `PiqRecurringJobIds.TierRefresh` and the guarded `RunTierRefreshAsync` entry point join the scheduler; the job types are registered in `AddPiqScheduling` (they were resolved by Hangfire but never registered, which the first enabled probe would have exposed). Unit facts pin the cron mapping, the fan-out and the budget stop; the host probe proves the cron changes with the tier.

### DEC-157 — Company news is per symbol, read on the refresh and recorded against the opportunity

*Date*: 2026-12-06 (`WAVE-3.32`) · *Status*: Accepted (Level-1 direction, human lead — "yes, work on #1" after the news-per-ticker recommendation)

**Context.** The platform stored general market news but nothing tied to a ticker: the refresh filled bars, statements, segments and the
snapshot and never asked for news, so every news-analyst surface said "no recorded news for this opportunity". The provider contract
already carried `NewsRequest.Symbols`, and `FinnhubNewsConnector` already asked `/company-news?symbol=…` when a symbol was supplied —
the gap was that **nothing supplied one**.

**Decision.**

1. **The refresh asks for the ticker's company news** — after the record's other sources, with `NewsRequest([symbol], now − 7 days, 20)` —
   and ingests it with the same `JobId = "refresh:{principal}"` and the same canonical path, so each row is recorded **against the
   opportunity** and attributed to whoever asked.
2. **It is best effort and counted separately**: a provider that refuses news is one more line in `Refused`; the answer carries
   `NewsRows` beside the other per-source counts, and the page note names it.
3. **No new contract, connector, dataset, table or capability**: the request's symbol list, the connector's company-news branch, the
   market-news reader and the existing `NewsItem` canonical model already existed. A provider that does not serve company news (the
   RSS feed) is simply not resolved.
4. **The window is a week and the cap is twenty**, so one refresh cannot flood the store with a decade of articles; the scheduler
   (`DEC-156`) is what keeps it current.
5. **News remains event-driven, not a valuation input**: rows carry `Sentiment = "Unclassified"` until an analyst or a scored job says
   otherwise, which preserves "analytics determine facts; AI explains meaning".

**Rationale.** The last major "no data" surface was news, and the key that unblocks it was already configured. Asking the provider per
symbol is the smallest honest change: it uses the contract as designed, records the rows where the workbench can read them, and reports
its own failures instead of claiming a feed it never received.

**Consequences.** `OpportunityRefreshResult`/`OpportunityRefresh` gain `NewsRows`; `OpportunityRefreshService` resolves `INewsProvider`
and asks once per refresh; the detail-page note names the news rows; unit facts pin the binding and the note, and the host probe recorded
**20** company-news rows for MSFT with real headlines. Extending `NewsIngestionJob` to fan out per tracked ticker is the follow-on
(`WI-0215`) and needs no new decision.

### DEC-159 — The scale claim is tested, not asserted: a second replica runs the probe, and the guard is not yet proven

*Date*: 2026-12-06 (`WAVE-3.34`) · *Status*: **Corrected** by `WAVE-3.36`: the "overlap" that falsified `DEC-155` was a state-timestamp artefact (Hangfire marks a job Processing when a worker picks it up, before the filter runs), and every probe ran the two jobs **sequentially**. The application lock (`DEC-160`) now enforces the guard where contention actually occurs.

**Context.** `DEC-155` claimed that with guarded entry points "one replica runs a job at a time, and the other waits". That was reasoned from Hangfire's distributed lock, and pinned only by a unit fact that the attribute exists. The lead asked to prove it with a second replica. The probe did the opposite: it **falsified** the claim.

**What was observed.** Two replicas (`api` on 5100, `api-b` on 5101), the scheduler enabled on both, **2** Hangfire servers and **7** recurring jobs (registration was idempotent, as claimed). Triggering `piq-eod-indexing-daily` on both at once produced:

| Job | State | Started | Ended |
| :--- | :--- | :--- | :--- |
| `10004` | Processing → Succeeded | 11:41:51.307 | 11:41:53.057 |
| `10005` | Processing → Succeeded | 11:41:51.520 | 11:41:54.410 |

The executions **overlapped for ~1.5 s**. `[DisableConcurrentExecution]` did not serialise them.

**Decision.**

1. **Record the falsification** and amend `DEC-155`: the guarded entry points and the idempotent registration stand, but the serialisation claim does not.
2. **Keep the harness**: the second replica (`api-b`, `extends: api`, `ports: !override`) and the operator trigger (`POST /api/scheduler/trigger/{jobId}`, `Administration.Manage`, known ids only) are the instruments that made the observation possible, and are useful on their own.
3. **Do not ship a claim the probe refuted.** The working guard is `WI-0217`: its first step is to establish why the attribute did not hold — whether the filter is applied to the invoked method, whether the lock resource differs per job, or whether the SQL storage's distributed lock is reached at all (the `HangFire.Lock` table was never observed holding a row) — then replace it with a mechanism the probe can prove.
4. **The probe itself is the deliverable**: a documented, repeatable observation (`docker compose up -d api api-b`, `SCHEDULING_ENABLED=true`, two triggers, `HangFire.State` timeline) that any later guard must pass.

**Rationale.** A governance-heavy platform is better served by an observed failure than by an unobserved claim. The probe cost one wave and bought the truth plus the instruments to verify the fix.

**Consequences.** `SchedulerEndpoints` and `api-b` remain; `DEC-155` is marked falsified in that respect; `WI-0216` (the harness and the observation) is `DONE`; `WI-0217` (a guard that serialises) is `PROPOSED` with the timeline as its acceptance evidence. No table, migration, package or capability change.

### DEC-160 — The scheduled jobs take a database application lock; the probe still shows an overlap, so the guard is not closed

*Date*: 2026-12-06 (`WAVE-3.35`) · *Status*: **Closed** by `WAVE-3.36`: the lock is transaction-scoped, proven by contention (`SchedulerJobLockTests`), and the guard is observed entering it on both replicas and honouring its answer. The skip path is pinned by unit and integration facts; genuine contention was not reproducible because the scheduler queues the two runs sequentially.

**Context.** `WAVE-3.34` falsified `DEC-155`: two replicas executing `piq-eod-indexing-daily` overlapped by ~1.5 s although the entry point carried `[DisableConcurrentExecution]`. `WI-0217` is to make the guard real.

**Decision.**

1. **Ask the database the platform already owns**: before a job runs, each replica attempts a **SQL Server application lock** (`sp_getapplock`, exclusive, session-scoped, `@LockTimeout = 0`) named `piq-scheduler:{jobId}`, and holds it on an open connection for the run's duration (`ISchedulerJobLock`/`SqlServerSchedulerJobLock`). No table, no migration, no package.
2. **A replica that loses does no work and says so**: `SchedulerJobGuard` returns the job's empty result with the reason *"Another replica is running '…'; this replica skipped its run."* — an observable difference from the overlap.
3. **Every entry point is guarded**, including the tier refresh; the Hangfire attribute stays as a secondary mechanism, but the application lock is the mechanism the platform relies on.
4. **The lock is proven at the unit and integration level**: a second acquisition of the same name is refused while the first is held, and granted again after release (`SchedulerJobLockTests`, against the real system of record).

**Open finding.** The two-replica probe **still** showed two overlapping executions (`10006` Processing 11:55:20.380–11:55:24.287; `10007` 11:55:20.670–11:55:28.317), and **neither replica logged the skip line**. The lock itself is proven correct in isolation, so the next diagnostic is whether the guard is entered at all inside the deployed entry point — a start-of-run log line on the guarded path, and the executing `ServerId` from the succeeded state. Until that is answered, `WI-0217` stays `IN PROGRESS` and **a deployment must not run two replicas with the scheduler enabled**.

**Rationale.** The lock is the right mechanism and it is tested; the end-to-end path is not yet observed to use it. Recording both facts separately is what keeps the next session from mistaking "the lock works" for "the guard works".

### DEC-153 — Purge is an administrator's erasure act, confirmed by the ticker and cascaded across the three stores

*Date*: 2026-12-06 (`WAVE-3.37`) · *Status*: Accepted (Level-1 direction, human lead — "work on wi-0196, dec-153", after the seed was offered and `AGENTS.md` §4 named data deletion as requiring explicit sign-off)

**Context.** `DEC-146` made archive the reversible "remove": the ticker leaves the list, ingestion stops, the history stays. `WI-0196`
is the other half of the lead's original request — an administrator's erasure — deferred since 2026-11-29 because it destroys the record
the platform exists to keep. The seed (`docs/handoff/Wave-3-36-Kickoff.md`) fixed the constraints; this decision accepts them.

**Decision.**

1. **Purge is its own act and never offered as archive.** `DELETE /api/opportunities/{id}` under **`Administration.Manage`**, beside the
   archive/restore pair (`Opportunity.Update`). The client shows the panel only to a principal holding the capability; a portfolio
   manager is offered archive, never purge.
2. **The confirmation is the ticker typed by hand.** A mismatch is **400** and destroys nothing — a wrong click cannot erase a record.
   The panel states in words what is destroyed.
3. **All three stores are cleaned, in an order that fails readable**: PostgreSQL documents (`DeleteByOpportunityAsync`), the content
   catalog (`PurgeAsync`), then the relational aggregate — whose twenty cascade configurations remove the children.
   `ConnectorIngestionRun` keeps its deliberate `SetNull`.
4. **One audit statement** names the actor, the ticker, the identifier and the counts, at warning level; there is no new audit table
   (`DEC-094`'s projection is the search store, and the run rows that survive keep the provenance of what was collected).
5. **No new table, package or security-configuration change**, and **no undo**: the answer reports `Purged`, `NotFound` or
   `ConfirmationMismatch`, so a caller never mistakes a refusal for an erasure.

**Known gap, recorded not hidden.** Memory records have no delete-by-opportunity (`WI-0072`); the platform's memory projection may retain
summaries of a purged ticker until that item lands. This is stated in the route's limits rather than papered over.

**Consequences.** `IOpportunityPurgeService`/`OpportunityPurgeService` join Domain/Infrastructure; the route and the client panel exist;
unit and integration facts pin the confirmation, the capability and the refusals; the host probe removed a ticker created for the test
(AAPL: 63 bars, 2 catalog artifacts) and left no row behind. The purge is available to administrators from today.

### DEC-162 — The purge takes the memory projection with it, so an erasure is complete

*Date*: 2026-12-06 (`WAVE-3.38`) · *Status*: Accepted (Level-1 direction, human lead — "work on wi-0072")

**Context.** `DEC-153` purged a ticker across the relational aggregate, the search documents and the catalog — but the digital-memory
records (post-mortems, lessons, outcome narratives) had **no delete-by-opportunity**, so summaries of a purged ticker could survive in
PostgreSQL. That gap was recorded rather than hidden; `WI-0072` is the item that closes it.

**Decision.**

1. **The memory repository gains `DeleteByOpportunityAsync`**: it removes every `MemoryRecord` attached to the opportunity and returns
   the count. It is scoped to one opportunity — never a truncation — and it is the only new write: no schema change, no new package.
2. **The purge calls it in the same projection phase** as the search documents and the catalog, before the relational aggregate is
   deleted, so a failure still leaves the record readable.
3. **The answer and the audit statement name the memory records**: `MemoryRecordsDeleted` joins the purge result, and the one warning
   statement reports how many memories the actor destroyed.
4. **Records that never named an opportunity are untouched**: `MemoryRecord.OpportunityId` is nullable, and a record with no attachment
   is not this opportunity's to delete.

**Rationale.** "Erase the ticker" that leaves the platform's own narrative about the ticker in place is not an erasure; it is a
deletion of the parts a reader would look at. The memory is the part that remembers, so it must go with the rest.

**Consequences.** `IMemoryRepository.DeleteByOpportunityAsync` and its PostgreSQL implementation; `OpportunityPurgeService` calls it;
`OpportunityPurgeResult`/`OpportunityPurge` gain `MemoryRecordsDeleted`; `MemoryPurgeTests` proves the scoped delete (2 removed, none
left, another opportunity's record intact); the host probe onboarded AMZN, recorded a lesson against it, purged it, and read **404** for
that memory afterwards. The purge's known limit from `DEC-153` is closed.

### DEC-163 — Every panel and zone collapses, through one behaviour, remembered per reader

*Date*: 2026-12-06 (`WAVE-3.39`) · *Status*: Accepted (Level-1 direction, human lead — "for collapsible panels - it should be everywere") · **Amended by `WAVE-3.42`**: the control is a delegated icon pinned to the section's top-right corner (the title's line), not a header child with its own listener, and the shared table styling is part of the same surface

**Context.** The platform's pages are dense: the dashboard renders four zone sections (with many sub-blocks), the three workbenches
sixteen `piq-zone` sections, the detail page two panels, the list one, and the components four more. The lead asked that **every** panel
be able to collapse, not a chosen subset.

**Decision.**

1. **One behaviour, not thirty hand-written toggles**: `wwwroot/js/piq-collapse.js` enhances the sections the pages already mark —
   `section.piq-zone` and `section.piq-panel` — by adding a toggle to each section's header. A page does not change to become collapsible,
   and a page added later is collapsible by using the same class.
2. **Open by default.** Nothing is hidden until the reader asks; the toggle is a small chevron in the header, keyboard-reachable, with
   `aria-expanded` and a name that says *Expand* or *Collapse* and the section's title.
3. **The state is remembered in the browser, per identity and page**, keyed by path and section title (`piq.collapse:{path}|{title}`) in
   `localStorage`. A viewing preference is not a recorded fact and does not belong in the system of record.
4. **Collapsed never hides the title**: `section.piq-zone[data-piq-collapsed="true"] > :not(.piq-zone-header)` and the panel equivalent
   keep the heading, so a folded section still says what it is.
5. **Print opens everything**: a `@media print` rule restores every body and hides the toggles, so an export is never a page of headers.
6. **It survives re-render**: a `MutationObserver` re-applies the enhancement after a Blazor render, so a page update cannot lose the
   control. The shell hosts the module and restarts it on navigation.

**Rationale.** "Everywhere" is only maintainable if it lives in one place. Enhancing the existing markup keeps the decision out of thirty
pages and out of the components, and it is honest about what a collapse is: a view preference, not a fact.

**Consequences.** `piq-collapse.js`, `.piq-collapse-toggle`/`.piq-collapse-header` styles and the shell's host; `CollapsiblePanelsTests`
pin the selector, the persistence, the ARIA and the print rule; the render check proves the behaviour on the densest page (open by
default, collapsed by the toggle, `aria-expanded=false`). No page markup changed, no schema, package or capability changed.

### DEC-164 — The catalog viewer lists what the catalog recorded, and serves bytes, never renders them

*Date*: 2026-12-06 (`WAVE-3.40`) · *Status*: Accepted (Level-1 direction, human lead — "do 2" after the discussion list)

**Context.** `IContentCatalog` could store, read, exists-check, delete and purge artifacts, and `ContentArtifactInfo` carried everything a
browser shows — but there was **no enumeration**, and no page showed what the platform had fetched. The lead asked for the
per-opportunity catalog viewer (item 2 of the discussion).

**Decision.**

1. **Enumeration lives on the catalog contract**: `ListAsync(opportunityId)` walks the opportunity's category branches and returns the
   metadata leaves as `ContentArtifactInfo`, newest first. The metadata already existed as the leaf value, so this needed **no schema
   change, no new table and no new column** — it is a read the adapter was able to answer all along.
2. **Two routes, under `Opportunity.Read`**: `GET …/artifacts` (the list) and `GET …/artifacts/{category}/{fileName}` (the bytes).
   The unknown opportunity or category is **404**; the list answers an array even when the catalog holds nothing, so "none recorded" is
   visible rather than a failure.
3. **Serve, do not inject**: the byte route answers with the recorded media type and `Content-Disposition: attachment`. The platform never
   renders a vendor's document in its own origin; the client previews text (JSON/XML/text/CSV) as `<pre>` under a **32 KB** cap and
   everything else is downloaded through the browser. The client caps a single read at **25 MB**, so a stray document cannot exhaust the
   tab.
4. **No new capability**: reading artifacts is part of reading an opportunity. Deletion is **not** in this wave — that is `WAVE-3.41`
   (`DEC-165`) and needs explicit sign-off.
5. **The list shows provenance, not a copy**: category, file name, media type, size, SHA-256, stored instant and the catalog path — the
   artifact remains the vendor's content under the recorded terms version.

**Rationale.** "Catalog viewer" that lists only what a table happens to remember would be a second source of truth; the catalog is the
store, so it answers what it holds. Serving as an attachment with a preview cap is the only honest way to show third-party documents
without turning the client into their publisher.

**Consequences.** `IContentCatalog.ListAsync` and its Edam implementation; the two routes and `OpportunityArtifactModel`;
`OpportunityArtifact`/`OpportunityArtifactContent`, `GetOpportunityArtifactsAsync`/`GetArtifactAsync`, the **Sources & artifacts** panel
(collapsible like every panel, `DEC-163`) with preview and download, and `piq-download.js`. `ArtifactViewerTests` and
`ArtifactViewerRouteTests` pin the panel and the refusals; the host probe listed **6** artifacts for MSFT and downloaded the first at
**185 698 bytes** with `application/json`, matching the listed size.

### DEC-165 — An administrator may list the catalog across opportunities and delete one artifact, confirmed by its file name

*Date*: 2026-12-06 (`WAVE-3.41`) · *Status*: Accepted (Level-1 direction, human lead — "do 3", after the scope of item 3 was put to the lead as the admin-wide catalog **with single-artifact delete** and the deletion was stated to need sign-off)

**Context.** `DEC-164` gave a reader the artifacts of one opportunity. The platform also needs an administrator's view across
opportunities — "what have we fetched, from whom, how much" — and a way to remove **one** artifact that should not be kept (a wrong
file, an oversized payload, a superseded capture) without destroying the whole record. Deleting bytes is destructive, so it is decided
here, separately, with the confirmation rule the purge uses.

**Decision.**

1. **Two administrator routes under `Administration.Manage`**:
   - `GET /api/catalog/artifacts?opportunityId=&category=`: the artifacts across every tracked opportunity, newest first, with the same
     fields the per-opportunity viewer shows and the owning ticker.
   - `DELETE /api/opportunities/{id}/artifacts/{category}/{fileName}?confirm={fileName}`: **one** artifact. The confirmation is the file
     name typed by hand; a mismatch is **400** and deletes nothing.
2. **The catalog is the store, not a projection**: the list walks the tracked opportunities and asks `IContentCatalog.ListAsync` for each,
   so it shows what the catalog holds — bounded by the ticker count, which is what a development deployment tracks.
3. **Deletion is one artifact, never the record**: `IContentCatalog.DeleteAsync` removes the payload and its metadata leaf; the purge
   (`DEC-153`) remains the whole-record act, and the two are never presented as the same button.
4. **Audited**: one warning statement names the actor, the ticker, the category and the file, so a deletion can be traced after the fact.
5. **No new table, migration, package or capability**; the client adds an administrator-only **Catalog** page with the cross-opportunity
   list, filters, and a per-row delete that requires the file name.

**Rationale.** A reader's artifact list answers "what is behind this ticker"; an administrator's answers "what are we holding", and
sometimes the answer must be "not this one". Confirming by the file name makes a wrong click harmless, which is the same doctrine as
`DEC-153`'s typed ticker.

**Consequences.** `IContentCatalog.ListAsync` reused; `CatalogEndpoints` (list + delete); `OpportunityArtifact` gains nothing (the list
carries the ticker in the admin route's model); the client's `/catalog` page is administrator-gated. Integration facts pin 401/403/404 and
400-and-nothing-deleted; the host probe deletes a throwaway artifact and confirms the rest survive, then removes the throwaway ticker with
the purge.

### DEC-166 — Every recorded entry is presented as a reader needs it: what happened, when, why, and what is unmeasured

*Date*: 2026-12-07 (`WAVE-3.49`) · *Status*: Accepted (Level-1 direction, human lead — "any entry that is added needs to be enriched and make it practical for the reader with useful practical info. go")

**Context.** A filing reached the event timeline as *"SEC EDGAR filing 8-K (8-K) received 2026-11-05; accession …; primary document … Classified
Unclassified."* It was accurate and useless: raw identifiers as prose, the form named twice, a date repeated three times at a midnight
that never existed, a placeholder printed as a finding, and no statement of **what the filing means** or **why** it was filed.

**Decision.**

1. **A recorded entry states the event, not the bookkeeping.** Filings are titled by what the form *is* (`8-K — Current report (material
   event)`) and described by one sentence — who filed, what form, on which date — with the identifiers moved to a details line.
2. **The SEC vocabulary is data, not prose**: a form dictionary (8-K current report, 10-K annual report, 10-Q quarterly report, 4 insider
   transaction, SC 13D/G, DEF 14A, S-1, …) and the 8-K item dictionary (2.02 results of operations, 5.02 officers, 1.01 agreements, 9.01
   exhibits, …). The ingestion records the **items** the filing covers, so the platform can say *why* it was filed.
3. **"Unclassified" is not a finding.** An impact the platform never measured reads **"Impact not yet measured."**; a measured
   classification is stated as `Classified <x>.` on its own line.
4. **Date-only facts do not pretend to a time**: a filing shows "5 Nov 2026", not "2026-11-05 00:00".
5. **Nothing is invented for old rows.** A record captured before the enrichment says "items were not recorded in this capture" rather than
   guessing; identifiers are still shown, and the entry still reads as a sentence.
6. **The same treatment applies to every surface the timeline merges** — events, recalibrations and notifications — so no entry prints a
   schema placeholder.

**Rationale.** The timeline is where the platform's event intelligence is judged. A reader needs "what happened and does it matter", not the
receipt of the request that fetched it; identifiers are for traceability, so they belong behind a disclosure.

**Consequences.** `SecFilingVocabulary` (Domain) supplies form and item meanings; `SecEdgarPayloadReader` reads `items`, composes a human
title/summary and records `form`, `formLabel`, `items`, `accession`, `primaryDocument`, `company` and `filingUrl` in the search document
metadata; `PiqTimeline` composes headline, sentence, chips, impact, details and link for every entry — including rows recorded before the
change, by reading their stored text; `PiqEventTimeline` renders chips, impact, a filing link and a details disclosure; `app.css` styles
them. Unit facts pin the vocabulary, the live legacy payload (the exact MSFT 8-K) and an enriched payload; the render check asserts no page
prints "Classified Unclassified".

### DEC-167 — A filing can be re-captured on demand, and an event states the reaction it measured

*Date*: 2026-12-07 (`WAVE-3.50`) · *Status*: Accepted (Level-1 direction, human lead — "work on a, and b")

**Context.** `WAVE-3.49` made the timeline readable, but two gaps remained: (a) rows captured before the enrichment carry no items and no SEC
address, because the filing index is only read by a scheduler the hosted group does not run; (b) an entry said "impact not yet measured"
even when the page held the bars that answer it.

**Decision.**

1. **The filing index is re-capturable on demand.** `POST /api/opportunities/{id}/refresh/filings` (under `Opportunity.Update`) reads the
   last 90 days through the same provider-agnostic path and the single ingestion hand. The answer names the rows written and any refusal —
   including the refresh budget's own refusal, which is reported rather than hidden.
2. **The event carries its address.** The filing summary now includes the filing's SEC address, so the timeline can offer **Open the filing
   on SEC** from the payload it already receives; the address is also in the search document metadata.
3. **An event states what the tape did.** The reaction is arithmetic over the recorded bars the page already holds: the first session after
   the event, the change from the last close before it, and that session's volume against the previous twenty sessions. It is computed in the
   client from recorded facts, labelled **"Next session: … (date)"**, and replaced by "Impact not yet measured." only when the series cannot
   answer.
4. **A re-captured filing is one entry.** The timeline keeps the richer of two captures of the same filing (same date, same form).

**Rationale.** An event row is a claim about the world that a reader acts on; "8-K" with no subject and no answer from the market is
bookkeeping. Both the subject and the reaction are recorded facts, so both belong on the entry.

**Consequences.** `OpportunityRefreshService.RefreshFilingsAsync` + `FilingsRefreshResult`; the route and its client call;
**Re-capture filings** on the detail page for `Opportunity.Update`; `PiqEventReaction`/`PiqEventReactions` (client, pure) with the dashboard
passing the bars it already holds; `PiqTimeline` composes the reaction line, the SEC link and the one-entry-per-filing rule. Unit facts pin
the arithmetic (6) and the composition; the render check asserts the action and that no page prints a placeholder classification.

**Known limitation, recorded rather than hidden.** Repeated captures write a **new** event row per payload version (event identity is the
payload fingerprint), so the store now holds more filing rows than filings. The timeline collapses them; purging the superseded rows is a
separate, destructive act that needs its own decision. The refresh budget (Developer tier: 100 calls/month) refused the capture in this
probe; it was taken under the Professional tier for the run and the free default restored afterwards.

### DEC-168 — A record is filled by one action, and the radar reports only what an assessment recorded

*Date*: 2026-12-08 (`WAVE-3.51`) · *Status*: Accepted (Level-1 direction, human lead — "what is needed to make like a refresh to seek for data that may still be missing?")

**Context.** A tracked ticker (AMZN) held nothing: no bars, no statements, no segments, no news, no filings. The platform could fill it only
by three separate acts — *Refresh this ticker*, *Backfill history*, *Re-capture filings* — and the **Multi-factor intelligence radar** showed
zeros because it reads the scores **an assessment stored**, and no assessment had ever been recorded for that ticker. A reader had no way to
tell "missing data" from "no assessment" and no action that produced either.

**Decision.**

1. **One fill action.** `POST /api/opportunities/{id}/fill?years=N` (`Opportunity.Update`) runs the refresh, the history backfill and the
   filing capture, and reports **each step** with its own rows and refusals — one action, but no summary that hides which source failed.
2. **One assess action on the page that reads the scores.** The dashboard offers **Run assessment** (`Analytics.Execute`) whenever the page is
   open — not only when an aggregate already exists — because a freshly onboarded ticker is exactly when a reader needs it. The action posts
   the assessment and reloads the recorded metrics.
3. **The distinction stays visible**: "filled" describes evidence; "assessed" describes the recorded score. The radar reports the second, and
   the page says so when no assessment explains the stored scores.

**Rationale.** A reader asking "why is this ticker empty" should not have to know the platform's internal division of labour between three
captures and one assessment. The acts remain separate in the record, but a reader is offered them in the order that produces a usable record.

**Consequences.** `IOpportunityFillService`/`OpportunityFillService` delegating to the existing refresh, backfill and filing captures (so the
single ingestion hand and the tier budget still apply to every call); the fill route and client call; **Fill the record** on the detail page;
**Run assessment** on the dashboard with `PiqApiClient.AssessAsync`; unit facts for the fill report; render assertions for both actions.

**Budget, stated plainly.** The Developer tier allows 100 calls a month; this environment has recorded 253, so every fill is refused until the
window renews (2027-01-01) unless the host is configured with `REFRESH_SUBSCRIPTION=Professional` (500 calls). The refusal names the tier, the
ceiling and the renewal — it is not silent.

### DEC-169 — A fill plans itself inside the tier: skip what is fresh, shrink what does not fit, attempt nothing that cannot be paid

*Date*: 2026-12-08 (`WAVE-3.52`) · *Status*: Accepted (Level-1 direction, human lead — "we need to do smart fill … so we don't get refused on whatever tier we have")

**Context.** `WAVE-3.51` gave the record one fill action, but the action **spent first and learned afterwards**: on a spent budget every step was
attempted and refused, and on a nearly spent one the expensive history step could consume the last calls before the cheap, high-value steps
ran. A reader also had no way to see what a fill would cost before pressing it.

**Decision.**

1. **Plan first, spend second.** `GET /api/opportunities/{id}/fill/plan` returns what a fill would do — each step, its cost, whether it would
   run, be skipped as fresh, or be deferred — **without calling a provider**; `POST …/fill` executes exactly that plan.
2. **Freshness is read from the platform's own stores, never a provider.** The refresh is skipped when the record already holds recent bars,
   statements, segments and news; the filing capture when the newest filing was recorded within a week; history when the recorded sessions
   already cover the requested span (200 sessions a year, deliberately below the ~252 traded, so a covered window is not re-read).
3. **The budget decides order and size, not success.** Steps run in value order — the current record, then its filings, then history. History
   **shrinks** to whatever the budget can still pay; a step that cannot be paid is reported as **deferred with the binding renewal window**,
   and nothing is attempted.
4. **Name the binding window.** When the month is spent the day cannot help, so the plan names the month's renewal (the later of the two when
   both are spent) rather than promising a budget that does not exist.
5. **The report keeps the plan visible**: each step says whether it ran (with rows), was already current, or was deferred and why.

**Rationale.** A subscription cap is a budget, not an error: the platform should behave like an operator who knows the month's remaining calls,
spends them where they buy the most, and says what it will not do — instead of issuing calls it already knows will be refused.

**Consequences.** `FillPlanner` (pure; policy decision + record state + clock → plan), `IFillStateReader`/`FillStateReader` (counts and
timestamps from SQL Server and the event store; no provider call), the plan route and client read, the fill service executing only planned
steps, and a detail note that explains each step. Unit facts pin the planner (full budget, tight budget shrinks history, spent budget attempts
nothing and names the renewal, a fresh record costs nothing, an unlimited tier reports no ceiling).

### DEC-170 — Two live advisories are remediated by pinning the patched packages, not by suppressing the gate

*Date*: 2026-12-12 (`WAVE-3.53`) · *Status*: Accepted (Level-1 direction, human lead — approved twice when each advisory surfaced: "Pin … (Recommended)")

**Context.** On opening this session the solution no longer built: `NuGetAudit` reported a **new** high-severity advisory against
`Microsoft.Extensions.Validation` 10.0.15 (GHSA-rqwp-67g9-2w53), pulled transitively by the .NET 10 packs, and `TreatWarningsAsErrors` turns
`NU1903` into an error. Clearing it revealed a **second** new advisory against `Microsoft.Bcl.Cryptography` 10.0.2 (GHSA-jhxf-6qff-p2jg),
pulled by `Microsoft.IdentityModel.Tokens` 8.19.2 in the JWT chain.

**Decision.**

1. **Remediate, do not suppress.** Both advisories are answered by moving to the patched releases rather than by a `NoWarn`/audit suppression:
   the explicitly referenced .NET 10 family is moved from **10.0.15 → 10.0.16** (WebAssembly, ASP.NET Core, EF Core, extensions, MVC testing),
   which clears the transitive Validation advisory, and `Microsoft.Bcl.Cryptography` is pinned explicitly at **10.0.16** in the projects that
   restore it (WebAPI, unit and integration tests).
2. **A direct reference to `Microsoft.Extensions.Validation` is not the fix**: the web SDK prunes it as automatically available (`NU1510`), so
   the resolution is the family bump, not a pin of that package.
3. **Each pin is documented in the project file** with the advisory identifier and the approval, so the next reader knows why the version is
   explicit.
4. **The gate stays as it is**: `TreatWarningsAsErrors`, audit on. A future advisory fails the build again, which is the point.

**Rationale.** A suppression would have made the build green while leaving a known-vulnerable cryptography library in the JWT path. The
platform's own rule — a green gate must mean something — applies to its dependency graph as much as to its code.

**Consequences.** Four projects carry 10.0.16 references; three carry the `Microsoft.Bcl.Cryptography` pin; restore and Release build are
**0 warnings / 0 errors**. Recorded here because it is a security-relevant dependency change, not a routine package bump.

### DEC-171 — The tier's calls are a shared budget: a schedule spends them across tickers, in need order, before it spends one

*Date*: 2026-12-12 (`WAVE-3.54`) · *Status*: Accepted (Level-1 direction, human lead — "work on the tier-aware fill schedule")

**Context.** `WAVE-3.52` made one fill plan itself inside the tier, but a fill was still a per-ticker act: filling tickers one at a time leaves the
day's budget unspent while another ticker stays empty, and the order is whoever the reader happened to click. The subscription budget is a
shared, finite resource; nothing allocated it.

**Decision.**

1. **The schedule allocates before it fills.** `GET /api/opportunities/fill/schedule` reads every tracked ticker's state, plans each against the
   budget **as it stands after the earlier tickers spent theirs**, and names which tickers fit, which are deferred and why — without calling a
   provider. `POST …/fill/schedule` executes exactly that schedule (`Administration.Manage`, because it spends the platform's budget).
2. **Need orders the queue, not the alphabet.** No bars ranks above no filings, above no statements, above a stale series, above short
   history; equal need falls back to symbol so the same rows always produce the same order.
3. **Nothing is attempted that does not fit.** A ticker whose plan exceeds what remains is deferred with the binding renewal; a ticker whose
   record is already current is planned at **zero cost** and cannot starve the next one.
4. **The run reuses the smart fill**, so a scheduled fill is indistinguishable from one a reader asked for: same plan, same freshness rules,
   same budget.

**Rationale.** A budget that is spent click-by-click is spent by whoever clicks first. Allocation is the only way "the tier's 10 calls today" can
be described as a policy rather than an accident.

**Consequences.** `FillSchedulePlanner` (pure; candidates + budget + clock → schedule), `IOpportunityFillScheduleService`/its default over
`ITrackedTickerReader`, `IFillStateReader`, the policy and the smart fill, the two routes, and the **Tier-aware fill schedule** block on the
Opportunities page (readable before the run; the run button is administrator-only). Unit facts pin the priority order, the mid-list exhaustion,
the spent budget, and the zero-cost ticker. `ITrackedTickerReader` moved to the application registrations: the schedule needs it whether or not
the scheduler is enabled.

### DEC-172 — The schedule refuses rows that are not securities, on evidence, before it spends a call

*Date*: 2026-12-12 (`WAVE-3.55`) · *Status*: Accepted (Level-1 direction, human lead — "I agree work on WI-0238 now", agreeing to the proposed rule: recognise a non-security row by its ingestion evidence rather than by an empty record, keep the fixture excluded explicitly, and archive the feed row)

**Context.** `WAVE-3.54`'s probe spent tier calls on `SMOKE-ZZ` (the render fixture) and on `SEC PRESS RELEASES` (a news feed recorded as an
opportunity): both were refused by every provider, after consuming budget. The schedule's "need" rank put them first, because no bars is also
what a brand-new ticker looks like — so absence alone cannot decide.

**Decision.**

1. **Exclusion is evidence-based, and conservative.** A tracked row is excluded from the fill schedule when any of the following is recorded:
   * it is the platform's **fixture** (`SMOKE-` prefix, `DEC-118`) — the smoke and render gates own it;
   * its **symbol is not a ticker** — it carries whitespace or is longer than twelve characters;
   * its **identity never resolved** — no exchange recorded, no bar, and an ingestion run exists (so the provider was asked);
   * its latest run carries a **structural refusal** — *"carries no quotes element"*, *"does not list ticker"*, *"no timeseries data"* — never a
     rate limit or an outage, which say "try again", not "this is not a security".
2. **An excluded row has no plan and costs nothing.** It is reported with the evidence that excluded it, so the reader sees why without a call
   being spent to prove it.
3. **Existing rows are cleaned by the act that fits them**: the fixture stays (the gates need it); the feed row is **archived** — reversible,
   audited, with a reason — rather than deleted.

**Rationale.** The subscription budget is finite; spending it to rediscover that a row is not a security is the same defect as attempting a call
the tier cannot pay. The evidence rule also keeps the door open: a new ticker with no bars but a resolved identity is *not* excluded.

**Consequences.** `FillDataState.IneligibleReason`; `FillStateReader.ReadIneligibilityAsync` (symbol, identity, runs); the
`FillScheduleDecision.Excluded` decision with its `Excluded` list; the Opportunities page shows *excluded* with the reason. Probe: the schedule
went from 7 entries (2 spending calls to be refused) to 6 — `SMOKE-ZZ` **Excluded**, `SEC PRESS RELEASES` **archived**, the four real tickers
current or deferred — planned **0** with no provider call.

### DEC-173 — PIQ 09 enters as Stage 4; a valuation is the arithmetic of the analyst's own inputs, and the platform recommends nothing

*Date*: 2026-12-12 (`WAVE-4.1`) · *Status*: Accepted (Level-1 direction, human lead — "how can we get Multiples, DDM, and Asset-based fully supported, lets try to get those methods supported", answering the plan's `D1` and `D2` with "all three sessions — approve the migration too")

**Context.** PIQ 09 (Ticker Price Calculation Methods) arrived as a new source specification. Its methods are ordinary valuation arithmetic, but two of its outputs — *maximum buy target price* and *execution tactics* — read like the outputs `AGENTS.md` §1 and `DEC-111` forbid a prediction engine to produce. The plan proposed two readings and paused for the charter question.

**Decision.**

1. **PIQ 09 is `Stage 4`** (`EPIC-401`…`EPIC-406`, `WAVE-4.1`…`WAVE-4.8`), opened at `WAVE-4.1`; the stage's first priority is to make **multiples, DDM and asset-based fully supported**, before the spectrum, the buy arithmetic and the surface.
2. **A valuation is the arithmetic of the analyst's own inputs.** Every growth rate, discount rate, terminal growth, peer multiple, dividend growth, probability, margin of safety, preferred-equity figure and intangible deduction is **authored** and recorded with its author and version. The platform computes the arithmetic and states whose numbers they are; it never infers, defaults or recommends.
3. **The maximum buy price is a multiplication, not advice.** `composite × (1 − margin of safety)` is served with both operands visible and a statement that the platform recommends nothing, names no target, and holds no position.
4. **A plan is not an order.** Tranches and instalments are recorded intentions; there is no broker, no order, no fill and no position anywhere in the stage. A synthetic ledger with fills is explicitly out of scope — the backtest already replays rules over recorded bars (`DEC-103`, `DEC-105`).
5. **`REQ-9xx`** is the requirement block for the stage, and `D3`…`D9` of the plan's decision table are accepted as recorded there (`docs/handoff/Stage-4-Valuation-Kickoff.md` §6).

**Rationale.** The document's own premise — no optimal buy price is knowable, only a range with a margin — is the charter's premise too. The only reading that survives both is the arithmetic one: the analyst states the assumptions, the platform records and multiplies them, and the reader decides.

**Consequences.** `DEC-111` is amended for valuation only: an estimate may be served per share, with its basis and its dispersion, as long as it is the analyst's own and is labelled as such. Nothing in the stage may serve a field named target, rating or recommendation. `PIQ 09` §1 also answers the question `WI-0068` was holding open — value is a range, never a point — and whether that closes `WI-0068` remains the lead's call.

### DEC-174 — The statement row gains seven nullable facts, and the SEC reader learns the forms and taxonomy it was missing

*Date*: 2026-12-12 (`WAVE-4.1`, governing `WAVE-4.2`) · *Status*: Accepted (Level-1 sign-off, human lead — the same reply approved the migration)

**Context.** Three of PIQ 09's four fundamental methods cannot be computed at all from the canonical record: `FinancialPeriod` carries no total assets, total liabilities, total debt, cash, depreciation and amortisation, share count or statement-level dividends per share, and `SecEdgarPayloadReader` maps ten `us-gaap` concepts from `10-K`/`10-Q`/`8-K` only. Measured on 2026-12-12 through the running API: `TSM` holds 1 241 bars and **zero** statement periods, because a foreign private issuer files a **`20-F`** tagged in **`ifrs-full`**.

**Decision.** `FinancialPeriod` gains seven **nullable** columns — `TotalAssets`, `TotalLiabilities`, `TotalDebt`, `CashAndEquivalents`, `DepreciationAndAmortization`, `SharesOutstanding`, `DividendsPerShare` — each declaring `HasPrecision(18, 4)` explicitly; the reader's concept map grows from ten slugs to twenty-one with the debt, shares and dividend fallbacks; `FiledForms` gains `20-F`, `40-F` and `6-K` and the concept lookup falls back to the `ifrs-full` block. No backfill: a period recorded earlier reads `null` and the valuation read names it until a fill re-reads the statements.

**Rationale.** Nullable is the whole point: a defaulted zero would claim a filed zero the record cannot prove (`DEC-042`), and the asset floor would silently become "assets are zero". The form and taxonomy widening is not a nicety — without it the platform cannot value a quarter of its own tracked tickers and has no way to say why.

**Consequences.** A tenth migration and a canonical model change (`AGENTS.md` §5, `Significant`): the mapping is proved per concept, both counting conventions are recorded after the migration, and `ApplyDefaultDecimalPrecision`'s blind spot for `decimal?` is recorded rather than widened inside a valuation migration. `WAVE-4.2` executes this decision.

### DEC-175 — Pattern-based analytics enter as a recorded geometry: the Cup and the Handle says when, never whether

*Date*: 2026-12-12 (`WAVE-4.9` planning, after the specification update) · *Status*: Accepted (Level-1 direction, human lead — "We need to do an update to add the 'cup and handle' method. update the documentation and work-plan based on the updates as shown in the PIQ 09 document update"). **Supersedes `D3`** of `DEC-173`'s decision table.

**Context.** PIQ 09 was updated on 2026-12-12. The update adds **§3.5 Pattern-Based Analytics: The Cup and the Handle**, splits the matrix's single "technical analysis" row into **Pattern-Based Analytics (Cup & Handle)** and **Technical Indicators**, rewrites **§5 Step 5** from *select and execute tactical order entry* to *apply pattern-based analytics for entry confirmation*, adds a fifth row to the §4 exemplar table (a timing pivot among the valuation methods), and adds an *automated pattern scanning* critique to §6. The plan had declined technical analysis (`D3`), which the updated document no longer permits us to leave undefined.

**Decision.**

1. **Pattern-based analytics are in scope, as a recorded geometric description.** The detector serves a **state** — `CupForming`, `HandleForming`, `PivotCleared`, `NotAPattern` — with the measurement that produced it, the geometry it measured (rims, cup bottom, depth, handle low, pivot) and its projections. It never serves a signal, a rating, a direction or a "buy", and no field is named one.
2. **Every tolerance is named and attributable.** The document's four figures are used exactly where it gives them — handle retracement **⅓–½** of the cup depth, breakout volume **≥ +40%** above the 50-session average, stop **5–8%** below the pivot, target = **pivot + cup depth**. Every tolerance it leaves open is the **platform's own**, held in one versioned rule set whose identity and content fingerprint travel in every response, and overridable by the analyst with the values actually used recorded in the answer. There are no hidden constants.
3. **The pattern never enters the valuation composite and never moves a valuation.** This is the document's own boundary rule — the pattern says *when*, the fundamentals say *whether* — and it is enforced structurally: the composite calculator cannot take a pattern as an input. The updated §4 table puts a timing pivot in the valuation rows; the platform will not copy that, and the reason is recorded in the architecture record §9.
4. **Technical indicators remain out.** Moving averages, volume profiles and trendlines stay context; the recorded moving-average line already exists (`WI-0102`), and no indicator suite is procured.
5. **`EPIC-407` opens `WAVE-4.9`** (the rule set, the detector and the projections, `WI-0257` … `WI-0259`) and **`WAVE-4.10`** (the overlay on the price chart, `WI-0260`). `WAVE-4.9` is scheduled **ahead** of the still-`PROPOSED` `WAVE-4.3`; wave numbers are labels and the backlog's session plan is the delivery order.

**Rationale.** A shape drawn from recorded highs, lows and volumes is a measurement, and a measurement with its tolerances stated is the opposite of the black-box scan §6 warns about. What the platform must not do is let a geometry become advice, or let a chart raise a price that no authored assumption supports.

**Consequences.** A new route (`GET …/technical/cup-and-handle`, `Opportunity.Read`, no provider call) and a chart overlay; no schema and no migration for the detector itself, because the geometry is recomputed on read from the bars the record holds (`DEC-078`'s posture). Stage 4 grows to ten waves; the plan's `D3` is superseded and `D10` is added for the rule set's posture.

### DEC-176 — A redelivery re-applies the canonical row and records the fact once

*Date*: 2026-12-13 (`WI-0276`) · *Status*: Accepted (executed by `WI-0276`)

**Context.** The ingestion path is idempotent by fact fingerprint: a draft whose fingerprint is already recorded was `continue`d over, so neither the canonical row nor a second provenance record was written. That is right for a redelivery of unchanged facts and **wrong for a model that gained a column**: the row written before the column existed keeps `null` for ever, and re-reading the same payload cannot fill it. Measured on the hosted store: 315 statement periods, 10 with total assets, all ten written after `WAVE-4.2`.

**Decision.** A recorded fingerprint no longer short-circuits the canonical write. The aggregate is re-applied every time; the **provenance record is still written once**, so a redelivery does not invent a second fact. The run reports a row as updated only when the re-application actually changed it (EF's change tracker answers that), so an unchanged redelivery still reports `0` and the idempotency the platform claims is preserved.

**Rationale.** "Harmless redelivery" and "the row can never learn a fact" are not the same promise. The first is about duplicates; the second is a silent, permanent gap. Re-applying identical values is a no-op the database already knows how to do.

**Consequences.** A statement re-read now fills columns added since the row was written — proved live: `AMZN` went from no balance-sheet facts to total assets **1 243 390 M**, debt **179 952 M**, cash **55 783 M**, D&A **79 353 M** and shares **10 811 M**, which is what made enterprise value (**2 852 757 M**) and EBITDA (**183 719 M**) computable at all. The cost is a re-write of the row on every redelivery rather than a skip; ingestion is a scheduled, low-frequency path, and the provenance ledger is unchanged.

### DEC-177 — A ticker group is a named set of tracked tickers with a lifecycle, not a portfolio

*Date*: 2026-12-13 (`WAVE-4.15`) · *Status*: Accepted (Level-1 direction, human lead — "I asked for a way to build ticker groups"; the `go` that opened `WAVE-4.15`)

**Context.** Nothing in the platform let a reader work with a subset of the tracked tickers: a cohort existed only as a
transient list of ids in a query string (`RiskCohort`, 2–10 ids), and the list, the fill schedule and the board all
operated on the whole store. The lead asked for groups — a ticker in one or more groups, a group active or inactive, a
group retired when no longer needed — and for the editor to be an icon and a modal rather than a panel.

**Decision.** A `TickerGroup` is a named set of tracked tickers: a name unique case-insensitively (1–64 characters), a
description, a lifecycle (`Active`, `Inactive`, `Retired`), the author and instant of its creation, and the principal and
reason of its last state change. Membership is a join row unique per group and opportunity, so one ticker sits in many
groups and a group holds many, but never the same ticker twice. Retiring requires a reason and makes the group read-only;
**restoring returns it to the state it held before it was retired** (`PreviousState`), and the reason is cleared. Writes
need `Opportunity.Update` (`D13`); reads need `Opportunity.Read`. A member must be a security a reader could see
(`WAVE-4.13`), so a group cannot collect rows no one may open.

**A group is not a portfolio.** It has no positions, no weights and no capital; `DEC-106` stands. It names tickers so a
reader can scope their work, and nothing here prices or executes anything.

**Consequences.** Two tables and a migration (`20261213192256_WAVE415_TickerGroups`, applied on the host instance and on the
hosted store), seven routes under `/api/ticker-groups`, and `ITickerGroupService` behind them. The editor and the reads that
take a group are `WAVE-4.16` (`WI-0272`, `WI-0273`); until they land, a group is reachable by API only.

### DEC-178 — A panel is a key with a recorded state, and only a promoted panel is shown to everyone

*Date*: 2026-12-13 (`WAVE-4.17`) · *Status*: Accepted (Level-1 direction, human lead — "all shown main panels be uniquely
and (only for the admin and dev) be shown all the time ... until is promoted by admin or dev as visible"). **Recorded from
the wave's own closure by the next session**: the decision was taken and executed in `WAVE-4.17`, whose backlog section,
validation section and history row carry it, but the log entry itself was missed — the number was already in use by the
record, so it is written here rather than renumbered.

**Context.** Panels appeared on the pages as markup: there was no way to say "this panel is under construction", so a
half-built panel was either commented out of a page or shown to every reader. The lead asked for a state per panel and a
gate that only an administrator or developer can lift.

**Decision.**

1. **A panel is a key with a recorded state.** `PanelRegistration` is keyed by the stable panel key
   (`dashboard.moif-radar`, `opportunities.fill-schedule`, `valuation.board`, …) and holds `State`, `PreviousState`, the
   principal and instant of the last change, and the reason for it. The states are `Draft`, `Visible` and `Retired`.
2. **The gate fails closed.** `PiqPanelCatalog.IsRenderable(key, state, isAdmin)` answers `true` only for a `Visible`
   panel, or for a `Draft` panel read by an administrator or developer; an unknown key and a `Retired` panel resolve to
   nothing for every reader. A panel absent from the catalog is never rendered by accident.
3. **Promotion is an audited act, not a deployment.** `GET /api/panels` answers any reader; `POST /api/panels/{key}/state`
   requires `Administration.Manage` and refuses without a reason (**400**). Nothing is promoted by configuration.
4. **The pages compose through the gate** (`WI-0284`), so a retired panel leaves the DOM and the gate is proved by
   falsification rather than by inspection.

**Rationale.** A panel that is visible to everyone before it is finished is a claim the platform cannot support, and a
panel that can only be hidden by editing markup is a decision made by a build. A recorded state with an author keeps the
promotion in the audit trail where every other governance act lives.

**Consequences.** One table and a migration (`20261213195106_WAVE417_PanelRegistry`) — the **twelfth** applied; the wave's
record says "migration 13", one ahead, corrected in `WAVE-4.3`'s validation section — plus `IPanelRegistryService`, two
routes, `PiqPanelCatalog` and ten unit facts. An administrator cannot prove the gate (a draft looks the same as a promoted
panel to them), so the gate is proved with a non-administrator identity.

### DEC-179 — The analyst's assumptions are one versioned set of three tables, and a blank parameter is a refusal

*Date*: 2026-12-13 (`WAVE-4.3`) · *Status*: Accepted (Level-1 direction already recorded — `DEC-173` point 2 makes every
growth rate, discount rate, terminal growth, multiple, probability, margin, preferred-equity figure and intangible
deduction **authored**; this decision settles the shape they are recorded in and is executed by `WI-0243`…`WI-0261`)

**Context.** The design record's §4 table is blunt: growth, discount rate, terminal growth, peer multiple, probabilities,
margin of safety and the two document-level terms (preferred equity, intangibles) are **absent by design**, and §5.2 says
they are *authored evidence* rather than settings — a re-run must reproduce a value from the set it used, and a revision
must not rewrite history. `WAVE-4.1` and `WAVE-4.2` delivered everything else the methods need: the trailing-twelve-month
aggregates, the seven balance-sheet facts, market capitalisation, enterprise value and EBITDA. The sample workbook
(`docs/reference/PIQ-09-Ten-Company-Valuation-Sample.xlsx`) also shows *why* the weights cannot be a platform constant: it
weights peer/DCF/DDM **0.4/0.4/0.2** for most companies and **0.7/0/0.3** for PSA, because a P/FFO REIT is not valued like
a software company.

**Decision.**

1. **Three tables, one aggregate.**
   * `ValuationAssumptionSets` — `AssumptionSetId` (PK), `OpportunityId` (FK to `Opportunities`, cascade), `Version`,
     `Author`, `AuthoredAt`, `Reason`, `HorizonYears`, `TerminalGrowthRate`, `MarginOfSafety`, `PreferredEquity`,
     `Intangibles`, `PeerMultipleWeight`, `DiscountedCashFlowWeight`, `DividendDiscountWeight`, `Fingerprint`,
     `SupersededAt`, `SupersededBy`. Rates and weights are `decimal(18,6)`; the two monetary terms are `decimal(18,4)`.
   * `ValuationScenarios` — one row per `Bear`, `Base`, `Bull`: `Kind` (stored as its **name**, not its ordinal, `WI-0022`'s
     rule), `Probability`, `GrowthRate`, `DiscountRate`, `PeerMultiple`, `DividendGrowthRate`
     (`decimal(18,6)`), unique per set and kind.
   * `ValuationPeerReferences` — `Symbol` (32), `Metric` (`P/E` or `P/FFO`), `Multiple` (`decimal(18,6)`), `Source` (256),
     `AsOf` (`date`), `Caveat` (512). The authored peer set of `WI-0261`, versioned with the set it belongs to.
2. **The version is an ordinal per opportunity, and "active" is derived.** A create writes **version 1**; authoring again
   writes **version N+1**, stamps the previous row's `SupersededAt`/`SupersededBy` and inserts the new one. A set is never
   edited and never deleted: the old version stays readable — `GET …/valuation/assumptions?version=N` serves it with the
   numbers it was authored with, which is what makes a recorded assessment reproducible. **One active set per opportunity
   is enforced by the database**, not only by the service: a filtered unique index on `OpportunityId` where
   `SupersededAt IS NULL`, plus a unique `(OpportunityId, Version)` index so an ordinal is never reused. There is no
   `IsActive` boolean, because a second source of truth for "which set is current" is exactly the sort of thing that
   drifts.
3. **Every parameter is required, and a blank is a refusal.** The HTTP contract carries nullable values so that "not
   stated" is distinguishable from a stated zero; the validator refuses each absent one **naming the parameter**
   (`scenarios[Base].discountRate`, `methodWeights.peerMultiple`, …). A **zero** remains available *as an authored,
   visible zero* for preferred equity and intangibles — the document's own §3.5 wording — and a zero method weight means
   "this method does not count", which is not the same statement as "the analyst did not say".
   The alternative (require only what a non-zero-weighted method consumes) was weighed and declined: it makes a stored
   set's meaning depend on a sibling weight, gives two ways to say "not stated", and would put nulls in front of the
   calculators in `WAVE-4.4`.
4. **The method weights live on the set, not on a method.** Three weights — `PeerMultipleWeight`,
   `DiscountedCashFlowWeight`, `DividendDiscountWeight` — because the workbook weights exactly those three and the
   **asset-based floor is deliberately unweighted**: PIQ 09 §3.4 calls it a liquidation floor, the document's own §4
   spectrum does not average it in, and a floor averaged with going-concern values would be a fourth opinion pretending
   to be a fourth measurement. The set records the three; `WAVE-4.4` reports the floor **beside** the composite.
5. **Two tolerances, one number.** A probability set and a weight set both count as summing to one inside
   `0.0001` — `MoifWeightSet.SumTolerance`'s value, reused rather than invented twice, because two "sums to one" rules
   that differ by a hair is how a set validates in one place and refuses in another.
6. **The refusals, in a fixed order, each with its own reason and its own parameter.**
   1. a write with no reason → `reason` (every version records why it exists; the reason is not part of the content
      fingerprint, because two versions with the same numbers are the same numbers whatever the prose says);
   2. a missing scenario kind → `scenarios`, naming the kind that is absent, and a duplicated one → `scenarios`;
   3. any blank parameter → the parameter's own path (`scenarios[Base].discountRate`, `methodWeights.peerMultiple`, …);
   4. a horizon that is not positive, or above the document's 15-year band → `horizonYears`;
   5. a probability outside `(0, 1]` → that scenario's `probability`;
   6. probabilities that do not sum to one → `probabilities`, **naming the sum** (and the tolerance);
   7. a discount rate not **strictly** above the set's terminal growth → that scenario's `discountRate`, naming both
      rates (the terminal value divides by `r − g_term`, so `r = g_term` has no finite value and `r < g_term` has a
      negative one);
   8. a weight outside `[0, 1]`, or weights that do not sum to one → `methodWeights`, **naming the sum**;
   9. a margin of safety outside `[0, 1)` → `marginOfSafety` (a margin of 1 makes the maximum price zero, and above it the
      price would be negative);
   10. a peer reference with no source, no as-of date, a non-positive multiple, or a metric that is neither `P/E` nor
       `P/FFO` → that reference's own path (`peers[0].source`, …), and a peer named twice → `peers`. A peer's symbol is
       recorded **upper-cased**, and its metric normalised to `P/E` or `P/FFO`: two spellings of one peer are one peer, and
       the cohort's "the subject is never its own peer" rule compares symbols.
7. **Capabilities: `Thesis.Modify` to author, `Opportunity.Read` to read.** The kickoff floated a `Valuation.Manage`
   capability "or the capability `D6` settles"; `D6` settles it as **no new capability**, and the split is the thesis's
   own: the portfolio manager authors the numbers, the analyst runs analytics over them and cannot author them.
8. **The fingerprint is the content's, not the version's.** SHA-256 over the canonical invariant serialization of the
   parameters (no clock, no locale, no version number), so two versions carrying identical numbers share a fingerprint
   while still being two versions — and an assessment records the set **id and version** it used, so the number is
   attributable either way (`DEC-039`'s posture).
9. **The authored peer set is part of the set.** A changed peer list is a **new version**, not an edit (`WI-0261`), and
   the cohort read uses the authored references when a set carries them, saying which basis it used; a reference with no
   number is excluded from the median's count, never counted as zero.
10. **Nothing here values anything.** No route computes a value, no field is named `target`, `rating` or `recommendation`,
    and no provider is called. This wave records the analyst's numbers and the arithmetic that will use them is
    `WAVE-4.4`'s.

**Rationale.** The platform's whole claim in Stage 4 is that a valuation is arithmetic over inputs whose owner is named.
That claim needs three properties at once: the numbers must be **complete** (a blank is a refusal, never a zero), the
**version must be in the answer** (or a recorded value cannot be audited), and the **weights must be the analyst's** (or
the composite silently encodes a house view the platform never stated). The `MoifWeightSet` posture (`DEC-115`) already
proves the shape works for a contract that changes rarely; this is the same shape with an author, a reason and a
supersession record, because an assumption set changes often and every change is an opinion someone will be asked about.

**Consequences.** A **thirteenth** migration (`WAVE43_ValuationAssumptions`) — the store held **12** applied
(`__EFMigrationsHistory`, 50 tables), not the 13 the kickoff inherited, so the new one is the 13th and both counts are
recorded with the commands that produced them. `ValuationAssumptionRules` in `src/PIQ.Domain/Analytics/` is the pure
validator (so the API, the service and the tests cannot disagree about what a valid set is), `IValuationAssumptionService`
persists what it accepted, two routes serve it, and `WAVE-4.5`'s composite gains the inputs it has been missing. Nothing is
deleted and nothing is recomputed: a superseded set is readable for ever, and the assessment that names it stays
reproducible.

### DEC-180 — The membership picker searches the store: a read filter, not a component

*Date*: 2026-12-13 (`WAVE-4.16-Refinement`) · *Status*: Accepted (Level-1 direction, human lead — *"in the 'Ticker groups'
I see the list of candidate to add or remove for a group by clicking on a checkbox, the issue here is that when I have one
hundred or more tickers this static list is unusable, it must be a combo-box or search area where I can browse through the
tickers with their expanded name"*)

**Context.** The editor rendered `visibleItems` — the rows the **list page** had loaded (the first fifty, narrowed by
whatever group filter the toolbar had selected) — as one checkbox each. So the picker could not reach a ticker past page
one, it silently repeated the list's filter, and at a hundred tickers it became a wall of symbols with no way to find one.
That is a read problem wearing a layout costume: the page had no way to ask the store for "the tickers whose symbol or
name contains this".

**Decision.**

1. **The search is a read filter.** `OpportunityQueryFilter.Search` matches the **symbol or the company name**,
   case-insensitively, and is applied where every other filter is applied, so a page and its total cannot disagree about
   what matched. It composes with `groupId`, `includeArchived`, `skip`/`take` and the one visibility predicate
   (`WAVE-4.13`), so the picker cannot offer a row the service would refuse.
2. **The picker is hand-written** (`DEC-132`): a search field, a **bounded** result list (twenty matches) with the count of
   what matched, and the group's members listed beside it. No component package, no client-side copy of the store.
3. **The group read carries its members with their names.** `TickerGroupView.Members` holds each member's identifier,
   **symbol** and **company name**, so "in this group" does not depend on the page and a member can be removed without
   searching for it. `MemberOpportunityIds` stays as a projection of it, so a reader that only wanted ids keeps its
   contract.
4. **Typing is debounced and a stale answer is discarded.** Two hundred and fifty milliseconds, with the previous read
   cancelled, because one read per keystroke on a thousand-ticker store is a load nobody asked for and an answer that can
   arrive out of order.
5. **An empty search is the first twenty by symbol**, with the matched count, so the picker is browsable without typing —
   the combo-box behaviour the lead asked for, without a closed dropdown that hides what is not typed for.

**Rationale.** At a hundred tickers, browsing *is* searching. A picker that loads everything and filters in the browser
would be the same design with a larger memory bill and a hard cap at the route's 500 rows; a read filter is the only shape
that still works at a thousand. Keeping the members' names in the group's own read is what makes the two halves of the
question — "who is in it" and "who could be" — answerable without a second, page-shaped guess.

**Consequences.** An optional `search` on `GET /api/opportunities` and a `Members` collection on the group read and its
client contract; the editor's checkbox wall replaced by search, bounded results, and a member list with Remove; unit facts
for the filter's normalization and the client's request line, integration facts for symbol / company-name / no-match /
hidden cases, and a render assertion for the field, a filtered result and an include/exclude round trip. **No table, no
migration, no package, no new capability.**

### DEC-181 — The four methods read one input shape, and a DCF answers with a measured grid

*Date*: 2026-12-13 (`WAVE-4.4`, governing `WI-0245`…`WI-0247`) · *Status*: Accepted (Level-1 direction already recorded —
`DEC-173` makes the parameters authored and `DEC-179` records them; this decision settles how the calculators consume them,
and is executed by `WI-0245`)

**Context.** `WAVE-4.1` and `WAVE-4.2` made the record's facts derivable; `WAVE-4.3` made the analyst's numbers a recorded,
versioned set. Nothing computes yet. The kickoff asked for four day-one answers before the first calculator: the input shape,
what an absence means, what a sensitivity cell means, and how the document's own claims are treated.

**Decision.**

1. **One input record, four methods.** `ValuationMethodInputs` carries the record's aggregates, the three authored scenarios,
   the set-level parameters (horizon, terminal growth, margin, preferred equity, intangibles, the three weights) and the
   set's **version and fingerprint**. A calculator is a pure function of that record: no service, no clock, no configuration,
   so it can be proved against a hand-computed example and no method can read a parameter another cannot see. A **cohort** is
   a read rather than a parameter, so a method that needs one takes it as its own argument (`WI-0246`) — the shared record is
   the *authored* contract, not a bag of every input.
2. **An absence is a result, with the fact that is missing.** A method returns a value or a named absence; it never returns a
   zero, a default or "approximately". The discounted cash flow's conditions are the document's own (§3.2: no
   trailing-twelve-month free cash flow, `r ≤ g_term`, a horizon outside 1–15, no share count) **plus a non-positive free
   cash flow**, which is what `ValuationCoverage` already states: a base the record cannot support does not get compounded.
3. **The sensitivity grid is nine cells per scenario, and it measures.** ±100 basis points on the scenario's discount rate
   against ±50 on the set's terminal growth. A cell whose discount rate falls to or below its terminal growth is an **absence
   with its reason**, never a large number. The base cell is the scenario's own value — computed by the same function, so the
   two are structurally equal — and each other cell carries its measured change against it. The **four single-input moves**
   (r ± 100 bp, g_term ± 50 bp) are reported as their own numbers, because that is exactly the document's claim; the note
   says what was measured and never restates "20% to 30%" as a fact of the platform's.
4. **Rounding happens once, at the boundary.** Projection and discounting run in full decimal precision, the discount factors
   are a repeated decimal multiplication rather than a floating-point exponent, and only the served values are rounded — four
   decimals for money and for percentages.
5. **The document's simplification is named, not hidden.** PIQ 09 §3.2 divides the *firm's* discounted free cash flow by the
   share count, with no net-debt bridge from enterprise value to equity value. The platform implements the formula as written
   and states the simplification in every answer; a bridge would be a different method and needs its own decision.
6. **No route per method.** The assessment route is `WAVE-4.5`'s; this wave ships calculators, one assembler
   (`IValuationMethodInputService`, the only new application service) and their facts. Nothing here recommends, targets or
   prices an order.

**Rationale.** A valuation the platform cannot reproduce is an opinion with a decimal point. Splitting the inputs from the
arithmetic is what makes the arithmetic checkable by hand, testable without a database, and attributable to a set version;
and reporting the grid rather than the document's claim is the difference between measuring a sensitivity and repeating one.

**Consequences.** `ValuationMethodInputs` and `DiscountedCashFlowCalculator` in `src/PIQ.Domain/Analytics/`,
`ValuationMethodInputService` in `src/PIQ.Application/Analytics/`. Fourteen unit facts (the hand-computed example, the grid,
the four measured moves, the absences, the rounding, the version) and four integration facts that compute on the real store:
the seeded ticker's trailing-twelve-month free cash flow of **200** with a derived share count of **10**, authored at growth
8%, discount 10%, a three-year horizon and 2.5% terminal growth, gives **316.5382** per share (enterprise value 3165.3818) and
measured moves of **+15.5278%** at r − 100 bp, **−11.8716%** at r + 100 bp, **+6.2647%** at g + 50 bp and **−5.4816%** at
g − 50 bp — this input set moves the value by roughly 5% to 16%, not the document's 20% to 30%. No migration. `WAVE-4.4`
continues at `WI-0246` in `WAVE-4.4-Refinement`.

### DEC-182 — The group editor is two tabs around one working group, and membership is staged until saved

*Date*: 2026-12-13 (`WAVE-4.18`) · *Status*: Accepted (Level-1 direction, human lead — *"the design is horrible; repeated
groups; very difficult to understand; styling is a disaster … instead remove all and lets build a single check-box list of
tickers to select from after a group is created or selected, so a tab control will do the trick … all decisions for the
ticker groups needs to be based on ease of use and proper styling consistent with best practices for the current styling
framework"*)

**Context.** The editor grew by addition: a group list, a create field, a lifecycle row, a search picker and a member list
stacked in one scroll, with no layout and no separation between *which group* and *which tickers*. Two defects made it
worse: the two `Render <timestamp>` groups the render gate created on every run were indistinguishable junk with no way to
remove them (there is no delete route), and the right-hand member list rendered **every** member with no bound, so the wall
of rows simply moved from the left pane to the right one.

**Decision.**

1. **Two tabs, one working group.** *Groups* answers "which group": a filtered list of groups (name, state, member count),
   the create field, and the selected group's lifecycle actions. *Members* answers "which tickers": a search field over the
   store on the left, the selected group's membership on the right. Selecting a group is the only state the two share.
2. **Membership is staged, then saved.** Ticking a box and unticking one change a **local selection**; one **Save
   membership** writes it. Discard restores what the store holds, switching group with unsaved changes is refused with a
   note rather than silently dropped, and the footer says what is pending (`3 to add · 1 to remove`). Ease of use: one
   action, one undo (Discard), no half-applied group.
3. **One write, not one per ticker.** A new `PUT /api/ticker-groups/{id}/members` takes the **whole** member list and the
   service reconciles it (add the missing, remove the extra) in one `SaveChangesAsync`. The per-member routes stay for API
   compatibility; the screen uses the batch. Adding six tickers is one call, one transaction, one diagnostics group.
4. **Both panes are bounded and scroll independently.** The picker returns twenty matches with the count of what matched;
   the selection pane scrolls and shows a count, so the size of the store and the size of the group are both visible without
   rendering either in full.
5. **Retired groups are behind a toggle, and nothing is deleted.** The list shows active and inactive groups; a *Show
   retired* control reveals retired ones (read-only). There is no delete route and the editor offers none; the two junk groups
   from earlier render runs are **retired**, and the gate now reuses one named group instead of creating a new one per run.
6. **Styling is part of the decision.** The modal gets a real layout from the existing 28 colour tokens and the existing
   spacing scale — a tab bar, a two-pane split with independent scroll, a sticky footer, row hover/selected states and
   consistent control sizes — hand-written, no package (`DEC-132`). The tabs are `role="tablist"`/`role="tab"`/
   `role="tabpanel"` with `aria-selected`, `aria-controls` and arrow-key navigation, because "best practice" includes the
   keyboard.
7. **Ease of use is the tie-breaker** wherever the two conflict: one obvious next action per pane, no nested dialogs, no
   hidden destructive action, and a refusal that says what to do.

**Rationale.** The previous editor was a single scroll of five unrelated jobs; separating "which group" from "which tickers"
is the whole fix, and staging the membership is what makes a two-pane selector honest — the reader can see the delta before
it is real, which is exactly what the per-ticker write could not offer.

**Consequences.** `ITickerGroupService.SetMembersAsync` and `PUT …/members`; `PiqApiClient.SetTickerGroupMembersAsync`; the
`Opportunities` page's editor rebuilt around two tabs and a staged selection; the group pane's styles added to `app.css`;
the render gate rewritten to drive the tabs and reuse one group. No table, no migration, no package, no new capability.

### DEC-183 — A peer multiple is applied only where peers exist, and EV/EBITDA crosses to equity by name

*Date*: 2026-12-14 (`WAVE-4.4-Refinement`, governing `WI-0246`) · *Status*: Accepted (executed by `WI-0246`; the three day-one
questions the `WAVE-4.4-Refinement` kickoff listed)

**Context.** `DEC-181` made the calculators pure functions of one input record, and `WI-0245` proved the pattern with the
discounted cash flow. The multiples are a different shape: their input is a **cohort**, which is a read rather than an authored
parameter, and the document names three measures whose arithmetic does not agree on what they produce — P/E and P/S produce an
**equity** value, EV/EBITDA produces an **enterprise** value. The specification is silent on the bridge between them.

**Decision.**

1. **The applied multiple is the cohort's median, and the analyst's own multiple travels beside it.** Each measure is applied
   at the median over its cohort (`PeerMultipleCalculator.Median`: three assessable peers or an absence). The scenario's
   authored `PeerMultiple` is served as *the analyst's stated multiple* with the deviation from the median, because it is the
   number the analyst expects and a reader should see where the applied number came from. **When the cohort has no median the
   method is an absence**, naming the measure and the analyst's multiple: a number nobody else's record supports is not a peer
   multiple, whatever it is called.
2. **`EV/EBITDA` is the third measure, computed on both sides.** It is admitted as an authored peer metric (the column is a
   string, so no migration) **and** derived for the tracked cohort — `market cap + total debt − cash` over
   `operating income + depreciation and amortisation`. The medians are **one per measure** and are never pooled: an EV/EBITDA
   must not be averaged with a P/E, because they value different things.
3. **EV/EBITDA crosses to equity by name.** `equity = enterprise value − (total debt − cash)`, with both components served; the
   method is absent naming the term when debt or cash is not recorded, rather than valuing the firm and calling it a share
   price. P/E and P/S are equity values directly; the asymmetry is stated in the answer so the composite cannot treat a
   two-method comparison as like-for-like.
4. **A cohort is an argument, not a field.** The calculator takes a `PeerMultipleSet` — the medians keyed by measure plus the
   basis that produced them — so it cannot re-derive a median of its own and cannot disagree with the cohort read.
5. **Per-share once, TTM always.** Every measure converts once, divides once, rounds once at four decimals, and says
   *trailing twelve months* in its label: the figures are backward-looking by construction and the document's own §6 critique
   applies to the platform as much as to a commercial screen.

**Rationale.** The three decisions are the same decision seen from three sides: a multiple is a comparison, so it needs peers,
it needs its own measure, and it must say whether the number it produces is a share of the equity or of the enterprise. Making
those three explicit is what stops the composite (`WAVE-4.5`) from averaging a firm value with a share value and calling the
result a valuation.

**Consequences.** `PeerMultipleSet` and `PeerMultiplesCalculator` in `src/PIQ.Domain/Analytics/`; `EV/EBITDA` admitted in
`ValuationAssumptionRules.PeerMetrics`; the cohort read extended with a per-peer EV/EBITDA and its median
(`ValuationCohortModel.Ebitda`); a `PeerMultipleSet` builder over the cohort in `src/PIQ.Application/Analytics/`. Unit facts per
measure and per absence, integration facts that compute on the recorded cohort. No migration, no route, no package.


### DEC-184 — The spectrum is a weighted mean over the methods that produced a value, and the floor stays outside it

*Date*: 2026-12-14 (`WAVE-4.5`, governing `WI-0248` and `WI-0249`) · *Status*: Accepted (executed by `WI-0248`; the four
day-one questions the `WAVE-4.5` kickoff listed)

**Context.** `DEC-181` made each of PIQ 09's four methods a pure calculator over one input record, and `DEC-183` settled the
cohort the multiples are applied over and the bridge that turns an enterprise value into a share price. What is left is the
combination the document's §4 asks for: a bear/base/bull spectrum, one probability-weighted value a reader takes away, and
two measures of how far the methods disagree. The document's own exemplar cannot be the acceptance test — PIQ 09 §9.1 records
that its composite row is internally consistent with itself and not with the four method rows above it — so the test is
reproducibility: the same inputs must produce the same numbers, and every number must be traceable to the arithmetic that made
it.

**Decision.**

1. **The composite is a weighted mean over the methods that produced a value in that scenario.** `composite_s = Σ wₘ vₘ / Σ wₘ`
   over the methods whose weight is positive **and** whose value is not an absence. The weights are the set's authored
   peer/DCF/DDM weights, never an equal weighting and never a weight the platform invents (`D7`, revised). The scenario carries
   the **count** of methods it used **and** the **weighted share** it used (`Σ wₘ`), because a composite over 0.6 of the
   weights is not the whole opinion and a count alone does not say so. A method with zero weight is served with its value and
   contributes neither a numerator nor a count.
2. **The multiples enter the composite once per scenario, at their first assessable price measure.** P/E when the record
   supports it, otherwise P/S, otherwise EV/EBITDA — which has already crossed to equity through `DEC-183`'s named bridge. The
   reading names the measure it used. The three measures are never averaged with each other: that would be a fourth multiple
   nobody can look up, and it is the same argument that keeps the floor out.
3. **The asset floor is not weighted and never enters the composite or the weighted value.** It travels beside the spectrum
   with its own label, as `WAVE-4.4` recorded: averaging a liquidation floor with going-concern values is a fourth opinion
   pretending to be a fourth measurement. Its weight is carried as zero in the same table, so the exclusion is visible in the
   answer rather than only in the prose around it.
4. **The weighted value is a weighted mean over the scenarios that produced a composite**: `Σ pₛ cₛ / Σ pₛ`, with the count and
   the probability mass it used carried. With three assessable scenarios and probabilities summing to one this is exactly
   `Σ pₛ cₛ`; when a scenario is absent, renormalising says what it did instead of returning a value a fifth too low.
5. **Dispersion is the weighted standard deviation of the scenario composites about the weighted value**,
   `σ = √(Σ pₛ (cₛ − w)² / Σ pₛ)`, rounded once at four decimals, with the count and the weights named. **The range**
   (`min`/`max` of the scenario composites) is served beside it, because a standard deviation alone does not say whether the
   bear or the bull is the outlier, and a spread without a definition is not a number.
6. **Disagreement is `max(vₘ,base) − min(vₘ,base)` over the methods used in the base case**, served as an amount and as a
   percentage of the base composite, with the count. A base case with one method disagrees with nobody: the amount is zero,
   the count is one, and the percentage is zero rather than undefined.
7. **A weight set or a probability set that does not sum to one is refused before any arithmetic.** `ValuationAssumptionRules`
   refuses it at authoring time, but the calculator does not assume the validator ran: a set recorded before a rule changed
   still exists, and a spectrum computed from it would be arithmetic over a malformed contract. The refusal names the sum it
   measured.
8. **The evidence fingerprint covers exactly the inputs the arithmetic read**: the assumption set's fingerprint and version,
   the recorded aggregates that entered (revenue, net income, earnings per share, free cash flow, operating income,
   depreciation and amortisation, dividends per share, shares outstanding, and the balance-sheet block with its as-of date),
   and the cohort's medians with their measures and counts. **The last recorded close is not in it**: it enters no method's
   arithmetic, and a fingerprint that changes every session for a reason no number moved is not evidence.
9. **An assessment is re-recorded, never recomputed in place.** A row names `AssumptionSetId` **and** `Version`; a new set
   version produces a new row and the earlier one stays readable for ever (the `DEC-179` posture). There is no update route
   and no delete route, because a recorded value that can be rewritten is not reproducible.
10. **The assessment moves no score and creates no expectation.** It writes one row of arithmetic over the analyst's own
    numbers: no MOIF composite, no expectation record, no thesis state, no recommendation, no order (`DEC-111`, `DEC-173`).
11. **A negative method value is a value.** No method is dropped from the composite because its answer is inconvenient: a
    multiple applied to a loss-making period or a floor below net debt can legitimately be negative, and suppressing it would be
    the platform substituting its judgement for the analyst's. What excludes a method is an **absence** (no value at all) or a
    **zero weight** — never the sign of what it computed. The floor, where a negative figure is most plausible, is outside the
    composite in any case.

**Rationale.** Every point above is the same rule seen from a different side: a number is only worth recording if a reader can
say what it was computed from and how much of the analyst's stated view it actually used. That is why the count and the weighted
share travel, why the floor is visible but unweighted, why the fingerprint names the inputs and not the clock, and why a
malformed contract is refused rather than averaged into something plausible. The two measures of spread are deliberately
different questions: the dispersion asks how far the three scenarios are from the value a reader takes away, and the
disagreement asks how far the methods are from each other **in the case the analyst expects** — the first is about the
probabilities being authored, the second is the document's own "disagreement between methods" made checkable.

**Consequences.** `ValuationSpectrumCalculator` and its records in `src/PIQ.Domain/Analytics/ValuationSpectrum.cs`; the
`ValuationAssessment` row, its configuration and migration **14**; `ValuationAssessmentService` with
`POST /api/opportunities/{id}/valuation/assessment` (`Analytics.Execute`) and `GET /api/opportunities/{id}/valuation`
(`Opportunity.Read`); unit facts for the composition over four, two and one method, the hand-computed weighted value, the
refusal of a non-unit sum, the dispersion, the range and the disagreement; integration facts that record on the real store and
read the row back. No new capability (`D6`), no package, no client page — the surface is `WAVE-4.11`'s board.


### DEC-185 — The maximum price is the recorded composite less the margin the analyst authored, and the plan is one table recording an intention

*Date*: 2026-12-14 (`WAVE-4.6`, governing `WI-0250` and `WI-0251`) · *Status*: Accepted (the five day-one questions the
`WAVE-4.6` kickoff listed, plus the margin band and the charter boundary they all sit inside)

**Context.** `WAVE-4.5` closed with one immutable row holding the spectrum every method's value composed into: the three
scenario composites, the probability-weighted value, the dispersion, the range and the disagreement, each naming the
assumption-set version and the evidence fingerprint it was computed from (`DEC-184`). PIQ 09 §5.4 then asks for the
arithmetic that turns that number into a decision the analyst owns — the margin of safety and the maximum price — and §5.5
asks for the staged plan, which the updated document records as *tactics*, not as the workflow's step. The charter boundary
is absolute here (`D9`): PIQ holds a recorded intention, never an order, a broker, a fill or a position, and it recommends
nothing (`DEC-111`, `DEC-173`). Two facts about the document decide the shape of the answer: its own two uncertainty bands
(10–15% for a stable business, 25–35% for a volatile one) are **guidance text in the form**, not a default the platform
applies, and the sample workbook's ladder is authored as three discounts off the weighted value (20% / 25% / 30% at
33% / 33% / 34%), which is how an analyst thinks but not what a record must state.

**Decision.**

1. **The maximum price is served per scenario and as one headline, and the headline is the weighted value's.**
   `maximum price = composite × (1 − margin)`, computed for the recorded weighted value (the headline) **and** for each
   recorded scenario composite, each carrying the composite it multiplied and the margin it used. One number would hide
   that the bear case's entry price is far below the weighted value's, and a reader who wants the bear-case entry should not
   have to derive it. The margin is the **set's authored one**, read from the set the assessment names — never the current
   set's, or a re-authored margin would silently re-price a recorded assessment — and the platform chooses neither the
   composite nor the margin.
2. **The distance is arithmetic and stops being arithmetic at the adjective.** It is
   `(maximum price − last close) / last close`, served as an amount and as a percentage, with the direction as a **word**
   (`above` / `below` / `level`) and one sentence that labels it a *distance*. It is a fact about two recorded numbers. No
   field, label or sentence says *cheap*, *expensive*, *overvalued*, *attractive*, *entry signal*, *target*, *recommendation*
   or *rating*, and the payload carries no numeric guidance band that a caller could mistake for an opinion.
3. **The two uncertainty bands are text in the form.** The document's 10–15% and 25–35% bands travel as one guidance
   sentence in every maximum-price answer and are never applied, defaulted or validated against. A margin is whatever the
   analyst stated, and the platform says so.
4. **One plan table with two shapes and a discriminator.** `ValuationExecutionPlan` carries `Shape` ∈ {`Tranches`,
   `Instalments`}: the ladder as one JSON document (each tranche's allocation percent, absolute price and authored
   discount) and the instalment terms as columns (amount, cadence, count, each `null` for the other shape). One table
   because the attribution, the validation and the not-an-order statement are the same for both shapes, and a second table
   would duplicate all three; a reader compares the two on the same record. A row is an **intention**, not a measurement,
   and the entity says so in its own documentation.
5. **The ladder's prices are authored as discounts *and* absolutes, and the record proves they agree.** Each tranche stores
   the authored discount percent and the absolute price; the price must equal the recorded weighted value less the discount
   within `0.0001` per share, and a tranche that does not is **refused with 400 naming the tranche**. The discount is how
   the analyst thinks; the absolute price is what the record must state; the check is what makes the two one fact rather
   than two claims.
6. **The plan names the assessment, the set and version, the weighted value, the margin and the close it used.** The row
   records the assessment id, the assumption-set id and version, the weighted value it discounted, the margin, the last
   close **and its session date**, the author, the instant and the reason. The assessment it names must be the **latest**
   one for the opportunity (409 asking for a fresh read otherwise), and the recorded close means a later session cannot
   silently re-price a recorded plan — the read serves the plan's own numbers, not today's. A plan is re-recorded, never
   edited: a new plan is a new row.
7. **The authored margin's band is `(0, 1)`.** The `WAVE-4.6` binding constraint says a margin outside `(0, 1)` is a **400**;
   `DEC-179` had recorded `[0, 1)`. The constraint prevails: a margin of zero makes the maximum price a synonym for the
   composite — no margin of safety at all — and the arithmetic refuses it. The authoring rule is therefore narrowed to
   strictly between zero and one, refused with **400** naming `marginOfSafety`; the calculator keeps its own refusal as well,
   because a set recorded before this rule still exists, and the maximum-price read serves that refusal as a named absence
   rather than repairing or re-pricing anything (`DEC-179`'s posture). The conflict between the kickoff's inherited `[0, 1)`
   and the wave's `(0, 1)` is recorded here rather than resolved silently (`AGENTS.md` §3).
8. **No order, no broker, no fill, no position — and the statement is a field.** The plan row and the payload carry the
   not-an-order statement as a stored value, not as prose around the table, and a unit fact asserts that no type or property
   in the plan path references a broker, an order, a fill or a position. A replayed fill belongs to the backtest engine
   (`DEC-103`, `DEC-105`), not here; there is no execution route and no client.
9. **The platform recommends nothing, and every valuation response says so.** The maximum price and the plan each carry the
   disclosure sentence: the number is the multiplication of the analyst's own inputs and the platform recommends nothing. A
   contract fact asserts the disclosure is present and that no field is named target, recommendation or rating.

**Rationale.** Each point answers the same question: what must a reader be able to check without trusting the platform? The
composite is recorded, so the maximum price must name the composite and the margin that produced it; the close is a fact of
the session, so it travels with its date and is labelled a distance rather than dressed as a view; the ladder's discount is
an authored number, so the absolute price it implies is stated beside it and proved to agree; the plan is an intention, so
it names every input it used and says in its own contract that it is not an order. The bands stay text for the same reason:
a default margin would be the platform choosing the analyst's risk appetite, which is the one thing §5.4 says it does not do.

**Consequences.** `ValuationMaximumPriceCalculator` and its models in `src/PIQ.Domain/Analytics/ValuationMaximumPrice.cs`,
served beside the recorded assessment by `ValuationAssessmentService` (`GET …/valuation`, unchanged capability), with the
margin's authoring band narrowed in `ValuationAssumptionRules`; `ValuationExecutionPlan` + its configuration + migration
**15**, `ValuationPlanRules`, `ValuationExecutionPlanService` and `POST`/`GET /api/opportunities/{id}/valuation/plan`
(`Thesis.Modify` / `Opportunity.Read`). Unit facts for the arithmetic (a hand-computed headline and per-scenario prices, both
distance directions, the margin refused at 0 and 1, the bands as text, the disclosure and the field-name contract) and for the
plan (allocations summing to 100%, strictly descending positive prices, a named cadence, a positive count, the discount/price
identity, the not-an-order statement, the plan path free of any execution type); integration facts that record a plan on the
real store and read it back, refuse a 90% plan and an unknown assessment, and serve the maximum price with the recorded close.
No new capability (`D6`), no package, no client page — the surface is `WAVE-4.7`'s panels and `WAVE-4.11`'s board.


### DEC-186 — The comparison reads two recorded rows and the external figure stays outside the arithmetic

*Date*: 2026-12-14 (`WAVE-4.8`, governing `WI-0254` and `WI-0255`) · *Status*: Accepted (the five day-one questions the
`WAVE-4.8` kickoff listed, plus the close's storage and the refined name contract)

**Context.** PIQ 09 §5.6 says to reassess when the business changes rather than when the price moves, which is only possible if
the platform can say what changed — and §6's critique of third-party targets has to be turned on the platform itself. `WAVE-4.5`
records an assessment with its evidence fingerprint (the aggregates and the cohort, **never the close**), `WAVE-4.6` records a
plan with the close **it** used, and `WAVE-4.7` renders the surface. What is missing is a comparison of two recorded answers
and a place for somebody else's number that does not let it become the platform's own.

**Decision.**

1. **The comparison is two recorded assessment rows, read by identity — the latest and the one before it.** It is a pure
   function of both rows and the two set versions they name; it is **derived on every read**, never stored, and it reads the
   **latest two** unless a caller names a pair. It watches nothing, subscribes to nothing and produces no alert, notification
   or signal (`D9`): a reader asks for it and the answer says what moved.
2. **The input change is the evidence fingerprint, and the close is compared on its own.** The fingerprint covers the
   aggregates and the cohort (and names the set version), so two equal fingerprints mean no method's inputs moved (`DEC-184`
   point 8). Because the close is deliberately outside it, the close is compared separately — which is exactly what lets the
   answer say *the price moved and nothing else did*.
3. **A recorded assessment now stores the close it saw.** `ValuationAssessments` gained `LastClose` and `LastSession`
   (**migration 16**), written from the aggregates the recording route already read. Without them a price move had only one
   end and the comparison could not be honest; they remain **outside the evidence fingerprint**, so no recorded value changes
   because of them. A row recorded before this decision has a `null` close and the comparison says the distance is absent
   rather than zero.
4. **A set replacement is listed parameter by parameter.** The two versions are compared field by field (horizon, terminal
   growth, margin, preferred equity, intangibles, the three weights, and each scenario's probability, growth, discount,
   multiple and dividend growth), each with its old and new value. A version that repeats the same numbers is reported as
   *not re-authored* by the fingerprint, and its parameter list is empty rather than invented.
5. **Nothing changed is an answer, not an empty list.** When the fingerprints, the set and the close all match, the comparison
   says so in a sentence (`NothingChanged` plus the statement). A reader must not have to infer "no findings" from a blank
   section.
6. **The external figure is served as `ExternalTarget`, labelled external, with the provenance the record holds.** The value is
   `MarketStatistics.TargetPrice`; the source and date come from the **ingestion record** that wrote the snapshot (provider,
   feed and retrieval instant), so no column is added to a canonical table and the figure stays attributable. It is served
   beside the platform's arithmetic, never inside it: a unit fact asserts the composite's input records carry no target field,
   so no method can read it. An absent snapshot or a non-positive target is a **named absence**, never a zero.
7. **The name contract is refined, not abandoned.** `WAVE-4.6`'s fact said no field of a valuation answer may be named target,
   recommendation or rating. `WI-0255` requires the external figure in a field whose name says whose number it is, so the rule
   is now: *the word "target" may appear only with the word "external"*, and no field may be named recommendation or rating.
   The refined fact is the unit test that enforces it.
8. **No new capability, no new route.** The comparison and the external figure ride on `GET …/valuation` (`Opportunity.Read`);
   the recording route (`Analytics.Execute`) is unchanged and the panel gained no write.

**Rationale.** The wave's whole point is that a price move is not a reason to reassess, and that a third party's target is not
the platform's opinion. Point 1 keeps the comparison a read over what was recorded rather than a watcher; point 2 is what makes
"nothing but the price moved" checkable; point 3 supplies the missing end of the price move without touching a single recorded
number; points 4 and 5 make a set change and a non-change both legible; points 6 and 7 keep the external figure in the answer
without letting it become an input.

**Consequences.** `ValuationComparisonCalculator` and its models (`src/PIQ.Domain/Analytics/ValuationComparison.cs`); the two
close columns and **migration 16** (`20261214133758_WAVE48_AssessmentClose`); `ValuationAssessmentService` records the close,
derives the comparison and the external figure, and `ValuationAssessmentRead` serves `Comparison` and `ExternalTarget`;
`PiqValuationPanel` renders both and the client's contracts mirror them. Unit facts: nothing changed as a sentence, a moved
method with its delta, the price move that moved nothing, a parameter-by-parameter set diff, an absent close, the two-row
requirement and the reflection fact that no input record carries a target; integration facts on the real store for the price
move, the set replacement and the external figure's provenance and non-entry into the composite. Render evidence: **23 routes /
166 assertions** as admin and **21 / 115** as analyst.


### DEC-187 — The cup and the handle are a measured state with every tolerance attributed, and never a valuation input

*Date*: 2026-12-14 (`WAVE-4.9`, governing `WI-0257` … `WI-0259`) · *Status*: Accepted (the five day-one questions the
`WAVE-4.9` kickoff listed)

**Context.** `DEC-175` admitted pattern-based analytics as the updated PIQ 09 §3.5 defines them and superseded the plan's
`D3`. The document gives four numbers (handle retraces **⅓ to ½** of the cup depth, breakout volume **≥ +40%** over the
50-session average, stop distance **5% to 8%**, target **pivot + cup depth**) and leaves the rest open — what depth makes a
cup, how long it must last, how equal the rims are, what distinguishes a rounded base from a V, how long a handle may run, and
what ratio counts as declining volume. The boundary is the document's own: *the pattern says when, the fundamentals say
whether.*

**Decision.**

1. **One immutable rule set, every tolerance attributed.** `CupAndHandleRuleSet` carries an identity, a version, a content
   fingerprint and one entry per tolerance, each with its **value** and its **source** (`document` or `platform`). The four
   document numbers are the document's exactly; everything the document leaves open is the platform's and is stated as such.
   An override produces a new rule set with a new fingerprint, and every answer names the values actually used.
2. **The window is the rule set's, and it is bounded.** The detector reads the most recent `WindowSessions` (**120**) and
   refuses, as a **named absence**, a series shorter than `MinimumWindowSessions` (`35` cup sessions plus the handle's
   minimum and the pivot). A short record is an absence, never `NotAPattern`.
3. **The two forming states carry the geometry and the next unmet condition.** `CupForming` means the rims and the depth are
   measured and no handle exists yet; `HandleForming` means the handle is measured inside its retracement and volume
   conditions and the pivot is not cleared. Both serve the geometry measured so far so a reader sees progress, not a bare word.
4. **`NotAPattern` names the first condition that failed**, in a fixed order: depth, rim symmetry, cup length, U-shape, prior
   uptrend, handle retracement, handle volume, handle length. One sentence, the condition's own name and the measurement that
   failed it.
5. **The projections are the pattern's and are labelled so.** Target = pivot + depth, exactly; the stop is a **distance**
   `(pivot − handle low) ÷ pivot`, reported **out of band** when it lies outside the document's 5–8% rather than quietly
   adjusted. The pivot is the right rim's high; `PivotCleared` requires a close above it on at least the rule set's breakout
   volume ratio of the 50-session average.
6. **The boundary is structural, not a comment.** The valuation composite takes `ValuationMethodInputs` and nothing else; a
   unit fact asserts no valuation calculator type references the pattern's types, and the pattern's route and the valuation's
   route read different services. The pattern never raises, lowers or enters a valuation.

**Rationale.** A geometry whose tolerances are hidden cannot be reviewed, and one that enters a valuation is the fifth opinion
§3.5 forbids. Naming every tolerance and every failed condition is what makes the state checkable; keeping it out of the
composite is what makes it a *when* rather than a *whether*.

**Consequences.** `CupAndHandleRuleSet` and `CupAndHandleDetector` in `src/PIQ.Domain/Analytics/`, the detector pure over a
passed-in bar list; `ICupAndHandleService` reading the recorded series through `IOpportunityBarRepository`; the route
`GET /api/opportunities/{id}/technical/cup-and-handle` (`Opportunity.Read`). Unit facts: the four states over a hand-built
series, the V-base, the 60% retracement, the rising handle volume, the short window as an absence, the target identity and the
stop band, and the structural boundary. Integration facts: **200/404/401** and the geometry with its fingerprint on the seeded
record. No table, no migration, no package, no provider call, no new capability.


### DEC-188 — The deferred pool is re-identified, its ids allocated afresh, and the prediction recommendation is declined

*Date*: 2026-12-14 (`Stage-5-Wave-5.0`, governing `WI-0291` … `WI-0325`) · *Status*: Accepted (the lead approved the Stage 5 shape
on 2026-12-14, then authorized the renumbering and the decline)

**Context.** `Programme-Close.md` §3 records **40 deferred items in six themes** and says each is `PROPOSED` in the backlog with
its own acceptance criteria. Measured on 2026-12-14, that is no longer true: most of them exist only as prose bullets inside
closed wave sections; three ids the close uses (`WI-0136`, `WI-0072`, `WI-0160`) were **reused** by later waves for different
items and are now `DONE`; and five item blocks still read `PROPOSED` while their wave tables and closures say `DONE` (`WI-0270`,
`WI-0271`, `WI-0274`, `WI-0275`, `WI-0279`). A stage planned on that pool would plan work that already exists, or skip work that
does not.

**Decision.**

1. **Every open deferred item gets a fresh id, allocated from `WI-0291` in the close's theme order** (A→F). The old ids keep the
   meaning the backlog gave them; the register in `WAVE-5.0` maps the close's id to the new one, so neither record loses its
   sense. The alternative — keeping the reused ids and adding titles — was declined because one id would then carry two meanings
   for ever.
2. **The register is the pool's index, and the wave that opens an item writes its block.** Each open item has one row: its new
   id, the close's id, its title, its theme and the trigger that makes it worth opening. A wave writes the item's description and
   acceptance criteria when it opens it, so the register cannot drift into a second, unmaintained specification.
3. **`WI-0068` — the PIQ 07 §6 stock-price prediction recommendation — is `DECLINED`.** PIQ is an Investment Intelligence
   Management system, not a prediction engine (`AGENTS.md` §1, `D1`, `D9`); a stock-price prediction recommendation is out of
   category whatever PIQ 07 §6 suggests. The source conflict is recorded here and resolved toward the charter, which is the
   higher authority. The item stays in the register with its verdict so the refusal is evidence rather than a silence.
4. **Five stale status lines are reconciled to `DONE`**, with the evidence left where it already is (the wave table and its
   closure) and the reconciliation noted in the line itself. The `PROPOSED` bullets inside closed waves are **not** stale: they
   are the deferred items this decision registers.
5. **Stage 5 takes the programme close's order**: `WAVE-5.0` the pool (this decision), `WAVE-5.1` the first real user
   (deployability and identity, `EPIC-502`), `WAVE-5.2` real data (`EPIC-503`). The **agent runtime** is `Stage 6`'s
   (`EPIC-504`) unless the lead pulls it forward, because a hosted pump needs `WAVE-5.1`'s hosting answer and its data needs
   `WAVE-5.2`'s.
6. **No code, no schema, no image.** `WAVE-5.0` changes the record only; the gates it records are the ones Stage 4 closed with.

**Rationale.** A pool that cannot be trusted is worse than an empty one: it invites a stage to be planned against work that is
already delivered, and it hides work that was quietly deferred. Allocating ids afresh costs one mapping table and buys one
meaning per id; declining the prediction item costs one sentence and keeps the charter's boundary from eroding by drift; and
leaving each item's block to the wave that opens it keeps the register an index rather than a second backlog.

**Consequences.** `WAVE-5.0` in `docs/backlog/backlog-index.md` with its register (`WI-0291` … `WI-0325`, four delivered, one
declined), the five reconciled status lines, the Stage 5 master rows (`EPIC-501`, `EPIC-502`, `EPIC-503`), and the plan in
`docs/handoff/Stage-5-Planning-Brief.md`. `WAVE-5.1` and `WAVE-5.2` remain `PROPOSED`; their first item is `WI-0291` (the cloud
arm) and `WI-0297` (bulk EOD) respectively, each subject to the decisions the brief lists.


### DEC-189 — The first real user is deferred, the data wave opens first, and bulk EOD reads the Yahoo chart

*Date*: 2026-12-14 (`Stage-5-Wave-5.2` planning) · *Status*: Accepted (the lead chose `W5.2` first, 2026-12-14)

**Context.** `WAVE-5.0` registered the pool. The programme close puts deployability first and real data second, but the lead's
direction on 2026-12-14 was to run the data wave first: `WAVE-5.1` is `Significant` and begins with a hosting decision it cannot
make without an Azure subscription and a tenant, while `WAVE-5.2`'s blocker is provider quota rather than architecture.
`WAVE-5.2`'s first move is the EOD source decision, and the platform already has a connector that reads the Yahoo chart with a
date range (`GetDailyBarsAsync(symbol, from, to)`), one ticker-year per call, and an ingestion path that has recorded 1 237 bars
for a tracked ticker.

**Decision.**

1. **`WAVE-5.1` is deferred with its trigger unchanged** — an Azure subscription, a tenant and a target (AKS or Container Apps).
   Nothing about it is dropped or renumbered; the lead's authorization is what opens it, and `WAVE-5.2` does not depend on it.
2. **`WAVE-5.2` opens first, and its bulk EOD source is the Yahoo chart endpoint**, through the existing
   `GetDailyBarsAsync(symbol, from, to)` and the existing ingestion path: one request per ticker-year, the bars written by the
   canonical writer, provenance recorded by the ingestion row. **No new provider, no new package, no schema change.**
3. **The bulk operation is a year-by-year read of the tracked tickers**, driven from the platform (a service call or the existing
   backfill path extended to every tracked ticker), bounded by the refresh budget so a bulk run cannot outspend the tier. The
   free-tier constraint is stated, not hidden: the run's request count is reported before it is spent, as the fill plan already
   does (`DEC-169`).
4. **The quote endpoint's 401 stays a declared gap.** `WI-0298` (the current price and quote instant) cannot be served by the
   chart endpoint; it is recorded as blocked on a provider path, and the wave does not fabricate a price to fill the column.
5. **The two-store consistency and the completeness items follow the bulk read** (`WI-0299`–`WI-0304`), in the register's order.

**Rationale.** The data wave is the one whose blocker is a key rather than a tenant, and the platform already carries the
connector and the ingestion path the bulk read needs. Deferring deployability costs nothing that this wave touches; running the
data wave first makes every later claim — a model, a multiple, a backtest — rest on a complete record instead of a named absence.

**Consequences.** The EOD source is the Yahoo chart through `IMarketDataProvider.GetDailyBarsAsync`; a bulk read is one request
per ticker-year against the recorded tickers; the fill plan's budget applies; `WAVE-5.1` remains `PROPOSED` with its trigger, and
`WAVE-5.2`'s seed is `docs/handoff/Wave-5-2-Kickoff.md`. No code in this decision.


### DEC-190 — The snapshot carries the last recorded close with its session, and the quote stays a named gap

*Date*: 2026-12-14 (`Stage-5-Wave-5.2`, `WI-0298`) · *Status*: Accepted

**Context.** `MarketStatistics` is the platform's market snapshot, and until now it held no price and no instant: the provider's
quote endpoint (`quote-v7`) answers `401` (then `429`) on this host (`WI-0208`), so the row could only ever carry whatever a quote
payload had put in it — which is nothing. Meanwhile every tracked ticker accumulates daily bars, and the last one is a recorded
close with a session.

**Decision.**

1. **The snapshot's price is the last recorded close, carried with its session.** `MarketStatistics` gains `Price` (a nullable
   decimal, `18,4`) and `QuotedAt` (a nullable instant) in **migration 17**. The two travel together: a price without the session
   it was true for is not a quote, and the column says so.
2. **The bar path writes it, and the price never moves backwards.** After a batch of bars is applied, the ingestion service records
   the newest session in the batch through `MarketSnapshotRule`, which refuses a point older than (or equal to) the session the
   snapshot already carries. A backfill of an old year therefore cannot overwrite the price a later session set.
3. **The quote endpoint stays a declared gap.** No provider call is invented and no price is fabricated: `Price` is `null` until a
   session is recorded, and the `401` is recorded here and in the item's evidence rather than papered over. A quote payload that
   does carry a price updates the row; one that does not leaves the recorded session's price untouched.
4. **The read is the existing snapshot read.** The opportunity detail envelope already serves `Market`; the two fields appear
   there with no new route and no new capability (`Opportunity.Read`).
5. **The fact fingerprint includes the price and its instant**, so a re-quote that moves the price is a new fact and a replay of
   the same one is not.

**Rationale.** The platform's rule is that a number is either recorded or absent (`DEC-042`). A current price it cannot reach is
absent; a close it recorded is a fact with a date, and serving it as "the snapshot's price, as of that session" is the honest
version of the column. Writing it from the bar path costs one query per ingestion and makes the snapshot useful without a quote
feed.

**Consequences.** `MarketStatistics.Price`/`QuotedAt`, their configuration (explicit precision), **migration 17**
(`20261214160101_WAVE52_MarketSnapshotPrice`), `MarketSnapshotRule` (`src/PIQ.Domain/Analytics/MarketSnapshot.cs`), the ingestion
hook and `CopyStatistics`, and the detail envelope carrying both fields. Unit facts: the newest session wins, an older batch does
not move the price, the same session is not a refresh, a non-positive close is not a price, no bars change nothing. Integration
fact: a 2026-01-05 close of 400 is served with its date, and a later backfill of 2025-12-01 at 300 leaves both unchanged. No new
capability, no package, no route.


### DEC-191 — At a zero anchor the dispersion floor is zero, the scenarios collapse, and the read says so

*Date*: 2026-12-14 (`Stage-5-Wave-5.2`, `WI-0304`) · *Status*: Accepted

**Context.** The expectation-governance scenarios (`WI-0026`) build an anchor (the mean recorded expectation), a dispersion
(the population standard deviation of the recorded expectations) and three scenarios displaced by whole multiples of that
dispersion, each with a band. The dispersion has a floor of **5% of the absolute anchor**, so a set of expectations that all agree
still carries a range rather than a zero-width band that would read as certainty. When the anchor is **zero**, that percentage
floor is zero too — and the code produced a zero-width band with no explanation, while the calculator's own remarks claimed "an
all-zero expectation set carries no scale to spread across". A reader saw `dispersion 0.00` and three identical scenarios and could
not tell whether the record agreed or the arithmetic had degenerated.

**Decision.**

1. **The floor is a percentage of the absolute anchor, and at a zero anchor it is zero.** The platform does not invent a scale:
   there is no anchor-relative yardstick to apply, and a fabricated one (an absolute floor, a fixed percentage of a peer, or a
   fallback of 1) would be a number the record does not contain.
2. **The recorded spread still stands.** A zero anchor with disagreeing expectations (for example −10, 0, +10) keeps its real
   population standard deviation: the floor degenerates, the measurement does not.
3. **Where there is no spread either, the scenarios collapse onto the anchor** — all three values equal the anchor, every band
   zero-width — and the read **says so in its rationale**, in the same voice as the other absent-fact sentences. A zero-width band
   is the record's statement of agreement, not a certainty the platform claims.
4. **The read always states which side of the floor it fell on.** For a non-zero anchor the existing sentence names the floor when
   it applied; for a zero anchor a new sentence names the degeneration. No new field, no contract change, no route change.
5. **Determinism is unchanged.** The rationale is not part of the evidence fingerprint (which digests the facts and the derived
   anchor and dispersion), so adding a sentence changes no fingerprint and no stored record.

**Rationale.** The platform's rule is that a number is either recorded or absent, and a band is either measured or named as
degenerate (`DEC-042`). A floor that silently becomes zero is exactly the kind of hidden arithmetic that makes a reader trust a
width the record cannot support; naming it costs one sentence and keeps the scenario honest.

**Consequences.** `ExpectationGovernanceCalculator.BuildRationale` appends the zero-anchor sentence; two unit facts pin the
all-zero collapse and the zero-anchor-with-spread case. No schema, no route, no client change.


### DEC-192 — The turn loop is hosted by the host, and the execute route waits for a host identity

*Date*: 2026-12-14 (`Stage-6-Wave-6.1`, `WI-0305`) · *Status*: Accepted

**Context.** The agent engine was composed and idle: the model seam, the PIQ-owned bus, the turn executor with its audit row, the eight
role contracts and the guardrail all existed, and nothing drove a role's inbox, so `POST /api/agents/execute` answered `501`. The bus
turn pump (`WI-0122`) is deliberately a sequence — it drains one role and returns — because hosted lifetime, turn identity and the rate
budget were left to this stage.

**Decision.**

1. **The loop lives in the host, not the engine.** `AgentTurnLoopService` sits in `PIQ.WebAPI/Hosting`, registered with
   `AddHostedService`. `PIQ.AgentEngine` keeps no hosting dependency, so the engine remains a library a worker could host differently,
   and the composition root stays the one place that decides what runs.
2. **One drain per role, enable-gated.** `PIQ:Agents:Enabled` decides whether the loop drains at all; disabled, it logs that it is idle
   and returns. Enabled, it starts a drain for every role the catalog holds (**8**), so a role is never silently unserved.
3. **A failing turn costs one turn, not the role.** The pump's stream ends with an exception when a turn throws; the loop logs it and
   restarts that role's drain after a bounded exponential backoff (1 s doubling to 30 s), and shutdown cancels every drain.
4. **The execute route stays `501` until a host identity exists.** An envelope is raised from one agent role to another, and there is no
   host role to raise one from; the route's detail now says exactly that, and `WI-0327` (discovered here) carries the identity, the
   correlation and the bounded reply wait. A route that published as another agent would forge a sender, which is worse than a refusal
   the reader can understand.
5. **No package, no framework reference, no schema.** The host already references the AspNetCore shared framework; the engine gained
   nothing.

**Rationale.** Hosting is a deployment concern and belongs where deployment is decided; the loop's policy (which roles, how many retries)
is a host policy. Keeping it out of the engine also keeps the engine honest: anything that hosts the engine gets the same pump, and the
host decides when a role runs — which is what `WI-0122` said a host would.

**Consequences.** `AgentTurnLoopService` + its registration; the `501` detail names `WI-0327`; three unit facts (role coverage, the idle
path, and an enabled loop running a turn end-to-end through the deterministic stub); the hosted container logs the loop draining eight
roles. No route behaviour changed for a caller.


### DEC-193 — The turn budget is a fixed per-role window, and a spent window refuses rather than queues

*Date*: 2026-12-14 (`Stage-6-Wave-6.1`, `WI-0307`) · *Status*: Accepted

**Context.** The hosted loop drains every role's inbox at whatever pace the bus delivers. The programme close left the per-role budget
to this stage, and a burst of published requests could otherwise run hundreds of turns with no bound.

**Decision.**

1. **A fixed window per role**, default **60 turns per 60 seconds** (`PIQ:Agents:TurnBudget:WindowSeconds` / `:Turns`), with per-role
   allowances that may only tighten it (`:Roles:<Role>`). The window is the one that contains the turn's start instant, so the bound is
   a count rather than a rate: simple to explain and to test.
2. **A spent window refuses the turn, and the refusal is recorded.** The executor records `Refused` with a detail naming the role, its
   allowance and the window; the request is not queued and no model is consulted. A refusal a reader can see is better than a queue that
   grows silently.
3. **The budget is spent before the model is consulted** and after the engine-enabled gate, so a disabled engine records its own reason
   and an enabled one at its limit records the budget's.
4. **No per-window persistence.** The counters live in the process; a restart resets them. That is acceptable for a bound over one
   minute, and it is stated rather than implied.
5. **No package, no schema, no route.** The budget is a class in the engine, registered from the same options the rest of the engine
   reads.

**Rationale.** A bound on a burst is a policy a host must state, not a smoothing algorithm a queue should perform: the platform refuses
what it will not run and says so, which is the same posture it takes with every other limit. Per-role windows keep one noisy role from
consuming another's allowance, and tightening-only overrides match the temperature ceilings' rule.

**Consequences.** `AgentTurnBudget` (`src/PIQ.AgentEngine/Runtime/AgentTurnBudget.cs`), its registration and options parsing, the
executor's refusal path, and five unit facts (spend then refuse, the next window admits, windows are per role, a role allowance
tightens, a spent budget refuses with its detail and records it).


### DEC-194 — The agent-turn history lives in the search store as typed rows, applied by the init script

*Date*: 2026-12-15 (`Stage-6-Wave-6.2`, `WI-0328`) · *Status*: Accepted

**Context.** `WAVE-6.1` made the agent runtime run, but its audit sink and reader were the in-process sink: a restart forgot every turn, the
drawer said so, and the execute route's answer was only as durable as the process. `DEC-045` already decided the history's home — the
Digital Investment Memory rather than a copy — and the sink's own remarks named `WI-0033` as the durable writer.

**Decision.**

1. **The turns live in the search store**, in a table `agent_turns`: one row per turn, keyed by `TurnId`, indexed by `CorrelationId`
   and by `StartedAtUtc` descending.
2. **Typed columns, not a JSONB blob.** The reader filters by correlation and orders by the instant, so a turn is a row the platform
   queries; the JSONB precedent (`EventMetadataEntry`) is for payloads whose shape belongs to the provider.
3. **The schema is applied by the idempotent init script**, not by an EF migration: the PostgreSQL store is scripted by design (its
   `tsvector`, GIN and `jsonb` DDL is not EF's), and an EF migration would be a second, diverging authority. The script is safe to
   re-run and was applied to the running store.
4. **A persistence seam keeps the layering.** The engine keeps `IAgentTurnAuditSink`/`IAgentTurnReader`; the store speaks
   `AgentTurnEntry` through `IAgentTurnPersistence`; the host's `DurableAgentTurnStore` maps between them and creates a scope per call,
   because the engine holds its sink as a singleton and the database access is scoped.
5. **The in-memory sink stays, and stops being the host's.** It remains the engine's default for a test that constructs it directly; the
   host replaces it when the search store is configured, so no production path is in-process.
6. **No package, no EF migration, no engine contract change.** The reader the drawer and the route already use is the same one.

**Rationale.** A turn is a fact the platform promises to keep: which role ran, what it answered, which evidence it explains. Keeping it in
the memory the platform already indexes, in typed rows the reader can query, is the smallest change that makes that promise true. Using
the scripted DDL keeps one authority for the PostgreSQL schema, and the persistence seam keeps the engine free of both the store and the
infrastructure.

**Consequences.** `AgentTurnEntry`, `IAgentTurnPersistence`, `PostgreSqlAgentTurnPersistence`, `DurableAgentTurnStore`, the DDL, the host
wiring, and the note/drawer text that no longer claims the turns are in-process. The durability fact writes through one unit of work and
reads through another.


### DEC-195 — The applied weight contract is a durable, reviewed record the metrics read

*Date*: 2026-12-15 (`Stage-6-Wave-6.3`, `WI-0329`) · *Status*: Accepted

**Context.** `DEC-115` made the seven MOIF weights a versioned, fingerprinted contract and refused to let a configuration edit change what an
opportunity score means; `WAVE-3.2` built the contract (`MoifWeightSet`, `WI-0145`) and the composite overload that computes under a named
set. What was missing is the record: no applied set was stored, so the platform always scored under `MOIF-W1` and applying a calibration
proposal needed a deployment.

**Decision.**

1. **Applied sets are rows in the system of record** (`ScoringWeightProfiles`), keyed by a unique version, holding the seven weights, the
   label, the source, the principal, the instant and the operator's note. The **newest applied row is the active contract**; older rows stay,
   so reverting is naming an earlier version again rather than remembering what it was.
2. **Applying is an administrative act, reading is a read.** `POST /api/analytics/scoring-weights/apply` requires `Administration.Manage` and
   takes the next version from the active one; `GET /api/analytics/scoring-weights` requires `Opportunity.Read`. That is the reviewed-decision
   property `DEC-115` asked for, kept while dropping the code change.
3. **Validation is the contract's own.** The request builds a `MoifWeightSet` through `Create` (seven weights, each inside the documented band,
   summing to one), so an invalid set is refused **400** with the domain's sentence and a version already on record is **409**.
4. **The metrics read the active set, and every score names it.** `OpportunityMetricsService` computes under the active contract, so the
   rationale names the version; a score recorded before and after an application can only be compared after checking that they were weighted
   alike.
5. **The baseline is used with a named reason.** Before any application the read serves `MOIF-W1` and says why, rather than inventing a set.
6. **Migration 18; no package.** The table is relational and belongs to the system of record; the weights' precision is declared explicitly.

**Rationale.** The weights are a judgment, and a judgment that can change is only safe when the change is reviewed, recorded and visible in
every number it produced. This decision makes the application an administrative act with an audit trail — the smallest step from `DEC-115`'s
"a set is a contract" to "a set can be in force".

**Consequences.** The entity, configuration, migration, `ScoringWeightService`, the routes, the metrics wiring, and three integration facts. The
composite's contract is unchanged: it already accepted a weight set and named it.


### DEC-196 — `ML.NET` is not adopted: the platform's claims are arithmetic and explanation

*Date*: 2026-12-15 (`Stage-6-Wave-6.4`, `WI-0331`) · *Status*: Accepted

**Context.** The programme close lists a package decision (`WI-0149`): whether the platform adopts `ML.NET` for a model surface its arithmetic cannot
cover. The trigger is exactly that — *a model surface the platform's arithmetic cannot cover* — and the platform's guardrail is that it is not a
prediction engine (`AGENTS.md` §1): analytics determine facts, AI explains meaning. The calibration engine (`WAVE-3.2`) and the applied-weight
contract (`DEC-195`) already cover the "learn from outcomes" need with reviewed arithmetic.

**Decision.**

1. **Not adopted now.** No surface in the platform needs a learned model: scores are weighted means of recorded evidence, expections are population
   statistics, risk is recorded Greeks and cohort correlations, and a learned model would be a new claim the backlog has not asked for.
2. **The package is a decision, not a dependency.** `ML.NET` would add a third-party dependency with a security, licensing and versioning review; under
   `AGENTS.md` §4 that review precedes the reference, and there is nothing to review it for.
3. **Reopening criteria are stated, so the item is not a silent "no":**
   * a surface where the platform's arithmetic demonstrably fails against recorded outcomes (a backtest, a calibration, a ranking), measured rather
     than asserted;
   * a decision to change the non-goal — the platform would have to start making forecasts, which `AGENTS.md` §1 forbids and no decision has
     overturned;
   * a package review that clears security, licensing and the .NET 10 LTS support, attached to the surface it would serve.
4. **The learning loop keeps its home.** Calibration proposals and applied weights remain the reviewed record (`DEC-115`, `DEC-195`); the memory and
   the agent turn history remain the learning surfaces (`WAVE-6.2`).

**Rationale.** A platform that refuses to predict should refuse the tooling of prediction too, unless a measured need appears. Naming the criteria is
what keeps this a decision rather than an omission: the item closes, and a future session knows exactly what it would take to reopen it.

**Consequences.** `WI-0149` closes as **declined**; no package reference, no code, no schema. The register keeps the row with its verdict.


### DEC-197 — The valuation pass is scoped by a group, resolved at run time, and assesses only what has inputs

*Date*: 2026-12-15 (`Stage-6-Wave-6.8`, `WI-0335`) · *Status*: Accepted

**Context.** The valuation board shows a number only where the platform recorded one, so a newly tracked ticker shows named absences in every valuation
column until someone runs its assessment and authors its assumptions. The analyst already groups tickers, and the lead's direction was explicit: never
assess an arbitrary list of registered tickers — the selected group, or every tracked ticker when no group is selected.

**Decision.**

1. **The scope is a group's membership, resolved at run time** — a ticker added to the group is included next run, and nothing is frozen into a list. With
   no group named, the scope is **every tracked ticker**, archived ones excluded unless the caller asks for them (`DEC-146` keeps a removed ticker's record).
2. **The pass assesses only what has inputs.** It records the MOIF assessment and the valuation assessment for a ticker whose authored assumptions exist,
   and **skips** the rest with the reason on the report. The platform does not author assumptions for the analyst: a valuation built on defaults would be a
   number the platform invented.
3. **Plan-then-run, with per-ticker outcomes.** The plan states the scope and each ticker's readiness before anything is written; the run reports
   `assessed`, `skipped` and `failed` per ticker, so "it ran and did nothing for this ticker" is distinguishable from "it never ran".
4. **The write is the existing one.** The pass calls the same metrics assessment and valuation assessment the UI calls, with the principal as author; it
   adds no second write path and no schema.
5. **The capability is the assessment write** (`Opportunity.Update`), and the plan is readable under `Opportunity.Read`.

**Rationale.** A bulk action that assesses whatever happens to be registered is how a platform starts producing numbers nobody asked for. Scoping by the
analyst's own grouping, resolving it at run time and naming every skip keeps the action under the analyst's hand and the record honest.

**Consequences.** `IValuationPassService`/`ValuationPassService`, the two routes (`GET /api/valuation/pass/plan`, `POST /api/valuation/pass`), the client
contracts and methods, the board's scope picker and run control, three integration facts, and two render assertions.


### DEC-198 — The valuation pass may record a marked provisional default when a ticker has no set

*Date*: 2026-12-16 (`Stage-6-Wave-6.14`, `WI-0341`) · *Status*: Accepted (the lead chose platform provisional defaults on 2026-12-16)

**Context.** A ticker on the valuation board showed named absences until an analyst authored a set, and the lead asked that a run fill those tickers
with reasonable defaults rather than leave them uninitialised. That directly contradicts the rule recorded since `DEC-179`: the platform states no
growth rate, discount rate, terminal growth rate, peer multiple, probability or margin of its own — and `WAVE-6.10` skipped such tickers rather than
invent values. As the lead, the direction is explicit; the conflict is recorded here and resolved toward the lead's instruction, contained.

**Decision.**

1. **A provisional default is recorded only when no set exists at all.** The pass never replaces an existing set; a ticker with any set — an
   analyst's or a previous default — is assessed as it stands. The analyst's own set supersedes a default like any other version.
2. **The default is the form's starting values, unchanged:** horizon 5, terminal growth 2.5%, margin 20%, weights DCF 0.4 / peers 0.4 / dividend
   0.2, scenarios Bear (25%, 2% growth, 9% discount, P/E 18, dividend growth 1%), Base (50%, 8%, 10%, 22.5, 2%), Bull (25%, 15%, 11%, 27, 3%),
   no peer references. No number is invented in the pass: the draft comes from one `PlatformDefaults()` helper.
3. **It is marked, visibly.** A new column on the set (`IsPlatformDefault`, **migration 19**) carries the flag; the reason reads *"Platform
   provisional default — no analyst set was recorded; these are the form's starting values, not a recommendation. Review and supersede."* The
   version history carries the flag; the board row shows a **default** mark; the valuation panel shows the sentence. It is never mistaken for an
   analyst's judgement.
4. **The mark follows the set the numbers came from.** The board's flag is read from the assumption set recorded on the assessment, so a
   superseded default stays marked until a new assessment runs under the analyst's set.
5. **The read and absence messages say the truth again.** The assumption read note and the absence note now describe the provisional default instead
   of claiming the platform states nothing of its own; `PIQ-09` §3.6 records the exception.
6. **No recommendation.** The default reason says so; the board's disclosure and the panel's sentence repeat it.

**Rationale.** The lead's requirement — a run fills the board rather than leaving tickers uninitialised — is met without letting a platform-chosen
number pass as an analyst's opinion: the default is the form's documented starting point, is marked everywhere a reader meets it, and is superseded by
the analyst's own set. The alternative (a silent default) would have been the actual harm.

**Consequences.** `ValuationAssumptionSet.IsPlatformDefault` and **migration 19** (`20261216125246_WAVE614_PlatformDefaultAssumptions`); the flag on
the set/version models and client contracts; `AuthorAsync(..., isPlatformDefault)`; `ValuationPassService.PlatformDefaults()` and the run's
default-then-assess path; the board's `IsPlatformDefault` row field and its marker; the panel's default sentence; the read/absence notes; a unit fact
and an integration fact. The `WAVE-6.10` statement ("the pass does not author assumptions") is superseded by this decision for the starting position
only.


### DEC-199 — Onboarding a ticker is all-or-nothing, and a provider failure is an error

*Date*: 2026-12-16 (`Stage-6-Wave-6.20`, `WI-0347`) · *Status*: Accepted (lead direction, 2026-12-16)

**Context.** Adding MCD returned **422** — *"Yahoo Finance answered for MCD, but nothing it returned could be recorded"* — in the client's diagnostics as a
**Warning**, after the server had created the opportunity, catalogued the payload and written no bars. The lead's direction: the failure must be clearly
stated as an error, the incomplete row must be cleaned up, and the next add must never be left incomplete.

**Decision.**

1. **A first add is all-or-nothing.** Onboarding reads both provider answers before writing anything. If the identity cannot be recorded, the daily series
   cannot be read or recorded, or no session comes back, the newly created opportunity is **discarded** — canonical row, search projection and raw
   artifacts — and the answer is an error. Nothing half-recorded remains for a retry to trip over.
2. **Only a newly created row is ever discarded.** An existing opportunity (tracked or archived) follows the `DEC-146` path: tracked is a 409, archived is a
   restore. `ICanonicalIngestionService.DiscardNewOpportunityAsync` exists for this rollback and is not a general delete.
3. **A provider failure after it answered is an error, not a warning.** The route answers **502** with title *"The ticker was not added"* and a detail that
   names what could not be recorded and says nothing was kept. The client's diagnostics classify 5xx as **Error**. A symbol the provider could not resolve
   stays **422** *"The provider refused the symbol"* — that is the caller's input, and a warning is right for it.
4. **No daily series means no ticker.** A provider answer that yields no session for the last 90 days is refused with the same rollback, not accepted as a
   creation note. This closes the "identity recorded, series not read" incomplete state.
5. **Cleanup.** The MCD row the failed attempt created (identity and 0 bars) and its failed ingestion run/record were removed; the symbol is unrecorded
   again and can be added through the fixed flow.

**Rationale.** A ticker with an identity and no session looks tracked but cannot be valued, charted or assessed; the reader meets a lie rather than an
absence. All-or-nothing keeps "tracked" meaning "complete enough to use", and a 5xx says the platform (or its provider) failed rather than the user's
typing being wrong.

**Consequences.** `OnboardingOutcome.NotRecorded` → 502; the onboarding service reads both answers first and rolls back on failure;
`DiscardNewOpportunityAsync` (canonical row, search projection, artifacts); two integration facts (complete add; failed series leaves no row); the MCD
cleanup. The cost, recorded: a brand-new ticker whose provider has no session yet cannot be added until it has one.


### DEC-200 — The onboarding refusal carries the rollback trace

*Date*: 2026-12-16 (`Stage-6-Wave-6.21`, `WI-0348`) · *Status*: Accepted (lead direction, 2026-12-16)

**Context.** `DEC-199` made a failed first add all-or-nothing, but the rollback actions were only in the server log. The lead asked that the diagnostics show
the trace of what failed **and** what was rolled back, so the issue can be traced from the client.

**Decision.**

1. `ICanonicalIngestionService.DiscardNewOpportunityAsync` returns an `IngestionRollback` record: opportunity removed, search documents removed, artifacts
   removed, catalog branches retained, and any artifact-purge problem.
2. The onboarding refusal's `detail` (the client diagnostics *Detail* line) names the **reason** and then **`Rolled back: …`** — the new opportunity and its
   identity removed, the counts of search documents and artifacts removed, any branch retained, or that the artifact purge failed. Where nothing had been
   written it says **"no rollback was needed"**; where the rollback itself failed it says so and records an error in the server log.
3. The server log carries the same counts, so client and server traces agree.

**Consequences.** `IngestionRollback`; the discard method's return; the error details in the onboarding service; the rollback trace asserted by the failed-series
integration fact; the three ingestion test fakes return `null`; image `piq/webapi:3.4.35`.
