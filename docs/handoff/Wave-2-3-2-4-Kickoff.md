# `WAVE-2.3..2.4` Kickoff · Historical Backtesting & Portfolio Risk Analytics

**Session**: `Session: Stage-2-Wave-2.3..2.4` — **grouped range, 2 waves** (`AGENTS.md` §7, recorded by `DEC-095`).
**Status**: **`DEFERRED`** — this brief is a seed, not an authorization. The group opens only when a human decision records
its Level-1 authorization, as `DEC-095` did for `WAVE-2.1..2.2`.
**Wave range**: `WAVE-2.3` (`EPIC-203`, Historical Backtesting Engine) … `WAVE-2.4` (`EPIC-204`, Multi-Domain Portfolio Risk
Analytics). **Item range**: **none yet** — this session's first act is the analysis that allocates from **`WI-0128`** in one
block (so it cannot collide with the completed `WI-0116`…`WI-0126` block or the `WI-0127` discovery).
**Predecessor**: `Session: Stage-2-Wave-2.1..2.2` (DONE 2026-11-26) — closure `docs/handoff/Wave-2-1-2-2.md`; evidence
`docs/validation/validation-index.md` § `WAVE-2.1..2.2`.

**Baseline handed over (2026-11-26, measured)**: Release **0 warnings / 0 errors** · unit **570 passed / 0 failed** ·
integration **125 passed / 0 failed** · seam **7 checks passed, exit 0** · SQL Server **47 tables / 8 applied migrations** ·
client publish **232 files / 46 052 928 B (43.92 MB)** · secret scan **232 files × 10 values → 0 hits** · SDK **11.0.100**
(`DEC-077`) · compose group `postgres` 5432, `catalog-mssql` 1434, **`rabbitmq` 5672**.

**Why these two waves are one session.** `DEC-095` grouped them because both consume recorded history and each is
independently shippable, so the session may split at `2.3` if it outgrows its budget. That split is decided **at the open**
and said out loud; it is not discovered at the end. `WAVE-2.4` may consume `WI-0103` (a recorded correlation) and
`WI-0104` (a simulated distribution or a recorded decline), both `PROPOSED` since `WAVE-1.18`.

## 1. Open the session like this

1. `AGENTS.md` §2, §4, §5, §6, §7, §8, §9 — this group is likely **Standard**-to-**Significant**: a backtest is a new
   platform analytic, not a screen.
2. `docs/handoff/decisions-log.md` — `DEC-035` (no client-side analytic number), `DEC-036`/`DEC-039` (evidence fingerprints,
   no clock in an identity), `DEC-064`/`DEC-072` (build the read the wave needs), `DEC-073` (delivery order),
   `DEC-090`–`DEC-094` (the workbench is read-only; every absence named), `DEC-096`–`DEC-101` (the bus and the
   evidence-reconciliation precedent).
3. `docs/backlog/backlog-index.md` § *Stage 2* — then write the `WAVE-2.3`/`WAVE-2.4` sections **with** their per-wave
   master-table rows (seam check 4 fails otherwise).
4. `docs/handoff/Wave-2-1-2-2.md` (what the previous group decided and what it deliberately left open).
5. The code you are extending: `src/PIQ.Domain/Analytics/` (`RecordedBarSeries`, `RecordedOptionChain`,
   `ForecastVarianceCalculator`, `MovingAverageSeries`), `src/PIQ.Application/Analytics/`, the bars and option-chain routes,
   `src/PIQ.Client.Shared/PiqChartPayloads.cs` / `PiqWorkbenchPayloads.cs`, and `src/PIQ.Client.Wasm/Pages/`.
6. `docs/architecture/PIQ-02-Agent-Message-Bus.md` only if the group uses the bus; `WAVE-2.3/2.4` do not need it.

Declare the session in the first answer:
`Session: Stage-2-Wave-2.3..2.4` · wave range `WAVE-2.3 … WAVE-2.4` · grouped range, 2 waves · item range **allocated by
move 1** · entry item: the analysis.

## 2. Scope and the questions the titles hide

| Wave | Title as backlogged | What it needs |
| :--- | :--- | :--- |
| `WAVE-2.3` | "Build a historical backtesting engine validating strategy setups against 10+ years of EOD data" | A **recorded** bar history. There is no bulk-history ingestion path today, `TradeBars` holds whatever the connectors recorded, and the system of record is empty after the suite's cleanup. "10+ years" is a **data-availability and procurement** question, not a loop. |
| `WAVE-2.4` | "Portfolio-level correlation heatmaps, sector concentration alerts and Greeks exposure" | A **platform-computed** correlation (`WI-0103`), recorded option contracts (`OptionContracts` exists but has **no ingestion path**), a portfolio/position model (none exists today) and sector concentration over a recorded sector field. |

Neither wave has a title that authorizes a package or a data provider (`DEC-046`, `DEC-061`, `DEC-096`). A backtest that
needs ten years of prices needs a **recorded source** or a recorded decision that it runs over what the platform recorded.

