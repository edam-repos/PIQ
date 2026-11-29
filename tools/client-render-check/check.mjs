// PIQ client render check — the browser instrument (`WAVE-3.11`, `WI-0096`, `DEC-131`).
//
// The repository refuses a render claim without evidence (`DEC-091`), and its suites cannot start a browser. This driver
// is the smallest instrument that turns "the page paints" into a recorded observation:
//
//   - it launches the browser that is already installed on the machine (Chrome, or Edge as the fallback), headless,
//     with a throwaway profile and the DevTools protocol on a loopback port;
//   - it speaks the protocol with Node's own modules only — no npm package, no CDN, no second origin;
//   - the PowerShell wrapper (`Invoke-ClientRenderCheck.ps1`) signs in the way the app does and hands this script the
//     `piq-session` record to seed, so the page asserted is the signed-in page;
//   - for each named route it asserts a DOM fact, captures a PNG, and reports the numbers.
//
// It deliberately is not a test framework: it is a tool, and its output is the validation record's evidence. A missing
// browser is the caller's named absence (the wrapper exits 2); this script exits 1 on any failed assertion.
//
// Usage (the wrapper is the supported entry point):
//   node check.mjs --browser <path> --base-url <url> --job <job.json> --out <dir> [--timeout 90]

import { spawn } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const DefaultTimeoutMs = 90_000;

function parseArguments(argv) {
    const parsed = { timeout: DefaultTimeoutMs };

    for (let index = 0; index < argv.length; index += 2) {
        const name = argv[index];
        const value = argv[index + 1];
        if (!name.startsWith('--') || value === undefined) {
            throw new Error(`Unrecognised argument: ${name}`);
        }

        parsed[name.slice(2).replace(/-([a-z])/g, (_, letter) => letter.toUpperCase())] = value;
    }

    for (const required of ['browser', 'baseUrl', 'job', 'out']) {
        if (!parsed[required]) {
            throw new Error(`Missing --${required.replace(/[A-Z]/g, letter => `-${letter.toLowerCase()}`)}`);
        }
    }

    parsed.timeout = Number(parsed.timeout) || DefaultTimeoutMs;
    parsed.baseUrl = parsed.baseUrl.replace(/\/+$/, '');

    return parsed;
}

const options = parseArguments(process.argv.slice(2));
const job = JSON.parse(readFileSync(options.job, 'utf8'));

mkdirSync(options.out, { recursive: true });

const profile = mkdtempSync(join(tmpdir(), 'piq-render-'));
const sleep = milliseconds => new Promise(resolve => setTimeout(resolve, milliseconds));

function launchBrowser() {
    const child = spawn(
        options.browser,
        [
            '--headless=new',
            '--disable-gpu',
            '--no-first-run',
            '--no-default-browser-check',
            '--disable-extensions',
            '--disable-background-networking',
            '--disable-component-update',
            '--disable-sync',
            '--metrics-recording-only',
            '--mute-audio',
            '--hide-scrollbars',
            `--user-data-dir=${profile}`,
            '--remote-debugging-port=0',
            '--window-size=1280,1200',
            'about:blank',
        ],
        { stdio: 'ignore' });

    child.on('error', error => {
        console.error(`The browser could not be started: ${error.message}`);
        process.exit(1);
    });

    return child;
}

async function waitForDevToolsEndpoint(deadline) {
    const file = join(profile, 'DevToolsActivePort');

    while (Date.now() < deadline) {
        try {
            const contents = readFileSync(file, 'utf8').split('\n').map(line => line.trim()).filter(Boolean);
            if (contents.length >= 2) {
                return { port: Number(contents[0]), path: contents[1] };
            }
        } catch {
            // The browser is still starting; the file appears once the loopback listener is up.
        }

        await sleep(100);
    }

    throw new Error('The browser did not open its DevTools endpoint in time.');
}

class Protocol {
    constructor(socket) {
        this.socket = socket;
        this.nextId = 0;
        this.pending = new Map();
        this.listeners = [];

        socket.addEventListener('message', event => {
            const message = JSON.parse(event.data);

            if (message.id !== undefined) {
                const entry = this.pending.get(message.id);
                if (!entry) {
                    return;
                }

                this.pending.delete(message.id);
                if (message.error) {
                    entry.reject(new Error(`${entry.method}: ${message.error.message}`));
                } else {
                    entry.resolve(message.result);
                }

                return;
            }

            for (const listener of this.listeners) {
                listener(message);
            }
        });
    }

    on(listener) {
        this.listeners.push(listener);
    }

