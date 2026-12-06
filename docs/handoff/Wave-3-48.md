# Wave Handoff Record · `WAVE-3.48` — The Measure That Capped the Table

**Session**: `Stage-3-Wave-3.48` (presentation fix) · **Date**: 2026-12-06 · **Status**: `DONE`

## The report

The lead: *"On the 'Screening Workbench' there is a panel titled '1 Recorded Opportunities' what I expect is that this panel do use all
available width since it is not taking the opportunity of the available main panel width, I expect not to be fixed, fix this."*

## The cause

`PiqMainLayout.razor.css` declares `.piq-content { max-width: 78rem }` — a reading measure, 1248 px. At the render check's 1280 px window the
content measured 899 px, so the cap was invisible; on a wider window the panel stopped at the measure and left the rest of the main column
empty. That is the "available width" the lead was describing.

## What changed

- **`piq-collapse.js`** — `markLongTables()` now also toggles **`piq-content-wide`** on `.piq-content` when any table on the page overflows.
- **`app.css`** — `article.piq-content.piq-content-wide { max-width: none }`. The first attempt used `.piq-content:has(.piq-long-table)`,
  which lost to the scoped stylesheet's attribute selector in the check's browser; the class plus an element selector wins everywhere.
- **Instrument** — `screening-wide-table` asserts **`unbounded`** (class present, computed `max-width: none`) beside `marked`, `full-width`
  and `stretched`.
- **Image** `piq/webapi:3.3.63`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **805 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 126 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **19 routes / 120 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **18 routes / 94 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Image | `piq/webapi:3.3.63`, `sha256:69b240c0…` |

## Residual

- **A page of prose keeps its 78rem measure**: the class is only applied when a table overflows.
- **A control inside a cell keeps its width**, so a table with buttons may still scroll slightly.
- **Build marker `3.3.63`** — reload once and compare Settings → About.
- **Nothing else is open.**
