# Wave Handoff Record · `WAVE-3.39` — Every Panel Collapses

**Session**: `Stage-3-Wave-3.39` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## Scope

The lead: *"for collapsible panels - it should be everywhere."* The platform's pages are dense (the dashboard alone renders four zone
sections with many sub-blocks, the workbenches sixteen more). `DEC-163` answers it with **one behaviour** that enhances the sections the
pages already mark, so no page changes to become collapsible.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0219` | Every panel and zone collapses, open by default, remembered per reader | `DONE` |

## What changed

- **`wwwroot/js/piq-collapse.js`** (new) — enhances `section.piq-zone` and `section.piq-panel` with a header toggle (`aria-expanded`,
  *Expand/Collapse <title>*), remembers the state per identity and page in `localStorage`, keeps the title visible when collapsed, expands
  everything for print, and re-applies itself after a Blazor render through a `MutationObserver`.
- **`Layout/PiqMainLayout.razor`** — imports the module on first render and restarts it on navigation (one subscription beside the
  existing navigation trace, released with the shell).
- **`wwwroot/css/app.css`** — `.piq-collapse-toggle`, `.piq-collapse-header`, the collapsed-state rules and the print rule.
- **Tests** — `CollapsiblePanelsTests` (3: the selector and persistence, the shell host, the collapsed and print rules).
- **Render check** — a `dashboard-collapse` route: open by default, collapsed by the toggle, `aria-expanded=false`.
- **Image** `piq/webapi:3.3.50`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **802 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **184 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **17 routes / 113 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **16 routes / 110 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **15 routes / 85 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.50`, `sha256:799396a7…`, **158 259 824 B** |

The dashboard screenshot with a collapsed zone is at `artifacts/render-check/light/dashboard-collapse.png` (git-ignored).

## Residual

- **The collapsed state is per browser**: clearing site data reopens everything (the least surprising default).
- **Renaming a section forgets its collapse**, because the state is keyed by title.
- **Next waves (seeded)**: `docs/handoff/Wave-3-40-Kickoff.md` (the per-opportunity catalog viewer, `DEC-164`) and
  `docs/handoff/Wave-3-41-Kickoff.md` (the admin-wide catalog with delete, `DEC-165`) — the lead's "then do 2 and 3".
