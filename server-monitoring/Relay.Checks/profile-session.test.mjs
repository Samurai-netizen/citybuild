// Verifies that responses cannot cross a profile or credential switch.
import test from "node:test";
import assert from "node:assert/strict";
import { createProfileSession } from "../Relay/wwwroot/profile-session.mjs";

test("aborts pending reads and ignores late responses from the previous profile", async () => {
    let finish;
    let request;
    const session = createProfileSession((url, options) => {
        request = { url, options };
        return new Promise(resolve => { finish = resolve; });
    });
    session.reset("http://127.0.0.1:7092", "old");
    const result = session.request("/api/cpu");
    const previous = request;
    session.reset("http://localhost:7093", "new");
    assert.equal(previous.options.signal.aborted, true);
    finish(new Response("{}"));
    await assert.rejects(result, /session changed/i);
    assert.equal(previous.url, "http://127.0.0.1:7092/api/cpu");
    assert.equal(previous.options.headers.Authorization, "Bearer old");
});
