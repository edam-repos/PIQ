# Wave Handoff Record · `WAVE-3.44` — Which Bundle Is This Tab Running

**Session**: `Stage-3-Wave-3.44` (diagnosis) · **Date**: 2026-12-06 · **Status**: `DONE`

## The report

The lead: *"whatever you did is not working; for example in the 'Screening workbench' - '1 Recorded opportunities' panel the icon (not a
button) should had been placed on the same line relative to the far right in the panel … it is not collapsing the panel."*

## What the page really does

A temporary diagnostic route loaded `/workbench/screening` in a **fresh** browser and read the first zone — the very panel named:

```
cls=piq-zone piq-zone-wide; pos=relative; togglePos=absolute; top=9.6px; right=9.6px;
rightGap=11; topGap=11; title=Recorded opportunities
after click: state=true; aria=false; children=HEADER:37,DIV:0,BUTTON:0,P:0,DIV:0,P:0
```

So the control is an **icon**, it sits **11 px** from the panel's right edge and **11 px** from the panel's top (the title's own line), and a
click sets `data-piq-collapsed="true"`, flips `aria-expanded` to `false`, and collapses the body children to **0** height. The deployed
bundle behaves exactly as instructed.

The lead's tab was running the **previous bundle**. A Blazor WebAssembly tab keeps the JS module it loaded until the page itself reloads, and
the earlier images served `css/app.css` and `js/piq-collapse.js` **without a cache directive**, so the tab could keep both. `WAVE-3.43`
added the header; `WAVE-3.44` makes the state **readable**.

## What changed

- **`wwwroot/index.html`** — `<html … data-piq-build="3.3.57">` and `css/app.css?v=3.3.57` (a reload cannot reuse a heuristic copy).
- **`PiqSettingsDialog`** — Settings → About now shows **Bundle build**, read from the shell marker.
- **`PiqThemeContractTests`** — asserts the marker and the theme attribute (the old assertion pinned the whole `<html>` tag).
- **Image** `piq/webapi:3.3.57`.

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
| Image | `piq/webapi:3.3.57`, `sha256:46d33e53…` |

## Residual

- **A stale tab cannot be fixed from the server**: the marker makes it visible, not impossible.
- **The verification instrument itself is the blind spot**: the render check starts clean, so it proves the code and never the reader's
  session. The marker is the bridge — the lead reads *Bundle build* and compares it with the image tag.
- **Nothing else is open.**
