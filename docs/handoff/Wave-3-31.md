# Wave Handoff Record · `WAVE-3.31` — The Scheduled Refresh Follows the Tier Cadence

**Session**: `Stage-3-Wave-3.31` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## Scope

`DEC-154` gave the refresh a cadence and a budget; `DEC-155` made the scheduler safe on every replica. Neither made anything
*act*. `WI-0213` closes the loop: one recurring job refreshes every tracked ticker on the cadence the tier prescribes and stops
when the tier's budget is spent. `DEC-156`.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0213` | The scheduled refresh follows the tier's cadence | `DONE` |

## What changed

- **`src/PIQ.Application/Scheduling/TierRefreshScheduling.cs`** (new) — `TrackedTicker`, `ITrackedTickerReader` +
  `TrackedTickerReader` (the archive predicate included), `RefreshCadence.Cron` (day ⇒ `0 6 * * *`, N hours ⇒ `0 */N * * *`,
  M minutes ⇒ `*/M * * * *`, clamped), `TierRefreshBatchResult` and `TierRefreshJob` (refresh each ticker with
  `JobId = "scheduler:tier-refresh"`, ask the policy first, stop at the first refusal, keep going past a provider failure).
- **`PiqRecurringJobIds.TierRefresh`** (`piq-tier-refresh`) and **`PiqScheduledJobs.RunTierRefreshAsync`** (guarded, `DEC-155`).
- **`SchedulingServiceCollectionExtensions`** — registers `TierRefreshJob`, `TrackedTickerReader` and `PiqScheduledJobs` (the job
  types were resolved by Hangfire but never registered — the first enabled probe would have failed on activation), and
  registers the new job with `RefreshCadence.Cron(policy.Cadence)` resolved from a scope.
- **`Program.cs`** — the startup line lists the seventh job.
- **Tests** — `TierRefreshJobTests` (3: cron mapping, fan-out and row sum, budget stop); `SchedulingGuardTests` updated to seven
  entry points.
- **Image** `piq/webapi:3.3.38`.
- **Documentation** — `DEC-156`, the `WAVE-3.31` section and master row, this record, the validation section, and the purge seed
  moved to `WAVE-3.32`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **792 passed / 0 failed** (789 + 3) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **176 passed / 0 failed** |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.38`, `sha256:b8d86ea8…`, **158 229 132 B** |

**Host probes, recorded:**

| Probe | Answer |
| :--- | :--- |
| Scheduler enabled, free tier | startup named seven jobs; `HangFire.Hash` for `piq-tier-refresh` read `Cron 0 6 * * *`, `Job {PiqScheduledJobs, RunTierRefreshAsync}`, with a next execution |
| Same, `REFRESH_SUBSCRIPTION=Professional` | the policy read `tier=Professional, cadenceHours=1` and the job's hash read `Cron 0 */1 * * *` |
| Restored | both variables unset → *"Ingestion scheduler disabled (PIQ:Scheduling:Enabled=false) …"*, free tier again |

## Residual

- **Only where the scheduler runs**: the hosted group keeps the scheduler off and the button as its refresh path.
- **One refresh per ticker per run**, in symbol order; the budget stops the run honestly rather than partially spending it.
- **A provider failure is recorded, not retried** until the next cadence tick.
- **Cadence changes need a restart** (the cron is registered at startup).
- **Purge** (`WI-0196`, `DEC-153`) keeps its seed at `docs/handoff/Wave-3-35-Kickoff.md`.
