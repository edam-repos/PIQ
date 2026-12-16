# PIQ UI Styling Standard — forms, panels and windows

*The one note to read before you render a control. Nothing here is a package: every rule is hand-written CSS in
`src/PIQ.Client.Wasm/wwwroot/css/app.css` (`DEC-132`), coloured only from the platform's tokens, and proved by the render
gate (`DEC-131`). Standardised 2026-12-13 after `WAVE-4.18`/`WAVE-4.18-Refinement` (`WI-0286`, `WI-0287`, `DEC-182`).*

## 0. The four rules

1. **One definition per control.** A control's look lives in `app.css` **once**. A second rule for the same thing is how the
   inputs came to be unstyled rectangles beside styled buttons — delete the old rule, do not override it.
2. **Tokens only.** No hex value, no `rgb()`, no invented colour in a page or a component. If a colour is missing, add a token
   to **both** palettes (`:root` and `html[data-theme="dark"]`) and let `PiqThemeContractTests` prove the sets match.
3. **No inline styles.** No `style="…"` in Razor, no CSS in a `.razor` file. Layout belongs in a named class.
4. **Bounded lists, scrolling panes.** A list whose length depends on the store is capped (`max-height` + `overflow: auto`) or
   filtered and bounded (twenty matches with the count of what matched). Never render an unbounded store into a panel.

## 1. Tokens

Everything below is a CSS custom property on `:root` (light) and `html[data-theme="dark"]` (dark) — 32 tokens, the same names
in both. Use these names; never a literal.

| Token | What it is | Typical use |
| :--- | :--- | :--- |
| `--piq-bg` | page background | the shell behind panels |
| `--piq-surface` | panel/modal background | `.piq-panel`, `.piq-modal` |
| `--piq-surface-2` | raised/recessed control background | **buttons and inputs**, table headers |
| `--piq-border` | the one border colour | 1px borders everywhere |
| `--piq-text` | primary text | body copy, control text |
| `--piq-muted` | secondary text | hints, meta lines, placeholders |
| `--piq-accent` | the interactive colour | links, primary buttons, focus |
| `--piq-accent-weak` / `-soft` / `-tint` / `-strong` | accent at 6 / 10 / 16 / 45 % alpha | selected rows (`-soft`), rings (`-tint`), hover borders (`-strong`) |
| `--piq-on-accent` | text on an accent fill | `.piq-button-primary` |
| `--piq-healthy`, `--piq-caution`, `--piq-critical`, `--piq-unknown` | state colours | status badges, notes, errors |
| `--piq-danger-bg`, `--piq-on-caution` | state fills | destructive surfaces, caution text |
| `--piq-code`, `--piq-code-bg` | inline code | `<code>` in prose |
| `--piq-row-alt` | zebra/quiet fill | alternate rows, hover, disabled fill |
| `--piq-radius` | the one radius (10px) | panels and modals |
| `--piq-control-gap` (0.5rem), `--piq-block-rhythm` (1rem) | spacing scale | gaps between controls, between blocks |
| `--piq-shadow-soft`, `-strong`, `-hairline`, `--piq-backdrop` | elevation | modal shadow, dock, backdrop |
| `--piq-chart-*` | chart palette | chart libraries only (`WI-0170`) |

## 2. The control style (inputs, search, select, textarea)

**One rule** owns every field:

```css
.piq-input,
.piq-field input,
.piq-field select,
.piq-field-input {
    appearance: none;
    background: var(--piq-surface-2);
    border: 1px solid var(--piq-border);
    border-radius: 8px;
    box-sizing: border-box;
    color: var(--piq-text);
    font: inherit;
    font-size: 0.85rem;
    min-height: 1.9rem;
    padding: 0.35rem 0.6rem;
    transition: border-color 120ms ease, box-shadow 120ms ease;
}
```

plus its states, which are part of the same rule set: `:hover` → `--piq-accent-strong`; `:focus` → accent border and
`box-shadow: 0 0 0 3px var(--piq-accent-tint)` with **no** browser outline; `::placeholder` → `--piq-muted`;
`:disabled` → `--piq-row-alt` and a `not-allowed` cursor; the native search decoration is suppressed; a checkbox takes
`accent-color: var(--piq-accent)` globally.

**Use it:** `<input class="piq-input" …>` — always with an `aria-label` or a `<label for>`.
**Height discipline:** a field and the button beside it are the same height (the field's `1.9rem` minimum against the button's
padding), because a row of mismatched heights reads as broken.

## 3. Buttons

| Class | Use |
| :--- | :--- |
| `.piq-button` | the default action in a row |
| `.piq-button-primary` | the **one** action a pane is for (Create, Save membership, Members →) — one per pane |
| `.piq-button-quiet` | a secondary action beside a primary one |
| `.piq-button` on an icon | an icon-only control: always carry `aria-label` and `title` |

A disabled action says *why* in the status line beside it; it is never merely grey. A destructive action is never a bare click:
it asks once, in the page's own language (`Archive`/`Retire`, never `Delete`).

