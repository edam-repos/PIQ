# Wave Record · `WAVE-6.1` — The Agent Runtime Wakes

**Session**: `Stage-6-Wave-6.1` (2026-12-14, `WI-0305` … `WI-0308`, `WI-0327`) · **Status**: `DONE` · **Tier**: `Standard` per item ·
**Decisions**: `DEC-192` (the loop is hosted by the host; the route waits for a host identity), `DEC-193` (the turn budget)

## The wave

The programme close named the agent runtime its third track: the engine was composed — the model seam and its deterministic stub, the
PIQ-owned bus, the turn executor and its audit row, the eight role contracts and the guardrail — and nothing drove a role's inbox, so
`POST /api/agents/execute` answered `501`. This wave made it run, made it readable, bounded it, and reconciled its surface.

## What exists now

| Item | What it delivers |
| :--- | :--- |
| `WI-0305` | The turn loop is **hosted** in the host (`AgentTurnLoopService`): one drain per role over the bus, enable-gated by `PIQ:Agents:Enabled`, a failed turn logged and retried with bounded backoff, clean shutdown — and an end-to-end fact that a published request runs a turn and answers it. |
| `WI-0306` | The drawer **reads the recorded turns**: `AgentTurnRecord.AnswerText`, `IAgentTurnReader`, `GET /api/agents/turns` (`Agent.Execute`), and a token-styled list that says *what ran, what it answered, which evidence it explains* — or a named absence. |
| `WI-0307` | A role is **budgeted**: a fixed per-role window (default **60 turns / 60 s**, per-role allowances that only tighten); a spent window refuses the turn and records the refusal, naming the allowance and the window. |
| `WI-0308` | The role contracts are **reconciled** with the read-only tool surface: `GET /api/agents/roles` reports every declared tool the toolbox does not hold, so the two lists cannot drift unnoticed. |
| `WI-0327` | The execute route **runs a turn**: `PiqAgentRole.Platform` is the sender a route raises from, the route publishes and awaits the recorded turn, and every refusal is named (400 platform-as-role, 503 engine/loop off, 409 refused, 502 failed, 504 no turn within the wait). |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1108 → 1119** passed / 0 failed |
| Integration | **257 → 262** passed / 0 failed |
| Render | **admin 24/179**, **analyst 22/128** — the drawer changed and both gates pass |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Migration | none — **17** migrations / **55** tables unchanged |
| Image | **`piq/webapi:3.4.16`** (from `3.4.11` at the wave's opening) |

## Findings recorded, not smoothed over

* **The loop competed with the broker's consumers.** The first version of the hosted loop consumed the RabbitMQ facts' envelopes; the fix
  is a separate `PIQ:Agents:TurnLoop` gate, and the test hosts state it. The same gate is why the execute-route test runs on the
  **in-process** bus: a shared broker namespace would let the running container consume the request and record the turn in its own sink.
* **The security suite's `501` assertion had to change** — the route no longer answers `501`, and its authorization fact now expects the
  loop-off `503` with the reason. That is the route becoming real, stated rather than hidden in a green run.
* **A platform role is not an agent.** `PiqAgentRole.Platform` has no contract and the loop never drains it; a request addressed to it is
  refused, so the identity cannot be used to impersonate a role.

## Residual

* **The turn records live in the process.** The durable writer (`WI-0033`) is still owed; the reader contract is what it will implement.
* **One turn at a time per request.** The route awaits the recorded turn; there is no batching, no streaming and no long-poll surface.
* **The budget is per process and minute-scale.** A restart resets a window; that is acceptable for a one-minute bound and stated.
* **No model provider is named.** Every turn uses the deterministic stub until `DEC-046`'s provider decision is taken.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger: an Azure subscription, a tenant and a target. The other open
track is Stage 7, not yet decomposed; the next session is a planning decision, not a work item.
