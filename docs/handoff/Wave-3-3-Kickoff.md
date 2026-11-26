# `WAVE-3.3` Kickoff · Containerized Microservices Infrastructure

**Open the session with this declaration** (`AGENTS.md` §7 — a reader must never infer the extent of a session from its
history):

```
Session: Stage-3-Wave-3.3        single wave
wave range   WAVE-3.3
item range   none yet — the analysis allocates from WI-0151
seed         docs/handoff/Wave-3-3-Kickoff.md
state        DEFERRED — needs a Level-1 authorization decision
next item    the analysis that creates WI-0151… (nothing is READY)
```

**This is the last wave in the defined roadmap.** The backlog defines Stage 1, Stage 2 and Stage 3 (`WAVE-3.1`–`WAVE-3.3`,
`EPIC-301`–`EPIC-303`); there is **no Stage 4 and no `WAVE-3.4`**. When `WAVE-3.3` closes, what comes next is a human
decision — a new stage, a refinement of a closed wave (`AGENTS.md` §7's `-Refinement` form), or one of the carry-overs — and
that decision needs its own recorded authorization, exactly as this one does.

**Session**: `Session: Stage-3-Wave-3.3` — **single wave** (one wave per session, `AGENTS.md` §7).
**Status**: **`DEFERRED`** — this brief is a seed, not an authorization. The wave opens only when a human decision records its
Level-1 authorization, as `DEC-110` did for `WAVE-3.1..3.2`.
**Wave range**: `WAVE-3.3` (`EPIC-303`, Containerized Microservices Infrastructure). **Item range**: **none yet** — the
session's first act is the analysis that allocates from **`WI-0151`** (the `WAVE-3.1..3.2` block ended at `WI-0150`).
**Predecessor**: `Session: Stage-3-Wave-3.1..3.2` (DONE 2026-11-26) — closure `docs/handoff/Wave-3-1-3-2.md`; evidence
`docs/validation/validation-index.md` § `WAVE-3.1..3.2`.

**Baseline handed over (2026-11-26, measured)**: Release **0 warnings / 0 errors** · unit **639 passed / 0 failed** ·
integration **146 passed / 0 failed** · seam **7 checks passed, exit 0** · SQL Server **47 tables / 8 applied migrations** ·
client publish **232 `wwwroot` files / 46 283 129 B** · secret scan **236 files × 10 values → 0 hits** · SDK **11.0.100**
(`DEC-077`) · compose group `postgres` 5432, `catalog-mssql` 1434, `rabbitmq` 5672.

**Why this wave is its own session.** `DEC-095` split it off because packaging and deploying touches **security**
(token validation and the missing tenant), **configuration** (where secrets live) and **infrastructure** (what runs where),
and `AGENTS.md` §5 makes that `Significant`: full impact assessment, an ADR, and a PM go/no-go. It is also the wave where the
platform first runs somewhere other than a developer's machine, so every assumption the other waves could leave implicit
(identity, database location, secret delivery) becomes a decision.

## 1. Open the session like this

1. `AGENTS.md` §4, §5, §8 and §9 — the sign-off list, the `Significant` tier, the locked Phase-1 baseline and the Definition
   of Done.
2. `docs/handoff/decisions-log.md` — `DEC-017` (the Entra tenant is deferred and Development uses a mocked issuer),
   `DEC-019` (Hangfire's Newtonsoft pin), `DEC-046` (the agent model seam), `DEC-062` (`.env` holds values,
   `.env.example` placeholders), `DEC-077` (SDK 11.0.100), `DEC-083` (no asset from a CDN), `DEC-095` (the four grouped
   sessions), `DEC-096` (the shape a package decision takes), `DEC-112` (no package for the model), `DEC-115` (weights are a
   reviewed contract).
3. `docs/backlog/backlog-index.md` § *Stage 3* — then write the `WAVE-3.3` section **with** its master-table row (seam check 4
   fails otherwise). The row and the section already exist as placeholders: the section says "no work items exist below it",
   and the analysis replaces that sentence with the block.
4. `compose.yaml` — the **solution** container group (postgres, catalog-mssql, catalog-db-init, rabbitmq, the `piq` network).
   There is **no** application image, no `Dockerfile`, no manifest and no pipeline anywhere in the repository.
5. `src/PIQ.WebAPI/Program.cs` and `appsettings*.json` — every configuration switch the host already reads (security, CORS,
   connectors, search, catalog, agent bus, scheduler), and the `/health` route a deployment check would call.
6. `docs/project-specifications.md` §2 — the locked baseline. **Docker/AKS is in it as a Stage-3 line; the deployment target,
   the secret store and the database location are not.**

## 2. Scope and the questions the title hides

| The title says | What it actually needs |
| :--- | :--- |
| "Package solution into **Docker** containers" | An image for the API (and the WASM payload it serves), a build strategy that keeps `global.json`/`Directory.Build.props` honest, and a decision about whether the client is served by the API, a static host or a CDN — no CDN today (`DEC-083`). |
| "deploy to **AKS** or **Azure Container Apps**" | A hosting target chosen on cost, operations and the identity model — not on which YAML is shorter. ACA has no Kubernetes surface to run; AKS has a cluster to keep. Both need a registry, ingress/TLS and a secret store. |
| "the app is hosted" | A **hosted smoke test**: `/health` answers, `401` without a token, `403` for a capability the identity lacks, a read route returns recorded rows, and the schema is the one the migrations produce. `DEC-091` limits "it renders" to build + unit + host facts, and a browser claim is still not evidence. |

Three questions decide the wave:

1. **Where the system of record lives.** The API opens the host's SQL Server with **Windows integrated security**
   (`localhost,1433`, `PIQ_SystemOfRecord`); a container cannot inherit that identity, and the local server refuses a SQL
   login. Either the database becomes a container (compose already runs `catalog-mssql` on 1434 for the catalog, not the
   system of record), or it becomes Azure SQL reached with a managed identity, or a SQL login becomes a credential the
   platform stores — each is a different security decision.
2. **Where the secrets live.** `.env` is a developer's file (`DEC-062`). A deployed host needs Key Vault, a Kubernetes
   secret or container-app configuration; and `PIQ:Security:RequireApplicationToken` is `true` in every environment, while a
   browser cannot hold an application token (`WI-0097`).
3. **Who the platform is when nobody is at the keyboard.** `DEC-017` deferred the Entra tenant and Development mocks the
   issuer. A hosted deployment needs real identities — and `WI-0042` (per-service managed identities) is still `PROPOSED`.

**Not in this wave** (`AGENTS.md` §7 perimeter control). A deployment does not authorize any of the open items:
`WI-0149` (`ML.NET`), `WI-0150` (a durable applied-weights record), `WI-0136` (bulk historical EOD ingestion), `WI-0137` (a
recorded portfolio/position model), `WI-0138` (an options ingestion path), `WI-0139` (a statistical or risk surface),
`WI-0114` (the component-system procurement), `WI-0097` (the deployed client's application credential) and `WI-0127` (the
test-host scheduler override). A deployment that needs one of them stops and logs it as its own authorized item rather than
absorbing it — the perimeter rule that kept the earlier waves out of each other's scope.

## 3. Day-one decisions, before the first manifest (record them as `DEC-117` onward)

1. **The hosting target**, with its cost and its operational consequence recorded: AKS, Azure Container Apps, or a documented
   decision to deploy nothing and keep the container group as the only deliverable. A title offering two options still
   needs one chosen and the other declined with a reason.
2. **The database decision** from §2.1, with the migration story: who applies `dotnet ef database update` on a deployed host,
   and what a failed migration does to a running deployment.
3. **The identity model**: the Entra tenant (or an explicit, time-boxed decision to deploy with the mocked issuer in a
   non-production environment), per-service managed identities (`WI-0042`), and the application-token question (`WI-0097`).
4. **The secret store**, in the `DEC-096` shape: what holds the value, how the host reads it, who rotates it, what happens
   when it is absent. `.env` must not become the production path.
5. **The image and registry**: base image and tag (pinned, not `latest`), registry, tagging scheme, and what the image
   contains — the published output only, no SDK, no source.
6. **What "deployed" is proved by**, written before the deployment: the smoke commands, their expected answers, and the fact
   that a green pipeline is not a validation record.

## 4. What already exists (do not rebuild it)

* **The container group** — `compose.yaml` with postgres, catalog-mssql, catalog-db-init (one-shot `PIQ_Catalog` init) and
  rabbitmq on the `piq` network. The system of record deliberately stays on the host today.
* **The publish path** — `dotnet publish src/PIQ.Client.Wasm -c Release` produces 232 `wwwroot` files / 46 283 129 B and the
  API is a normal ASP.NET Core host; both are ready to be packaged.
* **Configuration as switches** — security (`PIQ:Security:*`), CORS (`PIQ:Cors:AllowedOrigins`), connectors, search, catalog,
  agent bus (`PIQ:Agents:Bus:Transport`), scheduler. Every one of them is read at startup and logged.
* **`/health`** — an anonymous diagnostics route naming the environment and service; the deployment check starts there.
* **The capability model** — `Opportunity.Read` … `Administration.Manage`, enforced by route attributes; a deployed host
  exercises the same gates the suite pins.
* **The seam and the gates** — `tools/Verify-SessionSeam.ps1`, `tools/Run-PiqTests.ps1`, the Release build and the secret scan,
  all still required after the deployment.

## 5. Design constraints that bind this wave

1. **A deployment is a `Significant` change** (`AGENTS.md` §4/§5): explicit human sign-off, a full assessment and an ADR
   before the first manifest. Nothing in this wave may be merged as a convenience.
2. **No secret in the repository, the image or the bundle** (`DEC-062`). The secret scan runs over the published output, and
   a container image is published output.
3. **No package without a decision** (`DEC-096`'s shape). A Kubernetes client, a YAML library or an infrastructure SDK is a
   dependency with a licence, a delivery and a disposal.
4. **The system of record stays the source of truth** — a deployed API writes to the same schema the migrations define; no
   second database appears by accident.
5. **No CDN** (`DEC-083`) and no asset that the platform does not ship itself.
6. **Provider-agnostic stays true** (`AGENTS.md` §8): the deployment changes where the host runs, not how data is ingested.
7. **The client stays read-only and package-free** (`DEC-061`, `DEC-090`); a deployment does not authorize a client change.
8. **Do not weaken the recorded guarantees**: the 501 agent route keeps telling the truth, the deterministic agent path needs
   no broker, and the memory and scoring contracts are unchanged (`DEC-115`).
9. **Every absence is named** (`DEC-090`, `DEC-094`): a deployment that cannot reach the catalog, the search engine or the
   broker says so on startup rather than failing silently at the first request.

## 6. Environment & verified commands

```powershell
dotnet --version                                        # 11.0.100 — pinned by global.json (DEC-077)
dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false   # 0 warnings, 0 errors
dotnet build tests/PIQ.UnitTests/PIQ.UnitTests.csproj -c Debug
dotnet build tests/PIQ.IntegrationTests/PIQ.IntegrationTests.csproj -c Debug
pwsh -File tools/Run-PiqTests.ps1 -Suite Unit           # 639 passed / 0 failed at hand-over
pwsh -File tools/Run-PiqTests.ps1 -Suite Integration    # 146 passed / 0 failed at hand-over
pwsh -File tools/Verify-SessionSeam.ps1                 # 7 checks passed, exit 0
dotnet publish src/PIQ.Client.Wasm/PIQ.Client.Wasm.csproj -c Release -o <dir>
```

The compose group must be up before the integration suite:

```bash
docker compose up -d
docker compose ps                       # postgres 5432, catalog-mssql 1434, rabbitmq 5672 — all healthy
Get-Content src/PIQ.Infrastructure/Persistence/Scripts/init_postgres_tsvector.sql -Raw |
  docker exec -i piq-postgres psql -U postgres -d piq_digital_memory -v ON_ERROR_STOP=1
```

A local API run needs the Windows Event Log provider filtered out:

```powershell
$env:Logging__EventLog__LogLevel__Default='None'; $env:Logging__EventLog__LogLevel__Microsoft='None'
dotnet run --project src/PIQ.WebAPI/PIQ.WebAPI.csproj --no-build -c Debug --urls http://localhost:5100
```

## 7. Traps that have already bitten

1. **Windows integrated SQL authentication does not cross a container boundary.** The API's connection string relies on the
   developer's Windows identity; a container has none and the local server refuses a SQL login. This is the wave's first
   decision, not a connection-string detail.
2. **`dotnet test` cannot start the VSTest host** under this sandbox (`Win32Exception (5)`); the gate is
   `tools/Run-PiqTests.ps1` (`DEC-050`), and the Debug build must precede it.
3. **The default `dotnet build` uses named-pipe helpers** the sandbox can deny: build with
   `--disable-build-servers -m:1 -nodeReuse:false`.
4. **`Verify-SessionSeam.ps1` check 4 fails** if a wave section lands without its master-table row — and the reverse. Edit
   both together.
5. **The Event Log provider aborts the host at its first log line** in this environment; a container needs that logging
   configuration decided too, not inherited by accident.
6. **Hangfire starts in the host** and writes to the system of record (`WI-0127`); a scaled deployment runs several
   schedulers unless the wave decides which one is the only one.
7. **The agent bus connects lazily** (`PIQ:Agents:Bus:Transport` is `inprocess` by default, `rabbitmq` in Development). A
   deployment that flips it to `rabbitmq` must also prove the broker is reachable at startup.
8. **The Edam catalog is patched in place** (`DEC-014`) and its MSSQL container is on **1434**, not 1433; a shared network
   does not change the port.
9. **The client publish count is a gate, not a curiosity** — 232 files today; an image that republishes with trimming on can
   silently change it and the secret scan's base.
10. **`global.json` pins the SDK** (`DEC-077`); an image built from a different SDK produces a different `PIQ.Domain`
    assembly and a different bundle size.

## 8. Definition of Done for this wave

`AGENTS.md` §9 and §7's seam list, plus, for this wave:

* **The item block exists** — a `WAVE-3.3` section with its master-table row, work items from `WI-0151` carrying acceptance
  criteria and tiers, and statuses moved to `DONE` only with evidence.
* **The deployment is a recorded decision** — target, image, registry, secret store, identity and database, each with its
  rejected alternative and its reversal.
* **It runs from an image built from the repository** — no hand-copied binaries, no artefact that cannot be rebuilt by the
  documented command.
* **The hosted smoke test is recorded as numbers** — the command, the status code and the body for `/health`, a `401`, a
  `403` and one recorded read.
* **The schema is the migration's** — the deployed database reports the same table and migration counts as the gate.
* **No secret, no fabricated measurement** — the scan over the image's published output, and no "it works in the browser"
  claim (`DEC-091`).
* **Session closure** — `docs/validation/validation-index.md` § `WAVE-3.3`, a closure record, `current-handoff.md` +
  `handoff-history.md`, and `pwsh -File tools/Verify-SessionSeam.ps1` exiting 0.

## 9. First three moves

1. **Write the impact analysis before the first Dockerfile.** Read the host's configuration surface, the compose group, the
   migration path and `DEC-017`; turn `EPIC-303` into work items from **`WI-0151`** with acceptance criteria and tiers, and
   write the `WAVE-3.3` section *with* its master-table row.
2. **Take the six day-one decisions in §3 in writing** (`DEC-117` onward), starting with the database and the identity, because
   the image cannot be built honestly until they are answered. Each is `Significant`: the human sign-off comes before the
   first manifest.
3. **Build the image and prove it locally first** — one `Dockerfile` from the published output, one `docker run` against the
   compose group, `/health` and a `401` recorded as numbers — and only then add the hosting manifest. A deployment that
   cannot be reproduced locally is not a deployment anyone can debug.
