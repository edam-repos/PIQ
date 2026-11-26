# PIQ-04 · Containerized Solution Environment (`compose.yaml`)

*Derived from `docs/overview/PIQ 04 Technology Stack.docx`*  
*Delivered by `WAVE-1.7` · Work Item `WI-0046` (`DEC-012`); `rabbitmq` added by `WAVE-2.1` (`WI-0118`, `DEC-096`);
the **hosted group**, the API image and the containerised system of record added by `WAVE-3.3` (`WI-0151` … `WI-0157`,
`DEC-117` … `DEC-122`).*

Two compose projects now exist and that is deliberate: `compose.yaml` is the **development group** (unchanged, the
system of record stays on the host) and `compose.hosted.yaml` is the **hosted group** (§8), which adds the two
containers a deployment check needs. Neither replaces the other.

---

## 1. Why a group and not one container

`DEC-009` started PostgreSQL with a bare `docker run`. That cannot express ordering, healthchecks, a shared
network, or a reset that is safe to repeat. `WAVE-1.7` promotes the local back-end to a **solution group**:
one `compose.yaml`, one network, one command — so each new service is four lines instead of a remembered shell
command.

```
┌───────────────────────── piq network ──────────────────────────┐
│                                                                │
│  piq-postgres                piq-catalog-mssql                 │
│  postgres:17-alpine          SQL Server 2025                   │
│  5432 ──► tsvector/JSONB    1434 ──► PIQ_Catalog               │
│  volume piq_pgdata           volume piq_catalog_mssql          │
│                              ▲                                 │
│                              └── piq-catalog-db-init (one-shot) │
│                                                                │
│  piq-rabbitmq                                                  │
│  rabbitmq:4.1.8-alpine                                         │
│  5672 ──► agent message bus (WAVE-2.1)                         │
│  volume piq_rabbitmq                                           │
└────────────────────────────────────────────────────────────────┘

host SQL Server 2025 · localhost,1433 · PIQ_SystemOfRecord   ← not containerized
```

| Service | Image | Port | Volume | Purpose |
| :--- | :--- | ---: | :--- | :--- |
| `postgres` | `postgres:17-alpine` | 5432 | `piq_pgdata` | search & metadata (`knowledge_search`, `event_metadata`) |
| `catalog-mssql` | `mcr.microsoft.com/mssql/server:2025-latest` | **1434** | `piq_catalog_mssql` | content catalog (`PIQ_Catalog`) |
| `catalog-db-init` | same SQL Server image | — | — | one-shot: creates `PIQ_Catalog`, exits 0 |
| `rabbitmq` | `rabbitmq:4.1.8-alpine` | 5672 | `piq_rabbitmq` | agent message bus (`WAVE-2.1`, `DEC-096`) |

**Why 1434:** the host SQL Server instance owns 1433 and hosts `PIQ_SystemOfRecord`. Keeping them apart means
the system of record keeps its integrated-security DSN and nothing in `WAVE-1.1` is renegotiated.

---

## 2. First run

```powershell
Copy-Item .env.example .env      # fill in the passwords; .env is gitignored
docker compose up -d             # postgres + catalog-mssql + rabbitmq + the one-shot database init
docker compose ps                # every long-running service must report "healthy"
```

Then apply the PostgreSQL schema (idempotent; only needed once per volume, or after a reset):

```powershell
Get-Content src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql -Raw |
  docker exec -i piq-postgres psql -U postgres -d piq_digital_memory -v ON_ERROR_STOP=1
```

The MSSQL catalog needs nothing further: `catalog-db-init` creates `PIQ_Catalog`, and Edam's
`MsSqlSchema.EnsureAsync` creates its five tables on the first store operation.

---

## 3. Daily commands

| Intent | Command |
| :--- | :--- |
| start everything | `docker compose up -d` |
| stop, keep data | `docker compose down` |
| inspect | `docker compose ps`, `docker compose logs -f catalog-mssql`, `docker compose logs -f rabbitmq` |
| recreate one service | `docker compose up -d --force-recreate postgres` |
| **destroy all local data** | `docker compose down -v` (drops all three volumes — irreversible) |
| SQL shell (search) | `docker exec -it piq-postgres psql -U postgres -d piq_digital_memory` |
| SQL shell (catalog) | `docker exec -it piq-catalog-mssql /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P '<MSSQL_SA_PASSWORD>' -C` |
| broker queues | `docker exec piq-rabbitmq rabbitmqctl -q list_queues -p piq name messages` |
| broker connections | `docker exec piq-rabbitmq rabbitmqctl -q list_connections -p piq name user vhost state` |

