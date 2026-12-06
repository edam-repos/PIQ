# Wave Handoff Record · `WAVE-3.35` — A Guard the Probe Can See

**Session**: `Stage-3-Wave-3.35` (single wave) · **Date**: 2026-12-06 · **Status**: `IN PROGRESS`

## Scope

`WAVE-3.34` falsified the Hangfire-attribute guard. This wave replaces it with a mechanism the probe can verify — a SQL Server
application lock per job — and reports honestly that the **end-to-end path is still not proven**.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0217` | A replica guard: a database application lock, with the end-to-end path still unproven | `IN PROGRESS` |

## What was built

- **`src/PIQ.Domain/Interfaces/ISchedulerJobLock.cs`** — the cross-process lock contract.
- **`src/PIQ.Infrastructure/Persistence/SqlServerSchedulerJobLock.cs`** — `sp_getapplock` (exclusive, session-scoped, timeout 0) named
  `piq-scheduler:{jobId}`, held on an open connection for the run; the return code is read as a **value** so a defaulted parameter
  cannot make the guard fail open; released on dispose.
- **`src/PIQ.Application/Scheduling/SchedulerJobGuard.cs`** — runs the job only if the lock is won, else returns the empty result with
  *"Another replica is running '…'; this replica skipped its run."*
- **`PiqScheduledJobs`** — all seven entry points route through the guard; `ISchedulerJobLock` and `SchedulerJobGuard` registered.
- **Tests** — `SchedulerJobGuardTests` (2), `SchedulerJobLockTests` (1, against the real system of record).
- **Image** `piq/webapi:3.3.43`.

## What is proven, and what is not

| | |
| :--- | :--- |
| **Proven** | a second acquisition of one job name is refused while the first is held, and granted again after release; a losing replica does no work and says so |
| **Not proven** | that the deployed entry point enters the guard: two triggers on two replicas still overlapped (`10006` 11:55:20.380–11:55:24.287; `10007` 11:55:20.670–11:55:28.317) and **neither replica logged the skip line** |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **796 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **179 passed / 0 failed** |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.43`, `sha256:8fd36533…`, **158 244 754 B** |

The host was restored to **one replica with the scheduler off**.

## Residual (the open finding)

- **Why no skip line appeared** is unanswered. Next diagnostic: a log line at the start of the guarded path (does the guard run?), and
  the executing `ServerId` from the succeeded state (which replica ran which job).
- **Do not run two replicas with the scheduler enabled** until that is answered.
- **The purge** (`WI-0196`, `DEC-153`) keeps its seed at `docs/handoff/Wave-3-36-Kickoff.md`.
