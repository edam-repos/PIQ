# Wave Handoff Record · `WAVE-3.19` — A Path to Track a Ticker

**Session**: `Stage-3-Wave-3.19` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

The lead could not find a way to onboard a symbol — the API could read opportunities and nothing else, and the client
could not write at all. This wave adds the one onboarding route and the one client write, through the existing single
ingestion path, and records the lead's request for a diagnostics trace level as its own proposed item.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0193` | An analyst can track a ticker: the onboarding route and the one client write | `DONE` |
| `WI-0194` | A trace level in Settings: failures, workflow or verbose | `PROPOSED` (with `DEC-145` drafted) |

## What changed

- **`src/PIQ.Application/Opportunities/OpportunityOnboardingService.cs`** (new) — normalises the symbol, refuses a
  duplicate before any provider call, resolves the security identity through the configured market-data provider, and
  hands the payload to `ICanonicalIngestionService` with `OpportunityId = Guid.Empty` (create-on-resolve). The actor
  travels as the ingestion job id (`onboarding:{principal}`); a best-effort 90-day bar read follows, and its failure is a
  stated note. `Normalise`/`IsPlausible` are the pure request rules.
- **`src/PIQ.Application/ApplicationServiceCollectionExtensions.cs`** — the service is registered scoped.
- **`src/PIQ.WebAPI/Endpoints/OpportunityEndpoints.cs`** — `POST /api/opportunities` (`Opportunity.Update`): 201, 409 with
  the existing id, 400, 503, 422.
- **`src/PIQ.Client.Shared/PiqOnboardingContracts.cs`** (new) and **`PiqApiClient.AddOpportunityAsync`** — the client's
  one write.
- **`src/PIQ.Client.Wasm/Pages/Opportunities.razor`** — the **Track a new opportunity** form (symbol field, add button,
  refusals as refusals, list refreshed on success) and its styles.
- **`src/PIQ.Client.Wasm/Pages/WorkbenchScreening.razor`** — a signpost to the form, so the screening page answers where
  onboarding begins.
- **`tests/PIQ.UnitTests/Client/OpportunityOnboardingTests.cs`** (new) — **14 cases** for `Normalise` and `IsPlausible`.
- **`tests/PIQ.IntegrationTests/Opportunities/OpportunityOnboardingRouteTests.cs`** (new) — **4 facts**: 401 without the
  application token, 403 as the analyst, 400 for a blank symbol, 409 with the existing identifier for a tracked symbol.
- **`tools/Invoke-ClientRenderCheck.ps1`** — the opportunities route asserts the form, its heading and field, and the
  client-side refusal of an empty symbol; the fixture resolution pins `SMOKE-ZZ` so the chart evidence stays deterministic
  — **8 routes / 47 assertions** per theme.
- **`compose.hosted.yaml`** — the deployment check runs image `piq/webapi:3.3.18`.
- **Documentation** — `DEC-144` (with `DEC-090` amended for the one write), `DEC-145` (proposed, for the trace level), the
  `WAVE-3.19` backlog section, this record and the validation section.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **695 passed / 0 failed** (681 + 14) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **158 passed / 0 failed** (154 + 4) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **8 routes / 47 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Theme dark` | **8 routes / 47 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.18`, `sha256:8a209fc7…`, **158 071 356 B**, **347 files** |

**Host evidence:** `POST /api/opportunities {"symbol":"MSFT"}` → **201**,
`{"outcome":"Created","symbol":"MSFT","barsRecorded":63,"note":"63 recorded sessions were read."}`; the list now reads
`MSFT — Microsoft Corporation / Technology`.

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.19`.

## Residual

- **The 201 path is proved against the running host**, not in the integration suite, which must not depend on the network;
  the four deterministic refusals are in the suite.
- **A host with no market-data provider answers 503** with the named absence.
- **No dedicated audit table**: the actor is in the ingestion job id. A table would be a migration and its own decision.
- **`WI-0194` (the trace level) remains `PROPOSED`** with `DEC-145` drafted — Failures / Workflow / Verbose, stored under
  `piq-trace`. It is the next thing the lead asked for. *(Delivered by `WAVE-3.20` on 2026-11-29.)*

## Next

No wave is defined ahead: the programme remains closed (`DEC-126`), and a next session needs its own Level-1 `DEC-`.
The recommended next scope is `WI-0194` (the trace level), with `WI-0112` (thesis authoring) as the alternative.
