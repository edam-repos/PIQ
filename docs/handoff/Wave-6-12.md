# Wave Record · `WAVE-6.12` — The Form Says What It Saves

**Session**: `Stage-6-Wave-6.12` (2026-12-15, `WI-0339`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none

## What the lead saw

MSFT's thesis was saved, the valuation was run, and nothing filled. The check was the answer: MSFT had **no assumption set** — the live read said *"No
assumption set is recorded for this opportunity"* — because the workbench page carries **two records with two Save buttons**, and the one pressed was the
thesis.

The thesis records the statement, confidence and predictability. The valuation parameters are a different record: horizon, terminal growth, margin, method
weights and the three scenarios. The pass reads the second, which is why the ticker stayed *no-assumptions*.

## What changed

A line on the valuation form, where the reader is about to press Save:

> *Saving here records the **valuation parameters**; the thesis above is a separate record with its own Save. A ticker is ready for the valuation pass only
> once a set is saved here.*

The thesis save is untouched, and the pass still refuses a ticker without a set — the sentence explains the rule rather than replacing it.

## MSFT, after the set was authored

| Close | DCF | Weighted | Maximum entry | Required change |
| :--- | :--- | :--- | :--- | :--- |
| 439.91 | 167.36 | 186.30 | **149.04** | **−66.12%** |

(Version 1, reason naming DCF 60% / peers 20% / dividend model 20%, because MSFT pays a dividend — the only one of the three tickers where the dividend
model applies.)

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit / Integration | **1119** / **271** passed |
| Render | **admin 24/185**, **analyst 22/134** |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.26`**, pin bumped, container recreated |
| Schema | **18** migrations / **56** tables (unchanged) |

## Residual

* **The two records stay separate by design.** A thesis statement is not a discount rate; merging the saves would hide which record a number belongs to.
* **Peer columns remain absent** for AMZN and MSFT alike: the cohort holds no three assessable peers. That is the next input the board is waiting for.

## Next

The peer cohort — three assessable peers per ticker — or `WAVE-5.1` on the lead's authorization.
