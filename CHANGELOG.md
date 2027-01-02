# Changelog

## 1.0.0 — first public release

- Centered player resource meters, Forsaken power cooldown, magic barrier and vertical food column.
- Individual summon cards with health and configurable magic shield indicator.
- Player status effect cards with timers, duration bars and optional separate debuff rows.
- Hostile enemy cards with health, stars, damage weaknesses/resistances, optional multipliers, and locally available active effects.
- Compact themed contextual control hints, configurable scale and an option to hide them.
- Independent live settings via ValheimModCore, optional ValheimInventory / ValheimNavigation integration, and native presentation fallback.
- English release documentation and screenshots. Requires ValheimModCore 0.2.4.
- Promotes the in-game-tested experimental 0.4.0 build; no gameplay or HUD behavior changes.

## 0.4.0 — experimental
- Native control hints use Core styling and collision-aware placement; show/hide and vanilla-style toggles and independently adjustable scale (default 65%), preserving native labels, key bindings, controller symbols and context selection.
- Independent hostile creature HUD at native visible EnemyHud anchors: localized name, stars, current/max health, known magic barrier, explicit damage-type icons with resistance multipliers and locally available status effects. Neutral damage hidden by default; optional details-only-on-target and per-block settings.
- Optional damage multipliers (on by default); icon-only mode uses compact square tiles, with unchanged resistance colors and automatic row reflow.
- Reversible presentation masking; no extra target scan, player/tame/allied changes or gameplay modifications. Restore native on disable, failure, loading or disappearing native bar.
- Status effects: default icon size 64; toggle separate debuff rows vs one mixed grid, preserving colors. Saved settings are retained.

## 0.3.0 — experimental
- Compact player status effect cards with native icons, native time/counter text and finite duration bars. Centered below the compass with separate harmful rows, conservative classification and adjustable size, gap, columns and offsets.
- Reversible native effect presentation suppression with vanilla fallback. Summon placement automatically adapts to the freed region and avoids actual custom panel collisions.
- Independent modules and shared Core UI; no mechanics, server, resource bar, or food changes. Continue requiring Core 0.2.4.

## 0.2.6 — experimental
- Fix startup regression in 0.2.5: restore the minimum BepInEx dependency on ValheimModCore 0.2.4, matching the package manifest and pinned build reference. The incorrect 0.2.5 dependency caused BepInEx to skip loading ValheimHUD when Core 0.2.4 was installed.
- Validate plugin, project and manifest versions plus Core dependency consistency in CI before compiling and publishing artifacts. Preserve icons-only resource HUD from 0.2.5 and all settings.

## 0.2.5 — experimental
- Remove text resource names and their mode selector entirely. All visible bars always use their outer-edge Lucide icon, regardless of earlier saved label mode.
- Simplify numeric readout layout: the current value occupies the entire padded track, with no name or competing slot.
- Keep existing resource geometry, colors, size/position settings, food, power and summon HUD. Test numeric fitting and mirrored icon placement across all supported bar heights.

## 0.2.4 — experimental
- Prevent resource name and current-value overlap on narrow tracks (notably adrenaline at taller configured bar heights).
- Check actual TMP glyph bounds as well as independent font measurements; use separate clipped text viewports. Current values retain priority; names hide entirely when insufficient space exists.
- Apply to every resource, preserve icons, placement, colors, bar geometry and saved settings. Add regression checks for the narrow adrenaline track and glyph overflow.

## 0.2.3 — experimental
- Fix intermittent missing resource numbers and labels when changing HUD bar height. Measure text on separate fixed-font probes, then fit width and height explicitly; do not use TMP ellipsis/autosizing for resource readouts.
- Reserve numeric space based on maximum capacity digits so changing current value does not cause label flicker.
- Keep number priority on very narrow bars; unchanged HUD layout, icons, settings and guardian/food behavior.
- Add an exhaustive bar-height sweep and width/height text-fit regression checks.

## 0.2.2 — experimental
- Current values only, always inside their resource tracks with consistent inner padding. Minimal legible track width; no floating or external numeric cards.
- Icon labels default for fresh settings; the text option remains. Adjustable primary bar height (36, range 24–48), proportionally scaled secondary/shield rows, icons, and guardian power.
- Read guardian power sprite and cooldown directly from gameplay data. Generate an alpha-preserving grayscale version at runtime, avoiding vanilla shader alpha semantics; visible fallback on failed readback.
- Hide the dedicated native guardian visual subtree, including unbound backplates, while retaining native objects and gameplay logic.
- Added layout and numeric tests. In-game verification pending.

## 0.2.1 — experimental
- Vertical food column; default icon size 64. Native food icon and timer appearance (including blinking) synchronized.
- Mirrored left bars that fill from the center. Track width scales with maximum capacity on one common scale. Tiny tracks keep the numeric current/max readout outside; text labels hide if they do not fit.
- Text or Lucide icon labels, icons outside the bar edges.
- Larger fixed-size central Forsaken power tile spans all three rows; native tint/material copied. Explicit visual masking of native guardian widgets.
- Preserve presentation masks during loading/portal/map/death transitions; force immediate refresh on return.
- Added layout tests; game validation pending.

## 0.2.0 — experimental
- New compact player resource HUD with health, stamina, eitr and adrenaline, centered Forsaken power and cooldown.
- Horizontal food row with remaining duration; active barrier absorption meter and numeric readout.
- ModCore settings, screen-space fit and ValheimInventory lower quick-slot avoidance.
- Native widget presentation masks with fallback and restoration; no changes to game mechanics. In-game verification pending.

## 0.1.1 — experimental
- Defaults based on the in-game test: icon size 64, spacing 4, horizontal offset 0, vertical offset -64. Icon size range extended to 20–96. Existing preferences retained.
- Health and shield tracks moved inside the same opaque card, with solid dark tracks and inset edges. Card geometry no longer changes with shield mode or availability.
- Optical centering adjustment for skeleton trophy art; spirit art stays centered in the ordinary portrait region.
- Geometry and default tests added; in-game verification of the visual changes pending.

## 0.1.0 — experimental
- First client-only HUD module, using ValheimModCore 0.2.4.
- Individual skeleton and spirit icons in two compact rows, health bars, optional magic barrier bar or frame.
- Native minimap/status-effects positioning with configurable offset, scale and spacing.
- No changes to summons or multiplayer state.
- CI tests, build and Thunderstore package; game verification pending.
