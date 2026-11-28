# PIQ — Programme Close (Stages 1–3)

**Session**: `Stage-3-Wave-3.5` · **Date**: 2026-11-26 · **Decision**: `DEC-126` · **Status**: `CLOSED`

This is the hand-over record for the programme as delivered. It states **what exists**, **what does not**, and **what
would change that** — in that order, with the numbers a reader can reproduce. It is not a roadmap: the backlog remains
the single source of truth for work, and the resume point remains `docs/handoff/current-handoff.md`.

## 1. Delivered scope

> **After the close (added 2026-11-28, not a rewrite of the record).** Five waves have closed since this document was
> written: `WAVE-3.6` … `WAVE-3.11`. Of the **40** items deferred below, `WAVE-3.11` closed three — `WI-0096` (the render
> gate, `DEC-131`), `WI-0114` (the component system, `DEC-132`) and `WI-0170` (the two library panels) — so the live
> count is **38 `PROPOSED`**, and the live numbers are `docs/handoff/current-handoff.md` plus the backlog. The totals
> below are the close's own and are left as written.

| Stage | What was built | Waves |
| :--- | :--- | :--- |
| **1 — Knowledge Foundation** | Solution and build baseline (.NET 10, zero-warning gate) · capability-based security pipeline with an application-token checkpoint and a mocked Entra issuer · SQL Server system of record (EF Core, **8** migrations) and PostgreSQL search (`tsvector`/`JSONB`) · provider-agnostic ingestion with five free-tier connectors · canonical opportunity repository and the living thesis engine · MOIF scoring, expectation governance and event intelligence · the eight-role agent engine, bus contract and the Digital Investment Memory · the package-free Blazor WASM client (shell, six-zone dashboard, ApexCharts/TradingView/Plotly, Mermaid thesis map, four analyst workbenches) · the container group and the hardening/test-debt closure | `WAVE-1.1` … `WAVE-1.22` |
| **2 — Advanced Intelligence** | The PIQ-owned agent message bus with a MassTransit/RabbitMQ transport · the two-round collaboration protocol · the recorded backtest engine · cohort correlation, sector concentration and option exposure | `WAVE-2.1` … `WAVE-2.4` |
| **3 — Predictive Intelligence & Deployment** | The platform's own ridge fit over recorded windows with a time-ordered hold-out · the recorded analogue search · the versioned MOIF weight contract and a calibration loop that proposes and applies nothing · the runtime image (API + client, 335 files) · the hosted compose group with its own system of record · the served WebAssembly client from the API's own origin · one-command operability | `WAVE-3.1` … `WAVE-3.5` |

