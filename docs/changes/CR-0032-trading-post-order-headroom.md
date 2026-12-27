# CR-0032 — Reserve Trading Post capacity for every order

- **Status:** In progress
- **Type:** Design change
- **Requested by:** owner · **Date:** 2026-12-27
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal

The generator can ask for a quantity equal to the Trading Post's effective storage limit for a good. A player should be able to stock enough for even the largest order without pausing the building. In the owner's example, asking for 30 logs from a store that holds 40 leaves 10 units of headroom.

## Proposal

- Reserve a small positive amount of storage for each good in every new board order and caravan. Cap each quantity below its effective limit in a finished Trading Post that can hold the entire order with that headroom.
- Apply the cap to the final quantities, after tier selection and the caravan multiplier. Calculate prices from the resulting quantities. Use the actual effective limits, including upgrades and research.
- Define the size of the reserve as part of the balance plan. Keep existing cards' terms and the current option to fulfil them manually while paused.

## Acceptance criteria

- [x] Every new board order and caravan can fit in a finished Trading Post with the configured reserve of each requested good still available. Cover all goods and tiers, multi-good orders, post levels and storage research.
- [x] A maximum-size order that uses ordinary sale inputs can be filled from an unpaused Trading Post in Stockpile mode before reaching the threshold for an ordinary sale. Cover the boundary with deliveries and active workers.
- [x] If the reserve leaves no room for a positive quantity of a good, the generator excludes that good. If no eligible combination remains, it produces no card.
- [x] Generation remains deterministic, the final quantities determine the price, and saved cards remain fulfilable or dismissible under the existing rules.

## Out of scope

- Changes to Trading Post capacity, sale modes or refill schedules.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Apply the per-good reserve when generating board and caravan cards. | `shared/Simulation/Runtime/Rules/OrderGenerator.cs` |
| Content | Define and validate the reserve in content. | `server/content/era1-content.json` |
| API and client (`05`, `09`) | Pass the reserve through the content response. Reuse existing quantities, prices and authoritative fulfilment. | Content DTO and mapper on the server and client. |
| Data and security (`06`, `07`) | Keep stored card terms and existing fulfilment checks. | No schema or validation change. |
| Docs (`19`) | Document the rule and close the CR-0031 follow-up. | `04` §21, `22` (protected), `29`, simulation module and generated content reference |
| Tests (`08`) | Cover generation, replay, pricing and fulfilment with active workers. | Existing simulation suites |

## Risks and alternatives

- With several Trading Posts, applying each item's cap from a different post could produce an order that no single post can hold. Check all requested quantities against the same eligible post.
- Tight storage may reduce the variety of distinct offers. Cover the existing documented storage-cap exception in the replay checks.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0032-T1 | Reserve Trading Post capacity for every order | O | In review |

Read first: `04` §21, `29` → Merchant orders and the caravan, `08` → Test-first loop, and `19` → New engine rule or effect type.

- **A. Orders and content:** test the reserve for board orders and caravans, single-post eligibility, pricing, deterministic replay, content round trip and fulfilment with active workers. Preserve saved orders.

## Owner approval

- Approved 2026-12-27: “Одобряю CR-0032, приступай к реализации.” The owner asked to start after PR #153 merged.
