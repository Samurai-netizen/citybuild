# How to run the balance simulator

Use it before and after every content change (`core-instructions/19-change-recipes.md` → Content-only change): it shows what the
change does to first coins, research times, coins per hour, stalls and idle workers. What the tool does and how its strategies decide:
[BalanceSim.md](../modules/BalanceSim.md).

## Run it
From the repository root (needs the .NET SDK, nothing else):

```bash
dotnet run --project tools/BalanceSim
```

Without options it plays every strategy (GreedyCoins, ResearchRush, Balanced) with three check-in patterns for 72 hours on
`server/content/mvp-content.json`, and writes `artifacts/balance-sim/`. Open `artifacts/balance-sim/index.md` first: one row per run,
with links to each `summary.md`. The nine runs take a few seconds.

## Options

| Option | Default | Meaning |
|---|---|---|
| `--strategy <list>` | `all` | `GreedyCoins`, `ResearchRush`, `Balanced`, comma-separated, any case |
| `--sessions <pattern>` | the three below | a check-in pattern; repeat the option for several |
| `--hours <n>` | 72 | the length of every run |
| `--content <file>` | `server/content/mvp-content.json` | the content to play |
| `--out <folder>` | `artifacts/balance-sim` | where the runs go (existing files with the same names are replaced) |
| `--first-session-minutes <n>` | 30 | the first check-in for patterns without preset lengths |
| `--session-minutes <n>` | 5 | later check-ins for patterns without preset lengths |
| `--sample-minutes <n>` | 15 | the spacing of the timeline rows |
| `--grace-seconds <n>` | 300 | how long after a check-in the player counts as absent (the server's presence grace) |
| `--reserve-waiting-scribe` | off | keep one available scribe assigned while an ordered research waits for goods |
| `--no-prepared-research` | off | keep the prepared research slot empty in founding runs |
| `--no-hand-delivery-reserve` | off | let the resident reserved for manual trips take other jobs |
| `--decision-seconds <n>` | 10 | spacing between opportunities to act, starting with the first second of each check-in |

Relative paths start at the repository root. Exit codes: 0 done, 1 the content can't be loaded (the loader's message says why), 2 a
bad command line (the usage is printed).

## Check-in patterns
- `08:00,13:00,20:00 daily`: times of day. The run starts at the first one.
- `every 4h`, `every 90min`: a fixed interval from the start.
- `once a day`: the same as `08:00 daily`.
- `week1-calm`: 5 visits on day one, 4 on day two and 3 per day from day three onward.
- `week1-standard`: 6 visits on day one, 5 on day two and 4 per day from day three onward.
- `week1-engaged`: 7 visits on day one, 6 on day two and 5 per day from day three onward.

- `week1-evening` starts with a single visit at 20:00. The first return is at 08:00 the next morning.
- `week1-skip-day2` uses the ordinary schedule and skips day two.
- `week1-away-48h` starts with one visit, skips day two and returns at 09:00 on day three. The interval after the opening visit is 48 hours and 20 minutes.

For all first-week presets, the first visit is 40 minutes. Later visits last 15 minutes on day one, 12 on day two, 10 on days three
through five and 8 from day six onward. After day seven, the last day's hours and lengths repeat. Duration flags apply to daily and
interval patterns in the same command. The [first-week plan](../changes/CR-0042/week.md#расписание-для-будущих-прогонов) lists the preset visit hours.

## Run ten days of Era I

Run the three strategies for each first-week preset and two fixed-schedule controls.

```bash
dotnet run -c Release --project tools/BalanceSim -- --hours 240 --content server/content/era1-content.json \
  --sessions week1-calm --sessions week1-standard --sessions week1-engaged \
  --sessions "every 4h" --sessions "once a day" \
  --out artifacts/balance-era1
```

In each summary, read **Town Charter** separately from the opening of chapter 6, which also requires the other chapter 5 goals.
Check the first 72 hours for visits without decisions and compare the order share with the target. **Nothing affordable**
measures coin shortages across the run, including time away. The [module guide](../modules/BalanceSim.md) defines both measures.

## Check the founding opening

```bash
dotnet run --project tools/BalanceSim -- --hours 1 --content server/content/era1-founding-content.json \
  --strategy Balanced --sessions week1-standard --out artifacts/balance-founding-opening
```

Check the first sale in the summary and the goal income in the trade breakdown. This run measures the opening from an empty
field without Chronicle rewards. The [founding economy trial](../balance/REPORT-era1-founding.md) gives the ten-day matrix and its stress commands.

## Compare a content change
1. Run it on `main`'s content and keep the folder:
   `dotnet run --project tools/BalanceSim -- --out artifacts/balance-before`.
2. Change `server/content/mvp-content.json` (`add-building-or-item.md`).
3. Run it again: `dotnet run --project tools/BalanceSim -- --out artifacts/balance-after`.
4. Compare the two `index.md` files and the summaries of the runs that moved. Check the goals of `24-economy-design.md`: the first
   research in minute 1, first coins in about 20 minutes, the next research affordable within one or two absences. A change that breaks
   goal 1 or 3 needs a recorded reason (build log).
5. Put the numbers that changed in the build log entry's balance note (`19` → Content-only change).

For one strategy and one pattern, for example:

```bash
dotnet run --project tools/BalanceSim -- --strategy Balanced --sessions "every 4h" --hours 48
```

## Read the results
- **Milestones:** "—" means it never happened in the run. Times are city-clock `H:MM:SS` from the first check-in.
- **Research time** shows how much time went to each kind of wait and to active research through the Charter or run end. The five
  duration rows sum to the measured time. Compare supply coverage with the staffing wait to distinguish missing goods from missing
  scribes. Scribe time uses worker `H:MM:SS` and can exceed elapsed working time when several scribes work together.
- **Decision opportunities** counts when the strategy can act. One opportunity can produce several successful commands or no action.
- **Producer time by state:** `MissingInput:<good>` points at deliveries (routes, couriers, a missing producer), `StorageFull:<good>` at
  goods nobody collects, `NoWorkers` at houses.
- **Rejected actions** should say "None". Anything else is a strategy bug, not a content finding.
- `timeline.csv` opens in any spreadsheet. Its columns are described in [BalanceSim.md](../modules/BalanceSim.md) → Output.

Last updated: CR-0042-T13
