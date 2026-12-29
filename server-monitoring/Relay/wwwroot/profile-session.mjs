// Scopes pending authenticated requests to the current tunnel.

/// Creates a resettable session that rejects responses from an earlier profile or credential.
export function createProfileSession(send = fetch) {
    let controller = new AbortController();
    let origin = "";
    let token = "";
    let generation = 0;
    return {
        get generation() { return generation; },
        // Aborts pending reads and forgets the previous token.
        reset(nextOrigin, nextToken) {
            controller.abort();
            controller = new AbortController();
            origin = nextOrigin;
            token = nextToken;
            generation++;
        },
        // Sends a bearer request without following redirects.
        async request(path, options = {}) {
            const started = generation;
            const response = await send(origin + path, {
                ...options, redirect: "error", cache: "no-store",
                headers: { ...options.headers, Authorization: `Bearer ${token}` },
                signal: AbortSignal.any([controller.signal, AbortSignal.timeout(5000)])
            });
            if (started !== generation) {
                throw new Error("Relay session changed.");
            }
            return response;
        }
    };
}
