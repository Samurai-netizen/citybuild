# BATCH-02 — Complete Era I Audio Pack (ChatGPT Import Specification)

- **Game:** Погост / Pogost — a cozy, sunlit medieval Northern Rus mobile city builder (Era I: timber, thatch, plaster, river crossing, wooden craft, horse-drawn caravans).
- **What this file is:** a self-contained, ChatGPT-ready specification collecting all **52 audio assets** required by the game (4 music loops, 3 ambience loops, 45 sound effects). Every row comes from `docs/assets/requests/AR-M1-08.md` and matches `SoundMap.cs` one-to-one. Statuses remain tracked in `AR-M1-08.md`.
- **Style source:** `docs/assets/STYLE.md` → Audio.
- **Written:** 2026-12-19 · **Source request:** `docs/assets/requests/AR-M1-08.md` · **Total files:** 52 (51 `must`, 1 `nice`).

---

## 1. Instructions for ChatGPT (How to Use This File)

You are acting as a **Lead Game Audio Designer & Sound Generator** creating the complete Era I audio pack for **Погост / Pogost**.

1. **Read Section 2 (Global Sonic Identity) and Section 3 (Technical Specs) first.** Every file you generate must follow those aesthetic and technical rules without exception.
2. **Work in batches by category (Sections A through I)** unless the user asks for specific IDs or all 52 files at once.
3. **Use the exact filename** listed in each entry (lowercase `snake_case`, exact extension `.ogg` or `.wav`, no prefixes, version suffixes, or spaces — e.g. `sfx_ui_tap.wav`, never `sfx_ui_tap_v2.wav` or `UI Tap.wav`).
4. **Match every technical parameter:** sample rate (`44100 Hz`), bit depth (`16-bit PCM` for WAV), channels (`mono` vs `stereo`), duration window, loudness target (`LUFS` / `dBFS`), **zero leading silence** on every SFX, and **click-free seamless loop points** on every music and ambience track.
5. **Preserve family cohesion and pair contrast** (Section 5). All 45 SFX should feel recorded in the same sunny wooden riverside town; opposing pairs (open/close, ok/bad, assign/remove, coin gain/spend) must sound clearly related yet immediately distinguishable even on small phone speakers.
6. **If you are generating audio files directly** (e.g., via Python synthesis, DSP, or connected audio tools), export them flat into a zip or folder named `BATCH-02-audio/` and verify duration, peak level, sample rate, channel count, and zero leading silence. **If you are producing prompts for an external audio AI** (ElevenLabs SFX, Suno, Udio, AudioGen, etc.), output one clean, ready-to-paste prompt per ID preserving all acoustic details, durations, loop instructions, and negative constraints below.

---

## 2. Global Sonic Identity & Style Guide

- **World & Mood:** Calm, warm, tactile, slightly playful — like a sunlit morning in a handcrafted wooden toy village beside a calm Northern Rus river. Timber, thatch, warm clay ovens, rough stone, linen sacks, brass coins, and gentle folk melody.
- **Historical & Regional Flavour:** Medieval Northern Rus blended with gentle European folk.
- **Signature Instruments (Music & Musical Stingers):**
  - **Gusli** (plucked Slavic psaltery/zither — warm, wooden, bell-like resonance)
  - **Balalaika / Domra** played softly and warmly (plucked, never frantic)
  - **Svirel** (wooden pastoral flute) and **medieval wooden recorder**
  - **Hurdy-gurdy** (gentle drone and folk melody, light and airy — never harsh)
  - **Frame drum / buben** (soft hand-tapped skin percussion, brushy and restrained)
  - **Small bronze / hand bells** (warm, sparse, wooden-mallet or soft chime — never piercing)
- **Foley & Material Palette (SFX):**
  - Natural, woody, organic, tactile materials: seasoned pine and oak taps, parchment rustle, heavy timber thuds, iron axe biting wood, hand saw rasping timber, pickaxe and chisel on stone, creaking wooden windmill gears, warm crackling clay oven, rustling wheat sheaves, clinking medieval copper/gold coins, burlap grain sacks, wooden cart wheels, gentle horse harness, small brass post horn.
- **Phone Speaker Readability:**
  - Players play on mobile phones, often at low-to-medium volume. Keep mid-range warmth clear (250 Hz – 4 kHz), avoid sub-bass rumble below 60 Hz that disappears on phone speakers, and roll off harsh, brittle high frequencies above 10–12 kHz so repeated taps never cause listener fatigue.
- **Hard Guardrails — NEVER Include:**
  - No epic cinema orchestra, brass swells, war drums, or "choirs of doom".
  - No modern synthesizers, electronic UI beeps, sci-fi bloops, laser swooshes, or modern pop/lo-fi drum beats.
  - No spoken words, intelligible speech, or language-specific voice acting (the game is played in both Russian and English using the same audio pack).
  - No dark, spooky, gloomy, aggressive, or grating sounds.
  - No copied, sampled, or imitated audio from Tap Tap Builder or any other game. Everything must be 100% original.

---

## 3. Technical Specifications & Budgets

| Category | Count | Format | Sample Rate | Channels | Loudness / Peak | Duration | Looping & Trimming |
|---|---|---|---|---|---|---|---|
| **Music** (`music_*`) | 4 | OGG Vorbis (quality ~5–6 / ~160–192 kbps) | 44.1 kHz | Stereo | ~−18 LUFS integrated, true peak ≤ −1.0 dBTP | 2:00 – 3:00 (120–180 s) | **Seamless loop** (end wraps cleanly to start with no click, no silence gap, matching reverb tail) |
| **Ambience** (`amb_*`) | 3 | OGG Vorbis (quality ~4–5 / ~128–160 kbps) | 44.1 kHz | Stereo | ~−24 LUFS integrated, true peak ≤ −3.0 dBTP | 30 – 60 s | **Seamless loop** (even density, no loud one-off spikes that give away the loop point) |
| **UI SFX** (`sfx_ui_*`, `sfx_place_*`) | 8 | WAV, 16-bit PCM | 44.1 kHz | **Mono** | Peak −3.0 dBFS, soft perceived loudness | 0.05 – 0.40 s | **One-shot**, 0 ms leading silence, clean natural fade-out (no click at tail) |
| **World / Action SFX** | 26 | WAV, 16-bit PCM | 44.1 kHz | **Mono** | Peak −3.0 dBFS | 0.20 – 1.50 s | **One-shot**, 0 ms leading silence, clean fade-out |
| **Moment / Celebration SFX** | 11 | WAV, 16-bit PCM | 44.1 kHz | **Stereo** | Peak −3.0 dBFS | 1.00 – 3.00 s | **One-shot**, 0 ms leading silence, warm musical tail fading cleanly to silence |

