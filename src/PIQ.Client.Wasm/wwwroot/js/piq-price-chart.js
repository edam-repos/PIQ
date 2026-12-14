// PIQ price chart interop (WI-0037, WI-0102, DEC-071, DEC-082).
//
// The only JavaScript in this client that draws a chart, and it draws nothing the platform did not record or compute:
// the caller hands it one object per recorded session (see PiqCandleSeries in PIQ.Client.Shared) and, beside them, the
// moving-average line the platform computed (PiqMovingAverageLine). It averages nothing, returns nothing and resamples
// nothing — every value it plots arrived in the payload (DEC-035, DEC-070, DEC-078).
//
// Contract with C# (PiqPriceChart.razor), which is pinned by PiqChartInteropContractTests:
//   isAvailable()                  -> bool, whether the vendored library is present
//   render(handle, id, rows, line, overlay) -> number, a handle the caller must dispose
//   update(handle, rows, line, overlay)     -> void, replaces the drawn series, line and overlay
//   dispose(handle)                -> void, removes the chart and every DOM node it created
//
// `line` is `{ label, points: [{ time, value }] }` or null/empty for "no line". It grew as an argument rather than a
// fifth export so a caller cannot draw the candles and forget the line (DEC-082).
//
// Every handle is removed exactly once, and dispose is safe to call twice or with a stale handle, because a Blazor
// component can be torn down while the browser is still finishing a render.

const charts = new Map();
let nextHandle = 1;

function library() {
    const lib = globalThis.LightweightCharts;
    if (!lib || typeof lib.createChart !== 'function') {
        return null;
    }

    return lib;
}

// The palette lives in CSS (WAVE-3.7): the chart reads the same variables the page uses, so it never leaves the theme.
// A variable that is absent falls back to the light value; the stylesheet is the source of truth, not this file.
function css(name, fallback) {
    const value = getComputedStyle(document.documentElement).getPropertyValue(name).trim();
    return value || fallback;
}

function palette() {
    return {
        text: css('--piq-chart-text', '#5b6773'),
        grid: css('--piq-chart-grid', 'rgba(91, 103, 115, 0.16)'),
        axis: css('--piq-chart-axis', 'rgba(91, 103, 115, 0.35)'),
        line: css('--piq-chart-line', '#1f6feb'),
        up: css('--piq-healthy', '#1a7f37'),
        down: css('--piq-critical', '#cf222e'),
        pattern: css('--piq-caution', '#bf8700')
    };
}

// A translucent version of a palette colour, for the volume bars. A value that is not a six-digit hex is returned as
// it arrived rather than guessed at, so a named colour or an rgb() still works.
function withAlpha(colour, alpha) {
    const value = (colour || '').trim();

    if (!/^#[0-9a-f]{6}$/i.test(value)) {
        return value;
    }

    const number = Number.parseInt(value.slice(1), 16);
    return `rgba(${(number >> 16) & 255}, ${(number >> 8) & 255}, ${number & 255}, ${alpha})`;
}

// The recorded rows, mapped to the library's own candlestick and histogram shapes. No value is changed.
function toCandles(rows) {
    return rows.map(row => ({
        time: row.time,
        open: Number(row.open),
        high: Number(row.high),
        low: Number(row.low),
        close: Number(row.close)
    }));
}

function toVolumes(rows, colours) {
    const up = withAlpha(colours.up, 0.45);
    const down = withAlpha(colours.down, 0.45);

    return rows.map(row => ({
        time: row.time,
        value: Number(row.volume),
        color: row.isUp ? up : down
    }));
}

// The platform's averages, mapped one-to-one. Nothing is summed, divided or interpolated here: a session the platform
// served no point for is a session this line does not carry.
function toLinePoints(line) {
    return line.points.map(point => ({
        time: point.time,
        value: Number(point.value)
    }));
}

function draw(state, rows) {
    const colours = palette();
    state.rows = rows;
    state.candles.setData(toCandles(rows));
    state.volumes.setData(toVolumes(rows, colours));
}

// WAVE-4.10 (WI-0260): the cup-and-handle overlay. Every point and every level arrives in the payload; this draws them and
// measures nothing. A detection that is not a pattern arrives as null, and the previous overlay is removed.
function applyOverlay(state, overlay) {
    if (state.patternSeries) {
        try {
            state.chart.removeSeries(state.patternSeries);
        } catch {
            // The chart may already have been torn down; the series goes with it.
        }

        state.patternSeries = null;
    }

    if (Array.isArray(state.patternLines)) {
        state.patternLines.forEach((line) => {
            try {
                state.candles.removePriceLine(line);
            } catch {
                // Same: a removed chart owns nothing.
            }
        });
    }

    state.patternLines = [];
    state.overlay = overlay;

    if (!overlay || !Array.isArray(overlay.points) || overlay.points.length === 0) {
        return;
    }

    const colour = palette().pattern;

    const series = state.chart.addSeries(state.lib.LineSeries, {
        color: colour,
        lineWidth: 1,
        lineStyle: 2,
        pointMarkersVisible: true,
        pointMarkersRadius: 3,
        priceLineVisible: false,
        lastValueVisible: false,
        title: overlay.label
    });

    series.setData(overlay.points.map((point) => ({
        time: point.time,
        value: Number(point.value)
    })));

    const lines = (overlay.lines || []).map((line) => state.candles.createPriceLine({
        price: Number(line.value),
        color: colour,
        lineWidth: 1,
        lineStyle: 2,
        axisLabelVisible: true,
        title: line.label
    }));

    state.patternSeries = series;
    state.patternLines = lines;
}

