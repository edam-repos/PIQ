# Wave Handoff Record · `WAVE-1.5` — Microsoft Agent Framework Engine & Digital Investment Memory

**Session**: `Stage-1-Wave-1.5` · **Date**: 2026-11-21 · **Status**: `DONE`
**Session extent**: session `Stage-1-Wave-1.5` · wave range `WAVE-1.5` · item range `WI-0030` … `WI-0034`
**Successor**: `docs/handoff/Wave-1-6-Kickoff.md` (`WAVE-1.6`, items `WI-0035` …)

## Scope

`WAVE-1.5` is where the platform stops merely holding an opinion and starts being able to *explain* one, without letting
anything but arithmetic decide a number. `WAVE-1.4` had made "analytics determine facts" true of the scores; this wave made
"AI explains meaning" true of the explanation — by making the agent layer unable to do anything else — and gave the platform
a memory for what it learned.

The binding constraint was `DEC-046`: the agent runtime is a package and procurement decision, so no dependency could be
added. That did not block the work, it shaped it — the wave delivered the seam, the topology, the guardrail, the roles and
the audit trail that an approved runtime plugs into, and every test runs without a network.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0030` | Agent engine infrastructure & in-process Channels | `DONE` |
| `WI-0031` | The eight specialised agent roles | `DONE` |
| `WI-0032` | Guardrail middleware | `DONE` |
| `WI-0033` | Digital Investment Memory repository | `DONE` |
| `WI-0034` | Forecasting variance analysis engine | `DONE` |

## What changed

- **The seam and the transport (`WI-0030`).** `IAgentModelClient` is the only way a model is reached, with
  `AgentModelRequest`/`AgentModelResponse` digests that hash the ask and the answer and never the clock. The shipped
  answerer is `DeterministicAgentModelClient`, which composes its words from the request fingerprint and says it read no
  evidence, so no test needs a live model. `AgentChannelRouter` gives each of the eight roles **two** bounded queues — an
  inbox of turns and a replies queue of answers — because one queue cannot tell a turn from the answer to one
  (`DEC-056`); full means wait, never drop. `AgentTurnExecutor` attaches the role's prompt, calls the seam under a turn
  timeout, and writes exactly one `AgentTurnRecord` for every exit — completed, refused, failed, timed out, cancelled
  (`DEC-055`). `AgentTurnDispatcher` drains one role's inbox and routes the answer back to whoever asked.
- **The guardrail (`WI-0032`).** Three locks and no prose (`DEC-057`): `IAgentReadTool` has one method and no write, so a
  score-setting tool cannot be written against the contract; `ReadOnlyAgentToolbox` runs only the read tools it holds; and
  `AgentGuardrail.IsWriteShaped` refuses a name that *states* a write before the registry is consulted, so a
  composition-root mistake cannot become a writable agent. An answer that reports evidence without the fingerprint of what
  it read is refused as ungrounded. A refusal is a result, never an exception.
- **The roles (`WI-0031`).** A role is data (`DEC-058`): `AgentRoleContract` carries the identity name, purpose, instruction
  and the read tools it may call, and `AgentRoleCatalog` holds one per role and refuses duplicates. The executor attaches
  the instruction — never the message — and the guardrail refuses a tool the calling role's contract does not name. Five
  read tools ship: `read-thesis`, `read-metrics`, `read-events`, `read-attribution`, `read-memory`, each answering with the
  record's own evidence fingerprint where the record has one.
- **The memory (`WI-0033`).** PostgreSQL `memory_records` holds only what has no home in the system of record —
  post-mortems, lessons learned, outcome narratives — with a generated `tsvector`. `piq_search_memory` ranks those records
  **and** the indexed facts in one `UNION` and returns identifiers, not copies (`DEC-059`). Three routes:
  `POST /api/memory/records`, `GET /api/memory/records/{id}`, `GET /api/memory/search`.
- **The variance engine (`WI-0034`).** `ForecastVarianceCalculator` judges the variance the platform recorded, separates
  the signed bias from the absolute miss, and proposes a confidence for the *next* expectation; calibrating records a
  memory learning log instead of editing a past score (`DEC-060`). Two routes: `GET …/forecast-variance` and
  `POST …/forecast-variance/calibration`.
- **Platform.** `AddPiqAgentEngine` wired in `Program.cs` with `PIQ:Agents` configuration (the flag is off outside
  Development), `AddPiqMemoryEndpoints` and `AddPiqForecastVarianceEndpoints` mapped, `IMemoryService` and
  `IForecastVarianceService` registered, and the PostgreSQL script extended by one table, three indexes and one function.
  No package, no migration on SQL Server, no secret.

## Decisions recorded

`DEC-055` every agent turn writes one audit row, durable in the memory projection · `DEC-056` two bounded queues per role ·
`DEC-057` the tool surface is read-only by type and a write-shaped name is refused before the registry · `DEC-058` a role is
a stored prompt contract and a tool allow-list · `DEC-059` the memory stores what has no other home and one query ranks it
beside the facts · `DEC-060` the variance engine judges the recorded variance and calibrates with a new fact.

## Validation

- `dotnet build PIQ.slnx -c Release` → **0 warnings, 0 errors**.
- Unit suite → **347 passed / 0 failed / 0 skipped** (275 at the wave's open).
- Integration suite (system of record, PostgreSQL and catalog containers up) → **105 passed / 0 failed / 0 skipped**
  (97 at the wave's open).
- `pwsh -File tools/Verify-SessionSeam.ps1` → **7 checks passed, exit 0**.
- Schema → SQL Server unchanged at **47 tables / 7 migrations**; PostgreSQL **+1 table, +3 indexes, +1 search function**
  (`init_postgres_tsvector.sql` re-applied).

Claim-by-claim evidence, including the arithmetic each test pins, is in `docs/validation/validation-index.md` § `WAVE-1.5`.

## Discoveries logged, not absorbed

- `WI-0091` — nothing bounds a role's turn *rate*: the channel bounds a queue's size, not its throughput, and a real
  provider bills every turn.
- `WI-0092` — `AgentTurnDispatcher.RunAsync` is a sequence nothing in the host enumerates yet: the engine is composed but no
  role runs turns without a caller driving the loop.
- `WI-0093` — `PostgreSqlEventMetadataRepository.FindAsync` orders by `EventTimestamp` alone, so rows tied on one
  observation date page arbitrarily; `EventMetadataQueryTests` now combines the opportunity filter because its claim is
  about predicates, not pagination.
- `WI-0094` — agent identities still hold `Analytics.Execute`, the capability that persists an assessment: the tool
  boundary refuses that write, the identity layer still authorizes it.

## Next

`Session: Stage-1-Wave-1.6` — wave range `WAVE-1.6` · item range `WI-0035` … (the backlog's `Wave 1.6` section is the
authority; `WI-0035` … `WI-0040`, `WI-0044`, `WI-0045` and `WI-0059`). The seed is `docs/handoff/Wave-1-6-Kickoff.md`. The
agent layer is now a surface a workbench can *display*: eight roles that can only read, explanations that carry the
fingerprint of the number they explain, and a memory that answers "have we seen something like this before" — which is
exactly what the slide-out agent drawer and the analogue explorer need.
