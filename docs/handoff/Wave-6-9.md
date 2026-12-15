# Wave Record · `WAVE-6.9` — The Empty Scope Is Not an Error

**Session**: `Stage-6-Wave-6.9` (2026-12-15, `WI-0336`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none (a defect fix, discovered by the
lead)

## What the lead saw

Pressing **Run** on the valuation board produced:

```
500  GET /api/valuation/pass/plan?groupId=&includeArchived=false
detail: An error occurred while processing your request.
```

and the hosted log named the cause:

```
BadHttpRequestException: Failed to bind parameter "Nullable<Guid> groupId" from "".
```

The picker's *All tracked* option carries an empty value, the client sent `groupId=` literally, minimal-API binding could not make a `Guid` from an
empty string, and the platform's default exception handler reported the caller's malformed request as its own **500**.

## What changed

| Layer | Fix |
| :--- | :--- |
| The client | `GetValuationPassPlanAsync` omits `groupId` entirely when no group is selected — the default scope needs no parameter |
| The route | reads the scope as text: empty/whitespace means *all tracked*, a malformed value answers **400** with *"… is not a ticker group identifier"* |
| The platform | `PiqExceptionHandler` maps any `BadHttpRequestException` to **400** with the binding detail, and returns `false` for everything else so a real fault is still a **500** |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit | **1119** passed / 0 failed |
| Integration | **269 → 270** passed / 0 failed |
| Render | **admin 24/184**, **analyst 22/133**, both exit 0 |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.23`**, pin bumped, container recreated |
| Schema | **18** migrations / **56** tables (unchanged) |

The regression is pinned by a fact that makes the lead's exact call: `?groupId=&includeArchived=false` → **200**; `?groupId=not-a-guid` → **400**.

## Residual

* **The binding message is the framework's.** It names the parameter, which a developer understands and a reader may not; a friendlier sentence per
  parameter is a later refinement.
* **Only the binding failure is remapped.** A body that cannot be deserialized may still surface through another exception type; this fix covers the
  query case that was hit.

## Next

`WAVE-5.1` — the first real user — remains `PROPOSED` with its trigger (an Azure subscription, a tenant and a target). No other wave is decomposed.