`container_name` is pinned, so the operational names stay `piq-postgres` / `piq-catalog-mssql` / `piq-rabbitmq`
regardless of the compose project name.

---

## 4. Connection strings

| Store | Key | Value |
| :--- | :--- | :--- |
| System of record (host) | `ConnectionStrings:SqlServerConnection` | `Server=localhost,1433;Database=PIQ_SystemOfRecord;Trusted_Connection=True;TrustServerCertificate=True;` |
| Search (container) | `ConnectionStrings:PostgreSqlConnection` | `Host=localhost;Port=5432;Database=piq_digital_memory;Username=postgres;Password=${POSTGRES_PASSWORD};` |
| Catalog (container) | `ConnectionStrings:PiqCatalog` | `Server=localhost,1434;Database=PIQ_Catalog;User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=True;` |

The `${NAME}` placeholders are resolved at startup from the environment, and `.env` supplies the values (`DEC-015`).
No password appears in a tracked file.

**`TrustServerCertificate=True` is mandatory** for the catalog DSN. The container presents a self-signed
certificate, and PIQ resolves `Microsoft.Data.SqlClient` **6.1.7** (through EF Core 10) while Edam's project
pins 5.1.6, so NuGet unifies upward and SqlClient 6 encrypts by default. Omitting the flag fails the connection
with a certificate-chain error — that is the single most likely first-run failure.

---

## 5. Troubleshooting

| Symptom | Cause | Fix |
| :--- | :--- | :--- |
| `bind: address already in use` on 5432 | `aletheia-postgres` or `edam-postgres` is running | `docker stop aletheia-postgres edam-postgres` — only one PostgreSQL may bind 5432 |
| `catalog-mssql` stuck `starting` | SQL Server needs ~2 GB and 40 s to accept connections | wait for the healthcheck (`start_period: 40s`); `docker compose logs catalog-mssql` |
| login failed for `sa` | `.env` password missing or below policy | 8+ chars with upper, lower, digit, symbol; then `docker compose up -d --force-recreate catalog-mssql` |
| certificate-chain error | DSN without `TrustServerCertificate=True` | add it (see §4) |
| `docker compose config` complains about `POSTGRES_PASSWORD` | `.env` missing | `Copy-Item .env.example .env` |
| PostgreSQL tables missing after a reset | `down -v` dropped the volume | re-run the schema command in §2 |

---

## 6. Deliberately Not Here

| Concern | Where it lives |
| :--- | :--- |
| `PIQ_SystemOfRecord` | host SQL Server 2025, 1433 (integrated security, `WAVE-1.1`) |
| Web API / Blazor host processes | `dotnet run` on the host until `WAVE-1.6` deployment work |
| Hangfire, agents | `WAVE-1.2` (scheduler) — same group when they land |
| Entra ID configuration | mocked issuer for development and testing (`DEC-017`); a real tenant is deferred and un-scheduled |
| Production topology (AKS / Container Apps) | Stage 3 (`EPIC-303`) |

---

## 7. Why the System of Record Stays on the Host (`WI-0053`)

The group holds **everything except** `PIQ_SystemOfRecord`. That is a deliberate position, not an omission.

**The position.** The system of record is the one store whose loss is unrecoverable, so it keeps the most
forgiving credentials available on this workstation — Windows integrated security — and the instance the team
already backs up. The catalog and the search index are rebuildable from the system of record and from source
documents; the system of record is not rebuildable from anything.

**What it costs.** The environment is reproducible in one command for two of three stores. A second machine
needs a SQL Server instance plus the `InitialCreate` migration before `dotnet run` works.

**When this should change.** Move `PIQ_SystemOfRecord` into the group when any of these becomes true:

- a second developer or machine must reproduce the environment without installing SQL Server;
- CI needs the full stack (currently the integration suite needs PostgreSQL and the catalog only);
- integration tests start writing canonical rows that must be isolated per run.