### Memory & Disk Budgets
- **Total disk size (all 52 files combined):** ≤ 25 MB (aim for ~12–18 MB total so there is comfortable headroom).
- **Decompressed SFX RAM budget (all 45 WAV files combined):** ≤ 16 MB (at 44.1 kHz 16-bit mono = 88.2 KB/s, stereo = 176.4 KB/s; keeping SFX inside the target durations above puts all 45 WAVs at ~4–6 MB total — well inside budget).
- **Streaming:** `music_*` and `amb_*` stream from disk; all `sfx_*` load into memory.

---

## 4. Complete Sound Catalog (All 52 Files)

### A. Music Loops (4 files · `.ogg` · Stereo · 44.1 kHz · ~−18 LUFS)

Music sits gently underneath gameplay and SFX — low dynamic range, warm mid-tempo phrasing, no sudden loud crescendos, and seamless looping at the file boundary.

#### 1. `music_day.ogg` (`must`)
- **Spec:** OGG Vorbis, 44.1 kHz, Stereo, ~−18 LUFS, peaks ≤ −1 dBTP, **140–170 s** seamless loop.
- **When it plays:** Primary daytime background music (local time 06:00–17:59). Loops continuously across menus without restarting.
- **Thorough Sonic Description:** A cheerful, sunlit, unhurried medieval Northern Rus folk theme in a bright pastoral mode (e.g., G major or D Mixolydian), around 92–100 BPM in gentle 3/4 or 4/4 sway. Lead melody alternates between a warm wooden **svirel** (pastoral wooden flute) and plucked **gusli** arpeggios, supported by soft rhythmic strumming on a warm **balalaika** and an occasional muted **frame drum** pulse on downbeats. Arrangement breathes with open spaces so building SFX and UI wood taps cut through effortlessly. Mood: industrious, cozy, optimistic morning in a timber river town. Seamless musical resolution back into bar 1.

#### 2. `music_day_b.ogg` (`nice`)
- **Spec:** OGG Vorbis, 44.1 kHz, Stereo, ~−18 LUFS, peaks ≤ −1 dBTP, **140–170 s** seamless loop.
- **When it plays:** Alternate daytime theme for variety during long play sessions (06:00–17:59).
- **Thorough Sonic Description:** A companion daytime folk piece in a closely related warm key (e.g., D major or A Dorian-bright), ~96–104 BPM, subtly livelier and more rustic than `music_day`. Features a soft, airy **hurdy-gurdy** drone and folk melody trading phrases with a woody **medieval recorder** and light **gusli** chords, with gentle wooden-block or soft hand-drum rhythmic accents. Feels like midday trade and bustling craft stalls — still calm, warm, and never frantic or loud. Loops seamlessly without abrupt cadence stops.

#### 3. `music_evening.ogg` (`must`)
- **Spec:** OGG Vorbis, 44.1 kHz, Stereo, ~−18 LUFS, peaks ≤ −1 dBTP, **130–160 s** seamless loop.
- **When it plays:** Evening background music (local time 18:00–20:59) as warm amber light settles over the town.
- **Thorough Sonic Description:** A slower, golden-hour folk theme (~72–80 BPM) in a warm, nostalgic major/relative-minor blend (e.g., E Dorian or G major leaning wistful). Built around slow, resonant **gusli** rolling chords and a breathy, lyrical **wooden flute (svirel)** playing long, comforting phrases, with a very subtle warm plucked bass accompaniment and zero heavy percussion. Evokes lanterns lighting up, chimneys smoking softly, and workers walking home after a good day's craft. Smooth, understated, seamlessly looping.

#### 4. `music_night.ogg` (`must`)
- **Spec:** OGG Vorbis, 44.1 kHz, Stereo, ~−18 LUFS, peaks ≤ −1 dBTP, **120–150 s** seamless loop.
- **When it plays:** Nighttime background music (local time 21:00–05:59) when the village sleeps under soft blue moonlight.
- **Thorough Sonic Description:** A quiet, spacious, lullaby-like nocturnal piece (~58–66 BPM) with very sparse instrumentation: delicate plucked **gusli** harmonics, soft distant **small bronze bells** ringing gently every few bars with warm decay, and occasional whispered **low wooden flute** notes. Plenty of gentle silence between phrases so night ambience (`amb_night`) shines through. Peaceful, safe, and warm — never eerie, tense, or sad. Seamless loop with natural decay carried across the loop seam.

---

### B. Ambience Loops (3 files · `.ogg` · Stereo · 44.1 kHz · ~−24 LUFS)

Ambience plays beneath music at low volume (`0.65×` music volume). Keep the texture steady and organic with no jarring sudden spikes that reveal the loop boundary.

#### 5. `amb_day.ogg` (`must`)
- **Spec:** OGG Vorbis, 44.1 kHz, Stereo, ~−24 LUFS, peaks ≤ −3 dBTP, **45–60 s** seamless loop.
- **When it plays:** Continuous background ambience during Day and Evening (06:00–20:59).
- **Thorough Sonic Description:** Sunny northern countryside village atmosphere: light morning songbirds (finches, swallows, gentle distant cuckoo/sparrows spread naturally in stereo), a soft warm breeze rustling birch and pine leaves, and very faint, cozy distant village life (soft muffled wooden activity and a barely audible distant rooster or wooden cart creak, never any intelligible voices). Airy, relaxing, and non-repetitive across the seamless loop.

