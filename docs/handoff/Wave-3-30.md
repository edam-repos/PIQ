# Wave Handoff Record · `WAVE-3.30` — One Scheduler Across Replicas

**Session**: `Stage-3-Wave-3.30` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## Scope

`WI-0160`: Hangfire runs inside the API host, so N replicas could execute the same due recurring job N times — which is why the
hosted group disables the scheduler. `DEC-155` answers it with the scheduler's own coordination: an idempotent registration and
a per-job distributed lock.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0160` | One scheduler in a multi-replica deployment | `DONE` |

## What changed

- **`src/PIQ.WebAPI/Scheduling/PiqScheduledJobs.cs`** (new) — the six methods Hangfire invokes, each annotated
  `[DisableConcurrentExecution(600)]`, delegating to the application's job with its id. This is the only scheduler-aware type.
- **`SchedulingServiceCollectionExtensions`** — the six `AddOrUpdate` registrations target `PiqScheduledJobs` with the same
  ids and crons (hourly market data, hourly news at :15, EOD at 22:30, Monday audit, monthly maintenance, Sunday thesis health).
- **`compose.hosted.yaml`** — `PIQ__Scheduling__Enabled: ${SCHEDULING_ENABLED:-false}`: still off by default, no longer a
  hard-coded "false" that must be edited to run it.
- **Tests** — `SchedulingGuardTests` (2: every entry point guarded; the six ids distinct).
- **Image** `piq/webapi:3.3.37`.
- **Documentation** — `DEC-155`, the `WAVE-3.30` section and master row, this record, the validation section, `WI-0213` logged
  `PROPOSED` (a scheduled refresh that follows the tier cadence), and the purge seed moved to `WAVE-3.31`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **789 passed / 0 failed** (787 + 2) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **176 passed / 0 failed** |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.37`, `sha256:fd18493e…`, **158 216 313 B** |

**Host probe, recorded:** with `SCHEDULING_ENABLED=true` the host logged the scheduler enabled, installed its SQL objects, and
stored all six recurring jobs — the EOD job's hash reading `Cron 30 22 * * *`, `Job {PiqScheduledJobs, RunEndOfDayAsync}`,
`TimeZoneId UTC`, `Queue default`, with a next execution. Recreated without the variable, the host logged the scheduler disabled
again.

## Residual

- **The lock is per job id** — different jobs may run concurrently, by design.
- **A crashed replica holds its lock until the timeout** (600 s); the jobs are idempotent, so a retry is safe.
- **The tier cadence is not yet scheduled** (`WI-0213`, `PROPOSED`): `DEC-154` reports it, nothing acts on it yet.
- **Purge** (`WI-0196`, `DEC-153`) keeps its seed at `docs/handoff/Wave-3-34-Kickoff.md`.
