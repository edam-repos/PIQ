// PIQ session storage interop (WAVE-3.8, DEC-128).
//
// One record, one key, and no logic: the client owns the shape (`PiqStoredSession`) and the decision to keep or drop it;
// this module only reads and writes the browser's storage. It exists as a module rather than inline calls so a refused
// or unavailable storage is a caught exception in one place, not a scattered try/catch.
//
//   read(key)         -> string | null
//   write(key, value) -> void
//   remove(key)       -> void

export function read(key) {
    try {
        return localStorage.getItem(key);
    } catch {
        // Storage can be refused (private mode, a policy): the caller treats null as "no session".
        return null;
    }
}

export function write(key, value) {
    try {
        localStorage.setItem(key, value);
    } catch {
        // Not remembered, but the session still works for this page; nothing is reported as a failure.
    }
}

export function remove(key) {
    try {
        localStorage.removeItem(key);
    } catch {
        // Same reasoning: a storage that refuses the removal cannot be holding a session worth clearing.
    }
}
