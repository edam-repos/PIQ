# Wave Handoff Record · `WAVE-3.6` — The Served Client Boots

**Session**: `Stage-3-Wave-3.6` (single wave) · **Date**: 2026-11-26 · **Status**: `DONE`

## Scope

The programme closed with the client **served** — HTTP facts, content type, body — and no browser claim (`DEC-091`).
The human lead then opened `http://localhost:5100` and got Blazor's *"An unhandled error has occurred"*. The served
shell was real; the application behind it could not boot, because the static-file middleware skipped the one asset
extension the framework's content-type provider does not know (`icudt_*.dat`), and the request was then refused by the
application-token checkpoint as **401**. A missing asset and a missing credential were indistinguishable.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0169` | The bundle's assets are served whatever their extension, so the runtime can boot | `DONE` |
| `WI-0168` | An unmatched asset path answers 404, not 401 | `DONE` |

## What changed (three lines of pipeline, one provider, two facts)

- **`ClientBundleHosting`** — a `BundleContentTypeProvider` serves every file in the bundle: a known extension keeps its
  real media type, anything else travels as `application/octet-stream`, so nothing is skipped.
- **`Program.cs`** — the bundle is registered **before** `UseRouting`. A catch-all endpoint is selected during routing,
  and the static-file middleware defers to a selected endpoint; registering static files first is what lets the asset
  layer run at all once the fallback pattern covers file-like paths.
- **`MapPiqClientFallback`** — the explicit `{*path}` pattern replaces the default `{*path:nonfile}`, and a file-like
  path with no file answers a problem 404 naming the absence instead of reaching the gateway.
- **`ClientBundleHostingTests`** — **2 new facts**: a `.dat` fixture is served as `application/octet-stream`, and
  `/missing.js` is a 404 problem rather than a 401.
- **`Invoke-HostedSmokeTest.ps1`** — a tenth claim: it reads the first `_framework/*.js` the served shell references
  and fetches it, so a broken asset layer fails the check that previously passed on the shell alone.
- **`piq/webapi:3.3.6`** — the rebuilt artefact (the tag moved with the fix; the previous line remains history).

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **643 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (152 + 2) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **10 claims held**, exit 0 |
| Asset probes, one per extension in the bundle | `.dat`, `.wasm`, `.js`, `.css`, `.json`, `.html`, `.png`, `.br`, `.gz` — **all 200**, no credential |
| `/_framework/icudt_EFIGS.tptq2av103.dat` | **200** `application/octet-stream` (was **401**) |
| `/missing.js` | **404** `application/problem+json` (was **401**) |
| `docker logs piq-hosted-api` after a page load | no `Application token validation failed` for an asset |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.6`.

**Release marker.** `v0.3.1-stage3` is the annotated tag on this wave's commit (`59e7c66`) — the first marker whose tree carries a client that boots.

## Residual

- **No browser assertion.** The boot blocker is fixed and its asset layer is proved file by file, but whether the page
  renders remains `WI-0096`'s question — this wave does not claim it (`DEC-091`).
- **A dotted client route would 404.** The fallback treats a dotted last segment as an asset path; no current route has
  one.
- **The image is still local.** `WI-0158` (cloud arm) and `WI-0097` (browser credential) remain the deferred tracks, as
  `Programme-Close.md` records.

## Next

No wave is defined ahead. The programme stays closed at `v0.3.0-stage3`'s record plus this defect fix, and the next
session still needs its own Level-1 decision (`DEC-126` §5).
