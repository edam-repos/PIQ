# Wave Record · `WAVE-6.20` — The First Add Is All-or-Nothing

**Session**: `Stage-6-Wave-6.20` (2026-12-16, `WI-0347`) · **Status**: `DONE` · **Tier**: `Significant` · **Decision**: `DEC-199`

## What the lead said

The MCD add failed in the client's diagnostics as a **Warning**, after the server had created the opportunity. The lead asked that the failure be clearly
stated as an **error**, that the incomplete row be cleaned up, and that the next add never be left incomplete.

## What changed

| Piece | Before | Now |
| :--- | :--- | :--- |
| Order of work | identity written, then the series read; a series failure returned **201** with a note | both provider answers are read **before** any write |
| A failure after the identity | the row stayed, tracked with 0 bars | the new opportunity is **discarded** — canonical row, search projection, artifacts |
| A provider failure after it answered | **422** *"The provider refused the symbol"* — a **Warning** in the client | **502**, title *"The ticker was not added"*, detail names what failed and says nothing was kept — an **Error** |
| No session in 90 days | accepted with a note | refused and rolled back |
| MCD | tracked, identity, 0 bars | removed with its failed run and record; the symbol is unrecorded again |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit / Integration | **1120** / **274 → 276** |
| Render | **admin 24/189**, **analyst 22/138** |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.34`**, pin bumped, container recreated |
| Schema | **19** migrations / **56** tables (unchanged) |

New facts: `OpportunityOnboardingServiceTests` — a profile and one-session series create the ticker with 1 bar; a series whose ingestion throws after the
identity is written leaves no opportunity and answers `NotRecorded` with *"was not added"* / *"Nothing was kept"*.

## Residual

* **No session within 90 days means no add** — the cost of no partial rows. A brand-new ticker must wait until the provider has a session.
* **A cleanup failure is logged, not retried.**
* **MCD's raw payload artifact** remains in the Edam content catalog (no SQL row, no search document) — internal, never shown.
* **The onboarding route's success path still has no network-free HTTP test**; the service facts cover the real ingestion and stores, and the 502 mapping is code-reviewed.

## Next

The lead tests an add immediately. Then `WAVE-5.1` remains `PROPOSED`; the next input the board waits on is the peer cohort.
