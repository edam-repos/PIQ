# WAVE-3.25 Kickoff · The Rest of the Thesis Document

*Seed document for the next session: `Session: Stage-3-Wave-3.25` (the session chooses its own name with its own decision)*
*Prepared 2026-11-29, after `WAVE-3.24` closed · entry work item `WI-0202` · **authorized by `DEC-150`** — no new decision is
needed for the shape, the capability or the audit*

```
Session: Stage-3-Wave-3.25        single wave
wave range   WAVE-3.25
item range   WI-0202 … WI-0205
seed         docs/handoff/Wave-3-25-Kickoff.md
state        READY — authorized by DEC-150; open the session and record its section
next item    WI-0202 — the thesis moves through its lifecycle from the page
```

## 1. Scope

The three writes `WAVE-3.24` left, plus the evidence pass:

| WI | Intent |
| :--- | :--- |
| `WI-0202` | the available transitions become controls with a required reason, over `POST /api/thesis/{id}/transitions`; a forbidden move is the platform's **409**; `GET …/history` reads back who/when/from/to/why |
| `WI-0203` | each recorded assumption gains an evidence control (status, confidence, evaluated date) over `POST /api/thesis/{id}/assumptions/evidence`; the meter and the review flag follow the recorded rule |
| `WI-0204` | the expectation panel gains submit (`POST /api/opportunities/{id}/expectations`) and outcome (`…/{id}/outcome`) forms; the assessment is read back, never derived in the browser |
| `WI-0205` | the integration facts for all five writes (401/403/400/409/200), the render routes as `pm` and `analyst`, a host probe, the closure record and the image bump |

**No new table, migration, package, capability or BFF.** Same rule as `WAVE-3.24`: the client writes through the one
`SendAsync` boundary, a refusal is shown as its reason, and every action opens one diagnostics group (`DEC-147`).

## 2. What already exists — do not rebuild it

| Surface | Where | Pinned by |
| :--- | :--- | :--- |
| The submission, the gate and the save | `ThesisSubmission.From`/`Draft`, `PiqApiClient.SaveThesisAsync`, `WorkbenchThesis.razor`'s editor | `WI-0201`, `DEC-150` |
| The capability gate pattern | `CanAuthor` asking `Session.Credentials.Can(PiqClientCapabilities.ThesisModify)` | `WI-0201`, `WI-0200` (archive) |
| The write routes | `POST /api/thesis`, `…/{id}/transitions`, `…/{id}/assumptions/evidence`, `POST /api/opportunities/{id}/expectations`, `…/{id}/outcome` | `WI-0021`…`WI-0023`, the integration suite |
| The read models the controls bind | `RecordedThesis` (`AvailableTransitions`, `Assumptions`, `Transitions`), `ExpectationGovernanceState` | `ThesisContracts.cs` (client) |
| The copy/route/group conventions | `PiqDiagnosticsText`, `.piq-diagnostics-request`, `BeginActivity` | `DEC-147`, `DEC-148`, `DEC-149` |
| The gates | `tools/Run-PiqTests.ps1`, `tools/Invoke-ClientRenderCheck.ps1`, `tools/Invoke-HostedSmokeTest.ps1`, `tools/Verify-SessionSeam.ps1` | `DEC-050`, `DEC-131` |

## 3. Binding constraints

1. **A refusal is a result.** 409 for a forbidden transition, 400 for an invalid one, 403 for a capability — each shown with
   the platform's own detail, never collapsed into "failed".
2. **The client derives nothing.** Bands, scores and meters are read back from the platform (`DEC-035`).
3. **The recorded children are the recorded facts.** Evidence writes one assumption; the expectation forms write one
   expectation or one outcome. Nothing rewrites the statement behind the reader's back.
4. **The credential limit is stated, not hidden** (`WI-0097`, `DEC-128`).
5. **The fixture is not data.** A host probe writes on the disposable store and says so; integration facts seed and clean
   their own symbols.

## 4. Verified commands (2026-11-29)

```powershell
docker compose up -d
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false   # 0 / 0

dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug -t:Rebuild
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug -t:Rebuild
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 756 passed / 0 failed
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 165 passed / 0 failed

pwsh -File tools/Build-PiqImage.ps1 -Tag piq/webapi:3.3.26
docker compose -f compose.hosted.yaml up -d --force-recreate api
pwsh -File tools/Seed-RenderFixture.ps1
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm              # 14 routes / 92 assertions
pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm -Theme dark
pwsh -File tools/Invoke-ClientRenderCheck.ps1                           # 13 routes / 73 assertions (analyst)
pwsh -File tools/Invoke-HostedSmokeTest.ps1                             # 14 claims
pwsh -File tools/Verify-SessionSeam.ps1                                 # 7 checks
```

The hosted store already holds a thesis on the fixture (`SMOKE-ZZ`) from `WAVE-3.24`'s probe; `down -v` deletes it, and the
three ingested tickers still hold empty statements.

## 5. Traps that have already bitten

1. **The whole-document route replaces the draft.** Never send a submission without the recorded children; build it with
   `ThesisSubmission.From`.
2. **`Thesis.Modify` is pm/admin.** The analyst must not be offered the controls; render as `analyst` and check.
3. **`ThesisLifecycleState` has `Created`, `Validated`, `Monitored`, `Challenged`, `Adjusted`, `Retired`** — there is no
   `Archived` (a unit fact failed on that).
4. **A transition needs a reason**; the API records it in `GET …/history` and refuses a forbidden move with 409.
5. **The expectation assessment is the platform's.** `Analytics.Execute` computes it; the client submits expectations and
   reads the assessment back.
6. **Fingerprinted assets** — every client build renames `_framework/*`; hard-refresh after the image bump.
7. **`dotnet test` cannot start the VSTest host here**; use `tools/Run-PiqTests.ps1` after a Debug build and read the
   printed timestamp (`DEC-050`).

## 6. Definition of Done

`AGENTS.md` §9 and §7's seam list, plus:

* `WI-0202`…`WI-0205` `DONE` with evidence in the backlog; the session's wave section and master-table row recorded.
* The lifecycle, evidence and expectation controls work as `pm`, and an `analyst` is offered none of them and told why.
* 409/400/403 shown as the platform's reasons; the history, the meter and the assessment read back after each write.
* Unit and integration facts recorded as numbers; both themes; smoke; seam 0; image `piq/webapi:3.3.26`.
* No new table, migration, package, capability or BFF.

## 7. First three moves

1. **Record the session and its wave section**, then take `WI-0202`: the transitions control and the 409 path.
2. **Then the two evidence writes** (`WI-0203`, `WI-0204`) — each one client method, one control, one reload.
3. **Prove it** (`WI-0205`): integration facts, both render identities and themes, the host probe, the closure record and the
   seam.