    send(method, params = {}, sessionId) {
        const id = ++this.nextId;

        return new Promise((resolve, reject) => {
            const timer = setTimeout(() => {
                this.pending.delete(id);
                reject(new Error(`${method} did not answer within 30s.`));
            }, 30_000);

            this.pending.set(id, {
                resolve: value => { clearTimeout(timer); resolve(value); },
                reject: error => { clearTimeout(timer); reject(error); },
            });

            this.socket.send(JSON.stringify({ id, method, params, sessionId }));
        });
    }
}

// A colour may arrive as a hex token or as the rgb() the browser computes for it; both are compared in one form so a
// token in the stylesheet and a computed style on the page can be asserted against each other.
function normaliseColour(value) {
    const colour = String(value ?? '').trim().toLowerCase();

    const hex = colour.match(/^#([0-9a-f]{6})$/);
    if (hex) {
        const number = Number.parseInt(hex[1], 16);
        return `rgb(${(number >> 16) & 255}, ${(number >> 8) & 255}, ${number & 255})`;
    }

    const rgba = colour.match(/^rgba?\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*(?:,\s*([\d.]+)\s*)?\)$/);
    if (rgba) {
        const alpha = rgba[4] === undefined ? 1 : Number(rgba[4]);
        return alpha >= 1
            ? `rgb(${rgba[1]}, ${rgba[2]}, ${rgba[3]})`
            : `rgba(${rgba[1]}, ${rgba[2]}, ${rgba[3]}, ${alpha})`;
    }

    return colour.replace(/\s+/g, ' ');
}

function safeName(name) {
    return name.replace(/[^a-z0-9._-]+/gi, '-').replace(/^-+|-+$/g, '');
}

