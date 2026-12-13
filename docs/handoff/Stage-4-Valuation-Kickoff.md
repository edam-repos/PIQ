# Stage 4 — Valuation Discipline (PIQ 09): the plan, and the kickoff brief for `WAVE-4.1`

**Prepared**: 2026-12-12 · **Status**: **opened** — `D1` and `D2` were answered by the lead on 2026-12-12 ("all three
sessions — approve the migration too"), recorded as `DEC-173` and `DEC-174`; **`WAVE-4.1` is `DONE`** (closure:
`docs/handoff/Wave-4-1.md`), and `WAVE-4.2` opens at `WI-0241` (`READY`).
**Source**: `docs/overview/PIQ 09 Ticker Price Calculation Methods.docx` · **Design**: `docs/architecture/PIQ-09-Ticker-Price-Calculation-Methods.md`
**Proposed extent**: `Stage 4` · wave range `WAVE-4.1` … `WAVE-4.17` · item range `WI-0239` … `WI-0275` (37 items, 2 of them
carried)
**Updated 2026-12-12** for the PIQ 09 revision: §3.5 *Pattern-Based Analytics (Cup and Handle)* is added, matrix and
workflow Step 5 are rewritten, and `DEC-175` admits the pattern as a recorded geometry (`WAVE-4.9`/`WAVE-4.10`).
**Updated again** after the presentation review of `docs/reference/PIQ-09-Ten-Company-Valuation-Sample.xlsx`: the board,
the technical context, the tiers and the workbook export join as `WAVE-4.11`/`WAVE-4.12`, and `D7` is revised to authored
method weights.
**Backlog**: `docs/backlog/backlog-index.md` § *Stage 4* — the eight wave sections and their `PROPOSED` items.

> **Read this first.** Nothing in this stage may be designed before `D1` (§6) is accepted by the lead, because `D1` is
> the charter question: does the platform compute a *maximum buy price* and a *staged plan* as the arithmetic of the
> analyst's own inputs? The whole plan is that arithmetic and nothing more; if the answer is no, the plan shrinks to
> `WAVE-4.1` and `WAVE-4.4`'s read-only half.

---

## 1. Open the session like this

1. `AGENTS.md` — §3 (authority), §4 (guardrails), §7 (one wave, one session), §9 (DoD).
2. `docs/project-specifications.md` — the technology baseline; this stage adds **no package**.
3. `docs/architecture/PIQ-09-Ticker-Price-Calculation-Methods.md` — the design: the seven methods, the formulas as the
   platform would record them, the input inventory with its gaps, and the refusals.
4. `docs/backlog/backlog-index.md` § *Stage 4* — the eight waves and the 17 items with their acceptance criteria.
5. `docs/handoff/current-handoff.md` — the gate numbers and the running system.
6. This file — the sequencing, the decisions, the traps and the first three moves.
7. The code the stage extends: `src/PIQ.Domain/Models/`, `src/PIQ.Domain/Analytics/`, `src/PIQ.Application/Analytics/`,
   `src/PIQ.WebAPI/Endpoints/`, `src/PIQ.Client.Shared/`, `src/PIQ.Client.Wasm/Pages/WorkbenchThesis.razor`.

The original Word document is the Level-3 authority for *what* is being computed. Where this plan and the document
disagree, the document wins on method and the charter wins on what may be said — and the conflict is reported, never
silently resolved.

---

## 2. Scope

### 2.1 The waves