**The switch, when it happens** (`DEC-012` would gain a revision — the tables hold no production data):

1. Add a `system-of-record-mssql` service on port **1435** with its own volume, `sa` password from `.env`.
2. Point `ConnectionStrings:SqlServerConnection` at `localhost,1435` with `TrustServerCertificate=True` (the
   container certificate is self-signed; `Encrypt` stays on because SqlClient 6 defaults to it).
3. Re-run `dotnet ef database update --context SqlServerDbContext` against the new instance.
4. Add `system-of-record-db-init` following the `catalog-db-init` pattern, and delete the host-instance step from
   §2 of this runbook.

**What `WAVE-3.3` did with this position (`DEC-118`).** The switch was taken **without trading the development
instance for a password in the tree**: the containerised system of record lives in the *hosted group* (§8), on a
disposable volume, while `compose.yaml` and `dotnet run` keep the host instance and Windows integrated security
exactly as this section describes. The condition this section named — "a second developer or machine must reproduce
the environment without installing SQL Server" — is met by `compose.hosted.yaml`, which needs no host instance at all.
The trade the section warned about is real and is contained: the hosted store's `sa` credential is a **local fixture**
value in the git-ignored `.env`, the store holds no data of value, and `docker compose -f compose.hosted.yaml down -v`
destroys it. It is **not** the production database decision; managed identity on Azure SQL is `WI-0158`.

---

## 8. The Hosted Group — the switch, taken (`WAVE-3.3`)

The hosted group is **the deployment check**, not a production environment. It answers one question: *does this
repository's API run as a container against a database this repository's migrations built?* It answers it with an
image, two containers, eight migrations and six recorded claims (`DEC-117` … `DEC-122`).

```
┌──────────────────────────── piq network (external) ────────────────────────────┐
│                                                                                │
│  piq-postgres            piq-catalog-mssql            piq-rabbitmq              │
│  (development group)     (development group)          (development group)       │
│        ▲                        ▲                            ▲                 │
│        │                        │                            │                 │
│  ┌─────┴────────────────────────┴────────────────────────────┴──────┐          │
│  │ piq-hosted-api · piq/webapi:3.3.0 · :8080 → host :5100           │          │
│  │ ASPNETCORE_ENVIRONMENT=Development · scheduler disabled          │          │
│  └───────────────────────────────┬──────────────────────────────────┘          │
│                                  │ SQL authentication                          │
│  ┌───────────────────────────────▼──────────────────────────────────┐          │
│  │ piq-hosted-sor · SQL Server 2025 · :1433 → host :1435            │          │
│  │ volume piq_sor_mssql · 36 tables / 8 applied migrations          │          │
│  └──────────────────────────────────────────────────────────────────┘          │
└────────────────────────────────────────────────────────────────────────────────┘
```

| Service | Image | Host port | Volume | Purpose |
| :--- | :--- | ---: | :--- | :--- |
| `system-of-record` | `mcr.microsoft.com/mssql/server:2025-latest` | **1435** | `piq_sor_mssql` | `PIQ_SystemOfRecord`, the migration's schema |
| `api` | `piq/webapi:3.3.0` built from this repository | **5100** → `8080` | — | the API, running as a non-root user |

### 8.1 First run

One command, in the only order that works (`WAVE-3.4`, `WI-0165`):

```powershell
pwsh -File tools/Start-HostedGroup.ps1
```

It brings up the development group and waits for its healthchecks, applies the PostgreSQL `tsvector` schema when the
volume lacks it, publishes and builds the image, starts the system of record, applies the migrations, starts the API,
waits for `/health`, and runs the nine-claim check. It is idempotent, and `-SkipSmoke` stops after `/health`. The pieces
remain available when a partial run is wanted:

```powershell
docker compose up -d                                   # the development group: postgres, catalog, rabbitmq
pwsh -File tools/Build-PiqImage.ps1                    # publish + build; prints id, size and digest
docker compose -f compose.hosted.yaml up -d            # system-of-record + api
```

### 8.2 The schema is the migration's — and it is applied by an operator, not at startup

```powershell
$env:PIQ_SQLSERVER_CONNECTION = 'Server=localhost,1435;Database=PIQ_SystemOfRecord;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True;Encrypt=True;'
dotnet ef database update --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
```

