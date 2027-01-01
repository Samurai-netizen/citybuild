# First-Session Playtest Script and Form (M1-10)

This script guides the `[MANUAL]` acceptance check for M1-10: **three people who have never seen the game play the first 15 minutes** while the owner watches silently and notes every hesitation.

## Setup
1. Start the local server with a fresh guest/dev player account (never reuse an existing town).
2. Use normal real-time speed (`DevTimeScale = 1`) on the target phone or editor resolution.
3. Sit beside the player with a timer and the observation form below.

## Rules for the observer
- **Do not explain, hint, or point** while the player is thinking. Let them find the answer in the UI.
- If a player is completely stuck for more than 90 seconds on a single step, note it as a **P0/P1** hesitation, give the minimum verbal nudge to keep the session moving, and record what was missing from the UI.
- At the end of 15 minutes (or once Chapter 1 is claimed and a longer research is started), ask three short questions:
  1. What felt unclear or confusing?
  2. Did you ever feel stuck waiting with nothing to do?
  3. What would make you open the town again in an hour?

## Expected milestones (target: under 15 minutes)
| Step | Milestone | Target window |
|---|---|---|
| 1 | Read/skip the 3 premise cards and name the town (`c1_name_town`) | 0–1 min |
| 2 | Claim first Chronicle reward | < 1 min |
| 3 | Build Cottage (`c1_cottage`) and Woodcutter's Hut (`c1_woodcutter`) | 1–2 min |
| 4 | Assign workers and produce 4 logs (`c1_logs`) | 2–4 min |
| 5 | Build Scriptorium (`c1_scriptorium`) and start `trade_charter` | 2–4 min |
| 6 | Build Sawmill and produce 2 planks (`c1_planks`) | 4–8 min |
| 7 | Build Trading Post and earn first 10 coins (`c1_first_coins`) | 6–12 min |
| 8 | Claim Chapter 1 reward, open Chapter 2, start a long research (> 15 min) | 8–15 min |
| 9 | Kill and relaunch the app once mid-chapter to confirm tutorial recovers the right step | any step |

## Character guide checks (CR-0041-T1)

- In a fresh town, follow the highlight on Next or skip the premise. Type, clear and re-enter a name. The highlight moves from the field to Confirm when the name is valid. Open Build and confirm that the outline moves from the dock to the named card, a valid tile, then Place. Try a blocked tile and confirm you can pick another.
- Check that the town portrait clears the resource bar and the text. In Build, watch the dialogue switch sides as the highlight moves from a building row to its detail action. Check that long instructions wrap clear of the dismiss button.
- Check that Ambrose directs the player to staff an unstaffed Scriptorium. For a workshop without inputs, open the supplier, start Send goods, pick the workshop and choose the item and amount. Check Wat's pose in transit and after delivery starts production.
- Kill and relaunch during construction, a delivery, paused research and a ready claim. Complete a goal ahead of the guide. Check that the guide resumes at an actionable step and that the final claim still appears after Chapter 2 opens.
- In English and Russian, check both landscape rotations on a phone and the portrait layout in preview. Pan a map target off-screen, scroll a target out of a sheet, open another sheet and dismiss a line. The outline must disappear when its target is hidden. Skip disables the Chapter 1 guide.

## Observation form

| Player | Time to Ch 1 | Unassisted? (Y/N) | Hesitations / P0–P1 notes | App-kill recovery OK? |
|---|---|---|---|---|
| Player 1 | | | | |
| Player 2 | | | | |
| Player 3 | | | | |

## Severity guide
- **P0 (blocker):** player cannot finish Chapter 1 without help, or hits a crash/softlock.
- **P1 (major):** player hesitates > 30 s, taps the wrong control repeatedly, or misunderstands a stall/timer.
- **P2 (polish):** minor copy, visual, or pacing improvement to queue for M1-18.
