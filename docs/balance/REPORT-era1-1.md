# Era I over ten days — balance report 1

**All nine runs at 3–5 visits a day met the M1-15 targets on `era1-7`.** The Town Charter arrived on days 5–7,
all 108 visits in the first 72 hours included a decision, and orders paid 35.1–43.7% of earned coins.
The smallest purse at the start of Charter research was 22,426 coins against a price of 3,000.

**Owner decision** — P1 raised the Town Charter to 10,000 coins in `era1-8`. All nine target runs still passed.
The [before and after comparison](#before-and-after) shows where the extra 7,000 coins came from.

## Baseline

[Run ten days of Era I](../how-to/run-balance-simulator.md#run-ten-days-of-era-i) at commit `b382de3c` with
`server/content/era1-content.json`. The first visit lasts 30 minutes, later ones five. Day 1 starts at hour zero.
The target schedules run from 08:00 to 20:00 with a middle visit at 13:00 for three visits, four-hour gaps for four
and three-hour gaps for five. The comparisons are 08:00 only and every four hours around the clock (six).

Chapters 3–5 show opening times in elapsed whole hours. Charter shows elapsed hours and minutes, dropping seconds.
Chapter 6 opened at the Charter in every completed run. A dash means unreached at hour 240. Sales and orders
are ten-day receipts. Idle is the share of worker time unassigned. Percentages follow the simulator's truncation.

| Visits/day | Strategy | Ch 3 | Ch 4 | Ch 5 | Charter | Sales | Orders | Order share | End purse | Idle |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Balanced | 96 | 121 | — | — | 11,560 | 8,643 | 35.6% | 16,193 | 14.7% |
| 1 | GreedyCoins | 145 | — | — | — | 14,140 | 4,431 | 21.5% | 14,371 | 10.5% |
| 1 | ResearchRush | 121 | 219 | — | — | 16,280 | 4,803 | 20.3% | 17,323 | 12.9% |
| 3 | Balanced | 29 | 37 | 96 | 130:08 | 49,730 | 38,334 | 39.8% | 78,234 | 30.1% |
| 3 | GreedyCoins | 49 | 77 | 101 | 152:09 | 51,440 | 32,265 | 35.1% | 73,975 | 20.2% |
| 3 | ResearchRush | 37 | 75 | 101 | 152:09 | 53,250 | 35,786 | 36.8% | 79,306 | 20.8% |
| 4 | Balanced | 24 | 28 | 72 | 118:08 | 68,220 | 50,286 | 39.7% | 108,726 | 26.5% |
| 4 | GreedyCoins | 37 | 60 | 96 | 130:08 | 69,190 | 42,796 | 35.6% | 102,306 | 17.8% |
| 4 | ResearchRush | 29 | 55 | 80 | 118:08 | 71,440 | 46,922 | 37.1% | 108,682 | 17.7% |
| 5 | Balanced | 12 | 30 | 60 | 106:08 | 67,580 | 58,845 | 43.7% | 116,645 | 27.5% |
| 5 | GreedyCoins | 31 | 54 | 78 | 108:39 | 68,120 | 53,303 | 41.1% | 111,743 | 17.8% |
| 5 | ResearchRush | 25 | 51 | 78 | 109:16 | 70,140 | 58,015 | 42.5% | 118,475 | 18.3% |
| 6 | Balanced | 16 | 20 | 48 | 86:08 | 106,220 | 71,784 | 38.5% | 168,224 | 28.3% |
| 6 | GreedyCoins | 29 | 44 | 64 | 94:08 | 107,640 | 65,472 | 36.1% | 163,432 | 18.5% |
| 6 | ResearchRush | 21 | 39 | 60 | 90:08 | 110,690 | 66,950 | 36.0% | 167,960 | 18.9% |

Each timeline reconciles to its summary for sales, final purse, goods, workers and research completions.
All 15 runs started Trade Charter at 30 seconds. The first sale opened chapter 2 at 7 min 30 s, ahead of the
10–15 minute tutorial goal in `core-instructions/24-economy-design.md`. These strategies act every ten seconds.
Time a new player's first session before lengthening the tutorial.

## Where players wait

- **At check-in** every visit in all 15 runs had a [decision](../modules/BalanceSim.md). Recharging couriers alone
  would leave a visit empty. ResearchRush spent 8 min 30 s per run unable to afford any eligible project with coins.
  The other two strategies had no such interval. A player can afford a project and still lack goods or builders.
- **Overnight** the three-visit Balanced town had two resting couriers by hour 16:15. From 16:30 through the
  next morning at 24:00 every 15-minute sample showed zero producers working, three stores full and three
  producers missing inputs. No builder or research was active. The morning visit started Land Survey.
- **Over ten days** that town's farms spent 90.2% of their time full of grain, while sawmills lacked logs 59.0%
  of the time. More workers alone cannot fix those stalls. Four-hour courier stamina leaves much of the night uncovered.
  Once a day all three strategies still completed 11 of 16 nodes. ResearchRush earned zero plain sales on day 4.
  At six visits all three finished on day 4. Neither extreme represents the target schedule.

## Research and surplus

**Balanced was fastest at three and five visits and tied ResearchRush at four.** After Trade Charter it took
Stone Cutting, Storehouses and Sturdy Boots. At three visits it began stone at 7 min 30 s. ResearchRush started with
Tally Sticks and reached stone at hour 36. GreedyCoins took Sharp Axes, Frame Saw and Honest Scales first and
reached stone at hour 48. Balanced opened chapter 4 about 38–40 hours earlier and finished nearly 22 hours earlier.
At five visits the Charter lead narrowed to 2½–3 hours. ResearchRush earned the most plain sales at each target frequency.

At three visits the two slower towns started the Charter at hour 132, just before the night gap. Delivery plus
the eight-hour timer took 20 h 9 min. Balanced started at hour 120 and took 10 h 8 min. All three had the cash.
Across the nine target runs, purses grew from 1,927–4,250 at hour 24 to 11,637–23,408 at hour 72.
By the first sample after the Charter they held 29,130–41,204. Total spending over ten days was only 18,780–18,930.
The strategies stop expanding after their planned upgrades and keep selling through day 10.

## What orders pay

M1-15 measures board and caravan receipts divided by sales, orders and claimed goals combined. The opening
1,000 coins are excluded. Finishers claimed 7,100 coins in chapters 1–5 and 1,000 in the epilogue.
For example, Balanced at three visits fulfilled 67 board orders and 10 caravans, earning 38,334 against
49,730 from plain sales and 8,100 from goals. That gives a **39.8% share**. Orders paid 77.1 coins per
100 coins in plain sales, with a range of 61.9–87.1 across the nine target runs.

The economy guide also asks whether orders add 20–40% to Balanced income. Plain sales pay five coins per plank.
Only planks have a plain recipe. To estimate the premium, value the same order goods at `orders.prices` in the
content JSON. For each good, subtract recipe use, project deliveries and ending stock (including cargo) from
production. The town starts empty. A sawmill upgrade can refund two logs, so values are approximate.
Divide the premium by sales plus that reference value plus goals.

| Balanced visits/day | Receipts from orders | Reference value | Extra coins | Estimated uplift |
|---|---|---|---|---|
| 3 | 38,334 | 22,899 | 15,435 | 19.1% |
| 4 | 50,286 | 30,965 | 19,321 | 18.0% |
| 5 | 58,845 | 36,757 | 22,088 | 19.6% |

This estimate falls just below 20%. A true comparison without orders would change both logistics and progression
because the Chronicle requires fulfilments. Keep payouts steady for now. At five visits Balanced is already
within 1.3 percentage points of the 45% share ceiling.

## Price options for Part C

I ran the same 15 combinations per option with temporary copies supplied via `--content`, changing only the
listed `research` entries' `cost.coins`. The table shows the alternatives considered before the owner chose P1.

| Option | Guild of Masons | Town Charter | Expected effect |
|---|---|---|---|
| Keep | 1,500 | 3,000 | Preserve the greatest margin for players who expand more. |
| P1 (recommended) | 1,500 | 10,000 | Spend 7,000 more on the final node. Preserve the earlier budget for the Town Hall and other upgrades. |
| P2 | 4,500 | 7,000 | Spend 3,000 more at the Guild and 4,000 more at the Charter. The smaller final jump leaves less cash for expansion before the Charter. |

Both trials lowered the target runs' day-ten purses to 66,975–111,475. The once-daily players reached neither
purchase. Both trials preserved every chapter time, income source, idle share and visit result across all 15 runs.
Only spending and purses changed. The Guild's smallest starting purse in the target group was 19,844.
Neither option absorbs the ongoing surplus after the Charter.

## What the simulator cannot judge

The [strategy rules](../modules/BalanceSim.md) use one starting town and order seed, fixed construction priorities,
two wood lines and a second unstaffed Trading Post for orders. Players may choose other layouts, miss visits,
buy decorations or keep upgrading. A successful order counts as a decision even if it feels repetitive.
Playtesting must check whether the tutorial is readable, players understand a stalled route and the last purchase
feels worthwhile. These runs cannot establish the best research path across all seeds or predict retention.

## Before and after

On 2026-12-21 the owner approved P1. Only the Town Charter price changed, from 3,000 to 10,000 coins.
Guild of Masons still costs 1,500. A finisher now spends 18,750 coins on research, up from 11,750.
The smallest purse going into a Charter visit covered the new price with 12,426 coins to spare.

I repeated the [ten-day command](../how-to/run-balance-simulator.md#run-ten-days-of-era-i) on `era1-8` with
the same simulator. Each cell shows the range of day-ten purses across the three strategies.

| Visits/day | Before · `era1-7` | After · `era1-8` | Charter day in both |
|---|---|---|---|
| 1 | 14,371–17,323 | 14,371–17,323 | Unreached |
| 3 | 73,975–79,306 | 66,975–72,306 | 6–7 |
| 4 | 102,306–108,726 | 95,306–101,726 | 5–6 |
| 5 | 111,743–118,475 | 104,743–111,475 | 5 |
| 6 | 163,432–168,224 | 156,432–161,224 | 4 |

Across 15 summaries and 14,415 timeline samples, the only differences were the version, research spend and
the purse after buying the Charter. The nine target runs still had zero empty visits in the first 72 hours
and 35.1–43.7% order income. The one-time purchase leaves a substantial surplus for towns that keep trading.
