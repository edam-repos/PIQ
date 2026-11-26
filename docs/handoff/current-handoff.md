# PIQ Current Handoff

*Single entry point for resuming work. Updated at the end of every session.*

**Commit practice.** The agent commits its own verified work as part of each increment — build 0/0, both suites green, seam
passing, and a message naming the work item (`DEC-048`, `AGENTS.md` §4). `git push`, history rewrites and schema drops still
need a human decision. If `git status` is dirty at a handoff, treat that as a defect in the handoff, not as pending approval.

| Field | Value |
| :--- | :--- |
| **Session** | `Session: Stage-2-Wave-2.1..2.2` |
| **Wave range covered** | `WAVE-2.1` … `WAVE-2.2` — grouped range of **2 waves**, decided up front by `DEC-095`: the bus exists for the pipelines, and one architecture decision (transport, envelope, identity, delivery) covers both |
| **Work-item range** | `WI-0116` … `WI-0126` (+ `WI-0127` discovery, `PROPOSED`) — eleven items allocated in one block by this session's analysis |
| **Wave status** | **`DONE`** — `WAVE-2.1` (bus) and `WAVE-2.2` (collaboration) closed 2026-11-26. **Stage 2.1/2.2 complete; `Stage-2-Wave-2.3..2.4` is `DEFERRED` until its own authorization** |
| **Last updated** | 2026-11-26 |
| **Completed in this session** | The PIQ-owned message bus and its RabbitMQ transport · RabbitMQ in the compose group · at-least-once delivery with a bounded duplicate window · one broker round trip with the guardrail and audit row intact · `AgentBusTurnPump` · the truthful agent `501` · the two-round collaboration protocol with a recorded outcome · six decisions (`DEC-096`…`DEC-101`) · **+41 unit / +4 integration facts** · one package, one compose service, no migration, no route change |
| **Next work item** | **`Session: Stage-2-Wave-2.3..2.4`** — wave range `WAVE-2.3 … WAVE-2.4`, grouped range of 2 waves, seed `docs/handoff/Wave-2-3-2-4-Kickoff.md`. Status: **`DEFERRED` — it needs a Level-1 authorization decision before it opens.** **Item range: none yet**; its first act is the analysis that allocates `WI-0128` onward. No item is `READY` today; the carry-over list is §5 |

---

## 1. State of the Delivery

