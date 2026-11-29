# Wave Handoff Record · `WAVE-3.13` — The Docked Panel and the Settings Modal

**Session**: `Stage-3-Wave-3.13` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

Two directions from the human lead. First: the diagnostics panel — moved into the flow by `DEC-133` — still read as
floating, because it kept a margin, rounded corners and a maximum width; it had to **dock** to the bottom edge of the
main panel. Second: the client had **no settings surface at all**, and the lead asked for settings/configuration/options
at the **bottom of the left drawer**, opening a **modal**.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0183` | The diagnostics panel docks to the bottom edge of the main panel | `DONE` |
| `WI-0184` | Settings at the bottom of the drawer, in a modal | `DONE` |

## What changed

- **`src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor`** — `main.piq-main` is now two rows: `.piq-main-scroll` (breadcrumbs
  and the page) and the diagnostics panel as its last child; the drawer raises `OnOpenSettings`; the shell owns one
  `settingsOpen` flag and renders `PiqSettingsDialog`.
- **`src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor.css`** — the shell is viewport-height with no page scroll; the main
  panel is a flex column; the page's padding moves to `.piq-main-scroll`, which owns the scroll.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — `.piq-diagnostics` becomes a dock (`flex: 0 0 auto`, `border-top`,
  `border-radius: 0`, no margin, no position); `.piq-nav.is-open` becomes a flex column with `.piq-nav-settings` pinned
  by `margin-top: auto`; `.piq-nav-action` resets the button; the modal styles (`.piq-modal-backdrop`, `.piq-modal`, its
  header, sections, theme choice and fact list) are added; **`--piq-backdrop`** is added to **both** palettes.
- **`src/PIQ.Client.Wasm/Shared/PiqNavDrawer.razor`** — a Settings action after the four links, raising `OnOpenSettings`.
- **`src/PIQ.Client.Wasm/Shared/PiqSettingsDialog.razor`** (new) — the modal: `role="dialog"`, `aria-modal`, Escape,
  backdrop and Close; Appearance (Light/Dark through the existing `piq-theme` key), Session (principal, capabilities,
  expiry, Sign out / Sign in) and About (API origin, client version), plus the statement that host configuration is not
  edited here.
- **`src/PIQ.Client.Wasm/Shared/PiqTopAppBar.razor`** — subscribes to the theme service, so a change made in the modal
  relabels the bar (and the charts repaint) through the same subscription.
- **`tests/PIQ.UnitTests/Client/PiqShellSurfacesTests.cs`** (new) — **2 facts**: the panel is the main column's last row
  and its rule is a dock; Settings is pinned at the drawer's bottom and the dialog is a modal with no storage of its own.
- **`tools/Invoke-ClientRenderCheck.ps1`** — the shell route asserts `docked|full|static`; a new `settings` route opens
  the modal, checks its three sections and changes the theme inside it, then restores and closes — **31 assertions** per
  theme.
- **`compose.hosted.yaml`** — the deployment check runs image `piq/webapi:3.3.11`.
- **Documentation** — `DEC-134`, `DEC-135`, the `WAVE-3.13` backlog section, this record and the validation section.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **672 passed / 0 failed** (670 + 2) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged; no route or schema touched) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **7 routes / 31 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **7 routes / 31 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.11`, `sha256:179cef26…`, **158 064 353 B**, **347 files** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.13`.

## Residual

- **The modal is same-page**: no route, so it cannot be linked to; a settings page would be its own decision.
- **Theme is per browser**, and the client version is the assembly version (`1.0.0.0`) — honest, not a release stamp.
- **The dock reserves height when expanded**, shrinking the scroll area; that is the trade of docking over overlaying.
- **`WI-0182` (add an opportunity) is still `PROPOSED`.** The lead asked for a plan; it is recorded in the item and in
  the answer, and it needs its own Level-1 decision because it is the first client write path and amends `DEC-090`.

## Next

No wave is defined ahead: the programme remains closed (`DEC-126`), and a next session needs its own Level-1 `DEC-`.
The seed is `docs/handoff/UI-Session-2-Kickoff.md`; the plan for symbol onboarding is in `WI-0182`.
