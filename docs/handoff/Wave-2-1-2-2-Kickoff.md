# `WAVE-2.1..2.2` Kickoff · Distributed Message Bus & Multi-Agent Collaboration

**Session**: `Session: Stage-2-Wave-2.1..2.2` — **grouped range, 2 waves** (`AGENTS.md` §7 right-sizing, recorded by `DEC-095`).
**Wave range**: `WAVE-2.1` (`EPIC-201`) … `WAVE-2.2` (`EPIC-202`).
**Item range**: **none yet.** Stage 2 has no work items — its backlog section is a wave table and nothing below it. **This
session's first act is the analysis that creates them**, allocating from **`WI-0116`** in one block (`DEC-095` reserves it).
**Authorization**: `DEC-095` (human lead, 2026-11-26) is the Level-1 decision that opens Stage 2 and groups these waves.
**Predecessor**: `Session: Stage-1-Wave-1.20` (DONE 2026-11-26, commit `7c9914a`) — Stage 1 closed; see `docs/handoff/Wave-1-20.md`.

**Baseline handed over (2026-11-26, verified)**: Release **0 warnings / 0 errors** · unit **529 passed / 0 failed** ·
integration **121 passed / 0 failed** · seam **7 checks passed, exit 0** · SQL Server **47 tables / 8 applied migrations** ·
client publish **232 files / 46 052 732 B (43.92 MB)** · secret scan **0 hits** over 232 files · SDK **11.0.100** (`DEC-077`).

**Why these two waves are one session.** The bus exists for the pipelines: one architecture decision — transport, envelope,
identity, delivery guarantees — covers `WAVE-2.1` and `WAVE-2.2` together, and splitting them would open two sessions that
both begin by deciding the same five things. This is the grouping `DEC-095` recorded up front, not a merge discovered at the
end.

## 1. Open the session like this

1. `AGENTS.md` §2, §4, §5 (**Standard** vs **Significant**), §6, §7, §8 (the Phase-1 deferral this wave lifts), §9.
2. `docs/handoff/decisions-log.md` — `DEC-046` (the agent runtime is not approved), `DEC-061`/`DEC-069`/`DEC-072`/`DEC-089`
   (the four package precedents: version, licence, delivery, disposal), `DEC-095` (this group), and `DEC-065` (the drawer's
   empty state) / `DEC-067` (scoped reads) for the constraints that still bind.
3. `docs/backlog/backlog-index.md` § *Stage 2* (its table and session plan) — then write the `WAVE-2.1`/`WAVE-2.2` sections.
4. `docs/handoff/Wave-1-20.md` and `docs/handoff/current-handoff.md` (§4 is the behaviour you must not break).
5. The code you are extending: `src/PIQ.AgentEngine/` — all of it (`Channels/`, `Runtime/`, `Roles/`, `Guardrails/`,
   `Audit/`, `Model/`, `Tools/`, `AgentOptions.cs`, `AgentEngineServiceCollectionExtensions.cs`) — and `compose.yaml`,
   `src/PIQ.WebAPI/Program.cs` (the agent wiring and the `501` route), `tests/PIQ.UnitTests/Agents/` (8 files, the
   deterministic proofs you must keep green).

Declare the session in your first answer: `Session: Stage-2-Wave-2.1..2.2` · wave range `WAVE-2.1 … WAVE-2.2` · grouped
range, 2 waves · item range **allocated by move 1** · entry item: the analysis.

## 2. Scope

| Wave | Content | What it needs |
| :--- | :--- | :--- |
| `WAVE-2.1` | A distributed message bus: MassTransit over RabbitMQ for inter-agent messaging at volume | **A package decision** (MassTransit + its transport) and **a new compose service** (RabbitMQ) — both `Significant` under `AGENTS.md` §4/§5 |
| `WAVE-2.2` | Multi-agent collaboration pipelines: cross-agent negotiation workflows, automated consensus protocols | The bus proven first; then a pipeline that spans ≥ 2 roles and produces a recorded, auditable outcome |