// Draws the served line, replaces it when the window or the points moved, and removes it when the read carried none.
function applyLine(state, line) {
    const points = line && Array.isArray(line.points) ? line.points : [];

    if (points.length === 0) {
        if (state.line) {
            state.chart.removeSeries(state.line);
            state.line = null;
        }

        return;
    }

    if (!state.line) {
        state.line = state.chart.addSeries(state.lib.LineSeries, {
            color: palette().line,
            lineWidth: 2,
            priceLineVisible: false,
            lastValueVisible: true,
            title: line.label
        });
    } else {
        state.line.applyOptions({ title: line.label });
    }

    state.line.setData(toLinePoints(line));
}

// Repaints the chart in the palette currently in force. A theme change is a document event (js/piq-theme.js), so a
// chart that is already drawn follows the page instead of staying in the previous palette until it is re-created.
function applyTheme(state) {
    const colours = palette();

    state.chart.applyOptions({
        layout: {
            background: { type: 'solid', color: 'transparent' },
            textColor: colours.text,
            attributionLogo: false
        },
        grid: {
            vertLines: { color: colours.grid },
            horzLines: { color: colours.grid }
        },
        rightPriceScale: { borderColor: colours.axis },
        timeScale: { borderColor: colours.axis }
    });

    state.candles.applyOptions({
        upColor: colours.up,
        downColor: colours.down,
        borderVisible: false,
        wickUpColor: colours.up,
        wickDownColor: colours.down
    });

    state.line?.applyOptions({ color: colours.line });

    // The overlay is redrawn rather than recoloured: its price lines are created against the candle series and cannot be
    // recoloured in place.
    applyOverlay(state, state.overlay);

    if (Array.isArray(state.rows)) {
        state.volumes.setData(toVolumes(state.rows, colours));
    }
}

export function isAvailable() {
    return library() !== null;
}

export function render(elementId, rows, line, overlay) {
    const lib = library();
    const element = document.getElementById(elementId);

    if (!lib || !element || !Array.isArray(rows) || rows.length === 0) {
        return 0;
    }

    const colours = palette();

    const chart = lib.createChart(element, {
        autoSize: true,
        layout: {
            background: { type: 'solid', color: 'transparent' },
            textColor: colours.text,
            attributionLogo: false
        },
        grid: {
            vertLines: { color: colours.grid },
            horzLines: { color: colours.grid }
        },
        rightPriceScale: { borderColor: colours.axis },
        timeScale: { borderColor: colours.axis, fixLeftEdge: true, fixRightEdge: true },
        crosshair: { mode: 0 }
    });

    const candles = chart.addSeries(lib.CandlestickSeries, {
        upColor: colours.up,
        downColor: colours.down,
        borderVisible: false,
        wickUpColor: colours.up,
        wickDownColor: colours.down
    });

    const volumes = chart.addSeries(lib.HistogramSeries, {
        priceFormat: { type: 'volume' },
        priceScaleId: 'volume',
        priceLineVisible: false,
        lastValueVisible: false
    });

    chart.priceScale('volume').applyOptions({ scaleMargins: { top: 0.8, bottom: 0 } });

    const handle = nextHandle++;
    const state = { chart, candles, volumes, element, lib, line: null, rows: null, onTheme: null, patternSeries: null, patternLines: [], overlay: null };
    charts.set(handle, state);

    state.onTheme = () => applyTheme(state);
    document.addEventListener('piq-theme-changed', state.onTheme);

    draw(state, rows);
    applyLine(state, line);
    applyOverlay(state, overlay);

    return handle;
}

export function update(handle, rows, line, overlay) {
    const state = charts.get(handle);

    if (!state || !Array.isArray(rows) || rows.length === 0) {
        return;
    }

    draw(state, rows);
    applyLine(state, line);
    applyOverlay(state, overlay);
}

export function dispose(handle) {
    const state = charts.get(handle);

    if (!state) {
        return;
    }

    charts.delete(handle);

    if (state.onTheme) {
        document.removeEventListener('piq-theme-changed', state.onTheme);
    }

    try {
        state.chart.remove();
    } catch {
        // The library tears the chart down already when its container leaves the DOM; a second removal is not an
        // error worth surfacing, and the handle is gone either way.
    }

    if (state.element) {
        state.element.replaceChildren();
    }
}
