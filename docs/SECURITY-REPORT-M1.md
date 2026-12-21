# Era I security report

**Owner review pending · M1-16 · 2026-12-21**

The server kept a consistent city, receipts and ledger through ten simulated days and the tested races.
**Account deletion now blocks city access as soon as deletion commits.** A guest token issued before
deletion can no longer settle the city, submit a command or retrieve a receipt during the grace period.

## How deletion and city writes interact

The original race allowed a queued rename to commit after deletion. The server now locks the city,
then checks the active player under a shared row lock held through commit. `EraOneRaceTests` forces
both orders on PostgreSQL.

- **Deletion wins.** A rename waiting on the city returns 401. The original guest token also gets 401 on a
  city read, a retry of an earlier successful rename and a fresh rename. The retained name, version and clock
  stay unchanged, the earlier receipt remains the only one, the refresh token is revoked and the audit is clean.
- **City access wins.** Deletion waits for the admitted transaction to finish. The next city read gets 401.
  The boundary is the committed deletion, so tapping Delete does not cancel work that already holds the account lock.

## What the tests show

| Boundary | Evidence and result |
|---|---|
| City authority | `EraOneCommandTests` sends impossible values and extra player or version fields to all nine M1 city commands. Each returns 400 without changing the stored city. The same request id under another player resolves against that player's own city. |
| Retry after a newer write | Two outstanding copies receive the same success with one version increment. A later retry returns the original snapshot and leaves the newer state intact. Changing intent under that id returns 409. Clients must treat the receipt as historical. |
| Competing actions | `EraOneRaceTests` holds the PostgreSQL city lock until both requests wait. In either queue order, fulfil and dismiss consume one card between them. Only fulfil transfers goods and coins. A move and a read at courier arrival leave one delivery at the relocated warehouse. Separate claim tests cover two and 50 contenders. |
| Time and persistence | `GuestJourneyHttpTests` uses frozen `era1-8`, a fake server clock, PostgreSQL and a restarted API host. The guest earns the Charter, trades, changes buildings, cancels research and claims all 42 goals. Receipts match successful command ids and the final ledger audit finds zero mismatches. The accelerated journey raises guest login budgets on its test hosts. |
| Input validation | `EraOneRefusalTests` checks the same three invalid sites on placement and movement. Placement fails before the lock. A move needs the stored type. A disconnected trip and removal of a courier with nowhere to return its load also fail without saving. |

The [coverage matrix](testing/COVERAGE-MATRIX.md) maps 23 invariants, 58 API codes and the threats in
`core-instructions/07-security-model.md`. It includes existing suites for token validation, refresh rotation,
single-use recovery, limits, logging, client error filtering and production startup. The
[build log](build-log/2026/2026-12-21-08-M1-16.md) distinguishes tests run here from existing coverage.

## What remains open

- **Token scope.** The account check covers city transactions. It does not globally invalidate a signed
  token on unrelated endpoints. Read-only internal audits retain access to the city during the grace period.
- **Rooted phone.** A tester controlling the device can change the display and prediction, inspect app memory,
  copy credentials and submit valid actions as the guest. Device-bound storage cannot keep a secret from a
  compromised runtime. Refresh reuse detection cannot prevent first use of a stolen credential. Local edits
  alone give no authority over the stored purse, production clock or research.
- **Automation.** A script can make timely decisions and poll to keep couriers active. Fixed windows allow
  boundary bursts. Counters live in one server process and reset on restart. The tests give no distributed
  abuse or capacity guarantee. Order seeds stay off the wire, but future orders may still be inferred.
- **Privacy and operations.** Client error filters reject tested sensitive patterns. Free text may still contain
  personal information. Startup checks do not verify a hosted deployment, device storage or operator access.
  GitHub reported 29 default-branch dependency alerts during this task, including four critical. Their
  applicability to the release has not been assessed.
- **Scope.** No rooted-device exercise, external penetration test, market or platform account flow, or load
  test above 50 contenders was performed. The market and platform identity controls remain future work.

## Owner review

Review the deletion behavior above and the
[dependency alerts](https://github.com/Samurai-netizen/citybuild/security/dependabot) against the release.
Record any required changes separately from these test results.

Last updated: M1-16
