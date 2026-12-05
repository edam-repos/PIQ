# Wave Handoff Record · `WAVE-3.25` — The Thesis Moves Through Its Lifecycle

**Session**: `Stage-3-Wave-3.25` (single wave) · **Date**: 2026-12-05 · **Status**: `DONE`

## Scope

The lead asked for the next item on the thesis path — *"work on WI-0202 now"*. This wave turns the recorded lifecycle into a
control: the states the platform says are reachable become a select with a required reason, the move is recorded against the
principal, and the platform's **409** and **400** arrive as their own reasons. **Authorized by `DEC-150`** (no new decision),
and split from `WAVE-3.24` at its close. No new table, migration, package, capability or BFF.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0202` | The thesis moves through its lifecycle from the page | `DONE` |
| `WI-0203` … `WI-0205` | Evidence, expectations, proof | `WAVE-3.26` (`PROPOSED`) |

## What changed

- **`src/PIQ.Client.Shared/ThesisContracts.cs`** — `ThesisTransitionSubmission(TargetState, Reason)`; the state travels as the
  name the platform speaks.
- **`src/PIQ.Client.Shared/PiqApiClient.cs`** — `TransitionThesisAsync(thesisId, targetState, reason)` posts
  `POST /api/thesis/{thesisId}/transitions` through the one boundary and binds the returned thesis.
- **`src/PIQ.Client.Wasm/Pages/WorkbenchThesis.razor`** — the transitions block becomes a control for a principal holding
  `Thesis.Modify`: a select built from `AvailableTransitions`, a reason field, **Move thesis**, and the platform's refusal
  beneath it; an account without the capability is told (`piq-thesis-transition-readonly`). `MoveThesisAsync` opens one
  diagnostics group, refuses an empty reason before the call, and replaces the thesis with the answer so the state, the
  available moves and the history all follow. `@using PIQ.Domain.Models` for the state type.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — the select is a field like any other; the transition block sits under the
  heading it changes.
- **`tests/PIQ.UnitTests/Client/ThesisLifecycleUiTests.cs`** (new) — **4 facts**: the state serializes as a name, the client
  posts to the transition route, the control sits inside the capability check with only the recorded moves and a required
  reason, and an unexplained move is refused with the platform's detail.
- **`tools/Invoke-ClientRenderCheck.ps1`** — the `workbench-thesis` route now asserts the lifecycle control, the reason field
  and the move button as `pm`, and their absence plus the capability sentence as `analyst`; it also creates the fixture's
  thesis **once** when the store has none, so the route does not depend on an earlier session's probe.
- **`compose.hosted.yaml`**, **`tools/Build-PiqImage.ps1`** — image `piq/webapi:3.3.26`.
- **Documentation** — `WAVE-3.25` section and master row, this record, the validation section, the remainder seed renumbered
  to `WAVE-3.26`, and the purge seed to `WAVE-3.27` because `WAVE-3.26` is now taken.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **760 passed / 0 failed** (756 + 4) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **14 routes / 95 assertions**, exit 0 (light and dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **13 routes / 75 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.26`, `sha256:72b92907…`, **158 142 738 B**, **350 files** |

**Host probe, recorded:** as `pm`, `Created → Validated` answered **200** (`lifecycleState = Validated`, available
`Monitored, Challenged, Retired`), and `GET …/history` reads `Created -> Validated by Development Portfolio Manager: Every
recorded assumption carries evidence.` A forbidden `Created → Monitored` answered **409** with the sequence's own detail; a
`Created → Validated` on a thesis with no assumption answered **400** with the domain rule; the analyst's move answered
**403**.

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.25`.

## Residual

- **Only the moves the platform reports.** The select is `AvailableTransitions`; a stale page asking for another state gets
  the 409 and its reason.
- **A move is not an assessment.** Recomputing health stays `POST …/assessments`, which an analyst may drive
  (`Analytics.Execute`) while being unable to move the thesis.
- **The fixture thesis is now `Validated` with one recorded assumption** (the probe); `down -v` deletes it, and the render
  check recreates a bare one when the store has none.
- **Assumption evidence and expectations remain `WAVE-3.26`**, authorized by `DEC-150`; the client's credential limit
  (`WI-0097`) is unchanged.

## Next

`WAVE-3.26` — the rest of the thesis document (`WI-0203` … `WI-0205`), seed `docs/handoff/Wave-3-26-Kickoff.md`, no new
decision needed. The purge (`WI-0196`) remains `PROPOSED` (seed `docs/handoff/Wave-3-28-Kickoff.md`, decision `DEC-151`).
