# Wave Handoff Record · `WAVE-3.41` — The Administrator's Catalog

**Session**: `Stage-3-Wave-3.41` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## Scope

Item **3** of the discussion: an administrator's view across every tracked opportunity, and the removal of **one** artifact — never the
whole record, which is the purge. `DEC-165`.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0221` | An administrator lists the catalog across opportunities and deletes one artifact | `DONE` |

## What changed

- **`src/PIQ.WebAPI/Endpoints/CatalogEndpoints.cs`** (new) — `GET /api/catalog/artifacts` (the tracked opportunities × the catalog, filtered
  by opportunity and category) and `DELETE /api/opportunities/{id}/artifacts/{category}/{fileName}?confirm={fileName}`, both under
  `Administration.Manage`; the delete is audited with one warning statement naming actor, ticker, category, file and size.
- **Client** — `CatalogArtifact`/`CatalogArtifactDeletion`, `GetCatalogArtifactsAsync`/`DeleteCatalogArtifactAsync`, and an administrator
  **Catalog** page (`/catalog`) with a category filter and a per-row delete that requires the file name typed; the navigation link is
  gated on `Administration.Manage`.
- **Tests** — `CatalogAdminTests` (2: the page and the navigation gate), `CatalogAdminRouteTests` (5: 401, 403, the array, 404 unknown, and
  the confirmation path).
- **Image** `piq/webapi:3.3.54`.

## Evidence

| Check | Result |
| :--- | :--- |
| Host probe | an administrator's catalog listed **20** entries; a throwaway ticker (**TSLA**) had **2** artifacts |
| Wrong confirmation | **400**, nothing removed |
| Right confirmation | `removed=True`, **7 861 B**, and the opportunity's artifacts went **2 → 1** |
| Cleanup | the throwaway ticker was purged (`Purged`) so the store is as it was |
| Reader is not offered it | `403` for `pm`; the nav link and page are gated; render as `pm` **17 / 112** and `analyst` **16 / 86** |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **805 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **18 routes / 116 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **17 routes / 112 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **16 routes / 86 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.54`, `sha256:6f3f7d9c…`, **158 304 458 B** |

## Residual

- **The cross-opportunity list walks the tracked tickers** and asks the catalog for each: fine for a development estate, and the natural
  follow-on is a catalog-level query if the ticker count grows.
- **Delete removes one artifact**; the record itself is the purge's business, and the page states the difference.
- **Nothing is open**: the discussion's three items (collapsible panels, the catalog viewer, the administrator's catalog) are delivered.