#### 6. `amb_night.ogg` (`must`)
- **Spec:** OGG Vorbis, 44.1 kHz, Stereo, ~−24 LUFS, peaks ≤ −3 dBTP, **45–60 s** seamless loop.
- **When it plays:** Continuous background ambience during Night (21:00–05:59).
- **Thorough Sonic Description:** Peaceful summer-night meadow and timber village ambience: steady gentle chorus of warm field crickets in stereo, a soft cool night breeze brushing through trees, and one or two very soft, distant tawny owl hoots tucked gently into the mix so they never startle or feel repetitive on loop. Calm, safe, cozy night air.

#### 7. `amb_river.ogg` (`must`)
- **Spec:** OGG Vorbis, 44.1 kHz, Stereo, ~−24 LUFS, peaks ≤ −3 dBTP, **30–45 s** seamless loop.
- **When it plays:** Layered on top of `amb_day` or `amb_night` whenever the player pans the camera near the river crossing.
- **Thorough Sonic Description:** A gentle, unhurried lowland river flowing past grassy banks and wooden bridge pilings: soft lapping water ripples, mild babbling eddies, and smooth watery murmur without harsh white-noise hiss or roaring waterfall intensity. Cleanly filtered so it blends seamlessly with `amb_day` and `amb_night` without muddying the music.

---

### C. UI & Menus (6 files · `.wav` · Mono · 16-bit · 44.1 kHz · Peak −3 dBFS)

Heard hundreds of times per session. Every UI sound must be **ultra-clean, short, tactile, wooden/parchment-based, never piercing, and zero leading silence**.

#### 8. `sfx_ui_tap.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.06–0.12 s**.
- **When it plays:** Every standard button press, card tap, or city rename confirm (`UiAudioAction.Tap`, `CommandKind.RenameCity`).
- **Thorough Sonic Description:** A crisp, warm, friendly tap of a fingertip or small wooden peg against a smooth, hollow seasoned-pine block. Clean rounded transient (no harsh plastic click), warm woody mid-body around 600–900 Hz, ultra-tight natural decay. Satisfying and effortless to hear 200 times without annoyance.

#### 9. `sfx_ui_open.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.18–0.30 s**.
- **When it plays:** Opening a modal sheet, Build menu, Research tree, Chronicle, Order board, or Building Inspector (`UiAudioAction.OpenMenu`).
- **Thorough Sonic Description:** A soft, welcoming parchment scroll unfurling paired with a gentle hollow wooden latch lift — light upward pitch contour, airy paper-brush friction with a warm wooden undertone. Communicates "opening a ledger or craft panel" warmly and quickly.

#### 10. `sfx_ui_close.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.14–0.24 s**.
- **When it plays:** Closing any menu, dialog, or inspector (`UiAudioAction.CloseMenu`).
- **Thorough Sonic Description:** Clear inverse partner to `sfx_ui_open`: a soft parchment fold/tuck ending in a gentle, slightly lower-pitched muted wooden settle tap. Subtle downward pitch contour that feels calm, tidy, and final without slamming.

#### 11. `sfx_ui_tab.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.08–0.16 s**.
- **When it plays:** Switching tabs inside a menu (e.g., Buildings ↔ Decorations, Research branches) (`UiAudioAction.SwitchTab`).
- **Thorough Sonic Description:** A light, brisk paper page-flip / wooden bookmark slide — slightly brighter and lighter than `sfx_ui_tap`, with a quick crisp parchment flick and tiny woody tick. Distinct from `sfx_ui_tap` so tab changes feel like turning a book page.

#### 12. `sfx_ui_error.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.20–0.35 s**.
- **When it plays:** Refused UI action, insufficient funds/goods, or rejected server command (`UiAudioAction.Error`, `AudioEventKind.CommandError`).
- **Thorough Sonic Description:** A gentle, unmistakable wooden "nope" — two quick muted low-pitched hollow wood knocks descending slightly in pitch ("tok-tuk", about a minor third apart), dry and soft. Never a harsh electronic buzzer or alarm; friendly yet unmistakably communicates refusal.

#### 13. `sfx_ui_toggle.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.08–0.15 s**.
- **When it plays:** Flipping a settings switch, pausing/resuming a building, or saving a courier route (`UiAudioAction.Toggle`, `CommandKind.SetPaused`, `CommandKind.SetRoute`).
- **Thorough Sonic Description:** A crisp, tactile mechanical wooden peg or bead sliding/snapping neatly into a notch (like a wooden abacus bead or small wooden latch click). Slightly snappier and more mechanical than `sfx_ui_tap`, with a tiny two-part wood-on-wood settle.

---

### D. Building, Placement, Roads & Ownership (9 files · `.wav` · 16-bit · 44.1 kHz · Peak −3 dBFS)

Tactile wooden-block construction sounds that make placing, building, upgrading, moving, and reshaping the town feel chunky and grounded.

#### 14. `sfx_place_ok.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.12–0.22 s**.
- **When it plays:** Tapping or dragging onto a valid map tile during placement (`UiAudioAction.PlaceOk`).
- **Thorough Sonic Description:** A cheerful, solid wooden toy-block snap onto a wooden board — warm low-mid thump topped with a pleasant slightly bright wooden click. Communicates "yes, this tile fits nicely!" immediately.

#### 15. `sfx_place_bad.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.14–0.24 s**.
- **When it plays:** Hovering or tapping an invalid tile (occupied, wrong terrain, mist, water) (`UiAudioAction.PlaceBad`).
- **Thorough Sonic Description:** A dull, dampened low wooden bump/thud (like setting a wooden block down awkwardly on soft mud or knocking against a fence post), lower and flatter than `sfx_place_ok` with no bright click. Shorter and more physical than `sfx_ui_error`.

