# PIQ 08 — UI Taxonomy and Workbench

**Status**: derived from `docs/overview/PIQ 08 UI Taxonomy & Workbench.docx` and reconciled with the client as built · **Owner**: architecture ·
**Companions**: `PIQ-08-UI-Styling-Standard.md` (the token set, the one control style, the window shells and the render-gate assertions)

## What the paper says

The presentation layer exists to **facilitate understanding, not execution**: knowledge before telemetry, fact separated from meaning, expectation
governance over static tracking, and analyst-grade density. The dashboard is the command centre; four workbenches are the deep-dive surfaces; the
drawer is the AI explanation surface; and every visual component belongs to one of four taxonomy categories. It is a Blazor WebAssembly client with
MudBlazor structures, Tailwind styling and a three-tier chart stack.

## The dashboard, zone by zone, and where it is

| Zone (paper) | What it shows | Where it lives |
| :--- | :--- | :--- |
| Banner | identity plus the composite scores (opportunity, risk, confidence, predictability, thesis health) | the dashboard header and the scorecard read |
| 1. Price action and technical confirmation | candlesticks, volume, confirmation badges | `PiqPriceChart` over the vendored TradingView Lightweight Charts, with the cup-and-handle overlay (`WAVE-4.10`) |
| 2. Expectation vs predictability quadrant | confidence against predictability, with Bull/Base/Bear bands | the expectation read and the quadrant plot (Plotly surface where a matrix is needed) |
| 3. Living thesis and assumption health | assumption tree, health gauge | `PiqThesisDiagram` (hand-written SVG over tokens — **not** Mermaid at run time, `DEC-063`/`DEC-132`) |
| 4. Total-return attribution | capital, premium, dividend, risk-adjusted | `PiqAttributionChart` over ApexCharts |
| 5. Event-to-expectation stream | events with impact and recalibration deltas | the event timeline read |
| Drawer | the agent explanation, tabbed by role, marked as interpretation | `PiqAgentDrawer` — reads the recorded turns, and the guardrail keeps it read-only (`WAVE-6.1`) |

**Where this document differs from the paper, deliberately.** The paper names Mermaid for the thesis tree and Plotly for the quadrant; the platform
draws the thesis tree and the strips **hand-written in SVG over the design tokens** (`DEC-063`, `DEC-132`) and uses Plotly only where a surface needs
it. The paper's stack is the intent; the styling standard is the contract, and the render gate (`DEC-131`) is what proves a screen paints.

## The four workbenches

| Workbench (paper) | What it is for | Where it lives |
| :--- | :--- | :--- |
| Living thesis and expectation | authoring and auditing theses, assumptions, catalysts, variance post-mortems | the thesis workbench and its editor |
| Multi-factor opportunity explorer | high-density screening across the MOIF dimensions | the dashboard's candidate grid and the valuation workbench |
| Multi-domain risk and volatility | Greeks, surfaces, correlations, stress | `WorkbenchRisk` and the risk reads (exposure, concentration, correlation) |
| Digital investment memory and analogues | search over filings, transcripts and post-mortems; analogue matching | the memory and search surfaces, the catalog viewer |

## The component taxonomy, as built

| Category (paper) | Examples named | What exists |
| :--- | :--- | :--- |
| A — shell and layout | main layout, nav menu, page header, card container | the layout, the drawer navigation, the page shells |
| B — data display | score badge, metric tile, health gauge, status tag | the score and status components in the shared library |
| C — visual analytics | price chart, attribution chart, surface plot, thesis diagram | `PiqPriceChart`, `PiqAttributionChart`, `PiqThesisDiagram`, the board strip |
| D — editors and narrative | thesis editor, event stream, agent drawer, document viewer | the thesis editor, the event timeline, `PiqAgentDrawer`, the catalog viewer |

**One control, one look.** A new screen takes the tokens and the control style from `PIQ-08-UI-Styling-Standard.md`; it does not invent a colour, a
spacing or a second button shape. The measurement that proves it is in `tools/Invoke-ClientRenderCheck.ps1` (`DEC-131`, `WAVE-4.14`).

## State and interoperability rules the client follows

* **Binds, never computes.** Every number on screen arrives from the platform; the client never derives an analytic value (`DEC-035`).
* **Async, cancellable, parameterised.** Data loads in `OnInitializedAsync`/`OnParametersSetAsync` with a `CancellationToken`; components receive
  data through parameters and report actions through `EventCallback`.
* **JS interop isolated.** Chart calls go through the interop service and the vendored scripts, never inline in Razor.
* **Disposal.** A component that subscribes or registers a listener implements `IDisposable`/`IAsyncDisposable`.
* **Honest empty states.** A panel with no recorded fact says so and names why; it does not render a zero or a placeholder number.

## What is not built

The paper's dashboard is largely delivered, but three paper surfaces remain items: a **catalog read for the browser** (`WI-0309`), the **memory
record's narrative** (`WI-0310`) and an explicit **thesis-map dependency record** (`WI-0315`). They are `PROPOSED` in the backlog, not silently
missing from this taxonomy.