Neither wave has a title that authorizes a library (`DEC-046`, `DEC-061`): **the package is a decision, not a given**, even
though the backlog names MassTransit.

## 3. Day-one decisions, before the first line of code (record them as `DEC-096` onward)

1. **The bus package, precisely.** Version, **licence read from that version's own text** (MassTransit's licensing has changed
   across major releases — do not trust a blog, a badge or this document), the RabbitMQ transport package, the delivery
   mechanism (NuGet + a pinned compose image), and the disposal/abstraction story: what the code depends on (a PIQ-owned
   `IAgentMessageBus`) so the broker is replaceable, exactly as connectors abstract their providers.
2. **The boundary with `System.Threading.Channels`.** Phase 1's in-process channels are delivered and unit-tested
   (`AgentChannelRouter`, bounded 64 per role). Decide whether the bus **replaces** them, **wraps** them, or **coexists** for
   local runs — and record what happens to a message that is delivered twice, because a broker changes the delivery semantics
   the router was written against. A second delivery path that silently bypasses the guardrails is the failure to design out.
3. **Who pumps the bus.** Nothing runs a role's turn loop today: `POST /api/agents/execute` answers `501` and `WI-0092` is the
   hosted loop, `WI-0095` the durable turn store, `WI-0091` the rate budget. A bus with no pump is infrastructure that never
   demonstrates anything, so decide whether `WI-0092` is pulled into this group (the `DEC-064` precedent: build the read/write
   the wave needs) or whether the group proves the bus through a test host and leaves the hosted loop to a later item. State
   which, and adjust the item's status rather than leaving it implied.
4. **How agent identity and guardrails cross the bus.** HTTP carries the application token + bearer pair; a broker message
   carries neither. Decide what an envelope must assert (agent role, correlation id, evidence fingerprint, actor), where it is
   validated, and prove that the guardrail still refuses `Analytics.Execute` on the bus path (`DEC-046` open, `WI-0094`). No
   credential may be compiled in or published to the broker (`DEC-062`).
5. **How the suites get a broker.** The integration suite already needs the compose group (postgres, catalog-mssql). Decide
   whether bus facts run **against the compose broker** (consistent with postgres, but the suite then fails when Docker is
   down) or through a **Testcontainers-style package** (a second package decision, and a Docker-socket dependency), and gate
   accordingly — a suite that silently passes because the broker was absent is worse than one that fails loudly.

## 4. What already exists (do not rebuild it)

- **The agent engine, complete and proven against the deterministic stub.** `Model/` (`IAgentModelClient`,
  `AgentModelRequest/Response`, `AgentFingerprint`, `DeterministicAgentModelClient`), `Channels/` (`IAgentChannelRouter`,
  `AgentChannelRouter`, `AgentMessageEnvelope`), `Runtime/` (`AgentTurnDispatcher`, `AgentTurnExecutor`, `AgentTurnResult`),
  `Roles/` (8 role contracts and a catalogue), `Guardrails/` (`GuardrailedAgentToolRunner`, `ReadOnlyAgentToolbox`, tool
  names, read tools), `Audit/` (`AgentTurnRecord`, `IAgentTurnAuditSink`, `InMemoryAgentTurnAuditSink`), `Tools/` (five
  read-only tools), `AgentOptions` (Enabled, ModelClientId, ChannelCapacity, TurnTimeoutSeconds, TemperatureCeiling) and
  `AddPiqAgentEngine`.
- **The composition.** `Program.cs` registers the engine (`PIQ:Agents:Enabled` gates every turn), logs its configuration at
  startup, and maps `/api/agents/execute` to **`501`** with an authorization check that is really evaluated.
