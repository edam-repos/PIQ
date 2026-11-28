# Wave Handoff Record · `WAVE-3.10` — The Detail Page and the Diagnostics Panel

**Session**: `Stage-3-Wave-3.10` (single wave) · **Date**: 2026-11-28 · **Status**: `DONE`

## Scope

Clicking `SMOKE-ZZ` answered *"The platform's answer was not JSON this client understands (DeserializeUnableToConvertValue
… Path: $.industry …)"*. The route returns a **detail envelope** — `summary`, `company`, `industry` (an object),
`metrics`, `market`, `recentFinancials` — and the client bound that envelope as an `OpportunitySummary`, whose `industry`
is a string. The object could not become a string, so the page showed the serializer's message instead of the
opportunity. The failure also had nowhere to be seen: it appeared only on the page that happened to catch it.

The lead asked for an expandable diagnostics panel that stays collapsed until an issue is found, gathering failures as
they happen — `../Edam`'s WinUI `DiagnosticsLogControl` was the reference.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0178` | The detail read binds the envelope it is answered with | `DONE` |
| `WI-0179` | A diagnostics sink and a panel that stays collapsed until something is wrong | `DONE` |

## What changed

- **`src/PIQ.Client.Shared/OpportunityContracts.cs`** — `OpportunityDetail(OpportunitySummary Summary)` mirrors the block
  the page renders; the serializer ignores the members it does not declare.
- **`src/PIQ.Client.Shared/PiqApiClient.cs`** — `GetOpportunityAsync` reads `OpportunityDetail` and returns
  `body.Summary`, so its signature and every page stay as they were; and `SendAsync` reports every failure into the sink
  (network/5xx as `Error`, a 4xx refusal as `Warning`, an unreadable payload as `Error` with the serializer's message).
- **`src/PIQ.Client.Shared/PiqDiagnostics.cs`** (new) — the sink: 200 entries, newest first, severity/source/message/
  detail, error and warning counters, `Changed`, `Clear`; no payload and no credential.
- **`src/PIQ.Client.Wasm/Components/PiqDiagnosticsPanel.razor`** (new) — a thin bar with a severity dot and the counts,
  collapsed by default, expanding itself when the issue count grows, with *Copy* and *Clear*.
- **`src/PIQ.Client.Wasm/wwwroot/js/piq-diagnostics.js`** (new) — the browser bridge: `error` and
  `unhandledrejection` forwarded to `[JSInvokable] ReportBrowserIssue`, removed on disposal; clipboard write for *Copy*.
- **`src/PIQ.Client.Wasm/Layout/PiqMainLayout.razor`**, **`app.css`**, **`Program.cs`** — the panel is part of the shell,
  styled from the palette, and the sink is registered.
- **`tests/PIQ.UnitTests/Client/PiqDiagnosticsTests.cs`** (new) — **6 facts**: the envelope binds, the old read throws,
  newest-first counters, the bound and its counters, blank naming plus clear, and the panel's collapsed default.
- **`tools/Invoke-HostedSmokeTest.ps1`** — a claim for the bridge asset (**14 claims**).

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **662 passed / 0 failed** (656 + 6) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.6`, `sha256:184ecc44…`, **344 files** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.10`.

## Residual

- **The panel's rendering is not observed here** (`DEC-091`, `WI-0096`); its default, its expansion rule, its
  subscription and its disposal are pinned, and its data is a unit-tested sink.
- **Nothing leaves the browser.** A diagnostic *upload* would be its own decision with its own consent question.
- **Pre-boot errors are not captured**: the browser bridge attaches when the shell renders.
- **The detail page renders the summary block only** — company, industry, metrics and history are served and unbound.

## Next

No wave is defined ahead. The deferral register (`Programme-Close.md` §3) stands; the next session needs a Level-1
decision (`DEC-126` §5).
