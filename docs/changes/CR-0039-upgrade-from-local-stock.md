# CR-0039 — Supply a building upgrade from local stock

- **Status:** Approved
- **Type:** Feature
- **Requested by:** owner · **Date:** 2026-12-29
- **Milestone / era:** Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** No conflict with inter-building transport or era progression. This adds an explicit exception to the upgrade delivery rule for goods already stored at the upgrade site.

## Problem / goal

A building can have goods in its own store that its upgrade is waiting for. Give the player a way to apply all eligible local stock to that upgrade with one button in the building inspector.

## Proposal

Show **Use local stock** beside the remaining upgrade requirements once the player has ordered the upgrade and it is waiting for goods. A building qualifies when its own store has at least one good the upgrade still needs. This covers producers and warehouses wherever their stored goods overlap the requirements. The same rule will cover future buildings with eligible stock.

On tap, send the building ID and request ID through the normal command pipeline. After settling the city, the server checks the building's current upgrade and uses the smaller of the amount in its store and the outstanding requirement for each good. If all requirements are met, start the timed upgrade through the same transition as a courier delivery. Otherwise, keep the remaining needs visible and refresh the action from the updated snapshot.

## Acceptance criteria

- [ ] The button appears only while the selected building's upgrade is waiting for goods and its own store contains a positive quantity of at least one required good. Before ordering, while queued for a builder, during the timed upgrade, and after completion, the button is hidden.
- [ ] One tap applies every matching good up to its remaining requirement. Excess stock and unrelated goods stay in the store. Only stock currently available in that store can be applied.
- [ ] Partial supply updates the stock and requirements. Filling the last requirement starts the normal upgrade timer and applies the usual production, refund, and courier effects.
- [ ] If a delivery or another action changes the state before the tap reaches the server, the command uses the latest settled requirements and stock. A stale action with nothing eligible consumes nothing. Replaying a successful request cannot spend goods again.
- [ ] The command consumes goods only from the acting player's selected building and records the consumption in the resource ledger.

## Out of scope

- Construction sites, research, automatic spending, and sourcing goods from other buildings or workers.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Add a deterministic local-stock mutation for waiting upgrades. Reuse the normal transition when the final need is met. | `shared/Simulation/Runtime/Rules/`, `04` §§8, 16 |
| Content (`23`, JSON) | Derive eligibility from configured stores and outstanding needs. Existing costs and capacities apply. | Existing building definitions |
| API (`05`) | Add a command to accept intent and return the normal city snapshot. | API contracts and endpoints, Application commands, `05` |
| Data / migration (`06`) | Persist store, needs, and ledger changes together using the existing city transaction and tables. | `06`, command persistence, existing ledger tables |
| Security (`07`) | Resolve the ID within the acting player's city and recompute quantities after settlement under the existing city lock. Use standard command receipts. | Command pipeline, `07` threat coverage |
| Client (`09`) | Add a conditional inspector action and refresh the store and upgrade needs from the command response. | Unity building inspector, command client, `09` |
| Docs (recipes in `19`) | Document the local-stock exception, player action, and command contract, and regenerate API references. | `04`, `05`, `07`, `09`, `22`, module docs, generated references, changelog |
| Tests (`08`) | Cover mixed goods, caps, partial and final supply, stale state, replay, city isolation, ledger reconciliation, and inspector visibility. | Simulation, application, API integration, and Unity EditMode tests |

## Risks and alternatives

- A player may spend stock ordinarily used for production. An explicit tap makes the choice visible and stock already committed to a running cycle is outside the store.
- Courier arrivals can change the requirements while the inspector is open. Settling before applying the command and recalculating the quantities inside the transaction prevents overconsumption.
- Eligibility is based on actual matching stock. A building type allowlist would need maintenance whenever storage or upgrade costs change.

## Tasks

### CR-0039-T1 — Apply local stock to a waiting upgrade

- **Status:** In progress
- **Read first:** `04` §§8, 16, `05` Commands, `06` ledger, `07` command integrity, `08` test-first and negative tests, `09` logistics, `14` code documentation, `19` new command.
- **Part A, tests first:** Partial and final supply, stock caps, unrelated stock, stale and invalid actions, and the normal upgrade transition.
- **Part B, tests first:** Command validation and replay, ledger reconciliation, and visibility and submission in the inspector.
- **Manual:** Tap the button in the Unity inspector and check the refreshed quota and timer.

## Owner approval

- Approved on: 2026-12-29 (“Approved”).
