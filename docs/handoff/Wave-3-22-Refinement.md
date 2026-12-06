# Wave Refinement Record · `WAVE-3.22` Refinement — Copying a Group, or the Whole Panel

**Session**: `Stage-3-Wave-3.22-Refinement` (the refinement of a closed wave) · **Date**: 2026-11-29 · **Status**: `DONE`

## Scope

The lead read the grouped panel and asked: *"also can you add to make sure that each group can be copied individually or
all of them"*. WAVE-3.22 had grouped an action's calls and moved each route to its own row, but its Copy still emitted one
flat list of every entry, without the group headers. This refinement adds a **Copy** on each group's header beside a
**Copy all** in the bar, and gives both one text owner so the clipboard cannot describe entries differently from the
panel. No grouping rule, trace level, route, schema, storage key or package changed.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0198` | Copy one diagnostic group, or every group as the panel shows them | `DONE` |

## What changed

- **`src/PIQ.Client.Shared/PiqDiagnosticsText.cs`** (new) — `PiqDiagnosticBlock` (an action and its entries, or an
  ungrouped run) and the one text owner: `Blocks` (the grouping the panel renders and the copy walks), `Meta` (the header
  line), `Entry` (message line, route on its own row, detail), `Group` (header plus that action's entries only), `All` (the
  document in the order shown, one blank line between blocks).
- **`src/PIQ.Client.Wasm/Components/PiqDiagnosticsPanel.razor`** — the panel's grouping and header text now come from that
  owner; the bar's button reads **Copy all**; each group header gains a **Copy** button (`data-action="copy-group"`); both
  go through one `CopyAsync(text, what)` — one browser bridge, one confirmation, `Copied Archive PIQX.` or the browser's
  refusal reported as a refusal.
- **`src/PIQ.Client.Wasm/wwwroot/css/app.css`** — `.piq-diagnostics-group-copy`, right-aligned in the header and small.
- **`tests/PIQ.UnitTests/Client/PiqDiagnosticsTextTests.cs`** (new) — **6 facts**: a group copies its header and only its
  own entries; the document walks the blocks newest-first; an ungrouped entry is a plain line; an entry's route is its own
  line with the detail kept; `Meta` counts calls and says failed/running; blocks split when the action changes.
- **`tests/PIQ.UnitTests/Client/PiqDiagnosticsGroupContractTests.cs`** — **1 new fact** (both controls share one text
  owner and one bridge; the panel holds exactly one `InvokeAsync<bool>("copy"`), and the block/meta assertions follow the
  moved code.
- **`tools/Invoke-ClientRenderCheck.ps1`** — the archive route clicks the group's Copy and asserts the confirmation **is**
  `Copied Archive SMOKE-ZZ.`, and asserts each group has its own Copy and the bar offers **Copy all**.
- **`tools/client-render-check/check.mjs`** — grants the origin the clipboard write (`Browser.grantPermissions`), because a
  script-dispatched click carries no transient activation and the copy path could otherwise never be observed; a browser
  that will not grant it still reports its refusal, which the assertion names.
- **`compose.hosted.yaml`**, **`tools/Build-PiqImage.ps1`** — image `piq/webapi:3.3.22`.
- **Documentation** — `DEC-148` accepted, the refinement item in the `WAVE-3.22` backlog section, this record, the
  validation subsection, and the purge seed's proposal renumbered to `DEC-149`/`WAVE-3.23`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **748 passed / 0 failed** (741 + 7) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **165 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **13 routes / 89 assertions**, exit 0, light |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm -Theme dark` | **13 routes / 89 assertions**, exit 0, dark |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` | **11 routes / 69 assertions**, exit 0 — archive routes skipped by name |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.22`, `sha256:da5f5417…`, **158 120 048 B**, **350 files** |

**Render evidence, in the recorded output:** the archive route's group offers its own **Copy**, the bar offers **Copy
all**, and clicking the group's Copy reports **`Copied Archive SMOKE-ZZ.`** — the exact text, so the control copied the
action it belongs to.

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.22` (refinement).

## Residual

- **The copy is text**, not a file: no download and no JSON export. A group's copy is the group as currently held; an
  evicted entry is not reconstructed.
- **The clipboard is the browser's**: a refusal is reported as a refusal, never claimed as success.
- **The render check grants the clipboard write** to observe the path headlessly; that is tooling, and the client behaves
  the same way without it.
- **No grouping rule, trace level, route, schema, storage key or package changed.**

## Next

`WI-0196` (purge) remains `PROPOSED` — destructive, administrator-only, two waves, and it needs its own `DEC-149`
(seed: `docs/handoff/Wave-3-32-Kickoff.md`); `WI-0112` (the thesis write path) is the non-destructive alternative.
