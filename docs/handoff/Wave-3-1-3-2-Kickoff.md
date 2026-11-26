# `WAVE-3.1..3.2` Kickoff · Statistical ML Engine & Automated Strategy Calibration

**Session**: `Session: Stage-3-Wave-3.1..3.2` — **grouped range, 2 waves** (`AGENTS.md` §7, planned by `DEC-095`).
**Status**: **`DEFERRED`** — this brief is a seed, not an authorization. The group opens only when a human decision records
its Level-1 authorization, as `DEC-095`/`DEC-102` did for the two Stage-2 groups.
**Wave range**: `WAVE-3.1` (`EPIC-301`, Statistical Machine Learning Engine) … `WAVE-3.2` (`EPIC-302`, Automated Strategy
Calibration Engine). **Item range**: **none yet** — this session's first act is the analysis that allocates from **`WI-0140`**
in one block (the Stage-2 blocks ended at `WI-0139`).
**Predecessor**: `Session: Stage-2-Wave-2.3..2.4` (DONE 2026-11-26) — closure `docs/handoff/Wave-2-3-2-4.md`; evidence
`docs/validation/validation-index.md` § `WAVE-2.3..2.4`.

**Baseline handed over (2026-11-26, measured)**: Release **0 warnings / 0 errors** · unit **614 passed / 0 failed** ·
integration **138 passed / 0 failed** · seam **7 checks passed, exit 0** · SQL Server **47 tables / 8 applied migrations** ·
client publish **232 `wwwroot` files / 46 151 102 B (44.01 MB)** · secret scan **236 files × 10 values → 0 hits** · SDK
**11.0.100** (`DEC-077`) · compose group `postgres` 5432, `catalog-mssql` 1434, `rabbitmq` 5672.

**Why these two waves are one session.** `DEC-095` grouped them because the calibration loop consumes the engine's scores:
the engine's contract is the loop's input, and splitting them would open two sessions that both begin by deciding what a
score may claim. Unlike Stage 2, this group brings a **new package question** — the first since `DEC-096` — so the day-one
decisions are larger than the code. The group may split at `3.1` if the package decision or the modelling outgrows the
budget; decide that **at the open** and say it out loud.

## 1. Open the session like this

1. `AGENTS.md` §1, §2, §4, §5, §6, §7, §9 — `EPIC-301` is the wave where the **non-goal** ("not a prediction engine") is
   under the most pressure. Read §1 twice.
2. `docs/handoff/decisions-log.md` — `DEC-035` (no client-side analytic number), `DEC-036`/`DEC-039` (evidence fingerprints,
   no clock in an identity), `DEC-046` (the agent model seam is a deterministic stub; a real model is an adapter plus a
   decision), `DEC-055`…`DEC-060` (the DIM calibration loop and the MOIF score writes), `DEC-090`–`DEC-094` (read-only
   workbench, every absence named), `DEC-096` (the shape a package decision must take), `DEC-103`/`DEC-104` (what a replay may
   claim, and what history the platform actually holds).
3. `docs/backlog/backlog-index.md` § *Stage 3* — then write the `WAVE-3.1`/`WAVE-3.2` sections **with** their per-wave
   master-table rows (seam check 4 fails otherwise), and update the §2 summary rows.
4. `docs/handoff/Wave-2-3-2-4.md` — what the previous group decided, and the four items it deliberately left open
   (`WI-0136` bulk history, `WI-0137` portfolio model, `WI-0138` options ingestion, `WI-0139` a risk surface).
5. The code you are extending: `src/PIQ.Domain/Analytics/` (`BacktestEngine`, `CorrelationMatrix`, `MoifCompositeCalculator`,
   `MoifDimensionScorers`, `ForecastVarianceCalculator`), `src/PIQ.Application/Analytics/`, the metrics/assessment and
   forecast-variance routes, `src/PIQ.Domain/Models/OpportunityMetrics.cs`, `MemoryRecord`, and the DIM learning log the
   calibration route writes.
6. `docs/project-specifications.md` §2 — the locked Phase-1 baseline. **ML.NET is not in it**; a package is a decision.

## 2. Scope and the questions the titles hide

| Wave | Title as backlogged | What it actually needs |
| :--- | :--- | :--- |
| `WAVE-3.1` | "Introduce **ML.NET** for predictive risk scoring, confidence calibration, and analogue pattern discovery" | A **question the platform may answer without predicting prices**, a **training set it actually holds**, a **validation method** that is not the training set, and a **package decision** (ML.NET or a hand-written model). "Predictive" here can only mean *risk scoring with stated error*, never a price forecast. |
| `WAVE-3.2` | "Build adaptive model feedback loops automatically refining MOIF scoring weights based on DIM outcomes" | The MOIF weights are a **scoring contract** the whole platform reads. "Automatically refining" them changes business integrity (priority 3). Decide whether the loop **records a proposal a human applies**, or whether the weights become recorded, versioned and reversible — and who may change them. |

