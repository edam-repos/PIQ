# Wave Handoff Record · `WAVE-4.2-Refinement` — The Tier Budget's Basis

**Session**: `Session: Stage-4-Wave-4.2-Refinement` · **Date**: 2026-12-13 · **Status**: `DONE`

## The direction

The lead: *"lets work on WI-0256 now"* — the item registered the day before as *"the tier's daily budget records 89 calls
against an allowance of 10"*, on the premise that the counter never reset or counted several calls per act.

## Scope

A refinement session over a closed wave (`AGENTS.md` §7): one item, one behaviour, no schema.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0256` | The tier's budget counts the calls the tier pays for | `DONE` |

## The measurement that corrected the premise

Before changing anything, the store was asked:

| Question | Answer |
| :--- | :--- |
| How many runs today (2026-12-13)? | **0** — the day window had already renewed as designed |
| How many runs on 2026-12-12, by label (dev store)? | **1 604** `integration-test`, **6** real |
| And on the hosted store? | real acts only: `refresh:…` 79, `piq-eod-indexing-daily` 173, `backfill:…` 21 + 15, `onboarding:…` 8 |

So the counter was never stale and never double-counted. The **basis** was wrong: the budget counted every
`ConnectorIngestionRun` in the store, and the integration harness writes one per ingested payload — it contacts no
provider and spends no subscription quota, but it spent the operator's day. On a host where the suite runs, every
refresh was refused until midnight.

## What changed

- **`RefreshPolicyService.HarnessJobIds`** — `integration-test`, `smoke-test`, `render-fixture`, `seed`: labels the
  platform itself writes for traffic that calls no provider. `IsBillableCall` returns `false` for those and `true` for
  everything else, **including an unlabelled run**, because a call the platform cannot attribute is still a call.
- **`DecideAsync` groups instead of counting.** One grouped query per window, so the total is the sum of the billable
  labels and the refusal can name them: *"…and 12 are recorded (refresh:Development Portfolio Manager 7,
  backfill:Development Administrator 3, …); this act needs 5 … Harness runs do not count."*
- Nothing else moved: no schema, no capability, no route, no package.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **859 passed / 0 failed** (850 at open, +9) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **200 passed / 0 failed** (198 at open, +2) |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks, exit 0** |

The integration facts read the real budget before and after seeding, so they assert a **delta** and cannot be broken by
the routes other suites exercise in the same run.

## Residual (reported, not changed)

- **The monthly window keeps its one-line refusal** — it counts the corrected basis but does not carry the breakdown. The
  day is where an operator hits the wall first.
- **A new harness label must be added to `HarnessJobIds`** or it will count. An unknown label being billable is the safe
  direction for a budget.
- **The harness rows stay in the store** — 1 604 on that day and thousands earlier. They are the record of what the suite
  ingested; nothing prunes them.
- **The hosted store's day was consumed by real acts** (79 refreshes by one principal, 173 EOD indexings). That is the
  tier working; `WI-0136` is the procurement that changes it.

## Next

`WI-0242` — *EV, EBITDA and the per-share conversion* — which this item was blocking: the columns landed in `WAVE-4.2`
and no row could be filled while the budget refused. A single `POST …/refresh` on a tracked ticker now fills them, and
the derivation can be built and proved against real values rather than synthetic rows.