## 3. Day-one decisions, before the first line of code (record them as `DEC-102` onward)

1. **What a backtest is allowed to claim.** A backtest is an analytic the platform computes and records with its inputs,
   its window, its assumptions and an evidence fingerprint — not a number a screen computes. Decide the result shape
   (trades? returns? hit rate? drawdown?), the strategy definition (a recorded rule set, not a code callback), and what
   "validated" means. It must not become a prediction engine (`AGENTS.md` §1 non-goal).
2. **Where the history comes from.** Decide whether the wave ingests historical EOD bars through a provider-agnostic
   connector (a new provider capability and a **data-source decision**), or runs over the recorded `TradeBars` the
   platform already has, and states the limit. Do not claim "10+ years" without a recorded source; do not fabricate a
   series.
3. **The portfolio model.** `WAVE-2.4` needs positions, weights and a scope the platform does not have today. Decide
   whether a portfolio is a recorded entity (schema, migration, capability) or a derived view over recorded opportunities,
   and say what is absent rather than inventing a position. This is the largest decision in the group.
4. **Correlation and Greeks: compute where the platform can see the data.** `WI-0103` (a recorded correlation over many
   opportunities' bars) and `WI-0104` (a simulated distribution or a recorded decline) are the precedent items. A
   client-side correlation is `DEC-035`'s forbidden arithmetic; an option-chain exposure needs recorded contracts, which
   need an ingestion path.
5. **The screen is not the surface unless it can be honest.** The workbench is read-only (`DEC-090`) and every absence is
   named (`DEC-094`). Decide whether `2.3/2.4` add a **read + recorded analytic** proved by unit and integration facts, or
   also a client page; if the latter, `WI-0114`'s component-system question and `WI-0096`'s render evidence are still open.
6. **The bus is available, not compulsory.** `IAgentMessageBus` exists (`DEC-096`–`DEC-100`) and the in-process transport is
   the default. A backtest is not an agent turn; do not reach for the broker unless a decision says why.

## 4. What already exists (do not rebuild it)

* **Recorded market data reads**: `GET /api/opportunities/{id}/bars?take=&window=` (platform moving average with per-point
  evidence, `WI-0102`), `GET …/option-chain` (recorded contracts + Greeks, `WI-0038`), `GET …/attribution`,
  `GET …/expectations`, `GET …/metrics|dimensions`, the screening page read.
* **Pure platform analytics**: `RecordedBarSeries`, `RecordedOptionChain`, `MovingAverageSeries`,
  `ForecastVarianceCalculator`, the MOIF scorer and expectation governance. They are the pattern a backtest and a
  correlation must follow: compute on the platform, record the inputs and an evidence fingerprint, serve the result.
* **The client**: package-free shell, the Category B components, the four read-only workbenches, the charting stack
  (`DEC-068`/`DEC-069`/`DEC-072`), Mermaid (`DEC-083`). A new screen composes these; it does not add a second visual system
  without `DEC-069`'s shape (version, licence, delivery, disposal).
* **The agent bus** (`WAVE-2.1`) and the collaboration protocol (`WAVE-2.2`) — present and tested; not required by this
  group.
* **The container group** — postgres, catalog-mssql and rabbitmq; the system of record stays on the host SQL Server.

## 5. Design constraints that bind this group

1. **A number on a screen is a number the platform recorded** (`DEC-035`). A backtest result, a correlation, an exposure
   and a concentration alert are platform analytics with evidence, not client arithmetic.
2. **Every absence is named** (`DEC-090`, `DEC-094`). "No recorded history", "no position model", "no ingested option
   chain" are sentences on the page, not blank panels.
3. **No fabricated history, benchmark or performance claim** (`AGENTS.md` §4). If the data is not recorded, the wave says
   so and logs the ingestion/data-source item.
4. **A package, a data provider and a schema are decisions** (`AGENTS.md` §4/§5). Record version, licence, delivery,
   disposal; a migration is a `Significant` change with its own assessment.
5. **Provider-agnostic ingestion** (`AGENTS.md` §8). Historical bars arrive through a connector abstraction, normalized
   into the canonical model, never through a bespoke provider call in a page or a controller.
6. **No secret in the repository or the bundle** (`DEC-062`). `.env` holds values; `.env.example` holds placeholders.
7. **A read or route the group needs is built inside it** (`DEC-064`, `DEC-072`) or logged `PROPOSED`; never stubbed into
   the client.
8. **Do not break the recorded guarantees**: the 501 agent route tells the truth (`WI-0121`), the deterministic agent path
   needs no broker, the workbench stays read-only unless a write path is authorized.

## 6. Environment & verified commands

```powershell
dotnet --version                                        # 11.0.100 — pinned by global.json (DEC-077)
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false   # 0 warnings, 0 errors
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit           # 570 passed / 0 failed at hand-over
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration    # 125 passed / 0 failed at hand-over
pwsh -File tools/Verify-SessionSeam.ps1                 # 7 checks passed, exit 0
```

The compose group must be up before the integration suite:

```bash
docker compose up -d
docker compose ps                       # postgres 5432, catalog-mssql 1434, rabbitmq 5672 — all healthy
Get-Content src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql -Raw |
  docker exec -i piq-postgres psql -U postgres -d piq_digital_memory -v ON_ERROR_STOP=1
```

The system of record is the **host** SQL Server (localhost,1433). A local API run needs the Windows Event Log provider
filtered out:

```powershell
$env:Logging__EventLog__LogLevel__Default='None'; $env:Logging__EventLog__LogLevel__Microsoft='None'
dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj --no-build -c Debug --urls http://localhost:5100
```

## 7. Traps that have already bitten

1. **`MSB3883 … \\.\pipe\…`** or `Build FAILED … 0 Error(s)` with no project output: build with
   `--disable-build-servers -m:1 -nodeReuse:false`.
2. **`dotnet test` cannot start the VSTest host** (`Win32Exception (5)`): the gate is `tools/Run-PiqTests.ps1` (`DEC-050`);
   build **Debug** first and read the printed timestamp.
3. **`Verify-SessionSeam.ps1` check 4 fails** if a `### Wave 2.x` section lands without its master-table row. Add both in
   the same edit. The script now understands grouped session ids (`Stage-2-Wave-2.1..2.2`).
4. **The system of record is empty after the suite's cleanup.** A backtest demo must seed its own recorded facts through
   the existing write paths, or run over a fixture the wave records — never invent a series.
5. **The recorded history is only what the connectors wrote.** `TradeBars` is not a ten-year archive; check the row count
   before promising a window.
6. **`OptionContracts` has no ingestion path.** Greeks exposure needs contracts; the chain read is correct over an empty
   table and says so.
7. **Warning-as-error is on** (`Directory.Build.props`): an unused `using` or an undocumented public member on a new
   boundary fails the build.
8. **MassTransit 8.5.7 + RabbitMQ.Client 7.2.0 only support durable, non-exclusive, non-auto-delete queues** on this send
   path (`docs/architecture/PIQ-02-Agent-Message-Bus.md` §11). Not this group's concern, but do not change the bus
   topology without reading that section.
9. **The integration host still starts Hangfire** (`WI-0127`, `PROPOSED`): a test host's scheduler override is composed too
   late. It slows a host and writes to the system of record; it is not a bus or backtest defect.
10. **`PIQ:Agents:Bus:Transport`** is `inprocess` in `appsettings.json` and `rabbitmq` in Development; nothing connects
    until first use. A test that resolves the bus may connect — say which transport the fact needs.

## 8. Definition of Done for this group

`AGENTS.md` §9 and §7's seam list, plus, for these two waves:

* **The item block exists** — `WAVE-2.3`/`WAVE-2.4` sections in the backlog with their master-table rows, work items from
  `WI-0128` carrying acceptance criteria, and their statuses moved to `DONE` only with evidence.
* **Every analytic is a platform analytic** — computed on the platform, recorded with its inputs, its window and an
  evidence fingerprint; no client-side number; every unrecorded input is a named absence.
* **The data question is answered in writing** — what history the platform actually holds, where more would come from, and
  what the wave will not claim. No "10+ years" without a recorded source.
* **The portfolio question is answered in writing** — a recorded portfolio model or a recorded decision that `2.4` delivers
  only the analytics its recorded inputs allow.
* **The client stays honest** — if a screen is added, it reads served numbers, names its absences, and is proved by unit +
  host facts (`DEC-091`), not by a browser claim.
* **No secret, no fabricated measurement** — the secret scan stays clean; a cost claim is measured with its command.
* **Session closure** — `docs/validation/validation-index.md` § `WAVE-2.3..2.4` (numbers, not adjectives), a closure record,
  `current-handoff.md` + `handoff-history.md`, the next group's seed `docs/handoff/Wave-3-1-3-2-Kickoff.md`, and
  `pwsh -File tools/Verify-SessionSeam.ps1` exiting 0.

## 9. First three moves

1. **Write the analysis before any code.** Read `TradeBars`, `OptionContracts`, `CompanyProfile`/`IndustryProfile` and the
   existing bars/chain reads; count what is recorded; turn `EPIC-203`/`EPIC-204` into work items from **`WI-0128`**, with
   acceptance criteria and tiers, and write the two wave sections *with* their master-table rows. Move the waves to
   `IN PROGRESS`.
2. **Take the day-one decisions in §3 in writing** (`DEC-102` onward), starting with "what is a backtest allowed to
   claim" and "where does ten years of history come from", because those answers decide whether `2.3` exists in that form.
3. **Build the recorded read/analytic before any screen** — one bar-history read with its evidence and one backtest
   result over a seeded fixture, or a recorded correlation over recorded bars — and prove it with unit + integration facts.
   A screen over a number the platform cannot reproduce is the failure this ordering exists to prevent.