## 4. Panels and zones

* `.piq-panel` — one titled block inside a page; `.piq-zone` — a group of panels. Both collapse through `piq-collapse.js`
  (`data-collapse` key), and a panel that must be hidden from a reader is **not** hidden with CSS: it is gated through the
  panel registry (`PiqPanelCatalog`, `WAVE-4.17`).
* A long table takes the panel's full width and wraps (`.piq-long-table`, `WI-0227`); a compact table keeps the reading
  measure.
* Panels sit in the page's rhythm: `--piq-block-rhythm` between blocks, `--piq-control-gap` between controls.

## 5. The window (modal) shell

```text
.piq-modal-backdrop            ← click closes; Escape closes
  section.piq-modal            ← role=dialog aria-modal=true aria-labelledby=<h2 id>
    .piq-modal-wide            ← add when the window is a workspace (tabs, two panes), not a form
    header.piq-modal-header    ← h2 + Close button (data-action=…-close)
    …body…                     ← tabs / sections / split panes
    .piq-groups-footer (or a footer of your own)
                               ← status on the left (margin-right:auto), actions on the right
```

* **The three ways out all work**: Escape, the backdrop, and the Close button (the `PiqSettingsDialog` contract).
* **Body scroll belongs to the panes**, not the window: a pane that can grow is `max-height` + `overflow: auto`.
* **One pane, one action.** The footer's primary button is what the pane is for; secondary actions sit left of it.
* **Never a dialog inside a dialog.** Ask in the footer (a reason field plus a disabled-until-filled action) instead.

## 6. Tabs (the two-pane pattern, `DEC-182`)

```html
<div class="piq-groups-tabs" role="tablist" aria-label="…">
  <button role="tab" id="…-tab-list" aria-selected="true" aria-controls="…-panel-list"
          tabindex="0" class='piq-groups-tab is-selected' @onclick=… @onkeydown=…>Groups</button>
  <button role="tab" id="…-tab-members" aria-selected="false" aria-controls="…-panel-members"
          tabindex="-1" class='piq-groups-tab' @onclick=… @onkeydown=…>Members</button>
</div>
<section role="tabpanel" id="…-panel-members" aria-labelledby="…-tab-members" class="piq-groups-panel">…</section>
```

* Exactly **two** `role="tab"` elements in the editor pattern; one `aria-selected="true"`; roving `tabindex` (0 for the
  selected tab, −1 for the rest); ArrowLeft/ArrowRight/Home/End move the selection (`OnTabKey`).
* The selected tab carries `.is-selected` (accent underline + accent-soft background); the panel is the only rendered section.
* The tab bar is a **navigation** device, not a form: a tab never writes. A staged change lives in the panel and is written by
  the pane's one primary action.

## 7. Lists that can grow

| Pattern | Shape |
| :--- | :--- |
| **Picker** (search + select) | a debounced `input[type=search].piq-input` (250 ms, stale reads cancelled), a bounded result list (`20`, with *"N of M matching"*), a checkbox per row, each row carrying the ticker **and its name**. Rows carry `data-symbol` so the render gate can address one without guessing |
| **Selection pane** | the chosen set, one row per item with `data-member`, a Remove per row, `max-height` + scroll, a badge with the count |
| **Group/list of records** | `role="listbox"` + `role="option"`, one row button per record, name on the left (`.is-selected` in accent-soft), meta on the right in `--piq-muted` |
| **Staging** | tick/untick changes a local set; the footer names the delta (`N to add · M to remove`) and the primary action is disabled until there is one; leaving the pane with unsaved changes is refused with a note |

## 8. States a control or panel must have

* **Empty** — a sentence that says what to do ("No group exists yet: name one above and press Create."), never a blank box.
* **Loading** — one muted line at the top of the pane; never a spinner over the whole page.
* **Refused** — the platform's own words in a `.piq-groups-note` (or `.piq-callout-error`), with the parameter or capability
  named. A refusal is never a silent no-op.
* **Read-only** — the capability named (`Opportunity.Update`), and the control **absent**, not disabled (`WI-0200`).
* **Focus** — always visible: `outline: 2px solid var(--piq-accent); outline-offset: 2px` on custom controls, the tinted ring on
  fields. Never `outline: none` without a replacement.

## 9. Accessibility checklist

* Every input has a `<label for>` or an `aria-label`; every icon-only button carries `aria-label` and `title`.
* `role="dialog"` + `aria-modal="true"` + `aria-labelledby` on a window; `role="tablist"`/`tab`/`tabpanel` with
  `aria-selected`/`aria-controls` on a tabbed one.
* Status is text, not colour alone (a badge says *Retired*, not only a red dot).
* The focus order follows the visual order; Escape closes a window and returns focus to the control that opened it.
* Lists that scroll are reachable by keyboard; a checkbox is a real `<input type="checkbox">`, not a styled `div`.