| WI | Title | Status | Evidence |
| :--- | :--- | :--- | :--- |
| `WI-0116` | The PIQ-owned agent message bus contract, options and in-process adapter | `DONE` | `src/PIQ.AgentEngine/Bus/` — `IAgentMessageBus`, `AgentBusOptions`, `AgentMessageLedger`, `InProcessAgentMessageBus`; `PIQ.AgentEngine` references no broker package; **18 cases** in `AgentMessageBusTests`; `DEC-097` |
| `WI-0117` | The broker transport — MassTransit 8.5.7 over RabbitMQ — behind the contract | `DONE` | `src/PIQ.Messaging.RabbitMq/` (five files) — the only project that references MassTransit; `AgentMessageEnvelope.TryRestore` verifies the content-derived identity; **9 cases** in `AgentBusWireCodecTests`; `DEC-096`/`DEC-099` |
| `WI-0118` | RabbitMQ in the container group, credentials only in `.env` | `DONE` | `compose.yaml` `rabbitmq:4.1.8-alpine` (healthcheck, 5672, `piq_rabbitmq`), `.env.example` placeholders, `docker compose ps` healthy, secret scan 0 hits; `docs/architecture/PIQ-04-Container-Environment.md` |
| `WI-0119` | At-least-once delivery: duplicate recognition, backpressure, disposal | `DONE` | Duplicate admitted once in unit and broker facts; bounded `Wait` channels; `DisposeAsync` stops the bus and completes subscriptions; `DEC-097`, `PIQ-02-Agent-Message-Bus.md` §6 |
| `WI-0120` | One broker round trip proven, guardrail and audit row intact | `DONE` | `RabbitMqAgentBusHostTests.ARequestCrossesTheBrokerAndComesBackAsARecordedTurn` — preserved `MessageId`/`CorrelationId`/`EvidenceFingerprint`/`Fingerprint`, one `AgentTurnRecord`, `Analytics.Execute` refused, toolbox = five read tools; absent-broker fact names `docker compose up -d` |
| `WI-0121` | `/api/agents/execute` tells the truth about why it is `501` | `DONE` | Detail names `WI-0092`/`WI-0095`/`WI-0091`, no `WI-0031`/`WI-0032`; `SecurityPipelineTests.ExecuteAgent_WithAgentExecuteCapability_PassesAuthorization` pins it; startup log reports transport without a credential |
| `WI-0122` | `AgentBusTurnPump` — the loop a hosted service will drive (`WI-0092` stays out) | `DONE` | `src/PIQ.AgentEngine/Bus/AgentBusTurnPump.cs`; **2 cases** in `AgentBusTurnPumpTests`; no hosted service registration; `DEC-100` |
| `WI-0123` | Collaboration request, participant and outcome contracts | `DONE` | `src/PIQ.AgentEngine/Collaboration/AgentCollaborationRequest.cs` + `AgentCollaborationOutcome.cs`; **8 cases** for validation, sorting and fingerprint stability; no write/stance field |
| `WI-0124` | The two-round evidence reconciliation protocol | `DONE` | `AgentCollaborationCoordinator`; facts for consensus, round-two recovery, `QuorumOnly`, `NoQuorum`; `DEC-101` |
| `WI-0125` | The collaboration outcome is recorded through an audit sink | `DONE` | `IAgentCollaborationAuditSink` + `InMemoryAgentCollaborationAuditSink`; one outcome per completed negotiation; a cancelled negotiation records nothing |
| `WI-0126` | The pipeline proven through the broker and the in-process bus | `DONE` | Broker fact: two pumps, `Consensus`, two turn rows, one outcome; the same protocol runs over the in-process bus; the eight pre-existing agent test files unchanged |
| `WI-0127` | The integration host's scheduler override is composed after `AddPiqScheduling` reads it | `PROPOSED` | Every integration host still registers Hangfire and starts a job server; the base factory's comment claims the opposite. Fix: resolve `SchedulingOptions` lazily or register from a resolved options object. Pre-existing; discovered while proving the bus |

Full evidence record: `docs/validation/validation-index.md` (`WAVE-2.1..2.2` section). Wave closure: `docs/handoff/Wave-2-1-2-2.md`.
Decisions: `DEC-096` … `DEC-101` in `docs/handoff/decisions-log.md`. Architecture: `docs/architecture/PIQ-02-Agent-Message-Bus.md`.

## 2. Verification Commands

```powershell
dotnet --version                                 # 11.0.100 — pinned by global.json (DEC-077)
dotnet build PIQ.slnx -c Release                 # 0 warnings, 0 errors                    → verified 2026-11-26

# A build server is not required. If a sandbox denies the pipes the default build servers use, the whole solution
# builds in-process — `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` (verified
# 0/0 on 11.0.100, 2026-11-26). A denied pipe otherwise shows up as MSB3883 or as
# "Build FAILED … 0 Error(s)" with no project output.
# `dotnet test` CANNOT start the VSTest host (Win32Exception (5) at Process.GetOrOpenProcessHandle — a process-handle
# denial, not a pipe); the supported gate is tools/Run-PiqTests.ps1 (WI-0073, DEC-050), which runs the tests in-process.
# It executes tests/<Suite>/bin/Debug/net10.0, so BUILD DEBUG FIRST and read the printed build timestamp — a green
# Release build plus a stale Debug folder reports yesterday's numbers.
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit          # 570 passed / 0 failed → verified
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration   # 125 passed / 0 failed → verified

dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj       # http://localhost:5100 (Development)
dotnet run --project src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj   # http://localhost:5002
pwsh -File tools/Verify-SessionSeam.ps1                     # 7 checks passed, exit 0
```

