# Wave Handoff Record · `WAVE-3.9` — The Banner Tells the Truth

**Session**: `Stage-3-Wave-3.9` (single wave) · **Date**: 2026-11-28 · **Status**: `DONE`

## Scope

The lead signed in as `admin`, saw **no error**, and the top banner still said "Not signed in" — and reported it twice.
The credentials were never the problem: `admin` authenticates (200, all eleven capabilities, `/me` 200, `expiresIn`
2592000). The defect was in the shell: the banner displayed the session but **never subscribed** to it, and the layout
that owns it survives the navigation a successful sign-in performs — so it kept its first render forever. The session
really was signed in; pages that read it at render showed data, and the one component whose job is to report the session
never repainted.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0176` | The banner repaints when the session changes | `DONE` |
| `WI-0177` | The drawer drops the sign-in link | `DONE` |

## What changed

- **`Shared/PiqTopAppBar.razor`** — `@implements IDisposable`, subscribes to `PiqSessionState.Changed` in
  `OnInitialized`, re-renders through `InvokeAsync(StateHasChanged)`, unsubscribes in `Dispose`. Signing in now turns
  the banner into "Signed in as …" with **Sign out**; signing out reverts it.
- **`Shared/PiqNavDrawer.razor`** — the "Sign in" entry is gone; the banner already carries the action, and the menu is
  Opportunities, the two workbenches and the component gallery.
- **`tests/PIQ.UnitTests/Client/PiqSessionContractTests.cs`** — **3 facts more**: the session raises `Changed` on
  remember and forget, the banner subscribes and disposes, and the drawer offers no sign-in link.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release --disable-build-servers -m:1 -nodeReuse:false` | **0 warnings, 0 errors** |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Unit` | **656 passed / 0 failed** (653 + 3) |
| `pwsh -File tools/Run-PiqTests.ps1 -Suite Integration` | **154 passed / 0 failed** (unchanged) |
| `pwsh -File tools/Invoke-HostedSmokeTest.ps1` | **13 claims held**, including `session lifetime = 2592000 s` |
| `admin` against the running API | **200**, `Development Administrator`, eleven capabilities, `/me` **200** |
| `pwsh -File tools/Verify-SessionSeam.ps1` | **7 checks passed, exit 0** |
| Image | `piq/webapi:3.3.6`, `sha256:84711a5c…`, **158 004 229 B** |

Full evidence: `docs/validation/validation-index.md` § `WAVE-3.9`.

## Residual

- **The repaint is not observed by this suite.** The event, the subscription and the disposal are facts; the painted
  banner is not (`DEC-091`, `WI-0096`). The report identified the missing subscription, which is what the facts pin.
- **A tab open past the expiry** keeps showing the session until its next render; the first API call answers 401. The
  lifetime is `DEC-128`'s.
- **The token question is answered, not deferred:** an hour is the right life for an **API** access token and the wrong
  one for an **app**; the development issuer has no refresh endpoint, so its token is the session (43200 minutes), and
  production must use the identity provider's refresh (`DEC-128` addendum, `WI-0097`).

## Next

No wave is defined ahead. The deferral register (`Programme-Close.md` §3) stands; the next session still needs a Level-1
decision (`DEC-126` §5).
