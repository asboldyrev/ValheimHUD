# Changelog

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
