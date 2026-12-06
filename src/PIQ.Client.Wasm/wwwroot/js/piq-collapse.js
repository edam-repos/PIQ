// WAVE-3.39 (DEC-163): every panel and zone can collapse.
//
// The decision was "everywhere", and the pages are hand-written Blazor sections — about thirty of them across the dashboard and the
// workbenches. Rather than rewrite each page, this module enhances the sections the platform already marks: `section.piq-zone` and
// `section.piq-panel`. Each gets a toggle in its header (or beside its title), the collapsed state is remembered per identity and page
// in localStorage, and a MutationObserver re-applies the enhancement after a Blazor render, so a re-render never loses the control.
//
// The rules: open by default, never hide the title, keep the toggle reachable by keyboard, and expand everything for print.

const STATE_PREFIX = 'piq.collapse:';
const SECTION_SELECTOR = 'section.piq-zone, section.piq-panel';
const TOGGLE_CLASS = 'piq-collapse-toggle';

/** The element a section's toggle belongs in: the zone header, a header, or the section itself. */
function headerOf(section) {
    return section.querySelector(':scope > .piq-zone-header')
        ?? section.querySelector(':scope > header')
        ?? section;
}

/** The section's title, used as the state key and the accessible name. */
function titleOf(section) {
    const heading = section.querySelector(':scope > .piq-zone-header h2, :scope > header h2, :scope > h2, :scope h2');
    return (heading?.textContent ?? '').trim();
}

function keyFor(title) {
    return `${STATE_PREFIX}${window.location.pathname}|${title}`;
}

function stored(title) {
    try {
        return window.localStorage.getItem(keyFor(title)) === 'true';
    } catch {
        return false;
    }
}

function remember(title, collapsed) {
    try {
        window.localStorage.setItem(keyFor(title), collapsed ? 'true' : 'false');
    } catch {
        // A browser that refuses storage still gets the toggle; it simply does not remember the state.
    }
}

/** Applies a section's remembered state to the DOM and its toggle. */
function apply(section, button, title) {
    const collapsed = section.dataset.piqCollapsed === 'true' || (section.dataset.piqCollapsed === undefined && stored(title));

    section.dataset.piqCollapsed = collapsed ? 'true' : 'false';
    button.setAttribute('aria-expanded', collapsed ? 'false' : 'true');
    button.setAttribute('aria-label', `${collapsed ? 'Expand' : 'Collapse'} ${title}`);
    button.setAttribute('title', `${collapsed ? 'Expand' : 'Collapse'} ${title}`);
    button.classList.toggle('piq-collapse-toggle-collapsed', collapsed);
}

function createToggle(section) {
    const title = titleOf(section);

    if (!title) {
        return null;
    }

    const button = document.createElement('button');
    button.type = 'button';
    button.className = TOGGLE_CLASS;
    button.setAttribute('aria-expanded', 'true');
    button.innerHTML = `
        <svg viewBox="0 0 24 24" width="16" height="16" aria-hidden="true" focusable="false">
            <path fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" d="M6 9l6 6 6-6" />
        </svg>`;

    button.addEventListener('click', () => {
        const collapsed = section.dataset.piqCollapsed !== 'true';

        section.dataset.piqCollapsed = collapsed ? 'true' : 'false';
        remember(title, collapsed);
        apply(section, button, title);
    });

    const header = headerOf(section);

    header.classList.add('piq-collapse-header');
    header.appendChild(button);
    apply(section, button, title);

    return button;
}

function enhance(section) {
    if (section.dataset.piqCollapseReady === 'true') {
        // A Blazor render can replace the header's children; put the control back if it went with them.
        if (!section.querySelector(`:scope .${TOGGLE_CLASS}`)) {
            section.dataset.piqCollapseReady = 'false';
        } else {
            return;
        }
    }

    const button = createToggle(section);

    if (button) {
        section.dataset.piqCollapseReady = 'true';
    }
}

function enhanceAll() {
    document.querySelectorAll(SECTION_SELECTOR).forEach(enhance);
}

/** Starts the behaviour once per page load and keeps it applied across Blazor renders. */
export function init() {
    if (!window.__piqCollapseObserver) {
        window.__piqCollapseObserver = new MutationObserver(() => enhanceAll());
        window.__piqCollapseObserver.observe(document.body, { childList: true, subtree: true });
    }

    enhanceAll();
}

/** Expands every section on the page, so print and export never show a collapsed zone. */
export function expandAll() {
    document.querySelectorAll(SECTION_SELECTOR).forEach((section) => {
        const button = section.querySelector(`:scope .${TOGGLE_CLASS}`);
        const title = titleOf(section);

        if (!button || !title) {
            return;
        }

        section.dataset.piqCollapsed = 'false';
        remember(title, false);
        apply(section, button, title);
    });
}