#### 16. `sfx_build_start.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.45–0.75 s**.
- **When it plays:** Confirming a new building placement or starting a building upgrade (`AudioEventKind.BuildStarted`, `CommandKind.PlaceBuilding`, `CommandKind.UpgradeBuilding`).
- **Thorough Sonic Description:** Energetic, grounded construction kickoff: a solid heavy timber beam settling into dirt followed immediately by two crisp rhythmic wooden mallet/hammer blows ("thump — tap-tap!"). Warm, sturdy, encouraging — signals builders are getting to work.

#### 17. `sfx_build_done.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, **Stereo**, 44.1 kHz, peak −3 dBFS, **1.10–1.70 s**.
- **When it plays:** A new level-1 building finishes construction (`AudioEventKind.BuildingCompleted`).
- **Thorough Sonic Description:** A gratifying construction completion moment: one final decisive wooden hammer strike followed immediately by a warm, bright ascending 3-note **gusli** chord arpeggio (major triad, e.g., G–B–D) with a soft shimmer of a tiny hand bell on the top note. Celebratory and cozy without overstaying its welcome.

#### 18. `sfx_upgrade_done.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, **Stereo**, 44.1 kHz, peak −3 dBFS, **1.40–2.10 s**.
- **When it plays:** An existing building finishes upgrading to Level 2 or Level 3 (`AudioEventKind.UpgradeCompleted`).
- **Thorough Sonic Description:** Grander and prouder sibling to `sfx_build_done`: a firm stone-and-timber final tap leading into a rich ascending 4-note **gusli + soft svirel flute** flourish (rising a full octave, e.g., G–B–D–G) with a warm gentle bronze bell ring. Clearly feels one tier more impressive than `sfx_build_done`.

#### 19. `sfx_demolish.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.55–0.90 s**.
- **When it plays:** Demolishing a building or removing road tiles (`AudioEventKind.BuildingDemolished`, `CommandKind.DemolishBuilding`, `CommandKind.RemoveRoads`).
- **Thorough Sonic Description:** A tidy, woody takedown rather than a violent explosion: dry timber planks clattering loosely together with a soft crumbly puff of dust/gravel settling down. Short, controlled, slightly humorous "toy wooden blocks tumbling neatly" feel — never harsh or alarming.

#### 20. `sfx_move.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.25–0.45 s**.
- **When it plays:** Moving a finished building to a new tile or putting away a decoration (`AudioEventKind.BuildingMoved`, `CommandKind.MoveBuilding`, `CommandKind.PutAwayDecoration`).
- **Thorough Sonic Description:** A smooth, tactile wooden lift-and-settle: a very brief airy whoosh/slide followed by a crisp, solid wooden block landing snugly on a table ("fwoop-thock"). Clean, playful, and light.

#### 21. `sfx_road_place.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.22–0.40 s**.
- **When it plays:** Confirming placement or upgrade of dirt paths or log roads (`AudioEventKind.RoadPlaced`, `CommandKind.PlaceRoads`, `CommandKind.UpgradeRoads`).
- **Thorough Sonic Description:** A grounded earthen pat combined with round wooden logs rolling/tamping firmly into packed dirt — crisp gravel/earth crunch + two quick light wooden-log thuds. Feels satisfying when laying down a strip of village road.

#### 22. `sfx_bridge_place.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.50–0.85 s**.
- **When it plays:** Placing a wooden log bridge across the river (`AudioEventKind.BridgePlaced`).
- **Thorough Sonic Description:** Heavy timber trestles dropping into shallow water with a gentle, refreshing splash, immediately followed by sturdy log planks locking across the span ("splash-thud-clack!"). Distinctly watery + woody so crossing the river feels special.

---

### E. Workers & Couriers (5 files · `.wav` · Mono · 16-bit · 44.1 kHz · Peak −3 dBFS)

Heard frequently during staffing and check-ins. Friendly, rhythmic, human-scale foley (no spoken words).

#### 23. `sfx_worker_assign.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.14–0.24 s**.
- **When it plays:** Incrementing workers on a building via the `+` stepper (`AudioEventKind.WorkerAssigned`, `CommandKind.AssignWorkers`).
- **Thorough Sonic Description:** Upbeat, tactile confirmation: two brisk, light boot-steps on wood or a quick ascending two-note wooden marimba/gusli pop ("di-ding!" subtle and woody, pitched gently upward). Fast and pleasant even when tapped 3–5 times rapidly in a row.

#### 24. `sfx_worker_remove.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.14–0.24 s**.
- **When it plays:** Decrementing workers on a building via the `−` stepper (`AudioEventKind.WorkerRemoved`).
- **Thorough Sonic Description:** Clear downward partner to `sfx_worker_assign`: a soft, warm two-note descending wooden pop / light unlatch ("du-dum") slightly mellower and lower in pitch. Communicates stepping down cleanly without feeling like an error.

#### 25. `sfx_courier_go.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.30–0.50 s**.
- **When it plays:** Dispatching a manual delivery trip or courier departure (`AudioEventKind.CourierDispatched`, `CommandKind.StartTrip`).
- **Thorough Sonic Description:** A cheerful little satchel strap cinch / leather buckle snap paired with three brisk, rhythmic light footsteps setting off down a dirt path (or a tiny friendly 2-note wooden whistle/pipe chirp). Energetic, nimble, ready to run errands.

#### 26. `sfx_courier_rest.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.40–0.65 s**.
- **When it plays:** A courier runs out of stamina and stops to rest at the Courier Station (`AudioEventKind.CourierRested`).
- **Thorough Sonic Description:** A gentle, good-natured "time for a break" cue: a heavy cloth satchel being set down softly on a wooden bench with a muted soft sigh-like downward wooden flute bend (gentle 2-note descending interval, sleepy and cozy — never punishing or sad).

