# Wave Handoff Record · `WAVE-3.23` — The Whole Request Line

**Session**: `Stage-3-Wave-3.23` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

The lead read the grouped trace and asked that the line below an API entry be the *whole* request — "the whole `GET ... +
URI`" — and that "the whole URI with query parameters keys and values" appear there. WAVE-3.22/3.22-refinement had put the
path-only route on its own row and the method on the first line, and `DEC-145` point 4 deliberately kept query values out of
the panel. This wave moves the whole request line (method, path and query) to the second row, leaves the outcome on the
first, and **supersedes `DEC-145` point 4 for that line** on the lead's direction. No route, schema, storage key or package
changed.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0199` | A diagnostic call shows its whole request line, query keys and values included | `DONE` |

## What changed

- **`src/PIQ.Client.Shared/PiqDiagnostics.cs`** — `PiqDiagnosticEntry.Route` became **`Request`**, carrying `METHOD
  path?query`; `Report`/`Trace`/`TraceVerbose` take `request`; the message doc now says what it holds (status and elapsed).
- **`src/PIQ.Client.Shared/PiqApiClient.cs`** — `RequestLine(request)` builds `$"{request.Method} {PathAndQuery}"` (query
  included, so `PathAndQuery` is no longer forbidden), and every message loses the method: `answered 200 in 41 ms`,
  `could not be reached after 12 ms`, `… with no body`, `… with JSON this client could not read`. The comment records that no
  credential travels in a URI.
- **`src/PIQ.Client.Wasm/Components/PiqDiagnosticsEntryView.razor`** — `.piq-diagnostics-request` (was `.piq-diagnostics-route`)
  renders the whole request line on its own row.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — the same rule, renamed; still `grid-column: 1 / -1`, monospace, wrapping.
- **`src/PIQ.Client.Shared/PiqDiagnosticsText.cs`** — the copied entry prints the whole request line on its own row.
- **Tests** — `PiqApiClientTests` (the request line carries `?skip=0&take=25`, the memory search carries
  `?q=covered%20call&take=20`, no credential), `PiqDiagnosticActivityTests` (request field), `PiqDiagnosticsTextTests`
  (three-line entry, request line beneath the message), `PiqDiagnosticsGroupContractTests` and `PiqTraceContractTests` (the
  boundary passes `request: RequestLine(request)`, `PathAndQuery` is expected).
- **`tools/Invoke-ClientRenderCheck.ps1`** — the group's request line must be `GET /api/opportunities?skip=0&take=50`; no
  message may carry a method or a path (`request-separate`); the row must be `below|1|-1|method`.
- **`compose.hosted.yaml`**, **`tools/Build-PiqImage.ps1`** — image `piq/webapi:3.3.23`.
- **Documentation** — `DEC-149` accepted, with the amendment written into `DEC-145` point 4 and `DEC-147` point 5; the
  `WAVE-3.23` backlog section with its master-table row; this record; the validation section; the purge seed renumbered to
  `WAVE-3.24`/`DEC-150` because this wave took the number.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **748 passed / 0 failed** (the facts reworded, no new item) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **13 routes / 89 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm -Theme dark` | **13 routes / 89 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **11 routes / 69 assertions**, exit 0 — archive routes skipped by name |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.23`, `sha256:7e147a88…`, **158 120 278 B**, **350 files** |

**Render evidence, in the recorded output:** the archive group's header reads `Archive SMOKE-ZZ · 2 calls · 37 ms · no
issues`; its first request line is **`GET /api/opportunities?skip=0&take=50`**, on the row below the message
(`below|1|-1|method`); `request-separate` proves no message line repeats the method or the URI; the group's Copy still
reports **copied**.

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.23`.

## Residual

- **The query is visible.** A memory-search phrase or an identifier now appears in the panel and in a copied report. That is
  the lead's direction (`DEC-149` point 2); the exposure is bounded by the sink — page memory, no telemetry, nothing leaves
  the browser.
- **The request line is what the client sent**, so a redirect or retry appears as the call it made, not as the server's
  final URL.
- **No body, header or credential is traced**; the tokens are headers and never enter a URI.
- **`DEC-145` point 4 now stands only for what it did not name**: bodies, headers, tokens and session secrets. Its ban on
  query values is superseded for the request line.
- **No new storage key, no server change, no package.**

## Next

`WI-0196` (purge) remains `PROPOSED` — destructive, administrator-only, two waves, and it needs its own `DEC-150`
(seed: `docs/handoff/Wave-3-27-Kickoff.md`); `WI-0112` (the thesis write path) is the non-destructive alternative.
