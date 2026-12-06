# Wave Handoff Record · `WAVE-3.42` — The Collapse Control and the Tables

**Session**: `Stage-3-Wave-3.42` (defect fixes) · **Date**: 2026-12-06 · **Status**: `DONE`

## The report

The lead: *"the button to expand or contract each panel is not working, it should be shown as a button but as an icon that should be placed
in the far right relative to the right edge on the same line as the panel top title nowhere else. Also after these last updates the styling
of most of the tables was lost, fix all styling of all tabulations."*

## What was wrong

- **The control**: the first version appended the button inside each section's header and bound a listener to that node. A Blazor re-render
  can replace the header's children, leaving a button that looked right and did nothing; on panels without a header it landed in the
  section's flow, away from the title.
- **The tables**: the artifact and catalog tables introduced in `WAVE-3.40`/`3.41` carried only their own class, and a rewrite of the CSS tail
  dropped the shared rules they relied on (including the purge icon, preview and quiet-button styles appended in the same period).

## What changed

- **`wwwroot/js/piq-collapse.js`** — rewritten: **one delegated `document` click listener** (a re-render cannot orphan it), the toggle is a
  child of the section (not the header), state remembered per identity and page, `expandAll` kept for print/export, and the enhancement
  re-applied on mutations.
- **`wwwroot/css/app.css`** — the section is the positioning context and the toggle is pinned to its **top-right corner** (`top/right`),
  which is the title's line for both a zone and a panel; the shared table block now styles `.piq-table`, `.piq-artifact-table` **and any
  table inside a panel** identically; the dropped styles (`.piq-icon-danger`, `.piq-purge-heading`, `.piq-artifact-preview*`,
  `.piq-button-quiet`, `.piq-artifact-actions`) are restored; the brace count is balanced.
- **`OpportunityDetail.razor` / `Catalog.razor`** — both tables sit in a `.piq-table-wrap` and carry `piq-table`, with the `<thead>` restored.
- **`tools/Invoke-ClientRenderCheck.ps1`** — geometric placement assertion, a click that must collapse and hide the body, `aria-expanded`, and
  computed-style assertions for the table header and cells.
- **Image** `piq/webapi:3.3.55`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **805 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **18 routes / 120 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **17 routes / 114 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **16 routes / 88 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.55`, `sha256:d9fddf6a…` |

## Residual

- **The placement is asserted geometrically**, not aesthetically: the control is within 28 px of the right edge and of the title line.
- **Sections without an `h2` are not enhanced** — a nameless control is worse than none.
- **A browser that refuses storage** still gets the toggle; it simply does not remember the state.
- **Nothing is open**; this wave closed the report and nothing else.