Neither wave has a title that authorizes a package, a training corpus or a score change (`AGENTS.md` §4, §5). A model fitted
on the 32 sessions `WAVE-2.3` measured is a result about the fixture; `WI-0136` (bulk history) is the prerequisite for any
claim that outlives the test data.

## 3. Day-one decisions, before the first line of code (record them as `DEC-110` onward)

1. **What a model may claim.** A model output is an analytic the platform computes, records with its inputs, its training
   window, its validation method, its error and an evidence fingerprint — and it is labelled an **estimate**, never a target
   or a recommendation. "Predictive risk scoring" means a score with a stated error, not a price. "Analogue pattern
   discovery" means recorded similar windows, not a forecast. State the non-goal in the wave section.
2. **The package question.** ML.NET (MIT at the current version — verify from the package manifest, not from memory) or a
   **hand-written, deterministic model** on the platform (ridge/logistic regression is a few hundred lines and needs no
   dependency). Record version, licence, delivery and disposal in the `DEC-096` shape; a hand-written model is a decision
   too, because it trades a package for arithmetic the platform must test.
3. **The training set and the validation split.** Which recorded rows, over which window, split how (time-ordered, never a
   random shuffle that leaks the future), and what the platform does when there are too few rows. The coverage read from
   `WAVE-2.3` is the model's input contract.
4. **Where the model and its artifacts live.** A trained model is a **recorded artifact**: where is it stored (DIM? the
   catalog?), how is it versioned, and how does a read reproduce the number? A model file on a developer's disk is not a
   platform fact. ML.NET writes a `.zip`; a hand-written model writes coefficients — both need the same answer.
5. **The calibration loop's authority.** Does `3.2` change MOIF weights automatically, or record a proposal with its
   evidence for a human to apply? `AGENTS.md` §4 forbids an agent overriding quantitative MOIF scores; a loop that does it
   silently is the same act with a scheduler. Prefer a recorded proposal plus an explicit apply, with the weight version in
   the record.
