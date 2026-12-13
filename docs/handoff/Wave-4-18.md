# Wave Record · `WAVE-4.18` — The Group Editor, Rebuilt

**Session**: `Stage-4-Wave-4.18` · **Date**: 2026-12-13 · **Status**: `DONE` · **Tier**: `Standard` · **Decision**:
`DEC-182`

## The direction

The lead, on the editor:

> *"the design is horrible; repeated groups; very difficult to understand; styling is a disaster and ugly based on no styling
> at all; the static list is still there that will break the instant we have more than 50 ticker … instead remove all and lets
> build a single check-box list of tickers to select from after a group is created or selected, so a tab control will do the
> trick; the first tab will allow the creation, search, or selection of a group using a list; the second tab will allow the
> selection of the tickers to add or remove to the group … all decisions for the ticker groups needs to be based on ease of
> use and proper styling consistent with best practices for the current styling framework."*

The report was right on every point, and two of the three causes were mine: the `Render <timestamp>` groups were created per
render run with no delete route to remove them, and the right-hand member list rendered **every** member, so the wall of rows
had simply moved from the left pane to the right one.

## What changed

- **Two tabs around one working group.** *Groups* answers which group — a name filter, the create field, a *Show retired*
  toggle, a `role="listbox"` of groups with their state and member count, and the lifecycle row. *Members* answers which
  tickers — the picker on the left, the group on the right.
- **Staged membership, one Save.** Ticking and unticking change a local selection; the footer names the delta
  (`2 to add · 1 to remove`); **Save membership** writes it once; **Discard** restores the record; selecting another group (or
  creating one) while dirty is refused with a note. The write is one call: `PUT /api/ticker-groups/{id}/members` reconciles
  the whole list in one transaction (`SetMembersAsync`).
- **Both panes bounded and scrolling.** Twenty matches with the count of what matched on the left; the group's own rows on the
  right, each with its symbol and name and a Remove.
- **The junk is gone.** The two `Render <timestamp>` groups are retired with a written reason and hidden behind the toggle;
  the render gate now reuses one group named `Render fixture`, clears it on entry and leaves it empty.
- **Styling from the framework, not invented.** `.piq-groups-*` in `app.css` built on the 28 tokens — tab bar with an accent
  underline, hover/selected list rows, accent-soft staged rows, a dashed lifecycle divider, a footer with the status on the
  left and the actions on the right, a count badge, and one column under 44rem.
- **Accessibility is part of the styling.** `role="tablist"`/`tab`/`tabpanel`, `aria-selected`, `aria-controls`, roving
  `tabindex`, Arrow/Home/End, labelled search fields, focus-visible outlines.
- Image `piq/webapi:3.3.89` (id `sha256:8f91be43…`, **158 711 609 B**).

## Probe (browser, on the running image, as admin)

| Step | Result |
| :--- | :--- |
| Open the editor | the wide modal, **two tabs**, *Groups* selected, the list showing `Banks 78092` (2) and `Render fixture` (0) |
| Filter the group list | typing narrows the rows; *Show retired* reveals nothing until asked for |
| Select `Render fixture`, **Members →** | one tab selected, two panes, the picker's first read already loaded |
| Type the fixture's symbol | one match, showing `SMOKE-ZZ` **and** *PIQ Smoke Fixture* |
| Tick it | the right pane gains the row with its name; the footer says *1 to add*; **Save** enables |
| **Save membership** | one call, the group reads 1, the footer says *Membership matches the record.*, **Save** disables |
| **Remove** on the group row, **Save** | the group reads 0 and the pane shows its empty state |
| Sign in as `analyst` | the editor opens, the Members tab shows no picker and no Save, and the panel names `Opportunity.Update` |

The route writes a `data-verdict` at each step (`no-tabs`, `no-list`, `no-create`, `no-picker`, `reset-failed`, `no-match`,
`not-picked`, `not-saved`, `no-remove`, `not-cleared`, `reused-and-rebalanced`), so a silent no-op fails the gate. The first
runs **did** fail — `not-picked` — because the harness clicked "the first match" rather than the fixture's row; the picker's
rows now carry `data-symbol`, and the group is cleared on entry so the route cannot depend on what a previous run left.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **973 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **225 passed / 0 failed** (222 before: three new group facts) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **21 routes / 146 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **19 routes / 104 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Migration | **none** — **13** on both stores |

## Residual

* **The list is filtered, not paged.** A group list renders every group inside a scrolling pane; a picker renders twenty
  matches and asks the reader to refine.
* **No delete route**, so a group can be retired but never removed. That is why the gate must reuse its group; it now does.
* **`Banks 78092`** remains from the earlier group probes (two tickers). It is a real-looking group with members rather than a
  timestamp artifact, and one click retires it.

## Next

`Session: Stage-4-Wave-4.4..4.4-Refinement` — `WAVE-4.4` continues at `WI-0246` (the multiples over the cohort), then `WI-0247`.
Seed: `docs/handoff/Wave-4-4-Refinement-Kickoff.md`.
