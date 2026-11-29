# Wave Handoff Record · `WAVE-3.18` — The Dock In the Layout

**Session**: `Stage-3-Wave-3.18` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

The lead's requirement was explicit: the diagnostics panel must **not hide or overlap anything**, and it must sit **below
the top banner**. `DEC-142` had anchored it absolutely and compensated with page padding — a reservation that only works
while every other surface cooperates. This wave makes the dock a **column of the workbench**, so it cannot cover the page
by construction.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0192` | The diagnostics dock is an in-flow column and overlaps nothing | `DONE` |

## What changed

- **`src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor`** — the workspace is a row of drawer, page and dock; the shell no
  longer tracks the dock's state (no `has-diagnostics` class, no `PiqDiagnosticsView` subscription) because the width
  change reflows the row.
- **`src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor.css`** — `.piq-main` loses its `padding-right` reservation and the
  open-state rule; `.piq-main-scroll` keeps the page's own scroll.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — `.piq-diagnostics` is `flex: 0 0 auto`, `3rem` closed /
  `min(22rem, 40vw)` open, `border-left`, **no `position`, `z-index` or offsets**.
- **`tests/PIQ.UnitTests/Client/PiqShellSurfacesTests.cs`** — the dock fact asserts the in-flow column and the absence of
  positioning.
- **`tools/Invoke-ClientRenderCheck.ps1`** — the shell asserts `window-right|below-banner|to-bottom|static`; the expand
  step asserts the page's scroll area still ends left of the dock and the dock is still below the banner — **8 routes /
  42 assertions** per theme.
- **`compose.hosted.yaml`** — the deployment check runs image `piq/webapi:3.3.16`.
- **Documentation** — `DEC-143` (with `DEC-142` amended), the `WAVE-3.18` backlog section, this record and the validation
  section.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **681 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **8 routes / 42 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **8 routes / 42 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.16`, `sha256:f16dc76a…`, **158 069 466 B**, **347 files** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.18`.

## Residual

- **The rail reserves 3rem of the workbench width**; open, the page reflows by `min(22rem, 40vw)`.
- **The agent drawer and the settings modal are overlays** and can cover the dock while open; they are transient, and the
  page is never covered by the dock.
- **`WI-0182` (add an opportunity) remains `PROPOSED`** with its plan; it is the recommended next wave.

## Next

No wave is defined ahead: the programme remains closed (`DEC-126`), and a next session needs its own Level-1 `DEC-`.
Seed: `docs/handoff/UI-Session-2-Kickoff.md`; recommended next scope: `WI-0182`.
