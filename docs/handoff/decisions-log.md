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