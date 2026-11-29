// PIQ diagnostics trace preference (WAVE-3.20, DEC-145).
//
// One key, one module, one level. The level decides what the diagnostics sink records; failures are recorded at every
// level. It is a display preference, not a credential — no token, password or principal secret is stored here.
//
//   get()       -> 'failures' | 'workflow' | 'verbose', what is in force now
//   set(level)  -> the value stored, and remembered
//
// An absent, unknown or refused value reads as 'failures', because a preference must never stop the client from
// loading. This is the client's third browser key (the others are piq-theme and piq-session).

const StorageKey = 'piq-trace';
const Levels = ['failures', 'workflow', 'verbose'];

function normalise(level) {
    return Levels.includes(level) ? level : 'failures';
}

export function get() {
    try {
        return normalise(localStorage.getItem(StorageKey));
    } catch {
        // Storage can be refused (private mode, a policy): the quiet default is what a page without a preference gets.
        return 'failures';
    }
}

export function set(level) {
    const value = normalise(level);

    try {
        localStorage.setItem(StorageKey, value);
    } catch {
        // Not remembered, but the level still applies to this page; the caller says so rather than claiming success.
    }

    return value;
}
