// PIQ browser diagnostics bridge (WAVE-3.10, DEC-129).
//
// The panel is a Blazor component; this module is the only thing that can hear the browser itself — a script error, an
// unhandled promise rejection — and hand it to the sink the component reads. Nothing else is collected: no console
// history, no network log, no payload. One listener per page lifetime, removed by the same reference it was added with.
//
//   start(dotNetReference) -> void    attaches the two window listeners and forwards to ReportBrowserIssue
//   stop()                 -> void    removes them
//   copy(text)             -> Promise<bool>, whether the clipboard accepted the text

let listeners = null;
let reference = null;

function forward(message, detail) {
    if (!reference) {
        return;
    }

    reference.invokeMethodAsync('ReportBrowserIssue', message, detail ?? null).catch(() => {
        // A disposed component cannot be reported to; it also cannot be a problem for the page.
    });
}

export function start(dotNetReference) {
    stop();

    reference = dotNetReference;

    const onError = (event) => {
        const where = `${event.filename ?? '(no file)'}:${event.lineno ?? 0}:${event.colno ?? 0}`;
        forward(event.message || 'A browser error was raised', `${where}\n${event.error?.stack ?? ''}`);
    };

    const onRejection = (event) => {
        const reason = event?.reason;
        forward('A promise was rejected and nothing handled it', `${reason?.stack ?? reason ?? '(no reason)'}`);
    };

    window.addEventListener('error', onError);
    window.addEventListener('unhandledrejection', onRejection);

    listeners = { onError, onRejection };
}

export function stop() {
    if (listeners) {
        window.removeEventListener('error', listeners.onError);
        window.removeEventListener('unhandledrejection', listeners.onRejection);
    }

    listeners = null;
    reference = null;
}

export async function copy(text) {
    try {
        await navigator.clipboard.writeText(text);
        return true;
    } catch {
        // A browser that refuses the clipboard still shows the text; the caller says so rather than claiming success.
        return false;
    }
}