**Starting the API under a confined sandbox.** The default logging stack includes the Windows Event Log, whose source write
is denied here, so the host aborts at its first log line with `Win32Exception (5)`. Filter that provider out for a local run:

```powershell
$env:Logging__EventLog__LogLevel__Default='None'; $env:Logging__EventLog__LogLevel__Microsoft='None'
dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj --no-build -c Debug --urls http://localhost:5100
```

The client reads its API address from `wwwroot/appsettings.json` (`PiqApi:BaseAddress`); the API allows
`http://localhost:5002` through `PIQ:Cors:AllowedOrigins` in `appsettings.Development.json` and logs the allowed origins at
startup. Sign in with the application token from `.env` (`PIQ_LOCAL_DEV_APPLICATION_TOKEN`) plus a local identity
(`analyst` / `pm` / `admin` and their `PIQ_DEV_*_PASSWORD` values). Nothing in the bundle carries a secret — verified after
this wave by scanning all **232** published `wwwroot` files for each of the **10** non-trivial `.env` values (0 hits). No
chart, diagram or workbench asset comes from a CDN. Deep links are answered by the SPA fallback: `/dashboard/{id}` **200**,
`/surfaces/{id}` **200**, `/thesis-map/{id}` **200**, `/opportunities/{id}` **200**, `/workbench/screening` **200**,
`/workbench/memory` **200**, `/workbench/thesis/{id}` **200**, `/workbench/risk/{id}` **200**.

Database (SQL Server, integrated security, `PIQ_SystemOfRecord` — **47 tables, 8 applied migrations**; this wave added none):

```powershell
dotnet ef migrations list   --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
dotnet ef database update   --project src/PIQ.Infrastructure --startup-project src/PIQ.WebAPI --context SqlServerDbContext
sqlcmd -S localhost -d PIQ_SystemOfRecord -E -h -1 -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.tables;"
# Do NOT pass a `sa` password: the local system of record accepts no SQL login ("Login failed for user 'sa'").
```

Search engine, memory and the agent bus (the compose group) — **required by the integration tests**:

```bash
docker compose up -d                     # postgres 5432, catalog-mssql 1434, rabbitmq 5672, one-shot PIQ_Catalog init
docker compose ps                        # all long-running services healthy
Get-Content src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql -Raw |
  docker exec -i piq-postgres psql -U postgres -d piq_digital_memory -v ON_ERROR_STOP=1
docker exec piq-rabbitmq rabbitmqctl -q list_queues -p piq name messages   # 16 piq.agent.tests.* queues, 0 messages
```

The intelligence, workbench and agent surfaces, end to end (Development, `analyst` for reads, `pm` for writes):

```bash
curl -s ... /api/opportunities                                        # one recorded page the screening grid binds
curl -s ... /api/opportunities/{id}/metrics                          # live score, nothing persisted
curl -s ... /api/opportunities/{id}/metrics/dimensions               # the one on-demand scorecard read (DEC-093)
curl -s -X POST ... /api/opportunities/{id}/metrics/assessments      # Analytics.Execute: persist scores + evidence
curl -s ... /api/opportunities/{id}/bars?take=250&window=50          # recorded sessions + platform MA-50 line (WI-0102)
curl -s ... /api/opportunities/{id}/option-chain                     # recorded contracts + Greeks (WI-0038, Workbench 3)
curl -s ... /api/opportunities/{id}/attribution                      # latest + history (read by WI-0037)
curl -s ... /api/opportunities/{id}/expectations                     # governance state; the recorded bands (Workbench 1/3)
curl -s -X POST ... /api/opportunities/{id}/expectations             # Thesis.Modify: record the measure (no client path yet: WI-0112)
curl -s -X POST ... /api/opportunities/{id}/expectations/{eid}/outcome   # Thesis.Modify: record what happened
curl -s ... /api/events/metadata?opportunityId={id}                  # jsonb rows, per opportunity
curl -s -X POST ... /api/events/{eventId}/recalibrate                # Analytics.Execute: four-step pipeline
curl -s ".../api/notifications?opportunityId={id}&take=20"           # Opportunity.Read: scoped (DEC-067)
curl -s -X POST ... /api/memory/records                              # Thesis.Modify: write down a lesson
curl -s ".../api/memory/search?q=covered+call&take=10"               # the memory workbench's read (DEC-094)
curl -s ... /api/memory/records/{memoryRecordId}                     # metadata + fingerprints, no narrative (WI-0115)
curl -s ... /api/opportunities/{id}/forecast-variance                # Analytics.Execute: what the forecast got right
curl -s -X POST ... /api/opportunities/{id}/forecast-variance/calibration   # records the learning log in DIM
curl -s -X POST ... /api/agents/execute                              # 501: no hosted loop (WI-0092); the detail says so
```

