# Wave Refinement Record · `WAVE-3.37` — The Erasure Act Is an Icon That Expands

**Session**: `Stage-3-Wave-3.37-Refinement` · **Date**: 2026-12-06 · **Status**: `DONE`

## The report

The lead: *"can you put the 'purge' as an icon option that will expand the panel instead of having it always opened?"*

## What changed

- **`src/PIQ.Client.Wasm/Pages/OpportunityDetail.razor`** — the header carries a trash glyph (`data-action="purge-toggle"`,
  `aria-expanded`, `title="Purge this ticker"`) for a principal holding `Administration.Manage`; the panel renders only when expanded
  (`CanPurge && purgeOpen`), with a close control (`data-action="purge-collapse"`), and keeps the typed-ticker confirmation and the
  destructive button inside it.
- **`wwwroot/css/app.css`** — `.piq-icon-button` (square, bordered, hover/focus accent) and `.piq-icon-danger` (red on hover), plus the
  panel heading layout.
- **`tools/Invoke-ClientRenderCheck.ps1`** — a `detail-purge` route that exists only for the **admin** identity: it asserts the panel is
  collapsed, clicks the icon, and asserts the expanded panel carries the destructive action.
- **`OpportunityPurgeTests`** — markup facts for the toggle, the collapsed gating and `aria-expanded`.
- **Image** `piq/webapi:3.3.49`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **799 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **184 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **16 routes / 110 assertions**, exit 0 — the icon expands the panel |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **15 routes / 107 assertions**, exit 0 — no icon, no panel |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **14 routes / 82 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.49`, `sha256:d3cdaa1e…`, **158 255 803 B** |

The screenshot of the expanded panel is at `artifacts/render-check/light/detail-purge.png` (git-ignored, admin identity).

## Residual

- **The icon is unlabelled by design**: `aria-label` and `title` carry the words; the glyph is a trash can, and the panel states what it
  destroys before the destructive button is enabled.
- **Nothing new is open**: `WI-0218` was the last request; the platform is otherwise where `WAVE-3.38` left it.
