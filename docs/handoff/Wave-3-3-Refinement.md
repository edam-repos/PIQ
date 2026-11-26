# Wave Handoff Record · `WAVE-3.3-Refinement` — the client in the container

**Session**: `Stage-3-Wave-3.3-Refinement` (refinement of `WAVE-3.3`) · **Date**: 2026-11-26 · **Status**: `DONE`

## Scope

`WAVE-3.3` closed with the container running the **API only**. The human lead looked at it, saw the WebAssembly
application was not there, and directed the correction; `DEC-123` records that direction and the reason the gap
existed — the option offered at the wave's open never mentioned the client, and the kickoff's "the WASM payload it
serves" assumed a host that did not exist. Because a closed wave cannot be re-opened (`AGENTS.md` §7), the correction
is a session of its own, opened with its own item block from `WI-0161`.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0161` | The host serves the bundle — static files, the SPA fallback, the named absence | `DONE` |
| `WI-0162` | The bundle's address is the origin that served it | `DONE` |
| `WI-0163` | The image carries both publishes | `DONE` |
| `WI-0164` | The refined deployment check and its record | `DONE` |

## What changed

- **`src/PIQ.WebAPI/ClientHosting/ClientBundleHosting.cs`** — `UsePiqClientBundle()` registers default documents and
  static files **before** the application-token checkpoint; `MapPiqClientFallback()` answers a navigation path with
  `index.html` and a path under `/api` (or `/hangfire`) with a problem-document 404; `CountBundleFiles` lets startup
  report a present or absent bundle (`DEC-124`).
- **`src/PIQ.WebAPI/Program.cs`** — the two calls in pipeline order, the fallback mapped last, and one startup line
  naming the bundle and its file count.
- **`src/PIQ.Client.Wasm/Program.cs`** — a relative `PiqApi:BaseAddress` now resolves against the document base, so one
  bundle works from a separate API origin (development) or from the origin that served it (the image).
- **`tools/Build-PiqImage.ps1`** — publishes **both** projects, stages the client under `wwwroot`, rewrites the staged
  `appsettings.json` to `{"PiqApi":{"BaseAddress":"/"}}`, prints both counts, and builds the image from the staging
  directory.
- **`tools/Invoke-HostedSmokeTest.ps1`** — three new claims: the shell at `/`, a deep link through the fallback, and a
  JSON 404 under `/api`.
- **`tests/PIQ.IntegrationTests/Security/ClientBundleHostingTests.cs`** — **6 new facts** across two hosts (bundle
  present and bundle absent).
- **`deploy/Dockerfile`**, **`compose.hosted.yaml`**, **`docs/architecture/PIQ-04-Container-Environment.md`** —
  comments and §8 now describe the bundle and the two new facts.
- **Records** — `DEC-123`, `DEC-124`, the backlog section with `WI-0161` … `WI-0164`, `WI-0159` closed, the session
  row, this closure and the validation section.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **639 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **152 passed / 0 failed** (146 + 6 new) |
| `pwsh -File tools/Build-PiqImage.ps1` | **103 API + 232 client files** staged; image `piq/webapi:3.3.0`, **335 files**, **157 973 174 B**, id `sha256:0ee9d3c4…` |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **9 claims**: `/health` 200 · tokenless 401 · `/` 200 `text/html` · `/dashboard/{id}` 200 · `/api/does-not-exist` 404 JSON · analyst 403 · token 200 · seed 0 · pm read 200 — twice |
| Secret scan over the staged output | **335 files × 8 credential values → 0 hits** |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.3-Refinement`.

## Residual (reported, not changed)

- **No browser claim.** The evidence is HTTP — status, content type, body. Rendering is still not a fact this
  repository accepts (`DEC-091`).
- **One origin only.** A CDN or a separate static host would reintroduce an origin boundary and needs its own
  decision; `DEC-124` is the single-origin record and `DEC-083` still forbids a CDN.
- **`WI-0097` is still open.** A deployed browser cannot hold the application token; this session served the client
  but did not change how it authenticates.
- **The cloud arm is still `PROPOSED`** (`WI-0158`), as is one scheduler across replicas (`WI-0160`).
- **The image is local, unhardened and unpushed.** Registry, scanning policy, ingress and TLS remain `WI-0158`.

## Next

Still the same answer as after `WAVE-3.3`: **the roadmap is exhausted.** There is no Stage 4 and no `WAVE-3.4`, so the
next session needs a Level-1 decision — a new stage, another `-Refinement`, or a carry-over — recorded as its own
`DEC-`. `docs/handoff/Post-Stage-3-Decision.md` states the options and what each would need to open.
