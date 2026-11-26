// PIQ theme interop (WAVE-3.7).
//
// One module owns the theme, and the theme is one attribute on <html>: the palette lives in app.css as variables, the
// two chart engines read those variables at render time, and nothing here knows a colour. The stored preference is a
// display choice, not a credential — it is the only thing this client keeps in localStorage (DEC-062 keeps
// *credentials* in memory; a theme is not a credential).
//
// The first paint is not this module's job: index.html carries a small inline script that applies the stored theme
// before the stylesheet is parsed, so a reload does not flash the default. This module is what the toggle button and a
// live page use:
//
//   get()      -> 'light' | 'dark', what is in force now
//   set(theme) -> the value applied, and remembered
//   toggle()   -> the value applied, and remembered
//
// Every application dispatches `piq-theme-changed` on the document with the new value, which is the contract the price
// chart and the diagram engine listen to.

const StorageKey = 'piq-theme';
const EventName = 'piq-theme-changed';
const DarkBackground = '#0b0f14';
const LightBackground = '#f6f8fa';

function normalise(theme) {
    return theme === 'dark' ? 'dark' : 'light';
}

function publish(theme) {
    const root = document.documentElement;
    const meta = document.querySelector('meta[name="theme-color"]');

    root.setAttribute('data-theme', theme);
    root.style.colorScheme = theme;

    if (meta) {
        meta.setAttribute('content', theme === 'dark' ? DarkBackground : LightBackground);
    }

    document.dispatchEvent(new CustomEvent(EventName, { detail: theme }));
}

export function get() {
    return normalise(document.documentElement.getAttribute('data-theme'));
}

export function set(theme) {
    const value = normalise(theme);

    try {
        localStorage.setItem(StorageKey, value);
    } catch {
        // A browser that refuses storage still gets the theme for this page; it simply is not remembered.
    }

    publish(value);
    return value;
}

export function toggle() {
    return set(get() === 'dark' ? 'light' : 'dark');
}
