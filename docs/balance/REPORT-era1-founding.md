# Era I founding economy trial

The trials play `era1-founding-1` from an empty field for ten simulated days. BalanceSim was built at `4b2ad161`.
All strategies fund the opening from the starter purse and sales. They also leave Chronicle rewards unclaimed after the first sale.
Setup and acceptance targets are in the [first-week plan](../changes/CR-0042/week.md#как-принимать-ритм-недели).

## Main matrix

All nine runs made their first sale at **9:50** without Chronicle reward income. Each completed all sixteen research nodes
without rejected actions. Eight finished within the **72–120 hour** Charter target. Calm GreedyCoins finished **1:55:35** after
the upper bound. The median was **106:01:30**, above the **90–102 hour** goal.

| Strategy | Calm | Standard | Engaged |
|---|---:|---:|---:|
| Balanced | 109:47:30 | 97:54:06 | 111:20:23 |
| GreedyCoins | 121:55:35 | 103:59:32 | 100:45:20 |
| ResearchRush | 106:07:00 | 106:01:30 | 103:10:50 |

GreedyCoins on the standard schedule had four visits before hour 168 without a recorded decision, after its Charter at 103:59:32.
The other eight runs recorded a decision at every scheduled visit before hour 168. The same Balanced standard run produced
byte-identical summaries and timelines in two independent invocations.

The opening restores trade and supply after a shortage in the 48-hour recovery regression. In the first matrix, two calm runs
failed to reach the bread chain after Milling. Once the strategy made hand deliveries to stalled construction projects during
visits, both delivered bread and completed their Charters. These runs exercised the catalog with self-fed housing after the opening.
The separate recovery regression starts with the grace period exhausted and a paid research order stopped by the timber shortage.

## Stress runs

The stress runs use Balanced. All times are elapsed from the first check-in.

| Case | First sale | Charter | Charter change from standard |
|---|---:|---:|---:|
| Single evening start | 0:09:50 | 115:54:15 | +18:00:09 |
| Skip day two | 0:09:50 | 121:56:16 | +24:02:10 |
| 48 hours and 20 minutes away after the opening | 0:09:50 | 155:55:40 | +58:01:34 |
| Five-minute visits | 2:03:10 | 112:25:10 | +14:31:04 |
| One visit a day | 0:09:50 | — | — |
| Standard without prepared research | 0:09:50 | 142:02:20 | +44:08:14 |
| Continuous presence | 0:09:50 | 82:28:09 | −15:25:57 |
| Standard without a reserved carrier | 0:11:40 | — | — |

The one-visit-per-day and no-reserve runs had no Charter by hour 240. The other six stress runs completed. The continuous run spent less time
waiting for check-ins and reached the Charter in 82:28:09.

## Sensitivity checks

Change one input at a time on an experimental copy of the catalog, with the original schedule and strategy settings. The added
labor trial starts with seven founders. The purse trial starts with 1,250 coins. The capacity trial increases each ordinary store
and the Hall pantry capacities by 25%, rounding down. The base catalog's values are used by the main matrix and the stress runs.

| Balanced, standard | Charter | Change from original |
|---|---:|---:|
| Original catalog | 97:54:06 | 0:00:00 |
| Two more founders | 100:45:20 | +2:51:14 |
| 25% larger starting purse | 87:55:32 | −9:58:34 |
| 25% larger stores and pantry | 103:55:57 | +6:01:51 |

## Reproduce the runs

From the repository root, build the tool in Release and use a separate output directory for each case.

```bash
dotnet build tools/BalanceSim -c Release
sim=(dotnet tools/BalanceSim/bin/Release/net10.0/BalanceSim.dll
  --hours 240 --content server/content/era1-founding-content.json)
"${sim[@]}" --sessions week1-calm --sessions week1-standard --sessions week1-engaged \
  --out artifacts/balance-founding-matrix
"${sim[@]}" --strategy Balanced --sessions week1-evening --sessions week1-skip-day2 \
  --sessions week1-away-48h --out artifacts/balance-founding-absence
"${sim[@]}" --strategy Balanced --sessions '08:00,10:00,12:00,15:00,18:00,20:00 daily' \
  --first-session-minutes 5 --session-minutes 5 --out artifacts/balance-founding-short
"${sim[@]}" --strategy Balanced --sessions 'once a day' --first-session-minutes 40 --session-minutes 10 \
  --out artifacts/balance-founding-daily
"${sim[@]}" --strategy Balanced --sessions week1-standard --no-prepared-research \
  --out artifacts/balance-founding-no-prep
"${sim[@]}" --strategy Balanced --sessions week1-standard --no-hand-delivery-reserve \
  --out artifacts/balance-founding-no-reserve
"${sim[@]}" --strategy Balanced --sessions 'every 1h' --first-session-minutes 60 --session-minutes 60 \
  --out artifacts/balance-founding-continuous
```

The continuous case merges the touching visits. The strategy can act every ten seconds in all cases. First sales are recorded at
settlement-step resolution. The simulator can issue several commands at one decision opportunity. Choice quality, the cadence of
visible results, staffing and capacity sensitivity, and the handset pilot need separate measurements.