## 3. What Exists Now

```
PIQ.slnx · global.json (SDK 11.0.100 / latestPatch, DEC-077) · Directory.Build.props (C# 13, nullable,
                          warnings-as-errors) · compose.yaml (postgres, catalog-mssql, rabbitmq) · .env.example
src/PIQ.Domain/          Models (28 canonical files) · Security · Connectors
                         Interfaces (… IOpportunityBarRepository, IOptionChainRepository)
                         Analytics/ (… RecordedBarSeries, RecordedOptionChain, ForecastVarianceCalculator,
                                     MovingAverageSeries (WI-0102))
src/PIQ.Client.Shared/   package-free (DEC-061): Opportunity/Thesis/Metrics/Expectation/Event/Bar/Attribution/
                         OptionChain contracts, PiqClientJson (camelCase + name-only enums), PiqApiClient
                         (14 read methods), PiqResult, PiqCredentials, PiqSessionState, PiqAgentDrawerState,
                         PiqScoreScale/PiqScoreTone, PiqChartGeometry, PiqChartPayloads, PiqDiagramPayloads,
                         PiqTimeline, PiqDimensionLabels, PiqWorkbenchPayloads, PiqScreeningPayloads, PiqMemoryPayloads
src/PIQ.AgentEngine/     Model/ · Channels/ · Audit/ (turn + collaboration sinks) · Guardrails/ · Roles/ · Tools/ ·
                         Runtime/ · Bus/ (IAgentMessageBus, AgentBusOptions, AgentMessageLedger,
                                    InProcessAgentMessageBus, AgentBusTurnPump) ·
                         Collaboration/ (request, participant, outcome, coordinator) · AddPiqAgentEngine
src/PIQ.Messaging.RabbitMq/  MassTransit 8.5.7 + MassTransit.RabbitMQ 8.5.7 (DEC-096):
                         MassTransitAgentMessageBus · AgentBusWireEnvelope · AgentBusWireCodec ·
                         RabbitMqBusOptions · AddPiqRabbitMqAgentBus
src/PIQ.Infrastructure/  Security/ · Persistence/ (SqlServerDbContext, 23 entity configurations, 8 migrations) ·
                         Repositories/ … · Search/ · Catalog/ · Configuration/ · Connectors/
src/PIQ.Application/     AddPiqApplication · Opportunities/ · Financials/ · Thesis/ · Scheduling/ · Analytics/ · Memory/
src/PIQ.WebAPI/          Program.cs (security, CORS, persistence, agents + bus transport, search, catalog, connectors,
                                     scheduler; the 501 names WI-0092/95/91) · Security/ · Contracts/ · Scheduling/ ·
                         Endpoints/ (Opportunity, Thesis, Analytics, Attribution, Expectation, EventIntelligence,
                                     Memory, ForecastVariance, BarSeries, OptionChain)
src/PIQ.Client.Wasm/     Layout/ · Shared/ · Components/ · Pages/ · wwwroot/js (price chart, mermaid, vendored assets)
tests/PIQ.UnitTests/     570 tests (+41 this wave: the bus, ledger, options, wire codec, pump, collaboration)
tests/PIQ.IntegrationTests/ 125 tests (+4 this wave: broker round trip, duplicate, negotiation, absent broker)
docs/architecture/       PIQ-02 (×2 + the new Agent-Message-Bus), PIQ-04, PIQ-05, PIQ-06, PIQ-07
tools/                   Verify-SessionSeam.ps1 · Run-PiqTests.ps1 · piq-test-runner/
docs/handoff/            Wave closures … Wave-1-20, Wave-2-1-2-2; kickoffs … Wave-2-3-2-4; decisions-log (DEC-001 … DEC-101)
```