**Totals at close:** 31 waves · 31 sessions · 126 recorded decisions · **127** work items `DONE` · **40** `PROPOSED` · **643 unit + 152
integration** facts, **0 failed** · Release **0 warnings / 0 errors** · **8** migrations · **47** tables on a scheduled
host (**36** in a freshly migrated store — the difference is Hangfire's 11) · image `piq/webapi:3.3.0`, **335 files /
157 973 174 B**, **0** secrets in it · seam **7 checks, exit 0**.

## 2. Evidence, and how to re-run it

| Claim | Command |
| :--- | :--- |
| Clean build | `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` |
| Suites | build both test projects in **Debug**, then `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` and `-Suite Integration` (`dotnet test` cannot start the VSTest host here, `DEC-050`) |
| Schema | `dotnet ef migrations list --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext`, and `sqlcmd -S localhost -d PIQ_SystemOfRecord -E -h -1 -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.tables;"` — the conventions are stated at the top of `docs/validation/validation-index.md` |
| Image and client | `pwsh -File tools/Build-PiqImage.ps1` (prints id, size, digest) |
| Deployment check | `pwsh -File tools/Start-HostedGroup.ps1` → nine claims, exit 0 |
| Session seam | `pwsh -File tools/Verify-SessionSeam.ps1` |
| Release markers | `v0.3.0-stage3` on the close commit (`83e9c07`), and `v0.3.1-stage3` on the served-client boot fix (`59e7c66`, `WAVE-3.6`) — both annotated, local and reversible; nothing is pushed (`DEC-126`) |

Per-wave evidence is in `docs/validation/validation-index.md`; every wave's closure has a record in
`docs/handoff/Wave-<stage>-<wave>.md`.

## 3. Deferred work — 40 items, six themes

Every item below is `PROPOSED` in `docs/backlog/backlog-index.md` with its own acceptance criteria. None is `DONE` and
none is silently dropped. The **trigger** is what would make the item worth opening a session for.

### A. Deployment & identity — the only theme that blocks real use (6)

| Item | Title | Trigger |
| :--- | :--- | :--- |
| `WI-0158` | The cloud arm: AKS or Container Apps, registry, ingress/TLS, Key Vault, tenant, production database | An Azure subscription, a tenant and a target choice |
| `WI-0097` | How a production browser client obtains a platform application credential | The first real browser user (today the token is typed in) |
| `WI-0042` | Per-service managed identities | `WI-0158`'s hosting decision |
| `WI-0043` | Explicit resource-scope ACLs for agent and service identities | The first multi-tenant or per-opportunity scope |
| `WI-0041` | `ILicenseProvider` / `IAuditProvider` over the security event repository | A licensing or audit requirement from a real deployment |
| `WI-0048` | Switch the catalog to the relational target and revalidate | A catalog workload the filesystem target cannot carry |

### B. Market data & completeness — the analytics answer "named absence" without it (8)

| Item | Title | Trigger |
| :--- | :--- | :--- |
| `WI-0136` | Bulk historical EOD ingestion and its data-source decision | Any claim about a model or a backtest in production |
| `WI-0071` | Carry the current price and quote instant into `MarketStatistics` | A screen that shows a price |
| `WI-0072` | Make ingestion consistent across the two stores | The first cross-store reconciliation |
| `WI-0074` | Give provider payloads their own artifact category | A second archive consumer |
| `WI-0082` | Ingest option chains and dividends | Attribution or contract quality over real quotes |
| `WI-0138` | An ingestion path for `OptionContracts` | An exposure computed over a recorded chain |
| `WI-0103` | Record the correlation a matrix needs, on the platform's side of the wire | A correlation read that must be reproducible |
| `WI-0084` | Decide the dispersion floor when the anchor is zero | A dispersion read over a zero anchor |

### C. The agent layer — composed, idle (5)

| Item | Title | Trigger |
| :--- | :--- | :--- |
| `WI-0092` | Run the turn loop as a hosted service | Any turn to actually run (`POST /api/agents/execute` is `501` today) |
| `WI-0095` | Give the agent drawer a recorded explanation to read | The first agent answer a reader sees |
| `WI-0091` | Bound how many agent turns a role may run per interval | The first hosted pump |
| `WI-0094` | Reconcile agent capabilities with the read-only tool surface | The first agent that writes |
| `WI-0068` | The PIQ 07 §6 stock-price prediction recommendation | A Level-1 decision on the source conflict (`AGENTS.md` §1 vs PIQ 07) |

### D. Client & presentation — read-only by decision (10)

| Item | Title | Trigger |
| :--- | :--- | :--- |
| `WI-0112` | A thesis-authoring write path for the browser client | A user who must change a thesis |
| `WI-0113` | A catalog read for the browser client | The catalogue viewer being used in anger |
| `WI-0115` | Serve the memory record's narrative | A memory read that must show its lesson |
| `WI-0114` | Decide the component system (or record the hand-written arm as the standard) | The next screen, whichever it is |
| `WI-0096` | Prove the client renders, not only that it compiles | Any claim about what a browser shows (`DEC-091`) |
| `WI-0101` | Trim the canonical domain assembly from the client bundle | A bundle-size budget |
| `WI-0104` | Simulate a scenario distribution, or record that the platform does not | A scenario surface |
| `WI-0106` | The 5.08 MB Plotly wrapper assembly | A bundle-size budget |
| `WI-0111` | The 5.28 MB vendored Mermaid distribution | A diagram page's load budget |
| `WI-0109` | Record the assumption dependency the thesis map cannot draw | A thesis map that must show dependencies |

### E. Records, decisions & vocabulary debt (8)

| Item | Title | Trigger |
| :--- | :--- | :--- |
| `WI-0067` | PIQ 01, 03 and 08 architecture documents | A reader who needs the domain or UI rationale (`DEC-018` schedules them) |
| `WI-0090` | Record a correction when a recorded outcome turns out to be wrong | The first corrected outcome |
| `WI-0087` | Scope notifications to their recipient, or record Phase 1 as single-tenant | A second user |
| `WI-0088` | A `Guid` identity for `IndustryEvent` | A key that must be shared across the two event tables |
| `WI-0093` | Stable paging for the metadata read | A page boundary in use |
| `WI-0110` | Record the event-to-expectation link, or record that there is none | An event that must move an expectation |
| `WI-0149` | The `ML.NET` package decision | A model surface the platform's arithmetic cannot cover |
| `WI-0150` | A durable applied-weights record | Applying a calibration proposal without a code change |

### F. Scale & operations (3)

| Item | Title | Trigger |
| :--- | :--- | :--- |
| `WI-0160` | One scheduler across replicas | More than one API replica |
| `WI-0137` | A recorded portfolio and position model | Any portfolio-level claim (today the reads are cohort reads, `DEC-106`) |
| `WI-0139` | A risk workbench surface over the cohort reads | A user who must see the risk reads in one place |

## 4. Accepted risks, and where each is contained

| Risk | Contained by |
| :--- | :--- |
| The image is a **local tag**; nothing is pushed | `DEC-121`; a push needs credentials and a human decision |
| The hosted group runs the **development identity model** | `DEC-119`; non-production labels in the compose file, the runbook and the smoke output |
| The hosted group **borrows** search, catalog and broker | `DEC-125`; named at startup (`WI-0166`) and `PIQ-04` §8.8, with the trigger for self-containment |
| The system of record holds **no market data** | `DEC-104`/`DEC-113`; every read names its absence with counts |
| The **agent layer is idle** | `DEC-046`/`DEC-100`; the 501 route carries the true reason |
| **At-least-once** messaging | `DEC-097`; a redelivery is visible as a second audit row |
| The **MassTransit 8.5.7** package record awaits human ratification | `DEC-096` records version, licence, delivery and disposal; reversible by one project reference and one compose service |
| **Edam is patched in place** and required as a sibling clone | `DEC-014`; the catalog suite is the check, and the README names the dependency |
| **No CI**; the gates are workstation commands | `DEC-050`; `tools/Run-PiqTests.ps1` is the single entry point |

## 5. What a next session does

1. Read, in order: `README.md`, this record, `AGENTS.md`, `docs/project-specifications.md`,
   `docs/handoff/current-handoff.md`, then the backlog section for the wave it opens.
2. Pick **one** track — deployability and identity, real data, or the agent runtime — and obtain a Level-1 direction
   recorded as a `DEC-`, exactly as `DEC-110`, `DEC-117`, `DEC-123`, `DEC-125` and `DEC-126` did.
3. Open a wave of its own (`AGENTS.md` §7: one wave, one session; a second touch on a closed wave is a new wave or a
   `-Refinement`), write the section **with** its master-table row, and close it with numbers.

**The three tracks, in the order this programme would take them:**

1. **Deployability and browser identity** (`WI-0158`, `WI-0097`) — nothing else makes the platform usable by anyone but
   its author.
2. **Real data** (`WI-0136`, with `WI-0071`/`WI-0072`) — until then the flagship analytics answer "named absence".
3. **The agent runtime** (`WI-0092`, `WI-0095`, `WI-0091`, `DEC-046`) — the largest gap between the design and the
   behaviour.

Everything else in §3 stays deferred with its trigger. That is the close: not a claim that nothing remains, but a
record of exactly what does.
