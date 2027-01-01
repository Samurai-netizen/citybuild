# CR-0041 — Tutorial character guides

- **Status:** In progress
- **Type:** Feature
- **Requested by:** owner · **Date:** 2027-01-01
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal

M1-10 shows an advisor line and a broad destination for each Chapter 1 goal. A player can still reach the right menu and be left to work out which row to choose, where to place a building, or how to staff it and move goods. On phones the current tutorial pointer is hidden. Give players one concrete next action at a time, with the right advisor beside it. Let later guides and character popups reuse the same character art, dialogue view and guidance tools.

## Proposal

### Follow the next action

- A dismissible character panel shows the speaker, one short line of dialogue and an instruction that names the action. Highlight the actual control or eligible map target on phone and desktop. Keep the target tappable and the rest of the town usable. If an unrelated menu covers the target or the target is off-screen, use a text cue or highlight the next visible way to reach it.
- Reuse the Chapter 1 goal order and prioritize claimable rewards. Use the current accepted city and Chronicle snapshots for command results and completion. Use the open screen, selection and placement mode to guide navigation within a goal. A failed command keeps the relevant instruction available. Work done ahead counts, and reopening the app starts from the next eligible action in the restored town.
- Distinguish an action, a wait and a problem the player can fix. While a building or research is genuinely in progress, explain what is running and remove the action highlight. If workers or goods are missing, guide to the existing control or explanation. Keep dismissal, tutorial skip and Chapter 1 completion behavior consistent with M1-10.

| When | Follow the actual controls |
|---|---|
| First run and town name | Read or skip the premise cards, open town naming if needed, enter the name and confirm. Brother Ambrose hands off to the first Chronicle reward. |
| Cottage, Woodcutter's Hut and Scriptorium | Master Gordon points to Build, the named building card, a valid site, and the placement confirmation if shown. Explain construction while the server reports it in progress. |
| First logs | Gordon points to a finished Woodcutter's Hut, the worker control and any confirmation. Show the production status once it is staffed and explain an actual stall if present. |
| Trade Charter | Ambrose guides the player to staff the Scriptorium when needed, open Research, select Trade Charter and start it. A paused research points back to the control that can resume it. |
| First planks | Gordon guides construction and staffing of the Sawmill as needed. When logs must be moved, Wat Swiftfoot can explain the existing source, destination and send controls. |
| First coins | Agatha guides construction and staffing of the Trading Post and explains which goods its recipe needs. Wat can help when a delivery is needed. The first-coin milestone follows the existing Trading Post production goal. |
| Claims and handoff | Point to the Chronicle, the ready goal's claim button and the Chapter 1 reward when ready. Use the relevant advisor's glad pose when a milestone is ready or when its success is confirmed. Return to ordinary Chronicle play after the chapter claim. |

### Character artwork and reusable presentation

Use the owner's real-screenshot previews as visual references. Apply the character and dialogue panel over the running game's own scene. The following is the proposed pose set for the asset request. Keep each person's appearance, props, framing and lighting consistent across variants. Ask for transparent game-ready art and check readability in the actual panel on a phone. Record provenance and acceptance through the asset pipeline (`27`, OD-22).

| Character | Calm: introduction or wait | Directing: active instruction or recovery | Glad: milestone or confirmation |
|---|---|---|---|
| Master Gordon | Holds his carpenter's square at rest. | Gestures toward the work with the square. | Raises the square and grins at a finished job. |
| Agatha | Holds her coin purse at her waist. | Indicates the purse and the goods to trade. | Lifts her purse and smiles after the first sale. |
| Brother Ambrose | Holds an open book with his quill at rest. | Points the quill at an entry in the open book. | Looks up with a smile and holds the quill poised. |
| Wat Swiftfoot | Rests a hand on his satchel, horn visible. | Points out the delivery route, with the satchel in view. | Tips his cap after a delivery. |

Register each character by a stable ID with a localized speaker name and a mapping from pose IDs to artwork. A shared popup view takes a character ID, pose, and localized dialogue, with optional action text and a guidance target. It can render dialogue on its own or work with the tutorial's target highlighter. Missing requested art falls back to the same character's calm art, then to localized initials. Keep target resolution with the screen that owns the control. Chapter 1 supplies its own progression rules to the guide, while a contextual delivery popup can reuse the character and view without joining Chapter 1.

