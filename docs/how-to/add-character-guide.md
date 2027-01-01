# Add a character popup or tutorial action

The Unity client displays characters through `CharacterPopupView`. A standalone line and the Chapter 1 guide use the same parchment, nameplate and cutout portrait. The caller chooses when to speak, what to say and which pose to use.

## Register a character

1. Choose a stable lowercase ID, such as `inspector`, and create `Resources/UI/Characters/inspector.json` under `Assets/_Project`. Use the same keys in `Resources/Localization/strings-en.json` and `strings-ru.json`. Follow the voices and names in `32`.
2. Map each pose to an extensionless path relative to `Resources`. The catalog can accept additional pose IDs. Use `calm` for introductions or waits, `directing` for an action the player can take, and `glad` when the game confirms the milestone. With missing art the view tries the character's optional alternate, then their calm pose, then initials.
3. Put portraits in the task's asset request. Use a square transparent PNG with a consistent silhouette, framing, light and signature prop. Review the cutouts in context over a real town screenshot. Keep names, dialogue, controls and backgrounds in the actual game UI.

```json
{
  "nameKey": "character.inspector",
  "initialsKey": "character.initial.inspector",
  "poses": [
    { "id": "calm", "resource": "UI/Portraits/Guides/inspector_calm" },
    { "id": "directing", "resource": "UI/Portraits/Guides/inspector_directing" }
  ]
}
```

## Show a standalone line

Attach the cloned tree under an existing safe-area layout. Bind it as the screen binds its other templates, and let the screen decide when it should appear.

```csharp
VisualTreeAsset layout = Resources.Load<VisualTreeAsset>(CharacterPopupView.LayoutPath);
TemplateContainer tree = layout.CloneTree();
host.Add(tree);
UxmlLocalizer.Apply(tree);
var popup = new CharacterPopupView(tree.Q<VisualElement>("tutorial-banner"));
popup.Dismissed += popup.Hide;
popup.Show("courier", "calm", Loc.Get("tutorial.dialogue.delivery_underway"));
```

`CharacterPopupView` is in `CityBuilder.Client.Presentation.Characters`. Use `Loc.Get` for the text and assign the callback once per view instance. Keep the same view to change poses or show more lines. A new character needs a definition and localization keys, and uses the same presenter.

## Add a Chapter 1 action

`TutorialGuideModel` selects the Chronicle goal from accepted snapshots. The Unity composition root attaches the action to the screen that is open. The live target can be a `VisualElement` owned by the relevant screen or a screen-space point on the visible map. Start with one action and one completion condition.

| Question | Worked example: a Cottage |
|---|---|
| When does it start? | `c1_cottage` is the next incomplete goal after outstanding claims. |
| What does the player do? | Open Build, select Cottage, tap a valid tile, and tap Place. `PlacementFlowModel.CanConfirm` governs whether Place is the right cue. |
| Whose line and pose? | Gordon directs the player while a control or tile can be used. He uses the calm pose while the command or construction is in progress. |
| Who owns the action? | `BuildMenu` supplies its Place control. `PlacementFlow` sends the player's actual command. The overlay supplies a pointer or a localized hint and never invokes the action. |
| How does it recover? | The next snapshot determines whether the player still needs a site, is waiting for construction, or can claim. On a refusal use the same flow's error and keep the cue for the next valid action. Closed or off-screen controls leave a text hint. |
| When does it end? | The accepted Chronicle snapshot marks the Cottage complete. In the claim step, show the glad pose and the exact Claim button. |

Give each distinct action a stable hint key. The overlay remembers dismissal for the current goal and action while that action is active. Put any remembered navigation in the screen's existing model. Keep progress in the authoritative city and Chronicle, including after relaunch or an out-of-order action.

## Verify the addition

- Write focused EditMode tests for the new conditions, pose lookup and missing art. Use PlayMode when the cue depends on control geometry or picking.
- Check the current step in English and Russian at phone width, including around a cutout and in portrait preview. Open another sheet, pan a map target out of view, dismiss the line, and confirm the target is still operable on return.
- Recheck a command refusal, a wait, a completed step, a relaunch and Skip Tutorial using the [first-session playtest](../testing/FIRST-SESSION-PLAYTEST.md).
