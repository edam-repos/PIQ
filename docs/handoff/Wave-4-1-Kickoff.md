# Kickoff Brief · `Stage-4-Wave-4.1` — Dynamic Probability-Weighted Valuation & Synthetic Execution Framework

**Prepared**: 2026-12-12, at the close of `Session: Stage-3-Wave-3.55` · **Status**: `PROPOSED` — **no code, no decision taken**
**Seed for**: `Session: Stage-4-Wave-4.1` (and its successors) · **Wave range proposed**: `WAVE-4.1` … `WAVE-4.3` · **Item range proposed**:
`WI-0239` … `WI-0243`
**Backlog**: `docs/backlog/backlog-index.md` § *Stage 4* — the three wave sections and their `PROPOSED` work items already exist; this brief is
what the next session reads first.

---

## 1. The request

The lead's direction (2026-12-12): work on the possible enhancement

> **Dynamic Probability-Weighted Valuation & Synthetic Execution Framework**

Nothing else was specified. This brief fixes **what the next session must decide before it designs anything**, what already exists to build on,
and what the enhancement must not become.

---

## 2. The guardrail collision — decide this first, in one decision

PIQ's charter is explicit (`AGENTS.md` §1 and §4; `DEC-073`, `DEC-103`):

> **PIQ is not a high-frequency trading bot, prediction engine, or automated execution platform.** *Analytics determine facts; AI explains
> meaning.* AI agents **must not** execute automated trades, override quantitative MOFI scores, or fabricate ungrounded price targets.

The enhancement's name touches all three forbidden edges. The only reading that is inside the charter:

| The name says | Inside the charter it means | Never |
| :--- | :--- | :--- |
| *Probability-weighted valuation* | arithmetic over **authored scenarios** whose probabilities the principal writes, applied to **recorded** facts; the result is a stated expected value **with its basis and its dispersion**, reproducible from an evidence fingerprint | a model-generated probability, a forecast, or a "target" with no written basis |
| *Dynamic* | recomputed when its inputs move — a new recorded bar, a revised scenario, a new statement period — with the **reason** for the change recorded | a live prediction that updates itself from nothing |
| *Synthetic execution* | a **paper ledger**: orders and fills simulated against **recorded** bars under a recorded fill rule, so a thesis can be exercised without touching a broker | any real order, any broker integration, any "paper P&L" presented as achieved performance |

**Day-one decision (`DEC-173`, Level-1):** confirm this framing, or name the parts the lead wants outside it. Nothing is designed before that
decision is recorded. If any part of the intent is genuine prediction or real execution, it is a **scope change** and needs the lead's explicit
sign-off, not an implementation choice.

---

## 3. What already exists to build on (do not rebuild these)

| Capability | Where | Why it matters here |
| :--- | :--- | :--- |
| Recorded bars, statements, segments, options, snapshot | `TradeBar`, `FinancialPeriod`, `SegmentPerformance`, `OptionContract`, `MarketStatistics`; fill/schedule services | the only inputs a valuation or a synthetic fill may read |
| Next-open fill rule; an unexecuted trade stays **open**, never assumed | `RecordedBacktest`, `BacktestEngine` (`DEC-103`, `DEC-105`) | **reuse this rule** for synthetic fills; do not invent a second one |
| Scenario-shaped precedent | `RecordedExpectation`, `ExpectationGovernance` (`DEC-104`-era), `Thesis` assumptions/risks/catalysts | the governance pattern: authored values, variance, resolution, audit |
| Probability/dispersion arithmetic precedent | `MoifCompositeCalculator`, `MoifWeightSet` (versioned, never rewritten), `ThesisHealthCalculator` | weights/probabilities are **recorded, versioned, never silently rewritten** |
| Risk and correlation | `RiskProfileScorer`, `CorrelationMatrix`, `SectorConcentration`, `OptionChainExposure` | a probability-weighted value is not a portfolio decision; risk lives here |
| Performance and attribution | `PerformanceAttributionCalculator`, `PerformanceRecord` | the synthetic ledger's output is compared, not claimed |
| Capability model and audit | `PiqCapabilities`, `PiqClientCapabilities`, `SecurityAuditEvent` | new capabilities are a decision, not a detail |
| Client shell, panels, collapse, tables, diagnostics | `PiqMainLayout`, `PiqEventTimeline`, collapse module, table styles, `PiqDiagnostics` | a new surface must use them, not add styles |

