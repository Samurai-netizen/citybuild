# CR-0034 — Second Android smoke test

- **Status:** In progress
- **Type:** Bug / Design change
- **Requested by:** owner · **Date:** 2026-12-28
- **Milestone / era:** M1 / Era I

## Acceptance

- Open building inspectors without flicker.
- Suppress settings and information controls during blocking connection screens.
- Hide construction and merchant shortcuts while town menus are open. Give those menus equal insets below the resource HUD and around the remaining safe area.
- Offer one return-to-town action after a long absence. Run the existing courier command automatically and wait for confirmation before entering.
- Improve Android vibration compatibility. A new installation starts with vibration off and retains explicit user choices.
- Orient bridge models across the river even on isolated tiles.
- Allow roads and farms on fertile soil. Restore the original soil on the same tile when a road is removed. Reject other buildings on fertile soil.
- Run focused tests and open a PR. Skip the APK build.

## Impact

Shared placement rules and their client previews, bridge rendering, town HUD and overlays, welcome-back flow, Android haptics, and their module and smoke-test docs. Reuse the current API and saved data formats.

## Tasks

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0034-T1 | Address second Android smoke test | O | In review |

Read first: `08` test-first loop, `09` UX and game feel, and `19` bug fix recipe.

## Owner approval

- 2026-12-28. “Smoke test #2 revealed these issues. Fix them. Test and open new PR. Do not build the apk”.
