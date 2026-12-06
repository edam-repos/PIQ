# Wave Handoff Record · `WAVE-3.45` — The Panel That Could Not Open Again

**Session**: `Stage-3-Wave-3.45` (defect fix) · **Date**: 2026-12-06 · **Status**: `DONE`

## The report

The lead: *"it does close the panel and is relative to the requested position. but when it collapse the panel can't be open again since the
button is not updated as expected … the button don't show any more after panel collapse. fix this."*

## The cause

The toggle is a **direct child of the section** — that is what lets CSS pin it to the section's top-right corner. The collapse rule hides
the section's other children:

```css
section.piq-zone[data-piq-collapsed="true"]  > :not(.piq-zone-header)   { display: none; }
section.piq-panel[data-piq-collapsed="true"] > :not(h2)                  { display: none; }
```

The toggle matched `> :not(.piq-zone-header)` (it is not a header) and `> :not(h2)` (it is a button), so **collapsing a section hid its own
control** and the panel could never be reopened. The control *did* update its chevron, which is exactly why it looked like it was offering to
reopen something it could no longer do.

## The fix

```css
section.piq-zone[data-piq-collapsed="true"]  > :not(.piq-zone-header):not(.piq-collapse-toggle),
section.piq-panel[data-piq-collapsed="true"] > :not(h2):not(.piq-collapse-toggle) { display: none; }

section.piq-zone[data-piq-collapsed="true"]  > .piq-collapse-toggle,
section.piq-panel[data-piq-collapsed="true"] > .piq-collapse-toggle { display: inline-flex; }
```

## The instrument

A `dashboard-reopen` route now collapses the first section, asserts the control is **still visible**, clicks it again, and asserts the
section is open and its body visible. The action records its verdict on `document.body.dataset.piqReopenCheck`, and the assertion reads it —
it reports **`reopenable`**. `CollapsiblePanelsTests` pins both CSS rules, so the exclusion cannot be dropped again.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **805 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **19 routes / 122 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **18 routes / 116 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **17 routes / 90 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.58`, `sha256:9ed1db7c…` |

## Residual

- **The stylesheet is versioned again** (`css/app.css?v=3.3.58`) and the shell's `data-piq-build` is `3.3.58`: reload the page once and the
  control will be there while collapsed.
- **Nothing else is open.**
