// PIQ chart palette interop for the two Blazor-rendered chart libraries (`WAVE-3.11`, `WI-0170`, `DEC-127`).
//
// The price chart and the diagram engine read the palette in JavaScript, so they follow a theme change without Blazor.
// ApexCharts and Plotly are rendered from C#, so their options have to be rebuilt in C# when the theme changes — but
// the palette must still live in the stylesheet, in both blocks, or the panels would carry a second copy of the colours.
//
// This module is the seam: it reads the named tokens from CSS, and it tells .NET when the document's theme attribute
// changes (`piq-theme-changed`, owned by js/piq-theme.js). It owns no colour of its own.
//
// Contract with C# (Services/PiqChartTheme.cs), pinned by PiqChartThemeContractTests:
//   read()                  -> { text, grid, axis, line, surface, border, textStrong, theme }
//   start(dotNetReference)  -> the same object, after subscribing .NET to the theme event
//   stop()                  -> void, removes the subscription

const tokens = Object.freeze({
    text: '--piq-chart-text',
    grid: '--piq-chart-grid',
    axis: '--piq-chart-axis',
    line: '--piq-chart-line',
    surface: '--piq-surface',
    border: '--piq-border',
    textStrong: '--piq-text'
});

let reference = null;

function css(name) {
    return getComputedStyle(document.documentElement).getPropertyValue(name).trim();
}

function announce() {
    // A .NET object that has gone away is not an error worth reporting: the page is being torn down.
    reference?.invokeMethodAsync('OnThemeChanged').catch(() => { });
}

export function read() {
    const palette = {};

    for (const [key, name] of Object.entries(tokens)) {
        palette[key] = css(name);
    }

    palette.theme = document.documentElement.getAttribute('data-theme') === 'dark' ? 'dark' : 'light';

    return palette;
}

export function start(dotNetReference) {
    stop();
    reference = dotNetReference;
    document.addEventListener('piq-theme-changed', announce);

    return read();
}

export function stop() {
    if (reference === null) {
        return;
    }

    document.removeEventListener('piq-theme-changed', announce);
    reference = null;
}
