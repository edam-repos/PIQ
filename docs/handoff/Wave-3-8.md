# Wave Handoff Record · `WAVE-3.8` — The Session Lasts

**Session**: `Stage-3-Wave-3.8` (single wave) · **Date**: 2026-11-28 · **Status**: `DONE`

## Scope

The lead reported two things: `admin` would not sign in, and the session was not kept. The identities were checked
against the running API first — all three authenticate, `admin` with all eleven capabilities — so the first report has no
identity-list defect behind it. The second was real and architectural: the client kept both tokens **in memory only**
(`DEC-062`) and the platform issued a **60-minute** token, so a refresh signed the analyst out by design and an
unrefreshed tab went stale within the hour. `DEC-128` records the direction: a session that lasts about a month, not a
day.

The drawer also carried a developer release note the lead asked to remove if it was not needed. It was not.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0173` | The session survives a refresh for thirty days | `DONE` |
| `WI-0174` | The developer note leaves the navigation drawer | `DONE` |

## What changed

- **`src/PIQ.WebAPI/appsettings.Development.json`** — `Authentication:LocalDevelopment:TokenLifetimeMinutes` **60 → 43200**
  (thirty days). The token endpoint now reports `expiresIn = 2592000`.
- **`src/PIQ.Client.Shared/PiqStoredSession.cs`** (new) — the one record kept between loads: both tokens, display name,
  capabilities and the platform's expiry; `IsUsable(now)` refuses a half-written, older-shape or expired record.
- **`src/PIQ.Client.Shared/PiqCredentials.cs`** — carries the expiry, and `IsSignedIn` is false once it passes; the
  "in memory only" contract is replaced by the durable one for the development identity model.
- **`src/PIQ.Client.Shared/PiqApiClient.cs`** — records `expiresIn` at sign-in, and `IsSessionAcceptedAsync()` asks
  `/api/security/me` whether a restored session is still accepted (a network failure is not a refusal).
- **`src/PIQ.Client.Wasm/Services/PiqSessionStorage.cs`**, **`PiqSessionPersistence.cs`**, **`wwwroot/js/piq-session.js`**
  (new) — read/write/remove one key (`piq-session`), restore before the first render, validate once, subscribe to every
  later change, and clear on refusal, expiry or sign-out.
- **`src/PIQ.Client.Wasm/Program.cs`** — registers the storage and restores the session before `RunAsync`.
- **`src/PIQ.Client.Wasm/Shared/PiqNavDrawer.razor`**, **`app.css`** — the release note and its rule are gone.
- **`src/PIQ.Client.Wasm/Pages/SignIn.razor`** — the text no longer claims a refresh signs you out.
- **`tools/Invoke-HostedSmokeTest.ps1`** — two claims more: the session module is served, and the issued lifetime is
  thirty days (**13 claims**).
- **`tests/PIQ.UnitTests/Client/PiqSessionContractTests.cs`** (new) — **5 facts**: the record round-trips through the wire
  JSON, the expiry boundary is a refusal, a record without both tokens or from another shape is refused, and the store
  treats an expired token as signed out.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **653 passed / 0 failed** (648 + 5) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **13 claims held** — lifetime **2592000 s**, session module **200** |
| Identity check against the running API | `analyst`, `pm`, `admin` all **200**; `admin` eleven capabilities; `/me` **200** |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.6`, `sha256:187bb699…`, **341 files** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.8`.

## Residual

- **The restore is not observed in a browser.** The record, its expiry and its refusal are unit facts; the lifetime is a
  deployment claim (`DEC-091`, `WI-0096`).
- **The trade is recorded.** `localStorage` is readable by any script on this origin: a month-long **development** session
  (`DEC-128`), which production must not copy — that is the Entra flow (`DEC-017`, `WI-0097`).
- **Revocation is the signing key.** Rotating `PIQ_LOCAL_DEV_SIGNING_KEY` invalidates every stored session at once; there
  is no per-session revocation and no refresh token.
- **`admin` still has no defect to fix here.** If a browser refuses the exact strings, the red callout carries the
  platform's reason — report that message.

## Next

No wave is defined ahead; the programme's deferral register (`Programme-Close.md` §3) is unchanged by a session and a
drawer change. The next session still needs a Level-1 decision (`DEC-126` §5).