## 4. Deliberate Scaffold Behaviour (do not mistake for a defect)

- **The bus is a transport, not a runtime.** `IAgentMessageBus` carries envelopes; `AgentBusTurnPump` runs a role's turns
  and must be driven. Nothing starts it in the API, so the engine is composed but idle and `POST /api/agents/execute` is
  `501` — now with the true reason (`WI-0092`/`WI-0095`/`WI-0091`, `DEC-100`).
- **The in-process path is the default and needs no broker.** `PIQ:Agents:Bus:Transport` is `inprocess` in
  `appsettings.json`; Development configures `rabbitmq`, which connects lazily on first use. The eight pre-existing agent
  test files run without a broker.
- **Delivery is at-least-once** (`DEC-097`). A repeated `MessageId` is admitted once per process within a 4 096-entry window;
  beyond it a redelivery runs again and writes a second audit row with the same correlation. No exactly-once claim exists.
- **Queue topology is durable only.** Non-durable/auto-delete/exclusive receive endpoints break every later send with
  MassTransit 8.5.7 + RabbitMQ.Client 7.2.0 (`ObjectDisposedException: SemaphoreSlim`); the bus uses the standard durable
  topology and the test host reuses `piq.agent.tests` (`PIQ-02-Agent-Message-Bus.md` §11).
- **A broker message cannot express a write.** The envelope has no tool, capability, credential, score or order field; the
  turn crosses the same executor and audit row; tools are reachable only through the guardrail (`DEC-099`).
- **Consensus is evidence grounding, not agreement** (`DEC-101`). A participant is grounded when its reply is attached to
  the requested recorded evidence; the coordinator never parses a stance or a number out of prose. A failed negotiation is
  recorded; a cancelled one is not.
- **Nothing runs a role's loop in the host** (`WI-0092`), turns are not durable (`WI-0095`), and there is no rate budget
  (`WI-0091`). All three stay `PROPOSED`.
- **The client has no data of its own.** Every number on screen came from the API; an empty list is a named empty state,
  a failed call its own reason. No fixtures, no samples, no client-side scores (`DEC-035`).
- **The workbench cannot write** (`DEC-090`). Every control is a link, the drawer button, the screening filter/sort or the
  memory search form; the thesis workbench says authoring is `WI-0112`.
- **The scenario panel is recorded, not authored** (`DEC-092`); the screening grid is not a screening engine (`DEC-093`);
  the memory snippet is text, never markup (`DEC-094`); the catalogue viewer is a named absence (`WI-0113`).
- **Sign-in needs two credentials.** `PIQ:Security:RequireApplicationToken` is `true` in every environment, so the gateway
  wants the application token *and* the bearer token; a refresh signs you out by design; no token in `localStorage`.
- **CORS is empty by default.** `appsettings.json` ships `PIQ:Cors:AllowedOrigins: []`; only Development names
  `http://localhost:5002`.
- **A memory record's narrative is not served** (`WI-0115`); the search snippet is the only place its words reach the
  browser.
- **The integration host starts Hangfire** (`WI-0127`, `PROPOSED`) because `AddPiqScheduling` reads configuration at
  registration, before the test host's override is composed. It is a real defect, not a property of the suite's design.
- **The system of record was empty during the host checks.** The integration suite seeds and cleans its own data.
- **A local API run needs the Event Log provider filtered out** (see §2): the sandbox denies the source write and the host
  aborts on its first log line. Environment constraint, not a product defect.

## 5. Next Steps

