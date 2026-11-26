# Wave Handoff Record · `WAVE-3.3` — Containerized Microservices Infrastructure

**Session**: `Stage-3-Wave-3.3` (single wave) · **Date**: 2026-11-26 · **Status**: `DONE`

## Scope

`WAVE-3.3` was split from `WAVE-3.1..3.2` by `DEC-095` because packaging and deploying touches **security**
(token validation and the missing tenant), **configuration** (where secrets live) and **infrastructure** (what runs
where), which `AGENTS.md` §5 makes `Significant`: a full assessment, an ADR and a PM go/no-go. The kickoff
(`docs/handoff/Wave-3-3-Kickoff.md`) was written `DEFERRED` and said so at its head.

The human lead's Level-1 direction (`DEC-117`) was the **image-only arm**: build a reproducible image and prove it
locally, and record the cloud arm as declined-for-now. That is the scope this wave delivered — nothing more. The
six day-one decisions the kickoff demanded were taken as `DEC-118` … `DEC-122` **before** the first manifest:
the hosted system of record on 1435, the development identity model labelled non-production, secrets by environment
from the git-ignored `.env`, the pinned image tag, and the definition of "deployed".

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0151` | The runtime image — a pinned build that ships the publish output and nothing else | `DONE` |
| `WI-0152` | The hosted group — the system of record as a container and the API beside it | `DONE` |
| `WI-0153` | The hosted schema is the migration's | `DONE` |
| `WI-0154` | The hosted smoke test, recorded as numbers | `DONE` |
| `WI-0155` | No secret in the image | `DONE` |
| `WI-0156` | The runbook and the architecture record | `DONE` |
| `WI-0157` | Prove the deployment changed no platform fact | `DONE` |

## What changed

- **`deploy/Dockerfile`** — the runtime image: `mcr.microsoft.com/dotnet/aspnet:10.0`, the publish output copied to
  `/app`, `ASPNETCORE_HTTP_PORTS=8080`, `USER $APP_UID`. The compile stays `dotnet publish` on the host because
  `src/PIQ.Infrastructure` references the sibling `Edam` checkout, outside this repository and too large for a build
  context (`DEC-121`).
- **`tools/Build-PiqImage.ps1`** — publish → build → print id, size and digest. One documented command, no
  hand-copied binaries.
- **`compose.hosted.yaml`** — a second compose project (`piq-hosted`) that joins the development group's external
  `piq` network and adds the two containers the development group deliberately lacks: `system-of-record` (1435,
  disposable volume) and `api` (5100→8080). Every secret is `${KEY:?}`; a missing value stops the group.
- **`tools/Invoke-HostedSmokeTest.ps1`** — the four claims `DEC-122` fixed, plus the token issuance and the fixture
  seed, printed as status codes and bodies; exit non-zero naming a failed claim.
- **`docs/architecture/PIQ-04-Container-Environment.md`** — §7 now records the switch as taken, §8 is the hosted
  group's runbook, and §9 carries the traceability.
- **Backlog** — the `WAVE-3.3` section with `WI-0151` … `WI-0157` and three `PROPOSED` discoveries
  (`WI-0158` … `WI-0160`), with its master-table row, its session row and the traceability tree.
- **Decisions** — `DEC-117` … `DEC-122`.
- **No `src/`, `tests/`, migration, route, package or client file changed** (`git status` is the proof).

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **639 passed / 0 failed** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **146 passed / 0 failed** |
| `docker build` via `tools/Build-PiqImage.ps1` | `piq/webapi:3.3.0`, **103 files / 97 929 219 B** in `/app`, **131 339 416 B**, no SDK, no `.cs`, no `.env`, non-root |
| `dotnet ef database update` against `piq-hosted-sor` | **8** migrations applied; **36** tables; the host's 47 = these 36 + Hangfire's 11 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | `/health` **200**, tokenless **401**, analyst **403**, pm read **200** with the fixture row — twice, second run `present` |
| Secret scan over the publish output the image copies | **103 files × 8 credential values → 0 hits**; `/app/.env` absent |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.3`.

## Residual (reported, not changed)

- **`WI-0158`** (`PROPOSED`) — the cloud arm: AKS or Container Apps, registry and push, ingress and TLS, Key Vault,
  per-service managed identities, a real tenant and a production database. `DEC-117` declined all of it for this
  session; each is `Significant` and needs its own authorization.
- **`WI-0159`** (`PROPOSED` at the time) — serving the WASM client from the hosted host. The API had no static-file
  middleware, so the 232-file bundle had no host here. **Delivered by `Session: Stage-3-Wave-3.3-Refinement`**
  (`DEC-123`, `DEC-124`); the wave's own statement is kept above as history.
- **`WI-0160`** (`PROPOSED`) — one scheduler across replicas. The hosted group disables Hangfire instead; that is
  honest for one replica and false for a scaled one.
- **Two corrections are recorded, not hidden** — the 47-table claim was 36 + Hangfire's 11, and a client rebuild
  reports +285 B with no source change (both in the validation record).
- **The `.env` is still the local secret path.** Key Vault and rotation are `WI-0158`; nothing in this wave claims a
  production secret management.

## Next

**There is no `WAVE-3.4` and no Stage 4.** `WAVE-3.3` was the last wave the backlog defines, so what comes next is a
human decision with its own recorded authorization — a new stage, a `-Refinement` session over a closed wave, or one
of the carry-overs. `docs/handoff/Post-Stage-3-Decision.md` states the options and what each would need to open;
it is a seed for a decision, not a session.