**Reuse is the default.** The next session adds *scenario arithmetic* and *a paper ledger*; it does not add a second backtester.

---

## 4. Proposed shape (to be confirmed, not assumed)

### `WAVE-4.1` — The Scenarios and Their Weight (`WI-0239`, `WI-0240`)

- **`WI-0239` — the scenario model.** A valuation scenario belongs to an opportunity: name, **probability** (0–1), a **value basis** (user-entered
  target value *or* a recorded per-share figure with a written derivation), horizon, and notes. Probabilities of an opportunity's active
  scenarios **sum to 1** (validated; a set that does not is refused with the offending sum). Every revision is versioned and audited with author,
  instant and reason — the `MoifWeightSet` posture, not an editable row.
- **`WI-0240` — the weighted value.** Expected value = Σ(probability × scenario value), with **dispersion** (standard deviation, min/max), the
  per-scenario contribution, the as-of instant, and an **evidence fingerprint** so the number is reproducible. It reads only recorded bars and
  the authored set; it never invents a scenario, a probability or a value.
- **Surfaces**: `GET/POST /api/opportunities/{id}/valuation/scenarios`, `GET …/valuation`; a panel on the opportunity dashboard that states the
  expected value, dispersion and **each scenario's contribution with its basis**. `Thesis.Modify` or a new `Valuation.Modify` — decision **D2**.

### `WAVE-4.2` — The Synthetic Ledger (`WI-0241`, `WI-0242`)

- **`WI-0241` — the ledger.** A synthetic order (side, quantity, type, limit) is **simulated** against recorded bars under the `DEC-105` rule
  (next recorded open; a trade with no next session stays **open**), with the fee and slippage constants recorded on the fill, not hidden in a
  formula. No external identifier, no broker, no routing — there is nothing to route to.
- **`WI-0242` — positions and the paper P&L.** Positions derive from the fills; realised/unrealised P&L is marked against the last recorded
  close and **labelled synthetic** in the API and the UI. A synthetic fill **creates no expectation** and **moves no score** — decision **D7**.

### `WAVE-4.3` — What the Ledger Says (`WI-0243`)

- **`WI-0243` — the drift report.** Compare the synthetic ledger's outcome with the valuation's expectations per scenario: which scenario the
  tape is behaving like, the distance from the weighted value, and the attribution of that distance (price move, entry timing, fees). A report,
  not a recommendation; a human decides what it means.

**Proposed Definition of Done per wave** — the standard one: `Release 0/0`, unit and integration facts, render route(s), smoke, seam 7/7, a
closure record, a validation section, a kickoff for the next wave.

---

## 5. Day-one decisions (Level-1, in order)

| # | Question | Recommended answer |
| :--- | :--- | :--- |
| **D1** | Confirm the charter framing of §2 (authored probabilities; synthetic only) | **Yes** — record `DEC-173` before any edit |
| **D2** | Capabilities: new `Valuation.Read`/`Valuation.Modify`/`Execution.Simulate`, or reuse `Thesis.Modify`/`Analytics.Execute`? | New **read** capability + reuse `Thesis.Modify` to author scenarios; `Execution.Simulate` for the ledger. A capability change is a decision |
| **D3** | Where does a scenario's **value** come from? | The principal enters it **with a written basis** (recorded); the platform may *display* recorded multiples as context but must not derive a target silently |
| **D4** | Probability authority | `Thesis.Modify` authors; sum-to-1 enforced; every revision audited; AI never writes one |
| **D5** | Fill rule and costs | `DEC-105` next-open rule; slippage/fee base points recorded as constants on the fill |
| **D6** | Persistence | **Relational** for scenario, valuation, order, fill and position (EF Core, one migration), because these are accountable records; `jsonb` only for free-form notes |
| **D7** | Interaction with governance | A synthetic fill creates **no** expectation, moves **no** MOIF score, and is never reported as achieved performance |
| **D8** | Surfaces | One panel on the opportunity dashboard per wave; no new page until the ledger exists |

