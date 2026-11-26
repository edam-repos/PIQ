// PIQ price chart interop (WI-0037, DEC-071).
//
// The only JavaScript in this client that draws a chart, and it draws nothing the platform did not record: the caller
// hands it one object per recorded session (see PiqCandleSeries in PIQ.Client.Shared) and this module plots them. It
// computes no average, no return and no resampling — a moving average is deliberately absent (DEC-070).
//
// Contract with C# (PiqPriceChart.razor), which is pinned by PiqChartInteropContractTests:
//   isAvailable()            -> bool, whether the vendored library is present
//   render(handle, id, rows) -> number, a handle the caller must dispose
//   update(handle, rows)     -> void, replaces the drawn series
//   dispose(handle)          -> void, removes the chart and every DOM node it created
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

function toVolumes(rows) {
    return rows.map(row => ({
        time: row.time,
        value: Number(row.volume),
        color: row.isUp ? 'rgba(63, 185, 80, 0.45)' : 'rgba(248, 81, 73, 0.45)'
    }));
}

function draw(state, rows) {
    state.candles.setData(toCandles(rows));
    state.volumes.setData(toVolumes(rows));
}

export function isAvailable() {
    return library() !== null;
}

export function render(elementId, rows) {
    const lib = library();
    const element = document.getElementById(elementId);

    if (!lib || !element || !Array.isArray(rows) || rows.length === 0) {
        return 0;
    }

    const chart = lib.createChart(element, {
        autoSize: true,
        layout: {
            background: { type: 'solid', color: 'transparent' },
            textColor: '#9aa7b4',
            attributionLogo: false
        },
        grid: {
            vertLines: { color: 'rgba(154, 167, 180, 0.12)' },
            horzLines: { color: 'rgba(154, 167, 180, 0.12)' }
        },
        rightPriceScale: { borderColor: 'rgba(154, 167, 180, 0.25)' },
        timeScale: { borderColor: 'rgba(154, 167, 180, 0.25)', fixLeftEdge: true, fixRightEdge: true },
        crosshair: { mode: 0 }
    });

    const candles = chart.addSeries(lib.CandlestickSeries, {
        upColor: '#3fb950',
        downColor: '#f85149',
        borderVisible: false,
        wickUpColor: '#3fb950',
        wickDownColor: '#f85149'
    });

    const volumes = chart.addSeries(lib.HistogramSeries, {
        priceFormat: { type: 'volume' },
        priceScaleId: 'volume',
        priceLineVisible: false,
        lastValueVisible: false
    });

    chart.priceScale('volume').applyOptions({ scaleMargins: { top: 0.8, bottom: 0 } });

    const handle = nextHandle++;
    const state = { chart, candles, volumes, element };
    charts.set(handle, state);

    draw(state, rows);

    return handle;
}

export function update(handle, rows) {
    const state = charts.get(handle);

    if (!state || !Array.isArray(rows) || rows.length === 0) {
        return;
    }

    draw(state, rows);
}

export function dispose(handle) {
    const state = charts.get(handle);

    if (!state) {
        return;
    }

    charts.delete(handle);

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
