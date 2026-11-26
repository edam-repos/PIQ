# PIQ-02 · Agent Message Bus (RabbitMQ behind a PIQ-owned contract)

**Wave**: `WAVE-2.1` (bus) with `WAVE-2.2` (collaboration pipelines) · **Session**: `Session: Stage-2-Wave-2.1..2.2`
**Decisions**: `DEC-096` … `DEC-101` · **Sources**: `docs/overview/PIQ 02 Technical Architecture.docx`, `PIQ 03 Solution
Architecture.docx`, `project-specifications.md` §5.2 and §8.
**Code**: `src/PIQ.AgentEngine/Bus/`, `src/PIQ.AgentEngine/Collaboration/`, `src/PIQ.Messaging.RabbitMq/`.

---

## 1. Purpose and boundary

The agent layer began with in-process channels (`AgentChannelRouter`, `WAVE-1.5`). `WAVE-2.1` adds a broker transport so
roles can run in different processes; `WAVE-2.2` adds a negotiation protocol over that transport.

The broker is a **transport**, not a second agent runtime. The boundary is deliberately narrow:

```
Agent code ──► IAgentMessageBus ──► InProcessAgentMessageBus ──► AgentChannelRouter (System.Threading.Channels)
                                  └─► MassTransitAgentMessageBus ─► RabbitMQ (MassTransit 8.5.7)
Agent turn ──► AgentTurnExecutor ──► IAgentModelClient (deterministic stub) + IAgentTurnAuditSink
Tool call  ──► GuardrailedAgentToolRunner ──► IAgentToolbox (five read tools)
```

`PIQ.AgentEngine` (and therefore every application and agent consumer) references **no broker package**. MassTransit
exists only in `PIQ.Messaging.RabbitMq`; `PIQ.WebAPI` names that project once, to choose the transport (`DEC-096`,
`AGENTS.md` §8 priority 5).

## 2. Decisions that bind this design

| Decision | What it fixes |
| :--- | :--- |
| `DEC-096` | MassTransit **8.5.7** + `MassTransit.RabbitMQ` **8.5.7** (Apache-2.0), `RabbitMQ.Client` 7.2.0 (Apache-2.0 OR MPL-2.0), broker `rabbitmq:4.1.8-alpine`. MassTransit 9 is declined on its commercial licence. |
| `DEC-097` | The bus **coexists** with the in-process channels; the transport is configuration; delivery is **at-least-once** with a bounded duplicate window; there is no second turn path. |
| `DEC-098` | Bus facts run against the compose broker; an absent broker fails loudly; the test queues are durable under a fixed namespace. |
| `DEC-099` | The envelope is the whole contract: roles and kinds as **names**, the content-derived `MessageId` verified on receive, no credential and no tool field. |
| `DEC-100` | `AgentBusTurnPump` is the loop; no hosted service starts it; `WI-0092` (hosted loop), `WI-0095` (durable turns) and `WI-0091` (rate budget) stay separate. |
| `DEC-101` | Consensus is **evidence reconciliation** over two rounds, never a vote parsed out of prose. |

## 3. Topology — two queues per role, sixteen in all

A role has an **inbox** (`request`) and a **replies** queue (`response`), exactly as `IAgentChannelRouter` does. One queue
would mix a turn with its own answer and turn the answer into a fresh request (`DEC-056`).

```
piq.agent.<role>.<kind>          role = opportunityanalyst | thesisguardian | riskanalyst | newsanalyst
                                       | industryanalyst | eventanalyst | performanceanalyst | historian
                                 kind = request | response
```

`AgentBusOptions.QueueName` derives both names, so the in-process and broker transports describe the same topology even
though only one has a broker. Queues are **durable**, non-exclusive and not auto-deleted (see §11 for why).

## 4. The envelope and its wire shape

