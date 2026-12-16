# PIQ 09 — Ticker Price Calculation Methods

*Architecture record derived from the original specification `docs/overview/PIQ 09 Ticker Price Calculation Methods.docx`
(added to the knowledge workspace 2026-12-12).*

**Status**: `PROPOSED` — written to size the implementation, not to authorize it. Nothing here is a decision; the
Level-1 decisions it needs are listed in §11 and in `docs/handoff/Stage-4-Valuation-Kickoff.md`. No code, schema or
route exists for any of it today.

**What this file is for.** PIQ 09 is a *method* specification, not a component specification: it says how a disciplined
investor estimates what a business is worth, and in what order the decision is made. Turning it into software means
answering three questions the document does not answer for us — which parts the platform may compute, which inputs the
canonical record actually holds, and what the recorded result is allowed to say. Those three answers are this file.

---

## 1. What the specification asks for

| # | PIQ 09 names | § | What it computes | The platform's reading |
| :--- | :--- | :--- | :--- | :--- |
| 1 | Discounted Cash Flow | 3.1 | PV of projected free cash flow plus a Gordon terminal value | **computable** from the recorded FCF series plus *authored* growth, horizon, discount rate and terminal growth |
| 2 | Comparable-company multiples | 3.2 | equity/enterprise value from a peer-median P/E, EV/EBITDA or P/S | **computable** for P/E and P/S from recorded bars and statements; EV/EBITDA needs balance-sheet fields the record does not carry (§4) |
| 3 | Dividend Discount Model | 3.3 | Gordon: `D₁ / (r − g_div)` | **computable only where dividends were recorded**, which today means the Yahoo chart's dividend events; no statement-level DPS is stored |
| 4 | Asset-based / net tangible value | 3.4 | `(tangible assets − liabilities − preferred) / shares` | **not computable today**: the canonical `FinancialPeriod` has no asset, liability or preferred-equity column (§4) |
| 5 | Multi-scenario range analysis | 4, 5.3 | bear / base / bull per method, then a probability-weighted composite | **computable**; the probabilities and the per-scenario parameters are *authored*, never derived |
| 6 | Margin of safety and the maximum price | 5.4 | `composite × (1 − margin)` | **arithmetic over an authored margin**; the platform computes the multiplication and states whose numbers they are (§2) |
| 7 | Execution tactics — single purchase, DCA, staged limit orders | 2, 5.5 | how capital is *committed* | **a plan, not an order**: allocations and price levels recorded as an intention. No broker, no order, no fill (§2) |
| 8 | **Pattern-based analytics — the Cup and Handle** | 2, 3.5 | a U-shaped cup, a handle that retraces ⅓–½ of the cup, a breakout on heavy volume, then a projected target and a stop | **admitted as a recorded geometric description** over recorded bars: the shape's state, its measured geometry, its projections and the tolerances it was read with. It is *not* a valuation and never enters the composite (§3.9, `DEC-175`) |
| — | Technical indicators | 2 | moving averages, volume profiles, trendlines | **declined as a price method**: the document keeps them as context, and the recorded moving-average line already exists (`WI-0102`). No indicator suite is proposed |
| — | Critique of commercial tools | 6 | black-box inputs, TTM bias, consensus distortion, **automated pattern scanning** | **a labelling rule**: a provider's target price is quoted as an external consensus figure, never as the platform's, and an automated pattern scan is the thing §6 warns about — the platform's own detector states its tolerances, refuses a V-shaped base, and reports a state rather than a signal |

The document's premise is load-bearing and is already the platform's own: *there is no reliably knowable optimal buy
price*. Its consequence — estimate a **range**, compare it with the market, decide the acceptable downside **in
advance** — is the shape of everything below.

---

## 2. The charter boundary, decided before anything is designed

PIQ 09 asks for two things that a naive implementation would get wrong, because the platform's charter forbids them
(`AGENTS.md` §1, §4; `DEC-111`):

> *PIQ is not a high-frequency trading bot, prediction engine, or automated execution platform. AI agents must not …
> fabricate ungrounded price targets or facts.*

The document does not conflict with that; it is the reason the document exists. But the boundary has to be written
down, because "Maximum Buy Target Price" is a phrase that reads like a forbidden output:

| The document says | Inside the charter it is | Never |
| :--- | :--- | :--- |
| *Estimate a spectrum of reasonable values* | arithmetic over **recorded** facts and **authored** parameters, served with its basis, its dispersion and an evidence fingerprint | a model-chosen value, a defaulted parameter, a "fair value" the platform asserts on its own authority |
| *Maximum buy target price = composite × (1 − margin of safety)* | the multiplication of **two numbers the analyst wrote**, labelled as such, with the margin and the composite both visible on the same line | a recommendation, a rating, a direction, or the word "buy" in an imperative the platform authored |
| *Select and execute tactical order entry* | a **staged plan** — tranche shares and price levels, or an instalment schedule — recorded as an intention the analyst acts on elsewhere | an order, a broker call, a fill, a paper ledger, a "position" |
| *Pattern-based analytics for entry timing* (§3.5) | a **recorded geometric description**: the shape is present or absent under named tolerances, with its measured rim heights, cup depth, handle retracement, volume condition, pivot, projected target and stop distance | a "buy signal", a "breakout confirmation" in the platform's own voice, a pattern in the valuation composite, or a scan that reports shapes without its tolerances |
| *Do not alter targets on price moves* (§5.6) | a reassessment that names **what changed** — a new period, a revised assumption, a new close — and what did not | an alert, a signal, a notification that says "act now" |

Three further rules follow, and they are the ones a reviewer should check the code against:

1. **Authored, not inferred.** No growth rate, discount rate, terminal growth, peer multiple, dividend growth,
   probability, method weight or margin of safety is computed, defaulted or inferred by the platform. A blank input is
   a refusal, not a zero.
