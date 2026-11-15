# Wave Handoff Record · `WAVE-1.12` — Security Credentials & Identity Mocking

**Session**: `Stage-1-Wave-1.12` · **Date**: 2026-11-14 · **Status**: `DONE`

## Scope

`WAVE-1.11` removed the credentials from the *configuration files*; the last copy of them lived in code. Two items:

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0061` | Remove the compiled development credentials from `DefaultSecurityOptions` | `DONE` |
| `WI-0062` | Exercise the Entra ID scheme against a mocked issuer (no tenant) | `DONE` |

## What changed

- `DefaultSecurityOptions.ApplicationToken` defaults to `string.Empty`; `DefaultSecurityUser.BuiltIn` and its
  `Defaults` accessor are deleted, and `DefaultSecurityProvider.ResolveUsers()` returns only configured users. There is
  no compiled identity and no compiled gateway token anywhere in the assembly.
- `AddPiqDefaultSecurity` validates the bound options with `ValidateOnStart`: a missing gateway token or a
  development host with token issuance enabled but no users stops the process with a message that names the
  environment variable to set (`DEC-016`).
- `appsettings.Development.json` declares the three local users with `${PIQ_DEV_ANALYST_PASSWORD}`,
  `${PIQ_DEV_PM_PASSWORD}` and `${PIQ_DEV_ADMIN_PASSWORD}`; `Program.cs` expands those keys; `.env` and `.env.example`
  own the values. Capability sets are unchanged (analyst 3, portfolio manager 7, administrator 11).
- `PiqWebApplicationFactory` now supplies its two identities in memory, so the suite neither depends on nor mutates a
  developer's `.env`; `AnalystDisplayName`/`PortfolioManagerDisplayName` constants keep assertions in one place.
- `MockEntraWebApplicationFactory` enables `PIQ.EntraId` against a local symmetric key, clears `Authority` and
  `MetadataAddress` (no OIDC discovery, no network) and mints tokens under
  `https://login.microsoftonline.com/piq-mock-tenant/v2.0`. `EntraIdPipelineTests` proves the Entra branch end to end:
  capability → 200, missing capability → 403, tampered signature → 401, `/api/security/me` returns the mocked principal
  with its capabilities (`DEC-017`).
- Backlog revision 2.5, `FEAT-1013` note, `PIQ-06` §9, `current-handoff.md` §6: "Entra ID tenant onboarding" is no
  longer described as an outstanding environment task. It is deferred and un-scheduled; if a tenant is ever
  provisioned, it becomes its own work item.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release -warnaserror` | 0 warnings, 0 errors |
| `dotnet test PIQ.slnx -c Debug` | **119 passed** (90 unit + 29 integration), 0 failed, 0 skipped |
| live smoke — `POST /api/security/development-token` (`analyst`) | token issued from the `.env` password |
| live smoke — `GET /api/security/me` | `Development Analyst`, 3 capabilities |
| live smoke — `GET /api/opportunities` | 200 |
| Edam catalog suite after the upstream sync | **12 total, 12 passed, 0 failed** |

The mocked-Entra tests are the interesting ones: the policy scheme routes the non-local issuer to `PIQ.EntraId`, that
scheme validates a real signature, and `CapabilityAuthorizationHandler` applies the same provider-neutral rules. Only
the issuer is substituted — no stub sits inside the security pipeline.

## Edam sync note

The upstream Edam repository was synced (`3be4b3c`, "sync all") and every Edam test project, catalog included, was run
by the human lead: green. The eight `DEC-014` edits survived the sync and are now part of that repository's history.
This workspace re-verified after the sync: PIQ gate 0/0, PIQ suite 119 passed, catalog suite 12/12.

## Residual (reported, not changed)

Production SSO is still unverified — there is no tenant, by decision. The risk register states it plainly rather than
implying imminent onboarding. Anything else from `WAVE-1.11` is closed.

## Next

`WAVE-1.2` (`WI-0010` — provider-agnostic connector interfaces) in a new session, `Session: Stage-1-Wave-1.2`.