---

## 6. Constraints and known traps (learned the hard way in this repository)

- **One wave = one session.** Open `Session: Stage-4-Wave-4.1`; close it with the seam green before touching `WAVE-4.2`.
- **Gates** (run in this order): plain `dotnet build … -c Debug` (the test runner refuses stale assemblies), then
  `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit|Integration`; `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false`
  for the release gate; `tools/Invoke-ClientRenderCheck.ps1`; `tools/Invoke-HostedSmokeTest.ps1`; `tools/Verify-SessionSeam.ps1`.
- **The client bundle is fingerprinted only for the framework** — version `css/app.css?v=…` and the shell's `data-piq-build` with the image tag,
  and serve static files `no-cache` (already wired). A stale tab is indistinguishable from a broken fix: check **Settings → About → Bundle
  build** first.
- **The hosted stores can be recreated**; re-seed `tools/Invoke-HostedSmokeTest.ps1` (creates `SMOKE-ZZ`) and
  `tools/Seed-RenderFixture.ps1` before the render gates.
- **The tier budget is real**: a fill or a synthetic run must not spend calls the tier cannot pay; reuse `FillPlanner`'s posture (plan first,
  name the renewal) rather than discovering refusals.
- **`dotnet test` is unusable here** — `tools/Run-PiqTests.ps1` is the supported gate.
- **No new NuGet package** without approval; `TreatWarningsAsErrors` + `NuGetAudit` are on, and two advisories were cleared by pinning
  (`DEC-170`) — a new advisory will fail the build and needs a lead-approved pin.
- **No destructive act** without sign-off; archive is the reversible act. Migrations are additive until the lead says otherwise.
- **Fixtures and non-securities**: `SMOKE-ZZ` is not a security and is excluded from the fill schedule; do not build valuation or ledger facts
  against it. `SEC PRESS RELEASES` is archived (`DEC-172`).
- **The repository's own discipline**: one decision per wave, recorded *before* the first edit; a wave section in the backlog before code; a
  closure record and a validation section after; no prose in the handoff where a work item belongs.

---

## 7. First three moves for the next session

1. **Read**: this brief, `AGENTS.md`, `project-specifications.md`, the Stage 4 backlog sections, and `DEC-103`/`DEC-105`/`DEC-172` — then run
   the seam to confirm the repository is clean.
2. **Decide**: record `DEC-173` (the charter framing of §2) and `DEC-174` (capabilities and persistence, D2/D6) at session open, and move
   `WI-0239` to `READY`. No code before both exist.
3. **Implement `WI-0239` only**: the scenario model, the sum-to-1 validation, the audit/versioning, and its facts — no API, no UI, no ledger.
   The wave ships when the model is provable, then `WI-0240` in the same session.

---

## 8. Open questions for the lead

1. **Scenario value basis**: do you want a per-share target, a multiple applied to a recorded metric (e.g. EV/EBITDA on recorded figures), or
   both — with the derivation written by the author?
2. **Probability source**: authored only (as recommended), or may the platform *propose* a distribution from recorded analogues (which would be
   displayed, labelled as a proposal, and require the principal's acceptance before it enters a valuation)?
3. **Synthetic execution scope**: long-only entries/exits on one opportunity, or also sizing, partial fills and a cash balance across several
   opportunities?
4. **Who may run a synthetic order**: `Thesis.Modify` (the thesis author) or only an administrator?

Answering 1–4 is not required to open `WAVE-4.1`; it is required before `WAVE-4.2`.

---

## 9. What this brief deliberately does not do

It does not name a model, a vendor, a library, or a formula beyond the arithmetic of §4. It does not promise a forecast. It does not authorise
code, a migration or a capability. It is the seed the next session argues with — and, where it is wrong, corrects in a recorded decision.