### Authoring guide for future sessions

Add one Markdown how-to for developers and AI coders. Document how to register a character and poses, put names and lines in the English and Russian string tables, pair a line and pose with a visible control, and write a step's start, wait, recovery and completion conditions. Include a Chapter 1 step and a standalone dialogue example. Cover variant fallback, asset requests and the focused test and handset checks. Link the page from `docs/how-to/README.md` and the client presentation module.

## Acceptance criteria

- [ ] A new player can follow highlighted controls through each Chapter 1 goal and its intermediary screens, including naming, placement, staffing, research, goods delivery and reward claims. A target moves or disappears when its control moves, closes or becomes unavailable.
- [ ] A returning player resumes at the first valid uncompleted action, including after a kill during construction, delivery, paused research or a pending claim. Earlier completions and out-of-order work are recognized. Rejected actions and unavailable controls give actionable feedback without blocking other inputs. Skip and final chapter claim suppress further Chapter 1 guidance.
- [ ] All four advisors have three accepted, visually consistent poses based on the confirmed references. The game shows calm for introductions or waits, directing for actionable cues and glad for milestones or confirmations. An unstaffed Scriptorium and a successful delivery demonstrate different poses in play.
- [ ] A data and localization addition can register a fifth character and show a standalone line through the shared view without changes to the renderer or Chapter 1 rules. Missing pose art resolves to calm and missing calm art resolves to initials.
- [ ] The authored how-to includes both working examples. The first-session smoke check covers English and Russian, both supported landscape rotations on a phone and portrait in the existing preview layout. Verify that cutouts, raised sheets, long lines and changing targets leave the next action reachable.

## Out of scope

- New game mechanics, changes to Chronicle goals or rewards, Era II lessons, voice recording and changes to account or city persistence contracts.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | Read existing production, construction, transport and research status. | Existing city and Chronicle snapshots |
| Content (`23`, JSON) | Add client character and guide definitions and localized strings. Read the existing Chapter 1 goal definitions. | Client resources and localization, `server/content/era1-content.json` as reference |
| API (`05`) | Guide the player through the existing commands and use their accepted results. | Existing command flows |
| Data / migration (`06`) | Derive progress from accepted snapshots and current UI. Use the existing skip preference. | Client guide model and settings |
| Security (`07`) | The popup and spotlight are presentation. Existing commands retain server validation. | Unity presentation and normal command handlers |
| Client (`09`) | Extend the tutorial model and overlay, register visible targets at their owning views, and share character presentation with contextual dialogue. | `Presentation/Tutorial`, affected screens and map views, UI Toolkit resources |
| Docs (recipes in `19`) | Record authoring, layout and first-session checks. Request final art after scope approval. | `09`, client presentation module, tutorial authoring how-to, `docs/testing/FIRST-SESSION-PLAYTEST.md`, asset request and licences, changelog |
| Tests (`08`) | Exercise goal and screen transitions, command failures, relaunch, dismiss and skip, target changes, pose fallback and standalone dialogue. | Focused Unity EditMode and PlayMode tests, handset smoke |

## Risks and alternatives

- The owner supplied screenshot-backed previews for Gordon, Agatha, Ambrose and Wat. Use those previews for framing, expression and the dialogue layout. Exercise the flow during development with the accepted portraits and the code placeholder.
- Screen changes, safe-area changes and virtualized rows can invalidate a highlight. Resolve controls on their owning screens and fall back to a visible next action when necessary.
- A tutorial that requires every tap can trap a player with a different town layout or work already completed. Drive guidance from current progress and allow the player to carry on outside the suggested action.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0041-T1 | Shared character presentation and Chapter 1 action guidance | O | In progress |

Parts: A. Character catalog, popup and pose fallback. B. Snapshot-driven action cues and live target resolution.
C. Four advisor pose sets, authoring how-to and affected verification.

## Owner approval

- Approved 2027-01-01. “I approve CR-0041. Go ahead and generate the portraits, use a one-time exception for this task.”
- Visual direction 2027-01-01. “Don't use those previews with generated background - delete them. Use previews where screenshot is a background.”
