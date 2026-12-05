# Wave Refinement Record · `WAVE-3.27` Refinement — The Host Names Its Data Sources

**Session**: `Stage-3-Wave-3.27-Refinement` · **Date**: 2026-12-05 · **Status**: `DONE`

## The report

The lead: *"work on WI-0207"* — the statement provider the refresh probe could not reach.

## What was wrong, and what was fixed

`WI-0207` was logged as configuration: `.env` carries no `SEC_USER_AGENT`, so `SecEdgarConnector` reports itself unconfigured.
Working on it exposed a **composition defect** underneath: `AddPiqConnectors` registered each connector against
`IConnectorProvider` with `TryAddSingleton`, and `TryAdd` keeps only the **first** registration of a service type. The router
therefore saw **Yahoo alone**; the SEC, FRED, Finnhub (both) and the RSS feed were invisible to `Resolve`/`ResolveAll` — so even
with a contact identity the financial provider could never have been resolved, and the scheduled jobs could only ever use
market data.

- **`ConnectorsServiceCollectionExtensions`** registers every connector with `AddSingleton<IConnectorProvider>`; one comment
  records why.
- **`GET /api/connectors`** (`ConnectorEndpoints`, `Opportunity.Read`) lists each registered source with its categories, its
  configured flag and its provenance feed — no credential.
- **Settings → Data sources** shows the list, so a missing kind of fact has a visible reason; a source marked *not configured*
  is named as such, with the key it needs.
- **Tests**: `ConnectorRegistrationTests` (six connectors over five vendors; SEC unconfigured), `ConnectorAvailabilityTests`
  (binding, route, Settings section), `ConnectorAvailabilityRouteTests` (401, 200 as analyst). Render: the modal lists the
  sources, SEC `data-configured=false`, Yahoo `true`.
- **Image** `piq/webapi:3.3.29`.

## Evidence

| Gate | Result |
| :--- | :--- |
| Release build | **0 warnings / 0 errors** |
| Unit | **773 passed / 0 failed** |
| Integration | **170 passed / 0 failed** |
| Render (`pm`, both themes) | **15 routes / 104 assertions**, exit 0 |
| Render (`analyst`) | **14 routes / 81 assertions**, exit 0 |
| Smoke / seam | **14 claims** / **7 checks** |
| Image | `piq/webapi:3.3.29`, `sha256:979e33b7…` |

**Controlled probe:** with `SEC_USER_AGENT` set in the container's environment (a synthetic value; **no SEC request was
made**), `sec-edgar` read `configured = True`; with it removed, `configured = False`. The container was left in the
unconfigured state, which is the honest one until an operator supplies a real contact identity.

## Residual

- **`WI-0207` is now one line for the operator**: set `SEC_USER_AGENT` to your name and contact address, recreate the API,
  refresh a ticker — the statement periods and segments should arrive. The wiring is proved; only the value is missing.
- **`WI-0208`** (the Yahoo quote endpoint's 401) is untouched; the market snapshot still reports its absence.
- **The router fix changes the scheduled jobs too**: they can now resolve the financial, news and macro providers — the hosted
  group still runs no scheduler, so this matters when one is enabled (`WI-0160`).
- No table, migration, package or capability changed; no credential is exposed by the read.
