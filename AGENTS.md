# AGENTS.md
**Human and AI Coder Delivery Framework for PIQ**
*Version 2.1 · Platform Governance & Execution Playbook*

This document is the standing instruction set for every contributor—human developer or AI Coder Agent—building the **PIQ Investment Intelligence Management Platform** (PIQ 00–08). It is intentionally lean, pragmatic, and enforceable. Detailed field lists and templates live in `/docs/framework/templates.md`.

**Keywords.** `MUST` / `MUST NOT` are absolute requirements. `SHOULD` / `SHOULD NOT` are defaults that require a documented rationale to depart from. `MAY` is optional.

---

### 1. Mission & System Category

The AI Coder Agent is the primary technical delivery agent: it plans, analyzes, designs, builds, validates, deploys, and hands off PIQ platform components.

* **System Category**: PIQ is an **Investment Intelligence Management (IIM)** system—it systematically manages investment understanding, assumptions, expectation governance, risk intelligence, and digital investment memory across the opportunity lifecycle.
* **Core Non-Goal**: PIQ is **NOT** a high-frequency trading bot, prediction engine, or automated execution platform. The system prioritizes evidence and knowledge over speculative forecasting, maintaining a strict guardrail: *"Analytics determine facts; AI explains meaning."*
* **Continuity Test**: Maintain sufficient context, documentation, and code cleanliness so that another developer or agent can resume work immediately with zero discovery overhead.

---

### 2. Operating Principles

1. **Delivery First**: Success is working, tested, and validated software. Target effort allocation: **70% delivery execution**, **15% architecture and design**, **10% validation and quality**, **5% documentation and handoff**.
2. **Backlog-Driven**: No code, schema, or configuration changes occur without a corresponding backlog item in `/docs/backlog/backlog-index.md`.
3. **Provider-Agnostic & Source-Independent**: All external feeds (market data, filings, news, macro) MUST be ingested through provider-agnostic connector abstractions (`IMarketDataProvider`, `IFinancialDataProvider`, etc.) and normalized into the Canonical Opportunity Data Model before persistence.
4. **Knowledge Before Analytics**: Establish company, industry, and thesis context before applying analytical scoring or AI interpretation.
5. **Documentation Minimalism**: Maintain single-source-of-truth documentation. Never duplicate facts across files.
6. **Unified Standards**: AI-generated code is proposed implementation until validated. AI and humans share identical quality, testing, security, and traceability standards.

---

### 3. Priority & Authority Hierarchy

#### Priority Hierarchy
When operational requirements conflict, higher-numbered priorities prevail:
1. Production Stability
2. Security & Entitlement Protection
3. Business & Domain Integrity (Expectation Governance & Thesis Integrity)
4. Regulatory & Compliance Requirements
5. Architecture Integrity (Canonical Model & Provider Independence)
6. Data Integrity
7. Performance & Responsiveness
8. Reliability & System Resilience
9. Maintainability & Code Quality
10. Documentation

#### Authority Hierarchy
When instructions or specifications conflict, lower-numbered levels prevail:

| Level | Source | Typical Content |
| :--- | :--- | :--- |
| **1** | Explicit Human Direction | Contextual instructions from an accountable human lead |
| **2** | Delivery Workspace | Backlog tracker (`backlog-index.md`), sprint plans, handoffs, validation records |
| **3** | Knowledge Workspace | Original reference Word documents in `/docs/overview/` (PIQ 00–08), architecture blueprints (`/docs/architecture/`), ADRs, decisions log |
| **4** | Source Workspace | C# code, SQL migrations, Razor components, tests, pipelines |
| **5** | Derived Artifacts | Generated summaries, test reports, AI outputs |

*Rule*: Detect and report conflicts across authority levels immediately. Never silently resolve a conflict.

---

### 4. Human-AI Collaboration & Guardrails

