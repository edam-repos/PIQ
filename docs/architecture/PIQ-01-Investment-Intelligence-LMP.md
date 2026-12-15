# PIQ 01 — Investment Intelligence and Lifecycle Management

**Status**: derived from `docs/overview/PIQ 01 Invesment Intelligence LMP.docx` (the strategic position paper) and reconciled with the platform
as built · **Owner**: architecture · **Companions**: this file, `PIQ-03-Solution-Architecture.md`, `PIQ-08-UI-Taxonomy-and-Workbench.md`,
`PIQ-05-Canonical-Data-Model.md`, `PIQ-07-Data-Gathering-Framework.md`

## What the paper says

PIQ is an **AI-Augmented Investment Intelligence and Lifecycle Management Platform**. Its premise is that investors are not short of data but
short of a disciplined way to manage an **opportunity** across its whole life: why it was selected, whether its assumptions still hold, what
happened, what was learned. It is explicitly *not* a brokerage, a screener or a prediction engine: it seeks to improve decision quality by
increasing understanding, not by forecasting better than the market.

**The five pillars** the paper names:

| Pillar | What it does |
| :--- | :--- |
| Opportunity Discovery | finds candidate opportunities (covered calls, cash-secured puts, LEAPs, vertical spreads, dividend-enhanced, momentum) |
| Investment Intelligence | builds understanding from business, industry, financial, market, position and event intelligence |
| Lifecycle Management | manages each opportunity as a living thesis with assumptions, risk and outcome tracking |
| Performance Attribution | decomposes return into capital appreciation, option premium, dividends and risk-adjusted efficiency |
| Knowledge Growth | records outcomes and lessons so the platform learns |

**The lifecycle** is `Discover → Evaluate → Initiate → Monitor → Understand → Reassess → Act → Learn → Improve`.

**MOIF** scores an opportunity over seven dimensions — Market Structure, Security Strength, Technical Confirmation, Contract Quality, Risk/Reward,
Historical Analogue, Thesis Integrity — so confidence emerges from converging evidence rather than one indicator.

**The AI principle**, quoted in the paper and binding everywhere: *analytics determine facts; AI explains meaning*. The AI layer explains,
contextualises and summarises; it does not execute, override a quantitative score or fabricate a price target.

**Phased delivery**: Phase 1 foundational intelligence (repository, thesis tracking, option opportunity types, AI summaries); Phase 2 advanced
analytics (backtesting, confidence scoring, portfolio analytics, risk intelligence, attribution, event intelligence); Phase 3 the learning
platform (adaptive models, pattern discovery, organisational memory).

## How the platform implements it

| Pillar / concept | Where it lives | Status |
| :--- | :--- | :--- |
| Canonical opportunity, lifecycle, thesis and assumptions | `PIQ-05-Canonical-Data-Model.md`; `OpportunityItem`, `InvestmentThesis`, `ExpectationRecord`; the workbench editor | delivered (Stages 1–3) |
| Discovery of option-centric setups | the option analytics and the risk workbench surfaces; the board and the valuation workbench | delivered in part: the analytical reads exist; automated candidate discovery is not built |
| MOIF and the composite | `MoifCompositeCalculator`, the applied weight contract (`DEC-195`), the scorecard read | delivered (Stage 1, weights Stage 6.3) |
| Expectation governance | `ExpectationGovernanceCalculator`, the assessment read, the workbook export | delivered (Stage 4) |
| Total-return attribution | the attribution calculator and its read | delivered (Stage 2) |
| Risk intelligence (position, portfolio, thesis, event) | the risk reads, the option-chain exposure, the sector concentration and correlation matrix | delivered for the recorded reads; a **portfolio/position model** is still `PROPOSED` (`WI-0324`) |
| Knowledge growth / Digital Investment Memory | the memory repository, the analogue and search reads, the agent turn history (`WAVE-6.2`) | delivered (Stage 1, extended Stage 6) |
| AI explanation | the eight agent roles, the guardrail, the hosted turn loop and the drawer (`WAVE-6.1`) | delivered (Stage 6) |

The paper's three phases map onto the programme as: **Stage 1–2** foundational and advanced intelligence; **Stage 3–4** the platform made operable
and the valuation discipline; **Stage 5–6** real data and the agent runtime. The programme's own record is the backlog's wave table; this document
does not restate it.

## Boundaries this document enforces

* **No prediction and no execution.** The platform recommends nothing and places no order (`DEC-111`, `DEC-173`); the AI layer cannot trade, override
  a score or invent a number (`AGENTS.md` §1, §2).
* **Evidence before interpretation.** Every served number is either recorded or a named absence (`DEC-042`); an explanation is attached to a
  fingerprint, never to a guess.
* **The paper is the source, the backlog is the plan.** Where the two differ, the difference is recorded as a decision (`DEC-…`) rather than
  silently resolved.

## What this document does not decide

The paper's strategic framing is fixed; the **implementation** of any capability is the backlog's. In particular, automated opportunity discovery
(the paper's "scanner" posture) has never been opened as a wave, and the portfolio/position model it presupposes is still a `PROPOSED` item. That
gap is named here so it cannot be mistaken for delivered scope.
