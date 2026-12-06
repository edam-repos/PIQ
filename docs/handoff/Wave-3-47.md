# Wave Handoff Record · `WAVE-3.47` — Every Panel in the Chain

**Session**: `Stage-3-Wave-3.47` (correction) · **Date**: 2026-12-06 · **Status**: `DONE`

## The correction

The lead: *"not what I expected since the parent form or panel contains the inner panel that contains the table, you did follow the
instructions on the wrong panel so is on the panel that is contained in the main form/panel."*

`WAVE-3.46` marked the **section** holding the table. That section was already full width; the **inner panel** that actually held the table
stayed narrow — so the change was invisible. The fix now walks **up** from the table's wrap to the page content and marks **every** panel and
zone on the way.

## What changed

- **`piq-collapse.js`** — `markLongTables()` clears `piq-long-table` from everything, then for each overflowing table walks the ancestor chain
  (`.piq-table-wrap` → … → `.piq-content`) adding the class to every `.piq-panel`/`.piq-zone`.
- **CSS** — a marked panel takes `width: 100%`, `max-width: none`, no side margins and `grid-column: 1 / -1`; the table stays
  `table-layout: fixed`, `width: 100%`, with wrapping cells.
- **Instrument** — `screening-wide-table` now also asserts **`stretched`**: every panel between the table and the page is within 0–1 px of its
  parent's width.
- **Image** `piq/webapi:3.3.61`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **805 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 125 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **19 routes / 119 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **18 routes / 93 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.61`, `sha256:3a68d55f…` |

## Residual

- **The stretch stops at `.piq-content`**, so the shell's own columns are respected.
- **A control inside a cell keeps its width**: a table with buttons may still need a small horizontal scroll.
- **Build marker `3.3.61`** — reload once and compare Settings → About.
- **Nothing else is open.**