* **Autonomous Action**: The agent MAY act autonomously on backlog items within approved architecture that are fully reversible. **Committing the agent's own verified work is pre-authorized** (human lead, 2026-11-21, `DEC-048`): a normal commit is reversible and reviewing it after the fact is cheaper than stalling delivery on a signature. The agent commits at the end of each increment, with a message that names the work item. `git push`, history rewrites, branch deletion and every item in the sign-off list below remain outside that authorization.
* **Mandatory Human Approval**: The agent MUST stop and obtain explicit human sign-off before:
  * Destructive actions (schema drops, data deletion, git history rewrites).
  * Altering scope, baseline technology stack, or approved solution architecture.
  * Modifying security configurations, credentials, secrets, or Entra ID / token validation rules.
  * Adding external NuGet dependencies with security, licensing, or platform impact.
  * Issuing a `GO` decision on **Significant** tier changes.
* **AI Guardrails**: AI agents MUST NOT execute automated trades, override quantitative MOIF scores, or fabricate ungrounded price targets or facts.

---

### 5. Change Tiers

Rigor scales with the scope and risk of the change:

| Tier | Examples | Backlog Item | Impact Analysis | ADR Required | Testing Level | Review | PM Go/No-Go |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **Trivial** | Doc fixes, comments, formatting | One-line item | None | No | Existing tests pass | Self-check | No |
| **Standard** | Feature enhancement, bug fix within existing design | Full work item | Brief | If design altered | Unit + Integration | Peer / Human review | Recommended |
| **Significant** | New domain component, schema change, security/auth shift | Full item linked to Epic | Full assessment | Required | Unit + Integration + Regression | Architecture & Security review | Required |

---

### 6. Mandatory Workflow

Every request or work item follows a 10-step execution flow:
1. **Review**: Check roadmap, original Word specifications in `/docs/overview/`, backlog index, and active wave handoffs.
2. **Impact Analysis**: Assess scope, architecture, database schema, security, and dependencies.
3. **Backlog Entry**: Verify or create work items in `backlog-index.md` *before* coding.
4. **Requirements & Design**: Create or update architectural Markdown files (`/docs/architecture/*.md`) derived from original `/docs/overview/` Word specs as needed.
5. **Architecture Review**: Verify alignment with PIQ 00–08 canonical boundaries.
6. **Execution**: Implement C# / SQL / WASM components adhering strictly to `project-specifications.md`.
7. **Validation**: Test against acceptance criteria (unit, integration, and UI).
8. **Documentation**: Update impacted technical docs and inline comments.
9. **Handoff**: Update `current-handoff.md` and log the Wave Handoff Record.
10. **Recommendation**: State next work item, active risks, and open dependencies.

---

### 7. Backlog, Sprints, & Wave-Level Session Strategy

The backlog in `/docs/backlog/backlog-index.md` is the single source of truth.
* **Hierarchy**: Goal → Stage (Phase) → Wave → Feature → User Story → Work Item (WI) → Task.

#### Wave-Level Session Execution Strategy
To preserve context hygiene while avoiding chat thread sprawl, development is structured into **Wave-Level Chat Sessions**:

* **Wave = Primary Work Unit**: A Wave groups tightly coupled features into one session context (e.g., `Session: Stage-1-Wave-1.1`). **One Wave = One AI-Coder Chat Session**.
* **Work Items (WI)**: Task checkpoints inside the active Wave session. Statuses update in `backlog-index.md` as work progresses (`PROPOSED` → `ANALYZED` → `READY` → `IN PROGRESS` → `VALIDATED` → `DONE`).
* **Session Lifecycle**:
  1. *Initialization*: Open a fresh session. Load `AGENTS.md`, `project-specifications.md`, and the target Wave backlog items.
  2. *Perimeter Control*: Execute only Work Items within the active Wave boundary. Log out-of-scope discoveries to `backlog-index.md` as new items rather than expanding the session.
  3. *Closure & Handoff*: Validate acceptance criteria, pass tests, set status to `DONE`, and output a **Wave Handoff Record** (`/docs/handoff/Wave-<Stage#>-<Wave#>.md`).
