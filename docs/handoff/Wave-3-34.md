# Wave Handoff Record · `WAVE-3.34` — Proving the Scale Claim

**Session**: `Stage-3-Wave-3.34` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE` (the claim was falsified)

## Scope

`DEC-155` claimed that guarded entry points make two replicas safe: "one runs a job at a time, the other waits". That was reasoned,
not observed. This wave built the instrument and observed it.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0216` | A second replica and an operator trigger, so the scale claim can be observed | `DONE` |
| `WI-0217` | The concurrency guard does not serialise two replicas | `PROPOSED` |

## What was built

- **`compose.hosted.yaml`** — `api-b` (`extends: api`, `container_name: piq-hosted-api-b`, `ports: !override ["5101:8080"]`), opt-in:
  `up -d api` starts one replica, `up -d api api-b` starts two.
- **`src/PIQ.WebAPI/Endpoints/SchedulerEndpoints.cs`** — `POST /api/scheduler/trigger/{jobId}` under `Administration.Manage`,
  accepting only the platform's known ids; it enqueues a recurring job now, which is what let the same job be triggered on both
  replicas at the same instant.
- **`PiqRecurringJobIds.All`** — the seven ids in registration order, shared by the startup line and the trigger.
- **Tests** — `SchedulerTriggerRouteTests` (401, 403), `SchedulingGuardTests` now asserts `All` has seven distinct ids.
- **Image** `piq/webapi:3.3.41`.
- **Documentation** — `DEC-159` (the finding), `DEC-155` marked **falsified** in that respect, the `WAVE-3.34` section, `WI-0217`
  `PROPOSED`, this record, the validation section, and the purge seed moved to `WAVE-3.35`.

## What was observed

Two replicas (`api` 5100, `api-b` 5101), scheduler enabled on both: **2** Hangfire servers, **7** recurring jobs (registration
idempotent, as claimed). Triggering `piq-eod-indexing-daily` on both at once:

| Job | State | Started | Ended |
| :--- | :--- | :--- | :--- |
| `10004` | Processing → Succeeded | 11:41:51.307 | 11:41:53.057 |
| `10005` | Processing → Succeeded | 11:41:51.520 | 11:41:54.410 |

**They overlapped for ~1.5 s.** `[DisableConcurrentExecution]` did not serialise them, so `DEC-155`'s serialisation claim is false
in this configuration. The host was restored to one replica with the scheduler off, and the smoke test passes.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **794 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **178 passed / 0 failed** (176 + 2) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Compose | `docker compose -f compose.hosted.yaml config --quiet` exits 0 with two services |
| Image | `piq/webapi:3.3.41`, `sha256:963c5dca…`, **158 239 947 B** |

## Residual

- **`WI-0217` is the next item**: establish why the attribute did not hold (filter not reached, lock resource differing, or the
  storage lock never taken — `HangFire.Lock` was never seen holding a row) and replace it with a mechanism this probe passes.
- **Do not run two replicas** with the scheduler enabled until `WI-0217` lands.
- **The purge** (`WI-0196`, `DEC-153`) keeps its seed at `docs/handoff/Wave-3-36-Kickoff.md`.