## 10. Proving it (the render gate)

A style claim is a measurement (`DEC-131`). Assert computed style, not appearance:

```powershell
# the control is styled, and as tall as the button beside it
@{ type = 'expression'; expression = "(() => { const f = document.querySelector('[data-action=…]'); const b = document.querySelector('[data-action=…]'); const s = getComputedStyle(f); return (s.borderTopStyle !== 'none') + '|' + (Math.abs(f.getBoundingClientRect().height - b.getBoundingClientRect().height) <= 4); })()"; equals = 'true|true'; description = '…' }

# the window is the wide one, and the pane has two panes
@{ type = 'expression'; expression = "document.querySelector('[data-action=…-dialog]').classList.contains('piq-modal-wide')"; equals = $true; description = '…' }
```

* Always write **both** `atLeast` and `atMost` on a count — a missing `atLeast` defaults to 1, and an "absent" assertion then
  fails on the correct result.
* A boolean HTML attribute (`disabled`, `checked`) is `getAttribute(...) === ''`; assert the **property**
  (`element.disabled`) instead of the attribute's string.
* A gate that mutates shared state owns **exactly one fixture** and leaves it clean — a store with no delete route makes that
  mandatory (`WAVE-4.18`'s `Render fixture` group).

## 10a. Tables: the header names the column, the cell carries the value (`WAVE-6.5`, `WI-0332`)

A table cell must never repeat the name of its own column. If the `<th>` says **Predictability**, the cell says **62**, not **Predictability 62** —
and the same for a badge, a tag or a chip inside a cell: pass the value alone (`<PiqScoreBadge Score="…" />`, `<PiqStatusTag Value="…" />`) and omit
`Label`. The label is the caption of a standalone tile or a header chip; inside a table it is a second copy of the header and it costs the row the
width of a word.

Where the label is right: a `piq-detail-tags`/`piq-detail-facts` chip row with no column headers (`Lifecycle Validated`), a scorecard tile group, the
component gallery, and an `aria-label` — an accessible name is not visible text and must stay descriptive.

## 10b. A button beside a field sits with its control, not the middle of the field (`WAVE-6.17`, `WI-0344`)

A `.piq-field` is a label above its control. A `.piq-button` that sits beside a field in `.piq-actions` or `.piq-sample-row` must line up with the
**control** — bottom-aligned and at the control height (`min-height: 1.9rem`) — not with the vertical centre of the label+control column; the centre is
what made *Run* float between `Assess` and `All tracked`. The rule is `:has(> .piq-field)` so it applies wherever the cluster holds a field, without
naming each page.

## 11. Anti-patterns (each one has cost us a session)

| Do not | Because |
| :--- | :--- |
| Give a control no rule and let the browser draw it | the inputs were "plain rectangles" (`WI-0287`) |
| Add a second rule for the same control | two `.piq-field` rules drifted apart across two surfaces |
| Put a `style="…"` in Razor | it cannot follow the theme, and the render gate cannot read it as a class |
| Invent a colour | the dark palette and `PiqThemeContractTests` will not know it |
| Render a whole store into a panel | the wall of rows moved from the left pane to the right one (`WI-0286`) |
| Hide a control with CSS | a gated panel uses the registry, not `display:none` |
| Use a native `title` as the only label | it is neither touch nor screen-reader accessible |
| Nest a dialog in a dialog | ask in the footer instead (`DEC-182`) |

## 12. Checklist for a new form, panel or window

1. Does it need a window at all? A panel in the page is usually better; a window is for an act that deserves focus.
2. Copy the shell from `PiqSettingsDialog.razor` (form) or the group editor (`Opportunities.razor`, workspace) — never start
   from a blank `<div>`.
3. Every field is `class="piq-input"` with a label; every button is `.piq-button` (one `.piq-button-primary` per pane).
4. Every list that can grow is bounded and scrolls; every long fetch is debounced and its stale answer discarded.
5. Empty / loading / refused / read-only states are all written.
6. Focus: visible rings, Escape, tab order.
7. Render gate: assert the pane renders, the primary action is gated, and — if you made a style claim — measure it.
8. Record the wave in `docs/validation/validation-index.md` with the render numbers.

## 13. Where this lives in the code

| What | Where |
| :--- | :--- |
| The tokens, the control rule, the shell, the tab/list/pane classes | `src/PIQ.Client.Wasm/wwwroot/css/app.css` — the control rule is the last block of the file |
| A form in a window | `src/PIQ.Client.Wasm/Shared/PiqSettingsDialog.razor` |
| A workspace in a window (tabs, two panes, staged save) | `src/PIQ.Client.Wasm/Pages/Opportunities.razor` (the group editor) |
| The panel gate | `src/PIQ.Client.Shared/Panels/PiqPanelCatalog.cs` |
| The theme contract | `tests/PIQ.UnitTests/Client/PiqThemeContractTests.cs` |
| The render gate | `tools/Invoke-ClientRenderCheck.ps1` |