**The next session is `Session: Stage-2-Wave-2.3..2.4`**, and it is **`DEFERRED`**: it opens only when a human decision
records its Level-1 authorization, as `DEC-095` did for `WAVE-2.1..2.2`. Its seed is
`docs/handoff/Wave-2-3-2-4-Kickoff.md`.

| Session | Waves | State |
| :--- | :--- | :--- |
| `Stage-2-Wave-2.3..2.4` | historical backtesting + portfolio risk analytics | **`DEFERRED`** — next; seed `docs/handoff/Wave-2-3-2-4-Kickoff.md`; may split at `2.3` |
| `Stage-3-Wave-3.1..3.2` | ML engine + calibration loop | `DEFERRED` |
| `Stage-3-Wave-3.3` | Docker/AKS deployment — the wave that makes the app hosted | `DEFERRED` |

**`WAVE-2.3`/`WAVE-2.4` have no work items.** Their session opens with the analysis that creates them from **`WI-0128`**
(the `WI-0127` discovery holds the id before it) and writes the two sections *with* their master-table rows.

Carry-over candidates, unchanged and still `PROPOSED` (not in the four sessions' scope): `WI-0127` (the test-host scheduler
override), `WI-0112` (the thesis write path), `WI-0113` (a catalog read), `WI-0115` (the memory narrative), `WI-0114` (the
component-system procurement), `WI-0109` (the recorded assumption dependency), `WI-0110` (the recorded event→expectation
link), `WI-0111` (a trimmed Mermaid build), `WI-0108` (the stale migration count), `WI-0107` (the README's stale delivery
state and test command), `WI-0106` (the 5.08 MB Plotly wrapper assembly), `WI-0103` (a recorded correlation), `WI-0104` (a
simulated distribution, or a decision to decline it), `WI-0101` (the domain assembly in the bundle), `WI-0096`
(component-render assertions), `WI-0097` (a deployed client's application credential), `WI-0091`, `WI-0092`, `WI-0093`,
`WI-0094`, `WI-0082`, `WI-0084`, `WI-0087`, `WI-0088`, `WI-0090`, `WI-0071`–`WI-0072`, `WI-0074` and `WI-0041`–`WI-0043`.
`WI-0103` and `WI-0104` are the ones `WAVE-2.4` is most likely to consume.

Deferred, not scheduled: a real Entra ID tenant (`DEC-017`), the PIQ 07 §6 stock-price prediction request (`WI-0068`), the
agent runtime (`DEC-046`), and the rest of the presentation stack (MudBlazor, Tailwind, bUnit — `DEC-061`/`DEC-089`/`WI-0114`).

## 6. Open Risks & Dependencies

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| The MassTransit 8.5.7 package decision awaits human ratification (`AGENTS.md` §4) | A package with licensing impact is in the build before a signature | `DEC-096` records version, licence (quoted from the manifest), delivery and disposal; reversible by removing one project reference and one compose service |
| Non-durable / auto-delete / exclusive queues are unusable with the pinned transport | A future bus configuration could hit `ObjectDisposedException: SemaphoreSlim` in `QueueDeclareAsync` | The standard durable topology is the only one used; recorded in `PIQ-02-Agent-Message-Bus.md` §11 |
| Delivery is at-least-once, not exactly-once | A redelivery beyond the 4 096-entry window runs a turn twice | `DEC-097`; the duplicate is visible as a second audit row with the same correlation, not hidden |
| Nothing pumps the bus in the host (`WI-0092`) | The bus runs no turn until a pump is driven | `AgentBusTurnPump` is the loop a hosted service will drive (`DEC-100`); the route stays `501` with the true reason |
| A real model cannot be called (`DEC-046` open) | Agent explanations remain the deterministic stub's placeholder | The seam, bus, pump, guardrail and audit row are complete and proven; a provider is an adapter plus a decision |
| No rate budget (`WI-0091`) and no durable turns (`WI-0095`) | A provider would be billed per turn with no ceiling; turns vanish on restart | Both stay `PROPOSED` and are named in the `501` detail |
| The collaboration consensus is evidence grounding, not agreement (`DEC-101`) | A reader expecting an opinion vote sees a grounding status | The outcome and the page say what was reconciled; a semantic stance needs a structured-output runtime |
| The integration host still starts Hangfire (`WI-0127`) | Slower hosts, shared-DB job writes, a base factory comment that is false | Logged `PROPOSED`; the fix changes production registration, so it is its own item |
| The next group has no data for its own premise | "10+ years of EOD" has no recorded source; `OptionContracts` has no ingestion path | `docs/handoff/Wave-2-3-2-4-Kickoff.md` §2–§3 makes the data question the first decision |
| No component system is approved (`DEC-061`, restated by `DEC-089`) | Every future screen is hand-written and each wave re-litigates the procurement | `WI-0114` asks for an approval or a decision that the hand-written arm is the standard |
| The client's "it renders" claim rests on build + unit + host facts, not a browser | A rendering defect would not be caught by the suite | `WI-0096`; `DEC-091` records the limit |
| `dotnet test` cannot start the VSTest host under this sandbox | VSTest aborts before a test runs | `tools/Run-PiqTests.ps1` (`DEC-050`); build Debug first and read the timestamp |
| The default `dotnet build` uses named-pipe helpers the sandbox can deny | `MSB3883` or "Build FAILED … 0 Error(s)" with no diagnostic | `--disable-build-servers -m:1 -nodeReuse:false` — verified 0/0 |
| The API cannot start with the default logging stack under this sandbox | `Win32Exception (5)` before the host listens | Filter the Event Log provider for a local run (§2); the integration suite is unaffected |
| The vendored Mermaid engine is 5 537 838 B raw / 1 188 818 B brotli | The diagram page downloads ~1.13 MB before it draws | Intended and measured (`DEC-083`), loaded lazily; `WI-0111` is the smaller build |
| The Plotly wrapper assembly is 5 082 393 B (852 728 brotli) | Every analyst downloads ~0.85 MB compressed | `WI-0106` (`PROPOSED`) |
| `OptionContracts` has no ingestion path | `/surfaces/{id}` and Workbench 3 show the empty-chain note | The read is correct over an empty table |
| No recorded correlation or simulation | The two `WI-0038` surfaces that would imply one are absent | `WI-0103`, `WI-0104`; the recorded bands are drawn instead |
| A deployed browser client cannot hold the application token | The sign-in form asks an analyst for a shared secret | `WI-0097` |
| CORS allow-list is configuration | A new client origin fails as a browser network error | Logged at startup; `ClientCorsTests` pin allow/deny |
| The system of record is empty after the suite's cleanup | A demo must seed its own recorded facts | `CanonicalSeed` and the existing write paths; never invent a series |
| Edam is patched in place (`DEC-014`) | An upstream upgrade drops streaming | Re-apply the recorded edits or upstream them; the catalog suite is the check |
| Hangfire's serializer is Newtonsoft, pinned at 13.0.4 (`DEC-019`) | Dropping the pin reintroduces `NU1903` | The pin carries a comment naming the decision |

## 7. Discovered Items Logged, Not Executed

`WAVE-2.1..2.2` logged one `PROPOSED` item and absorbed nothing else. **`WI-0127`** — the integration host's
`PIQ:Scheduling:Enabled=false` is composed after `AddPiqScheduling` reads configuration at registration, so a test host still
starts Hangfire; confirmed while proving the bus, and the fix changes production registration. Still `PROPOSED` from earlier
waves: `WI-0112`, `WI-0113`, `WI-0114`, `WI-0115`, `WI-0111`, `WI-0110`, `WI-0109`, `WI-0108`, `WI-0107`, `WI-0106`,
`WI-0104`, `WI-0103`, `WI-0101`, `WI-0097`, `WI-0096`, `WI-0095`, `WI-0094`, `WI-0093`, `WI-0092`, `WI-0091`, `WI-0090`,
`WI-0088`, `WI-0087`, `WI-0084`, `WI-0082`, `WI-0074`, `WI-0071`–`WI-0072` and `WI-0041`–`WI-0043`. See
`docs/backlog/backlog-index.md`.
