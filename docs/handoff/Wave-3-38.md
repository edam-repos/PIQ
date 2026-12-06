# Wave Handoff Record · `WAVE-3.38` — A Complete Erasure

**Session**: `Stage-3-Wave-3.38` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## Scope

`DEC-153` purged the relational aggregate, the search documents and the catalog, and recorded one limit: memory records had no
delete-by-opportunity, so summaries could outlive the ticker. `DEC-162` closes it.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0072` | The memory projection is purged with the ticker | `DONE` |

## What changed

- **`IMemoryRepository.DeleteByOpportunityAsync`** — removes every `MemoryRecord` attached to one opportunity and returns the count;
  scoped, never a truncation.
- **`PostgreSqlMemoryRepository`** — loads the records by `OpportunityId`, removes them, saves, returns the count.
- **`OpportunityPurgeService`** — calls it with the search and catalog deletions, before the relational aggregate, so a failure still
  leaves the record readable; the audit statement now names the memory records too.
- **Contracts** — `OpportunityPurgeResult`/`OpportunityPurge` gain `MemoryRecordsDeleted`.
- **Tests** — `MemoryPurgeTests` (2 removed, 0 on a second call, another opportunity's record intact), `OpportunityPurgeTests` updated
  for the new field.
- **Image** `piq/webapi:3.3.48`.

## Evidence

| Check | Result |
| :--- | :--- |
| Host probe | AMZN onboarded → a lesson recorded against it (`POST /api/memory/records`) → purged as `admin` → **`memoryRecordsDeleted = 1`**, `catalogArtifactsPurged = 2`, opportunity **404** |
| The memory itself | `GET /api/memory/records/{id}` after the purge → **404** |
| Scoping | `MemoryPurgeTests`: another opportunity's record survives the first delete |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **799 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **184 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **15 routes / 107 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **14 routes / 82 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.48`, `sha256:a6f19300…`, **158 255 020 B** |

## Residual

- **Records with no opportunity attachment are not deleted** — a memory that named only a ticker string is not matched, because the
  attachment is the identity the purge can trust.
- **No undo**, as with the purge itself.
- **Nothing open**: with this item delivered, the backlog has no `PROPOSED` dependency of an erasure left. The platform is at a natural
  stopping point; a next wave needs its own decision and seed.
