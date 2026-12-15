# PIQ 03 — Solution Architecture

**Status**: derived from `docs/overview/PIQ 03 Solution Architecture.docx` and reconciled with the code · **Owner**: architecture · **Companions**:
`PIQ-01-Investment-Intelligence-LMP.md`, `PIQ-02-Search-Metadata-Engine.md`, `PIQ-02-Content-Catalog.md`, `PIQ-04-Container-Environment.md`,
`PIQ-05-Canonical-Data-Model.md`, `PIQ-06-Security-Connector.md`, `PIQ-07-Data-Gathering-Framework.md`

## The blueprint, and where each layer actually is

The paper's stack is eight solution components under one rule: *analytics determine facts; AI explains meaning*. The table maps each component to
the code that carries it, so a reader can move from the paper to the solution without guessing.

| Component (paper) | Where it lives in this solution | Status |
| :--- | :--- | :--- |
| 1. Ingestion and data normalization | `PIQ.Infrastructure/Connectors` — provider-agnostic contracts, the Yahoo/Finnhub/SEC/FRED/RSS connectors, the normalizers, and the single canonical write path (`ICanonicalIngestionService`) | delivered; bulk EOD and option chains in Stages 5–6 |
| 2. Canonical opportunity repository and item framework | `PIQ.Domain/Models` (`OpportunityItem`, `Identity`, `CompanyProfile`, `FinancialPeriod`, …) over `PIQ.Infrastructure/Persistence` (SQL Server, EF Core migrations) | delivered |
| 3. Industry and macro intelligence | the industry profile and event reads, the FRED macro connector, the sector-concentration read | delivered in part: the reads exist; a curated industry intelligence model is not built |
| 4. Investment thesis management | `InvestmentThesis`, the assumption and expectation records, the health assessment, the thesis editor | delivered |
| 5. Event intelligence | `CorporateEvent`, `IndustryEvent`, the event-metadata projection (PostgreSQL `jsonb`), the recalibration reads | delivered; the event-to-expectation **link** is still `PROPOSED` (`WI-0321`) |
| 6. Multi-factor analytics and expectation governance | `PIQ.Domain/Analytics` — MOIF scoring, the composite, expectation governance, attribution, the risk reads, the valuation methods | delivered (Stages 1–4) |
| 7. AI augmentation and reasoning | `PIQ.AgentEngine` (contracts, model seam, bus, executor, guardrail, budget) + the host's loop and drawer | delivered (Stage 6); the model provider itself is still the deterministic stub (`DEC-046`) |
| 8. Digital investment memory and learning | the memory repository (PostgreSQL), the analogue and search reads, the durable agent-turn history | delivered (Stage 1, extended Stage 6) |

## The layered solution

```
Blazor WebAssembly client (PIQ.Client.Wasm / PIQ.Client.Shared)
        │  reads and writes, binds and computes nothing (DEC-035)
        ▼
Web API (PIQ.WebAPI) — endpoints, capability gates, the hosted loop
        │
        ├── Application (PIQ.Application) — services and read models
        │        │
        │        ├── Domain (PIQ.Domain) — canonical model, analytics, contracts
        │        │
        │        ├── Infrastructure (PIQ.Infrastructure) — SQL Server, PostgreSQL, catalog, connectors
        │        │        └── Persistence (migrations, scripted PostgreSQL schema)
        │        │
        │        ├── AgentEngine (PIQ.AgentEngine) — roles, executor, guardrail, bus, budget
        │        │
        │        └── Messaging.RabbitMq — the broker transport behind the bus contract
        ▼
Backing services: SQL Server (system of record) · PostgreSQL (search, metadata, memory, turn history) · Edam.Data.Catalog (payloads) ·
RabbitMQ (agent bus, hosted group only)
```

**The rules the layering enforces**: the domain knows nothing of storage; the application composes domain and infrastructure behind interfaces; the
client names no vendor and computes no analytic number; a connector is replaceable without a consumer changing (`DEC-096`, `DEC-097`).

## Cross-cutting decisions a reader should not have to rediscover

* **Two stores, two jobs.** SQL Server is the authority for canonical facts; PostgreSQL holds derived, rebuildable projections and the memory —
  and the turn history, which is platform operational history. A mismatch is detectable (`WAVE-5.2`, `WI-0299`), not assumed away.
* **One write path.** Every provider payload crosses `ICanonicalIngestionService` — canonical rows, search documents, catalog artifact, provenance
  row — so idempotency and provenance are enforced once.
* **The client binds.** Charts, scores and matrices arrive as data; the browser draws them and computes nothing (`DEC-035`, `DEC-131`).
* **Records over prose.** Every served number is recorded or a named absence; a score names the weight version it used; a turn names its evidence
  fingerprint.

## What the paper anticipates and the platform has not built

* A **portfolio and position model** — the reads are cohort reads today (`DEC-106`); `WI-0324` is the item.
* **Automated** opportunity discovery — the paper's scanner posture; the analytical reads exist, the discovery pipeline does not.
* A **real model provider** — `DEC-046` keeps the runtime an open decision; every turn runs the deterministic stub.

Each of these is `PROPOSED` in the backlog rather than described here as if it existed.