`AgentMessageEnvelope` (unchanged by this wave) carries `MessageId`, `CorrelationId`, `Sender`, `Recipient`, `Kind`,
`Input`, `EvidenceFingerprint`, `OpportunityId`, `Text`. Its public property set is pinned by a unit fact: there is **no
field for a tool name, capability, credential, score or order**, so a broker message cannot express a write (`DEC-099`).

`AgentBusWireEnvelope` + `AgentBusWireCodec` are the transport's detail:

* `Sender`, `Recipient`, `Kind` travel as **enum member names** (`"OpportunityAnalyst"`, `"Request"`), converted
  explicitly. A numeric string is refused, so member order and serializer enum policy cannot change the wire vocabulary
  (the `DEC-019` lesson).
* `Version` is `1`. An unknown version is refused rather than guessed.
* On receive, `AgentMessageEnvelope.TryRestore` recomputes the content-derived `MessageId` (over the request's input, or
  the response's text) and refuses a mismatch, an empty correlation, two equal roles, a blank input, an undefined kind, or
  a response with no explanation.
* `ConfigureJsonSerializerOptions` sets camelCase and `WhenWritingNull` for a stable body, but correctness does not depend
  on it: names are mapped before the serializer sees them.

## 5. Transports and configuration

`IAgentMessageBus`: `TransportName`, `IsStarted`, `UnavailableReason`, `PublishAsync`, `SubscribeAsync(role, kind)`.

| Key | Default | Meaning |
| :--- | :--- | :--- |
| `PIQ:Agents:Bus:Transport` | `inprocess` | `inprocess` or `rabbitmq`; an unknown value fails composition with a named error. |
| `PIQ:Agents:Bus:QueuePrefix` | `piq.agent` | Queue namespace; letters, digits, `.`, `-`, `_`; 1–100 characters. |
| `PIQ:Agents:Bus:DedupeWindow` | `4096` | Bounded `MessageId` window per process. |
| `PIQ:Agents:Bus:RabbitMq:Host` / `Port` / `VirtualHost` | `localhost` / `5672` / `piq` | Broker endpoint. |
| `PIQ:Agents:Bus:RabbitMq:UserName` | `piq` | Broker user from `.env`. |
| `PIQ:Agents:Bus:RabbitMq:Password` | *(empty)* | From `RABBITMQ_DEFAULT_PASS`; **empty means unconfigured**, never `guest`. |
| `PIQ:Agents:Bus:RabbitMq:PrefetchCount` | `16` | Unacknowledged deliveries per consumer. |
| `PIQ:Agents:Bus:RabbitMq:ConnectionTimeoutSeconds` | `10` | Bound on the first connection attempt. |

Selection happens once, in `Program.cs`: `AddPiqAgentEngine` registers the in-process adapter; if the transport is
`rabbitmq`, `AddPiqRabbitMqAgentBus` **replaces** that registration. Production ships `inprocess`, so a host without a
broker starts and answers; Development configures `rabbitmq` and reads the password from `.env`.

The broker connection is **lazy**: nothing connects at startup or at construction. The first publish or subscription
starts the bus. A failure is reported — `UnavailableReason` and the thrown `InvalidOperationException` name
`docker compose up -d` and `RABBITMQ_DEFAULT_*` — and never stops the API. The startup log reports the transport, queue
prefix, duplicate window and lazy-connect state, and **no credential**.

## 6. Delivery guarantees

* **At-least-once.** A broker may deliver twice, and a consumer that dies before acknowledging sees the message again.
* **Bounded duplicate window.** `AgentMessageLedger` admits a content-derived `MessageId` once per process, remembering
  `DedupeWindow` identifiers (FIFO eviction, thread-safe). Beyond the window, a redelivery runs again and writes its own
  audit row with the same correlation — visible, not silently swallowed. This is **not** a distributed exactly-once
  claim and the code contains no lock or table that would make one.
* **Backpressure, not loss.** The endpoint handler writes to a bounded channel; when it is full the handler waits, holding
  the delivery unacknowledged. The bound is `PIQ:Agents:Channels:Capacity` (64).
* **Disposal.** `MassTransitAgentMessageBus.DisposeAsync` completes every local channel, stops the bus and disposes it, so
  a stopped host consumes nothing (`WI-0045`, `DEC-071`).

## 7. Guardrails and audit survive the transport

A bus message has no credential, and the HTTP application-token/bearer pair never travels on the broker. Authority comes
from the role's contract in `IAgentRoleCatalog`, read by the executor — not from the message.

The bus cannot bypass the guardrail because there is nothing to bypass it with:

* the envelope has no tool field, so a message cannot name a call;
* `AgentBusTurnPump` has no model client and no tool surface — it delegates to `AgentTurnExecutor`, the only place a model
  is consulted and the only place an `AgentTurnRecord` is written;
* tools remain reachable only through `GuardrailedAgentToolRunner`, whose closed world is the five read tools and whose
  recogniser refuses a write-shaped name (`Analytics.Execute`, `OpportunityMetrics.Assess`, `Orders.Place`).

`RabbitMqAgentBusHostTests` proves a broker-delivered turn writes exactly one audit row and that the same host still
refuses a write-shaped tool call.

## 8. The pump and the hosted-loop boundary

`AgentBusTurnPump.RunAsync(role)` drains one role's `request` subscription, executes each request through
`AgentTurnExecutor`, and publishes the reply. It is a **sequence**, not a hosted service: nothing starts it by itself, a
test drives as many turns as it queued, and a deployment that wants roles running will have `WI-0092` host it.

`WI-0092` (hosted loop), `WI-0095` (durable turn store) and `WI-0091` (rate budget) remain `PROPOSED`. `POST
/api/agents/execute` therefore still answers `501`, now with the true reason (`WI-0121`).

## 9. Collaboration protocol (`WAVE-2.2`)

`AgentCollaborationCoordinator.NegotiateAsync` runs a **two-round evidence reconciliation** (`DEC-101`):

1. **Opening.** Publish a request from the initiator to every participant, carrying the question, the recorded evidence
   fingerprint and the opportunity. Collect replies addressed to the initiator, filtered by correlation.
2. **Grounding.** A participant is grounded when its reply is a `Response` from that role to the initiator, with the same
   correlation and the requested evidence fingerprint, and a non-empty explanation. Prose is recorded, never parsed.
3. **Challenge.** Every ungrounded participant (no reply, or attached to different evidence) is asked once more, naming the
   majority evidence. A second answer decides its grounding.
4. **Outcome.** `Consensus` (all grounded), `QuorumOnly` (at least `MinimumParticipants`) or `NoQuorum`; one entry per
   participant (rounds, grounding, evidence, response fingerprint, reply), the dissent, and a content-derived fingerprint.
   The outcome is recorded through `IAgentCollaborationAuditSink` for **every** status, including `NoQuorum`.

The coordinator only publishes and collects; participants answer because a pump is driving their inbox. While a
negotiation runs, the coordinator is the reader of the initiator's `response` queue and ignores another correlation's
reply — the price of a correlation-addressed queue without a broker-side selector, recorded here.

## 10. Container group and credentials

`compose.yaml` gains `rabbitmq`:

| Service | Image | Host port | Volume | Purpose |
| :--- | :--- | :--- | :--- | :--- |
| `rabbitmq` | `rabbitmq:4.1.8-alpine` (exact patch) | **5672** | `piq_rabbitmq` | agent message bus |

* `RABBITMQ_DEFAULT_USER` / `RABBITMQ_DEFAULT_PASS` / `RABBITMQ_DEFAULT_VHOST` come from the git-ignored `.env`;
  `.env.example` carries placeholders and a comment, never a value (`DEC-062`).
* No management plugin and no extra port: the platform needs AMQP only; inspect with `docker exec piq-rabbitmq
  rabbitmqctl …`.
* The API reads the same values through `PIQ:Agents:Bus:RabbitMq:*` placeholders resolved by
  `EnvironmentPlaceholders.ApplyOptionalTo`, so a missing password leaves the bus unavailable with a named reason instead
  of failing the host.

## 11. Tests and evidence

* **Unit** (`tests/PIQ.UnitTests/Agents/`): the ledger; in-process publish/subscribe both kinds; duplicate admission;
  options parsing and validation; wire codec round trip, tampered identity, numeric role, unknown version, self-addressed
  message, response without text; the envelope's closed property set; the pump (one audit row, one reply, cancellation);
  collaboration (consensus, round-two recovery, `QuorumOnly`, `NoQuorum`, cancellation not recorded, fingerprint
  stability, validation).
* **Integration** (`tests/PIQ.IntegrationTests/Agents/RabbitMqAgentBusHostTests`): one round trip through the compose
  broker with the audit row and the guardrail refusal; duplicate suppression over the broker; a two-role negotiation
  reaching `Consensus`; and a bus pointed at a closed port failing with the `docker compose up -d` instruction.

**Known transport constraint.** MassTransit 8.5.7 + RabbitMQ.Client 7.2.0 cannot declare a **non-durable**, **auto-delete**
or **exclusive** receive endpoint on this send path: every later send fails inside the declared-queue topology with a
disposed channel (`ObjectDisposedException: SemaphoreSlim`). The bus therefore declares the standard durable, non-exclusive,
non-auto-delete topology, and the test host reuses a fixed namespace (`piq.agent.tests`) and consumes what it publishes.

**Discovered, not executed.** `WI-0127`: the integration host's `PIQ:Scheduling:Enabled=false` override is composed after
`AddPiqScheduling` reads configuration at registration, so a test host still starts Hangfire. It is a pre-existing defect
outside `WAVE-2.1`, logged as `PROPOSED`.

## 12. Runbook

```bash
docker compose up -d                     # postgres 5432, catalog-mssql 1434, rabbitmq 5672, catalog-db-init (one-shot)
docker compose ps                        # all long-running services healthy
docker exec piq-rabbitmq rabbitmqctl -q list_queues -p piq name messages
docker exec piq-rabbitmq rabbitmqctl -q list_connections -p piq name user vhost state
docker compose logs -f rabbitmq
```

```powershell
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false   # 0 warnings, 0 errors
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration -Filter RabbitMqAgentBusHostTests
```

| Symptom | Cause | Action |
| :--- | :--- | :--- |
| `The RabbitMQ transport has no password` | `.env` missing `RABBITMQ_DEFAULT_PASS` | copy `.env.example`, set it, `docker compose up -d` |
| `The RabbitMQ transport could not start at …` | broker down, wrong vhost/user, port taken | `docker compose ps`, `docker compose logs rabbitmq`, check `.env` |
| `ObjectDisposedException: SemaphoreSlim` in `QueueDeclareAsync` | a receive endpoint was declared non-durable / auto-delete / exclusive | use the standard durable topology (§11) |
| A subscriber receives nothing | the bus never started (lazy), or the publisher targeted another role/kind | run a publish or subscription; check `IsStarted` / `UnavailableReason` and the queue names |

## 13. Limits (recorded, not hidden)

* **No hosted loop.** Nothing runs a role's inbox in the API (`WI-0092`); turns are not durable (`WI-0095`) and no rate
  budget exists (`WI-0091`). `POST /api/agents/execute` is still `501`.
* **At-least-once only.** A redelivery beyond the duplicate window runs again; there is no distributed idempotency store.
* **The broker holds durable queues only.** Non-durable/auto-delete/exclusive endpoints are unusable with the pinned
  transport (see §11), so queue deletion is an operator action (`rabbitmqctl delete_queue`).
* **The negotiation's consensus is about evidence grounding, not agreement.** A semantic stance needs a structured-output
  runtime, which is `DEC-046`'s decision.
* **The integration host still starts Hangfire** (`WI-0127`); the bus facts do not depend on it.
