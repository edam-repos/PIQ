// PIQ diagram interop (WI-0039, DEC-083, DEC-084, DEC-088).
//
// The only JavaScript in this client that draws a diagram, and it draws only the source it is handed: the caller
// composes the Mermaid text in C# from recorded rows (PiqThesisDiagram / PiqEventFlowDiagram in PIQ.Client.Shared) and
// this module renders it, scales it and disposes it. It invents no node, no edge and no colour.
//
// Contract with C# (PiqMermaidDiagram.razor), pinned by PiqMermaidInteropContractTests:
//   isAvailable()               -> Promise<bool>, whether the engine could be loaded in this browser
//   render(id, source)          -> Promise<number>, a handle the caller must dispose; 0 when there was nothing to draw
//   zoom(handle, factor)        -> void, multiplies the scale; 0 resets it to 1
//   dispose(handle)             -> void, removes the SVG, every listener this module added and the handle
//
// Mermaid 12.3.0 (MIT) is vendored at js/vendor/mermaid.min.js and loaded *lazily*: the 5.28 MB engine is fetched on the
// first diagram this page renders and on no other page (DEC-083). It is loaded as a classic <script> from this
// application's own origin — never a CDN — because the bundle assigns `globalThis.mermaid` from a top-level `var`, which
// only works as a classic script, and because a CDN would be a second origin observing every analyst's page load
// (DEC-069).
//
// The engine is initialised with `securityLevel: 'strict'` (DOMPurify over the produced SVG, click handlers disabled) and
// `htmlLabels: true`. The label path matters: labels are HTML inside a foreignObject, so the HTML entities the C# escaper
// writes (&quot; &amp; &lt; &gt;) are decoded by the browser and a recorded statement that contains a quote or an angle
// bracket renders as written. With `htmlLabels: false` those entities would be inserted as literal text instead.

const diagrams = new Map();
const MinimumScale = 0.25;
const MaximumScale = 4;
const VendorPath = './vendor/mermaid.min.js';
const Version = '12.3.0';

let engine = null;
let loading = null;
let nextHandle = 1;

// Loads the vendored engine once, through a same-origin classic script. A failed load is forgettable so a later attempt
// can try again; a successful one is kept for the life of the page.
function loadEngine() {
    if (engine) {
        return Promise.resolve(engine);
    }

    if (loading) {
        return loading;
    }

    loading = new Promise((resolve, reject) => {
        const script = document.createElement('script');
        script.src = new URL(VendorPath, import.meta.url).href;
        script.async = true;
        script.dataset.piqMermaid = Version;

        script.onload = () => {
            const loaded = globalThis.mermaid;

            if (!loaded || typeof loaded.render !== 'function') {
                loading = null;
                reject(new Error('The vendored Mermaid engine did not register itself.'));
                return;
            }

            try {
                loaded.initialize({
                    startOnLoad: false,
                    securityLevel: 'strict',
                    theme: 'dark',
                    logLevel: 'fatal',
                    fontFamily: "'Segoe UI', 'Helvetica Neue', Helvetica, Arial, sans-serif",
                    flowchart: { useMaxWidth: false, htmlLabels: true }
                });
            } catch (error) {
                loading = null;
                reject(error);
                return;
            }

            engine = loaded;
            resolve(engine);
        };

        script.onerror = () => {
            loading = null;
            reject(new Error('The vendored Mermaid engine could not be loaded from this application.'));
        };

        document.head.appendChild(script);
    });

    return loading;
}

// The diagram's own coordinate space, read from the SVG the library produced. The fallback is a drawing size, never a
// value: nothing here measures or derives a recorded number.
function intrinsicSize(svg) {
    const box = (svg.getAttribute('viewBox') || '').split(/[\s,]+/).map(Number);

    if (box.length === 4 && box.every(Number.isFinite) && box[2] > 0 && box[3] > 0) {
        return { width: box[2], height: box[3] };
    }

    const width = Number.parseFloat(svg.getAttribute('width'));
    const height = Number.parseFloat(svg.getAttribute('height'));

    if (Number.isFinite(width) && width > 0 && Number.isFinite(height) && height > 0) {
        return { width, height };
    }

    return { width: 800, height: 600 };
}