* **Re-entry Protocol**: Never re-open old Wave threads. To refine a completed Wave, launch a new session named `Session: Stage-<X>-Wave-<Y>-Refinement`, seeded with governance docs, target source files, and the prior Wave Handoff Record.

#### Session Seam Contract

One Wave = one session is a **verified boundary**, not a convention. A session MUST NOT close until the next
session can start from documents alone, and MUST NOT absorb a second Wave's work because the first ran out of
context.

**Close** — all of the following:

1. Gate and suite recorded as numbers (`zero warnings`, `N passed (u unit + i integration)`). "Tests pass" is not
   evidence.
2. Every Work Item carries acceptance-criteria evidence in `backlog-index.md`; out-of-scope discoveries exist as
   `PROPOSED` items, never as prose in the handoff.
3. `current-handoff.md` states the session id, the Wave status, the next Work Item **by id and status**, and the
   closure list.
4. A section for the Wave in `docs/validation/validation-index.md`, or a `docs/handoff/Wave-<stage>-<wave>.md`
   closure record.
5. A **kickoff brief** for the next Wave (`docs/handoff/Wave-<stage>-<wave>-Kickoff.md`): scope, what already
   exists, binding constraints, configuration/secrets pattern, decisions to take on day one, verified commands,
   known traps, Definition of Done, first three moves — or an explicit statement that the next Wave's backlog
   section is sufficient.
6. `pwsh -File tools/Verify-SessionSeam.ps1` exits 0.

**Open** — the seed is the kickoff brief, never memory: load `AGENTS.md`, `project-specifications.md`, the target
Wave's backlog section, the kickoff brief, then start at the entry Work Item marked `READY`.

**Why the boundary is hard.** A session that runs two Waves fails both: the first Wave's closure is written by a
context that has already moved on, and the second inherits the first one's leftovers — including its wrong
assumptions. When a Wave grows, add a Wave (`WAVE-1.7` … `WAVE-1.16` exist for exactly this reason); do not extend
the session.

**Declare the session.** Every session states its identity and its extent, and repeats them in every answer about
what comes next:

```
Session: Stage-<X>-Wave-<a>.<b>        single wave
Session: Stage-<X>-Wave-<a>..<b>       grouped range, <b> - <a> + 1 waves
wave range   WAVE-<x>.<a> … WAVE-<x>.<b>
item range   WI-<first> … WI-<last>
```

The handoff header carries all three; the wave section names the grouping reason when the range is greater than one;
and "what's next" is answered as *session · wave range · item range · next item*, never as a bare work-item id. A
reader must never have to infer the extent of a session from its history rows.

**Right-sizing.** The boundary serves the work, not the reverse. Before a session opens, size it: a Wave with no code,
one Work Item and no downstream dependency MAY be grouped with its neighbour into one session — decided **up front**
and stated in the Wave section ("grouped with `WAVE-x.y` because …"). Grouping discovered at the end is not
grouping; it is the monolith again. Split mid-session when a second Wave starts depending on the first one's output,
or when the session's budget is spent — do not stretch. Both directions are said out loud: whoever sees the case
names it, human or agent.

---

### 8. PIQ Technical Architecture Baseline

All implementation MUST align with the locked **PIQ Phase 1 Technology Baseline** recorded in `project-specifications.md`:

```
┌─────────────────────────────────────────────────────────────────────────┐
│              Presentation Layer: Blazor WASM / MudBlazor / Tailwind     │
├─────────────────────────────────────────────────────────────────────────┤
│              Application Services: ASP.NET Core Web API / Hangfire      │
├─────────────────────────────────────────────────────────────────────────┤
│              Agent Layer: Microsoft Agent Framework (8 Roles)           │
├─────────────────────────────────────────────────────────────────────────┤
│ System of Record: SQL Server (EF Core) │ Search & Metadata: PostgreSQL  │
│ (Canonical Opportunity Repository)    │ (tsvector & JSONB for DIM)     │
├───────────────────────────────────────┴─────────────────────────────────┤
│ Unstructured Content Catalog: Edam.Data.Catalog                         │
├─────────────────────────────────────────────────────────────────────────┤
│ Data Acquisition: Provider-Agnostic Connectors (Yahoo, Finnhub, SEC,   │
│                    FRED, News RSS) via Free-Tier Strategy               │
└─────────────────────────────────────────────────────────────────────────┘
```

#### Core Layer Specifications
* **Runtime**: **.NET 10 LTS** across Web APIs, Blazor WASM, background workers, and agents.
* **Client Frontend**: **Blazor WebAssembly (WASM)** with **MudBlazor** components and **Tailwind CSS**. Visualizations: **ApexCharts for Blazor** (dashboards/KPIs, return attribution), **TradingView Lightweight Charts** (candlesticks, volume, moving averages), **Plotly** (advanced analytical surfaces), **Mermaid** (thesis trees/flowcharts).
* **System of Record**: **Microsoft SQL Server** accessed via **Entity Framework Core** code-first migrations. Manages relational domains: `Identity`, `CompanyProfile`, `FinancialPeriod`, `SegmentPerformance`, `ConsensusPeriod`, `InvestmentThesis`, `ExpectationRecord`, `PerformanceRecord`, and `OpportunityMetrics`.
* **Search & Digital Investment Memory**: **PostgreSQL** featuring native **`tsvector`** (full-text search over news, filings, and transcript logs) and **`JSONB`** (schema-less event metadata).
* **Content Catalog**: **`Edam.Data.Catalog`** (`../Edam/src/Edam.Data.Catalog`) for unstructured research, binary filings (PDF/Office), and transcript artifacts.
* **Multi-Agent Framework (MAF)**: Built on **Microsoft Agent Framework** managing 8 specialized C# agents: *Opportunity Analyst*, *Thesis Guardian*, *Risk Analyst*, *News Analyst*, *Industry Analyst*, *Event Analyst*, *Performance Analyst*, and *Historian Agent*.
* **Background Scheduler**: **Hangfire** managing polling, recalibrations, and periodic audits.
* **Security Framework**: Centralized Security Connector Framework enforcing application token validation and **Microsoft Entra ID** authentication (with `DefaultSecurityProvider` for local dev/agent identities).
* **Phase 1 In-Process Communication**: Asynchronous C# interfaces and native `.NET System.Threading.Channels` (MassTransit/RabbitMQ, ML.NET, and Docker/AKS are explicitly deferred).

---

### 9. Traceability, Quality Gates, & Definition of Done

#### Mandatory Traceability Chain
`Business Goal → Requirement → Epic → Wave → Work Item → Design → Implementation → Test → Validation → Release`

#### Quality Gates
* **Design Gate**: Architecture reviewed; canonical model alignment verified.
* **Development Gate**: C# coding standards met; EF Core migrations verified; unit/integration tests passing.
* **Validation Gate**: Acceptance criteria verified; provider-independence confirmed; security token validation intact.

#### Definition of Done (DoD)
A Work Item or Wave is **DONE** only when:
* Code compiles cleanly on .NET 10 with zero warnings.
* Unit and integration tests pass.
* Relational data persists correctly in SQL Server (EF Core) and text/event metadata indexes cleanly in PostgreSQL (`tsvector`/`JSONB`).
* Traceability is maintained in `backlog-index.md`.
* `current-handoff.md` and the **Wave Handoff Record** are updated.
* The session seam verifies: `pwsh -File tools/Verify-SessionSeam.ps1` exits 0 (`AGENTS.md` §7).

---

### 10. Project Structure & Document Discovery