2. **A missing fact is a named absence.** The record has a vocabulary for this (`DEC-042`, `DEC-111`): `null` plus the
   reason, never `0`, never an estimate standing in for a filed number.
3. **The platform states what the number is.** Every served valuation carries its inputs' provenance (source and
   as-of date per input), the assumption-set version it used, and a statement that it is an evaluation of the
   analyst's own inputs and not investment advice.
4. **A pattern says *when*, and never *whether*** (§3.5's own boundary rule, as updated). The detector reports a state,
   the geometry it measured and the tolerances it read — `CupForming`, `HandleForming`, `PivotCleared`, `NotAPattern` —
   with the same refusal vocabulary as every other read. It never produces a signal, a rating or a direction, it never
   enters the valuation composite, and it never becomes an order. A chart pattern cannot raise a price; only the
   analyst's authored assumptions can.

**Consequence for `WI-0068`.** The open item "the stock-price prediction recommendation" has a written answer in
PIQ 09 §1: value is a range and no optimal buy price is knowable. Whether that closes `WI-0068` is the lead's call
(§11, `D8`), not the agent's.

---

## 3. The arithmetic, as the platform would record it

### 3.1 Units, cadence and the TTM convention

The record stores **raw dollars and dollars per share** — no millions, no rounding to the document's illustrative
figures. The formula inputs are per-share; the model's statement fields are period totals, so every method converts
once, in one place, with `shares` stated.

The trap is the **cadence of the statement series**. `SecEdgarPayloadReader` builds one `FinancialPeriod` per period
*end date* from whatever 10-K and 10-Q facts the payload carries, so a series mixes annual and quarterly periods and
the `FiscalQuarter` label is the only signal. A valuation that summed "the last four rows" would add a fiscal year to
three quarters. The convention this design requires:

| Aggregate | Rule | When it is absent |
| :--- | :--- | :--- |
| **TTM revenue / net income / FCF / EPS** | four consecutive quarters when the record holds them (distinct end dates, each gap 60–110 days); otherwise the **fiscal-year stub** — the latest annual period plus the quarters filed after it, less the same quarters a year earlier (§3.1.1); otherwise the latest annual period as it stands, when that is the most recent row | no quarterly run, no stub, and no annual row → `absent: the record does not hold a trailing-twelve-month figure` |
| **Latest period** | the period with the greatest `PeriodEndDate` | no periods → absent |
| **Shares outstanding** | `TTM net income / TTM EPS` when both are positive and EPS ≠ 0; the SEC `CommonStockSharesOutstanding` concept once §5 adds it | a loss-making period or a zero EPS → absent (a negative share count is not a fact) |
| **Per share** | `value / shares`, using the same `shares` the assessment records | shares absent → the method is absent, not zero |
| **Price** | the last recorded bar's `Close` (never an intraday quote; the snapshot endpoint is refused upstream on this host — `WI-0208`) | no bars → absent |

Currency is the identity's `Currency`; mixing currencies is out of scope and a mismatched cohort is refused.

#### 3.1.1 The fiscal-year stub — what the record actually holds (`WAVE-4.1`, measured)

The first implementation summed four consecutive quarterly rows and produced **nothing** for `MSFT` and `NVDA`, which
have 31 and 33 recorded quarters. The reason is the shape of the source, not a defect in the read: **a 10-K reports a
fiscal year, not a fourth quarter**, so a filer's quarterly rows are Q1, Q2, Q3 of one year and then Q1 of the next —
the gap between Q3 and the following Q1 is about six months, and the consecutive-quarters rule correctly refuses it.

The recorded construction is therefore the standard one:

```
TTM = the latest annual period
    + the quarters filed after it (one to three, each within 60–110 days of the one before)
    − the same fiscal quarters a year earlier (matched on the fiscal label, ±45 days)
```

with two refusals that matter: no quarter after the annual period falls back to the **latest annual period as it
stands** (labelled as such, which is what `AAPL` reports today), and a **missing prior-year quarter refuses the whole
construction** — eleven months dressed as a year would be a different measurement. `MSFT`'s probe reads revenue
**346 445 M**, EPS **19.15**, DPS **3.71** and 7.45 B shares through exactly this arithmetic.

### 3.2 DCF (§3.1)

```
FCF_t   = FCF_0 × (1 + g)^t                          t = 1 … n
PV      = Σ FCF_t / (1 + r)^t  +  TV_n / (1 + r)^n
TV_n    = FCF_n × (1 + g_term) / (r − g_term)
value   = PV / shares
```

Conditions that make it **not assessable** (each with its own reason string): no TTM FCF; `r ≤ g_term` (a terminal
growth at or above the discount rate has no finite value — the formula divides by zero or a negative); `n` outside
1–15; shares absent. `g` and `r` come from the scenario row, `n` and `g_term` from the set (§5).

**Sensitivity is computed, not asserted.** The document claims ±1% on the discount rate or ±0.5% on terminal growth
moves the value "by 20% to 30%". The platform serves the grid — `r ∈ {−100bp, 0, +100bp}` × `g_term ∈ {−50bp, 0,
+50bp}` — as nine values with the measured percentage change against the base cell. If the document's claim holds on a
given record it will show up as a measurement; if it does not, the platform will say what it measured.

### 3.3 Multiples (§3.2)

```
peer P/E_i  = close_i / TTM EPS_i
peer P/S_i  = (close_i × shares_i) / TTM revenue_i
median      = the middle value, or the mean of the two middle values for an even count
equity      = TTM net income × median P/E          (or TTM revenue × median P/S)
value       = equity / shares
```

EV/EBITDA needs `enterprise value = market cap + total debt − cash` and `EBITDA = operating income + D&A`; the first
needs balance-sheet fields and the second needs D&A, so both wait for §5. The multiple is stated as **TTM and therefore
backward-looking** in the payload — the document's own §6 critique of commercial screens, applied to us.

The **cohort** is the peer set. Today it can only be the tracked rows — seven on this record, of which five are real
tickers (`WAVE-3.55`'s schedule probe) — and a median of three or four is thin. Rule: below **three** assessable peers
the multiple is not assessable, and the dispersion (min, max, count) is reported beside the median either way. The
cohort's basis (sector/industry of the tracked rows, or an explicit id list reusing `RiskCohort.Validate`'s two-to-ten
rule) is a day-one decision (`D4`).

### 3.4 Dividend Discount Model (§3.3)

```
D_1   = TTM DPS × (1 + g_div)
value = D_1 / (r − g_div)
```

`TTM DPS` is the sum of the `TradeBar.Dividend` events in the trailing twelve months (the Yahoo chart request already
asks for `events=div,split`, so an observed dividend is recorded as a fact); the statement-level DPS in §5 becomes the
cross-check. Conditions: no recorded dividend in the window → `absent: no dividend was recorded for this ticker`, which
is the honest answer for the growth companies the document says DDM does not suit; `r ≤ g_div` → absent. A
non-payer is **not** valued at zero.

### 3.5 Asset-based (§3.4)

```
value = (total assets − total liabilities − preferred equity − intangibles) / shares
```

Both balance-sheet terms are missing from the canonical model today (§4). `preferred equity` and `intangibles` are
*document-level* terms the platform has no fact for; when §5 adds the balance sheet it will not add these two, so they
are **authored** in the assumption set (0 is allowed *as an authored, visible 0*, recorded with the set that used it).
The result is labelled a liquidation floor, not a going-concern value — the document's own caveat.

### 3.6 The spectrum and the weighted value (§4)

For each scenario `s ∈ {Bear, Base, Bull}` the methods that are assessable produce a value; the **scenario composite**
is their weighted mean over the set's **authored method weights** — the sample workbook weights peer/DCF/DDM per company
(`0.4/0.4/0.2`, and `0.7/0/0.3` for the P/FFO case) — and the count of methods used is recorded so a two-method composite
cannot be mistaken for a four-method one. The weights are authored, never inferred, and the composite refuses when they
do not sum to 1 (`D7`, revised by the presentation review). One marked exception exists since `DEC-198`: the valuation pass may
record a **provisional default** from the form's starting values when a ticker has no set, flagged `IsPlatformDefault` and with a
reason saying so; the analyst's set supersedes it, and the board marks the row.

```
composite_s     = Σ_m (weight_m × value_m,s) / Σ_m weight_m over the methods assessable in s
weighted value  = Σ_s p_s × composite_s              (p_s authored; Σ p_s = 1)
dispersion      = the weighted standard deviation of composite_s
range           = [min composite_s, max composite_s]
agreement       = max(value_m,base) − min(value_m,base)   (how far the methods disagree)
```

**As built (`WAVE-4.5`, `WI-0248`, `DEC-184`).** `ValuationSpectrumCalculator` composes the four methods over one input record
and one cohort argument, and the definitions the formula block left open are now fixed and testable:

| Term | As the platform computes it | What travels with it |
| :--- | :--- | :--- |
| scenario composite | `Σ wₘ vₘ / Σ wₘ` over the methods that produced a value **and** carry a weight | the **method count** and the **weighted share** (`Σ wₘ`), so a two-method composite at 0.6 of the weights is not read as the whole opinion |
| the multiples' entry | **once per scenario**, at the first assessable price measure in the order P/E → P/S → EV/EBITDA (the last already crossed to equity) | the measure's own label; the three measures are never averaged with each other |
| weighted value | `Σ pₛ cₛ / Σ pₛ` over the scenarios that produced a composite | the scenario count and the probability mass used, so a missing scenario renormalises openly rather than understating the value |
| dispersion | the weighted standard deviation `√(Σ pₛ (cₛ − w)² / Σ pₛ)` about the weighted value, to four decimals | the count; a single scenario has zero spread, not an absence |
| range | `[min cₛ, max cₛ]` over the assessable composites | — |
| disagreement | `max(vₘ,base) − min(vₘ,base)` over the base case's composing methods, as an amount **and** as a percentage of the base composite | the count; one method disagrees with nobody (amount zero, count one) |
| the floor | **not weighted** — carried in the same table with a weight of zero | its own label, *Liquidation floor*, and the note that averaging it in would be a fourth opinion pretending to be a fourth measurement |
| a malformed contract | refused **before any arithmetic** when the authored weights or probabilities do not sum to one within `ValuationAssumptionRules.SumTolerance` | the sum it measured, in the refusal |
| the fingerprint | SHA-256 over the set fingerprint and version, the recorded aggregates that entered the arithmetic and the cohort's medians with their counts | the last recorded close is **outside** it: it enters no method's arithmetic |

A scenario with nothing assessable is `null` with its reason, never zero; the whole spectrum is one immutable
`ValuationAssessment` row naming the set id **and** version (`WI-0249`), served by `GET …/valuation` or recomputed by
`POST …/valuation/assessment` into a **new** row. No score, expectation, thesis state or recommendation is written by it
(`DEC-111`, `DEC-173`).

### 3.7 The margin of safety and the maximum price (§5.4)

```
maximum price = weighted value × (1 − margin of safety)
```

The margin is authored per opportunity. The document's two bands (10–15% for a stable business, 25–35% for a volatile
one) are **guidance text in the form**, not a default the platform applies. The last recorded close travels on the same
payload as a stated fact, and the distance between it and the maximum price is arithmetic — described as a distance,
never as a signal.

