# PIQ-02 · Unstructured Content Catalog (`Edam.Data.Catalog`)

*Architecture Markdown derived from `docs/overview/PIQ 02 Technical Architecture.docx`*  
*Delivered by `WAVE-1.1` · Work Item `WI-0009`*

---

## 1. Principle — the catalog is a location system, not a database

PIQ stores unstructured research (PDF/Office filings, transcripts, broker reports) as **bytes addressed by
opportunity + category + file name**. `Edam.Data.Catalog` supplies the location model
(`container → items → content`) and a pluggable back-end; PIQ supplies the addressing policy and never learns
where the bytes physically live.

```
IContentCatalog (PIQ contract)
   └── EdamContentCatalog (adapter)
         ├── ICatalogStore   → container "PIQ.Content", branch per opportunity/category, data leaf = metadata
         └── IContentStore   → /{opportunityId}/{category}/{fileName}  (bytes)
```

---

## 2. Addressing

| Element | Value | Example |
| :--- | :--- | :--- |
| Container | `PIQ.Content` (`PIQ:Content:ContainerId`) | `PIQ.Content` |
| Branch | `/{opportunityId:N}/{category}` | `/f92cf9b7b61a42feb69e0a80b1cd6afb/Filing` |
| Content path | `/{opportunityId:N}/{category}/{fileName}` | `…/Filing/10-K-2026.pdf` |
| Metadata leaf | data leaf named `{fileName}` on the branch, value = JSON `ContentArtifactInfo` | sha256, size, content type, stored-at |

Two opportunities can hold the same file name, and one opportunity can hold the same file name in two
categories — the path makes them distinct (`ContentCatalogTests.Artifacts_AreScopedPerOpportunityAndCategory`).

File names are validated as a **single path segment**: `../x`, `a/b`, `a\b` and `..` are rejected rather than
normalised, so an artifact can never escape its container tree.

---

## 3. Contracts

| Type | Location | Purpose |
| :--- | :--- | :--- |
| `IContentCatalog` | `src/PIQ.Domain/Interfaces` | store / info / read / exists / delete / purge |
| `ContentArtifactUpload` | `src/PIQ.Domain/Content` | artifact + payload stream (caller owns the stream) |
| `ContentArtifactInfo` | `src/PIQ.Domain/Content` | catalogue metadata: size, SHA-256, content type, path, container |
| `ContentArtifactPurgeResult` | `src/PIQ.Domain/Content` | payloads/metadata removed, branches retained |
| `ContentArtifactCategory` | `src/PIQ.Domain/Content` | `Filing`, `Transcript`, `ResearchReport`, `Other` |
| `EdamContentCatalog` | `src/PIQ.Infrastructure/Catalog` | adapter to `ICatalogStore` + `IContentStore` |
| `HashingReadStream` | `src/PIQ.Infrastructure/Catalog` | read-through SHA-256, so an artifact is hashed as it is stored |
| `AddPiqContentCatalog` | `src/PIQ.Infrastructure/Catalog` | DI registration and back-end selection |

`PIQ.Domain` carries **no** reference to Edam — the dependency points inward only (same rule as `DEC-001`).

---

## 4. Back-end selection

| Key | Default | Meaning |
| :--- | :--- | :--- |
| `PIQ:Content:Target` | `filesystem` (`mssql` in `appsettings.Development.json`) | `filesystem` or `mssql` (`sqlserver`, `sql-server`, `tsql` are accepted aliases) |
| `PIQ:Content:Root` | `%LOCALAPPDATA%\PIQ\catalog` | file-system root, used only by the `filesystem` target |
| `PIQ:Content:ContainerId` | `PIQ.Content` | catalog container |
| `ConnectionStrings:PiqCatalog` | — | required by the `mssql` target; must carry `TrustServerCertificate=True` |

`Edam.Data.Catalog.DependencyInjection` is deliberately **not** referenced (`DEC-010`): it pulls
`Edam.Data.CatalogModel` and `Edam.Data.CatalogServiceClient`, whose 128 compiler warnings would fail PIQ's
`-warnaserror` gate. PIQ therefore references the **contracts and the provider** and composes them in its own
registration — exactly what Edam's own composition root does internally. Adding a database or blob provider is
one project reference plus one registration arm; no caller changes.

### 4.1 The relational target (`Target=mssql`, `WAVE-1.7`, delivered)

`DEC-013` moves the catalog onto a dedicated relational database, `PIQ_Catalog`, on the `catalog-mssql` service of
the Compose group — using **Edam's MSSQL provider as shipped** (`Edam.Data.Catalog.MsSql`, verified 0/0 under the
PIQ gate). Its tables keep the vendor vocabulary (`dbo.edam_container`, `edam_item`, `edam_item_data`,
`edam_content`, `edam_content_type`) because the database is catalog-only: the prefix has no collision scope, and
`PIQ_SystemOfRecord` lives in a separate database on a separate instance. Edam's idempotent
`MsSqlSchema.EnsureAsync` creates the schema on first use, so PIQ ships no catalog migration.