#### 27. `sfx_courier_wake.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.45–0.75 s**.
- **When it plays:** Player taps **Re-energize couriers** (from Welcome Back or Courier Station) (`AudioEventKind.CourierWoke`, `CommandKind.ReenergizeCouriers`).
- **Thorough Sonic Description:** Bright, refreshing wake-up call: a friendly, short 2-note brass/wooden post-horn or upbeat **svirel** call rising in a cheerful fourth/fifth, accompanied by a crisp leather satchel pickup. Feels like morning coffee for the town's couriers — energetic and rewarding.

---

### F. Producer Building Work Cycles (7 files · `.wav` · Mono · 16-bit · 44.1 kHz · Peak −3 dBFS)

Played softly when an active producer completes a production cycle near the camera (within 6.5 tiles, rate-limited by a 2 s cooldown). Must sound **organic, cozy, slightly distant/warm, never loud or grating**.

#### 28. `sfx_axe_chop.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.35–0.60 s**.
- **When it plays:** Woodcutter's Hut (`woodcutter`) finishes cutting logs near the camera.
- **Thorough Sonic Description:** Two crisp, resonant iron-axe bites into solid pine timber ("thwack — thwack") with a tiny crisp wood-chip crack. Warm woody resonance, slightly soft distance feel so it blends into village life.

#### 29. `sfx_saw.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.55–0.90 s**.
- **When it plays:** Sawmill (`sawmill`) finishes sawing logs into planks near the camera.
- **Thorough Sonic Description:** Two smooth rhythmic push-pull strokes of a medieval frame hand-saw slicing through dry pine timber ("shhhk-shhk"), ending with a soft wooden plank drop. Warm woody rasp — filter out harsh metallic screech above 6 kHz.

#### 30. `sfx_quarry_hit.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.40–0.65 s**.
- **When it plays:** Quarry (`quarry`) finishes extracting raw stone near the camera.
- **Thorough Sonic Description:** One sturdy iron pickaxe strike hitting heavy rough bedrock ("clink-thud") followed by a brief tumble of 2–3 small gravel pebbles settling. Heavier, deeper, and rockier than `sfx_stone_chisel`.

#### 31. `sfx_stone_chisel.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.35–0.60 s**.
- **When it plays:** Stonemason (`stonemason`) finishes dressing cut stone near the camera.
- **Thorough Sonic Description:** Three quick, delicate, craftsman-like taps of a wooden mallet striking a steel chisel against smooth limestone ("tik-tik-tak"). Lighter, higher-pitched, and more precise than `sfx_quarry_hit` so the two stone buildings sound unmistakably different.

#### 32. `sfx_farm_rustle.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.45–0.80 s**.
- **When it plays:** Farm (`farm`) finishes harvesting grain near the camera.
- **Thorough Sonic Description:** A crisp, sunny sweep of a hand sickle slicing through golden dry wheat stalks followed by a warm papery sheaf rustle ("shwish-rustle"). Organic, breezy, golden harvest texture.

#### 33. `sfx_windmill_creak.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.65–1.10 s**.
- **When it plays:** Windmill (`windmill`) finishes milling flour near the camera.
- **Thorough Sonic Description:** A soft, rhythmic swoop of cloth windmill sails catching a breeze paired with a gentle, cozy low wooden gear/axle creak and brief soft millstone rumble. Warm and picturesque — never a scary haunted-house door squeak.

#### 34. `sfx_bakery_oven.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.55–0.90 s**.
- **When it plays:** Bakery (`bakery`) finishes baking bread near the camera.
- **Thorough Sonic Description:** Cozy clay-oven warmth: a brief soft hearth wood crackle and gentle warm puff of oven air as a wooden baker's peel slides out with a soft hollow wooden tap ("crackle-fwoosh-tap"). Inviting and homey.

---

### G. Economy & Goods (3 files · `.wav` · Mono · 16-bit · 44.1 kHz · Peak −3 dBFS)

Core economic feedback heard constantly during trade, purchases, and deliveries.

#### 35. `sfx_coin_gain.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.25–0.45 s**.
- **When it plays:** Player's purse increases (Trading Post coin production, goal rewards, order payouts, demolish refunds) (`AudioEventKind.CoinGained`).
- **Thorough Sonic Description:** A bright, warm, joyful clink of 2–3 heavy medieval gold/brass coins dropping into a leather purse, pitched slightly upward with a sparkling metallic chime ring that decays cleanly without harsh tinny hiss. Instant dopamine without being loud or slot-machine gaudy.

#### 36. `sfx_coin_spend.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.22–0.38 s**.
- **When it plays:** Player spends coins (building, upgrading, laying roads, starting research, buying shop decorations) (`AudioEventKind.CoinSpent`).
- **Thorough Sonic Description:** Warm, grounded contrast to `sfx_coin_gain`: a soft leather coin pouch rustle as coins slide out onto a wooden counter with a slightly lower, drier metallic-wood clink. Clearly communicates "paying out" while remaining pleasant.

#### 37. `sfx_goods_drop.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.22–0.38 s**.
- **When it plays:** A courier or trip worker delivers goods into a building store or construction project (`AudioEventKind.GoodsDelivered`).
- **Thorough Sonic Description:** A soft, weighty burlap sack or small wooden crate thumping gently onto a wooden warehouse floor ("thump-rustle"). Solid, cozy, tactile — works equally well for logs, stone, flour, and bread deliveries.

---

### H. Research (3 files · `.wav` · 16-bit · 44.1 kHz · Peak −3 dBFS)

Scholarly Scriptorium atmosphere: quill, parchment, wax, and thoughtful folk harmony.

#### 38. `sfx_research_start.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.45–0.75 s**.
- **When it plays:** Player finances and starts a research node at the Scriptorium (`AudioEventKind.ResearchStarted`, `CommandKind.StartResearch`).
- **Thorough Sonic Description:** A brisk goose-quill scratch across thick parchment followed by a thoughtful, rising 2-note **gusli** pluck (an open fifth, e.g., D–A). Evokes a medieval scribe opening a fresh manuscript to begin a new invention.

