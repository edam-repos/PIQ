# Wave Handoff Record · `WAVE-1.6` — Blazor WASM Presentation Layer (package-free arm)

**Session**: `Stage-1-Wave-1.6` · **Date**: 2026-11-22 · **Status**: `DONE`
**Session extent**: session `Stage-1-Wave-1.6` · wave range `WAVE-1.6` · item range `WI-0035`, `WI-0059`, `WI-0045`
**Successor**: `docs/handoff/Wave-1-17-Kickoff.md` (`WAVE-1.17`, entry item `WI-0036`)

## Scope

`WAVE-1.6` arrived with nine items and no package approval. Every item as written needed a new external dependency —
MudBlazor, the Tailwind toolchain, ApexCharts, TradingView Lightweight Charts, Plotly, Mermaid, and bUnit for component tests
— and `AGENTS.md` §4 makes that a human sign-off. The session's first act was therefore the decision, not a component
(`DEC-061`): no package, three items, and the package-dependent work re-scoped into four new waves. That made the wave a
statement about a client that renders what the platform recorded, rather than a statement about which component library
draws the border.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0035` | Blazor WASM shell and navigation (Category A) | `DONE` |
| `WI-0059` | Category B display components | `DONE` |
| `WI-0045` | Client state container and WASM memory hygiene | `DONE` |

## What changed

- **The shell (`WI-0035`).** `PiqMainLayout`, `PiqTopAppBar`, `PiqNavDrawer`, `PiqBreadcrumbs` and the slide-out
  `PiqAgentDrawer`, over a dark analyst palette the client owns (`wwwroot/css/app.css`). The template pages (Counter,
  Weather, Home) and the vendored Bootstrap distribution are gone; `index.html` names the product and the palette. The
  default page lists **real** opportunities from `GET /api/opportunities`, a detail page reads one recorded opportunity,
  and `/components` renders the Category B components from the same recorded data.
- **The client's seam (`PIQ.Client.Shared`, new, package-free).** The response contracts the API actually returns, the
  JSON dialect (camelCase + `JsonStringEnumConverter(allowIntegerValues: false)`), a `PiqApiClient` that turns every
  failure into a value with a reason, the credential store, the session container, and the score thresholds. The library
  has no Blazor dependency, so `PIQ.UnitTests` references it directly — that is what makes 49/50 and 74/75 testable
  without bUnit.
- **The CORS decision (`DEC-062`).** A `piq-client` policy fed by `PIQ:Cors:AllowedOrigins`, resolved at resolution time,
  `AllowAnyHeader`/`AllowAnyMethod`, **no** `AllowCredentials`, no wildcard, empty by default in `appsettings.json` and
  `http://localhost:5002` in Development. `UseCors` runs before the application-token checkpoint so a preflight — which by
  design carries no credential — is answered rather than refused. The allowed origins are logged at startup.
- **Sign-in.** The gateway requires the application token **and** a bearer token; a WASM bundle cannot hold the former, so
  the sign-in form asks for it alongside the user name and password, keeps all three in memory only, and sends the
  application token as `X-PIQ-Application-Token`. No security configuration was weakened to make the browser work.
- **State and disposal (`WI-0045`).** `PiqSessionState` owns credentials, the selected opportunity and one `Changed` event;
  the layout cascades it once; every page and the breadcrumb component unsubscribe in `Dispose`. A disposed container
  drops its tokens and stops publishing.
- **Platform.** `AddPiqClientCors` wired in `Program.cs`; `PIQ.Client.Shared` added to `PIQ.slnx` and referenced by the
  client and by `PIQ.UnitTests`; `wwwroot/appsettings.json` holds one key (`PiqApi:BaseAddress`). No package, no migration,
  no schema change, no secret.

## Decisions recorded

`DEC-061` the wave ships the package-free client arm and the presentation stack stays an open procurement decision ·
`DEC-062` the client reaches the API through a configured origin allow-list and signs in with typed-in credentials held in
memory (with the application-token addendum).

## Validation

- `dotnet build PIQ.slnx -c Release` → **0 warnings, 0 errors**.
- Unit suite → **375 passed / 0 failed / 0 skipped** (347 at the wave's open; 28 new client facts).
- Integration suite → **109 passed / 0 failed / 0 skipped** (105 at the wave's open; 4 new CORS facts).
- `pwsh -File tools/Verify-SessionSeam.ps1` → **7 checks passed, exit 0**.
- Client served over HTTP: `/` **200**, `css/app.css` **200**, `appsettings.json` **200**,
  `_framework/PIQ.Client.Shared.wasm` **200**.
- Secret scan: **428** bundle files searched for each of the nine `.env` values → **0 hits**.
- Schema: SQL Server unchanged (**47 tables / 7 migrations**); PostgreSQL unchanged. This wave adds no migration.

Claim-by-claim evidence is in `docs/validation/validation-index.md` § `WAVE-1.6`, including the honest limit: there is no
browser instrument in the session, so "0 runtime errors" rests on the build and the deserialization facts, not on a
rendered page (`WI-0096`).

## Discoveries logged, not absorbed

- `WI-0095` — no route exposes a recorded `AgentTurnRecord`, so the drawer ships a frame and an empty state rather than a
  fabricated explanation.
- `WI-0096` — no component-render assertion without a browser or a component-test package; the wave's evidence is build,
  unit facts and host facts.
- `WI-0097` — a deployed browser client cannot keep holding a shared application token; the production mechanism (BFF, a
  gateway that separates the credential kinds, or Entra ID client credentials) is an open architecture/security decision.
- `WI-0098` — no `global.json`, so the gate runs on whichever SDK the machine has (this session: 11.0.100; earlier records:
  10.0.404).

## Next

`Session: Stage-1-Wave-1.17` — wave range `WAVE-1.17` · item range `WI-0036` · next item `WI-0036` (`PROPOSED` → set
`READY` on open). The seed is `docs/handoff/Wave-1-17-Kickoff.md`. Its first act is a package decision: the six-zone
dashboard's quote panel and MOIF radar need the charting stack that `WAVE-1.18` must approve, so `WAVE-1.17` either opens
with that approval or states which zones it can deliver without a chart.
