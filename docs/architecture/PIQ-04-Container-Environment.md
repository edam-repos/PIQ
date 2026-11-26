# PIQ-04 · Containerized Solution Environment (`compose.yaml`)

*Derived from `docs/overview/PIQ 04 Technology Stack.docx`*  
*Delivered by `WAVE-1.7` · Work Item `WI-0046` (`DEC-012`); `rabbitmq` added by `WAVE-2.1` (`WI-0118`, `DEC-096`)*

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

**Not done now on purpose.** Integrated security disappears the moment the database moves, and the credentials
that replace it would sit in `.env` next to the catalog password. Trading a working, backed-up instance for a
container password in the tree is a net loss until reproducibility actually blocks someone.

---

## 8. Traceability

```
DEC-012 (solution group supersedes the standalone container)
  └── WAVE-1.7 · EPIC-114 · FEAT-1141
       ├── WI-0046  compose.yaml + .env.example + runbook   ← this document
       ├── WI-0047  Edam MS-SQL catalog provider (PIQ_Catalog)
       ├── WI-0048  catalog target switch + revalidation
       └── WI-0053  system-of-record position (§7)
```
