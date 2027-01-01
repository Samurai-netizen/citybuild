# Era I Charter pacing controls

Reserving one scribe during delivery shortened all nine matched runs. The median paired saving was **7 hours**. Switching to the
first-week schedules saved another **13:34:21** per pair at the median. Moving from one decision opportunity every ten seconds to
one per minute added **3 hours** per pair at the median. The last two controls brought six of nine runs into the 72–120 hour target.

## Setup

BalanceSim at `f5053c50`, content `era1-15` from `server/content/era1-content.json`, 240 hours per run. Each group uses Balanced,
GreedyCoins and ResearchRush with three visit patterns. All 45 runs reached the Charter and had zero rejected actions. The five
research time categories reconciled exactly with each run's Charter timestamp.

| Group | Scribe during delivery | Visit schedule | First / later visit lengths | Decision spacing |
|---|---|---|---|---|
| A | Released | 3, 4 or 5 fixed daily visits | 30 / 5 min | 10 s |
| B | Released | Same fixed visits | 40 / 12 min | 10 s |
| C | One reserved when available | Same fixed visits | 40 / 12 min | 10 s |
| D | One reserved when available | Calm, standard or engaged first week | Preset lengths | 10 s |
| E | One reserved when available | Same first-week presets | Preset lengths | 60 s |

Each step changes one setting group. Pair each strategy's 3, 4 and 5 fixed daily visits with calm, standard and engaged, respectively.
That schedule change includes both visit hours and lengths. All 18 Charter timestamps in groups A and B match a separate run
on `main` at `37e0b9ed`. These groups repeat the [original controls](../changes/CR-0042/week.md#откуда-берутся-семь-дней).

## Charter times

The cells show exact elapsed `H:MM:SS`. The last column counts opportunities to act across the ten-day run. A single opportunity
can include several commands. The simulator still settles the city during visits and absences at both cadences.

| Strategy | Schedule pair | A | B | C | D | E | D / E opportunities |
|---|---|---|---|---|---|---|---|
| Balanced | 3 / calm | 201:00:00 | 177:00:00 | 135:10:17 | 111:10:17 | 111:10:17 | 2,148 / 358 |
| Balanced | 4 / standard | 156:00:00 | 136:00:00 | 107:40:17 | 107:40:17 | 107:40:17 | 2,730 / 455 |
| Balanced | 5 / engaged | 130:00:00 | 124:00:00 | 102:50:17 | 87:37:14 | 87:37:14 | 3,312 / 552 |
| GreedyCoins | 3 / calm | 220:01:40 | 177:00:40 | 153:00:40 | 148:01:39 | 160:01:56 | 2,148 / 358 |
| GreedyCoins | 4 / standard | 172:01:40 | 132:00:00 | 131:25:22 | 122:05:22 | 124:01:56 | 2,730 / 455 |
| GreedyCoins | 5 / engaged | 133:00:00 | 112:00:00 | 108:45:25 | 108:45:25 | 111:45:25 | 3,312 / 552 |
| ResearchRush | 3 / calm | 208:01:40 | 160:00:40 | 153:00:40 | 129:01:39 | 136:01:56 | 2,148 / 358 |
| ResearchRush | 4 / standard | 172:00:00 | 124:00:40 | 122:05:22 | 107:25:22 | 111:25:22 | 2,730 / 455 |
| ResearchRush | 5 / engaged | 133:00:00 | 103:00:00 | 98:19:46 | 84:45:25 | 87:46:37 | 3,312 / 552 |
| **Median** | | **172:00:00** | **132:00:00** | **122:05:22** | **108:45:25** | **111:25:22** | **2,730 / 455** |
| **Within 72–120 h** | | **0 / 9** | **2 / 9** | **4 / 9** | **6 / 9** | **6 / 9** | |

The 60-second comparison preserved all three Balanced finishes and delayed all six GreedyCoins and ResearchRush finishes. The
largest delay was **12:00:17** for GreedyCoins on the calm schedule. GreedyCoins on calm and standard, and ResearchRush on calm,
still exceeded 120 hours in both first-week comparisons.

## Where the time went

Each row gives the median of each measure across nine runs. Medians are calculated independently by column. The exact reconciliation
with the Charter applies to each individual run. Scribe time is worker `H:MM:SS`.

| Group | Before first order | Between orders | Delivery wait | Staffing wait | Working | Scribe time |
|---|---|---|---|---|---|---|
| A | 0:01:00 | 57:40:00 | 10:18:25 | 62:30:23 | 30:02:36 | 114:01:30 |
| B | 0:01:00 | 60:23:35 | 11:21:45 | 35:27:19 | 30:11:40 | 114:01:30 |
| C | 0:01:00 | 54:06:32 | 10:24:13 | 0:00:00 | 52:01:37 | 114:01:44 |
| D | 0:01:00 | 48:51:15 | 11:16:11 | 0:00:00 | 48:36:59 | 114:01:44 |
| E | 0:02:00 | 49:32:13 | 10:23:23 | 0:00:00 | 47:57:19 | 114:01:48 |

- **Longer fixed visits, A → B.** Every pair finished sooner. The median paired saving was 30 hours. Staffing wait fell by 28:12:20
  at the paired median.
- **Staffing, B → C.** The median paired change was 35:27:19 less waiting for scribes and 24:55:48 more time working. With one scribe
  available at the last delivery, work can begin while the player is away and run at that rate until the next staffing change.
- **First-week visits, C → D.** Seven pairs finished sooner and two tied. The median paired gap between orders shrank by 14:44:36.
  The earlier visits on the first two days and shorter later visits changed the time at which the strategy could order research.

The original median of 172 hours includes strategy-induced staffing waits. Use these measured controls when comparing the later
economy prototype. The 60-second comparison still allows multiple commands per turn, so a usability test is needed to evaluate
how much a player can accomplish in a visit.

## Reproduce the comparison

From the repository root, build the tool at the stated commit and choose a fresh output directory.

```bash
dotnet build tools/BalanceSim -c Release
fixed=(--sessions '08:00,13:00,20:00 daily' --sessions '08:00,12:00,16:00,20:00 daily' \
  --sessions '08:00,11:00,14:00,17:00,20:00 daily')
week=(--sessions week1-calm --sessions week1-standard --sessions week1-engaged)
out=artifacts/era1-cr0042-controls

# Runs one nine-scenario group using the shared catalog and horizon.
run_group() {
  local group="$1"
  shift
  dotnet run --project tools/BalanceSim -c Release --no-build -- --hours 240 \
    --content server/content/era1-content.json --out "$out/$group" "$@"
}

run_group A "${fixed[@]}" --first-session-minutes 30 --session-minutes 5
run_group B "${fixed[@]}" --first-session-minutes 40 --session-minutes 12
run_group C "${fixed[@]}" --first-session-minutes 40 --session-minutes 12 --reserve-waiting-scribe
run_group D "${week[@]}" --reserve-waiting-scribe
run_group E "${week[@]}" --reserve-waiting-scribe --decision-seconds 60
```

Each `summary.md` includes the Charter, the exact research time breakdown, supply coverage, scribe time and decision opportunities.
The schedule hours and durations are in the [week plan](../changes/CR-0042/week.md#расписание-для-будущих-прогонов).
