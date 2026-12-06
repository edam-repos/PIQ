# Wave Handoff Record · `WAVE-3.29` — The Refresh Budget Follows the Subscription

**Session**: `Stage-3-Wave-3.29` (single wave) · **Date**: 2026-12-06 · **Status**: `DONE`

## Scope

The lead asked that the refresh cadence depend on the subscription, starting from the free tier, configurable, with the free
tier as the default when nothing is configured. `DEC-154` turns that into one policy object the act consults before a provider
is contacted.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0212` | A refresh cadence and budget that follow the subscription, free tier by default | `DONE` |

## What changed

- **`src/PIQ.Domain/Interfaces/RefreshPolicy.cs`** (new) — `RefreshPolicy` (tier, defaulted flag, day/month ceilings,
  cadence), `RefreshBudget` (window, used, limit, remaining), `RefreshDecision` (allowed, reason, policy, both budgets) and
  `IRefreshPolicy`.
- **`src/PIQ.Infrastructure/Persistence/RefreshPolicyService.cs`** (new) — reads `Refresh:Subscription` (absent or unknown ⇒
  free, logged), applies the built-in limits (`Developer` 10/100/24 h, `Community` 25/250/12 h, `Standard` 100/1 000/6 h,
  `Professional` 500/5 000/1 h, `Enterprise` unlimited/15 min), honours `Refresh:Tiers:<tier>` overrides, and counts usage from
  `ConnectorIngestionRuns` in the UTC day and month windows. `Resolve` and `BuiltIn` are static, so the rules are tested
  without a database.
- **`PersistenceServiceCollectionExtensions`** — registers `IRefreshPolicy`.
- **`OpportunityRefreshService` / `BarBackfillService`** — ask the policy for one call (refresh) or one per calendar year
  (backfill) before touching a provider, and report the refusal in their existing `Refused` list.
- **`src/PIQ.WebAPI/Endpoints/RefreshPolicyEndpoints.cs`** (new) — `GET /api/refresh/policy` under `Opportunity.Read`.
- **Client** — `RefreshPolicyState`, `GetRefreshPolicyAsync`, and a **Refresh tier / Budget / Cadence** block in the Settings
  **Data sources** dialog.
- **Configuration** — `appsettings.json` gains `"Refresh": { "Subscription": "Developer" }`; `compose.hosted.yaml` forwards
  `REFRESH_SUBSCRIPTION` (empty ⇒ free, so composing without it keeps the cheap behaviour).
- **Tests** — `RefreshPolicyTests` (5: absent, unknown, named tier, overrides, budget arithmetic), `RefreshPolicyRouteTests`
  (2: 401, 200 as analyst); render asserts the tier in the dialog.
- **Image** `piq/webapi:3.3.36`.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **787 passed / 0 failed** (782 + 5) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **176 passed / 0 failed** (174 + 2) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1 -Identity pm` | **15 routes / 106 assertions**, exit 0 (light and dark) |
| `pwsh -File tools/Invoke-ClientRenderCheck.ps1` (the analyst) | **14 routes / 82 assertions**, exit 0 |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **14 claims held**, exit 0 |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.36`, `sha256:00e80903…`, **158 216 472 B** |

**Host probes, recorded:**

| Probe | Answer |
| :--- | :--- |
| Policy on the free default | `tier=Developer (defaulted), day 5/10, month 61/100, allowed=True` |
| Ten-year backfill on the free tier | `rowsWritten=0`, *"The Developer tier allows 10 refresh calls a day and 10 are recorded; this act needs 10 and the day's budget renews at 2026-12-07 00:00:00Z."* |
| One-year backfill on the same spent budget | refused for the same reason (`needs 1`) |
| Tier raised to `Professional` | `tier=Professional, day 10/500, month 66/5000, cadence 1 h`, allowed — and the one-year backfill wrote **72 rows** |
| Restored to the free default | the container was recreated with `REFRESH_SUBSCRIPTION` unset, and the policy reads `Developer` again |

## Residual

- **Cadence is reported, not scheduled**: the hosted group runs no scheduler; deriving the Hangfire cron from `Cadence` is
  the follow-on (`WI-0160`).
- **A backfill spends one call per year**, which is the honest count but means a ten-year request needs ten calls in one day.
- **A tier change is a configuration change and a restart.**
- **The purge** (`WI-0196`, `PROPOSED`, `DEC-153`) keeps its seed at `docs/handoff/Wave-3-33-Kickoff.md`.