async function main() {
    launchBrowser();

    const endpoint = await waitForDevToolsEndpoint(Date.now() + 30_000);
    const socket = new WebSocket(`ws://127.0.0.1:${endpoint.port}${endpoint.path}`);

    await new Promise((resolve, reject) => {
        socket.addEventListener('open', resolve, { once: true });
        socket.addEventListener('error', () => reject(new Error('The browser refused the DevTools connection.')), { once: true });
    });

    const protocol = new Protocol(socket);
    const browser = await protocol.send('Browser.getVersion');

    // WAVE-3.22 refinement (DEC-148): the check drives the panel's Copy buttons itself, and a script-dispatched click
    // carries no transient activation, so the browser would refuse the clipboard and the copy path could never be observed.
    // Granting the write for this origin makes it observable; a browser that will not grant it still reports its refusal,
    // which the route's assertion names rather than hides.
    try {
        await protocol.send('Browser.grantPermissions', {
            origin: new URL(options.baseUrl).origin,
            permissions: ['clipboardReadWrite', 'clipboardSanitizedWrite'],
        });
    } catch {
        // No grant: the assertion reads whatever the copy path reports.
    }

    const exceptionEvents = [];
    const consoleErrors = [];
    const consoleMessages = [];
    const networkErrors = [];

    protocol.on(message => {
        if (message.method === 'Runtime.exceptionThrown') {
            const details = message.params.exceptionDetails;
            exceptionEvents.push(details.exception?.description ?? details.text ?? 'uncaught exception');
        }

        if (message.method === 'Runtime.consoleAPICalled' && message.params.type === 'error') {
            consoleErrors.push(message.params.args.map(argument => argument.value ?? argument.description ?? '').join(' '));
        }

        if (message.method === 'Runtime.consoleAPICalled' && message.params.type !== 'error') {
            consoleMessages.push(message.params.args.map(argument => argument.value ?? argument.description ?? '').join(' '));
        }

        if (message.method === 'Log.entryAdded' && message.params.entry.level === 'error') {
            const entry = message.params.entry;
            // A browser asks for /favicon.ico before any page script runs, and the development server probes its own
            // hot-reload settings; neither is a fact about the page. Every other network error fails the route.
            const url = String(entry.url ?? '');
            if (entry.source === 'network' && !url.endsWith('/favicon.ico') && !url.includes('/dotnet-browser-tools/')) {
                networkErrors.push(`${entry.text} ${url}`.trim());
            } else if (entry.source !== 'network') {
                consoleErrors.push(`${entry.source}: ${entry.text}`);
            }
        }
    });

    const { targetId } = await protocol.send('Target.createTarget', { url: 'about:blank' });
    const { sessionId } = await protocol.send('Target.attachToTarget', { targetId, flatten: true });

    await protocol.send('Page.enable', {}, sessionId);
    await protocol.send('Runtime.enable', {}, sessionId);
    await protocol.send('Log.enable', {}, sessionId);
    await protocol.send('Emulation.setDeviceMetricsOverride',
        { width: 1280, height: 1200, deviceScaleFactor: 1, mobile: false }, sessionId);

    async function evaluate(expression) {
        const { result, exceptionDetails } = await protocol.send(
            'Runtime.evaluate',
            { expression, returnByValue: true, awaitPromise: true, userGesture: false },
            sessionId);

        if (exceptionDetails) {
            throw new Error(exceptionDetails.exception?.description ?? exceptionDetails.text ?? 'evaluation failed');
        }

        return result.value;
    }

    async function navigate(url) {
        await protocol.send('Page.navigate', { url }, sessionId);

        const deadline = Date.now() + options.timeout;
        while (Date.now() < deadline) {
            try {
                if (await evaluate('document.readyState') === 'complete') {
                    return;
                }
            } catch {
                // The old document is being replaced; the next poll sees the new one.
            }

            await sleep(100);
        }

        throw new Error(`The page did not finish loading: ${url}`);
    }

    async function waitForReady() {
        const deadline = Date.now() + options.timeout;

        while (Date.now() < deadline) {
            try {
                // Blazor replaces the loading markup once it has booted; a rendered child of #app is the marker this
                // check can rely on whatever the route's own content is.
                const state = await evaluate(`(() => ({
                    ready: document.readyState,
                    app: !!document.querySelector('#app > :not(.loading-progress)'),
                }))()`);

                if (state.ready === 'complete' && state.app) {
                    return;
                }
            } catch {
                // The app is still booting.
            }

            await sleep(150);
        }

        throw new Error('The client did not render within the timeout.');
    }

    async function runAssertion(assertion) {
        if (assertion.type === 'text' || assertion.type === 'colour') {
            const probe = await evaluate(`(() => {
                const element = document.querySelector(${JSON.stringify(assertion.selector)});
                if (!element) { return { found: false }; }
                const style = getComputedStyle(element);
                return {
                    found: true,
                    text: (element.innerText || element.textContent || '').trim(),
                    values: {
                        fill: style.fill,
                        color: style.color,
                        stroke: style.stroke,
                        background: style.backgroundColor,
                    },
                };
            })()`);

            if (!probe.found) {
                return { ...assertion, ok: false, actual: 'element not found' };
            }

            if (assertion.type === 'text') {
                const expected = String(assertion.contains);
                const ok = assertion.ignoreCase === false
                    ? probe.text.includes(expected)
                    : probe.text.toLowerCase().includes(expected.toLowerCase());
                return { ...assertion, ok, actual: probe.text };
            }

            const actual = probe.values[assertion.property];
            const ok = normaliseColour(actual) === normaliseColour(assertion.equals);
            return { ...assertion, ok, actual: `${actual} (${normaliseColour(actual)})` };
        }

        if (assertion.type === 'count') {
            const count = await evaluate(`document.querySelectorAll(${JSON.stringify(assertion.selector)}).length`);
            const ok = count >= (assertion.atLeast ?? 1) && (assertion.atMost === undefined || count <= assertion.atMost);
            return { ...assertion, ok, actual: `${count} element(s)` };
        }

        if (assertion.type === 'expression') {
            const value = await evaluate(assertion.expression);
            return { ...assertion, ok: value === assertion.equals, actual: value ?? 'no value' };
        }

        if (assertion.type === 'attribute') {            const value = await evaluate(
                `(() => { const el = document.querySelector(${JSON.stringify(assertion.selector)}); return el ? el.getAttribute(${JSON.stringify(assertion.name)}) : null; })()`);
            return { ...assertion, ok: value === assertion.equals, actual: value ?? 'element or attribute absent' };
        }

        throw new Error(`Unknown assertion type: ${assertion.type}`);
    }

    const results = [];

    // The session is seeded on the app's own origin. The first navigation boots the client once, signed out; the record
    // is then written and every route navigation afterwards restores it (`DEC-128`). Seeding on any other origin would
    // write a record this page never reads.
    await navigate(`${options.baseUrl}/`);
    await waitForReady();
    await evaluate(job.session
        ? `localStorage.setItem('piq-session', ${JSON.stringify(JSON.stringify(job.session))}); true`
        : "localStorage.removeItem('piq-session'); true");
    await evaluate(job.theme
        ? `localStorage.setItem('piq-theme', ${JSON.stringify(job.theme)}); true`
        : "localStorage.removeItem('piq-theme'); true");

    for (const route of job.routes) {
        exceptionEvents.length = 0;
        consoleErrors.length = 0;
        consoleMessages.length = 0;
        networkErrors.length = 0;

        // A route may depend on browser storage written by an earlier page (the trace level, WAVE-3.20). It is written
        // on the app's own origin immediately before the navigation, so the page reads it during startup exactly as it
        // would after a reload. A null value removes the key.
        for (const [key, value] of Object.entries(route.storage ?? {})) {
            await evaluate(value === null
                ? `localStorage.removeItem(${JSON.stringify(key)}); true`
                : `localStorage.setItem(${JSON.stringify(key)}, ${JSON.stringify(String(value))}); true`);
        }

        const started = Date.now();
        let failure = null;
        let assertions = [];
        let thenAssertions = [];

        try {
            await navigate(options.baseUrl + route.path);
            await waitForReady();

            if (route.waitFor) {
                const deadline = Date.now() + options.timeout;
                while (Date.now() < deadline) {
                    if (await evaluate(`!!document.querySelector(${JSON.stringify(route.waitFor)})`)) {
                        break;
                    }
                    await sleep(150);
                }
            }

            // Assertions are polled, not sampled once: a chart library may still be drawing when the shell has rendered.
            const deadline = Date.now() + options.timeout;
            for (;;) {
                assertions = [];
                for (const assertion of route.assertions ?? []) {
                    assertions.push(await runAssertion(assertion));
                }

                if (assertions.every(assertion => assertion.ok) || Date.now() > deadline) {
                    break;
                }

                await sleep(250);
            }

            if (route.after) {
                await evaluate(route.after);
                await sleep(250);
            }

            // A route may act after its first assertions — the theme toggle is the case this exists for — and assert
            // again. That is what proves a panel already drawn follows a change instead of keeping its first palette.
            if (route.then) {
                await evaluate(route.then.action);

                const deadline = Date.now() + Math.min(options.timeout, 20_000);
                for (;;) {
                    thenAssertions = [];
                    for (const assertion of route.then.assertions ?? []) {
                        thenAssertions.push(await runAssertion(assertion));
                    }

                    if (thenAssertions.every(assertion => assertion.ok) || Date.now() > deadline) {
                        break;
                    }

                    await sleep(250);
                }

                // The action may leave the page in the opposite theme; the next route must start where this run
                // intended, so the restore puts it back.
                if (route.then.restore) {
                    await evaluate(route.then.restore);
                    await sleep(250);
                }
            }
        } catch (error) {
            failure = error.message;
        }

        const screenshot = join(options.out, `${safeName(route.name)}.png`);
        try {
            const capture = await protocol.send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: false }, sessionId);
            writeFileSync(screenshot, Buffer.from(capture.data, 'base64'));
        } catch (error) {
            failure = failure ?? `screenshot failed: ${error.message}`;
        }

        // A route may ask for the text it rendered and the chart canvases it holds. That is diagnostic output for the
        // person writing an assertion, not an assertion itself: it never decides the route's result.
        let dump = null;
        if (route.dump) {
            try {
                dump = await evaluate(`(() => ({
                    text: (document.body.innerText || '').slice(0, 4000),
                    apexCharts: document.querySelectorAll('.apexcharts-canvas').length,
                    plotlyCharts: document.querySelectorAll('.plotly').length,
                }))()`);
            } catch (error) {
                dump = { text: `dump failed: ${error.message}` };
            }
        }

        const ok = failure === null
            && assertions.every(assertion => assertion.ok)
            && thenAssertions.every(assertion => assertion.ok)
            && exceptionEvents.length === 0
            && (route.tolerateNetworkErrors === true || networkErrors.length === 0);

        results.push({
            name: route.name,
            path: route.path,
            ok,
            failure,
            assertions: assertions.map(assertion => ({
                description: assertion.description ?? assertion.type,
                ok: assertion.ok,
                actual: assertion.actual,
            })),
            thenAssertions: thenAssertions.map(assertion => ({
                description: assertion.description ?? assertion.type,
                ok: assertion.ok,
                actual: assertion.actual,
            })),
            exceptions: [...exceptionEvents],
            consoleErrors: [...consoleErrors],
            consoleMessages: [...consoleMessages],
            networkErrors: [...networkErrors],
            screenshot: screenshot,
            dump,
            elapsedMs: Date.now() - started,
        });
    }

    try {
        socket.close();
    } catch {
        // The browser is going away anyway.
    }

    try {
        rmSync(profile, { recursive: true, force: true, maxRetries: 3 });
    } catch {
        // A profile the browser still holds is cleaned by the operating system later; it is a temp directory.
    }

    console.log(`RESULT_JSON ${JSON.stringify({
        browser: browser.product,
        baseUrl: options.baseUrl,
        theme: job.theme ?? null,
        routes: results,
        ok: results.every(result => result.ok),
    })}`);

    process.exit(results.every(result => result.ok) ? 0 : 1);
}

main().catch(error => {
    console.error(`The render check failed to run: ${error.message}`);
    process.exit(1);
});
