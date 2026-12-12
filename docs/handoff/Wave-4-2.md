# Wave Handoff Record · `WAVE-4.2` — The Balance Sheet the Methods Need

**Session**: `Session: Stage-4-Wave-4.2` · **Date**: 2026-12-12 · **Status**: `DONE` (`WI-0241`), with `WI-0242` carried

## Scope

`DEC-174`, accepted at the `WAVE-4.1` open, authorized a canonical model change: three of PIQ 09's four fundamental
methods were uncomputable by construction because `FinancialPeriod` carried no balance-sheet fact and the SEC reader
accepted `10-K`/`10-Q`/`8-K` from the `us-gaap` block only.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0241` | `FinancialPeriod` carries the seven statement facts the methods read | `DONE` |
| `WI-0242` | EV, EBITDA and the per-share conversion, each with its provenance | `PROPOSED` — carried |
| `WI-0256` | The tier's daily budget records 89 calls against an allowance of 10 | `PROPOSED` — discovered |

## What changed

- **Seven nullable columns** on `FinancialPeriod`: `TotalAssets`, `TotalLiabilities`, `TotalDebt`, `CashAndEquivalents`,
  `DepreciationAndAmortization`, `SharesOutstanding`, `DividendsPerShare`. Nullable because a defaulted zero would claim
  a filed zero the record cannot prove.
- **`HasPrecision(18, 4)` declared per column.** `PersistenceConventions.ApplyDefaultDecimalPrecision` matches
  `typeof(decimal)` only, so a `decimal?` would have landed at EF's `decimal(18,2)` and quietly lost two places of scale.
- **The concept map grew from ten slugs to twenty-four** across both taxonomies, with the long-term + current debt sum
  and the shares and dividends-per-share fallbacks. `FiledForms` gained `20-F`, `40-F` and `6-K`, and `ConceptBlock`
  reads `us-gaap` then `ifrs-full` — which is what a foreign private issuer files.
- **The idempotent update path** carries all seven, so a second read of the same period does not lose them.
- **Migration `20261212201117_WAVE42_StatementBalanceFacts`**, applied on the host instance **and** on the hosted store.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false /p:UseSharedCompilation=false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **850 passed / 0 failed** (847 at open, +3) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **198 passed / 0 failed** |
| `dotnet ef database update` (host instance, then `Server=localhost,1435`) | **10** migrations applied in both |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks, exit 0** |

## Residual (reported, not changed)

- **No live row carries a value in the new columns.** Filling them needs a refresh or fill, and the tier's budget is
  spent: *"The Developer tier allows 10 refresh calls a day and 89 are recorded"*. `WI-0256` records the defect; `WI-0242`
  opens once one ticker has been re-read, because the derivation's proof is the data, not the arithmetic.
- **Six existing nullable decimal columns remain `decimal(18,2)`** — the convention's blind spot was worked around, not
  fixed. Widening them is its own migration and its own item.
- **The concept map is the common core of both taxonomies**, not their whole surface: a fact tagged outside the 24 names
  reads as absent, which is honest but not complete.
- **The image was not rebuilt** — server-side change, operator-applied schema, unchanged bundle.

## Next

`WAVE-4.3` — *The Assumptions Are Authored and Versioned* (`WI-0243`, `WI-0244`), opened by `D6`'s accepted capability
split: an immutable, versioned, audited set of the analyst's own parameters (per scenario: probability, growth, discount
rate, peer multiple, dividend growth; per opportunity: horizon, terminal growth, margin of safety, preferred equity,
intangibles), with no defaults anywhere. `WI-0242` re-opens inside `WAVE-4.4` after the first data fill, and `WI-0256`
is the small defect that unblocks all filling.
