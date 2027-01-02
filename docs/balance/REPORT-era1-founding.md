# Era I founding economy trial

The trials play `era1-founding-1` from an empty field for ten simulated days. BalanceSim was built at `4b2ad161`.
The standalone first-session probe and carrier-reserve control use `72ef2e70`. All strategies fund the opening from the starter purse and sales. They also leave Chronicle rewards unclaimed after the first sale.
Setup and acceptance targets are in the [first-week plan](../changes/CR-0042/week.md#как-принимать-ритм-недели).

## First session

The 40-minute `FirstSessionScenario.Run` probe records the first sale at **9:43** and the first Courier Station at **10:44**.
The purse reaches zero during the visit. The first sale requires no reward. The longest gap between recorded completions in the
first ten minutes is **3:03**, from the Scriptorium to Trade Charter. It exceeds the 90-second target. This measurement counts
building and research completions and the first sale. It omits visible partial progress, which needs a handset check.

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

Each variant was also paired with all nine baseline runs. All 27 trial runs reached the Charter without rejected actions.

| Variant | Pairs finishing sooner | Median paired change |
|---|---:|---:|
| Two more founders | 7 of 9 | −2:05:15 |
| 25% larger starting purse | 5 of 9 | −0:00:17 |
| 25% larger stores and pantry | 2 of 9 | +0:00:27 |

The extra founders finished sooner than the purse in five pairs and sooner than capacity in eight. They beat both alternatives
in four of nine pairs. The prototype therefore falls short of showing a clear labor advantage over both alternatives in a majority
of pairs. Extra workers, storage, and money change the order in which the strategy can buy and supply projects.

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

For the sensitivity matrix, derive the throwaway catalogs from the same input and use the three main schedules with each file:

```bash
mkdir -p artifacts/balance-founding-sensitivity
python3 - <<'PYTHON'
import json
from pathlib import Path

source = Path("server/content/era1-founding-content.json")
output = Path("artifacts/balance-founding-sensitivity")
for variant in ("labor", "purse", "capacity"):
    catalog = json.loads(source.read_text())
    if variant == "labor":
        catalog["founding"]["founders"] += 2
    elif variant == "purse":
        catalog["startingCity"]["purse"] = catalog["startingCity"]["purse"] * 5 // 4
    else:
        upkeep = catalog["upkeep"]
        upkeep["hallCapacities"] = [capacity * 5 // 4 for capacity in upkeep["hallCapacities"]]
        for building in catalog["buildings"]:
            for level in building["levels"]:
                storage = level.get("storage", {})
                for item, capacity in storage.items():
                    storage[item] = capacity * 5 // 4
    (output / (variant + ".json")).write_text(json.dumps(catalog))
PYTHON
for variant in labor purse capacity; do
  dotnet tools/BalanceSim/bin/Release/net10.0/BalanceSim.dll --hours 240 \
    --content "artifacts/balance-founding-sensitivity/${variant}.json" \
    --sessions week1-calm --sessions week1-standard --sessions week1-engaged \
    --out "artifacts/balance-founding-sensitivity/${variant}-matrix"
done
```

The continuous case merges the touching visits. The strategy can act every ten seconds in all cases. First sales are recorded at
settlement-step resolution. The simulator can issue several commands at one decision opportunity. Choice quality, the cadence of
visible results, staffing and capacity sensitivity, and the handset pilot need separate measurements.
