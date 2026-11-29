# Wave Handoff Record · `WAVE-3.15` — The Right Dock, the User Menu, and a Scoped Agent Control

**Session**: `Stage-3-Wave-3.15` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

Three directions from the human lead, two of them repeated: *dock the diagnostics panel to the window's right side and
take it out of the drawer*; *a user button at the far right, sign-in/out inside it, the account as one short word*; and
*the Agent Reasoning button is fine but does not apply to every area the tray selects*.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0187` | The diagnostics panel docks to the right edge of the window, and leaves the drawer | `DONE` |
| `WI-0188` | The top bar ends in a compact user menu with a one-word account | `DONE` |
| `WI-0189` | The agent-reasoning control follows the selection | `DONE` |

## What changed

- **`src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor.css`** — `main.piq-main` is a **row**: the scrolling page left, the
  diagnostics panel right, full height.
- **`src/PIQ.Client.Wasm/Components/PiqDiagnosticsPanel.razor`** — collapsed it renders a **rail** (severity dot,
  vertical Diagnostics label, counts, chevron); expanded it renders the header (title, counts, Hide, Copy, Clear) and the
  scrollable entries or the empty state. Still driven by the shared `PiqDiagnosticsView`.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — `.piq-diagnostics` becomes a full-height right dock (`2.75rem` rail,
  `min(24rem, 40vw)` open, `border-left`, no margin, no position); the list scrolls in the column; the user menu styles;
  the drawer's diagnostics badge styles are removed and Settings takes the bottom pin again.
- **`src/PIQ.Client.Wasm/Shared/PiqNavDrawer.razor`** — the Diagnostics entry is withdrawn; the drawer is the four pages
  and Settings again.
- **`src/PIQ.Client.Shared/PiqDisplayName.cs`** (new) — the one-word label (`Development Analyst` → Analyst, …).
- **`src/PIQ.Client.Wasm/Shared/PiqTopAppBar.razor`** — the far-right control is the compact user menu (short word, full
  name, capability count, Sign out inside; Sign in link when signed out; Escape/backdrop/focus); the agent button is
  disabled unless an opportunity is selected, with a title that says so.
- **`tests/PIQ.UnitTests/Client/`** — `PiqDisplayNameTests` (7 theory cases), the right-dock and rail facts replacing the
  bottom-dock and drawer facts, the user-menu fact, and the session test adjusted to the new repaint shape.
- **`tools/Invoke-ClientRenderCheck.ps1`** — the shell asserts `right|full-height|static`, no drawer diagnostics entry,
  the disabled agent control and the one-word account; the diagnostics route opens the panel from the rail — **8 routes /
  39 assertions** per theme.
- **`compose.hosted.yaml`** — the deployment check runs image `piq/webapi:3.3.13`.
- **Documentation** — `DEC-138`, `DEC-139`, `DEC-140`, the `WAVE-3.15` backlog section, this record and the validation
  section.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **682 passed / 0 failed** (674 + 8 cases) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **8 routes / 39 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **8 routes / 39 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.13`, `sha256:a9f4d593…`, **158 069 061 B**, **347 files** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.15`.

## Residual

- **The rail costs 44 pixels permanently**, and the open panel takes up to 40% of the width; a width breakpoint for very
  narrow windows is the next refinement if it bites.
- **No keyboard shortcut** focuses the panel; it is reachable by tabbing.
- **The signed-out user control is a source fact**, not a rendered observation (the render check runs signed in).
- **`WI-0182` (add an opportunity) remains `PROPOSED`** with its plan; it is the recommended next wave.

## Next

No wave is defined ahead: the programme remains closed (`DEC-126`), and a next session needs its own Level-1 `DEC-`.
The seed is `docs/handoff/UI-Session-2-Kickoff.md`; the recommended next scope is `WI-0182` (add a stock symbol to track)
with `WI-0112` (thesis authoring) as the alternative.
