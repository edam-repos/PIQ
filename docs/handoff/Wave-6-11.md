# Wave Record · `WAVE-6.11` — The Reason Is Required

**Session**: `Stage-6-Wave-6.11` (2026-12-15, `WI-0338`) · **Status**: `DONE` · **Tier**: `Standard` · **Decision**: none (a defect fix found by the lead)

## What the lead saw

The valuation form for AMZN was filled and **Save** answered `400` with no visible explanation. Reproduced against the live API: the refusal was the
**reason** field. Every authored version must record why it exists (the set is an opinion someone will be asked about), the form's reason input was empty
and unmarked, and the save was attempted anyway:

```
400  {"title":"One or more validation errors occurred.",
      "detail":"Every version records why it exists: a replacement is an opinion someone will be asked about, and an unstated reason cannot be audited.",
      "errors":{"reason":["…the same sentence…"]}}
```

The same body with a reason answers `201`.

## What changed

| Piece | What it does now |
| :--- | :--- |
| The label | *Why this version exists* carries a `required` marker over the caution token, and a placeholder says what to write |
| The guard | `SaveAsync` refuses an empty reason with the same sentence and returns **before** the call |
| The authority | the route's validation is untouched; the client only anticipates it |

## What was proved live

AMZN was then authored (version 3, a proper reason: *"AMZN starter set: 5-year horizon, 2.5% terminal growth, 20% margin of safety, DCF 60% / peer
multiples 40%, no dividend model because AMZN pays none…"*) and the pass assessed it. The board now reads:

| Column | AMZN |
| :--- | :--- |
| Close | 252.39 |
| DCF value | 297.43 |
| Bear / Base / Bull | 208.27 / 297.43 / 381.41 |
| Weighted | 296.14 |
| Margin of safety | 20% |
| Maximum entry | 236.91 |
| Required change | −6.13% |
| Peer median / peer value | **absent**, with the reason: the cohort holds 0 assessable peers for P/E (3 required) |

## Validation

| Command | Result |
| :--- | :--- |
| Release build | **0 warnings, 0 errors** |
| Unit / Integration | **1119** / **271** passed |
| Render | **admin 24/184**, **analyst 22/133** |
| Smoke | **14 claims**, exit 0 |
| Seam | **7 checks** |
| Image | **`piq/webapi:3.4.25`**, pin bumped, container recreated |
| Schema | **18** migrations / **56** tables (unchanged) |

## Residual

* **AMZN's peer columns stay absent.** The multiples method needs three assessable peers in the cohort; none is recorded, so the analyst's stated peer
  multiple (28) is not applied. That is the rule working, not a gap in the pass.
* **Two probe versions precede version 3** in AMZN's history (authored while diagnosing, reasons *"AMZN starter set"* and *"probe"*). The platform keeps
  versions; version 3 is current and the audit line shows all three.
* **The guard is client-side.** A direct caller still gets the server's 400 — correctly.

## Next

The peer cohort (`WI-0261`'s authoring surface exists; three assessable peers need to be recorded), or `WAVE-5.1` on the lead's authorization.
