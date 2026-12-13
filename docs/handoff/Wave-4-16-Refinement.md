# Wave Record · `WAVE-4.16-Refinement` — The Membership Picker Searches the Store

**Session**: `Stage-4-Wave-4.16-Refinement` · **Date**: 2026-12-13 · **Status**: `DONE` · **Tier**: `Standard` ·
**Decision**: `DEC-180`

## The direction

The lead, reading the group editor:

> *"in the 'Ticker groups' I see the list of candidate to add or remove for a group by clicking on a checkbox, the issue
> here is that when I have one hundred or more tickers this static list is unusable, it must be a combo-box or search area
> where I can browse through the tickers with their expanded name to select from and include or exclude those from the
> group being edited."*

`WAVE-4.16` closed with that editor as its weak half: it rendered the **list page's loaded rows** (first fifty, narrowed by
whatever group filter the toolbar had) as one checkbox each. A ticker past page one could not be added at all, and a store
of a hundred tickers was a wall of symbols.

## What changed

- **The search is a read filter** — `OpportunityQueryFilter.Search` matches the **symbol or the company name**,
  case-insensitively, applied in `OpportunityRepository.Apply` after the archive and visibility predicates, so a term can
  never surface a row the reader may not see. `search` is on `GET /api/opportunities` and on the client's read (trimmed and
  URI-encoded, so a company name with a space is one query value).
- **The picker** — a search field (debounced 250 ms, a superseded read cancelled) over the whole tracked store; a bounded
  list of **20** matches, each with the ticker **and its expanded name**, a checkbox that includes or excludes; a count line
  that says *"20 of N matching — refine the search to see the rest"*; a named empty state; and the group's own members
  listed with their names and a **Remove** action, so nothing has to be searched for in order to be taken out.
- **The group's read carries its members' names** — `TickerGroupView.Members` (identifier, symbol, company name) resolved in
  one query; `MemberOpportunityIds`/`MemberCount` remain as projections, so every earlier reader is unchanged.
- **Hand-written** (`DEC-132`): no component package, no client-side copy of the store.
- Image `piq/webapi:3.3.87` (id `sha256:41106128…`, **158 663 786 B**), which the hosted group runs
  (`compose.hosted.yaml` 3.3.86 → 3.3.87).

## Probe (browser, on the running image)

| Step | Result |
| :--- | :--- |
| Open `Ticker groups` from the icon | the editor opens; the **search field** is there (no checkbox wall) |
| Type the fixture's symbol | the matches narrow to it, and the row shows `SMOKE-ZZ` **and** *PIQ Smoke Fixture* |
| Tick the match | the ticker joins the group and appears under **In this group (1)** with its name |
| Click **Remove** on the member row | the group reads empty again (`No ticker is in this group yet.`) |
| Sign in as `analyst` and open the editor | the picker is **absent** and the modal names `Opportunity.Update` (`WI-0200`'s rule) |
| A term that matches nothing | the count says *No match* and the list says so, rather than the whole store |

The render route writes a `data-verdict` onto the dialog at every step (`no-picker`, `no-create`, `create-disabled`,
`no-group`, `no-row`, `not-added`, `no-remove`, `not-removed`, `added-named-removed`), so a step that silently did nothing
fails the gate rather than passing on the end state alone. The first run **did** fail, with `no-group`.

## Two defects found while proving it

* **A plain `@bind` is not driven by an `input` event.** The script set *New group name* and dispatched `input`; Blazor's
  `@bind` listens to `change`, so Create stayed disabled. The picker's own field is `@bind:event="oninput"`, which is why
  typing worked and creating did not — a page control that must react per keystroke has to say so.
* **`[InlineData(null)]` breaks the in-process runner.** xunit binds a lone `null` to the `params object[]` itself, so the
  row arrives as a null array and `tools/piq-test-runner` throws a `NullReferenceException` while *reporting* the failure
  (`Program.cs:108`). One fact was rewritten as its own test. The runner is a tool, not a suite (`DEC-050`).

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **959 passed / 0 failed** (952 before) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **218 passed / 0 failed** (213 before) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | **21 routes / 140 assertions**, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **19 routes / 103 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed**, exit 0 |
| Migration | **none** — **13** on both stores, unchanged |

## Residual

* **The hosted store accumulates throwaway groups.** Each admin render run creates one empty `Render <timestamp>` group so
  the round trip is deterministic and cannot disturb an analyst's group; they hold no members and scope nothing.
* **Twenty matches, not a virtualised list.** The reader refines the term; there is no paging control inside the picker,
  because the search is the paging.
* **The member list is not paged.** It scrolls past twelve rem; a group with hundreds of members is still one list — bounded
  by what an analyst put in it.
* **A search is not a filter on every read.** Only `GET /api/opportunities` takes `search`; the schedule, the board and the
  cohort reads take a `groupId` (`WI-0283`, `WI-0262`) and would inherit a term only if a caller needed one.

## Next

`Session: Stage-4-Wave-4.4` — `WAVE-4.4`, `WI-0245`…`WI-0247` (the four methods). The authored parameters are recorded
(`WAVE-4.3`), the record is derived (`WAVE-4.1`/`4.2`), and the picker no longer blocks the analyst's work of building a
group to value. Seed: `docs/handoff/Wave-4-4-Kickoff.md`.
