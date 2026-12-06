# Wave Handoff Record · `WAVE-3.36` — Measuring the Guard, and Closing `WI-0217`

**Session**: `Stage-3-Wave-3.36` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## Scope

`WAVE-3.35` delivered a database lock but could not show why two replicas both reported it. This wave instrumented the lock and
closed the finding — including a correction of the earlier falsification.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0217` | A replica guard the probe can see | `DONE` |

## What was measured and fixed

- **The lock is now transaction-scoped** (`SqlServerSchedulerJobLock`): `sp_getapplock` with `@LockOwner = 'Transaction'` inside a
  transaction held open for the run, released before the commit. Session-scoped locks were granted to two replicas — that was a real
  defect in the previous implementation.
- **The lock reports its measurement**: full resource name and length, database, session, answer, and the release code.
- **The guard reports its entry**, so "is the guard reached?" is answered by the log rather than inferred.
- **Smallint handling fixed**: `sp_getapplock` and `@@SPID` are `smallint`; the reader converts by value instead of using a typed
  getter (a bug the integration suite caught immediately).
- **The earlier "overlap" is corrected**: Hangfire marks a job `Processing` when a worker picks it up, **before** the filter runs, so
  two Processing windows can overlap while the work is sequential. `DEC-159` and `DEC-155` are corrected in place (`DEC-161`).

## Evidence

| Claim | Evidence |
| :--- | :--- |
| The guard is entered | *"entering the replica guard on this host"* on **both** replicas |
| The lock names one resource | `piq-scheduler:piq-eod-indexing-daily` (36 chars), database **PIQ_SystemOfRecord**, sessions **58** and **59**, each `0 / granted` then `released with 0` |
| Contention is refused | `SchedulerJobLockTests`: the second acquisition returns **null** while the first holds it; granted again after release |
| A loser does no work | `SchedulerJobGuardTests`: the loser never runs and returns the skip reason |
| Runs were sequential | both jobs `Succeeded` with their own runs and no contention — the scheduler queued them |

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **796 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **179 passed / 0 failed** |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.45`, `sha256:ec49da61…`, **158 237 950 B** |

The host is back to **one replica with the scheduler off**, which stays the default; enabling the scheduler on two replicas is now
safe because the application lock is the enforcement and the skip reason is the observable.

## Residual

- **Genuine contention was not reproducible** in the probe (the scheduler queues the two runs), so the skip path is proven by unit and
  integration facts rather than by a live skip.
- **`WI-0217` is closed**; the probe recipe stays documented for any future change to the guard.
- **The purge** (`WI-0196`, `DEC-153`) keeps its seed at `docs/handoff/Wave-3-36-Kickoff.md`.