- **The container group.** `compose.yaml` — `postgres` (5432), `catalog-mssql` (1434), the one-shot `catalog-db-init`, the
  `piq` network and two name-pinned volumes. A broker is a **new service here**; nothing else hosts the app (the client and API
  run on the host — `WAVE-3.3` is what containerizes them).
- **The test hosts.** `tests/PIQ.UnitTests/Agents/` (8 files: router, engine registration, guardrails, envelope, model seam,
  role contracts, dispatcher, executor, plus `AgentTestDoubles`) and `tests/PIQ.IntegrationTests/PiqWebApplicationFactory.cs`
  (the existing 121 facts, some of which exercise the agent host).
- **A stale claim to fix.** `Program.cs`'s `501` detail says "no role contract exists until `WI-0031` … the guardrail … until
  `WI-0032`" — both landed. Correct that text in this group so the route tells the truth about why it is `501` (nothing runs
  the loop, `WI-0092`).

## 5. Design constraints that bind this group

1. **A package is a recorded decision** (`DEC-046`, `DEC-061`): version, licence, delivery mechanism, disposal story — and a
   human sign-off for anything with security, licensing or platform impact (`AGENTS.md` §4). Ask for it in-session; do not
   infer it from the backlog's wording.
2. **Abstraction before integration.** Application and agent code must not reference the broker's types; they depend on a
   PIQ-owned interface, as connectors do with their providers (`AGENTS.md` §8, priority 5).
3. **Guardrails and audit survive the transport.** A message must not become a way around `GuardrailedAgentToolRunner`, the
   audit row, or the capability checks the HTTP path enforces.
4. **No secret in the repository or the bundle** (`DEC-062`). Broker credentials live in `.env`; `.env.example` carries
   placeholders and a comment, never a value.
5. **Nothing is fabricated.** No simulated throughput number, no invented benchmark. If a claim needs a measurement, measure it
   and record the command.
6. **Dispose what you subscribe to** (`WI-0045`, `DEC-071`): bus endpoints, consumers and hosted services released on shutdown;
   a stopped host consumes nothing.
7. **A read or route the group needs is built inside it** (`DEC-064`, `DEC-072`), or logged as a `PROPOSED` item — never
   stubbed into the client.
8. **The client is not this group's surface.** Any API change must keep the 232-file publish and the secret scan clean; a new
   route is an integration fact, not a client feature (`DEC-090`'s read-only workbench stands).

## 6. Environment & verified commands

```powershell
dotnet --version                                        # 11.0.100 — pinned by global.json (DEC-077)
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false   # 0 warnings, 0 errors
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit           # 529 passed / 0 failed at hand-over
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration    # 121 passed / 0 failed at hand-over
pwsh -File tools/Verify-SessionSeam.ps1                 # 7 checks passed, exit 0
```

The compose group must be up before the integration suite:

```bash
docker compose up -d                     # postgres 5432, catalog-mssql 1434, catalog-db-init (one-shot)
docker ps --format "{{.Names}}\t{{.Ports}}"   # piq-postgres 5432, piq-catalog-mssql 1434 today
Get-Content src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql -Raw |
  docker exec -i piq-postgres psql -U postgres -d piq_digital_memory -v ON_ERROR_STOP=1
```

The system of record is the **host** SQL Server (localhost,1433). A local API run needs the Windows Event Log provider
filtered out — the sandbox denies the source write and the host aborts on its first log line:

```powershell
$env:Logging__EventLog__LogLevel__Default='None'; $env:Logging__EventLog__LogLevel__Microsoft='None'
dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj --no-build -c Debug --urls http://localhost:5100
```

## 7. Traps that have already bitten

1. **`MSB3883 … \\.\pipe\…`** or `Build FAILED … 0 Error(s)` with no project output: a build server is not required — build
   with `--disable-build-servers -m:1 -nodeReuse:false`. Verified 0/0.
2. **`dotnet test` cannot start the VSTest host** (`Win32Exception (5)`, a process-handle denial): the gate is
   `tools/Run-PiqTests.ps1` (`DEC-050`), and it runs **Debug** output — build Debug first and read the printed timestamp.
3. **`Verify-SessionSeam.ps1` check 4 fails** if a `### Wave 2.x` section lands without its per-wave master-table row. Add
   both in the same edit.
4. **A new compose service changes the integration suite's prerequisites.** Whatever the broker decision says, the suite must
   either skip bus facts with a named reason or fail loudly — not pass because nothing was listening.
5. **The deterministic stub must keep working.** Every existing agent fact runs against `DeterministicAgentModelClient` with no
   broker; a bus that makes the stub path require RabbitMQ breaks 8 test files' premise.
6. **`PIQ:Agents:Enabled` gates every turn** and is `false` in `appsettings.json`, `true` in Development. A bus test that
   forgets it proves nothing and says so nowhere.
7. **Enums travel as names** over HTTP (`PiqClientJson`); a broker message needs its own serializer decision — do not let
   Newtonsoft and System.Text.Json disagree about an agent role's name (Hangfire's Newtonsoft pin is `DEC-019`).
