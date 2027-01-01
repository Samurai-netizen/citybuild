# Android Release Smoke Checklist (M1-14)

Walk this checklist on **three phones** before releasing a signed Android APK:
1. **Reference phone:** Google Pixel 5 (Android 8.0+, owner decision G32).
2. **Small phone:** compact screen (~360 dp short side).
3. **Tall phone:** 20:9 / 21:9 screen with notch and gesture bar.

Mark each check Pass / Fail and note the severity (`P0` crash/data-loss/blocker, `P1` broken core flow or unreadable UI, `P2` cosmetic). Acceptance for M1-14: **zero open P0 or P1**.

## 1. Build and install
- [ ] Built with `bash scripts/dev/build-android-release.sh` (IL2CPP, ARM64, non-Development, signed with external keystore, `PROD_SERVER_URL=https://...`).
- [ ] `bash scripts/dev/check-release-build.sh --manifest client/CityBuilder/Builds/Android/release-manifest.json` printed `check-release-build: OK`.
- [ ] APK size is at or under **80 MB** (`release-config.json` `maxApkSizeMb`).
- [ ] APK installs cleanly from file (`adb install -r client/CityBuilder/Builds/Android/CityBuilder-release.apk` or sideloaded on the phone) without uninstalling an earlier signed build.
- [ ] First launch creates a silent guest account automatically (no dev login, no login form), loads content over HTTPS, and opens the town in Russian.

## 2. Performance and battery budgets (reference phone: Pixel 5)
Measure with `adb logcat -s Unity`, Android Studio Profiler, or `adb shell dumpsys gfxinfo com.pogost.citybuilder` + `adb shell dumpsys meminfo com.pogost.citybuilder`:
- [ ] **Cold start to interactive town:** `<= 4.0 s` on Wi-Fi.
- [ ] **Frame time:** 30 fps cap active (`<= 33.3 ms` p95 while panning and zooming a populated town).
- [ ] **Building shadows (CR-0033-T1).** In the largest finished Era I town on the Pixel 5, inspect shadows on roads and terrain in the center and outer districts at both zoom limits. At midday, low sun, and under moonlight, check that visible shadows meet the buildings and have a clear outline with a soft edge. Pan and zoom with the cloud shade active. Look for crawling edges and abrupt cutoffs. Record p95 frame time while moving the camera in daylight. The target is `<= 33.3 ms`.
- [ ] **Shadow motion and resolution (CR-0033-T2).** On the Pixel 5, compare 2048 and 4096 with per-frame light rotation in both builds. Park the camera at low sun in a finished Era I town and watch the same building shadow crossing a road. Check that the silhouette stays crisp and drifts without visible stepping. Check moonlight and both zoom limits. Record p95 frame time in the same daylight scene for each build. The target is `<= 33.3 ms`.
- [ ] **Drifting cloud shadows (CR-0027-T1).** In the expanded town, follow soft shade over roofs and terrain in the center and outer districts. Pan and zoom while the shade moves and through a city refresh. At both zoom limits, check building shadows, roads, placements and status markers. Check that the shade fades at dawn and dusk, then record p95 frame time during daylight while panning and zooming. The target is `<= 33.3 ms` on the Pixel 5.
- [ ] **Memory (PSS):** `<= 350 MB` after 5 minutes of play and opening Build, Research, Orders, Chronicle, and Settings.
- [ ] **Idle / background:** Press Home for 2 minutes — zero network polls while paused, zero CPU burn, and returning to the app triggers one immediate sync.
- [ ] **Mobile data poll rate:** Switch to cellular data — foreground background polls occur every 5 minutes (300 s), not every 2 minutes.

## 3. Rough edges
- [ ] **No network at start:** Turn on Airplane Mode, launch the app. A clear Russian offline banner appears with a **Повторить** button (no crash, no dead screen). Disable Airplane Mode and tap **Повторить** — the town loads normally.
- [ ] **Lost connection mid-command:** Start a build or assign workers, immediately enable Airplane Mode before the response arrives. Command buttons disable with the offline banner; after restoring network and tapping **Повторить**, the command settles cleanly with no duplicate effect (`requestId` idempotency).
- [ ] **App killed in the background:** Background the app and force-stop it (`adb shell am force-stop com.pogost.citybuilder` or swipe away from Recents). Reopen the app — the same guest town restores silently without losing progress (and shows the welcome-back report if away `>= 5` minutes).
- [ ] **Server update in progress:** While playing, restart the API container (`scripts/ops/deploy.sh` or `docker compose restart api-prod` so Caddy briefly answers 502/503). The banner shows the Russian server-update message (*«Идёт обновление сервера…»*) with **Повторить**; once the server returns `200 Healthy`, tapping **Повторить** resumes normally.
- [ ] **Old client gate (M0-58):** Point a test build or staging server with a higher `MinimumClientVersion` at this APK (so the server returns `426 UNSUPPORTED_CLIENT_VERSION`). The full-screen Russian **«Нужно обновление»** dialog blocks the city, displays **«Открыть магазин»** (opens the configured store page when tapped) and **«Проверить снова»**.