| Wave | Epic | Name | Items | Size | Exit criterion (one line) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `WAVE-4.1` | `EPIC-401` | What a Valuation May Read | `WI-0239`, `WI-0240` | M | the record states, per method, what it can support and why — with no provider call |
| `WAVE-4.2` | `EPIC-401` | The Balance Sheet the Methods Need | `WI-0241`, `WI-0242` | L · **Significant** | the seven statement facts exist as nullable columns, mapped, migrated, and read as absent until refilled |
| `WAVE-4.3` | `EPIC-401` | The Assumptions Are Authored and Versioned | `WI-0243`, `WI-0244` | L · **Significant** | an authored set is immutable, versioned, audit-attributed, and refuses every blank parameter |
| `WAVE-4.4` | `EPIC-402` | The Four Methods | `WI-0245`, `WI-0246`, `WI-0247` | L | DCF (with a measured sensitivity), multiples, DDM and asset-based each compute or name their absence |
| `WAVE-4.5` | `EPIC-403` | The Spectrum and the Recorded Assessment | `WI-0248`, `WI-0249` | M | one recorded row reproduces the whole spectrum from its own inputs and fingerprint |
| `WAVE-4.6` | `EPIC-404` | The Buy Arithmetic and the Staged Plan | `WI-0250`, `WI-0251` | M | the maximum price and the staged plan are arithmetic over authored numbers, labelled, with no order — the tactics of §2 now that §5.5 belongs to the pattern |
| `WAVE-4.7` | `EPIC-405` | The Valuation Surface | `WI-0252`, `WI-0253` | L | the panels render the assessment and its provenance, and the render check asserts them |
| `WAVE-4.8` | `EPIC-406` | What Changed, and What Did Not | `WI-0254`, `WI-0255` | M | a reassessment names what moved and what did not; an external figure is labelled external |
| `WAVE-4.9` | `EPIC-407` | The Cup and the Handle | `WI-0257`–`WI-0259` | M | the shape is measured over recorded bars and served as a **state** with its geometry, its projections and every tolerance named |
| `WAVE-4.10` | `EPIC-407` | The Pattern on the Chart | `WI-0260` | S | the geometry is drawn over the bars it was measured on, and nothing is drawn when it is not a pattern |
| `WAVE-4.11` | `EPIC-405`, `EPIC-408` | The Valuation Board | `WI-0262`, `WI-0263` | L | one row per tracked ticker carries the whole decision — composite, margin, maximum entry, required price change — with the technical context and the tiers beneath it |
| `WAVE-4.12` | `EPIC-408` | The Workbook | `WI-0264` | M | the recorded assessment in the sample workbook's six-sheet shape, every cell traceable |
| `WAVE-4.13` | `EPIC-105`, `EPIC-111` | Only What Exists | `WI-0265`–`WI-0267` | M | no user-facing surface lists or opens a row that is not a useful security; the gates opt in and the junk row is gone |
| `WAVE-4.14` | `EPIC-111` | The Space Between Controls | `WI-0268`, `WI-0269` | M | one spacing rule for adjacent controls, applied everywhere and measured by the render check |
| `WAVE-4.15` | `EPIC-105` | The Groups | `WI-0270`, `WI-0271` | M · **Significant** | a named set of tracked tickers, many-to-many, with active/inactive/retired and an audit — `DEC-176` before the first column |
| `WAVE-4.16` | `EPIC-111`, `EPIC-105` | The Group Editor and Its Consumers | `WI-0272`, `WI-0273` | M | the reads take a group, and the editor is an icon and a modal that adds no panel and no layout

**Why this order.** Each wave consumes only what the wave before it produced: the input read proves the gap, the schema
fills it, the authored set gives the methods their parameters, the methods give the spectrum its numbers, the spectrum
gives the buy arithmetic its base, the panels show what the arithmetic says, and the reassessment compares two
recorded answers. No wave opens on an assumption a later wave would overturn.

**Where the session may split.** `WAVE-4.4` is the only three-item wave. If the session's budget is spent after
`WI-0246`, the honest move is to close `WAVE-4.4` with two items and open `WAVE-4.4-Refinement` for `WI-0247` — said
out loud at the time, not discovered at the close (`AGENTS.md` §7).

**Where it may be trimmed.** `WAVE-4.8` is the only wave that can be dropped without breaking a predecessor. If the
lead stops at the surface, everything before it still stands.

### 2.2 Out of scope, and already logged rather than absorbed

