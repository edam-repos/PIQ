# PIQ-02 · Search & Metadata Engine (PostgreSQL)

*Architecture Markdown derived from `docs/overview/PIQ 02 Technical Architecture.docx` and
`docs/overview/PIQ 05 Canonical Data Model.docx`*  
*Delivered by `WAVE-1.1` · Work Items `WI-0007` (DDL) and `WI-0008` (context + repositories)*

---

## 1. Principle — derived, never authoritative

SQL Server is the system of record. PostgreSQL contains the **searchable projection** of news, SEC filings
and earnings transcripts plus semi-structured event payloads. Everything in this database can be rebuilt
from SQL Server and the provider connectors, so losing the index never loses platform knowledge — and an
index row is never treated as a fact.

```
SQL Server (canonical facts)  ──project──▶  PostgreSQL (tsvector search · jsonb metadata)
        ▲                                             │
        └────────── re-buildable, never authoritative ┘
```

---

## 2. Schema

Source of truth: [`src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql`](../../src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql)

### 2.1 `knowledge_search`

| Column | Type | Notes |
| :--- | :--- | :--- |
| `Id` | `uuid` | PK, caller-assigned |
| `OpportunityId` | `uuid` nullable | canonical opportunity, when known |
| `SourceType` | `varchar(32)` | `News` \| `Filing` \| `Transcript` (CHECK constrained) |
| `Symbol` | `varchar(32)` nullable | security symbol |
| `Title` | `text` | headline / filing caption |
| `Body` | `text` | full text used for phrase search and snippets |
| `Provider` | `varchar(128)` | provenance |
| `SourceUri` | `text` nullable | re-fetch location |
| `PublishedAt` | `timestamptz` | publication instant |
| `Metadata` | `jsonb` | provider attributes; must be a JSON object |
| `CreatedAt` | `timestamptz` | defaults to `now()` |
| `SearchVector` | `tsvector` **GENERATED ALWAYS … STORED** | `setweight(title,'A') \|\| setweight(body,'B')` |

The generated column keeps the vector correct by construction. The expression must remain `IMMUTABLE`,
which is why `to_tsvector` is called with the explicit `'english'` regconfig — the single-argument form is
only `STABLE` and PostgreSQL rejects it in a generated column.

### 2.2 `event_metadata`

| Column | Type | Notes |
| :--- | :--- | :--- |
| `Id` | `uuid` | PK |
| `OpportunityId` | `uuid` nullable | |
| `EventType` | `varchar(128)` | e.g. `GuidanceChange`, `InsiderFiling`, `MacroPrint` |
| `EventTimestamp` | `timestamptz` | |
| `Source` | `varchar(128)` | |
| `Payload` | `jsonb` | must be a JSON object |
| `CreatedAt` | `timestamptz` | |

---

## 3. Indexes

| Index | Type | Serves |
| :--- | :--- | :--- |
| `ix_knowledge_search_vector` | GIN (`SearchVector`) | phrase / ranked text search |
| `ix_knowledge_search_metadata` | GIN (`Metadata jsonb_path_ops`) | `@>` containment on document attributes |
| `ix_knowledge_search_opportunity_published` | btree | opportunity-scoped history |
| `ix_knowledge_search_source_type_published` | btree | "latest filings" style queries |
| `ix_event_metadata_payload` | GIN (`Payload jsonb_path_ops`) | event attribute containment |
| `ix_event_metadata_opportunity_timestamp` | btree | opportunity event timeline |
| `ix_event_metadata_event_type_timestamp` | btree | event-type timeline |

`jsonb_path_ops` is used deliberately: it is smaller and faster than the default `jsonb_ops` opclass for the
`@>` queries this platform issues.

---

## 4. Search function

```sql
SELECT * FROM piq_search_documents(p_query, p_limit, p_source_type, p_opportunity_id);
```

- Ranking: `ts_rank` over the weighted vector (a headline hit outranks the same term in a transcript body).
- Highlighting: `ts_headline` wraps matched terms in `<mark>`.
- Query syntax: `websearch_to_tsquery`, so callers can type `"supply chain" guidance -tariff` without
  syntax errors.
- `p_limit` is clamped server-side to 200 as defence in depth.

The function is `STABLE`, so it is safe to call repeatedly inside a transaction.

---

## 5. .NET implementation