8. **`.env` is untracked and `.env.example` is tracked** — broker credentials follow the same rule (check 7 of the seam script).
9. **The system of record is currently empty** (0 opportunities after the suite's cleanup). A pipeline demo must seed its own
   recorded facts through the existing write paths rather than inventing them.
10. **Warning-as-error is on** (`Directory.Build.props`): an unused `using` or an undocumented public member on a new package
    boundary fails the build, which is the gate working.

## 8. Definition of Done for this group

`AGENTS.md` §9 and §7's seam list, plus, for these two waves:

- **The item block exists** — `WAVE-2.1`/`WAVE-2.2` sections in the backlog with their master-table rows, work items
  `WI-0116`-onward carrying acceptance criteria, and their statuses moved to `DONE` only with evidence.
- **The package decision is recorded** with version, licence (quoted from the chosen version), delivery mechanism and disposal
  story, and the human sign-off it requires.
- **The broker is in the container group** with a pinned image, a healthcheck, and credentials that exist only in `.env`. The
  secret scan stays clean and the publish is re-measured if anything served changes.
- **One round trip is proven through the broker** by an integration fact, and the deterministic in-process path still runs
  without one — or a recorded decision states the broker is required and says what happens when it is absent.
- **The guardrail and the audit row still hold on the bus path** — a fact proves a score write is refused and a turn is
  recorded, whichever transport carried it.
- **No application or agent code references the broker's types**: the dependency is a PIQ interface.
- **`/api/agents/execute` tells the truth** — still `501` with a true reason, or implemented if decision 3 pulled `WI-0092` in;
  the stale `WI-0031`/`WI-0032` wording is gone either way.
- **Session closure**: `docs/validation/validation-index.md` § `WAVE-2.1..2.2` (numbers, not adjectives), a closure record,
  `current-handoff.md` + `handoff-history.md`, the next group's seed `docs/handoff/Wave-2-3-2-4-Kickoff.md`, and
  `pwsh -File tools/Verify-SessionSeam.ps1` exiting 0.

## 9. First three moves

1. **Declare the session and write the analysis before any code.** Turn `EPIC-201`/`EPIC-202` into work items from `WI-0116`
   (acceptance criteria, dependencies, tier), write the two wave sections *with* their master-table rows, and move the waves
   to `IN PROGRESS`. If the analysis shows `WAVE-2.2` needs `WI-0092` first, say so in the backlog rather than discovering it
   at the end.
2. **Take the five decisions in §3 in writing** (`DEC-096` onward), starting with the package and its licence, because the
   licence answer decides whether there is a wave at all.
3. **Stand up the broker and prove one round trip through it** — a message from one role's queue to another's consumer, with
   the envelope, the audit row and the guardrail fact all still true — before writing a single collaboration pipeline.