| Not in this stage | Why | Where it lives |
| :--- | :--- | :--- |
| Technical **indicators** (moving averages, trendlines, volume profiles) | the updated §2 keeps them as context, not as a price method; the recorded moving-average line already exists | `WI-0102` (delivered) |
| A pattern treated as a signal, a rating or an entry order | `DEC-175`: the pattern says *when*, the fundamentals say *whether* — and the platform says neither as advice | `AGENTS.md` §1, `DEC-111` |
| A synthetic ledger with fills, positions, paper P&L | not in PIQ 09; the backtest already replays rules over recorded bars | `DEC-103`, `DEC-105` |
| Real orders, broker integration, routing | the platform's core non-goal | `AGENTS.md` §1 |
| Portfolio-level valuation or weights | there is no portfolio entity (`DEC-106`) | `WI-0137` |
| Bulk history or a wider peer universe | it is a provider-quota decision, not a valuation one | `WI-0136` |
| The market snapshot as a required input | the endpoint is refused upstream on this host | `WI-0208` |
| Architecture docs for PIQ 01/03/08 | a separate documentation item, still waiting on its trigger | `WI-0067` |
| The price-prediction recommendation | **PIQ 09 §1 answers it**; closing it is the lead's call | `WI-0068`, `D8` |

---

### 2.3 Measured before the first session (2026-12-12)

The live record was read through the API as `pm` before this plan was accepted, because the answers decide how much of
the work is storage and how much is arithmetic. The numbers are in
`docs/architecture/PIQ-09-Ticker-Price-Calculation-Methods.md` §4.1; the consequences:

* **P/E and P/S are already fully supportable** for `AAPL`, `MSFT`, `NVDA` and `AMZN`, with no schema change and no
  authored parameter — the sector cohort is `AAPL`/`MSFT`/`NVDA` (n = 3, median P/E 24.34), and `AMZN` has no peer.
* **`TSM` has 1 241 bars and zero statements** because the reader accepts `10-K`/`10-Q`/`8-K` and `us-gaap` only, and a
  foreign private issuer files a `20-F` tagged in `ifrs-full`. Widening that belongs to `WAVE-4.2`, not a later wave.
* **No read serves `TradeBar.Dividend`** — the model stores it, `RecordedBarSeries` drops it. DDM cannot begin until a
  read exposes it (`WI-0239`).
* **The precision convention skips `decimal?`**, so the seven new columns must declare their precision explicitly
  (`WAVE-4.2`).

**Shortest path to full support for multiples, DDM and asset-based** — three sessions, not eight, if that is the
priority:

| Session | Re-cut | What it makes fully supported |
| :--- | :--- | :--- |
| A | `WAVE-4.1` narrowed to `WI-0240` plus the dividend read — **`DONE` 2026-12-12** | **P/E and P/S** — median over the sector cohort, dispersion, absence below three peers. Delivered with the input read (`WI-0239`) and the fiscal-year stub; probe: `AMZN?peers=AAPL,MSFT,NVDA` → P/E median **22.97**, P/S **9.46**, n = 3 |
| B | `WAVE-4.2` (`WI-0241`, `WI-0242`) | **EV/EBITDA**, the asset floor's facts, statement DPS, the direct share count — one `Significant` migration, authorized by `DEC-174` |
| C | `WAVE-4.3`'s parameters plus `WAVE-4.4`'s three calculators and one route | **DDM** and **asset-based** compute and are recorded; DCF rides along free |

`WAVE-4.5`–`4.8` (spectrum, buy arithmetic, surface, reassessment) wait until an assessment exists to show and compare.

---

## 3. What already exists — do not rebuild it

