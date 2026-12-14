# Wave Record · `WAVE-5.2` — Real Data

**Session**: `Stage-5-Wave-5.2` (2026-12-14, `WI-0297` … `WI-0304`) · **Status**: `DONE` · **Tier**: `Standard` per item, one
`Significant` (the snapshot column pair and migration 17) · **Decisions**: `DEC-189` (the data wave first, the Yahoo chart as the
bulk source), `DEC-190` (the snapshot's price with its session), `DEC-191` (the zero-anchor dispersion)

## The wave

The programme close put real data second; the lead chose it first because its blocker was a provider key rather than an Azure
tenant. The wave's premise was that until the record carries real, complete market data, the platform's flagship analytics answer
*named absence* — and its discipline was the one every wave here follows: a number is either recorded or named as absent, and the
platform computes what it serves.

## What exists now

| Item | What it delivers |
| :--- | :--- |
| `WI-0297` | The bulk historical EOD read is **plan-then-run**: `BulkHistoryPlanner` states one window per tracked ticker per calendar year and the request count before anything is spent (`6` for 2 × 3), `BulkHistoryService` refuses a run over its ceiling (`409`, with the count) and writes every window through the one ingestion path, reporting each window and a failure's reason. Routes `GET /api/market-data/bulk-history/plan` and `POST /api/market-data/bulk-history`. |
| `WI-0298` | The snapshot carries the **last recorded close with its session**: `MarketStatistics.Price` (`18,4`) and `QuotedAt`, **migration 17**, written by `MarketSnapshotRule` from the bar path, never moved backwards by a backfill, the provider's quote `401` a named gap rather than a fabricated quote. |
| `WI-0299` | Both stores are accounted for: `IngestionProjectionRule` marks a short or failed projection `PartiallySucceeded` with the counts and the reason (the canonical rows stand, the warning returns instead of throwing), and `GET /api/connectors/ingestion-runs/{id}` serves the runs beside the projection's current count. |
| `WI-0300` | A provider payload has its own artifact category (`ProviderPayload`); chart, news and company-facts JSON are payloads, not research, and `?category=ProviderPayload` is a valid catalog filter. |
| `WI-0301` | An option chain arrives through `IOptionChainProvider`; Yahoo serves `/v7/finance/options` and the reader maps calls and puts to canonical `OptionContract`s (a contract without an expiry is warned, never dropped); the chart dividend rides its session. |
| `WI-0302` | Its canonical write path: a contract is a fact keyed by the provider's identifier, the exposure read reports **2** recorded contracts and **15000** open interest over them, and a re-delivery updates rather than duplicates. |
| `WI-0303` | The correlation read is pinned as **reproducible**: the same recorded bars answer the same coefficients and evidence fingerprint on every read (`WAVE-2.4`/`DEC-107` delivered it; the register row was stale and is closed with its evidence). |
| `WI-0304` | The zero-anchor dispersion decision (`DEC-191`): the 5% floor degenerates rather than inventing a scale, the recorded spread stands, an all-agreeing set collapses onto the anchor, and the read says so. |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1090 → 1108** passed / 0 failed |
| Integration | **248 → 257** passed / 0 failed |
| Render | **admin 24/179**, **analyst 22/128** — no page changed by this wave |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Migration | **17** — **55** tables / **17** migrations on both stores |
| Image | **`piq/webapi:3.4.11`** (from `3.3.98` at the wave's opening: `3.3.99` … `3.4.11`, thirteen builds) |

## Finding recorded, not smoothed over

* **The register had a stale row.** `WI-0303` was open although `WAVE-2.4` had delivered the correlation matrix; the closure points at
  the delivery and adds only the reproducibility fact. This is the second time a register row was found stale — the reason `WAVE-5.0`
  exists.
* **Two existing tests changed because the platform changed.** The ingestion fact that asserted a payload was `Other` now asserts
  `ProviderPayload` (`WI-0300`), and the valuation external-target fact that asserted *"No market snapshot is recorded"* now asserts the
  fact (*no target price*) because a snapshot now exists for every ticker with bars (`WI-0298`). Both changes are recorded in their
  validation sections rather than hidden in a green run.
* **A projection failure no longer throws.** `WI-0299` records it on the run and returns the warning: the canonical rows are durable and
  the projection is derived, so failing the caller would have told only half the story.

## Residual

* **The quote endpoint's `401` stands.** The snapshot's price is a recorded close with a date, never a live quote; `WI-0208` remains the
  item that would need a provider path.
* **Bars are not deduplicated across runs.** A bulk read over a year already held re-delivers the same facts; the fingerprint makes the
  replay harmless but not free.
* **The option chain is a snapshot.** Quotes over time are not a series and a contract that leaves the chain is not removed.
* **The bulk read is not scheduled.** It is an on-demand operation; a recurring refresh is the scheduler's decision.
* **Greeks remain zero** until a provider publishes them; the exposure read weights what is recorded and says so.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger unchanged: an Azure subscription, a tenant and a target (AKS or
Container Apps), then the browser's credential path and the hosting decisions it needs. The lead's authorization opens it; `Stage 6`
(the agent runtime, `EPIC-504`) is the other track the programme close names.
