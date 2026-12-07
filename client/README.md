# Unity client

The Unity project is `client/CityBuilder/` (Unity **6000.3.25f1**, 6.3 LTS, Universal 3D template, URP). The rules are in
`core-instructions/09-unity-client.md` and `.claude/rules/unity.md`; the module docs are `docs/modules/CityBuilder.Client.*.md`.

## Open it
Unity Hub → **Add** → `client/CityBuilder` → editor 6000.3.25f1. The first import takes a few minutes. The Console should show no red
errors. Since M0-37 `Net` has scripts, so the Console shows no "will not be compiled" warning for it any more.

## Layout
```
client/CityBuilder/
├── Assets/_Project/
│   ├── Core/            CityBuilder.Client.Core           client state, display prediction (skeleton)
│   ├── Net/             CityBuilder.Client.Net            API client, DTOs, error parsing (M0-37); login, token stores, content loading (M0-38)
│   ├── Presentation/    CityBuilder.Client.Presentation   GameRoot, bootstrap, startup flow, status screens; City/ (grid, camera, ground, M0-43; building views, M0-44), Build/ (build menu, M0-45; placement flow and bar, M0-46), Feedback/ (error messages and toasts, M0-47), Ui/ (safe area, M0-45)
│   ├── Editor/          CityBuilder.Client.Editor         Editor only: the art's import settings and shared material (`ArtImportPostprocessor`, CR-0005-T2)
│   ├── Art/             Resources/Models/ (the FBX files: the only copy, written by `art/blender/build_all.py`; under `Resources` so a player build has them and the client loads them by name), Textures/ (the palette), Materials/ (the one shared material); the city view draws them since CR-0005-T3 (`art/README.md`)
│   ├── Resources/       UI/ (PanelSettings.asset, UXML and USS the code loads by name), Config/ApiClientSettings.asset (server URL, timeout, dev player name)
│   └── Tests/EditMode · Tests/PlayMode                    test assemblies (AppInfo, engine-in-Unity and Bootstrap scene tests, M0-05; Net/ tests, M0-37); Tests/Fixtures/ real server answers
├── Assets/Scenes/       Bootstrap.unity (made by hand, scene 0 in the build list; steps below); SampleScene is the template's, unticked
├── Packages/manifest.json   "com.citybuilder.simulation": "file:../../../shared/Simulation" (relative to Packages/), Newtonsoft 3.2.2, Input System 1.20.0, the module com.unity.modules.unitywebrequest
└── ProjectSettings/     Force Text, Visible Meta Files, Input System, HTTP allowed in development builds
```
Commit every `.meta` file. `client/CityBuilder/.gitignore` covers the generated folders.

## Packages
Only what `core-instructions/14` approves, plus the template's own packages. A new project can arrive with packages nobody asked for (three
pre-release AI packages were in ours and are not in the editor's own template; the owner had them removed on 2026-10-14, decision 025): that is not an approval, and `ClientAssemblyTests` fails if one of
those three returns. A built-in module (`com.unity.modules.*`) is enabled only when the manifest or a dependency asks for it: the manifest
names `com.unity.modules.unitywebrequest` for `ApiClient` (M0-37). If code stops compiling with "type or namespace does not exist" for an
engine type, add the module that holds it to the manifest, then run the headless check below.

## Check that it compiles without the Editor GUI
Close the Editor first (a project can be open once). `<UNITY>` is `/Applications/Unity/Hub/Editor/6000.3.25f1/Unity.app/Contents/MacOS/Unity`
on macOS:
```
<UNITY> -batchmode -quit -projectPath client/CityBuilder -logFile -
```
Exit code 0 and no `error CS` in the log means it compiles.

## Run the tests
Close the Editor first. Point `UNITY_EDITOR` at the Unity program of the project's editor (6000.3.25f1; the `Unity.app` folder also works on
macOS), then run the script. It runs EditMode, then PlayMode, headless, and prints one line per run:
```
export UNITY_EDITOR=/Applications/Unity/Hub/Editor/6000.3.25f1/Unity.app/Contents/MacOS/Unity   # macOS; add it to ~/.zshrc to keep it
bash scripts/dev/test-unity.sh
```
Windows (PowerShell): `$env:UNITY_EDITOR = 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe'`, then
`pwsh scripts/dev/test-unity.ps1`. Exit code 0: every test passed. 1: a test failed, no test ran, or Unity failed (a compile error, a project that
is already open). 2: the setup is wrong (`UNITY_EDITOR` unset or not an executable). The result files (NUnit XML) and Unity's logs are in
`client/CityBuilder/Logs/test-unity/` (git ignores the folder). The run takes about 25 seconds. Unity tests are not in CI (no license on
the runner): paste the summary into the build log's Verification table.

