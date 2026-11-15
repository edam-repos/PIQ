# PIN · Catalog Residuals — `PIN-001` / `PIN-002`

**Pinned.** 2026-11-14, end of `Session: Stage-1-Wave-1.7` (which also executed `WAVE-1.8`).
**Status: CLOSED 2026-11-14** (`WAVE-1.9`, `WI-0054` + `WI-0055`). Kept as history and as the record of a wrong
hypothesis: `PIN-001` was never a provider gap, and `PIN-002` was closed by patching the two providers
(`DEC-014`). One residual is tracked, not open: MS-SQL reads still materialise a `byte[]`.

---

## 1. What is already true

| | |
| :--- | :--- |
| Suite | 99 passed (76 unit + 23 integration), 0 skipped |
| Release gate | `dotnet build PIQ.slnx -c Release -warnaserror` → 0 warnings / 0 errors |
| Catalog targets | `filesystem` (dev/offline) and `mssql` (`PIQ_Catalog`, Development default) |
| Hashing | one pass, `HashingReadStream`, no payload copy inside PIQ |
| Purge | payloads + metadata leaves everywhere; branches only where the provider exposes item deletion |

## 2. `PIN-001` — purge is asymmetric

`ContentArtifactPurgeResult.BranchesRetained` reports 2 on the file-system target and 0 on MS-SQL. The cause is
not a PIQ bug: `Edam.Data.Catalog.Contracts.ICatalogStore` (`: ICatalogContainer, ICatalogItem, ICatalogItemData`)
has **no** item or item-data deletion. `MsSqlCatalogStore` has `DeleteItemAsync` / `DeleteDataAsync` /
`DeleteItemDataAsync` as public methods; the file-system store has none, and its storage layout is files under the
catalog root.

## 3. `PIN-002` — the memory ceiling belongs to the providers

`FileSystemContentStore.WriteAsync` copies the stream into a `MemoryStream` and calls `File.WriteAllBytes`;
`MsSqlContentStore.WriteAsync` copies into a `MemoryStream` and stores `ToArray()` unless the input already is a
`MemoryStream`. So an artifact of size *n* costs at least *n* again inside Edam, whatever PIQ does.

## 4. Options for `PIN-001` (decision required — nothing chosen)

| Option | What it means | Cost | Risk / verdict |
| :--- | :--- | :--- | :--- |
| **A — Upstream the gap to Edam** | Add `DeleteItemAsync` / `DeleteDataAsync` / `DeleteItemDataAsync` to `ICatalogItem`/`ICatalogItemData` and implement them in the file-system store (MS-SQL already has them). | Cross-repo edit (`../Edam`), rebuild, re-run PIQ gate | Cleanest architecturally: the contract gains a capability it obviously lacks. Needs a `DEC-013` revision since we currently consume Edam "as shipped". |
| **B — PIQ owns artifact metadata** | Keep Edam only for containers + blob bytes (`IContentStore`); record artifacts in a PIQ-owned table in `PIQ_Catalog` (single row: path, size, SHA-256, opportunity, category, content type). Purge = one row + one blob. | EF entity + migration in `PIQ_Catalog`, adapter rewrite, new tests | Best long-term: fixes `PIN-001` **and** `PIN-002` (PIQ can stream straight into its own row/file), gives atomicity that `PIN-002`'s sibling item (`WI-0050`) can only document. Cost is a second source of truth unless Edam's item tree is dropped for artifacts entirely. |
| **C — Delete the file-system tree out of band** | Probe `_store` type; for the file-system provider delete the JSON/metadata files under the catalog root directly. | ~30 lines in the purge path | Works today, breaks silently if Edam changes its layout. Treats a contract gap with knowledge of a private format — acceptable only as a dev-only shortcut. |
| **D — Declare the file-system provider non-authoritative** | `PurgeAsync` keeps reporting retained branches; documentation states that erasure is supported on relational targets only, and the file-system target is dev/offline. | Documentation only | Honest but does not "make it good"; leaves a capability gap on the target most likely to be used for demos. |

**Assessment.** A is the smallest change that removes the asymmetry honestly; B is the larger change that removes
it *and* the memory ceiling. If `WAVE-1.2` ingestion is expected to handle real filings at volume, B is the one
worth paying for, and it should happen before connectors start writing artifacts at scale. C and D are shortcuts
with known expiry.

## 5. Options for `PIN-002` (same fork)

| Option | Note |
| :--- | :--- |
| **A** (upstream) | Fix both providers to stream: file system writes through a `FileStream`; MS-SQL writes a `varbinary(max)` parameter from a stream. Removes the ceiling for both targets. |
| **B** (PIQ-owned) | PIQ streams into its own storage; the ceiling disappears by construction and the provider becomes a blob bucket. |
| **C** (bound it) | Enforce a maximum artifact size at the ingestion gateway (`WAVE-1.2`) so memory stays bounded by policy; document the limit. |

## 6. What must not be lost

- `IContentCatalog` addressing (`/{opportunityId}/{category}/{fileName}`) and the caller-facing contract.
- Single-pass hashing (`WI-0049`) and bytes-before-metadata ordering (`WI-0050`).
- The `Category=Integration` split (`WI-0051`) and the Docker-free unit path.
- `DEC-013`'s reasoning: no PIQ-specific fork of Edam *for cosmetic reasons*. A functional gap is a different
  argument — if an option above is chosen, revise the decision rather than quietly contradicting it.

**Update 2026-11-14 (`WAVE-1.10`, `WI-0056`).** The last residual in this pin is closed: MS-SQL reads stream through
`CommandBehavior.SequentialAccess` and `MsSqlContentStream`, so no whole-payload buffer remains in either direction.
This document is kept unchanged apart from this note, because it is the record of a wrong hypothesis, not a
description of the current state.
