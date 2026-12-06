// WAVE-3.42 (DEC-163 refinement): every panel and zone collapses, and the control is one icon on the title line, at the far right.
//
// Why this file was rewritten. The first version appended a button inside each section's header and attached a listener to that node. A
// Blazor re-render replaces the header's children, so the button a reader clicked could be a detached node: it looked right and did
// nothing. It also placed the control inside the header's flow, which moved it away from the title's line on panels that have no header.
//
// The rules now: one document-level listener (delegated, so a re-render cannot orphan it), the toggle is a child of the section positioned
// against the section's own top-right corner, the title line is the row it sits on, and the state is remembered per identity and page.
// Open by default; print opens everything.

const STATE_PREFIX = 'piq.collapse:';
const SECTION_SELECTOR = 'section.piq-zone, section.piq-panel';
const TOGGLE_CLASS = 'piq-collapse-toggle';
const TOGGLE_ATTRIBUTE = 'data-piq-collapse-toggle';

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

function isCollapsed(section) {
    return section.getAttribute('data-piq-collapsed') === 'true';
}

function paint(section) {
    const button = section.querySelector(`:scope .${TOGGLE_CLASS}`);
    const title = titleOf(section);

    if (!button || !title) {
        return;
    }

    const collapsed = isCollapsed(section);

    button.setAttribute('aria-expanded', collapsed ? 'false' : 'true');
    button.setAttribute('aria-label', `${collapsed ? 'Expand' : 'Collapse'} ${title}`);
    button.setAttribute('title', `${collapsed ? 'Expand' : 'Collapse'} ${title}`);
    button.classList.toggle(`${TOGGLE_CLASS}-collapsed`, collapsed);
}

function createToggle(section) {
    const title = titleOf(section);

    if (!title) {
        return;
    }

    if (section.querySelector(`:scope .${TOGGLE_CLASS}`)) {
        paint(section);
        return;
    }

    const button = document.createElement('button');
    button.type = 'button';
    button.className = TOGGLE_CLASS;
    button.setAttribute(TOGGLE_ATTRIBUTE, section.dataset.piqCollapseKey ?? title);
    button.innerHTML = `
        <svg viewBox="0 0 24 24" width="16" height="16" aria-hidden="true" focusable="false">
            <path fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" d="M6 9l6 6 6-6" />
        </svg>`;

    // Appended to the section, not to its header: the CSS pins it to the section's top-right corner, which is the title's line for
    // both a zone (header + body) and a panel (heading + body).
    section.appendChild(button);
    paint(section);
}

export function enhance(section) {
    const title = titleOf(section);

    if (!title) {
        return;
    }

    if (!section.dataset.piqCollapseKey) {
        section.dataset.piqCollapseKey = title;

        if (stored(title)) {
            section.setAttribute('data-piq-collapsed', 'true');
        }
    }

    createToggle(section);
}

export function enhanceAll() {
    document.querySelectorAll(SECTION_SELECTOR).forEach(enhance);
}

/** One delegated listener: a re-render cannot orphan the control, and a click is always handled by the section it belongs to. */
function onClick(event) {
    const button = event.target?.closest?.(`.${TOGGLE_CLASS}`);

    if (!button) {
        return;
    }

    const section = button.closest(SECTION_SELECTOR);

    if (!section) {
        return;
    }

    event.preventDefault();
    event.stopPropagation();

    const collapsed = !isCollapsed(section);
    const title = titleOf(section);

    section.setAttribute('data-piq-collapsed', collapsed ? 'true' : 'false');

    if (title) {
        remember(title, collapsed);
    }

    paint(section);
}

/**
 * Marks a section whose table is wider than the panel that holds it (WAVE-3.46, WI-0227). A long table must use the panel's full width
 * and wrap its cells rather than stand at a fixed width and scroll: the CSS keys off `piq-long-table`, and only sections that actually
 * overflow receive it, so a narrow table keeps its compact look.
 */
function markLongTables() {
    // Every panel and zone in the chain is cleared first, so a table that shrank does not leave a stretched ancestor behind.
    document.querySelectorAll('.piq-long-table').forEach((element) => element.classList.remove('piq-long-table'));

    const content = document.querySelector('.piq-content');
    let markedAny = false;

    document.querySelectorAll('.piq-table-wrap').forEach((wrap) => {
        const table = wrap.querySelector('table');

        if (!table) {
            return;
        }

        if (table.scrollWidth <= wrap.clientWidth + 8) {
            return;
        }

        markedAny = true;

        // The table can sit inside an inner panel that is itself inside the page's zone or form. Stretch every panel and zone between the
        // table and the content area, so the inner panel uses its parent's full width and the parent uses its own (WAVE-3.47, WI-0228).
        let node = wrap.parentElement;

        while (node && !node.matches('.piq-content, main')) {
            if (node.matches('.piq-panel, .piq-zone, .piq-zone-wide')) {
                node.classList.add('piq-long-table');
            }

            node = node.parentElement;
        }
    });

    // WAVE-3.48 (WI-0229): a page with a long table may use the whole main column; the reading measure is for prose. A class rather than
    // `:has()` because the layout's measure is declared in a scoped stylesheet and the marker must win on every browser.
    content?.classList.toggle('piq-content-wide', markedAny);
}

/** Starts the behaviour once per page load and keeps it applied across Blazor renders. */
export function init() {
    if (!window.__piqCollapseBound) {
        window.__piqCollapseBound = true;
        document.addEventListener('click', onClick, true);

        window.__piqCollapseObserver = new MutationObserver(() => { enhanceAll(); markLongTables(); });
        window.__piqCollapseObserver.observe(document.body, { childList: true, subtree: true });
    }

    enhanceAll();
    markLongTables();
}

/** Expands every section on the page, so print and export never show a collapsed zone. */
export function expandAll() {
    document.querySelectorAll(SECTION_SELECTOR).forEach((section) => {
        const title = titleOf(section);

        if (!title) {
            return;
        }

        section.setAttribute('data-piq-collapsed', 'false');
        remember(title, false);
        paint(section);
    });
}