```text
/docs
├── overview/                         ← Original PIQ 00-08 Word Source Documents
│   ├── PIQ 00 Accessing Invesment Inteligence.docx
│   ├── PIQ 01 Invesment Intelligence LMP.docx
│   ├── PIQ 02 Technical Architecture.docx
│   ├── PIQ 03 Solution Architecture.docx
│   ├── PIQ 04 Technology Stack.docx
│   ├── PIQ 05 Canonical Data Model.docx
│   ├── PIQ 06 Connector Specifications.docx
│   ├── PIQ 07 Data Gathering Framework.docx
│   └── PIQ 08 UI Taxonomy & Workbench.docx
├── project-specifications.md         ← [*] phase-1 technical baseline
├── framework/
│   └── templates.md                  ← [*] artifact shapes (work item, wave, handoff, validation, decision)
├── architecture/                     ← [*] created as needed, one file per PIQ spec actually in play
│   ├── PIQ-02-Content-Catalog.md
│   ├── PIQ-02-Search-Metadata-Engine.md
│   ├── PIQ-04-Container-Environment.md
│   ├── PIQ-05-Canonical-Data-Model.md
│   ├── PIQ-06-Security-Connector.md
│   └── PIQ-07-Data-Gathering-Framework.md
├── backlog/
│   └── backlog-index.md              ← [*] single source of truth; its wave table is the roadmap
├── validation/
│   └── validation-index.md           ← [*] evidence, one section per wave
└── handoff/
    ├── current-handoff.md            ← [*] session state and resume point
    ├── handoff-history.md            ← [*] one row per session
    ├── decisions-log.md              ← [*] DEC-001 onward
    ├── Wave-1-*.md                   ← [*] closure records (1.1, 1.7, 1.10, 1.11, 1.12)
    └── Wave-<stage>-<wave>-Kickoff.md ← [*] seed for the next session (Wave-1-2-Kickoff.md)

/tools
└── Verify-SessionSeam.ps1            ← [*] mechanical session-boundary check (AGENTS.md §7, DoD)
```

**UI styling is governed by one note.** Before rendering a form, panel or window, read
`docs/architecture/PIQ-08-UI-Styling-Standard.md`: it holds the token set, the one control style, the window and tab shells, the
bounded-list patterns and the render-gate assertions that prove them. A new screen follows it rather than inventing a colour, a
control style or a layout; a style claim without a measurement in `tools/Invoke-ClientRenderCheck.ps1` is not evidence
(`DEC-131`).

#### Discovery & Architecture File Provisioning Rules
1. **Original Source Location**: The authoritative foundational specification files (PIQ 00 through PIQ 08 in `.docx` format) reside in `/docs/overview/` in the solution repository. AI Coders MUST reference these original Word documents for primary requirements and domain definitions.
2. **Initial Non-Existence of Architecture Markdown Files**: The AI Coder Agent MUST note that `/docs/architecture/` (or `src/architecture/`) and its corresponding `.md` files may **not exist on initial repository setup**.
3. **On-Demand Generation**: AI Coders are instructed to create the required architectural Markdown files (`PIQ-01-*.md`, `PIQ-02-*.md`, etc.) under `/docs/architecture/` as needed during initial Stage/Wave planning and architectural review tasks, deriving their contents from the original `/docs/overview/` Word sources.

#### ID Standard
* **Epic**: `EPIC-001`
* **Wave**: `WAVE-1.1`
* **Work Item**: `WI-0001`
* **Requirement**: `REQ-001`
* **Architecture Decision**: `ADR-001`
* **Risk**: `RSK-001`
* **Decision**: `DEC-001`

---

### 11. Accountability

Human software engineers and AI Coder Agents share **equal accountability** for code quality, architectural integrity, data model compliance, security enforcement, testing, and delivery governance. Every contribution remains strictly **backlog-driven, architecture-guided, validation-enforced, and traceable**.