| Capability | Where | Why it matters here |
| :--- | :--- | :--- |
| Recorded bars, statements, consensus, identity | `TradeBar`, `FinancialPeriod`, `ConsensusPeriod`, `SecurityIdentity`; the bar and statement reads already served | the only facts a valuation may read |
| A recorded assessment row with `IsAssessable`, nullable scenario values, a fingerprint and a rationale | `ExpectationScenarioAssessment`, `OpportunityMetricAssessment` | **copy this shape** for `ValuationAssessment`; it is the platform's answer to "a number with its evidence" |
| Versioned, never-rewritten authored values | `MoifWeightSet` (`DEC-115`) | the assumption set's posture: supersede, never edit |
| Authored content with an attributed revision | `ThesisContentRevision`, `POST /api/thesis` | the audit shape for a written-in-by-a-person record |
| Cohort parsing and validation | `RiskCohort.Validate`, `CohortQuery.TryParse` | the peer set's two-to-ten rule, reused rather than reinvented |
| Recompute-on-read with a fingerprint | `MovingAverageSeries` (`DEC-078`) | the sensitivity grid and the derived aggregates follow it |
| Equal-weight, stated-basis analytics | `SectorConcentration` (`DEC-106`, `DEC-107`) | the composite's equal-weight rule is the same written basis |
| Capability gate and audit | `PiqCapabilities`, `SecurityAuditEvent`, `Actor(http)`, `PiqClientCapabilities` | `Thesis.Modify` for authoring, `Analytics.Execute` for computing, `Opportunity.Read` for reading |
| Client shell, panels, collapse, tables, theme tokens, diagnostics | `PiqMainLayout`, `section.piq-panel`, `piq-collapse.js`, `.piq-table`, `PiqDiagnostics` | the new panels use these; **no new chart package** (`DEC-132`) |
| The price chart and the moving-average line | `PiqPriceChart` (TradingView candles), `js/piq-price-chart.js`, `MovingAverageSeries` (`DEC-078`) | where the Cup and Handle is drawn (`WAVE-4.10`); the pattern's geometry arrives from the server, exactly as the MA line's does |
| A recorded rule set with its fingerprint | `BacktestRuleSet`, `RecordedBacktest` (`DEC-103`) | the posture the pattern's tolerances follow (`D10`): immutable, versioned, named in every result |
| **The presentation the lead likes** | `docs/reference/PIQ-09-Ten-Company-Valuation-Sample.xlsx` (six sheets: summary, inputs, peers, scenarios, calculations, method & sources) | `WAVE-4.11`/`WAVE-4.12` reproduce its columns, its scenario block and its block of tiers; its **blue = sourced / yellow = analyst** convention becomes provenance per value instead of colour |
| The render gate | `tools/Invoke-ClientRenderCheck.ps1` (`DEC-131`) | the surface's evidence |
| The fill action that re-reads statements | `POST /api/opportunities/{id}/fill` (`DEC-168`) | how the new columns get filled on an existing row |

**Conventions to follow.** Pure calculators live in `src/PIQ.Domain/Analytics/` with no `DateTime.Now` (a clock is
passed in), no `decimal` rounding until the boundary, and an `IsAssessable` + reason shape. Endpoints stay thin
(`src/PIQ.WebAPI/Endpoints/`, one file per surface). The client never computes a valuation; it binds what the server
recorded (`DEC-035`, `DEC-090`).

---

## 4. Design constraints that bind this stage

1. **No inferred parameters.** Every growth rate, discount rate, terminal growth, peer multiple, dividend growth,
   probability, margin of safety, preferred-equity figure and intangible deduction is **authored** and recorded with its
   author and version. A blank is a `400`, never a `0`. (`DEC-111`, and §2 of the architecture record.)
2. **A missing fact is `null` + a reason.** Never `0`, never a stand-in. New columns are `decimal?` for this reason.
3. **The result is arithmetic over the analyst's inputs, and says so** in the payload and on the panel. No field may be
   named a target, a recommendation, a rating or a direction (`DEC-111`).
4. **No order, no position, no fill.** The plan is a record of an intention. `WAVE-4.6` writes no execution path.
5. **A recorded assessment is immutable.** A re-run writes a new row naming the set and version it used.
6. **TTM is defined once** (`§3.1` of the architecture record) and shared by every method; a series that mixes annual
   and quarterly periods may not be summed by row count.
7. **The external figure stays external.** A provider's consensus target is labelled as such and never enters the
   composite (PIQ 09 §6).
8. **No package.** The range strip and the sensitivity grid are tables and a hand-written SVG over the 28 tokens
   (`DEC-063`, `DEC-132`).
