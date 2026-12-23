# CR-0028 — Trading Post stock and smaller merchant orders

- **Status:** In progress
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-23
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none. This tunes the existing Trading Post and NPC order board.

## Problem / goal

Ordinary sales consume planks from the same Trading Post stock used to fulfil merchant orders. With regular small deliveries, the recipe can use those planks as fast as they arrive. Let players build up stock while keeping ordinary sales available. Make merchants who ask for fewer units more common on the order board.

## Proposal

- Add two sale modes to each finished Trading Post. **Sell immediately** (`Продавать сразу`) starts the ordinary sale as soon as the recipe can run. This is the default for new and existing Trading Posts. **Stockpile** (`Складировать`) starts one ordinary sale cycle when the planks in stock reach their effective storage limit. Each later cycle checks the limit again. Full stock of the other goods is unnecessary. Existing worker, pause and cycle rules still apply. Switching modes leaves a cycle that already started free to finish.
- Put the switch and its explanation in the Trading Post inspector, next to its stock. In Stockpile mode, show actual stock and the effective limit. Suggested text in Russian: «Автопродажа начнётся, когда запас досок достигнет лимита. После каждой продажи запас снова должен заполниться». Players can manually fulfil a ready merchant order or caravan while stock is below the limit, subject to the existing fulfilment rules.
- Generate new board orders with a bias toward smaller quantities per good within the chapter's amount ranges. Put the tuning in Era I content, keep larger batches possible, and keep the existing goods, prices per unit, markup bands and refill schedule. Compare the lower third of each amount range with the current generator on the same fixed seeds and tier fixtures. Evaluate quantities before storage caps so the comparison measures the generator. Apply the bias to newly generated board cards. Keep cards already on the board and caravan generation as they are.

## Acceptance criteria

- [ ] A new or migrated Trading Post starts in Sell immediately mode. Changing the mode of one post persists through a reload and an upgrade without changing another post's mode.
- [ ] In Stockpile mode, any delivery below the effective plank limit leaves the ordinary recipe idle. A delivery that reaches that limit allows one cycle when workers are available and the post is unpaused. Each later cycle waits whenever stock is below the limit. The result is the same whether that period is settled at once or in steps.
- [ ] Manual fulfilment can spend stock below the limit and pay once. Mode changes preserve deliveries and any cycle already in progress. Economy ledger totals reconcile.
- [ ] The Trading Post inspector shows the selected mode and the stock-to-limit progress in Stockpile mode. Russian and English help explain that the ordinary sale needs full plank stock before each cycle. Switching back to Sell immediately restores ordinary sale eligibility as soon as the usual requirements are met.
- [ ] For every board tier, the share of requested quantities in the lower third of that item's range is higher than the current generator's in a paired deterministic sample, and the median total units requested per card is lower. Higher quantities still appear. The same seed and order number replay the same card, and coverage retains the existing no-repeat guarantees and their documented storage-cap exception.
- [ ] Existing cards keep their terms. New board cards only ask for unlocked goods, prices stay in the tier's markup band for the actual quantities, and the caravan keeps its current card and schedule rules.

## Out of scope

- Automatic fulfilment of merchant orders or caravans.
- New storage buildings, changes to delivery routing or storage capacity, and player-to-player trade.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Gate ordinary sale starts on actual stock in Stockpile mode. Keep deterministic event timing across deliveries, settlement and manual fulfilment. Bias only the board generator. | `shared/Simulation/Runtime/`, `core-instructions/04-simulation-model.md` |
| Content (`23`, JSON) | Add and validate a board quantity tuning setting for Era I. Keep ranges, prices and timings. | `server/content/era1-content.json`, `core-instructions/29-era1-chronicle.md` |
| API (`05`) | Add a mode-setting command and expose the persisted mode in the building snapshot. Accept the building ID, requested mode and request ID as intent. | `server/src/CityBuilder.Api/`, `server/src/CityBuilder.Application/`, `core-instructions/05-api-contract.md` |
| Data / migration (`06`) | Store the sale mode per Trading Post, with the current behaviour as the migration default. Preserve persisted merchant orders. | `server/src/CityBuilder.Infrastructure/`, `core-instructions/06-data-model.md` |
| Security (`07`) | Verify city ownership and the building type and phase. Settle and apply the idempotent mode command under the existing city lock. | `core-instructions/07-security-model.md`, command and persistence regression tests |
| Client (`09`) | Localize the mode and explanation, display actual versus effective stock limit, and apply server snapshots. | `client/CityBuilder/`, `core-instructions/09-unity-client.md` |
| Docs (recipes in `19`) | Update sale and order rules and affected module docs. Regenerate affected content and API reference pages. | `core-instructions/22-game-mechanics.md` (protected), `docs/modules/`, `docs/reference/generated/` |
| Tests (`08`) | Cover settlement, fulfilment, order distribution and replay, mode persistence and command handling, and inspector state. Compare the early coin flow with the previous balance. | Existing simulation, API and database tests, Unity EditMode, `tools/BalanceSim/` |

## Risks and alternatives

- Stockpiling delays recipe income and the first Chronicle goal that counts coins from the ordinary recipe. Keeping Sell immediately as the default preserves the current first-session path.
- Starting continuous sales after the first time the store fills could empty the reserve again. Checking the limit at each cycle keeps more planks available for orders between deliveries.
- Lowering every maximum would remove larger offers. Weighting unique cards toward smaller quantities preserves room for larger orders. The paired comparison and no-repeat tests should catch changes to the distribution and variety.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0028-T1 | Trading Post stock and smaller merchant orders | O | In progress |

Read first: `04` §4, §6, §8, §16 and §21; `29` → Merchant orders and the caravan; `05` and `07` → command pipeline; `06` → buildings; `09` → building inspector; `08` and `19` → affected tests and change recipes.

- **A. Simulation:** gate each ordinary sale on full effective input stock in Stockpile mode, and bias new board quantities. Test deterministic settlement, manual fulfilment, board distribution, and replay.
- **B. API and persistence:** make sale mode a per-building command and snapshot field. Test ownership, validation, replay, and migration and reload.
- **C. Unity:** wire the command and localize the inspector mode and stock progress. Test the inspector and command flow.

## Owner approval

- Approved on 2026-12-23. Owner: “I approve”. Proposal submitted in PR #144.