## 4. Layout on all three phones (landscape only until the temporary lock is lifted)
- [ ] Launch upright, rotate to each landscape side, then resume upright. The game stays horizontal.
- [ ] On a fresh town, clear the proposed name. Type `Новый Город` with the Russian keyboard. Pause for several seconds
  between edits. Focus stays put and Confirm stays enabled for a valid name. Try `Новый -Город` and check that Confirm
  disables. Restore the valid name, dismiss the keyboard, tap once and reopen the game. The saved name is unchanged.
- [ ] Pan along the cloud edge and zoom in and out. Check translucent edges, solid distant cover and an orange selected
  tile with no magenta gaps in daylight and at night.
- [ ] Turn between landscape sides without restarting. Leather reaches both sides and the top. Text and buttons
  clear the cutout and rounded corners. About and Settings line up with research. The advisor appears without a glove or arrow.
- [ ] Check 9,999 and 10,000 above the smaller hourly rate, including a signed rate. All HUD icons share the same size, and all eight resource cells have equal width. Check long Russian and English town names and next-event text for overlap.
- [ ] Reference phone (Pixel 5): HUD, Chronicle tracker, dock, Build, Research, Orders, Inspector, and Settings fit inside safe area with no overlap or clipped Russian text.
- [ ] Small phone: all eight inventory cells and buttons stay readable and tappable (`>= 32 dp` compact, `>= 40 dp` standard) on both landscape sides.
- [ ] Tall phone: notch and gesture bar never cover the HUD, dock, close `×`, or banners on either landscape side.
- [ ] Compare the Chronicle and Build openers. They have the same width and height. The Chronicle title, progress and reward badge fit within the opener and tapping it opens the sheet (CR-0029-T1).

## Era I playtest recheck (CR-0024)

- [ ] Tap the idle and active research area in the masthead. No town tile is selected. Check equal goods cells as resource amounts change.
- [ ] Check the lower-left tool panels with both landscape cutout directions. Check tile seams, the selection and building status strips at both zoom limits.
- [ ] On a city saved with a legacy courier delivery, send its remaining load to a nearly full destination. Check the cargo list and return leg.
- [ ] Check empty and locked goods, upcoming amount modes, the ten percentages and the new build order.
- [ ] Leave until couriers tire. The welcome-back report opens the town after Return to town successfully re-energizes the couriers.
- [ ] With a test account, cancel the restart warning, then confirm. The same account sees a fresh tutorial after reconnecting.


## First Android smoke fixes (CR-0031)

- [ ] Leave the town open while a Cottage finishes. The Chronicle advances and shows the completion once without another command.
- [ ] Demolish a queued build and an active site. Check the refund, the released tile and the next builder job.
- [ ] Send a resident from a sawmill to a destination in three loads of ten. Check 30, 20 and 10 in the receiving inspector as the loads arrive.
  With a staffed station and every resident busy, check that a manual delivery requires a free resident.
- [ ] Toggle Stockpile and Sell immediately at a staffed Trading Post while adding planks. Pause it and fulfil a funded order. Check that the vacant
  slot refills at 20 minutes and that a saved 40-log card can be fulfilled or dismissed.
- [ ] Follow the birds and watch glints on the river in daylight and at night. Check for magenta pixels and that the full lighting rotation takes
  40 real minutes. Check the placement corners, crosses and fog at both zoom limits.
- [ ] Open the same menus in English and Russian at each reference phone size. Compare their outer bounds and check wrapped or scrollable text.
  Confirm the decoration removal question and the research cancellation button and dialog are translated.


## Second Android smoke fixes (CR-0034)

- [ ] Open several building inspectors in succession. Watch for flicker on opening and when production refreshes the inspector.
- [ ] During startup, reconnect and the update gate, check that the settings gear and town information button are covered.
- [ ] In both landscape rotations, open Info, Settings, Research, Chronicle, Build, Orders and a building inspector.
  The construction and merchant buttons hide. Compare the sheet gutters at both sides, the bottom and below the resource panel.
- [ ] Return after a long absence with rested and tired couriers. Confirm a single Return to town action. Interrupt the request
  and check that the report stays open. After retry, check that the couriers have recovered and the report closes.
- [ ] On a fresh installation, check that vibration starts off. Enable it and test ordinary taps and completed milestones on
  a phone using the older Android vibrator service and one using `VibratorManager`. Restart and confirm the choice persists.
- [ ] Place a lone bridge tile, then another one upstream, and then a road at a bank. Each bridge deck faces across the river.
- [ ] Build a road on open fertile soil, remove the road and check that the same tile shows its original furrows and accepts a farm. Check that the soil blocks a house and a non-farm building move.
