# Wave Refinement Record · `WAVE-3.21` Refinement — The Action Is Offered Only When the Account May Use It

**Session**: `Stage-3-Wave-3.21-Refinement` (the refinement of a closed wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## The report

The lead: *"I have archived SMOKE-ZZ a few times and it keeps showing up so I guess archiving is not working."*

## What was actually wrong

Archiving was not broken. The investigation, in order:

1. **The store held nothing archived.** `SELECT Symbol, ArchivedAt, ArchivedBy` over `Opportunities` returned `NULL` for
   every row, including `SMOKE-ZZ` — so no archive had been written.
2. **The route works for a principal who holds the capability.** As `pm`, `POST /api/opportunities/{id}/archive` answered
   **200** with `change = Archived`, the default list answered **totalCount 0**, and `restore` answered **200**.
3. **The route refuses the analyst, correctly.** The same call with the analyst's bearer token answered **403** — the
   analyst holds `Opportunity.Read`, not `Opportunity.Update` (`DEC-146` point 3).
4. **The client offered the action to everyone.** `Opportunities.razor` rendered the Archive/Restore button for any signed-in
   reader, so an analyst's click was refused and the row stayed. A control that the server will refuse reads as a broken
   feature, not as a missing capability.
5. **A second defect sat behind it.** The archive recorded `archivedBy = "unknown"`: the endpoint read
   `User.Identity.Name`, which is `null` because the development token carries its display name as `unique_name` while the
   validation options name the claim `name`. `DEC-146` point 2 says `ArchivedBy` is the principal's name, and the
   onboarding provenance (`onboarding:unknown`) had the same hole since `WAVE-3.19`.

Both are defects of `WAVE-3.21`'s own decisions, fixed **against** `DEC-146` — no new Level-1 decision was needed.

## What changed

- **`src/PIQ.Client.Shared/PiqClientCapabilities.cs`** (new) — `Opportunity.Read` and `Opportunity.Update` named once on
  the client, so the page asks its own session instead of discovering the refusal.
- **`src/PIQ.Client.Wasm/Pages/Opportunities.razor`** — `CanChangeTracking` asks
  `Session.Credentials.Can(PiqClientCapabilities.OpportunityUpdate)`; the Archive/Restore action renders only inside that
  check, and an account without it sees **Read only** in the cell plus `.piq-archive-readonly`: "archiving and restoring a
  ticker need the `Opportunity.Update` capability".
- **`src/PIQ.WebAPI/Endpoints/OpportunityEndpoints.cs`** — `Actor(http)` reads
  `http.User.ToSecurityPrincipal().Name` (the canonical projection with its `unique_name`/`name`/`ClaimTypes.Name`
  fallback) instead of `User.Identity.Name`. The archive and the onboarding provenance now name the account.
- **Tests** — `tests/PIQ.UnitTests/Client/OpportunityArchiveUiTests.cs` (new, **3 facts**: the capability is named once,
  the page asks the session, the action sits inside the check and the alternative is named);
  `OpportunityArchiveRouteTests` asserts `ArchivedBy == "Development Portfolio Manager"` on the route's answer and in the
  `includeArchived` read.
- **`tools/Invoke-ClientRenderCheck.ps1`** — when the identity holds no `Opportunity.Update`, the archive routes are still
  skipped by name, and a new `opportunities-read-only` route asserts the row offers **no** Archive/Restore action and that
  the page names the capability. The analyst run is now **12 routes / 71 assertions**; the pm run stays **13 / 89**.
- **`compose.hosted.yaml`**, **`tools/Build-PiqImage.ps1`** — image `piq/webapi:3.3.24`.
- **Documentation** — this record and the validation subsection; the backlog's `WI-0200`; the handoff and the history row.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **751 passed / 0 failed** (748 + 3) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed**, including the principal assertion |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **13 routes / 89 assertions**, exit 0 (light) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm -Theme dark` | **13 routes / 89 assertions**, exit 0 (dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **12 routes / 71 assertions**, exit 0 — including `opportunities-read-only` |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.24`, `sha256:507ed2c4…`, **158 118 570 B** |

**Host probe, recorded:** as `pm`, archive → `archivedBy = Development Portfolio Manager`, `change = Archived`; the default
list → `totalCount 0`; restore → `change = Restored`. As `analyst`, the same archive → **403** and the page no longer offers
it.

## Residual

- **An analyst still cannot archive** — that is the capability model (`DEC-146` point 3), now stated rather than discovered.
- **The account must sign in again** to see the new bundle if the old one is still loaded: every client build renames
  `_framework/*`, so a hard refresh is needed after an image bump.
- **`ArchivedBy` records the display name**, not the principal id; `DEC-146` point 2 asked for the principal name, and a
  per-archive audit row remains its own decision.
- **No route, schema or package changed**; the token and validation configuration were not touched — the fix reads the
  existing canonical projection.

## Next

`WI-0196` (purge) remains `PROPOSED` — destructive, administrator-only, two waves, and it needs its own `DEC-150`
(seed: `docs/handoff/Wave-3-36-Kickoff.md`); `WI-0112` (the thesis write path) is the non-destructive alternative.