## Read the client logs (M0-57)
The client logs through `ClientLog` (`Assets/_Project/Core/`). The level follows the build: in the Editor and in development builds the Console
shows Debug lines (marked `[debug]`: one per request, `Request GET /city -> 200 in 41 ms`) and everything above; a release build shows Warning
and Error only. A failed request or command is a Warning that ends with `[trace 00-…]`: search the server's log for the second part of that id
to see the server's side of the same request (`docs/api/logs-and-correlation.md`). No line holds a token or a body, in any build. On a device the
lines are in the platform log (`adb logcat -s Unity` on Android). New code logs with `ClientLog.Warning(...)` and friends, never `Debug.Log*`;
`LoggingPolicyTests` fails otherwise.

## [MANUAL] Create the Bootstrap scene (done by the owner on 2026-10-14; kept for re-creating it)
Claude cannot use the Editor GUI, and a scene file is never hand-edited. The scene stays **empty**: `GameBootstrap` creates the one
`GameRoot` when a scene named exactly `Bootstrap` loads.
1. Open the project in the Editor and wait until the Console is quiet.
2. **File → New Scene.** Pick the template named *Empty* if the list has one. Otherwise pick *Basic*, click **Create**, then select
   every object in the Hierarchy (Main Camera, Directional Light and any Volume object the template added) and delete them. The Hierarchy must be empty.
