# Wave Handoff Record · `WAVE-3.24` — A Thesis You Can State

**Session**: `Stage-3-Wave-3.24` (single wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

The lead asked what the logical next step was, chose the thesis path on the plan that was put to them, and started it:
*"so WI-0201 is next? if so … go"*. This wave delivers the first increment of `WI-0112` — the decision, the capability gate
and **a thesis statement you can save from the workbench** — and **splits the remaining authoring surfaces into
`WAVE-3.25`** at the boundary, by the budget rule rather than by omission. No new table, migration, package, capability or
BFF; `DEC-090` is amended a third time, narrowly.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0201` | The decision, the capability gate, and a thesis statement you can save | `DONE` |
| `WI-0202` … `WI-0205` | The lifecycle, evidence, expectation and proof items | split to `WAVE-3.25` (`PROPOSED`, authorized by `DEC-150`) |

## What changed

- **`docs/handoff/decisions-log.md`** — `DEC-150`: the shape is a client write per route (not a BFF), the capability is
  `Thesis.Modify`, the submission is the whole document, the revision is the audit row, the page offers authoring only to a
  principal that holds the capability.
- **`src/PIQ.Client.Shared/PiqClientCapabilities.cs`** — `ThesisRead` and `ThesisModify` named once on the client.
- **`src/PIQ.Client.Shared/ThesisContracts.cs`** — `ThesisSubmission` with `From(recorded, …)` (the recorded assumptions,
  risks and catalysts travel through with their ids, statuses and dates) and `Draft(…)` for an opportunity that holds no
  thesis; the three child submission records.
- **`src/PIQ.Client.Shared/PiqApiClient.cs`** — `SaveThesisAsync` posts the whole document to `POST /api/thesis` through the
  one boundary; the client's third write.
- **`src/PIQ.Client.Wasm/Pages/WorkbenchThesis.razor`** — the editor (`data-role="thesis-editor"`, statement, confidence,
  predictability, Save/Cancel), rendered after the read and the absence branches so an opportunity with no thesis can be
  given one; `CanAuthor` asks the session for `Thesis.Modify`; a reader without it sees `.piq-thesis-readonly` naming the
  capability. A save opens one diagnostics activity (`DEC-147`), carries the recorded children through, reports the saved
  revision and the platform's refusals, and an empty statement is refused before the call. The transitions and expectation
  notes now name `WAVE-3.25` instead of claiming the client has no route.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — the editor block and the textarea field.
- **`tests/PIQ.UnitTests/Client/ThesisAuthoringTests.cs`** (new) — **5 facts**: the submission carries the children; a draft
  has none; the page gates on `Thesis.Modify` and names it; the editor exists for an opportunity with no thesis; the client
  posts through the one boundary.
- **`tools/Invoke-ClientRenderCheck.ps1`** — one `workbench-thesis` route whose assertions follow the identity: as `pm` the
  editor, the statement field and Save are present; as `analyst` no editor and the capability sentence. `pm` **14 routes /
  92 assertions**, `analyst` **13 / 73**.
- **`compose.hosted.yaml`**, **`tools/Build-PiqImage.ps1`** — image `piq/webapi:3.3.25`.
- **Documentation** — `DEC-150`, the `WAVE-3.24` section and its master-table row, the split `WAVE-3.25` section and its
  seed, this record, the validation section, and the purge seed renumbered to `WAVE-3.26` because `WAVE-3.25` is now taken.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **756 passed / 0 failed** (751 + 5) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **14 routes / 92 assertions**, exit 0 (light and dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **13 routes / 73 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.25`, `sha256:c5521d09…`, **158 139 406 B**, **350 files** |

**Host probe, recorded:** as `pm`, `POST /api/thesis` on the fixture opportunity — which held no thesis — answered **200**
and returned the new `thesisId`; `GET /api/thesis/{id}` read the statement and `confidence 45` back; `GET …/revisions`
answered **1** row whose actor is *Development Portfolio Manager*. As `analyst`, the same POST answered **403**, and the
workbench offers that account no editor.

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.24`.

## Residual

- **The statement and its two scores only.** Assumption, risk and catalyst *lists* are carried through, not edited; the
  lifecycle, evidence and expectation controls are `WAVE-3.25`.
- **`Thesis.Modify` is pm/admin** — the capability model, not a defect. An analyst reads the thesis and may recompute the
  health assessment (`Analytics.Execute`).
- **The three ingested theses still hold empty statements** until someone with the capability saves one; nothing was
  invented on their behalf.
- **The client write relies on the browser holding the application token** (`DEC-128`); a deployed browser cannot
  (`WI-0097`). The workbench says so.

## Next

`WAVE-3.25` — the rest of the thesis document (`WI-0202` … `WI-0205`), authorized by `DEC-150`, seed
`docs/handoff/Wave-3-26-Kickoff.md`. The purge (`WI-0196`) remains `PROPOSED` (seed `docs/handoff/Wave-3-35-Kickoff.md`,
decision `DEC-151`).