| Type | Location | Responsibility |
| :--- | :--- | :--- |
| `PostgreSqlDbContext` | `src/PIQ.Infrastructure/Search` | EF Core 10 / Npgsql mapping of both tables; `SearchVector` mapped as `ValueGenerated.OnAddOrUpdate` so EF never writes it |
| `IKnowledgeSearchRepository` | `src/PIQ.Domain/Interfaces` | index / search / delete-by-opportunity contract |
| `IEventMetadataRepository` | `src/PIQ.Domain/Interfaces` | JSONB containment query and upsert contract |
| `PostgreSqlKnowledgeSearchRepository` | `src/PIQ.Infrastructure/Search` | calls `piq_search_documents`, maps rows, upserts documents |
| `PostgreSqlEventMetadataRepository` | `src/PIQ.Infrastructure/Search` | `Payload @> @p::jsonb` with LINQ filters composed on top |
| `AddPiqPostgreSqlSearch` | `src/PIQ.Infrastructure/Search` | DI via `ConnectionStrings:PostgreSqlConnection` |

Contracts live in `PIQ.Domain` (same rule as `DEC-001`): the domain never references Npgsql, and
`SearchSourceType` is stored as text via a value conversion rather than a provider enum.

HTTP surface: `GET /api/search?q=…&limit=…&sourceType=News&opportunityId=…`, protected by the
`Opportunity.Read` capability. An empty result returns a `note` explaining that no indexed document matched —
the platform reports absence instead of inventing data.

---

## 6. Operations

```bash
# Start the local instance (data survives in the piq_pgdata volume)
# WAVE-1.7: the standalone container is retired — the Compose group owns PostgreSQL now (DEC-012).
docker compose up -d

# Apply / upgrade the DDL (idempotent)
docker exec -i piq-postgres psql -U postgres -d piq_digital_memory \
  -f - < src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql

# Verify
docker exec piq-postgres psql -U postgres -d piq_digital_memory \
  -c "SELECT * FROM piq_search_documents('data center demand', 5, NULL, NULL);"
```

Container: `postgres:17-alpine`, host port 5432, database `piq_digital_memory`, role `postgres`,
volume `piq_pgdata`, `--restart unless-stopped`. The development password lives only in
`appsettings.Development.json`; `appsettings.json` keeps the documented template.

---

## 7. Validation Evidence

| Claim | Evidence |
| :--- | :--- |
| Script executes cleanly and is idempotent | applied twice; second run emits only `already exists, skipping` notices |
| Ranked matches with highlighting | `piq_search_documents('data center demand')` → `News` rank `1.0000` > `Transcript` rank `0.7792`, body wrapped in `<mark>` |
| GIN accelerates text search | 200 000 rows: `Bitmap Index Scan on ix_knowledge_search_vector`, 400 matches in ~4 ms |
| GIN accelerates JSON containment | 100 000 rows: `Bitmap Index Scan on ix_event_metadata_payload`, 100 matches in ~2 ms |
| Full stack through the API | `SearchEngineTests.IndexedDocument_IsRetrievedRankedAndHighlighted_ThroughTheApi` (rank > 0, `<mark>` present, enum round-tripped) |
| JSONB containment isolation | `SearchEngineTests.EventMetadata_ContainmentQuery_ReturnsOnlyMatchingPayloads` |
| Capability enforcement | `SearchEngineTests.Search_WithoutApplicationToken_Returns401` |

Volume tests ran inside rolled-back transactions; no synthetic rows are persisted and no seed data ships.

---

## 8. Deliberately Not Here

| Concern | Where it belongs |
| :--- | :--- |
| Ingestion, normalisation, provider connectors | `WAVE-1.2` |
| Embeddings / semantic (vector) search | Deferred; `tsvector` satisfies Phase 1 |
| Unstructured binaries (PDF, Office) | `Edam.Data.Catalog` (`WI-0009`) |
| Re-indexing jobs | `WAVE-1.5` (Hangfire) |

---

## 9. Traceability

```
PIQ 02 Technical Architecture · PIQ 05 Canonical Data Model (Domains 13, 16)
  └── EPIC-102 · FEAT-1022 · WAVE-1.1
       ├── WI-0007  tsvector / JSONB DDL + GIN indexes  → Persistence/Scripts/init_postgres_tsvector.sql
       ├── WI-0008  PostgreSqlDbContext + repositories  → src/PIQ.Infrastructure/Search
       └── Validation                                   → tests (unit + integration), validation-index.md
```