#### 39. `sfx_research_done.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, **Stereo**, 44.1 kHz, peak −3 dBFS, **1.50–2.30 s**.
- **When it plays:** A research node completes (`AudioEventKind.ResearchCompleted`).
- **Thorough Sonic Description:** An illuminating "eureka!" folk stinger: a soft parchment flourish leading into a radiant ascending **gusli + small bronze bell** chordal cascade (e.g., D–F#–A–D–E–F# warm medieval Lydian/major sparkle) with a gentle **svirel** sustain at the peak. Distinctly scholarly, bright, and inspiring — more magical and sparkling than `sfx_build_done`.

#### 40. `sfx_research_cancel.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.35–0.55 s**.
- **When it plays:** Player cancels active research for a partial coin refund (`AudioEventKind.ResearchCancelled`, `CommandKind.CancelResearch`).
- **Thorough Sonic Description:** A heavy bound manuscript closing softly with a muted parchment thump, paired with a gentle descending 2-note plucked **gusli** cadence. Tidy and calm, never harsh.

---

### I. Chronicle, Goals, Orders, Land, Decorations & Celebrations (12 files · `.wav` · 16-bit · 44.1 kHz · Peak −3 dBFS)

The emotional highlights of Era I progression: merchant deals, arriving caravans, opening new land across the river, Chronicle chapters, and earning the **Town Charter**.

#### 41. `sfx_goal_done.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, **Stereo**, 44.1 kHz, peak −3 dBFS, **1.00–1.50 s**.
- **When it plays:** A Chronicle goal reaches 100% and becomes ready to claim (`AudioEventKind.GoalCompleted`).
- **Thorough Sonic Description:** A warm, clear, inviting completion chime: a soft wax-seal press or quill tick followed by a sweet ascending 3-note **bronze bell + gusli** motif (e.g., G–A–D) that rings cleanly and invites the player to tap Claim. Bright, modest, and pleasant.

#### 42. `sfx_reward_claim.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, **Stereo**, 44.1 kHz, peak −3 dBFS, **1.10–1.70 s**.
- **When it plays:** Player taps **Claim** on a finished Chronicle goal to collect coins or a decoration (`AudioEventKind.RewardClaimed`, `CommandKind.ClaimGoalReward`).
- **Thorough Sonic Description:** A rich, rewarding burst: a bright cluster of golden coins cascading lightly into the purse layered with a cheerful, sparkling upward **gusli** glissando and a crisp soft bell sparkle on top. Feels immediately generous and celebratory.

#### 43. `sfx_chapter_open.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, **Stereo**, 44.1 kHz, peak −3 dBFS, **1.40–2.10 s**.
- **When it plays:** A new chapter of the Chronicle unlocks and opens (`AudioEventKind.ChapterOpened`).
- **Thorough Sonic Description:** Turning to a grand new illuminated chapter in the town Chronicle: a lush, slow heavy parchment page turn accompanied by a warm, hopeful **svirel flute and gusli** introductory phrase rising gently into an open major chord. Feels like the dawn of a new adventure.

#### 44. `sfx_chapter_done.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, **Stereo**, 44.1 kHz, peak −3 dBFS, **1.90–2.60 s**.
- **When it plays:** All goals of a Chronicle chapter are finished (`AudioEventKind.ChapterCompleted`).
- **Thorough Sonic Description:** A joyous village milestone fanfare: a crisp frame-drum double-tap launching a sunny, triumphant medieval folk cadence played by **gusli, svirel flute, balalaika**, and warm celebratory **hand bells**, resolving strongly on a rich tonic chord. Bigger and fuller than `sfx_goal_done` and `sfx_upgrade_done`, yet one step below `sfx_charter_fanfare`.

#### 45. `sfx_order_new.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.35–0.55 s**.
- **When it plays:** A new merchant order refills on the Trading Post order board (`AudioEventKind.OrderAppeared`).
- **Thorough Sonic Description:** A crisp parchment notice being pinned onto a wooden notice board ("rustle-thock") paired with a subtle, friendly single light shopkeeper's brass bell ping. Immediately tells the player "a merchant just posted a request".

#### 46. `sfx_order_done.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, **Stereo**, 44.1 kHz, peak −3 dBFS, **1.00–1.50 s**.
- **When it plays:** Player fulfils a merchant order or caravan order (`AudioEventKind.OrderFulfilled`, `CommandKind.FulfilOrder`).
- **Thorough Sonic Description:** A crisp, satisfying trade deal sealed: a sturdy wooden wax-stamp thump on parchment followed immediately by a generous, bright clink of gold coins and a cheerful 2-note **balalaika/gusli** pluck. Feels mercantile, brisk, and gratifying.

#### 47. `sfx_order_dismiss.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.25–0.45 s**.
- **When it plays:** Player dismisses a merchant order or cancels a courier delivery line (`AudioEventKind.OrderDismissed`, `CommandKind.DismissOrder`, `CommandKind.CancelDelivery`).
- **Thorough Sonic Description:** A quick, light crumple or whisk of a paper slip being swept neatly off a wooden board ("fwoosh-crinkle"). Clean, neutral, and brisk — never punishing.

#### 48. `sfx_caravan_arrive.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, **Stereo**, 44.1 kHz, peak −3 dBFS, **1.50–2.30 s**.
- **When it plays:** The daily river merchant caravan arrives in town (`AudioEventKind.CaravanArrived`).
- **Thorough Sonic Description:** Unmistakable traveling-trader arrival: gentle wooden wagon wheels creaking to a halt over dirt, a jingle of small horse-harness brass bells, and a lively, welcoming 3-note folk **balalaika / gusli** trading flourish (Sadko the River Trader's signature arrival!). Exciting, cozy, and full of character.

#### 49. `sfx_land_open.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, **Stereo**, 44.1 kHz, peak −3 dBFS, **1.60–2.40 s**.
- **When it plays:** Mist clears from Area B (rim) or Area C (east bank) after `land_survey` or `open_fields` finishes (`AudioEventKind.LandOpened`).
- **Thorough Sonic Description:** Expansive, airy sense of discovery: a soft sweeping breeze parting the mist (gentle airy swell, never harsh wind noise) blossoming into an open, soaring **svirel flute + wide gusli** harmonic chord with faint distant birdsong shimmer. Makes the newly unveiled green fields feel fresh and wide open.

#### 50. `sfx_deco_place.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.30–0.55 s**.
- **When it plays:** Placing a decoration (Well, Flower Bed, Banner, Fountain, Duke's Statue, etc.) (`AudioEventKind.DecorationPlaced`, `CommandKind.PlaceDecoration`).
- **Thorough Sonic Description:** A charming, playful placement sound: a soft wooden/stone settle pop topped with a tiny, delicate sparkling 2-note **gusli** ornament/twinkle. Lighter and prettier than `sfx_build_start`, celebrating beautifying the village.

#### 51. `sfx_charter_fanfare.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, **Stereo**, 44.1 kHz, peak −3 dBFS, **2.40–3.00 s**.
- **When it plays:** The climax of Era I — completing the `town_charter` research and becoming a Free Town (`AudioEventKind.CharterEarned`).
- **Thorough Sonic Description:** The proudest, grandest moment of the entire Era I audio pack (still 100% medieval folk, never Hollywood cinema): opens with a crisp ceremonial **frame drum** roll and a clear, noble medieval **brass/wooden herald horn** call answered by a full joyful ensemble of **gusli, svirel flute, hurdy-gurdy harmony, and resonant town bronze bells** resolving into a radiant, ringing major chord. Triumphant, heartwarming, and deeply memorable.

#### 52. `sfx_notify.wav` (`must`)
- **Spec:** WAV, 16-bit PCM, Mono, 44.1 kHz, peak −3 dBFS, **0.25–0.45 s**.
- **When it plays:** General informational toast or notice (`AudioEventKind.Notification`).
- **Thorough Sonic Description:** A single, soft, polite tap on a small warm wooden chime or gentle hand bell with a subtle **gusli** overtone — immediately catches attention without interrupting or startling the player. Clearly quieter and simpler than `sfx_goal_done`.

---

## 5. Cohesion & Pair Contrast Rules (Quality Check)

Before finalizing, compare these pairs and ladders side-by-side to ensure they feel like one cohesive world and are never confused on phone speakers:

1. **Celebration Escalation Ladder** (each step clearly bigger and longer than the previous):
   `sfx_notify` (0.3 s) → `sfx_goal_done` (1.2 s) → `sfx_build_done` (1.4 s) → `sfx_upgrade_done` (1.7 s) → `sfx_research_done` (1.9 s) → `sfx_chapter_done` (2.3 s) → `sfx_charter_fanfare` (2.8 s).
2. **Opposing UI & Action Pairs** (same material family, opposite pitch/energy contour):
   - `sfx_ui_open` (upward parchment + latch) vs `sfx_ui_close` (downward fold + settle)
   - `sfx_place_ok` (warm snappy wood block) vs `sfx_place_bad` (dull low muffled bump)
   - `sfx_worker_assign` (bright ascending wood pop) vs `sfx_worker_remove` (mellow descending wood pop)
   - `sfx_coin_gain` (bright upward coins into purse) vs `sfx_coin_spend` (drier lower coins paid out)
   - `sfx_courier_rest` (soft sleepy satchel drop) vs `sfx_courier_wake` (bright lively wake-up call)
   - `sfx_research_start` (quill + rising fifth) vs `sfx_research_cancel` (book close + falling cadence)
3. **Sibling Producer Pairs** (must stay distinct in timbre):
   - `sfx_axe_chop` (sharp percussive wood chops) vs `sfx_saw` (rhythmic back-and-forth wood rasp)
   - `sfx_quarry_hit` (heavy deep pickaxe + gravel) vs `sfx_stone_chisel` (light rapid mallet-on-chisel taps)
   - `sfx_road_place` (earth + log tamping) vs `sfx_bridge_place` (water splash + heavy timber)
4. **Key Center Cohesion:** Keep all tonal/musical stingers (`sfx_build_done`, `sfx_upgrade_done`, `sfx_research_done`, `sfx_goal_done`, `sfx_reward_claim`, `sfx_chapter_open`, `sfx_chapter_done`, `sfx_caravan_arrive`, `sfx_land_open`, `sfx_charter_fanfare`) in **G major / D major** so they never clash harshly when playing over `music_day`, `music_day_b`, `music_evening`, or `music_night`.

---

## 6. How to Deliver Back Into the Game

1. Place all 52 generated files **flat in one folder**: `docs/assets/ready-assets/BATCH-02-audio/`.
2. Check every filename matches its exact ID and extension (`music_*.ogg`, `amb_*.ogg`, `sfx_*.wav` — lowercase, no extra text).
3. Include a short text note in that folder stating the tool/model used, date, and licence/terms (required for `docs/assets/LICENSES.md`).
4. Tell the AI coder **"BATCH-02 audio delivered"**. The coder will verify every file against format, channel count, loudness/memory budget, copy accepted files to `client/CityBuilder/Assets/_Project/Resources/Audio/`, and update `AR-M1-08.md` and `LICENSES.md`.

## Delivery Checklist Summary

| # | Filename | Priority | Type | Format | Channels | Target Length |
|---|---|---|---|---|---|---|
| 1 | `music_day.ogg` | must | Music | OGG 44.1 kHz | Stereo | 140–170 s loop |
| 2 | `music_day_b.ogg` | nice | Music | OGG 44.1 kHz | Stereo | 140–170 s loop |
| 3 | `music_evening.ogg` | must | Music | OGG 44.1 kHz | Stereo | 130–160 s loop |
| 4 | `music_night.ogg` | must | Music | OGG 44.1 kHz | Stereo | 120–150 s loop |
| 5 | `amb_day.ogg` | must | Ambience | OGG 44.1 kHz | Stereo | 45–60 s loop |
| 6 | `amb_night.ogg` | must | Ambience | OGG 44.1 kHz | Stereo | 45–60 s loop |
| 7 | `amb_river.ogg` | must | Ambience | OGG 44.1 kHz | Stereo | 30–45 s loop |
| 8 | `sfx_ui_tap.wav` | must | UI SFX | WAV 16-bit 44.1 kHz | Mono | 0.06–0.12 s |
| 9 | `sfx_ui_open.wav` | must | UI SFX | WAV 16-bit 44.1 kHz | Mono | 0.18–0.30 s |
| 10 | `sfx_ui_close.wav` | must | UI SFX | WAV 16-bit 44.1 kHz | Mono | 0.14–0.24 s |
| 11 | `sfx_ui_tab.wav` | must | UI SFX | WAV 16-bit 44.1 kHz | Mono | 0.08–0.16 s |
| 12 | `sfx_ui_error.wav` | must | UI SFX | WAV 16-bit 44.1 kHz | Mono | 0.20–0.35 s |
| 13 | `sfx_ui_toggle.wav` | must | UI SFX | WAV 16-bit 44.1 kHz | Mono | 0.08–0.15 s |
| 14 | `sfx_place_ok.wav` | must | UI/Map SFX | WAV 16-bit 44.1 kHz | Mono | 0.12–0.22 s |
| 15 | `sfx_place_bad.wav` | must | UI/Map SFX | WAV 16-bit 44.1 kHz | Mono | 0.14–0.24 s |
| 16 | `sfx_build_start.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.45–0.75 s |
| 17 | `sfx_build_done.wav` | must | Moment SFX | WAV 16-bit 44.1 kHz | Stereo | 1.10–1.70 s |
| 18 | `sfx_upgrade_done.wav` | must | Moment SFX | WAV 16-bit 44.1 kHz | Stereo | 1.40–2.10 s |
| 19 | `sfx_demolish.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.55–0.90 s |
| 20 | `sfx_move.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.25–0.45 s |
| 21 | `sfx_road_place.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.22–0.40 s |
| 22 | `sfx_bridge_place.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.50–0.85 s |
| 23 | `sfx_worker_assign.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.14–0.24 s |
| 24 | `sfx_worker_remove.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.14–0.24 s |
| 25 | `sfx_courier_go.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.30–0.50 s |
| 26 | `sfx_courier_rest.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.40–0.65 s |
| 27 | `sfx_courier_wake.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.45–0.75 s |
| 28 | `sfx_axe_chop.wav` | must | Producer SFX | WAV 16-bit 44.1 kHz | Mono | 0.35–0.60 s |
| 29 | `sfx_saw.wav` | must | Producer SFX | WAV 16-bit 44.1 kHz | Mono | 0.55–0.90 s |
| 30 | `sfx_quarry_hit.wav` | must | Producer SFX | WAV 16-bit 44.1 kHz | Mono | 0.40–0.65 s |
| 31 | `sfx_stone_chisel.wav` | must | Producer SFX | WAV 16-bit 44.1 kHz | Mono | 0.35–0.60 s |
| 32 | `sfx_farm_rustle.wav` | must | Producer SFX | WAV 16-bit 44.1 kHz | Mono | 0.45–0.80 s |
| 33 | `sfx_windmill_creak.wav` | must | Producer SFX | WAV 16-bit 44.1 kHz | Mono | 0.65–1.10 s |
| 34 | `sfx_bakery_oven.wav` | must | Producer SFX | WAV 16-bit 44.1 kHz | Mono | 0.55–0.90 s |
| 35 | `sfx_coin_gain.wav` | must | Economy SFX | WAV 16-bit 44.1 kHz | Mono | 0.25–0.45 s |
| 36 | `sfx_coin_spend.wav` | must | Economy SFX | WAV 16-bit 44.1 kHz | Mono | 0.22–0.38 s |
| 37 | `sfx_goods_drop.wav` | must | Economy SFX | WAV 16-bit 44.1 kHz | Mono | 0.22–0.38 s |
| 38 | `sfx_research_start.wav` | must | Research SFX | WAV 16-bit 44.1 kHz | Mono | 0.45–0.75 s |
| 39 | `sfx_research_done.wav` | must | Moment SFX | WAV 16-bit 44.1 kHz | Stereo | 1.50–2.30 s |
| 40 | `sfx_research_cancel.wav` | must | Research SFX | WAV 16-bit 44.1 kHz | Mono | 0.35–0.55 s |
| 41 | `sfx_goal_done.wav` | must | Moment SFX | WAV 16-bit 44.1 kHz | Stereo | 1.00–1.50 s |
| 42 | `sfx_reward_claim.wav` | must | Moment SFX | WAV 16-bit 44.1 kHz | Stereo | 1.10–1.70 s |
| 43 | `sfx_chapter_open.wav` | must | Moment SFX | WAV 16-bit 44.1 kHz | Stereo | 1.40–2.10 s |
| 44 | `sfx_chapter_done.wav` | must | Moment SFX | WAV 16-bit 44.1 kHz | Stereo | 1.90–2.60 s |
| 45 | `sfx_order_new.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.35–0.55 s |
| 46 | `sfx_order_done.wav` | must | Moment SFX | WAV 16-bit 44.1 kHz | Stereo | 1.00–1.50 s |
| 47 | `sfx_order_dismiss.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.25–0.45 s |
| 48 | `sfx_caravan_arrive.wav` | must | Moment SFX | WAV 16-bit 44.1 kHz | Stereo | 1.50–2.30 s |
| 49 | `sfx_land_open.wav` | must | Moment SFX | WAV 16-bit 44.1 kHz | Stereo | 1.60–2.40 s |
| 50 | `sfx_deco_place.wav` | must | World SFX | WAV 16-bit 44.1 kHz | Mono | 0.30–0.55 s |
| 51 | `sfx_charter_fanfare.wav` | must | Moment SFX | WAV 16-bit 44.1 kHz | Stereo | 2.40–3.00 s |
| 52 | `sfx_notify.wav` | must | UI/World SFX | WAV 16-bit 44.1 kHz | Mono | 0.25–0.45 s |
