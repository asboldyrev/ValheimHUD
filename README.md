# ValheimHUD

Client-only HUD improvements for Valheim, powered by [ValheimModCore](https://github.com/asboldyrev/ValheimModCore).

## Experimental 0.3.0 — player HUD

Compact framed resource bars centered at the bottom: health and eitr grow from center to left, stamina and adrenaline from center to right. Track length represents maximum reserve on a common scale (configurable width per 200 points); coloured fill represents current reserve. Scale is reduced equally for all resources when screen space requires it. Current values only, aligned to the inner edges with 8 units of padding. Tiny tracks have a minimum readable width rather than external number plates. Outer-edge Lucide resource icons identify every visible resource. No text names or label-mode setting. Current numeric values occupy the entire inset width of their own track, with font fitting and consistent padding. The large Forsaken power tile spans three rows; it reads the selected power and cooldown directly and renders a grayscale version of its original runtime sprite when recovering. A thin blue magic barrier meter above health displays remaining absorption while active. Unavailable eitr and adrenaline are hidden by default. Three vertically aligned food slots at the lower left show native item icons, native blinking and timers, and a duration track. Modded additional food slots are displayed if present.

Settings: enable player HUD, show unused resources, show barrier, avoid ValheimInventory bottom quick slots, width per 200 points (300), primary bar height (36, range 24–48; other rows and power scale together), horizontal offset (0), bottom offset (16); food icon size (64), left (20) and bottom (16) offsets. Values are logical UI units, scaled with ModCore. Existing saved slider values are retained. The replacement keeps native presentation masked through temporarily hidden HUD states (including loading/portals) and restores vanilla when disabled or genuinely unavailable. The status effect HUD is controlled independently; the minimap is unchanged. Disable ValHUD and BubbleBar for testing the full replacement. No changes to damage, shield recasts, food, resources or boss powers. Resource glyphs: [Lucide](https://lucide.dev/) (see THIRD_PARTY_NOTICES.md).

## Status effects (0.3.0)

The native HUD-filtered status effects move to a compact, centered panel below the compass (adjustable offsets). Native effect icons, their remaining times or native counters, and a thin duration bar for known finite timers. Green borders identify known positive effects, red identifies known harmful effects (separate rows), and gold indicates neutral/unknown effects rather than guessing. No persistent names or invented timer for indefinite effects. Cards use the shared Core theme and logical scale. Rows wrap and center independently; if the full list cannot fit, vanilla stays visible instead of dropping effects. Settings: enable, icon size (56), spacing (4), maximum columns (8), horizontal offset (0) and top offset (88). Summon cards automatically use the freed area and move below the custom effects only if the two panels would collide. Disabling the panel restores the vanilla effects. No gameplay changes.

## Summon HUD (0.1.1)

A compact passive panel to the left of the minimap. While using the vanilla status-effect HUD, it is positioned immediately below the visible effects. The first row shows your Dead Raiser skeletons; the second shows your Spirit Caller animal spirits (wolf, boar, moose, bear). Empty rows collapse. Each creature has a separate icon and color-coded health bar within the opaque icon plate; optionally a thin blue barrier bar or frame. No grouping, text labels, or artificial summon cap. The icons use native trophy sprites at runtime, with a letter fallback if unavailable. The panel hides when empty or the small minimap is unavailable.

English, Russian and German live settings: Escape → Mod settings → ValheimHUD. Icon size (default 64, range 20–96), spacing (default 4), horizontal offset (0), vertical offset (-64), placement, shield indicator (bar/frame/off), enabled state. Existing saved settings are retained. Auto placement uses native status effects when the custom panel is inactive, or the freed top area when it is active. No gameplay, AI, save or server changes.

## Install / test

Requires BepInExPack Valheim 5.4.2360 and ValheimModCore 0.2.4 or compatible newer. Install the experimental DLL in BepInEx/plugins, or import the inner Thunderstore ZIP using your mod manager. Only the player using it needs the mod. This release is for testing; see [test plan](docs/test-plan.md) for limitations and in-game checks.

See [development notes](docs/DEVELOPMENT.md). MIT.