3. **File → Save As…** → folder `Assets/Scenes`, name **`Bootstrap`** (exactly; the name triggers the bootstrap) → Save.
4. **File → Build Profiles** (older Editors: **Build Settings**) → **Scene List**. With Bootstrap open click **Add Open Scenes**, drag
   `Scenes/Bootstrap` to the top so its number is **0**, and untick `Scenes/SampleScene` (the template's sample).
5. Press **Play** with Bootstrap open. Expected: a dark rounded label at the bottom left of the Game view, just above the Build button once connected (the top belongs to the HUD, M0-49): "Not connected: Cannot reach the server (CLIENT_NETWORK_ERROR)" when no API runs, or "Connected - Early Middle Ages - Coins: 800" when the dev API runs (`docs/getting-started.md`; the client logs in as the player named in `Resources/Config/ApiClientSettings.asset`, `dev1`, and keeps the token in `PlayerPrefs` in the Editor and development builds; plain http works only there, so a release build needs an https address in the asset, `07`); in the Hierarchy a
   `GameRoot` with the children `World` and `UI`; no red messages in the Console. The Game
   view is dark blue-grey behind the label: `GameRoot` makes the camera (M0-43), the scene needs none. With the server running, a green
   8 by 8 grid appears. Press Play again to stop.
6. **File → Save**, close the Editor. Then either commit the files yourself on the current task branch, before you merge its PR (the
   message must look like `type(ID): text`; in M0-04 it was `chore(M0-04): add the Bootstrap scene` on `task/M0-04-unity-skeleton`):
   ```
   git switch task/<ID>-<slug>
   git add client/CityBuilder/Assets/Scenes client/CityBuilder/ProjectSettings/EditorBuildSettings.asset
   git commit -m "chore(<ID>): re-create the Bootstrap scene"
   git push
   ```
   or tell the next AI coder that the scene exists, and it commits `Bootstrap.unity`, its `.meta` file and `EditorBuildSettings.asset`.
7. If the label does not show, copy the first red Console message into the chat. Do not edit the scene or the scripts by hand.

## [MANUAL] Look at the first imported building (CR-0005-T2)
The tests check the settings and the sizes; only a person can say that the model looks right in the Editor. Nothing here is saved or committed.
1. Open the project in the Editor (or click into the open Editor) and wait until the Console is quiet. The first time, Unity imports the 22 models. There should be no red message.
2. In the **Project** window open `Assets/_Project/Art/Resources/Models/era1` and click **house_l1**. In the **Inspector**, tab **Model**: *Scale Factor* is 1; *Import Cameras*, *Import Lights* and *Generate Colliders* are off.
3. Tab **Materials**: under *Remapped Materials*, `M_Palette_Era1` points at the material `M_Palette_Era1` in `Art/Materials`. Do not press *Apply*.
4. **File → New Scene** (*Basic*), then drag **house_l1** from the Project window into the **Scene** view. In the Inspector set its *Position* to 0, 0, 0. Its *Scale* is 1, 1, 1 and its *Rotation* 0, 0, 0.
5. Look at it from the front: a cottage with white plaster, dark timber, a yellow thatched roof and a grey chimney, with sharp colours (no blurred edges between them) and flat faces. The door is on the blue arrow's **back** side (toward −Z). The Hierarchy shows the children `Anchor_Status` and `Anchor_Door`. It is about as wide as one grid square: 0.86 units, so a default 1-unit cube beside it would be slightly wider.
6. Close the scene without saving (**File → New Scene** → *Don't Save*), and tell the AI coder "house looks right", or what looks wrong.

## [MANUAL] Look at the city with the models (CR-0005-T3)
The tests check which model each building gets and that nothing allocates; only a person can say that the city looks right. Nothing here is saved or committed.
1. Start the server and the database as in `docs/testing/LOCAL-E2E.md`, then open the project in the Editor, open the **Bootstrap** scene and press **Play**.
2. The ground is a green grass field of square tiles, the buildings are the toy-block models standing on their tiles, and the door of each faces the camera's left-front (toward −Z).
3. In the **Build** menu pick a building, then a free tile: the tiles show green and red, and after **Place** a pale, see-through copy of the building stands on the tile until the server answers. It should look like one clean see-through house, not a patchwork of layers.
4. When the server accepts, the **construction site** (foundation, frame, scaffold, a red flag) stands there, and the finished building replaces it when the time is up. Use the dev time scale (`LOCAL-E2E.md`) to wait less.
5. Upgrade a building: the construction site shows again during the upgrade, then the level 2 model.
6. Tell the AI coder "city looks right", or what looks wrong. Stop Play mode without saving the scene.

## [MANUAL] Look at the icons (CR-0005-T4)
The tests compare textures; only a person can say the pictures look right and sit well. Nothing here is saved or committed. (Unity's `Resources/UI/Icons/` is
new: if your open Editor shows new `.meta` files under it, they are the committed ones.)
1. Start the server and the database as in `docs/testing/LOCAL-E2E.md`, then open the project in the Editor, open the **Bootstrap** scene and press **Play**.
2. The top bar: the chips for coins, logs and planks each show their picture (a gold coin pile, a stack of logs, a stack of planks) instead of a letter. Under them,
   workers and builders have a picture beside the number, and the research chip has a book beside its name, with a gold bar under it while a research runs.
3. Open **Build**: each card shows its building (cottage, sawmill, trading post, woodcutter's hut) beside the name. Resize the Game view to a narrow phone shape:
   the chips wrap and the name stays readable next to the picture.
4. Tell the AI coder "icons look right", or what looks wrong (too big, too small, the wrong picture). Stop Play mode without saving the scene.

## [MANUAL] Look at the building status (M0-50)
The tests check the values; only a person can say the status reads well. Nothing here is saved or committed. The test world is a few buildings: use the
server of `docs/testing/LOCAL-E2E.md` and play a minute.
1. Open the **Bootstrap** scene and press **Play**; place a Woodcutter's Hut. While it is built you see the construction site with a yellow ring that fills
   clockwise. When it is done and has workers, a green ring fills over each cycle, and one small pale dot per worker sits under it (at most six).
2. Set its workers to 0 with the stepper of the inspector (tap the building, press −; M0-51): an amber bubble with the workers picture
   shows and the hut looks slightly washed out. Since CR-0008 a Sawmill first waits as a site for its 10 logs, which only walkers deliver: until
   CR-0008-T2 brings the trip screen, send a `start-trip` from the hut (`docs/api/smoke.http`). Once it stands with workers and no logs in its own
   store: a red bubble with the logs picture and a strike across it. Fill the hut's store to its limit (`bash server-panel/panel.sh goods set logs
   40 <hut id>`): a blue bubble with the logs.
3. Zoom in and out and pan: the ring, bubble and dots keep their size on the building and face the screen. Check that nothing hides behind the building in front,
   that the dots can be told apart on a yellow roof, and that the washed-out look is slight and not dirty (`StalledTint.Mix` and `Grey` are the two numbers).
4. Tell the AI coder "status looks right", or what looks wrong (too big, too small, too strong a tint, a bubble you cannot read). Stop Play mode without saving the scene.

## [MANUAL] Look at the building inspector (M0-51)
The tests check the words and the buttons; only a person can say the panel reads well and is easy to press. Nothing here is saved or committed. Use the
server of `docs/testing/LOCAL-E2E.md` and play a few minutes.
1. Open the **Bootstrap** scene and press **Play**. Tap a Woodcutter's Hut or a Sawmill: a panel opens at the right under the HUD with the building's picture,
   its name and level, the status, the time to the next batch, the recipe, the rates, the stepper (`3 / 3` with − and +) and the upgrade section. Tap a cottage:
   the same panel without the stepper. Tap an empty tile or the same tile again, or press the X: the panel closes.
2. Press − once: the value drops at once, a line says the rate with the lower count, and "Updating workers…" shows until the server answers (about half a second
   later). Press − three times quickly: one request, the last target. With no free workers (every worker is assigned) + is dimmed and says so.
3. With the coins in the purse press **Upgrade** on a Sawmill: the button dims with "Upgrade requested…". Since CR-0008 the upgrade then waits for its
   planks while the Sawmill keeps working (the button says "Busy until the current job is done"; CR-0008-T2 shows what it needs); deliver them with
   trips (`docs/api/smoke.http`): the building gets the construction site and a blue ring, and the panel says "Upgrading to level 2". Press it twice
   quickly: only one upgrade starts. With too few coins the button is dimmed and says "Not enough Coins".
4. Check the layout: the panel must not hide the HUD or run off the bottom on your screen (the top margin is a fixed 124 and assumes the HUD's height), the lines must
   not be cut off, and − and + must be easy to hit with a thumb. Open the **Build** sheet while the panel is up: the panel closes (one menu at a time).
   With the sheet open, tap a building: the sheet closes and the panel opens. Pick a building in the sheet: placement starts.
5. Tell the AI coder "inspector looks right", or what looks wrong (too wide, too tall, the text too small, a button hard to hit). Stop Play mode without saving the scene.

## [MANUAL] Look at the research screen (M0-52)
The tests check the words and the buttons; only a person can say the screen reads well and is easy to press. Nothing here is saved or committed. Use the
server of `docs/testing/LOCAL-E2E.md` and play a few minutes.
1. Open the **Bootstrap** scene and press **Play**. A **Research** button sits at the bottom left, to the right of **Build**. Press it: a panel opens under the
   HUD with "Early Middle Ages — 0 / 4 researched", the greyed-out line "Complete all to advance" and the nodes as one row of cards (Sharpened Axes, Trade Charter, then Frame Saw and Storehouses dimmed, with "Requires: …"). Press **Close** or the X: the panel closes.
2. Tap the **Trade Charter** card (150 coins; there is no visible Finance button, the whole card is it): the card says "Starting research…" and every other card says "Another research is running". About a second
   later the card has a gold border, a ring that fills, "In progress · … left", and the HUD ring runs too. Tap the Sharpened Axes card meanwhile: nothing happens.
3. With too few coins (spend them first) Finance is dimmed and says "Not enough Coins". When Trade Charter is done (10 minutes, or the dev time scale of
   `docs/testing/LOCAL-E2E.md`), the header says "1 / 4", the node is green with "Researched", Storehouses is no longer locked and the Trading Post can be built.
4. Check the layout: the panel must not hide the HUD or run over the Build and Research buttons on your screen (the top margin is a fixed 124 and the button's
   offset assumes the width of **Build**), the texts must not be cut off, the columns must scroll sideways with a drag, and Finance must be easy to hit with a
   thumb. Open the **Build** sheet while the panel is up: the panel closes, and the other way round. Tap a building: the research panel closes.
5. Tell the AI coder "research screen looks right", or what looks wrong. Stop Play mode without saving the scene.

## [MANUAL] Look at the welcome-back report (M0-53)
The tests check the words, the threshold and the wiring; only a person can say the card reads well. Nothing here is saved or committed. Use the server of
`docs/testing/LOCAL-E2E.md`. The report shows when a snapshot settled five real minutes or more (at a dev time scale, that many times more city seconds, M0-54), so the quickest way is to leave the city alone: stop the client
(Play mode off), wait five minutes or more (or set `last_settled_unix` and `last_seen_unix` of the city in the `cities` table back by the same seconds in the
development database; since CR-0008-T1 part H the player counts as away from 300 s after `last_seen_unix`, and couriers spend stamina only then), then press **Play** again.
1. A dark scrim covers the screen with a card in the middle: "While you were away (5 m)", the headings **Produced**, **Used**, **Buildings** and **Research** for what
   happened (a heading with nothing under it is absent), and a **Continue** button. Press the ground or a button behind it: nothing happens until you press **Continue**.
2. After a long absence (set both columns back by 10 hours) the card counts all of it: "While you were away (10 h)"; there is no production-cap note any more
   (the cap went in CR-0008-T1 part H; the couriers' lines and the re-energize button come with CR-0008-T2). Nothing was produced or finished at all: the card says
   "Nothing was produced or finished."
3. Check the layout: the card must not run off a narrow screen, a long list must scroll, the texts must not be cut off, and **Continue** must be easy to hit with a thumb.
   Open the **Build** sheet or the **Research** panel after Continue: they work as before. Let the game run a few minutes: the report never comes back by itself.
4. Tell the AI coder "welcome-back report looks right", or what looks wrong. Stop Play mode without saving the scene.

## [MANUAL] Look at a content change while the game runs (M0-58)
The tests check the order (the content is fetched, the old parts let go, the snapshot applied, the new parts built) and the rules around it; only a person can
say the real rebuild of the screens works. Use the server of `docs/testing/LOCAL-E2E.md` and press **Play**, then:
1. Leave the game running. In another terminal stop the server (Ctrl+C), open `server/content/mvp-content.json` and change `"contentVersion": "mvp-1"` to
   `"mvp-1b"` and the `name` of the building `house` to `"Cottage B"`. **Do not commit this.** Start the server again.
2. Wait for the next poll (up to 2 minutes), or press **Try again** if the banner shows. The game must not stop: the Console has no error, the HUD, the Build button and
   the city come back, and the connection state is Connected (no blocking "Update needed" screen).
3. Open the **Build** sheet: the card for the house now says "Cottage B". Place a building, open the inspector on a building, open the **Research** panel: all work as before.
4. Open the **Build** sheet and leave it open, then repeat steps 1 and 2: the sheet is closed by the rebuild (it is built again, closed). Nothing else is stuck (the ground still pans and zooms).
5. Put `server/content/mvp-content.json` back (`git checkout server/content/mvp-content.json`). Tell the AI coder "content change works", or what broke (the Console text helps).
Stop Play mode without saving the scene.

## [MANUAL] Look at the connection states (M0-55)
The tests check the words, the rule for every button and the wiring; only a person can say the banner sits well. Nothing here is saved or committed. Use the
server of `docs/testing/LOCAL-E2E.md` and press **Play**, then:
1. Stop the server (Ctrl+C in its terminal) and wait for the next poll (up to 2 minutes), or press a button that sends a command (Place on a free tile) and wait a few
   seconds. A strip appears under the HUD at the left: "Offline. The city shown may be out of date.", "Last synced …" and **Try again**. The city stays, the clocks go on.
2. The buttons that send a command are dimmed with the words "You are offline": **Place** (pick a card and a tile first: the bar's hint line says it), − and + and **Upgrade** in the
   inspector, **Finance** on every research node. The build cards can still be picked.
3. Check the layout: the strip must not touch the HUD or run over the inspector at the right; a toast (try a refused command later) must not hide it; on a narrow screen the text wraps and **Try again** stays easy to hit.
4. Press **Try again** with the server still stopped: the button reads "Trying…" and is dimmed until the answer fails, then it is back. Start the server and press it again: the strip goes and the buttons work.
5. To see the blocking screen, copy `server/content/mvp-content.json` to a file of your own and change its `contentVersion` (for example to `mvp-2`), stop the server and start it again with that file (`dotnet run --project server/src/CityBuilder.Api -- --Content:FilePath=<your file>`), then press **Try again** (or wait for the next poll): a dark
   screen with "Update needed" covers everything and no press reaches the city. **Check again** asks once more. Stop it by pressing Stop in the Editor.
6. Tell the AI coder "connection states look right", or what looks wrong. Stop Play mode without saving the scene.

## [MANUAL] Look at the logistics rework (CR-0008-T2, done by the owner in the CR-0008-T3 playtest on 2026-11-12; kept for re-checking)
The tests hold the models, the flows, the texts and the walkers' places, but no test sees the real screen. Use the server of `docs/testing/LOCAL-E2E.md`
with the `devtest` goods (`CR-0006-T1`), a phone-sized Game view (2400 × 1080, then the Device Simulator in portrait, owner directive OD-18), press **Play**:
1. **Art (visual v2).** Buildings stand on varied grass with their parts moving while they work (wheel, saw, axe, sign); a store fills in steps as goods arrive;
   smoke rises from a working sawmill. Nothing is dark, floating or half hidden.
2. **Stores and projects (part A).** Tap a building with goods: the inspector lists the store, each good with its limit; a building waiting for goods says what it
   waits for. **Send trip**: pick source, target and amount; the path shows on the map; the bar names the carrier and the loads; a worker (or, once a courier station
   stands, a courier) walks and the trip shows on both buildings.
3. **Roads (part B).** In **Build**, press **Roads**: drag a line of tiles, the ghosts show the coin cost and a refusal per tile; place, upgrade and remove. A walk
   goes along a road when that is faster.
4. **Courier station and route editor (part C).** Build a courier station, give it a worker: the inspector lists its courier with the state, stamina and route.
   **Edit routes** (off until a Scriptorium is built): tap two buildings (the stops), set take and put actions with good and amount, **Save**. The editor is
   a side panel in landscape and a low sheet in portrait, the map stays tappable, the stops are a vertical list with Up and Down; Save names why it is off.
   A trip sent while a station stands shows as the courier's lines with **Cancel** and **Cancel all**.
5. **Walkers (part D).** Couriers and trip workers walk from tile centre to tile centre with right-angle turns, slowly across a building; they face the way
   they walk, wave arms and legs, and carry a load (logs or planks) on the back; a resting courier stands at its station. Nothing jerks once a second.
6. **Re-energize (part E).** Let a courier run out of stamina (`staminaSeconds`, or the fast clock): the top bar says `1 courier resting`, the station's
   inspector offers **Re-energize couriers**, and after a long absence the welcome-back card lists Moved, Delivered and Couriers and offers the same button
   as its main one. After pressing it the courier walks again.
7. **Pause and the store gauge (CR-0008-T3).** A producer's menu has **Pause** (`Stops after this batch`, then the grey `Paused` bubble) and **Resume**;
   a courier station's shows `Couriers home in 0:42` until `All couriers are home`. A store above three quarters full shows the amber segmented gauge
   with the good's icon instead of the ring (red when full). While a building's menu is open the dock's Build and Research buttons are gone.
8. Tell the AI coder "logistics looks decent", or what looks wrong (which screen, which size). Stop Play mode without saving the scene.

## [MANUAL] Look at the new UI (CR-0007)
The tests hold the rules of the look (the shared stylesheet, the sizes, the touch target) and the AI coder looked at screenshots of every screen at 2400 × 1080 and
1920 × 1080, but only you can say it looks decent. Nothing here is saved or committed. Set the Game view to a landscape phone: **Free Aspect** off, choose
**2400 × 1080** (add it with the + button of the Game view's size menu; also try **1920 × 1080**), or use the Device Simulator. Use the server of
`docs/testing/LOCAL-E2E.md`, press **Play** and look at, one at a time:
1. The HUD: one dark wood bar across the top with the item chips, workers, builders, the research chip (its gold bar while a research runs), the era badge and the green dot. Nothing is cut off or touching.
2. **Build**: a wooden tray of cream cards opens above the button. Pick a card: the bar at the bottom right asks "Build ... at (x, y)?" with **Cancel** and a green **Place**.
3. Tap a building: the inspector opens at the right under the HUD in two columns (status, recipe and the worker stepper on the left, the upgrade on the right), and fits on the screen.
4. **Research**: a cream panel with the nodes as one row of cards (name, a big picture, the text lines; time and cost as chips on the picture), a green border on a card you can tap to finance, a thin scrollbar at the bottom edge. Scroll it sideways.
5. A toast ("Construction started", then a refusal): they appear at the bottom left above the buttons, not over the inspector.
6. Stop the server for the offline banner (`docs/testing/LOCAL-E2E.md` step 4) and, after a long absence, the welcome-back card.
7. Check the size of what you tap: every button should be easy to hit with a thumb (48 units high, about 7 mm on a phone). Tell the AI coder "UI looks decent", or what looks wrong
   (which screen, at which size). Stop Play mode without saving the scene.

## [MANUAL] Look at the mobile-safe UI (M0-59)
The tests hold the panel sizes and the rules of the stylesheets (`MobileLayoutTests`), but only the Device Simulator shows a notch and a turn. Open
**Window → General → Device Simulator** (not the Game view), press **Play**, and check two phones from the iPhone XR on (older ones are not designed
for, owner directive OD-18): the narrowest, an iPhone 12 or 13 mini, and one with a large notch, an iPhone 15 or a Pixel 7. Use **Rotate** to see
each in landscape and in portrait. On each, look at:
1. **Safe area.** The HUD, the Build and Research buttons, the status label, the inspector, the placement bar, the toasts and the banner keep clear of
   the notch, the rounded corners and the home bar, in both turns.
2. **HUD.** Landscape: one row. Portrait: two rows, the chips on top and the workers, builders, research (name, time and gold bar), era and connection under
   them; no text runs into another or off the bar.
3. **Under the HUD.** Open the inspector (tap a building): in portrait it is as wide as the screen and starts below the two-row HUD; the − and +
   buttons and their count fit on one line.
4. **Bottom.** Pick a building in the Build menu: in portrait the placement bar sits above the Build and Research buttons, not over them. Place it:
   the toast appears above the bar (portrait) or at the left (landscape).
5. **Research.** Open the research screen: the cards scroll sideways and never up and down (OD-17); on a landscape iPhone they are a little smaller,
   so each card fits whole above the home bar, and a tap on a card still finances it.
6. **Turn while a screen is open.** The layout follows within a frame; nothing stays at the old size.
7. **Thumbs.** Every button (−, +, X, Build, Research, Place, Cancel, Try again, Continue) is easy to hit with a thumb; text wraps at the narrowest width.

Tell the AI coder "mobile UI looks right", or which screen, phone and turn is wrong (a screenshot helps).

Last updated: M0-59

## [MANUAL] Look at the map (M1-03)
The tests check which model each tile gets, the hints, the camera limits and the mist's tiles; only a person can say the map looks right. The
server's dev database must be migrated (the M1-03 reset deletes old cities, so every player starts on the map). Nothing here is saved or committed.
1. Start the server and the database as in `docs/testing/LOCAL-E2E.md`, open the **Bootstrap** scene and press **Play**.
2. The camera frames the open land (area A, the middle of the map): forest on the west, rock to the north-east, the river running north to
   south at column 12, fertile soil on the east bank beyond it. The terrain tiles (AR-M1-03) meet the grass edge to edge, with no gaps or
   steps; the river surface sits a little below the grass. Pan: the camera stops a little past the open land.
3. Mist covers the land around it (the far west strip, the north and south rows, the east bank); the tiles next to open land have flatter
   puffs and a red-topped survey stake. The mist is quieter than the buildings.
4. **Build** → **Woodcutter's Hut**: tiles beside forest show green, open grass without forest beside it and every forest, rock and river tile
   show grey, the land under mist keeps its look. Tap a grey tile: the bar says why (needs forest, or nothing can be built there) and
   **Place** is off. Do the same with the **Sawmill**: all open grass is green.
5. **Roads**: drag a road onto forest, onto the mist and onto the river; each is refused with its reason (the river: research Bridge
   Building first). Once **Bridge Building** is researched (dev time scale), a road across the river becomes a bridge (a log deck, turned to meet the
   roads on both banks) and costs the bridge's price per water tile.
6. Finish **Land Survey** or **Open Fields** (dev time scale): when the research completes, that area's mist rises and shrinks away in about a
   second and a half, the stakes move to the new edge, and the camera may now pan over the new land without jumping.
7. Remove the bridge while a courier or a delivery is on the far bank: it stands still where it waits, the inspector says "Stuck: no
   path", and it walks on as soon as a bridge is back.
8. Tell the AI coder "map looks right", or what looks wrong. Stop Play mode without saving the scene.

## [MANUAL] Look at the Chronicle (M1-04)
The tests check the words, the order, the Claim rules, the tracker and that one claim is sent; only a person can say the screen reads well
and fits. The look is a placeholder (flat cards, no pictures) until AR-M1-04 arrives. Nothing here is saved or committed.
1. Start the server and the database as in `docs/testing/LOCAL-E2E.md` (a new player, so the Chronicle starts at chapter 1), open the
   **Bootstrap** scene and press **Play**.
2. Under the HUD on the left, the dark goal tracker reads **Name the town**, `0 / 1`. In portrait and in landscape it does not cover the HUD,
   the inspector or the dock.
3. Build a **Cottage**; when it finishes, a gold badge `1` appears on the tracker. Tap the tracker: a parchment sheet opens under the HUD,
   the tracker hides, and any other open menu closes. Chapter 1 lists its eight goals; the cottage's card is green with **Claim**; chapters
   2 to 6 read **Locked**. The sheet scrolls up and down only.
4. Tap **Claim**: the toast says **Reward claimed**, the purse goes up 50, the card reads **Claimed**, the badge goes away. The claim moment
   only writes a debug line for now (its effect and sound are M1-08's).
5. Close the game for more than five minutes of server time (or use the dev time scale) while a goal completes: the welcome-back report has a
   **Chronicle** section, such as `Produce 10 Logs — reward ready`.
6. Tell the AI coder "Chronicle looks right", or what looks wrong. Stop Play mode without saving the scene.

## [MANUAL] Look at the order board (M1-05)
The tests check the cards, the notes, the badge, that one fulfil or dismiss is sent and where the caravan's cart stands; only a person can
say the board reads well and fits. The portraits, icons and the caravan's two wagons are the delivered ones (AR-M1-05). Nothing
here is saved or committed.
1. Start the server and the database as in `docs/testing/LOCAL-E2E.md`, sign in as `devtest` (it has goods, CR-0006), open the
   **Bootstrap** scene and press **Play**. Research and build a **Trading Post** and let it finish.
2. A gold **Orders** button with the order-board icon sits at the bottom right of the dock. In portrait and in landscape it does not cover the
   Build or Research buttons (in portrait the three share the width and every word fits its button); it hides while a building's menu is
   open. Its red badge sits on its top right corner, not over the word.
3. Tap **Orders**: a parchment sheet opens, any other open menu closes. Three cards and the caravan's card sit in a row that scrolls
   sideways only. Each card shows the merchant's portrait and name, one line per good (`held / asked Planks`, red when short), the price,
   and **Fulfil** and **Dismiss** with their icons; the caravan's card has no Dismiss and shows its decoration (`+ Bench`). Under the title,
   the caravan icon and `Next caravan in …` count down. The button now says **Close**. No word, picture or button crosses a card's edge or
   another part: on a landscape phone the cards get smaller as a whole until they fit the sheet; in portrait the sheet is as tall as its
   cards. While a fulfil is on its way its note `Fulfilling…` is grey.
4. When the Trading Post holds a card's goods, the Orders button shows a badge with the number of such cards. Tap **Fulfil**: the toast
   says **Order fulfilled**, the purse goes up by the price, the slot shows `New order in …`.
5. On a short good tap **Send**: the sheet closes and the delivery bar asks to confirm a trip from the building with the most of that good to
   the Trading Post.
6. Tap the Trading Post, then **Order board** in its inspector: the same sheet opens, comparing the cards with that Trading Post. Tap
   **Dismiss** on a card: the toast says **Order sent away**, the slot counts down.
7. While the caravan is in town, its two wagons (the covered wagon with the horse, the barrel cart with the goat) stand side by side on
   a free tile next to the Trading Post: they sit inside the tile, on the ground, and face the same way.
8. Tell the AI coder "order board looks right", or what looks wrong. Stop Play mode without saving the scene.

## [MANUAL] Look at the UI kit gallery (CR-0014)
The tests check that every kit piece exists, has its parts and is at least 32 units; only a person can say the pieces look right at the
new sizes. Nothing here is saved or committed.
1. Menu **CityBuilder → UI kit gallery** (say **Don't Save** to the open scene, or save it first). A new scene opens with the gallery.
2. In the **Game** view (or the **Simulator**, an iPhone XR and a 20:9 Android, both turns) the page shows: the buttons in five roles at 40
   high and the compact ones at 32 (Fulfil, Send, Dismiss, the round ×, a badge on Orders); the text styles, the ribbon, four pills; three
   cards (a normal one with two goods rows, one short in red, and compact buttons; a gold one with a progress bar; a locked one); a
   stepper in a box; the empty state; an action bar; a dialog over a shade; a wood panel; a timer; over the map, a dark pill with the
   four status dots, a gold bar and three toasts. It scrolls up and down.
3. Every word fits its button; the × sits in the middle of its circle; two buttons side by side never touch; a 32 button is still easy to
   hit with a thumb on a phone.
4. Tell the AI coder "kit gallery looks right", or what looks wrong. Close the scene without saving.
5. Every screen is now built from the kit (CR-0014-T2). Press **Play** in the **Bootstrap** scene and, in the **Simulator** (an iPhone XR
   and a 20:9 Android, both turns), look at each:
   - the HUD: every chip's picture the same size (40), the research's gold bar under its name only while a research runs, the
     connection a dark pill with a green, gold or red dot;
   - the placement, road and trip bars: Cancel (cream) first, the main action last, the trip's choices compact;
   - re-energize, welcome back, the connection blocker and the fatal error: one dialog look, the ribbon title over the card's edge;
     the connection banner a parchment with a red edge;
   - the inspector: its 32 stepper buttons, the timer bar while a building is built, upgraded or runs a batch;
   - the order board: the cards' colours (the caravan gold, an empty slot locked), the goods rows with their icons, Fulfil and
     Dismiss compact with a picture, the count badge on Orders;
   - Build (the cards, their 72 pictures), Research (its cards and gold bar), the Chronicle (its goal cards, the tracker's count) and
     the route editor (its 32 buttons);
   - a toast (send a courier).
   Tell the AI coder "screens look right", or which screen looks wrong and how.
