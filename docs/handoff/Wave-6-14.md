# Wave Record · `WAVE-6.14` — The Provisional Default

**Session**: `Stage-6-Wave-6.14` (2026-12-16, `WI-0341`) · **Status**: `DONE` · **Tier**: `Significant` (migration 19) · **Decision**: `DEC-198`

## The wave

A ticker without an authored assumption set showed named absences on the valuation board; the lead asked that a run fill it with reasonable defaults
rather than leave it uninitialised. That contradicts the rule recorded since `DEC-179` ("the platform states no rate of its own"), so the change is a
recorded decision, contained: the default is the **form's starting values**, marked as a provisional default, and the analyst's own set supersedes it.

## What exists now

| Piece | What it does |
| :--- | :--- |
| `IsPlatformDefault` (set and version, **migration 19**) | One column marks the provisional default; the version history carries it |
| `ValuationPassService.PlatformDefaults()` | The form's seeded draft — horizon 5, terminal 2.5%, margin 20%, DCF 0.4 / peers 0.4 / dividend 0.2, the three scenarios as seeded, no peers — with a reason that says *provisional default, not a recommendation* |
| The run | A ticker with no set gets the default (version 1, marked), then the MOIF and valuation assessments; a ticker with any set is never overwritten |
| The board and the panel | the board row shows a **default** mark; the panel shows the provisional-default sentence; the mark follows the set the assessment used, so it clears only after a run under the analyst's set |
| The notes | the assumption read and absence notes now describe the exception; `PIQ-09` §3.6 records it |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1119 → 1120** |
| Integration | **271 → 272** |
| Render | **admin 24/186**, **analyst 22/135** |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Schema | **19** migrations / **56** tables on both stores |
| Image | **`piq/webapi:3.4.28`**, pin bumped, container recreated |

## Findings recorded

* **The live plan before the run** showed five tickers with sets (AAPL, AMZN, MSFT, NVDA, TSM) and `SMOKE-ZZ` as platform-default. The pass recorded its
  default and then refused the assessment because the valuation method read does not serve the hidden fixture — a hidden ticker is in the all-tracked
  scope. Recorded rather than hidden.
* **The mark follows the numbers, not the active set.** The board reads the set named on the assessment, so after an analyst supersedes a default the
  mark stays until a new assessment is run under the analyst's set.
* **Stale tests surfaced with the enum.** Adding `Platform` as a sender in `WAVE-6.1` left four unit tests and the absence-note assertion asserting
  eight roles or the old note; they were reconciled here (channel router, role contract, capability surface, security provider, agent identities, model
  root, absence wording).

## Residual

* **A default is the form's starting point, not a view.** The reader must review and supersede it; the mark stays until then.
* **Hidden fixture tickers** are in the all-tracked scope and get a default; their assessment is refused by the valuation method read.
* **No per-role defaults.** One starting point applies to every ticker until an analyst authors a set.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger. The next input the board waits on is the peer cohort (three assessable peers).
