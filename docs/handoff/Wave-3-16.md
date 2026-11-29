# Wave Handoff Record · `WAVE-3.16` — The Dock at the Window's Edge

**Session**: `Stage-3-Wave-3.16` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

The direction, repeated: *dock the expandable diagnostics panel to the far right of the browser window*. `DEC-138` had
anchored it to the right edge of the page column — one layout box in from the window and starting below the banner —
which is not the window's edge. `DEC-141` makes it literal.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0190` | The diagnostics dock is fixed to the browser window's right edge | `DONE` |

## What changed

- **`src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor`** — the panel leaves `<main>` and renders beside the workspace; the
  shell injects `PiqDiagnosticsView`, carries `has-diagnostics` / `has-diagnostics-open`, and repaints when the dock
  changes so the reserved width follows.
- **`src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor.css`** — `.piq-shell` reserves `padding-right: 3rem` closed and
  `min(22rem, 40vw)` open; `.piq-main` is a single scrolling column again.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — `.piq-diagnostics` is `position: fixed; top: 0; right: 0; bottom: 0;
  z-index: 25`, `3rem` closed, `min(22rem, 40vw)` open.
- **`tests/PIQ.UnitTests/Client/`** — the far-right fact replaces the in-layout one; the superseded "inside `main`" fact
  is removed.
- **`tools/Invoke-ClientRenderCheck.ps1`** — the shell asserts `window-right|window-height|fixed` and that the user menu
  is not covered; the diagnostics route still opens the panel from the rail — **8 routes / 40 assertions** per theme.
- **`compose.hosted.yaml`** — the deployment check runs image `piq/webapi:3.3.14`.
- **Documentation** — `DEC-141` (with `DEC-138` amended), the `WAVE-3.16` backlog section, this record and the validation
  section.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **681 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **8 routes / 40 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **8 routes / 40 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.14`, `sha256:ecee98a7…`, **158 069 226 B**, **347 files** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.16`.

## Residual

- **The rail reserves 3rem permanently** and the open panel up to 40% of the width.
- **The agent drawer and the settings modal draw above the dock** (`z-index` 30 and 60 against 25), by design.
- **No keyboard shortcut** focuses the dock; it is reachable by tabbing.
- **`WI-0182` (add an opportunity) remains `PROPOSED`** with its plan; it is the recommended next wave.

## Next

No wave is defined ahead: the programme remains closed (`DEC-126`), and a next session needs its own Level-1 `DEC-`.
Seed: `docs/handoff/UI-Session-2-Kickoff.md`; recommended next scope: `WI-0182`.
