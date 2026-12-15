# Wave Record · `WAVE-6.3` — The Applied Weight Contract

**Session**: `Stage-6-Wave-6.3` (2026-12-15, `WI-0329`) · **Status**: `DONE` · **Tier**: `Significant` (migration 18) · **Decision**: `DEC-195`

## The wave

`DEC-115` made the seven MOIF weights a contract rather than a setting, and `WAVE-3.2` built that contract — but nothing stored an **applied**
set, so the platform always scored under `MOIF-W1` and improving the weights meant a deployment. This wave makes the applied contract a
durable, reviewed record, and has the metrics read it.

## What exists now

| Piece | What it does |
| :--- | :--- |
| `ScoringWeightProfiles` (SQL Server, **migration 18**) | One row per applied contract: unique version, the seven weights, label, source, principal, instant, note; the newest applied row is active |
| `ScoringWeightService` | Reads the active set or the baseline **with the reason it is used**; applies the next version after the contract's own validation, refusing an invalid set (400) or a version on record (409) |
| `GET` / `POST /api/analytics/scoring-weights[/apply]` | Read (`Opportunity.Read`); apply (`Administration.Manage`) — the reviewed act with an audit trail |
| The metrics | `OpportunityMetricsService` computes under the active set, so every score's rationale names the version it used |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1119** passed / 0 failed (unchanged) |
| Integration | **263 → 266** passed / 0 failed |
| Render | **admin 24/179**, **analyst 22/128** (no page changed) |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Schema | **18** migrations / **56** tables on both stores |
| Image | **`piq/webapi:3.4.18`** |

## Residual

* **Apply takes the next version.** The sequence is the audit trail; an operator who needs a specific identifier reads it back.
* **One extra read per scorecard** for the active set. Correct, and cheap while the scoring surface is small.
* **A proposal is still a record, not an application.** The operator applies; that is the reviewed act `DEC-115` wanted.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger (an Azure subscription, a tenant and a target). No other wave is
decomposed.