```text
PIQ_Catalog (catalog-mssql, port 1434)          PIQ_SystemOfRecord (host SQL Server, 1433)
  dbo.edam_container                              dbo.OpportunityItems
  dbo.edam_item                                   dbo.InvestmentTheses
  dbo.edam_item_data                              …
  dbo.edam_content
  dbo.edam_content_type
```

| Convention | Value |
| :--- | :--- |
| Schema | `dbo` — vendor default, unchanged |
| Tables | `edam_container`, `edam_item`, `edam_item_data`, `edam_content`, `edam_content_type` |
| Schema owner | Edam's `MsSqlSchema.EnsureAsync` — idempotent, created lazily on first use; PIQ ships no catalog migration |
| Container | `catalog-mssql` in the Compose solution group, host port 1434 (`DEC-012`) |
| DSN requirement | `TrustServerCertificate=True` — the container certificate is self-signed and SqlClient 6 encrypts by default |

The file-system provider stays for offline work and tests; callers never change (`IContentCatalog` only).

---

## 5. Validation Evidence

| Claim | Evidence |
| :--- | :--- |
| Binary artifacts round-trip | `ContentCatalogTests.BinaryArtifact_RoundTripsThroughCatalogContracts` — 4 096 random bytes stored, read back byte-identical, SHA-256 and size verified, 200/404 semantics on info |
| Addressing isolation | `Artifacts_AreScopedPerOpportunityAndCategory` — identical file name under two opportunities and a different category |
| Re-store replaces | `StoringTheSameArtifactTwice_ReplacesPayloadAndMetadata` — payload and metadata hash updated |
| Delete removes payload + metadata | verified by the same tests' assertions after `DeleteAsync` |
| Path traversal rejected | `EdamContentCatalogTests` (6 cases + opportunity/category validation) |
| Storage is the configured root | integration host writes under `PIQ:Content:Root`; the default root stays untouched |
| Hashing in one pass | `StoreAsync_HashesAForwardOnlyStreamInOnePass` — 1 MB from a non-seekable stream, size and SHA-256 correct |
| No dangling metadata | `StoreAsync_WhenTheContentWriteFails_LeavesNoMetadata` — throwing content seam leaves no leaf behind |
| Opportunity purge | `PurgeAsync_RemovesTheWholeOpportunitySubtree` (2 payloads / 2 leaves / 0 retained) and `PurgeAsync_RemovesEverythingOnTheRelationalTarget` (`IsComplete`) |
| Streaming writes | `LargeArtifact_StreamsIntoAndOutOfTheRelationalTarget` — 8 MB through `PIQ_Catalog`, byte-identical, SHA-256 verified |
| Docker-free unit run | `dotnet test --filter "Category!=Integration"` → the unit subset, 90 passed at `WAVE-1.12` |

### 5.1 Write order and its limit

`StoreAsync` writes **bytes first, metadata second**. A failure therefore leaves at most an orphaned payload —
recoverable by re-store or purge — never a metadata leaf pointing at nothing.

Full atomicity is not available: the provider contract keeps bytes (`IContentStore`) and metadata
(`ICatalogStore`) in separate seams with no transaction spanning them, and `DEC-013` rules out forking Edam. The
ordering plus the test above is the strongest guarantee the shipped provider allows.

Purging an opportunity removes payloads, leaves **and** category branches on both targets: the provider contract
carries `DeleteItem`, `DeleteData` and `DeleteItemData`, and both shipped stores implement them. `BranchesRetained`
stays in the result as a truthful signal for any future provider that cannot delete (`WI-0054`).

### 5.2 Memory ceiling

`HashingReadStream` removes PIQ's copy, and since `WI-0055`/`WI-0056` (`DEC-014`) both providers stream **in both
directions**: `FileSystemContentStore` copies into a `FileStream` and returns a `FileStream` on read (opened with
`FileShare.ReadWrite | FileShare.Delete`, so a payload may be deleted while it is being read);
`MsSqlContentStore` hands the caller's stream to a `SqlParameter(VarBinary, -1)` on write and returns an
`MsSqlContentStream` over `CommandBehavior.SequentialAccess` on read — forward-only, owning the reader, command and
connection.

There is no whole-payload buffer left on either side. The practical ceiling is disk capacity for the catalog
database, and the Edam providers carry these changes in place (four files, `DEC-014`) rather than a fork.

---

## 6. Deliberately Not Here

| Concern | Where it belongs |
| :--- | :--- |
| Upload endpoints, virus scanning, size quotas | `WAVE-1.2` (ingestion gateway) |
| Relational (MSSQL) back-end | `WAVE-1.7` — `WI-0047`/`WI-0048`, `DEC-013` (see §4.1) |
| Blob back-end (Azure Blob / S3) | Configuration-only addition (see §4) |
| Cross-linking artifacts to `KnowledgeArtifact` rows | `WAVE-1.3` (opportunity repository) |
| OCR / text extraction into `tsvector` | `WAVE-1.2` connectors |

---

## 7. Traceability

```
PIQ 02 Technical Architecture (Content Catalog)
  └── EPIC-102 · FEAT-1023 · WAVE-1.1
       ├── WI-0009  Edam.Data.Catalog integration → src/PIQ.Infrastructure/Catalog
       └── Validation                              → tests (6 unit + 3 integration), validation-index.md
```
