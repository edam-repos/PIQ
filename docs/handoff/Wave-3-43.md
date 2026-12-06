# Wave Handoff Record · `WAVE-3.42` follow-up / `WAVE-3.43` — The Fix That Reached the Browser

**Session**: `Stage-3-Wave-3.43` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## The report, second time

The lead: *"the button to collapse is still on the same place and still not working. let me know why you didn't fix this?"*

## The honest answer

The code was fixed, the image was built, the container was recreated, and the **served** files contained the fix. What was not fixed was
**delivery to the browser**. Two facts made the fix invisible in the lead's tab:

1. **No cache directive.** `UseStaticFiles` sent no `Cache-Control`, and the bundle's assets are unversioned (`css/app.css`,
   `js/piq-collapse.js`, `dotnet.wasm`), so a browser applied heuristic caching and could keep the previous build across a reload.
2. **A Blazor WebAssembly tab keeps the JS module it loaded until the page itself is reloaded.** In-app navigation and a warm tab run the
   old module whatever the server now serves.

And the reason I did not catch it: **my verification used a fresh browser context** (the render check), which exercises the new code and
never the reader's warm tab. I checked the deployment and reported success as if it were the reader's experience. That is the miss.

## What changed

- **`src/PIQ.WebAPI/ClientHosting/ClientBundleHosting.cs`** — `OnPrepareResponse` sets `Cache-Control: no-cache, must-revalidate` on every
  static response; the ETag keeps revalidation a 304. Verified on the running host: the shell, `css/app.css` and `js/piq-collapse.js` all
  answer the header.
- **Image** `piq/webapi:3.3.56`; container recreated.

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
| Image | `piq/webapi:3.3.56`, `sha256:7083657c…` |

## What the reader must do once

**Close the tab and open http://localhost:5100 again** (or press `Ctrl+F5`). In-app navigation will not pick up a new module.

## Residual

- **The assets remain unversioned**; cache-busting by query string is the alternative if a future host wants long-lived caching.
- **The render check cannot prove a warm browser**: it starts clean by design. The header is the durable guarantee that a reload reaches
  the server, and the record says so.