6. **What is not in this group.** No deployment (`WAVE-3.3`), no second data provider (`WI-0136`), no portfolio
   (`WI-0137`), no new client page unless a decision says why (`DEC-108`'s precedent), and no hosted agent loop
   (`WI-0092` stays out).

## 4. What already exists (do not rebuild it)

* **The recorded-analytic pattern**: a pure calculator in `PIQ.Domain/Analytics/`, an application service that reads
  recorded rows, a thin route, a content-derived fingerprint and unit + integration facts. `WAVE-2.3/2.4` added four
  examples (`BacktestEngine`, `CorrelationMatrix`, `SectorConcentration`, `OptionChainExposure`) — copy the shape, not the code.
* **The MOIF scorer** (`MoifCompositeCalculator`, `MoifDimensionScorers`, `MoifScoringContracts`) and the recorded
  assessment write (`POST /api/opportunities/{id}/metrics/assessments`): the scores a calibration loop would propose to change.
* **The DIM learning log**: `ForecastVarianceCalculator` and `POST …/forecast-variance/calibration` already record what the
  forecasts got right. The outcomes `3.2` needs are recorded; check what the rows actually contain before promising a loop.
* **The deterministic agent path** (`DEC-046`) — a model seam with a stub. `WAVE-3.1` is **statistical**, not an LLM call:
  do not route it through the agent engine, and do not wake the bus for it.
* **The bus** (`WAVE-2.1`) exists and is not required here. A training run is not an agent turn.
* **The container group** — postgres, catalog-mssql, rabbitmq; the system of record stays on the host SQL Server.

## 5. Design constraints that bind this group

1. **A number on a screen is a number the platform recorded** (`DEC-035`). A model's score, error and weight proposal are
   platform analytics with evidence, not client arithmetic.
2. **Every absence is named** (`DEC-090`, `DEC-094`). "Too few recorded rows to train", "no validation window", "no recorded
   outcome" are sentences on the page, not blank panels.
3. **No fabricated performance claim** (`AGENTS.md` §4). A model's accuracy is measured on a recorded hold-out with the
   command that produced it; a number from a notebook is not evidence.
4. **A package and a schema are decisions** (`AGENTS.md` §4/§5). Record version, licence, delivery, disposal; a migration is
   a `Significant` change with its own assessment.
5. **Provider-agnostic** (`AGENTS.md` §8). A model reads the canonical rows; it does not call a provider.
6. **No secret in the repository or the bundle** (`DEC-062`). `.env` holds values; `.env.example` holds placeholders.
7. **Do not weaken the scoring contract silently.** A MOIF weight change must be versioned, recorded and reversible, and the
   read that used it must say which version it used.
8. **Do not break the recorded guarantees**: the 501 agent route tells the truth, the deterministic agent path needs no
   broker, the workbench stays read-only unless a write path is authorized.

## 6. Environment & verified commands

```powershell
dotnet --version                                        # 11.0.100 — pinned by global.json (DEC-077)
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false   # 0 warnings, 0 errors
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit           # 614 passed / 0 failed at hand-over
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration    # 138 passed / 0 failed at hand-over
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
3. **`Verify-SessionSeam.ps1` check 4 fails** if a `### Wave 3.x` section lands without its master-table row. Add both in
   the same edit. The script understands grouped session ids (`Stage-3-Wave-3.1..3.2`).
4. **The system of record is empty after the suite's cleanup.** A model demo must seed its own recorded facts through the
   existing write paths, or run over a fixture the wave records — never invent a series or a label.
5. **The recorded history is thin.** `WAVE-2.3` measured **32 sessions** in its own fixture; production `TradeBars` is
   whatever the connectors wrote. Check the row count before promising a training window (`WI-0136`).
6. **A random split leaks the future.** A time-series model splits **by time**; a shuffle is a defect the integration fact
   must catch, not a hyper-parameter.
7. **Warning-as-error is on** (`Directory.Build.props`): an unused `using` or an undocumented public member on a new
   boundary fails the build.
8. **A new package is a `Significant` decision** (`AGENTS.md` §4/§5): quote the licence from the manifest, name the version
   and the disposal, and keep it reversible. `DEC-096` is the template.
9. **Floating-point models are not bit-reproducible across machines** unless the seed, the runtime and the order are fixed.
   Either pin them or state the fingerprint is over the **inputs and the model artifact**, not over a recomputation.
10. **`OptionContracts` has no ingestion path** and the system of record is unpopulated; an "analogue discovery" over an
   empty table is a named absence.
11. **`PIQ:Agents:Bus:Transport`** is `inprocess` in `appsettings.json` and `rabbitmq` in Development; nothing connects until
    first use. This group should not need it.
12. **The integration host still starts Hangfire** (`WI-0127`, `PROPOSED`): a test host's scheduler override is composed too
    late. It slows a host and writes to the system of record; it is not a model defect.

## 8. Definition of Done for this group

`AGENTS.md` §9 and §7's seam list, plus, for these two waves:

* **The item block exists** — `WAVE-3.1`/`WAVE-3.2` sections in the backlog with their master-table rows, work items from
  `WI-0140` carrying acceptance criteria, and their statuses moved to `DONE` only with evidence.
* **The claim is bounded in writing** — what a model may output, what its error means, what it may not be read as, and the
  recorded window it was fitted on. "Predictive" never becomes a price target.
* **The training data is measured** — the row count, the window, the split and the hold-out, with the command that produced
  them. Too few rows is a named absence, not a model with a small sample.
* **The model and its artifact are recorded** — where it lives, how it is versioned, and how a read reproduces the number.
* **The calibration changes are governed** — a weight proposal carries its evidence and is either applied by an explicit
  act or not at all; the read names the weight version it used.
* **The client stays honest** — if a surface is added, it reads served numbers, names its absences, and is proved by unit +
  host facts (`DEC-091`), not by a browser claim.
* **No secret, no fabricated measurement** — the secret scan stays clean; an accuracy claim is measured with its command.
* **Session closure** — `docs/validation/validation-index.md` § `WAVE-3.1..3.2` (numbers, not adjectives), a closure record,
  `current-handoff.md` + `handoff-history.md`, the next group's seed `docs/handoff/Wave-3-3-Kickoff.md`, and
  `pwsh -File tools/Verify-SessionSeam.ps1` exiting 0.

## 9. First three moves

1. **Write the analysis before any code.** Read `OpportunityMetrics`, the MOIF scorer, the assessment write, the
   forecast-variance calibration row and the recorded `TradeBars` counts; turn `EPIC-301`/`EPIC-302` into work items from
   **`WI-0140`** in one block, with acceptance criteria and tiers, and write the two wave sections *with* their
   master-table rows. Move the waves to `IN PROGRESS`.
2. **Take the day-one decisions in §3 in writing** (`DEC-110` onward), starting with "what may a model claim" and "ML.NET or
   a hand-written model", because those answers decide whether `3.1` owns a package. If the answer is a package, record it in
   `DEC-096`'s shape and treat it as `Significant`.
3. **Build the recorded read before any score changes** — one training-set coverage read with its evidence and, if the
   history supports it, one recorded model result with its hold-out error and fingerprint, proved by unit + integration
   facts. A calibration loop over a score the platform cannot reproduce is the failure this ordering exists to prevent.
