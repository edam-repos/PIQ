# Wave Record · `WAVE-6.19` — The New Ticker Is Recorded

**Session**: `Stage-6-Wave-6.19` (2026-12-16, `WI-0346`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none

## What the lead saw

Adding **MCD** returned **422** — *"Yahoo Finance answered for MCD, but nothing it returned could be recorded"* — and the ticker did not appear complete.
The log showed it had been created; the route was refusing its own write.

## The cause

Onboarding creates the opportunity from the profile, then ingests the profile. A new opportunity was built **already carrying** the profile's identity,
so the identity draft merged identical values, `changed` was false, and the counts stayed at **0 + 0**. The route reads zero as *"nothing it returned
could be recorded"* and stops **before** the 90-day series read.

## What changed

`ResolveOpportunityAsync` now creates a new opportunity with its symbol only; the identity draft writes the company, exchange, sector and industry, and
that write is counted. A first add proceeds to the bar read.

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit / Integration | **1120** / **273 → 274** passed |
| Render | **admin 24/189**, **analyst 22/138** |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.33`**, pin bumped, container recreated |
| Schema | **19** migrations / **56** tables (unchanged) |

New fact: `ConnectorIngestionTests.IngestingAProfileForANewSymbolCountsTheNewOpportunityAsRecorded`.

## Residual — MCD

The failed attempt **created `MCD`** (id `5c46eba0-4b5d-457c-be54-0b0d7bbffd9b`) with its identity (McDonald's Corporation, NYSE, Consumer Cyclical,
Restaurants) and **0 bars**; the artifact and run row exist, the 90-day series was never read. A retry answers *already tracked*; the backfill route is
refused by the provider's monthly refresh budget (100 calls; 544 recorded; renews 2027-01-01). Completing MCD needs the incomplete row removed — a
destructive action awaiting the lead's sign-off — and then the fixed **Add opportunity** records the series.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger. The next input the board waits on is the peer cohort.
