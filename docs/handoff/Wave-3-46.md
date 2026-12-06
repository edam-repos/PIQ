# Wave Handoff Record · `WAVE-3.46` — The Table That Outgrew Its Panel

**Session**: `Stage-3-Wave-3.46` (presentation fix) · **Date**: 2026-12-06 · **Status**: `DONE`

## The report

The lead: *"there are a few panels that have long tables but the width is fixed, make sure that the panel uses the parent panel full width as
possible with a margin with same width as left table margin. This should only be applied to those panels with 'long' tables."*

## What was measured

On `/workbench/screening`, panel *"1 Recorded opportunities"*: parent **899 px**, panel **899 px**, table wrap **862 px**, table **2030 px**.
The panel was already full width — the *table* was not: every cell was `nowrap`, so it stood at 2030 px and scrolled horizontally, which reads
as "fixed width".

## The fix

- **`markLongTables()`** in `piq-collapse.js`: a section whose table exceeds its wrap by more than 8 px gets `piq-long-table`. Only
  overflowing tables are marked, so compact tables keep their look.
- **CSS** for that class: `grid-column: 1 / -1` (full width of the parent grid), the table at `width: 100%` with `table-layout: fixed`, and
  cells that wrap (`white-space: normal`, `overflow-wrap: anywhere`). The panel's own padding is the margin on both sides.

Result on the same page: table **860 px**, wrap **862 px**, panel **899 px** of a **899 px** parent.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **805 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 124 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **19 routes / 118 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **18 routes / 92 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.60`, `sha256:2dfc0e62…` |

## Residual

- **A control inside a cell keeps its width**: the screening table still needs ~94 px of horizontal scroll for its own buttons, while the
  panel is full width and the text wraps.
- **The build marker is `3.3.60`**: reload the page once and compare **Settings → About → Bundle build**.
- **Nothing else is open.**