// Applies the scale by sizing the SVG, so the container scrolls instead of clipping. `transform: scale` would not grow
// the scroll extent and the diagram could not be panned to its far corner.
function applyScale(state) {
    if (!state.svg) {
        return;
    }

    state.svg.style.maxWidth = 'none';
    state.svg.style.width = `${state.base.width * state.scale}px`;
    state.svg.style.height = `${state.base.height * state.scale}px`;
}

function attachListeners(state) {
    const container = state.container;

    state.onWheel = (event) => {
        if (!event.ctrlKey && !event.metaKey) {
            return;
        }

        event.preventDefault();
        scaleBy(state, event.deltaY < 0 ? 1.1 : 1 / 1.1);
    };

    state.onPointerDown = (event) => {
        if (event.button !== 0 || event.pointerType === 'touch') {
            // Touch keeps the browser's own panning; the drag is for a mouse or a pen.
            return;
        }

        state.dragging = { x: event.clientX, y: event.clientY, left: container.scrollLeft, top: container.scrollTop };
        container.setPointerCapture?.(event.pointerId);
    };

    state.onPointerMove = (event) => {
        if (!state.dragging) {
            return;
        }

        container.scrollLeft = state.dragging.left - (event.clientX - state.dragging.x);
        container.scrollTop = state.dragging.top - (event.clientY - state.dragging.y);
    };

    state.onPointerUp = () => {
        state.dragging = null;
    };

    state.onDoubleClick = () => scaleBy(state, 0);

    container.addEventListener('wheel', state.onWheel, { passive: false });
    container.addEventListener('pointerdown', state.onPointerDown);
    container.addEventListener('pointermove', state.onPointerMove);
    container.addEventListener('pointerup', state.onPointerUp);
    container.addEventListener('pointercancel', state.onPointerUp);
    container.addEventListener('dblclick', state.onDoubleClick);
}

function detachListeners(state) {
    const container = state.container;

    // Every listener this module attached is removed by the same reference it was added with, so a torn-down component
    // holds no handler (DEC-071, DEC-088).
    container.removeEventListener('wheel', state.onWheel);
    container.removeEventListener('pointerdown', state.onPointerDown);
    container.removeEventListener('pointermove', state.onPointerMove);
    container.removeEventListener('pointerup', state.onPointerUp);
    container.removeEventListener('pointercancel', state.onPointerUp);
    container.removeEventListener('dblclick', state.onDoubleClick);
}

function scaleBy(state, factor) {
    const next = factor === 0 ? 1 : state.scale * factor;
    state.scale = Math.min(MaximumScale, Math.max(MinimumScale, next));
    applyScale(state);
}

export async function isAvailable() {
    try {
        await loadEngine();
        return true;
    } catch {
        return false;
    }
}

export async function render(elementId, source) {
    const container = document.getElementById(elementId);

    if (!container || typeof source !== 'string' || source.trim().length === 0) {
        return 0;
    }

    const mermaid = await loadEngine();
    const handle = nextHandle++;
    const result = await mermaid.render(`piq-mermaid-${handle}`, source);

    if (!result || typeof result.svg !== 'string' || result.svg.length === 0) {
        return 0;
    }

    // The SVG is the library's output for the source it was given — never a string this module assembled.
    container.replaceChildren();
    container.innerHTML = result.svg;

    const svg = container.querySelector('svg');

    if (!svg) {
        // A render that produced no SVG is a failed render, not an empty diagram: leave the container empty and let the
        // component fall back with its reason.
        container.replaceChildren();
        return 0;
    }

    const state = { container, svg, base: intrinsicSize(svg), scale: 1, dragging: null };

    attachListeners(state);
    applyScale(state);

    diagrams.set(handle, state);

    return handle;
}

export function zoom(handle, factor) {
    const state = diagrams.get(handle);

    if (!state || !Number.isFinite(factor)) {
        return;
    }

    scaleBy(state, factor);
}

export function dispose(handle) {
    const state = diagrams.get(handle);

    if (!state) {
        return;
    }

    diagrams.delete(handle);
    detachListeners(state);

    // "Disposed" for a static SVG means the node, the listeners and the handle are gone: the engine itself stays
    // loaded for the next diagram on this page (DEC-088).
    state.container.replaceChildren();
}