9. **The example numbers in PIQ 09 are illustrative, not acceptance tests** (§9 of the architecture record: the
   document's own composite rows do not reconcile with its method rows).
10. **Reads cost nothing.** No route in this stage calls a provider; the probe asserts it.

---

## 5. Configuration & secrets

**None.** This stage adds no environment variable, no connection string, no credential, and no compose service. The
new tables are in the system of record the host already holds, applied by the operator's `dotnet ef database update`.
The `.env` pattern (`DEC-120`) is untouched; a secret appearing in a diff is a defect in the wave.

---

## 6. Decisions to take at the start of the session

`D1` and `D2` are **Level-1** and are accepted before anything else; they become `DEC-173` and `DEC-174` (or one
decision carrying both). The rest are accepted at the wave open they belong to.

| Id | Decision | Recommended answer | When |
| :--- | :--- | :--- | :--- |
| `D1` | Does the platform compute a maximum buy price and a staged plan, as the arithmetic of authored inputs, labelled as the analyst's own? | **yes** — it is the only reading of PIQ 09 that is inside the charter; `DEC-111` is amended for valuation only | before `WAVE-4.1` |
| `D2` | Is PIQ 09 a new **Stage 4** (`EPIC-401`…`406`, `WAVE-4.1`…`4.8`, `WI-0239`…`WI-0255`)? | **yes** — Stage 3's roadmap is exhausted and this is a new source specification | before `WAVE-4.1` |
| `D3` | Technical indicators and pattern analytics | **superseded**: `DEC-175` admits **pattern-based analytics** (the Cup and Handle) as a recorded geometry and keeps **indicators** out. `WAVE-4.9`/`4.10` | `WAVE-4.9` |
| `D4` | The peer cohort: tracked tickers in the same sector/industry, minimum 3, dispersion always stated | agree; an explicit id list stays available for a thin sector | `WAVE-4.1` (`DONE`) |
| `D5` | The seven nullable statement columns and the SEC mapping (a **Significant** change: ADR + migration) | yes — otherwise three of four methods are unassessable by construction | `WAVE-4.2` |
| `D6` | Capabilities: `Thesis.Modify` to author, `Analytics.Execute` to compute, `Opportunity.Read` to read; **no new capability** | agree — the analyst runs analytics on the pm's numbers, as the thesis already works | `WAVE-4.3` |
| `D7` | Equal method weights, or authored ones? | **revised by the sample workbook**: the weights are **authored per company** — the workbook uses peer/DCF/DDM 0.4/0.4/0.2 and, for PSA, 0.7/0/0.3 — and the composite refuses when they do not sum to 1 | `WAVE-4.3` |
| `D8` | Does PIQ 09 §1 close `WI-0068`? | yes — the recommendation it waited for is "a range, never a point" | `WAVE-4.1` |
| `D9` | Confirm no synthetic ledger, no fills, no positions in this stage | agree | `WAVE-4.6` |
| `D10` | The pattern's tolerances where the document gives none: authored by the analyst, or stated by the platform? | **the platform states them** in one versioned rule set, the document's figures where it gives them and labelled as the platform's where it does not; the analyst may override, and every response records the values used | `WAVE-4.9` |
| `D11` | The sample workbook shows **RSI-14** and the 50/200-day distance beside the money columns. `DEC-175` keeps technical indicators out — is this one in? | **a read-only technical-context block**: the distance from MA-50 and MA-200 (both already computed) and RSI-14 as a *stated* indicator, labelled context, never a signal, never in the composite | `WAVE-4.11` |
| `D12` | How is the workbook produced, given the platform ships no spreadsheet package? | **a CSV export** first (no dependency), assembled by the reader; a package (`ClosedXML` or Python `XlsxWriter`) only on a separate sign-off | `WAVE-4.12` |
| `D13` | Who may create and edit a group, given the analyst is read-mostly? | **`Opportunity.Update`** (pm/admin): a group is shared organizational data, not a browser preference. An analyst reads groups, and the editor names the capability instead of offering a button the server refuses. A **personal, owner-scoped** model would need an ownership column and its own decision | `WAVE-4.15` |
| `D14` | Is retirement reversible? | **yes** — retire keeps the membership and the reason for the record, takes the group out of every selector, and a restore returns it to its previous state (the archive posture, `DEC-146`) | `WAVE-4.15` |
| `D15` | Is "dev" a separate identity, or does `Administration.Manage` cover both? | **admin covers both** for now: promotion is an administrator act. A `Development.Manage` capability would be its own decision and its own column | `WAVE-4.17` |`n| `D14` | Is retirement reversible? | **yes** — retire keeps the membership and the reason for the record, takes the group out of every selector, and a restore returns it to its previous state (the archive posture, `DEC-146`) | `WAVE-4.15` |

Each accepted decision is recorded in `docs/handoff/decisions-log.md` **before** the code it governs (`AGENTS.md` §4).

---

## 7. Environment & verified commands

The gate numbers below are the ones **recorded at the close of `WAVE-3.55`**. They were **not re-run** for this plan —
nothing in this document changed a source file. The next session runs them before it claims anything.

| Command | Recorded result (2026-12-12) |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `dotnet build tests/PIQ.UnitTests -c Debug` then `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **829 passed / 0 failed** |
| the same for `PIQ.IntegrationTests` / `-Suite Integration` | **193 passed / 0 failed** |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity admin` | 20 routes / 132 assertions, exit 0 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | 19 / 126 |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (analyst) | 18 / 97 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | 14 claims |
| `pwsh -File tools/Verify-SessionSeam.ps1` | 7 checks, exit 0 |
| image | `piq/webapi:3.3.76` |

`dotnet test` cannot start the VSTest host in this environment (`WI-0073`, `DEC-050`); `tools/Run-PiqTests.ps1` runs the
suites in-process from the **Debug** output, so build Debug first and read the printed build timestamp.

The running system for a probe: `docker compose -f compose.hosted.yaml up -d --force-recreate api` → http://localhost:5100,
sign in as `admin` / `pm` / `analyst`; Settings → About shows the bundle build.

---

## 8. Traps that have already bitten

| Trap | What to do |
| :--- | :--- |
| `0` is not an absence | every new financial column is `decimal?`; a `0` default would claim a filed zero the record cannot prove |
| The SEC statement series mixes annual and quarterly periods | apply the TTM rule once, in one place; never sum "the last four rows" |
| A loss-making period makes `net income / EPS` meaningless | derive shares only when both are positive; otherwise absent |
| The Yahoo quote endpoint is refused on this host (401/429) | never require `MarketStatistics`; take the price from the last recorded bar and say so |
| A new service registered only on the scheduler path is missing when the scheduler is off | register in `AddPiqApplication` (`WAVE-3.54`'s startup failure) |
| `dotnet test` cannot start; the suites run in-process | `tools/Run-PiqTests.ps1` after a **Debug** build; a green Release build with a stale Debug folder reports yesterday's numbers |
| The build servers need pipes a confined sandbox denies | `--disable-build-servers -m:1 -nodeReuse:false` |
| The Event Log provider aborts a local API run under the sandbox | set `Logging__EventLog__LogLevel__*` to `None` for the run |
| A warm browser tab keeps the old bundle | reload; compare Settings → About with the image tag (`WAVE-3.43`, `WAVE-3.44`) |
| The migration count appears in two places and two conventions | record `sys.tables` **and** `__EFMigrationsHistory` with the commands that produced them |
| Two compose projects share one network and one name | never run `down -v` against the hosted project while the development volumes matter |
| The render check exits **2** when no browser is found | 2 is a named absence, never a pass |

---

## 9. Definition of Done, per wave

The standard one (`AGENTS.md` §9), plus the stage's own:

* Release **0 warnings / 0 errors**; unit and integration counts recorded as numbers, not adjectives.
* Every new route has an integration fact for its envelope and its refusals (401/403/404/400 as applicable).
* Every new calculator has unit facts for the formula, the zero/negative guard, and the absence reason.
* No route in the stage calls a provider — the probe and a test double both say so.
* No payload field named target/recommendation/rating; the disclaimer travels with every valuation response.
* A migration, when the wave adds one, is applied on a fresh store **and** recorded with both counting conventions.
* The client binds only what the server recorded; a capability the account lacks is **named**, not hidden behind a
  button the server will refuse (`WI-0200`'s precedent).
* Render evidence when the surface changes; smoke and seam green; a closure record, a validation section and a kickoff
  for the next wave.

---

## 10. First three moves for `WAVE-4.1`

1. **Accept `D1` and `D2`; record them.** Nothing else starts first. If `D1` comes back "no maximum price", the wave
   shrinks to the input read and the methods' read-only half, and the plan is re-cut before the first edit.
2. **Measure before designing.** Write the input read (`WI-0239`) as a pure reader plus one thin route, and run it
   against the two real tickers already in the store (`AMZN` with 1 179 bars and 75 periods; `MSFT` with 63 sessions).
   The output is the stage's first evidence: which of the six methods the record supports *today*, and the exact
   absence for each one it does not. It also settles the TTM question empirically — the recorded cadence is visible in
   the rows.
3. **Build the cohort read (`WI-0240`) on the same reader**, so the P/E and P/S paths are proved before `WAVE-4.2`
   decides the schema. A cohort that turns out to be two peers is a fact the lead needs before `D5`, not after.

Then: the ADR and the migration in `WAVE-4.2`, with `D5` accepted before the first column is added.

---

## 11. Risks

| Id | Risk | Why it matters | Mitigation |
| :--- | :--- | :--- | :--- |
| `RSK-901` | The peer cohort is thin (seven tracked rows on this record, five of them real tickers) | a median of three is not a peer multiple | minimum of 3 plus the dispersion stated; the wider universe is `WI-0136` |
| `RSK-902` | Dividends are recorded only where the provider returns the events | DDM is often unassessable | the statement DPS column (`WAVE-4.2`) as a second source; otherwise a named absence |
| `RSK-903` | A schema change on a store with nine migrations | a wrong nullability choice is expensive later | nullable from the start; `D5` accepted first; a fresh-store migration proof |
| `RSK-904` | The authored-parameter burden makes the form unusable | an analyst abandons it and the feature is dead | the form names the parameters the chosen methods need, per method, and refuses only those |
| `RSK-905` | The "recommendation" boundary erodes wave by wave | the charter's non-goal is the platform's identity | the contract fact that scans payload field names and asserts the disclaimer, in every wave |
| `RSK-906` | The document's illustrative numbers are chased as acceptance tests | wasted sessions and wrong code | recorded in the architecture record §9, and restated in `WAVE-4.5`'s criteria |
| `RSK-907` | The pattern detector finds shapes that are not there — the updated §6 warns that automated scans flag false Cup and Handles on V-bases and illiquid names | a detector that cries pattern is worse than none | the U-shape test, the prior-uptrend requirement, the volume condition and the depth floor all refuse rather than approximate; every detection renders its geometry for a reader to check |
| `RSK-908` | Tolerances get tuned until the pattern appears | that is how a scan becomes a story | the rule set is immutable and fingerprinted; a detection names the version it used, so a tuned set is a different, visible rule set |

---

## 12. Where the plan stands, and what the lead is asked to do

`D1` and `D2` were answered on 2026-12-12 and recorded as `DEC-173`; the schema question (`D5`) as `DEC-174`; the
pattern question (`D3`) as `DEC-175`, after the specification's revision. `WAVE-4.1` and `WAVE-4.2` are `DONE`, with
`WI-0242` carried and `WI-0256` (the budget counter) blocking every fill.

1. **`WAVE-4.9` is scheduled next**, on the lead's direction ("add the cup and handle method"), ahead of `WAVE-4.3`:
   the pattern needs nothing the record does not already hold, while the authored parameters and the four calculators
   wait on `WI-0256` and on data. `WI-0257` is the entry item.
2. **`WI-0256` is small and unblocks everything else** — the daily budget reports 89 calls against an allowance of 10 —
   and is the one defect worth doing before any data-dependent wave.
3. Nothing is in progress; the backlog rows stay `PROPOSED` until a session opens at an item marked `READY`.
