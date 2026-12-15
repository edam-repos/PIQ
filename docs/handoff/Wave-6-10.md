# Wave Record · `WAVE-6.10` — The Pass Tells the Truth

**Session**: `Stage-6-Wave-6.10` (2026-12-15, `WI-0337`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none (a defect fix, found by the lead's
second run)

## What the lead saw

The empty-scope `500` was fixed, **Run** answered without error, and the board still showed only AAPL. The report — once read — said:

```
every tracked ticker: 0 assessed, 6 skipped and 0 failed of 6 ticker(s).
```

The pass was lying twice:

1. **Readiness tested the wrong thing.** `IValuationMethodInputService.GetAsync` returns a projection for every tracked ticker; the *authored* set it
   carries is `Inputs`, which can be `null`. The check tested the projection, so five tickers with bars and no assumptions were reported *ready*.
2. **The recorded assessment had no reason.** The pass called `RecordAsync(…, draft: null, …)`, and the valuation service refuses a row whose rationale is
   unstated — so even the one ready ticker was skipped, with the refusal as its detail.

## What changed

| Piece | What it does now |
| :--- | :--- |
| Readiness | `inputs?.Inputs is null ? no-assumptions : ready` — the authored set, not the projection |
| The rationale | every row the pass writes carries *"Group-scoped valuation pass: assessed from the recorded assumptions."* |
| The agreement | a new fact walks every target: a ready one is never skipped for missing assumptions or an unstated reason; a not-ready one is skipped with its reason |

## Live after the fix

```
AAPL     assessed  valuation 201; composite 70.6
AMZN     skipped   no-assumptions — the valuation needs the analyst's assumptions
MSFT     skipped   no-assumptions — …
NVDA     skipped   no-assumptions — …
SMOKE-ZZ skipped   no-assumptions — …
TSM      skipped   no-assumptions — …
every tracked ticker: 1 assessed, 5 skipped and 0 failed of 6 ticker(s).
```

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1119** passed / 0 failed |
| Integration | **270 → 271** passed / 0 failed |
| Render | **admin 24/184**, **analyst 22/133** |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.24`**, pin bumped, container recreated |
| Schema | **18** migrations / **56** tables (unchanged) |

## The truth the fix exposes

The other tickers are not broken and the pass is not broken now: **AMZN, MSFT, NVDA, TSM and the smoke ticker have no authored assumption set**. The
platform does not author assumptions for the analyst, so their valuation cells stay absent until someone records them in the valuation panel — then **Run**
fills them.

## Residual

* **A skipped ticker's composite is not recorded either.** The MOIF assessment needs no assumptions, so assessing it would fill part of the board (the
  composite and the recorded close); that is a behaviour change offered as the next item rather than made here.
* **The report is the record.** The pass stores no run row; the assessments carry the principal and instant.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger. The obvious next increment is the one named above: a `composite-only` outcome for
tickers without assumptions.
