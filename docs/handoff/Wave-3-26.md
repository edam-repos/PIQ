# Wave Handoff Record · `WAVE-3.26` — The Rest of the Thesis Document

**Session**: `Stage-3-Wave-3.26` (single wave) · **Date**: 2026-12-05 · **Status**: `DONE`

## Scope

The surface `WAVE-3.24` and `WAVE-3.25` left — assumption evidence, expectations, and the proof pass — finishing the thesis
authoring path that `DEC-150` opened. Authorized by that same decision: no new table, migration, package, capability or BFF.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0203` | An assumption is challenged with recorded evidence | `DONE` |
| `WI-0204` | An expectation is submitted, and its outcome recorded | `DONE` |
| `WI-0205` | Prove the authoring path where it matters, and record it | `DONE` |

## What changed

- **`src/PIQ.Client.Shared/ThesisContracts.cs`** — `ThesisEvidenceSubmission` (assumption, status, confidence, evaluated
  date).
- **`src/PIQ.Client.Shared/ExpectationContracts.cs`** — `ExpectationSubmission` (measure and value) and `ExpectationOutcome`
  (realised value).
- **`src/PIQ.Client.Shared/PiqApiClient.cs`** — `RecordAssumptionEvidenceAsync`, `SubmitExpectationAsync`,
  `RecordExpectationOutcomeAsync`, and one `SendPostAsync` helper so all three post through the same boundary, credentials and
  refusal shape.
- **`src/PIQ.Client.Wasm/Pages/WorkbenchThesis.razor`** — the evidence control under the meters (status, confidence, date,
  **Record evidence** per recorded assumption, with the date guard and the platform's refusal), and the expectation block
  under the bands (**Record an expectation** with a measure and value, and **Record an outcome** only for an `Open` row),
  then a re-read of the governance state. Each action opens one diagnostics group; an account without `Thesis.Modify` sees
  the read-only sentences naming the capability.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — the evidence and expectation rows (reusing the field styles).
- **`tests/PIQ.UnitTests/Client/ThesisEvidenceAndExpectationsTests.cs`** (new) — **6 facts**: the evidence route and body,
  the date guard, the evidence control's placement and scope, the expectation submission, the outcome only for `Open`, and
  the gating with the capability named.
- **`tools/Invoke-ClientRenderCheck.ps1`** — the `workbench-thesis` route asserts the evidence and expectation controls as
  `pm`, and their absence plus the two capability sentences as `analyst`; the fixture thesis it creates now carries one
  assumption, so the evidence control always has a row.
- **`compose.hosted.yaml`**, **`tools/Build-PiqImage.ps1`** — image `piq/webapi:3.3.27`.
- **Documentation** — the `WAVE-3.26` section and master row, this record, the validation section, the handoff and the
  history row.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **766 passed / 0 failed** (760 + 6) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **14 routes / 100 assertions**, exit 0 (light and dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **13 routes / 77 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.27`, `sha256:c606db8d…`, **158 168 904 B**, **350 files** |

**Host probe, recorded:** as `pm`, evidence for the fixture assumption took it `Unverified/55 → Challenged/35`; a
`Revenue / 100` expectation was recorded `Open`; its `105` outcome answered `actual = 105`, `variance = 5`,
`status = Exceeded`. As `analyst`, both evidence and expectation posts answered **403**.

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.26`.

## Residual

- **The health score follows the next assessment.** `POST …/assessments` (`Analytics.Execute`) recomputes it; the evidence
  call records the facts the assessment reads.
- **The measure is free text**, normalised by the platform; the datalist only suggests common measures.
- **A resolved expectation offers no outcome control**; a forced one is the platform's **409**.
- **The fixture thesis now carries the probe's evidence and a resolved expectation**; `down -v` deletes them.
- **The credential limit is unchanged** (`WI-0097`): the client still relies on the browser holding the application token.

## Next

No wave is defined ahead. The thesis authoring path (`WI-0112`) is delivered in four increments — statement, lifecycle,
evidence, expectations — and the remaining candidates are the purge (`WI-0196`, `PROPOSED`, decision `DEC-151`, seed
`docs/handoff/Wave-3-34-Kickoff.md`) and the thesis/UI tracks in `docs/handoff/Programme-Close.md` §5. A next session needs
its own Level-1 decision.
