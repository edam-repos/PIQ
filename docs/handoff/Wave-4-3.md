# Wave Handoff Record · `WAVE-4.3` — The Assumptions Are Authored and Versioned

**Session**: `Stage-4-Wave-4.3` · **Date**: 2026-12-13 · **Status**: `DONE` · **Tier**: `Significant` · **Decision**:
`DEC-179`

## The gate this wave opened

`WAVE-4.3` is the gate on the whole valuation chain. `WAVE-4.1` and `WAVE-4.2` made the platform *derive* market
capitalisation, enterprise value and EBITDA from recorded facts; `WAVE-4.5`–`WAVE-4.12` need the **authored** parameters
that no provider supplies. Until this wave landed, DCF, DDM and the asset floor had every input except the ones only the
analyst can give, so they stayed honestly absent. The previous session closed `WAVE-4.17` and could not carry a
`Significant` wave (`AGENTS.md` §7), so the kickoff brief was the seed.

## What changed

- **One aggregate, three tables** — `ValuationAssumptionSet`, `ValuationScenario` (one row per `Bear`/`Base`/`Bull`, kind
  stored as its name) and `ValuationPeerReference`. Migration `20261213202757_WAVE43_ValuationAssumptions`.
- **Versioning is the database's rule, not the service's memory** — `(OpportunityId, Version)` unique, and a **filtered**
  unique index on `OpportunityId` where `SupersededAt IS NULL`. A replacement inserts version `N+1` and stamps the previous
  row's `SupersededAt`/`SupersededBy`; nothing edits and nothing deletes; `GET …?version=N` serves any recorded version.
- **`ValuationAssumptionRules` is a pure validator** in `src/PIQ.Domain/Analytics/` — every blank parameter refused by its
  own path, the probabilities and the weights each summing to 1 within `MoifWeightSet.SumTolerance` (0.0001), `r > g_term`,
  the horizon band 1–15, the margin in `[0, 1)`, and the peer references' source, date, metric and multiple. The API, the
  service and the tests cannot disagree because they call the same function.
- **Two routes** under `/api/opportunities/{id}/valuation/assumptions`: `GET` (`Opportunity.Read`, serving the current set,
  every version's audit line, and a **named absence** when nothing is recorded) and `POST` (`Thesis.Modify`, 201 with the
  new version, 400 as a `ValidationProblem` keyed by parameter, 403/401, 404 for an unknown opportunity). No provider is
  called and no new capability was added (`D6`).
- **The authored peer set is part of the version** (`WI-0261`): a changed peer list is a new version, the cohort read takes
  it when it exists and **says which basis it used**, and its medians are **one per metric**, so a P/FFO cohort is never
  averaged with a P/E one.
- **The client binds the read** (`ValuationAssumptionContracts.cs`); no screen binds it yet, so no client method was added
  (`DEC-108`'s precedent — the surface is `WAVE-4.7`).
- Image `piq/webapi:3.3.86` (id `sha256:4e55272e…`, **158 640 228 B**), which the hosted group runs:
  `compose.hosted.yaml` moved from `3.3.85` to `3.3.86`.

## Probe (live, on the hosted store)

| Step | Result |
| :--- | :--- |
| `POST` v1 on `AAPL` | **201** · `version=1` · author *Development Portfolio Manager* · fingerprint `68a54ee1…` · 3 scenarios · 3 peers |
| `POST` v2 (margin 0.25, intangibles 125 000 000) | **201** · `version=2` · fingerprint `febfee57…` |
| `GET` current | `version=2` · **2** versions · `SupersededBy=Development Portfolio Manager` |
| `GET ?version=1` | `version=1` · `margin=0.2` · its original reason — superseded, still readable |
| probabilities 0.25/0.60/0.25 | **400** · `probabilities` · *"The three probabilities sum to 1.100000, not 1 (the tolerance is 0.000100)."* |
| body without `preferredEquity` | **400** · `preferredEquity` · *"…an absent term and a stated zero are different claims."* |
| terminal growth raised to the base discount rate | **400** · `scenarios[Base].discountRate` · names **0.100000** against **0.100000** |
| the same authoring as `analyst` | **403** (read **200**) |
| `GET …/valuation/cohort` | basis *"…assumption set version 4 (Development Portfolio Manager, 2026-12-13) … The tracked cohort was not used"* · **P/E median 22.5**, n = 3, 18.00 – 31.25 · the WING caveat verbatim · tracked `pe` *not assessable* with its reason |
| a second probe run (v3/v4) | v3 carries **v1's fingerprint**: the fingerprint names the content, not the version |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **952 passed / 0 failed** (904 before; 45 rules + 3 contract facts) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **213 passed / 0 failed** (207 before; 6 route facts) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **20 routes / 135 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| `dotnet ef database update` (host instance) | **13** migrations, **53** tables (was 12 / 50) |
| `dotnet ef database update` (hosted store, `localhost:1435`) | **13** migrations, **53** tables |
| Image | `piq/webapi:3.3.86`, `sha256:4e55272e…`, **158 640 228 B** |

**The kickoff's migration count was one ahead.** It said "13 today; a new one is 14". Both stores held **12**
(`__EFMigrationsHistory`: 12 rows; `sys.tables`: 50) and `dotnet ef migrations list --no-build` reported no pending
migration. The new one is the **13th**. The record was corrected in the wave section, in `DEC-179` and here rather than
inherited; `DEC-178`'s "migration 13" line was the origin of the drift.

## Residual

* **No screen binds the set** — `WAVE-4.7` (`WI-0251`). The read and the write are API-only, which is why no client method
  was added.
* **Nothing computes a value yet** — `WAVE-4.4` (`WI-0245`…`WI-0247`) computes the four methods, `WAVE-4.5` composes them.
  This wave records the inputs and proves their refusals.
* **No listing of every version's numbers in one answer** — `?version=N` serves one at a time; nothing has needed more, and
  an assessment records the version it used.
* **The hosted store now carries four authored `AAPL` versions** from the probe, beside the `SMOKE-ZZ` fixture.
  `docker compose -f compose.hosted.yaml down -v` destroys them; they are evidence, not data.
* **The depositary ratio is still configuration** (`WI-0278`); a set cannot state one.

## Next

`Session: Stage-4-Wave-4.4` — `WAVE-4.4`, `WI-0245`…`WI-0247` (the four methods, each computing or naming its absence, DCF
with the measured sensitivity grid). The composite (`WAVE-4.5`) is unblocked because a set now exists to compute with. Seed:
`docs/handoff/Wave-4-4-Kickoff.md`.
