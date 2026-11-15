# Wave Handoff Record · `WAVE-1.11` — Development Secrets & Repository Baseline

**Session**: `Stage-1-Wave-1.11` · **Date**: 2026-11-14 · **Status**: `DONE`

## Scope

Before the delivered solution received a version-control baseline, the development credentials had to leave the
tracked configuration. `src/PIQ.WebAPI/appsettings.Development.json` carried the PostgreSQL password, the catalogue
SA password, the local JWT signing key and the development application token — a baseline commit would have written
all four into git history permanently.

| WI | Title | Result |
| :--- | :--- | :--- |
| `WI-0060` | Move development secrets into `.env` | `DONE` |

## What changed

- `appsettings.Development.json` now holds `${POSTGRES_PASSWORD}`, `${MSSQL_SA_PASSWORD}`,
  `${PIQ_LOCAL_DEV_SIGNING_KEY}`, `${PIQ_LOCAL_DEV_APPLICATION_TOKEN}` — names, not values.
- `EnvironmentPlaceholders` (PIQ.Infrastructure) expands `${NAME}` from the environment, registers the results as the
  highest-precedence configuration source (so a shell export or CI secret wins) and throws naming the variable when
  one is unset — a missing secret fails loudly instead of connecting with an empty password.
- `DotEnvFile` loads the nearest `.env`, walking up from the working directory, and never overwrites a variable that
  is already set. `dotnet run` and the integration tests work with no extra setup.
- `.env.example` documents the shape with placeholders only; `.env` stays git-ignored.
- `appsettings.json`, `project-specifications.md`, `PIQ-04` and the curl examples in `current-handoff.md` no longer
  carry credential-looking literals.

## Validation

| Command | Result |
| :--- | :--- |
| `dotnet build PIQ.slnx -c Release -warnaserror` | 0 warnings, 0 errors |
| `dotnet test PIQ.slnx -c Debug` | **110 passed** (85 unit + 25 integration), 0 failed, 0 skipped |
| tracked-file scan for `piq-dev-postgres` / `Piq-Dev-Catalog-2026` | no hits |

The integration run is the proof the pipeline works end to end: the host boots, `DotEnvFile` supplies the values, the
placeholders expand, and the catalogue DSN connects to the live container.

## Residual (reported, not changed)

`DefaultSecurityOptions.ApplicationToken` still carries a development default in code. It is a fallback overridden by
configuration, and changing a security default requires explicit sign-off, so it was left alone and recorded here.

## Next

Baseline commit, then `WAVE-1.2` (`WI-0010`) in a new session.