**As built (`WAVE-4.6`, `WI-0250`, `DEC-185`).** `ValuationMaximumPriceCalculator` applies the margin to the recorded
weighted value **and** to each recorded scenario composite, carrying the composite it multiplied; the read derives it from the
recorded row on every read, using the margin of the set **that row names** (never the current set's) and the record's last
close.

| Term | As the platform serves it | What travels with it |
| :--- | :--- | :--- |
| the headline | `weighted value × (1 − margin)`, rounded once at four decimals | the weighted value it multiplied and the margin it used |
| each scenario | `composite × (1 − margin)`, one row per recorded scenario | the composite and the scenario kind |
| the margin | the set's authored number, read from the set the assessment names | the set's version and fingerprint |
| the distance | `(maximum price − last close) / last close` as an amount and a percentage | the last close and its session; a direction **word** (`above` / `below` / `level`); a sentence that says *distance* and *not a signal* |
| an absent close | a named absence, never a zero distance | the maximum price is still served |
| the bands | 10–15% / 25–35% as **text** in every answer | no numeric band field exists |
| a margin outside `(0, 1)` | refused at authoring with **400** naming `marginOfSafety`, and refused again by the calculator for a set recorded before the rule | the margin measured, in the refusal |
| the disclosure | *the multiplication of the analyst's own inputs … the platform recommends nothing* | carried by every valuation answer; no field is named target, recommendation or rating |

### 3.8 The staged plan (§5.5)

```
plan = [ (allocation_1, price_1), (allocation_2, price_2), … ]   with Σ allocation = 100%
     | (amount, cadence, count)                                   an instalment plan
```

Two kinds, both arithmetic over authored numbers, both validated (allocations sum to 100%; prices are positive and
descending; a cadence is one of the named ones). The record states plainly that the platform places no order and holds
no position. A **synthetic ledger with fills** — what an earlier, withdrawn proposal called "synthetic execution" — is
*not* in PIQ 09 and is not part of this design; the backtest engine already replays rules over recorded bars for that
kind of question (`DEC-103`, `DEC-105`).

**As built (`WAVE-4.6`, `WI-0251`, `DEC-185`).** One immutable `ValuationExecutionPlan` row with a `Shape` discriminator;
the ladder is one JSON document (allocation percent, absolute price, authored discount), the instalment terms are columns. The
rules and what they refuse:

| Rule | What it refuses |
| :--- | :--- |
| `Σ allocation = 100%` within `0.0001` | a 33/33/24 ladder, naming **90** |
| prices positive and strictly descending | an ascending or repeated level, naming the pair |
| `price = weighted value × (1 − discount)` within `0.0001` | a price that is not the value less its stated discount, naming the rung and the implied price |
| cadence ∈ {`Monthly`, `Quarterly`, `SemiAnnual`, `Annual`} | free text, a blank cadence |
| count > 0, amount > 0 | a zero or negative instalment |
| one shape only | a ladder carrying instalment terms, or the reverse |
| the named assessment is the latest | **409** naming both ids, so a plan is never priced against a superseded value |
| the not-an-order statement | **stored on the row**, and asserted by a unit fact that no type or property in the plan path is a broker, an order, a fill or a position |

---

### 3.9 Pattern-based analytics — the cup and the handle (§3.5, `DEC-175`)

The specification's update adds a method that is not a valuation: it locates a **consolidation shape** in the recorded
bars and, when the shape is present, states where the breakout would be, what it would project and where the risk would
sit. The document's own boundary rule is the design constraint — *pattern-based signals must never replace fundamental
valuation*: the pattern says **when**, the fundamentals say **whether**.

**The geometry, measured over recorded sessions.** No indicator is computed; every quantity below is a maximum or minimum
over a named window of bars the record already holds.

| Term | Definition | Threshold | Source |
| :--- | :--- | :--- | :--- |
| rims (left, right) | the highest high in the first and last third of the cup window | right within **5%** of left | platform — the document says "equal recovery" |
| cup bottom | the lowest low between the two rims | — | document |
| cup depth | mean rim − bottom | **≥ 8%** of the rim, over **≥ 35** sessions | platform — the document gives no floor |
| U-shape, not a V | sessions within **15%** of the bottom, inside the middle of the cup | **≥ 5** such sessions | platform — the document rejects V-shaped spikes |
| prior uptrend | the rise into the left rim | **≥ 10%** | platform — the document requires "a prior uptrend" |
| handle low | the lowest low after the right rim, before the pivot | retraces **⅓ to ½ of the cup depth** | **document** |
| handle volume | mean handle volume vs the cup's last third | declining (≤ that mean) | **document** (direction); the ratio is the platform's |
| handle length | sessions from the right rim to the pivot | **3–26** | platform |
| pivot | the right rim's high, cleared by a close above it | — | **document** |
| breakout volume | the clearing session's volume ÷ the 50-session average up to it | **≥ 1.40×** (+40%) | **document** |
| projected target | pivot + cup depth | — | **document** |
| stop distance | (pivot − handle low) ÷ pivot | **5%–8%** for the setup to be a valid one | **document** |

Every tolerance the document states is the document's; every tolerance it leaves open is the **platform's own, and is
stated as such** — held in a versioned rule set whose identity and fingerprint travel in every response. That
distinction is the whole point of the method: an automated scan that hides its tolerances is exactly what the updated §6
now warns against.

**A state, not a signal.** Four states, each served with the measurement that produced it:

* `CupForming` — rims and depth measured; no handle yet.
* `HandleForming` — a handle inside ⅓–½ of the depth on declining volume; the pivot is not cleared.
* `PivotCleared` — a close above the pivot on ≥ 1.40× the 50-session average volume. The document calls this a confirmed
  breakout; the platform reports it as a fact about the recorded tape, in a field whose name says *cleared*, not *buy*.
* `NotAPattern` — with the first condition that failed named: depth, symmetry, U-shape, prior uptrend, handle
  retracement, handle volume, or handle length.

**The projections are arithmetic, and they are not a target price.** `pivot + depth` is the document's projection; the
platform serves it labelled as the pattern's own, beside — never instead of — the valuation's range. The stop is a
*distance* below the pivot, never an instruction.

**What it may never do.** Enter the composite (the updated §4 table does exactly that, and §9 records why the platform
will not); raise or lower a valuation; be reported when the recorded window is too short (a named absence); or be served
without its tolerances and its fingerprint.

---

## 4. What the record already holds, and what it does not

Measured against the canonical models on 2026-12-12 (file and field names are the code's).

| Input | Where it lives | State | Provenance |
| :--- | :--- | :--- | :--- |
| Price, volume, splits | `TradeBar.Close` / `Volume` / `SplitRatio` | **held** — 1 179 bars recorded for `AMZN` in the `WAVE-3.55` probe | recorded bar |
| Dividends | `TradeBar.Dividend` | **held where the provider returns the events** (Yahoo `events=div`) | recorded bar |
| Revenue, gross profit, operating income, net income, EPS | `FinancialPeriod` | **held** | recorded statement |
| Free cash flow | `FinancialPeriod.FreeCashFlow` = operating cash flow − capex | **held** | recorded statement |
| Capex, R&D, COGS, margins | `FinancialPeriod` | **held** | recorded statement |
| Statement history depth | `FinancialPeriod` | **held** — 75 periods recorded for `AMZN` | recorded statement |
| Consensus revenue/EPS estimates | `ConsensusPeriod` | **held** (estimates, never facts) | provider estimate |
| Sector / industry / currency | `SecurityIdentity` | **held** | provider profile |
| Market cap, P/E, beta, dividend yield, provider target | `MarketStatistics` | **effectively absent** — the Yahoo quote endpoint answers 401 (then 429) on this host (`WI-0208`); the row cannot be relied on | provider snapshot, refused |
| Shares outstanding | — | **absent** as a field; derivable from net income ÷ EPS (§3.1) and recordable from SEC `CommonStockSharesOutstanding` | derivation / statement |
| Total assets, total liabilities, total debt, cash | — | **absent** — no column, and the SEC reader maps only ten concepts | — |
| Depreciation & amortization (→ EBITDA) | — | **absent** — no column | — |
| Dividends per share (statement) | — | **absent** — no column (bar events are the only source) | — |
| Preferred equity, intangibles | — | **absent** and not proposed as facts — authored (§3.5) | — |
| Peer set | `SecurityIdentity.Sector`; explicit ids via `RiskCohort` | **partially held** — only for the tickers that are tracked | — |
| Pattern geometry (rims, cup bottom, handle low, pivot) | — | **derivable** from the recorded bars (§3.9); nothing to store | derivation |
| 50-session average volume | `TradeBar.Volume` | **derivable** from the recorded bars | derivation |
| Pattern tolerances | — | **absent by design** — the rule set's values are the platform's own where the document is silent, versioned and echoed in every response | authored/platform rule set |
| Growth, discount rate, terminal growth, multiple, probabilities, margin | — | **absent by design** — they are the analyst's, not the platform's | authored |

**The consequence, stated plainly:** of the document's four fundamental methods, **one** (DCF) is computable from
today's record, **two** (multiples, DDM) are computable in part, and **one** (asset-based) is not computable at all.
That is the finding `WAVE-4.1` exists to make visible and `WAVE-4.2` exists to fix.

### 4.1 Measured on the live record (2026-12-12)

Read through the running API (`/api/opportunities`, `…/financials`, `…/bars`) as `pm`, not inferred from the code. TTM
= the sum of the last four recorded *quarterly* periods (§3.1); shares = TTM net income ÷ TTM EPS.

| Symbol | Sector | Bars | Quarterly periods | Last close | TTM EPS | TTM revenue | Derived shares | **P/E** | **P/S** |
| :--- | :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `AAPL` | Technology | 1 179 | 28 | 338.65 | 8.44 | 458.39 B | 14.80 B | **40.12** | **10.93** |
| `MSFT` | Technology | 1 241 | 31 | 439.91 | 18.07 | 334.11 B | 7.45 B | **24.34** | **9.81** |
| `NVDA` | Technology | 1 241 | 33 | 127.53 | 8.85 | 350.69 B | 24.32 B | **14.41** | **8.84** |
| `AMZN` | Consumer Cyclical | 1 179 | 27 | 252.39 | 12.37 | 764.24 B | 10.90 B | **20.40** | **3.60** |
| `TSM` | Technology | 1 241 | **0** | 330.97 | — | — | — | — | — |
| `SMOKE-ZZ` | Technology | 8 | 0 | 106.50 | — | — | — | — | — |

Three findings this measurement adds to the plan:

1. **P/E and P/S are fully supported today for four tickers**, with no schema change and no authored parameter: the
   derived share counts come out at the companies' real magnitudes (14.8 B, 7.45 B, 24.3 B, 10.9 B) and the TTM sums
   at their real revenues. The **Technology cohort is `AAPL`/`MSFT`/`NVDA` → n = 3, median P/E 24.34, median P/S
   9.81** — exactly at the minimum, and `AMZN` has no peer at all under a sector cohort. That is `RSK-901` measured.
2. **`TSM` has 1 241 bars and zero statement periods**, and the cause is in the reader, not the provider: `FinancialPeriod`
   is only built from `10-K`, `10-Q` and `8-K` (`SecEdgarPayloadReader.FiledForms`), and a foreign private issuer files a
   **`20-F`**. Its facts are also tagged in `ifrs-full`, and the reader reads `us-gaap` only. "Fully supported" therefore
   needs the accepted forms and the taxonomy widened, or every methods read silently refuses a tracked ticker that has a
   full price history.
3. **The bars payload does not serve `Dividend`.** The model stores it (`TradeBar.Dividend`, written by the Yahoo reader
   from `events=div,split`), but `RecordedBarSeries` exposes only date, open, high, low, close and volume — so DDM has no
   read even where the fact is recorded. Exposing it is a small change and a prerequisite for any dividend arithmetic.


---

## 5. What would have to be added

### 5.1 Canonical statement fields (`FinancialPeriod`, a **Significant** change)

Seven **nullable** columns — nullable because `0` would be a fact claim the record cannot support ("not filed" and
"zero" would be indistinguishable, the `DEC-042` posture):

| Column | Type | Read from (SEC companyfacts concepts) | Used by |
| :--- | :--- | :--- | :--- |
| `TotalAssets` | `decimal?` | `Assets` | asset-based |
| `TotalLiabilities` | `decimal?` | `Liabilities` | asset-based |
| `TotalDebt` | `decimal?` | `LongTermDebtNoncurrent` + `LongTermDebtCurrent` (fallback `DebtCurrent`) | EV, EV/EBITDA |
| `CashAndEquivalents` | `decimal?` | `CashAndCashEquivalentsAtCarryingValue` | EV |
| `DepreciationAndAmortization` | `decimal?` | `DepreciationDepletionAndAmortization` | EBITDA |
| `SharesOutstanding` | `decimal?` | `CommonStockSharesOutstanding` (and `EntityCommonStockSharesOutstanding` as fallback) | per-share conversion |
| `DividendsPerShare` | `decimal?` | `CommonStockDividendsPerShareDeclared` (fallback `PaymentsOfDividendsCommonStock`) | DDM cross-check |

The reader extends its concept map from ten slugs to twenty-one (the seven fields, plus the debt, shares and dividend
fallbacks). **No backfill**:
periods recorded before the change read `null` and the valuation read names them, until a fill re-reads the statements
(`POST …/fill` already re-reads them).

Two things the change must not miss, both found on 2026-12-12:

* **The filing forms and the taxonomy.** `SecEdgarPayloadReader.FiledForms` accepts `10-K`, `10-Q` and `8-K` only, and
  the concept map is read from the `us-gaap` block only. A foreign private issuer files a **`20-F`** and tags its facts
  in **`ifrs-full`** — which is why `TSM` has 1 241 bars and zero statements. The widening adds `20-F`, `40-F` and
  `6-K` to the accepted forms and falls back to `ifrs-full` when `us-gaap` carries no facts. Without it, three of the
  tracked six can never be valued, and the read has no way to say so.
* **The precision convention has a blind spot.** `PersistenceConventions.ApplyDefaultDecimalPrecision` matches
  `property.ClrType == typeof(decimal)` only, so a **`decimal?`** property is skipped and lands as EF's default
  `decimal(18,2)` — the existing nullable scenario columns are already `decimal(18,2)` in the snapshot for exactly this
  reason. The seven new columns declare `HasPrecision(18, 4)` **explicitly** rather than widening six existing columns
  inside a valuation migration; the convention's blind spot is logged as its own item.


### 5.2 Two recorded tables, one plan table

| Table | What it is | Why it is a row and not a calculation |
| :--- | :--- | :--- |
| `ValuationAssumptionSet` (+ `ValuationScenario` children) | the analyst's numbers: horizon, terminal growth, margin, preferred/intangibles, and per scenario the probability, growth, discount rate, peer multiple, dividend growth | it is *authored* evidence; a re-run must reproduce the number from the set it used, and a revision must not rewrite history (`MoifWeightSet`'s posture, `DEC-115`) |
| `ValuationAssessment` | the computed spectrum, the composite, the weighted value, dispersion, agreement, the maximum price, the last close, the per-method values and absence reasons, the fingerprint, the rationale | the same posture as `ExpectationScenarioAssessment` and `OpportunityMetricAssessment`: `IsAssessable`, nullable scenario values, a fingerprint and a rationale, immutable once written |
| `ValuationExecutionPlan` | the staged plan (tranches as JSON, or the instalment terms), validated, attributed, and stating that it is not an order | a plan is an intention with an author and an instant; there is nothing to execute |

Versioning rule: one **active** set per opportunity; a replacement is a new version that supersedes (the old one stays
readable); an assessment records both the set id and its version, so a value can never be attributed to the wrong
inputs. Deleting a set is not offered — supersede it, as the weights are.

### 5.3 Migrations

Four, one per wave that adds storage: the seven columns in `WAVE-4.2` (migration **10**), the assumption set and its
scenarios in `WAVE-4.3` (**11**), the assessment in `WAVE-4.5` and the plan in `WAVE-4.6` — against the **nine** applied
when this design was written. Landing two tables in one wave is allowed and would make it three; the number follows what
is actually applied, and each wave records **both** counting conventions (`sys.tables` and `__EFMigrationsHistory`) with the
commands that produced them, per the validation index's convention.

**Measured (`WAVE-4.5`, `WI-0249`; `WAVE-4.6`, `WI-0251`).** The assumption set landed as migration **13**
(`WAVE43_ValuationAssumptions`, after `WAVE-4.15`'s groups and `WAVE-4.17`'s panel registry took 11 → 13), so the assessment is
**14** (`20261214111835_WAVE45_ValuationAssessments`) and the plan is **15**
(`20261214115921_WAVE46_ValuationExecutionPlans`) — not the 12 and 13 this section projected. Both stores carry **15**
migrations and **55** tables, and neither carries a Hangfire table today: the migrated schema *is* the 55, which is why the two
counts now agree instead of differing by the job runner's 11.

---

## 6. Routes and capabilities

| Route | Capability | What it answers |
| :--- | :--- | :--- |
| `GET /api/opportunities/{id}/valuation/inputs` | `Opportunity.Read` | every input the methods read, with value, as-of date, provenance, and the named absences |
| `GET /api/opportunities/{id}/valuation/cohort` | `Opportunity.Read` | the peer set, each peer's multiples, the median, the count and the dispersion |
| `GET /api/opportunities/{id}/valuation/assumptions` | `Opportunity.Read` | the active set and its version history |
| `POST /api/opportunities/{id}/valuation/assumptions` | `Thesis.Modify` | authors a new version; refuses a probability sum that is not 1, a missing parameter, a non-positive horizon |
| `POST /api/opportunities/{id}/valuation/assessment` | `Analytics.Execute` | computes and **records** the spectrum for the active set; moves no score and creates no expectation |
| `GET /api/opportunities/{id}/valuation` | `Opportunity.Read` | the latest assessment, or a named absence saying why there is none |
| `POST` / `GET /api/opportunities/{id}/valuation/plan` | `Thesis.Modify` / `Opportunity.Read` | the staged plan; no order is placed, and the payload says so |
| `GET /api/opportunities/{id}/technical/cup-and-handle` | `Opportunity.Read` | the pattern's state, its measured geometry, its projections, the rule set it was read with and the reason when it is not a pattern (§3.9) |
| `GET /api/valuation/board` | `Opportunity.Read` | one row per tracked ticker, in the sample workbook's column order: close, multiples, method values, bear/base/bull composite, weighted value, margin, maximum entry, required price change — a number or the named absence in every cell (`WAVE-4.11`) |

**No new capability is proposed** (`D6`): authoring is the same act as stating the thesis's own numbers
(`Thesis.Modify`, pm/admin), computing is the analytics the analyst already holds (`Analytics.Execute`), reading is
`Opportunity.Read`. That keeps the analyst able to *run* a valuation on the pm's assumptions and unable to author the
assumptions — the same split the thesis already has.

---

## 7. The surface

| Where | What | Why there |
| :--- | :--- | :--- |
| Thesis workbench (`/workbench/thesis/{id}`) | the full panel: the assumption form (gated on `Thesis.Modify`), the method × scenario table, the range strip, the sensitivity grid, the composite, the margin-of-safety arithmetic, the tranche ladder, the provenance footer | the thesis is where the analyst's own assumptions already live; a valuation is that thesis priced |
| Opportunity detail (`/opportunities/{id}`) | a compact block: composite base, the maximum price at the recorded margin, the last close, and the link — or a named absence pointing at the form | the first thing a reader wants when they open a ticker |
| The price chart (`PiqPriceChart`, TradingView candles) | the pattern drawn over the bars it was measured on: the two rims, the cup bottom, the handle, the pivot line and the projected target — only when a detection says so, and labelled with its rule set | the shape is a geometry, and a geometry belongs on the chart that drew the bars (`WAVE-4.10`) |
| **The board** (`/valuation`, one row per tracked ticker) | the sample workbook's first sheet: 16 columns carrying the whole decision, a range strip per row, and beneath it the technical context and the three entry tiers | the cross-company question is the one a reader actually asks first; the workbook already proved the column order (`WAVE-4.11`) |
| **The workbook** (export) | the six-sheet shape — summary, inputs, peers, scenarios, calculations, method & sources — built from the recorded assessment | some readers will always want Excel; the export is a projection of recorded values, never a second calculation (`WAVE-4.12`) |
| Diagnostics | one activity per authored set and per assessment (`PiqDiagnostics.BeginActivity`) | the `DEC-147` precedent; an assessment is an action with calls |

No charting package is procured for this: the range strip and the sensitivity grid are tables and a hand-written SVG
over the 28 theme tokens (`DEC-063`, `DEC-132`). If a chart is wanted later it is the existing ApexCharts arm and its
palette contract (`WI-0170`).

---

## 8. What the platform refuses to do

| Refusal | Why | How a reviewer checks it |
| :--- | :--- | :--- |
| Infer a growth rate, discount rate, probability, multiple or margin | it would be an ungrounded number wearing a fact's clothes (`DEC-111`) | a unit fact asserts the create call refuses a blank parameter, and no code path supplies a default |
| Substitute `0` for a missing fact | zero is a measurement; absence is not | every absence carries a reason string; the read asserts `null` + reason |
| Say "buy", "sell", "target", "recommendation" or a rating in its own voice | the charter's non-goal | a contract fact asserts the payload exposes no such field and that the disclaimer field is present |
| Enter an order, hold a position, simulate a fill | not this system's job; a backtest already exists for replay questions | no route, no table, and the plan payload says so |
| Present a provider's consensus target as its own | PIQ 09 §6's critique | the external figure is labelled and excluded from the composite |
| Call a chart pattern a signal, a confirmation or a recommendation | the updated §3.5 says *when*, the fundamentals say *whether*; the charter forbids the rest (`DEC-111`) | the detector serves a **state** and its geometry; a contract fact asserts no field is named signal, buy, breakout-confirmation or recommendation |
| Let a pattern move a valuation | a shape cannot raise a price; only the analyst's authored assumptions can | the pattern route and the composite read different services; a unit fact asserts the composite never reads a pattern |
| Rewrite a recorded assessment | a value must stay reproducible | the assessment is immutable; a re-run writes a new row |

---

## 9. Two defects in the specification's exemplar table

Recorded so that the first session does not treat the document's numbers as acceptance tests.

1. **The composite rows do not reconcile with the method rows.** §4's table shows method values of 75/80/70/60 (bear),
   100/105/90/65 (base) and 130/125/110/70 (bull), whose means are **71.25 / 90.00 / 108.75**; the composite row states
   **72.50 / 97.50 / 122.50**. The probability-weighted composite of the *stated* composite row is 95.00
   (0.3 × 72.50 + 0.5 × 97.50 + 0.2 × 122.50), which is where the document's "$95.00" comes from — so the row is
   internally consistent with itself and not with the four methods above it. The exemplar is illustrative; the
   platform's answer will be the arithmetic over the values it assessed, and it will not reproduce $95.00.
2. **The sensitivity claim is a claim.** "±1% discount rate or ±0.5% terminal growth changes the value by 20% to 30%"
   is not a property of the formula; it is a property of a particular input set. The platform measures the grid (§3.2)
   and reports it.
3. **The updated §4 puts a timing pivot in a valuation table.** The new row reads *"Pattern-Based Technical Pivot
   (Cup & Handle) | $78.00 (Handle Base) | $98.00 (Handle Pivot) | $120.00 (Pattern Projection)"* — three **price
   levels**, in the columns the four valuation methods use for **estimated values**. Its geometry is internally
   consistent (rim 98, cup bottom ~76, so depth 22 and target 98 + 22 = 120), which is exactly why a reader could
   mistake it for a fifth valuation. It is not one: it is the shape's own arithmetic. The platform serves it beside the
   spectrum and never inside it, which also means its row cannot be used to reconcile the composite — with five rows the
   means would be 71.25 / 90.00 / 108.75 for the four methods and 72.60 / 91.60 / 111.00 including the pivot, against
   the stated 72.50 / 97.50 / 122.50, so the unreconciled table stays unreconciled.

Neither defect blocks anything. Both are the reason the acceptance criteria are written as *"the recorded number is
reproducible from the recorded inputs"* rather than *"the number matches PIQ 09"*.

---

## 10. Traceability

Requirement identifiers are **proposed** in the `REQ-9xx` block (the `REQ-###` standard's next free range; `REQ-001` is
the only one in use). They exist so a closure record can name the requirement a work item satisfied.

| PIQ 09 | Requirement | Where it lands |
| :--- | :--- | :--- |
| §1 the premise | value is a range; no knowable optimal price | `REQ-901`; the whole design; answers `WI-0068`'s question |
| §2 method matrix | seven methods, their limits | `REQ-902`; §1's table; the refusals in §8 |
| §3.1 DCF | PV + terminal value + sensitivity | `REQ-903`; `WAVE-4.4` |
| §3.2 multiples | P/E, EV/EBITDA, P/S vs a peer median | `REQ-904`; `WAVE-4.1` (cohort), `WAVE-4.2` (EV), `WAVE-4.4` |
| §3.3 DDM | Gordon | `REQ-905`; `WAVE-4.4` |
| §3.4 asset-based | net tangible floor | `REQ-906`; `WAVE-4.2`, `WAVE-4.4` |
| §4 scenarios | bear/base/bull + weighted composite | `REQ-907`; `WAVE-4.3` (the authored set), `WAVE-4.5` |
| §5.1–5.3 workflow | fundamentals, several methods, ranges | `REQ-908`; `WAVE-4.1`–`WAVE-4.5` |
| §5.4 margin of safety | maximum price | `REQ-909`; `WAVE-4.6` |
| §5.5 execution tactics | staged plan, DCA | `REQ-910`; `WAVE-4.6` |
| §5.6 reassessment | on assumptions, not price | `REQ-911`; `WAVE-4.8` |
| §6 commercial tools | external labelling, TTM bias | `REQ-912`; `WAVE-4.1`, `WAVE-4.8` |
| §2, §3.5 pattern-based analytics | the cup and the handle as a recorded geometry, with its tolerances | `REQ-913`; `WAVE-4.9` |
| §3.5 pivot, projection, stop | the breakout pivot, the projected target and the stop distance | `REQ-914`; `WAVE-4.9` |
| §3.5 boundary rule, §5 step 5 | the pattern says when, never whether; it never enters the composite | `REQ-915`; `WAVE-4.9`, `WAVE-4.10` |

---

## 11. Open questions for the lead

| Id | Question | Recommendation |
| :--- | :--- | :--- |
| `D1` | Does the platform compute a *maximum buy price* and a staged plan, as the arithmetic of the analyst's own inputs and parameters? | yes, with the labels in §2; this is the one decision nothing else can proceed without |
| `D2` | Is PIQ 09 a new **Stage 4** (`WAVE-4.1`…`4.8`, `EPIC-401`…`406`)? | yes — Stage 3's roadmap is exhausted and PIQ 09 is a new source specification |
| `D3` | Is technical analysis out of the chart, as the document's *original* §2 argued? | **superseded by `DEC-175`**: the updated document admits **pattern-based analytics** (the Cup and Handle) with a boundary rule, and keeps **technical indicators** as context only. The detector is in scope; the indicator suite is not |
| `D4` | What is the peer cohort, and the minimum? | the tracked tickers in the same sector/industry, minimum 3, dispersion always stated |
| `D5` | Do the seven nullable statement columns land (a `Significant` change: ADR + migration)? | yes, or three of four methods stay unassessable by construction |
| `D6` | Which capabilities? | reuse `Thesis.Modify` to author, `Analytics.Execute` to compute, `Opportunity.Read` to read; no new capability |
| `D7` | Equal method weights, or authored ones? | **authored per company** — the sample workbook's `0.4/0.4/0.2` and `0.7/0/0.3`; the composite refuses when they do not sum to 1 |
| `D8` | Does PIQ 09 §1 close `WI-0068`? | yes — the recommendation it was waiting for is "a range, never a point" |
| `D9` | Is a synthetic ledger with fills in scope? | no — PIQ 09 asks for a plan, and the backtest already replays fills |
| `D11` | Does the read-only technical context the sample workbook shows — distance from MA-50/MA-200, RSI-14 — come in, given `DEC-175` keeps indicators out? | **yes, as context**: the two distances and RSI-14 as a stated indicator, labelled, never a signal, never in the composite (`WAVE-4.11`) |
| `D12` | How is the workbook produced, given no spreadsheet package ships today? | **a CSV export first** (no dependency); a package only on a separate sign-off (`WAVE-4.12`) |
| `D10` | What are the pattern's tolerances, where the document gives none — authored by the analyst, or stated by the platform? | **the platform states them**, in a versioned rule set whose identity and fingerprint travel in every response; the document's own figures are used wherever it gives one, and every other value is labelled as the platform's. The analyst may override any tolerance, and the response records the values used |

Each accepted decision is recorded in `docs/handoff/decisions-log.md` before the code it governs. The same table, with
the wave each belongs to, is `docs/handoff/Stage-4-Valuation-Kickoff.md` §6 — that file is the authority for the
numbering.