The API never migrates at startup. A failed or forgotten migration therefore leaves the host serving the schema it
was given and the first smoke read fails loudly; it cannot half-apply a migration under a running deployment.

**Measured on the hosted store (2026-11-26):** `sys.tables` **36**, `__EFMigrationsHistory` **8**. The **47** the
gate reports for the host instance is *these 36 plus Hangfire's 11 runtime tables* (`AggregatedCounter`, `Counter`,
`Hash`, `Job`, `JobParameter`, `JobQueue`, `List`, `Schema`, `Server`, `Set`, `State`) — a table-by-table diff of the
two stores returns exactly those eleven and nothing else. The hosted group disables the scheduler
(`PIQ__Scheduling__Enabled=false`) because one replica owns the jobs (`WI-0160`), so its store is the migration's
schema without a job runner's.

### 8.3 The deployment check

```powershell
pwsh -File tools/Invoke-HostedSmokeTest.ps1
```

It prints each claim with its status code, seeds one clearly-labelled fixture opportunity (`SMOKE-ZZ`, company name
"PIQ deployment check fixture - not investment data") idempotently, and exits non-zero naming a failed claim. Nine
claims: the four API facts of `DEC-122` plus the shell at `/`, a deep link through the SPA fallback, and a JSON 404
under `/api` (`DEC-124`). The recorded result of the sessions' own runs is in `docs/validation/validation-index.md`
§ `WAVE-3.3` and § `WAVE-3.3-Refinement`.

### 8.4 The image

`deploy/Dockerfile` is the **runtime stage only**: `mcr.microsoft.com/dotnet/aspnet:10.0` (the TFM), the staged output
copied in, `ASPNETCORE_HTTP_PORTS=8080`, `USER $APP_UID`. The compile is `dotnet publish` on the host because
`src/PIQ.Infrastructure` references the sibling `Edam` checkout — outside this repository and 43 997 files / 4.8 GB —
which no build context can carry (`DEC-121`). `tools/Build-PiqImage.ps1` publishes **both** projects, stages the client
under `wwwroot`, rewrites the staged `PiqApi:BaseAddress` to `/`, prints both counts and the artefact's id/size/digest;
the staging directory is the only build context, so nothing else can enter the image.

**Measured (2026-11-26, after `WAVE-3.3-Refinement`):** staged **103 API + 232 client files**; image **335 files** in
`/app` (`wwwroot` **232**, `index.html` present, bundle `appsettings.json` = `{"PiqApi":{"BaseAddress":"/"}}`), id
`sha256:0ee9d3c4…`, **157 973 174 B** on disk; **0** `.cs` files, **0** SDKs (`dotnet --list-sdks` empty), no `.env`,
user `app`. The pre-refinement image (API only) was 103 files / **131 339 416 B**, id `sha256:e0f6cac1…`.

### 8.5 One origin — the API serves the client

`DEC-124`. When the image carries a bundle, the API is its host:

| Behaviour | Fact |
| :--- | :--- |
| `GET /` | **200** `text/html`, the shell, **no platform credential** — static files are served before the application-token checkpoint |
| `GET /dashboard/{id}` | **200** the same shell, through the SPA fallback (mapped last, so it never shadows a route) |
| `GET /api/does-not-exist` | **404** `application/problem+json`, "No API route matches this path" — the shell is never served under `/api` |
| a host with no `wwwroot` | **404** problem document at the first navigation and a startup line saying no bundle is hosted (`DEC-090`) |
| the bundle's API address | `/`, rewritten at build time; the client resolves a relative value against the document base, so the development file keeps `http://localhost:5100/` |
| every bundle file | served, whatever its extension — a known type keeps its media type, anything else travels as `application/octet-stream`; skipping an unknown type was how the client failed to boot (`WAVE-3.6`) |
| a missing asset | **404** `application/problem+json`, never a 401: a missing file is not a missing credential (`WI-0168`) |

Static files are registered **before** routing: a catch-all endpoint is selected during routing, and the static-file
middleware defers to any selected endpoint (`WAVE-3.6`).

No CDN (`DEC-083`), no second service, no new port. `PIQ:Cors:AllowedOrigins` now describes the development topology
only (client 5002 → API 5100); the served client is same-origin.

