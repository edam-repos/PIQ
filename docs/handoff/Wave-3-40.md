# Wave Handoff Record · `WAVE-3.40` — The Catalog Viewer

**Session**: `Stage-3-Wave-3.40` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## Scope

Item **2** of the discussion: a reader can see what the platform actually fetched for an opportunity. The catalog could store, read and
purge artifacts but had **no enumeration** — `DEC-164` adds the read the adapter could already answer, and a page that shows it.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0220` | A reader can list, preview and download the raw artifacts of one opportunity | `DONE` |

## What changed

- **`IContentCatalog.ListAsync(opportunityId)`** + the Edam implementation — walks the opportunity's category branches and returns the
  metadata leaves as `ContentArtifactInfo`, newest first. No schema change: the metadata was already the leaf value.
- **`GET /api/opportunities/{id}/artifacts`** (list) and **`GET …/artifacts/{category}/{fileName}`** (bytes, `Content-Disposition:
  attachment`) under `Opportunity.Read`; 404 for an unknown opportunity or category; an array when nothing was recorded.
- **Client** — `OpportunityArtifact`/`OpportunityArtifactContent`, `GetOpportunityArtifactsAsync`/`GetArtifactAsync` (25 MB read cap), and
  a **Sources & artifacts** panel (collapsible, `DEC-163`) with preview (text, 32 KB cap) and browser download (`piq-download.js`).
- **Tests** — `ArtifactViewerTests` (panel, preview cap, download), `ArtifactViewerRouteTests` (401, 404 unknown, array for a known
  opportunity, 404 unknown category).
- **Image** `piq/webapi:3.3.52`.

## Evidence

| Check | Result |
| :--- | :--- |
| Host probe | MSFT lists **6 artifacts**; the first downloads **200 / 185 698 B / `application/json`**, matching the listed size |
| The refusals | **401** anonymous, **404** unknown opportunity, **404** unknown category (integration **188**) |
| Nothing rendered inline | attachment disposition; text preview only, under a cap |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **803 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **188 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **16 routes / 111 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **17 routes / 114 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **15 routes / 85 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.52`, `sha256:bd4e68f6…`, **158 281 957 B** |

## Residual

- **Reads are capped at 25 MB** and previews at 32 KB: the platform serves rather than renders, and a cap keeps a tab alive.
- **No delete**: removing a single artifact is `WAVE-3.41` (`DEC-165`), destructive and separately authorised (seed
  `docs/handoff/Wave-3-41-Kickoff.md`).
- **The list is the catalog's**: an artifact the catalog no longer holds cannot appear, which is the point.
