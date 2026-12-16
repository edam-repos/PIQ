# PIQ Platform Backlog Index
**Authoritative Delivery Backlog & Work Tracker**  
*Version 2.0 · Stage 1 (Knowledge Foundation) Focus with PIQ 08 UI Taxonomy Alignment*

*Revision 2.0 (2026-11-14)* — `WAVE-1.6` realigned to the PIQ 08 UI Component Taxonomy: `EPIC-113`
(Specialized Analyst Workbenches & Client State Management) added, the dual charting stack (ApexCharts +
TradingView Lightweight Charts) adopted, and the 6-zone primary dashboard defined. `WAVE-1.1` closure,
its `DONE` statuses and all validation evidence are preserved unchanged. Of the three UI work items that
arrived as `WI-0040`..`WI-0042`, the two whose IDs were already held by the `FEAT-1013` security items were
renumbered to `WI-0044` and `WI-0045`.

*Revision 2.1 (2026-11-14)* — `WAVE-1.7` inserted and scheduled **ahead of** `WAVE-1.2`: the standalone
`piq-postgres` container becomes a Compose solution group that also hosts a dedicated catalog MSSQL instance,
and the content catalog moves from the file system onto a relational store whose tables carry no `edam_` prefix
(`DEC-012`, `DEC-013`).

*Revision 2.3 (2026-11-14)* — `WAVE-1.8` added (**Hardening & Test-Debt Closure**, `EPIC-115`) and scheduled
**ahead of** `WAVE-1.2`: five refinements accepted from the `WAVE-1.7` code review — streaming hash, catalog
write ordering, a Docker-free unit path, a real deletion capability, and the containerization position for the
system of record. No existing work item, status or evidence record was altered.

*Revision 2.2 (2026-11-14)* — naming requirement withdrawn. The catalog database is **isolated** in the
container (`PIQ_Catalog`), so the vendor vocabulary it inherits (`dbo.edam_*`) is contained and inert; PIQ uses
`Edam.Data.Catalog.MsSql` exactly as shipped. No Edam fork, no upstream change, no PIQ-owned catalog provider.

*Revision 2.4 (2026-11-14)* — governance reconciliation before `WAVE-1.2`: `WI-0059` added for the PIQ 08
**Category B** components (Data Display, Metrics, Status Indicators), which the 4-category taxonomy defined but no
work item covered; `WI-0054`'s purge evidence corrected (the Edam contract *does* expose deletion — the old note was
retracted in `WAVE-1.9`); `AGENTS.md` and `project-specifications.md` aligned to PIQ 00–08 and the dual charting
stack. No status of previously closed work changed.

*Revision 2.5 (2026-11-14)* — `WAVE-1.12` added (**Security Credentials & Identity Mocking**, `WI-0061`–`WI-0062`)
and closed the day it was raised, on explicit human sign-off to clear the `DefaultSecurityOptions` development
defaults. `DefaultSecurityOptions` no longer compiles in an application token or the three development identities;
`DEC-016` records the fail-fast contract. `DEC-017` records that Entra ID runs against a **mocked issuer** in
development and testing and that a real tenant is deferred — it is no longer listed as an environment task anywhere.

*Revision 2.12 (2026-11-15)* — the `WAVE-1.3` refinement session closed the four follow-ups it had logged (`WI-0075`
scheduled thesis-health recalculation, `WI-0076` review queue, `WI-0077` end-to-end SEC financial ingestion
coverage, `WI-0078` authorship of thesis content revisions), so `WAVE-1.3` closes with no `PROPOSED` residual of its
own.
*Revision 2.11 (2026-11-15)* — `WAVE-1.3` closed (`WI-0019`–`WI-0023`, all `DONE`): the canonical opportunity
repository read path replaces the empty-collection placeholder, reported financial history and segment performance
compute year-over-year growth, the living thesis is submitted and adopted rather than duplicated, its lifecycle is a
guarded sequence with an append-only audit trail, and assumption validation degrades a persisted, fingerprinted
health score that flag theses for human review. Four discoveries are logged `PROPOSED` (`WI-0075`–`WI-0078`):
scheduled health recalculation, a review-queue query, end-to-end SEC financial ingestion coverage, and authorship
of thesis content revisions.
*Revision 2.10 (2026-11-15)* — `WAVE-1.2` closed (`WI-0010`–`WI-0018`, all `DONE`): provider-agnostic connector
contracts, five free-tier connectors, one canonical ingestion path writing to all three sinks under deterministic
fingerprints, Hangfire on the system of record with a dashboard guarded by `Administration.Manage`, and five
recurring jobs. Four discoveries are logged `PROPOSED` (`WI-0071`–`WI-0074`): the missing current-price field,
cross-store ingestion consistency, a VSTest-free suite runner, and artifact categories for provider payloads.
*Revision 2.9 (2026-11-14)* — `WAVE-1.16` added (**Session Seam Contract**, `WI-0070`) and closed: the one-wave-per-session
rule becomes a verified boundary — `AGENTS.md` §7 close/open contract, templates for the kickoff brief and the seam
checklist, and `tools/Verify-SessionSeam.ps1`, whose first run caught three real seam defects.

*Revision 2.8 (2026-11-14)* — `WAVE-1.15` added (**Session Readiness for `WAVE-1.2`**, `WI-0069`) and closed:
`docs/handoff/Wave-1-2-Kickoff.md` seeds the next session; `WI-0010` promoted to `READY`; `WI-0017`'s acceptance
criteria corrected, because they demanded "Entra ID admin authorization" for `/hangfire` — a provider that `DEC-017`
has deferred and mocked. The dashboard now authorizes through `Administration.Manage` like every other endpoint.

*Revision 2.7 (2026-11-14)* — `WAVE-1.14` added (**Test Entry Point & Specification Coverage**) and closed for its two
delivered items: `WI-0065` opts the Edam catalog test project in to the .NET 10 test runner so `dotnet test` starts the
suite, and `WI-0066` writes the missing `PIQ-07` architecture document that `WAVE-1.2` builds against. Two items are
logged `PROPOSED`: `WI-0067` (PIQ 01/03/08 documents, each with a wave trigger) and `WI-0068` (the PIQ 07 §6
stock-price prediction recommendation, which conflicts with the platform's non-goal and needs a Level-1 decision).

*Revision 2.6 (2026-11-14)* — `WAVE-1.13` added (**Repository Entry Point**, `WI-0063`) and closed: the root
`README.md` was a one-line stub, so a fresh clone had no setup path outside the session handoff. No code changed;
the counts in `current-handoff.md`, `PIQ-02-Content-Catalog.md` and one `PIQ-02` link were corrected in the same pass.

---

## 1. Governance & Execution Framework

### 1.1 System Goal & Scope
The **PIQ Platform** is an Investment Intelligence Management (IIM) platform. It systematically manages investment understanding, expectation governance, risk intelligence, thesis tracking, and digital investment memory across the opportunity lifecycle. 

This document serves as the single authoritative backlog for human developers and AI Coder Agents building the PIQ solution. Per **`AGENTS.md`**, no code, schema, or configuration change may take place without a corresponding Work-Item (WI) entry in this index.

### 1.2 Backlog Hierarchy Standards
Work items strictly follow a 6-tier delivery hierarchy:
1. **Goal**: Platform-level mission (Investment Intelligence Management).
2. **Stage (Phase)**: Macro platform milestone (e.g., *Stage 1: Knowledge Foundation*).
3. **Wave (Primary Work-Unit / Session Context)**: Functional stream grouping tightly coupled epics into one session context (e.g., `WAVE-1.1`). **One Wave = One AI-Coder Chat Session**.
4. **Epic**: Major architectural subsystem (e.g., `EPIC-101`).
5. **Feature**: Functional component or capability set (e.g., `FEAT-1011`).
6. **Work-Item (WI)**: Granular, executable task/story checkpoint (e.g., `WI-0001`).

### 1.3 Work-Item ID & Priority Standards
* **ID Standards**: `EPIC-###`, `FEAT-####`, `WI-####`, `REQ-###`, `ADR-###`.
* **Priorities**: 
  * `P1 (Critical)`: Core architecture, data model, security, infrastructure baseline.
  * `P2 (High)`: Essential domain services, connectors, scoring engines, agent roles.
  * `P3 (Medium)`: Visualization workbenches, advanced analytics, secondary UI features.
  * `P4 (Low)`: Non-blocking enhancements, convenience tooling.

### 1.4 Status Lifecycle
Every Work-Item transitions through the following auditable states:  
`PROPOSED` → `ANALYZED` → `READY` → `IN PROGRESS` → `CODE COMPLETE` → `VALIDATED` → `DONE` (or `CANCELLED`).

---

## 2. Master Delivery Summary

| Stage | Wave ID | Wave Name | Target Epics | Total Work-Items | Current Status |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Stage 1** | `WAVE-1.1` | Core Infrastructure, Security & Hybrid Persistence | `EPIC-101`, `EPIC-102` | 9 (+3 discovered) | `DONE` |
| **Stage 1** | `WAVE-1.2` | Data Ingestion Gateway & Free-Tier Connectors | `EPIC-103`, `EPIC-104` | 9 (+4 discovered) | `DONE` |
| **Stage 1** | `WAVE-1.3` | Canonical Opportunity Repository & Thesis Engine | `EPIC-105`, `EPIC-106` | 5 | `DONE` |
| **Stage 1** | `WAVE-1.4` | Multi-Factor Analytics & Expectation Governance | `EPIC-107`, `EPIC-108` | 6 (+12 discovered) | `DONE` |
| **Stage 1** | `WAVE-1.5` | Microsoft Agent Framework & Digital Memory | `EPIC-109`, `EPIC-110` | 5 (+4 discovered) | `DONE` |
| **Stage 1** | `WAVE-1.6` | Blazor WASM Presentation Layer (package-free shell, Category B, client state) | `EPIC-111`, `EPIC-113` | 3 (6 re-scoped) | `DONE` |
| **Stage 1** | `WAVE-1.7` | Containerized Solution Environment & Relational Catalog | `EPIC-114` | 3 | `DONE` |
| **Stage 1** | `WAVE-1.8` | Hardening & Test-Debt Closure | `EPIC-115` | 5 | `DONE` |
| **Stage 1** | `WAVE-1.9` | Catalog Erasure & Streaming Storage | — | 2 | `DONE` |
| **Stage 1** | `WAVE-1.10` | Read Streaming & Edam Test Host | — | 3 | `DONE` |
| **Stage 1** | `WAVE-1.11` | Development Secrets & Repository Baseline | — | 1 | `DONE` |
| **Stage 1** | `WAVE-1.12` | Security Credentials & Identity Mocking | `EPIC-101` | 2 | `DONE` |
| **Stage 1** | `WAVE-1.13` | Repository Entry Point | — | 2 | `DONE` |
| **Stage 1** | `WAVE-1.14` | Test Entry Point & Specification Coverage | `EPIC-103` | 4 (2 `PROPOSED`) | `DONE` |
| **Stage 1** | `WAVE-1.15` | Session Readiness for `WAVE-1.2` | — | 1 | `DONE` |
| **Stage 1** | `WAVE-1.16` | Session Seam Contract (one wave = one session, enforced) | — | 1 | `DONE` |
| **Stage 1** | `WAVE-1.17` | Primary Dashboard Six Zones (hand-written SVG; no package, `DEC-063`) | `EPIC-111` | 2 | `DONE` |
| **Stage 1** | `WAVE-1.18` | Charting Stack: ApexCharts, TradingView, Plotly | `EPIC-112` | 2 | `DONE` |
| **Stage 1** | `WAVE-1.19` | Mermaid: Thesis Trees & Event Flow | `EPIC-112` | 1 | `DONE` |
| **Stage 1** | `WAVE-1.20` | Analyst Workbenches 1–4 | `EPIC-113` | 2 | `DONE` |
| **Stage 1** | `WAVE-1.21` | Hardening & Cost Closure (delivered 2026-11-26; `DEC-073`) | — | 3 | `DONE` |
| **Stage 1** | `WAVE-1.22` | Chart Completion: the recorded moving-average line (`DEC-073`) | `EPIC-112` | 1 | `DONE` |
| **Stage 2** | `WAVE-2.1` | Distributed Message Bus Infrastructure | `EPIC-201` | 7 | `DONE` |
| **Stage 2** | `WAVE-2.2` | Multi-Agent Collaboration Pipelines | `EPIC-202` | 4 | `DONE` |
| **Stage 2** | `WAVE-2.3` | Historical Backtesting Engine | `EPIC-203` | 4 (+1 discovered) | `DONE` |
| **Stage 2** | `WAVE-2.4` | Multi-Domain Portfolio Risk Analytics | `EPIC-204` | 4 (+3 discovered) | `DONE` |
| **Stage 3** | `WAVE-3.1` | Statistical Machine Learning Engine | `EPIC-301` | 5 (+1 discovered) | `DONE` |
| **Stage 3** | `WAVE-3.2` | Automated Strategy Calibration Engine | `EPIC-302` | 4 (+1 discovered) | `DONE` |
| **Stage 3** | `WAVE-3.3` | Containerized Microservices Infrastructure | `EPIC-303` | 7 (+3 discovered, +4 refinement) | `DONE` |
| **Stage 3** | `WAVE-3.4` | Hosted-Group Operability (one command, visible dependencies) | `EPIC-303` | 2 | `DONE` |
| **Stage 3** | `WAVE-3.5` | Programme Close (README, counting conventions, hand-over record) | `EPIC-303` | 3 (+1 discovered) | `DONE` |
| **Stage 3** | `WAVE-3.6` | The Served Client Boots (asset serving and honest 404s) | `EPIC-303` | 2 | `DONE` |
| **Stage 3** | `WAVE-3.7` | Light Theme by Default (`EPIC-111` — presentation follow-up) | `EPIC-111` | 2 (+1 discovered) | `DONE` |
| **Stage 3** | `WAVE-3.8` | The Session Lasts (durable development sign-in) | `EPIC-111` | 2 | `DONE` |
| **Stage 3** | `WAVE-3.9` | The Banner Tells the Truth (a sign-in the shell never repainted) | `EPIC-111` | 2 | `DONE` |
| **Stage 3** | `WAVE-3.10` | The Detail Page and the Diagnostics Panel | `EPIC-111` | 2 | `DONE` |
| **Stage 3** | `WAVE-3.11` | The Client Proves It Paints (render evidence, dark-mode library panels, component-system decision) | `EPIC-111` | 3 (+1 discovered) | `DONE` |
| **Stage 3** | `WAVE-3.12` | The Diagnostics Panel Belongs to the Page (in-flow, reader-controlled) | `EPIC-111` | 1 (+1 discovered) | `DONE` |
| **Stage 3** | `WAVE-3.13` | The Docked Panel and the Settings Modal | `EPIC-111` | 2 | `DONE` |
| **Stage 3** | `WAVE-3.14` | Finding the Diagnostics Panel, and One Theme Control | `EPIC-111` | 2 | `DONE` |
| **Stage 3** | `WAVE-3.15` | The Right Dock, the User Menu, and a Scoped Agent Control | `EPIC-111` | 3 | `DONE` |
| **Stage 3** | `WAVE-3.16` | The Dock at the Window's Edge | `EPIC-111` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.17` | The Dock Below the Banner, and Its Title | `EPIC-111` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.18` | The Dock In the Layout | `EPIC-111` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.19` | A Path to Track a Ticker | `EPIC-111`, `EPIC-105` | 1 (+1 proposed) | `DONE` |
| **Stage 3** | `WAVE-3.20` | The Diagnostics Trace Level | `EPIC-111` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.21` | Archive and Restore a Tracked Ticker | `EPIC-111`, `EPIC-105` | 1 (+1 refinement) | `DONE` |
| **Stage 3** | `WAVE-3.22` | The Diagnostics Group and the Route Row | `EPIC-111` | 1 (+1 refinement) | `DONE` |
| **Stage 3** | `WAVE-3.23` | The Whole Request Line | `EPIC-111` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.24` | A Thesis You Can State | `EPIC-111`, `EPIC-106` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.25` | The Thesis Moves Through Its Lifecycle | `EPIC-111`, `EPIC-106` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.26` | The Rest of the Thesis Document | `EPIC-111`, `EPIC-106` | 3 | `DONE` |
| **Stage 3** | `WAVE-3.27` | A Tracked Ticker Can Be Refreshed | `EPIC-111`, `EPIC-103`, `EPIC-105` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.28` | Bulk History Through the Provider Already Held | `EPIC-111`, `EPIC-103` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.29` | The Refresh Budget Follows the Subscription | `EPIC-111`, `EPIC-103` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.30` | One Scheduler Across Replicas | `EPIC-111`, `EPIC-104` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.31` | The Scheduled Refresh Follows the Tier Cadence | `EPIC-111`, `EPIC-103` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.32` | Company News Per Ticker | `EPIC-105`, `EPIC-103` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.33` | The News Job Fans Out Per Ticker | `EPIC-105`, `EPIC-111` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.34` | Proving the Scale Claim | `EPIC-104`, `EPIC-111` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.36` | Measuring the Guard | `EPIC-104`, `EPIC-111` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.37` | Purge a Tracked Ticker | `EPIC-111`, `EPIC-104` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.38` | A Complete Erasure | `EPIC-111`, `EPIC-104` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.39` | Every Panel Collapses | `EPIC-106`, `EPIC-111` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.40` | The Catalog Viewer | `EPIC-105`, `EPIC-106` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.41` | The Administrator's Catalog | `EPIC-105`, `EPIC-104` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.42` | The Collapse Control and the Tables | `EPIC-106`, `EPIC-105` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.43` | The Fix That Reached the Browser | `EPIC-106`, `EPIC-104` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.44` | Which Bundle Is This Tab Running | `EPIC-106`, `EPIC-104` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.45` | The Panel That Could Not Open Again | `EPIC-106` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.46` | The Table That Outgrew Its Panel | `EPIC-106` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.47` | Every Panel in the Chain | `EPIC-106` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.48` | The Measure That Capped the Table | `EPIC-106` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.49` | An Entry a Reader Can Use | `EPIC-105`, `EPIC-106` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.50` | The Filing Subject and the Market Answer | `EPIC-105`, `EPIC-104` | 2 | `DONE` |
| **Stage 3** | `WAVE-3.51` | Fill the Record, Then Assess | `EPIC-105`, `EPIC-104` | 2 | `DONE` |
| **Stage 3** | `WAVE-3.52` | Smart Fill: Plan Inside the Tier | `EPIC-105`, `EPIC-104` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.53` | The Plan Before the Button | `EPIC-105`, `EPIC-106` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.54` | The Tier-Aware Fill Schedule | `EPIC-105`, `EPIC-104` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.55` | The Schedule Should Not Pay for What Cannot Be Filled | `EPIC-105`, `EPIC-104` | 1 | `DONE` |
| **Stage 3** | `WAVE-3.35` | A Guard the Probe Can See | `EPIC-104`, `EPIC-111` | 1 | `DONE` |
| **Stage 4** | `WAVE-4.1` | What a Valuation May Read (`PIQ 09`) | `EPIC-401` | 2 | `DONE` |
| **Stage 4** | `WAVE-4.2` | The Balance Sheet the Methods Need (`PIQ 09`) | `EPIC-401` | 2 (+1 discovered) | `DONE` |
| **Stage 4** | `WAVE-4.2-Refinement` | The Tier Budget's Basis (`WI-0256`) | `EPIC-401` | 1 | `DONE` |
| **Stage 4** | `WAVE-4.3` | The Assumptions Are Authored and Versioned (`PIQ 09`) | `EPIC-401` | 3 | `DONE` |
| **Stage 4** | `WAVE-4.4` | The Four Methods (`PIQ 09`) | `EPIC-402` | 3 | `DONE` |
| **Stage 4** | `WAVE-4.5` | The Spectrum and the Recorded Assessment (`PIQ 09`) | `EPIC-403` | 2 (+1 discovered) | `DONE` |
| **Stage 4** | `WAVE-4.6` | The Buy Arithmetic and the Staged Plan (`PIQ 09`) | `EPIC-404` | 2 | `DONE` |
| **Stage 4** | `WAVE-4.7` | The Valuation Surface (`PIQ 09`) | `EPIC-405` | 2 (+1 discovered) | `DONE` |
| **Stage 4** | `WAVE-4.8` | What Changed, and What Did Not (`PIQ 09`) | `EPIC-406` | 2 | `DONE` |
| **Stage 4** | `WAVE-4.9` | The Cup and the Handle (`PIQ 09` §3.5) | `EPIC-407` | 3 | `DONE` |
| **Stage 4** | `WAVE-4.10` | The Pattern on the Chart (`PIQ 09` §3.5) | `EPIC-407` | 1 | `DONE` |
| **Stage 4** | `WAVE-4.11` | The Valuation Board (`PIQ 09` §4–5) | `EPIC-405`, `EPIC-408` | 2 | `DONE` |
| **Stage 4** | `WAVE-4.12` | The Workbook (`PIQ 09` §4–5) | `EPIC-408` | 1 | `DONE` |
| **Stage 4** | `WAVE-4.13` | Only What Exists | `EPIC-105`, `EPIC-111` | 4 | `DONE` |
| **Stage 4** | `WAVE-4.14` | The Space Between Controls | `EPIC-111` | 2 (+1 discovered) | `DONE` |
| **Stage 4** | `WAVE-4.15` | The Groups | `EPIC-105` | 2 | `DONE` |
| **Stage 4** | `WAVE-4.16` | The Group Editor and Its Consumers | `EPIC-111`, `EPIC-105` | 2 | `DONE` |
| **Stage 4** | `WAVE-4.16-Refinement` | The Group Editor's Membership List | `EPIC-111` | 1 | `DONE` |
| **Stage 4** | `WAVE-4.17` | The Panel Registry | `EPIC-111` | 2 | `DONE` |
| **Stage 4** | `WAVE-4.18` | The Group Editor, Rebuilt | `EPIC-111` | 1 | `DONE` |
| **Stage 4** | `WAVE-4.18-Refinement` | One Control Style | `EPIC-111` | 1 | `DONE` |
| **Stage 4** | `WAVE-4.19` | The UI Styling Standard | `EPIC-111` | 1 | `DONE` |
| **Stage 5** | `WAVE-5.0` | The Pool Tells the Truth | `EPIC-501` | 1 | `DONE` |
| **Stage 5** | `WAVE-5.1` | The First Real User | `EPIC-502` | 6 | `PROPOSED` |
| **Stage 5** | `WAVE-5.2` | Real Data | `EPIC-503` | 8 | `DONE` |
| **Stage 6** | `WAVE-6.1` | The Agent Runtime Wakes | `EPIC-504` | 5 | `DONE` |
| **Stage 6** | `WAVE-6.2` | The Turn History Outlives the Process | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.3` | The Applied Weight Contract | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.4` | The Records Catch Up | `EPIC-504` | 2 | `DONE` |
| **Stage 6** | `WAVE-6.5` | The Cell Says the Value, Not the Column | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.6` | The Scorecard Is a Look, Not a Sentence | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.7` | The Ticker Is the Cell | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.8` | The Group-Scoped Valuation Pass | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.9` | The Empty Scope Is Not an Error | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.10` | The Pass Tells the Truth | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.11` | The Reason Is Required | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.12` | The Form Says What It Saves | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.13` | The Context Is Scaled Once | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.14` | The Provisional Default | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.15` | The Fixtures Are Not Work | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.16` | The Context Is a Look, Not a Line | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.17` | The Button Sits With Its Control | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.18` | The Cell Says the Workbench, Not the Column | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.19` | The New Ticker Is Recorded | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.20` | The First Add Is All-or-Nothing | `EPIC-504` | 1 | `DONE` |
| **Stage 6** | `WAVE-6.21` | The Rollback Leaves a Trace | `EPIC-504` | 1 | `DONE` |

---

## 3. Stage 1: Knowledge Foundation (Current Delivery Baseline)

### Wave 1.1: Core Infrastructure, Security & Hybrid Persistence (`WAVE-1.1`)
*Session Context*: `Session: Stage-1-Wave-1.1`  
*Focus*: .NET 10 solution structure, core domain contracts, SQL Server EF Core migrations, PostgreSQL `tsvector`/`JSONB` search setup, Default Security Provider, and `Edam.Data.Catalog` integration.  
*Wave Status*: `DONE` — `WI-0001`..`WI-0009` complete and validated (see `docs/validation/validation-index.md`). Wave closure record: `docs/handoff/Wave-1-1.md`.

#### EPIC-101: Solution Scaffolding & Shared Domain Contracts
* **FEAT-1011: Solution Directory Setup & Project Libraries**
  * `WI-0001` | `P1` | **Create .NET 10 Solution & Project Directory Layout**
    * *Description*: Scaffold `PIQ.sln` under `.NET 10 LTS` with project libraries: `PIQ.Domain`, `PIQ.Infrastructure`, `PIQ.AgentEngine`, `PIQ.Application`, `PIQ.WebAPI`, and `PIQ.Client.Wasm`. Enforce C# 13 rules (`<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`).
    * *Acceptance Criteria*: Solution compiles with 0 errors/warnings on `dotnet build PIQ.slnx`.
    * *Status*: `DONE`
  * `WI-0002` | `P1` | **Implement Core Canonical Data Model Contracts**
    * *Description*: Implement root canonical classes (`OpportunityItem`, `SecurityIdentity`, `CompanyProfile`, `IndustryProfile`, `FinancialPeriod`, `ConsensusPeriod`, `TradeBar`, `CorporateEvent`, `NewsItem`, `OptionContract`, `InvestmentThesis`, `ExpectationRecord`, `PerformanceRecord`, `KnowledgeArtifact`, `OpportunityMetrics`) in `PIQ.Domain.Models`.
    * *Acceptance Criteria*: Models align 100% with PIQ 05 canonical specification.
    * *Status*: `DONE`

* **FEAT-1012: Security Connector Framework & Default Security Provider**
  * `WI-0003` | `P1` | **Implement `ISecurityProvider` & `DefaultSecurityProvider`**
    * *Description*: Implement security interfaces (`ISecurityProvider`, `IAuthenticationProvider`, `IAuthorizationProvider`, `IAgentSecurityProvider`) in `PIQ.Infrastructure.Security`. Provide `DefaultSecurityProvider` managing local dev authentication, built-in application token validation, and default identities for 8 PIQ agents.
    * *Acceptance Criteria*: Local agent and user identity tokens validate successfully without external IDP dependencies.
    * *Status*: `DONE`
  * `WI-0004` | `P2` | **Configure Microsoft Entra ID & JWT Authentication Middleware**
    * *Description*: Configure ASP.NET Core JWT bearer authentication middleware in `PIQ.WebAPI` supporting Entra ID SSO/MFA and capability-based authorization policies (`Opportunity.Read`, `Thesis.Modify`, `Agent.Execute`).
    * *Acceptance Criteria*: Secure endpoints enforce capability claims and return HTTP 401/403 appropriately.
    * *Status*: `DONE`

* **FEAT-1013: Security Connector Completeness (Discovered during WAVE-1.1)**
  * *Note*: Entra ID tenant onboarding is **not** part of this feature and no longer an outstanding environment
    task. Development and testing authenticate through the mocked Entra issuer (`WI-0062`, `DEC-017`); the three
    items below are provider-neutral and unblocked by the missing tenant.
  * `WI-0041` | `P2` | **Implement `ILicenseProvider` & `IAuditProvider` with the PIQ Security Event Repository**
    * *Description*: PIQ 06 §3.9–§3.10 define license and audit abstractions and a dedicated Security Event Repository. WAVE-1.1 delivered application token validation and a bounded in-memory audit sink inside the Default Security Provider only. Add the `ILicenseProvider` (entitlement/feature gating by subscription) and `IAuditProvider` (durable security event persistence and query) contracts and implementations so security events survive process restarts.
    * *Acceptance Criteria*: Security events persist durably and are queryable by principal, event type, and time range; entitlement checks gate capabilities by subscription tier.
    * *Status*: `PROPOSED`
  * `WI-0042` | `P3` | **Provision connector and service managed identities**
    * *Description*: PIQ 06 §3.5–§3.6 require managed identities for external provider connectors and background services (Event Processor, Notification Service, Market Monitor, Scheduler, Analytics Engine). WAVE-1.1 provisioned the eight agent identities only. Implement connector/service identity provisioning and least-privilege capability assignment alongside the WAVE-1.2 connector and Hangfire work.
    * *Acceptance Criteria*: Each connector and background service executes under a distinct managed identity with only its required capabilities, recorded in the audit log.
    * *Status*: `PROPOSED`
  * `WI-0043` | `P3` | **Add explicit resource-scope ACLs for agent and service identities**
    * *Description*: PIQ 06 §3.4 lists *scope restrictions* as an agent identity attribute. WAVE-1.1 expresses scope as capability allow/deny sets plus tenant binding; fine-grained per-resource scopes (per opportunity, portfolio, or sector) are not yet modelled.
    * *Acceptance Criteria*: An agent holding `Opportunity.Read` can be restricted to a named opportunity/portfolio subset, and out-of-scope access returns HTTP 403.
    * *Status*: `PROPOSED`

#### EPIC-102: Hybrid Database & Data Access Layer
* **FEAT-1021: Relational System of Record (Microsoft SQL Server EF Core 10)**
  * `WI-0005` | `P1` | **Implement `SqlServerDbContext` & Entity Mappings**
    * *Description*: Build EF Core 10 `SqlServerDbContext` in `PIQ.Infrastructure.Persistence` with Fluent API configurations for relational domains: `Identity`, `CompanyProfile`, `FinancialPeriod`, `SegmentPerformance`, `ConsensusPeriod`, `InvestmentThesis`, `ExpectationRecord`, `PerformanceRecord`, `OpportunityMetrics`.
    * *Acceptance Criteria*: Fluent API mappings define proper primary keys, foreign key constraints, indexes, and precision settings.
    * *Status*: `DONE`
    * *Evidence*: `src/PIQ.Infrastructure/Persistence` (context + 7 configuration classes); `SqlServerModelTests` (9 tests); `docs/architecture/PIQ-05-Canonical-Data-Model.md`; key strategy recorded as `DEC-006`.
  * `WI-0006` | `P1` | **Create & Execute Initial EF Core Migration (`InitialCreate`)**
    * *Description*: Generate EF Core code-first migration `InitialCreate` and script SQL DDL for SQL Server schema creation.
    * *Acceptance Criteria*: `dotnet ef database update` executes cleanly against target SQL Server database.
    * *Status*: `DONE`
    * *Evidence*: `20261114210157_InitialCreate` applied to `PIQ_SystemOfRecord` (26 tables, 25 FKs, 9 unique indexes); FK/unique/round-trip probes in `docs/validation/validation-index.md`; `DEC-007` removed `InvariantGlobalization` because it broke the EF toolchain.

* **FEAT-1022: Search & Metadata Engine (PostgreSQL `tsvector` & `JSONB`)**
  * `WI-0007` | `P1` | **Create PostgreSQL `tsvector` Search & `JSONB` Event Metadata DDL Scripts**
    * *Description*: Write DDL scripts (`init_postgres_tsvector.sql`) for PostgreSQL `piq_digital_memory` database. Create tables for full-text knowledge search (`tsvector` column over news, SEC filings, earnings transcripts) and semi-structured event payloads (`JSONB` column). Create GIN indexes on `tsvector` and `JSONB` columns.
    * *Acceptance Criteria*: Script executes cleanly; GIN indexes accelerate text search and JSON attribute queries.
    * *Status*: `DONE`
    * *Evidence*: `src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql` (idempotent; generated `tsvector`, 3 GIN indexes, `piq_search_documents` ranking function); applied to `piq_digital_memory`; GIN plans at 200k/100k rows recorded in `docs/validation/validation-index.md`; `docs/architecture/PIQ-02-Search-Metadata-Engine.md`.
  * `WI-0008` | `P2` | **Implement `PostgreSqlDbContext` & Search Repositories**
    * *Description*: Implement `PostgreSqlDbContext` and Dapper/EF Core repositories for PostgreSQL text indexing and event payload queries.
    * *Acceptance Criteria*: Full-text phrase queries return ranked matches with keyword highlighting.
    * *Status*: `DONE`
    * *Evidence*: `src/PIQ.Infrastructure/Search` (`PostgreSqlDbContext`, 2 repositories, DI via `AddPiqPostgreSqlSearch`); contracts in `PIQ.Domain.Interfaces`/`PIQ.Domain.Search`; `GET /api/search` guarded by `Opportunity.Read`; `PostgreSqlModelTests` (4) + `SearchEngineTests` (3) prove ranked `<mark>` highlighting and JSONB containment; schema as a SQL script per `DEC-008`, local instance per `DEC-009`.

* **FEAT-1023: Unstructured Content Catalog Integration (`Edam.Data.Catalog`)**
  * `WI-0009` | `P2` | **Integrate `Edam.Data.Catalog` Integration Package**
    * *Description*: Reference existing `Edam.Data.Catalog` project (`../Edam/src/Edam.Data.Catalog`) in `PIQ.Infrastructure`. Implement catalog store abstractions (`ICatalogStore`, `IContentStore`) for PDF filings, Word docs, earnings transcript text, and binary research reports.
    * *Acceptance Criteria*: Binary and unstructured artifacts store and retrieve correctly through catalog contracts.
    * *Status*: `DONE`
    * *Evidence*: `PIQ.Infrastructure` references `Edam.Data.Catalog.Contracts` + `Edam.Data.Catalog.FileSystem` (`DEC-010`); `PIQ.Domain.Interfaces.IContentCatalog` + `PIQ.Infrastructure.Catalog.EdamContentCatalog`; `ContentCatalogTests` (3) prove 4 KB binary round-trip, per-opportunity/category isolation and re-store replacement; `EdamContentCatalogTests` (6) reject path traversal; docs: `PIQ-02-Content-Catalog.md`.

---

### Wave 1.2: Data Ingestion Gateway & Free-Tier Connectors (`WAVE-1.2`)
*Session Context*: `Session: Stage-1-Wave-1.2`  
*Focus*: Provider-agnostic connector abstractions, free-tier data connectors (Yahoo, Finnhub, SEC EDGAR, FRED, News RSS), canonical normalization pipeline, and Hangfire background jobs.

#### EPIC-103: Provider-Agnostic Connector Pipeline
* **FEAT-1031: Connector Interfaces & Canonical Normalization Pipeline**
  * `WI-0010` | `P1` | **Define Provider-Agnostic C# Connector Interfaces**
    * *Description*: Define interfaces `IMarketDataProvider`, `IFinancialDataProvider`, `INewsProvider`, and `IMacroDataProvider` in `PIQ.Domain.Interfaces`. Enforce capability profiles (`ProviderCapabilityProfile`) declaring supported datasets, rate limits, and push/pull modes.
    * *Acceptance Criteria*: Core application services depend exclusively on connector interfaces, eliminating vendor lock-in.
    * *Note*: Was the wave entry point (`READY` on open), now delivered. `PIQ-07` §2–§3 is the design input; the canonical entities the connectors must produce (`TradeBar`, `MarketStatistics`, `FinancialPeriod`, `SegmentPerformance`, `NewsItem`, `IndustryProfile.IndustryEvents`) already exist in `PIQ.Domain.Models`, so this item adds contracts only. The capability profile must express the mode and freshness distinctions `PIQ-07` §3 requires (delayed vs real-time, indicative vs consolidated), not just a dataset list.
    * *Evidence*: `src/PIQ.Domain/Connectors` — vocabulary (6 categories, 4 modes, 6 freshness grades, 8 `[Flags]` capabilities, entitlement, quota with `Unlimited`), `ProviderCapabilityProfile` (`Supports`/`Serves`/`ProvidesDataset`/`CreateProvenance`), `ProviderExchange` (6 request/response contracts) — plus the five connector contracts and the capability-router contract in `src/PIQ.Domain/Interfaces/ConnectorProviderInterfaces.cs`; `ProviderRegistryTests` (6) prove resolution by category + capability, a `null` answer when the capability is not declared, and that an unconfigured connector is hidden from `Resolve` yet listed in `Availability`.
    * *Status*: `DONE`
  * `WI-0011` | `P1` | **Build Canonical Data Normalization Pipeline**
    * *Description*: Implement `CanonicalDataNormalizer` service in `PIQ.Infrastructure.Connectors` to map raw JSON vendor payloads into `OpportunityItem` canonical entities before persistence.
    * *Acceptance Criteria*: Raw vendor structures from any connector transform seamlessly into standardized `OpportunityItem` instances.
    * *Evidence*: `CanonicalDataNormalizer` over five `IProviderPayloadReader` implementations (Yahoo, Finnhub, FRED, RSS, SEC EDGAR) and `CanonicalIngestionService` as the only writer to the three sinks; `CanonicalFingerprintTests` (6) cover the deterministic key and its content-hash folding; integration `ConnectorIngestionTests` (4) prove that first delivery writes rows + catalogue artifact + PostgreSQL document, a re-delivery writes nothing, and a corrected value updates exactly one row while recording a second fact.
    * *Status*: `DONE`

* **FEAT-1032: Free-Tier Connector Implementations**
  * `WI-0012` | `P1` | **Implement Yahoo Finance Connector (`YahooConnector`)**
    * *Description*: Build `YahooConnector` implementing `IMarketDataProvider`. Ingest historical end-of-day price series, intraday quotes, and fundamental ticker profiles via public feeds.
    * *Acceptance Criteria*: Fetches daily `TradeBar` series and populates `SecurityIdentity` fields without error.
    * *Evidence*: `YahooConnector` + `YahooPayloadReader` (chart v8, quote v7, search v1); `YahooConnectorTests` (6) cover the adjusted-bar series, the quote to `MarketStatistics` mapping, the profile to `SecurityIdentity` mapping, a vendor error envelope and an empty result; the raw payload is archived as a catalogue artifact so a mapping can be re-derived.
    * *Status*: `DONE`
  * `WI-0013` | `P1` | **Implement Finnhub Connector (`FinnhubConnector`)**
    * *Description*: Build `FinnhubConnector` using free API tier (capped at 60 req/min). Ingest real-time quotes, company profiles, and general market news streams.
    * *Acceptance Criteria*: Rate-limiter prevents HTTP 429 throttling; maps quotes into canonical `MarketStatistics`.
    * *Evidence*: `FinnhubConnector` (quotes, profiles, company news; `X-Finnhub-Token`) behind `ProviderRequestGate`, a sliding-window limiter sized from the profile quota; `FinnhubConnectorTests` (5) + `ConnectorTransportTests` (6) prove no request is made once the 60 req/min budget is spent, the token header is injected, news is trimmed to `MaxItems`, bars are refused explicitly, and transport failures surface as `ProviderTransportException`.
    * *Status*: `DONE`
  * `WI-0014` | `P1` | **Implement SEC EDGAR Filing Connector (`SecEdgarConnector`)**
    * *Description*: Build `SecEdgarConnector` implementing `IFinancialDataProvider` using public SEC EDGAR API (10 req/sec cap; header user-agent compliance). Ingest 10-K/10-Q financial statement datasets and corporate action notices.
    * *Acceptance Criteria*: Parses SEC XBRL/JSON datasets into `FinancialPeriod` and `SegmentPerformance` canonical entities.
    * *Evidence*: `SecEdgarConnector` + `SecEdgarPayloadReader` — companyfacts to `FinancialPeriod`, companyconcept to `SegmentPerformance`, submissions to corporate actions; the CIK index is cached per process and a contact `User-Agent` is mandatory; `SecEdgarConnectorTests` (4) prove CIK resolution, statement and segment mapping (including derived COGS), the deliberate `_cal`/`_def`/`_lab`/`_pre`/`_htm.xml` skip, and the explicit refusal when `PIQ:Connectors:Sec:UserAgent` is unset.
    * *Status*: `DONE`
  * `WI-0015` | `P2` | **Implement FRED Macroeconomic Connector (`FredConnector`)**
    * *Description*: Build `FredConnector` implementing `IMacroDataProvider` (free API key; 1200 req/min). Ingest macroeconomic series: interest rates (Federal Funds rate), CPI, GDP growth, and unemployment metrics.
    * *Acceptance Criteria*: Macro indicators map into `IndustryProfile.IndustryEvents` and market context tables.
    * *Evidence*: `FredConnector` + `FredPayloadReader`; `Macro:Series` (DFF, CPIAUCSL, GDPC1, UNRATE by default) drives the request with a legacy `Fred:Series` fallback; `FredAndRssConnectorTests` prove series mapping to macro observations and industry events, `api_key` redaction in diagnostics, and an unconfigured key reported as an unconfigured connector rather than a failed call.
    * *Status*: `DONE`
  * `WI-0016` | `P2` | **Implement Financial News RSS Connector (`NewsRssConnector`)**
    * *Description*: Build `NewsRssConnector` implementing `INewsProvider` to ingest public financial press releases and market news RSS feeds.
    * *Acceptance Criteria*: Parses RSS/Atom XML feeds into `NewsItem` objects and indexes text in PostgreSQL `tsvector`.
    * *Evidence*: `NewsRssConnector` + `RssPayloadReader` parse RSS 2.0 **and** Atom with `System.Xml.Linq` under `DtdProcessing.Prohibit`; one connector exposes every configured feed through `INewsProvider.Feeds`, which the hourly job iterates; `FredAndRssConnectorTests` prove the item mapping for both dialects and the rejection of a payload carrying a DTD.
    * *Status*: `DONE`

* **FEAT-1033: Ingestion Follow-ups Logged by `WAVE-1.2`**
  * `WI-0071` | `P1` | **Carry the current price and quote instant into `MarketStatistics`**
    * *Description*: Both quote connectors receive a last price and the instant it was observed (Yahoo `regularMarketPrice`/`regularMarketTime`, Finnhub `c`/`t`) and both normalisers drop them, because PIQ 05 models the snapshot as previous close, open, bid/ask, year range, market cap, beta, P/E, EPS, dividend yield and target price. The value exists in the payload and in the catalogue artifact but never reaches the system of record.
    * *Acceptance Criteria*: A quote snapshot can be read back with its last price and observation instant; `CanonicalModelAlignmentTests` covers the property against PIQ 05; a migration adds the column; both quote readers map it and the fingerprint includes it.
    * *Note*: `PROPOSED` — this changes the canonical model, which is a Level-1 scope question, not a connector decision.
    * *Status*: `PROPOSED`
  * `WI-0072` | `P1` | **Make ingestion consistent across the two stores**
    * *Description*: Canonical rows commit to SQL Server first and the PostgreSQL projection is indexed afterwards. A projection failure marks the run `Failed` and leaves the rows in place, so search can lag the system of record until the monthly maintenance job rebuilds it. There is no outbox and no retry.
    * *Acceptance Criteria*: A projection failure is retried or queued rather than dropped; a re-index of an opportunity is idempotent; the drift between `ConnectorIngestionRuns` and the projection is measurable from one query.
    * *Note*: `PROPOSED` — a durability design (outbox versus reconciliation job) belongs to the wave that owns the repository services (`WAVE-1.3`).
    * *Status*: `PROPOSED`
  * `WI-0073` | `P2` | **Run both suites without the VSTest host**
    * *Description*: In a restricted session `dotnet test` cannot start the test host (`Win32Exception (5)` at `DefaultEngineInvoker.SetParentProcessExitCallback`), so the gate numbers were produced by an in-process reflection runner kept outside the repository — verified evidence that depended on an artifact nobody else could reproduce.
    * *Acceptance Criteria*: `tools/Run-PiqTests.ps1` builds the runner if needed, runs the suite in-process, prints `passed=`, `failed=` and `skipped=` counts with the assembly build time, accepts a real `-Filter`, and exits non-zero on a failure — from a clean clone, with nothing outside the repository.
    * *Evidence*: `tools/piq-test-runner/` (`Program.cs` + `Piq.TestRunner.csproj`) and `tools/Run-PiqTests.ps1` are repository-owned; the script resolves the repository root from its own location, builds the runner on demand, loads `.env` without overwriting the ambient environment, copies the native SQL client beside the output, and refuses a suite that has not been built for the configuration asked for (`DEC-050`). The runner is absent from `PIQ.slnx` on purpose, so the gate tool never rides on the solution build. It builds clean under the repository analyzers (0 warnings, `TreatWarningsAsErrors`) with no exemption. A `-Filter` run now reports what it excluded — `-Filter MacroIngestionSharingTests` runs 2 of 87 and says `excluded 85` — which retires the old no-op filter. Verified from the new location: unit **263 passed / 0 failed**, integration **87 passed / 0 failed**, seam **7 checks passed**.
    * *Note*: delivery tooling, not platform code; `dotnet test` remains unusable in this environment, so this script is the supported gate.
    * *Status*: `DONE`
  * `WI-0074` | `P2` | **Give provider payloads their own artifact category**
    * *Description*: `ContentArtifactCategory` offers `Filing`, `Transcript`, `ResearchReport` and `Other`, so every raw connector payload (market-data JSON, news JSON, filings index XML) is archived as `Other`. Provenance payloads cannot be listed or purged apart from research material, which weakens both retention and audit.
    * *Acceptance Criteria*: A dedicated category exists for provider payloads; ingestion, purge and the catalogue tests use it; existing `Other` artifacts are re-labelled or explicitly grandfathered.
    * *Note*: `PROPOSED` — it touches a Domain enum shared with the catalogue adapter and needs a purge-compatibility check (`WI-0052`).
    * *Status*: `PROPOSED`
#### EPIC-104: Background Scheduling & Execution Engine (Hangfire)
* **FEAT-1041: Hangfire Pipeline & Recurring Job Execution**
  * `WI-0017` | `P1` | **Configure Hangfire Job Server & Control Dashboard**
    * *Description*: Configure Hangfire in `PIQ.Application` and `PIQ.WebAPI` using SQL Server persistent job storage. Secure the Hangfire administrative dashboard (`/hangfire`) with the **`Administration.Manage` capability**, not with a provider-specific rule: the dashboard authorizes through the same capability pipeline as every other endpoint (`DEC-001`, `DEC-017`), so it works identically under the mocked Entra issuer, the local development scheme and a future tenant.
    * *Acceptance Criteria*: Hangfire server initializes cleanly against `PIQ_SystemOfRecord`; `/hangfire` returns 401 without a bearer token, 403 for a principal lacking `Administration.Manage` (the `analyst` and `pm` fixtures), and 200 for one holding it; no anonymous dashboard access is possible in any environment.
    * *Note*: Hangfire is baseline technology (`AGENTS.md` §8), so adding the packages is in scope; `Hangfire.Dashboard` authorization must be wired against the existing capability policy, not a second identity system.
    * *Evidence*: `AddPiqScheduling` (Hangfire 1.8.25 + `Hangfire.SqlServer`, storage on `PIQ_SystemOfRecord`) and `MapPiqSchedulerDashboard` guarded by `.RequireAuthorization(PiqCapabilities.AdministrationManage)`; integration `SchedulingDashboardTests` (5) prove `/hangfire` returns 401 without the application token, 401 with the token but no bearer, 403 for `analyst`, and 200 for a principal holding `Administration.Manage`; the dashboard-side filter is a pass-through, so the ASP.NET policy is the single gate.
    * *Status*: `DONE`
  * `WI-0018` | `P1` | **Implement Recurring Data Ingestion & Indexing Jobs**
    * *Description*: Implement Hangfire recurring jobs: Hourly market/news polling, Daily EOD price indexing, Weekly thesis audits, and Monthly memory index maintenance.
    * *Acceptance Criteria*: Background jobs trigger on schedule, execute connector pulls, and update databases asynchronously.
    * *Evidence*: five recurring jobs in `src/PIQ.Application/Scheduling` (`MarketDataIngestionJob`, `NewsIngestionJob`, `EndOfDayIndexingJob`, `ConnectorAuditJob`, `MemoryMaintenanceJob`) registered with UTC cron schedules in `RegisterPiqRecurringJobs`; `RecurringJobTests` (5) prove capability resolution, fan-out over the tracked symbols with the job id carried into provenance, survival when one provider call fails, an unconfigured provider recorded as a failure rather than thrown, and stable job identifiers; `SchedulingDashboardTests` reads all five back out of Hangfire storage.
    * *Status*: `DONE`

---

### Wave 1.3: Canonical Opportunity Repository & Thesis Management Engine (`WAVE-1.3`)
*Session Context*: `Session: Stage-1-Wave-1.3`  
*Focus*: Canonical Opportunity Repository services, domain entities, living investment thesis lifecycle state machine, and assumption validation scoring.

#### EPIC-105: Canonical Opportunity Repository & Domain Services
* **FEAT-1051: Canonical Opportunity Repository Services**
  * `WI-0019` | `P1` | **Implement `OpportunityRepository` Data Services**
    * *Description*: Build `OpportunityRepository` service in `PIQ.Application` managing root `OpportunityItem` read/write operations across SQL Server (structured data) and PostgreSQL (search text/event metadata).
    * *Acceptance Criteria*: Supports full CRUD operations and multi-domain queries by ticker, sector, and industry.
    * *Evidence*: `IOpportunityRepository` (find by id, find by symbol, filtered query, count, market-statistics snapshot) implemented by `OpportunityRepository` over `SqlServerDbContext` with untracked reads, plus `OpportunityQueryService` projecting `OpportunitySummaryModel`/`OpportunityDetailModel`/`OpportunityPageModel` in `PIQ.Application`; `AddPiqApplication` registers the services scoped; the placeholder `GET /api/opportunities` is replaced by real endpoints (`?symbol|sector|industry|skip|take`, `/{id}`, `/by-symbol/{symbol}`) that serve read models and never an EF entity (`DEC-025`, `DEC-029`). Writes keep `CanonicalIngestionService` as the single path, so C/R/U are delivered through ingestion and no delete endpoint was invented. Proven by `OpportunityDataServicesTests` (5): filter + total count, detail assembly, null-for-unknown, and the HTTP surface (200/200/200/404); `SqlServerModelTests` still pins the mapping.
    * *Status*: `DONE`
  * `WI-0020` | `P2` | **Implement Financial & Segment Performance Tracking Services**
    * *Description*: Build services to manage historical `FinancialPeriod` statements (Revenue, Gross Margin, EPS, FCF) and `SegmentPerformance` breakdowns (e.g., Cloud, AI, Devices).
    * *Acceptance Criteria*: Financial history links to `OpportunityItem` and calculates YoY growth metrics cleanly.
    * *Evidence*: `FinancialPerformanceRepository` (read-only) + `FinancialPerformanceService` returning `FinancialHistoryModel` (periods oldest first, segments largest first, latest growth); `FinancialGrowthCalculator` in `PIQ.Domain.Analytics` defines YoY as the prior-year period within 45 days, yielding revenue %, gross-margin points, EPS % and FCF %, and `null` against a non-positive base (`DEC-028`); `GET /api/opportunities/{id}/financials` and `/financials/year-over-year`. `FinancialGrowthCalculatorTests` (6) prove calendar and 53-week comparability, the undefined-base case and ordering; `OpportunityDataServicesTests.FinancialHistory_ReportsSegmentsAndYearOverYearGrowth` proves the round trip through SQL Server (30 % revenue growth, +5 points margin, 25 % EPS).
    * *Status*: `DONE`

#### EPIC-106: Investment Thesis Management Framework
* **FEAT-1061: Living Thesis Lifecycle & Assumption Monitoring**
  * `WI-0021` | `P1` | **Implement `InvestmentThesis` Domain Framework**
    * *Description*: Implement domain entity `InvestmentThesis` in `PIQ.Domain` comprising `ThesisStatement`, `Assumptions`, `Risks`, `Catalysts`, `ConfidenceScore`, `PredictabilityScore`, and `ThesisHealthScore`.
    * *Acceptance Criteria*: Represents living investment rationale and explicit assumptions per opportunity.
    * *Evidence*: `InvestmentThesis` extended with `LifecycleState`, `RequiresHumanReview` and `LastHealthAssessmentAt`; `ThesisVocabulary` carries the controlled vocabularies (`AssumptionValidationStatus`, `RiskSeverity`, `CatalystImpact`) with `IsKnown`; `ThesisInvariants` rejects an unnamed or over-long statement, an unknown status/severity/impact, an evaluated assumption without an evaluation date, an out-of-range probability and a catalyst without a date. `IThesisService`/`ThesisService` submit a full thesis and **adopt the ingestion-created row** instead of inserting a second one, reconciling assumptions by identity (`DEC-031`). `ThesisInvariantsTests` (9) cover every refusal; `ThesisFrameworkTests.SubmittingAThesis_AdoptsTheIngestionRowAndStoresItsEvidence` and `ResubmittingAThesis_ReconcilesItsAssumptionsByIdentity` prove the aggregate and its identity rules against SQL Server.
    * *Status*: `DONE`
  * `WI-0022` | `P1` | **Implement Thesis Lifecycle State Machine**
    * *Description*: Build thesis state transition service enforcing the lifecycle sequence: *Created → Validated → Monitored → Challenged → Adjusted → Retired*.
    * *Acceptance Criteria*: State transitions trigger audit log entries and update `current-handoff` records.
    * *Evidence*: `ThesisLifecycleTransitions` (pure, `PIQ.Domain.Analytics`) publishes the legal edges, `AllowedFrom` and `NextForwardState`; `ThesisLifecycleService.TransitionAsync` checks the edge, re-checks the invariants on the way into `Validated`, and writes the state change together with a `ThesisLifecycleTransitions` row (who/when/from/to/why) in one `SaveChanges` (`DEC-027`); `POST /api/thesis/{id}/transitions` maps an illegal move to `409`, an unexplained move to `400` and a missing thesis to `404`, and `GET /api/thesis/{id}/history` reads the trail. `ThesisLifecycleTransitionsTests` (8) pin the sequence, the terminal state and self-transition; `ThesisFrameworkTests` prove the audit row, the refusal of a skipped state, the refusal to validate an assumption-free thesis, and all four HTTP mappings. "Update `current-handoff` records" is satisfied by the wave closure record: a runtime endpoint does not rewrite session state.
    * *Status*: `DONE`
  * `WI-0023` | `P2` | **Implement Assumption Validation & Health Scoring Engine**
    * *Description*: Implement engine to evaluate incoming company, industry, and macro evidence against explicit thesis assumptions, calculating dynamic `ThesisHealthScore` (0–100%).
    * *Acceptance Criteria*: Contradictory fundamentals degrade `ThesisHealthScore` and flag thesis for human review.
    * *Evidence*: `ThesisHealthCalculator` (pure) weights Validated 1.0 / Unverified 0.5 / Challenged 0.3 / Contradicted 0, scores the mean of clamped confidence, and raises `RequiresHumanReview` on any contradiction or a score under 50; `IThesisHealthService`/`ThesisHealthService` persist the score, the flag and a `ThesisHealthAssessments` row carrying counts, rationale and an evidence fingerprint, append-only (`DEC-026`); `POST /api/thesis/{id}/assessments` and `GET …/assessments` expose it. `ThesisHealthCalculatorTests` (7) prove degradation, weighting, the threshold, clamping and fingerprint stability; `ThesisFrameworkTests.Contradiction_DegradesTheHealthScore_AndRaisesTheReviewFlag` records contradicting evidence and observes 90 → 45 with the review flag raised and two assessment rows.
    * *Status*: `DONE`

* **FEAT-1062: Thesis Management Follow-ups Logged and Closed by the `WAVE-1.3` Refinement**
  * `WI-0075` | `P2` | **Recalculate thesis health on a schedule**
    * *Description*: `ThesisHealthService.AssessAsync` recomputes the score on demand only. Nothing recomputes it after evidence changes, so `ThesisHealthScore` and `RequiresHumanReview` go stale until someone calls `POST /api/thesis/{id}/assessments`, and the weekly Hangfire audit job does not touch theses.
    * *Acceptance Criteria*: A recurring job assesses every thesis whose evidence changed since its last assessment, is idempotent (an unchanged thesis writes no row), and reports the count assessed and flagged through the run record the other jobs already use.
    * *Evidence*: `PiqRecurringJobIds.ThesisHealthWeekly` (`piq-thesis-health-weekly`, Sunday 04:00 UTC) + `ThesisHealthRecalculationJob` registered scoped and in storage; `IThesisHealthService.RecalculateAsync` compares the evidence fingerprint with the latest assessment and writes nothing when they match (`DEC-033`), `IThesisRepository.ListAssessableThesisIdsAsync` enumerates every non-retired thesis, and the run reports considered/assessed/unchanged/flagged counts while isolating per-thesis failures. `ThesisHealthRecalculationJobTests` (4) prove the counts, the deduplication, the failure isolation and the empty run; `SchedulingDashboardTests` observes the job in storage; `ThesisRefinementTests.RecalculatingAThesis_WithoutNewEvidence_WritesNoAssessment` proves against SQL Server that a second run writes no row and that new evidence produces exactly one more assessment.
    * *Status*: `DONE`
  * `WI-0076` | `P2` | **Expose the theses that need human review**
    * *Description*: `RequiresHumanReview` and `ThesisHealthScore` are stored and indexed, but no endpoint answers "which theses need a decision". A portfolio manager has to read every thesis to find the ones a contradiction has flagged.
    * *Acceptance Criteria*: One query returns the flagged theses with their score, the last assessment instant and the contradicting assumption count, ordered worst first, and is capability-guarded like the rest of the thesis surface.
    * *Evidence*: `IThesisRepository.ListRequiringReviewAsync` projects the queue in one query (flagged, non-retired, worst score first, with ticker and the latest contradiction count), `ThesisReviewService` maps it to `ThesisReviewItemModel`, and `GET /api/thesis/review?take=` serves it under `Thesis.Read` (`DEC-034`). `ThesisRefinementTests.TheReviewQueue_ListsTheFlaggedThesis_WithItsContradiction` proves a healthy thesis is absent, then records contradicting evidence, reassesses, and reads the entry back over HTTP with `RequiresHumanReview`, `ContradictedCount = 2`, score `0` and the ticker.
    * *Status*: `DONE`
  * `WI-0077` | `P2` | **Cover SEC company-facts ingestion end to end**
    * *Description*: `SecEdgarPayloadReader` maps companyfacts to `FinancialPeriod` and companyconcept to `SegmentPerformance`, and `SecEdgarConnectorTests` prove the mapping, but no integration test asserts that those rows reach SQL Server through `ICanonicalIngestionService`. `WAVE-1.3` read the period tables through a repository and had to seed rows directly to do it.
    * *Acceptance Criteria*: An integration test ingests a minimal companyfacts payload through `ICanonicalIngestionService` and reads the resulting `FinancialPeriod` and `SegmentPerformance` rows back through `IFinancialPerformanceRepository`, including the derived COGS and the year-over-year comparison the read path now computes.
    * *Evidence*: `CanonicalSeed.IngestCompanyFactsAsync` delivers an XBRL company-facts payload through `ICanonicalIngestionService` against an ingested opportunity, and `SecFinancialIngestionTests` (3) read the result back: two periods with derived gross profit, COGS (`revenue - gross profit`), 50 % margin and free cash flow (`operating cash flow - capex`); year-over-year growth of 30 % revenue, +5 margin points and 25 % EPS through `IFinancialPerformanceService`; and an idempotent replay that records no new fact and leaves the history at two periods.
    * *Status*: `DONE`
  * `WI-0078` | `P2` | **Record authorship of thesis content revisions**
    * *Description*: Lifecycle transitions carry who, when, from, to and why, but a submission that rewrites the thesis statement, its assumptions, risks and catalysts records no author. Content authorship was deliberately left out of `WAVE-1.3` (the audit obligation in `WI-0022` is on state changes), which means two different edits are indistinguishable in the trail.
    * *Acceptance Criteria*: A content revision records the acting principal, the instant and a digest of what changed; the revision appears in the thesis history next to the transitions; a caller cannot submit without an authenticated principal.
    * *Evidence*: `ThesisContentRevision` + `ThesisContentRevisions` (pure: per-section SHA-256, ordered canonically, `created`/`unchanged`/changed sections) and a `ThesisContentRevisions` table with a cascade and both indexes; `ThesisService.SubmitAsync(draft, actor)` writes the revision in the same `SaveChanges` as the body (`DEC-032`), `IThesisService.GetRevisionsAsync` + `GET /api/thesis/{id}/revisions` read it back, and the actor comes from the authenticated principal on `POST /api/thesis`. `ThesisContentRevisionsTests` (7) cover the first revision, the unchanged resubmission, section naming and order, reordering, evidence movement and the counts; `ThesisRefinementTests.SubmittingAThesis_RecordsWhoChangedWhat_AndAnIdenticalSubmissionRecordsNothing` proves the row, its author, the no-op resubmission and the `statement` summary after an edit.
    * *Status*: `DONE`

---

### Wave 1.4: Multi-Factor Analytics, Expectation Governance & Event Intelligence (`WAVE-1.4`)
*Session Context*: `Session: Stage-1-Wave-1.4`  
*Focus*: Multi-Factor Opportunity Intelligence Framework (MOIF 7-Dimension scoring), Expectation Governance (Confidence vs. Predictability), Total Return Attribution, and Event-to-Expectation mapping.

#### EPIC-107: Multi-Factor Opportunity Intelligence Framework (MOIF)
* **FEAT-1071: MOIF 7-Dimension Scoring Engine**
  * `WI-0024` | `P1` | **Implement MOIF 7-Dimension Scoring Algorithms**
    * *Description*: Implement quantitative scoring services across the 7 MOIF dimensions: *Market Structure, Security Strength, Technical Confirmation, Contract Quality, Risk/Reward Analysis, Historical Analogue Analysis,* and *Thesis Integrity*.
    * *Acceptance Criteria*: Scoring algorithms calculate normalized sub-scores (0–100) from underlying fundamental and technical inputs.
    * *Evidence*: `MarketStructureScorer`, `SecurityStrengthScorer`, `TechnicalConfirmationScorer`, `ContractQualityScorer`, `RiskRewardScorer`, `HistoricalAnalogueScorer` and `ThesisIntegrityScorer` are pure `static` functions over `MoifScoringContext`, assembled by `MoifScoringEngine`, sharing the arithmetic in `MoifScoring` (`DEC-035`). Every sub-score is either available with a score, rationale and evidence lines, or unavailable **with a reason** — never a silent zero. Thesis Integrity delegates to `ThesisHealthCalculator` so the platform has one health number (`DEC-037`); "current price" is the latest recorded close, falling back to `PreviousClose` (`DEC-038`). `MoifDimensionScorersTests` (14) pin each dimension's available path, each unavailable path, the band boundaries and the delegate-to-health equality (62.5 for 100/validated + 50/unverified).
    * *Status*: `DONE`
  * `WI-0025` | `P1` | **Implement Composite Intelligence Score Calculator**
    * *Description*: Implement `OpportunityMetrics` calculator aggregating sub-scores into core platform metrics: `OpportunityScore`, `RiskScore`, `ConfidenceScore`, `PredictabilityScore`, and `EventSensitivityScore`.
    * *Acceptance Criteria*: Composite metrics populate `OpportunityItem.Metrics` and persist to SQL Server.
    * *Evidence*: `MoifCompositeCalculator` aggregates the dimensions by weighted mean over those the evidence could score (`DEC-036`), with `EvidenceDepthCalculator` (confidence), `PredictabilityCalculator` (stability, `DEC-040`), `RiskProfileScorer` (higher = riskier, `DEC-041`) and `EventSensitivityCalculator` as the four companion scores; the fingerprint hashes the evidence and never the clock (`DEC-039`). `IOpportunityMetricsService` + `OpportunityMetricsRepository` write the scores on `OpportunityMetrics` and one `OpportunityMetricAssessments` row (scores, dimension count, rationale, fingerprint, sub-scores as JSON) in one unit of work; endpoints `GET …/metrics`, `GET …/metrics/dimensions`, `POST …/metrics/assessments`, `GET …/metrics/assessments`. `MoifCompositeCalculatorTests` (7) pin the renormalisation, the four companion scores, the not-assessable case and fingerprint stability; `OpportunityMetricsTests` (6) prove the persisted scores against SQL Server, the idempotent recomputation, the fingerprint moving when evidence moves, the live score recording nothing, the capability refusal and `404`.
    * *Status*: `DONE`

* **FEAT-1072: Expectation Governance & Performance Attribution Engine**
  * `WI-0026` | `P1` | **Implement Expectation Governance & Scenario Analysis Engine**
    * *Description*: Build Expectation Governance Engine explicitly differentiating **Confidence** (evidence depth) vs **Predictability** (environment stability) across Bull, Base, and Bear scenarios.
    * *Acceptance Criteria*: Evaluates `ExpectationRecord` instances and computes forecast variance upon outcome realization.
    * *Evidence*: `ExpectationGovernanceCalculator` (pure, fingerprinted) analyses the latest recorded measure: anchor = mean of the recorded expectations, dispersion = population σ floored at 5 % of the anchor, Bull/Base/Bear = the anchor ±2σ with half-σ bands, realised variance over the resolved expectations and the resolved share beside them (`DEC-042`). Confidence and Predictability are **read off the stored `OpportunityMetrics`**, never recomputed (`DEC-040`). `IExpectationGovernanceRepository` + `ExpectationGovernanceService` + `ExpectationEndpoints` (`GET …/expectations`, `GET …/expectations/scenarios`, `POST …/expectations/assessments`). `ExpectationGovernanceCalculatorTests` (9) hand-compute the bands, the floor, the resolved share, the zero-base variance and determinism; `ExpectationGovernanceTests` (4) prove the not-assessable record, the stored row, the unchanged stored metrics and the `404`s.
    * *Status*: `DONE`
  * `WI-0027` | `P2` | **Implement Total Return Performance Attribution Engine**
    * *Description*: Implement `PerformanceAttributionEngine` decomposing investment returns into capital appreciation, option premium income, dividend yield, and risk-adjusted efficiency (Sharpe ratio).
    * *Acceptance Criteria*: Accurately attributes return sources across covered calls, cash-secured puts, and equity positions.
    * *Evidence*: `PerformanceAttributionCalculator` (pure) resolves the strategy from the recorded contracts, computes capital gain on the recorded `Close` (never `AdjustedClose`, so a dividend is counted once), premium from the recorded mid quotes, dividends from the recorded bars, Sharpe (null when undefined) and maximum drawdown, and the parts always add to the total (`DEC-044`). `IPerformanceAttributionService` + `PerformanceAttributionRepository` record one row per measurement date (re-attribution replaces, never appends) with the resolved strategy, and `AttributionEndpoints` serves `POST/GET …/attribution`. `PerformanceAttributionCalculatorTests` (13) cover the covered-call decomposition, the cash-secured put, dividends-only, a below-entry exit, permuted input order, a too-short window, zero-premium contracts and the deliberate non-use of `AdjustedClose`; `PerformanceAttributionTests` (4) prove the recorded window, the premium component, the replace-not-append rule and the `404`s against SQL Server.
    * *Status*: `DONE`

#### EPIC-108: Event Intelligence Architecture
* **FEAT-1081: Event Ingestion & Event-to-Expectation Mapping Pipeline**
  * `WI-0028` | `P1` | **Implement Corporate, Industry & Macro Event Ingestion Pipeline**
    * *Description*: Build event processing pipeline to ingest earnings releases, leadership changes, M&A announcements, regulatory shifts, and Federal Reserve interest rate actions.
    * *Acceptance Criteria*: Events map to affected `OpportunityItem` records and persist in PostgreSQL `JSONB` metadata.
    * *Evidence*: `CanonicalIngestionService` writes one `EventMetadataEntry` per ingested corporate (`SEC EDGAR` submissions → `Filing`) and industry (`FRED` observations → `Macroeconomic`) event, after the canonical rows and the search documents, in the same ingestion run. `EventMetadataFactory` projects the event onto a camelCase `jsonb` payload (class, classification, title, summary, the three impacts — `null` for an industry event that records none — event date, symbol, opportunity id, natural key, fingerprint, provider and dataset). Identity is `DeterministicGuid("event-metadata|" + ingestion fingerprint)`, so a replay updates the row it wrote instead of duplicating it (`DEC-043`). `EventMetadataIngestionTests` (3) prove the projection and reader round-trip, the idempotent replay and that two event classes both land.
    * *Status*: `DONE`
  * `WI-0029` | `P1` | **Implement Event Impact Scoring & Recalibration Engine**
    * *Description*: Build 4-step Event-to-Expectation pipeline: (1) Identify impacted opportunities, (2) Identify impacted assumptions, (3) Score significance (*Strong Positive* to *Strong Negative*), (4) Recalculate Opportunity, Risk, Confidence, and Thesis Health Scores.
    * *Acceptance Criteria*: High-impact negative events trigger automatic score recalibration and alert notification.
    * *Evidence*: `EventImpactCalculator` (pure) classifies the event (the recorded classification wins over a derived one), measures magnitude as the largest recorded movement over the 25-point material band, decides notification at the 40-point threshold and implicates assumptions by significant shared tokens; `EventScoreAdjustmentCalculator` derives the point deltas (negative: opportunity −magnitude/4, risk +magnitude/4, confidence −magnitude/4; positive: the mirror at /8) and `EventImpactService` runs the four steps end to end: resolve the opportunity, assess against the thesis assumptions, decide significance, then ask `IOpportunityMetricsService` to recompute and persist with the adjustments recorded *beside* the composite (`DEC-041`), writing an `EventRecalibrations` row and — for a material negative event — a `UserNotifications` row. Endpoints `POST /api/events/{id}/recalibrate`, `GET …/recalibrations`, `GET /api/notifications`, `POST /api/notifications/{id}/read`. `EventImpactCalculatorTests` (19) pin the vocabulary, magnitude, classification precedence, notification threshold, strong upgrade and assumption matching; `EventScoreAdjustmentCalculatorTests` (10) pin the arithmetic; `EventRecalibrationTests` prove the recalibration, the notification and the marking-read against SQL Server.
    * *Status*: `DONE`

#### Discoveries logged by this wave

  * `WI-0079` | `P1` | **Scope macro/industry ingestion fingerprints to the opportunity**
    * *Description*: `LoadRecordedFingerprintsAsync` filters on the fingerprint alone while the canonical industry row is per-opportunity, so a second opportunity ingesting the same FRED observation recorded nothing at all — silently, with the run reporting a complete ingestion. Observed live during the `WAVE-1.4` suite: `DFF|2025-09-01` was ingested for one opportunity and the next opportunity's ingest wrote zero canonical rows.
    * *Acceptance Criteria*: A second opportunity ingesting the same macro observation records its own row; an integration test proves both opportunities see the observation; and the same observation for the *same* opportunity is still a replay.
    * *Evidence*: `CanonicalIngestionService.BuildDrafts` now names the owning opportunity in an industry event's natural key (`{opportunityId:N}|{series}|{date}|{title}`), so the fingerprint — and therefore the uniquely indexed `ConnectorIngestionRecords` row and the `jsonb` metadata identifier derived from it — is per opportunity (`DEC-049`). Corporate events are unchanged: their key already carries the opportunity's own ticker. `CanonicalSeed.IngestMacroObservationAsync` drives the real FRED payload shape through the single write path. `MacroIngestionSharingTests` (2) prove that two opportunities each insert one row and both see the observation (the first fails with `CanonicalRowsInserted = 0` on the pre-fix key), and that replaying it for the same opportunity still inserts nothing.
    * *Status*: `DONE`
  * `WI-0080` | `P2` | **Expose ingested event metadata over HTTP**
    * *Description*: Nothing in `src/PIQ.WebAPI` reads `IEventMetadataRepository`, so the `jsonb` rows written by ingestion were reachable only in process: written, stored, and invisible to every client.
    * *Acceptance Criteria*: A capability-guarded endpoint returns the recorded metadata with the filters the repository already supports, and an integration test reads back a row the ingestion wrote.
    * *Evidence*: `GET /api/events/metadata` (`Opportunity.Read`) with `opportunityId`, `eventType`, `contains` and `take`; `EventMetadataQueryService` validates the containment filter as a JSON object before it reaches SQL (`400` otherwise) and projects the payload as a `JsonElement` with `payloadParsed` so a malformed row is reported rather than failing the list (`DEC-051`). `EventMetadataQueryTests` (2) ingest one FRED observation and read it back over HTTP by opportunity, by class and by ``@>`` containment, with the payload arriving as a JSON object; a non-object filter answers `400` and an unauthenticated caller is refused. `EventIntelligenceEndpointTests` asserts all six routes.
    * *Status*: `DONE`
  * `WI-0081` | `P2` | **Record expectations through a service instead of direct inserts**
    * *Description*: No route, service or ingestion path created an `ExpectationRecord`; the governance engine therefore read a record the platform could not produce, and the integration fixtures inserted the rows directly.
    * *Acceptance Criteria*: One capability-guarded submission path records an expectation with its type and expected value, refuses a submission it cannot record with its reason, and does not record an unresolved expectation twice; a submitted expectation is then governed.
    * *Evidence*: `ExpectationSubmissionRules` (pure): category trimmed and bounded at 64 characters, a repeat found only among *unresolved* rows, and the recorded row built open with no outcome — reusing `ExpectationGovernanceCalculator.IsResolved`, made public so one predicate answers the question (`DEC-052`). `IExpectationService`/`ExpectationService` decide on the same snapshot they read, `IExpectationGovernanceRepository.AddExpectationAsync` sets the shadow owner key, and `POST /api/opportunities/{id}/expectations` under `Thesis.Modify` answers `201` recorded, `200` already recorded, `400` with the rule reason and `404` for an unknown opportunity. `ExpectationSubmissionRulesTests` (8) pin the normalisation, both bounds, the repeat rule in four states and the created row; `ExpectationSubmissionTests` (4) prove over HTTP that a submission is recorded and governed (anchor 120 from 110 and 130), that a repeat writes nothing and returns the same row, that an `analyst` is refused the write but allowed the read, and both refusals.
    * *Status*: `DONE`
  * `WI-0082` | `P2` | **Ingest option chains and dividends so attribution and contract quality read recorded quotes**
    * *Description*: No connector payload reader produces `OptionContract` rows, and the chart reader never sets `TradeBar.Dividend`; both the contract-quality dimension and the premium/dividend components of the return attribution are therefore structurally zero against live ingestion and can only be exercised with rows inserted by a fixture.
    * *Acceptance Criteria*: A provider reader maps an option chain and a dividend history into the canonical model, and an integration test attributes premium and dividend income from ingested rows alone.
    * *Status*: `PROPOSED`
  * `WI-0083` | `P3` | **Persist the analysed expectation measure on the scenario assessment**
    * *Description*: `ExpectationScenarioAssessments` had no `ExpectationType` column, so a stored assessment could not name the measure it analysed without parsing its own rationale, while the live preview could — the persisted record said less than the value it was derived from.
    * *Acceptance Criteria*: The row records the analysed type, the read model exposes it, and a migration carries the existing rows.
    * *Evidence*: `ExpectationScenarioAssessment.ExpectationType` (bounded by `ClassificationLength`), written from the analysis result in `ExpectationGovernanceService.AssessAsync` and mapped onto `ExpectationAssessmentModel` (`DEC-053`); migration `WAVE14_ExpectationAssessmentMeasure` adds the column with an empty default, so existing rows report an unknown measure rather than a guessed one. `ExpectationSubmissionTests.ASubmittedExpectation_IsRecordedAndThenGoverned` now assesses over HTTP and reads the measure back both from the response and from the reloaded governance state.
    * *Status*: `DONE`
  * `WI-0084` | `P3` | **Decide the dispersion floor when the anchor is zero**
    * *Description*: The scenario dispersion floor is `|anchor| × 5 %`, which is itself zero when every recorded expectation is zero, collapsing the range to a zero-width band — the one case the non-zero floor cannot cover. Implemented literally and documented; the convention needs a decision either way.
    * *Acceptance Criteria*: A recorded decision states what a zero anchor means, and the calculator's tests pin it.
    * *Status*: `PROPOSED`
  * `WI-0085` | `P1` | **Measure an event's impact from the evidence the platform already holds**
    * *Description*: No connector produces an event with a measured movement — the SEC filings reader writes every filing as `Unclassified` with zero impacts, and the FRED reader records none at all — so the notification half of event intelligence was unreachable from live ingestion and only a fixture writing impacts could exercise it. The platform now measures the reaction an event's date divides the recorded sessions into, rather than waiting for a provider to state one.
    * *Acceptance Criteria*: A corporate event that records no movement is measured from the sessions already in the system of record (baseline drift subtracted, abnormal return translated into points of the material band and capped at one band); a recorded impact always wins over a measured one; an event whose reaction cannot be measured records why instead of a zero; and one integration test drives a notification from ingested rows alone.
    * *Evidence*: `EventReactionMeasurer` (pure): sixty-session baseline (twenty minimum), five-session reaction window, baseline mean daily drift subtracted from the raw move, two points per percent of abnormal return against a 12.5 % full band, capped at ±25 (`DEC-047`). `EventImpactService.MeasureReactionAsync` applies it only when all three recorded impacts are zero, carries the measurement into the recalibration's rationale, and leaves industry events unmeasured by design. `IEventRecalibrationRepository.GetReactionBarsAsync` reads only the bounded window. `EventReactionMeasurerTests` (8) pin the short-baseline and no-reaction refusals, the negative and positive mappings, the drift subtraction (−0.5 % from a half-percent-a-session baseline), the band cap, the dropping of unusable closes and fingerprint stability; `EventReactionMeasurementTests` (2) prove against SQL Server that an ingested filing with `Unclassified` and no impacts and a ten-percent fall across the reaction window recalibrates at magnitude 80, records `−20 / +20 / −20` and raises one `Critical` notification, while an event dated after the last session records why nothing moved.
    * *Status*: `DONE`
  * `WI-0086` | `P2` | **Address an industry event by the identity its table has**
    * *Description*: `IndustryEvents` declares no key, so EF assigns `int IDENTITY`. The recalibration surface was `Guid`-shaped, and an `isIndustryEvent` flag could only ever produce `404` because a `Guid` cannot name an `int` row — an industry event was unreachable over HTTP at all. Both event kinds now have a route that carries their real key (and the flag is gone), so the API says what it can address instead of offering a switch that cannot work.
    * *Acceptance Criteria*: An industry event is recalibrated over HTTP by its integer identity; the GUID-shaped corporate route keeps answering `404` for one instead of guessing a row; and the recalibration records the event by category and title because no `Guid` names it.
    * *Evidence*: `POST /api/events/industry/{eventId:int}/recalibrate` → `Analytics.Execute`, mapped in `EventIntelligenceEndpoints` and wired to the existing `RecalibrateIndustryEventAsync`; the corporate route's summary now points at it. `EventIntelligenceEndpointTests` asserts all five routes and their capabilities from endpoint metadata; `IndustryEventRouteTests` proves the pipeline over HTTP (recalibration recorded, recorded `Negative` kept, magnitude 0, all three adjustments 0, no notification), the `404` for an unknown identity and the `404` the corporate route still returns for an industry event. Identity unification remains open as `WI-0088`.
    * *Status*: `DONE`
  * `WI-0087` | `P2` | **Scope notifications to their recipient, or record that Phase 1 is single-tenant**
    * *Description*: `UserNotifications` has no recipient column, so `GET /api/notifications` returns every notification in the system and any holder of `Opportunity.Update` can acknowledge anyone's. Acceptable only if single-tenancy is a recorded decision rather than an omission.
    * *Acceptance Criteria*: Either the row carries a principal and the two routes filter on the caller, or a decision records the single-tenant scope and the routes say so.
    * *Status*: `PROPOSED`
  * `WI-0088` | `P3` | **Give `IndustryEvent` a `Guid` identity so both event tables and their metadata share one key**
    * *Description*: An industry event is identified by an `int` identity in SQL Server, while the `jsonb` metadata row the ingestion writes for the same event is keyed by a deterministic `Guid` derived from its fingerprint. `WI-0086` gave the two tables a route each, which closed the dead end; what remains is that a reader holding one identifier cannot reach both records. The owned collection would declare `(OpportunityId, Id)` with a `Guid` id, the repository would read it with `EF.Property<Guid>`, and the `int` route and service overload would be retired.
    * *Acceptance Criteria*: `IndustryEvents` carries a `Guid` key that matches the metadata row's derived identifier, a migration carries the existing rows (or records that none are kept), and one query resolves an event through both stores by one identifier.
    * *Status*: `PROPOSED`
  * `WI-0089` | `P2` | **Record the outcome of a recorded expectation**
    * *Description*: `WI-0081` gave expectations a producer, but nothing recorded what actually happened: `ActualValue`, `Variance` and a resolved `Status` were still written by fixtures, so the resolved half of governance — realised variance and the resolved share — was fed by test data.
    * *Acceptance Criteria*: A capability-guarded path records the realised value against an expectation, derives the variance and the status from it, and refuses to overwrite an already resolved expectation; one integration test resolves through the API and reads the variance back through the governance assessment.
    * *Evidence*: `ExpectationSubmissionRules.ApplyOutcome` (pure) sets the realised value, the variance (`actual − expected`) and the status (`Exceeded`/`Missed`/`Realized`, naming the direction of the value rather than whether it was good); `POST /api/opportunities/{id}/expectations/{expectationId}/outcome` under `Thesis.Modify` answers `201` recorded, `200` for a retry of the same value and `409` for a different one, because a recorded outcome is history and the platform has no correction trail to write a replacement into (`DEC-054`). `RecordedExpectation` carries the row identifier the aggregate does not expose, so a caller can address one expectation without a persistence detail leaking into the model. `ExpectationSubmissionRulesTests` (+4) pin the three directions, the variance sign and a zero outcome resolving by its status; `ExpectationOutcomeTests` (4) prove over HTTP that a 104 outcome against a 110 expectation reports `−6`/`Missed`, that governance then reports 100 % resolved at `−5.45 %`, that a retry writes nothing and a conflicting value is refused, that the same measure can be expected again for the next cycle, and the `404`/`403` refusals.
    * *Status*: `DONE`
  * `WI-0090` | `P3` | **Record a correction when a recorded outcome turns out to be wrong**
    * *Description*: An outcome is refused once recorded (`DEC-054`), which is honest but leaves a real gap: a mistyped realisation can never be fixed, and the expectation stays wrong forever. Closing it needs a correction trail — a new row that supersedes the old one, with who changed it and why — rather than an update in place.
    * *Acceptance Criteria*: A correction supersedes the recorded outcome without destroying it, the governance analysis reads the current one, and the superseded value remains readable with its author and reason.
    * *Status*: `PROPOSED`

---

### Wave 1.5: Microsoft Agent Framework Engine & Digital Investment Memory (`WAVE-1.5`)
*Session Context*: `Session: Stage-1-Wave-1.5`  
*Focus*: Microsoft Agent Framework C# orchestration, 8 specialized C# agents, AI guardrail enforcement, in-process Channels messaging, and Digital Investment Memory (DIM) indexing/variance analysis.  
*Wave Status*: `DONE` — `WI-0030` … `WI-0034` complete and validated (2026-11-21). No package was added: `DEC-046` keeps the agent runtime an open, reversible decision. Closure record: `docs/handoff/Wave-1-5.md`.

#### EPIC-109: Microsoft Agent Framework Engine & Multi-Agent Framework (MAF)
* **FEAT-1091: Agent Engine Infrastructure & C# Agent Roles**
  * `WI-0030` | `P1` | **Build the agent engine infrastructure & in-process Channels**
    * *Description*: Build `PIQ.AgentEngine` — the layer that will host Microsoft Agent Framework — behind a provider-agnostic `IAgentModelClient` seam with a deterministic stub, and implement in-process inter-agent communication over native `.NET System.Threading.Channels`. No package is added: the runtime is a procurement decision (`DEC-046`), so the item delivers the shape an approved runtime plugs into rather than the runtime.
    * *Acceptance Criteria*: The engine initializes from the composition root, routes messages asynchronously between two agent roles through bounded per-role channels without an external queue, records one audit row per turn (role, model id, request/response/evidence fingerprint, duration), and no test requires a live model.
    * *Evidence*: `IAgentModelClient` + `AgentModelRequest`/`AgentModelResponse` (digests cover the ask and the answer, never the clock — `DEC-039`) with `DeterministicAgentModelClient` answering from the request fingerprint and naming the evidence it did not read (`DEC-046`). `AgentMessageEnvelope` carries a content-derived identity, a correlation that survives the reply and the evidence fingerprint; `AgentChannelRouter` gives each of the eight roles a bounded inbox **and** a bounded replies queue (`FullMode.Wait`, capacity `PIQ:Agents:Channels:Capacity`) so a full queue holds its producer instead of dropping a turn and an answer can never be picked up as a fresh request (`DEC-056`). `AgentTurnExecutor` refuses a turn when `PIQ:Agents:Enabled` is false, records a failure when the client throws, records a timeout past `TurnTimeoutSeconds`, and records-then-propagates a caller cancellation; every exit writes exactly one `AgentTurnRecord` through `IAgentTurnAuditSink` (`DEC-055`). `AgentTurnDispatcher` drains one role's inbox and routes the answer back to the sender. `AddPiqAgentEngine` wires all of it and `Program.cs` logs its state at startup. `AgentModelSeamTests` (4), `AgentMessageEnvelopeTests` (5), `AgentChannelRouterTests` (6), `AgentTurnExecutorTests` (7), `AgentTurnDispatcherTests` (2) and `AgentEngineRegistrationTests` (5) pin it — no network, no model. Suite **304 passed / 0 failed** (unit), **97 passed / 0 failed** (integration), Release gate **0/0**, seam **7 checks**.
    * *Status*: `DONE`
  * `WI-0031` | `P1` | **Implement 8 Specialized C# Agent Roles**
    * *Description*: Implement the 8 specialized C# agent classes:
      1. `OpportunityAnalystAgent`: Setup identification and strategy evaluation.
      2. `ThesisGuardianAgent`: Thesis assumption auditing against new fundamentals.
      3. `RiskAnalystAgent`: Multi-domain position, portfolio, and Greeks risk scoring.
      4. `NewsAnalystAgent`: Unstructured news processing and sentiment extraction.
      5. `IndustryAnalystAgent`: Sector trend and macroeconomic monitoring.
      6. `EventAnalystAgent`: Event-to-expectation impact scoring.
      7. `PerformanceAnalystAgent`: Return decomposition (capital, premium, dividend).
      8. `HistorianAgent`: Digital Investment Memory historical analogue search.
    * *Acceptance Criteria*: All 8 agents execute assigned analytical tasks using specialized prompt contracts and tool interfaces.
    * *Evidence*: `AgentRoleContract` (role, identity name, purpose, instruction, tool names) and `AgentRoleCatalog` (one contract per role, duplicates refused) define the eight roles as data rather than eight classes, because what differs between them is the instruction and what each may read, not the execution path (`DEC-058`). `AgentTurnExecutor` attaches the contract's prompt to every ask — never the message — so the turn digest covers the instruction it ran under. `GuardrailedAgentToolRunner` refuses a tool the calling role's contract does not name. Five read tools ship over the existing repositories: `read-thesis`, `read-metrics`, `read-events`, `read-attribution`, `read-memory`, each answering with the record's own evidence fingerprint where it has one. `AgentRoleContractTests` (7) prove the eight roles match `PiqAgentIdentities`, that every prompt carries the rule and the prohibitions, that every named tool is exposed and none states a write, the allow-list behaviour, and the three catalog refusals. `AgentTurnExecutorTests.TheAskCarriesTheRolesPromptContractNotOneTheSenderCouldWrite` proves the prompt reaches the model seam from the catalog. `AgentGuardrailHostTests.ARoleReadsTheRecordItIsContractedToReadAndCannotBorrowAnotherRolesTool` proves it in the host: the Historian reads an ingested thesis with a non-empty evidence fingerprint, the News Analyst is refused that tool, and a call naming no opportunity is answered as `NotFound` rather than as a refusal. Suite **327 passed / 0 failed** (unit), **100 passed / 0 failed** (integration), Release **0/0**, seam **7 checks**.
    * *Status*: `DONE`
  * `WI-0032` | `P1` | **Implement Strict AI Guardrails & Enforcement Middleware**
    * *Description*: Implement guardrail middleware enforcing the core rule: *"Analytics determine facts; AI explains meaning."* Block autonomous trade execution, score override, or statistical fabrication.
    * *Acceptance Criteria*: System rejects any attempt by an agent to execute order requests or alter quantitative MOIF calculations.
    * *Evidence*: Three locks, none of them prose (`DEC-057`). **Structural:** `IAgentReadTool` has one member, `ReadAsync`, returning evidence plus the fingerprint of the record it read — a write tool cannot be written against the contract. **Registry:** `ReadOnlyAgentToolbox` executes only registered read tools and refuses every other name with the rule. **Recogniser:** `AgentGuardrail.IsWriteShaped` refuses a name that states a write *before* the registry is consulted, so a mistakenly registered write tool still cannot run, and `GuardrailedAgentToolRunner` refuses an `Answered` result that carries no evidence fingerprint as ungrounded. Refusals are results, not exceptions, so a role loop can hand "you may not do that" back to the model. `AgentGuardrailTests` (14): a theory over `OpportunityMetrics.Assess`, `Moif.Score.Set`, `Thesis.Health.Override`, `Expectation.Record.Create`, `Orders.Place`, `Trade.Execute` and `SqlServerDbContext.Database.ExecuteSql` proves the tool is registered *and never reached* (`Calls == 0`) with the rule in the reason; an unregistered name is refused; a read tool answers with its evidence; an answer without a fingerprint is refused as ungrounded; a `NotFound` is an answer rather than a refusal; two tools cannot share a name; and two reflection facts guard the future — no member of the tool surface states a write or returns anything but `ValueTask<AgentToolResult>`, and no property of `AgentMessageEnvelope`, `AgentModelRequest`, `AgentModelResponse` or `AgentToolCall` can express a score, an order, a position or a target. `AgentGuardrailHostTests` (2) prove it in the composed Web API host the application actually boots.
    * *Status*: `DONE`

#### EPIC-110: Digital Investment Memory (DIM) & Institutional Learning
* **FEAT-1101: Institutional Memory Repository & Forecasting Variance Analysis**
  * `WI-0033` | `P1` | **Implement Digital Investment Memory Repository**
    * *Description*: Build Digital Investment Memory repository in `PIQ.Infrastructure` accumulating historical opportunities, original thesis assumptions, events, outcomes, post-mortems, and lessons learned.
    * *Acceptance Criteria*: Historical investment records persist permanently and support semantic full-text search via PostgreSQL `tsvector`.
    * *Evidence*: The memory stores only what has no home elsewhere — post-mortems, lessons learned and outcome narratives — in a PostgreSQL `memory_records` table with a generated `SearchVector` (title weight A, narrative weight B) and the fingerprints of the facts the narrative explains; one function `piq_search_memory` ranks those records **and** the indexed facts in a single `UNION`, so "have we seen something like this before" is answered across both halves (`DEC-059`, `DEC-045`). `PostgreSqlMemoryRepository` + `MemoryService` + three routes: `POST /api/memory/records` (`Thesis.Modify`, author from the canonical principal), `GET /api/memory/records/{id}` and `GET /api/memory/search?q=&opportunityId=&kind=&take=` (`Opportunity.Read`). `MemoryRecordRules` (pure) refuse a record with no title, no narrative, no opportunity and no symbol, more than 20 citations, an undefined kind, or a date after the instant it was recorded. `MemoryRecordRulesTests` (9) pin those refusals and the normalisation (symbol upper-cased, title and narrative trimmed, citations de-duplicated, blank author recorded as `unattributed`, omitted occurrence defaulting to the recording instant). `MemoryRecordTests` (3) prove against both stores that a recorded lesson is created, read back by identity and found by `tsvector` with a `<mark>` snippet and a non-zero rank, that a `kind` filter excludes it, that it **outlives the opportunity that taught it** after the opportunity is deleted, and that an `analyst` is refused the write while a blank title is refused with its reason.
    * *Status*: `DONE`
  * `WI-0034` | `P2` | **Implement Forecasting Variance Analysis Engine**
    * *Description*: Build variance engine comparing actual investment outcomes against original expectations, generating post-mortem learning metrics to calibrate future confidence scores.
    * *Acceptance Criteria*: Quantifies forecast accuracy and updates institutional learning logs in DIM.
    * *Evidence*: `ForecastVarianceCalculator` (pure) reads the expectations on file and the `Variance` **as recorded** — never recomputed, or the engine would judge a number nobody recorded (`DEC-060`) — and reports counts, the mean absolute miss, the signed bias, the worst miss, realised accuracy (`100 − mean absolute miss`, floored at zero), the calibration gap against a ten-point band and a verdict (`OverConfident`/`UnderConfident`/`Calibrated`/`Uncalibrated`); unresolved expectations are not misses and a zero expectation carries no percentage. `ForecastVarianceService` + two routes: `GET /api/opportunities/{id}/forecast-variance` (`Analytics.Execute`, records nothing) and `POST …/forecast-variance/calibration` (`Analytics.Execute`), which writes the analysis into the Digital Investment Memory as an `OutcomeNarrative` learning log (`DEC-059`) and answers `404` for an unknown opportunity and `409` when nothing recorded can be judged. Nothing writes `OpportunityMetrics`, a thesis score or an expectation: the suggested confidence is a proposal about the next expectation, recorded as a new fact. `ForecastVarianceCalculatorTests` (10) pin the not-assessable cases (no expectation, none resolved, only zero expectations), the 110 → 104 arithmetic (5.45 % miss, 94.55 % accurate, −5.45 % bias), the separation of bias from absolute miss, the zero-expectation exclusion, both calibration verdicts, the ten-point band, fingerprint stability without the clock, and that the calculator mutates none of the rows it reads. `ForecastVarianceTests` (2) prove over HTTP that a recorded expectation plus its outcome produce the analysis (5.45 / −5.45 / 94.55 / 94.55), that calibrating answers `201` and the learning log is then found by a memory search with `MemoryRecord` as its source, that an opportunity with no expectation answers `409` with its reason, and that an unauthenticated caller is refused.
    * *Status*: `DONE`
  * `WI-0091` | `P3` | **Bound how many agent turns a role may run per interval**
    * *Description*: The bounded channel bounds a queue's *size*, not its *throughput*: a producer that is drained as fast as it writes can keep a role answering forever, and once a real model sits behind `IAgentModelClient` every one of those turns is billed. Nothing today limits turns per minute, per opportunity or per caller.
    * *Acceptance Criteria*: A role's turn rate is bounded by a configured budget, a turn refused for that reason is recorded with its own outcome, and a test proves the refusal without a live model.
    * *Status*: `PROPOSED`
  * `WI-0092` | `P3` | **Run the turn loop as a hosted service**
    * *Description*: `AgentTurnDispatcher.RunAsync` is an `IAsyncEnumerable` — a sequence a host enumerates — and nothing in `PIQ.WebAPI` enumerates it. The engine is composed and every queue exists, but a request enqueued by a caller sits in its recipient's inbox until something runs the loop, which today is a test.
    * *Acceptance Criteria*: A hosted service (or an explicitly started worker) drains the configured roles' inboxes for the host's lifetime, an unhandled turn failure does not stop the loop, and shutdown completes the queues instead of abandoning queued turns.
    * *Status*: `PROPOSED`
  * `WI-0093` | `P3` | **Break ties in the metadata page so `take` is stable**
    * *Description*: `PostgreSqlEventMetadataRepository.FindAsync` orders by `EventTimestamp` only. Every event recorded for a single observation date shares that instant, so `Take(limit)` picks an arbitrary subset of them and the same query can return a different page from one call to the next — which is how `EventMetadataQueryTests` began failing once the table held more than fifty rows tied on `2026-03-16`. A page that cannot be reproduced cannot be cited.
    * *Acceptance Criteria*: The ordering names a secondary key (`CreatedAt` and then the identifier), a query repeated over tied rows returns the same page, and an integration test pins it with more tied rows than the requested limit.
    * *Status*: `PROPOSED`
  * `WI-0094` | `P2` | **Reconcile the agent identities' capabilities with the read-only tool surface**
    * *Description*: Every default agent identity in `PiqAgentIdentities` holds `Analytics.Execute`, which is the capability that persists an `OpportunityMetricAssessment` — a score write. The guardrail (`WI-0032`) refuses that write at the tool boundary, so nothing can reach it today, but the identity layer still authorizes what the rule forbids. Two answers are honest: narrow the agent capabilities to reads plus `Agent.Execute`, or keep the grant and record why the tool boundary, not the capability, is the enforcement point.
    * *Acceptance Criteria*: Either an agent principal can no longer exercise a score-writing capability, or a recorded decision states the boundary and a test proves that an agent token cannot reach the write route.
    * *Status*: `PROPOSED`

---

### Wave 1.6: Blazor WASM Presentation Layer & Analyst Workbenches (`WAVE-1.6`)
*Session Context*: `Session: Stage-1-Wave-1.6`  
*Session extent*: wave range `WAVE-1.6` · item range `WI-0035`, `WI-0059`, `WI-0045` (three of the nine backlogged items). The
other six were re-scoped to `WAVE-1.17` … `WAVE-1.20` on day one, because every one of them needs a package that has not been
approved (`DEC-061`, the same gate `DEC-046` set for the agent runtime).  
*Focus*: the package-free Blazor WASM client — shell, navigation and a page bound to the live API, the PIQ 08 Category B
display components, and the client state container.
*Wave Status*: `DONE` — opened 2026-11-22 and closed the same day with three items (`WI-0035`, `WI-0059`, `WI-0045`)
`DONE`; decisions `DEC-061` (packages/extent) and `DEC-062` (CORS and sign-in) were recorded before the first component.
Closure record: `docs/handoff/Wave-1-6.md`; evidence: `docs/validation/validation-index.md` § `WAVE-1.6`. Discoveries
`WI-0095` … `WI-0098` logged `PROPOSED`.

*What this wave does **not** contain*: MudBlazor, the Tailwind toolchain, ApexCharts, TradingView Lightweight Charts, Plotly,
Mermaid and bUnit. The shell is hand-written Razor over the client's own dark palette, the Category B components are typed
Razor with the thresholds living in the package-free `PIQ.Client.Shared` library, and every deferred item keeps its id and
its place in the epics below with a `Re-scoped` note pointing at its new wave.

#### EPIC-111: Client Application UI Framework & Category A Shell Layouts
* **FEAT-1111: MudBlazor & Tailwind WASM Client Shell (Category A Components)**
  * `WI-0035` | `P1` | **Build Blazor WASM Application Shell & Navigation Layout (Category A)**
    * *Description*: Build the Blazor WebAssembly client shell in `PIQ.Client.Wasm` adopting the PIQ 08 Category A component taxonomy: `PiqMainLayout`, `PiqTopAppBar`, `PiqNavDrawer`, `PiqBreadcrumbs`, and the slide-out `PiqAgentDrawer` for AI reasoning summaries. Configure the MudBlazor theme provider, dark-mode analyst palette, and Tailwind CSS utility classes.
    * *Acceptance Criteria*: WASM client loads natively in browser with dark-mode theme, responsive navigation drawer, sliding agent drawer, and 0 runtime errors.
    * *Note*: Promoted to `READY` on session open (2026-11-22), executed under `DEC-061`/`DEC-062`.
    * *Evidence*: `PiqMainLayout`, `PiqTopAppBar`, `PiqNavDrawer` (toggles; overlay below 901 px), `PiqBreadcrumbs`, `PiqAgentDrawer` (slide-out, `aria-hidden` when closed) and a dark palette in `wwwroot/css/app.css`; the template pages and the vendored Bootstrap distribution are removed. The default page lists real rows from `GET /api/opportunities` through `PiqApiClient`, with an explicit empty state and an explicit failure state; the detail page reads one recorded opportunity. `PiqApiClientTests.ASignedInClientSendsBothCredentialsToTheOpportunityRoute` pins the route and both credentials; `ClientCorsTests.ARealReadFromTheConfiguredOriginCarriesTheAllowanceAndTheRecordedPage` pins the response shape against a real ingested opportunity over the real host. Served over HTTP: `/` **200**, `css/app.css` **200**, `appsettings.json` **200**, `_framework/PIQ.Client.Shared.wasm` **200**. The drawer has no feed on purpose: `POST /api/agents/execute` is `501` and nothing lists recorded turns (`WI-0095`), so it renders an empty state naming that fact. **Limit:** no browser instrument exists in the session, so "0 runtime errors" rests on the zero-warning build plus the deserialization facts, not a rendered page (`WI-0096`). Suite **375 unit / 109 integration**, Release **0 warnings / 0 errors**.
    * *Status*: `DONE`
  * `WI-0036` | `P1` | **Build Primary Opportunity Intelligence & Expectation Governance Dashboard**
    * *Description*: Construct the 6-zone primary dashboard: (Zone 1) Opportunity & Expectation Summary Banner, (Zone 2) Living Thesis & Assumption Monitor, (Zone 3) Real-Time Technical Quote & Volume Panel, (Zone 4) Multi-Factor Intelligence Radar, (Zone 5) Corporate & Macro Event Timeline, (Zone 6) Slide-out AI Agent Reasoning Panel.
    * *Acceptance Criteria*: Primary dashboard renders all 6 zones responsively with dynamic data bindings to canonical `OpportunityItem` models.
    * *Note*: **Re-scoped to `WAVE-1.17`** (`DEC-061`). Readiness was re-assessed at that wave's open (`DEC-063` … `DEC-067`): zones 1, 2 and 5 were ready; Zone 3 was blocked on a bars route (`WI-0099`), which `WAVE-1.17` builds (`DEC-064`); Zone 4 needed no package, because a radar is geometry over recorded sub-scores (`DEC-063`); Zone 6 keeps its empty state until a durable turn store exists (`DEC-065`).
    * *Status*: `DONE` (WAVE-1.17, 2026-11-22)
    * *Evidence*: **Six zones on `Pages/Dashboard.razor`** (`/dashboard/{opportunityId:guid}`), each bound to a recorded route and each carrying its own loading, failure and absence state — one failing surface does not blank the others.
      **Zone 1** (`/api/opportunities/{id}`, `…/metrics`, `…/expectations`): recorded thesis badges, lifecycle, the four stored composite scores as tiles, and the latest recorded assessment's `AvailableDimensionCount` and evidence fingerprint; the expectation banner shows the recorded anchor and bear/base/bull values, and says "not assessable" with the platform's rationale when the record could not support a range (`DEC-042`).
      **Zone 2** (`/api/thesis/{opportunityId}`): the thesis statement, the three gauges, the assumption table (recorded `ValidationStatus` + confidence), recorded risks and catalysts, the latest health assessment with its fingerprint, and an explicit "not assessable" line when `IsAssessable` is false — never a zero (`DEC-044`). A `404` is rendered as "no living thesis is recorded", not as a failure.
      **Zone 3** (`GET …/bars`, `WI-0099`): `Components/PiqRecordedBarSeries.razor` draws the recorded closes and volumes as hand-written SVG, heads the panel with the **latest recorded close and its session** (not a live quote, `DEC-038`), and renders the platform's own note when no session is recorded.
      **Zone 4** (`GET …/metrics/dimensions`): `Components/PiqDimensionRadar.razor` plots one vertex per **recorded** sub-score at its recorded angle; an unavailable dimension breaks the outline into a separate run (no vertex at the centre) and is listed with its recorded `Rationale`; the platform's `AvailableDimensionCount` is displayed ("5 of 7 dimensions were scored"). The composite badges beside it are the API's numbers.
      **Zone 5** (`/api/events/metadata`, `…/recalibrations`, `/api/notifications?opportunityId=`): `Components/PiqEventTimeline.razor` merges the three recorded surfaces newest-first through the unit-tested `PiqTimeline`, names an unparsed payload as unparsed, and reports per-source failures.
      **Zone 6**: the slide-out `PiqAgentDrawer` is now openable from the zone (new `PiqAgentDrawerState`, package-free and disposal-tested) and keeps the recorded-feed gap named (`WI-0095`, `DEC-065`).
      **Geometry is proven without a browser** (`DEC-066`): `PiqRadarGeometry` and `PiqSeriesGeometry` live in `PIQ.Client.Shared` and are pinned by `PiqRadarGeometryTests` (7 facts) and `PiqSeriesGeometryTests` (8 facts) — recorded angle, recorded radius, gap runs, clamp, empty/single/flat series, proportional volume. Contracts read the API's real shapes (`PiqClientContractTests`, +6 facts).
      **Served**: `/` **200**, `css/app.css` **200** (19 022 bytes), `appsettings.json` **200**, deep link `/dashboard/{id}` **200** (SPA fallback), `_framework/PIQ.Client.Shared.wasm` **200**. **Limit** (unchanged, `WI-0096`): no browser instrument, so "the zones render" rests on the build, the geometry facts and the host facts — not on a rendered page.

* **FEAT-1112: Data Display, Metrics & Status Indicators (Category B)**
  * `WI-0059` | `P2` | **Build Category B Data Display, Metric & Status Components**
    * *Description*: Implement the PIQ 08 Category B components as typed Razor components over MudBlazor: `PiqScoreBadge` (0–100 `MudChip`, green ≥ 75, amber 50–74, red < 50), `PiqMetricTile` (label, primary value, YoY change, trend sparkline), `PiqHealthGauge` (`MudProgressCircular` for Thesis Health Score and confidence), and `PiqStatusTag` (asset class, strategy type, thesis lifecycle state).
    * *Acceptance Criteria*: Each component renders from strongly typed parameters only — no inline threshold literals in views — threshold colours are unit-tested at the boundaries (49/50, 74/75), and the components are shown on a preview page bound to a real opportunity (the dashboard placement moves with `WI-0036` to `WAVE-1.17`, `DEC-061`).
    * *Evidence*: `PiqScoreBadge`, `PiqMetricTile`, `PiqHealthGauge` and `PiqStatusTag` take `decimal?`/`string?` parameters; the tone, the CSS class and the label come from `PiqScoreScale` in the package-free `PIQ.Client.Shared`, so the thresholds exist once (`HealthyFloor = 75`, `CautionFloor = 50`) and no view holds a literal. `PiqScoreScaleTests` (12 facts) pin 0/49/49.99 → `Critical`, 50/62/74/74.99 → `Caution`, 75/100 → `Healthy`, `null` → `Unknown` (never `Critical`), four distinct classes and labels, and the two floors. `/components` renders all four from the first recorded opportunity and renders the absence (`—`, "Not recorded", "No series recorded") when a value is missing. `PiqClientContractTests` proves the recorded values are read exactly as stored.
    * *Status*: `DONE`

#### EPIC-112: Integrated Data Visualization Engines & Dual Charting Stack
* **FEAT-1121: Dual Charting Stack & Multi-Library Visual Analytics (Category C)**
  * `WI-0037` | `P1` | **Integrate Dual Charting Stack: ApexCharts for Blazor & TradingView Lightweight Charts**
    * *Description*: Implement the Category C charting engine combining ApexCharts for Blazor (operational dashboards, KPI series, return attribution breakdowns) and TradingView Lightweight Charts (real-time candlesticks, volume profile, moving averages) inside the `PiqPriceChart` component.
    * *Acceptance Criteria*: Renders responsive candlestick price series with volume bars and return attribution charts within WASM views.
    * *Note*: **Re-scoped to `WAVE-1.18`** (`DEC-061`). ApexCharts and TradingView are unapproved packages; the wave that
      executes this is the wave that records their approval. **Executed in `WAVE-1.18`** (`DEC-068`, `DEC-069`): both
      libraries are approved with their versions and licences. **Amended on the day-one decision** (`DEC-070`): the
      moving average in the title is *not* drawn, because the platform records no moving-average series and a
      browser-computed one is the arithmetic `DEC-035` forbids; the recorded series is logged as `WI-0102`.
    * *Status*: `DONE` (WAVE-1.18, 2026-11-26)
    * *Evidence*: **Two libraries, both approved and both self-hosted.** `Blazor-ApexCharts` **8.0.0** (MIT; ApexCharts.js
      8.8.1 core MIT, premium modules unused) draws the recorded return attribution; its engine is served from this
      application's origin through the package's static web assets and no premium key or feature is configured
      (`DEC-068`). `lightweight-charts` **5.3.0** (Apache-2.0) draws the candles and the volume strip, vendored as
      `wwwroot/js/vendor/lightweight-charts.standalone.production.js` (198 600 bytes) with its licence beside it and
      referenced by `index.html` from the app's own origin (`DEC-069`) — no CDN, no absolute script origin.
      **`Components/PiqPriceChart.razor`** heads zone 3 with the latest recorded close and its session (`DEC-038`), draws
      one candle per recorded session through `wwwroot/js/piq-price-chart.js`, states why no moving average is drawn
      (`DEC-070`), and falls back to `PiqRecordedBarSeries` plus a named reason when the library or the interop fails —
      so the zone never loses its drawn series or its absence state. **`Components/PiqReturnAttribution.razor`** charts the
      three recorded components (capital gain, option premium, dividends) with the platform's recorded total, its recorded
      Sharpe ratio shown as *not measured* when absent (never `0`), the recorded max drawdown, and an explicit line when
      the platform recorded that the components do not reconcile — the client adds nothing up.
      **Disposal** (`DEC-071`): one `IJSObjectReference` and one handle, both owned by `PiqPriceChart`; `update` reuses the
      handle on a parameter change; `DisposeAsync` clears both fields before awaiting, calls `dispose(handle)` (which
      deletes the mapping, calls `chart.remove()` and clears the node) and then disposes the module, treating
      `JSDisconnectedException`/`ObjectDisposedException`/`JSException` as a teardown in progress.
      **Proven without a browser** (`DEC-066`): `PiqChartPayloadTests` (13 facts) pin the candle projection (order
      preserved, recorded OHLCV unchanged, `Close >= Open` direction, empty → no candle, business-day format), the
      attribution breakdown (three recorded components, no sum, an unreconciled total left as recorded) and the surface
      grid; `PiqChartInteropContractTests` (4 facts) pin the module's four exports, that disposal removes the chart, that
      the vendored library and its Apache-2.0 licence travel in `wwwroot`, and that no chart script is loaded from an
      absolute origin. `PiqClientContractTests` (+3 facts) read the API's real attribution and chain payloads, including
      `sharpeRatio: null`. **Limit** (unchanged, `WI-0096`): no browser instrument, so "the chart paints" rests on the
      zero-warning build, those facts and the served-asset facts — not on a rendered canvas.
  * `WI-0038` | `P2` | **Integrate Plotly for Blazor (Advanced Analytical & Risk Surfaces)**
    * *Description*: Integrate Plotly for Blazor to render 3D option volatility surfaces, multi-factor correlation matrices, portfolio risk heatmaps, and Monte Carlo scenario distribution curves.
    * *Acceptance Criteria*: Interactive Plotly surfaces render volatility skew, Greeks exposure heatmaps, and scenario distribution curves.
    * *Note*: **Re-scoped to `WAVE-1.18`** (`DEC-061`), sharing the charting approval with `WI-0037`. **Executed in
      `WAVE-1.18`** (`DEC-072`): `Plotly.Blazor` **7.2.0** is approved, and the item is **amended to build the read it
      needs** — the recorded option chain had no route. Two of the four surfaces ship from recorded columns (volatility
      surface, Greeks heatmap); the scenario panel ships as the **recorded** bands rather than a simulation; the
      correlation matrix has no recorded source and moves to `WI-0103`, the simulated distribution to `WI-0104`.
    * *Status*: `DONE` (WAVE-1.18, 2026-11-26)
    * *Evidence*: **The read it needed.** `GET /api/opportunities/{opportunityId}/option-chain` (`Opportunity.Read`) —
      `IOptionChainRepository` / `OptionChainRepository` read the `OptionContracts` rows scoped to the opportunity by the
      shadow `OpportunityId` foreign key, ordered by expiration, then strike, then option type, bounded at 5 000 rows;
      `OptionChainService` projects them and supplies `NoContractsRecordedNote` for an empty chain; `404` for an unknown
      opportunity. **No migration and no write path** — the table and its cascading foreign key already existed, exactly
      as `DEC-064` found for `TradeBars`. **`Components/PiqRiskSurfaces.razor`** plots, from that read, a **volatility
      surface** and a **Greeks heatmap** (implied volatility, delta, gamma, theta, vega, rho; one recorded option type at a
      time) with `Plotly.Blazor` 7.2.0 (MIT; plotly.js 3.7.0 MIT) served from the app's own origin, and the **recorded
      expectation bands** from `GET …/expectations` labelled as recorded bands with no probability implied. A cell the
      chain does not cover stays empty (a gap, never `0` and never interpolated), two contracts in one cell plot the last
      recorded one and are counted, and the panel names the two surfaces it cannot yet feed (`WI-0103`, `WI-0104`).
      `Pages/RiskSurfaces.razor` (`/surfaces/{id}`) binds the chain and the expectation state; zone 3 of the dashboard
      links to it. **Proven**: `PiqSurfaceGrid` (6 of the 13 facts in `PiqChartPayloadTests`) pins ascending recorded axes, the
      unrecorded cell as `null`, the collision count, option-type scoping and every measure's own column;
      `OptionChainRouteTests` (4 integration facts against the real system of record) pin the recorded values and order,
      that another opportunity's contracts are not returned, the empty chain with the platform's note, `404` and `401`.
      **Limit**: no browser instrument (unchanged, `WI-0096`), and the `OptionContracts` table has no ingestion path yet,
      so a real chain renders the platform's empty-chain note until options ingestion lands.
  * `WI-0039` | `P2` | **Integrate Mermaid for Blazor (Living Thesis Trees & Flowcharts)**
    * *Description*: Integrate the Mermaid rendering engine for dynamic living-thesis assumption trees with colour-coded health nodes (green = valid, yellow = strained, red = invalidated) and event-to-expectation flowcharts.
    * *Acceptance Criteria*: **As delivered** (`DEC-084` … `DEC-088`): Mermaid renders the living thesis's recorded
      assumptions grouped by their recorded validation status, each node's colour taken from the recorded confidence
      through the one threshold table, and an assumption nobody evaluated shown as unknown rather than red; the diagram is
      interactive and zoomable (zoom in/out/reset, wheel zoom, drag pan) and redraws when the read behind it changes; the
      event flow draws the recorded event → recalibration → implicated-assumption edges and no others; every diagram has a
      named empty state and a named failure state, and the interop surface is disposed. **The original criterion — an
      interactive, zoomable thesis *dependency* tree — is not met and cannot be met from recorded data**: the platform
      records no parent/child link, so the item was amended at the wave's open and the recorded edge is `WI-0109`.
    * *Note*: **Re-scoped to `WAVE-1.19`** (`DEC-061`).
    * *Note*: **Amended at the wave's open** (`DEC-084`): the platform records no parent/child link between assumptions
      (`Assumption` carries `AssumptionId`, `Statement`, `ValidationStatus`, `ConfidenceScore`, `LastEvaluatedDate` and
      nothing else), so a dependency tree is a structure the platform did not record. The item delivers the
      **status-grouped graph** the recorded column supports — the thesis at the root, one group per recorded
      `ValidationStatus`, one node per recorded assumption — with the grouping labelled as a grouping; the missing
      recorded edge is `WI-0109`. The event flow draws the two recorded edges (`EventRecalibration.TriggerEventId`,
      `ImpactedAssumptionIdsJson`) and names the event→expectation leg it cannot draw (`DEC-086`, `WI-0110`).
    * *Status*: `DONE` (WAVE-1.19, 2026-11-26)
    * *Evidence*: **Mermaid 12.3.0** (MIT) vendored at `wwwroot/js/vendor/mermaid.min.js` with its licence, driven by one
      hand-written module (`wwwroot/js/piq-mermaid.js`, four exports) and **loaded lazily from this application's own
      origin** — no CDN, no shell `<script>` (`DEC-083`). **The tree question answered with a structure the platform
      records** (`DEC-084`): `PiqThesisDiagram` groups the recorded assumptions by their recorded `ValidationStatus` in the
      vocabulary's own order and emits **only** root→group grouping edges, labelled with the recorded status and count; the
      Mermaid source is composed in C# with a tested escaper and the library's SVG is inserted by the module, so no
      diagram ever travels as `MarkupString`. **The colour is the one threshold table's answer for the recorded
      confidence** and an assumption with no recorded evaluation is `Unknown` rather than red (`DEC-044`, `DEC-085`).
      **The event flow draws exactly the two recorded edges** — `TriggerEventId` and `ImpactedAssumptionIdsJson` — and
      names the event→expectation leg no row records (`DEC-086`, `WI-0110`). A dedicated page (`/thesis-map/{id}`) carries
      both diagrams, linked from zone 2 and the dashboard header (`DEC-087`). 17 payload facts and 7 interop-contract
      facts; both generated sources **parsed by the vendored engine's own parser** (`flowchart-v2`, parse OK under a real
      DOM); a one-off Node control-flow smoke over a stubbed engine (`render → zoom → clamp → reset → dispose ×2`) and
      host facts (`/js/vendor/mermaid.min.js` **200 · 5 537 838 B**, `/js/piq-mermaid.js` **200 · 9 213 B**,
      `/thesis-map/{id}` **200**); publish **232 files / 45 840 825 B**; secret scan **232 files → 0 hits**. See
      `docs/validation/validation-index.md` § `WAVE-1.19` and `docs/handoff/Wave-1-19.md`.

#### EPIC-113: Specialized Analyst Workbenches & Client State Management
* **FEAT-1131: Specialized Analyst Workbenches (PIQ 08 Taxonomy)**
  * `WI-0040` | `P1` | **Build Specialized Analyst Workbench 1: Living Thesis & Expectation Workbench**
    * *Description*: Construct Workbench 1 over the recorded thesis: the `ThesisStatement` as recorded, assumption health meters, the recorded `ExpectationRecord` assessment (bull/base/bear as the platform recorded them), the event impact timeline, and `PiqAgentDrawer` explanations. Read-only: authoring is `WI-0112`.
    * *Acceptance Criteria* (amended, `DEC-090`): Analysts can **monitor and challenge** a living thesis from recorded facts within a single integrated Blazor page — the recorded statement, lifecycle and available transitions, the assumption meters and their recorded status counts, the recorded expectation bands with their evidence fingerprint, and the event/recalibration timeline — each with its own named absence and each failure reported as its own reason. **Authoring and editing are out of scope this wave** and logged as `WI-0112`; the page says so rather than offering a form that cannot save.
    * *Note*: **Re-scoped to `WAVE-1.20`** (`DEC-061`). Depends on the shell (`WI-0035`), the Category B components (`WI-0059`) and the Mermaid trees (`WI-0039`).
    * *Note*: No component package (`DEC-089`); the "scenario builder" is the recorded assessment panel (`DEC-092`), not an editable scenario.
    * *Evidence*: **`/workbench/thesis/{opportunityId}`** (one page, five sections) composes six recorded reads — the opportunity, `GET /api/thesis/{id}`, `…/expectations`, `/api/events/metadata`, `…/recalibrations`, `/api/notifications` — through two pure projections: `PiqAssumptionBoard` (one meter per recorded assumption, in the recorded order; the tone is the recorded confidence through `PiqScoreScale` and an unevaluated assumption is `Unknown` rather than red; status counts in the platform vocabulary's order; unassessed count) and `PiqExpectationPanel` (a scenario **only** when the platform recorded the assessment as assessable with all three bands, otherwise the platform's rationale and the recorded counts as a named absence). Every failed read is reported with its own reason and every empty section has its own sentence; the page states that authoring is `WI-0112` and the agent drawer keeps `DEC-065`'s empty state. **19 unit cases** (`PiqWorkbenchPayloadTests`: 12 facts and the seven-case threshold theory) pin the meters, the groups, the recorded bands and the three absences. Host fact: the deep link answers **200** and `/css/app.css` serves the meter styles (**23 221 B**).
    * *Status*: `DONE`
  * `WI-0044` | `P2` | **Build Specialized Analyst Workbenches 2, 3 & 4 (Explorer, Risk and Memory)**
    * *Description*: Construct Workbench 2 (Multi-Factor Opportunity Explorer with a **hand-written screening grid** over recorded columns, `DEC-089`, `DEC-093`), Workbench 3 (Multi-Domain Risk & Volatility Explorer over the recorded option chain's Greeks and the recorded expectation bands), and Workbench 4 (Digital Investment Memory & Analogue Explorer over PostgreSQL `tsvector` search, with the `Edam.Data.Catalog` viewer drawn as a named absence because no route serves the catalog — `WI-0113`).
    * *Acceptance Criteria*: Workbenches render their recorded controls, grid rows and search hits in WASM, each bound to a read that exists, each failure reported as its own reason, and every column and value the platform did not record shown as an absence rather than invented or derived.
    * *Note*: Arrived as `WI-0041` in backlog revision 2.0; renumbered to protect the `FEAT-1013` security item already holding that ID.
    * *Note*: **Re-scoped to `WAVE-1.20`** (`DEC-061`). The memory workbench's search surface is ready (`GET /api/memory/search`), the grid and the catalogue viewer are the parts that need the component/charting stack.
    * *Note*: The title's `MudDataGrid` is amended to a hand-written grid (`DEC-089`): a title naming a package is not an approval. The grid reads one recorded page and one on-demand live scorecard (`DEC-093`).
    * *Evidence*: three pages and three projections. **Workbench 2** (`/workbench/screening`) reads **one** page of `GET /api/opportunities?skip=&take=` and renders only its recorded columns through `PiqScreeningGrid` — a text filter over the four recorded text columns and five orderings over recorded columns with a deterministic tie-break (symbol, then identifier); it issues **no** per-row read and reads **one** live `…/metrics/dimensions` scorecard for the row the analyst chooses (`DEC-093`). **Workbench 3** (`/workbench/risk/{id}`) composes the recorded thesis risks, the recorded option chain's Greeks and the recorded expectation bands through `PiqOptionChainTable` and `PiqRiskInventory` (0–3 recorded domains), and names what it cannot draw: no stress run (`WI-0104`-class), no correlation (`WI-0103`), no live Greeks, no ingested chain. **Workbench 4** (`/workbench/memory`) binds `GET /api/memory/search` (all four route parameters) through `PiqMemorySearch` — the platform's ranking order preserved, the `<mark>` delimiters stripped, entities decoded once so no record's text becomes markup — and `GET /api/memory/records/{id}` for a record's metadata and evidence fingerprints; the catalogue viewer is a named absence because no route serves `Edam.Data.Catalog` (`WI-0113`). **35 unit cases** pin the grid, the chain, the inventory, the memory projection and the two new read paths: 24 in `PiqExplorerPayloadTests` (14 grid, 10 memory), 8 in `PiqWorkbenchPayloadTests` for the chain table and the risk inventory, and 3 route facts in `PiqApiClientTests`. Host facts: all three deep links **200**; `/api/memory/search?q=forecast%20variance&take=10` **200** with 10 ranked hits; `/api/memory/records/{id}` **200** with metadata and **no narrative field** (`WI-0115`).
    * *Status*: `DONE`
  * `WI-0045` | `P2` | **Implement Client State Container, Parameter Cascading & WASM Memory Hygiene**
    * *Description*: Implement the `AppStateContainer` for centralized client state, cascading parameters for the security context, async parameter binding protocols, and strict `IDisposable` memory management for JS interop and chart event subscriptions.
    * *Acceptance Criteria*: UI transitions between workbenches without memory leaks, stale state, or unhandled WASM exceptions.
    * *Note*: Arrived as `WI-0042` in backlog revision 2.0; renumbered to protect the `FEAT-1013` security item already holding that ID.
    * *Evidence*: `PiqSessionState` (package-free, `IDisposable`) holds the credentials, the selected opportunity and one `Changed` event; `PiqMainLayout` cascades it once (`<CascadingValue Value="Session" IsFixed="true">`), the opportunities page **consumes it as a `[CascadingParameter]`** rather than resolving a second copy, and the page plus `PiqBreadcrumbs` unsubscribe from `Navigation.LocationChanged`/`Session.Changed` in `Dispose`. A disposed container forgets the credentials and stops publishing, so the classic WASM leak — a handler outliving its component — cannot re-render a released renderer. `PiqSessionStateTests` (4) pin it: one event per selection, sign-out clears both the selection and the token, a disposed container holds no token and publishes nothing, and a credential change reaches the container. The JS-interop disposal clause is dormant: this wave ships no JS interop, so there is nothing to release (`WAVE-1.18`'s chart components inherit the same discipline).
    * *Status*: `DONE`

---

### Wave 1.7: Containerized Solution Environment & Relational Catalog (`WAVE-1.7`)
*Session Context*: `Session: Stage-1-Wave-1.7`  
*Sequencing*: execute **before** `WAVE-1.2`. Ingestion writes artifacts through `IContentCatalog`, so the catalog must already sit on its final storage, and the whole developer environment must come up from one command before connectors multiply the moving parts.  
*Focus*: replace the standalone `piq-postgres` container with a Docker Compose **solution group** (PostgreSQL + a dedicated catalog MSSQL instance), and move the content catalog from the file system onto that relational instance using Edam's own MSSQL provider (`DEC-012`, `DEC-013`).

*Wave Status*: `DONE` — `WI-0046`..`WI-0048` complete and validated. Wave closure record: `docs/handoff/Wave-1-7.md`.

#### EPIC-114: Containerized Solution Environment & Catalog Persistence
* **FEAT-1141: PIQ Solution Container Group**
  * `WI-0046` | `P1` | **Build the PIQ Solution Container Group (Compose)**
    * *Description*: Replace the standalone `piq-postgres` container (`DEC-009`) with a Compose solution group at the repository root: service `postgres` (PostgreSQL 17, existing `piq_pgdata` volume adopted, port 5432, healthcheck, `init_postgres_tsvector.sql` applied by the documented step) and service `catalog-mssql` (SQL Server 2025, port **1434** so the host instance on 1433 is untouched, volume `piq_catalog_mssql`, `ACCEPT_EULA=Y`, SA password from a gitignored `.env`), joined by a single `piq` network. Ship `.env.example`, healthchecks, `depends_on` ordering, and a start / stop / reset runbook.
    * *Acceptance Criteria*: `docker compose up -d` brings both services up from a clean machine state; `docker compose ps` reports both healthy; the PostgreSQL schema script applies unchanged; no existing volume is destroyed when the standalone container is retired; the runbook reproduces the environment in one page.
    * *Status*: `DONE`
    * *Evidence*: `compose.yaml` (services `postgres`, `catalog-mssql`, `catalog-db-init`; volumes `piq_pgdata` + `piq_catalog_mssql` adopted by explicit name; network `piq`), `.env.example`, `.env` gitignored; `docker compose up -d` → `postgres` healthy, `catalog-mssql` healthy, `catalog-db-init` exited 0 having printed `created`; `PIQ_Catalog` present; pre-existing PostgreSQL data survived the container swap (`knowledge_search`, `event_metadata`, `piq_search_documents`); runbook `docs/architecture/PIQ-04-Container-Environment.md`.
  * `WI-0047` | `P1` | **Wire the Relational (MSSQL) Catalog Provider**
    * *Description*: Reference `Edam.Data.Catalog.MsSql` (warning-clean, verified 0/0 with the PIQ gate) and use it as shipped — `dbo.edam_container` / `edam_item` / `edam_item_data` / `edam_content` / `edam_content_type` in database `PIQ_Catalog` on the `catalog-mssql` service. Edam's idempotent `MsSqlSchema.EnsureAsync` creates the tables on first use, so PIQ ships no catalog migration. Vendor naming is accepted: the database is catalog-only, so the prefix has no collision scope (`DEC-013`).
    * *Acceptance Criteria*: `PIQ_Catalog` holds the five `dbo.edam_*` tables after the first store operation; PIQ carries no catalog schema of its own; the provider keeps the zero-warning gate; the DSN includes `TrustServerCertificate=True` (the container uses a self-signed certificate and PIQ resolves `Microsoft.Data.SqlClient` 6.1.7, which encrypts by default).
    * *Status*: `DONE`
    * *Evidence*: `PIQ.Infrastructure` references `Edam.Data.Catalog.MsSql`; `AddPiqContentCatalog` gained the relational arm (`ICatalogStore`/`IContentStore` → `MsSqlCatalogStore`/`MsSqlContentStore`, DSN from `ConnectionStrings:PiqCatalog`, resolved at resolution time per `DEC-011`); `RelationalContentCatalogTests` (2) prove 2 KB round-trip and per-opportunity isolation against the container; `PIQ_Catalog` now holds `dbo.edam_container`, `edam_item`, `edam_item_data`, `edam_content`, `edam_content_type`; Release gate 0/0; suite 94 passed (72 unit + 22 integration).
  * `WI-0048` | `P2` | **Switch the Catalog to the Relational Target and Revalidate**
    * *Description*: Add the `PIQ:Content:Target=mssql` arm to `AddPiqContentCatalog` with `ConnectionStrings:PiqCatalog`, keep the file-system provider for offline and test scenarios, and re-run the `WI-0009` acceptance criteria against the containerized MSSQL catalog: binary round-trip, per-opportunity/category isolation, re-store replacement, delete.
    * *Acceptance Criteria*: Every `WI-0009` acceptance test passes against `Target=mssql`; the suite fails with an actionable message when the container is down; `docs/architecture/PIQ-02-Content-Catalog.md` and the validation index record both targets.
    * *Status*: `DONE`
    * *Evidence*: `PIQ:Content:Target=mssql` in `appsettings.Development.json`; the three `ContentCatalogTests` now resolve the catalog from the application container and pass on relational storage (branch count in `PIQ_Catalog.dbo.edam_item` grew 16 → 20 during that run, and the file-system default root was never created); `SqlException` is translated into a `docker compose up -d` instruction; the file-system arm is guarded by the new `EdamContentCatalogTests.FileSystemTarget_StoresReadsAndDeletesArtifacts`; suite 95 passed (73 unit + 22 integration), Release gate 0/0.

---

## 4. Stage 2: Advanced Intelligence Roadmap (Phase 2 - Deferred)

| Wave ID | Epic ID | Epic Title | Focus Description | Status |
| :--- | :--- | :--- | :--- | :--- |
| `WAVE-2.1` | `EPIC-201` | Distributed Message Bus Infrastructure | Integrate **MassTransit** paired with **RabbitMQ** for high-volume inter-agent messaging queues. | `DONE` |
| `WAVE-2.2` | `EPIC-202` | Multi-Agent Collaboration Pipelines | Implement cross-agent negotiation workflows and automated multi-agent consensus protocols. | `DONE` |
| `WAVE-2.3` | `EPIC-203` | Historical Backtesting Engine | Build historical backtesting engine validating strategy setups against 10+ years of EOD data. | `DONE` |
| `WAVE-2.4` | `EPIC-204` | Multi-Domain Portfolio Risk Analytics | Implement portfolio-level correlation heatmaps, sector concentration alerts, and Greeks exposure analysis. | `DONE` |

**Session plan (`DEC-095`, human lead, 2026-11-26).** Stage 2 is delivered in two grouped sessions, each covering coupled
neighbours and each grouped here rather than at the end:

| Session | Waves | Why grouped | Status |
| :--- | :--- | :--- | :--- |
| `Session: Stage-2-Wave-2.1..2.2` | `WAVE-2.1`, `WAVE-2.2` | The bus exists for the pipelines: one architecture decision (transport, envelope, security) covers both | **closed 2026-11-26** — both waves `DONE`; closure `docs/handoff/Wave-2-1-2-2.md` |
| `Session: Stage-2-Wave-2.3..2.4` | `WAVE-2.3`, `WAVE-2.4` | Both consume recorded history; independently shippable, so the session may split if `2.3` outgrows its budget | **closed 2026-11-26** — both waves `DONE`; closure `docs/handoff/Wave-2-3-2-4.md` |

**The item blocks exist (`DEC-095`, `DEC-102`).** Stage 2's first group turned `EPIC-201`/`EPIC-202` into eleven work items (`WI-0116`–`WI-0126`); the second group turned `EPIC-203`/`EPIC-204` into **eight** (`WI-0128`–`WI-0135`) plus **four** discoveries (`WI-0136`–`WI-0139`). Both blocks were allocated in one act at their session's open, so neither collides with the other or with `WI-0127`. Each wave section below carries its master-table row, its acceptance criteria and its evidence. The next allocation is from **`WI-0140`**.

**Discovered, not executed — `WI-0127`** | `P3` | **The integration host's scheduler override is applied after
`AddPiqScheduling` reads it**. `PiqWebApplicationFactory` sets `PIQ:Scheduling:Enabled=false`, but `AddPiqScheduling` reads
`builder.Configuration` at **registration** time, before the factory's in-memory source is composed — so every integration
host registers Hangfire and starts a job server, and the base factory's comment ("a test host must not start a job server")
is not what the code does. `WAVE-2.1` confirmed it while proving the bus (the filtered run started Hangfire). The fix is to
resolve `SchedulingOptions` lazily, or to register the scheduler from a resolved options object; it changes production
registration, so it is its own item. *Status*: `PROPOSED`.

### Wave 2.1: Distributed Message Bus Infrastructure (`WAVE-2.1`)

*Session Context*: `Session: Stage-2-Wave-2.1..2.2` — grouped range with `WAVE-2.2` (`DEC-095`, `AGENTS.md` §7).
*Grouping reason*: the bus exists for the pipelines. One architecture decision — transport, envelope, identity, delivery
guarantees — covers both waves, and splitting them would open two sessions that both begin by deciding the same five things.
*Focus*: a distributed inter-agent transport behind a PIQ-owned contract, replacing neither the in-process channels nor the
turn executor, and provable without a broker for the deterministic path.
*Wave Status*: `DONE` — opened and closed 2026-11-26 with `WI-0116`…`WI-0122` `DONE`; six decisions recorded before the
first edit (`DEC-096` MassTransit 8.5.7 Apache-2.0, `DEC-097` coexistence and at-least-once, `DEC-098` the compose broker
and a fixed test namespace, `DEC-099` the envelope as the whole contract, `DEC-100` the pump versus `WI-0092`, and
`DEC-101` in `WAVE-2.2`). **One package, one compose service, no migration, no route change.** Release **0 warnings / 0
errors**; unit **570 passed / 0 failed** (+41); integration **125 passed / 0 failed** (+4); seam **7 checks passed, exit
0**; publish **232 files / 46 052 928 B** (file count unchanged, no client package); secret scan **232 files × 10 values
→ 0 hits**; broker **`piq-rabbitmq` healthy on 5672**. Evidence: `docs/validation/validation-index.md` § `WAVE-2.1..2.2`;
closure record: `docs/handoff/Wave-2-1-2-2.md`.

#### EPIC-201: Distributed Message Bus Infrastructure
* **FEAT-2011: Agent Message Bus Contract and Transport Boundary**
  * `WI-0116` | `P1` | **Define the PIQ-owned agent message bus contract over the existing envelope**
    * *Description*: Declare `IAgentMessageBus` in `PIQ.AgentEngine` — `PublishAsync`, a per-`(role, kind)` `SubscribeAsync`, the transport name and an availability reason — with `AgentBusOptions` (`PIQ:Agents:Bus`: transport, queue prefix, dedupe window) and a bounded `AgentMessageLedger`. Ship `InProcessAgentMessageBus` as the default adapter over `IAgentChannelRouter`, so the same publisher/subscriber code runs with or without a broker and the two-queue (inbox/replies) topology survives. No broker type appears in this project.
    * *Acceptance Criteria*: `PIQ.AgentEngine` declares the contract, the options and the ledger and references no broker package; the in-process adapter publishes and subscribes both envelope kinds; a repeated `MessageId` is admitted once within the ledger window; `PIQ:Agents:Bus:Transport` accepts `inprocess` (default) and `rabbitmq`, and an unknown value fails composition with a named error; unit facts pin the round trip, the duplicate and the ledger's eviction.
    * *Status*: `DONE`
  * `WI-0117` | `P1` | **Implement the broker transport — MassTransit 8.5.7 over RabbitMQ — behind the PIQ contract**
    * *Description*: A new `PIQ.Messaging.RabbitMq` project references `MassTransit` **8.5.7** and `MassTransit.RabbitMQ` **8.5.7** (both Apache-2.0, `DEC-096`) and implements `IAgentMessageBus`. The wire contract is a PIQ-owned record carrying every envelope field with role and message kind as **names**, not numbers; `AgentMessageEnvelope.Restore` verifies the content-derived `MessageId` on receive so a tampered or replayed identity is refused. The bus starts lazily, reports the reason when it cannot start, and is stopped and disposed with the host.
    * *Acceptance Criteria*: the package is pinned and its licence is quoted in `DEC-096`; no MassTransit type is referenced outside `PIQ.Messaging.RabbitMq` (the composition root in `PIQ.WebAPI` names only the extension method); a codec fact round-trips every field and rejects a tampered id, an unknown role and a malformed kind; the bus's `DisposeAsync` stops it and ends every subscriber.
    * *Status*: `DONE`
  * `WI-0118` | `P1` | **Put the broker in the container group with credentials only in `.env`**
    * *Description*: Add `rabbitmq` to `compose.yaml` — pinned image, healthcheck, the `piq` network, a named volume, and `RABBITMQ_DEFAULT_USER` / `RABBITMQ_DEFAULT_PASS` / `RABBITMQ_DEFAULT_VHOST` read from the git-ignored `.env`. `.env.example` carries placeholders and a comment, never a value. No credential is compiled in, logged or published.
    * *Acceptance Criteria*: `docker compose up -d` reports the broker healthy beside `postgres` and `catalog-mssql`; the image tag is an exact patch (`rabbitmq:4.1.8-alpine`); `.env.example` names every variable with no value; the secret scan over the publish stays at 0 hits; `docs/architecture/PIQ-04-Container-Environment.md` describes the service and the runbook.
    * *Status*: `DONE`
  * `WI-0119` | `P1` | **Pin the delivery semantics: duplicate recognition, backpressure and endpoint disposal**
    * *Description*: The broker changes what "delivered once" means, so the platform states its contract: **at-least-once**, with a content-derived `MessageId` admitted once per process window; a full subscription waits rather than drops; and a stopped host consumes nothing.
    * *Acceptance Criteria*: an integration fact publishes the same envelope twice and the subscriber yields it once; a full subscription applies backpressure instead of dropping; disposing the host stops the bus and completes every subscription; the contract and the limits are written in `DEC-097` and the architecture document.
    * *Status*: `DONE`
  * `WI-0120` | `P1` | **Prove one round trip through the broker with the guardrail and the audit row intact**
    * *Description*: An integration fact sends a request from one role to another over the compose RabbitMQ, consumes it through the bus turn pump, executes the turn through `AgentTurnExecutor`, publishes the reply and consumes it at the sender. The same host's tool surface is still exactly the five read tools, and a write-shaped call is refused.
    * *Acceptance Criteria*: the round trip completes with the correlation, evidence fingerprint and reply text preserved; exactly one audit row is recorded for the turn; `OpportunityMetrics.Assess` and `Analytics.Execute` are refused by `GuardrailedAgentToolRunner` in the same host; a missing broker fails the fact with the `docker compose up -d` instruction rather than passing silently.
    * *Status*: `DONE`
  * `WI-0121` | `P2` | **`/api/agents/execute` tells the truth about why it is `501`**
    * *Description*: The route's detail still claims that role contracts (`WI-0031`) and the guardrail (`WI-0032`) do not exist; both landed in `WAVE-1.5`. Replace it with the real reason — nothing runs a role's turn loop in the host (`WI-0092`), turns are not durable (`WI-0095`) and no rate budget exists (`WI-0091`) — and log the configured bus transport at startup, without a credential.
    * *Acceptance Criteria*: the `501` detail names `WI-0092`/`WI-0095`/`WI-0091` and no longer names `WI-0031`/`WI-0032`; the startup log reports transport, queue prefix and lazy-connect behaviour; an integration fact pins the detail text.
    * *Status*: `DONE`
  * `WI-0122` | `P1` | **Build the bus turn pump — the loop a hosted service will drive, with `WI-0092` left where it is**
    * *Description*: `AgentBusTurnPump.RunAsync(role)` drains one role's bus subscription, runs each request through the same `AgentTurnExecutor` and publishes the reply. It is a sequence, not a hosted service: a host or a test drives it, and no turn loop starts by itself. `WI-0092` (the hosted loop) stays `PROPOSED` and is not pulled into this group (`DEC-100`).
    * *Acceptance Criteria*: one request published through the bus produces exactly one audit row and one reply when a pump is driven for the recipient role; cancellation ends the pump between turns; no hosted service registration starts a pump; the decision that `WI-0092` stays out is recorded in `DEC-100`.
    * *Status*: `DONE`
    * *Evidence*: `src/PIQ.AgentEngine/Bus/AgentBusTurnPump.cs`; **2 cases** in `AgentBusTurnPumpTests` (one bus request → one audit row and one reply with the preserved `MessageId`/`Fingerprint`; a cancelled token ends the pump with `OperationCanceledException`); no hosted-service registration in `AddPiqAgentEngine`; `DEC-100` records the boundary. Used by the broker negotiation fact (two pumps).

**Acceptance evidence (`WAVE-2.1`)**

| WI | Evidence |
| :--- | :--- |
| `WI-0116` | `src/PIQ.AgentEngine/Bus/` — `IAgentMessageBus`, `AgentBusOptions`, `AgentMessageLedger`, `InProcessAgentMessageBus`; `PIQ.AgentEngine.csproj` lists no broker package; **18 cases** in `AgentMessageBusTests` (both kinds, replies queue, duplicate admitted once, ledger eviction, transport parse/default, unknown transport, queue naming, options bounds, in-process state) |
| `WI-0117` | `src/PIQ.Messaging.RabbitMq/` — `MassTransitAgentMessageBus`, `AgentBusWireEnvelope`, `AgentBusWireCodec`, `RabbitMqBusOptions`, registration; MassTransit 8.5.7 + `MassTransit.RabbitMQ` 8.5.7 pinned; **9 cases** in `AgentBusWireCodecTests` (round trip, names on the wire, tampered identity, numeric role, unknown version, self-addressed, response without text, closed property set); the licence is quoted from the manifests in `DEC-096` |
| `WI-0118` | `compose.yaml` `rabbitmq` (`rabbitmq:4.1.8-alpine`, healthcheck, 5672, `piq_rabbitmq`); `.env.example` placeholders; `docker compose ps` → `piq-rabbitmq` **healthy**; secret scan **232 files → 0 hits**; `docs/architecture/PIQ-04-Container-Environment.md` §1–§3 |
| `WI-0119` | Duplicate admitted once in `AgentMessageBusTests` and in `RabbitMqAgentBusHostTests.TheSameEnvelopeDeliveredTwiceIsAdmittedOnceOverTheBroker`; bounded `Wait` channels in both transports; `DisposeAsync` completes and stops; `DEC-097` + `PIQ-02-Agent-Message-Bus.md` §6 |
| `WI-0120` | `RabbitMqAgentBusHostTests.ARequestCrossesTheBrokerAndComesBackAsARecordedTurn` passed: one completed `AgentTurnRecord`, reply fingerprints preserved, `Analytics.Execute` refused, toolbox = five read tools; `ABusWithoutABroker…` proves the `docker compose up -d` / `RABBITMQ_DEFAULT_*` reason |
| `WI-0121` | `Program.cs` detail names `WI-0092`/`WI-0095`/`WI-0091` and no stale ids; `SecurityPipelineTests.ExecuteAgent_WithAgentExecuteCapability_PassesAuthorization` asserts it; startup log reports transport, prefix, duplicate window, lazy connect |
| `WI-0122` | See the item evidence above; `DEC-100` |

### Wave 2.2: Multi-Agent Collaboration Pipelines (`WAVE-2.2`)

*Session Context*: `Session: Stage-2-Wave-2.1..2.2` — grouped range with `WAVE-2.1` (`DEC-095`).
*Grouping reason*: recorded above — the pipelines consume the transport's envelope, identity and delivery guarantees; a second
session would re-decide them.
*Focus*: a cross-agent negotiation protocol that spans at least two roles and produces a recorded, auditable outcome — without
letting a model's prose become a platform fact.
*Wave Status*: `DONE` — opened and closed 2026-11-26 with `WI-0123`…`WI-0126` `DONE`; `DEC-101` records that consensus is
evidence reconciliation over two rounds, not a vote parsed from prose. Release **0 warnings / 0 errors**; unit **570
passed / 0 failed**; integration **125 passed / 0 failed**, including a two-role `Consensus` over the compose broker with
two pumps and two recorded turn rows. Evidence: `docs/validation/validation-index.md` § `WAVE-2.1..2.2`; closure record:
`docs/handoff/Wave-2-1-2-2.md`.

#### EPIC-202: Multi-Agent Collaboration Pipelines
* **FEAT-2021: Cross-Agent Negotiation and Consensus**
  * `WI-0123` | `P2` | **Define the collaboration request, participant and outcome contracts**
    * *Description*: A collaboration request names the initiator, at least two distinct participants, the question, the recorded evidence fingerprint it is about, the quorum and a maximum of two rounds. The outcome records one entry per participant — the rounds it took, whether it answered, the evidence it attached and its reply — plus the consensus status, the dissent and a content-derived fingerprint with no clock in it.
    * *Acceptance Criteria*: a request with fewer than two participants, a repeated participant, the initiator among the participants, a blank question or a blank evidence fingerprint is refused with a named reason; the outcome's fingerprint is stable across two runs of the same facts and changes when a reply changes; no field in the contracts can carry a score, a target or an order.
    * *Status*: `DONE`
  * `WI-0124` | `P2` | **Implement the two-round evidence reconciliation protocol**
    * *Description*: Round one publishes the request to every participant and collects the replies addressed to the initiator. A participant is **grounded** when its reply is attached to the requested recorded evidence and carries a non-empty explanation. Round two challenges every participant that is not grounded with the majority evidence fingerprint and records the answer. The status is `Consensus` when every participant is grounded, `QuorumOnly` when at least the quorum is, and `NoQuorum` otherwise.
    * *Acceptance Criteria*: a grounded reply is accepted in round one and never challenged; an ungrounded or missing reply is challenged once and its second answer decides; the status is `Consensus`, `QuorumOnly` and `NoQuorum` in three separate facts; the protocol never reads a number out of the prose and never turns a sentence into an agreement (`DEC-101`).
    * *Status*: `DONE`
  * `WI-0125` | `P2` | **Record the collaboration outcome through an audit sink**
    * *Description*: `IAgentCollaborationAuditSink` receives the outcome and `InMemoryAgentCollaborationAuditSink` keeps it, the same seam pattern as the turn audit row. The outcome is recorded even when it is `NoQuorum`, because a failed negotiation is a fact the platform must be able to show.
    * *Acceptance Criteria*: every completed negotiation writes exactly one outcome row; the row carries the status, the rounds, each participant's grounding and the evidence fingerprint; a failed or cancelled negotiation is not recorded as a consensus; the sink is registered once in `AddPiqAgentEngine`.
    * *Status*: `DONE`
  * `WI-0126` | `P2` | **Prove the pipeline end to end through the broker and through the in-process bus**
    * *Description*: An integration fact runs one negotiation over the compose RabbitMQ with a pump per participant role, and a unit fact runs the same protocol over the in-process bus; the deterministic in-process path must keep working when no broker is present.
    * *Acceptance Criteria*: the broker fact records at least two turns and one `Consensus` outcome whose participants are the roles that answered; the in-process fact produces the same status with no broker; the existing eight agent test files still pass unchanged; the negotiation's correlation reaches every turn audit row.
    * *Status*: `DONE`
    * *Evidence*: `RabbitMqAgentBusHostTests.ATwoRoleNegotiationReachesConsensusOverTheBroker` passed — two pumps, `Consensus`, 2 grounded participants, 1 recorded outcome, 2 completed turn rows for the correlation; the unit facts run the same protocol over `InProcessAgentMessageBus`; the eight pre-existing agent test files are unchanged and green.

**Acceptance evidence (`WAVE-2.2`)**

| WI | Evidence |
| :--- | :--- |
| `WI-0123` | `AgentCollaborationRequest`/`AgentCollaborationParticipant`/`AgentCollaborationOutcome`; **8 cases** in `AgentCollaborationTests` for the six validation failures, participant sorting and fingerprint stability; no write/score/stance field |
| `WI-0124` | `AgentCollaborationCoordinator`; facts: consensus in one round, round-two recovery, `QuorumOnly` at quorum 1, `NoQuorum` at quorum 2; `DEC-101` records that prose is never parsed |
| `WI-0125` | `IAgentCollaborationAuditSink` + `InMemoryAgentCollaborationAuditSink` registered once; every completed negotiation records exactly one outcome; a cancelled negotiation records zero |
| `WI-0126` | Broker negotiation passed (2 pumps, `Consensus`, 2 turn rows, 1 outcome); in-process consensus fact; eight pre-existing agent files unchanged |

### Wave 2.3: Historical Backtesting Engine (`WAVE-2.3`)

*Session Context*: `Session: Stage-2-Wave-2.3..2.4` — grouped range with `WAVE-2.4` (`DEC-095`, `DEC-102`, `AGENTS.md` §7).
*Grouping reason*: both waves consume the platform's recorded history and each is independently shippable, so the session
may split at `2.3` if it outgrows its budget — decided at the open and stated here, not discovered at the end (`DEC-102`).
*Focus*: a **recorded rule set replayed over the bars the platform actually recorded** — the coverage it read, the trades
the window supports, the closed-trade statistics and an evidence fingerprint — with the "10+ years" question answered as a
measurement rather than a promise, and with no field that could be read as a forecast or a recommendation (`DEC-103`,
`DEC-104`).
*Entry*: `WI-0128` (`READY` 2026-11-26, created by this session's analysis).
*Wave Status*: `DONE` — `WI-0128`…`WI-0131` `DONE`. **Four new routes, no package, no migration.** Release **0 warnings /
0 errors**; unit **614 passed / 0 failed** (+17 for this wave); integration **138 passed / 0 failed** (+5); seam **7
checks passed, exit 0**. The read is bounded at **6 000** recorded sessions and reports what it did not evaluate. Evidence:
`docs/validation/validation-index.md` § `WAVE-2.3..2.4`; closure record: `docs/handoff/Wave-2-3-2-4.md`.

#### EPIC-203: Historical Backtesting Engine
* **FEAT-2031: Recorded Rule Sets and Their Deterministic Replay**
  * `WI-0128` | `P1` | **Define the recorded backtest contracts and the rule set the platform evaluates**
    * *Description*: `BacktestRuleSet` names a moving-average crossover by its two windows, validates them without throwing
      (`BacktestRuleSetValidation`) and throws the same named reason from `Create`; `RecordedHistoryCoverage`,
      `BacktestTrade`, `BacktestStatistics` and `RecordedBacktestResult` in `PIQ.Domain/Analytics/` carry the window read,
      the trades, the closed-trade ratios and a content-derived fingerprint. The rule set is a **recorded parameter set,
      not a code callback** (`DEC-103`): a delegate would make the result unreproducible and would let a caller smuggle an
      arbitrary computation behind a route that claims to replay recorded data.
    * *Acceptance Criteria*: a fast window below 2, a slow window above 200, a fast window equal to the slow one and a fast
      window longer than the slow one are each refused with a named reason; `Create` throws the same reason; every served
      trade names both the signal session and the execution session; the coverage reports first and last recorded session,
      sessions held, calendar span and sessions that could carry a signal; the result carries a 64-hex fingerprint; no field
      can carry a score, a target, a rating or a recommendation.
    * *Status*: `DONE`
    * *Evidence*: `src/PIQ.Domain/Analytics/BacktestRuleSet.cs`, `RecordedBacktest.cs`; **5 cases** in
      `BacktestEngineTests` cover the labelled rule set and the four refusals; the contracts carry no write or forecast field.
  * `WI-0129` | `P1` | **Implement the deterministic replay: rolling averages, next-open execution, open trades and closed-trade statistics**
    * *Description*: `BacktestEngine.Evaluate` computes both rolling means over recorded closes, reads a signal from session
      `t`'s close and executes at session `t + 1`'s recorded **open** — there is no other fill price (`DEC-105`). A signal on
      the last recorded session opens nothing because there is no session to execute in; a trade with no usable recorded
      open is left **open** rather than filled from a fabricated price; a trade still open when the window ends is served
      open, with no exit price and no return, and is excluded from every ratio. The statistics state the compounding
      assumption: one fully invested long position at a time, no cost, no benchmark.
    * *Acceptance Criteria*: no trade is executed at or before the session that produced its signal; an open trade carries
      no exit session, no exit price and no return and contributes nothing to the ratios; the closed-trade statistics are
      exact over a known fixture (two −50% trades → win rate 0, mean −50, median −50, compounded −75%, drawdown 75%); a
      history shorter than the rule set produces no trade and a note naming the shortfall; a truncated read says how many of
      how many sessions it evaluated; the same rows and rule set produce the same fingerprint and a changed close changes
      it; every trade carries its own fingerprint.
    * *Status*: `DONE`
    * *Evidence*: `src/PIQ.Domain/Analytics/BacktestEngine.cs`; **12 cases** in `BacktestEngineTests` (next-open execution
      with opens separated from closes, last-session signal, open trade, exact statistics, coverage, empty history, short
      history, flat history, fingerprint stability and change, per-trade fingerprints, no-look-ahead across many crossings,
      truncation note).
  * `WI-0130` | `P1` | **Build the recorded backtest read and its route over the whole recorded history**
    * *Description*: `IOpportunityBarRepository.ReadAllAsync` reads the recorded history oldest first under a **6 000**-session
      ceiling and reports the true total beside the page, so a backtest evaluates a window rather than a chart page.
      `BacktestService` projects the engine's result into `OpportunityBacktestModel`, and
      `GET /api/opportunities/{opportunityId}/backtest?fast=&slow=` serves it under **`Analytics.Execute`** (`DEC-109`).
      A rule set the crossover cannot evaluate answers `400` with the reason; an unknown opportunity answers `404`; an
      opportunity with no recorded bar answers `200` with a named absence and no trade.
    * *Acceptance Criteria*: the route answers the platform's coverage, trades, statistics and fingerprint for a seeded
      history; `fast=50&slow=20` answers `400` naming the fast window; an opportunity whose bars were removed answers `200`
      with `BacktestEngine.NoBarsNote` and no trade; an unknown identifier answers `404`; an unauthenticated call answers
      `401`; two calls over the same rows return the same fingerprint.
    * *Status*: `DONE`
    * *Evidence*: `src/PIQ.Application/Analytics/BacktestModels.cs`, `BacktestService.cs`;
      `src/PIQ.WebAPI/Endpoints/BacktestEndpoints.cs`; `IOpportunityBarRepository.ReadAllAsync` and
      `OpportunityBarRepository.MaximumHistorySessions = 6000`; **5 cases** in `BacktestRouteTests`.
  * `WI-0131` | `P2` | **Prove the analytic over the real system of record, not over a fixture in memory**
    * *Description*: the pure engine and the three calculators are pinned by unit facts; the routes are proved by an
      integration host whose bars arrive through the production ingestion path, so the suite reads what the ingestion
      wrote rather than rows appended to a table.
    * *Acceptance Criteria*: every unit fact above passes with no database; the integration facts seed through
      `ICanonicalIngestionService` and assert the served coverage, the no-look-ahead invariant, the deterministic
      fingerprint, the `400`/`404`/`401` answers; the pre-existing 125 integration facts still pass.
    * *Status*: `DONE`
    * *Evidence*: `tests/PIQ.UnitTests/Analytics/BacktestEngineTests.cs` (**17 cases**);
      `tests/PIQ.IntegrationTests/MarketData/BacktestRouteTests.cs` (**5 facts**).

**Acceptance evidence (`WAVE-2.3`)**

| WI | Evidence |
| :--- | :--- |
| `WI-0128` | `BacktestRuleSet`/`BacktestRuleSetValidation`/`RecordedHistoryCoverage`/`BacktestTrade`/`BacktestStatistics`/`RecordedBacktestResult`; the four refusals and the labelled default are pinned in `BacktestEngineTests`; `DEC-103` records that a backtest is a replay and not a forecast |
| `WI-0129` | `BacktestEngine.Evaluate`; the exact-statistics fixture (two −50% round trips → −75% compounded, 75% drawdown) and the next-open fixture (entry 13.5, exit 12.5, −7.4074%) pin the arithmetic; `DEC-105` records the fill rule |
| `WI-0130` | `GET /api/opportunities/{id}/backtest`; `ReadAllAsync` bounded at 6 000 with the total reported; `BacktestRouteTests` proves `200`/`400`/`404`/`401` and the stable fingerprint over the real system of record |
| `WI-0131` | 17 unit cases and 5 integration facts; `docs/validation/validation-index.md` § `WAVE-2.3..2.4` |

### Wave 2.4: Multi-Domain Portfolio Risk Analytics (`WAVE-2.4`)

*Session Context*: `Session: Stage-2-Wave-2.3..2.4` — grouped with `WAVE-2.3`; the session opened both waves on the human
lead's direction and may split at `2.3` (`DEC-102`).
*Grouping reason*: both waves consume recorded history, and `2.4` is the analytic arm `2.3`'s recorded bars make possible;
a second session would re-decide what a recorded cohort is and what the platform may claim about one.
*Focus*: the three risk analytics the recorded inputs allow — a **recorded correlation matrix** over a named cohort, a
**recorded sector concentration** on a stated equal-weight basis, and a **recorded option-chain exposure** weighted by
recorded open interest — with **no portfolio entity, no position model and no migration**, and with every result stating
what it is not (`DEC-106`, `DEC-107`).
*Entry*: `WI-0132` (`READY` 2026-11-26, created by this session's analysis).
*Wave Status*: `DONE` — `WI-0132`…`WI-0135` `DONE`. **Three new routes, no package, no migration.** Release **0 warnings /
0 errors**; unit **614 passed / 0 failed** (+27 for this wave); integration **138 passed / 0 failed** (+8); seam **7
checks passed, exit 0**. `WI-0103` (a recorded correlation) is consumed and closed; `WI-0104` is **not** consumed and stays
`PROPOSED`. Evidence: `docs/validation/validation-index.md` § `WAVE-2.3..2.4`; closure record:
`docs/handoff/Wave-2-3-2-4.md`.

#### EPIC-204: Multi-Domain Portfolio Risk Analytics
* **FEAT-2041: Recorded Cohort Risk — Correlation, Concentration and Chain Exposure**
  * `WI-0132` | `P2` | **Compute the recorded correlation matrix over a named cohort**
    * *Description*: `CorrelationMatrixCalculator` computes pairwise Pearson coefficients over **simple daily returns** on
      the sessions both series recorded (each series' returns computed on its own consecutive sessions, then intersected by
      `TradingDate`), with a floor of **20** aligned return-bearing sessions below which a pair is `null` with a reason
      (`DEC-107`). `IPortfolioRiskRepository.ReadCohortAsync` resolves 2…10 opportunity ids to their recorded tickers;
      `CorrelationService` joins both and serves `GET /api/analytics/correlation?ids=…` under **`Risk.Execute`**.
    * *Acceptance Criteria*: identical recorded closes produce `1.0000`, opposite returns `−1.0000`; fewer than 20 shared
      returns produces `null` and a note naming the floor, never zero; only off-diagonal pairs are served; members are
      sorted ordinally; a constant series has no defined coefficient; the fingerprint is stable and changes with a close;
      an id that resolves to nothing is reported in `missingOpportunityIds`; a cohort of one answers `400`; an identity
      without `Risk.Execute` answers `403`.
    * *Status*: `DONE`
    * *Evidence*: `src/PIQ.Domain/Analytics/CorrelationMatrix.cs`; `src/PIQ.Application/Analytics/CorrelationService.cs`;
      `Endpoints/RiskAnalyticsEndpoints.cs`; **9 cases** in `CorrelationMatrixCalculatorTests`; 4 facts in
      `PortfolioRiskRouteTests`. Consumes and closes `WI-0103`.
  * `WI-0133` | `P2` | **Compute the recorded sector concentration on a stated equal-weight basis**
    * *Description*: `SectorConcentrationCalculator` groups a cohort by its **recorded** top-level sector (the field the
      ticker-profile ingestion path writes), weights each group equally because no position or market value is recorded,
      and compares each weight with a caller-set limit clamped to 1…100 (default 25). A member with a blank recorded sector
      is the **Unclassified** group, which is counted and can breach. `GET /api/analytics/sector-concentration?ids=…&limit=…`
      serves it under `Risk.Execute`, with the weight basis stated in the response.
    * *Acceptance Criteria*: a sector's weight is its members' share of the cohort with four-place rounding; a group
      exactly at the limit does not breach; the unclassified group is counted, is marked unclassified and can breach;
      nothing is dropped (the slices' member count equals the cohort); an empty cohort is a named absence; the limit is
      clamped and the effective value is served; the basis names equal weight and says it is not a portfolio
      concentration; the fingerprint is stable and changes with a recorded sector.
    * *Status*: `DONE`
    * *Evidence*: `src/PIQ.Domain/Analytics/SectorConcentration.cs`; `SectorConcentrationService`;
      `IPortfolioRiskRepository`/`PortfolioRiskRepository`; **10 cases** in `SectorConcentrationCalculatorTests`; 2 facts in
      `PortfolioRiskRouteTests` (the breach and the unclassified member).
  * `WI-0134` | `P2` | **Aggregate the recorded option-chain exposure weighted by recorded open interest**
    * *Description*: `OptionChainExposureCalculator` buckets a recorded chain's contracts by their **recorded** option type
      into calls, puts and an unclassified bucket, and sums each recorded Greek multiplied by that contract's recorded open
      interest (`DEC-106`). The result carries its `Basis` because no position is recorded: it is an aggregate of the
      recorded chain, not a portfolio exposure. `GET /api/opportunities/{id}/option-exposure` serves it under `Risk.Execute`.
    * *Acceptance Criteria*: each bucket's exposure is the sum of recorded Greek × recorded open interest; a contract whose
      recorded type is neither call nor put is counted in the unclassified bucket and in the total open interest; an empty
      chain answers a named absence with no zero exposure; a chain whose recorded open interest is all zero says why the
      exposure is zero; the fingerprint ignores contract order and changes with a Greek; the expirations are served oldest
      first; the basis says no position is recorded; an unknown opportunity answers `404`.
    * *Status*: `DONE`
    * *Evidence*: `src/PIQ.Domain/Analytics/OptionChainExposure.cs`; `OptionExposureService`;
      `Endpoints/OptionExposureEndpoints.cs`; **8 cases** in `OptionChainExposureCalculatorTests`; 2 facts in
      `PortfolioRiskRouteTests` (the summed chain and the empty chain).
  * `WI-0135` | `P2` | **Prove the group's analytics over the real system of record**
    * *Description*: the three calculators are pinned by unit facts; the routes are proved by an integration host whose
      cohorts, sectors and contracts are seeded through the production ingestion path where one exists — the correlation
      and concentration fixtures ingest bars and a ticker profile — and appended directly only where no ingestion path
      exists at all (`OptionContracts`, logged as `WI-0138`).
    * *Acceptance Criteria*: every unit fact above passes with no database; the integration facts assert the served matrix,
      concentration and exposure, the missing-id reporting, the empty-chain absence and the `400`/`403` answers; the
      pre-existing 125 integration facts still pass.
    * *Status*: `DONE`
    * *Evidence*: `CorrelationMatrixCalculatorTests` (9), `SectorConcentrationCalculatorTests` (10),
      `OptionChainExposureCalculatorTests` (8); `PortfolioRiskRouteTests` (8 facts);
      `docs/validation/validation-index.md` § `WAVE-2.3..2.4`.

**Acceptance evidence (`WAVE-2.4`)**

| WI | Evidence |
| :--- | :--- |
| `WI-0132` | `CorrelationMatrix.cs` — 1.0000 / −1.0000 / absent-pair facts, alignment by session, ordinal members, off-diagonal only; route returns the matrix and `missingOpportunityIds`; `DEC-107`; `WI-0103` closed |
| `WI-0133` | `SectorConcentration.cs` — equal weight, limit boundary, unclassified group, clamp, fingerprint; route serves the basis and the breach count; `DEC-106` |
| `WI-0134` | `OptionChainExposure.cs` — recorded Greek × recorded open interest, three buckets, empty/zero-open-interest absences, order-independent fingerprint; route serves `basis`; `DEC-106` |
| `WI-0135` | 27 unit cases and 8 integration facts; the sector fixtures ingest a Yahoo ticker profile, so the concentration groups a sector the write path recorded |

#### Discovered, not executed — `WAVE-2.3..2.4`

* `WI-0136` | `P2` | **Bulk historical EOD ingestion — a provider-agnostic dataset and its data-source decision**
  * *Description*: `WAVE-2.3` evaluates the `TradeBars` rows the connectors recorded, and says so. "10+ years of EOD" needs a
    dataset the platform does not procure today: a historical-bars capability on the provider-agnostic connector contract,
    a backfill with provenance and idempotency, and a **data-source decision** (terms, licence, cost, retention). Not
    started here because it is a procurement, not a loop (`DEC-104`).
  * *Status*: `PROPOSED`
* `WI-0137` | `P3` | **A recorded portfolio and position model — schema, migration, capability and write path**
  * *Description*: `WAVE-2.4` serves **cohort** analytics on an equal-weight basis because no portfolio, position, quantity or
    market value is recorded. A real portfolio concentration and a real Greek exposure need a recorded entity, a migration,
    a capability and a write path with its own validation — a `Significant` change with a full impact assessment, and the
    decision `DEC-106` explicitly deferred.
  * *Status*: `PROPOSED`
* `WI-0138` | `P3` | **An ingestion path for `OptionContracts`, so an exposure is computed over a recorded chain**
  * *Description*: the options table has a reader (`WI-0038`) and now an exposure aggregate (`WI-0134`), but no connector
    payload reader writes a contract: every chain is empty in production, and the risk suite appends rows directly as the
    financial suites do. Needs a provider dataset, a normalizer and a chain-level idempotency rule.
  * *Status*: `PROPOSED`
* `WI-0139` | `P3` | **A risk workbench surface over the cohort reads — composition, not arithmetic**
  * *Description*: the four routes this group added have no screen. A surface that draws the backtest, the matrix, the
    concentration and the exposure composes the recorded reads and must name its absences (`DEC-090`, `DEC-094`); it waits
    for the component-system question (`WI-0114`) and the render-evidence question (`WI-0096`, `DEC-091`), which `DEC-108`
    declined to settle by adding a fifth hand-written page.
  * *Status*: `PROPOSED`

---

## 5. Stage 3: Predictive Intelligence Roadmap (Phase 3 - Deferred)

| Wave ID | Epic ID | Epic Title | Focus Description | Status |
| :--- | :--- | :--- | :--- | :--- |
| `WAVE-3.1` | `EPIC-301` | Statistical Machine Learning Engine | Introduce **ML.NET** for predictive risk scoring, confidence calibration, and analogue pattern discovery. | `DONE` |
| `WAVE-3.2` | `EPIC-302` | Automated Strategy Calibration Engine | Build adaptive model feedback loops automatically refining MOIF scoring weights based on DIM outcomes. | `DONE` |
| `WAVE-3.3` | `EPIC-303` | Containerized Microservices Infrastructure | Package solution into **Docker** containers and deploy to **Azure Kubernetes Service (AKS)** or Azure Container Apps. | `DEFERRED` |

**Session plan (`DEC-095`, human lead, 2026-11-26).** Stage 3 is delivered in two grouped sessions:

| Session | Waves | Why grouped | Status |
| :--- | :--- | :--- | :--- |
| `Session: Stage-3-Wave-3.1..3.2` | `WAVE-3.1`, `WAVE-3.2` | The calibration loop consumes the ML engine's scores; the engine's contract is the loop's input | `DONE` |
| `Session: Stage-3-Wave-3.3` | `WAVE-3.3` | Deployment touches security, configuration and infrastructure — a `Significant` change on its own, and the wave that makes the app hosted. Opened and closed 2026-11-26 by `DEC-117` as the **image-only arm** | `DONE` |
| `Session: Stage-3-Wave-3.3-Refinement` | `WAVE-3.3-Refinement` | The client is the application's interface; the first session left it out of the image, so the correction is a session of its own (`DEC-123`) | `DONE` |
| `Session: Stage-3-Wave-3.4` | `WAVE-3.4` | A second touch on a closed wave cannot be a second `-Refinement` session, so the operability follow-up is a wave of its own (`DEC-125`) | `DONE` |
| `Session: Stage-3-Wave-3.5` | `WAVE-3.5` | The programme close: the README, the counting convention and the hand-over record with every deferred item and its trigger (`DEC-126`) | `DONE` |
| `Session: Stage-3-Wave-3.6` | `WAVE-3.6` | A defect the close could not see: the served client did not boot, because an unknown file extension was skipped by the static-file middleware and refused as unauthenticated | `DONE` |
| `Session: Stage-3-Wave-3.7` | `WAVE-3.7` | A presentation change the close did not cover: the client shipped one palette, and the lead asked for light in addition, as the default (`DEC-127`) | `DONE` |
| `Session: Stage-3-Wave-3.8` | `WAVE-3.8` | A session that survives a refresh for thirty days, and a developer note removed from the navigation drawer (`DEC-128`) | `DONE` |
| `Session: Stage-3-Wave-3.9` | `WAVE-3.9` | A successful sign-in left the banner saying "Not signed in": the shell displayed the session but never subscribed to it | `DONE` |
| `Session: Stage-3-Wave-3.10` | `WAVE-3.10` | A click on the fixture opportunity failed in the serializer, and the failure had no place to be seen: the detail read binds its envelope, and every failure now reports to a diagnostics panel (`DEC-129`) | `DONE` |

As with Stage 2, **no work items existed below these waves** before their session: each group's session opens with the
analysis that creates them, allocating from **`WI-0140`** (the Stage-2 blocks ended at `WI-0139`).
`WAVE-3.1..3.2` was authorized by the human lead's "approved. go" of 2026-11-26 and recorded as `DEC-110`; it allocated
`WI-0140` … `WI-0148` in one block, and its closure is `docs/handoff/Wave-3-1-3-2.md`.

`WAVE-3.3` was authorized by the human lead's choice of the **image-only arm** and recorded as `DEC-117` — the
kickoff's first of three options. It allocated `WI-0151` … `WI-0157` in one block (the previous block ended at
`WI-0150`), logged `WI-0158` … `WI-0160` as discoveries, and closed the same day: closure
`docs/handoff/Wave-3-3.md`, evidence `docs/validation/validation-index.md` § `WAVE-3.3`, and the decision that opens
the next session in `docs/handoff/Post-Stage-3-Decision.md` — because **this was the last wave the roadmap defines**.

### WAVE-3.1: Statistical Machine Learning Engine (`EPIC-301`)

*Session Context*: `Session: Stage-3-Wave-3.1..3.2` (grouped range of 2 waves — `DEC-095`, `DEC-110`)
*Focus*: a statistical model the platform fits over the windows its own record holds, served as a **risk estimate with a
stated error** and proved by unit and host facts. **No package, no migration, no client page.**
*Wave Status*: `DONE` — `WI-0140` … `WI-0144` complete and validated (see `docs/validation/validation-index.md`
§ `WAVE-3.1..3.2`).

**The non-goal, restated (`DEC-111`).** `EPIC-301`'s title says "predictive". The wave answers it with a **risk** statement:
the platform estimates forward realised volatility over a horizon of recorded sessions, states the error it measured on a
period later than the one it was fitted on, and serves no target price, rating, direction or recommendation anywhere.
"Confidence calibration" is the hold-out in bands ordered by the model's own estimate; "analogue pattern discovery" is the
recorded neighbours and what the record shows happened after them (`DEC-114`). The system of record held **0 `TradeBars`
rows** when the session opened, so the coverage read — not the estimate — is the wave's first honest artefact, and
`WI-0136` (bulk historical EOD ingestion) remains the prerequisite for any claim that outlives a test fixture.

#### EPIC-301: Statistical ML Engine and its recorded inputs

* **FEAT-3011: The recorded training set and the recorded read**
  * `WI-0140` | `P1` | **The recorded training set and its coverage — what the platform can fit on**
    * *Description*: turn recorded bar series into the rows a model may be fitted on: a trailing window measures
      volatility, drawdown and momentum with the arithmetic the MOIF dimensions already use; the next `horizon` sessions
      measure forward volatility. A member whose record is too short contributes a named absence; a non-positive close
      skips its row rather than being repaired. Serve the coverage (members, windows, calendar span, absences) beside the
      fit so the sample is never hidden.
    * *Acceptance Criteria*: `ModelTrainingSetBuilder` is a pure function over `RecordedBarSeries` with the documented
      window/horizon band (5..120 / 2..60) and named absences; the row's forward window never overlaps its feature window
      and `TargetStart > WindowEnd`; the same rows produce the same coverage. Pinned by `ModelTrainingSetTests`
      (**5 cases**) and exercised over the real system of record by `RiskModelRouteTests`.
    * *Status*: `DONE`
  * `WI-0141` | `P1` | **The deterministic ridge fit, the time-ordered hold-out and its error**
    * *Description*: standardise on the training means and population deviations, fit the closed-form ridge solution on
      the normal equations with a Gaussian elimination with partial pivoting (no package, `DEC-112`), judge it on a
      hold-out that begins **after** every training row's outcome ends, and serve the coefficients in the standardisation
      they were fitted in, the hold-out MAE and RMSE, the always-predict-the-mean baseline, the signed bias and the
      hold-out in bands ordered by the model's own estimate. A record below 26 rows (18 to fit, 8 to judge) is a named
      absence.
    * *Acceptance Criteria*: `RidgeRegression.Fit` recovers an exact recorded relationship and is deterministic; the split
      satisfies `TrainingEndsBy < HoldOutStartsOn` with the overlapping rows embargoed; the same rows reproduce the same
      coefficients and fingerprint; a negative penalty, an empty or ragged design and a constant feature are refused or
      floored explicitly. Pinned by `RiskModelCalculatorTests` (**7 cases**).
    * *Status*: `DONE`
  * `WI-0142` | `P2` | **The recorded risk-estimate read and its route**
    * *Description*: serve `GET /api/analytics/risk-model?ids=&window=&horizon=` over a named cohort of 2 to 10 recorded
      opportunities: the coverage, the split, the coefficients, the error measures, the calibration bands and one estimate
      per member's latest window with the hold-out error beside it. Guarded by `Risk.Execute` (`DEC-109`'s vocabulary for a
      cohort risk read).
    * *Acceptance Criteria*: 200 with the full read over a seeded cohort; the same request reproduces the fingerprint; an
      identifier that resolves to nothing is reported in `missingOpportunityIds`; the analyst receives `403`; a tokenless
      caller receives `401`. Pinned by **3 integration facts** in `RiskModelRouteTests`.
    * *Status*: `DONE`

* **FEAT-3012: Recorded analogues and the wave's evidence**
  * `WI-0143` | `P2` | **The recorded analogue search — similar windows and what followed them**
    * *Description*: search one opportunity's own recorded history for earlier windows resembling its most recent one,
      comparing re-based paths by root-mean-square distance; a candidate must end before the asked-about window begins and
      must have its whole forward outcome recorded. Report each neighbour's recorded forward move, forward volatility and
      distance, plus the sample size and a note that says this is not a forecast.
    * *Acceptance Criteria*: no analogue overlaps the window it is compared to; analogues are ordered by distance; the
      neighbour count is clamped to 1..10; a series too short to hold earlier windows is a named absence with its counts;
      the same record reproduces the same analogues and fingerprint. Pinned by `AnalogueDiscoveryTests` (**5 cases**) and
      **1 integration fact**.
    * *Status*: `DONE`
  * `WI-0144` | `P1` | **Prove the engine over the real system of record**
    * *Description*: prove the model end to end against the host's persistence: windows arrived through
      `ICanonicalIngestionService`, a fit that is assessable, a hold-out measured on a later period, estimates carrying the
      error, and a thin record that answers a named absence instead of a fitted number.
    * *Acceptance Criteria*: `RiskModelRouteTests` seeds 40 recorded sessions per member and asserts the split invariant
      from the response; the thin-record case reports `supports 0 window(s)` with one absence per member; the capability
      split and `401`/`403` are pinned. **5 integration facts**, run over the real SQL Server system of record.
    * *Status*: `DONE`

#### EPIC-301 discoveries (`PROPOSED`)

* `WI-0149` | `P3` | **The `ML.NET` package decision the title names — declined here, needs its own §4 sign-off**
  * *Description*: `WAVE-3.1` declined the package (`DEC-112`) and shipped the platform's own ridge arithmetic. Referencing
    `ML.NET` is a `Significant` change under `AGENTS.md` §4/§5: version read from the manifest, licence, delivery, disposal
    and reversibility in `DEC-096`'s shape, plus the assessment of what replaces `RidgeRegression` behind
    `RiskModelCalculator`.
  * *Status*: `PROPOSED`

### WAVE-3.2: Automated Strategy Calibration Engine (`EPIC-302`)

*Session Context*: `Session: Stage-3-Wave-3.1..3.2` (grouped range of 2 waves — `DEC-095`, `DEC-110`)
*Focus*: the MOIF weights become a **named, versioned contract the read reports**, and a calibration loop that reads recorded
outcomes and **records a proposal a person applies** — never one that changes a stored score by itself.
*Wave Status*: `DONE` — `WI-0145` … `WI-0148` complete and validated (see `docs/validation/validation-index.md`
§ `WAVE-3.1..3.2`).

**The authority question, answered (`DEC-115`).** The title says "automatically refining MOIF scoring weights". The weights
are the scoring contract every opportunity score is a mean of, so refining them changes business integrity (`AGENTS.md`
priority 3), and §4 forbids an agent overriding quantitative MOIF scores. The loop therefore **proposes**: it names the
version it read (`MOIF-W1`) and the version it would create (`MOIF-W2`), records the proposal in the Digital Investment
Memory, and no route applies it. Applying one is a reviewed `MoifWeightSet` version, which is why the old one is kept
rather than rewritten.

#### EPIC-302: The versioned scoring contract and the governed loop

* **FEAT-3021: The scoring contract becomes a version**
  * `WI-0145` | `P1` | **The versioned MOIF weight set and the read that names it**
    * *Description*: lift the seven constant weights into `MoifWeightSet` (version, label, seven weights, band and sum
      validation, fingerprint), let the composite compute under a set, and report `WeightVersion` and
      `WeightFingerprint` on every composite so a stored score can be read against the contract that produced it. The
      baseline version (`MOIF-W1`) is exactly the constants the platform shipped, so no score changes.
    * *Acceptance Criteria*: the baseline sums to one and hashes stably; a set that does not sum to one or leaves the
      `0.05…0.30` band is refused; the composite names its version, its contract fingerprint moves with the weights while
      the evidence fingerprint does not. Pinned by `MoifCalibrationTests` (3 of its 7 cases).
    * *Status*: `DONE`
  * `WI-0146` | `P1` | **The calibration proposal: a bounded move with its evidence**
    * *Description*: compute each dimension's Pearson coefficient against the realised forecast accuracy over recorded
      outcome pairs (a stored assessment beside the accuracy the record now shows), then propose moving at most two points
      of weight from the dimension the record separates least to the one it separates most, clamped to the band and summing
      to one. Refuse with counts below 8 pairs, below two measurable dimensions, or below a 0.15 coefficient spread.
    * *Acceptance Criteria*: the bounded move is exactly ±2 points on two dimensions and leaves the other five untouched;
      the sum is exactly one; the version is `MOIF-W2`; a thin or flat record refuses with its counts and proposes nothing;
      the same pairs reproduce the same proposal and fingerprint. Pinned by `MoifCalibrationTests` (**7 cases**).
    * *Status*: `DONE`
  * `WI-0147` | `P2` | **The proposal route and the lesson it records**
    * *Description*: serve `POST /api/analytics/moif/calibration?ids=` over a cohort of 2 to 10 recorded opportunities: pair
      each member's stored assessment with its recorded accuracy, compute the proposal, and record it in the Digital
      Investment Memory as a `Lesson` under the symbol `MOIF-WEIGHTS` with its evidence fingerprint. A refusal is not
      recorded. Guarded by `Analytics.Execute` **and** `Thesis.Modify` — it computes a scoring proposal and writes the
      lesson.
    * *Acceptance Criteria*: a proposal over 8 seeded opportunities answers 200 with `isProposed`, the changes, the seven
      diagnostics and a recorded `memoryRecordId`; a cohort without recorded outcomes is refused with `holds 0 outcome
      pair(s)` and records nothing; the analyst receives `403`, a tokenless caller `401`. **3 integration facts**.
    * *Status*: `DONE`
  * `WI-0148` | `P1` | **Prove the loop changes no stored score**
    * *Description*: prove the governance fact over the real system of record — that running the loop leaves every stored
      score byte-identical, that the proposal's memory record exists only when a proposal was made, and that no route
      applies a weight.
    * *Acceptance Criteria*: `MoifCalibrationRouteTests` reads the three stored composite scores of all eight members
      before and after the call and asserts they are unchanged; there is no apply route in the host's route table for
      calibration; the lesson is findable by symbol in the memory. **3 integration facts** (shared with `WI-0147`).
    * *Status*: `DONE`

#### EPIC-302 discoveries (`PROPOSED`)

* `WI-0150` | `P3` | **A durable applied-weights record — the schema an apply path would need**
  * *Description*: today a weight version is a domain constant and a proposal is a DIM lesson. A future wave that lets a
    reviewed proposal be applied without a code change needs a stored, versioned weight record: table, migration,
    capability, read the scorer uses, and the audit row. That is a `Significant` change with its own assessment
    (`AGENTS.md` §5), deliberately not smuggled into a calibration wave (`DEC-115`).
  * *Status*: `PROPOSED`

### WAVE-3.3: Containerized Microservices Infrastructure (`EPIC-303`)

*Session Context*: `Session: Stage-3-Wave-3.3` — single wave, opened 2026-11-26 by `DEC-117` (the human lead's
Level-1 direction: the **image-only arm**)
*Focus*: prove that this repository's API runs as a container against a containerised system of record — a pinned
image built from the source, the repository's own migrations applied to that store, and a smoke test recorded as status
codes, bodies and counts. **No environment is created, nothing is pushed, and no client payload is shipped.**
*Wave Status*: `DONE` — `WI-0151` … `WI-0157` complete and validated (see `docs/validation/validation-index.md`
§ `WAVE-3.3`); closure record `docs/handoff/Wave-3-3.md`.

**The authorization, and what it declined (`DEC-117`).** The kickoff was written `DEFERRED` and was a seed, not a
permission. The human lead was asked which scope to authorize and chose **"Authorize, image-only arm"**: build a
reproducible image, prove it locally, and record the cloud arm as declined-for-now. `AGENTS.md` §4's sign-off for
altering the deployment architecture is that direction and no more. Declined in the same record, each as its own
`PROPOSED` item rather than absorbed: the AKS/Container Apps target, a registry push, ingress and TLS, Key Vault,
per-service managed identities and a real Entra tenant (**`WI-0158`**); serving the WASM client from the hosted host
(**`WI-0159`**); a single scheduler in a multi-replica deployment (**`WI-0160`**).

**The six day-one decisions the kickoff required**, taken before the first manifest: the hosted group carries its own
system of record on 1435 while the development instance keeps integrated security (`DEC-118`); the identity model is the
development issuer, labelled non-production, and the image serves no browser (`DEC-119`); secrets arrive as environment
variables from the git-ignored `.env` and are never baked (`DEC-120`); the image is a pinned multi-stage build of the
publish output, tagged `piq/webapi:3.3.0`, kept local (`DEC-121`); and "deployed" is four HTTP facts, the migration
counts and the image scan — never a running container (`DEC-122`).

**What this wave does not do, by decision.** It does not create an Azure environment, push an image, create a tenant,
assign a managed identity, write a Kubernetes manifest, serve the client bundle or change a route, a migration, a
client file or a stored fact.

#### EPIC-303: The image, the hosted group and the proof

* **FEAT-3031: The image and the group it runs in**
  * `WI-0151` | `P1` | **The runtime image — a pinned multi-stage build that ships the publish output and nothing else**
    * *Description*: one `deploy/Dockerfile` builds `src/PIQ.WebAPI` in a `mcr.microsoft.com/dotnet/sdk:11.0.100` stage
      (`global.json`, `DEC-077`) and copies only the Release publish output into
      `mcr.microsoft.com/dotnet/aspnet:10.0` (the TFM is `net10.0`). The runtime stage has no SDK, no source and no
      test host, runs as the image's non-root `APP_UID`, listens on `8080`, and is tagged `piq/webapi:3.3.0`
      (`DEC-121`). A `.dockerignore` keeps `.env`, `bin/`, `obj/`, `.git/` and the test projects out of the build
      context.
    * *Acceptance Criteria*: `docker build -f deploy/Dockerfile -t piq/webapi:3.3.0 .` succeeds from a clean context;
      the image's `/app` holds the published files and **no** `.cs`, no `.env` and no SDK (`dotnet --list-sdks` in the
      image prints nothing); `docker run` serves `/health`; the image digest is recorded in the validation evidence.
    * *Status*: `DONE`
  * `WI-0152` | `P1` | **The hosted group — the system of record as a container and the API beside it**
    * *Description*: `compose.hosted.yaml` adds the two services the development group deliberately lacks: a
      `system-of-record` SQL Server 2025 container on **1435** with its own `piq_sor_mssql` volume, the
      `catalog-mssql` healthcheck pattern and `MSSQL_SA_PASSWORD` from `.env`; and an `api` service built from
      `deploy/Dockerfile` that joins the external `piq` network and reaches `postgres`, `catalog-mssql`, `rabbitmq` and
      the system of record by service name. The API runs the development identity model, with scheduling disabled and
      the bus pointed at the broker, every secret declared as `${KEY:?}` so a missing value stops the group (`DEC-118`,
      `DEC-119`, `DEC-120`).
    * *Acceptance Criteria*: with the development group up, `docker compose -f compose.hosted.yaml up -d --build`
      reports both services healthy; the API's startup log names the environment, the four connection facts and the
      disabled scheduler; `/health` answers 200 with a body naming `PIQ.WebAPI`; `docker compose -f compose.hosted.yaml
      config` shows no literal secret.
    * *Status*: `DONE`
  * `WI-0153` | `P1` | **The hosted schema is the migration's — 47 tables and 8 applied migrations**
    * *Description*: apply the repository's migrations to the containerised store with
      `PIQ_SQLSERVER_CONNECTION` set to the hosted DSN (`SqlServerDbContextDesignTimeFactory`), proving the hosted
      database is the same schema the gate verifies and not a second model (`DEC-118`). The host never migrates at
      startup, so this is an explicit operator step, documented with its failure behaviour.
    * *Acceptance Criteria*: `sys.tables` reports the **36** tables the migrations create — not the host's 47, which
      is those 36 plus Hangfire's 11 runtime tables — and `__EFMigrationsHistory` reports **8** rows; a table-by-table
      diff against the host instance returns exactly those 11 Hangfire tables and nothing else; a second
      `dotnet ef database update` reports that no migrations were applied.
    * *Status*: `DONE`

* **FEAT-3032: The proof the deployment happened**
  * `WI-0154` | `P1` | **The hosted smoke test, recorded as numbers**
    * *Description*: `tools/Invoke-HostedSmokeTest.ps1` runs the four claims `DEC-122` fixed and prints each status code
      and body: `/health` 200; `/api/opportunities` without a credential **401** (the application-token checkpoint);
      the analyst identity on `/api/analytics/correlation` **403** (no `Risk.Execute`); the pm identity on
      `/api/opportunities` **200** with the seeded fixture row. It seeds one clearly-labelled opportunity into the
      disposable store idempotently, so a second run changes nothing.
    * *Acceptance Criteria*: the script exits **0** and prints the four status codes and bodies; the `403` is the
      analyst's capability and not a routing accident (the pm receives 200 on the same host); a second run prints the
      same four facts and inserts no second fixture; the script fails loudly (non-zero, naming the check) when a host
      is absent.
    * *Status*: `DONE`
  * `WI-0155` | `P1` | **No secret in the image — the scan over the runtime stage**
    * *Description*: the published output is the base the secret scan has used since `WAVE-1.11`, and an image is
      published output (`DEC-120`). Scan every file in the image's application directory for each non-trivial `.env`
      value, prove `.env` is absent from the image, and prove the committed configuration still carries `${NAME}`
      placeholders only.
    * *Acceptance Criteria*: the image scan reports **0 hits** across its file count × the non-trivial `.env` values,
      with both numbers recorded; `/app/.env` does not exist; `appsettings*.json` inside the image contains no
      resolved value; `docker history` names no secret. The scan command is in the validation record and can be
      re-run.
    * *Status*: `DONE`

* **FEAT-3033: The record and the unchanged platform**
  * `WI-0156` | `P2` | **The runbook and the architecture record for the hosted group**
    * *Description*: `docs/architecture/PIQ-04-Container-Environment.md` §7 prescribed this switch and said when it
      should happen; it is now taken. Record the hosted group in the same document — the two-command first run, the
      migration step and its failure behaviour, the DSN table, the ports, the shutdown that destroys the fixture and
      the traps specific to a Linux container — and keep the development group's story intact.
    * *Acceptance Criteria*: every command in the new section has been run in this session and matches the script;
      the document names what is *not* containerised (the development system of record, the client, the cloud target)
      and why; the traceability block names `WAVE-3.3` and `DEC-117` … `DEC-122`.
    * *Status*: `DONE`
  * `WI-0157` | `P1` | **Prove the deployment changed no platform fact**
    * *Description*: a deployment wave must be able to say that the platform it packaged is the platform the tests
      pin: no route added, no migration added, no client file changed, no package added, and the same suite counts.
      Re-run the gates after the artefact exists and record the numbers.
    * *Acceptance Criteria*: Release build **0 warnings / 0 errors**; unit suite **639 passed / 0 failed**, integration
      suite **146 passed / 0 failed**; the route table and the migration list are unchanged; the client publish count
      and size are unchanged; `pwsh -File tools/Verify-SessionSeam.ps1` exits 0.
    * *Status*: `DONE`

#### EPIC-303 discoveries (`PROPOSED`)

* `WI-0158` | `P2` | **The cloud arm the wave title names — AKS or Container Apps, registry, ingress, Key Vault and a tenant**
  * *Description*: `DEC-117` declined the cloud target for this session. What an environment would need, none of which
    exists on this workstation today: an Azure subscription and `az` CLI, a registry (and a push, which is outside the
    agent's `DEC-048` authorization), a hosting choice with its cost recorded (AKS cluster to keep vs. Container Apps
    with no Kubernetes surface), ingress with TLS, Key Vault as the secret store (`DEC-120` declined it here), per-service
    managed identities (`WI-0042`) and the real Entra tenant (`DEC-017`), plus a production database decision
    (`DEC-118`'s `sa` is a local fixture, not a production credential). Each is a `Significant` change with its own
    assessment.
  * *Status*: `PROPOSED`
* `WI-0159` | `P2` | **Serve the WASM client from the hosted host — closed by the refinement session**
  * *Description*: verified absence: `src/PIQ.WebAPI` had no static-file middleware and no SPA fallback, so an image
    that "serves the client" needed a product change, not a `COPY` (`DEC-121`). **Delivered by
    `Session: Stage-3-Wave-3.3-Refinement`** (`DEC-123`, `DEC-124`) as `WI-0161` … `WI-0164`: the bundle is staged
    into the image, the API serves it same-origin, `/api` stays a JSON 404, and the client's address is rewritten at
    build time.
  * *Status*: `DONE`
* `WI-0160` | `P3` | **One scheduler in a multi-replica deployment**
  * *Description*: Hangfire starts in the host and writes to the system of record, so N replicas enqueue the same
    recurring jobs N times. The hosted group sidesteps this by disabling the scheduler (`PIQ:Scheduling:Enabled=false`),
    which is honest for one replica and false for a scaled deployment. A leader election, a dedicated worker role or a
    documented single-replica limit is the fix, and it is adjacent to `WI-0127` (the test host's scheduler override) but
    not the same defect.
  * *Status*: `PROPOSED`

---

### WAVE-3.3-Refinement: The client in the container (`EPIC-303`, `DEC-123`)

*Session Context*: `Session: Stage-3-Wave-3.3-Refinement` — a refinement session of its own (`AGENTS.md` §7), opened
2026-11-26 after `WAVE-3.3` closed with the API as the only thing in the image
*Focus*: the WebAssembly client is the application's interface; this session puts it **in the image** and has the API
**serve it from the same origin** — static files and the SPA fallback, a JSON 404 for `/api`, a named absence when no
bundle is present, and a bundle whose API address is the origin that served it. **No package, no migration, no new
port, no CDN.**
*Wave Status*: `DONE` — `WI-0161` … `WI-0164` complete and validated (see `docs/validation/validation-index.md`
§ `WAVE-3.3-Refinement`); closure record `docs/handoff/Wave-3-3-Refinement.md`.

**Why a refinement and not a reopened wave.** `WAVE-3.3` had already closed and been committed (`6d19ba0`), and
`AGENTS.md` §7 forbids re-opening it. The miss was in this repository's own scope framing: the option offered at the
wave's open never mentioned the client, and the kickoff's "an image for the API and the WASM payload it serves"
assumed the API already served it. The discovery became `WI-0159` instead of a delivered fact — so the correction is a
session of its own, recorded as `DEC-123` (the human lead's direction) and designed in `DEC-124`.

#### EPIC-303: The client's host

* `WI-0161` | `P1` | **The host serves the bundle — static files, the SPA fallback and the named absence**
  * *Description*: register default documents and static files **before** the application-token checkpoint (an asset
    carries no platform credential, the same reasoning as a CORS preflight), map the SPA fallback so a navigation path
    answers `index.html` and a path under `/api` (or `/hangfire`) answers a problem-document 404, and report at startup
    whether the host carries a bundle (`ClientBundleHosting`, `DEC-124`).
  * *Acceptance Criteria*: `GET /` answers **200** `text/html` with the shell and no credential; a deep link answers the
    same shell; `GET /api/does-not-exist` answers **404** `application/problem+json` naming the path as API; a host with
    no `wwwroot` answers the named absence and keeps `/health` at 200. Pinned by `ClientBundleHostingTests`
    (**6 integration facts**).
  * *Status*: `DONE`
* `WI-0162` | `P1` | **The bundle's address is the origin that served it**
  * *Description*: the client resolved `PiqApi:BaseAddress` as an absolute URI, which is right for the development
    topology (client 5002, API 5100) and wrong for a host that serves both. Resolve a **relative** value against the
    document base, and rewrite the staged bundle's `appsettings.json` to `/` as the image is built
    (`tools/Build-PiqImage.ps1`), leaving the committed development file untouched.
  * *Acceptance Criteria*: the served bundle carries `BaseAddress: "/"` and its API calls are same-origin
    (`GET /` → shell; `GET /api/opportunities` with a pm token → **200** on the same origin); the committed
    `src/PIQ.Client.Wasm/wwwroot/appsettings.json` still names `http://localhost:5100/`, so `dotnet run` on 5002 is
    unchanged; no package and no CDN (`DEC-083`).
  * *Status*: `DONE`
* `WI-0163` | `P2` | **The image carries both publishes**
  * *Description*: one image built from both publishes — the API at the root, the client's `wwwroot` beside it — with
    the staging, the file counts and the digest printed by the build script, and the secret scan repeated over the
    combined output (`DEC-124`).
  * *Acceptance Criteria*: `tools/Build-PiqImage.ps1` stages **103 API + 232 client files** and builds
    `piq/webapi:3.3.0` with **335** files in `/app`; `/app/wwwroot/index.html` present; **0** `.cs`, no `.env`;
    **335 files × 8 credential values → 0 hits**; the new id and size are recorded.
  * *Status*: `DONE`
* `WI-0164` | `P2` | **The refined deployment check and its record**
  * *Description*: the smoke test now asserts the shell, the deep link and the `/api` 404 beside the four API facts; the
    runbook and the architecture record state that the image carries the client and that one origin serves both; the
    gates are re-run and the refinement is recorded as its own session.
  * *Acceptance Criteria*: `tools/Invoke-HostedSmokeTest.ps1` prints **9 claims** and exits 0, twice; Release **0/0**;
    unit **639/0**; integration **152/0**; seam **7 checks, exit 0**; `docs/architecture/PIQ-04-Container-Environment.md`
    §8 states the bundle, the `/api` exclusion and the address rewrite; closure and validation records exist.
  * *Status*: `DONE`

---

### WAVE-3.4: Hosted-Group Operability (`EPIC-303`)

*Session Context*: `Session: Stage-3-Wave-3.4` — single wave, opened 2026-11-26 by `DEC-125`
*Focus*: the hosted group keeps its **two-project shape** — the one that makes `down -v` destroy only the fixture store —
and the two costs that came with it are removed: a start-up command whose order a reader had to know, and a borrowed
dependency that only the compose file revealed. **No new container, no topology change, no change to what the check
claims.**
*Wave Status*: `DONE` — `WI-0165`, `WI-0166` complete and validated (see `docs/validation/validation-index.md`
§ `WAVE-3.4`); closure record `docs/handoff/Wave-3-4.md`.

**Why a wave, and why not a refinement.** `WAVE-3.3-Refinement` is closed and recorded, and `AGENTS.md` §7's re-entry
forms are "a new wave or a `-Refinement` session with a new item"; the session-name and history checks admit one
`-Refinement` per wave, so the second touch takes the other sanctioned form. The earlier "there is no `WAVE-3.4`"
statements described the roadmap as it was defined, and `DEC-125` corrects them rather than leaving them to be
misread.

**The boundary that is deliberately kept.** The hosted group borrows the development `postgres`, `catalog-mssql` and
`rabbitmq` across the external `piq` network. Self-containment is **declined with a written trigger** (`DEC-125`, and
§8.7 of `PIQ-04`): it becomes right when CI runs the check with no developer group, when a second machine must
reproduce it without one, or when the check carries data that must not mix with the development index or catalog —
and `WI-0158`'s cloud arm will use managed services rather than three more local containers.

#### EPIC-303: The check can be started and read without the compose file

* `WI-0165` | `P1` | **One command brings the hosted group up in the only order that works**
  * *Description*: the hosted group joins the development network and its API points at the development services, so
    the start order is not optional. `tools/Start-HostedGroup.ps1` encodes it — development group and its healthchecks,
    the PostgreSQL `tsvector` schema when the volume lacks it, the image through `tools/Build-PiqImage.ps1`, the system
    of record, the repository's migrations, the API and `/health`, then the nine-claim check — idempotently, with
    `-SkipSmoke` for a deliberate partial start.
  * *Acceptance Criteria*: one invocation takes a stopped group to **9 claims held, exit 0**; a second invocation
    converges (containers reused, `No migrations were applied`, seed `present`); `-SkipSmoke` stops after `/health`
    with the smoke command printed; a missing `.env` or a failed step aborts with the step named.
  * *Status*: `DONE`
* `WI-0166` | `P2` | **The host says which backing services it is bound to**
  * *Description*: a deployment that borrows three services should say so in its own artefact. The API logs one startup
    line naming the system of record, the search database, the catalog and the agent bus — **host and database only** —
    through `BackingServiceSummary`, which reads nothing else from the connection strings, so a password cannot reach
    the message. `PIQ-04` §8 says the borrowing in its first paragraph.
  * *Acceptance Criteria*: `docker logs piq-hosted-api` carries
    `Backing services: system of record system-of-record,1433/PIQ_SystemOfRecord; search postgres/piq_digital_memory;
    catalog catalog-mssql,1433/PIQ_Catalog; agent bus rabbitmq at rabbitmq:5672`; no credential appears in it; an absent
    connection string reads `(not configured)` and an absent value `?`. Pinned by `BackingServiceSummaryTests`
    (**4 unit facts**).
  * *Status*: `DONE`

---

### WAVE-3.5: Programme Close (`EPIC-303`)

*Session Context*: `Session: Stage-3-Wave-3.5` — single wave, opened 2026-11-26 by `DEC-126`
*Focus*: close the programme on the scope it delivered — one README that cannot drift behind the waves again, one stated
counting convention for the schema figures, and one hand-over record that names every deferred item with the trigger
that would make it worth doing. **Docs only: no code, no schema, no container, no topology.**
*Wave Status*: `DONE` — `WI-0107`, `WI-0108`, `WI-0167` complete and validated (see
`docs/validation/validation-index.md` § `WAVE-3.5`); closure record `docs/handoff/Wave-3-5.md`; the hand-over is
`docs/handoff/Programme-Close.md`.

**What "close" means here (`DEC-126`).** Three stages are delivered and 40 work items remain open. Closing does not
mark them done and does not call them out of scope: it records the delivered baseline with reproducible numbers and lists
the deferred work under six themes, each with its trigger. A reader can then tell an accepted scope from an unfinished
one — which, before this wave, was not possible from `README.md` or the handoff.

#### EPIC-303: The record a new owner reads

* `WI-0107` | `P3` | **The README's delivery state and test command predate the waves that replaced them**
  * *Description*: `README.md` announced `WAVE-1.4` as the next wave thirty waves after the fact, and offered
    `dotnet test PIQ.slnx` as the gate — the command `DEC-050` records as unable to start the VSTest host. The
    delivery-state paragraph was also the duplication `AGENTS.md` §2 forbids: it restated the handoff and drifted.
  * *Acceptance Criteria*: the delivery-state paragraph names the latest closed wave and points at
    `docs/handoff/current-handoff.md` for the resume point instead of enumerating waves; getting-started names
    `tools/Run-PiqTests.ps1` with the Debug-build prerequisite and the timestamp warning, and says why `dotnet test` is
    not the gate; no figure contradicts `global.json` or the newest validation section.
  * *Status*: `DONE`
  * *Evidence*: `README.md` rewritten: delivery state names `WAVE-3.5` and points at the handoff and
    `Programme-Close.md`; getting-started runs the runner, builds Debug first and explains the stale-folder trap; the
    prerequisites pin SDK **11.0.100** (`DEC-077`) and the sibling Edam clone; the counts are the newest verification
    (**643 / 152**). It gained the hosted-group section, the "what is deliberately not here" list and the real
    repository map.
* `WI-0108` | `P3` | **The migration count in five validation sections and the standing baseline is one behind the database**
  * *Description*: five earlier validation sections and the handed-over baseline say **47 tables / 7 migrations** because
    `20261121203637_WAVE14_ExpectationAssessmentMeasure` landed after `WAVE-1.4` recorded seven, and later records copied
    the older number. The sections are evidence of what each wave measured, so rewriting them would be rewriting history.
  * *Acceptance Criteria*: the records either carry the corrected count with a note, or state the convention being
    counted, so no wave record reads as a different schema than the database has; the forward baseline names the command
    used to count.
  * *Status*: `DONE`
  * *Evidence*: `docs/validation/validation-index.md` § *Counting conventions*: both figures, the exact commands, the
    date the eighth migration landed, the note that the historical sections are left as written, and the current
    baseline — **47 / 8** on a scheduled host, **36 / 8** in a freshly migrated store, the difference being Hangfire's
    eleven (diff in § `WAVE-3.3`).
* `WI-0167` | `P1` | **The programme close record and the current PIN**
  * *Description*: no document stated what the programme accepts as delivered, what it defers and why; the backlog still
    carried a `2026-11-14` resume point that said "ready for `Session: Stage-1-Wave-1.2`" and "suite 99 passed". A new
    owner had to reconstruct the state from 30 wave records.
  * *Acceptance Criteria*: one record names the delivered scope, the reproducible evidence, the 40 open items under six
    themes with a trigger each, the accepted risks and the three candidate tracks; every open item keeps its backlog id
    and status; the backlog's PIN names the current session and cannot be read as a resume point from Stage 1.
  * *Status*: `DONE`
  * *Evidence*: `docs/handoff/Programme-Close.md` (§1 delivered scope, §2 commands, §3 the 40 items in six themes,
    §4 accepted risks, §5 next); `DEC-126`; the backlog PIN replaced with a `2026-11-26` programme-close point that
    keeps the two closed `WAVE-1.8` residuals as history.

#### Discovered at close (`PROPOSED`)

* `WI-0168` | `P3` | **An unmatched asset path answers 401, not 404 — so a missing file looks like an auth failure**
  * *Description*: `/_framework/blazor.boot.json`, `/_framework/PIQ.Client.Wasm.wasm` and any other nonexistent
    file-like path answer the gateway's **401** problem document ("Application token is required"). The cause is that
    `MapFallback`'s default pattern is `{*path:nonfile}`: a path with an extension matches no endpoint, and
    `UsePiqSecurity` then treats the request as a protected resource rather than a miss. Found on 2026-11-26 while
    checking whether the served client boots — every asset the shell actually references answers **200** (the
    fingerprinted names come from the import map and the embedded boot manifest), so the app is served correctly; but a
    stale or mistyped asset URL reports an authentication failure instead of naming the absence (`DEC-090`, `DEC-094`).
  * *Acceptance Criteria*: a request for a nonexistent path with an extension answers **404**; `/api/*` keeps its JSON
    problem 404; a navigation path still answers the shell; pinned by an integration fact.
  * *Status*: `DONE`
  * *Evidence*: `MapPiqClientFallback` now takes an explicit `{*path}` pattern — the default `{*path:nonfile}` skipped
    file-like paths — and a file-like path with no file answers a problem 404 naming the absence. **2 integration
    facts** in `ClientBundleHostingTests` (`AMissingAssetIsA404AndNotAnAuthenticationFailure`, plus the unchanged
    `/api` 404); against the running container `/missing.js` is **404** `application/problem+json` (was 401) and
    `/api/does-not-exist` is **404**; the `WAVE-3.6` smoke test follows the shell's own framework-script reference and
    gets **200** (claim 6 of 10).

---

### WAVE-3.6: The Served Client Boots (`EPIC-303`)

*Session Context*: `Session: Stage-3-Wave-3.6` — single wave, opened 2026-11-26 on the human lead's defect report
*Focus*: the client the API serves must actually **boot**, and a missing file must be reported as missing. The asset
layer is served whatever its extension, an unknown asset path is a **404**, and the smoke test now follows a real
framework script the shell references. **No route, migration, package or client source changed.**
*Wave Status*: `DONE` — `WI-0168`, `WI-0169` complete and validated (see `docs/validation/validation-index.md`
§ `WAVE-3.6`); closure record `docs/handoff/Wave-3-6.md`.

**What the close could not see.** `WAVE-3.3-Refinement` proved the shell was *served* — HTTP status, content type and
body — and said in its own limits that it made no browser claim (`DEC-091`). The human lead opened
`http://localhost:5100` and got Blazor's *"An unhandled error has occurred"*. Three causes compounded:

1. `UseStaticFiles` **skipped** `_framework/icudt_*.dat`, because `.dat` has no registered media type; the request
   fell through to the application-token checkpoint and was refused **401**, so the runtime could not load its ICU
   data and the app never started.
2. The fallback's default pattern `{*path:nonfile}` matched no file-like path, so **any** missing asset was answered
   **401** (`WI-0168`) — a missing file indistinguishable from a missing credential.
3. Static files were registered **after** `UseRouting`, and a catch-all endpoint is selected during routing: once the
   fallback pattern included files, static files deferred to it and stopped serving at all.

#### EPIC-303: The bundle is served completely, and its misses are honest

* `WI-0169` | `P1` | **The bundle's assets are served whatever their extension, so the WebAssembly runtime can boot**
  * *Description*: `ClientBundleHosting` installs a content-type provider that serves **every** file in the bundle —
    a known type with its real media type, anything else as `application/octet-stream` — and the static-file
    middleware is registered **before** routing so a catch-all endpoint cannot take an asset path from it. The ICU
    data file (`.dat`), the only extension in the bundle the framework's provider did not know, is the file whose
    absence stopped the boot.
  * *Acceptance Criteria*: `/_framework/icudt_*.dat` answers **200** `application/octet-stream` without a credential;
    every extension present in the bundle answers 200; the shell and its framework script still answer 200; the smoke
    test proves one framework script the shell itself references.
  * *Status*: `DONE`
  * *Evidence*: `UsePiqClientBundle` + `BundleContentTypeProvider`; `Program.cs` registers the bundle **before**
    `UseRouting`. Probes against the running container: `.dat` **200** (`application/octet-stream`), `.wasm` **200**
    (`application/wasm`), `.js` **200**, `.css`, `.json`, `.html`, `.png`, `.br`, `.gz` all **200** — one file per
    extension found in the bundle. **8 integration facts** in the client-hosting suite (2 new for the asset layer);
    the `WAVE-3.6` smoke test's first-framework-script claim is **200** (`_framework/dotnet.u8kqw8bbfh.js`, read from
    the served shell).
* `WI-0168` | `P3` | **An unmatched asset path answers 401, not 404** — closed here with its fix
  * *Description*: see `§ WAVE-3.5` — logged at the close after being found while checking the served client.
  * *Status*: `DONE` (evidence under `§ WAVE-3.5` and in the `WAVE-3.6` validation section)

---
### WAVE-3.7: Light Theme by Default (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.7` — single wave, opened 2026-11-26 by `DEC-127` on the human lead's
direction: *offer a light theme in addition to the dark theme, and make the light theme the default*
*Focus*: the client shipped **one** palette. This wave makes the palette a **contract of variables with two values**,
puts light first, and gives the analyst a toggle that is remembered — without a package, a second stylesheet or a CDN.
**It changes presentation only: no route, migration, package or recorded number.**
*Wave Status*: `DONE` — `WI-0171`, `WI-0172` complete and validated (see `docs/validation/validation-index.md`
§ `WAVE-3.7`); closure record `docs/handoff/Wave-3-7.md`.

**This is a presentation follow-up, not a predictive one.** The row targets `EPIC-111` (the client shell) and is
sequenced as `WAVE-3.7` only because the session sequence continues there; the predictive roadmap (`EPIC-301`…
`EPIC-303`) is untouched and `Programme-Close.md`'s deferral register is unchanged.

**The shape (`DEC-127`).** Light is the default in `:root`, with `color-scheme: light` and a light `theme-color`; dark
is the same token set under `html[data-theme="dark"]`. A toggle in the top app bar names the theme it switches **to**,
the choice is remembered per browser in `localStorage` (`piq-theme` — a display preference, not a credential), and an
inline script in `index.html` applies it **before the stylesheet paints** so a reload does not flash. `js/piq-theme.js`
owns the attribute and announces every change with one document event; the two JavaScript engines follow it.

#### EPIC-111: One palette, two values

* `WI-0171` | `P1` | **The light palette, the dark palette and the default**
  * *Description*: every colour the client uses becomes a token defined in both palettes — the `:root` block is the
    light default and `html[data-theme="dark"]` repeats the same colour tokens with the palette the platform shipped.
    The handful of literals in `app.css` (code chrome, hover tints, shadows, the error banner, the on-accent text) are
    tokenised so no rule keeps a colour from one theme. `index.html` defaults to light and applies a stored choice
    before the first paint; the top app bar carries the toggle; `js/piq-theme.js` owns `data-theme`, the storage key and
    the `piq-theme-changed` event.
  * *Acceptance Criteria*: the shell is light with no script and with empty storage; a stored `dark` is applied before
    the stylesheet parses; the toggle switches, persists and updates `theme-color`; both palettes define the **same**
    colour tokens and no token refers to itself; no package is added. Pinned by `PiqThemeContractTests`
    (**5 unit facts**).
  * *Status*: `DONE`
* `WI-0172` | `P2` | **The chart engines follow the theme**
  * *Description*: the price chart (TradingView Lightweight Charts) and the diagram engine (Mermaid) each carried a
    private dark palette in JavaScript. The price chart now reads `--piq-chart-*`, `--piq-healthy` and `--piq-critical`
    at render and repaints its chart, candles, line and volume bars on `piq-theme-changed`; the diagram engine chooses
    `dark` or `default` from the document attribute, re-initialises and repaints every diagram already on the page from
    its stored source, keeping its zoom.
  * *Acceptance Criteria*: neither module contains a hard-coded palette or writes `data-theme`; both listen for the
    event; the price-chart disposal removes its listener; the diagram repaint keeps the scale. Pinned by
    `PiqThemeContractTests` and the existing interop contract tests (unchanged surface: four exports each).
  * *Status*: `DONE`

#### Discovered (`PROPOSED`)

* `WI-0170` | `P3` | **The ApexCharts and Plotly panels in dark mode**
  * *Description*: `PiqReturnAttribution` (ApexCharts) and `PiqRiskSurfaces` (Plotly) draw with their libraries' default
    palettes, which are light. That was already true before this wave and is unchanged by it: the panels are correct in
    the new light default and keep their old look in dark. Making them theme-aware needs each component to read the
    palette and re-render on `piq-theme-changed` (Apex `theme.mode`, Plotly `layout.template`), which is its own item
    because it touches three Plotly figures and a re-render path, not a stylesheet.
  * *Status*: `DONE` (WAVE-3.11, 2026-11-28)
  * *Evidence*: the palette is the stylesheet's (`DEC-127`): `js/piq-chart-theme.js` reads `--piq-chart-text`, `--piq-chart-grid`, `--piq-chart-axis`, `--piq-chart-line`, `--piq-surface`, `--piq-border` and `--piq-text`, and tells .NET over the existing `piq-theme-changed` event; `PiqChartTheme` (scoped) holds the palette and raises `Changed`; `PiqReturnAttribution` builds `ApexChartOptions` (theme mode, chart fore-colour, grid, axis, labels, tooltip, legend, data labels) and `PiqRiskSurfaces` builds three Plotly `Layout`s (transparent paper/plot, font, axis grid/line/tick) from it. `PiqChartPalette.Light` is the `:root` palette verbatim and fills any blank read. A theme change recreates each library chart through a palette key, because neither library repaints from a changed options object alone. **7 unit facts** in `PiqChartThemeContractTests` (fallback equals the stylesheet, both palettes define every token the module reads, blank/partial reads, module owns no colour and announces, neither component carries a literal colour, one registration). **Render evidence**: in light the Apex labels are `rgb(91, 103, 115)` and the grid `rgba(91, 103, 115, 0.16)`; in dark `rgb(148, 163, 184)` and `rgba(148, 163, 184, 0.12)`; a toggle moves both panels to the other palette (Apex `rgb(148, 163, 184)` ↔ `rgb(91, 103, 115)`, Plotly the same) — `pwsh -File tools/Invoke-ClientRenderCheck.ps1 [-Theme dark]`.

---
### WAVE-3.8: The Session Lasts (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.8` — single wave, opened 2026-11-28 by `DEC-128` on the human lead's report
and direction: the session should survive a refresh and expire after about a month, not every time
*Focus*: the client kept both tokens **in memory only** and the platform issued a **60-minute** token, so a refresh signed
the analyst out by design and an unrefreshed tab went stale within the hour. This wave makes the **development** session
durable for thirty days, validates a restored session before trusting it, and removes a developer note from the
navigation drawer. **No route, migration, package or recorded number changes.**
*Wave Status*: `DONE` — `WI-0173`, `WI-0174` complete and validated (see `docs/validation/validation-index.md`
§ `WAVE-3.8`); closure record `docs/handoff/Wave-3-8.md`.

**The report, and what was verified first.** The lead reported that `admin` would not sign in and that the session was
not kept. The identities were checked against the running API before any change: `analyst`, `pm` and `admin` all answer
**200** at `POST /api/security/development-token`, `admin` returns all eleven capabilities, and `/api/security/me` with
that token answers **200**. The credentials handed over are valid; no identity-list defect exists in this repository. The
"not kept" half was real and is what this wave fixes.

#### EPIC-111: A session that lasts a working month

* `WI-0173` | `P1` | **The session survives a refresh for thirty days**
  * *Description*: `Authentication:LocalDevelopment:TokenLifetimeMinutes` becomes **43200** so the dev token lives thirty
    days; the client stores one record (`PiqStoredSession`) in `localStorage` under `piq-session` — both tokens, display
    name, capabilities and the expiry the platform reported — restores it on load, validates it once against
    `/api/security/me`, and clears it on an HTTP refusal, on expiry, on sign-out or when the record cannot be parsed. A
    server that cannot be reached keeps the session; a restart is not a refusal.
  * *Acceptance Criteria*: the issued lifetime is **2592000** seconds; a refresh restores the session; an expired or
    half-written record is refused and removed; a refused session is cleared and the sign-in page appears; signing out
    removes the record. Pinned by `PiqSessionContractTests` (**5 unit facts**) and the deployment check's lifetime claim.
  * *Status*: `DONE`
* `WI-0174` | `P2` | **The developer note leaves the navigation drawer**
  * *Description*: the drawer carried a release note ("All four analyst workbenches are live…"), which the lead asked to
    remove if it is not needed. It is a developer note, not a reading aid: the links name themselves, and the drawer is
    the first thing on screen. Removed with its now-unused `.piq-nav-note` rule.
  * *Acceptance Criteria*: the drawer renders only the navigation links and the note's rule is gone from the stylesheet;
    no other screen loses content.
  * *Status*: `DONE`

---
### WAVE-3.9: The Banner Tells the Truth (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.9` — single wave, opened 2026-11-28 on the human lead's report that a sign-in
as `admin` was not recognised and the top banner stayed on "Not signed in", with no error shown
*Focus*: a sign-in that succeeds but leaves the shell claiming otherwise is a defect in the shell, not in the
credentials. The banner displayed the session without subscribing to it, so the navigation a successful sign-in performs
replaced the page and left the banner showing what it first rendered. This wave subscribes the banner and removes the
duplicate sign-in entry from the navigation drawer. **No route, migration, package or recorded number changes.**
*Wave Status*: `DONE` — `WI-0176`, `WI-0177` complete and validated (see `docs/validation/validation-index.md`
§ `WAVE-3.9`); closure record `docs/handoff/Wave-3-9.md`.

**What the report actually was.** The lead signed in as `admin`, saw no error, and the banner still read "Not signed
in". The API was not at fault: the exact strings authenticate — 200 with all eleven capabilities, and `/api/security/me`
accepts the token — which `WAVE-3.8` verified. The banner is part of `PiqMainLayout`, which **survives** the navigation
`SignIn.razor` performs, and the layout subscribed only to the drawer's state. Nothing told the banner the session had
changed, so it kept its first render; the session really was signed in, and pages that read the credentials at render
showed data. The lesson is the one this repository keeps relearning: a display is a subscription, not a snapshot.

#### EPIC-111: What the analyst sees matches what the session is

* `WI-0176` | `P1` | **The banner repaints when the session changes**
  * *Description*: `PiqTopAppBar` subscribes to `PiqSessionState.Changed` in `OnInitialized`, re-renders through
    `InvokeAsync(StateHasChanged)`, and unsubscribes in `Dispose` (the shell owns the component for the life of the app,
    but a subscription without a disposal is the defect the drawer's own comment warns about).
  * *Acceptance Criteria*: signing in turns the banner into "Signed in as …" and shows **Sign out** without a page
    reload; signing out returns both to their initial state; the component is `IDisposable` and removes its handler.
    Pinned by `PiqSessionContractTests` (**3 new facts**: the session raises `Changed` on remember and forget, the banner
    subscribes and disposes, the drawer no longer links to sign-in).
  * *Status*: `DONE`
* `WI-0177` | `P3` | **The drawer drops the sign-in link**
  * *Description*: the banner already carries Sign in / Sign out, so the menu entry is the same action twice. Removed
    from `PiqNavDrawer.razor`; the menu keeps Opportunities, the two workbenches and the component gallery.
  * *Acceptance Criteria*: no `href="signin"` in the drawer; sign-in is reachable from the banner and from a direct URL.
  * *Status*: `DONE`

---
### WAVE-3.10: The Detail Page and the Diagnostics Panel (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.10` — single wave, opened 2026-11-28 on the human lead's report that clicking
`SMOKE-ZZ` answered "The platform's answer was not JSON this client understands (… Path: $.industry …)", with a direction
to surface all telemetry and diagnostics in an expandable panel that stays collapsed until an issue is found
*Focus*: the detail read bound the **detail envelope** as a summary and failed on its `industry` object; the failure had
no place to be seen. This wave fixes the binding and gives every failure a home: one sink, one panel, collapsed until it
matters. **No route, migration or package changes.**
*Wave Status*: `DONE` — `WI-0178`, `WI-0179` complete and validated (see `docs/validation/validation-index.md`
§ `WAVE-3.10`); closure record `docs/handoff/Wave-3-10.md`.

**The click, explained.** `GET /api/opportunities/{id}` answers a **detail envelope** — `summary`, `company`, `industry`
(an object), `metrics`, `market`, `recentFinancials` — and the client deserialized that envelope as an
`OpportunitySummary`, whose `industry` is a string. The object could not become a string, so the serializer refused and
the page showed the message instead of the opportunity. The read now deserializes `OpportunityDetail` (which declares
the `summary` block and lets the serializer ignore the rest) and hands the page the summary.

#### EPIC-111: What failed is visible where it failed

* `WI-0178` | `P1` | **The detail read binds the envelope it is answered with**
  * *Description*: `OpportunityDetail(OpportunitySummary Summary)` mirrors the block the page renders; `GetOpportunityAsync`
    reads that type and returns `body.Summary`, keeping the method's signature and every page unchanged.
  * *Acceptance Criteria*: the real detail payload binds (`symbol`, `industry`, `sector` from `summary`); binding it as
    a summary still throws, so the defect stays named; the four pages that read it compile and behave as before.
    Pinned by `PiqDiagnosticsTests` (**2 facts**).
  * *Status*: `DONE`
* `WI-0179` | `P1` | **A diagnostics sink and a panel that stays collapsed until something is wrong**
  * *Description*: `PiqDiagnostics` (bounded at 200, newest first, severity/source/message/detail, error and warning
    counters, `Changed`) is fed by every failed API call at `PiqApiClient.SendAsync` and by the browser's `error` and
    `unhandledrejection` events through `piq-diagnostics.js`. `PiqDiagnosticsPanel` renders a thin bar with a severity
    dot and the counts, expands itself when the issue count grows, and offers *Copy* and *Clear*.
  * *Acceptance Criteria*: a failed call appears without a reload; the panel is collapsed on a quiet page and opens on a
    new warning or error; the list is newest-first and bounded; *Copy* yields one line per entry with its detail;
    *Clear* empties the sink. Pinned by `PiqDiagnosticsTests` (**4 facts**) and the deployment check's asset claim.
  * *Status*: `DONE`

---
### WAVE-3.11: The Client Proves It Paints (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.11` — single wave, opened 2026-11-28 by `DEC-130` on the human lead's
selection of the UI session's scope: the render evidence, the two library panels, and the component-system decision
*Focus*: the client's presentation has been claimed, never observed — every visual wave so far rests on a build, a unit
fact or an HTTP status, because `DEC-091` refuses a render claim without evidence and the gate has no browser. This wave
first builds the instrument that turns "the page paints" into a recorded observation (`DEC-131`), then uses it to prove
the smallest real visual defect — the ApexCharts and Plotly panels that keep their light palettes in dark mode
(`WI-0170`) — and records whether hand-written components are the delivery standard (`WI-0114`). **No route, migration,
package reference under `src/` or recorded number changes.**
*Wave Status*: `DONE` — `WI-0096`, `WI-0170`, `WI-0114` and the discovery `WI-0180` complete and validated 2026-11-28
(validation: `docs/validation/validation-index.md` § `WAVE-3.11`; closure record: `docs/handoff/Wave-3-11.md`).
Release **0 warnings / 0 errors**; unit **669 passed / 0 failed** (662 + **7** new facts); integration **154 passed /
0 failed**; render check **6 routes / 21 assertions** in each theme; image `piq/webapi:3.3.9`; seam **7 checks, exit 0**.

**Why this wave exists.** The seed (`docs/handoff/UI-Session-Kickoff.md`) named ten open UI items and one that must be
decided before any of them: how rendering is proved. Every acceptance criterion that says "renders" — the detail page,
the diagnostics panel, the charts, the empty states — has so far been satisfied by reading source or by a `200`. That is
honest but weak: it cannot tell a bound payload from a blank one, and it cannot see the one defect the lead can see
(the two library panels staying light). `WI-0096` is therefore the wave's first item, and the two items after it are the
first claims the new instrument makes.

**The shape (`DEC-131`).** A package-free render check: `tools/Invoke-ClientRenderCheck.ps1` signs in the way the app
does, seeds the `piq-session` record (`DEC-128`), and `tools/client-render-check/check.mjs` drives the **installed**
Chrome over the DevTools protocol (Node built-ins only) to assert a named DOM fact and write a PNG per route. It is a
tool, not a bundle asset — nothing under `src/` or in the image references it — and a missing browser is a named absence
with a nonzero exit, never a pass.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0096` | `P3` | Prove the client renders, not only that it compiles (amended: the package-free harness) | `DONE` |
| `WI-0170` | `P3` | The ApexCharts and Plotly panels in dark mode | `DONE` |
| `WI-0114` | `P3` | Decide the component system, or record the hand-written arm as the standard | `DONE` |
| `WI-0180` | `P1` | The dashboard's attribution panel was bound to a literal string and could never draw | `DONE` |

**What the gate found before it proved anything (`WI-0180`).** The first run against the served bundle showed the
dashboard's attribution section printing the word *attributionProblem* where a panel should be: `Dashboard.razor` passed
`AttributionProblem="attributionProblem"` — a **string literal**, not the field — so the parameter was never null, the
absence paragraph always rendered, and `PiqReturnAttribution` never drew. It compiled, every unit fact passed, and the
page read plausibly; only a rendered page shows it. That is the case for the instrument in one defect.

**The evidence, as numbers.** `pwsh -File tools/Seed-RenderFixture.ps1` puts eight bars, one reconciling attribution and
six option contracts on the disposable fixture (fixture rows, not data); then `pwsh -File tools/Invoke-ClientRenderCheck.ps1`
and the same command with `-Theme dark` each render **6 routes** and hold **21 assertions**, printing the palette colour
each assertion read: the shell (signed in, panel quiet, drawer, top bar), the opportunity list (a recorded row, its
symbol), the component gallery, the detail page (the symbol, the panel, no issue), the dashboard (the Apex panel draws;
labels and grid are that theme's tokens; a toggle repaints them to the other theme's) and the risk surfaces (two Plotly
figures; labels are the token; a toggle repaints them). The PNGs land in `artifacts/render-check/<theme>/`, git-ignored,
regenerable by the recorded command.

**What this wave does not claim.** The gate is **not hermetic** — it needs an installed browser, and `DEC-131` says so;
the PNGs are not committed, the command is the evidence; the fixture rows are not investment data (`DEC-118`); and no
component-test package was procured, because the lead chose the package-free arm.

**Where the item blocks are.** The three older items were first written by earlier waves — `WI-0096` under `WAVE-1.6`'s
discoveries, `WI-0170` under `WAVE-3.7`'s, `WI-0114` under `WAVE-1.20`'s. This session amended their acceptance criteria,
status and evidence **in place** rather than copying them into this section: one item, one block (`AGENTS.md` §2.5).
`WI-0096`'s acceptance criteria were amended because `DEC-131` changes the evidence route the original text assumed (a
component-test package), not the requirement. `WI-0180` is recorded here because this wave is where it was found.

#### Discovered by the gate, fixed in this wave

* `WI-0180` | `P1` | **The dashboard's return-attribution panel was bound to a literal string and could never draw**
  * *Description*: `Dashboard.razor` passed `AttributionProblem="attributionProblem"` — a string literal, not the field —
    to `PiqPriceChart`. The parameter was therefore always non-null, the absence paragraph always rendered the literal,
    and the ApexCharts panel behind it never did. It compiled, the suite passed, and the page looked plausible; the first
    run of the render check (`WI-0096`) against the served bundle is what showed it.
  * *Acceptance Criteria*: the page binds the field; the Apex panel draws when an attribution is recorded; the absence
    paragraph names the real reason when it is not; the render check asserts the panel exists and that its colours are
    the palette's.
  * *Status*: `DONE`
  * *Evidence*: `AttributionProblem="@attributionProblem"` in `Dashboard.razor`; the check's dashboard route asserts
    `.apexcharts-canvas` **1**, the label fill and grid stroke in both themes, and that a toggle repaints the labels from
    `rgb(148, 163, 184)` (dark) to `rgb(91, 103, 115)` (light) — so the panel that used to be unreachable is now drawn
    and follows the theme.

### WAVE-3.12: The Diagnostics Panel Belongs to the Page (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.12` — single wave, opened 2026-11-29 by `DEC-133` on the human lead's
direction: the diagnostics panel must not float at the bottom or the right, and there must be an expandable panel the
reader can expand or collapse as needed
*Focus*: `DEC-129` gave failures a home, but the home was an overlay — `position: fixed` in the bottom-right corner,
`min(48rem, 96vw)` wide, stacked above the page. It covers the surface it explains and never joins the reading column.
This wave moves it into the shell's content column, below the page, and keeps it reader-controlled. **No route, package,
recorded number or schema change.**
*Wave Status*: `DONE` — `WI-0181` complete and validated 2026-11-29 (and `WI-0182`, logged here as `PROPOSED`, was **closed by `WI-0193`** in `WAVE-3.19`: `DEC-144`) (validation: `docs/validation/validation-index.md` § `WAVE-3.12`; closure record: `docs/handoff/Wave-3-12.md`); `WI-0182` (an analyst adds an opportunity) is logged `PROPOSED`. Release **0 warnings / 0 errors**; unit **670 passed / 0 failed**; integration **154 passed / 0 failed**; render check **6 routes / 24 assertions** in each theme; image `piq/webapi:3.3.10`; seam **7 checks, exit 0**
from the same conversation.

**The panel the lead asked for (`DEC-133`).** Collapsed, it is a bar — severity dot, "Diagnostics", the counts, a chevron
— at the end of the reading column. Expanded, it lists the entries (newest first), or says that nothing has been
recorded, with *Copy* and *Clear*. It still opens itself when a new issue arrives (`DEC-129`); it no longer covers the
page, because it is part of it.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0181` | `P1` | The diagnostics panel sits in the page and the reader expands it | `DONE` |
| `WI-0182` | `P2` | An analyst adds an opportunity to investigate | `DONE` |

#### The panel

* `WI-0181` | `P1` | **The diagnostics panel sits in the page and the reader expands it**
  * *Description*: `PiqDiagnosticsPanel` is rendered by the shell but styled as a fixed bottom-right overlay, so it covers
    the chart or table it is reporting on and looks like a browser notification. It moves inside `main.piq-main`, below
    the page content, in normal flow and at the reading column's width; the bar is the collapsed state and the chevron
    expands it to the entries (or the empty state) and collapses it again.
  * *Acceptance Criteria*: the panel's computed `position` is `static` and its nearest `main.piq-main` ancestor is the
    page's; the collapsed bar is the default on a quiet page; pressing the chevron sets `aria-expanded="true"` and renders
    the entries or the empty state; pressing it again collapses the panel without a reload; it still expands itself when
    a new issue arrives; *Copy* and *Clear* remain available while expanded; no package and no new state.
  * *Status*: `DONE` (WAVE-3.12, 2026-11-29)
  * *Evidence*: `PiqMainLayout.razor` renders `<PiqDiagnosticsPanel />` inside `<main class="piq-main">`, below
    `<article class="piq-content">`; the `.piq-diagnostics` rule no longer carries `position`, `right`, `bottom`,
    `z-index` or a viewport width — it is a bordered surface at the reading column's width (`max-width: 78rem`) with its
    bar as the collapsed state. **1 unit fact** (`ThePanelIsPartOfThePageAndNotAFloatingOverlay`: the panel is inside
    `main`, and the rule has no fixed/absolute positioning and no stacking). **Render evidence**: the shell route asserts
    the computed `position` is **`static`** and the panel's nearest `main.piq-main` ancestor is the page's
    (`static|in-main`), then clicks the chevron and observes `aria-expanded="true"` with the entries or the empty state
    rendered (24 assertions per theme, both themes). The self-expansion on a new issue, the collapsed default, *Copy* and
    *Clear* are unchanged (`PiqDiagnosticsTests`, 7 facts).

#### Discovered by the question, not absorbed

* `WI-0182` | `P2` | **An analyst adds an opportunity to investigate**
  * *Description*: there is no way — in the client or over the API — to add an opportunity. `OpportunityEndpoints` is a
    read surface, and no scheduled job creates one either: `MarketDataIngestionJob` reads the symbols of **existing**
    canonical opportunities (`ITrackedOpportunityReader`, from `Opportunities`) and enriches them, so a symbol the store
    has no row for is never collected. The deployment store's only rows were written by a tool in SQL — the `SMOKE-ZZ`
    fixture (`DEC-118`). The client is read-only (`DEC-090`), so an onboarding form would be the first client write path
    and needs the same decision `WI-0112` needs (a route or a gateway, the capability it requires, the audit row it
    writes, the application-credential story `WI-0097` records as missing).
  * *Acceptance Criteria*: a recorded decision picks the shape (an authenticated onboarding route that records the
    symbol and starts the provider read, or a symbol subscription the connector scheduler owns) and names the capability,
    the audit row and the duplicate-symbol behaviour; the analyst can name a symbol and see it appear in the list with
    the reads the platform actually recorded, or see a refusal that says why; no secret is compiled into the bundle; the
    read-only posture of `DEC-090` is amended for this one write, with the amendment recorded.
  * *Plan (proposed 2026-11-29, awaiting the Level-1 decision)*:
    1. **Decide** the write path and its capability. `POST /api/opportunities` guarded by `Opportunity.Update` (which
       `pm` already holds), body `{ symbol, name? }`; the audit row names the actor and the symbol; a duplicate answers
       `409` with the existing identifier; an instrument the provider cannot resolve answers `422` with its reason.
    2. **Onboard** through one application service: resolve the instrument via the market-data connector, then write the
       canonical rows (opportunity, security identity, company and industry profile, metrics) in one transaction. The
       ingestion jobs then keep it current, because they read the tracked symbols — no new scheduler work.
    3. **Expose** one write in the client: an **Add opportunity** form on the opportunities list (symbol, optional name),
       with `409`/`422`/`403` shown as refusals and the list refreshed from the server; `DEC-090` is amended for exactly
       this write, and the production credential gap (`WI-0097`) is named rather than papered over.
    4. **Prove** it: unit facts for the request shape and the duplicate rule; integration facts for `201`/`409`/`422`/
       `403`/`401` against the real store; a client wire fact; and a render-check route that adds a disposable symbol and
       finds its row in the list.
  * *Status*: `DONE` (closed by `WAVE-3.19` — `WI-0193`, `DEC-144`: the route, the form, the refusals and the one-write
    amendment are its acceptance criteria; host evidence is `MSFT` created with 63 sessions)
  * *Evidence*: `POST /api/opportunities` (`Opportunity.Update`) with the create-on-resolve ingestion path, the **Track a
    new opportunity** form, and the refusals `409`/`400`/`403`/`401`/`503`/`422`. The plan's shape was followed except
    that the canonical rows are written by `ICanonicalIngestionService` (the single write path), not a new repository —
    see `DEC-144`.

### WAVE-3.13: The Docked Panel and the Settings Modal (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.13` — single wave, opened 2026-11-29 by `DEC-134` and `DEC-135` on the human
lead's two directions: the diagnostics panel must **fully dock** at the bottom of the main window (it still floated a
little), and the settings/configuration/options must sit at the **bottom of the left drawer** and open a **modal**
*Focus*: `DEC-133` put the panel in the flow but kept the card — a margin, rounded corners, a maximum width — so it still
read as floating above the bottom edge. This wave docks it: the main panel becomes a scrolling content area with the
panel attached to its bottom edge, full width and flush. It also gives the shell the settings surface the lead asked
for: a Settings entry pinned to the bottom of the drawer, opening a modal whose only preference is the theme (the
existing `piq-theme` key), beside the session's facts and the client's origin and version. **No route, package, new
storage key or schema change.**
*Wave Status*: `DONE` — `WI-0183` and `WI-0184` complete and validated 2026-11-29 (validation:
`docs/validation/validation-index.md` § `WAVE-3.13`; closure record: `docs/handoff/Wave-3-13.md`). Release **0 warnings /
0 errors**; unit **672 passed / 0 failed**; integration **154 passed / 0 failed**; render check **7 routes / 31
assertions** in each theme; image `piq/webapi:3.3.11`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0183` | `P2` | The diagnostics panel docks to the bottom edge of the main panel | `DONE` |
| `WI-0184` | `P1` | Settings at the bottom of the drawer, in a modal | `DONE` |

#### The dock (`DEC-134`)

* `WI-0183` | `P2` | **The diagnostics panel docks to the bottom edge of the main panel**
  * *Description*: the panel is the last child of `main.piq-main`; the page moves into a scrolling `.piq-main-scroll`
    above it. The panel spans the column, has no margin, no rounded corners and a single top border, and its bottom edge
    is the main panel's bottom edge — so the collapsed bar is always at the bottom of the window, and an expanded panel
    grows upward while the content scrolls.
  * *Acceptance Criteria*: the panel's bottom edge equals the main panel's (within a pixel) and its width equals the main
    panel's; it is not `fixed` or `absolute`; the collapsed bar is the default; expanding grows it upward without moving
    its bottom edge; the page scrolls above it and its last line is reachable; no package and no new state.
  * *Status*: `DONE` (WAVE-3.13, 2026-11-29)
  * *Evidence*: `main.piq-main` is a two-row column: `.piq-main-scroll` (the page, `overflow-y: auto`) and then
    `<PiqDiagnosticsPanel />`; `PiqMainLayout.razor.css` sets the shell to viewport height and moves the page's padding to
    the scroll area. The `.piq-diagnostics` rule is `flex: 0 0 auto`, `border-top: 1px solid var(--piq-border)`,
    `border-radius: 0`, and carries **no margin and no position** — a dock, not a card. **Render evidence** (both
    themes): the shell route computes the panel's bottom edge and width against `main.piq-main` and asserts the literal
    **`docked|full|static`**; the expand/collapse assertions still hold on the docked panel. **1 unit fact**
    (`TheDiagnosticsPanelIsDockedToTheBottomEdgeOfTheMainColumn`: the panel is the column's last row, and the rule has no
    margin or position).

#### The settings modal (`DEC-135`)

* `WI-0184` | `P1` | **Settings at the bottom of the drawer, in a modal**
  * *Description*: the drawer gains a Settings entry pinned to its bottom, separated from the four pages; it opens a
    modal over the page with Appearance (Light/Dark), Session (principal, capabilities, expiry, Sign out or Sign in) and
    About (API origin, client version). The dialog is `role="dialog"`/`aria-modal`, dismissible by Escape, backdrop and
    Close, and moves focus into itself. It introduces no package, no route and no second storage key; it states that host
    configuration is not edited here.
  * *Acceptance Criteria*: the drawer entry sits at the bottom of the navigation list; opening it renders the modal with
    its three sections; choosing Dark sets `html[data-theme="dark"]` and the top bar's label follows; Escape, the backdrop
    and Close all dismiss it; Sign out clears the session and returns to the list; the only storage key touched is
    `piq-theme`; no package, route or new state container.
  * *Status*: `DONE` (WAVE-3.13, 2026-11-29)
  * *Evidence*: `PiqNavDrawer.razor` renders a **Settings** action as the drawer's last entry — since `WI-0185` the
    bottom group is pinned by the Diagnostics entry above it — that raises `OnOpenSettings`; `PiqMainLayout` owns the open
    flag and renders `PiqSettingsDialog`, a `role="dialog"`/`aria-modal="true"` overlay dismissed by Escape, the backdrop
    and Close, with focus moved into it.
    Sections: **Appearance** (Light/Dark through the existing `piq-theme` key), **Session** (principal, capabilities,
    expiry, Sign out / Sign in), **About** (API origin, client version) and the sentence that host configuration is not
    edited here. `PiqTopAppBar` subscribes to the one theme service, so a change made in the modal relabels the bar and
    repaints the charts. **Render evidence** (both themes): the settings route asserts the drawer entry, the modal, the
    three sections and a theme change made inside the modal (`html[data-theme]` flips to the other palette), then restores
    and closes. **1 unit fact** (`SettingsLiveAtTheBottomOfTheDrawerAndOpenAModal`).

### WAVE-3.14: Finding the Diagnostics Panel, and One Theme Control (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.14` — single wave, opened 2026-11-29 by `DEC-136` and `DEC-137` on the human
lead's two directions: the "Dark theme" button on the top banner is no longer needed now that Settings carries the
theme, and the diagnostics docked panel could not be found
*Focus*: the panel was delivered and measured correct — a 38-pixel bar flush with the bottom edge, hit-testable — but a
strip at the extreme bottom of the window reads as a status line, and nothing else in the shell pointed at it. This wave
makes it **addressable** (a Diagnostics entry in the drawer, above Settings, with an issue count), **labelled** (Show /
Hide beside the chevron) and **single-state** (`PiqDiagnosticsView`, so the bar, the drawer and the auto-expand rule
cannot disagree). It also removes the top bar's theme button, leaving one control for one preference. **No route,
package, storage key or schema change.**
*Wave Status*: `DONE` — `WI-0185` and `WI-0186` complete and validated 2026-11-29 (validation: `docs/validation/validation-index.md` § `WAVE-3.14`; closure record: `docs/handoff/Wave-3-14.md`). Release **0 warnings / 0 errors**; unit **674 passed / 0 failed**; integration **154 passed / 0 failed**; render check **8 routes / 37 assertions** in each theme; image `piq/webapi:3.3.12`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0185` | `P1` | The diagnostics panel is reachable from the drawer, and says how to open it | `DONE` |
| `WI-0186` | `P3` | The theme control lives only in Settings | `DONE` |

#### Finding the panel (`DEC-137`)

* `WI-0185` | `P1` | **The diagnostics panel is reachable from the drawer, and says how to open it**
  * *Description*: the docked panel is correct but was not discoverable. The drawer gains a Diagnostics entry immediately
    above Settings, with an issue count when there is one; activating it expands the panel. The collapsed bar gains a
    **Show** / **Hide** word beside its chevron. The expanded state moves from the panel's private field into one scoped
    `PiqDiagnosticsView` that the bar, the drawer and the auto-expand rule share.
  * *Acceptance Criteria*: the drawer shows Diagnostics above Settings; activating it expands the docked panel without
    navigating; the bar reads Show when collapsed and Hide when expanded; the panel's own chevron and the drawer agree
    (one state, no drift); a new issue still expands the panel; no new storage key and no package.
  * *Status*: `DONE` (WAVE-3.14, 2026-11-29)
  * *Evidence*: `PiqNavDrawer` renders a **Diagnostics** action immediately above Settings, with a count badge while
    `PiqDiagnostics.HasIssues`; activating it calls `PiqDiagnosticsView.Expand()`. The panel reads `View.IsExpanded`
    instead of a private field (the field is gone), subscribes to `View.Changed` and disposes it, and its bar now reads
    **Show** / **Hide** beside the chevron. `PiqDiagnosticsView` is registered scoped in `Program.cs`; the auto-expand
    rule calls `View.Expand()`, so the bar, the drawer and the rule share one state. **Render evidence** (both themes):
    the diagnostics route finds the drawer entry, opens the panel from it, observes `aria-expanded="true"`, the
    entries/empty state and the bar's **Hide**, then collapses. **2 unit facts** (`TheDiagnosticsPanelIsReachableFromTheDrawerAndSharesOneState`,
    and the updated collapsible-panel fact).

#### One theme control (`DEC-136`)

* `WI-0186` | `P3` | **The theme control lives only in Settings**
  * *Description*: the top bar's "Dark theme" button duplicates the Settings modal's Appearance choice. The button, its
    module import and its theme subscription are removed; the bar keeps navigation, brand, session, Sign in/out and the
    agent drawer. `DEC-127`'s palette, default and storage key are untouched.
  * *Acceptance Criteria*: the top bar renders no theme control (no "Dark theme"/"Light theme" text); the Settings modal
    still switches the theme and the charts still repaint; the bar no longer depends on the theme service; no package or
    storage change.
  * *Status*: `DONE` (WAVE-3.14, 2026-11-29)
  * *Evidence*: `PiqTopAppBar.razor` no longer imports `piq-theme.js`, holds no theme field, injects no `PiqChartTheme`
    and has no toggle; `DEC-127` is amended on its status line. The settings route still changes the theme
    (`html[data-theme]` flips) and the chart routes still repaint (Apex/Plotly assertions unchanged). **Render evidence**:
    the shell route asserts that the top bar's text matches `/theme/i` is `false`. **1 unit fact**
    (`TheTopBarNoLongerCarriesAThemeControl`).

### WAVE-3.15: The Right Dock, the User Menu, and a Scoped Agent Control (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.15` — single wave, opened 2026-11-29 by `DEC-138`, `DEC-139` and `DEC-140` on
the human lead's three directions: dock the diagnostics panel to the **right side of the window** and take it out of the
drawer; put a **user button at the far right** of the top banner with sign-in/out inside it and the account as one short
word; and keep the agent-reasoning control to the areas it applies to
*Focus*: the panel has been moved twice and asked for on the right three times — this wave ends the movement: a
full-height rail flush with the window's right edge, permanently present, expanding to the entries beside the page. The
banner loses its sentence and its permanent Sign out in favour of one compact user menu, and the agent button stops
offering to reason about nothing. **No route, package, storage key or schema change.**
*Wave Status*: `DONE` — `WI-0187`, `WI-0188` and `WI-0189` complete and validated 2026-11-29 (validation: `docs/validation/validation-index.md` § `WAVE-3.15`; closure record: `docs/handoff/Wave-3-15.md`). Release **0 warnings / 0 errors**; unit **682 passed / 0 failed**; integration **154 passed / 0 failed**; render check **8 routes / 39 assertions** in each theme; image `piq/webapi:3.3.13`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0187` | `P1` | The diagnostics panel docks to the right edge of the window, and leaves the drawer | `DONE` |
| `WI-0188` | `P1` | The top bar ends in a compact user menu with a one-word account | `DONE` |
| `WI-0189` | `P3` | The agent-reasoning control follows the selection | `DONE` |

#### The right dock (`DEC-138`)

* `WI-0187` | `P1` | **The diagnostics panel docks to the right edge of the window, and leaves the drawer**
  * *Description*: `main.piq-main` becomes a row — the scrolling page left, the panel right, full height, flush with the
    window edge. Collapsed it is a `2.75rem` rail with the severity dot, a vertical Diagnostics label, the counts and a
    chevron; expanded it is a `min(24rem, 40vw)` panel with its header, Copy/Clear and the entries or the empty state.
    The drawer's Diagnostics entry is removed; Settings stays.
  * *Acceptance Criteria*: the panel's right edge equals the main area's right edge and its height equals it (within a
    pixel); it is `static`; collapsed it is a rail, expanded a panel, and the rail opens it; the page keeps its own scroll;
    the drawer has no Diagnostics entry; no package and no new storage key.
  * *Status*: `DONE` (WAVE-3.15, 2026-11-29)
  * *Evidence*: `main.piq-main` is a row (`.piq-main-scroll` then `<PiqDiagnosticsPanel />`); `.piq-diagnostics` is a
    full-height flex column, `width: 2.75rem`, `border-left`, `flex: 0 0 auto`, no margin and no `position`; expanded it is
    `min(24rem, 40vw)`. The collapsed state renders `.piq-diagnostics-rail` (dot, vertical label, counts, chevron); the
    open state renders the header with Hide, Copy and Clear and the scrollable list. The drawer carries no Diagnostics
    entry and no `PiqDiagnosticsView` reference. **Render evidence** (both themes): the shell route asserts the literal
    **`right|full-height|static`** — the panel's right edge and top/bottom match the main area's within a pixel — and that
    the drawer has no diagnostics entry; the diagnostics route opens the panel from the rail and asserts `aria-expanded`,
    the entries/empty state and Hide. **2 unit facts**
    (`TheDiagnosticsPanelIsDockedToTheRightEdgeAndNotInTheDrawer`, `TheDiagnosticsPanelHasARailAndOneSharedState`).

#### The user menu (`DEC-139`)

* `WI-0188` | `P1` | **The top bar ends in a compact user menu with a one-word account**
  * *Description*: the far-right control is a user button labelled with one short word (`Development Analyst` → Analyst,
    `Development PM` → PM, `Development Admin` → Admin, a person's name → its first word). Its menu carries the full name,
    the capability count and **Sign out**; signed out it is a Sign in link. The "Signed in as …" sentence and the
    permanent Sign out button leave the bar.
  * *Acceptance Criteria*: the button is the bar's last element and shows one word; the menu opens on click, closes on
    Escape, on a click outside and on sign-out, and moves focus into itself; the full name is visible inside the menu;
    signed out it offers Sign in; no package and no new storage key.
  * *Status*: `DONE` (WAVE-3.15, 2026-11-29)
  * *Evidence*: `PiqDisplayName.Short` (in `PIQ.Client.Shared`) drops a leading `Development` and returns the first
    remaining word, falling back to `Account`; `PiqTopAppBar` renders the compact `piq-user-button` as its last element,
    with a `role="menu"` popover holding the full display name, the capability summary and Sign out, a transparent
    backdrop for the outside click, Escape handling and focus on open; signed out the control is a Sign in link. The old
    sentence and the permanent Sign out button are gone. **Render evidence**: the shell route reads the button's text as
    **Analyst**; the settings route still signs out through the modal (unchanged). **8 theory cases** in
    `PiqDisplayNameTests` and 1 fact in `PiqShellSurfacesTests`.

#### The agent control (`DEC-140`)

* `WI-0189` | `P3` | **The agent-reasoning control follows the selection**
  * *Description*: the agent button is enabled only when an opportunity is selected; with no selection it is disabled and
    its title says why. The session's `Changed` event already covers a selection, so the bar repaints with the pages.
  * *Acceptance Criteria*: on a page with no selection the button is disabled and carries the explanation; selecting an
    opportunity enables it; the drawer and its empty state are unchanged.
  * *Status*: `DONE` (WAVE-3.15, 2026-11-29)
  * *Evidence*: `PiqTopAppBar` renders the agent button with `disabled="@(Session.SelectedOpportunityId is null)"` and a
    title that says "Select an opportunity to ask for its reasoning" when nothing is selected; the session's `Changed`
    (raised on a selection) repaints the bar. **Render evidence**: the shell route asserts `button.disabled` is **true**
    on the list page with no selection; the drawer and its empty state are unchanged.

### WAVE-3.16: The Dock at the Window's Edge (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.16` — single wave, opened 2026-11-29 by `DEC-141` on the human lead's
direction, repeated: dock the expandable diagnostics panel to the **far right of the browser window**
*Focus*: `DEC-138` put the panel at the right edge of the main panel — the far right of the *page column*, below the
banner. The direction was the far right of the *window*. This wave makes it literal: a fixed, full-height rail flush with
the viewport's right edge, with the shell reserving its width so the banner, the drawer and the page end where the dock
begins. **No route, package, storage key or schema change.**
*Wave Status*: `DONE` — `WI-0190` complete and validated 2026-11-29 (validation: `docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-3-16.md`). Release **0 warnings / 0 errors**; unit **681 passed / 0 failed**; integration **154 passed / 0 failed**; render check **8 routes / 40 assertions** in each theme; image `piq/webapi:3.3.14`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0190` | `P1` | The diagnostics dock is fixed to the browser window's right edge | `DONE` |

#### The window-edge dock (`DEC-141`)

* `WI-0190` | `P1` | **The diagnostics dock is fixed to the browser window's right edge**
  * *Description*: the panel leaves the page column and becomes `position: fixed; top: 0; right: 0; bottom: 0` at
    `z-index: 25`, a `3rem` rail when closed and `min(22rem, 40vw)` when open. `.piq-shell` reserves the dock's width in
    `padding-right`, so the top bar and the page end at the rail and nothing is covered — the user menu included. The
    shell repaints when the dock opens or closes.
  * *Acceptance Criteria*: the panel's right edge equals `window.innerWidth`, its top is `0` and its bottom
    `window.innerHeight`, its computed position is `fixed`; the rail opens and closes the panel; the user menu is
    hit-testable at its centre (not covered); the shell's reserved width follows the state; no package and no new
    storage key.
  * *Status*: `DONE` (WAVE-3.16, 2026-11-29)
  * *Evidence*: `.piq-diagnostics` is `position: fixed; top: 0; right: 0; bottom: 0; z-index: 25`, `3rem` closed and
    `min(22rem, 40vw)` open, and the panel renders beside the workspace rather than inside `<main>`; `.piq-shell`
    reserves `padding-right: 3rem` (closed) and `min(22rem, 40vw)` (open) and repaints from `PiqDiagnosticsView.Changed`.
    **Render evidence** (both themes): the shell route asserts the literal **`window-right|window-height|fixed`** — the
    panel's right edge equals `window.innerWidth`, its top is `0` and its bottom `innerHeight`, its computed position is
    `fixed` — and that the user menu is hit-testable at its centre (not covered by the dock). The panel opens and closes
    from the rail. **1 unit fact** (`TheDiagnosticsPanelIsDockedToTheFarRightOfTheWindowAndNotInTheDrawer`).

### WAVE-3.17: The Dock Below the Banner, and Its Title (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.17` — single wave, opened 2026-11-29 by `DEC-142` on the human lead's
direction: keep the dock at the far right, start it **below the main banner**, title it **"Diagnostics" only**, and give
the button padding so the severity dot does not sit against the border
*Focus*: `DEC-141` anchored the dock to the window top, so the rail also ran beside the banner and the label carried the
counts under it. This wave moves the dock into the workspace (its top is the banner's bottom), leaves the title as the
single word, and opens the button's spacing. **No route, package, storage key or schema change.**
*Wave Status*: `DONE` — `WI-0191` complete and validated 2026-11-29 (validation: `docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-3-17.md`). Release **0 warnings / 0 errors**; unit **681 passed / 0 failed**; integration **154 passed / 0 failed**; render check **8 routes / 41 assertions** in each theme; image `piq/webapi:3.3.15`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0191` | `P2` | The dock starts below the banner, is titled Diagnostics, and clears its border | `DONE` |

#### The dock below the banner (`DEC-142`)

* `WI-0191` | `P2` | **The dock starts below the banner, is titled Diagnostics, and clears its border**
  * *Description*: the panel moves inside `.piq-workspace` (positioned relative) as `position: absolute; top: 0; right: 0;
    bottom: 0`, so its top is the banner's bottom and its right is the window's edge; `.piq-main` reserves the dock's width
    in `padding-right`. The rail's label is exactly "Diagnostics" (the counts leave the rail and become a status line when
    open), and the rail/header gain padding so the dot is clear of the border.
  * *Acceptance Criteria*: the panel's top equals the top bar's bottom, its right equals `window.innerWidth`, its bottom
    `innerHeight`, its computed position `absolute`; the rail's text is exactly **Diagnostics**; the dot is inset from the
    rail's edges by the padding; the page's content ends left of the dock; the rail still opens and closes the panel; no
    package and no new storage key.
  * *Status*: `DONE` (WAVE-3.17, 2026-11-29)
  * *Evidence*: the panel is inside `.piq-workspace` (which is `position: relative`) and is
    `position: absolute; top: 0; right: 0; bottom: 0`, so its top is the banner's bottom and its right is the window's
    edge; `.piq-main` reserves `padding-right: 3rem` closed and the shell's open class widens it to `min(22rem, 40vw)`.
    The rail renders only the dot, the single word **Diagnostics** (no counts) and the chevron, with `padding: 1.4rem
    0.6rem` and a `1.1rem` gap; the counts moved to a `.piq-diagnostics-status` line inside the open panel; the open
    header has `padding: 0.5rem 0.75rem`. **Render evidence** (both themes): the shell route asserts the literal
    **`window-right|below-banner|to-bottom|absolute`**, that the rail label's text is exactly **Diagnostics**, and that the
    page's scroll area ends left of the dock; the status line is asserted after expanding. **1 unit fact**
    (`TheDiagnosticsPanelIsDockedToTheFarRightOfTheWindowAndNotInTheDrawer`).

### WAVE-3.18: The Dock In the Layout (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.18` — single wave, opened 2026-11-29 by `DEC-143` on the human lead's
requirement: the panel must **not hide or overlap anything** and must sit **below the top banner**
*Focus*: `DEC-142` had anchored the dock absolutely and compensated with page padding, which is a reservation rather than
a layout. This wave makes it a **column of the workbench**: the workspace is a row of drawer, page and dock, so the page
reflows instead of being covered, and the dock cannot overlap anything by construction. **No route, package, storage key
or schema change.**
*Wave Status*: `DONE` — `WI-0192` complete and validated 2026-11-29 (validation: `docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-3-18.md`). Release **0 warnings / 0 errors**; unit **681 passed / 0 failed**; integration **154 passed / 0 failed**; render check **8 routes / 42 assertions** in each theme; image `piq/webapi:3.3.16`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0192` | `P1` | The diagnostics dock is an in-flow column and overlaps nothing | `DONE` |

#### The dock in the layout (`DEC-143`)

* `WI-0192` | `P1` | **The diagnostics dock is an in-flow column and overlaps nothing**
  * *Description*: `.piq-workspace` becomes a row of the drawer, the page and the dock; the dock is `flex: 0 0 auto`
    (`3rem` closed, `min(22rem, 40vw)` open, `border-left`) with no `position`, `z-index` or offsets. The page loses its
    `padding-right` reservation and the shell no longer tracks the dock's state; opening the dock reflows the row.
  * *Acceptance Criteria*: the panel's top equals the top bar's bottom, its right equals `window.innerWidth`, its bottom
    `innerHeight`, its computed position `static`; the page's scroll area ends left of the dock **closed and open**; the
    panel still opens and closes from the rail; no package and no new storage key.
  * *Status*: `DONE` (WAVE-3.18, 2026-11-29)
  * *Evidence*: `.piq-workspace` is the row of drawer, page and dock; `.piq-diagnostics` is `flex: 0 0 auto`,
    `3rem` closed and `min(22rem, 40vw)` open, with `border-left` and **no `position`, `z-index` or offsets**; `.piq-main`
    lost its `padding-right` reservation and the shell no longer tracks the dock's state — opening the dock reflows the
    row. **Render evidence** (both themes): the shell asserts the literal **`window-right|below-banner|to-bottom|static`**
    (right = `window.innerWidth`, top = the top bar's bottom, bottom = `innerHeight`, computed position `static`), that the
    page's scroll area ends left of the dock **closed and open** (the expand step returns `true|true`), and that the rail's
    label is exactly **Diagnostics**. **1 unit fact**
    (`TheDiagnosticsPanelIsDockedToTheFarRightOfTheWindowAndNotInTheDrawer`, updated to the in-flow column).

### WAVE-3.19: A Path to Track a Ticker (`EPIC-111`, `EPIC-105`)

*Session Context*: `Session: Stage-3-Wave-3.19` — single wave, opened 2026-11-29 by `DEC-144` on the human lead's report
that there is no clear path to onboard a symbol; and by the lead's request for a settings option that raises the
diagnostics trace level (`DEC-145`, proposed)
*Focus*: the API could read opportunities and nothing else, and the client could not write at all, so a ticker the
connectors had not already ingested could not be tracked. This wave adds the one onboarding route and the one client
write — through the existing single ingestion path, which creates the canonical opportunity when the identifier is empty
— and records the trace-level setting as its own proposed item. **No migration, no package.**
*Wave Status*: `DONE` — `WI-0193` complete and validated 2026-11-29 (validation: `docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-3-19.md`). Release **0 warnings / 0 errors**; unit **695 passed / 0 failed**; integration **158 passed / 0 failed**; render check **8 routes / 47 assertions** in each theme; image `piq/webapi:3.3.18`; seam **7 checks, exit 0**. `WI-0194` (the trace level) was proposed here and delivered by `WAVE-3.20` (`DEC-145`).

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0193` | `P1` | An analyst can track a ticker: the onboarding route and the one client write | `DONE` |
| `WI-0194` | `P2` | A trace level in Settings: failures, workflow or verbose | `DONE` |

#### Tracking a ticker (`DEC-144`)

* `WI-0193` | `P1` | **An analyst can track a ticker: the onboarding route and the one client write**
  * *Description*: `POST /api/opportunities` (§ `Opportunity.Update`) accepts `{ symbol }`, resolves the security identity
    through the configured market-data provider and hands it to `ICanonicalIngestionService` with an empty opportunity
    id — the mode in which ingestion creates the row — then makes a best-effort 90-day bar read. Duplicate → 409 with the
    existing id; malformed → 400; no provider → 503; provider refusal → 422. The client gains one write and an **Add
    opportunity** form on the opportunities page; `DEC-090` is amended for that write only.
  * *Acceptance Criteria*: a `pm` or `admin` can type a symbol and see it appear in the list; a duplicate names the
    existing opportunity; a refusal says why; the analyst is refused 403 and an anonymous caller 401; the actor is named
    in the ingestion provenance; the list and the detail page render the new row with the platform's own absences when a
    series was not recorded; no migration and no package.
  * *Status*: `DONE` (WAVE-3.19, 2026-11-29)
  * *Evidence*: `OpportunityOnboardingService` normalises the symbol, refuses a duplicate from
    `IOpportunityRepository.FindBySymbolAsync` before any provider call, resolves the identity through the configured
    `IMarketDataProvider` and hands the payload to `ICanonicalIngestionService` with `OpportunityId = Guid.Empty` — the
    documented create-on-resolve mode — with `JobId = "onboarding:{actor}"` as the provenance record of who asked. A
    best-effort 90-day `GetDailyBarsAsync` read follows against the new identifier; its failure is a stated note.
    `POST /api/opportunities` maps the outcome to 201/409/400/503/422 and requires `Opportunity.Update`; the client's one
    write is `PiqApiClient.AddOpportunityAsync`, surfaced as the **Track a new opportunity** form on the opportunities
    page, with the screening workbench signposting it. **Host evidence** against the running image: `POST
    {"symbol":"MSFT"}` → **201**, `opportunityId b3ad258e-…`, `symbol MSFT`, **63 recorded sessions**, and the list now
    reads `MSFT — Microsoft Corporation / Technology` beside the `SMOKE-ZZ` fixture. **Unit** 14 onboarding cases
    (`Normalise`/`IsPlausible`); **integration** 4 facts (401 without the application token, 403 as `analyst`, 400 for a
    blank symbol, 409 with the existing id for a tracked symbol). **Render evidence**: the opportunities route asserts the
    form, its heading and its field, and that an empty submit is refused client-side. **No migration, no package.**

#### The trace level (`DEC-145`)

* `WI-0194` | `P2` | **A trace level in Settings: failures, workflow or verbose**
  * *Description*: a **Trace level** in the settings modal — Failures only (today), Workflow (one entry per API call with
    method, route, status and elapsed milliseconds), Verbose (plus navigation and session lifecycle lines) — stored per
    browser under `piq-trace`, admitted by the sink and bounded as it is today. Failures are always recorded.
  * *Acceptance Criteria*: the default is Failures only; choosing Workflow records successful calls as info entries and
    the panel shows them without counting them as issues; Verbose adds navigation lines; the choice survives a reload and
    is the only new stored preference; the sink keeps its bound; no package.
  * *Status*: `DONE` (WAVE-3.20, 2026-11-29 — evidence in the `WAVE-3.20` section below)

---

### WAVE-3.20: The Diagnostics Trace Level (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.20` — single wave, opened 2026-11-29 by `DEC-145` on the human lead's
request for "a setting option to define the level of traceability … to see the workflow of any work that is being
performed"; entry item `WI-0194`, last allocated `WI-0194`
*Focus*: the client's diagnostics gain an opt-in **trace level** — Failures only (today's default), Workflow and Verbose —
chosen in Settings, stored per browser under `piq-trace`, admitted by the one sink and bounded as it is today. The API,
schema, analytics and the client's read-only posture are untouched: **no route, no migration, no package.**
*Wave Status*: `DONE` — `WI-0194` complete and validated 2026-11-29 (validation: `docs/validation/validation-index.md`;
closure record: `docs/handoff/Wave-3-20.md`). Release **0 warnings / 0 errors**; unit **713 passed / 0 failed**;
integration **158 passed / 0 failed**; render check **11 routes / 69 assertions** in each theme; image
`piq/webapi:3.3.19`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0194` | `P2` | A trace level in Settings: failures, workflow or verbose | `DONE` |

#### The trace level (`DEC-145`)

* `WI-0194` | `P2` | **A trace level in Settings: failures, workflow or verbose**
  * *Description*: a **Trace level** in the settings modal — Failures only (today's default), Workflow (one `Info` entry
    per successful API call: method, path, status, elapsed milliseconds) and Verbose (Workflow plus navigation and session
    lifecycle lines) — stored per browser under `piq-trace` through one module, read before the first trace, admitted by
    `PiqDiagnostics`. Failures are recorded at every level; the sink keeps its 200-entry bound and its issue counters.
  * *Acceptance Criteria*: the default is Failures only and behaves exactly as today; Workflow records successful calls
    as Info entries the panel shows without counting them as issues and without auto-expanding; Verbose adds navigation
    and session lines; the choice survives a reload; failures are always recorded; the sink keeps its bound; `piq-trace`
    is the only new stored preference; no package.
  * *Status*: `DONE` (WAVE-3.20, 2026-11-29)
  * *Evidence*: `PiqTraceLevel`/`PiqDiagnostics.TraceLevel` + `Trace`/`TraceVerbose`; `piq-trace.js` + `PiqTraceStorage` +
    `PiqTracePreference` (read before the session restore); the Settings **Traceability** section; one Info per successful
    call at `PiqApiClient.SendAsync` (`AbsolutePath`, no query); Verbose navigation (`LocationChanged` on `PiqMainLayout`)
    and session lines; Info never evicts a failure. **18 unit facts** (`PiqDiagnosticsTests`, `PiqApiClientTests`,
    `PiqTraceContractTests`); render check **11 routes / 69 assertions** per theme, with `settings-trace`, `trace` and
    `trace-verbose`; integration unchanged **158**; image `piq/webapi:3.3.19`. Full evidence:
    `docs/validation/validation-index.md` § `WAVE-3.20`.

---

### WAVE-3.21: Archive and Restore a Tracked Ticker (`EPIC-111`, `EPIC-105`)

*Session Context*: `Session: Stage-3-Wave-3.21` — single wave, opened 2026-11-29 by `DEC-146` (accepted, with points 4
and 9 settled by the human lead) on the lead's request "I need to be able to remove or archive a ticker (symbol)"; entry
item `WI-0195`, last allocated `WI-0196`.
*Focus*: a ticker can be **archived** — it leaves the list and its counts, stops being polled by every ingestion job, its
history stays readable, and it can be **restored** — and the word in the UI is **Archive**, never Delete: this wave
deletes nothing. Two nullable columns, one filtered list contract, two routes under `Opportunity.Update`,
restore-on-re-onboard, two readers that skip archived rows, one client action and a **Show archived** filter. **No
package, no new table, no new capability, no security-configuration change, no purge.**
*Wave Status*: `DONE` — `WI-0195` complete and validated 2026-11-29 (validation: `docs/validation/validation-index.md`;
closure record: `docs/handoff/Wave-3-21.md`). Release **0 warnings / 0 errors**; unit **730 passed / 0 failed**;
integration **165 passed / 0 failed**; render check **13 routes / 80 assertions** in each theme as `pm` (**11 / 69** as
`analyst`, the two archive routes named and skipped); the **9th** migration; image `piq/webapi:3.3.20`; seam **7 checks,
exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0195` | `P2` | Archive and restore a tracked ticker (the "remove" that keeps the record) | `DONE` |
| `WI-0196` | `P2` | Purge a tracked ticker and its dependent rows (administrator, irreversible) | `DONE` |

#### The archive lifecycle (`DEC-146`)

* `WI-0195` | `P2` | **Archive and restore a tracked ticker**
  * *Description*: `Opportunities` gains `ArchivedAt` (`datetimeoffset`, null = tracked) and `ArchivedBy` (the principal,
    bounded) — the 9th migration, no new table and `IsActive` untouched. `OpportunityQueryFilter` gains
    `IncludeArchived` (default `false`) and `OpportunityRepository.Apply` filters on it, so a page and its `TotalCount`
    cannot disagree; `GET /api/opportunities` passes it through. A small lifecycle write contract sets and clears the
    two columns; `POST /api/opportunities/{id}/archive` and `POST /api/opportunities/{id}/restore` require
    `Opportunity.Update` and answer **200** with the current state (idempotent — only an unknown id is 404). Onboarding
    an archived symbol **restores** it with the same id (`Restored` outcome, 200) instead of a duplicate key or a 409.
    `TrackedOpportunityReader` and `MemoryMaintenanceJob` skip archived rows, so archive means "stop tracking" rather
    than "hide". The client gains the row action with a confirmation, a **Show archived** filter, and no new storage key;
    `DEC-090` is amended for this second write.
  * *Acceptance Criteria*: the default list excludes archived rows and its total agrees; `includeArchived=true` includes
    them; an archived ticker stays readable by id and its history is unchanged; restore returns it to the list with the
    same id; re-onboarding an archived symbol restores it (200) and never inserts a second identity; the reader and the
    maintenance job exclude archived rows; `analyst` is 403 and anonymous 401 and an unknown id 404 on both routes; a
    repeat archive/restore is 200 with the current state; the client shows the action, the confirmation and the
    **Show archived** filter; the render check archives and restores a disposable row and asserts both states, leaving
    the fixture tracked; no purge, no package, no new table, no new capability.
  * *Status*: `DONE` (WAVE-3.21, 2026-11-29)
  * *Evidence*: `Opportunities.ArchivedAt`/`ArchivedBy` — migration `20261129201125_WAVE21_OpportunityArchive` (the
    **9th**, two nullable columns, schema **36** tables / host **47**) · `OpportunityQueryFilter.IncludeArchived` →
    `OpportunityRepository.Apply` (one filter for page and total) · `IOpportunityLifecycleRepository` +
    `OpportunityLifecycleService` · `POST …/archive` and `…/restore` under `Opportunity.Update` (idempotent 200,
    404 unknown) · `OnboardingOutcome.Restored` (200, same id, no provider) · `TrackedOpportunities.Tracked()` in
    `TrackedOpportunityReader` and `MemoryMaintenanceJob` · client action with confirmation, **Show archived** filter and
    no new storage key · `DEC-090` amended for the second write. **17 unit facts** (`OpportunityArchiveTests` 14,
    `TrackedOpportunitiesTests` 3) and **7 integration facts** (`OpportunityArchiveRouteTests`). Render check
    **13 routes / 80 assertions** per theme as `pm` (11 / 69 as `analyst`; archive routes skipped by name); image
    `piq/webapi:3.3.20`. Full evidence: `docs/validation/validation-index.md` § `WAVE-3.21`.

---



### WAVE-3.22: The Diagnostics Group and the Route Row (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.22` — single wave, opened 2026-11-29 by `DEC-147` (accepted) on the human
lead's request that the diagnostics panel group "this particular group of tasks" instead of listing a bunch of calls, and
that each API entry's request URL sit on a line below; entry item `WI-0197`, last allocated `WI-0196`.
*Focus*: the panel's presentation of what it already records. A user action (archive, restore, track) opens an **activity**
and its calls are rendered as one block under a header naming the action, its call count, its duration and whether
anything failed; every API entry moves its route to its own monospaced row so the first line stays scannable. **Client
only: no route, no schema, no storage key, no package.**
*Wave Status*: `DONE` — `WI-0197` complete and validated 2026-11-29 (validation: `docs/validation/validation-index.md`;
closure record: `docs/handoff/Wave-3-22.md`). Refined 2026-11-29 on `WI-0198`/`DEC-148` (see below: unit **748**, render **13 / 89**, image `piq/webapi:3.3.22`, record `docs/handoff/Wave-3-22-Refinement.md`). Release **0 warnings / 0 errors**; unit **741 passed / 0 failed**; integration
**165 passed / 0 failed**; render check **13 routes / 86 assertions** in each theme as `pm` (**11 / 69** as `analyst`);
image `piq/webapi:3.3.21`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0197` | `P2` | Diagnostics groups the calls of one action, and each API entry names its route on its own line | `DONE` |
| `WI-0198` | `P2` | Copy one diagnostic group, or every group as the panel shows them (refinement) | `DONE` |

#### The group and the route row (`DEC-147`)

* `WI-0197` | `P2` | **The activity group and the route row**
  * *Description*: `PiqDiagnostics.BeginActivity(label)` returns a disposable scope; while it is open the sink stamps
    every entry with the activity, and on close it records the label, duration, call count and issue count. The archive
    and restore action and the onboarding form open a scope named for the action and its symbol; page loads, navigation
    and session lines stay ungrouped. The panel renders a group as a header plus its entries (which keep their own time,
    severity and source), and each API entry renders its route — `AbsolutePath` only — on a second, monospaced grid row
    instead of inside the message line. Grouping is presentational: levels, counts, the 200-entry bound, eviction order and
    the auto-expand rule are unchanged.
  * *Acceptance Criteria*: archiving a ticker produces one group labelled `Archive <symbol>` holding that action's calls;
    restoring produces `Restore <symbol>`; tracking produces `Track <symbol>`; calls made outside an activity remain
    ungrouped and in order; the group header states the call count, the elapsed time and whether it failed; a group closes
    even when the call is refused (the failure is inside it); every API entry's first line carries method, status and
    elapsed while its route is on the row below, still path-only with no query value; no new storage key, no server
    change, no package; the quiet default, the counters and the bound behave exactly as before.
  * *Status*: `DONE` (WAVE-3.22, 2026-11-29)
  * *Evidence*: `PiqDiagnosticActivity` + `PiqActivityScope` with `BeginActivity`/`CompleteActivity`/`FindActivity` and
    `PiqDiagnosticEntry.Route`/`ActivityId` in `PiqDiagnostics`; the panel groups an action into one block through
    `PiqDiagnosticsEntryView`; `Archive <symbol>`/`Restore <symbol>` and `Track <symbol>` scopes in `Opportunities.razor`;
    `.piq-diagnostics-route` as `grid-column: 1 / -1` with a monospace face. **6 activity + 5 contract** unit facts, plus
    the three API-boundary facts updated for the route field. Render check: the **Archive SMOKE-ZZ** group (label, call
    count, the `/archive` route inside it, `route-separate`, `below|1|-1`) and the **Restore SMOKE-ZZ** group;
    **13 routes / 86 assertions** per theme as `pm` (11 / 69 as `analyst`); image `piq/webapi:3.3.21`. Full evidence:
    `docs/validation/validation-index.md` § `WAVE-3.22`.

---
#### Refinement · Copying a group, or the whole panel (`WI-0198`, `DEC-148`)

*Session Context*: `Session: Stage-3-Wave-3.22-Refinement` — opened 2026-11-29 on the lead's request that "each group can be
copied individually or all of them"; it refines the wave's own surface and adds one item.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0198` | `P2` | Copy one diagnostic group, or every group as the panel shows them | `DONE` |

* `WI-0198` | `P2` | **Copy a group, or all of them**
  * *Description*: `PiqDiagnosticsText` owns the copies — one entry, one group (header plus its own entries), the whole
    document — and the panel's grouping and header text move there, so both controls describe the same entries. The bar's
    button reads **Copy all**; each group header gains a **Copy** button that copies that action alone. The confirmation
    names what was copied, or says the browser refused; the copy is the panel's own text, with the route on its own line
    and no credential, body or query value. No new storage key, no server change, no package.
  * *Acceptance Criteria*: a group's Copy copies its header and **only** its own entries (never another group's, never an
    ungrouped line); Copy all copies every block in the order the panel shows it, with each group's header and each route on
    its own line; the confirmation names the group; a browser refusal is reported as a refusal; nothing but the panel's
    text is copied; no new storage key, no server change, no package.
  * *Status*: `DONE` (WAVE-3.22 refinement, 2026-11-29)
  * *Evidence*: `PiqDiagnosticsText` + `PiqDiagnosticBlock` (`Blocks`, `Meta`, `Entry`, `Group`, `All`) own every copied
    string; the panel's grouping and header words moved there; the bar reads **Copy all**, each group header has **Copy**
    (`data-action="copy-group"`), both through one `CopyAsync` and one browser bridge, with the confirmation naming the
    action (`Copied Archive SMOKE-ZZ.`) or reporting the browser's refusal. **6 text + 1 contract** unit facts. Render check:
    the group's Copy exists, the bar offers Copy all, and the confirmation is the exact text; **13 routes / 89 assertions**
    per theme as `pm` (11 / 69 as `analyst`); image `piq/webapi:3.3.22`. Full evidence:
    `docs/validation/validation-index.md` § `WAVE-3.22` (refinement) and `docs/handoff/Wave-3-22-Refinement.md`.

---
### WAVE-3.23: The Whole Request Line (`EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.23` — single wave, opened 2026-11-29 by `DEC-149` (accepted) on the human
lead's request that the line below an API entry be the whole request — "the whole "GET ... + URI"… ideally the whole URI
with query parameters keys and values"; entry item `WI-0199`, last allocated `WI-0198`.
*Focus*: what the trace carries about a call. Each API entry shows its outcome on the first line and the **whole request
line** — method, path and query string with its keys and values — on the second, in the panel and in the copied text. This
supersedes `DEC-145` point 4's path-only rule for that line; the body, headers and credentials are still never traced.
**Client only: no route, no schema, no storage key, no package.**
*Wave Status*: `DONE` — `WI-0199` complete and validated 2026-11-29 (validation: `docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-3-23.md`). Release **0 warnings / 0 errors**; unit **748 passed / 0 failed**; integration **165 passed / 0 failed**; render check **13 routes / 89 assertions** in each theme as `pm` (**11 / 69** as `analyst`); image `piq/webapi:3.3.23`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0199` | `P2` | A diagnostic call shows its whole request line, query keys and values included | `DONE` |

#### The request line (`DEC-149`)

* `WI-0199` | `P2` | **The whole request line**
  * *Description*: `PiqDiagnosticEntry.Route` becomes `Request`, carrying `METHOD path?query` as sent; the outcome line
    keeps status and elapsed (`answered 200 in 41 ms`) so the method appears once. The entry view renders
    `.piq-diagnostics-request` on its own grid row, `PiqDiagnosticsText` prints the same line in a copy, and failures carry
    it too. No request or response body, header or credential is traced; the sink stays page-scoped and bounded.
  * *Acceptance Criteria*: an API entry's first line carries neither the method nor the URI; its second line carries the
    whole request line, method first and the query string with keys and values; a success and a refusal both carry it; the
    copied text carries it on its own line; no credential, body or header is traced; the panel's grouping, levels, counters,
    bound and copy controls are unchanged; no new storage key, no server change, no package.
  * *Status*: `DONE` (WAVE-3.23, 2026-11-29)
  * *Evidence*: `PiqDiagnosticEntry.Request` (`METHOD path?query`) replaced the path-only `Route`; `PiqApiClient.RequestLine` builds it from `PathAndQuery` and every message loses the method (`answered 200 in 41 ms`); `.piq-diagnostics-request` renders it on its own grid row; `PiqDiagnosticsText` prints it in a copy. `DEC-145` point 4 and `DEC-147` point 5 carry the amendment inline. Render check: `GET /api/opportunities?skip=0&take=50` in the group, `request-separate`, `below|1|-1|method`; **13 routes / 89 assertions** per theme as `pm` (11 / 69 as `analyst`); image `piq/webapi:3.3.23`. Full evidence: `docs/validation/validation-index.md` § `WAVE-3.23`.

---
#### Refinement · The action is offered only when the account may use it (`WI-0200`)

*Session Context*: `Session: Stage-3-Wave-3.21-Refinement` — opened 2026-11-29 on the lead's report that "I have archived
SMOKE-ZZ a few times and it keeps showing up so I guess archiving is not working". It is a defect of this wave, fixed
against `DEC-146` (points 1–3); no new decision was needed.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0200` | `P2` | Offer Archive/Restore only to an account holding `Opportunity.Update`, and record who archived | `DONE` |

* `WI-0200` | `P2` | **The gate and the actor**
  * *Description*: the page offers the row action only when the signed-in principal holds `Opportunity.Update`, and names
    the capability instead of showing a control the server refuses; the endpoint attributes the archive to the canonical
    principal (it read `User.Identity.Name`, which is null because the development token carries its display name as
    `unique_name`), so `ArchivedBy` names the account rather than `unknown`.
  * *Acceptance Criteria*: an analyst sees no Archive/Restore action and a sentence naming `Opportunity.Update`; a pm/admin
    sees and can use it; the archive records the principal's name; the default list excludes the archived row; the server's
    401/403/404 and idempotency are unchanged; no route, schema, storage key or package beyond the fix.
  * *Status*: `DONE` (WAVE-3.21 refinement, 2026-11-29)
  * *Evidence*: `PiqClientCapabilities` + `CanChangeTracking` gate in `Opportunities.razor`; `Actor(http)` reads
    `http.User.ToSecurityPrincipal().Name`; **3 UI contract facts**; the analyst render run adds
    `opportunities-read-only` (no action offered, the capability named) at **12 routes / 71 assertions**; the pm run is
    **13 / 89**; integration **165** with `ArchivedBy == "Development Portfolio Manager"`; host probe: archive → `archivedBy
    = Development Portfolio Manager`, default list `totalCount = 0`, restore → `Restored`; image `piq/webapi:3.3.24`.

---
### WAVE-3.24: A Thesis You Can State (`EPIC-111`, `EPIC-106`)

*Session Context*: `Session: Stage-3-Wave-3.24` — single wave, opened 2026-11-29 by `DEC-150` (accepted) after the lead
asked for the logical next step and chose the thesis path ("so WI-0201 is next? if so … go"); entry item `WI-0201`, last
allocated `WI-0200`.
*Focus*: `WI-0112` delivered from the client. The server write routes already exist; the client gains one method per write
through the one API boundary, and the workbench's read-only posture becomes an authoring surface for a principal holding
`Thesis.Modify` — and a named capability sentence for anyone else. **No new table, no migration, no package, no BFF, no new
capability; `DEC-090` is amended a third time, narrowly.**
*Wave Status*: `DONE` — `WI-0201` complete and validated 2026-11-29 (validation: `docs/validation/validation-index.md`;
closure record: `docs/handoff/Wave-3-24.md`). Release **0 warnings / 0 errors**; unit **756 passed / 0 failed**; integration
**165 passed / 0 failed**; render check **14 routes / 92 assertions** in each theme as `pm` (**13 / 73** as `analyst`);
image `piq/webapi:3.3.25`; seam **7 checks, exit 0**. **Split at the session boundary**: this wave delivered the statement;
the lifecycle, evidence and expectation surfaces are `WAVE-3.25` (`AGENTS.md` §7, the budget rule — said out loud rather
than stretched).

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0201` | `P1` | The decision, the capability gate, and a thesis statement you can save | `DONE` |

#### The decision, the gate and the statement (`WI-0201`)

* `WI-0201` | `P1` | **The decision, the capability gate, and a thesis statement you can save**
  * *Description*: `DEC-150` records the shape (client write per route), the capability (`Thesis.Modify`) and the audit row
    (`ThesisContentRevisions`). `PiqClientCapabilities.ThesisModify` names the capability on the client; the workbench asks
    its own session and renders the authoring form only for a principal that holds it, naming the capability otherwise.
    `PiqApiClient.SaveThesisAsync` posts `POST /api/thesis` with a `ThesisSubmission` built by `From(recorded, …)` from the
    loaded thesis plus the edited statement and scores — the recorded assumptions, risks and catalysts travel through
    unchanged. The form is present even when no thesis is recorded yet, because the route creates one for an opportunity
    that has none.
  * *Acceptance Criteria*: `pm`/`admin` edit the statement and scores and save; the saved thesis is returned and read back;
    a content revision names the principal; an `analyst` sees no form and a sentence naming `Thesis.Modify`; an empty
    statement is the platform's 400 shown as a refusal; a save never drops a recorded assumption, risk or catalyst; no new
    table, migration, package, BFF or capability; `DEC-090` amended.
  * *Status*: `DONE` (WAVE-3.24, 2026-11-29)
  * *Evidence*: `DEC-150`; `PiqClientCapabilities.ThesisModify`; `ThesisSubmission.From`/`Draft` (the recorded children travel
    through with their ids); `PiqApiClient.SaveThesisAsync` (`POST /api/thesis`); the workbench editor (`data-role="thesis-editor"`,
    `data-action="save-thesis"`) gated by `CanAuthor`, with `.piq-thesis-readonly` naming the capability. **5 unit facts**
    (`ThesisAuthoringTests`). Render: **14 routes / 92 assertions** as `pm` (editor present), **13 / 73** as `analyst` (no
    editor, capability named), both themes. Host probe: `pm` saved SMOKE-ZZ's statement (**200**, read back, **1**
    `ThesisContentRevisions` row attributed to *Development Portfolio Manager*), `analyst` **403**. Image
    `piq/webapi:3.3.25`. Full evidence: `docs/validation/validation-index.md` § `WAVE-3.24`.

#### What was split out, and why

The statement, the gate and the client write landed here. The lifecycle, evidence and expectation surfaces need their own
session, so they were split out — `AGENTS.md` §7's budget rule, said at the boundary rather than discovered at the end. They
execute the same `DEC-150` (its point 1 covers every write, its point 3 the whole-document submission), so neither needs a
new decision:

* **`WAVE-3.25`** — the lifecycle move (`WI-0202`), taken the same day and closed on its own.
* **`WAVE-3.26`** — assumption evidence, expectations and the proof pass (`WI-0203` … `WI-0205`), seed
  `docs/handoff/Wave-3-26-Kickoff.md`.


---
### WAVE-3.25: The Thesis Moves Through Its Lifecycle (`EPIC-111`, `EPIC-106`)

*Session Context*: `Session: Stage-3-Wave-3.25` — single wave, opened 2026-12-05 on the lead's "work on WI-0202 now"; entry
item `WI-0202`. **Authorized by `DEC-150`**, so the session records its section and needs no new decision.
*Focus*: the lifecycle transition controls — the available moves become a control with a required reason, the platform's
**409** for a forbidden move is shown as its reason, and `GET …/history` reads back who, when, from, to and why. Same
constraints as `WAVE-3.24`: no new table, migration, package, capability or BFF; the client writes through the one boundary.
*Wave Status*: `DONE` — `WI-0202` complete and validated 2026-12-05 (validation: `docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-3-25.md`). Release **0 warnings / 0 errors**; unit **760 passed / 0 failed**; integration **165 passed / 0 failed**; render check **14 routes / 95 assertions** in each theme as `pm` (**13 / 75** as `analyst`); image `piq/webapi:3.3.26`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0202` | `P2` | The thesis moves through its lifecycle from the page | `DONE` |

#### The lifecycle move (`WI-0202`)

* `WI-0202` | `P2` | **The thesis moves through its lifecycle**
  * *Description*: `PiqApiClient.TransitionThesisAsync` posts `POST /api/thesis/{thesisId}/transitions` with the target state
    the platform reports as available and a required reason, and binds the returned thesis. The workbench's transitions
    block becomes a control for a principal holding `Thesis.Modify` — a select of the recorded available moves, a reason
    field, and **Move thesis** — and shows the platform's **409** reason for a forbidden move, its **400** for an empty one.
    The history below the control reads back who, when, from, to and why after the move.
  * *Acceptance Criteria*: `pm`/`admin` move a thesis along a recorded available transition and the history records it with
    the actor and reason; a forbidden move shows the platform's 409 detail; an empty reason is refused before the call; an
    `analyst` is offered no control and is told the capability; the diagnostics group names the move; no new table,
    migration, package, capability or BFF.
  * *Status*: `IN PROGRESS` (WAVE-3.25, 2026-12-05)
  * *Evidence*: recorded in `docs/validation/validation-index.md` § `WAVE-3.25` at closure.

---

### WAVE-3.26: The Rest of the Thesis Document (`EPIC-111`, `EPIC-106`)

*Session Context*: `Session: Stage-3-Wave-3.26` — single wave, opened 2026-12-05 on the lead's "next?"; entry item `WI-0203`. **Authorized by `DEC-150`**, so no new decision was needed.
*Focus*: assumption evidence, the expectation submit/outcome forms, and the evidence pass for the whole authoring path.
*Wave Status*: `DONE` — `WI-0203` … `WI-0205` complete and validated 2026-12-05 (validation: `docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-3-26.md`). Release **0 warnings / 0 errors**; unit **766 passed / 0 failed**; integration **165 passed / 0 failed**; render check **14 routes / 100 assertions** in each theme as `pm` (**13 / 77** as `analyst`); image `piq/webapi:3.3.27`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0203` | `P2` | An assumption is challenged with recorded evidence | `DONE` |
| `WI-0204` | `P2` | An expectation is submitted, and its outcome recorded | `DONE` |
| `WI-0205` | `P2` | Prove the authoring path where it matters, and record it | `DONE` |

* `WI-0203` — each recorded assumption gains an evidence control (status, confidence, evaluated date) over
  `POST /api/thesis/{id}/assumptions/evidence`; the health meter and the review flag follow the recorded rule.
* `WI-0204` — the expectation panel gains submit (`POST /api/opportunities/{id}/expectations`) and outcome
  (`…/{id}/outcome`) forms; the recorded assessment is read back, never derived in the browser.
* `WI-0205` — the integration facts for all five writes (401/403/400/409/200), the render routes as `pm` and `analyst`, a
  host probe on a disposable opportunity, the closure record, and the image bump.

---
### WAVE-3.27: A Tracked Ticker Can Be Refreshed (`EPIC-111`, `EPIC-103`, `EPIC-105`)

*Session Context*: `Session: Stage-3-Wave-3.27` — single wave, opened 2026-12-05 by `DEC-151` (accepted) on the lead's
"next?" after the refresh was recommended; entry item `WI-0206`, last allocated `WI-0205`.
*Focus*: one tracked ticker's record can be filled on request — its profile and market statistics, 90 days of bars, its
reported statement periods and segments — through the same connectors and the same single ingestion path the scheduled jobs
use, because the hosted group runs no scheduler and onboarding reads only the identity and the bars. **No new table,
migration, package or capability; news is not per-symbol and is not claimed.**
*Wave Status*: `DONE` — `WI-0206` complete and validated 2026-12-05 (validation: `docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-3-27.md`). Release **0 warnings / 0 errors**; unit **769 passed / 0 failed**; integration **168 passed / 0 failed**; render check **15 routes / 101 assertions** as `pm` (**14 / 78** as `analyst`); image `piq/webapi:3.3.28`; seam **7 checks, exit 0**. The probe logged `WI-0207` (no `SEC_USER_AGENT`) and `WI-0208` (Yahoo quote 401) as `PROPOSED`, not executed.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0206` | `P2` | A tracked ticker's statements, bars and snapshot can be refreshed on request | `DONE` |

#### The refresh (`DEC-151`)

* `WI-0206` | `P2` | **A tracked ticker can be refreshed**
  * *Description*: `POST /api/opportunities/{id}/refresh` under `Opportunity.Update` reads the opportunity, resolves the
    configured market-data and financial-data providers, and hands each payload to `ICanonicalIngestionService` with
    `JobId = "refresh:{principal}"`: the security profile, the market statistics, 90 days of daily bars when the provider
    serves adjusted series, the reported `10-K`/`10-Q` periods and the segment breakdown. Each source is best effort; the
    answer reports the rows each wrote and the reasons any were refused. The client gains `RefreshOpportunityAsync` and a
    **Refresh this ticker** action on the opportunity detail page for a principal holding `Opportunity.Update`.
  * *Acceptance Criteria*: `pm`/`admin` refresh a tracked ticker and the answer reports per-source counts; the stored record
    gains the reported periods and segments the provider returned, through ingestion and attributed to the actor;
    an unconfigured provider is a stated absence rather than a failure of the others; an unknown id is 404, an `analyst` 403,
    anonymous 401; a repeat refresh of an unchanged payload writes nothing; no new table, migration, package or capability.
  * *Status*: `DONE` (WAVE-3.27, 2026-12-05)
  * *Evidence*: `OpportunityRefreshService` + `OpportunityRefreshResult`, `POST /api/opportunities/{id}/refresh` under
    `Opportunity.Update`, `PiqApiClient.RefreshOpportunityAsync`, and **Refresh this ticker** on the detail page gated on
    `Opportunity.Update`; **3 unit + 3 integration facts**; render **15 routes / 101 assertions** as `pm`, **14 / 78** as
    `analyst`; host probe on MSFT: **200**, `profileRows 1`, `barRows 5`, with the two refusals that became `WI-0207` and
    `WI-0208`; image `piq/webapi:3.3.28`. Full evidence: `docs/validation/validation-index.md` § `WAVE-3.27`.

---
#### Discovered by the refresh probe (`PROPOSED`, not executed)

* `WI-0207` | `P2` | **The SEC statement provider: configured, decompressed, one ingest defect left** — `SEC_USER_AGENT` is now
  set (the operator's contact identity, from this machine's git identity, in the untracked `.env`), so `/api/connectors` shows
  `sec-edgar` configured and the refresh reaches the SEC. Two defects fell out of the first real call and are fixed: the shared
  `HttpClient` had no automatic decompression (`'0x1F'` — the SEC answers gzip) and each `IngestAsync` left its entities
  tracked for the next one in the same scope. **Statements still do not land**, because one SEC company-facts payload produces
  two `FinancialPeriod` rows with the same deterministic key, which EF refuses to attach (`WI-0210`).
* `WI-0210` | `P2` | **The SEC period mapping** — **done**: the reader keyed periods by `(end, fiscal year, fiscal quarter)` while
  the row's identity is the end date alone, so a payload repeating an end date produced two periods with one key and EF
  refused to attach them. The mapping now keys by end date and merges those facts, keeping the most recently filed value and
  a fiscal label that a concept without one cannot erase. `SecEdgarPayloadReaderTests` pins it; the first configured refresh
  wrote **77 statement periods** for MSFT (FY2026 revenue 331 839 000 000, EPS 17.95), and a second refresh updated 5 and
  wrote no duplicate.
* `WI-0208` | `P2` | **The Yahoo quote endpoint answers 401** — `IN PROGRESS`: the crumb/cookie flow the endpoint now requires is
  implemented (cookies on the shared handler, `/v1/test/getcrumb` cached per process, one refresh-and-retry on a refused pair) and
  unit-tested; Yahoo then answered **429 TooManyRequests** on `getcrumb` from this IP, so no snapshot has landed yet. The code
  is believed correct — the same flow answered **200** with the full quote from a shell — and the limit is the provider's, not
  the platform's. **Done**: with the key set, the refresh recorded **1** `MarketStatistics` row for MSFT — previous close 467.11, open 457.95 — through Finnhub after Yahoo answered 429; the fields the quote does not carry stay 0, which the scorers read as "not recorded" and never score. Yahoo's crumb flow stays implemented for when its limit lifts.
#### Refinement · The host names its data sources, and every connector reaches the router (`WI-0209`)

*Session Context*: `Session: Stage-3-Wave-3.27-Refinement` — opened 2026-12-05 on the lead's "work on WI-0207"; it executes
`DEC-151`'s honesty rule and closes the composition defect the data-source read exposed.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0209` | `P2` | The app names which data sources the host can use, and every connector reaches the router | `DONE` |

* `WI-0209` | `P2` | **The data sources, and the registration defect**
  * *Description*: `GET /api/connectors` under `Opportunity.Read` lists every registered source with the categories it serves
    and whether its configuration is present; Settings gains a **Data sources** section that shows it, so a missing fact has a
    visible reason. The read exposed a composition defect: `AddPiqConnectors` registered `IConnectorProvider` with `TryAdd`,
    which keeps only the first registration of a service type — the router saw **Yahoo alone**, so the SEC, FRED, Finnhub and
    the RSS feed were invisible to `Resolve`/`ResolveAll` and the scheduled jobs could never use them. Every connector is now
    registered with `AddSingleton`.
  * *Acceptance Criteria*: the route is 401 anonymous and 200 for a reader; the settings modal lists each source with a
    configured flag; the SEC is shown as not configured on this host; the router exposes all six connectors; a controlled
    `SEC_USER_AGENT` flips the SEC to configured and removing it flips back; no credential is exposed; no table, package or
    capability change.
  * *Status*: `DONE` (WAVE-3.27 refinement, 2026-12-05)
  * *Evidence*: `ConnectorEndpoints` + `ConnectorAvailabilityModel`; `PiqDataSource` + `GetConnectorAvailabilityAsync`; the
    Settings **Data sources** section; `ConnectorsServiceCollectionExtensions` registers every connector with `AddSingleton`.
    **1 registration fact** (six connectors over five vendors, SEC unconfigured) plus **3 unit** and **2 integration** facts;
    render **15 routes / 104 assertions** as `pm` (the modal lists the sources, SEC `data-configured=false`, Yahoo `true`) and
    **14 / 81** as `analyst`; probe: with `SEC_USER_AGENT` set the SEC reads configured, removed it reads not configured;
    image `piq/webapi:3.3.29`.

---
#### The segment read (`WI-0211`, `DONE`)

*Session Context*: continued from the `WI-0208` turn — the refresh reported `segmentRows = 0` with no refusal, so the payload
was fetched and parsed but mapped nothing.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0211` | `P2` | The SEC segment read: the instance document, and one axis at a time | `DONE` |

* `WI-0211` | `P2` | **Why segments were always zero, and the fix**
  * *Cause*: `SecEdgarConnector.FindInstanceDocumentAsync` **skipped** `*_htm.xml` — the XBRL instance modern filings carry — and
    returned the first other `.xml`, which in every SEC filing index is the viewer's **`FilingSummary.xml`**: XML with no facts,
    so the reader's warning ("no business-segment or product/services revenue facts") was the only trace.
  * *Fix*: the instance is preferred by name (`*_htm.xml`), and `FilingSummary.xml` is excluded from the fallback. The reader
    also chooses **one axis**: revenue by business segment wins when the instance reports it, and the product/service axis is
    the fallback, so the breakdown never mixes two levels of the same hierarchy (`SecEdgarPayloadReaderTests`, 2 facts).
  * *Evidence*: the refresh now answers **`segmentRows = 12`**; the store holds **12** `SegmentPerformances` for MSFT and
    `GET …/financials` serves them (largest `ServiceOther` 77 648 000 000, then `AgentsAndInfra` 76 795 000 000, `Azure`
    33 165 000 000); unit **778**, integration **170**, smoke **14**; image `piq/webapi:3.3.34`.

---
#### The refresh cadence follows the subscription (`WI-0212`, registered 2026-12-06 — delivered by `WAVE-3.29`)

*Request (lead, 2026-12-06):* "configure the data refresh from any source to be dependent on the type of subscription starting
on the free tier that may limit the number of times we do so per day or month and then set the cadence of refresh based on a
safe cycle. once the subscription is updated more capabilities then the cadence gets updated accordingly. This behaviour
should be configurable and if no info is given the free tier is used as the base for the initial default configuration."

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0212` | `P2` | A refresh cadence and budget that follow the subscription, free tier by default | `DONE` (see `WAVE-3.29`) |

* `WI-0212` | `P2` | **Tier → cadence → budget, in configuration**
  * *Analysis (not yet authorized)*: the pieces exist — `SubscriptionLevel`, a per-provider `ProviderQuota`, and a
    `ProviderRequestGate` that enforces a sliding window before a call leaves the process. What is missing is one policy that
    maps a tier to a per-provider cadence and daily/monthly budget. It belongs in **configuration**, not the database (operator
    policy, not a recorded fact): `Refresh:Subscription` (default **free**; an unknown value falls back to free) plus
    per-provider `callsPerDay`/`callsPerMonth`/`cadence`. The effective cadence is the **minimum** of the policy and the
    provider's declared quota, so a tier can never push past what the vendor allows. The recurring jobs are registered at
    startup from that cadence (they are hard-coded today), and the manual **Refresh this ticker** checks the budget and refuses
    with the reason and the next window instead of earning a 429. Budget counting needs no new table: `ConnectorIngestionRuns`
    already records every call with provider and instant.
  * *Status*: `PROPOSED` — needs a Level-1 decision and a session; proposed wave the next free one (`WAVE-3.29` would be taken
    only if the purge seed moves again).
  * *Trigger*: the first host that runs the scheduler, or the next time the free tier's limits are hit by hand.

---
### WAVE-3.28: Bulk History Through the Provider Already Held (`EPIC-111`, `EPIC-103`)

*Session Context*: `Session: Stage-3-Wave-3.28` — single wave, opened 2026-12-06 by `DEC-152` (accepted) on the lead's
"work on WI-0136"; entry item `WI-0136`, last allocated `WI-0212`.
*Focus*: years of end-of-day history for one tracked ticker, read from the market-data provider that already declares a
**backfill** capability and written through the single ingestion path, **chunked by calendar year** so a refusal costs one year
and the request count stays visible. **No new vendor, licence, table, migration, package or capability.**
*Wave Status*: `DONE` — `WI-0136` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-3-28.md`). Release **0 warnings / 0 errors**; unit **782 passed / 0 failed**; integration **174 passed / 0 failed**; render check **15 routes / 105 assertions** as `pm` (**14 / 81** as `analyst`); image `piq/webapi:3.3.35`; seam **7 checks, exit 0**. The probe backfilled MSFT five years: **1168 rows** (2022: 251 … 2026: 165), no refusals, **1236** bars in the store.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0136` | `P2` | A tracked ticker's history can be backfilled, year by year | `DONE` |

#### The backfill (`DEC-152`)

* `WI-0136` | `P2` | **Bulk history, chunked by year**
  * *Description*: `POST /api/opportunities/{id}/backfill?years=N` under `Opportunity.Update` (`years` 1–10, default 5)
    resolves the provider that declares `ProviderCapability.Backfill`, asks for one calendar year at a time, ingests each
    payload with `JobId = "backfill:{principal}"`, and returns the rows each year wrote plus the reasons any year was
    refused. The client gains `BackfillHistoryAsync` and a **Backfill history** control on the detail page for a principal
    holding `Opportunity.Update`.
  * *Acceptance Criteria*: `pm`/`admin` backfill a tracked ticker and the answer reports per-year counts; the store gains the
    bars for those years, through ingestion and attributed to the actor; a refused year is reported and the others still run;
    `years` outside 1–10 is 400, an unknown id 404, an `analyst` 403, anonymous 401; a repeat backfill of an unchanged range
    writes nothing; no new table, migration, package or capability.
  * *Status*: `DONE` (WAVE-3.28, 2026-12-06)
  * *Evidence*: `IBarBackfillService`/`BarBackfillService` (calendar-year windows, clamped 1–10, provider resolved by
    `ProviderCapability.Backfill`), `POST /api/opportunities/{id}/backfill?years=N` under `Opportunity.Update`,
    `PiqApiClient.BackfillHistoryAsync` and **Backfill history** with a year selector on the detail page gated on the
    capability; **4 unit + 4 integration facts**; render **15 / 105** as `pm` (**14 / 81** as `analyst`); probe on MSFT:
    **1168 rows** over five years, **1236** bars in the store; image `piq/webapi:3.3.35`. Full evidence:
    `docs/validation/validation-index.md` § `WAVE-3.28`.

---
### WAVE-3.29: The Refresh Budget Follows the Subscription (`EPIC-111`, `EPIC-103`)

*Session Context*: `Session: Stage-3-Wave-3.29` — single wave, opened 2026-12-06 by `DEC-154` (accepted) on the lead's
"work on wi-0212"; entry item `WI-0212`, last allocated `WI-0212`.
*Focus*: one policy that maps a subscription tier to a daily and monthly ceiling on refresh calls and a cadence, with the
**free tier as the default** when the host says nothing and an unrecognised tier falling back to it, enforced before a
provider is contacted and reported in the app. **No new table, migration, package or capability.**
*Wave Status*: `DONE` — `WI-0212` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`;
closure record: `docs/handoff/Wave-3-29.md`). Release **0 warnings / 0 errors**; unit **787 passed / 0 failed**; integration
**176 passed / 0 failed**; render check **15 routes / 106 assertions** as `pm` (**14 / 82** as `analyst`); image
`piq/webapi:3.3.36`; seam **7 checks, exit 0**. The probe refused a ten-year backfill on the free tier and admitted a one-year
backfill after the tier was raised to `Professional`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0212` | `P2` | A refresh cadence and budget that follow the subscription, free tier by default | `DONE` |

#### The policy (`DEC-154`)

* `WI-0212` | `P2` | **Tier → budget → refusal, in configuration**
  * *Description*: `Refresh:Subscription` names the tier, `Refresh:Tiers:<tier>` may override `CallsPerDay`, `CallsPerMonth`
    and `CadenceHours`; absent or unknown falls back to the **free** defaults (`Developer`: 10/day, 100/month, daily). The
    refresh asks for one call and the backfill for one per calendar year before any provider is contacted; a refusal names the
    tier, the ceiling, the calls recorded and when the window renews. `GET /api/refresh/policy` and the Settings **Data
    sources** dialog report the tier, whether it is defaulted, the budget consumed and the cadence.
  * *Acceptance Criteria*: absent/unknown tier ⇒ free defaults and `IsDefaulted`; a named tier raises the ceiling and shortens
    the cadence; overrides win; the count comes from recorded runs; a spent budget refuses the act with the reason and the
    renewal instant; raising the tier admits the act; `analyst` may read the policy; anonymous 401; no table, package or
    capability.
  * *Status*: `DONE` (WAVE-3.29, 2026-12-06)
  * *Evidence*: `IRefreshPolicy` + `RefreshPolicyService` (tier resolution, built-in limits, overrides, budget windows over
    `ConnectorIngestionRuns`), `GET /api/refresh/policy` under `Opportunity.Read`, the Settings **Refresh tier** facts, the
    refresh and backfill consulting the policy; **5 unit + 2 integration facts**; render **15 / 106** as `pm` (**14 / 82** as
    `analyst`); probe: free tier refused the ten-year backfill (*"The Developer tier allows 10 refresh calls a day and 10 are
    recorded; this act needs 10 and the day's budget renews at 2026-12-07 00:00:00Z."*), `Professional` (500/5 000, 1 h)
    admitted a one-year backfill that wrote **72 rows**; image `piq/webapi:3.3.36`.

---
### WAVE-3.30: One Scheduler Across Replicas (`EPIC-111`, `EPIC-104`)

*Session Context*: `Session: Stage-3-Wave-3.30` — single wave, opened 2026-12-06 by `DEC-155` (accepted) on the lead's
"work on wi-0160"; entry item `WI-0160`, last allocated `WI-0212`.
*Focus*: a scaled deployment can run the scheduler on every replica because **the job entry points are guarded**: Hangfire takes
a distributed lock per job id in the SQL storage, so one replica runs a due job at a time. **No leader election, no dedicated
worker, no new package, no table change.**
*Wave Status*: `DONE` — `WI-0160` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`;
closure record: `docs/handoff/Wave-3.30.md`). Release **0 warnings / 0 errors**; unit **789 passed / 0 failed**; integration
**176 passed / 0 failed**; smoke **14 claims**; image `piq/webapi:3.3.37`; seam **7 checks, exit 0**. Probe: the scheduler started
with `SCHEDULING_ENABLED=true`, all six recurring jobs appeared in `HangFire.Set`/`HangFire.Hash` with their cron and the
`PiqScheduledJobs` entry point, and the host was returned to disabled.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0160` | `P3` | One scheduler in a multi-replica deployment | `DONE` |

#### The guard (`DEC-155`)

* `WI-0160` | `P3` | **The concurrent-execution guard**
  * *Description*: `PiqScheduledJobs` (WebAPI) carries one entry point per recurring job, each annotated
    `[DisableConcurrentExecution(600)]`, delegating to the application job with its id; the registration targets those methods
    with the same six ids. Hangfire's SQL Server storage takes the distributed lock per job id, so N replicas cannot run one due
    job twice. `PIQ:Scheduling:Enabled` stays opt-in and is now `${SCHEDULING_ENABLED:-false}` in compose.
  * *Acceptance Criteria*: every scheduled entry point carries the guard; the six recurring ids are distinct and registration is
    `AddOrUpdate` (idempotent); the scheduler starts when enabled and registers all six jobs with cron and UTC time zone; the
    host returns to disabled by default; `PIQ.Application` gains no Hangfire reference; no table, migration or package change.
  * *Status*: `DONE` (WAVE-3.30, 2026-12-06)
  * *Evidence*: `PiqScheduledJobs` + rewired registration; `SchedulingGuardTests` (**2 facts**: guard on all six, ids distinct);
    probe: with `SCHEDULING_ENABLED=true` the log names the six jobs, `HangFire.Set` holds them under `recurring-jobs` and
    `HangFire.Hash` shows `Cron 30 22 * * *`, `Job {PiqScheduledJobs, RunEndOfDayAsync}`, `TimeZoneId UTC` for the EOD job;
    restored to disabled (`"Ingestion scheduler disabled"`); image `piq/webapi:3.3.37`.

#### The follow-on, registered (`PROPOSED`)

* `WI-0213` | `P2` | **A scheduled refresh that follows the tier's cadence** — `DEC-154` reports a cadence and nothing acts on it;
  a recurring job registered from `IRefreshPolicy.Current.Cadence` (and consulting the budget) would make "10 a day" mean "one
  refresh a day at 06:00" without a human pressing the button. Trigger: the first host that enables the scheduler for good.

---
### WAVE-3.31: The Scheduled Refresh Follows the Tier Cadence (`EPIC-111`, `EPIC-103`)

*Session Context*: `Session: Stage-3-Wave-3.31` — single wave, opened 2026-12-06 by `DEC-156` (accepted) on the lead's
"WORK on wi-0213"; entry item `WI-0213`, last allocated `WI-0213`.
*Focus*: a recurring job that refreshes every tracked ticker on the **cadence the subscription prescribes** and stops when the
tier's budget is spent — the link between `DEC-154`'s policy and an unattended platform. **No new table, migration, package or
capability.**
*Wave Status*: `DONE` — `WI-0213` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`;
closure record: `docs/handoff/Wave-3.31.md`). Release **0 warnings / 0 errors**; unit **792 passed / 0 failed**; integration
**176 passed / 0 failed**; smoke **14 claims**; image `piq/webapi:3.3.38`; seam **7 checks, exit 0**. Probe: with the scheduler
enabled the free tier registered `piq-tier-refresh` with `Cron 0 6 * * *`; with `Professional` the same job read
`Cron 0 */1 * * *`; both were restored to their defaults.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0213` | `P2` | The scheduled refresh follows the tier's cadence | `DONE` |

#### The job (`DEC-156`)

* `WI-0213` | `P2` | **A refresh that runs on the cadence and stops at the budget**
  * *Description*: `TierRefreshJob` reads every tracked ticker (`TrackedTickerReader`, the archive predicate included),
    refreshes each through `IOpportunityRefreshService` with `JobId = "scheduler:tier-refresh"`, asks the policy before each
    ticker and stops at the first refusal with the reason. `RefreshCadence.Cron` turns the policy's cadence into the cron the
    scheduler registers; the entry point is guarded (`DEC-155`) and the scheduler stays opt-in.
  * *Acceptance Criteria*: the cron follows the cadence (day ⇒ `0 6 * * *`, N hours ⇒ `0 */N * * *`, minutes ⇒ `*/M * * * *`,
    never below five); every tracked ticker is refreshed in order and the rows summed; a spent budget stops the run before a
    provider is asked; a provider failure on one ticker does not stop the others; the job is off unless the scheduler is on;
    no table, migration or package change.
  * *Status*: `DONE` (WAVE-3.31, 2026-12-06)
  * *Evidence*: `TierRefreshJob` + `TierRefreshBatchResult` + `RefreshCadence` + `TrackedTickerReader`;
    `PiqRecurringJobIds.TierRefresh` and the guarded `RunTierRefreshAsync`; the job types now registered in `AddPiqScheduling`
    (**3 unit facts**: cron mapping, fan-out and row sum, budget stop); probe: free tier `Cron 0 6 * * *`, `Professional`
    `Cron 0 */1 * * *`, then restored; image `piq/webapi:3.3.38`.

---
### WAVE-3.32: Company News Per Ticker (`EPIC-105`, `EPIC-103`)

*Session Context*: `Session: Stage-3-Wave-3.32` — single wave, opened 2026-12-06 by `DEC-157` (accepted) on the lead's "yes, work on
#1"; entry item `WI-0214`, last allocated `WI-0213`.
*Focus*: the refresh asks for the ticker's **company news** and records it against the opportunity, so the news surfaces have something
to read. The contract, the connector and the reader already existed; nothing supplied a symbol. **No new table, migration, package,
capability or connector.**
*Wave Status*: `DONE` — `WI-0214` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3.32.md`). Release **0 warnings / 0 errors**; unit **792 passed / 0 failed**; integration **176 passed / 0 failed**;
render **15 routes / 106 assertions** as `pm` (**14 / 82** as `analyst`); smoke **14 claims**; image `piq/webapi:3.3.39`; seam **7 checks,
exit 0**. Probe: the refresh wrote **20** company-news rows for MSFT, recorded against the opportunity.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0214` | `P2` | A ticker's company news is read on the refresh and recorded against it | `DONE` |

#### The read (`DEC-157`)

* `WI-0214` | `P2` | **Company news per symbol**
  * *Description*: `OpportunityRefreshService` resolves `INewsProvider` and asks `GetNewsAsync(new NewsRequest([symbol], now − 7 days, 20))`,
    ingesting the payload with `JobId = "refresh:{principal}"` so the rows attach to the opportunity. `OpportunityRefreshResult.NewsRows`
    reports what it wrote; a provider refusal is one more `Refused` line; the detail-page note names the count.
  * *Acceptance Criteria*: `pm`/`admin` refresh a ticker and the news rows are recorded against it with real headlines; the answer reports
    `newsRows` beside the other counts; an unconfigured or refusing news provider is a stated absence; the window and cap bound the
    write; the client binds `newsRows` and the note names it; no new table, package, connector or capability.
  * *Status*: `DONE` (WAVE-3.32, 2026-12-06)
  * *Evidence*: the refresh's news step; `OpportunityRefreshResult`/`OpportunityRefresh.NewsRows`; the note text; probe: MSFT refresh
    answered `newsRows = 20`, the store held **20** `NewsItems` for the opportunity with real headlines; unit facts pin the binding and
    the note; render and smoke unchanged and green; image `piq/webapi:3.3.39`.

#### The follow-on, registered (`PROPOSED`)

* `WI-0215` | `P2` | **The news job fans out per tracked ticker** — the refresh covers news on demand; `NewsIngestionJob` still asks only
  for the general feed, so a scheduled host would not collect company news without a human refresh. Trigger: the first host that runs the
  scheduler for good.

---
### WAVE-3.33: The News Job Fans Out Per Ticker (`EPIC-105`, `EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.33` — single wave, opened 2026-12-06 on the lead's "work on wi-0215"; entry item
`WI-0215`, last allocated `WI-0214`. It executes `DEC-157`'s stated follow-on, so **no new decision** was needed.
*Focus*: the scheduled news refresh asks each **symbol-scoped** news provider about every tracked ticker and records the rows against
the opportunity, so an unattended host collects company news without a human pressing Refresh. **No new vendor, table, migration,
package or capability.**
*Wave Status*: `DONE` — `WI-0215` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3.33.md`). Release **0 warnings / 0 errors**; unit **794 passed / 0 failed**; integration **176 passed / 0 failed**;
smoke **14 claims**; image `piq/webapi:3.3.40`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0215` | `P2` | The news job fans out per tracked ticker | `DONE` |

#### The fan-out

* `WI-0215` | `P2` | **Company news on the schedule**
  * *Description*: `ICompanyNewsProvider` (a marker over `INewsProvider`) says a provider can be asked about one symbol; `FinnhubNewsConnector`
    implements it. `NewsIngestionJob` keeps its market-wide pass, then asks each company-news provider once per tracked ticker
    (`ITrackedTickerReader`), ingesting with the ticker's opportunity id and `JobId = "piq-news-hourly"`, and stops when the tier's
    budget refuses. A general-feed-only provider is skipped rather than asked the same question twice.
  * *Acceptance Criteria*: a company-news provider is asked once per tracked ticker with `Symbols = [ticker]`; each payload is
    ingested against its opportunity; the market-wide pass is unchanged; a spent budget stops the fan-out before the next call; the
    job's totals include the fan-out; no new table, package or capability.
  * *Status*: `DONE` (WAVE-3.33, 2026-12-06)
  * *Evidence*: `ICompanyNewsProvider`; `FinnhubNewsConnector` implements it; the job's fan-out with the budget check;
    `NewsFanOutTests` (**2 facts**: one company call per ticker with the right attribution and totals; a spent budget stops it);
    unit **794**, integration **176**, smoke **14 claims**; image `piq/webapi:3.3.40`.

---
### WAVE-3.34: Proving the Scale Claim (`EPIC-104`, `EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.34` — single wave, opened 2026-12-06 on the lead's "work on 2"; entry items `WI-0216`
(the harness and the observation) and `WI-0217` (the finding), last allocated `WI-0215`.
*Focus*: bring up a **second API replica**, trigger the same recurring job on both, and read the truth from Hangfire's own state
table. The claim was falsified, which is the wave's outcome. **No table, migration, package or capability change.**
*Wave Status*: `DONE` — `WI-0216` delivered; `WI-0217` recorded `PROPOSED` with the evidence. Release **0 warnings / 0 errors**;
unit **794 passed / 0 failed**; integration **178 passed / 0 failed**; smoke **14 claims**; image `piq/webapi:3.3.41`; seam **7
checks, exit 0**. Probe: 2 Hangfire servers, 7 recurring jobs (idempotent registration), and **two overlapping executions** of
`piq-eod-indexing-daily` (10004 11:41:51.307–11:41:53.057; 10005 11:41:51.520–11:41:54.410).

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0216` | `P2` | A second replica and an operator trigger, so the scale claim can be observed | `DONE` |
| `WI-0217` | `P2` | A replica guard the probe can see (database application lock) | `DONE` |

#### The harness (`DEC-159`)

* `WI-0216` | `P2` | **A second replica and a trigger**
  * *Description*: `compose.hosted.yaml` gains `api-b` (`extends: api`, `ports: !override ["5101:8080"]`) so a second replica is one
    command; `POST /api/scheduler/trigger/{jobId}` (`Administration.Manage`, known ids only) enqueues a recurring job now, which
    is what let the same job be triggered on both replicas at once. The observation is the `HangFire.State` timeline.
  * *Acceptance Criteria*: both replicas answer; **2** Hangfire servers register; the recurring set stays **7** (not 14); the
    trigger is refused to anonymous (401) and to a portfolio manager (403); the probe can be repeated from the record.
  * *Status*: `DONE` (WAVE-3.34, 2026-12-06)
  * *Evidence*: `api-b`, `SchedulerEndpoints`; `SchedulerTriggerRouteTests` (**401**, **403**); probe: both `/health` 200, 2
    servers, 7 recurring jobs, two triggers accepted; image `piq/webapi:3.3.41`.

#### The finding (`PROPOSED`)

* `WI-0217` | `P2` | **The concurrency guard does not serialise two replicas**
  * *Evidence*: two triggers of `piq-eod-indexing-daily`, one per replica, both `Processing` at the same instant and overlapping
    for ~1.5 s. `DEC-155` claimed otherwise; that claim is now marked falsified.
  * *First step*: establish why `[DisableConcurrentExecution]` did not hold — whether the filter reaches the invoked method, whether
    the lock resource differs per job, or whether the SQL storage's distributed lock is reached at all (`HangFire.Lock` was never
    observed holding a row) — then replace it with a mechanism this probe can pass.
  * *Trigger*: before any deployment runs more than one replica.

---
### WAVE-3.35: A Guard the Probe Can See (`EPIC-104`, `EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.35` — single wave, opened 2026-12-06 on the lead's "work on wi-0217"; entry item
`WI-0217`, last allocated `WI-0217`.
*Focus*: replace the guard that failed with one the probe can observe — a SQL Server application lock per job, a replica that
loses it skips the run and says so. **No table, migration, package or capability change.**
*Wave Status*: `IN PROGRESS` — the lock and the guard are delivered and proven in isolation; the two-replica probe **still** shows an
overlap, and the cause is the open finding. `WI-0217` was `IN PROGRESS` at this point; **do not run two replicas with the scheduler** until it is
answered. Unit **796 passed / 0 failed**; integration **179 passed / 0 failed**; smoke **14 claims**; image `piq/webapi:3.3.43`; seam
**7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0217` | `P2` | A replica guard: a database application lock, with the end-to-end path still unproven | `IN PROGRESS` |

#### The guard (`DEC-160`)

* `WI-0217` | `P2` | **The database lock and the skipping replica**
  * *Description*: `ISchedulerJobLock`/`SqlServerSchedulerJobLock` take `sp_getapplock` (exclusive, session-scoped, timeout 0) named
    `piq-scheduler:{jobId}`, read as a value so a defaulted return code cannot fail open; `SchedulerJobGuard` runs the job only when
    the lock is won and otherwise returns the empty result with *"Another replica is running …; this replica skipped its run."* Every
    entry point in `PiqScheduledJobs` is guarded.
  * *Status*: `IN PROGRESS` — the lock is proven; the end-to-end path is not.
  * *Evidence*: `SchedulerJobGuardTests` (2: a winner runs, a loser does no work and says so); `SchedulerJobLockTests` (the second
    acquisition of one name is refused, the lock is granted again after release — against the real system of record); unit **796**,
    integration **179**; probe: two triggers still overlapped and **neither replica logged the skip line** — the open finding.

#### The open finding

* *What is proven*: the lock refuses a second holder, and the guard's decision is pinned by unit facts.
* *What is not*: that the deployed entry point enters the guard — no skip line appeared in either replica's log during the probe.
* *Next diagnostic*: a log line at the start of the guarded path (or a returned-row counter) to see whether the guard is entered; and
  the executing `ServerId` from the succeeded state to see which replica ran which job.

---
### WAVE-3.36: Measuring the Guard (`EPIC-104`, `EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.36` — a measurement session on `WI-0217`, opened 2026-12-06 on the lead's "work on wi-0217";
entry item `WI-0217`.
*Focus*: answer the open finding from `WAVE-3.35` with measurements instead of theory — is the deployed entry point entering the guard,
and what does the database lock answer? **No table, migration, package or capability change.**
*Wave Status*: `DONE` — the lock is transaction-scoped and proven by contention; the guard is entered on both replicas and honours the
lock; the earlier "overlap" was a `Processing`-timestamp artefact and the runs were sequential (`DEC-161`). Unit **796 passed / 0
failed**; integration **179 passed / 0 failed**; smoke **14 claims**; image `piq/webapi:3.3.45`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0217` | `P2` | A replica guard the probe can see — measurement pass | `DONE` |

*Measurement*: see `docs/validation/validation-index.md` § "`WI-0217` measurement, third pass". The scheduler may now run on more than one
replica: the application lock is the enforcement and the skip reason is the observable.

---
### WAVE-3.37: Purge a Tracked Ticker (`EPIC-111`, `EPIC-104`)

*Session Context*: `Session: Stage-3-Wave-3.37` — single wave, opened 2026-12-06 by `DEC-153` (accepted) on the lead's "work on
wi-0196, dec-153"; entry item `WI-0196`, last allocated `WI-0217`.
*Focus*: the administrator's erasure act — one ticker, its dependent rows, its search documents and its catalog payloads — confirmed by
the ticker typed by hand, cascaded across the three stores, and audited with one statement. **No new table, package or
security-configuration change.**
*Wave Status*: `DONE` — `WI-0196` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3-37.md`). Release **0 warnings / 0 errors**; unit **799 passed / 0 failed**; integration **183 passed / 0 failed**;
render **15 routes / 107 assertions** as `pm` (**14 / 82** as `analyst`); smoke **14 claims**; image `piq/webapi:3.3.47`; seam **7 checks,
exit 0**. Probe: AAPL onboarded, then purged as administrator — `Purged`, **404** afterwards, and **0** rows in `Opportunities`,
`TradeBars` and `SecurityIdentities`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0196` | `P2` | Purge a tracked ticker and its dependent rows (administrator, irreversible) | `DONE` |

#### The erasure (`DEC-153`)

* `WI-0196` | `P2` | **Purge, across the three stores, confirmed by the ticker**
  * *Description*: `DELETE /api/opportunities/{id}?confirm=SYMBOL` under `Administration.Manage`; a confirmation that does not name the
    ticker is **400** and destroys nothing; the service removes the PostgreSQL documents, purges the catalog payloads and then deletes
    the relational aggregate (cascades), auditing the act with one statement. The client shows a **Purge this ticker** panel only to
    `Administration.Manage`, requires the ticker typed, and leaves the page on success.
  * *Acceptance Criteria*: an administrator purges a ticker and the answer reports `Purged` with counts; the record is gone from all three
    stores; a wrong confirmation is 400 and the record survives; unknown id 404; anonymous 401; `pm` 403 (archive is theirs); the client
    never offers purge to `pm`/`analyst`; no new table, package or security-configuration change.
  * *Status*: `DONE` (WAVE-3.37, 2026-12-06)
  * *Evidence*: `IOpportunityPurgeService`/`OpportunityPurgeService` (documents → catalog → cascade, one audit statement); the route;
    `PurgeOpportunityAsync` + the gated panel; **3 unit + 4 integration facts** (delete path, unsigned refusal, panel capability,
    401/403/404/400-and-nothing-destroyed); render **15 / 107** as `pm` (no purge panel) and **14 / 82** as `analyst`; probe: AAPL
    purged — `documents=0`, `artifacts=2`, then **404** and **0** rows in all three tables; image `piq/webapi:3.3.47`.
  * *Known limit*: memory records have no delete-by-opportunity (`WI-0072`), so the memory projection may retain summaries until it lands.

---
#### Refinement · The erasure act is an icon that expands (`WI-0218`, `WAVE-3.37` refinement)

*Session Context*: `Session: Stage-3-Wave-3.37-Refinement` — opened 2026-12-06 on the lead's "put the purge as an icon option that will
expand the panel instead of having it always opened". It refines the delivered purge (`DEC-153`) without reopening it.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0218` | `P2` | The purge is an icon that expands the panel, collapsed by default | `DONE` |

* `WI-0218` | `P2` | **An icon, not a panel**
  * *Description*: the detail page offers a trash glyph (`data-action="purge-toggle"`, `aria-expanded`, `title="Purge this ticker"`) in
    the header for a principal holding `Administration.Manage`; the panel renders only when expanded (`CanPurge && purgeOpen`), carries a
    close control (`data-action="purge-collapse"`), and keeps the typed-ticker confirmation and the destructive button inside it.
  * *Status*: `DONE` (WAVE-3.37 refinement, 2026-12-06)
  * *Evidence*: `OpportunityDetail.razor` toggle + panel; `.piq-icon-button` styles; `OpportunityPurgeTests` markup facts (toggle, collapsed
    gating, `aria-expanded`); the render check gains an **admin** run: **16 routes / 110 assertions**, including "the purge panel stays
    collapsed until the icon is used" and "the icon expands the purge panel"; `pm` **15 / 107** without the icon, `analyst` **14 / 82**;
    image `piq/webapi:3.3.49`.

---
### WAVE-3.54: The Tier-Aware Fill Schedule (`EPIC-105`, `EPIC-104`)

*Session Context*: `Session: Stage-3-Wave-3.54` — opened 2026-12-12 on the lead's "work on the tier-aware fill schedule": spend the day's calls
across tickers instead of one at a time. Entry item `WI-0237`, last allocated `WI-0236`.
*Focus*: allocate the remaining budget across the tracked tickers in need order, and execute only what fits. **No schema change**; two routes,
one under `Opportunity.Read` and the run under `Administration.Manage`.
*Wave Status*: `DONE` — `WI-0237` complete and validated 2026-12-12 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3.54.md`). Release **0 warnings / 0 errors**; unit **827 / 0**; integration **193 / 0**; render **20 routes / 132
assertions** as `admin`, **19 / 126** as `pm`, **18 / 97** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.74`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0237` | `P2` | The remaining calls are allocated across tickers in need order | `DONE` |

#### What changed

* `WI-0237` | `P2` | **The schedule**
  * `FillSchedulePlanner` (pure): candidates + policy decision + clock → entries in **need order** (no bars → no filings → no statements →
    stale series → short history, symbol tie-break), each planned against the budget **after** the earlier tickers spent theirs.
  * `GET /api/opportunities/fill/schedule` reads it (no provider call); `POST …/fill/schedule` executes it under `Administration.Manage`.
  * **Tier-aware fill schedule** on the Opportunities page: planned calls, remaining, renewal, runnable/deferred counts, the first ten entries,
    and the administrator's **Run the fill schedule**.
  * `ITrackedTickerReader` moved to the application registrations — the schedule needs it whether or not the scheduler is enabled (a startup
    failure proved it).
* *Probe*: free tier → 7 tickers in need order (AAPL and *SEC PRESS RELEASES* 190; SMOKE-ZZ and TSM 115; NVDA 35; AMZN and MSFT 25), **all
  deferred**, planned **0**, run filled **0** and attempted nothing. Professional (500) → planned **36**, run filled **7** tickers and wrote
  **4 001** rows, with each ticker's refusals named (Yahoo snapshot 429; the fixture and the news-feed symbol refused by both providers).

---
### WAVE-3.53: The Plan Before the Button (`EPIC-105`, `EPIC-106`)

*Session Context*: `Session: Stage-3-Wave-3.53` — opened 2026-12-12 on the lead's "work on this" for the suggested next step of `WAVE-3.52`:
show the fill plan on the detail page **before** the button is pressed. Entry item `WI-0236`, last allocated `WI-0235`. The session also
remediated two new high-severity dependency advisories (`DEC-170`) that blocked the build.
*Focus*: the plan is visible before the act, and the gate is green again without suppressing it. **No schema or capability change.**
*Wave Status*: `DONE` — `WI-0236` complete and validated 2026-12-12 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3-53.md`). Release **0 warnings / 0 errors**; unit **822 / 0**; integration **193 / 0**; render **20 routes / 131
assertions** as `admin`, **19 / 125** as `pm`, **18 / 96** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.73`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0236` | `P2` | The fill plan is visible on the detail page before the act | `DONE` |

#### What changed

* `WI-0236` | `P2` | **The plan before the button**
  * The detail page reads `GET /api/opportunities/{id}/fill/plan` with the record, and again whenever the history span changes
    (`@bind:after`), so the block always describes the action as it would run now.
  * The block (`[data-action=fill-plan]`, `data-piq-plan-cost`) states **planned calls, the tier's remaining calls and the renewal**, then each
    step as *runs (N calls)*, *already current*, or *deferred — reason*. A reader sees "0 calls, nothing to do" or "5 calls, 3 will be deferred"
    without spending anything.
  * Probe (AMZN): `planned 0, remaining 0`; refresh **deferred — "renews at 2027-01-01"**; filings and history **already current**.
* `DEC-170` | **Security remediation** (lead-approved twice): the .NET 10 family moved to **10.0.16**, which cleared the transitive
  `Microsoft.Extensions.Validation` advisory, and `Microsoft.Bcl.Cryptography` pinned at **10.0.16** in WebAPI and both test projects, which
  cleared the second advisory. The audit gate stays on.
* *Evidence*: render assertion **`[data-action=fill-plan]`** on the detail route (pm **19 / 125**); the live plan probe; Release build
  **0 warnings / 0 errors** after the remediation.

---

### WAVE-3.55: The Schedule Should Not Pay for What Cannot Be Filled

*Session Context*: opened 2026-12-12 by `DEC-172` (accepted) after `WAVE-3.54`'s probe spent budget on `SMOKE-ZZ` (the render fixture) and
`SEC PRESS RELEASES` (a news feed recorded as an opportunity), both refused by every provider. Entry item `WI-0238`, last allocated `WI-0237`.
*Focus*: a tracked row that is not a tradable security must not consume the tier's calls, and the recognition rule must rest on recorded
evidence rather than on an empty record. **No schema, migration or capability change.**
*Wave Status*: `DONE` — `WI-0238` complete and validated 2026-12-12 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3-55.md`). Release **0 warnings / 0 errors**; unit **829 / 0**; integration **193 / 0**; render **20 routes / 132
assertions** as `admin`, **19 / 126** as `pm`, **18 / 97** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.76`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0238` | `P2` | Non-security tracked rows are excluded from the fill schedule | `DONE` |

#### The question the decision must answer

* **How is a non-security row recognised?** A missing bar series is also a *new* ticker, so absence alone cannot exclude one; candidates are the
  ingestion record's repeated refusals, an identity that never resolved a quote, or an explicit flag on the opportunity.
* **What happens to the existing rows?** The fixture must stay for the smoke and render gates (DEC-118); the news-feed row should probably be
  archived rather than filled.
* **Acceptance**: the schedule's plan names excluded rows and why, and a probe shows the budget spent only on fillable tickers.
### WAVE-3.52: Smart Fill: Plan Inside the Tier (`EPIC-105`, `EPIC-104`)

*Session Context*: `Session: Stage-3-Wave-3.52` — opened 2026-12-08 by `DEC-169` (accepted) on the lead's direction to make the fill work within
each subscription's capabilities and limits instead of being refused; entry item `WI-0235`, last allocated `WI-0234`.
*Focus*: a fill reads the tier's budget and the record's state first, skips what is fresh, shrinks history to what fits, and attempts nothing it
cannot pay. **No schema, package or capability change** (one read route under `Opportunity.Read`).
*Wave Status*: `DONE` — `WI-0235` complete and validated 2026-12-08 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3-52.md`). Release **0 warnings / 0 errors**; unit **822 / 0**; integration **193 / 0**; render **20 routes / 130
assertions** as `admin`, **19 / 124** as `pm`, **18 / 96** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.71`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0235` | `P2` | A fill plans itself inside the tier and attempts nothing it cannot pay | `DONE` |

#### The rules

* **Plan first**: `GET /api/opportunities/{id}/fill/plan` answers each step's decision (Run / SkipFresh / Defer), its cost and its reason,
  reading no provider.
* **Skip what is fresh**: recent bars + statements + segments + news ⇒ the refresh is skipped; a filing capture within a week ⇒ skipped;
  recorded sessions covering the span (200/year) ⇒ history skipped.
* **Shrink what does not fit**: history runs for the years the budget can still pay, naming the reduction.
* **Attempt nothing that cannot be paid**: a step the budget cannot afford is **deferred** with the **binding** renewal (the month when the
  month is spent, the later of the two when both are).
* **Report the plan**: each step reports ran/current/deferred, with rows and refusals.

#### Probe

| Tier / record | Plan | Fill |
| :--- | :--- | :--- |
| Free (0 remaining), AMZN filled and fresh | 3 steps: refresh **SkipFresh**, filings **SkipFresh**, history **SkipFresh**; **planned 0** | nothing attempted, **no refusal** |
| Free, AMZN with a missing history span (before the freshness rule) | history **Defer**, "renews at 2027-01-01" (the **month**, not the day) | nothing attempted |
| Professional (476 remaining) | history **Run** (5 calls) | history step ran; spent 5 of the planned 5 |

* *Evidence*: `FillPlannerTests` (5 facts); `FillStateReader` reads counts and timestamps only; the plan route; the detail note explains each
  step; image `piq/webapi:3.3.71`.

---
### WAVE-3.51: Fill the Record, Then Assess (`EPIC-105`, `EPIC-104`)

*Session Context*: `Session: Stage-3-Wave-3.51` — opened 2026-12-08 by `DEC-168` (accepted) on the lead's report that a tracked ticker
(AMZN) held no events and the multi-factor radar reported nothing; entry items `WI-0233` and `WI-0234`, last allocated `WI-0232`.
*Focus*: one action that fills whatever a record is missing, and one that records the assessment the radar reports. **No schema or package
change** (one new route under an existing capability).
*Wave Status*: `DONE` — `WI-0233`/`WI-0234` complete and validated 2026-12-08 (validation: `docs/validation/validation-index.md`; closure
record: `docs/handoff/Wave-3-51.md`). Release **0 warnings / 0 errors**; unit **819 / 0**; integration **193 / 0**; render **20 routes / 130
assertions** as `admin`, **19 / 124** as `pm`, **18 / 96** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.68`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0233` | `P2` | One action fills whatever a record is missing, step by step | `DONE` |
| `WI-0234` | `P2` | The dashboard records the assessment the radar reports | `DONE` |

#### What changed

* `WI-0233` | `P2` | **Fill the record**
  * `POST /api/opportunities/{id}/fill?years=N` (`Opportunity.Update`) runs the refresh, the history backfill and the filing capture through
    the existing services — so the single ingestion hand and the tier budget keep applying — and returns a **step report**: what each step
    wrote and any refusal.
  * **Fill the record** on the detail page reports the steps; a refused source is named, not hidden.
  * *Probe*: AMZN went from **0 bars** to **1 175 bars**, **75** statement periods, **3** segments, **20** news rows and **87** filing rows.
* `WI-0234` | `P2` | **Run assessment**
  * **Run assessment** on the dashboard (`Analytics.Execute`), offered whether or not an aggregate exists yet; it posts the assessment and
    reloads the recorded metrics.
  * *Probe*: AMZN's assessment recorded **opportunity 47.33**, **risk 100**, **confidence 55**, **predictability 18.9** over **3 of 7**
    dimensions, fingerprint `4abb9908…`; `/metrics` afterwards reports those scores with `latestAssessment` set — the radar has something to
    show.
* *Evidence*: `OpportunityFillServiceTests` (2 facts: every step reported with its refusals and total; unknown opportunity → not found);
  render assertions **`[data-action=fill-record]`** (detail) and **`[data-action=run-assessment]`** (dashboard); the live probe above.

---
### WAVE-3.50: The Filing Subject and the Market Answer (`EPIC-105`, `EPIC-104`)

*Session Context*: `Session: Stage-3-Wave-3.50` — opened 2026-12-07 by `DEC-167` (accepted) on the lead's direction "work on a, and b":
re-capture the filing index so old rows gain their items and address, and state the market's reaction. Entry items `WI-0231` and `WI-0232`,
last allocated `WI-0230`.
*Focus*: a filing can be re-captured on demand and an event states the reaction recorded bars measured. **No schema, package or capability
change** (one new route under an existing capability).
*Wave Status*: `DONE` — `WI-0231`/`WI-0232` complete and validated 2026-12-07 (validation: `docs/validation/validation-index.md`; closure
record: `docs/handoff/Wave-3-50.md`). Release **0 warnings / 0 errors**; unit **817 / 0**; integration **193 / 0**; render **20 routes / 127
assertions** as `admin`, **19 / 122** as `pm`, **18 / 95** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.66`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0231` | `P2` | The filing index is re-capturable, and the event carries its address | `DONE` |
| `WI-0232` | `P2` | An event states the reaction its recorded bars measured | `DONE` |

#### What changed

* `WI-0231` | `P2` | **Re-capture and address**
  * *Route*: `POST /api/opportunities/{id}/refresh/filings` (`Opportunity.Update`) reads the last 90 days through the provider-agnostic
    path and the single ingestion hand; the answer names rows written and any refusal, including the refresh budget's own.
  * *Surface*: **Re-capture filings** on the detail page.
  * *Payload*: the summary now names the filer, the form's meaning, the **items** it covers and the filing's **SEC address**, so the
    timeline can offer the link from the payload it already receives.
  * *Probe*: MSFT, 85 filing rows written; the 2026-11-05 8-K reads as covering **5.02 Departure or appointment of directors or officers**
    and carries `https://www.sec.gov/Archives/edgar/data/0000789019/000119312526448357/d177209d8k.htm`.
* `WI-0232` | `P2` | **The reaction**
  * *Arithmetic*: `PiqEventReactions.TryCompute` — the first session strictly after the event, the change from the last close before it, and
    that session's volume against the previous twenty. `null` when the series cannot answer.
  * *Probe*: the same 8-K — next session **2026-11-06**, **−0.99%**, volume **1.07×** the 20-session average.
  * *Surface*: the entry's impact line becomes `Next session: −0.99% · volume 1.07× the 20-session average (6 Nov 2026).`; the dashboard
    passes the bars it already holds.
* `WI-0232` | `P2` | **One entry per filing**: the timeline keeps the richer of two captures of the same filing (same date, same form).
* *Evidence*: `PiqEventReactionTests` (6 facts: first session, sign, quiet versus heavy, no session after, timeline line, dedupe);
  `SecEdgarConnectorTests`/`FilingEventTimelineTests` updated to the enriched contract; render assertion **`[data-action=refresh-filings]`**
  for `Opportunity.Update`; live probe above.

---
### WAVE-3.49: An Entry a Reader Can Use (`EPIC-105`, `EPIC-106`)

*Session Context*: `Session: Stage-3-Wave-3.49` — opened 2026-12-07 by `DEC-166` (accepted) on the lead's report that the 8-K entry in the
event impact timeline was "not that informative", and the direction that **every** entry must be practical; entry item `WI-0230`, last
allocated `WI-0229`.
*Focus*: a timeline entry states what happened, when, by whom and why, keeps identifiers in a details line, and says **"not yet measured"**
instead of printing a placeholder. **No schema, package or capability change.**
*Wave Status*: `DONE` — `WI-0230` complete and validated 2026-12-07 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3-49.md`). Release **0 warnings / 0 errors**; unit **811 / 0**; integration **193 / 0**; render **20 routes / 127
assertions** as `admin`, **19 / 121** as `pm`, **18 / 95** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.64`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0230` | `P2` | A recorded entry reads as an event: what, when, why, and what is unmeasured | `DONE` |

#### What changed

* `WI-0230` | `P2` | **Vocabulary, enrichment, presentation**
  * *Data*: `SecFilingVocabulary` maps forms and 8-K items to plain English; `SecEdgarPayloadReader` reads the filing's `items`, writes a
    human title ("8-K — Current report (material event)") and sentence ("Microsoft Corporation filed a current report (8-K) on 5 Nov 2026.
    It covers 2.02 …; 9.01 …"), and records the form, items, accession, document, company and filing URL in the search document metadata.
  * *Presentation*: `PiqTimeline` composes every entry — filing, event, recalibration, notification — into headline, sentence, chips,
    impact, details and link, **including rows recorded before this change** (the exact MSFT 8-K is pinned by a unit fact). It prints
    **"Impact not yet measured."** instead of "Classified Unclassified", and a date-only fact shows "5 Nov 2026".
  * *Surface*: `PiqEventTimeline` renders chips, the impact line, an **Open the filing on SEC** link when a URL was recorded, and a
    **Filing details** disclosure carrying the accession and document.
  * *Evidence*: `SecFilingVocabularyTests` (3) and `FilingEventTimelineTests` (3: the live legacy payload, an enriched payload, a measured
    classification); unit **811**; render assertions **"no timeline entry prints a placeholder classification (WI-0230)"**; image
    `piq/webapi:3.3.64`.

---
### WAVE-3.48: The Measure That Capped the Table (`EPIC-106`)

*Session Context*: `Session: Stage-3-Wave-3.48` — opened 2026-12-06 on the lead's clarification that the *"1 Recorded opportunities"* panel on the
Screening workbench should use **all available width** and is "not taking the opportunity of the available main panel width"; entry item
`WI-0229`, last allocated `WI-0228`.
*Focus*: a page carrying a long table may use the whole main column, not the reading measure that suits prose. **No schema, package or
capability change.**
*Wave Status*: `DONE` — `WI-0229` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3.48.md`). Release **0 warnings / 0 errors**; unit **805 / 0**; integration **193 / 0**; render **20 routes / 126
assertions** as `admin`, **19 / 120** as `pm`, **18 / 94** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.63`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0229` | `P2` | A page with a long table uses the whole main column, not the reading measure | `DONE` |

#### The cap nobody could see

`PiqMainLayout.razor.css` declares `.piq-content { max-width: 78rem }` (1248 px). At the render check's 1280 px window the content measured
899 px, so the cap was not binding; on the lead's wider window it **is** — the panel stopped at the reading measure and left the available
width unused, which is exactly what "not taking the opportunity of the available main panel width" describes.

* `WI-0229` | `P2` | **Lift the measure only where a table needs it**
  * *Fix*: `markLongTables()` also toggles `piq-content-wide` on `.piq-content` when any table on the page overflows, and
    `article.piq-content.piq-content-wide { max-width: none }` lifts the measure for that page. A page of prose keeps 78rem. `:has()` was the
    first attempt and lost to the scoped stylesheet's `.piq-content[b-…]` rule in the check's browser; a class plus an element selector wins
    on every browser.
  * *Status*: `DONE` (WAVE-3.48, 2026-12-06)
  * *Evidence*: the marker and the rule; the render check's `screening-wide-table` route now asserts **`unbounded`** (the content carries
    `piq-content-wide` and its computed `max-width` is `none`) beside `marked`, `full-width` and `stretched` — render **20 / 126** as
    `admin`; image `piq/webapi:3.3.63`.

---
### WAVE-3.47: Every Panel in the Chain (`EPIC-106`)

*Session Context*: `Session: Stage-3-Wave-3.47` — a correction to `WAVE-3.46`, opened 2026-12-06 on the lead's clarification that the table
sits in an **inner panel** contained by the page's form/panel, so stretching only the outer one was the wrong target; entry item
`WI-0228`, last allocated `WI-0227`.
*Focus*: a table that overflows stretches **every** panel and zone between it and the page content, so the inner panel takes its parent's
full width and the parent takes its own. **No schema, package or capability change.**
*Wave Status*: `DONE` — `WI-0228` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3.47.md`). Release **0 warnings / 0 errors**; unit **805 / 0**; integration **193 / 0**; render **20 routes / 125
assertions** as `admin`, **19 / 119** as `pm`, **18 / 93** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.61`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0228` | `P2` | A long table stretches every panel between it and the page, not only the outer one | `DONE` |

#### The correction

`WAVE-3.46` marked the **section** that contained the table. The lead's structure is *page form/panel → inner panel → table*: the section was
already full width, and the **inner panel** stayed narrow, so the fix changed nothing visible. `markLongTables()` now walks **up** from the
table's wrap to the page content, adding `piq-long-table` to every `.piq-panel`/`.piq-zone` it passes — and clears the class from everything
first, so a table that shrinks does not leave a stretched ancestor behind. The CSS gives each marked panel `width: 100%`,
`max-width: none`, no side margins and `grid-column: 1 / -1`, with the panel's own padding as the margin.

* *Evidence*: `screening-wide-table` asserts **`marked`**, **`full-width`** and — new — **`stretched`**: every panel between the table and
  the page reports a parent-width gap of 0–1 px. Render **20 / 125** as `admin`; image `piq/webapi:3.3.61`.

---
### WAVE-3.46: The Table That Outgrew Its Panel (`EPIC-106`)

*Session Context*: `Session: Stage-3-Wave-3.46` — a presentation fix opened 2026-12-06 on the lead's report that a few panels with long
tables kept a fixed width; entry item `WI-0227`, last allocated `WI-0226`.
*Focus*: a panel whose table is wider than the panel takes the parent's full width and lets its cells wrap, while a compact table keeps its
look. **Only overflowing tables** are affected. **No schema, package or capability change.**
*Wave Status*: `DONE` — `WI-0227` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3.46.md`). Release **0 warnings / 0 errors**; unit **805 / 0**; integration **193 / 0**; render **20 routes / 124
assertions** as `admin`, **19 / 118** as `pm`, **18 / 92** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.60`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0227` | `P2` | A panel whose table overflows takes the full width and wraps | `DONE` |

#### The measurement and the fix

Measured on `/workbench/screening`, the panel *"1 Recorded opportunities"*: parent `899 px`, panel `899 px`, table wrap `862 px`, and the
table itself **2030 px** — the panel was full width, but the table stood far wider than it because every cell was `nowrap`, so it scrolled
horizontally and read as "fixed width".

* `WI-0227` | `P2` | **Mark, then stretch and wrap**
  * *Fix*: `piq-collapse.js` gains `markLongTables()` — a section whose table exceeds its wrap by more than 8 px gets `piq-long-table`; the
    CSS gives that section `grid-column: 1 / -1`, makes its table `table-layout: fixed` at `width: 100%`, and lets cells wrap with
    `overflow-wrap: anywhere`. Result: table `860 px` inside a `862 px` wrap, panel `899 px` of a `899 px` parent — full width, with the
    panel's own padding as the margin on both sides. Compact tables are untouched because they are never marked.
  * *Status*: `DONE` (WAVE-3.46, 2026-12-06)
  * *Evidence*: the marker in the module; the `piq-long-table` CSS; `CollapsiblePanelsTests` asserts the marker and the rules; the render
    check's `screening-wide-table` route asserts **`marked`** and **`full-width`** (render **20 / 124** as `admin`); image
    `piq/webapi:3.3.60` (build marker matches).

---
### WAVE-3.45: The Panel That Could Not Open Again (`EPIC-106`)

*Session Context*: `Session: Stage-3-Wave-3.45` — a defect fix opened 2026-12-06 on the lead's report that a collapsed panel could not be
reopened because the control disappeared; entry item `WI-0226`, last allocated `WI-0225`. It refines `WI-0222`'s collapse behaviour.
*Focus*: a collapsed panel keeps its control, and the reopen path is pinned by an instrument. **No schema, package or capability change.**
*Wave Status*: `DONE` — `WI-0226` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3.45.md`). Release **0 warnings / 0 errors**; unit **805 / 0**; integration **193 / 0**; render **19 routes / 122
assertions** as `admin`, **18 / 116** as `pm`, **17 / 90** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.58`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0226` | `P2` | A collapsed panel keeps its control and opens again | `DONE` |

#### The cause and the fix

* `WI-0226` | `P2` | **The hide rule hid the control**
  * *Cause*: the toggle is a **direct child of the section** (so it can be pinned to the section's corner), and the collapse rule hid
    `> :not(.piq-zone-header)` for zones and `> :not(h2)` for panels. The toggle matched both, so the moment a section collapsed its own
    control was hidden with the body — the panel could not be reopened.
  * *Fix*: both rules exclude `.piq-collapse-toggle`, and an explicit rule keeps it `display: inline-flex` while collapsed. The render
    check gains a `dashboard-reopen` route: it collapses the first section, asserts the control is still visible, clicks it again, and
    asserts the section is open and its body visible — the action writes its verdict to `data-piq-reopen-check`, which the assertion reads
    (it reports `reopenable`).
  * *Status*: `DONE` (WAVE-3.45, 2026-12-06)
  * *Evidence*: the two CSS rules; `CollapsiblePanelsTests` asserts the exclusion and the explicit `inline-flex`; the `dashboard-reopen`
    route (render **19 / 122** as `admin`); image `piq/webapi:3.3.58` (build marker matches).

---
### WAVE-3.44: Which Bundle Is This Tab Running (`EPIC-106`, `EPIC-104`)

*Session Context*: `Session: Stage-3-Wave-3.44` — opened 2026-12-06 on the lead's third report that the collapse control was still wrong on
the "Screening workbench · 1 Recorded opportunities" panel; entry item `WI-0225`, last allocated `WI-0224`. It is a **diagnosis** wave with
one product change: the bundle now says which build it is.
*Focus*: prove what the deployed page does, and make a stale tab impossible to confuse with a broken fix. **No schema, package or
capability change.**
*Wave Status*: `DONE` — `WI-0225` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3.44.md`). Release **0 warnings / 0 errors**; unit **805 / 0**; integration **193 / 0**; render **18 routes / 120
assertions** as `admin`, **17 / 114** as `pm`, **16 / 88** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.57`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0225` | `P2` | The shell carries its build marker, and the stylesheet is versioned | `DONE` |

#### What the page really does

A temporary diagnostic on `/workbench/screening` read the first zone ("Recorded opportunities") in a fresh browser and reported:

```
cls=piq-zone piq-zone-wide; pos=relative; togglePos=absolute; top=9.6px; right=9.6px;
rightGap=11; topGap=11; title=Recorded opportunities
after click: state=true; aria=false; children=HEADER:37,DIV:0,BUTTON:0,P:0,DIV:0,P:0
```

So the control **is** an icon, **is** 11 px from the panel's right edge and 11 px from its top (the title's line), and a click collapses the
body to zero height. The deployment is correct; the lead's tab was running the previous bundle (a Blazor WebAssembly tab keeps the module
it loaded until the page reloads).

#### What changed

* `WI-0225` | `P2` | **A marker and a versioned stylesheet**
  * *Description*: `<html>` carries `data-piq-build="3.3.57"`, Settings → About shows it as **Bundle build**, and the stylesheet link is
    `css/app.css?v=3.3.57` so a reload cannot reuse a heuristic-cached copy. With those, "the tab is stale" is a fact a reader can read, not
    a hypothesis.
  * *Status*: `DONE` (WAVE-3.44, 2026-12-06)
  * *Evidence*: the marker in the served shell; the versioned link; the About row; `PiqThemeContractTests` asserts both attributes; image
    `piq/webapi:3.3.57`.

---
### WAVE-3.43: The Fix That Reached the Browser (`EPIC-106`, `EPIC-104`)

*Session Context*: `Session: Stage-3-Wave-3.43` — opened 2026-12-06 on the lead's second report that the collapse control was still in the
same place and still not working, after `WAVE-3.42` was declared done; entry item `WI-0224`, last allocated `WI-0223`. It records a
**delivery defect**, not a code one.
*Focus*: make a fixed bundle actually reach the reader. **No schema, package or capability change.**
*Wave Status*: `DONE` — `WI-0224` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3.43.md`). Release **0 warnings / 0 errors**; unit **805 / 0**; integration **193 / 0**; render **18 routes / 120
assertions** as `admin`, **17 / 114** as `pm`, **16 / 88** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.56`; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0224` | `P2` | The client bundle is served no-cache, so a fixed asset cannot be tested stale | `DONE` |

#### Why the fix was invisible

* `WI-0224` | `P2` | **The delivery gap**
  * *Cause*: the bundle's assets are **unversioned** (`css/app.css`, `js/piq-collapse.js`, `dotnet.wasm`) and `UseStaticFiles` sent
    **no `Cache-Control`**, so a browser applied heuristic caching and could keep the previous build across a reload. Worse, a
    **Blazor WebAssembly tab keeps the JS module it loaded until the page itself is reloaded**: in-app navigation and a warm tab run the
    old module no matter what the server now serves. `WAVE-3.42` verified a **fresh** browser context (the render check), which is why it
    passed while the lead's tab did not.
  * *Fix*: `ClientBundleHosting` sets `Cache-Control: no-cache, must-revalidate` on every static response (the ETag keeps revalidation
    cheap), and the record states the operational rule: after a deploy, **reload the page** — in-app navigation is not a reload. Verified on
    the running host: the shell, `css/app.css` and `js/piq-collapse.js` all answer `no-cache, must-revalidate`.
  * *Status*: `DONE` (WAVE-3.43, 2026-12-06)
  * *Evidence*: the header change; live probe of the three responses; the gates are unchanged and green; image `piq/webapi:3.3.56`.

---
### WAVE-3.42: The Collapse Control and the Tables (`EPIC-106`, `EPIC-105`)

*Session Context*: `Session: Stage-3-Wave-3.42` — a defect-fix wave opened 2026-12-06 on the lead's report that the collapse control does
nothing and is not an icon at the far right of the title line, and that table styling was lost in the last updates; entry items
`WI-0222` and `WI-0223`, last allocated `WI-0221`. It refines `DEC-163` and repairs the shared table surface.
*Focus*: the collapse control becomes one delegated icon pinned to the section's **top-right corner — the title's own line** — and the
tables regain one shared look. **No schema, package or capability change.**
*Wave Status*: `DONE` — `WI-0222`/`WI-0223` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`;
closure record: `docs/handoff/Wave-3.42.md`). Release **0 warnings / 0 errors**; unit **805 passed / 0 failed**; integration **193 passed /
0 failed**; render **18 routes / 120 assertions** as `admin`, **17 / 114** as `pm`, **16 / 88** as `analyst`; smoke **14 claims**; image
`piq/webapi:3.3.55`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0222` | `P2` | The collapse control is an icon at the far right of the panel title line, and it works | `DONE` |
| `WI-0223` | `P2` | Every table keeps the shared styling | `DONE` |

#### What was wrong and what changed

* `WI-0222` | `P2` | **The control**
  * *Cause*: the first version appended the button to the section's header and attached a listener to that node; a Blazor re-render could
    replace the header's children, leaving a control that looked right and did nothing. On panels without a header the button landed in
    the section's flow, away from the title.
  * *Fix*: `piq-collapse.js` rewritten — **one delegated document listener** (a re-render cannot orphan it), the toggle appended to the
    section and **pinned to its top-right corner** by CSS (`position: absolute; top/right`), the section made the positioning context, and
    the state remembered per identity and page as before. The render check now asserts the placement geometrically (within 28 px of the
    section's right edge and of the title's line), that a click collapses it, that the body element is hidden, and that
    `aria-expanded=false`.
* `WI-0223` | `P2` | **The tables**
  * *Cause*: the artifact and catalog tables introduced in `WAVE-3.40`/`3.41` carried only their own class, and a rewrite of the CSS tail
    dropped the shared rules they relied on.
  * *Fix*: one shared block styles `.piq-table`, `.piq-artifact-table` and **any table inside a panel** identically — collapsed borders,
    cell padding, uppercase muted headers, hover row, no trailing border — and both new tables now sit in a `.piq-table-wrap` with the
    `piq-table` class. The render check asserts computed styles (`text-transform: uppercase`, letter-spacing, header background,
    `border-collapse: collapse`, non-zero cell padding) on the administrator's catalog.

---
### WAVE-3.41: The Administrator's Catalog (`EPIC-105`, `EPIC-104`)

*Session Context*: `Session: Stage-3-Wave-3.41` — single wave, opened 2026-12-06 by `DEC-165` (accepted) on the lead's "do 3"; entry item
`WI-0221`, last allocated `WI-0220`.
*Focus*: an administrator sees the catalog across every tracked opportunity and can delete **one** artifact, confirmed by its file name,
audited, never presented as the whole-record purge. **No table, migration, package or capability change.**
*Wave Status*: `DONE` — `WI-0221` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-3-41.md`). Release **0 warnings / 0 errors**; unit **805 passed / 0 failed**; integration **193 passed / 0 failed**; render **18 routes / 116 assertions** as `admin`, **17 / 112** as `pm`, **16 / 86** as `analyst`; smoke **14 claims**; image `piq/webapi:3.3.54`; seam **7 checks, exit 0**. Probe: a throwaway ticker (TSLA) listed **2** artifacts in the administrator catalog, a wrong confirmation answered **400**, the right one removed **exactly one** (7 861 B) and left the other, and the ticker was purged afterwards.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0221` | `P2` | An administrator lists the catalog across opportunities and deletes one artifact | `DONE` |

#### The administrator's view (`DEC-165`)

* `WI-0221` | `P2` | **Cross-opportunity list and single-artifact delete**
  * *Description*: `GET /api/catalog/artifacts` under `Administration.Manage` lists every artifact across the tracked opportunities with its
    ticker, newest first, filterable by opportunity and category; `DELETE …/artifacts/{category}/{fileName}?confirm={fileName}` removes one
    artifact when the confirmation names its file, audits the act, and answers 400 on a mismatch (nothing deleted) or 404 when the catalog
    holds no such artifact. The client adds an administrator-only **Catalog** page with the list, filters and a per-row delete.
  * *Acceptance Criteria*: an administrator sees the artifacts of every tracked opportunity; a wrong confirmation is 400 and deletes
    nothing; a correct one removes exactly that artifact and leaves the rest; unknown opportunity/category/artifact is 404; `pm` and
    `analyst` are 403; anonymous 401; the page is never offered to a reader; no table, migration, package or capability change.
  * *Status*: `DONE` (WAVE-3.41, 2026-12-06)
  * *Evidence*: `CatalogEndpoints` (`GET /api/catalog/artifacts`, `DELETE …/artifacts/{category}/{fileName}`) under
    `Administration.Manage`; `CatalogArtifact` contracts, `GetCatalogArtifactsAsync`/`DeleteCatalogArtifactAsync` and the administrator
    **Catalog** page (nav-gated); **2 unit + 5 integration facts**; render **18 / 116** as `admin`, **17 / 112** as `pm`,
    **16 / 86** as `analyst`; probe: TSLA → 2 artifacts, wrong confirm **400**, right one removed exactly one (7 861 B), ticker purged;
    image `piq/webapi:3.3.54`. Full evidence: `docs/validation/validation-index.md` § `WAVE-3.41`.

---
### WAVE-3.40: The Catalog Viewer (`EPIC-105`, `EPIC-106`)

*Session Context*: `Session: Stage-3-Wave-3.40` — single wave, opened 2026-12-06 by `DEC-164` (accepted) on the lead's "do 2" (the
per-opportunity catalog viewer, item 2 of the discussion); entry item `WI-0220`, last allocated `WI-0219`.
*Focus*: a reader can see **what the platform actually fetched** for an opportunity — the raw artifacts the content catalog recorded — and
preview or download one, without the platform ever rendering a third party's document. **No table, migration, package or capability
change.**
*Wave Status*: `DONE` — `WI-0220` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3.40.md`). Release **0 warnings / 0 errors**; unit **803 passed / 0 failed**; integration **188 passed / 0 failed**;
render **16 routes / 111 assertions** as `pm`, **17 / 114** as `admin`, **15 / 85** as `analyst`; smoke **14 claims**; image
`piq/webapi:3.3.52`; seam **7 checks, exit 0**. Probe: MSFT lists **6** artifacts; the first downloads at **185 698 B** with
`application/json`, matching its listed size.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0220` | `P2` | A reader can list, preview and download the raw artifacts of one opportunity | `DONE` |

#### The viewer (`DEC-164`)

* `WI-0220` | `P2` | **List, preview, download**
  * *Description*: `IContentCatalog.ListAsync(opportunityId)` enumerates the catalog's metadata leaves (no schema change);
    `GET …/artifacts` lists them and `GET …/artifacts/{category}/{fileName}` serves the bytes as an attachment under
    `Opportunity.Read`. The client adds a **Sources & artifacts** panel (collapsible, `DEC-163`) with category, file, size, stored
    instant, a text preview under 32 KB and a browser download; a single read is capped at 25 MB.
  * *Acceptance Criteria*: a reader sees every artifact the catalog recorded, newest first; the list is an empty array when nothing was
    recorded; one artifact's bytes match its recorded size and media type; an unknown opportunity or category is 404; anonymous is 401;
    no HTML is rendered inline; no table, migration, package or capability change.
  * *Status*: `DONE` (WAVE-3.40, 2026-12-06)
  * *Evidence*: `ListAsync` on the contract and the Edam adapter; the two routes; `OpportunityArtifact` contracts and client reads; the
    panel and `piq-download.js`; `ArtifactViewerTests` (1) and `ArtifactViewerRouteTests` (4: 401, 404 unknown, array for a known
    opportunity, 404 unknown category); probe: **6 artifacts** for MSFT (SEC filings JSON 185 698 B, segments XML 7 251 916 B,
    companyfacts JSON 4 938 072 B, Yahoo chart 3 365 B, …), first download **200 / 185 698 B / `application/json`**; image
    `piq/webapi:3.3.52`.

#### Next wave, seeded

`WAVE-3.41` (the admin-wide catalog with single-artifact delete, `WI-0221`, `DEC-165`) keeps its seed at
`docs/handoff/Wave-3-41-Kickoff.md`; the deletion needs explicit sign-off.

---
### WAVE-3.39: Every Panel Collapses (`EPIC-106`, `EPIC-111`)

*Session Context*: `Session: Stage-3-Wave-3.39` — single wave, opened 2026-12-06 by `DEC-163` (accepted) on the lead's "for collapsible
panels - it should be everywere"; entry item `WI-0219`, last allocated `WI-0218`.
*Focus*: every panel and zone collapses, through **one behaviour** rather than thirty hand-written toggles, open by default, remembered
per reader, expanded for print. **No page markup, schema, package or capability change.**
*Wave Status*: `DONE` — `WI-0219` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3-39.md`). Release **0 warnings / 0 errors**; unit **802 passed / 0 failed**; integration **184 passed / 0 failed**;
render **17 routes / 113 assertions** as `admin`, **16 / 110** as `pm`, **15 / 85** as `analyst`; smoke **14 claims**; image
`piq/webapi:3.3.50`; seam **7 checks, exit 0**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0219` | `P2` | Every panel and zone collapses, open by default, remembered per reader | `DONE` |

#### The behaviour (`DEC-163`)

* `WI-0219` | `P2` | **One module, every section**
  * *Description*: `wwwroot/js/piq-collapse.js` enhances `section.piq-zone` and `section.piq-panel` with a header toggle
    (`aria-expanded`, *Expand/Collapse <title>*), remembers the state per identity and page in `localStorage`, keeps the title visible when
    collapsed, opens everything for print, and re-applies itself after a Blazor render through a `MutationObserver`. The shell imports it
    and restarts it on navigation.
  * *Acceptance Criteria*: every zone and panel on every page gets a toggle without page markup changing; sections start open; the title
    remains visible when collapsed; the state survives navigation and reload; print shows everything; keyboard and screen readers get the
    state; no schema, package or capability change.
  * *Status*: `DONE` (WAVE-3.39, 2026-12-06)
  * *Evidence*: the module, `.piq-collapse-toggle`/`.piq-collapse-header` styles, the shell host; `CollapsiblePanelsTests` (**3 facts**:
    selector and persistence, the shell host, the collapsed/print rules); the render check's `dashboard-collapse` route (open by default,
    collapsed by the toggle, `aria-expanded=false`) — **admin 17 / 113**, `pm` **16 / 110**, `analyst` **15 / 85**; image
    `piq/webapi:3.3.50`.

#### Next waves, seeded

The lead asked for **2** (the per-opportunity catalog viewer) and **3** (the admin-wide catalog, with delete) after this. Their seeds are
`docs/handoff/Wave-3-40-Kickoff.md` (catalog viewer) and `docs/handoff/Wave-3-41-Kickoff.md` (admin catalog and delete); each needs its own
decision (`DEC-164`, `DEC-165`).

---
### WAVE-3.38: A Complete Erasure (`EPIC-111`, `EPIC-104`)

*Session Context*: `Session: Stage-3-Wave-3.38` — single wave, opened 2026-12-06 by `DEC-162` (accepted) on the lead's "work on
wi-0072"; entry item `WI-0072`, last allocated `WI-0217`.
*Focus*: the purge takes the digital-memory records with it, closing the limit `DEC-153` recorded. **No table, migration, package or
capability change.**
*Wave Status*: `DONE` — `WI-0072` complete and validated 2026-12-06 (validation: `docs/validation/validation-index.md`; closure record:
`docs/handoff/Wave-3-38.md`). Release **0 warnings / 0 errors**; unit **799 passed / 0 failed**; integration **184 passed / 0 failed**;
render **15 routes / 107 assertions** as `pm` (**14 / 82** as `analyst`); smoke **14 claims**; image `piq/webapi:3.3.48`; seam **7 checks,
exit 0**. Probe: AMZN onboarded, a lesson recorded against it, then purged — `memoryRecordsDeleted = 1` and the memory read returned
**404** afterwards.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0072` | `P2` | The memory projection is purged with the ticker | `DONE` |

#### The scoped delete (`DEC-162`)

* `WI-0072` | `P2` | **Delete-by-opportunity for memory records**
  * *Description*: `IMemoryRepository.DeleteByOpportunityAsync(opportunityId)` removes every `MemoryRecord` attached to one opportunity
    and returns the count; `OpportunityPurgeService` calls it with the search and catalog deletions, before the relational aggregate;
    `MemoryRecordsDeleted` joins the purge result and its audit statement.
  * *Acceptance Criteria*: records attached to the opportunity are removed and the count is reported; no other opportunity's records are
    touched; a second call removes nothing; the purge's answer and audit name the count; no table, migration, package or capability
    change.
  * *Status*: `DONE` (WAVE-3.38, 2026-12-06)
  * *Evidence*: `DeleteByOpportunityAsync` on the contract and the PostgreSQL implementation; the purge call; **`MemoryPurgeTests`**
    (2 removed, 0 left, another opportunity's record intact); unit **799**, integration **184**; probe: AMZN + a lesson → purge →
    `memoryRecordsDeleted = 1`, memory read **404**; image `piq/webapi:3.3.48`.

---
### The Remaining "Remove" Request: Purge (`WI-0196`, delivered)

*Session Context*: none — recorded 2026-11-29 at the lead's request, "I need to be able to remove or archive a ticker
(symbol)". **Archive was delivered by `WAVE-3.21`** (`WI-0195`, `DONE`, `DEC-146` accepted); **purge remains `PROPOSED`** and
is awaiting a separate Level-1 decision, because it is destructive and irreversible; its seed is `docs/handoff/Wave-3-36-Kickoff.md`. No session is opened for it.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0195` | `P2` | Archive and restore a tracked ticker (the "remove" that keeps the record) | `DONE` |
| `WI-0196` | `P2` | Purge a tracked ticker and its dependent rows (administrator, irreversible) | `DONE` |

#### Why "remove" is two different acts

The platform has **no archive flag**. `SecurityIdentity.IsActive` is the *market's* "tradable" — the Yahoo reader sets it
true and `CanonicalIngestionService` ORs it into the row — so it cannot stand in for archived: the next provider fetch
would flip it back. The unique index on `SecurityIdentities.Symbol` means an archived row still owns its ticker; that is
what makes restore possible, and it makes re-onboarding the same symbol a decision rather than an insert.

**Archive** is the product meaning of "remove": the ticker leaves the list, ingestion stops polling it, the history stays
readable and it can be restored. **Purge** is an administrator's erasure act: it destroys the thesis audit, ingestion
provenance, notifications and history, and must also clean the PostgreSQL projection (documents have
`DeleteByOpportunityAsync`; memory records have no delete-by-opportunity) and the catalog
(`IContentCatalog.PurgeAsync` exists). The SQL model cascades on most child tables (`OnDelete(Cascade)` in 20
configurations) and `ConnectorIngestionRun` is deliberately `SetNull`.

#### Effort

| Work | Surface | Estimate |
| :--- | :--- | :--- |
| `WI-0195` archive + restore | migration (2 nullable columns on `Opportunities`), `OpportunityQueryFilter.IncludeArchived` + repository filter + `CountAsync`, read model (`ArchivedAt`/`ArchivedBy`), archive/restore service, `POST …/archive` and `POST …/restore` under `Opportunity.Update`, onboarding an archived symbol (restore vs 409), `TrackedOpportunityReader` + `MemoryMaintenanceJob` skip archived, client row action with confirmation and a **Show archived** filter, `DEC-090` amended for this second write | **1 wave / 1 session** (about the size of `WAVE-3.19`): ~18–22 files, **1 migration** (the 9th), ~15–20 unit + 6–8 integration facts, 1–2 render routes |
| `WI-0196` purge | `DELETE` route under `Administration.Manage`, typed-symbol confirmation, SQL cascade verification per table, PostgreSQL documents **and** memory-record cleanup, catalog `PurgeAsync`, audit-loss statement, integration facts, `DEC-090`/erasure posture | **2 waves / 2 sessions**; destructive, irreversible; depends on `WI-0072`'s cross-store consistency |

A **client-only "hide"** (a fourth browser key) is not an option: it would not stop ingestion, would not be shared, and
would look like a removal without being one.

#### Recommendation

Archive was delivered first — it is the reversible "remove" the request describes, and it keeps the record the platform
exists to keep (`WI-0195`, `WAVE-3.21`). Keep `WI-0196` `PROPOSED` with its trigger (a mistyped or duplicate symbol that
must not remain at all), and authorize it separately because it destroys audit history.

#### The decision archive needed (`DEC-146`, accepted)

Archive is a **Significant** change (a schema column), so the wave could not open on the analysis alone. `DEC-146` was
accepted on 2026-11-29 when `Session: Stage-3-Wave-3.21` opened: archive/restore as the meaning of "remove";
`ArchivedAt`/`ArchivedBy` and no new audit table; the `Opportunity.Update` capability (pm/admin) rather than a new one;
**adding an archived symbol restores it**; the list's default exclusion plus `includeArchived`; archived detail staying
readable; a repeat call answering 200 with the current state; and `IsActive` remaining the market's tradable flag, never
overloaded.

---
## 6. Stage 4: Valuation Discipline (PIQ 09) — `IN PROGRESS`

*Added 2026-12-12 from `docs/overview/PIQ 09 Ticker Price Calculation Methods.docx`. **The stage is in progress:**
`WAVE-4.1`, `WAVE-4.2`, `WAVE-4.3` and the presentation waves `WAVE-4.13`, `WAVE-4.15`, `WAVE-4.16` and `WAVE-4.17` are `DONE`;
the four methods (`WAVE-4.4`) are next. The design is `docs/architecture/PIQ-09-Ticker-Price-Calculation-Methods.md`; the
sequencing, decisions and traps are `docs/handoff/Stage-4-Valuation-Kickoff.md`. The stage opened when the lead accepted `D1`
(the charter framing) and `D2` (this stage) — `DEC-173` — the two Level-1 decisions nothing else may precede.*

| Wave ID | Epic ID | Epic Title | Focus Description | Status |
| :--- | :--- | :--- | :--- | :--- |
| `WAVE-4.1` | `EPIC-401` | The Valuation Input Record | Read what the record holds for each of PIQ 09's methods and name every absence. No provider call, no schema change | `DONE` |
| `WAVE-4.2` | `EPIC-401` | The Balance Sheet the Methods Need | Seven nullable statement facts (assets, liabilities, debt, cash, D&A, shares, DPS), the SEC mapping and the derivations that unblock EV, EBITDA and the asset floor. **Significant** | `DONE` |
| `WAVE-4.3` | `EPIC-401` | The Authored Assumptions | The analyst's own parameters, per method and per scenario, versioned, immutable and audited, with no defaults anywhere | `DONE` |
| `WAVE-4.4` | `EPIC-402` | The Four Methods | DCF with a measured sensitivity grid, the peer multiples, the Gordon DDM and the asset-based floor — each computing or naming its absence | `PROPOSED` |
| `WAVE-4.5` | `EPIC-403` | The Spectrum and the Recorded Assessment | Bear/base/bull per method, the equal-weighted scenario composite, the authored probabilities, dispersion and disagreement — recorded as one row with a fingerprint | `PROPOSED` |
| `WAVE-4.6` | `EPIC-404` | The Buy Arithmetic and the Staged Plan | The margin of safety, the maximum price and the tranche/instalment plan: arithmetic over authored numbers, labelled, and never an order | `DONE` |
| `WAVE-4.7` | `EPIC-405` | The Valuation Surface | The workbench and detail panels, the range strip, the sensitivity grid and the provenance footer, with render evidence | `DONE` |
| `WAVE-4.8` | `EPIC-406` | What Changed, and What Did Not | Reassessment as a comparison of recorded answers; the external consensus figure labelled as external | `DONE` |
| `WAVE-4.9` | `EPIC-407` | The Cup and the Handle | The pattern the updated §3.5 adds, measured over recorded bars as a **state and a geometry** with every tolerance named: rims, cup depth, U-shape, handle retracement and volume, pivot, projection and stop distance | `DONE` |
| `WAVE-4.10` | `EPIC-407` | The Pattern on the Chart | The shape drawn over the bars it was measured on — nothing recomputed in the browser, nothing drawn when the detection says it is not a pattern | `DONE` |
| `WAVE-4.11` | `EPIC-405`, `EPIC-408` | The Valuation Board | One row per tracked ticker — close, multiples, method values, bear/base/bull composite, weighted value, margin, maximum entry, required price change — plus the technical context and the entry tiers, in the shape of the sample workbook | `DONE` |
| `WAVE-4.12` | `EPIC-408` | The Workbook | The recorded assessment exported in the sample workbook's six-sheet layout, for a reader who wants Excel; provenance on every row | `DONE` |
| `WAVE-4.13` | `EPIC-105`, `EPIC-111` | Only What Exists | **One** server-side visibility predicate — a real ticker shape, not the platform fixture, an identity that resolved — applied to every read that lists or addresses an opportunity, so no user-facing surface ever shows a row that is not a useful security | `DONE` |
| `WAVE-4.14` | `EPIC-111` | The Space Between Controls | One rule for the space between controls that follow one another, applied to every panel and asserted geometrically by the render check — today `.piq-actions` is used twice and defined nowhere, so each cluster inherits whatever gap its parent happens to have | `DONE` |
| `WAVE-4.15` | `EPIC-105` | The Groups | A named set of tracked tickers, many-to-many, with an active / inactive / retired state and an audit — so a reader can work with a group instead of the whole store | `DONE` |
| `WAVE-4.16` | `EPIC-111`, `EPIC-105` | The Group Editor and Its Consumers | The editor as an **icon and a modal** — never a panel competing with the work — and the reads that take a group: the list, the fill schedule, the board and the cohorts | `PROPOSED` |
| `WAVE-4.17` | `EPIC-111` | The Panel Registry | Every main panel carries a stable key and a recorded state — `Draft`, `Visible`, `Retired` — so a panel under construction is seen by admin and dev only, and promoting it to general use is an audited act rather than a deployment | `PROPOSED` |

**Session plan.** One wave, one session, in order; each session opens at the item marked `READY` once the wave before it
has closed. `WAVE-4.4` is the only three-item wave and may split into `WAVE-4.4-Refinement` for `WI-0247` if its budget
is spent — declared at the time, not discovered at the close. `WAVE-4.8` is the only wave that can be dropped without
breaking a predecessor.

| Session | Waves | Grouping reason |
| :--- | :--- | :--- |
| `Session: Stage-4-Wave-4.1` | `WAVE-4.1` | single wave: the input read, which proves the gap `WAVE-4.2` fills |
| `Session: Stage-4-Wave-4.2` | `WAVE-4.2` | single wave: a `Significant` schema change and its proof |
| `Session: Stage-4-Wave-4.2-Refinement` | `WAVE-4.2-Refinement` | a refinement of a closed wave rather than a re-opening (`AGENTS.md` §7): the budget's basis, found by measuring the defect's premise (closed `DONE`) |
| `Session: Stage-4-Wave-4.3` | `WAVE-4.3` | single wave: the authored contract, the second `Significant` change |
| `Session: Stage-4-Wave-4.4` | `WAVE-4.4` | single wave: the four calculators; **the split is taken at `WI-0246`** — `WI-0245` (DCF) closed in `Session: Stage-4-Wave-4.4..4.4`, `WI-0246` and `WI-0247` continue in `Session: Stage-4-Wave-4.4..4.4-Refinement` |
| `Session: Stage-4-Wave-4.5` | `WAVE-4.5` | single wave: the spectrum and its recorded row |
| `Session: Stage-4-Wave-4.6` | `WAVE-4.6` | single wave: the buy arithmetic and the plan |
| `Session: Stage-4-Wave-4.7` | `WAVE-4.7` | single wave: the surface and its render evidence |
| `Session: Stage-4-Wave-4.8` | `WAVE-4.8` | single wave: reassessment and provenance |
| `Session: Stage-4-Wave-4.9` | `WAVE-4.9` | single wave: the rule set and the detector. **Scheduled first among the `PROPOSED` waves** on the lead's direction (2026-12-12) — wave numbers are labels, the delivery order is this table's, as `WAVE-1.21` ran before `WAVE-1.19` |
| `Session: Stage-4-Wave-4.10` | `WAVE-4.10` | single wave: the overlay, once the detector serves a geometry |
| `Session: Stage-4-Wave-4.11` | `WAVE-4.11` | single wave: the cross-company read and the board page that binds it |
| `Session: Stage-4-Wave-4.12` | `WAVE-4.12` | single wave: the export, and its package question (`D12`) |
| `Session: Stage-4-Wave-4.13` | `WAVE-4.13` | single wave: one visibility predicate, the gate opt-in and the junk row's removal. **No dependency on the valuation chain** — it can open ahead of it on the lead's word |
| `Session: Stage-4-Wave-4.14` | `WAVE-4.14` | single wave: the spacing rule, the audit and the geometric assertion |
| `Session: Stage-4-Wave-4.15` | `WAVE-4.15` | single wave: the record, the state and the routes; **`Significant`** (a table and a migration), so `DEC-176` comes first |
| `Session: Stage-4-Wave-4.16` | `WAVE-4.16` | single wave: the icon, the modal, and the reads that take a group |
| `Session: Stage-4-Wave-4.16-Refinement` | `WAVE-4.16-Refinement` | a refinement of a closed wave rather than a re-opening (`AGENTS.md` §7): the membership picker at a hundred tickers |
| `Session: Stage-4-Wave-4.17` | `WAVE-4.17` | single wave: the registry, the key on every panel and the gate that proves a draft cannot leak |
| `Session: Stage-4-Wave-4.18` | `WAVE-4.18` | a wave added because the group editor grew again (`AGENTS.md` §7): the two-tab redesign, the bounded picker and one Save |
| `Session: Stage-4-Wave-4.18-Refinement` | `WAVE-4.18-Refinement` | a refinement of a closed wave (`AGENTS.md` §7): the inputs rendered as bare rectangles beside styled buttons |
| `Session: Stage-4-Wave-4.19` | `WAVE-4.19` | a documentation wave inside the active stage: the styling standard written once, pointed at from `AGENTS.md` |

---

### WAVE-4.1: What a Valuation May Read (`EPIC-401`)

*Session Context*: `Session: Stage-4-Wave-4.1` — opened 2026-12-12 by `DEC-173` (accepted on the lead's "how can we get
Multiples, DDM, and Asset-based fully supported, lets try to get those methods supported", answered "all three sessions —
approve the migration too"). Entry item `WI-0239`, last allocated `WI-0238`.
*Focus*: PIQ 09's methods read eight classes of input; the platform holds six of them in some form and none in one
place, so no reader could say which methods the record supports. This wave assembles the inputs from recorded facts and
named absences, exposes the dividend the model already stored, and defines the peer cohort the multiples need. **No
provider call, no schema change, no new route capability.**
*Wave Status*: `DONE` — `WI-0239` and `WI-0240` complete and validated 2026-12-12 (validation:
`docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-4-1.md`). Release **0 warnings / 0 errors**;
unit **847 / 0**; integration **198 / 0**; seam **7**; **two routes, no migration, no package**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0239` | `P2` | The valuation input read, and the coverage it reports | `DONE` |
| `WI-0240` | `P2` | The peer cohort, and the multiples it can support | `DONE` |

### `WI-0239` — The valuation input read, and the coverage it reports

* *Description*: PIQ 09's methods read eight classes of input — the price series, the dividend events, the statement
  series (revenue, net income, EPS, FCF, capex, operating income), the consensus rows, the identity, the balance-sheet
  facts, the peer set and the analyst's parameters. The platform holds six in some form and **none in one place**, so
  no reader can say which of the document's methods today's record supports. This item adds a pure reader that
  assembles the recorded inputs for one opportunity without a provider call, derives the aggregates the methods need
  under the stated TTM rule (a sum of four *consecutive* quarters, or the latest annual period — never "the last four
  rows"), and serves each input with a value, an as-of date, a provenance and a named absence.
* *Acceptance Criteria*: `GET /api/opportunities/{id}/valuation/inputs` answers **200** for a tracked ticker,
  **404** for an unknown id and **401** anonymous, and needs no write capability; every input carries a value or a
  non-empty absence reason, never a zero standing in for a missing fact; the share count is derived from net income ÷
  EPS only when both are positive and a loss-making period yields an absence (unit fact); the TTM rule is applied in
  one place and a series of fewer than four consecutive quarters yields an absence rather than a sum (unit facts for
  the four-quarter, three-quarter and annual-period cases); no provider is called, asserted with a connector double
  that throws on any call; the response states, per method, whether the record supports it today and why not; **the
  recorded `TradeBar.Dividend` is readable** — the bars payload (`RecordedBarSeries`) exposes date, open, high, low,
  close and volume only, so a dividend the platform stores cannot be read by any arithmetic today (measured
  2026-12-12), and the read that fixes it is a prerequisite for DDM.
* *Status*: `DONE` (2026-12-12)
* *Evidence*: `ValuationAggregateCalculator` + `ValuationCoverageCalculator` (pure, `PIQ.Domain/Analytics`);
  `ValuationInputService` and `GET /api/opportunities/{id}/valuation/inputs` under `Opportunity.Read`; `Dividend` added
  to `RecordedBarModel` and the client's `RecordedBar`, populated from the stored column. **11 unit facts**; the suite
  went **829 → 847** together with `WI-0240`'s five. Integration facts: 200 with the recorded aggregates, 13 inputs and
  4 method verdicts, 404 unknown, 401 anonymous, and the bars read now carries the field. Probe (live store, `pm`):
  `AAPL` basis **latest annual period**, DPS **0.80**, close **338.65**, EPS **8.98**, DCF / PeerMultiples / DDM
  **true**, AssetBased **false** with its reason; `MSFT` basis **latest fiscal year plus the quarters that follow it**,
  revenue **346 445 M**, EPS **19.15**, DPS **3.71**, shares **7.45 B**, close **439.91**.

### `WI-0240` — The peer cohort, and the multiples it can support

* *Description*: PIQ 09 §3.2 values a company against a peer-median multiple, and the platform has no peer set at all.
  This item defines one: the tracked tickers whose identity shares the subject's sector (or an explicit id list
  validated by the existing `RiskCohort` rule), each peer's P/E from the last recorded close ÷ its TTM EPS and its P/S
  from price × derived shares ÷ TTM revenue, the median (the mean of the two middle values for an even count), the
  count and the dispersion. Below three assessable peers the multiple is not assessable and the payload says so; every
  served multiple is labelled TTM — PIQ 09 §6's own critique of backward-looking screens, turned on the platform.
* *Acceptance Criteria*: the cohort read serves each peer's multiples or that peer's own absence; the median convention
  is proved by a unit fact with an even count; a peer with no TTM EPS is excluded **and counted as excluded**, never
  treated as zero; fewer than three assessable peers → `isAssessable=false` with the count and no value; the basis of
  the cohort (sector, or explicit ids) travels in the response; the response labels every multiple TTM.
* *Status*: `DONE` (2026-12-12)
* *Evidence*: `PeerMultipleCalculator` (median, counts, exclusions, range, three-peer floor) and `GET
  /api/opportunities/{id}/valuation/cohort` under `Opportunity.Read`, with an optional `?peers=` cohort validated by the
  platform's one `CohortQuery`/`RiskCohort` rule — **5 unit facts**. Probe (live store, `pm`): `AMZN` with
  `?peers=AAPL,MSFT,NVDA` → **P/E median 22.97** (AAPL 37.71, MSFT 22.97, NVDA 13.70), **P/S median 9.46**, n = 3,
  0 excluded; the same route without `peers` → **n = 2** for every Technology name, because `TSM` holds 1 241 bars and
  no statements and the fixture is not a peer — the median is refused with its count rather than taken over two
  companies.
* *Delivered beyond the criteria*: the **fiscal-year stub** rule. A 10-K reports a year, not a fourth quarter, so the
  four most recent quarterly rows are Q1–Q3 of one year and Q1 of the next; the trailing twelve months are therefore
  `year + quarters so far − the same quarters a year earlier`, with a fallback to the latest annual period when no
  quarter follows it and a named absence when the prior-year quarter is missing. The first probe showed the original
  "four consecutive quarters" rule refusing `MSFT` and `NVDA` outright.

---

### WAVE-4.2: The Balance Sheet the Methods Need (`EPIC-401`)

*Session Context*: `Session: Stage-4-Wave-4.2`. Entry item `WI-0241` (`READY`), last allocated `WI-0240`.
**`Significant`**: a canonical model change and a migration, authorized by `DEC-174` (accepted 2026-12-12) — no further
sign-off is needed to open.
*What it touches*: `src/PIQ.Domain/Models/FinancialPeriod.cs` (seven `decimal?` columns); the EF configuration in
`src/PIQ.Infrastructure/Persistence/Configurations/FinancialStatementConfigurations.cs` with explicit
`HasPrecision(18, 4)` (the shared convention matches `typeof(decimal)` only and would leave a nullable column at
`decimal(18,2)`); `src/PIQ.Infrastructure/Connectors/Normalization/SecEdgarPayloadReader.cs` (the concept map and
`FiledForms`); `src/PIQ.Infrastructure/Connectors/CanonicalIngestionService.cs` (the existing-row copy in the
`FinancialPeriod` case); a tenth migration and the snapshot; unit facts per concept and one integration migration fact.
*Focus*: three of PIQ 09's four fundamental methods cannot be computed at all without statement facts the canonical
model does not carry. This wave adds them as **nullable** columns, maps them from the provider, and derives enterprise
value, EBITDA and the per-share figure with their provenance. **No package, no capability, no route of its own.**
*Wave Status*: `DONE` — `WI-0241` complete and validated 2026-12-12 (validation:
`docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-4-2.md`). Release **0 warnings / 0 errors**;
unit **850 / 0**; integration **198 / 0**; seam **7**; migration **10** applied on the host instance **and** on the
hosted store. **`WI-0242` is carried forward** rather than half-built: see the residual.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0241` | `P2` | `FinancialPeriod` carries the seven statement facts the methods read | `DONE` |
| `WI-0242` | `P2` | EV, EBITDA and the per-share conversion, each with its provenance | `DONE` (2026-12-13, block in `WAVE-4.2`) |
| `WI-0256` | `P2` | The tier's budget counts the calls the tier pays for | `DONE` (in `WAVE-4.2-Refinement`) |

### `WI-0241` — `FinancialPeriod` carries the seven statement facts the methods read

* *Description*: the canonical statement row has no total assets, total liabilities, total debt, cash, depreciation and
  amortisation, share count or statement-level dividends per share, and the SEC reader maps ten XBRL concepts only, so
  the asset floor is impossible, EV and EBITDA have no inputs, and DDM depends on a bar event that a provider may not
  return. This item adds the seven **nullable** columns, extends the concept map to twenty-one slugs (with the long-term
  plus current debt fallback and the shares/DPS fallbacks), widens the statement reader and the idempotent update path,
  and adds the tenth migration. Existing periods read `null` and the valuation read names them; `POST …/fill` re-reads
  the statements and fills them. **Nullable is the point** — a defaulted `0` would claim a filed zero the record cannot
  prove.
* *Acceptance Criteria*: `dotnet ef database update` applies on a fresh store and on the host, with **both** counts
  recorded (`sys.tables` and `__EFMigrationsHistory`, per the validation index's counting conventions); a re-read of a
  tracked ticker's statements writes non-null assets, liabilities and shares **where the filing carries them**; a period
  recorded before the change reads `null` and the read names the absence; the mapping is proved by a unit fact per
  concept including the debt and shares fallbacks; **the accepted filing forms are widened to `20-F`, `40-F` and `6-K`
  and the concept lookup falls back to the `ifrs-full` block**, so a foreign private issuer's statements are read at
  all — measured 2026-12-12, `TSM` holds 1 241 bars and zero statements for exactly this reason; **each new column
  declares `HasPrecision(18, 4)` explicitly**, because `ApplyDefaultDecimalPrecision` matches `typeof(decimal)` only and
  would leave a nullable column at EF's `decimal(18,2)`; Release **0 warnings / 0 errors**; no existing column changes
  type or nullability, and the migration's `Down` restores the schema.
* *Status*: `DONE` (2026-12-12)
* *Evidence*: seven `decimal?` columns on `FinancialPeriod`; explicit `HasPrecision(18, 4)` per column in
  `FinancialStatementConfigurations`; the concept map grown from ten slugs to twenty-four across **both taxonomies**
  (us-gaap and ifrs-full, with the long-term + current debt sum and the shares/DPS fallbacks); `FiledForms` widened to
  `20-F`, `40-F` and `6-K`; `ConceptBlock` reads `us-gaap` then `ifrs-full`; the existing-row copy in
  `CanonicalIngestionService` carries all seven; migration `20261212201117_WAVE42_StatementBalanceFacts` applies on the
  host instance **and** on the hosted store (`Server=localhost,1435`), the tenth in both. **3 unit facts**
  (`SecEdgarBalanceFactsTests`: the seven mapped with the debt sum, an absent fact staying `null`, and an `ifrs-full`
  payload with no `us-gaap` block read at all); unit **847 → 850**, integration **198 / 0**. The live re-read that would
  fill the columns is **blocked by the tier budget** (`WI-0256`), which is why the derivation is carried rather than
  guessed.

### `WI-0242` — EV, EBITDA and the per-share conversion, each with its provenance — **carried**

* *Description*: with the columns in place the quantities the multiples and the asset floor need can be derived:
  enterprise value = market cap (last close × shares) + total debt − cash, EBITDA = operating income + D&A, and the
  per-share conversion every method uses. Each derivation returns a value with the components it read and their dates,
  or a named absence naming the missing component. It never substitutes an estimate, and it never falls back silently
  to the provider snapshot that this host's upstream refuses.
* *Acceptance Criteria*: unit facts for EV with debt and cash, EV with cash absent (an absence, **not** a larger EV),
  EBITDA with D&A present and absent, and per-share with shares absent; market cap falls back to last close × shares
  and **says so** in the provenance; the input read exposes all three; no served field is named a target, a fair value
  or a recommendation.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `ValuationDerivationCalculator` (pure: market capitalisation, enterprise value, EBITDA, per-share) and
  `ValuationStockFacts` on the aggregates — balance-sheet facts are read as **stocks** from the latest period while the
  flows are summed over the identified run; `FinancialPeriodModel` carries the seven facts so the read can see them; the
  input read grew from 13 to **16** inputs (operating income, D&A, the resolved share count and dividends with their
  sources, market capitalisation, enterprise value, EBITDA); asset-based coverage flips to assessable when the latest
  period carries both sides and a share count. **11 unit facts** (`ValuationDerivationsTests`), and the integration read
  asserts the seeded path end to end: market capitalisation **1 900**, enterprise value **2 500**, EBITDA **560**,
  dividends **2.00** from the statement's line, asset-based **assessable**. Unit **859 → 870**, integration **200 / 0**.
* *Live evidence*: a refresh on the hosted store brought **TSM** from **0 to 12 statement periods, 10 carrying total
  assets** — the `20-F`/`ifrs-full` widening of `WI-0241` proved on the real record.
* *Residual — the re-read does not backfill* (`WI-0276`): ingestion deduplicates by fact fingerprint, so re-reading a
  statement whose rows already exist reports `CanonicalRowsWritten=0` and leaves the new columns `null`. Only **new**
  periods carry them — which is why `TSM` (12 rows written after the change) has assets and `AAPL`/`MSFT`/`NVDA`/`AMZN`
  (315 rows from before it) do not. `DEC-174`'s *"a fill re-reads the statements and fills them"* is therefore **false as
  implemented**, and the record says so.
* *Residual — the debt concept does not match* (`WI-0277`): `TotalDebt` is `null` on all 315 rows, the ten with assets
  included, because the concept map holds names the filers do not use for borrowings; enterprise value is absent for that
  reason, and the absence names it.

### `WI-0276` — A re-read of a recorded statement does not update the row it already has

* *Description*: the ingestion path is idempotent by fact fingerprint (`DEC-033`) and the dedupe short-circuits **before**
  the aggregate is written, so a re-read of a statement that gained columns writes nothing. That makes a schema addition
  to `FinancialPeriod` forward-only: existing rows keep `null` for ever and the valuation read names them. Measured: 315
  periods, 10 with total assets, all ten from rows written after `WAVE-4.2`.
* *Acceptance Criteria*: a re-read of a statement whose canonical row exists updates the aggregate's facts and reports the
  rows it changed (an `Updated` count, not zero); the fact-record fingerprint and the aggregate update are reconciled so a
  genuine restatement still writes a record; a probe re-reads one ticker's statements and shows its balance-sheet columns
  filled; unit facts for both paths; `DEC-033`'s idempotency claim is restated with the update it now permits.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: the recorded fingerprint no longer short-circuits the canonical write (`DEC-176`): the aggregate is
  re-applied, the provenance record is still written once, and a row counts as updated only when EF reports it changed.
  **1 integration fact** (`StatementBackfillTests.ReReadingARecordedStatementFillsTheFactsTheModelGained`): the same
  payload delivered once, the new columns nulled to reproduce a pre-`WAVE-4.2` row, then delivered again — the row is
  filled, `FactsRecorded` is **0**, `CanonicalRowsUpdated` is at least 1, and a third delivery with nothing to fill writes
  **0**. Integration **200 → 201**.
* *Live evidence*: `POST …/refresh` on **AMZN** now reports **75 statement rows** re-applied, and the read serves total
  assets **1 243 390 M**, total debt **179 952 M**, cash **55 783 M**, D&A **79 353 M** and shares **10 811 M** — so
  market capitalisation **2 728 588 M**, **enterprise value 2 852 757 M** and **EBITDA 183 719 M** became computable for a
  ticker whose rows predate the model change.
* *Correction recorded*: the item's criteria cited `DEC-033`, which is the *thesis health* recalculation's idempotency,
  not ingestion's. The ingestion claim is now its own decision (`DEC-176`), stated as what it is: the fact is recorded
  once, the row is re-applied, and an unchanged redelivery still reports nothing written.
* *Residual*: **total liabilities** stays `absent` for `AMZN` because its payload carries no `Liabilities` concept, so the
  asset floor remains unassessable there — the absence names it, and no figure is invented.

### `WI-0277` — The debt concept the filers actually use

* *Description*: **narrowed after `WI-0276`.** The backfill filled the debt line for the us-gaap filers — `AMZN` reads
  **179 952 M** and enterprise value follows — so the gap was never "no filer": it is the **IFRS** filer, whose payload
  the map did not speak. `TSM` tags its borrowings as `LongtermBorrowings` and `CurrentPortionOfLongtermBorrowings`, splits
  depreciation from amortisation, and calls its operating result `ProfitLossFromOperatingActivities`.
* *Acceptance Criteria*: the map is widened from the concept names **observed in the stored payloads**, not guessed, with
  a unit fact per name; a probe shows `TotalDebt` non-null for a tracked ticker and enterprise value follows in the same
  probe; a filer that tags none still reads `absent` with the reason.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: the four IFRS names above were added to `CompanyFactConcepts`, the split depreciation is summed before the
  single us-gaap concept is consulted, and **3 unit facts** prove each (`SecEdgarBalanceFactsTests`: the borrowings sum,
  the split D&A, the IFRS operating result). Unit **873 → 874**.
* *The currency trap it exposed*: TSM's facts carry **TWD and USD**, and the reader took whichever JSON listed last — so a
  statement could land in one currency beside a price in another, which no later step could detect. The reader now applies
  the traded currency **last**, so USD wins (`TradedCurrency`, with its own unit fact).
* *Live evidence*: `POST …/refresh` on **TSM** reads revenue **88 268 M**, operating income **40 318.8 M**, D&A
  **20 213.4 M**, total assets **204 079.4 M**, total liabilities **73 574 M**, **total debt 2 796 M**, cash
  **64 886.5 M** — all in USD — so **EBITDA 60 532.2 M** computes instead of equalling depreciation alone.
* *Not fixed here — a share count that needs a ratio*: `TSM` reports `dei:EntityCommonStockSharesOutstanding` of
  **25 932 524 521 common shares** while its NYSE line is an **ADR of five common shares**, so its price times that count
  would overstate market capitalisation fivefold. The count stays `absent`, market capitalisation and enterprise value
  with it, and `WI-0278` registers the ratio as an authored fact. Enterprise value **was** proved on a us-gaap filer:
  `AMZN` **2 852 757 M** (`WI-0276`).

### `WI-0278` — A depositary receipt's share count needs its ratio

* *Description*: a foreign private issuer's payload reports outstanding **common** shares while its US line trades as an
  ADR with a ratio (TSM: one ADS for five common shares, 25.9 B common against a ~$331 ADS). Using the common count with
  the ADR price overstates market capitalisation fivefold; using neither leaves enterprise value absent.
* *Acceptance Criteria*: the ratio is a recorded, authored fact per security (never inferred from a price), with a source;
  a security with a ratio divides its share count by it before the per-share arithmetic; one without a ratio keeps the
  absence; a unit fact proves an ADR's market capitalisation is price × (shares ÷ ratio); a probe shows `TSM`'s market
  capitalisation and enterprise value computable and plausible against its recorded assets.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `ValuationAggregateCalculator.Compute` takes the ratio and divides the resolved share count by it, appending
  the ratio **and its source** to `SharesSource`; `ValuationInputService.DepositaryRatio` reads
  `Valuation:DepositaryRatios:<symbol>` and `Valuation:DepositaryRatioSources:<symbol>` — an authored fact with a stated
  source, never inferred from a price. `SecEdgarPayloadReader.CoverShares` reads the `dei` cover-page count, which is the
  only place a foreign filer states its shares (TSM has no statement-level concept). **2 unit facts**
  (`ADepositaryRatioDividesTheShareCountBeforeItMeetsAPrice`, `AForeignFilersCoverPageShareCountIsRead`), unit
  **874 → 876**, integration **201 / 0**.
* *Live evidence*: `TSM` now reads **shares 5 186 504 904** with the basis *"the statement's share count ÷ the recorded
  depositary ratio of 5 share(s) per receipt (one ADS per five common shares (issuer 20-F cover))"*, a last close of
  **330.97**, **market capitalisation 1 716 577 528 143** and **enterprise value 1 654 487 028 143** — plausible against
  its recorded **204 079.4 M** of assets, where both figures were absent an hour earlier.
* *Deviation, stated*: the criteria expected a **column on the identity with an administrator route**. The ratio is
  recorded as **configuration** instead, which is authored and sourced but needs a deployment to change and is not in the
  database. That keeps the change free of a migration and a new write surface on a day the stage is still adding them; the
  column-and-route variant remains available as its own item if the lead wants the ratio administered from the UI.

---

### WAVE-4.2-Refinement: The Tier Budget's Basis (`EPIC-401`)

*Session Context*: `Session: Stage-4-Wave-4.2-Refinement` — a refinement session over a closed wave (`AGENTS.md` §7), opened
2026-12-13 on the lead's *"lets work on WI-0256 now"* after the defect's premise was re-measured. Entry and only item
`WI-0256`.
*Focus*: a budget must count the calls the tier pays for. The harness writes one `ConnectorIngestionRun` per ingested
payload under the label `integration-test`; it contacts no provider and spends no quota, yet the budget counted it, so a
suite run spent the operator's day. **No schema, no capability, no migration.**
*Wave Status*: `DONE` — `WI-0256` complete and validated 2026-12-13 (validation: `docs/validation/validation-index.md`;
closure record: `docs/handoff/Wave-4-2-Refinement.md`). Release **0 warnings / 0 errors**; unit **859 / 0**; integration
**200 / 0**; seam **7**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0256` | `P2` | The tier's budget counts the calls the tier pays for | `DONE` |

### `WI-0256` — The tier's budget counts the calls the tier pays for

* *Description*: the refresh was refused on 2026-12-12 with *"The Developer tier allows 10 refresh calls a day and 89 are
  recorded"*. It was registered on the premise that either the counter never reset or one act recorded many calls;
  **the measurement disproved both** — the next morning the day stood at **zero** runs, and a run row is one provider
  call. What it found instead is a **basis** error: the budget counted every run in the store, and the integration harness
  writes one per ingested payload under the label `integration-test`. Measured on the dev store for 2026-12-12:
  **1 604** harness rows against **6** real ones, so the suite spent the operator's day and every refresh was refused
  until midnight. This item excludes the harness's labels from the day and the month, and makes a refusal name what
  consumed the window.
* *Acceptance Criteria*: the count and the allowance are read from one place and one basis (day, UTC); a run labelled
  `integration-test`, `smoke-test`, `render-fixture` or `seed` is not billable; a run with **no** label *is* billable,
  because a call the platform cannot attribute is still a call; a refusal names the calls recorded for the current day,
  broken down by label, and says the harness does not count; the existing refusal assertions keep passing.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `RefreshPolicyService.HarnessJobIds` + `IsBillableCall`; `DecideAsync` groups the window's runs by label and
  sums only the billable ones, and the refusal now reads *"…and N are recorded (label N, …); this act needs M … Harness
  runs do not count."* **9 unit facts** (`AHarnessRunIsNotATierCallAndAnUnlabelledOneIs`, a theory over all eight labels
  and the unlabelled case) and **2 integration facts** (`RefreshBudgetBasisTests`: fifty harness rows move the day by
  zero while two real calls move it by two; a refusal with a forced one-call ceiling names the billable label and does
  not name `integration-test`). Unit **850 → 859**, integration **198 → 200**.
* *Correction recorded.* The item's title and premise were *"the budget records 89 calls against an allowance of 10"*,
  assuming a counter that never reset. The window was correct all along; the **basis** was not. The title was corrected
  with the evidence rather than the symptom, and the original wording is quoted above so the record shows what was
  believed and what was true.

---

### WAVE-4.3: The Assumptions Are Authored and Versioned (`EPIC-401`)

*Session Context*: `Session: Stage-4-Wave-4.3`. Entry item `WI-0243`, last allocated `WI-0256` (with `WI-0242` carried
in from `WAVE-4.2`, which is where the derivation opens). **`Significant`**: a new recorded aggregate and a migration.
*Focus*: PIQ 09's parameters belong to the analyst, not the platform. This wave records them as an immutable, versioned
set with an author and a reason — the `MoifWeightSet` posture (`DEC-115`) — and proves every refusal. **No defaults, no
inference, no new capability** (`D6`).
*Wave Status*: `DONE` — `WI-0243`, `WI-0244` and `WI-0261` complete and validated 2026-12-13 (`DEC-179`); release
**0/0**, unit **904 → 952**, integration **207 → 213**, render **admin 20 / 135**, smoke **14 claims**, seam **7**, image
`piq/webapi:3.3.86`, migration **13** on both stores (**53** tables). Validation:
`docs/validation/validation-index.md` (`WAVE-4.3`); closure: `docs/handoff/Wave-4-3.md`. **The kickoff's count was one
ahead**: both stores held **12** migrations (`__EFMigrationsHistory`) and **50** tables before this wave, so the new
migration is the **13th**, not the 14th; both figures are recorded with the commands that produced them.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0243` | `P2` | The authored assumption set, versioned and audited | `DONE` |
| `WI-0244` | `P3` | The assumption routes and their refusals | `DONE` |
| `WI-0261` | `P2` | The peer set the analyst names, recorded with its source and its caveat | `DONE` |

### `WI-0243` — The authored assumption set, versioned and audited

* *Description*: the parameters are, per scenario, a probability, a growth rate, a discount rate, a peer multiple and a
  dividend growth rate; per opportunity a horizon, a terminal growth rate, a margin of safety, the **method weights** the
  composite uses (the sample workbook weights peer/DCF/DDM per company: 0.4/0.4/0.2, PSA 0.7/0/0.3), and the two
  document-level terms the platform has no fact for (preferred equity, intangibles). This item records them as one
  immutable, versioned set carrying its author, instant and reason: one active set per opportunity, a replacement
  superseding rather than editing, every earlier version still readable, and every assessment naming the version it
  used. A blank parameter is a refusal, never a zero.
* *Acceptance Criteria*: a create writes version 1 and a replacement writes version 2 with version 1 still readable; a
  probability set that does not sum to 1 within the stated tolerance → **400** naming the sum; any missing parameter →
  **400** naming the parameter; a non-positive horizon, a discount rate not strictly above the terminal growth rate, or
  a probability outside (0, 1] → **400** with its own reason; each write records the principal and the reason; the
  migration is applied and both counts recorded.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `ValuationAssumptionSet` + `ValuationScenario` + `ValuationPeerReference`
  (`src/PIQ.Domain/Models/ValuationAssumptionSet.cs`) and `ValuationAssumptionRules`
  (`src/PIQ.Domain/Analytics/ValuationAssumptionRules.cs`) — the **pure** validator, so the API, the service and the tests
  cannot disagree about what a valid set is; `ValuationAssumptionConfiguration` (three tables) and migration
  `20261213202757_WAVE43_ValuationAssumptions`: `(OpportunityId, Version)` **unique**, and a **filtered** unique index on
  `OpportunityId` where `SupersededAt IS NULL`, so "one current set per opportunity" is the database's rule rather than
  the service's memory. `IValuationAssumptionService`/`ValuationAssumptionService` (`src/PIQ.Application/Analytics/`)
  authors the next version and stamps the previous one's `SupersededAt`/`SupersededBy`; nothing edits and nothing
  deletes. Applied on the host instance (**13** migrations, **53** tables, up from 12/50) and on the hosted store
  (**13 / 53**). **45 unit facts** (`ValuationAssumptionRulesTests`): 14 blank-parameter cases each answered with its own
  parameter path, the sum refused naming `1.100000`, the probability band, the horizon band (0, −3, 16), `r ≤ g_term`
  naming both rates, the weight sum naming `1.200000`, the margin band, the peer refusals with their fields, the stated
  zero accepted, and three fingerprint facts (content not version, content not reason, order-independent). Live on the
  hosted store: `AAPL` v1 → **201**, v2 → **201**, the current read **v2 of 2** with `SupersededBy` =
  *Development Portfolio Manager*, and `?version=1` still serving margin **0.200** with its original reason; the second
  probe's v3 carries the **same fingerprint** as v1 (`68a54ee1…`) because it carries the same numbers.

### `WI-0244` — The assumption routes and their refusals

* *Description*: the set is only useful if a caller can read the active one, read the history and author a new version,
  with the platform's refusals shown as theirs (the `WI-0002`/`DEC-150` pattern). This item adds the routes, their
  capability gates and the client contract type, and proves every refusal the service can answer.
* *Acceptance Criteria*: `GET …/valuation/assumptions` returns the active set and its versions under
  `Opportunity.Read`; `POST` requires `Thesis.Modify` and answers **201** with the new version, **400** with the
  offending parameter, **403** for an account without the capability and **401** anonymous; the client contract type
  binds the set and its scenarios; integration facts exist for each status; no route calls a provider.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `GET`/`POST /api/opportunities/{id}/valuation/assumptions` in
  `src/PIQ.WebAPI/Endpoints/ValuationEndpoints.cs`; the read serves the current set, every version's audit line and — when
  nothing is recorded — a **named absence** that says which capability authors one; `?version=N` serves an earlier
  version, so a replacement never hides what it replaced. **400** is a `ValidationProblem` whose `errors` dictionary is
  keyed by the parameter (one entry per refusal), so a caller is told *which* field and *why*. **6 integration facts**
  (`ValuationAssumptionRouteTests`): v1 → v2 with v1 readable by number, the named absence, **nine** refusals each
  answered 400 naming its parameter, analyst read **200** / write **403** / anonymous **401**, unknown opportunity
  **404** on both routes, and the authored cohort. The client binds the read through `ValuationAssumptionContracts.cs`
  (**3 unit facts**, `ValuationAssumptionContractTests`); **no screen** binds it yet, so no client method was added
  (`DEC-108`'s precedent — the surface is `WAVE-4.7`). No route calls a provider: the hosted store's `AAPL` probe ran with
  the SEC and Yahoo connectors untouched.

### `WI-0261` — The peer set the analyst names, recorded with its source and its caveat

* *Description*: the sample workbook values ten companies against **named peers that the platform does not track** —
  MCD against YUM/QSR/WING, PSA against EXR/CUBE — each carrying its multiple, its source, its date and a one-line
  caveat (*"Wingstop has higher growth; franchise mix differs."*). The cohort read can only see tracked opportunities, so
  without this record the multiples method is limited to the five tickers in the store. This item adds an **authored
  peer reference**: symbol, metric (`P/E` or `P/FFO`), the multiple, its source and as-of date, and the caveat — versioned
  with the assumption set it belongs to, and refused when the multiple is not positive or the source is unnamed.
* *Acceptance Criteria*: a peer reference records symbol, metric, multiple, source, as-of and caveat; a reference with no
  source or no date is refused, naming the field; the cohort read uses the authored set when one exists and the tracked
  cohort otherwise, and says which it used; the median's count and dispersion count only the references that carry a
  number; the caveat travels to the response verbatim; the references are part of the versioned set, so a changed peer
  list is a new version, not an edit.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `ValuationPeerReference` rows hang off the set (a changed peer list is a **new version**), validated by
  `ValuationAssumptionRules` — source, as-of, metric (`P/E`/`P/FFO`) and a positive multiple are each refused by name, a
  duplicated peer is refused, and the symbol is recorded upper-cased so two spellings are one peer. `GetCohortAsync`
  (`ValuationInputService`) serves the authored set when the current version names peers and the tracked cohort otherwise,
  and its `Basis` **says which it used** (naming the version, the author and the date); the tracked medians are then
  answered *not assessable* with the reason, never as an empty fact. `ValuationCohortModel` gained `AuthoredPeers` and
  `AuthoredMedians` — **one median per metric**, so a P/FFO cohort is never averaged with a P/E one, each with its count,
  minimum and maximum. Live on `AAPL` v4: three authored peers, **P/E median 22.5** over n = 3 (18.00 – 31.25), the WING
  caveat verbatim, and `pe.isAssessable = false` with *"The tracked cohort was not read…"*. Unit facts: the four peer
  refusals, the duplicate, and the caveat/date round trip; integration: one authored-cohort fact that also proves the
  tracked basis for a second opportunity.

---

### WAVE-4.4: The Four Methods (`EPIC-402`)

*Session Context*: `Session: Stage-4-Wave-4.4` (and its continuation `Session: Stage-4-Wave-4.4..4.4`). Entry item
`WI-0245`, last allocated `WI-0244`. Three items — the only wave that may split. **The split was taken at `WI-0246`**:
`WI-0245` closed in `Session: Stage-4-Wave-4.4..4.4` on 2026-12-13 (`DEC-181`), and `WI-0246`/`WI-0247` continue in
`Session: Stage-4-Wave-4.4..4.4-Refinement`.
*Focus*: PIQ 09 §3's four methods as pure, tested arithmetic in `src/PIQ.Domain/Analytics/`, each computing a value or
naming its absence, with the sensitivity the document says must always accompany a point output. **No route per
method** — the assessment route in `WAVE-4.5` serves them together.
*Wave Status*: `DONE` — all three items delivered: `WI-0245` (2026-12-13, `Session: Stage-4-Wave-4.4..4.4`), `WI-0246` and `WI-0247` (2026-12-14, `Session: Stage-4-Wave-4.4..4.4-Refinement`). Release **0/0**; unit **973 → 990**; integration **225 → 229**; render **admin 21 / 147**; smoke **14**; seam **7**; image **`piq/webapi:3.3.92`**; no migration. Validation: `docs/validation/validation-index.md` (`WAVE-4.4`, `WAVE-4.4-Refinement`); closure: `docs/handoff/Wave-4-4.md`.
`DEC-181`); unit **959 → 973**, integration **218 → 222**, image `piq/webapi:3.3.88`, no migration. `WI-0246` and `WI-0247`
continue in **`WAVE-4.4-Refinement`** — the split the kickoff declared at the start, taken at this session's close because the
DCF was the session's work. `WI-0276`/`WI-0277` remain the two residuals that keep the live derivation mostly absent.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0245` | `P2` | DCF, and the sensitivity the document only claims | `DONE` |
| `WI-0246` | `P2` | The multiples over the recorded cohort | `DONE` |
| `WI-0247` | `P2` | The dividend discount and the asset-based floor | `DONE` |

### `WI-0245` — DCF, and the sensitivity the document only claims

* *Description*: PIQ 09 §3.1's DCF — the projected free cash flows discounted over an explicit horizon plus a Gordon
  terminal value — per scenario, converted to a per-share value, plus the sensitivity grid the document says must
  always accompany a point output: nine cells over the discount rate ±100bp and the terminal growth ±50bp, each with
  its measured percentage change against the base cell. The document's "20% to 30%" is a claim about one input set;
  this item measures it and reports what it measured. `r ≤ g_term` has no finite value and is an absence, not a large
  number.
* *Acceptance Criteria*: unit facts for the projection sum and the terminal value against a hand-computed example; a
  per-share value from a known share count; `r ≤ g_term` → absence with its reason; a horizon outside 1–15 → absence;
  the grid returns nine cells and the measured spread; the base cell equals the reported value; the served value is
  rounded once, at the boundary.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `ValuationMethodInputs` (the one input record, `DEC-181`) and `DiscountedCashFlowCalculator`
  (`src/PIQ.Domain/Analytics/`): a pure function of the aggregates and the authored set, projecting `FCF₀ × (1 + g)^t` with a
  **repeated decimal multiplication** (no floating-point exponent), discounting to a Gordon terminal value, dividing by the
  share count and rounding **once** at four decimals. **14 unit facts** (`DiscountedCashFlowTests`): the hand-computed
  example (free cash flow 200, growth 8%, discount 10%, three years, terminal 2.5%, ten shares → final flow **251.9424**,
  present value of the forecast **578.4451**, terminal **3443.2128** worth **2586.9367** today, enterprise value
  **3165.3818**, per share **316.5382**); the nine-cell grid with its base cell equal to the reported value; the four
  **measured** single-input moves (**+15.5278%** at r − 100 bp, **−11.8716%** at r + 100 bp, **+6.2647%** at g + 50 bp,
  **−5.4816%** at g − 50 bp) reported as numbers rather than the document's "20% to 30%"; a cell and a scenario whose
  discount rate reaches the terminal growth as absences naming both rates; a non-positive base, a missing share count and a
  horizon outside 1–15 as absences naming the fact; the rounding boundary; and the version/fingerprint travelling in the
  basis. **4 integration facts** (`DiscountedCashFlowInputTests`, through the assembler against the real store): the same
  ticker seeded with four quarters (free cash flow 200, derived shares 10) and the same authored set gives **exactly the
  hand-computed numbers** live, a second authored version is the one read (`version 2`, a higher discount rate and a lower
  value), an opportunity with **no** authored set is a named absence rather than a figure, and an unknown identifier is not
  a read. `IValuationMethodInputService` (the one new application service) is the assembler. No route: the assessment is
  `WAVE-4.5`'s.

### `WI-0246` — The multiples over the recorded cohort

* *Description*: the three multiples PIQ 09 §3.2 names, applied to the cohort `WAVE-4.1` defined — or to the **authored
  peer references** the assumption set carries (`WI-0261`) where they exist, saying which it used: P/E from TTM net
  income × the peer median, P/S from TTM revenue × the peer median, and EV/EBITDA where `WAVE-4.2` made it derivable —
  each converted to a per-share value, each labelled TTM, each absent when its denominator, its cohort or its
  balance-sheet component is missing.
* *Acceptance Criteria*: unit facts for each multiple against a computed peer median; a P/S value that differs from the
  P/E value on the same company (they must not converge on one formula); an absence when the median is unavailable; the
  TTM label present in the payload; the EBITDA multiple absent when D&A is absent, with the component named.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `PeerMultipleSet` + `PeerMultiplesCalculator` (`src/PIQ.Domain/Analytics/`, `DEC-183`): three measures per
  scenario — **P/E** from trailing-twelve-month net income × the cohort's P/E median, **P/S** from revenue × its P/S median,
  **EV/EBITDA** from EBITDA × its median — every value divided once by the share count and rounded once at four decimals,
  every label carrying *trailing twelve months*. The **applied multiple is always the cohort's median**; the scenario's
  authored `PeerMultiple` travels beside the P/E median with its measured deviation and is **not applied**, and a measure with
  no median is an **absence** naming the measure and the analyst's number rather than an uncheckable multiple. The
  enterprise-value measure crosses to equity by the **named** bridge `total debt − cash` served beside it, and a missing term
  is an absence naming it (the enterprise value itself is still served). The cohort read now derives an **EV/EBITDA per
  tracked peer** (`market cap + net debt` over `operating income + D&A`) and its median (`ValuationCohortModel.Ebitda`),
  `EV/EBITDA` is admitted as an authored peer metric, and `PeerMultipleSetBuilder` hands the calculator the **medians** rather
  than the peers. **11 unit facts** (`ComparativeMultiplesTests`: the hand-computed 800 / 400 / 612 example, the bridge, the
  analyst's 22.5 beside the median's 20 and the 12.5% deviation, no median, a two-peer median refused, each missing metric,
  the bridge-less enterprise value, no share count, the window label, three scenarios at one median, the asymmetry note) and
  **2 integration facts** on the real store (three seeded peers give P/E **4.75**, P/S **2.375**, EV/EBITDA **4.4643**; the
  subject's values are **2 375 / 2 850 / 3 125.01** and, after the recorded 600 of net debt, **237.5 / 285 / 252.501** per
  share; without a cohort the measure is an absence).

### `WI-0247` — The dividend discount and the asset-based floor

* *Description*: PIQ 09 §3.3's Gordon value from the recorded dividend events (and, once `WAVE-4.2` has landed, the
  statement DPS as a cross-check), and §3.4's net tangible floor from the new balance-sheet columns, with the two
  document-level deductions (preferred equity, intangibles) taken from the authored set rather than silently assumed to
  be zero.
* *Acceptance Criteria*: unit facts for the Gordon value; a non-payer → absence naming that no dividend was recorded,
  **never** a zero value; `r ≤ g_div` → absence; the asset floor computed as assets − liabilities − authored preferred
  − authored intangibles, divided by shares; an absence per missing term, naming the term; the served label says
  liquidation floor, not going-concern value.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `DividendDiscountCalculator` and `AssetFloorCalculator`
  (`src/PIQ.Domain/Analytics/DividendDiscountAndAssetFloor.cs`). **DDM** — Gordon growth per scenario over the recorded
  trailing dividend (`DPS × (1 + g_div) / (r − g_div)`), with a **non-payer an absence** naming that no dividend was recorded
  ("a non-payer is not a zero") and `r ≤ g_div` an absence naming both rates; the answer carries the trailing dividend, the
  next one and its source. **Floor** — `(total assets − total liabilities − authored preferred − authored intangibles) /
  shares`, labelled **Liquidation floor**, with every missing term named (assets, liabilities, a share count) and the two
  deductions taken from the set (a stated zero is an authored zero, not an absence). **6 unit facts**
  (`DividendDiscountAndAssetFloorTests`: the hand-computed 2.06 ÷ 0.07 = **29.4286**, the non-payer, `r ≤ g`, the floor
  (5 000 − 3 000 − 100 − 400) ÷ 10 = **150**, the authored zero, every missing term) and **2 integration facts** on the real
  store (the same numbers live; a non-payer's dividend method is absent while the floor still computes).

---

### WAVE-4.5: The Spectrum and the Recorded Assessment (`EPIC-403`)

*Session Context*: `Session: Stage-4-Wave-4.5`. Entry item `WI-0248`, last allocated `WI-0247`. **`Significant`**: a
new recorded assessment table and a migration.
*Focus*: PIQ 09 §4's three cases as a recorded spectrum and a probability-weighted composite, and the immutable row
that makes the number reproducible from its own inputs. **The assessment moves no score and creates no expectation.**
*Wave Status*: `DONE` (2026-12-14) — the spectrum is computed by one pure calculator over the four methods, the
composite is a weighted mean over the methods that produced a value with its count and weighted share carried, and the
result is recorded as one immutable `ValuationAssessment` row naming the set's id **and** version.
*Decisions*: `DEC-184` (the weighting rule, the multiples' single entry, the floor outside, the dispersion and
disagreement definitions, the fingerprint's scope, re-record not recompute).

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0248` | `P2` | The spectrum and the probability-weighted composite | `DONE` |
| `WI-0249` | `P2` | The recorded assessment row and its read | `DONE` |
| `WI-0289` | `P1` | The refresh-budget facts read a probe day (discovered: a shared-store test dependence) | `DONE` |

### `WI-0248` — The spectrum and the probability-weighted composite

* *Description*: PIQ 09 §4's spectrum, computed rather than tabulated: per scenario the method values, the scenario
  composite **weighted by the set's authored method weights** (`D7`, revised — the sample workbook weights peer, DCF and
  DDM per company) and the **number of methods** it used, the weighted value over the authored probabilities, the
  dispersion, the range and the disagreement between methods in the base case. A scenario with no assessable method is
  `null` with its reason, never zero. The document's own composite row does not reconcile with its method rows, so the
  criteria test reproducibility, not the exemplar's figures.
* *Acceptance Criteria*: unit facts for the composite over four, two and one method (the count travels with the value);
  the weighted value equals Σ probability × composite; a scenario with no method → `null` + reason; dispersion and range
  computed from the scenario composites; the base-case disagreement measured; a probability set that does not sum to 1
  cannot reach the calculation.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `ValuationSpectrumCalculator` + `ValuationSpectrumModel` (`src/PIQ.Domain/Analytics/ValuationSpectrum.cs`,
  `DEC-184`): `Compute(inputs, cohort)` runs the four calculators and composes them per scenario; `Compose` is public over
  arbitrary readings, so the arithmetic is checkable without a record. **The composite** is `Σ wₘ vₘ / Σ wₘ` over the
  methods that produced a value **and** carry a weight, and it carries `MethodCount` **and** `WeightedShare` so a
  two-method composite at 0.6 of the weights cannot read as the whole opinion; a zero-weight method (the floor) is served
  and not composed. **The multiples enter once per scenario** at the first assessable price measure (P/E → P/S →
  EV/EBITDA), never averaged with each other. **The weighted value** is `Σ pₛ cₛ / Σ pₛ` over the scenarios that produced a
  composite, carrying `ScenarioCount` and `ProbabilityMass`. **Dispersion** is the weighted standard deviation about the
  weighted value, **range** is `[min, max]` of the composites, and **disagreement** is `max − min` over the base case's
  composing methods as an amount and as a percentage of the base composite, with the count. **A weight set or a
  probability set that does not sum to one is refused before any arithmetic** (`Refusal`, naming the sum measured). **The
  evidence fingerprint** covers the set fingerprint and version, the aggregates that entered and the cohort's medians with
  their counts — the last close is deliberately outside it. **21 unit facts** (`ValuationSpectrumTests`): the composite
  over four (125), two (150 at a weighted share of 0.8) and one method (300 at 0.4), the zero-weight floor, a scenario
  with nothing assessable (null + the reason naming each method), the weighted value (100 from 80/100/120 at ¼/½/¼), the
  weighted dispersion (48.9898 where an unweighted deviation would be 50), a single scenario's zero spread, the base-case
  disagreement (20 on a composite of 100 = 20%), the single-method base case (0, count 1), a **negative** method value counted rather than dropped (40 from 100 and −20 at half each), both refusals (1.5 and 1.25),
  the four-calculator wiring against the DDM's 25.50 and the P/E's 800, the multiples' single entry, the floor at 200 with
  weight 0 and outside the composite, one fingerprint for two runs and a different one for a changed cohort, the
  renormalised weighted value (93.3333 over 0.75 of the mass), and the answer's own sentences.
  **No route, no table, no migration in this item.**

### `WI-0249` — The recorded assessment row and its read

* *Description*: an arithmetic result that cannot be reproduced is an opinion. This item records one immutable
  `ValuationAssessment` row — the assumption-set id and version, the per-method values and absence reasons, the
  composite per scenario, the weighted value, dispersion, agreement, the fingerprint of the evidence read, the
  rationale, the author and the instant — and serves it back, or serves a named absence saying why there is none.
* *Acceptance Criteria*: `POST …/valuation/assessment` records under `Analytics.Execute`; `GET …/valuation` returns the
  latest with its set version; two runs over identical inputs write an identical fingerprint (unit fact); the stored
  MOIF scores and the expectation count are unchanged by the call (unit fact); a ticker with no active set → **409**
  naming it, not a fabricated assessment; the row is immutable — no update route, and a re-run writes a new row; the
  migration is applied and both counts recorded.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `ValuationAssessment` + its configuration + **migration 14** (`20261214111835_WAVE45_ValuationAssessments`,
  table `ValuationAssessments`): the composites, the weighted value, the scenario count and mass, the dispersion, the
  range, the disagreement and the floor as `decimal(18,4)` columns (declared explicitly — the nullable-decimal blind spot
  the kickoff names), `SpectrumJson` carrying every recorded method reading, the evidence fingerprint, the reason, the
  author and the instant. **The set is named, not joined** (id and version without a foreign key: no second cascade path,
  and the set is superseded rather than deleted). `ValuationAssessmentService`: `RecordAsync` reads the one input record,
  computes the spectrum, **verifies the set is still the current version** (a re-authored set answers 409 asking for a
  re-run), and inserts one row; `GetAsync` serves the latest by `CalculatedAt` or the named absence. Routes
  `POST /api/opportunities/{id}/valuation/assessment` (`Analytics.Execute`) and `GET …/valuation`
  (`Opportunity.Read`), with 400 on a blank rationale, 404 unknown, 409 no active set. The arithmetic is the **21 unit
  facts** above (`ValuationSpectrumTests`); **5 integration facts** (`ValuationAssessmentRouteTests`, real store): the row is
  computed and read back with the hand-computed base case **491.7153** (0.4 × 900 + 0.4 × 316.5382 + 0.2 × 25.50), floor
  **200**, three composing methods at a weighted share of 1.0 and four readings in the base scenario; a second run writes a
  **second row** with the **same fingerprint** and the read serves the later one (`2` rows); no active set → **409**
  naming the absence and the read still names it; a blank rationale → **400**, unknown id → **404**, no credential →
  **401**; and the assessment writes **no score and no expectation** (both read before and after, unchanged — the
  acceptance criterion calls it a unit fact, and it is proved on the store because the claim is about what was written).
  **Migration 14 on both stores**: development **54** tables / **14** migrations; hosted **54** / **14**.

### `WI-0289` — The refresh-budget facts read a probe day (discovered during `WAVE-4.5`)

* *Description*: `RefreshBudgetBasisTests` asserted that a refusal **names** its own billable label, while also reading
  the real day's window. The refusal names only the **three largest** labels of the window, so once three other suites'
  labels had been counted more often in the shared store on the same day — which any second run of the suite produces —
  the assertion failed for a reason the code never had. Discovered when the wave's integration gate ran (233 passed,
  **1 failed**), and fixed here because a wave cannot close on a red gate.
* *Acceptance Criteria*: both facts read a fixed probe day; the seeded rows and the window are the test's own; a run
  repeated on a busy day gives the same numbers; no product code changes.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `RefreshBudgetBasisTests` takes a `ProbeTimeProvider` fixed at `2031-03-04T12:00Z`, seeds at that instant
  and constructs the production `RefreshPolicyService` over it, so the day's window holds exactly the five harness rows
  and two billable rows the test put there (**2 passed**, and the full suite **234 passed / 0 failed**). No file under
  `src/` changed.

---

### WAVE-4.6: The Buy Arithmetic and the Staged Plan (`EPIC-404`)

*Session Context*: `Session: Stage-4-Wave-4.6`. Entry item `WI-0250`, last allocated `WI-0249`. **`Significant`**: the
plan is a new recorded table and a migration.
*Focus*: PIQ 09 §5.4 and §2 as arithmetic over the analyst's own numbers — the margin of safety, the maximum price, the
tranche ladder and the instalment plan — with the charter boundary written into the contract. **Note the updated
document moved Step 5**: §5.5 is now *pattern-based entry timing* (delivered in `WAVE-4.9`/`WAVE-4.10`), and the
execution tactics survive as §2's methods only, no longer as the workflow's step. **No order, no broker, no fill, no
position** (`D9`).
*Wave Status*: `DONE` (2026-12-14) — `WI-0250` and `WI-0251` delivered: the maximum price is the recorded composite less the
  authored margin with the last close and the distance beside it, and the staged plan is one immutable table with two shapes,
  validated, attributed and stating in its own row that it is not an order. (This status line carried `WAVE-4.17`'s text: a
  scripted replace wrote one wave's status into nine sections. Corrected 2026-12-13 with the wave's own state, as the kickoff's
  second trap predicted.)

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0250` | `P2` | The margin of safety and the maximum price | `DONE` |
| `WI-0251` | `P2` | The staged plan: tranches and instalments, never an order | `DONE` |

### `WI-0250` — The margin of safety and the maximum price

* *Description*: PIQ 09 §5.4's arithmetic with the margin authored and the composite recorded: the maximum price per
  scenario and for the weighted value, the distance from the last recorded close, and the document's two uncertainty
  bands (10–15%, 25–35%) presented as **guidance text in the form** rather than applied as a default. Every response
  states that the number is the multiplication of the analyst's own inputs and that the platform recommends nothing
  (`D1`, `DEC-111` amended for valuation only).
* *Acceptance Criteria*: the value equals composite × (1 − margin) to the served precision; a margin outside (0, 1) →
  **400**; the last close and the distance travel beside the maximum price, labelled a distance and not a signal; a set
  created without a margin is refused, and the guidance bands are text rather than a value (unit facts); every
  valuation response carries the disclosure field, and no field is named target, recommendation or rating (contract
  fact).
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `ValuationMaximumPriceCalculator` + its models (`src/PIQ.Domain/Analytics/ValuationMaximumPrice.cs`,
  `DEC-185`): `Compute` applies the authored margin to the recorded weighted value **and** to each recorded scenario
  composite, carrying the composite it multiplied; the distance is `(maximum price − last close) / last close` served as
  an amount, a percentage and a direction **word** (`above` / `below` / `level`) with one sentence that labels it a
  distance and says it is not a signal, and an **absence** (never zero) when no bar is recorded; the document's two bands
  travel as one **text** constant and no numeric band exists; the disclosure sentence is carried by every answer; a margin
  outside `(0, 1)` is refused twice — by `ValuationAssumptionRules` at authoring (**400** naming `marginOfSafety`, the band
  narrowed from `DEC-179`'s `[0, 1)` by `DEC-185` point 7) and by the calculator for a set recorded before the rule, served
  as a named refusal rather than repaired. `GET …/valuation` now derives it on every read from the recorded row, the margin
  of the set that row **names** (never the current set's, so a re-authored margin cannot re-price a recorded value) and the
  record's last close, and the read carries the disclosure too. **18 unit facts** (`ValuationMaximumPriceTests`): the
  headline **393.3722** from 491.7153 at 20%; the scenarios **320.0000 / 393.3722 / 480.0000**; the once-only midpoint
  rounding (**368.7865** at 25%); the distance **−6.6278 / −1.6570%** below a 400 close and **+43.3722 / +12.3921%** above a
  350 close, and **level** on equal numbers; the margin refused at **0, 1, 1.25 and −0.1**; an unreadable margin and an
  absent weighted value refused with their reasons; an absent close leaving the distance absent; the bands as text (and no
  numeric band property); the disclosure; the set version in the basis; and the contract fact that no field of any valuation
  answer is named target, recommendation or rating. **2 integration additions** on the real store: the read serves the
  maximum price at the recorded margin — `round(weighted × 0.8, 4)` — with the recorded 400 close, the direction word, the
  distance arithmetic, the bands and the disclosure, and the authored set's **margin of 0** answers **400** naming
  `marginOfSafety` (as does 1). Release **0/0**; unit **1011 → 1029**; integration `ValuationAssessmentRouteTests` **6/0**
  and `ValuationAssumptionRouteTests` **6/0**. **No table, no migration, no route in this item** — the plan is `WI-0251`.

### `WI-0251` — The staged plan: tranches and instalments, never an order

* *Description*: PIQ 09 §5.5's tactics as a record of intention — a tranche ladder (allocation percent at a price
  level) or an instalment plan (amount, cadence, count) — validated, attributed, and stating in its own contract that
  the platform places no order, holds no position and routes nothing. The sample workbook's block is the shape: the three
  authored discount tiers (20% / 25% / 30% off the weighted value) with their allocation shares (33% / 33% / 34%), each
  tier's price arithmetic and the shares summing to 100%. There is no execution path and no broker client: a replayed fill
  belongs to the backtest engine (`DEC-103`, `DEC-105`), not here.
* *Acceptance Criteria*: allocations must sum to 100% (a 90% plan is refused, naming the sum); tranche prices must be
  positive and strictly descending; a cadence must be one of the named values and a count positive; the served plan
  carries the not-an-order statement as a field and the panel shows it; a unit fact asserts that no type in the plan
  path references a broker, an order or a fill; the migration is applied and both counts recorded.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `ValuationExecutionPlan` + its configuration + **migration 15**
  (`20261214115921_WAVE46_ValuationExecutionPlans`, table `ValuationExecutionPlans`, **55** tables / **15** migrations on both
  stores): one immutable row with `Shape` ∈ {`Tranches`, `Instalments`}, the ladder as `TranchesJson` (allocation percent,
  absolute price, authored discount), the instalment terms as columns (`InstalmentAmount`, `InstalmentCadence`,
  `InstalmentCount`, `null` for the other shape), the statement field `NotAnOrderStatement`, and the inputs it names —
  assessment id, set id **and** version, weighted value, margin, last close and **session**. Every decimal declares
  `HasPrecision` explicitly (money `18,4`; margin `18,6`), nullable included — the trap the kickoff names. The assessment is
  named without a foreign key; the opportunity is the one cascade path. `ValuationPlanRules` is the **pure** validator:
  allocations sum to 100% within **0.0001** (a 33/33/24 ladder is refused naming **90**), prices positive and **strictly
  descending**, a cadence from {`Monthly`, `Quarterly`, `SemiAnnual`, `Annual`}, a count positive, a shape named, the two
  shapes never mixed, and each rung's price must equal the recorded weighted value less its stated discount within
  **0.0001** — the discount and the absolute are proved to be one fact rather than two claims (`DEC-185` point 5).
  `ValuationExecutionPlanService` refuses **409** when no assessment is recorded, when the named assessment is not the latest
  (naming both), and when the latest holds no weighted value; **400** with every rule refusal; **404** unknown opportunity; a
  second plan is a **second row** and the read serves the latest. Routes `POST`/`GET
  /api/opportunities/{id}/valuation/plan` (`Thesis.Modify` / `Opportunity.Read`). **22 unit facts**
  (`ValuationPlanRulesTests`): the workbook's 20/25/30% ladder on a 500 weighted value giving **400 / 375 / 350** with
  33/33/34 = 100; the 90% refusal naming the sum; a price of **401** refused where the discount implies **400**; ascending rungs
  refused; the bounds of a rung; a ladder with no weighted value refused; a quarterly schedule accepted and its cadence
  normalised; a cadence that is not named, a non-positive count and a non-positive amount refused; an unknown or absent shape
  refused; the two shapes not mixing; the missing assessment and reason; the not-an-order statement **as a field** of both the
  row and the payload; and the reflection fact that no property in the plan path is named or typed as a broker, an order, a
  fill or a position. **5 integration facts** (`ValuationExecutionPlanRouteTests`, real store): a ladder recorded and read back
  with the assessment id, set version **1**, margin **0.20**, the recorded close **400**, prices
  `round(weighted × (1 − discount), 4)` and the not-an-order field; a 90% plan **400** naming the sum and recording nothing; an
  unknown and an absent assessment **409**; a second plan as a second row (the read serves the latest, the table holds **2**);
  and the route guards — analyst **403** on the write but a **200** absence on the read, anonymous **401** on both, unknown id
  **404** on both. Release **0/0**; unit **1029 → 1051**; integration **234 → 240**; render **admin 21/147**; smoke **14**;
  seam **7**; image **`piq/webapi:3.3.94`**; migration **15** on both stores — development **55** tables / **15** migrations,
  hosted **55** / **15**.

---

### WAVE-4.7: The Valuation Surface (`EPIC-405`)

*Session Context*: `Session: Stage-4-Wave-4.7`. Entry item `WI-0252`, last allocated `WI-0251`.
*Focus*: the panels where PIQ 09's table actually reads — the thesis workbench and the opportunity detail page — and
the render evidence that proves they paint. **No package; the range strip is a hand-written SVG over the theme tokens**
(`DEC-063`, `DEC-132`).
*Wave Status*: `DONE` (2026-12-14) — the valuation surface renders from recorded values: the workbench panel (the method ×
  scenario table, the margin arithmetic, the range strip, the nine-cell grid, the ladder and the provenance footer), the
  detail page's compact block, and the gated assumption form; the render gate proves **23 routes / 162 assertions** as admin
  and **21 / 111** as analyst. The sensitivity grid is the one number the record did not carry; `WI-0290` (discovered here)
  serves it.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0252` | `P3` | The valuation panels | `DONE` |
| `WI-0253` | `P3` | The surface's evidence | `DONE` |
| `WI-0290` | `P3` | The sensitivity grid is served beside the assessment (discovered: the panel's grid had no route) | `DONE` |

### `WI-0252` — The valuation panels

* *Description*: on the thesis workbench, the assumption form (gated), the method × scenario table, the range strip, the
  sensitivity grid, the composite, the margin arithmetic, the tranche ladder and the provenance footer; on the
  opportunity detail page, the compact block (composite base, maximum price at the recorded margin, last close) or a
  named absence pointing at the form. The client binds what the server recorded and computes nothing (`DEC-035`).
* *Acceptance Criteria*: the panels render from the recorded assessment only (a contract fact asserts no valuation
  arithmetic in the client); an account without `Thesis.Modify` sees the table and the form's absence with the
  capability named (`WI-0200`'s precedent); the range strip is a hand-written SVG over the theme tokens, with no new
  package in the publish; the provenance footer names each input's source and as-of date; the detail block links to the
  workbench; the disclosure travels to the panel.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `PiqValuationPanel` (`src/PIQ.Client.Wasm/Shared/PiqValuationPanel.razor`) renders the workbench zone and
  `OpportunityDetail` the compact block, both from the served read only (`DEC-035`): the panel binds the recorded spectrum
  (one row per scenario with each method's reading, weight and value), the maximum price with the last close and the
  distance, the nine-cell grid, the ladder or the instalment terms, the plan's **not-an-order field** and the disclosure; the
  range strip is a **hand-written SVG** over the theme tokens (`DEC-063`, `DEC-132`) and the stylesheet gained one block of
  `.piq-valuation*` classes coloured only from tokens. The provenance footer lists every input the methods read with its
  value, status, as-of date and kind. The assumption form is **gated on `Thesis.Modify`**, seeds every field from the recorded
  set, posts the whole version through `POST …/valuation/assumptions` and re-reads the surface on success; an account without
  the capability sees `.piq-valuation-readonly` naming it (`WI-0200`'s precedent). The detail block shows the base composite,
  the maximum price, the last close and the distance, with a link to the workbench, or the named absence.
  `PiqApiClient` gained **five reads/writes** (`GetValuationAsync`, `GetValuationPlanAsync`, `GetValuationInputsAsync`,
  `GetValuationAssumptionsAsync`, `SaveValuationAssumptionsAsync`) and `src/PIQ.Client.Shared/ValuationContracts.cs` mirrors
  every served field. **3 unit facts** (`ValuationSurfaceContractTests`): the read binds every recorded number and the
  disclosure; the client's contracts carry exactly the server's fields (a parity fact over eight types); and the client's
  valuation types expose **no method that returns a number** — there is nowhere for a second calculation to hide.
  **No package in the publish**; no migration.

### `WI-0253` — The surface's evidence

* *Description*: the render gate's evidence for the two panels — routes and assertions, not a screenshot alone
  (`DEC-131`).
* *Acceptance Criteria*: the render check gains the workbench valuation route and the detail block; assertions cover the
  spectrum table's rows, the range strip, the sensitivity grid's nine cells, the margin line, the tranche ladder and the
  provenance footer; the analyst run asserts the read-only form and the named capability; a PNG per route; the numbers
  are recorded in the validation index as routes and assertions.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `tools/Invoke-ClientRenderCheck.ps1` gained **two routes** — `workbench-valuation` and `detail-valuation` — and
  the valuation fixture (the set, the assessment and the plan authored through the platform's own routes, with the plan's
  prices the recorded weighted value less the authored discounts). **Admin: 23 routes / 162 assertions**, exit 0; the panel's
  assertions cover the disclosure, three scenario rows, the margin block, the distance, the SVG strip, **nine cells with
  exactly one base cell**, three ladder rungs, the not-an-order field, five provenance entries and the form. **Analyst: 21
  routes / 111 assertions**, exit 0 — the panel renders, the disclosure reaches a reader, **no form is offered** and
  `.piq-valuation-readonly` names `Thesis.Modify`. One PNG per route under `artifacts/render-check/light` (git-ignored). The
  gate found its own defect: `data-base="@cell.IsBaseCell"` rendered `True`, so the selector failed — the attribute is now
  written lower-case and the run proves it.

### `WI-0290` — The sensitivity grid is served beside the assessment (discovered during `WAVE-4.7`)

* *Description*: `WI-0253`'s acceptance names the sensitivity grid's nine cells, and no route carried them: `SpectrumJson`
  records each method's value, not the cells the discounted cash flow produced. Found while designing the panel; the kickoff
  had named it as the one number the surface would need served. Rather than compute it in the browser (`DEC-035`) or drop the
  assertion, the read serves the grid for the base case, derived from the record and the set version the assessment names.
* *Acceptance Criteria*: `GET …/valuation` carries the grid with the base cell equal to the recorded DCF's own value; a read
  that cannot assemble the inputs names the absence rather than serving an empty grid; the client binds it and computes
  nothing; the render gate asserts nine cells and one base cell.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `ValuationSensitivityModel` (`src/PIQ.Domain/Analytics/ValuationSensitivity.cs`), `ValuationAssessmentRead`
  gained `Sensitivity`, and `ValuationAssessmentService.SensitivityAsync` derives it from `IValuationMethodInputService`'s new
  version-aware read (**the set version the assessment names**, not the current one) and `DiscountedCashFlowCalculator`;
  a read that cannot assemble the inputs answers a named absence. Unit facts in `ValuationSurfaceContractTests` bind the
  served grid; the integration fact in `ValuationAssessmentRouteTests` asserts **nine cells**, one base cell, and that the
  base cell **equals the recorded method's own value** — the derived number and the recorded reading are one number at those
  inputs. No table, no migration.

---

### WAVE-4.8: What Changed, and What Did Not (`EPIC-406`)

*Session Context*: `Session: Stage-4-Wave-4.8`. Entry item `WI-0254`, last allocated `WI-0253`. The only wave that can
be dropped without breaking a predecessor.
*Focus*: PIQ 09 §5.6 — reassess on assumption changes, not price moves — made possible by comparing two recorded
answers, and §6's critique applied to the platform itself: a third-party figure stays external. **No notification, no
alert, no signal.**
*Wave Status*: `DONE` (2026-12-14) — the comparison of two recorded assessments is derived on every read (the methods that
  moved, the set parameters that differ, the price move that changed nothing, and the explicit *nothing changed*), and the
  provider's target is quoted as an **external** figure with its ingestion provenance, never inside the arithmetic. **One
  column addition — migration 16** — records the close each assessment saw, because a price move needs both ends. No alert, no
  notification, no signal.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0254` | `P3` | What changed, and what did not | `DONE` |
| `WI-0255` | `P3` | The external figure stays external | `DONE` |

### `WI-0254` — What changed, and what did not

* *Description*: §5.6 says to reassess when the business changes rather than when the price moves, which is only
  possible if the platform can say what changed. This item compares two recorded assessments — the inputs that moved (a
  new period, a new close, a dividend event, a refilled statement), the assumption version and the parameters that
  differ, and the price move that moved nothing — as a recorded comparison, not an alert.
* *Acceptance Criteria*: the comparison names each moved input with its old and new value and date; a re-run with no
  input change and no new set reports "nothing changed" explicitly rather than an empty list; an assumption version
  change is listed parameter by parameter; the comparison is served under `Opportunity.Read` and rendered; no
  notification, alert or signal is produced.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `ValuationComparisonCalculator` (`src/PIQ.Domain/Analytics/ValuationComparison.cs`, `DEC-186`) compares two
  recorded rows: every method reading joined by scenario and method with its old value, new value and delta; the two set
  versions diffed **parameter by parameter** (horizon, terminal growth, margin, preferred equity, intangibles, the three
  weights, and each scenario's probability, growth, discount, multiple and dividend growth), each with its old and new value;
  and the close compared on its own, because the evidence fingerprint deliberately excludes it (`DEC-184` point 8). It is
  **derived on every read** from the latest two rows and the set versions they name, never stored; it watches nothing and
  produces no alert (`D9`). `NothingChanged` is an answer with its own sentence, not an empty list. `ValuationAssessments`
  gained **`LastClose` and `LastSession` (migration 16, `20261214133758_WAVE48_AssessmentClose`)** so the price move has both
  ends; the columns stay **outside the fingerprint**, so no recorded value changed. **9 unit facts**
  (`ValuationComparisonTests`): *nothing changed* as a sentence; a moved discounted cash flow **316.5382 → 320.0000** with
  delta **3.4618** alongside the unchanged peer multiple; a close **395 → 400** naming **1.2658%** and *no method's value
  changed*; a close that did not move; a set replacement listed with `marginOfSafety 0.15 → 0.2` and
  `scenarios[Base].discountRate 0.1 → 0.11`; a version that repeats the same numbers; an absent close as an absence; the
  two-row requirement; and the reflection fact that no valuation input record carries a target. **3 integration facts** on the
  real store: a bar at **420** after one at **400** moves the close and no method; a re-authored set at **0.25** margin is
  listed as versions 1 → 2 with `marginOfSafety`; and the full suite **243 / 0**. Rendered as the panel's comparison block
  (summary, moved methods, set changes, price statement) with **4 render assertions** as admin and **4** as analyst.

### `WI-0255` — The external figure stays external

* *Description*: PIQ 09 §6's critique applied to us: a provider's consensus target price — or any third-party fair
  value — is quoted as an external figure with its source and date, is never presented as the platform's own and never
  enters the composite.
* *Acceptance Criteria*: where `MarketStatistics.TargetPrice` is present the read serves it labelled external with its
  date, in a field whose name says so; a unit fact asserts the composite calculation cannot read it; where it is absent
  the field is a named absence, never a zero; the panel shows it beside — never instead of — the platform's own
  arithmetic.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `ExternalTargetModel` served as `ValuationAssessmentRead.ExternalTarget` (`DEC-186` point 6): the recorded
  `MarketStatistics.TargetPrice`, the **source and retrieval instant read from the ingestion record that wrote the snapshot**
  (`provider / feed` and `RetrievedAt`, so no column was added to a canonical table), and one label sentence — *External: a
  provider's consensus target price … it never enters the composite*. The read never computes it and the field name says whose
  number it is. When no snapshot is recorded, or its target is not positive, the answer is a **named absence**, never a zero.
  The composite cannot read it: a unit fact asserts `ValuationAggregates` and `ValuationMethodInputs` carry no target field, and
  `WAVE-4.6`'s name contract is refined rather than abandoned — the word *target* may appear only with the word *external*, and
  no field may be named recommendation or rating (the enforcement is the unit test). **1 integration fact** writes a snapshot
  and its provenance on the real store and proves the figure is served with `fixture-provider / consensus` and a date, that
  the absence is named before it exists, and that recording it beside the assessment **changes neither the weighted value nor
  the evidence fingerprint**. The panel renders it in its own block, apart from the platform's arithmetic, with **2 render
  assertions** as admin and **2** as analyst.

---

### WAVE-4.9: The Cup and the Handle (`EPIC-407`)

*Session Context*: `Session: Stage-4-Wave-4.9` — opened by `DEC-175`, which admits **pattern-based analytics** as the
updated PIQ 09 §3.5 defines them and supersedes the plan's `D3`. Entry item `WI-0257`, last allocated `WI-0256`.
*Focus*: the specification's update adds a method that is not a valuation. This wave measures the shape over recorded
bars and reports a **state**, its geometry and its projections — every tolerance named, the document's own wherever it
gives one and the platform's wherever it does not. **No schema, no provider call, no package, no new capability.**
*Wave Status*: `DONE` (2026-12-14) — the shape is measured over recorded sessions and served as a **state** (CupForming,
  HandleForming, PivotCleared, NotAPattern with the first failed condition), with every tolerance attributed to the document or
  to the platform, the pattern's own projections, and a structural boundary that keeps it out of the valuation. **No schema, no
  provider call, no package, no new capability** — migration stays **16**, tables **55**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0257` | `P2` | The cup-and-handle rule set, with every tolerance attributable | `DONE` |
| `WI-0258` | `P2` | The detector: a state, the geometry, and the first condition that failed | `DONE` |
| `WI-0259` | `P2` | The projections and the boundary: pivot, target, stop distance, and never in the composite | `DONE` |

### `WI-0257` — The cup-and-handle rule set, with every tolerance attributable

* *Description*: §3.5 gives four numbers — the handle retraces **⅓ to ½ of the cup depth**, the breakout volume is
  **+40% or more above the 50-session average**, the stop sits **5% to 8% below the pivot**, the target is **pivot + cup
  depth** — and leaves everything else open: what depth makes a cup, how long it must last, how equal the two rims must
  be, what distinguishes a rounded base from a V, how long a handle may run, and what ratio counts as declining volume.
  This item records **both** in one immutable rule set, each tolerance carrying its `source` — `document` or `platform`
  — plus an identity and a content fingerprint. Nothing is a hidden constant.
* *Acceptance Criteria*: every tolerance has a value and a source; the four document figures are exactly the document's;
  the rule set's fingerprint is stable for the same values and changes when any value changes; overriding one tolerance
  changes the fingerprint and the response names every value actually used; a unit fact asserts no tolerance is
  unset or defaulted at the point of use.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `CupAndHandleRuleSet` (`src/PIQ.Domain/Analytics/CupAndHandle.cs`, `DEC-187`): identity `cup-and-handle`, version
  **1**, a content fingerprint, and **16 tolerances**, each with its value and its **source**. The five `document` ones are the
  document's exactly — handle retracement **0.33 / 0.50**, breakout volume **1.40**, stop distance **0.05 / 0.08** — and the
  eleven the document leaves open are `platform` (rim symmetry **0.05**, minimum depth **0.08**, minimum cup sessions **35**,
  U-shape proximity **0.15**, minimum U sessions **5**, prior uptrend **0.10**, handle length **3–26**, declining-volume ratio
  **1.00**, window **120**, minimum window **40**). `With(name, value)` returns a **new** rule set with a new fingerprint, and
  the detection carries the values it used. Unit facts: every tolerance carries a valid source and the document's numbers are
  exact; an override changes the fingerprint and the answer names the overridden value; a name that is not a tolerance is
  refused. Every threshold the detector applies is read from the rule set it was handed — there is no hidden constant.

### `WI-0258` — The detector: a state, the geometry, and the first condition that failed

* *Description*: the detector over recorded sessions — the highest high in the first and last third of the window (the
  rims, with the symmetry tolerance), the lowest low between them (the bottom), the depth, the U-shape test (sessions
  within 15% of the bottom), the prior uptrend into the left rim, then the handle (its low, its retracement inside
  ⅓–½ of the depth, its declining volume, its length) and finally the pivot, cleared by a close above the right rim on
  ≥ 1.40× the 50-session average volume. It returns `CupForming`, `HandleForming`, `PivotCleared` or `NotAPattern` with
  the **first** condition that failed. Pure: no clock, no I/O, the window and the rule set passed in.
* *Acceptance Criteria*: unit facts for each of the four states over a hand-built series; a V-shaped base →
  `NotAPattern` naming the U-shape; a handle retracing 60% of the depth → naming the retracement; a handle on rising
  volume → naming the volume condition; a window shorter than the rule set's minimum → a **named absence**, not
  `NotAPattern`; every detection carries the rule-set identity and a fingerprint of the bars it read.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `CupAndHandleDetector` (`src/PIQ.Domain/Analytics/CupAndHandle.cs`, `DEC-187`): a pure function over the bars and
  the rule set it is handed — the rims (the highest high in the first and last third, the right rim **excluding a bar that has
  already closed above the left rim**, because the breakout is not the level it clears), the bottom, the depth, the U-shape
  count, the prior uptrend, the handle's low/retracement/volume/length, and the pivot cleared by a close on the rule set's
  breakout volume. Conditions are checked in a fixed order, so the first failure is the answer. **15 unit facts**: the
  `PivotCleared`, `HandleForming` and `CupForming` states over the hand-built series (left rim **100**, bottom **88**, depth
  **12**, handle **94.5**, close **101**); the V-shaped base → `uShape`; a 60% retracement → `handleRetracement`; rising handle
  volume → `handleVolume`; a shallow base → `depth`; a right rim that does not recover → `rimSymmetry`; no prior uptrend →
  `priorUptrend`; a series shorter than the rule set's minimum → a **named absence** (*at least 40 … absence, not a verdict*);
  every detection names the rule-set identity, version, fingerprint and a **bars fingerprint**. A **breakout whose volume is
  short** is `HandleForming` with `breakoutVolume` named — the close cleared the pivot and the volume did not confirm it.

### `WI-0259` — The projections and the boundary: pivot, target, stop distance, and never in the composite

* *Description*: the projections §3.5 defines — the **projected target** as pivot + cup depth, the **stop distance** as
  `(pivot − handle low) ÷ pivot` and valid only inside the document's 5–8% band, and the **breakout volume ratio** — served
  by `GET /api/opportunities/{id}/technical/cup-and-handle` under `Opportunity.Read`. The boundary is the item's other
  half: the pattern never enters the valuation composite, never moves a valuation, and is served as a geometry with its
  projections labelled as the pattern's own.
* *Acceptance Criteria*: **200** with the state, the geometry, the projections, the rule set and the fingerprint;
  **404** unknown id; **401** anonymous; the target equals pivot + depth exactly; a stop distance outside 5–8% is
  reported as out of band rather than quietly adjusted; a unit fact asserts the composite calculator's signature cannot
  take a pattern (the boundary is structural, not a comment); no provider call.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `CupAndHandleDetector.ComputeProjections` + `ICupAndHandleService` + the route
  `GET /api/opportunities/{id}/technical/cup-and-handle` (`Opportunity.Read`): the target is `pivot + depth` **exactly** (the
  unit and integration facts assert the identity against the served geometry), the stop is a **distance** reported *inside* or
  *outside* the document's 5–8% band rather than adjusted, and the statement says the projections are the pattern's own and *not
  an instruction*. The route serves the state, the geometry, the projections, the rule set (identity, version, fingerprint and
  every tolerance with its source) and a fingerprint of the bars read; **200/404/401** are proved on the real store. The
  boundary is **structural**: a reflection fact asserts no property of `ValuationAggregates`/`ValuationMethodInputs` is a
  cup-and-handle type and that no valuation calculator takes or returns one, and the service reads bars only. **3 integration
  facts**: the 120-session hand-built series served on the real store gives `HandleForming` with `breakoutVolume` named, rims
  **100/100**, bottom **88**, depth **12**, cup **90** sessions, handle **94.5** over **18** sessions, target **112** and stop
  **0.055** in band; a two-session record is a named absence at **2** sessions read; unknown **404**, anonymous **401**. No
  migration, no package, no provider call.

---

### WAVE-4.10: The Pattern on the Chart (`EPIC-407`)

*Session Context*: `Session: Stage-4-Wave-4.10`. Entry item `WI-0260`, last allocated `WI-0259`.
*Focus*: draw the geometry on the price chart that already renders the bars — the two rims, the cup bottom, the handle,
  the pivot line and the projected target — only when a detection says so. **No package, no client-side arithmetic**
  (`DEC-035`).
*Wave Status*: `DONE` (2026-12-14) — the shape is drawn over the bars it was measured on: the served rim, bottom and handle
  points, the pivot line and the pattern's projected target, labelled with the state and the rule set, and **nothing** when the
  detection is not a pattern. **No package, no client-side arithmetic** (`DEC-035`).

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0260` | `P3` | The shape drawn over the bars it was measured on | `DONE` |

### `WI-0260` — The shape drawn over the bars it was measured on

* *Description*: `PiqPriceChart` gains an overlay that draws exactly the points the detection served — the rims, the
  bottom, the handle's low, the pivot line and the projected target — labelled with the rule-set version and the state.
  Nothing is recomputed in the browser; when the detection says `NotAPattern` or is absent, nothing is drawn.
* *Acceptance Criteria*: the overlay draws the served points and no others (a contract fact asserts the payload's
  geometry is what the interop receives); no overlay on `NotAPattern` or on a named absence; the render check asserts the
  overlay's presence on a seeded series and its absence otherwise; the drawing uses the existing theme tokens
  (`piq-price-chart.js`); no package in the publish.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `PiqCupAndHandleOverlayProjection` (`src/PIQ.Client.Shared/PiqChartPayloads.cs`) projects the served detection into
  the four measured points — left rim, bottom, right rim, handle low — and the two levels — the pivot and the pattern's projected
  target — and returns **`null`** for `NotAPattern` or a named absence, so the chart draws nothing. `PiqPriceChart` takes the
  detection, passes the overlay to the interop as a **third payload** (a fourth argument, never a fifth export), and renders a
  labelled note and overlay block carrying `data-state`/`data-pattern` for the gate. `piq-price-chart.js` draws the points as a
  dashed line with markers and the levels as price lines, in `--piq-caution`, and removes both when the detection is not a
  pattern; `applyTheme` redraws it. **4 unit facts**: the overlay carries exactly the served points and levels; no pattern and
  no absence draw nothing; the client's contracts are field-for-field at parity with the server's five types; and the interop
  surface is still four exports with the payload grown (plus its overlay contract). The render fixture gained a **120-session
  qualifying series** from 2027-01-01 so the gate has a measured shape: **admin 23 routes / 169 assertions**, exit 0, with the
  overlay present and `data-state="PivotCleared"`. No package, no migration.

---

### WAVE-4.11: The Valuation Board (`EPIC-405`, `EPIC-408`)

*Session Context*: `Session: Stage-4-Wave-4.11` — opened on the lead's presentation direction (2026-12-12), after reviewing
`docs/reference/PIQ-09-Ten-Company-Valuation-Sample.xlsx`. Entry item `WI-0262`, last allocated `WI-0261`.
*Focus*: the workbook's first sheet, as a page — one row per tracked ticker with the whole decision on one line (close,
multiples, method values, bear/base/bull composite, weighted value, margin, maximum entry, required price change), plus
the block an analyst acts on next (moving-average distance, RSI, the three discount tiers and their allocation shares).
**No client-side arithmetic** (`DEC-035`), no chart package, no new capability.
*Wave Status*: `DONE` (2026-12-14) — the workbook's first sheet as a page: `GET /api/valuation/board` returns one row per tracked
  ticker in one payload, each cell a number or its named absence, and `/valuation` draws the columns, a **hand-written SVG** range
  strip per row, the technical context and the recorded tiers. **No client-side arithmetic** (`DEC-035`), no chart package, no
  new capability.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0262` | `P2` | The board read: one row per tracked ticker, in one payload | `DONE` |
| `WI-0263` | `P3` | The board page: the columns, the range strip, the technical context and the tiers | `DONE` |

### `WI-0262` — The board read: one row per tracked ticker, in one payload

* *Description*: the dashboard is a cross-company question and no route answers it: today a reader opens each ticker in
  turn. This item adds **one** read that returns a row per tracked ticker in the sample workbook's column order — symbol,
  company, reference close, the company's own multiple, the peer median and its count, the peer value, the DCF value, the
  DDM value, the asset floor, the bear/base/bull composite, the weighted value, the authored margin, the maximum entry
  price and the required price change — with each cell carrying either a number or the named absence that stands in its
  place.
* *Acceptance Criteria*: `GET /api/valuation/board` (`Opportunity.Read`) returns one row per tracked ticker, tracked rows
  without an assessment included with their absence; the maximum entry price is `weighted × (1 − margin)` and the required
  price change is `maximum ÷ close − 1`, both absent rather than zero when their operands are; a weighted value whose
  probabilities or method weights do not sum is **refused with the sum named**, as the sample workbook's "Review" does;
  one payload, no per-row round trip; no provider call; integration facts for the envelope and the anonymous **401**.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `ValuationBoardService` + `GET /api/valuation/board` (`Opportunity.Read`, `DEC-035`): one read over the tracked
  tickers — the latest assessment per ticker, the current set **with its scenarios** (the review's sums need them), the latest
  plan, the aggregates and the recorded sessions — returning one row per ticker in the workbook's column order. Every cell is a
  `BoardCell` (**a number or the named absence**), including the technical context: the distance from the 50- and 200-session
  means, the 14-session index (a new pure `RelativeStrengthIndexCalculator`, Wilder's smoothing, its edges stated) and the
  cup-and-handle state. The two derived cells are the workbook's own arithmetic, computed on the platform: **maximum entry =
  `weighted × (1 − margin)`** and **required change = `maximum ÷ close − 1`** as a percentage, each absent when its operands
  are. A set whose weights or probabilities do not sum to 1 is not used: the row carries a **Review** naming both sums, as the
  sample workbook's own Review row does. **2 integration facts**: a fully valued ticker's row carries the derived cells exactly
  (`round(weighted × 0.8, 4)` and `round(max ÷ 400 × 100 − 100, 4)`), the technical context and the pattern state; a ticker
  with no assessment carries its named absence and no maximum; the route answers **401** anonymously. No provider call.

### `WI-0263` — The board page: the columns, the range strip, the technical context and the tiers

* *Description*: the page that binds the board read — the workbook's columns in its order, a range strip per row showing
  bear/base/bull and the close against them, and beneath it the block the workbook calls *staged entry and technical
  context*: the distance from the 50- and 200-session averages, an RSI read (`D11`), the three authored discount tiers with
  their allocation shares, all labelled as context and none of it a signal.
* *Acceptance Criteria*: the table renders the served values and computes nothing; a ticker without an assessment shows
  its absence and a link to the assumption form; the range strip is a hand-written SVG over the theme tokens; the tier
  block shows each discount's price and its allocation share, summing to 100% or refusing; the render check asserts the
  columns, the strip, the tiers and the read-only state for an account without the authoring capability.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `Pages/ValuationBoard.razor` (`/valuation`, in the drawer as **Valuation board**): the workbook's columns in its
  order — close, own P/E, peer median with its count, peer value, DCF, DDM, floor, bear/base/bull, weighted, margin, maximum
  entry, required change — each cell bound from the served board and none computed in the browser (`DEC-035`); a **hand-written
  SVG range strip** per row placing the recorded composites and the weighted value; a technical-context row per ticker; and the
  **recorded tiers** with each discount's price and allocation share. A ticker without an assessment shows the served absence,
  and every row links to its detail page. The page carries the board's disclosure (*recommends nothing*). **1 unit contract
  fact** (the client's five board types are field-for-field at parity with the server's) and **6 render assertions**: one row per
  tracked ticker, the disclosure, the 16 columns, the strip, the context row and the tiers. Render **admin 24 routes / 175
  assertions** and **analyst 22 / 124**, both exit 0. No package, no migration.

---

### WAVE-4.12: The Workbook (`EPIC-408`)

*Session Context*: `Session: Stage-4-Wave-4.12`. Entry item `WI-0264`, last allocated `WI-0263`. **`D12` decides how it
is produced** — the platform ships no spreadsheet package today, so the export path is a decision, not an implementation
detail.
*Focus*: a reader who wants Excel gets the recorded assessment in the sample workbook's six-sheet shape, with every number
traceable to what the platform served. **No new runtime dependency without sign-off.**
*Wave Status*: `DONE` (2026-12-14) — the recorded assessment exports in the sample workbook's **six sections** as CSV, the path
  `D12` accepts, so the runtime gains **no** spreadsheet dependency: one header, then Summary, Inputs, Peers, Scenarios,
  Calculations and Sources, every value the platform's, and the same assessment exporting the same bytes.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0264` | `P3` | The recorded assessment as a workbook in the sample's six-sheet layout | `DONE` |

### `WI-0264` — The recorded assessment as a workbook in the sample's six-sheet layout

* *Description*: the sample workbook is six sheets — valuation summary, financial inputs, peer multiples, scenario
  assumptions, calculations and method & sources. This item reproduces that shape from the **recorded** assessment: the
  summary is the board read, the inputs carry their provenance and as-of dates, the peers carry their sources and caveats,
  the scenarios carry the authored set and its version, the calculations show each method's arithmetic for each scenario,
  and the sources sheet names the rule set, the assumption-set version and the evidence fingerprints. The path is the one
  `D12` accepts — a CSV export and a spreadsheet the reader assembles, until a package is approved.
* *Acceptance Criteria*: the same six sections exist in the export and every numeric cell traces to a served value; the
  scenario block states the probability and method-weight sums and refuses when they do not hold; the sources section
  names the assumption-set version, the rule set and the evidence fingerprint; two exports of the same assessment are
  byte-identical; the export adds **no** package to the runtime unless `D12` approved one, and the closure record says
  which path was taken.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: **the path `D12` accepts — CSV, no package.** `ValuationWorkbookService` + `ValuationWorkbookCsv` build the six
  sections from the recorded rows and serve them at `GET /api/opportunities/{id}/valuation/export` (`Opportunity.Read`,
  `text/csv`): **Summary** (symbol, close, base composite, weighted value, margin, maximum entry, required change, disclosure),
  **Inputs** (every input with value or absence, kind, status, provenance and as-of date), **Peers** (symbol, metric, multiple,
  source, as-of, caveat), **Scenarios** (the authored set per scenario **and the two sums**, with the export refusing and naming
  both when they do not hold), **Calculations** (per scenario: the composite and every method's value and weight), and
  **Sources** (assessment id, set id and version, set fingerprint, evidence fingerprint, author, the rules and the external
  figure). The rows are deterministic — invariant formatting, fixed section order, RFC 4180 quoting — so the same assessment
  exports the same bytes. **3 unit facts** (the header and section order, the quoting of commas/quotes/line breaks, two writes
  identical) and **integration facts**: the export is `text/csv` with all six sections for a recorded assessment, byte-identical
  on a second call, **409** naming *No assessment is recorded* for a ticker without one. No package, no migration.

---

### WAVE-4.13: Only What Exists (`EPIC-105`, `EPIC-111`)

*Session Context*: `Session: Stage-4-Wave-4.13` — opened on the lead's direction (2026-12-13): *"users want to see
symbols that exist and are useful nothing else, don't ever show those anywhere."* Entry item `WI-0265`, last allocated
`WI-0264`.
*Focus*: **one** server-side predicate decides whether an opportunity is a useful security, and every read that lists or
addresses one obeys it — the list, the fill schedule, the board, the reports and any export. The platform's fixture and
the junk row leave every user-facing surface; the gates address the fixture explicitly; the junk row is purged and the
ingestion boundary stops minting another. **No client-side filter, no toggle, no new capability.**
*Wave Status*: `DONE` — `WI-0265`, `WI-0266`, `WI-0267` and `WI-0279` complete and validated 2026-12-13 (validation:
`docs/validation/validation-index.md`; closure record: `docs/handoff/Wave-4-13.md`). Release **0 warnings / 0 errors**;
unit **894 / 0**; integration **204 / 0**; render **admin 20 routes / 132 assertions**, `pm` **19 / 126**, `analyst`
**18 / 97**; smoke **14 claims**; seam **7**; image **`piq/webapi:3.3.77`**.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0265` | `P2` | The visibility predicate: one rule, every read that lists or addresses an opportunity | `DONE` |
| `WI-0266` | `P2` | The gates opt in, and no reader ever does | `DONE` |
| `WI-0267` | `P2` | The junk row leaves, and the boundary stops minting one | `DONE` |
| `WI-0279` | `P2` | The render check's subject is a visible ticker, not the fixture | `DONE` |

### `WI-0265` — The visibility predicate: one rule, every read that lists or addresses an opportunity

* *Description*: a row is shown when the record can describe it as a real security — a valid ticker shape, not the
  platform's fixture prefix, and an identity that resolved an exchange. That is the evidence `WAVE-3.55` already applies
  to refuse an ineligible fill, promoted to the **visibility** rule and consumed by every read.
* *Acceptance Criteria*: one predicate, asserted by a unit fact per clause and a fourth for a new ticker whose identity
  resolved and has no bars yet (visible); the list excludes a hidden row and its total agrees; `GET /{id}` for a hidden
  row answers 404 with the reason; no client filtering; integration facts for the list, the by-id route and a visible
  ticker.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `OpportunityVisibility` (Domain) holds the rule in **two forms** because EF cannot execute a method —
  `Visible`, an expression the repository queries with, and `IsVisible`/`Ineligibility` for the reads that already hold
  the identity — and a unit fact runs both over the same table of cases and fails if they disagree. `OpportunityQueryFilter`
  gained `IncludeHidden` (default **false**), applied in the one place `QueryAsync` and `CountAsync` share, so a page and
  its total cannot disagree; `IOpportunityQueryService.GetAsync`/`GetBySymbolAsync` take the flag and answer `null` (→
  **404**) for a hidden row, with the reason in the problem detail. **3 unit facts** (`OpportunityVisibilityTests`, 11
  cases plus the two forms agreeing plus the no-history case), unit **876 → 889**; **3 integration facts**
  (`VisibilityRouteTests`: the list serves only usable securities with a matching total; a hidden row is 404 by id and
  reachable only with the flag; a visible ticker is unaffected), integration **201 → 204**.
* *The harness had to learn the rule too*: the seed's opportunities carried no exchange, so they became invisible and
  five older suites that read the list ambiently found nothing. `CreateOpportunityAsync` now records `NASDAQ` on the
  identity, three suites ask for `includeHidden=true` because they are not testing visibility, and one visible
  opportunity (`PIQAMBIENT`) is kept for any suite that reads the list without creating a row.

### `WI-0266` — The gates opt in, and no reader ever does

* *Description*: the smoke test reads `SMOKE-ZZ` by symbol and the render check uses it for the chart routes, so the server
  needs one explicit way for them to ask.
* *Acceptance Criteria*: without the flag both the list and the by-id route hide the fixture; with it they answer as
  before; both tools pass it and keep their claims; no page, panel or export passes it.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `includeHidden` on the list and on the detail route; both tools pass it on every fixture read. Image
  **`piq/webapi:3.3.77`** built, the hosted API recreated on it, and the smoke test held **14/14 claims** — including
  `GET /api/opportunities?symbol=SMOKE-ZZ&includeHidden=true` → `items=1`, which is the opt-in working end to end.
* *The render gate failed, and not on the product*: **8 of 20 routes** failed every assertion that expects `SMOKE-ZZ` on a
  **page** — the list holding it, the detail page naming it, the dashboard and workbench routes built from its id, the
  archive and restore actions on its row. The UI hides it by design; `includeHidden` is an API flag and cannot make a
  hidden row appear on a page. The tool's subject must move to a **visible** ticker and its seeded evidence with it
  (`WI-0279`).

### `WI-0279` — The render check's subject is a visible ticker, not the fixture

* *Description*: the render gate drives every data page from the platform fixture's identifier, because `WAVE-3.11` needed a
  row whose bars, attribution and contracts were seeded. `WI-0265` hides that row from every reader, and `includeHidden` is
  an API flag that cannot change what a page renders, so **8 of 20 routes** now fail on the fixture's absence rather than on
  a defect.
* *Acceptance Criteria*: `tools/Seed-RenderFixture.ps1` seeds its bars, attribution and contracts onto a **visible** tracked
  ticker; `tools/Invoke-ClientRenderCheck.ps1` drives the detail, dashboard, workbench, archive and restore routes from that
  subject's identifier and asserts its symbol, not `SMOKE-ZZ`; the gate returns to green with its route and assertion counts
  recorded; no page or export passes `includeHidden`.
* *Status*: `DONE` — the item table and the wave closure carry the evidence; this line was left stale when the wave closed. Reconciled 2026-12-14 (`W5.0`).

### `WI-0266` — The gates opt in, and no reader ever does

* *Description*: the smoke test reads `SMOKE-ZZ` by symbol and the render check uses it for the chart routes, so the
  server needs one explicit way for them to ask: `includeFixtures=true` on the list read and on the by-id route. The
  gates pass it, the runbook records why, and no user-facing surface does — the default is the product's answer.
* *Acceptance Criteria*: without the flag, `GET /api/opportunities?symbol=SMOKE-ZZ` answers an **empty page** and the
  by-id route answers **404**; with it, both answer as today; `tools/Invoke-HostedSmokeTest.ps1` and
  `tools/Invoke-ClientRenderCheck.ps1` pass the flag and keep their existing claims (the smoke claim `items=1 …
  symbol=SMOKE-ZZ` still holds **with** it); the runbook section that starts the group documents the flag and why the
  fixture is gate-only; no page, panel or export passes it.
* *Status*: `PROPOSED`

### `WI-0267` — The junk row leaves, and the boundary stops minting one

* *Description*: `UNKNOWN` is not a security, has no history worth keeping, and no view should ever show it. It is purged
  through the audited administrator route and the ingestion boundary stops minting another: a payload that carries no
  symbol is refused with its reason instead of writing an identity named `UNKNOWN`.
* *Acceptance Criteria*: the purge reports the row removed and a by-symbol read afterwards finds nothing; the audit
  statement names the principal and the reason; a symbol-less payload is refused with the reason and writes no row; the
  store's list holds only useful securities afterwards.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `CanonicalIngestionService.RequireSymbol` refuses a payload whose normalizer and connector both read no
  symbol — the `"unknown"` fallback is gone — and refuses a blank one after trimming; **3 unit facts**
  (`IngestionSymbolGuardTests`: the refusal and its reason, a blank symbol, a padded symbol trimmed), unit **889 → 894**.
  The purge ran through `DELETE /api/opportunities/{id}?confirm=UNKNOWN` as the administrator:
  `{"outcome":"Purged","symbol":"UNKNOWN","confirmation":"UNKNOWN","documentsDeleted":60,"catalogArtifactsPurged":8,"memoryRecordsDeleted":0,"purged":true}`,
  and the store went from **7** rows to **6** with no `UNKNOWN` in the list, hidden or not.

---

### `WI-0281` — The fill schedule is an icon and a modal, never a panel

* *Description*: the lead, twice: the tier-aware fill schedule *"should not be placed right there as if it were more
  important than other panels"*, and *"only shown as an icon that does not disturb the other working areas"*. It was a
  panel above the tabulation carrying a flat list of the same symbols the table already shows — and the fixture among them.
* *Acceptance Criteria*: the page renders no `section.piq-fill-schedule`; the entry point is a glyph in the toolbar with an
  accessible name; the plan, its cost, the counts and the run control live in a modal; excluded rows are counted rather
  than listed; the render check asserts both the absence and the control.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `Opportunities.razor` drops the panel and puts a 16 px glyph in the archive toolbar
  (`data-action="fill-schedule"`, `aria-label` and `title` naming the planned cost and the remainder); the modal
  (`piq-modal-backdrop`/`piq-modal`, the Settings dialog's classes) states what the schedule is — *the subscription's calls
  are a shared budget, reading the plan costs nothing, running it is an administrator act* — shows planned/remaining/
  renewal and runnable-of-total as a definition list, lists only the entries a reader can act on, and **counts** the
  excluded rows instead of naming them. Image **`piq/webapi:3.3.78`** deployed; the render gate asserts
  `.piq-fill-schedule` = **0 elements** and `[data-action=fill-schedule]` = **1**, and passes on all three identities:
  **admin 20 routes / 133 assertions**, `pm` **19 / 127**, `analyst` **18 / 98**.
* *Second pass, on the lead's word "no static tickers in the modal"*: the symbol list is **gone**. The modal now carries
  the budget and the **counts** — planned, remaining and renewal, runnable of total, deferred, not fillable — with one
  sentence saying what a deferred ticker is and why an unfillable row is counted rather than named: *"the count is the
  message; the table behind this dialog names the tickers."* Image **`piq/webapi:3.3.79`** deployed; the gate passes on
  all three identities (**admin 20 routes / 133 assertions**, `pm` 19 / 127, `analyst` 18 / 98).
* *Residual*: the modal closes on the backdrop and on **Close**, not on Escape, and focus is not trapped — the same
  keyboard gap `PiqSettingsDialog` has, and its own item if the lead wants it.

---
### WAVE-4.14: The Space Between Controls (`EPIC-111`)

*Session Context*: `Session: Stage-4-Wave-4.14` — opened on the lead's report (2026-12-13): *"a control that may follow
another should be separated with some margin… I see some panels with controls that follow this sensible separation with
easy to read layout but this is not managed all around and it should be."* Entry item `WI-0268`, last allocated
`WI-0267`.
*Focus*: one rule for the space between controls that follow one another, applied to every panel, and asserted
**geometrically** rather than by eye. The audit already found the cause: `.piq-actions` is used in two pages and defined
in **no** rule, so a cluster inherits whatever `gap` its parent happens to carry — `0.35rem` in one panel, `0.85rem` in
another, nothing where the buttons are plain inline elements. **No package, no new component.**
*Wave Status*: `DONE` (2026-12-14) — one spacing rule for every control cluster, applied and **measured**: `.piq-actions` and
  `.piq-sample-row` carry the token, the detail page's tag row and the theme/trace choices take it too, and the render gate
  asserts the measured gap (8px), the space between two adjacent controls (8px) and the cluster's block rhythm (16px) as
  numbers. **No package, no new component.**

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0268` | `P3` | The rule, and the audit that finds every cluster | `DONE` |
| `WI-0269` | `P3` | Apply it everywhere, and assert the geometry | `DONE` |
| `WI-0280` | `P3` | The geometric assertion, and the panel clusters that need it (discovered) | `DONE` |

### `WI-0268` — The rule, and the audit that finds every cluster

* *Description*: define the spacing scale the platform already uses elsewhere — the control cluster is a flex row with a
  stated `gap`, a cluster is separated from the content above it by the panel's own rhythm, and a control that follows a
  block of text gets that rhythm rather than an inline margin. Then audit every panel and list: which clusters already
  obey it, which rely on a parent's accidental gap, and which use an ad-hoc `margin-left`/inline style.
* *Acceptance Criteria*: the rule is written in `app.css` beside the other tokens, with one `.piq-actions` definition
  (currently used twice and defined nowhere); the audit is recorded as a table — screen, cluster, current gap, verdict —
  with every ad-hoc inline margin named; nothing is changed by this item.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `app.css` now carries the scale beside the palette tokens — `--piq-control-gap: 0.5rem` and
  `--piq-block-rhythm: 1rem` — and the **one** `.piq-actions` rule that uses them (flex row, `gap`, `margin-block`, and
  `> * { margin: 0 }` so a control's own margin cannot re-introduce the drift). The audit, measured:

  | Cluster | Where | Current separation | Verdict |
  | :--- | :--- | :--- | :--- |
  | Action row | `Dashboard.razor:116` | `.piq-actions` used, **defined nowhere** — inherited its panel's gap | now the rule |
  | Action row | `Opportunities.razor:105` | same | now the rule |
  | Every other control pair | inline siblings in panels, the settings dialog, the detail page | whatever the container happened to declare | `WI-0269` |
  | Inline `style="…margin…"` in Razor | — | **none** (0 matches across pages, components and layout) | clean |
  | CSS `margin-*` rules | 15 | 2 legitimate (`margin-left: auto` pushes a control right, `margin-top: auto` pins the drawer's bottom group), 13 incidental | `WI-0269` |
  | Distinct `gap` values in the stylesheet | **16** (0.15, 0.25, 0.3, 0.35, 0.4, 0.45, 0.5, 0.6, 0.75, 0.85, 1, 1.1, 1.25, 1.5 rem and two two-value forms) | the measured cause | collapsed to one token by the rule |

* *What changed, honestly*: the two existing `.piq-actions` rows now take the rule, because a definition that changes
  nothing is not a rule. No other panel's markup or CSS was touched; the full application is `WI-0269`, which also runs the
  render gate and measures the pixels.

### `WI-0269` — Apply it everywhere, and assert the geometry

* *Status*: `DONE` (2026-12-14) — the rule's application is delivered with `WI-0280`, which carries the acceptance criteria and
  the evidence: `.piq-sample-row`, `.piq-detail-tags`/`.piq-detail-facts` and the theme/trace choice rows now take
  `var(--piq-control-gap)`, and the render gate measures the result.

### `WI-0280` — The geometric assertion, and the panel clusters that need it

* *Description*: the spacing rule is written and two clusters take it; what remains is the half that proves it — a render
  assertion that measures the gap between two adjacent controls and the rhythm between a cluster and the text above it — and
  the markup work on the control rows the audit named (`OpportunityDetail`'s refresh, backfill, filings, fill and purge
  actions; the settings dialog's footer). Those pages are asserted by the gate, so the change and its measurement belong in
  one session.
* *Acceptance Criteria*: the render check asserts the measured pixels of a cluster's `gap` and its `margin-block` as
  numbers (1 px tolerance against `--piq-control-gap` and `--piq-block-rhythm`); every audited cluster is wrapped in
  `.piq-actions` or takes the rule through its container; no cluster measures less than the token; both identities that can
  see the pages pass; the counts are recorded.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: the rule is applied to every audited cluster — `.piq-actions` (defined once, with `margin-block: var(--piq-block-rhythm)`),
  `.piq-sample-row`, `.piq-detail-tags`/`.piq-detail-facts` and the settings dialog's `.piq-theme-choice`/`.piq-trace-choice`
  rows now take `var(--piq-control-gap)` instead of their own decimals. The render gate **measures** the result as numbers, on
  the dashboard and the detail page: the cluster's computed `gap` is **8px**, the space between two adjacent controls is
  **8px**, the cluster's `marginBlockStart` is **16px** (the block rhythm), and the detail page's action cluster is **8px** —
  four assertions, all inside the 1px tolerance the item states. **admin 24 routes / 179 assertions** and **analyst 22 / 128**,
  both exit 0. No package, no new component, no migration.

* *Description*: make every cluster take the rule — the two `piq-actions` rows, the action rows in the detail, thesis,
  dashboard and workbench panels, the settings dialog and the schedule — and remove the ad-hoc inline margins the audit
  found. The render check asserts the **measured** gap between two adjacent controls and the distance from the cluster to
  the content above it, the way it already asserts the collapse toggle's placement (`WAVE-3.42`, `WAVE-3.47`).
* *Acceptance Criteria*: every audited cluster measures the rule's gap (a tolerance of 1 px) on the asserted routes; a
  control that follows text measures the block rhythm, not zero; no `style="margin` remains on a control; the render
  check reports the measured pixels as a number in its assertions; both themes hold, since the rule is spacing and not
* *Status*: `IN PROGRESS` (2026-12-13) — **half delivered, honestly**
* *Delivered now*: the rule is in the stylesheet (`WI-0268`) and the two existing `.piq-actions` rows take it; **no inline
  `style="…margin…"` remains on any control** (0 matches across pages, components and layout); the two tokens are spacing
  only, defined on `:root`, so both themes hold by construction rather than by a second rule.
* *Not delivered, and why*: the **geometric assertion** — the render check does not yet measure a cluster's gap or the
  rhythm between a cluster and the text above it — and the **application to the panels' control rows**, which needs markup
  work on the detail page's refresh/backfill/filings/fill actions and on the settings dialog. Each of those pages is
  asserted by the render gate, so the change has to be made and measured together, and the gate takes a full run per
  identity. Registering the remainder as `WI-0280` is more honest than calling this done on half its criteria.
* *Status*: `PROPOSED`

---

### WAVE-4.15: The Groups (`EPIC-105`)

*Session Context*: `Session: Stage-4-Wave-4.15` — opened on the lead's direction (2026-12-13): a ticker may belong to one
or more groups, a group has a state, and a group is retired when it is no longer needed. Entry item `WI-0270`, last
allocated `WI-0269`. **`Significant`**: a new aggregate and a migration (`DEC-177` accepted at the open).
*Focus*: a **group** is a named set of tracked tickers — many-to-many, with a state and an audit — so a reader can work
with "the four I follow" instead of the whole store. It is **not** a portfolio (`DEC-106` stands): no positions, no
weights, no capital. **No provider call, no capability of its own unless `D13` says otherwise.**
*Wave Status*: `DONE` — `WI-0270` and `WI-0271` complete and validated 2026-12-13 (validation:
`docs/validation/validation-index.md`; decision: `DEC-177`). Release **0 warnings / 0 errors**; unit **894 / 0**;
integration **204 → 207**; seam **7**; migration **11** applied on the host instance **and** on the hosted store. **The
editor is `WAVE-4.16`**: until it lands a group is reachable by API only.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0270` | `P2` | The group record: a name, its members, its state and its audit | `DONE` |
| `WI-0271` | `P3` | The group routes, and the lifecycle they enforce | `DONE` |

### `WI-0270` — The group record: a name, its members, its state and its audit

* *Description*: a `TickerGroup` with a name (unique, case-insensitive, 1–64 characters), a description, a state
  (`Active`, `Inactive`, `Retired`), the principal that created it, the instant, and — for retirement — the principal and
  reason. Membership is a join row per ticker, unique per group and opportunity, so **one ticker may belong to many groups
  and a group holds many tickers**. Retiring keeps the membership readable for the record and takes the group out of every
  selector; it is the "no longer needed" state, not a delete. A group with no members is allowed (an empty shell is a
  draft, not an error).
* *Acceptance Criteria*: the migration applies on a fresh store and on the host, with both counts recorded; a ticker can
  be added to three groups and all three reads return it; a duplicate name is refused case-insensitively with the taken
  name; adding the same ticker twice is idempotent (one row, 200); a retired group's membership still reads by id; the
  state transition Active → Inactive → Retired is recorded with the principal and instant for each step; every write
  records who did it.
* *Status*: `DONE` — the item table and the wave closure carry the evidence; this line was left stale when the wave closed. Reconciled 2026-12-14 (`W5.0`).

### `WI-0271` — The group routes, and the lifecycle they enforce

* *Description*: the routes the editor and the reads need — list groups with their member counts and state, read one with
  its members, create, rename, add and remove a member, activate/deactivate, retire (with a reason), and restore — each
  refusing in the platform's own words: a retired group is read-only until restored, a member that is not a visible
  opportunity is refused by the visibility rule (`WAVE-4.13`), and a retired or unknown group id is a **404**.
* *Acceptance Criteria*: the routes answer **200/201**, **400** (name, unknown member), **403** (an account without the
  capability `D13` names), **404** (unknown or retired group on a write), **401** anonymous; a retired group's member
  operations are **409** naming the state; restore returns it to its previous state; integration facts per status; no
  route calls a provider.
* *Status*: `DONE` — the item table and the wave closure carry the evidence; this line was left stale when the wave closed. Reconciled 2026-12-14 (`W5.0`).

---

### WAVE-4.16: The Group Editor and Its Consumers (`EPIC-111`, `EPIC-105`)

*Session Context*: `Session: Stage-4-Wave-4.16` — opened on the same direction: the editor *"should not be placed right
there as if it were more important than other panels"*, so it is **an icon that opens a modal**, and the reads take a
group. Entry item `WI-0272`, last allocated `WI-0273`; `WI-0283` joined it from `WAVE-4.15`'s probe.
*Focus*: the group becomes the thing the work is scoped to — the list, the fill schedule, the board and the cohorts — and
the editor is reachable by an icon only, never occupying a panel of its own. **No package, no page of its own.**
*Wave Status*: `DONE` — `WI-0272`, `WI-0273` and `WI-0283` complete and validated 2026-12-13 (validation:
`docs/validation/validation-index.md`, the `WAVE-4.16` and `WI-0283` sections). Release **0/0**; unit **894 / 0**;
integration **207 / 0**; render **admin 20 routes / 135 assertions**; smoke **14 claims**; seam **7**; image
**`piq/webapi:3.3.82`**. **The group editor's membership list is unrefined** — it renders one checkbox per loaded row, so a
store of a hundred or more tickers cannot be browsed (`WI-0285`, `WAVE-4.16-Refinement`).

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0272` | `P2` | The reads take a group: the list, the schedule, the board and the cohorts | `DONE` |
| `WI-0273` | `P3` | The group editor: an icon and a modal, and nothing else | `DONE` |
| `WI-0283` | `P2` | The schedule takes a group | `DONE` |

### `WI-0272` — The reads take a group: the list, the schedule, the board and the cohorts

* *Description*: an optional `groupId` on the reads that already take a scope — `GET /api/opportunities`, the fill
  schedule, the valuation board, and the cohort routes that today take a comma-separated id list (the risk reads and the
  valuations' `?peers=`). With a group named, each returns its rows for that group and says so in the payload; with none,
  it behaves as today. The ad-hoc id list stays available, because a cohort is often a one-off question.
* *Acceptance Criteria*: each read accepts `groupId`, resolves it through the same read, and names the group in its
  response (id and name) or states that it read the whole store; an inactive group is still readable (that is what
  inactive means) and a retired one is a **404**; a cohort route given a group uses its members and reports the count;
  the fill schedule's plan is computed over the group's tickers only; a group with no members answers an empty result
  with a note, not an error.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: the **list** takes it — `OpportunityQueryFilter.GroupId`, applied in `OpportunityRepository.Apply` so a page
  and its total agree (`WI-0272`'s half), and the toolbar's select reloads the page through it. Live: 5 tickers unfiltered,
  *Banks* holds 2, the scoped read answers `totalCount=2 symbols=AAPL,AMZN`, an unknown group answers 0. The schedule and
  the cohort reads took their half in `WI-0283`; the board and the cohort routes that do not exist yet inherit it when they
  land (`WI-0262`, `WAVE-4.11`).

### `WI-0273` — The group editor: an icon and a modal, and nothing else

* *Description*: one icon button in the Opportunities page's header — a glyph, a label for a screen reader, a tooltip —
  that opens a modal editor: the groups with their state and member count, the selected group's members with add and
  remove, the name and description fields, activate / deactivate / retire, and the confirmation a retire needs. The
  modal follows `PiqSettingsDialog`'s contract (Escape, backdrop, Close) and leaves the page's layout untouched: no panel,
  no reserved space, no new row in any grid.
* *Acceptance Criteria*: the icon is the only entry point and adds no visible layout change to the page (the render check
  compares the page's measurements with and without the feature's markup); the modal opens, edits a group, adds and
  removes a member, changes state, retires with a reason, and closes on Escape and backdrop; a reader without the
  capability sees the groups **read-only** with the capability named, never a button the server refuses (`WI-0200`'s
  precedent); a retired group is not offered in the read selectors; the render check asserts the icon, the modal opening,
  one edit and the read-only state.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: the folder icon (`data-action="ticker-groups"`) opens `data-action="ticker-groups-dialog"`; two render
  assertions hold both controls (`[data-action=ticker-groups]` ≥ 1, `[data-action=group-filter]` ≥ 1), render **admin
  20 routes / 135 assertions**, image `piq/webapi:3.3.81`. The **membership list inside it is the defect this wave records
  rather than fixes**: one checkbox per *loaded* row, so it is unusable at a hundred tickers and it cannot even see past the
  page's first fifty — `WI-0285`.
### `WI-0283` — The schedule takes a group

* *Description*: `WI-0272` gave the **list** a `groupId`; the fill schedule still planned across the whole store, so a group
  scoped what you look at but not what the platform spends. This item put the scope in the one reader every consumer
  shares, so no caller can forget it.
* *Acceptance Criteria*: `GET`/`POST /api/opportunities/fill/schedule` accept `groupId` and plan only the group's tickers;
  `ITrackedTickerReader.ReadTickersAsync` takes the group so every consumer inherits it; the schedule modal passes the
  selected group; a unit fact pins the reader's filter and an integration fact pins the scoped schedule.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `ITrackedTickerReader.ReadTickersAsync(ct, groupId)` restricts its query to the group's members, so the
  schedule read and the run both inherit it; live on image `3.3.82` the whole store plans **6** entries and group *"Banks
  78092"* plans **2** (`AAPL`, `AMZN`). Validation: `docs/validation/validation-index.md`, `WI-0283`. The board and the
  cohort reads that take no group yet are `WI-0262` (`WAVE-4.11`) and inherit the reader when they land.

---

### WAVE-4.16-Refinement: The Group Editor's Membership List (`EPIC-111`)

*Session Context*: `Session: Stage-4-Wave-4.16-Refinement` — opened on the lead's report (2026-12-13): *"in the 'Ticker
groups' I see the list of candidate to add or remove for a group by clicking on a checkbox, the issue here is that when I
have one hundred or more tickers this static list is unusable, it must be a combo-box or search area where I can browse
through the tickers with their expanded name to select from and include or exclude those from the group being edited."*
Entry and only item `WI-0285`. A refinement of a closed wave rather than a re-opening (`AGENTS.md` §7). **`Standard`**:
an optional read filter and a hand-written control — no table, no migration, no package, no new capability.
*Focus*: the membership picker becomes a **search over the whole store** instead of a checkbox per row of the page: type a
symbol or a company name, read the matches with their expanded names, tick to include and untick to exclude, and see the
group's members as a list with Remove. **The result list is bounded and counted** — twenty matches at a time with the
number that matched — so a hundred tickers are browsable and the reader always knows whether the list is the whole store or
the top of it.
*Wave Status*: `DONE` — `WI-0285` complete and validated 2026-12-13 (`DEC-180`); release **0/0**; unit **952 → 959**;
integration **213 → 218**; render **admin 21 routes / 140 assertions**, analyst **19 / 103**; smoke **14 claims**; seam
**7**; image **`piq/webapi:3.3.87`**; **no migration** (13 on both stores, unchanged). Validation:
`docs/validation/validation-index.md` (`WAVE-4.16-Refinement`); record: `docs/handoff/Wave-4-16-Refinement.md`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0285` | `P2` | The membership picker searches the store, and shows each ticker's name | `DONE` |

### `WI-0285` — The membership picker searches the store, and shows each ticker's name

* *Description*: the editor renders one checkbox per row the **list page** loaded, so it cannot reach a ticker past the
  page's first fifty, it repeats whatever the list's group filter happens to be showing, and a store of a hundred tickers
  turns it into a wall of symbols. This item replaces it with a picker: a search field over the whole tracked store
  (`GET /api/opportunities?search=`), a result list carrying **symbol and company name** (bounded to twenty with the matched
  count), a checkbox per result that includes or excludes the ticker, and the group's own members as a list with a Remove
  action and their names — read from the group, not from the page.
* *Acceptance Criteria*: the picker searches by symbol fragment **and** by company name, case-insensitively, over the whole
  tracked store (not the loaded page); each result shows the expanded company name beside the symbol; a search that matches
  nothing says so rather than showing an empty list; the result count says how many matched and bounds the rendered rows; the
  group's members are listed with their names and each can be removed without searching; the list route's `search` composes
  with `groupId` and never returns a hidden row; a unit fact pins the filter's normalization and the client's request line;
  integration facts pin symbol, company-name, empty and hidden cases; the render check asserts the field, a filtered result
  with its name, and an include and an exclude round trip.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `OpportunityQueryFilter.Search` (`HasSearch`, trimmed by `Normalized`) applied in
  `OpportunityRepository.Apply` **after** the archive and visibility predicates, so a term can never surface a hidden row;
  `search` on `GET /api/opportunities` and on `PiqApiClient.GetOpportunitiesAsync` (trimmed and `Uri.EscapeDataString`-encoded);
  `TickerGroupView.Members` carrying each member's identifier, symbol and company name, resolved in **one** query
  (`MemberOpportunityIds`/`MemberCount` remain as projections, so every existing reader is unchanged). The picker: a search
  field (debounced 250 ms, a superseded read cancelled), a bounded result list of **20** with a count line that says
  *"20 of N matching — refine the search to see the rest"*, a checkbox per match showing symbol **and** company name, the
  group's members listed with their names and a Remove action, and a named empty state. **7 unit facts** (6 filter facts in
  `OpportunityQueryFilterTests`, the encoded request line in `PiqApiClientTests`, and a contract fact binding `members`).
  **5 integration facts** (`OpportunitySearchTests`: symbol, company name, nothing-matches, composing with a group, and a
  hidden row excluded while `includeHidden=true` reaches it; plus `TickerGroupRouteTests`' members fact). Render: **admin 21
  routes / 140 assertions** — the new route creates a throwaway group, types the fixture's symbol, ticks the match, sees the
  member with its name and removes it, writing a verdict onto the dialog at each step so a silent no-op fails; **analyst
  19 / 103** asserts the read-only editor (no picker, capability named).


---

### WAVE-4.18: The Group Editor, Rebuilt (`EPIC-111`)

*Session Context*: `Session: Stage-4-Wave-4.18` — opened on the lead's report (2026-12-13): *"the design is horrible;
repeated groups; very difficult to understand; styling is a disaster and ugly based on no styling at all; the static list is
still there that will break the instant we have more than 50 ticker … instead remove all and lets build a single check-box
list of tickers to select from after a group is created or selected, so a tab control will do the trick … all decisions for
the ticker groups needs to be based on ease of use and proper styling consistent with best practices for the current styling
framework."* A wave added because the editor grew again rather than extending a closed one (`AGENTS.md` §7). Entry and only
item `WI-0286`. **`Standard`**: a client rebuild and one route — no table, no migration, no package, no new capability.
*Focus*: two tabs around one working group, a bounded picker on the left and the group's own membership on the right, a
staged selection written by **one** Save, and a layout built from the platform's existing tokens.
*Wave Status*: `DONE` — `WI-0286` complete and validated 2026-12-13 (`DEC-182`); release **0/0**; unit **973 / 0**;
integration **222 → 225**; render **admin 21 routes / 146 assertions**, `analyst` **19 / 104**; smoke **14 claims**; seam
**7**; image **`piq/webapi:3.3.89`**; **no migration** (13 on both stores). Validation:
`docs/validation/validation-index.md` (`WAVE-4.18`); record: `docs/handoff/Wave-4-18.md`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0286` | `P1` | The group editor is two tabs, a bounded picker and one Save | `DONE` |

### `WI-0286` — The group editor is two tabs, a bounded picker and one Save

* *Description*: the editor had grown by addition — a group list, a create field, a lifecycle row, a picker and a member
  list stacked in one scroll, with no layout and no separation between *which group* and *which tickers*. Two defects made
  it worse: the render gate created a `Render <timestamp>` group on every run, which the editor could not remove (there is no
  delete route), and the right-hand member list rendered every member with no bound, moving the wall of rows from the left
  pane to the right one. This item rebuilds the editor as **two tabs around one working group** (Groups: filter, create,
  select, lifecycle; Members: search on the left, the group on the right), stages membership until **Save**, and gives the
  modal a real layout from the existing tokens.
* *Acceptance Criteria*: the editor is exactly two `role="tab"` panels with one selected and arrow-key navigation; the group
  list is filterable and lists active/inactive groups with retired ones behind a toggle; a group is created or selected from
  the first tab and edited on the second; the picker is bounded to twenty matches with the count of what matched; ticking and
  unticking change a staged selection only, with the pending delta named; **one** Save writes the whole membership through the
  new `PUT …/members` route; Discard restores the record; switching group (or creating one) with unsaved changes is refused
  with a note; the right pane scrolls and shows each member's symbol and name; a reader without `Opportunity.Update` sees no
  picker and no Save and is told which capability they need; the render gate reuses **one** named group and leaves it empty.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: the modal is `piq-modal-wide` with `role="tablist"`/`role="tab"`/`role="tabpanel"`, `aria-selected`,
  `aria-controls`, roving `tabindex` and arrow/Home/End keys (`OnTabKey`); **Groups** holds a name filter, the create field, a
  *Show retired* toggle, the filtered list (`role="listbox"`, `role="option"`) and the lifecycle row; **Members** holds a
  two-pane split (one column under 44rem) with the picker bounded to **20** matches and the staged membership beside it, both
  scrolling; `IsDirty`/`PendingText` name `N to add · M to remove`, **Save membership** is the only write and is disabled when
  nothing is pending, Discard restores, and selecting another group (or creating one) while dirty is refused with a note. The
  write is **one call**: `PUT /api/ticker-groups/{id}/members` → `ITickerGroupService.SetMembersAsync`, which reconciles the
  whole list in one `SaveChangesAsync` (the per-member routes stay for API compatibility). The gate reuses the one group named
  `Render fixture` (creating it only when absent), clears it first and leaves it empty; the two `Render <timestamp>` groups an
  earlier gate left behind are **retired** with a written reason. Styles: `.piq-groups-*` in `app.css`, from the 28 tokens —
  tab bar with an accent underline, list rows with hover/selected states, a dashed lifecycle divider, a footer with the status
  on the left and the actions on the right, a badge for the member count. **3 integration facts** (one call reconciles both
  directions and is idempotent; a row nobody may see is refused 404 naming it; a retired group is **409** and an unknown group
  **404**), render **admin 21/146** and **analyst 19/104**, smoke **14**, seam **7**, image `piq/webapi:3.3.89`.


---

### WAVE-4.18-Refinement: One Control Style (`EPIC-111`)

*Session Context*: `Session: Stage-4-Wave-4.18-Refinement` — opened on the lead's report (2026-12-13): *"the input boxes are
just plain rectangles and not styled, those should be consistent with the styling of other rendered UI controls."* A
refinement of a closed wave rather than a re-opening (`AGENTS.md` §7). Entry and only item `WI-0287`. **`Trivial`** — one
stylesheet rule and one render assertion; no code path, no route, no table, no package.
*Focus*: **one** control style for every text field, search box, select and form control, so a control looks the same
wherever it is rendered and beside the buttons it sits with.
*Wave Status*: `DONE` — `WI-0287` complete and validated 2026-12-13; release **0/0**; unit **973 / 0**; integration
**225 / 0**; render **admin 21 routes / 147 assertions**, `analyst` **19 / 104**; smoke **14 claims**; seam **7**; image
**`piq/webapi:3.3.90`**; no migration. Validation: `docs/validation/validation-index.md` (`WAVE-4.18-Refinement`).

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0287` | `P1` | One control style for every input, beside the buttons it sits with | `DONE` |

### `WI-0287` — One control style for every input, beside the buttons it sits with

* *Description*: `.piq-input` — the class every text field on the page uses — had **no styling at all**, so the group editor's
  filter, create field and search box rendered as browser-default rectangles inside a modal whose buttons were fully styled;
  meanwhile `.piq-field input`, `.piq-field select` and `.piq-field-input` carried two nearly identical rules in two places,
  one on `--piq-surface` and one on `--piq-surface-2`. This item folds them into **one** control rule and gives `.piq-input`
  the platform's surface, border, radius, height, focus ring, placeholder and disabled state.
* *Acceptance Criteria*: one rule styles every text/search/select control; the field and its neighbouring button have the
  same height within a few pixels; focus is an accent border plus a soft ring rather than the browser outline; the browser's
  native search decoration is suppressed; a checkbox takes the accent colour everywhere; the existing form pages are
  unchanged in appearance; the render gate asserts the computed style.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `.piq-input, .piq-field input, .piq-field select, .piq-field-input` share one rule — `--piq-surface-2`, `1px
  solid var(--piq-border)`, `8px` radius, `1.9rem` minimum height, `0.35rem 0.6rem` padding, `0.85rem` font, `border-box`,
  a 120 ms border/shadow transition — with `:hover` (`--piq-accent-strong`), `:focus` (accent border + `0 0 0 3px var(--piq-accent-tint)`,
  no outline), `::placeholder` in `--piq-muted`, `:disabled` on `--piq-row-alt`, and a global `input[type=checkbox]` accent. The
  two old `.piq-field` blocks are removed rather than overridden. Render assertion `styled|same-height|8px`: the picker's
  search field has a solid border, an `8px` radius, real padding and a minimum height, and sits within 4 px of the Save
  button beside it.
* *Note*: the two old `.piq-field` rules are **deleted**, not overridden — a second definition of the same control is how the drift started.


---

### WAVE-4.19: The UI Styling Standard (`EPIC-111`)

*Session Context*: `Session: Stage-4-Wave-4.19` — opened on the lead's direction (2026-12-13): *"keep a note on the used
styling here so it should be applied consistently in other forms, panels and windows."* **`Trivial`**: documentation only —
no code, no route, no table, no package, no image.
*Focus*: one authored standard for the client's surfaces — the tokens, the single control style, the window and tab shells,
the bounded-list patterns and the render-gate assertions — written once and pointed at from `AGENTS.md`, so the next form,
panel or window follows it instead of re-deriving it.
*Wave Status*: `DONE` — `WI-0288` complete 2026-12-13; **no source change**, so the gates stay the ones recorded for
`piq/webapi:3.3.90` (Release **0/0**, unit **973**, integration **225**, render **admin 21/147** and `analyst` 19/104, smoke
**14**, seam **7**). Validation: `docs/validation/validation-index.md` (`WAVE-4.19`).

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0288` | `P1` | One note for the styling, applied to every form, panel and window | `DONE` |

### `WI-0288` — One note for the styling, applied to every form, panel and window

* *Description*: the styling decisions of `WAVE-4.18` and its refinement (the two-tab workspace, the one control style, the
  window shell, the bounded lists) existed only in the code, in `current-handoff.md`'s paragraphs and in the validation
  sections. A reader starting a new form or panel had to reverse-engineer them from `app.css` — which is how a control came to
  be unstyled in the first place. This item writes them down once, in one place, and points `AGENTS.md` at it.
* *Acceptance Criteria*: one document holds the token table, the one control rule (with the states that belong to it), the
  button/panel/window/tab/list patterns, the states every surface must have, the accessibility checklist, the render-gate
  assertions and the anti-patterns each wave paid for; `AGENTS.md` §10 points at it as the standard; the handoff and the next
  kickoff name it; the document's file paths are correct.
* *Status*: `DONE` (2026-12-13)
* *Evidence*: `docs/architecture/PIQ-08-UI-Styling-Standard.md` — 13 sections: the four rules (one definition per control,
  tokens only, no inline styles, bounded lists), the 32-token table with each token's use, the one control rule with its
  hover/focus/placeholder/disabled states and the height discipline, the button families, panels and zones, the window shell
  (`.piq-modal` / `.piq-modal-wide`, header, footer, Escape/backdrop/Close, no nested dialog), the tab pattern with its ARIA
  and roving `tabindex`, the four growable-list patterns, the five states every surface must have, the accessibility
  checklist, the render-gate assertions (computed style, height parity, boolean-attribute pitfall, `atLeast`+`atMost`, one
  fixture per gate), the anti-pattern table (each one names the wave that paid for it), the new-surface checklist, and the
  file map. `AGENTS.md` §10 carries the one-sentence pointer. No source change, so **no image and no re-run**: the recorded
  gates for `piq/webapi:3.3.90` still hold.

---


### `WI-0284` — The pages compose through the gate

* *Description*: `WAVE-4.17` built the registry, the catalog and the rule, but no page asks it yet, so a draft panel still
  renders. The pages must read `/api/panels`, resolve each panel's key through `PiqPanelCatalog.IsRenderable`, and compose
  nothing — not even call its read — when the gate says no.
* *Acceptance Criteria*: every main panel is wrapped in a gate component that resolves its key against the catalog and the
  recorded state; a draft is absent from the DOM for a non-administrator and its read is not called (asserted by the render
  gate, which counts both); a promoted panel appears without a deployment; a retired panel appears for nobody; the render
  gate asserts all three states on the two pages that carry panels.
* *Status*: `DONE` (2026-12-13)

### WAVE-4.17: The Panel Registry (`EPIC-111`)

*Session Context*: `Session: Stage-4-Wave-4.17` — opened on the lead's direction (2026-12-13): *"all shown main panels
be uniquely and (only for the admin and dev) be shown all the time, those panels will be hidden for all other users until
is promoted by admin or dev as visible."* Entry item `WI-0274`, last allocated `WI-0273`. **`Significant`**: a recorded
registry, so `DEC-178` comes first.
*Focus*: every main panel carries a **stable key** and a recorded state — `Draft` (admin/dev only), `Visible` (everyone),
`Retired` (nobody, kept for the record) — so a panel can be developed in the open and promoted when it is usable, without
a deployment and without a per-user matrix. **A panel is a DI item, not a block of markup**: it is registered with the
container and carries its state, so an unregistered or inactive panel has no instance to render at all — the gate fails
closed rather than trusting a page to check a table. **No new page, no new capability unless `D15` says otherwise.**
*Wave Status*: `DONE` — `WI-0274` and `WI-0275` complete and validated 2026-12-13 (`DEC-178`); release **0/0**, unit **904 / 0**, integration **207 / 0**, seam **7**, migration **13**. A panel now carries a stable key and a recorded, audited state; the pages do not compose through the gate yet (`WI-0284`).

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0274` | `P2` | The registry: a stable key per panel, a recorded state, and the promotion audit | `DONE` |
| `WI-0275` | `P2` | The gate: a draft is not rendered, its read is not called, and the promotion is an audited act | `DONE` |

### `WI-0274` — The registry: a stable key per panel, a recorded state, and the promotion audit

* *Description*: today a panel is whatever markup a page happens to contain, and `piq-collapse.js` already gives every
`section.piq-zone` / `section.piq-panel` a per-page identity for its collapse memory. This item turns that into the
registry: each main panel declares a **stable key** (`dashboard.moif-radar`, `opportunities.fill-schedule`,
`valuation.board`, …) that does **not** change when the title does, and the server records the key, the title, its area,
a state (`Draft`, `Visible`, `Retired`), and who promoted it, when and why. The key is the same attribute the collapse
module uses, so one name serves both and cannot drift.
* *Acceptance Criteria*: every main panel is a **registered DI item** and resolves to exactly one descriptor, and a unit
fact proves an **unregistered** key composes nothing — no panel is instantiated unless it was registered and is active;
every main panel carries a unique key, and a unit fact asserts the keys are unique and
non-empty; the registry read returns each panel with its state and the last promotion; a panel's state changes without a
deployment; the promotion records the principal, the instant and the reason, and a demotion records the same; a retired
panel reads as such and is offered nowhere; the migration is applied with both counts recorded.
* *Status*: `DONE` — the item table and the wave closure carry the evidence; this line was left stale when the wave closed. Reconciled 2026-12-14 (`W5.0`).

### `WI-0275` — The gate: a draft is not rendered, its read is not called, and the promotion is an audited act

* *Description*: the client asks the registry once per navigation and renders only what the account may see — an `admin`
  (the "dev" of `D15`) sees every panel including `Draft`, every other account sees `Visible` only. A hidden panel is
  **omitted from the DOM**, not rendered invisible, so its read is never called and half-working data cannot leak. The
  render check proves it: the same route measured as `admin` and as `analyst` differs by exactly the draft panels, and no
  request is made for a hidden panel's read.
* *Acceptance Criteria*: the surface composes **only** descriptors that are registered **and** active — the renderer
  iterates the registry, never a hand-written list of panels; an `admin` sees a `Draft` panel and an `analyst` does not;
  the analyst's page makes **no** API call for the hidden panel's read (asserted by the render check's request log, not by
  inspection); the gate seeds or runs as `admin` for the panels it asserts, and that change is stated in the validation
  record; promoting a panel makes it appear for the analyst on the next navigation without a deploy; a retired panel
  appears for nobody and is not requested; the render check asserts the admin/analyst difference as its own number.
* *Status*: `DONE` — the item table and the wave closure carry the evidence; this line was left stale when the wave closed. Reconciled 2026-12-14 (`W5.0`).

---

## 7. Traceability Matrix & ID Reference

```
Business Goal (IIM Platform)
 └── Stage 1: Knowledge Foundation
      ├── WAVE-1.1: Core Infrastructure & Hybrid Persistence
      │    ├── EPIC-101: Solution Scaffolding (FEAT-1011, FEAT-1012 -> WI-0001..WI-0004; FEAT-1013 -> WI-0041..WI-0043)
      │    └── EPIC-102: Hybrid Persistence (FEAT-1021..FEAT-1023 -> WI-0005..WI-0009)
      ├── WAVE-1.2: Data Ingestion & Free Connectors
      │    ├── EPIC-103: Provider-Agnostic Connectors (FEAT-1031, FEAT-1032 -> WI-0010..WI-0016)
      │    └── EPIC-104: Hangfire Scheduler (FEAT-1041 -> WI-0017..WI-0018)
      ├── WAVE-1.3: Canonical Repository & Thesis Engine
      │    ├── EPIC-105: Canonical Repository Services (FEAT-1051 -> WI-0019..WI-0020)
      │    └── EPIC-106: Investment Thesis Framework (FEAT-1061 -> WI-0021..WI-0023)
      ├── WAVE-1.4: Multi-Factor Analytics & Expectation Governance
      │    ├── EPIC-107: MOIF & Expectation Governance (FEAT-1071, FEAT-1072 -> WI-0024..WI-0027)
      │    └── EPIC-108: Event Intelligence Architecture (FEAT-1081 -> WI-0028..WI-0029)
      ├── WAVE-1.5: Microsoft Agent Framework & Digital Memory
      │    ├── EPIC-109: Agent Engine & 8 C# Agents (FEAT-1091 -> WI-0030..WI-0032)
      │    └── EPIC-110: Digital Investment Memory (FEAT-1101 -> WI-0033..WI-0034)
      ├── WAVE-1.6: Blazor WASM Presentation Layer (package-free arm, `DEC-061`)
      │    ├── EPIC-111: Category A Shell, Layout & Navigation (FEAT-1111 -> WI-0035)
      │    ├── EPIC-111: Category B Data Display (FEAT-1112 -> WI-0059)
      │    └── EPIC-113: Client State & Disposal (FEAT-1131 -> WI-0045)
      ├── WAVE-1.7: Solution Container Group & Relational Catalog (before WAVE-1.2)
      │    └── EPIC-114: Solution Containers & Catalog Persistence (FEAT-1141 -> WI-0046..WI-0048)
      ├── WAVE-1.8: Hardening & Test-Debt Closure (before WAVE-1.2)
      │    └── EPIC-115: Catalog & Developer-Loop Hardening (FEAT-1151 -> WI-0049..WI-0053)
      ├── WAVE-1.17: Primary Dashboard Six Zones (EPIC-111 -> WI-0036; WI-0099 bars route)
      ├── WAVE-1.18: Charting Stack — ApexCharts, TradingView, Plotly (EPIC-112 -> WI-0037, WI-0038; option-chain route)
      ├── WAVE-1.19: Mermaid Thesis Trees & Event Flow (EPIC-112 -> WI-0039)
      └── WAVE-1.20: Analyst Workbenches 1–4 (EPIC-113 -> WI-0040, WI-0044)
 └── Stage 2: Advanced Intelligence Roadmap
      ├── WAVE-2.1: Distributed Message Bus (EPIC-201, FEAT-2011 -> WI-0116..WI-0122)
      ├── WAVE-2.2: Multi-Agent Collaboration Pipelines (EPIC-202, FEAT-2021 -> WI-0123..WI-0126)
      ├── WAVE-2.3: Historical Backtesting Engine (EPIC-203 -> WI-0128..WI-0131)
      └── WAVE-2.4: Multi-Domain Portfolio Risk Analytics (EPIC-204 -> WI-0132..WI-0135)
 └── Stage 3: Predictive Intelligence Roadmap
      ├── WAVE-3.1: Statistical Machine Learning Engine (EPIC-301, FEAT-3011..FEAT-3012 -> WI-0140..WI-0144)
      ├── WAVE-3.2: Automated Strategy Calibration Engine (EPIC-302, FEAT-3021 -> WI-0145..WI-0148)
      └── WAVE-3.3: Containerized Microservices Infrastructure (EPIC-303 -> WI-0151..WI-0157, `DEC-117`)
           └── WAVE-3.3-Refinement: the client in the container (`DEC-123`, `DEC-124` -> WI-0161..WI-0164)
      └── WAVE-3.4: Hosted-Group Operability (`DEC-125` -> WI-0165, WI-0166)
      └── WAVE-3.5: Programme Close (`DEC-126` -> WI-0107, WI-0108, WI-0167)
      └── WAVE-3.6: The Served Client Boots (-> WI-0168, WI-0169)
      └── WAVE-3.7: Light Theme by Default (`DEC-127` -> WI-0171, WI-0172)
      └── WAVE-3.8: The Session Lasts (`DEC-128` -> WI-0173, WI-0174)
      └── WAVE-3.9: The Banner Tells the Truth (-> WI-0176, WI-0177)
      └── WAVE-3.10: The Detail Page and the Diagnostics Panel (`DEC-129` -> WI-0178, WI-0179)
      └── WAVE-3.11: The Client Proves It Paints (`DEC-130`, `DEC-131`, `DEC-132` -> WI-0096, WI-0170, WI-0114, WI-0180)
      └── WAVE-3.12: The Diagnostics Panel Belongs to the Page (`DEC-133` -> WI-0181; `WI-0182` closed by `WI-0193`)
      └── WAVE-3.13: The Docked Panel and the Settings Modal (`DEC-134`, `DEC-135` -> WI-0183, WI-0184)
      └── WAVE-3.14: Finding the Diagnostics Panel, and One Theme Control (`DEC-136`, `DEC-137` -> WI-0185, WI-0186)
      └── WAVE-3.15: The Right Dock, the User Menu, and a Scoped Agent Control (`DEC-138`..`DEC-140` -> WI-0187..WI-0189)
      └── WAVE-3.16: The Dock at the Window's Edge (`DEC-141` -> WI-0190)
      └── WAVE-3.17: The Dock Below the Banner, and Its Title (`DEC-142` -> WI-0191)
      └── WAVE-3.18: The Dock In the Layout (`DEC-143` -> WI-0192)
      └── WAVE-3.19: A Path to Track a Ticker (`DEC-144` -> WI-0193; `WI-0194` `PROPOSED`)
      └── WAVE-3.20: The Diagnostics Trace Level (`DEC-145` -> WI-0194)
      └── WAVE-3.21: Archive and Restore a Tracked Ticker (`DEC-146` -> WI-0195; `WI-0196` `PROPOSED`)
      └── WAVE-3.22: The Diagnostics Group and the Route Row (`DEC-147` -> WI-0197; `DEC-148` -> WI-0198)
      └── WAVE-3.23: The Whole Request Line (`DEC-149` -> WI-0199)
      └── WAVE-3.24: A Thesis You Can State (`DEC-150` -> WI-0201; delivers `WI-0112`'s statement path)
      └── WAVE-3.25: The Thesis Moves Through Its Lifecycle (`DEC-150` -> WI-0202)
      └── WAVE-3.26: The Rest of the Thesis Document (`DEC-150` -> WI-0203..WI-0205)
      └── WAVE-3.27: A Tracked Ticker Can Be Refreshed (`DEC-151` -> WI-0206)
      └── WAVE-3.28: Bulk History Through the Provider Already Held (`DEC-152` -> WI-0136)
      └── WAVE-3.29: The Refresh Budget Follows the Subscription (`DEC-154` -> WI-0212)
      └── WAVE-3.30: One Scheduler Across Replicas (`DEC-155` -> WI-0160)
      └── WAVE-3.31: The Scheduled Refresh Follows the Tier Cadence (`DEC-156` -> WI-0213)
      └── WAVE-3.32: Company News Per Ticker (`DEC-157` -> WI-0214)
      └── WAVE-3.33: The News Job Fans Out Per Ticker (`DEC-157` follow-on -> WI-0215)
      └── WAVE-3.34: Proving the Scale Claim (`DEC-159` -> WI-0216/WI-0217)
      └── WAVE-3.35: A Guard the Probe Can See (`DEC-160` -> WI-0217)
 └── Stage 4: Valuation Discipline (PIQ 09, `PROPOSED`)
      ├── WAVE-4.1: What a Valuation May Read (EPIC-401 -> WI-0239, WI-0240)
      ├── WAVE-4.2: The Balance Sheet the Methods Need (EPIC-401 -> WI-0241, WI-0242)
      ├── WAVE-4.2-Refinement: The Tier Budget's Basis (`WI-0256`)
      ├── WAVE-4.3: The Assumptions Are Authored and Versioned (EPIC-401 -> WI-0243, WI-0244)
      ├── WAVE-4.4: The Four Methods (EPIC-402 -> WI-0245..WI-0247)
      ├── WAVE-4.5: The Spectrum and the Recorded Assessment (EPIC-403 -> WI-0248, WI-0249)
      ├── WAVE-4.6: The Buy Arithmetic and the Staged Plan (EPIC-404 -> WI-0250, WI-0251)
      ├── WAVE-4.7: The Valuation Surface (EPIC-405 -> WI-0252, WI-0253)
      └── WAVE-4.8: What Changed, and What Did Not (EPIC-406 -> WI-0254, WI-0255)
      ├── WAVE-4.9: The Cup and the Handle (`DEC-175` -> WI-0257..WI-0259)
      ├── WAVE-4.10: The Pattern on the Chart (EPIC-407 -> WI-0260)
      ├── WAVE-4.11: The Valuation Board (EPIC-405, EPIC-408 -> WI-0262, WI-0263)
      ├── WAVE-4.12: The Workbook (EPIC-408 -> WI-0264)
      ├── WAVE-4.13: Only What Exists (EPIC-105, EPIC-111 -> WI-0265..WI-0267)
      ├── WAVE-4.14: The Space Between Controls (EPIC-111 -> WI-0268, WI-0269)
      ├── WAVE-4.15: The Groups (DEC-176 -> WI-0270, WI-0271)
      ├── WAVE-4.16: The Group Editor and Its Consumers (EPIC-111, EPIC-105 -> WI-0272, WI-0273)
      └── WAVE-4.17: The Panel Registry (DEC-177 -> WI-0274, WI-0275)
```

---

## PIN · 2026-11-26 — programme close (supersedes the 2026-11-14 resume point)

**Where we are.** Stages 1, 2 and 3 are closed; the latest closed wave is `WAVE-3.5`; suites **643 unit + 152
integration**, 0 failed; Release **0 warnings / 0 errors**; **8** applied migrations; image `piq/webapi:3.3.0`
(**335 files**); seam **7 checks, exit 0**. What the programme accepts as delivered — and the **40** items it defers,
each with the trigger that would make it worth doing — is `docs/handoff/Programme-Close.md` (`DEC-126`). The live resume
point is `docs/handoff/current-handoff.md`.

The two `WAVE-1.8` residuals below are kept as history: both were closed on 2026-11-14 and neither is an open action.

| Pin | Residual | Resolution |
| :--- | :--- | :--- |
| `PIN-001` → `WI-0054` | Purge asymmetry | **Closed 2026-11-14.** The premise was wrong: the deletion methods are on the contract and both stores implement them. The PIQ adapter's type probe was the defect; fixed in `WI-0054` |
| `PIN-002` → `WI-0055` | Provider buffers whole payloads | **Closed 2026-11-14** for writes (both providers stream, `DEC-014`). MS-SQL reads still materialise a `byte[]` — the only surviving half, tracked here rather than reopened |

**Resume protocol.** No wave is defined ahead. A next session opens only on a Level-1 decision recorded as a `DEC-`
(`DEC-126` §5 names the three candidate tracks, in order), and then writes its own wave section **with** its
master-table row (`AGENTS.md` §7). The pin file `docs/handoff/catalog-residuals-pin.md` is retained as history, not as an
open action.

---

### Wave 1.10: Read Streaming & Edam Test Host (`WAVE-1.10`)

*Focus*: close the two caveats left open by `WAVE-1.9` — MS-SQL reads that materialise a `byte[]`, and the Edam
catalog test host that aborts before running a single test.

*Wave Status*: `DONE` — `WI-0056`, `WI-0057` complete; one environmental limit recorded rather than fixed.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0056` | `P2` | Stream MS-SQL artifact reads (`SequentialAccess` + `GetStream`) | `DONE` |
| `WI-0058` | `P3` | Fix `ParseTarget` default fallback for unrecognised targets | `DONE` |
| `WI-0057` | `P2` | Make `Edam.Data.Catalog.Tests` runnable on this workstation | `DONE` |
| `WI-0058` | `P3` | Fix `ParseTarget` default fallback for unrecognised targets | `DONE` |

### `WI-0056` — streaming reads

* *Description*: `MsSqlContentStore.OpenReadAsync` called `ExecuteScalarAsync` and cast the result to `byte[]`, so a download cost the artifact's full size in memory. Replaced with a sequential-access reader behind a stream that owns the reader, command and connection.
* *Acceptance Criteria*: Reading a large artifact succeeds byte-identically without materialising `byte[]`; disposing the stream releases the connection; a missing artifact returns `null` and leaks nothing.
* *Status*: `DONE`
* *Evidence*: `MsSqlContentStream` (new, `Edam.Data.Catalog.MsSql`) — forward-only, owns reader/command/connection, disposes all three; `OpenReadAsync` uses `CommandBehavior.SequentialAccess` + `GetStream(0)` and transfers ownership. PIQ test `ReadStream_IsForwardOnlyOverTheRelationalTarget` (1 MB, `CanSeek == false`, second read proves the connection was released); the 8 MB round-trip still passes.

### `WI-0057` — Edam catalog test host

* *Description*: `dotnet test Edam.Data.Catalog.Tests` died with `Win32Exception (5)` before running anything.
* *Root cause (exact)*: VSTest's testhost calls `ProcessHelper.SetExitCallback(parentProcessId, …)` → `Process.EnableRaisingEvents` → `OpenProcess` on the parent. This sandbox refuses the parent-process handle, so the host aborts in `DefaultEngineInvoker.Invoke` before discovery. Not Edam code, not the SDK version (17.12 / 17.14 / 18.8 all fail).
* *Status*: `DONE`
* *Evidence*: test project moved to `MSTest` 4.0.2 with `EnableMSTestRunner` + `OutputType=Exe`, i.e. the in-process Microsoft.Testing.Platform runner instead of the VSTest testhost. The suite executes: `dotnet run --project src/Edam.Data.Catalog/Edam.Data.Catalog.Tests` → **12 total, 12 passed, 0 failed**.
* *Correction*: the first run reported 10 failures and I attributed 9 of them to a sandbox temp-ACL restriction. A probe (MSTest 4 project creating directories under both `%TEMP%` and the output folder, via `dotnet test` **and** the in-process runner) proved `Directory.CreateDirectory` works here, so that reading was wrong. They were test-infrastructure defects and were fixed — see `WI-0058`. `dotnet test` on this project still aborts, because that path uses the VSTest testhost, whose parent-process watch the environment refuses; the MTP runner is the supported entry point.

### `WI-0058` — `ParseTarget` default fallback, plus the three remaining suite failures

* *Description*: `ParseTarget("unknown")` returned `ContainerType.Unknown` instead of the documented default (`PostgreSql`), and two conformance assertions cast the read stream to `MemoryStream`, which `WI-0055`'s streaming reads made impossible.
* *Root causes*: (1) `Enum.TryParse<ContainerType>("unknown")` **succeeds** because `ContainerType` has an `Unknown` member, so the `_ => PostgreSql` fallback arm was unreachable for that literal; (2) the conformance scenario and one test assumed a `MemoryStream` payload, which `WI-0055`'s streaming reads made false; (3) nine tests built their scratch directory directly under `Path.GetTempPath()`, which this environment refuses for the test process.
* *Status*: `DONE`
* *Evidence*: `CatalogServices.ParseTarget` now requires `parsed != ContainerType.Unknown`; `CatalogScenario` and `FileSystemCatalogStoreTests` read the stream generically (`ReadAll`/`CopyTo`); test scratch directories go through `TestPaths.NewDir`, which falls back to the test output folder when the OS temp path is refused. Suite: **12 total, 12 passed, 0 failed**.

---

### Wave 1.11: Development Secrets & Repository Baseline (`WAVE-1.11`)

*Session Context*: `Session: Stage-1-Wave-1.11`  
*Focus*: stop development credentials from entering source control before the delivered solution gets a version-control baseline.

*Wave Status*: `DONE` — `WI-0060` complete.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0060` | `P1` | Move development secrets out of `appsettings.Development.json` into `.env` | `DONE` |

### `WI-0060` — development secrets out of source control

* *Description*: `appsettings.Development.json` carried the live PostgreSQL and catalogue SA passwords, the local JWT signing key and the development application token. Any baseline commit would have written them into git history permanently.
* *Acceptance Criteria*: No credential remains in a tracked file; the API and the integration tests still resolve the same DSNs; a missing variable fails loudly at startup instead of connecting with an empty password; one file owns the values for both the compose group and the API.
* *Status*: `DONE`
* *Evidence*: `appsettings.Development.json` now holds `${POSTGRES_PASSWORD}`, `${MSSQL_SA_PASSWORD}`, `${PIQ_LOCAL_DEV_SIGNING_KEY}` and `${PIQ_LOCAL_DEV_APPLICATION_TOKEN}`. `EnvironmentPlaceholders` expands them from the environment (registered as the highest-precedence source, so a shell export or CI secret wins) and throws naming the variable when it is unset; `DotEnvFile` loads the git-ignored `.env` at startup, so `dotnet run` and the tests work with no extra setup. `.env.example` carries placeholders only. Unit tests: 6 placeholder cases + 3 `.env` cases; full suite **110 passed** (85 unit + 25 integration) — the integration run exercises the expanded catalogue DSN against the live container. `DEC-015`.

---

### Wave 1.12: Security Credentials & Identity Mocking (`WAVE-1.12`)

*Session Context*: `Session: Stage-1-Wave-1.12`  
*Focus*: finish what `WAVE-1.11` started — no credential compiled into the assembly — and settle how Entra ID is
exercised before any real tenant exists.

*Wave Status*: `DONE` — `WI-0061`, `WI-0062` complete.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0061` | `P1` | Remove the compiled development credentials from `DefaultSecurityOptions` | `DONE` |
| `WI-0062` | `P2` | Exercise the Entra ID scheme against a mocked issuer (no tenant) | `DONE` |

### `WI-0061` — no compiled credentials

* *Description*: `DefaultSecurityOptions.ApplicationToken` defaulted to a literal token and `DefaultSecurityUser.BuiltIn` shipped `analyst`/`pm`/`admin` with their passwords. A cloned repository therefore started with working credentials that nobody had configured — invisible to `.env`, invisible to secret rotation, and identical on every machine.
* *Acceptance Criteria*: No credential literal remains in `PIQ.Infrastructure`; the gateway token and the three local identities arrive through configuration; startup fails with an actionable message when either is missing; the integration suite supplies its own identities instead of borrowing the developer's `.env`.
* *Status*: `DONE`
* *Evidence*: `ApplicationToken` defaults to `string.Empty`, `DefaultSecurityUser.Defaults` deleted and `DefaultSecurityProvider.ResolveUsers` reads only configured users. `AddPiqDefaultSecurity` validates both facts (`ValidateOnStart`), naming `PIQ_LOCAL_DEV_APPLICATION_TOKEN` and the `Users` section in the failure. `appsettings.Development.json` carries the three users with `${PIQ_DEV_ANALYST_PASSWORD}`/`${PIQ_DEV_PM_PASSWORD}`/`${PIQ_DEV_ADMIN_PASSWORD}`; `.env`/`.env.example` own the values. New tests: 4 validation cases + "an unconfigured provider rejects the old built-in credentials". Live smoke: development token issued for `analyst`, `/api/security/me` → `Development Analyst` (3 capabilities), `/api/opportunities` → 200. Suite **119 passed** (90 unit + 29 integration), gate 0/0. `DEC-016`.

### `WI-0062` — mocked Entra ID issuer

* *Description*: The `PIQ.EntraId` scheme was registered but never successfully authenticated anything, because no tenant exists. The Entra half of the pipeline (issuer routing → JWT validation → capability authorization) was therefore unverified, and the backlog listed "tenant onboarding" as a standing environment task.
* *Acceptance Criteria*: A token from a non-local issuer is routed to `PIQ.EntraId` and authorized by its capability claims; a valid token lacking the capability gets 403; a tampered signature gets 401; no network call and no tenant registration is required.
* *Status*: `DONE`
* *Evidence*: `MockEntraWebApplicationFactory` enables the scheme with a local symmetric key (`PostConfigure` clears `Authority`/`MetadataAddress`, so no OIDC discovery) and mints tokens under a distinct issuer; `EntraIdPipelineTests` covers 200 / 403 / 401 / principal-with-capabilities. Suite **119 passed**. `DEC-017` records the standing decision: the mocked issuer is the development and test identity provider, a real tenant is deferred and un-scheduled.

---

### Wave 1.13: Repository Entry Point (`WAVE-1.13`)

*Session Context*: `Session: Stage-1-Wave-1.13`  
*Focus*: a fresh clone must be runnable from the repository root, not from a session handoff.

*Wave Status*: `DONE` — `WI-0063` complete.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0063` | `P3` | Write the root `README.md` (prerequisites, `.env`, compose, gate) | `DONE` |
| `WI-0064` | `P3` | Write the promised `docs/framework/templates.md` and correct the `AGENTS.md` document tree | `DONE` |

### `WI-0063` — repository entry point

* *Description*: `README.md` was a one-line stub. Everything a newcomer needs — the Edam sibling clone, the `.env` contract, the compose group, the `-warnaserror` gate, and which document governs — lived only in `current-handoff.md`, which is session state, not onboarding material.
* *Acceptance Criteria*: The root README states the prerequisites with versions, the four setup commands, the gate commands, the repository map, and the two governance rules that matter before editing anything. Every command in it is one this workspace has actually run.
* *Status*: `DONE`
* *Evidence*: `README.md` written; corrected alongside it: the stale test count in `current-handoff.md` §2 (66 + 17 → 90 + 29), the closure list in §1 (now includes `Wave-1-10`/`1-11`/`1-12`), the stale unit count and the broken `../../src/...sql` link in `PIQ-02`, and the retired development passwords still embedded in `Wave-1-11.md` and `validation-index.md` prose. Test fixtures now use `piq-test-*` passwords instead of the development ones, so no tracked file carries a real credential. Gate re-run: **0 warnings / 0 errors**, **119 passed**.

---

### `WI-0064` — artifact templates and an honest document tree

* *Description*: `AGENTS.md` opens by promising "detailed field lists and templates live in `/docs/framework/templates.md`" — that file never existed, so five waves' worth of artifact shapes were re-derived by imitation each session. The same document's §10 tree listed files that do not exist (`project-charter.md`, `solution-roadmap.md`, `requirements/…`, `Wave-1.1-Handoff.md`) and omitted the architecture files that do, which made the "document discovery" rules unfollowable.
* *Acceptance Criteria*: The promised templates file exists and matches the formats actually in use; the `AGENTS.md` tree shows what is present and marks what is created on demand; no template invents a rule that contradicts an existing record; the roadmap question has exactly one answer.
* *Status*: `DONE`
* *Evidence*: `docs/framework/templates.md` — seven templates (work item, wave section, wave handoff record, validation section, decision record, handoff header, risk row), each derived from records already in the repository, each carrying the hard-won rule (`[Corrections are additive]`, residual section mandatory, "a risk is not an action item"). `AGENTS.md` §10 now lists the real tree with `[*]` markers, states that the backlog wave table *is* the roadmap (no separate `solution-roadmap.md`), and shows the closure records that exist. `README.md` points at both. No rule was weakened: §10 rule 3 still instructs on-demand architecture files.

---

### Wave 1.14: Test Entry Point & Specification Coverage (`WAVE-1.14`)

*Session Context*: `Session: Stage-1-Wave-1.14`  
*Focus*: make `dotnet test` usable on the Edam catalog project, and close the architecture-document gap on the
specification that governs the next wave.

*Wave Status*: `DONE` — `WI-0065`, `WI-0066` complete; `WI-0067`, `WI-0068` logged `PROPOSED`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0065` | `P2` | Make `dotnet test` work on the Edam catalog project (MTP opt-in) | `DONE` |
| `WI-0066` | `P2` | Write `PIQ-07-Data-Gathering-Framework.md` from the source specification | `DONE` |
| `WI-0067` | `P3` | Architecture docs for PIQ-01 / PIQ-03 / PIQ-08 (deferred, triggers recorded) | `PROPOSED` |
| `WI-0068` | `P2` | Decide the stock-price prediction recommendation (guardrail conflict) | `PROPOSED` |

### `WI-0065` — `dotnet test` on the Edam catalog project

* *Description*: `dotnet test` on the Edam catalog test project failed twice over: first as a VSTest testhost crash (`Win32Exception (5)` watching the parent process), then — after the project moved to the in-process MTP runner in `WI-0057` — as a hard error: "Testing with VSTest target is no longer supported by Microsoft.Testing.Platform on .NET 10 SDK and later". The project was only runnable through `dotnet run --project`, which is not what anyone types.
* *Acceptance Criteria*: `dotnet test` on that project starts the suite through the MTP runner instead of refusing; the remaining failure mode, if any, is identified by mechanism rather than by symptom; the repository carries whatever configuration the fix needs.
* *Status*: `DONE`
* *Evidence*: `../Edam/global.json` now opts in to the .NET 10 test runner (`{"test": {"runner": "Microsoft.Testing.Platform"}}`); the "opt in" error is gone and the CLI launches the MTP test application. The residual failure is **not** the project: the MTP CLI hands the test process a named pipe (`--server dotnettestcli --dotnet-test-pipe testingplatform.pipe.<guid>`) and, inside this agent sandbox, `NamedPipeClientStream.TryConnect` is refused with `UnauthorizedAccessException`. Reproduced directly by launching `Edam.Data.Catalog.Tests.exe --server dotnettestcli --dotnet-test-pipe <own-pipe>`: the process dies in `TryConnect` while the same exe run standalone passes **12/12**. The legacy VSTest bridge is not an option on .NET 10 SDK (verified: it refuses by design). So: `dotnet test` works on an unrestricted shell, `dotnet run --project src/Edam.Data.Catalog/Edam.Data.Catalog.Tests` is the local entry point, and both run the identical in-process suite.
* *Evidence (Edam state)*: `global.json` is untracked in the Edam working tree — commit it there (`DEC-014` addendum) so the fix is not machine-local.

### `WI-0066` — PIQ 07 architecture document

* *Description*: `docs/architecture/` had no document for PIQ 07 — the specification that defines the information acquisition layer, i.e. the layer `WAVE-1.2` is about to build. `AGENTS.md` §10 rule 3 allows on-demand creation; the next wave is exactly the "demand".
* *Acceptance Criteria*: An architecture document derives the framework from the Word source without inventing requirements; it covers collection modes, provider capability profiles, normalization, the three sinks, quality controls and failure isolation; it records the source document's stock-price prediction recommendation as a conflict rather than adopting or discarding it silently.
* *Status*: `DONE`
* *Evidence*: `docs/architecture/PIQ-07-Data-Gathering-Framework.md` (9 sections). Derived from `PIQ 07 Data Gathering Framework.docx` (27 paragraphs + 1 table): collection modes (active / passive-event / on-demand), `ProviderProfile` capability declaration with the Alpaca indicative-vs-OPRA example the source calls out, the four supplemental categories as *data* categories with provenance, normalizer contract (canonicalize, fingerprint, preserve raw in the catalog, index text, record provenance), the sinks already proven in `WAVE-1.1`/`WAVE-1.7`, and quality controls that make "completeness, timeliness, diversity" observable. §8 records the Level-3 conflict between PIQ 07 §6 ("probability-based outlook for stock price direction") and the `AGENTS.md` §1/§4 non-goal and guardrail, escalating it as `WI-0068` instead of resolving it.

### `WI-0067` — remaining specification documents (`PROPOSED`)

* *Description*: Three source specifications still have no architecture Markdown: **PIQ 01** (Investment Intelligence Lifecycle — the domain narrative behind thesis and expectation governance), **PIQ 03** (Solution Architecture — layering across API, agent host and client), **PIQ 08** (UI Taxonomy & Workbench — the taxonomy is already summarised in `WI-0059`, but the workbench architecture is not). None is needed to start `WAVE-1.2`.
* *Acceptance Criteria*: Each document is derived from its Word source, cites the wave that consumes it, and introduces no requirement that the backlog does not carry.
* *Status*: `PROPOSED`
* *Triggers*: PIQ 01 before `WAVE-1.3` (thesis engine); PIQ 03 before the first cross-layer change in `WAVE-1.5`; PIQ 08 before `WAVE-1.6` (workbench). `DEC-018` records the policy so this stays a schedule, not a wish.

### `WI-0068` — the stock-price prediction recommendation (`PROPOSED`)

* *Description*: PIQ 07 §6 recommends a multi-factor model emitting "a probability-based outlook for stock price direction (bullish / bearish / neutral)" over 1, 5 and 30 days. `AGENTS.md` §1 states PIQ is **not** a prediction engine, §4 forbids fabricating price targets, and `project-specifications.md` restates both. Two documents of equal authority disagree; per `AGENTS.md` §3 this is a Level-1 decision.
* *Acceptance Criteria*: A recorded decision (adopt, adopt as a labelled research artifact with explicit disclaimers, or decline) with the guardrail consequence spelled out; until then, nothing in code emits a directional price forecast.
* *Status*: `PROPOSED`
* *Note*: Everything needed to *support* either choice — the six signal categories, factual indicators, model provenance — is in scope for `WAVE-1.2` regardless of the outcome.

---

### Wave 1.15: Session Readiness for `WAVE-1.2` (`WAVE-1.15`)

*Session Context*: `Session: Stage-1-Wave-1.15`  
*Focus*: one wave = one session, so the next session must be able to start from documents instead of from this
conversation. This wave seeds `WAVE-1.2` and fixes the two backlog items whose criteria would have derailed it.

*Wave Status*: `DONE` — `WI-0069` complete.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0069` | `P3` | Seed `WAVE-1.2` in a standalone kickoff document and correct its stale acceptance criteria | `DONE` |

### `WI-0069` — seed the next session

* *Description*: `WAVE-1.2` was fully `ANALYZED` but unstartable without this conversation: the design input (`PIQ-07`) had only just been written, the connector interfaces and normalizer do not exist, and two `ANALYZED` items carried acceptance criteria that no longer matched the platform — `WI-0017` required "Entra ID admin authorization" for the Hangfire dashboard after `DEC-017` deferred the tenant, and `WI-0010` gave no hint that the canonical entities it must produce already exist.
* *Acceptance Criteria*: A new session can start `WAVE-1.2` from documents alone — scope, what already exists, design constraints, configuration/secrets pattern, dependency decisions, verified commands, known traps, DoD, and the first three moves; the two stale criteria are corrected rather than carried forward; the entry item is `READY`, not `ANALYZED`.
* *Status*: `DONE`
* *Evidence*: `docs/handoff/Wave-1-2-Kickoff.md` (ten sections, written from the backlog, `PIQ-07`, `DEC-011`–`DEC-018`, and the test/environment state). `WI-0010` → `READY` with a note naming `PIQ-07` §2–§3 as its design input and the entities that already exist. `WI-0017` re-scoped to `Administration.Manage` with 401/403/200 acceptance criteria that the mocked and local issuers can actually satisfy. Nothing in `WAVE-1.2`'s scope, numbering or intent changed.

---

### Wave 1.16: Session Seam Contract (`WAVE-1.16`)

*Session Context*: `Session: Stage-1-Wave-1.16`  
*Focus*: make the one-wave-per-session rule a boundary that is verified rather than remembered. Waves 1.1–1.15 ran in
one context; the cost appeared exactly at the seams — counts that drifted, a handoff claiming a closed residual was
still open, a work item whose criteria contradicted a decision, three wave sections using a layout the reader could
not parse.

*Wave Status*: `DONE` — `WI-0070` complete.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0070` | `P2` | Codify the session seam and enforce it mechanically | `DONE` |

### `WI-0070` — one wave, one session, verified

* *Description*: `AGENTS.md` §7 said "One Wave = One AI-Coder Chat Session" and named a closure step, but nothing defined what had to be true at the boundary or who checked it. Closure was therefore declared by the worker, and the next session inherited whatever the declaration missed.
* *Acceptance Criteria*: The governance document states a close checklist and an open checklist, not a slogan; the two artifacts it mandates have templates; the structural part of the checklist is executable and part of the Definition of Done; the check finds real defects on its first run rather than passing vacuously.
* *Status*: `DONE`
* *Evidence*: `AGENTS.md` §7 **Session Seam Contract** (six close conditions, one open condition, plus why the boundary is hard) and §9 DoD now requires the check; `docs/framework/templates.md` §8 kickoff brief and §9 seam close checklist; `tools/Verify-SessionSeam.ps1` (7 checks: required artifacts, link resolution, session-history ordering + handoff match, wave sections ↔ master-table rows, closed waves have evidence, status vocabulary, `.env` untracked).
* *Evidence (defects the first run caught)*: handoff-history rows were out of order (`1.15, 1.14, 1.13` appended above 1.13's anchor, so the resume pointer did not match the newest row); `WAVE-1.8`/`1.9`/`1.10` used a `##` heading shape the index could not parse; the status check matched a work-item id in a table cell. All three are fixed in this wave, and the script now passes 7/7. *Amendment (same day)*: §7 also gains **Right-sizing** — grouping small Waves is an up-front, stated decision, never drift discovered at close, and either party names the case.

---

### Wave 1.9: Catalog Erasure & Streaming Storage (`WAVE-1.9`)

*Focus*: close `PIN-001` and `PIN-002`. Option **A** chosen (fix at the source: PIQ adapter for the purge defect,
Edam providers for the buffering).

*Wave Status*: `DONE` — `WI-0054`, `WI-0055` complete and validated (`DEC-014`).

| WI | Title | Status |
| :--- | :--- | :--- |
| `WI-0054` | Symmetric opportunity purge across every catalog back-end | `DONE` |
| `WI-0055` | Streaming content seam (no whole-payload buffering in the provider) | `DONE` |

### `WI-0054` — symmetric purge

* *Description*: Make `PurgeAsync` remove the opportunity subtree on every target. Investigated as an Edam gap; the gap did not exist — `ICatalogItem.DeleteItem` / `ICatalogItemData.DeleteData|DeleteItemData` are on the contract and the file-system store implements them, so the asymmetry was a PIQ adapter defect (a capability probe that only recognised `MsSqlCatalogStore.DeleteItemAsync`).
* *Acceptance Criteria*: Purging an opportunity removes payloads, leaves **and** branches on both targets; `IsComplete` is true on both.
* *Status*: `DONE`
* *Evidence*: `EdamContentCatalog.TryDeleteItemAsync` now calls the contract's `DeleteItem`; unit test `PurgeAsync_RemovesTheWholeOpportunitySubtree` (2 payloads / 2 leaves / 0 retained, `IsComplete`), integration `PurgeAsync_RemovesEverythingOnTheRelationalTarget`. `PIN-001` closed.

### `WI-0055` — streaming content seam

* *Description*: Remove whole-payload buffering from both shipped providers (`DEC-014`).
* *Acceptance Criteria*: A multi-megabyte artifact round-trips through both targets; the providers no longer materialise the payload as `byte[]` on write.
* *Status*: `DONE`
* *Evidence*: `FileSystemContentStore.WriteAsync` → `FileStream` copy; `OpenReadAsync` → `FileStream` with `FileShare.ReadWrite | FileShare.Delete`; `MsSqlContentStore.WriteAsync` → `SqlParameter(VarBinary, -1)` fed the caller's stream. Integration `LargeArtifact_StreamsIntoAndOutOfTheRelationalTarget` (8 MB, byte-identical, SHA-256 verified). Suite **100 passed**; gate 0/0. Residual (tracked): MS-SQL **reads** still materialise a `byte[]`.

---

### Wave 1.8: Hardening & Test-Debt Closure (`WAVE-1.8`)

*Stage*: Stage 1 · *Scheduled*: before `WAVE-1.2`
*Focus*: close the five refinements accepted from the `WAVE-1.7` code review, so ingestion in `WAVE-1.2` inherits a catalog that does not buffer whole payloads, cannot leave dangling metadata, and can be cleaned up on demand.

*Wave Status*: `DONE` — `WI-0049`..`WI-0053` complete and validated. (No wave handoff record: these are refinements inside the `WAVE-1.7` boundary and are recorded in that wave's validation section plus this list.)

### EPIC-115 · Catalog & Developer-Loop Hardening

*Goal*: remove the memory, atomicity, test-isolation, residue and reproducibility caveats that the `WAVE-1.7` review surfaced.

#### FEAT-1151 · Catalog hardening and developer loop

*Goal*: one pass to store an artifact, one order to survive a failure, one command to run the fast tests, one call to delete an opportunity, one documented position on the system of record.

* `WI-0049` | `P1` | **Hash artifacts in a single streaming pass**
    * *Description*: Replace the buffer-then-`ToArray()` store path with a read-through `HashingReadStream` so size and SHA-256 are computed as the content provider drains the upload.
    * *Acceptance Criteria*: A 1 MB payload from a forward-only, non-seekable stream stores with the correct size and SHA-256; no full-payload copy is made in the adapter.
    * *Status*: `DONE`
    * *Evidence*: `src/PIQ.Infrastructure/Catalog/HashingReadStream.cs` (`IncrementalHash`, forward-only, does not own the inner stream); `EdamContentCatalog.StoreAsync` rewritten; `EdamContentCatalogTests.StoreAsync_HashesAForwardOnlyStreamInOnePass`. Residual: `FileSystemContentStore` and `MsSqlContentStore` still buffer internally — vendor behaviour, recorded in `PIQ-02-Content-Catalog.md` §5.

* `WI-0050` | `P1` | **Prove and document the catalog write order**
    * *Description*: Keep bytes-before-metadata and pin it with a test, so a failed content write can never leave a catalogued artifact pointing at nothing.
    * *Acceptance Criteria*: With a content seam that throws, `StoreAsync` propagates the failure and no metadata leaf exists afterwards; the ordering and its rationale are documented.
    * *Status*: `DONE`
    * *Evidence*: `EdamContentCatalogTests.StoreAsync_WhenTheContentWriteFails_LeavesNoMetadata` (throwing `IContentStore`); ordering documented in `PIQ-02-Content-Catalog.md` §5.

* `WI-0051` | `P2` | **Give the suite a Docker-free path**
    * *Description*: Trait every integration test class `Category=Integration` so the unit suite can run on a clean checkout without containers.
    * *Acceptance Criteria*: `dotnet test --filter "Category!=Integration"` runs the unit suite alone and passes; the default `dotnet test` still runs everything.
    * *Status*: `DONE`
    * *Evidence*: `[Trait("Category", "Integration")]` on `ContentCatalogTests`, `RelationalContentCatalogTests`, `SearchEngineTests`, `SecurityPipelineTests`; unit-only run 76 passed.

* `WI-0052` | `P2` | **Add an opportunity-level purge**
    * *Description*: Give the catalog a deletion path for retention/erasure: remove every payload and metadata leaf of an opportunity, and delete the category branches where the back-end exposes item deletion.
    * *Acceptance Criteria*: Purging an opportunity removes every payload, metadata leaf and category branch on both targets, and the result reports `IsComplete` with zero retained branches.
    * *Status*: `DONE`
    * *Evidence*: `ContentArtifactPurgeResult`; `IContentCatalog.PurgeAsync`; `EdamContentCatalog` deletes each payload (`IContentStore.DeleteAsync`), each metadata leaf (`ICatalogItemData.DeleteData`), then each branch (`ICatalogItem.DeleteItem`) — all three exist on the Edam contract. Tests `PurgeAsync_RemovesTheWholeOpportunitySubtree` (file system: **0** branches retained, `IsComplete`) and `PurgeAsync_RemovesEverythingOnTheRelationalTarget`. Purge is symmetric on both targets; see `DEC-013`.

* `WI-0053` — **Record the containerization position for the system of record**
    * *Description*: Document why `PIQ_SystemOfRecord` stays on the host SQL Server and exactly what changes if it ever joins the compose group.
    * *Acceptance Criteria*: The runbook states the position, the cost of switching, and the steps; no code or DSN changes are made.
    * *Status*: `DONE`
    * *Evidence*: `docs/architecture/PIQ-04-Container-Environment.md` §7 (position + switch procedure); `DEC-012` unchanged.

---

#### Discovery logged by `WAVE-1.6`, not absorbed

* `WI-0095` | `P2` | **Give the agent drawer a recorded explanation to read**
    * *Description*: `WI-0035` ships the slide-out agent drawer as a frame with an empty state, because no route exposes a recorded `AgentTurnRecord`: `POST /api/agents/execute` answers `501` (`WI-0092` is the hosted loop) and nothing lists the turns the executor already writes. The drawer therefore has no feed it is allowed to show.
    * *Amended at `WAVE-1.17` open* (`DEC-065`): a read route alone cannot satisfy this item. `AgentTurnRecord` is written only to `InMemoryAgentTurnAuditSink`, which is explicitly not a persistence claim, and the host process records no turn at all while the execute route answers `501`. The item's real prerequisites are **a durable turn sink** (the Digital Investment Memory, `DEC-045`) **and the runner that executes turns** (`WI-0092`); read it as a storage-plus-runtime item, not a controller action.
    * *Acceptance Criteria*: A durable store holds every turn (surviving a host restart), a read route returns recorded turns (role, outcome, evidence fingerprint, request/response digests, opportunity) for an opportunity, the drawer renders them with the `EvidenceFingerprint` each explanation is attached to (`DEC-036`), and the empty state remains when nothing is recorded.
    * *Status*: `PROPOSED`

* `WI-0096` | `P3` | **Prove the client renders, not only that it compiles**
    * *Description*: `WAVE-1.6` has no browser instrument and no `bUnit`, so its evidence is the build, unit facts over `PIQ.Client.Shared` and integration facts over the routes the client calls. Nothing asserts that a component renders the absence it was given rather than a blank tile.
    * *Amended at `WAVE-3.11` open* (`DEC-131`): the evidence route is **not** a component-test package — the lead chose the package-free arm — so the acceptance criteria below replace the original "a component-test package, approved by decision". The requirement is unchanged: a rendered page is proved, not inferred, and a missing browser is a named absence rather than a silent pass.
    * *Acceptance Criteria*: `pwsh -File tools/Invoke-ClientRenderCheck.ps1` records it as numbers — each named route's shell is served, the client's own render marker is present, a named DOM fact holds and a PNG is written — for the signed-in shell, the opportunities list with a recorded row, the Category B gallery and at least one empty state; the check exits **2** naming the paths it searched when no supported browser exists and never exits 0 without a rendered page; no package reference is added under `src/` and nothing in the client bundle references the tool; the browser version and every assertion are recorded in `docs/validation/validation-index.md`.
    * *Status*: `DONE` (WAVE-3.11, 2026-11-28)
    * *Evidence*: `tools/Invoke-ClientRenderCheck.ps1` + `tools/client-render-check/check.mjs` (`DEC-131`): the wrapper signs in through `POST /api/security/development-token`, seeds the `piq-session` record (`DEC-128`), and the driver launches the installed Chrome (`Chrome/158.0.8127.37`) headless over the DevTools protocol using Node built-ins only. **6 routes / 21 assertions** in each theme against the served bundle (`http://localhost:5100`, image `piq/webapi:3.3.9`): the shell (banner names the principal, panel quiet, drawer and top bar present), the opportunity list (a recorded row and its `SMOKE-ZZ` symbol), the component gallery, the detail page (`SMOKE-ZZ` named, panel present, no issue), the dashboard (the Apex panel draws; labels/grid are the theme's tokens; a toggle repaints them) and the risk surfaces (two Plotly figures; labels are the token; a toggle repaints them). A missing browser exits **2** naming the paths searched; a failed assertion exits **1**. **No package** reference was added under `src/`; the PNGs land in `artifacts/render-check/<theme>/` (git-ignored). **7 unit facts** in `PiqChartThemeContractTests` pin the palette the panels now use.

* `WI-0097` | `P2` | **Decide how a production browser client obtains a platform application credential**
    * *Description*: `WAVE-1.6`'s client signs in with the application token typed by the analyst, because `PIQ:Security:RequireApplicationToken` is `true` in every environment and a WASM bundle cannot hold a shared secret (`DEC-062` addendum). That is acceptable for the development loop and wrong for a deployed analyst: the application credential is a shared secret, and the browser is a public client. The alternatives are a backend-for-frontend that holds it, a gateway that separates the application credential from the user identity, or Entra ID client credentials — each is an architecture and security decision, not a client change.
    * *Acceptance Criteria*: A recorded decision names the production mechanism, the application token no longer has to be typed by an analyst in a deployed environment, and a test proves a browser client that holds no application secret can still be authenticated through the approved mechanism.
    * *Status*: `PROPOSED`

* `WI-0098` | `P3` | **Pin the SDK the gate runs on**
    * *Description*: The repository has no `global.json`, and two SDKs are installed (`10.0.404`, `11.0.100`); `dotnet build` resolves the newest, so the "zero-warning Release build" that gates every wave runs on whichever SDK the machine happens to have. `WAVE-1.6` built and passed on **11.0.100** while earlier wave records say **10.0.404** — the same command, a different compiler and analyzer set.
    * *Acceptance Criteria*: A `global.json` pins the SDK band the solution is validated on; `dotnet --version` from the repository root reports the pinned version; the gate is re-run and recorded once against the pin.
    * *Status*: `DONE` (WAVE-1.21, 2026-11-26)
    * *Evidence*: Repository-root `global.json` pins `11.0.100` with `rollForward: latestPatch` and `allowPrerelease: false` (`DEC-077`), fixing the validated **11.0.1xx** feature band; pinning 10.0.404 was rejected because it would silently change the compiler and analyzer set the "zero warnings" claim refers to. `dotnet --version` from the repository root answers **11.0.100**. The pin bites: with the version temporarily set to an absent band (`10.0.999`) the same command answers *"A compatible .NET SDK was not found."* instead of building on 10.0.404 — the failure is loud, not silent. The gate was re-run once against the pin: Release **0 warnings / 0 errors**, unit **437 passed / 0 failed**, integration **119 passed / 0 failed**. `README.md`'s prerequisite table, which still named 10.0.404, now names the pinned band — the contradiction this item created is not left standing in the entry point.

* `WI-0099` | `P1` | **Expose the recorded bar series the quote panel must draw**
    * *Description*: Zone 3 of `WI-0036` is a real-time technical quote and volume panel, and `GET /api/opportunities/{id}` returns the aggregate but no bar series: `TradeBars` are recorded and the technical dimension reads them, yet **no route serves them**. `WAVE-1.18` cannot draw a candlestick from data it cannot fetch, and the client must not reach the database. Found while writing the `WAVE-1.17` seed.
    * *Acceptance Criteria*: A read route returns the recorded daily bars for an opportunity (trading date, open, high, low, close, volume), ordered deterministically with a page limit; an opportunity with no recorded bars answers an empty series **with a note** rather than an error; an integration test pins the order, the emptiness and the capability the route requires.
    * *Note*: **Built inside `WAVE-1.17`** (`DEC-064`) because Zone 3 cannot read a series that no route serves and `WAVE-1.18` would otherwise owe both the route and the chart.
    * *Status*: `DONE` (WAVE-1.17, 2026-11-22)
    * *Evidence*: `IOpportunityBarRepository` / `OpportunityBarRepository` read the most recent `take` sessions (newest-first then reversed) over the existing `IX_TradeBars_OpportunityId_TradingDate` index, plus the total recorded count; `OpportunityBarService` projects them and supplies `NoBarsRecordedNote` for an empty series; `GET /api/opportunities/{opportunityId}/bars?take=` (`Opportunity.Read`) answers `404` for an unknown opportunity. Page size defaults to 250 and is clamped to 1…2000. **No migration** (the table and its unique index already exist) and no write path. Integration `OpportunityBarRouteTests` (5 facts against the real system of record, bars ingested through `CanonicalSeed.IngestBarsAsync`): the newest window is returned oldest-first with `TotalRecordedBars = 7` for a page of 3, a series that fits is returned whole with no note, an opportunity with no recorded session answers **200** with an empty list, a total of 0 and the platform's note, an unknown identifier answers **404**, and an uncredentialed caller is refused **401**. Client `GetBarsAsync` pinned by `PiqApiClientTests.TheBarRouteIsTheOneTheQuotePanelReadsAndItCarriesBothCredentials`.

---

#### Discoveries logged by `WAVE-1.17`, not absorbed

* `WI-0100` | `P2` | **A page that selects what it loaded reloads forever**
    * *Description*: `PiqSessionState.SelectOpportunity` assigns the selection and raises `Changed` on every call, changed or not. `Pages/OpportunityDetail.razor` subscribes to `Changed`, loads an opportunity, and then selects the one it just read — so each successful load schedules another one, and the page issues an unbounded sequence of reads for as long as it is open. Found while building `WI-0036`'s Zone 6, which needed the same selection: the dashboard selects only when the analyst opens the drawer, so it does not trigger the loop, but the existing detail page still does. No test caught it because nothing in the suite renders a component and asserts how often it calls the API (`WI-0096`).
    * *Acceptance Criteria*: `SelectOpportunity` publishes only when the selection actually changes (identifier **and** symbol), a repeated identical selection publishes nothing, a unit test pins one event per real change and none for a repeat, and the pages that select what they loaded are audited.
    * *Status*: `DONE` (WAVE-1.21, 2026-11-26)
    * *Evidence*: `PiqSessionState.SelectOpportunity` compares `(SelectedOpportunityId, SelectedSymbol)` before publishing — the identifier as `Guid?`, the symbol with `StringComparison.Ordinal`, and a blank symbol stored as `null` (`DEC-075`); the `_disposed` early return is still the first statement, so a disposed container neither stores nor publishes (`WI-0045`), and the four original facts pass **unchanged**. Five facts in `PiqSessionStateTests`: three identical selections publish **one** event, a renamed symbol with the same identifier is a real change, a different identifier is a real change, clearing an empty selection and a blank symbol publish nothing new, and a page shaped like `OpportunityDetail.razor` (subscribed to `Changed`, selecting what it loaded) loads **twice** and stops rather than recursing. Caller audit in `DEC-074`: `SignIn.razor` (clear on sign-in — a real change), `OpportunityDetail.razor` (selects what it loaded — now bounded to one extra read per navigation), `Dashboard.razor` (selects only on a user action); `PiqNavDrawer`, `PiqBreadcrumbs` and `PiqAgentDrawer` only read the selection. **No page markup changed.**

* `WI-0101` | `P3` | **The client bundle carries the canonical domain assembly so two enums can travel as names**
    * *Description*: `PIQ.Client.Shared` references `PIQ.Domain` so `ThesisLifecycleState` and `MoifDimension` are the platform's own enums rather than a second copy. The consequence is visible in the published bundle: `PIQ.Domain.*.wasm` is **326 933 bytes** (117 297 gzipped) of the 428 files the client serves, plus an **83 900-byte** `.pdb` — the whole canonical model is downloadable so a browser can name two vocabularies. It is not a secret leak (`DEC-062`'s scan is clean), but it is dead weight and it couples a client contract to a domain change.
    * *Acceptance Criteria*: Either the client declares its own name-matched enums and the `PIQ.Domain` reference is dropped from `PIQ.Client.Shared`, or a recorded decision states why the domain assembly is published; the recorded bundle sizes are re-measured and the secret scan stays clean.
    * *Status*: `PROPOSED`

---

#### Discoveries logged by `WAVE-1.18`, not absorbed

* `WI-0102` | `P2` | **Record the moving-average series the price chart is not allowed to compute**
    * *Description*: `WI-0037`'s title lists moving averages and `WAVE-1.18` draws none (`DEC-070`). The reason is not the library: a moving average is a number the platform never recorded, and averaging recorded closes in the browser would put a line on an analyst's screen that no recorded fact supports (`DEC-035`, `DEC-042`). The honest source is the platform's own arithmetic over recorded bars, returned as a recorded series with its rationale and evidence the way every other derived number travels (`DEC-026`, `DEC-036`) — either computed on read with a recorded fingerprint, or persisted per session.
    * *Acceptance Criteria*: A read serves a moving-average series over the recorded bars for a named window, each point carries the evidence it was computed from, a recorded decision states whether the points are persisted or recomputed, and `PiqPriceChart` draws it as a line labelled with that window instead of the current "no moving average" note.
    * *Status*: `DONE` (WAVE-1.22, 2026-11-26)
    * *Evidence*: **Recomputed on read, not persisted** (`DEC-078`): `PIQ.Domain.Analytics.MovingAverageSeriesCalculator.Compute(RecordedBarSeries, window)` is a sliding sum over the recorded closes; no table, no migration, no write path, no human `GO` (Standard tier). The platform's window is **named and served** (`DEC-079`): `MovingAverageWindows` fixes `Default = 50`, `Minimum = 2`, `Maximum = 200`, and the response carries `Window` and `Label` (`MA-50`); the client prints the served label and derives no window. `DEC-080`: a point exists only where a full window sits behind it — the first `window - 1` sessions are **absent**, a short history answers zero points with a note, and a calendar gap widens the span a point reports instead of voiding it; no zero, no interpolation. `DEC-081`: the section is additive on `GET …/bars?take=&window=` (`window`, `label`, `sessionsRead`, `computablePoints`, `points[]` with first/last session, session count and a SHA-256 digest of the window's sessions and closes, `note`), so one read is one page of truth; the route, its capability (`Opportunity.Read`) and every existing field are unchanged. `OpportunityBarService` reads `take + window - 1` sessions so the oldest drawn session has its predecessors, then serves points only for drawn sessions. `DEC-082`: the interop surface stays exactly **four exports** (`isAvailable`, `render`, `update`, `dispose`); `render`/`update` take the served line as a second payload, drawn as a `LineSeries` titled with the platform's label, values passed through unchanged, removed when the read carries none. `PiqChartPayloads.PiqMovingAverageLine` projects it (two facts) and `PiqPriceChart`'s stale "No moving average is drawn" paragraph is replaced by a sentence built from what the read carried. **14 new unit facts** (9 domain arithmetic/edges, 2 payload, 2 interop contract, 1 client wire contract) and **2 new integration facts** (the route serves `MA-4` over `take=3&window=4` with `sessionsRead = 6` and three aligned points; a two-session history answers `MA-50` with zero points and a stated note). Gate: Release **0 warnings / 0 errors**, unit **451 / 0**, integration **121 / 0**, seam **7 checks, exit 0**, publish **225 files / 37 402 706 B** (`wwwroot`, `.br`/`.gz` included; was 225 / 37 369 717), secret scan **225 files / 9 values / 0 hits**, SQL Server **47 tables**, no migration added. No package, no new route, no schema change.

* `WI-0103` | `P2` | **Record the correlation a matrix needs, on the platform's side of the wire**
    * *Description*: `WI-0038` asks for a multi-factor correlation matrix and `WAVE-1.18` does not draw one (`DEC-072`). No recorded number supports it: a correlation is a computed analytic over many opportunities' recorded bars, and computing it in the browser is the arithmetic `DEC-035` forbids. Serving it means a domain correlation function with its own recorded evidence and a read scoped to a set of opportunities — a new analytic and a new route, not a chart change.
    * *Acceptance Criteria*: A domain function computes the correlation coefficients over recorded bar series and names its evidence; a recorded decision states the window, the minimum observation count and what an undefined coefficient reports; a read serves the matrix with an explicit absence for any pair the record cannot support; a `Plotly` heatmap renders it and no client code computes a coefficient.
    * *Status*: `PROPOSED`

* `WI-0104` | `P3` | **Simulate a scenario distribution, or record that the platform does not**
    * *Description*: `WI-0038` asks for Monte Carlo scenario distribution curves and `WAVE-1.18` plots the **recorded** bear/base/bull bands instead, labelled as recorded bands with no probability implied (`DEC-072`). A distribution is a simulation, and the platform has no simulation anywhere; PIQ's non-goal is prediction (`AGENTS.md` §1), so this may be an item to decline rather than build. If it is built, the simulation belongs to the platform's analytics with a recorded seed, inputs and rationale, and the chart reads its output.
    * *Acceptance Criteria*: A recorded decision either declines the surface and names what the recorded bands already answer, or specifies the simulation (inputs, seed, distribution family, recorded evidence) as platform analytics with a read; in either case no client-side simulation exists.
    * *Status*: `PROPOSED`

* `WI-0105` | `P3` | **The chart packages publish every build and locale they ship, not only the ones the client uses**
    * *Description*: `WAVE-1.18` adds three chart engines and the published client grows by **10 primary asset files / 7.27 MB** (3.97 MB of pre-compressed variants on top): `plotly-3.7.0.min.js` **4 851 164** bytes *and* `plotly-basic-3.7.0.min.js` **1 119 926** bytes (the client's `PlotlyChart` loads one of them), `apexcharts.full.min.js` **1 362 629** bytes plus **62 locale JSON files** and an `ignite-ui` feature script the client never references, and the vendored `lightweight-charts` **198 600** bytes. This wave's publish folder holds **381 files / 37.52 MB** including `.br`/`.gz` variants, so the count is not directly comparable to the 428-file scan `WAVE-1.17` recorded — but the chart engines above are the whole of the growth. This is the same class of cost `WI-0101` recorded for `PIQ.Domain`, an order of magnitude larger.
    * *Acceptance Criteria*: Either the publish excludes the unused chart artefacts (the `plotly-basic` build the wrapper does not load, the unused locales and feature script), or a recorded decision states why the whole distribution ships; the published asset count and size are re-measured and the secret scan stays clean.
    * *Status*: `DONE` (WAVE-1.21, 2026-11-26)
    * *Evidence*: **Trimmed, not accepted** (`DEC-076`). `PIQ.Client.Wasm.csproj` removes three `StaticWebAsset` families no state of the client can reach — `plotly-basic-3.7.0.min.js` (`PlotlyChart` loads it only when `UseBasicVersion` is true, which no component sets, and the basic build cannot draw the surface or heatmap traces the risk surfaces need), the **49** ApexCharts `locales/*.json` (the engine carries its locales inside `apexcharts.full.min.js`; no PIQ chart sets a locale path — the `WAVE-1.18` record's "62 locale files" was wrong), and the Ignite UI add-on script and stylesheet (imported lazily only when the add-on is used). The publish fell from **381 files / 39 343 143 B (37.52 MB)** to **225 files / 37 369 717 B (35.64 MB)**: **156 files / 1 973 426 B** removed — `plotly-basic` 1 810 249 B, locale files 135 260 B, Ignite UI 27 917 B. Kept: plotly's full build, `apexcharts.full.min.js` with its ES-module entry and wrapper, `apexcharts.css`, `plotly-interop`, the vendored `lightweight-charts` with its licence. Host facts (Development, `http://localhost:5002`): the seven loadable chart/wrapper assets answer **200** and the four excluded paths answer **404**; `/appsettings.json`, `/css/app.css` and the three deep links still **200**, so nothing in the trim drops the configuration file or the SPA fallback. Secret scan: **225 files**, 9 non-trivial `.env` values → **0 hits**. Three facts in `PiqChartBundleTrimTests` pin the three exclusions, that the kept engines are not excluded, and that no component sets `UseBasicVersion` or a chart locale.

---

#### Discoveries logged by `WAVE-1.21`, not absorbed

* `WI-0106` | `P3` | **The Plotly wrapper assembly is 5.08 MB of the client bundle so three trace types can be declared in C#**
    * *Description*: `WI-0105`'s trim removed **1.88 MB** of chart assets nothing loads (`DEC-076`), and the measurement that followed showed where the weight actually is: the published `_framework/Plotly.Blazor.2qvhy004bc.wasm` is **5 082 393** bytes (**852 728** brotli) — larger than the engine it wraps (`plotly-3.7.0.min.js` 4 851 164 B / 1 098 607 br) and the largest compressed download in the client, beside `Blazor-ApexCharts.*.wasm` (325 909 B). The wrapper generates a C# class per plotly trace family so an analyst can name a chart in C#; `PiqRiskSurfaces` uses **three** trace types (`Surface`, `HeatMap`, `Bar`) and the rest is unused IL. This is the same class of cost as `WI-0101`, an order of magnitude larger.
    * *Acceptance Criteria*: Either the client drives plotly.js through one hand-written same-origin interop module (the `DEC-069` pattern already used for `lightweight-charts`) and drops the wrapper, or a recorded decision states why a 5 MB wrapper assembly is the right price for three trace types; the published count and size are re-measured and the secret scan stays clean.
    * *Status*: `PROPOSED`

* `WI-0107` | `P3` | **The README's delivery state and test command predate the waves that replaced them**
    * *Description*: `README.md` says the next wave is `WAVE-1.4` "starting at `WI-0024`", eight waves after `WAVE-1.17`…`WAVE-1.21` closed, and its getting-started section still offers `dotnet test PIQ.slnx -c Debug` as the test gate — the command `WI-0073` recorded as unable to start the VSTest host (`Win32Exception (5)`), which is why `tools/Run-PiqTests.ps1` exists (`DEC-050`). Found while correcting the prerequisite table for `WI-0098` (the README still named SDK 10.0.404 after `global.json` pinned 11.0.100). The delivery-state paragraph is the same duplication `AGENTS.md` §2 forbids: it restates `current-handoff.md` and drifted by eight waves.
    * *Acceptance Criteria*: The README's delivery-state paragraph names the latest closed wave and then points at `docs/handoff/current-handoff.md` for the resume point instead of enumerating waves, so it cannot drift again; the getting-started section names `tools/Run-PiqTests.ps1` (with the Debug-build prerequisite and the printed build timestamp) as the gate and explains why `dotnet test` is not it; no figure in the README contradicts `global.json` or the newest validation section.
    * *Status*: `DONE`
    * *Evidence*: `README.md` rewritten for `WAVE-3.5` (WI-0107): the delivery-state paragraph names `WAVE-3.5` and points at `current-handoff.md` and `Programme-Close.md` instead of enumerating waves; getting-started runs `tools/Run-PiqTests.ps1` with the Debug-build prerequisite and the stale-Debug-folder warning, and says why `dotnet test` is not the gate (`DEC-050`); the prerequisite table pins SDK 11.0.100 (`DEC-077`) and names the sibling Edam clone; the counts are the newest verification (**643 unit / 152 integration**, both suites), not an older section's. It also gained the hosted-group section, the "what is deliberately not here" list and the real repository map.

#### Discoveries logged by `WAVE-1.22`, not absorbed

* `WI-0108` | `P3` | **The migration count in five validation sections and the standing baseline is one behind the database**
    * *Description*: The handed-over baseline and five validation sections (`WAVE-1.4`, `WAVE-1.17`, `WAVE-1.18`, `WAVE-1.21` and the `WAVE-1.22`-era handoff and kickoffs) state **47 tables / 7 migrations**. `dotnet ef migrations list` and `__EFMigrationsHistory` both report **8** applied migrations: `20261121203637_WAVE14_ExpectationAssessmentMeasure` was applied on 2026-11-21, after `WAVE-1.4` recorded seven, and every later record copied the older number. Found while verifying this wave's "no migration" claim; `WAVE-1.22` recorded the corrected figure **8** in its own validation section, in `WI-0102`'s evidence and in the forward baseline, but left the historical sections as written — they are evidence of what those waves measured, not a live count.
    * *Acceptance Criteria*: The historical validation sections and `handoff-history.md` either carry the corrected count with a one-line note of the measurement behind it, or state the convention being counted (total migrations versus migrations after `InitialCreate`), so no wave record can be read as describing a different schema than the database has; the forward baseline names the command used to count.
    * *Status*: `DONE`
    * *Evidence*: `docs/validation/validation-index.md` § *Counting conventions* (added by `WAVE-3.5`): it states both figures and the exact commands that produce them, notes that `20261121203637_WAVE14_ExpectationAssessmentMeasure` landed on 2026-11-21 — after the sections that recorded 7 — and that those sections are evidence of what each wave measured, left as written; the current baseline is **47 / 8** on a scheduled host and **36 / 8** in a freshly migrated store, with the eleven-table Hangfire diff proved in § `WAVE-3.3`.

#### Discoveries logged by `WAVE-1.19`, not absorbed

* `WI-0109` | `P2` | **Record the assumption dependency the thesis map cannot draw**
    * *Description*: `WI-0039`'s title asks for a thesis dependency tree and the diagram draws the **status grouping** instead, because the platform records no parent/child link: `Assumption` is a flat row (`AssumptionId`, `Statement`, `ValidationStatus`, `ConfidenceScore`, `LastEvaluatedDate`) under `InvestmentThesis.Assumptions` with no self-reference, and `GET /api/thesis/{opportunityId}` serves exactly those five fields. A tree drawn from that data is a structure the platform never recorded — the failing `DEC-070` refused for a number and `DEC-084` refused for an edge. This is a **Significant**-tier item: a schema change and a human `GO` (`AGENTS.md` §4, §5).
    * *Acceptance Criteria*: A recorded decision picks the shape (a self-referencing parent column or an explicit edge table with its own identity) and states what a cycle, a missing parent and a deleted parent do; a migration adds it; the thesis read serves the recorded edge; `PiqThesisDiagram` draws a dependency only from a recorded row, and a unit fact fails if any emitted edge has no recorded source; the existing grouping stays as the fallback for a thesis with no recorded edge.
    * *Status*: `PROPOSED`

* `WI-0110` | `P3` | **Record the event-to-expectation link, or record that the platform has none**
    * *Description*: the second half of `WI-0039` asks for event-to-expectation flowcharts. No row records that edge: `ExpectationRecord` carries `CreatedDate`, `ExpectationType`, `ExpectedValue`, `ActualValue`, `Variance` and `Status` and **no event identifier**, and `EventRecalibration` carries `TriggerEventId`, `ImpactedAssumptionIdsJson` and `AssessmentId` and **no expectation identifier**. `DEC-086` therefore draws the two edges that do exist — event → recalibration → implicated assumption — and names the missing leg instead of inventing it, which is what `WI-0103` and `WI-0104` did in `WAVE-1.18`.
    * *Acceptance Criteria*: Either the platform records the link (an expectation identifier on the recalibration, or an event identifier on the expectation, with a write path and a migration) and `PiqEventFlowDiagram` grows one recorded edge kind, or a recorded decision states that the platform does not model the relationship and names what answers the question instead; in either case no diagram draws an expectation arrow without a recorded row behind it.
    * *Status*: `PROPOSED`

* `WI-0111` | `P3` | **The vendored Mermaid distribution is 5.28 MB (1.13 MB brotli) for two diagram types**
    * *Description*: `DEC-083` ships Mermaid's full UMD build — `mermaid.min.js` **5 537 838 B**, **1 188 818 B** brotli — because a trimmed build means either a bundler in the delivery chain or a hand-built artifact in the repository. It is loaded lazily, so the cost lands only on `/thesis-map/{id}`, and the wave's publish grew from **225 files / 37 402 706 B** to **232 files / 45 840 825 B**. The engine carries every diagram type the package supports; the client uses fewer than two.
    * *Acceptance Criteria*: Either a trimmed bundle is built reproducibly by a documented command (a bundler pinned in the repository, its own licence record, and the same lazy same-origin load) and the publish is re-measured, or a recorded decision states why the whole distribution is the right price for two diagram types; the interop contract test still pins the vendored file, its size floor and its licence; the secret scan stays clean.
    * *Status*: `PROPOSED`

#### Discoveries logged by `WAVE-1.20`, not absorbed

* `WI-0112` | `P2` | **A thesis-authoring write path for the browser client**
    * *Description*: `WI-0040` shipped read-only because every client read is a `GET` (`DEC-090`). The API's thesis write routes exist — `POST /api/opportunities/{id}/expectations`, `POST …/expectations/{eid}/outcome`, `POST /api/memory/records` — but no client path carries them, and the gateway wants the application token **and** the bearer token on every call. A form that saves needs a route reachable from the browser client (or a same-origin gateway), a capability check on the write, an audit row naming the actor, and the deployed-client credential story that `WI-0097` records as missing.
    * *Acceptance Criteria*: A recorded decision picks the shape (a client write method per route, or a BFF that holds the application credential) and states the capability each write requires and the audit row it produces; the thesis workbench's editor becomes a form that saves and reports a refusal as a refusal; a failed write leaves no partial state; the item's `DEC-090` amendment is reverted and the acceptance criterion reads "author, edit, monitor and challenge" again; the secret scan stays clean and no credential is compiled into the bundle.
    * *Status*: `PROPOSED`

* `WI-0113` | `P2` | **A catalog read for the browser client, so the catalogue viewer has something to bind**
    * *Description*: `WI-0044`'s Workbench 4 was to include an `Edam.Data.Catalog` document viewer. The catalogue is composed in the host (`Program.cs` registers `IContentCatalog` over the relational store) and **no API route serves a catalog document or a folder listing**, so the workbench draws a named absence rather than inventing a document (`DEC-094`). The memory's search does surface indexed documents as ranked hits with a title and a snippet — a pointer, not the artifact.
    * *Acceptance Criteria*: A read exists (a route that lists a folder and streams or links one artifact, with `Opportunity.Read` and Edam's own identity rules) or a recorded decision states that the catalogue stays host-only and names what an analyst reads instead; the workbench binds the read when it exists, renders a document's absence when it does not, and no binary is embedded in the client; the route's facts land in the integration suite and the deep link stays **200**.
    * *Status*: `PROPOSED`

* `WI-0114` | `P3` | **Decide the component system, or record that the hand-written arm is the delivery standard**
    * *Description*: `DEC-061` left MudBlazor, the Tailwind toolchain and bUnit unapproved, and `DEC-089` declined them again for `WAVE-1.20` because the workbenches needed a table and a form. Four waves have now shipped hand-written Razor; the question is no longer "can the client be built without a package" but whether a component system is ever going to be procured. Leaving it open means every future wave re-litigates it at the open.
    * *Acceptance Criteria*: A recorded decision either approves a component system with a version, a licence, a delivery mechanism and a disposal story (`DEC-069`'s shape) and names the screens it replaces, or records that the hand-written arm is the delivery standard and closes `DEC-061`'s open question; either way `DEC-061`'s status is updated and no future wave has to ask again.
    * *Status*: `DONE` (WAVE-3.11, 2026-11-28)
    * *Evidence*: `DEC-132` — the hand-written arm is the delivery standard; no component system is procured, `DEC-061`'s procurement question is closed, and a future system needs a new Level-1 decision in the `DEC-069`/`DEC-096` shape naming the screens it replaces. The client's component set is the Razor components under `Components`, `Shared` and `Layout` over the 28 tokens; `/components` is the gallery. The two chart libraries stay the vendored exceptions (`DEC-068`, `DEC-072`) and now follow the palette (`WI-0170`).

* `WI-0115` | `P3` | **The memory record's narrative is written down and indexed, and no read serves it**
    * *Description*: `MemoryRecord.Narrative` is the field that holds what was learned, weighted below the title in the search vector; `POST /api/memory/records` accepts it and the PostgreSQL row stores it. `MemoryRecordResponse` — and therefore `GET /api/memory/records/{id}`, the only record read — carries `MemoryRecordId`, `Kind`, `OpportunityId`, `Symbol`, `Title`, `Author`, `OccurredAt`, `RecordedAt` and `EvidenceFingerprints`, and **not the narrative**. Found while binding Workbench 4: the search snippet is the only place a record's own words reach the client, and it is a fragment around the match. Verified against the live host: the record read answers **200** with no `narrative` field.
    * *Acceptance Criteria*: Either the record read serves the narrative (with its length bounded and its author attributed) or a recorded decision states why the body stays out of the API and names what an analyst reads instead; the memory workbench prints the body when it is served, and the search projection keeps rendering text rather than markup either way.
    * *Status*: `PROPOSED`

---

### Wave 1.17: Primary Dashboard Six Zones (`WAVE-1.17`)

*Session Context*: `Session: Stage-1-Wave-1.17` · *Scheduled*: after `WAVE-1.6` closes
*Session extent*: wave range `WAVE-1.17` · item range `WI-0036`, `WI-0099` (two items). `WI-0099` is inside the boundary on
the day-one decision (`DEC-064`): Zone 3 cannot read a series that no route serves, and the route is a read over an
existing table. `WI-0095` was considered for the same treatment and left out on the same day (`DEC-065`), because it needs
a durable turn store and a runner — a different wave's work.
*Focus*: `WI-0036` — the six zones (summary banner, living-thesis monitor, quote/volume panel, MOIF radar, event timeline, agent
reasoning panel) composed from the Category B components `WAVE-1.6` delivered, drawn as hand-written SVG over recorded
values (`DEC-063`) because no charting package was approved, plus `WI-0099` (the recorded-bars read route, `DEC-064`).
*Sequencing*: the day-one decisions are `DEC-063` … `DEC-067`, recorded before the first component. Zone 6 keeps the
`WAVE-1.6` empty state until a durable turn store exists (`DEC-065`).
*Entry*: `WI-0036` (`READY` 2026-11-22). *Wave Status*: `DONE` — opened and closed 2026-11-22 with `WI-0036` and `WI-0099`
`DONE`; decisions `DEC-063` (no package, hand-written SVG), `DEC-064` (the bars route), `DEC-065` (`WI-0095` re-scoped),
`DEC-066` (render evidence) and `DEC-067` (the two opportunity-scoped read surfaces) were recorded before the first
component. Closure record: `docs/handoff/Wave-1-17.md`; evidence: `docs/validation/validation-index.md` § `WAVE-1.17`;
discoveries `WI-0100`, `WI-0101` logged `PROPOSED`.

### Wave 1.18: Charting Stack — ApexCharts, TradingView, Plotly (`WAVE-1.18`)

*Session Context*: `Session: Stage-1-Wave-1.18`
*Session extent*: wave range `WAVE-1.18` · item range `WI-0037`, `WI-0038` (two items). `WI-0038` was amended on the
day-one decision (`DEC-072`) to include the option-chain read it needs, exactly as `DEC-064` built the bars route inside
`WAVE-1.17`; the two surfaces with no recorded source were logged, not fabricated (`WI-0103`, `WI-0104`).
*Focus*: `WI-0037` (`PiqPriceChart`: candlesticks, volume, return attribution) and `WI-0038` (volatility surface, Greeks
heatmap, recorded expectation bands).
*Day-one decisions*: five, recorded in writing before the first component — `DEC-068` ApexCharts for Blazor 8.0.0 (MIT,
self-hosted), `DEC-069` TradingView Lightweight Charts 5.3.0 (Apache-2.0, vendored) behind one hand-written interop
module, `DEC-070` no moving average and `WI-0102` for the recorded series, `DEC-071` the one-handle disposal contract,
`DEC-072` Plotly.Blazor 7.2.0 (MIT) plus the option-chain read and the two deferred surfaces.
*Entry*: `WI-0037` (`READY` 2026-11-26). *Wave Status*: `DONE` — opened and closed 2026-11-26 with `WI-0037` and
`WI-0038` `DONE`; no migration, no schema change, no secret. Closure record: `docs/handoff/Wave-1-18.md`; evidence:
`docs/validation/validation-index.md` § `WAVE-1.18`; discoveries `WI-0102`, `WI-0103`, `WI-0104` logged `PROPOSED`;
successor seed `docs/handoff/Wave-1-19-Kickoff.md`.

### Wave 1.19: Mermaid — Thesis Trees & Event Flow (`WAVE-1.19`)

*Session Context*: `Session: Stage-1-Wave-1.19`
*Focus*: `WI-0039` — living-thesis assumption trees with health-coloured nodes and event-to-expectation flowcharts, rendered from
recorded assumption health rather than a client-side judgement. The health colouring reuses the `PIQ.Client.Shared` threshold
rules delivered in `WAVE-1.6`, so there is one answer to "what colour is 74".
*Day-one decisions*: six, taken in writing before the first edit (`DEC-083` … `DEC-088`) — the package (Mermaid 12.3.0, MIT,
vendored and lazily loaded from this origin), what the "tree" is allowed to draw (the recorded status grouping, not a
dependency tree), the colour rule, the two recorded flow edges and the third that does not exist, the placement (a dedicated
page, not zone 2), and the render-evidence/disposal contract for a static SVG.
*Entry*: `WI-0039` (`READY` 2026-11-26). *Wave Status*: `DONE` — opened and closed 2026-11-26 with `WI-0039` `DONE`; six
decisions recorded before the first edit (`DEC-083` Mermaid 12.3.0 vendored and lazily loaded from this origin, `DEC-084`
the status grouping instead of an unrecorded dependency edge, `DEC-085` the colour from the one threshold table and
unknown-not-red, `DEC-086` the two recorded flow edges and the named third, `DEC-087` a dedicated page, `DEC-088` render
evidence and the disposal contract for a static SVG). No migration, no new route, no secret. Closure record:
`docs/handoff/Wave-1-19.md`; evidence: `docs/validation/validation-index.md` § `WAVE-1.19`; discoveries `WI-0109`, `WI-0110`
and `WI-0111` logged `PROPOSED`; successor seed `docs/handoff/Wave-1-20-Kickoff.md`.

### Wave 1.20: Analyst Workbenches 1–4 (`WAVE-1.20`)

*Session Context*: `Session: Stage-1-Wave-1.20` · *Grouping reason*: `WI-0040` and `WI-0044` are the same act — composing the
shell, the Category B components and the approved charts into four screens — and splitting them would open two sessions that
both begin by reading the same three waves' output.
*Focus*: Workbench 1 (`WI-0040`: thesis editor, assumption meters, scenario builder, event timeline, agent explanations) and
Workbenches 2–4 (`WI-0044`: screening grid, options/Greeks explorer, memory and analogue search with the catalogue viewer).
*Day-one decision*: the component-system approval (MudBlazor or an equivalent) if `WAVE-1.6`'s package-free arm still stands, plus
`WI-0096` (a render-assertion route) if it has not landed. **Answered 2026-11-26 at the session open, before the first
component**: no package (`DEC-089`), the workbench is read-only (`DEC-090`), render evidence stays build + unit + host facts
(`DEC-091`), the scenario panel is the recorded assessment (`DEC-092`), the grid reads one recorded page plus one on-demand
scorecard (`DEC-093`), and the memory search binds the existing route while the catalogue viewer is a named absence (`DEC-094`).
*Entry*: `WI-0040` (`READY` 2026-11-26). *Wave Status*: `DONE` — opened and closed 2026-11-26 with `WI-0040` and `WI-0044`
`DONE`; six decisions recorded before the first edit (`DEC-089` no component system, `DEC-090` read-only workbench,
`DEC-091` render evidence, `DEC-092` the scenario panel is the recorded assessment, `DEC-093` one recorded page plus one
on-demand scorecard, `DEC-094` the memory search binds the existing route and the catalogue is a named absence). **No package,
no migration, no new route, no secret.** Release **0 warnings / 0 errors**; unit **529 passed / 0 failed** (475 at open + **54**
new facts); integration **121 passed / 0 failed** (no route added); seam **7 checks passed, exit 0**; publish **232 files /
46 052 732 B** (up **211 907 B** from 232 / 45 840 825 — the file count unchanged because nothing was procured); secret scan
**232 files → 0 hits**; schema **47 tables / 8 migrations** (none added); host facts: four workbench deep links **200**,
`/api/memory/search` **200** with 10 ranked hits, `/api/memory/records/{id}` **200** with no narrative field. Closure record:
`docs/handoff/Wave-1-20.md`; evidence: `docs/validation/validation-index.md` § `WAVE-1.20`; discoveries `WI-0112` (the thesis
write path), `WI-0113` (a catalog read), `WI-0114` (the component-system procurement) and `WI-0115` (the memory record's
unserved narrative) logged `PROPOSED`. **This was the last wave of `DEC-073`'s Stage 1 order; Stage 2 is `DEFERRED`.**
### Wave 1.21: Hardening & Cost Closure (`WAVE-1.21`) — closed 2026-11-26

*Session Context*: `Session: Stage-1-Wave-1.21` · *Grouping reason*: three closure items, each created or exposed by an
earlier wave and each too small to justify a session of its own — a live defect (`WI-0100`), a measured cost this wave
introduced (`WI-0105`) and a standing ambiguity in the gate (`WI-0098`). No package, no migration, no new route.
*Sequencing*: `DEC-073` re-ordered the roadmap. `WAVE-1.18` shrank Mermaid's honest scope to a status-grouped graph and a
one-hop flow, so a hardening wave now and the chart's missing line next are worth more than the diagram that may be
declined. Delivery order is `1.17 → 1.18 → 1.21 → 1.22 → 1.19 → 1.20` — wave numbers are
labels, the delivery order is this table's, exactly as `WAVE-1.8` runs before `WAVE-1.2`.
*Focus*: `WI-0100` (`SelectOpportunity` publishes only when the selection changes; the pages that select what they loaded
are audited), `WI-0105` (the chart packages publish 10 primary files / 7.27 MB the client does not load — trim the
publish or record the accepted cost), `WI-0098` (`global.json` pinning the SDK the gate is actually measured on).
*Entry*: `WI-0100` (`READY` 2026-11-26). *Wave Status*: `DONE` — opened and closed 2026-11-26 with `WI-0100`, `WI-0105`
and `WI-0098` `DONE`; four decisions recorded before the first edit (`DEC-074` the fix lives in the container and the
callers are audited, `DEC-075` the selection is the `(OpportunityId, Symbol)` pair and a disposed container stays silent,
`DEC-076` the chart publish is trimmed, `DEC-077` `global.json` pins the 11.0.1xx band). No package, no migration, no
route. Closure record: `docs/handoff/Wave-1-21.md`; evidence: `docs/validation/validation-index.md` § `WAVE-1.21`;
discovery `WI-0106` logged `PROPOSED` (the 5.08 MB Plotly wrapper assembly) and `WI-0107` (`PROPOSED`, the README's stale delivery state); successor seed
`docs/handoff/Wave-1-22-Kickoff.md`.

### Wave 1.22: Chart Completion — the recorded moving-average line (`WAVE-1.22`)

*Session Context*: `Session: Stage-1-Wave-1.22`
*Focus*: `WI-0102` — the moving-average series `WI-0037`'s title promised and `DEC-070` refused to compute in the browser.
The platform computes it over recorded bars, records what it read, and serves it; `PiqPriceChart` draws it as a labelled
line over the recorded window. This is a recorded-analytic item, not a chart item.
*Day-one decision*: whether the series is recomputed on read with a recorded fingerprint or persisted per session
(`DEC-026`, `DEC-036`), the window definition, and what an uncomputable point reports.
*Entry*: `WI-0102` (`READY` 2026-11-26). *Wave Status*: `DONE` — opened and closed 2026-11-26 with `WI-0102` `DONE`; five
day-one decisions recorded before the first edit (`DEC-078` recomputed on read with a per-point evidence fingerprint,
`DEC-079` the window is named and served, `DEC-080` an uncomputable point is absent, `DEC-081` the line travels on the
existing bars read, `DEC-082` the interop grows an argument rather than an export). No package, no migration, no new
route. Closure record: `docs/handoff/Wave-1-22.md`; evidence: `docs/validation/validation-index.md` § `WAVE-1.22`;
successor seed: `docs/handoff/Wave-1-19-Kickoff.md` (regenerated with this wave's numbers); discovery `WI-0108` logged `PROPOSED` (the stale migration count across the validation index and the forward baseline).

### Wave 2.1: Distributed Message Bus Infrastructure (`WAVE-2.1`) — closed 2026-11-26

*Session Context*: `Session: Stage-2-Wave-2.1..2.2` — grouped with `WAVE-2.2` because the bus exists for the pipelines and
one architecture decision (transport, envelope, identity, delivery) covers both (`DEC-095`).
*Focus*: a PIQ-owned `IAgentMessageBus`; the MassTransit 8.5.7/RabbitMQ transport behind it; the broker in the compose
group; at-least-once delivery with a bounded duplicate window; one proven broker round trip with the guardrail and the
audit row intact; `AgentBusTurnPump` as the loop a hosted service will drive; and the truthful `501`.
*Entry*: `WI-0116` (`READY` 2026-11-26, created by this session's analysis).
*Wave Status*: `DONE` — `WI-0116`…`WI-0122` `DONE`; `DEC-096`…`DEC-100` recorded before the code. One package
(`MassTransit` 8.5.7 + `MassTransit.RabbitMQ` 8.5.7, Apache-2.0, `DEC-096`), one compose service
(`rabbitmq:4.1.8-alpine`), no migration, no route. Release **0 warnings / 0 errors**; unit **570 passed / 0 failed**;
integration **125 passed / 0 failed**; seam **7 checks passed, exit 0**; publish **232 files / 46 052 928 B**; secret scan
**0 hits**; broker healthy. Closure record: `docs/handoff/Wave-2-1-2-2.md`; evidence:
`docs/validation/validation-index.md` § `WAVE-2.1..2.2`; discovery `WI-0127` logged `PROPOSED` (the test host's scheduler
override is composed after `AddPiqScheduling` reads it).

### Wave 2.2: Multi-Agent Collaboration Pipelines (`WAVE-2.2`) — closed 2026-11-26

*Session Context*: `Session: Stage-2-Wave-2.1..2.2` — grouped with `WAVE-2.1`; a second session would re-decide the
transport, envelope and delivery guarantees (`DEC-095`).
*Focus*: a cross-agent negotiation protocol that spans at least two roles and records an auditable outcome — the
two-round evidence reconciliation (`DEC-101`), its contracts, its audit sink and its proof through the broker and the
in-process bus.
*Entry*: `WI-0123` (`READY` 2026-11-26, created by this session's analysis).
*Wave Status*: `DONE` — `WI-0123`…`WI-0126` `DONE`. No package beyond `WAVE-2.1`'s. Release **0 warnings / 0 errors**;
unit **570 passed / 0 failed**; integration **125 passed / 0 failed** (the broker negotiation records `Consensus`, two
turn rows and one outcome). Closure record: `docs/handoff/Wave-2-1-2-2.md`; evidence:
`docs/validation/validation-index.md` § `WAVE-2.1..2.2`; successor seed: `docs/handoff/Wave-2-3-2-4-Kickoff.md`.


### Wave 2.3: Historical Backtesting Engine (`WAVE-2.3`) — closed 2026-11-26

*Session Context*: `Session: Stage-2-Wave-2.3..2.4` — grouped with `WAVE-2.4`; both consume recorded history and the session
may split at `2.3` (`DEC-095`, `DEC-102`).
*Focus*: a recorded rule set (a moving-average crossover, long only) replayed over the bars the platform actually recorded,
with the coverage it read, the trades the window supports, the closed-trade statistics and a content-derived fingerprint —
and the data question answered as a measurement ("32 sessions over 31 days") rather than a "10+ years" claim (`DEC-103`,
`DEC-104`).
*Entry*: `WI-0128` (`READY` 2026-11-26, created by this session's analysis).
*Wave Status*: `DONE` — `WI-0128`…`WI-0131` `DONE`. Four new routes, no package, no migration. Release **0 warnings /
0 errors**; unit **614 passed / 0 failed** (+17); integration **138 passed / 0 failed** (+5). Closure record:
`docs/handoff/Wave-2-3-2-4.md`; evidence: `docs/validation/validation-index.md` § `WAVE-2.3..2.4`; discovery `WI-0136`
logged `PROPOSED` (bulk historical EOD ingestion is a data-source decision).

### Wave 2.4: Multi-Domain Portfolio Risk Analytics (`WAVE-2.4`) — closed 2026-11-26

*Session Context*: `Session: Stage-2-Wave-2.3..2.4` — grouped with `WAVE-2.3`; the analytics it serves are the risk arm the
same recorded bars make possible.
*Focus*: a recorded correlation matrix over a named cohort, a recorded sector concentration on a stated equal-weight basis
and a recorded option-chain exposure weighted by recorded open interest — **no portfolio entity, no position model, no
migration**, and every result stating what it is not (`DEC-106`, `DEC-107`).
*Entry*: `WI-0132` (`READY` 2026-11-26, created by this session's analysis).
*Wave Status*: `DONE` — `WI-0132`…`WI-0135` `DONE`. Three new routes, no package, no migration. Release **0 warnings /
0 errors**; unit **614 passed / 0 failed** (+27); integration **138 passed / 0 failed** (+8). `WI-0103` is consumed and
closed; `WI-0104` stays `PROPOSED`. Closure record: `docs/handoff/Wave-2-3-2-4.md`; evidence:
`docs/validation/validation-index.md` § `WAVE-2.3..2.4`; discoveries `WI-0137` (a recorded portfolio model), `WI-0138`
(an options ingestion path) and `WI-0139` (a risk surface over the reads) logged `PROPOSED`.








---

## 7. Stage 5: Deployability, Identity and Real Data

*The programme close (`docs/handoff/Programme-Close.md` §5) names three tracks in the order this programme would take them:
deployability and browser identity, real data, then the agent runtime. Stage 5 takes the first two; the agent runtime is Stage
6's unless the lead pulls it forward. The plan behind this section is `docs/handoff/Stage-5-Planning-Brief.md`; the
re-identification of the pool is `DEC-188`.*

### WAVE-5.0: The Pool Tells the Truth (`EPIC-501`)

*Session Context*: `Session: Stage-5-Wave-5.0`. Entry item `WI-0326`.
*Focus*: reconcile the 40 deferred items the programme close records with the backlog as it actually stands — re-identify each
against the code, allocate a fresh id to every open one, record the delivered and the declined, and fix the five item blocks
that were left stale when their waves closed. **The record changes; no code, no schema, no image.**
*Wave Status*: `DONE` (2026-12-14) — the register below is the pool's index; `DEC-188` records the renumbering and the decline.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0326` | `P2` | The deferred pool, re-identified and registered | `DONE` |

### `WI-0326` — The deferred pool, re-identified and registered

* *Description*: the programme close's §3 list is a record of what was deferred on 2026-11-26, not a live pool: three of its ids
  were reused by later waves for different work and are `DONE`, most of its items exist only as prose bullets, and five item
  blocks still read `PROPOSED` while their waves closed. This item re-identifies every one of the 40 against the backlog and the
  code, gives every open item a fresh id from `WI-0291`, records the delivered and the declined, and reconciles the five stale
  status lines.
* *Acceptance Criteria*: every one of the close's 40 items appears in the register with a verdict — open (with a new id), delivered
  (with the evidence), or declined (with the decision); no open item carries an id the backlog already uses; the five stale blocks
  read `DONE` with the reconciliation noted; the Stage 5 waves and their items are in the master table; `DEC-188` records the
  renumbering and the decline; the session seam passes.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: the **register** below (35 open with fresh ids `WI-0291` … `WI-0325`, four delivered, one declined), the five
  reconciled blocks (`WI-0270`, `WI-0271`, `WI-0274`, `WI-0275`, `WI-0279`), the Stage 5 master rows (`WAVE-5.0`–`5.2`,
  `EPIC-501`–`503`) and `DEC-188`. Verified on 2026-12-14: the backlog's own `WI-0136` is *history backfill* and `WI-0160` is
  *one scheduler in a multi-replica deployment*, both `DONE` — neither is the close's item of the same number. Seam **7/7**; no
  source file, migration or image changed.

#### The register — `Programme-Close.md` §3, re-identified

| New id | Close id | Title | Theme | Trigger | Verdict |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `WI-0291` | `WI-0158` | The cloud arm: AKS or Container Apps, registry, ingress/TLS, Key Vault, tenant, production database | A | An Azure subscription, a tenant and a target choice | OPEN — `WAVE-5.1` |
| `WI-0292` | `WI-0097` | How a production browser client obtains a platform application credential | A | The first real browser user | OPEN — `WAVE-5.1` |
| `WI-0293` | `WI-0042` | Per-service managed identities | A | `WI-0291`'s hosting decision | OPEN — `WAVE-5.1` |
| `WI-0294` | `WI-0043` | Explicit resource-scope ACLs for agent and service identities | A | The first multi-tenant or per-opportunity scope | OPEN — `WAVE-5.1` |
| `WI-0295` | `WI-0041` | `ILicenseProvider` / `IAuditProvider` over the security event repository | A | A licensing or audit requirement from a real deployment | OPEN — `WAVE-5.1` |
| `WI-0296` | `WI-0048` | Switch the catalog to the relational target and revalidate | A | A catalog workload the filesystem target cannot carry | OPEN — `WAVE-5.1` |
| `WI-0297` | `WI-0136` | Bulk historical EOD ingestion and its data-source decision | B | Any claim about a model or a backtest in production | **DONE** — `WAVE-5.2`, 2026-12-14 |
| `WI-0298` | `WI-0071` | Carry the current price and quote instant into `MarketStatistics` | B | A screen that shows a price | **DONE** — `WAVE-5.2`, 2026-12-14 |
| `WI-0299` | `WI-0072` | Make ingestion consistent across the two stores | B | The first cross-store reconciliation | **DONE** — `WAVE-5.2`, 2026-12-14 |
| `WI-0300` | `WI-0074` | Give provider payloads their own artifact category | B | A second archive consumer | **DONE** — `WAVE-5.2`, 2026-12-14 |
| `WI-0301` | `WI-0082` | Ingest option chains and dividends | B | Attribution or contract quality over real quotes | **DONE** — `WAVE-5.2`, 2026-12-14 |
| `WI-0302` | `WI-0138` | An ingestion path for `OptionContracts` | B | An exposure computed over a recorded chain | **DONE** — `WAVE-5.2`, 2026-12-14 |
| `WI-0303` | `WI-0103` | Record the correlation a matrix needs, on the platform's side of the wire | B | A correlation read that must be reproducible | **DONE** — `WAVE-5.2`, 2026-12-14 (delivered by `WAVE-2.4`, `WI-0132`/`DEC-107`; pinned here) |
| `WI-0304` | `WI-0084` | Decide the dispersion floor when the anchor is zero | B | A dispersion read over a zero anchor | **DONE** — `WAVE-5.2`, 2026-12-14 |
| `WI-0305` | `WI-0092` | Run the turn loop as a hosted service | C | Any turn to actually run (`POST /api/agents/execute` is `501`) | OPEN — Stage 6 (`EPIC-504`) |
| `WI-0306` | `WI-0095` | Give the agent drawer a recorded explanation to read | C | The first agent answer a reader sees | **DONE** — `WAVE-6.1`, 2026-12-14 |
| `WI-0307` | `WI-0091` | Bound how many agent turns a role may run per interval | C | The first hosted pump | **DONE** — `WAVE-6.1`, 2026-12-14 |
| `WI-0308` | `WI-0094` | Reconcile agent capabilities with the read-only tool surface | C | The first agent that writes | **DONE** — `WAVE-6.1`, 2026-12-14 |
| `WI-0309` | `WI-0113` | A catalog read for the browser client | D | The catalogue viewer being used in anger | OPEN — unassigned |
| `WI-0310` | `WI-0115` | Serve the memory record's narrative | D | A memory read that must show its lesson | OPEN — unassigned |
| `WI-0311` | `WI-0101` | Trim the canonical domain assembly from the client bundle | D | A bundle-size budget | OPEN — unassigned |
| `WI-0312` | `WI-0104` | Simulate a scenario distribution, or record that the platform does not | D | A scenario surface | OPEN — unassigned |
| `WI-0313` | `WI-0106` | The 5.08 MB Plotly wrapper assembly | D | A bundle-size budget | OPEN — unassigned |
| `WI-0314` | `WI-0111` | The 5.28 MB vendored Mermaid distribution | D | A diagram page's load budget | OPEN — unassigned |
| `WI-0315` | `WI-0109` | Record the assumption dependency the thesis map cannot draw | D | A thesis map that must show dependencies | OPEN — unassigned |
| `WI-0316` | `WI-0067` | PIQ 01, 03 and 08 architecture documents | E | A reader who needs the domain or UI rationale | **DONE** — `WAVE-6.4`, 2026-12-15 |
| `WI-0317` | `WI-0090` | Record a correction when a recorded outcome turns out to be wrong | E | The first corrected outcome | OPEN — unassigned |
| `WI-0318` | `WI-0087` | Scope notifications to their recipient, or record Phase 1 as single-tenant | E | A second user | OPEN — unassigned |
| `WI-0319` | `WI-0088` | A `Guid` identity for `IndustryEvent` | E | A key that must be shared across the two event tables | OPEN — unassigned |
| `WI-0320` | `WI-0093` | Stable paging for the metadata read | E | A page boundary in use | OPEN — unassigned |
| `WI-0321` | `WI-0110` | Record the event-to-expectation link, or record that there is none | E | An event that must move an expectation | OPEN — unassigned |
| `WI-0322` | `WI-0149` | The `ML.NET` package decision | E | A model surface the platform's arithmetic cannot cover | **DECLINED** — `DEC-196`, `WAVE-6.4`, 2026-12-15 |
| `WI-0323` | `WI-0150` | A durable applied-weights record | E | Applying a calibration proposal without a code change | **DONE** — `WAVE-6.3`, 2026-12-15 |
| `WI-0324` | `WI-0137` | A recorded portfolio and position model | F | Any portfolio-level claim (today the reads are cohort reads, `DEC-106`) | OPEN — unassigned |
| `WI-0325` | `WI-0139` | A risk workbench surface over the cohort reads | F | A user who must see the risk reads in one place | OPEN — unassigned |
| — | `WI-0096` | The render gate | D | — | **DELIVERED** — `WAVE-3.11`, `DEC-131`; today `tools/Invoke-ClientRenderCheck.ps1` |
| — | `WI-0112` | A thesis-authoring write path for the client | D | — | **DELIVERED** — `WAVE-3.24`, `DEC-150` (the workbench editor) |
| — | `WI-0114` | The component-system decision | D | — | **DELIVERED** — `DEC-132`, the hand-written arm is the standard |
| — | `WI-0160` | One scheduler across replicas | F | — | **DELIVERED** — the backlog's `WI-0160` (*one scheduler in a multi-replica deployment*) is `DONE` |
| — | `WI-0068` | The PIQ 07 §6 stock-price prediction recommendation | C | — | **DECLINED** — `DEC-188` point 3: out of category (`AGENTS.md` §1, `D1`, `D9`) |

### WAVE-5.1: The First Real User (`EPIC-502`)

*Session Context*: `Session: Stage-5-Wave-5.1`. Entry item `WI-0291`.
*Focus*: deployability and browser identity — the track the programme close puts first because nothing else makes the platform
usable by anyone but its author. **`Significant`**: hosting, TLS, secrets, identities and a production database, each needing
a Level-1 decision before it is built.
*Wave Status*: `PROPOSED` — **deferred with its trigger unchanged** (`DEC-189`): an Azure subscription, a tenant and a target. The lead's authorization is still the first move.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0291` | `P1` | The cloud arm: AKS or Container Apps, registry, ingress/TLS, Key Vault, tenant, production database | `PROPOSED` |
| `WI-0292` | `P1` | How a production browser client obtains a platform application credential | `PROPOSED` |
| `WI-0293` | `P2` | Per-service managed identities | `PROPOSED` |
| `WI-0294` | `P2` | Explicit resource-scope ACLs for agent and service identities | `PROPOSED` |
| `WI-0295` | `P2` | `ILicenseProvider` / `IAuditProvider` over the security event repository | `PROPOSED` |
| `WI-0296` | `P3` | Switch the catalog to the relational target and revalidate | `PROPOSED` |

### WAVE-5.2: Real Data (`EPIC-503`)

*Session Context*: `Session: Stage-5-Wave-5.2`. Entry item `WI-0297`.
*Focus*: the second track — until the record carries real, complete market data, the flagship analytics answer *named absence*.
**`Standard` per item**, blocked on provider keys and quotas rather than on architecture.
*Wave Status*: `DONE` (2026-12-14) — all eight items: the bulk EOD read (`WI-0297`), the snapshot price and its session (`WI-0298`, migration 17), the two-store reconciliation (`WI-0299`), the payload artifact category (`WI-0300`), the option chain through the contract (`WI-0301`), its canonical write path (`WI-0302`), the reproducible correlation read (`WI-0303`) and the zero-anchor dispersion decision (`WI-0304`, `DEC-191`).

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0297` | `P1` | Bulk historical EOD ingestion and its data-source decision | `DONE` |
| `WI-0298` | `P2` | Carry the current price and quote instant into `MarketStatistics` | `DONE` |
| `WI-0299` | `P2` | Make ingestion consistent across the two stores | `DONE` |
| `WI-0300` | `P2` | Give provider payloads their own artifact category | `DONE` |
| `WI-0301` | `P2` | Ingest option chains and dividends | `DONE` |
| `WI-0302` | `P2` | An ingestion path for `OptionContracts` | `DONE` |
| `WI-0303` | `P3` | Record the correlation a matrix needs, on the platform's side of the wire | `DONE` |
| `WI-0304` | `P3` | Decide the dispersion floor when the anchor is zero | `DONE` |

### `WI-0297` — Bulk historical EOD ingestion and its data-source decision

* *Description*: the source decision is recorded (`DEC-189`: the Yahoo chart through `GetDailyBarsAsync(symbol, from, to)`), and
  a bulk read fills the tracked tickers year by year through the existing connector and the one ingestion path. The read is
  **plan-then-run**: the plan states the request count (one per ticker-year) before anything is spent, a run over its ceiling is
  refused with the count it would have made, and an admitted run reports what every window wrote or why it failed.
* *Acceptance Criteria*: the plan lists one window per tracked ticker per calendar year, the current year ending today, and the
  request count equals the windows; a run over its ceiling is **409** naming the count; an admitted run writes each window
  through `ICanonicalIngestionService` and reports inserted/updated per window; a failed window names its reason and leaves the
  rest intact; the routes are `Opportunity.Read` (plan) and `Opportunity.Update` (run); no test calls a live provider.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `BulkHistoryPlanner` (`src/PIQ.Domain/Analytics/BulkHistory.cs`): one window per ticker-year, oldest first, the year
  span clamped to 10 by default and 15 at the top, and `Describe` stating the cost in one sentence. `BulkHistoryService`
  (`src/PIQ.Application/MarketData/`) plans over the tracked tickers, refuses a run over its ceiling (default **100** requests)
  with the count in the refusal, resolves the market provider through `IConnectorProviderRegistry` (delayed, then real-time), and
  writes every window through `ICanonicalIngestionService` — **no second write path, no provider named by hand**. Routes
  `GET /api/market-data/bulk-history/plan` (`Opportunity.Read`) and `POST /api/market-data/bulk-history`
  (`Opportunity.Update`). **4 unit facts** (two tickers × three years = **6** windows in order; the current year ends today;
  spans clamped to **10** and **15**; no ticker is a plan of nothing with its sentence) and **3 integration facts**: the plan
  answers `requests == windows.Count` with `years=3` and every current-year window ending today; a run with
  `maximumRequests=1` is **409** naming *may make 1*; an admitted run over a **seeded chart payload** writes the window through
  the real ingestion path (rows created, the payload's **2025-01-02 / 300** bar read back from `/bars`) while every other window
  fails with its reason — **no live provider**. Release **0/0**; unit **1090 → 1094**; integration **248 → 251**; smoke **14**;
  image **`piq/webapi:3.4.4`**; no migration (16 / 55).

### `WI-0298` — Carry the current price and quote instant into `MarketStatistics`

* *Description*: the snapshot held no price and no instant because the provider's quote endpoint answers `401` on this host. The
  platform does record daily closes, so the snapshot's price is the **last recorded close with its session** — migration 17 adds
  `Price` and `QuotedAt`, the bar path writes them, and the price never moves backwards on a backfill. The quote endpoint stays a
  named gap; no price is fabricated to fill the column.
* *Acceptance Criteria*: the snapshot carries a price **and** its session, or both are `null`; the newest recorded session wins and
  an older batch does not move the price; a non-positive close is not a price; the detail envelope serves both fields under
  `Opportunity.Read`; the quote endpoint's `401` is named in the item and the decision; no provider call, no fabricated quote.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `MarketStatistics.Price` (`decimal?`, precision declared **explicitly** — `18,4`, the nullable-decimal trap) and
  `QuotedAt` (`DateTimeOffset?`) + **migration 17** (`20261214160101_WAVE52_MarketSnapshotPrice`, **55** tables / **17**
  migrations on both stores). `MarketSnapshotRule` (`src/PIQ.Domain/Analytics/MarketSnapshot.cs`) chooses the newest session with a
  positive close and refuses a point older than or equal to the session already recorded; the ingestion service applies it after a
  bar batch (`ApplySnapshotAsync`), `CopyStatistics` copies a quote payload's price only when it carries one, and the fact
  fingerprint now includes both fields. The detail envelope serves them under `Opportunity.Read` — no new route, no new
  capability. **5 unit facts** (newest wins; an older batch is refused; the same session is not a refresh; a zero/negative close is
  not a price; no bars change nothing) and **1 integration fact**: a **2026-01-05 / 400** close is served with its date, and a
  later backfill of **2025-12-01 / 300** leaves both unchanged. The provider's quote `401` is recorded, not worked around.
  Release **0/0**; unit **1094 → 1099**; integration **251 → 252**; smoke **14**; image **`piq/webapi:3.4.5`**.

### `WI-0299` — Make ingestion consistent across the two stores

* *Description*: the canonical rows are the system of record and the search documents are their projection, but a run only
  recorded what it wrote to the first: an indexing failure surfaced as an exception **after** the canonical commit, and a short
  projection was invisible. This item makes the run account for both stores — a projection that wrote every document is a
  success, one that wrote fewer, or failed, leaves the run `PartiallySucceeded` with the counts and the reason in its detail and
  in the result's warnings — and adds the reconciliation read that serves the runs beside the projection's current count.
* *Acceptance Criteria*: a run's records carry the canonical rows and the search documents it wrote; a short or failed projection
  is `PartiallySucceeded` with the counts and reason, the canonical rows stand, and the caller receives the warning rather than an
  exception; a read serves the recent runs and the projection's current count under `Opportunity.Read`; unknown **404**,
  anonymous **401**; no schema change.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `IngestionProjectionRule` (`src/PIQ.Domain/Analytics/IngestionProjection.cs`) decides the outcome — every document
  written is a success, a short write is `PartiallySucceeded` naming *X of Y document(s)*, a failure names its reason and says the
  canonical rows stand. `CanonicalIngestionService` now indexes inside a guard, computes that outcome, writes it into the run
  (`Outcome`, `Detail`, `SearchDocumentsWritten`), saves it, and returns the warning in `IngestionResult.Warnings` instead of
  throwing after the canonical commit. `IKnowledgeSearchRepository` gained `CountByOpportunityAsync` (the projection's current
  count). `IngestionHistoryService` + `GET /api/connectors/ingestion-runs/{opportunityId}` (`Opportunity.Read`) serve the recent
  runs (provider, dataset, instant, outcome, rows written, documents written, detail) and the projection's current count. **4 unit
  facts** (every document → Succeeded; 2 of 3 → *wrote 2 of 3 document(s) … the two stores disagree*; a failure names its reason
  and the standing rows; no documents is not a partial success) and **2 integration facts**: a bars ingestion records a
  `Succeeded` run with rows written and no documents, the read serving it with a zero projection count; unknown **404**, anonymous
  **401**. Release **0/0**; unit **1099 → 1103**; integration **252 → 254**; smoke **14**; image **`piq/webapi:3.4.6`**; no
  migration (17 / 55).

### `WI-0300` — Give provider payloads their own artifact category

* *Description*: the connectors' raw payloads — the chart, news and company-facts JSON kept for provenance and replay — were filed
  as `Other` (or, for SEC facts, as `Filing`), so a reader browsing the dossier could not tell a payload from a document. This item
  gives them **`ContentArtifactCategory.ProviderPayload`**, filed by the readers themselves, so the category says what the bytes
  are and a second archive consumer can find them by it.
* *Acceptance Criteria*: the category exists and is a valid catalog filter; every raw payload the readers emit is filed under it
  (the chart, the market-news payload, the SEC company-facts payload); no payload is filed as `Other` or `Filing`; the catalog list
  serves it by name; no schema change.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `ContentArtifactCategory.ProviderPayload = 4` (`src/PIQ.Domain/Content/ContentArtifactCategory.cs`) with its
  definition — a payload, not a document. The three readers now emit it (`YahooPayloadReader` chart, `MarketNewsPayloadReaders`
  market news, `SecEdgarPayloadReader` company facts — the last two were `Other`, the SEC one was `Filing`). The catalog's category
  filter parses the enum by name, so `?category=ProviderPayload` is valid without a route change, and the artifact list serves the
  category string. **3 unit facts** (each reader's `RawPayload.Category` is `ProviderPayload`) and **1 integration fact**: after a
  bars ingestion the catalog holds the `yahoo-chart-*` artifact under `ProviderPayload`, no `Other` `yahoo-chart-*` remains, and the
  `category=ProviderPayload` filter answers **200**; the pre-existing ingestion fact that asserted `Other` now asserts the new
  category. Release **0/0**; unit **1103** (assertions added to existing facts); integration **254 → 255**; smoke **14**; image
  **`piq/webapi:3.4.7`**; no migration (17 / 55).

### `WI-0301` — Ingest option chains and dividends

* *Description*: the platform had option analytics (`OptionChainExposure`, `RecordedOptionChain`, `IOptionChainRepository`) but no
  way for a chain to arrive from a provider: the contracts existed only as rows nobody wrote. This item gives the connector layer a
  chain contract, makes Yahoo serve it, and has the Yahoo reader normalize calls and puts into the canonical `OptionContract` — with
  the payload filed as a `ProviderPayload` artifact. Dividends were already carried by the chart reader (`events.dividends` →
  `TradeBar.Dividend`); this item proves that and leaves the write path for `WI-0302`.
* *Acceptance Criteria*: an `IOptionChainProvider` contract with a request (underlying and optional expiry) and a response on the same
  capability router; the Yahoo connector serves `/v7/finance/options/{symbol}` with the expiry when one is named; the reader maps each
  call and put to a contract (identity, type, strike, expiry, bid/ask/last, volume, open interest, implied volatility), skipping a
  contract without an expiry with a warning; a chart dividend rides its session; no provider named by a consumer, no new package.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `IOptionChainProvider` + `OptionChainRequest` (`src/PIQ.Domain/Interfaces/ConnectorProviderInterfaces.cs`,
  `ProviderExchange.cs`); `YahooConnector` implements it (`/v7/finance/options/{symbol}` with `?date=` for a named expiry), declares the
  `option-chain` dataset and registers as the provider in DI; `ProviderDatasets.YahooOptionChain`; `NormalizationOutcome.OptionContracts`;
  `YahooPayloadReader.ReadOptionChain` maps `calls`/`puts` into canonical contracts (a contract without an expiry is skipped with a
  warning) and files the payload as `ProviderPayload`. The chart reader already carried dividends into `TradeBar.Dividend`.
  **3 unit facts**: the connector requests the options endpoint with the expiry and names its dataset; a seeded chain maps two contracts
  with every field (5.1 bid, 1200 volume, 8000 open interest, 0.25 implied volatility, expiry 2026-01-01); a chart dividend rides its
  session (0.24 on 2023-11-16, zero on the session before) — no live provider. Release **0/0**; unit **1103 → 1106**; integration
  **255** (unchanged — the write path is `WI-0302`); smoke **14**; image **`piq/webapi:3.4.8`**; no migration (17 / 55).

### `WI-0302` — An ingestion path for `OptionContracts`

* *Description*: `WI-0301` made a listed chain arrive through the connector contract; this item writes it through the **one
  ingestion path**, so a contract is a canonical fact keyed by the provider's identifier and the exposure read computes over a
  recorded chain instead of a fixture — re-delivering the same contract updates its quotes rather than appending a second row.
* *Acceptance Criteria*: an option contract is a fact draft with the provider's contract identifier as its natural key and its expiry
  as the effective date; the apply step upserts by (opportunity, contract id) and updates every field on a re-delivery; the exposure
  read reports the recorded contracts and open interest; no second write path, no schema change.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `CanonicalIngestionService.BuildDrafts` emits `nameof(OptionContract)` drafts (`symbol|contractId`, effective at the
  expiry, content over every field including the Greeks) and `ApplyAsync` upserts by the shadow `OpportunityId` + `ContractId`, updating
  type, strike, expiry, bid/ask/last, volume, open interest, implied volatility and the five Greeks. **1 integration fact** over the real
  store: a seeded chain ingested through `ICanonicalIngestionService` writes **2** contracts; `IOptionChainRepository` reads them (the
  call at strike 200, expiry 2026-01-01, open interest **8000**); `IOptionExposureService` reports **2** contracts, **15000** total open
  interest, **8000** calls / **7000** puts, and **0** delta exposure because the provider published no Greek — the read does not invent
  one; a re-delivery with a new bid (**5.5**) updates the same two contracts (`CanonicalRowsUpdated >= 1`) and the chain still holds two
  rows. Release **0/0**; unit **1106**; integration **255 → 256**; smoke **14**; image **`piq/webapi:3.4.9`**; no migration (17 / 55).

### `WI-0303` — Record the correlation a matrix needs, on the platform's side of the wire

* *Description*: the register kept this item open, but the need was met in `WAVE-2.4` (`WI-0132`, `DEC-107`): the correlation matrix
  is the platform's arithmetic over recorded daily bars — returns aligned by recorded session, a per-pair evidence fingerprint, an
  absence rather than a zero below 20 aligned returns, and a served `GET /api/analytics/correlation` under `Risk.Execute`. Nothing
  computes it in the browser. This item therefore **pins the trigger** — *a correlation read that must be reproducible* — with a fact
  that the same recorded bars answer the same coefficients and the same fingerprint on every read, and closes the register row with
  the delivery it points at.
* *Acceptance Criteria*: the matrix is computed and served by the platform, never in the client; the same cohort and recorded bars
  answer the same coefficients and the same evidence fingerprint across reads; an absent pair names its shortfall; no new code path,
  no schema change.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `CorrelationMatrixCalculator` (`src/PIQ.Domain/Analytics/CorrelationMatrix.cs`) — simple daily returns per series,
  intersected on `TradingDate`, Pearson to four places, `MinimumCommonReturnSessions = 20`, a SHA-256 fingerprint over the pair and
  every aligned session, no diagonal; `GET /api/analytics/correlation` (`Risk.Execute`) serves it. **1 new integration fact**: the same
  cohort read twice answers identical `EvidenceFingerprint`, members, pairs, coefficients and session counts — the reproducibility the
  trigger names — beside the three facts that already pinned the matrix's shape and absences (`PortfolioRiskRouteTests`). Release
  **0/0**; unit **1106**; integration **256 → 257**; smoke **14**; image **`piq/webapi:3.4.10`**; no migration (17 / 55).

### `WI-0304` — Decide the dispersion floor when the anchor is zero

* *Description*: the scenario range's dispersion is floored at **5% of the absolute anchor**, so an agreeing set of expectations
  still carries a range. A zero anchor makes that percentage floor zero — and the read served a zero-width band with no explanation.
  This item records the decision (`DEC-191`): the floor degenerates, the recorded spread still stands, an all-agreeing set collapses
  onto the anchor, and the read says which side of the floor it fell on.
* *Acceptance Criteria*: a zero anchor never invents a scale; a zero anchor with spread keeps the real dispersion; an all-zero set
  collapses (three equal scenarios, zero-width bands) **and the rationale names it**; a non-zero anchor keeps the 5% floor and names
  it when it applied; no contract, route or schema change; the evidence fingerprint is unchanged by the rationale.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `ExpectationGovernanceCalculator.BuildRationale` appends the zero-anchor sentence — *the 5% floor is zero as well: the
  dispersion is the recorded spread itself, and where every expectation agrees the three scenarios collapse onto the anchor rather
  than a fabricated band* — and **2 unit facts** pin it: an all-zero set (anchor **0**, dispersion **0**, three scenarios at **0** with
  zero-width bands, rationale naming the collapse) and a zero anchor with **−10 / 0 / +10** (dispersion **> 0**, band straddling the
  anchor, the floor degeneration named). `DEC-191` records the decision; no schema, route or client change; the fingerprint still
  digests only facts and the derived anchor/dispersion, so the sentence moves no fingerprint. Release **0/0**; unit **1106 → 1108**;
  integration **257**; smoke **14**; image **`piq/webapi:3.4.11`**.

### Stage 6 (proposed, not decomposed) — the agent runtime (`EPIC-504`)

The programme close's third track is deferred, not dropped: `WI-0305` (the hosted turn loop), `WI-0306` (the drawer's recorded
explanation), `WI-0307` (the per-role turn budget) and `WI-0308` (the capability reconciliation). It is opened as **Stage 6**
when the lead wants a hosted pump, and it inherits `WAVE-5.1`'s hosting answer for the pump and `WAVE-5.2`'s data for anything to
reason about.

---

## 8. Stage 6: The Agent Runtime

*The programme close's third track (`docs/handoff/Programme-Close.md` §5, `EPIC-504`): the agent engine is composed — the model seam
and its deterministic stub, the PIQ-owned bus, the turn executor and its audit row, the eight role contracts and the guardrail — but
nothing drives a role's inbox in the host, so `POST /api/agents/execute` answers `501`. Stage 6 makes it run.*

### WAVE-6.1: The Agent Runtime Wakes (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.1`. Entry item `WI-0305`.
*Focus*: a hosted turn loop, a durable turn identity a reader can follow, a per-role turn budget, and a capability surface reconciled
with the read-only tools — the four decisions `WAVE-2.1` deliberately left to this stage.
*Wave Status*: `IN PROGRESS` (opened 2026-12-14) — `WI-0305` is `DONE`: the loop runs in the host. `WI-0306` … `WI-0308` and the
discovered `WI-0327` follow.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0305` | `P1` | Run the turn loop as a hosted service | `DONE` |
| `WI-0306` | `P2` | Give the agent drawer a recorded explanation to read | `DONE` |
| `WI-0307` | `P2` | Bound how many agent turns a role may run per interval | `DONE` |
| `WI-0308` | `P3` | Reconcile agent capabilities with the read-only tool surface | `DONE` |
| `WI-0327` | `P2` | The execute route publishes a request and awaits its answer (discovered) | `DONE` |

### `WI-0306` — Give the agent drawer a recorded explanation to read

* *Description*: the drawer said, honestly, that no explanation was recorded and that the platform exposed no read of one. This item
  gives the audit seam a **reader** (the answer text included), serves the turns at `GET /api/agents/turns`, and binds the drawer to
  it: a reader opens the drawer and reads the recent turns — role, outcome, model, instant, the explanation itself and its evidence
  fingerprint — or a named absence that says why none is there.
* *Acceptance Criteria*: the record carries the answer text it produced; a read serves the turns newest first under `Agent.Execute`;
  the drawer renders them (role, outcome, duration, model, answer text, evidence) and keeps an honest absence when there are none; the
  client binds and computes nothing; no schema, no package.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `AgentTurnRecord.AnswerText` (the explanation, recorded by the executor on a completed turn);
  `IAgentTurnReader.ReadRecentAsync` (newest first, clamped to 100) implemented by `InMemoryAgentTurnAuditSink` and registered beside
  the writer; `GET /api/agents/turns?take=` (`Agent.Execute`) serving `AgentTurnPage` with the note that the sink is in-process;
  `PiqApiClient.GetAgentTurnsAsync`; the drawer loads once on open and renders the turns — `.piq-agent-turn*` styles use tokens only.
  **2 unit facts** (the reader serves newest first, clamps, and a recorded turn carries a non-empty `AnswerText` — asserted inside the
  end-to-end loop fact) and **2 integration facts** (anonymous **401**; a recorded turn appears with its explanation text and evidence
  fingerprint, with the note saying the sink is in-process). The hosted loop gained an explicit `PIQ:Agents:TurnLoop` gate so a test host
  can enable the engine without the loop competing for the broker's queues (the RabbitMQ facts now pass). Release **0/0**; unit
  **1111 → 1112**; integration **257 → 259**; render **admin 24/179**, **analyst 22/128**; smoke **14**; image
  **`piq/webapi:3.4.13`**; no migration (17 / 55).

### `WI-0307` — Bound how many agent turns a role may run per interval

* *Description*: the hosted loop drained every role at whatever pace the bus delivered. This item bounds a role's turns per interval —
  a fixed window, default **60 turns per 60 seconds**, with per-role allowances that may only tighten it — and refuses a turn whose
  window is spent, recording the refusal with a detail that names the allowance and the window rather than queueing silently.
* *Acceptance Criteria*: a role may spend its allowance and is then refused; the next window admits it again; windows are per-role; a
  role allowance tightens the default and cannot raise it; a window or allowance of zero is refused at configuration time; the refusal is
  recorded as a `Refused` turn with its detail; no package, no schema, no route.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `AgentTurnBudget` (`src/PIQ.AgentEngine/Runtime/AgentTurnBudget.cs`) — fixed per-role window, thread-safe, `AllowanceFor`
  tightening-only, `RefusalDetail` naming role/allowance/window; `AgentOptions.TurnBudgetWindowSeconds` / `TurnBudgetTurns` /
  `RoleTurnBudgets` parsed from `PIQ:Agents:TurnBudget`, with a non-positive window or allowance refused at composition; the executor
  spends the budget after the enabled gate and before the model, recording a **`Refused`** turn with the budget's detail. **5 unit
  facts**: spend-then-refuse (with the detail naming *2 turn(s) per 60 second(s)*); the next window admits; windows are per role; a role
  allowance tightens the default and a zero window/allowance throws; and a spent budget refuses the second turn with its detail while
  the sink holds both rows. Release **0/0**; unit **1112 → 1117**; integration **259**; render **admin 24/179**, **analyst 22/128** (no
  page changed); smoke **14**; image **`piq/webapi:3.4.14`**; no migration (17 / 55).

### `WI-0308` — Reconcile agent capabilities with the read-only tool surface

* *Description*: the eight role contracts declare tool names and the guardrail holds a closed, read-only toolbox; nothing compared the
  two lists, so a contract could name a tool no agent may run and the mismatch would only surface as a refusal at a turn. This item
  reconciles them: a rule that reports every declared-but-unavailable name, and a read that serves each role's surface beside the
  toolbox's, with the verdict.
* *Acceptance Criteria*: the default catalog agrees with the read-only surface (**5** tools, **8** roles, no unavailable name); a
  contract naming a tool the surface does not hold is reported with the union and a note that says the lists must be reconciled; the
  read is served under `Agent.Execute`; no package, no schema, no route beyond the read.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `AgentCapabilitySurface.Reconcile` (`src/PIQ.AgentEngine/Roles/AgentCapabilitySurface.cs`) — per role, its declared
  tools and the ones the surface does not hold, the union, the verdict and a sentence either way; `GET /api/agents/roles`
  (`Agent.Execute`) serving `AgentRolePage`. **2 unit facts**: the default catalog is consistent (every declared tool is in the
  read-only surface, all **8** roles); a surface holding only `read-thesis` reports the other four as unavailable for every declaring
  role, with a note that says the lists must be reconciled. **1 integration fact**: anonymous **401**; as the portfolio manager,
  **8** roles, **5** available tools, no unavailable name, `IsConsistent` true and the read-only note. Release **0/0**; unit
  **1117 → 1119**; integration **259 → 260**; render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image
  **`piq/webapi:3.4.15`**; no migration (17 / 55).

### `WI-0327` — The execute route publishes a request and awaits its answer

* *Description*: discovered while `WI-0305` was built (`DEC-192`). The hosted turn loop drains each role's inbox, but an envelope is
  raised from **one agent role to another**, and the platform has no host identity to raise one from: `POST /api/agents/execute`
  therefore still answers `501`, deliberately, with that reason. This item gives the platform a host identity on the envelope (or a
  contract that lets the route publish as the caller), the correlation it must carry, and the bounded wait for the reply — so a route
  can turn into a run.
* *Acceptance Criteria*: the route publishes a request and returns the recorded turn's answer (or a named timeout/refusal); the
  envelope's sender is a host identity, not another role; authorization is still `Agent.Execute`; no credential and no tool call rides
  the envelope (`DEC-099`); a test proves the round trip without a live model (the deterministic stub).
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `PiqAgentRole.Platform` — the sender a route raises from, with no contract, no tools and no turn (the loop never drains
  it); `POST /api/agents/execute` (`src/PIQ.WebAPI/Endpoints/AgentExecuteEndpoints.cs`) publishes `AgentMessageEnvelope.Request(Platform,
  role, correlation, objective)` and awaits the **recorded turn** by polling `IAgentTurnReader` (a shared reply queue would let one
  caller steal another's answer), bounded by the turn timeout plus five seconds. Every refusal is named: a platform-addressed request
  **400**, the engine or loop switched off **503**, a refused turn (budget) **409** with its detail, a failed turn **502**, an
  unanswered request **504** naming the wait. **2 integration facts** on a host with the engine and loop switched on and the
  **in-process** bus: the route answers a `Completed` turn with the explanation text, and the platform as a role is **400**; the
  security suite's authorization fact now expects the loop-off **503** instead of the retired `501`. Release **0/0**; unit **1119**
  (the loop fact gained *and never the platform*); integration **260 → 262**; render **admin 24/179**, **analyst 22/128** (no page
  changed); smoke **14**; image **`piq/webapi:3.4.16`**; no migration (17 / 55).

### `WI-0305` — Run the turn loop as a hosted service

* *Description*: the bus turn pump (`WI-0122`) is a sequence a host is meant to drive, but nothing drove it: the engine was composed
  and idle. This item adds a **hosted turn loop** that starts one drain per role in the catalog when `PIQ:Agents:Enabled` is on, logs
  its start, survives a failing turn without dying, and stops cleanly on host shutdown. It lives in the **host** (WebAPI), not the
  engine, so the engine keeps no hosting dependency and the composition root stays the only place that decides what runs.
* *Acceptance Criteria*: the loop is registered as a hosted service and covers every role the catalog holds; it no-ops when the engine
  is disabled; a turn that throws is logged and the role's loop restarts after a bounded backoff rather than stopping; shutdown cancels
  every drain; `POST /api/agents/execute` still answers `501` **deliberately**, with a detail that names what now runs and what is still
  missing (a host identity on the envelope, `WI-0327`); no package, no schema.
* *Status*: `DONE` (2026-12-14)
* *Evidence*: `AgentTurnLoopService` (`src/PIQ.WebAPI/Hosting/AgentTurnLoopService.cs`) — one drain per catalog role, enable-gated, a
  failing turn logged and retried with exponential backoff (1 s doubling to 30 s), clean cancellation; registered with
  `AddHostedService` in `Program.cs`; the 501 route's detail now says the loop runs and the route's own dispatch is `WI-0327`. **3 unit
  facts**: the loop covers all **8** catalog roles; a disabled engine's loop completes without touching the bus; and an enabled loop
  **drains a role's inbox, runs the turn and publishes its answer** on the requesting role's reply queue (correlation preserved, text
  non-empty) — the end-to-end proof that a turn actually runs. The hosted container logs the loop draining **8 role(s)**. Release
  **0/0**; unit **1108 → 1111**; integration **257** (the host boots with the loop registered; smoke **14**); image
  **`piq/webapi:3.4.12`**; no migration (17 / 55).

### WAVE-6.2: The Turn History Outlives the Process (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.2`. Entry item `WI-0328`.
*Focus*: `WAVE-6.1` made the agent runtime run, but its turns lived in the process. This wave gives the turn history a **durable home** —
  the search store, per `DEC-045` — so the drawer, the execute route and a reader after a restart all see the same fact.
*Wave Status*: `DONE` (2026-12-15) — `WI-0328` is `DONE`: the search store keeps the turns and the host wires the engine to it.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0328` | `P2` | The durable agent-turn store the engine reads and writes | `DONE` |

### `WI-0328` — The durable agent-turn store the engine reads and writes

* *Description*: the engine's audit sink and reader were the in-process sink, so a restart forgot every turn and the drawer said so. This
  item adds a **durable store over the search store** (`agent_turns`, typed columns, `DEC-194`), a persistence seam that keeps the
  infrastructure out of the engine, an adapter the host registers in place of the in-memory sink, and the DDL in the idempotent init
  script. Nothing in the engine's contracts changed: the reader the drawer and the route already use is the same one.
* *Acceptance Criteria*: a turn written through the sink is read back through a fresh unit of work (the database, not the process); the
  reader serves newest first and clamps the page; the route, the drawer and the loop are unchanged in behaviour; the in-memory sink
  remains the engine's default for a test that constructs it directly; the note and the drawer's absence no longer claim the turns are
  in-process; the schema is applied to every store the platform uses; no package, no EF migration.
* *Status*: `DONE` (2026-12-15)
* *Evidence*: `AgentTurnEntry` (`src/PIQ.Domain/Search`) + `PostgreSqlDbContext.AgentTurns` (typed columns, two indexes, mapped to
  `agent_turns`); `IAgentTurnPersistence` (`PIQ.Domain.Interfaces`) and `PostgreSqlAgentTurnPersistence` (write replaces by identity, read
  orders by the instant, clamps to **100**); `DurableAgentTurnStore` (`src/PIQ.WebAPI/Hosting`) as the singleton adapter the host
  registers in place of the engine's in-memory sink and reader, creating a scope per call; the DDL appended to
  `Persistence/Scripts/init_postgres_tsvector.sql` (idempotent) and applied to the running store — the table exists and answers
  `SELECT count(*)`. **1 integration fact**: a turn written through one unit of work and read through another comes back with its answer
  text (the durability claim, not a memory claim); the two route facts and the RabbitMQ negotiation fact now read through the same
  reader. The route's note and the drawer's absence were rewritten to say the turns are kept in the search store. Release **0/0**; unit
  **1119** (unchanged); integration **262 → 263**; render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image
  **`piq/webapi:3.4.17`**; migration **17** (55 tables on SQL Server — the turn table lives in PostgreSQL, which is scripted, not
  migrated).

### WAVE-6.3: The Applied Weight Contract (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.3`. Entry item `WI-0329`.
*Focus*: a calibration proposal could describe a better weight contract but applying it took a code change. This wave makes the applied contract
a **durable, reviewed record**, read by the composite, so changing what an opportunity score means is an administrative act with an audit
trail rather than a deployment.
*Wave Status*: `DONE` (2026-12-15) — `WI-0329` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0329` | `P2` | The applied MOIF weight contract, recorded and used | `DONE` |

### `WI-0329` — The applied MOIF weight contract, recorded and used

* *Description*: `WAVE-3.2` made the seven weights a versioned, fingerprinted contract (`MoifWeightSet`, `WI-0145`) and let the composite be
  computed under a named set — but nothing stored an applied set, so the platform always scored under `MOIF-W1` and a proposal could only
  be applied by a code change. This item records applied sets (`ScoringWeightProfiles`, **migration 18**), serves them, applies a reviewed
  one under the next version, and has the metrics read the newest.
* *Acceptance Criteria*: an applied set is durable and versioned, the newest active; every later score names the version it used; applying is
  `Administration.Manage`, reading is `Opportunity.Read`; a set that does not form a contract is **400**, a version already on record is
  **409**; the baseline is used with a named reason when nothing is applied; no package beyond the migration.
* *Status*: `DONE` (2026-12-15)
* *Evidence*: `ScoringWeightProfile` (`src/PIQ.Domain/Models`) + its configuration (explicit precision on the seven weights, unique version,
  indexed applied instant) + **migration 18** (`20261215114938_WAVE63_ScoringWeightProfiles`; **56** tables / **18** migrations on both
  stores). `ScoringWeightService`: reads the newest applied set, or the baseline with the reason; applies `MoifWeightSet.NextVersion` after
  `MoifWeightSet.Create` validation, refusing an invalid set (**400**) or a version on record (**409**), recording source, principal, instant
  and note. `OpportunityMetricsService` now computes under the active set, so the composite's rationale names it. Routes
  `GET /api/analytics/scoring-weights` (`Opportunity.Read`) and `POST /api/analytics/scoring-weights/apply` (`Administration.Manage`).
  **3 integration facts**: the read serves the active contract or the baseline with a reason; an administrator applies the next version and a
  fresh scorecard's rationale names it (the row removed afterwards); a portfolio manager is **403** and an invalid set is **400**. Release
  **0/0**; unit **1119**; integration **263 → 266**; render **admin 24/179**, **analyst 22/128** (no page changed); smoke **14**; image
  **`piq/webapi:3.4.18`**.

### WAVE-6.4: The Records Catch Up (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.4`. Entry item `WI-0330`.
*Focus*: two records the register owed — the architecture documents the platform's rationale depends on, and the package decision the programme close
left open. **No code, no schema, no image**: this wave changes what a reader can find, not what the platform does.
*Wave Status*: `DONE` (2026-12-15) — `WI-0330` and `WI-0331` are `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0330` | `P2` | The PIQ 01, 03 and 08 architecture documents | `DONE` |
| `WI-0331` | `P3` | The `ML.NET` package decision | `DONE` |

### `WI-0330` — The PIQ 01, 03 and 08 architecture documents

* *Description*: three of the source papers had no derived architecture document, so a reader had to open a Word file to learn why the platform is
  shaped as it is. This item writes them from the sources and reconciles each with what was actually built: the strategy and its pillars, the
  solution's eight components and layers, and the UI taxonomy and workbench map.
* *Acceptance Criteria*: each document names its source paper, maps every component/pillar/zone to where it lives in the solution and its status,
  names what is **not** built as `PROPOSED` items rather than implying delivery, and duplicates no fact already held by a companion document (the
  styling standard, the canonical model, the backlog).
* *Status*: `DONE` (2026-12-15)
* *Evidence*: `docs/architecture/PIQ-01-Investment-Intelligence-LMP.md` (the five pillars, the lifecycle, MOIF, the six intelligence domains, the AI
  principle, the phase-to-stage mapping, the boundaries, and the discovery/portfolio gaps named); `PIQ-03-Solution-Architecture.md` (the eight
  components mapped to projects and routes with status, the layered solution, the cross-cutting decisions, the three things the paper anticipates and
  the platform has not built); `PIQ-08-UI-Taxonomy-and-Workbench.md` (the dashboard zones and drawer mapped to components, the four workbenches, the
  A–D taxonomy as built, the state/interop rules, the three `PROPOSED` surfaces, and a deliberate divergence from the paper's chart stack recorded
  with its decisions). Each names its source `.docx` and its companions. No code, no schema, no package.

### `WI-0331` — The `ML.NET` package decision

* *Description*: the programme close left the `ML.NET` question open. This item closes it as a **declined** decision with stated reopening criteria,
  rather than leaving an open dependency question in the register.
* *Acceptance Criteria*: the decision is recorded (`DEC-196`) with its rationale and the criteria that would reopen it; no package reference is added;
  the register row carries the verdict; the learning loop's existing homes are named.
* *Status*: `DONE` (2026-12-15)
* *Evidence*: `DEC-196` — not adopted now (no surface needs a learned model; scores are weighted means of recorded evidence; a package adds a
  security/licensing/versioning review with nothing to review it for), with the three reopening criteria stated (a measured surface where the
  arithmetic fails; a change to the non-goal; a package review attached to a surface). `WI-0149` in the register closes as **declined**. No package,
  no code, no schema.

### WAVE-6.5: The Cell Says the Value, Not the Column (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.5`. Entry item `WI-0332`.
*Focus*: several tables rendered each cell as `<column name> <value>` — `Predictability 62` under a header that already said **Predictability** —
  costing the row a word of width for no information. This wave removes the repetition from every table cell, keeps the label where it is genuinely
  the caption (a chip row, a scorecard tile, a gallery), and proves the rule in the render gate.
*Wave Status*: `DONE` (2026-12-15) — `WI-0332` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0332` | `P3` | A table cell carries the value, never its own column name | `DONE` |

### `WI-0332` — A table cell carries the value, never its own column name

* *Description*: `PiqScoreBadge` and `PiqStatusTag` always rendered a label beside their value, so every table that reused them under a named column
  repeated the column name in the cell. This item makes the label **optional**, removes it from every table cell, states the rule in the styling
  standard, and adds a render assertion that no `.piq-badge-label` or `.piq-status-label` appears inside a `.piq-table` cell.
* *Acceptance Criteria*: no table cell repeats its column header; a standalone chip row, scorecard tile or the component gallery keeps its label; an
  `aria-label` stays descriptive; the components render the value alone when no label is given, with a tooltip that still says what it measures; the
  rule is measured in the render gate; no schema, no package.
* *Status*: `DONE` (2026-12-15)
* *Evidence*: `PiqScoreBadge`/`PiqStatusTag` take an optional `Label` and render only the value (and a tooltip) when it is absent; **12** table cells
  across `Dashboard` (2), `Opportunities` (4), `WorkbenchMemory` (1), `WorkbenchRisk` (2) and `WorkbenchScreening` (4) lost their repeated label;
  header chip rows (`piq-detail-tags`, `piq-detail-facts`), the scorecard tile groups and the gallery keep theirs because no header names them. The
  styling standard gains **§10a** with the rule and its exceptions, and the render gate gains the assertion — **admin 24 routes / 180 assertions**,
  **analyst 22 / 129**, both exit 0. Release **0/0**; unit **1119**; integration **266** (unchanged); smoke **14**; image **`piq/webapi:3.4.19`**;
  no migration (18 / 56).

### WAVE-6.6: The Scorecard Is a Look, Not a Sentence (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.6`. Entry item `WI-0333`.
*Focus*: the screening table's last column rendered a text button reading **Read live scorecard** in every row. A row action is a look, not a sentence:
it becomes an eye icon with an accessible name, and the column header drops the word *Live*.
*Wave Status*: `DONE` (2026-12-15) — `WI-0333` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0333` | `P3` | The scorecard column is an icon with an accessible name | `DONE` |

### `WI-0333` — The scorecard column is an icon with an accessible name

* *Description*: the screening grid's last column held a `piq-button` whose text was **Read live scorecard** — a sentence repeated in every row, widening
  the table for a single action. This item replaces it with an **eye icon** (hand-written SVG over the tokens, `DEC-063`) in the one icon-button style,
  keeps the accessible name (*Read the live scorecard for AAPL*), and renames the header to **Scorecard** because *Live* distinguished the read from the
  recorded assessment in prose, not in a column three words wide.
* *Acceptance Criteria*: the cell is an icon-only button with an `aria-label` and a `title` naming the action and the row; the visible cell carries no text;
  the column header says **Scorecard**; the action still reads the scorecard for that row and no other; the render gate asserts the icon-only cell; no
  schema, no package.
* *Status*: `DONE` (2026-12-15)
* *Evidence*: `WorkbenchScreening.razor` — the header is **Scorecard**; the cell is a `.piq-icon-button` with a hand-written eye `svg.piq-icon`, a
  `title`/`aria-label` of *Read the live scorecard for {symbol}*, and `data-action="read-live-scorecard"` for the gate. `.piq-icon` joins the token layer
  (18px, `currentColor`). The render gate gains the assertion — **admin 24 routes / 181 assertions**, **analyst 22 / 130**, both exit 0 — proving the cell
  is an icon with an accessible name and no text. Release **0/0**; unit **1119**; integration **266**; smoke **14**; image **`piq/webapi:3.4.20`**; no
  migration (18 / 56).

### WAVE-6.7: The Ticker Is the Cell (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.7`. Entry item `WI-0334`.
*Focus*: the valuation board's row header printed the ticker and the company name on two lines, so the first column sized itself to the longest company
name. The cell is the ticker; the name is the hover.
*Wave Status*: `DONE` (2026-12-15) — `WI-0334` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0334` | `P3` | The board's row header is the ticker, and the name is its title | `DONE` |

### `WI-0334` — The board's row header is the ticker, and the name is its title

* *Description*: `ValuationBoard.razor` rendered `<a>@row.Symbol</a>` beside `<span class="piq-muted">@row.CompanyName</span>`, making the first column as
  wide as the longest company name and putting two facts in a cell whose header names one. This item keeps the ticker as the cell's text and moves the
  company name to the link's `title` (hover) and `aria-label` (assistive technology).
* *Acceptance Criteria*: the row header's visible text is the ticker alone; the company name is the link's `title`; the link keeps a descriptive
  `aria-label`; no separate name element remains; the render gate asserts it; no schema, no package.
* *Status*: `DONE` (2026-12-15)
* *Evidence*: the board's row header is `<a title="@row.CompanyName" aria-label="SYMBOL — Company" data-role="board-ticker">@row.Symbol</a>` with no
  `piq-muted` name element; the render gate gains the assertion — **admin 24 routes / 182 assertions**, **analyst 22 / 131**, both exit 0 — that the
  cell's text is the ticker (no space), its `title` is non-empty and no name element sits beside it. Release **0/0**; unit **1119**; integration **266**;
  smoke **14**; image **`piq/webapi:3.4.21`**; no migration (18 / 56).

### WAVE-6.8: The Group-Scoped Valuation Pass (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.8`. Entry item `WI-0335`.
*Focus*: a newly tracked ticker showed named absences on the valuation board until its assessment and assumptions existed. This wave adds the pass that
fills them — scoped to the analyst's selected group, or to every tracked ticker when none is selected, and never assessing a ticker whose inputs are
missing.
*Wave Status*: `DONE` (2026-12-15) — `WI-0335` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0335` | `P2` | The group-scoped valuation pass, planned before it runs | `DONE` |

### `WI-0335` — The group-scoped valuation pass, planned before it runs

* *Description*: the board's valuation cells come from recorded assessments and authored assumptions, so a ticker without them shows named absences. This
  item adds a pass that assesses a **scope** — the selected ticker group's membership, or every tracked ticker when no group is named, archived excluded
  unless asked for — after **planning** it: the plan states the scope, each ticker's readiness and the counts before anything is written; the run records
  the MOIF assessment and the valuation assessment for every ready ticker and skips the rest with the reason.
* *Acceptance Criteria*: the scope is a group's membership resolved at run time (or every tracked ticker, archived excluded by default); the plan writes
  nothing and states readiness per ticker; a ticker without assumptions is skipped and named, never assessed from a default; the run reports
  assessed/skipped/failed per ticker; the routes are `Opportunity.Read` (plan) and `Opportunity.Update` (run); unknown group **404**, anonymous **401**;
  the board offers the scope picker and the run control; no schema, no package.
* *Status*: `DONE` (2026-12-15)
* *Evidence*: `ValuationPassService` — resolves the scope (group members via `ITickerGroupService`, or every tracked opportunity with `ArchivedAt == null`
  unless included), reads each ticker's assumptions (`IValuationMethodInputService`) for readiness, and on the run calls the existing
  `IOpportunityMetricsService.AssessAsync` and `IValuationAssessmentService.RecordAsync(…, draft: null, author)`, recording a per-ticker outcome. Routes
  `GET /api/valuation/pass/plan` and `POST /api/valuation/pass` (`src/PIQ.WebAPI/Endpoints/ValuationPassEndpoints.cs`); client contracts and methods; the
  board's **Assess** picker (*All tracked* plus each group) and **Run** control, with the plan/run sentence shown and the board reloaded afterwards. **3
  integration facts**: the plan states its scope and readiness (ready + skipped == targets); the run reports one item per target with
  assessed + skipped + failed == targets and a detail on every item; an unknown group is **404** and anonymous is **401**. **2 render assertions**: the
  board carries the one control and the scope picker. Release **0/0**; unit **1119**; integration **266 → 269**; render **admin 24/184**, **analyst
  22/133**; smoke **14**; image **`piq/webapi:3.4.22`**; no migration (18 / 56).

### WAVE-6.9: The Empty Scope Is Not an Error (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.9`. Entry item `WI-0336`.
*Focus*: the lead pressed **Run** on the valuation board and got `500 Failed to bind parameter "Nullable<Guid> groupId" from ""` — the picker's
*All tracked* option sent an empty `groupId=`, and the platform reported the caller's request as its own fault.
*Wave Status*: `DONE` (2026-12-15) — `WI-0336` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0336` | `P2` | An empty scope means every tracked ticker, and a malformed one is a 400 (discovered) | `DONE` |

### `WI-0336` — An empty scope means every tracked ticker, and a malformed one is a 400

* *Description*: the board's picker binds '' for *All tracked*, the client sent `groupId=`, and minimal-API binding threw
  `BadHttpRequestException` — which the default exception handler turned into **500**. This item fixes the three layers: the client omits an absent
  group, the plan route reads the scope as text and treats empty as *all tracked* (a malformed value is a **400** naming the field), and a
  `BadHttpRequestException` anywhere in the API is answered as **400** instead of **500**.
* *Acceptance Criteria*: `?groupId=` answers the same plan as no parameter (**200**); a malformed value answers **400** with a sentence naming what is
  wrong; the client sends no empty parameter; a binding failure on any route is a **400** with its detail; every other exception still falls through to
  the default handler; no schema, no package.
* *Status*: `DONE` (2026-12-15)
* *Evidence*: `PiqExceptionHandler` (`src/PIQ.WebAPI/Errors/`) registered with `AddExceptionHandler`, answering `400` for
  `BadHttpRequestException` and `false` for everything else; the plan route takes `string? groupId`, treats empty/whitespace as the all-tracked scope
  and refuses a malformed value with *"… is not a ticker group identifier"*; `PiqApiClient.GetValuationPassPlanAsync` omits the parameter when no group
  is selected. **1 integration fact**: `?groupId=&includeArchived=false` → **200**, `?groupId=not-a-guid` → **400** whose body names the field.
  Release **0/0**; unit **1119**; integration **269 → 270**; render **admin 24/184**, **analyst 22/133**; smoke **14**; image
  **`piq/webapi:3.4.23`**; no migration (18 / 56).

### WAVE-6.10: The Pass Tells the Truth (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.10`. Entry item `WI-0337`.
*Focus*: after the empty-scope fix the lead ran the pass again, saw no error, and the board still showed only AAPL. The report — once read — said
`0 assessed, 6 skipped`: the plan had called every ticker *ready* because the readiness check read the projection rather than the authored set, and every
assessment it attempted was refused for having no stated reason. The pass was lying about what it could do.
*Wave Status*: `DONE` (2026-12-15) — `WI-0337` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0337` | `P2` | Readiness is the authored set, and an assessment states its reason (discovered) | `DONE` |

### `WI-0337` — Readiness is the authored set, and an assessment states its reason

* *Description*: two defects made the pass report nothing while claiming five tickers ready. **Readiness** tested the read projection (`inputs is null`)
  rather than the authored set it carries (`inputs.Inputs is null`), so a ticker with bars and no assumptions looked ready. **The recorded assessment**
  passed `draft: null`, and the valuation service refuses a row with no stated rationale — so even the ready ticker was skipped, with the refusal as its
  detail. This item fixes both and pins the agreement between the plan and the run.
* *Acceptance Criteria*: readiness is the authored assumption set; the pass records its assessments with a stated rationale; a ready target's outcome is
  never *skipped* for missing assumptions or an unstated reason; a not-ready target is skipped with its reason; the live report matches the live plan; no
  schema, no package.
* *Status*: `DONE` (2026-12-15)
* *Evidence*: `ValuationPassService` — readiness is `inputs?.Inputs is null ? NoAssumptions : Ready`, and the run records
  `new ValuationAssessmentDraft(PassRationale)` (*"Group-scoped valuation pass: assessed from the recorded assumptions."*). **1 integration fact** asserts
  the plan and the run agree: a ready target's detail never says *no authored assumption set* or *unstated reason*; a not-ready target is `skipped` with
  its reason. The live report after the fix: `AAPL assessed (valuation 201; composite 70.6)`, the other five `skipped — no-assumptions`, `1 assessed,
  5 skipped, 0 failed of 6`. Release **0/0**; unit **1119**; integration **270 → 271**; render **admin 24/184**, **analyst 22/133**; smoke **14**; image
  **`piq/webapi:3.4.24`**; no migration (18 / 56).

### WAVE-6.11: The Reason Is Required (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.11`. Entry item `WI-0338`.
*Focus*: the lead filled the valuation form for AMZN and pressed **Save**, and the platform answered `400` with no visible explanation. The refusal was the
**reason**: every authored version must record why it exists, the form's reason field was empty and unmarked, and the save was attempted anyway.
*Wave Status*: `DONE` (2026-12-15) — `WI-0338` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0338` | `P3` | The reason field says it is required, and an empty one never reaches the API (discovered) | `DONE` |

### `WI-0338` — The reason field says it is required, and an empty one never reaches the API

* *Description*: the assumptions form lets an analyst save a set whose reason is empty; the server refuses it (*"Every version records why it exists: a
  replacement is an opinion someone will be asked about, and an unstated reason cannot be audited."*), and the form said nothing about the field being
  mandatory. This item marks the field **required**, explains it in a placeholder, and refuses the save client-side with the same sentence rather than
  spending a round trip on a 400.
* *Acceptance Criteria*: the reason field is visibly required; an empty reason is refused before the call with a sentence that says why; the server refusal
  remains the authority; no schema, no package.
* *Status*: `DONE` (2026-12-15)
* *Evidence*: `PiqValuationPanel` — the field label carries a `required` marker (`.piq-required`, the caution token) and a placeholder (*"One sentence a
  reviewer can audit"*); `SaveAsync` refuses an empty reason with *"Every version records why it exists: say why this set exists before saving."* before
  any call is made. The server's refusal was verified as the cause (`400`, `errors.reason`); `ReadProblem` already surfaces its `detail`. Release
  **0/0**; unit **1119**; integration **271**; render **admin 24/184**, **analyst 22/133**; smoke **14**; image **`piq/webapi:3.4.25`**; no migration
  (18 / 56).

### WAVE-6.12: The Form Says What It Saves (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.12`. Entry item `WI-0339`.
*Focus*: the lead saved **the thesis** for MSFT and expected the valuation to fill. The workbench page carries two records with two Save buttons — the
thesis and the valuation parameters — and nothing on the page said which one the pass needs. The thesis is not a valuation input; a ticker is ready only
when a set is saved in the valuation panel.
*Wave Status*: `DONE` (2026-12-15) — `WI-0339` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0339` | `P3` | The valuation form says it saves the parameters, separately from the thesis (discovered) | `DONE` |

### `WI-0339` — The valuation form says it saves the parameters, separately from the thesis

* *Description*: two records share one workbench page — the living thesis and the analyst's valuation parameters — each with its own Save. Saving the
  thesis records the statement, confidence and predictability; it is not a valuation input, so the pass still reports *no-assumptions*. This item states
  the difference where a reader is about to press Save, and the read that follows shows the ticker fill once the parameters exist.
* *Acceptance Criteria*: the valuation form states that it records the valuation parameters, that the thesis above is a separate record, and that a ticker
  becomes ready only once a set is saved; the thesis save is unchanged; the pass still refuses a ticker with no set; no schema, no package.
* *Status*: `DONE` (2026-12-15)
* *Evidence*: `PiqValuationPanel` carries a `piq-muted` line (`data-role="valuation-form-scope"`): *"Saving here records the valuation parameters; the
  thesis above is a separate record with its own Save. A ticker is ready for the valuation pass only once a set is saved here."* MSFT was then authored as
  `admin` (version 1, reason naming DCF 60 / peers 20 / dividend 20 because MSFT pays a dividend) and assessed: the board row reads close **439.91**, DCF
  **167.36**, weighted **186.30**, maximum entry **149.04**, required change **−66.12%**. The render gate asserts the scope line exists at most once on
  the board route. Release **0/0**; unit **1119**; integration **271**; render **admin 24/185**, **analyst 22/134**; smoke **14**; image
  **`piq/webapi:3.4.26`**; no migration (18 / 56).

### WAVE-6.13: The Context Is Scaled Once (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.13`. Entry item `WI-0340`.
*Focus*: the lead read the valuation board''s technical context and saw *"50-session distance 593.66%, 200-session distance -4744.27%, 14-session index
83.3179"*. The served numbers were **5.94%**, **-47.44%** and **83.3**: the page multiplied percentages that were already percentages, and printed the
index to four decimals. A context line that reads as absurd is worse than no context line.
*Wave Status*: `DONE` (2026-12-15) — `WI-0340` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0340` | `P2` | The technical context is formatted once, not scaled twice (discovered) | `DONE` |

### `WI-0340` — The technical context is formatted once, not scaled twice

* *Description*: the board's `Percent` helper multiplied by 100 and was applied to the technical distances (already percentages) and to the tier
  allocation (already a percentage). The RSI, a level between 0 and 100, was printed through the four-decimal number formatter. This item applies the
  percentage formatter to the percentage values, keeps the fraction formatter for the margin (a fraction of one), and formats the index to one decimal.
* *Acceptance Criteria*: the technical distances and the tier allocation are shown as served (5.94%, -47.44%, a 25% tranche as 25.00%); the margin (a
  fraction) still shows 20.00%; the RSI shows one decimal; the render gate asserts the formats and a sane magnitude; no schema, no package.
* *Status*: `DONE` (2026-12-15)
* *Evidence*: `ValuationBoard.razor` uses `PercentCell` (value already a percentage) for the 50- and 200-session distances and the tier allocation, keeps
  `Percent` (×100) for the margin fraction, and a new `Index` formatter for the RSI at one decimal. The gate asserts the line's format and magnitude —
  **admin 24 routes / 186 assertions**, **analyst 22 / 135**, both exit 0: AAPL now reads *"50-session distance 5.94%, 200-session distance -47.44%,
  14-session index 83.3"*. Release **0/0**; unit **1119**; integration **271**; smoke **14**; image **`piq/webapi:3.4.27`**; no migration (18 / 56).

### WAVE-6.14: The Provisional Default (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.14`. Entry item `WI-0341`.
*Focus*: the lead asked that a valuation run fill tickers without an authored set with reasonable defaults rather than leaving them uninitialised. This wave
records a **provisional default** — the form's starting values, marked as a default, never mistaken for an analyst's judgement and superseded by the
analyst's own set.
*Wave Status*: `DONE` (2026-12-16) — `WI-0341` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0341` | `P2` | The valuation pass records a marked provisional default when a ticker has no set | `DONE` |

### `WI-0341` — The valuation pass records a marked provisional default when a ticker has no set

* *Description*: a ticker without an assumption set showed named absences on the valuation board; the lead asked the run to fill it with reasonable
  defaults. This item adds `IsPlatformDefault` to the set (**migration 19**), one `PlatformDefaults()` draft made of the form's seeded starting
  values, the pass's default-then-assess path with a reason that says *provisional default, not a recommendation*, a board **default** mark, a panel
  sentence, and the read/absence notes that now describe the exception.
* *Acceptance Criteria*: a ticker with no set gets a marked provisional default on the run and is then assessed; a ticker with any set is never
  overwritten; the analyst's set supersedes the default and the next run's assessment is unmarked; the board and panel say when a default is in use; a
  default draft is a valid `ValuationAssumptionRules` submission; the read and absence notes are true; no package.
* *Status*: `DONE` (2026-12-16)
* *Evidence*: `ValuationAssumptionSet.IsPlatformDefault` + configuration + **migration 19** (`20261216125246_WAVE614_PlatformDefaultAssumptions`;
  **56** tables / **19** migrations on both stores); flag on the set and version models and client contracts; `AuthorAsync(..., isPlatformDefault)`;
  `ValuationPassService.PlatformDefaults()` and the default-then-assess run; plan reports `withSet` / `needDefault`; the board row field
  `IsPlatformDefault` (read from the set the assessment used) with a **default** mark; the panel's provisional-default sentence; read/absence notes
  and `PIQ-09` §3.6 updated. **1 unit fact** (the defaults form a valid draft and the reason says what it is) and **1 integration fact** (a fresh
  ticker in a group is planned as platform-default, run records a provisional default and assesses, the assumption read flags it, the board marks the
  row, an analyst set supersedes it, and the next run clears the mark). Stale role-list tests (Platform enum) and the absence-note assertion were
  reconciled. Release **0/0**; unit **1119 → 1120**; integration **271 → 272**; render **admin 24/186**, **analyst 22/135**; smoke **14**; image
  **`piq/webapi:3.4.28`**; migration **19** (56 tables).

### WAVE-6.15: The Fixtures Are Not Work (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.15`. Entry item `WI-0342`.
*Focus*: the lead saw fixture and unresolved rows (for example `SMOKE-*` and `UNKNOWN`) appear in a valuation pass; they are not securities a reader sees and no
work is required on them. The pass now scopes by the platform's visibility rule and says so in its plan and report.
*Wave Status*: `DONE` (2026-12-16) — `WI-0342` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0342` | `P3` | Hidden fixture and unresolved rows are outside the pass scope, and the report says so (discovered) | `DONE` |

### `WI-0342` — Hidden fixture and unresolved rows are outside the pass scope, and the report says so

* *Description*: the all-tracked scope of the valuation pass read the opportunities table directly, so a fixture row (`SMOKE-*`) and an unresolved
  identity (`UNKNOWN`) were planned, given a provisional default and reported as skipped — work no reader asked for and no security supports. This item
  scopes the pass through `OpportunityVisibility` (the same rule the board and lists use: fixture prefix, no resolved exchange, malformed symbol are
  not shown), states it in the plan and report notes and in the board note, and adds a fact that a fixture and an unresolved row appear in neither
  the scope nor the report and receive no default.
* *Acceptance Criteria*: a ticker the platform does not show is absent from the plan targets and the run items; it receives no default and no
  assessment; the plan, report and board notes say such rows are outside the valuation scope and are not work; a visible ticker in the same store is
  still planned and assessed; no schema, no package.
* *Status*: `DONE` (2026-12-16)
* *Evidence*: `ValuationPassService.ResolveAsync` filters by `OpportunityVisibility.Visible`; `ExcludedNote` is carried by the plan and the report;
  `ValuationBoardService.BoardNote` names the excluded rows. **1 integration fact**: a `SMOKE-*` row and a row whose exchange was cleared are absent
  from the plan and the report, both notes say *outside the valuation scope*, and neither has an assumption set. Release **0/0**; unit **1120**;
  integration **272 → 273**; render **admin 24/186**, **analyst 22/135**; smoke **14**; image **`piq/webapi:3.4.29`**; no migration (19 / 56).

### WAVE-6.16: The Context Is a Look, Not a Line (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.16`. Entry item `WI-0343`.
*Focus*: the board drew a second line under every ticker (`Technical context — 50-session distance … Context, not a signal.`), doubling the table's height. The
sentence moved into an **info icon at the end of the row** — no visible column header — and the line is gone.
*Wave Status*: `DONE` (2026-12-16) — `WI-0343` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0343` | `P3` | The technical context is an info icon at the end of the row, not a line beneath it | `DONE` |

### `WI-0343` — The technical context is an info icon at the end of the row, not a line beneath it

* *Description*: `ValuationBoard.razor` emitted a `tr.piq-board-context` after every ticker carrying the technical sentence. This item removes that line
  from the normal row, adds a narrow last column with a visually hidden header and an ⓘ icon on every row, and carries the sentence as the icon's
  `title` and `aria-label` (focusable for keyboard and touch). The `Review`/`Absence` warning row is kept only when there is a warning or absence to
  show.
* *Acceptance Criteria*: no second line under a row when there is nothing to warn about; a narrow headerless column with an info icon on every row;
  the icon's tooltip and accessible name carry the formatted sentence; the review/absence line stays when present; the render gate asserts the shape;
  no schema, no package.
* *Status*: `DONE` (2026-12-16)
* *Evidence*: `ValuationBoard.razor` — the last column header is a `piq-visually-hidden` *Technical context*; each row ends with `span.piq-info-icon`
  (`tabindex="0"`, `role="img"`, `title`/`aria-label` = `TechnicalSentence(row)`, `data-role="board-technical"`) with a hand-written ⓘ SVG; the
  `tr.piq-board-context` is emitted only for a `Review` or `Absence`; `TechnicalSentence` is the old sentence as one pure string. `.piq-info-icon`
  tokens. The render gate replaces the old line assertions — **admin 24/186**, **analyst 22/135** — asserting no `tr[data-context]`, one icon per row,
  the tooltip formatted as before and equal to the accessible name, and the cell text empty. Release **0/0**; unit **1120**; integration **273**;
  smoke **14**; image **`piq/webapi:3.4.30`**; no migration (19 / 56).

### WAVE-6.17: The Button Sits With Its Control (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.17`. Entry item `WI-0344`.
*Focus*: a button beside a label/input cluster aligned to the vertical centre of the whole field, so *Run* floated between `Assess` and `All tracked`. The
cluster now aligns its children to the bottom, and the button takes the control's height.
*Wave Status*: `DONE` (2026-12-16) — `WI-0344` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0344` | `P3` | A button beside a field aligns with the field's control, not the middle of the field | `DONE` |

### `WI-0344` — A button beside a field aligns with the field's control, not the middle of the field

* *Description*: `.piq-actions` and `.piq-sample-row` centred their children vertically. With a `.piq-field` (label above control) beside a button, the
  button landed halfway up the field and looked displaced. This item makes a cluster that holds a field align to the bottom and gives its button the
  control's minimum height, wherever the cluster is used.
* *Acceptance Criteria*: a button beside a field is bottom-aligned with the control and the same height (within 1.5px); applies to the board's Assess /
  All tracked / Run, the opportunity add form and the form clusters without naming each page; the render gate asserts it; no schema, no package.
* *Status*: `DONE` (2026-12-16)
* *Evidence*: `app.css` — `.piq-actions:has(> .piq-field), .piq-sample-row:has(> .piq-field) { align-items: flex-end; }` and their direct
  `.piq-button` children take `min-height: 1.9rem` (the control's minimum). The rule is also recorded as the styling standard's **§10b**. The render
  gate adds two assertions — the **Run** button bottom-aligned with the scope select and the same height, and the **Add opportunity** button with the
  ticker input: **admin 24/188**, **analyst 22/137**, both exit 0. Release **0/0**; unit **1120**; integration **273**; smoke **14**; image
  **`piq/webapi:3.4.31`**; no migration (19 / 56).

### WAVE-6.18: The Cell Says the Workbench, Not the Column (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.18`. Entry item `WI-0345`.
*Focus*: the opportunities list's **Workbench** column printed **Thesis workbench** in every cell — the column's own name again. The cell now says **Thesis**.
*Wave Status*: `DONE` (2026-12-16) — `WI-0345` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0345` | `P3` | The Workbench column's cell says Thesis, not the column name again | `DONE` |

### `WI-0345` — The Workbench column's cell says Thesis, not the column name again

* *Description*: under the heading **Workbench** the cell rendered the link text **Thesis workbench**, repeating the column's name. This item shortens the
  cell to **Thesis** — the same rule as `WI-0332` (the header names the thing, the cell carries the value) — and pins it in the render gate.
* *Acceptance Criteria*: the Workbench column's cells read **Thesis**; the link still opens that ticker's thesis workbench; the render gate asserts it;
  no schema, no package.
* *Status*: `DONE` (2026-12-16)
* *Evidence*: `Opportunities.razor` — the table cell's link text is `Thesis`; the separate *Thesis workbench* buttons elsewhere (dashboard, thesis map,
  risk workbench) are unchanged because they are standalone controls, not a column's cell. The render gate asserts every `.piq-table` link to
  `workbench/thesis` reads exactly **Thesis** — **admin 24/189**, **analyst 22/138**, both exit 0. Release **0/0**; unit **1120**; integration **273**;
  smoke **14**; image **`piq/webapi:3.4.32`**; no migration (19 / 56).

### WAVE-6.19: The New Ticker Is Recorded (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.19`. Entry item `WI-0346`.
*Focus*: adding a new ticker (MCD) answered **422** — *"Yahoo Finance answered for MCD, but nothing it returned could be recorded"* — after it had in fact created the opportunity.
The first write of the identity was hidden by pre-filling it on a new row; the ingestion now lets the identity draft record it and counts the change.
*Wave Status*: `DONE` (2026-12-16) — `WI-0346` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0346` | `P1` | Onboarding a new ticker counts the identity it writes, so a first add is not refused after it is created | `DONE` |

### `WI-0346` — Onboarding a new ticker counts the identity it writes, so a first add is not refused after it is created

* *Description*: `POST /api/opportunities` reads the ticker profile, ingests it, then refuses only when the ingestion wrote **zero** canonical
  rows. `ResolveOpportunityAsync` created a new opportunity already carrying the profile's identity, so the identity draft that followed merged
  identical values and counted nothing (`CanonicalRowsInserted == 0 && CanonicalRowsUpdated == 0`): the route answered 422 after it had created the
  opportunity and catalogued the payload, and never read the 90-day series. The new opportunity is now created with its symbol only and the identity
  draft writes the company, exchange, sector and rest, which the ingestion counts as an update.
* *Acceptance Criteria*: a profile payload for an unrecorded symbol creates the opportunity and the identity fields and reports at least one canonical
  row written; onboarding continues to the series step; an ingestion that writes nothing still reports zero; existing ingestion counts are unchanged;
  no schema, no package.
* *Status*: `DONE` (2026-12-16)
* *Evidence*: `CanonicalIngestionService.ResolveOpportunityAsync` creates `Identity = { Symbol, IsActive }` only; the identity draft's
  `MergeIdentity` records the profile. **1 integration fact** (`IngestingAProfileForANewSymbolCountsTheNewOpportunityAsRecorded`): a profile for a new
  symbol reports `CanonicalRowsInserted + CanonicalRowsUpdated >= 1` and the opportunity is stored. The existing ingestion facts (inserted/updated
  counts, re-delivery writes nothing) still pass. Release **0/0**; unit **1120**; integration **273 → 274**; render **admin 24/189**,
  **analyst 22/138**; smoke **14**; image **`piq/webapi:3.4.33`**; no migration (19 / 56).
* *Residual (recorded, not hidden)*: the failed live attempt left `MCD` (id `5c46eba0-4b5d-457c-be54-0b0d7bbffd9b`) created with its identity and
  **zero bars**; a retry now answers *already tracked*, and `POST /api/opportunities/{id}/backfill` is refused by the provider's monthly refresh budget
  (100 calls; 544 recorded; renews 2027-01-01). Completing MCD needs the incomplete row removed (destructive — awaiting the lead's sign-off) so the
  fixed onboarding can add it again.

### WAVE-6.20: The First Add Is All-or-Nothing (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.20`. Entry item `WI-0347`.
*Focus*: after the MCD add failed, the lead asked that the failure be clearly stated as an **error**, that the incomplete row be cleaned up, and that a retry
never find a half-recorded ticker. Onboarding is now all-or-nothing and a provider failure after it answered is a **502 error**.
*Decision*: `DEC-199`.
*Wave Status*: `DONE` (2026-12-16) — `WI-0347` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0347` | `P1` | Onboarding a ticker is all-or-nothing; a provider failure is an error and the MCD row is cleaned up | `DONE` |

### `WI-0347` — Onboarding a ticker is all-or-nothing; a provider failure is an error and the MCD row is cleaned up

* *Description*: the add path wrote the identity, then treated a series failure as a success note — and the earlier counting bug answered 422 after
  creating the row — leaving a ticker with an identity and no session. This item reads both provider answers before writing anything, rolls back the new
  opportunity (canonical row, search projection, artifacts) when the profile, series or session cannot be recorded, reports a provider failure as **502
  *"The ticker was not added"*** (an error in the client's diagnostics, not a warning), and removes the incomplete MCD row from the hosted store.
* *Acceptance Criteria*: a first add with a profile and a series is created with its sessions; a series that cannot be read or recorded leaves **no**
  opportunity and answers an error whose detail says the ticker was not added and nothing was kept; the MCD row and its failed run are gone; no schema,
  no package.
* *Status*: `DONE` (2026-12-16)
* *Evidence*: `OpportunityOnboardingService` reads `GetSecurityIdentityAsync` and `GetDailyBarsAsync` before any write, discards on any failure
  (`DiscardNewOpportunityAsync` — opportunity, search projection, artifacts) and returns `OnboardingOutcome.NotRecorded`; the endpoint maps it to **502**
  with title *"The ticker was not added"*; `ICanonicalIngestionService.DiscardNewOpportunityAsync` added and the three test fakes updated. **2 integration
  facts** (`OpportunityOnboardingServiceTests`): a profile plus one-session series creates the ticker with **1** bar and the identity fields; a series
  whose ingestion throws after the identity is written leaves **no** opportunity and returns `NotRecorded` with *"was not added"* / *"Nothing was kept"*.
  MCD cleanup: its opportunity (identity, profile, thesis), the failed run and its ingestion record were deleted; the symbol is unrecorded again.
  Release **0/0**; unit **1120**; integration **274 → 276**; render **admin 24/189**, **analyst 22/138**; smoke **14**; image **`piq/webapi:3.4.34`**;
  no migration (19 / 56).

### WAVE-6.21: The Rollback Leaves a Trace (`EPIC-504`)

*Session Context*: `Session: Stage-6-Wave-6.21`. Entry item `WI-0348`.
*Focus*: the lead asked that a failed add's diagnostics show the rollback actions, not only the failure reason. The refusal now names what was rolled back, and
where nothing had been written it says no rollback was needed.
*Decision*: `DEC-200`.
*Wave Status*: `DONE` (2026-12-16) — `WI-0348` is `DONE`.

| WI | Priority | Title | Status |
| :--- | :--- | :--- | :--- |
| `WI-0348` | `P3` | The onboarding refusal carries the rollback trace in its diagnostics detail | `DONE` |

### `WI-0348` — The onboarding refusal carries the rollback trace in its diagnostics detail

* *Description*: the rollback from `DEC-199` was logged only on the server. This item makes `DiscardNewOpportunityAsync` return what it removed
  (`IngestionRollback`) and the onboarding error detail carry a **`Rolled back: …`** sentence — new opportunity and identity removed, search documents and
  artifacts removed, branches retained or purge problem; no row written says *no rollback was needed*; a failed rollback says so.
* *Acceptance Criteria*: a failed add's `detail` names the reason and the rollback action/counts; the server log records the same counts; the failure fact
  asserts the trace; no schema, no package.
* *Status*: `DONE` (2026-12-16)
* *Evidence*: `ICanonicalIngestionService.DiscardNewOpportunityAsync` returns `IngestionRollback`; `CanonicalIngestionService` fills the counts and logs
  them; `OpportunityOnboardingService` composes `Rolled back: the new opportunity {id} and its identity were removed; N search document(s) and M artifact(s)
  were removed; … no ticker was kept` into the error detail. The failed-series integration fact now asserts *"Rolled back:"*, *"and its identity were
  removed"* and *"no ticker was kept"*. Release **0/0**; unit **1120**; integration **276**; render **admin 24/189**, **analyst 22/138**; smoke **14**;
  image **`piq/webapi:3.4.35`**; no migration (19 / 56).