### 8.6 Secrets, rotation and shutdown

`DEC-120`: every secret is an environment variable from the git-ignored `.env`, declared `${KEY:?}` so an unset value
stops the group instead of starting it blank. Nothing is baked into the image or written into `compose.hosted.yaml`.

| Intent | Command |
| :--- | :--- |
| rotate a secret | edit `.env`, then `docker compose -f compose.hosted.yaml up -d --force-recreate api` |
| stop, keep the store | `docker compose -f compose.hosted.yaml down` |
| **destroy the hosted store** | `docker compose -f compose.hosted.yaml down -v` (irreversible, and safe by design) |
| inspect the API | `docker logs piq-hosted-api` — it names the environment, the scheduler state, the connector set and whether it hosts a client bundle |
| SQL shell | `docker exec -it piq-hosted-sor /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "<MSSQL_SA_PASSWORD>" -C -d PIQ_SystemOfRecord` |

### 8.7 Deliberately not in this group

| Concern | Where it is |
| :--- | :--- |
| AKS / Azure Container Apps, ingress and TLS, a registry push | `WI-0158` (`DEC-117` declined them for this wave) |
| Key Vault and production secret delivery | `WI-0158` (`DEC-120` keeps `.env` the local path only) |
| A real Entra tenant, managed identities | `WI-0158`, `WI-0042` (`DEC-017`, `DEC-119`) |
| A production database (Azure SQL, backup, failover) | `WI-0158` (`DEC-118`'s `sa` is a local fixture) |
| A CDN or a second static host for the client | `DEC-083` forbids a CDN; the API is the one host (`DEC-124`) |
| A self-contained search, catalog and broker stack | **Declined with a trigger** — see below (`DEC-125`) |
| One scheduler across replicas | `WI-0160` — the group disables it instead |
| The development system of record, on the host | §7 and `compose.yaml`, unchanged |

### 8.8 What this group borrows, and when that changes (`DEC-125`)

The hosted API is bound to the development group's `postgres`, `catalog-mssql` and `rabbitmq` across the external `piq`
network; only the system of record is its own container. That is deliberate, and the host now says it at startup:

```
Backing services: system of record system-of-record,1433/PIQ_SystemOfRecord; search postgres/piq_digital_memory;
catalog catalog-mssql,1433/PIQ_Catalog; agent bus rabbitmq at rabbitmq:5672
```

`BackingServiceSummary` prints **host and database only** and reads nothing else, so a credential cannot reach the line
(`WI-0166`). The check therefore proves packaging, identity, migration and client hosting — **not** an isolated
topology.

**It becomes a self-contained group when any of these is true**, and that is the decision point, not a matter of taste:

1. **CI runs the hosted check** with no developer group to borrow from;
2. **a second machine must reproduce the check** without the development group;
3. **the check starts carrying data that must not mix** with the development index or catalog.

Three more containers (about 4 GB of workstation memory, three more ports, a second `tsvector` init and a second catalog
database) are not worth that today, and `WI-0158`'s cloud arm will use managed services rather than local ones.

---

## 9. Traceability

```
DEC-012 (solution group supersedes the standalone container)
  └── WAVE-1.7 · EPIC-114 · FEAT-1141
       ├── WI-0046  compose.yaml + .env.example + runbook   ← this document
       ├── WI-0047  Edam MS-SQL catalog provider (PIQ_Catalog)
       ├── WI-0048  catalog target switch + revalidation
       └── WI-0053  system-of-record position (§7)

DEC-117 (image-only arm) … DEC-122 (what "deployed" is proved by)
  └── WAVE-3.3 · EPIC-303 · FEAT-3031 … FEAT-3033
       ├── WI-0151  deploy/Dockerfile + tools/Build-PiqImage.ps1   (DEC-121)
       ├── WI-0152  compose.hosted.yaml                            (DEC-118, DEC-119, DEC-120)
       ├── WI-0153  the migration step and the 36/8 counts         (DEC-118)
       ├── WI-0154  tools/Invoke-HostedSmokeTest.ps1               (DEC-122)
       ├── WI-0155  the image's secret scan                        (DEC-120)
       ├── WI-0156  this document, §7 and §8
       └── WI-0157  the unchanged gates
```
