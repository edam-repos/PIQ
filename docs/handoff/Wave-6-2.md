# Wave Record · `WAVE-6.2` — The Turn History Outlives the Process

**Session**: `Stage-6-Wave-6.2` (2026-12-15, `WI-0328`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: `DEC-194`

## The wave

`WAVE-6.1` made the agent runtime run. Its turns, though, lived in the process: the drawer said so, and the execute route's answer was
only as durable as the host that produced it. This wave gives the history a home — the search store, as `DEC-045` had already decided —
so a turn is a fact the platform keeps.

## What exists now

| Piece | What it does |
| :--- | :--- |
| `agent_turns` (PostgreSQL) | One typed row per turn, keyed by `TurnId`, indexed by correlation and by the instant; the DDL is in the idempotent init script |
| `IAgentTurnPersistence` / `PostgreSqlAgentTurnPersistence` | The store seam: write replaces by identity, read orders by the instant and clamps to **100** |
| `DurableAgentTurnStore` (host) | The singleton adapter the host registers in place of the engine's in-memory sink and reader; one scope per call |
| The unchanged readers | The drawer, the execute route and the reconciliation all read the same `IAgentTurnReader`; their behaviour did not change |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1119** passed / 0 failed (unchanged) |
| Integration | **262 → 263** passed / 0 failed |
| Render | **admin 24/179**, **analyst 22/128** |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Schema | `agent_turns` created in the running store; SQL Server unchanged at **17** migrations / **55** tables |
| Image | **`piq/webapi:3.4.17`** |

## Findings recorded, not smoothed over

* **The sink had to become an adapter.** The engine holds its sink as a singleton and the database access is scoped, so the host's store
  creates a unit of work per call. That is a shape, not a hack: the same pattern the rest of the host uses from long-lived components.
* **Two tests assumed the in-memory sink.** The route fact and the RabbitMQ negotiation fact now read through the durable reader; the
  in-memory sink remains the engine's default only where a test constructs it directly. The route's note and the drawer's absence were
  rewritten because they had become false.

## Residual

* **The script must be run on an existing store.** A fresh database gets the table at init; an existing one needs the (idempotent) script.
* **No retention policy.** A turn is platform operational history and is not cascaded with an opportunity's erasure; that decision is owed.
* **No paging surface.** The reader serves a bounded page; a long history would want one.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger (an Azure subscription, a tenant and a target). No other wave is
decomposed.
