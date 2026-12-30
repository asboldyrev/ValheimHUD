# ValheimHUD

Client-only HUD improvements for Valheim, powered by [ValheimModCore](https://github.com/asboldyrev/ValheimModCore).

## Experimental 0.2.4 — player HUD

Compact framed resource bars centered at the bottom: health and eitr grow from center to left, stamina and adrenaline from center to right. Track length represents maximum reserve on a common scale (configurable width per 200 points); coloured fill represents current reserve. Scale is reduced equally for all resources when screen space requires it. Current values only, aligned to the inner edges with 8 units of padding. Tiny tracks have a minimum readable width rather than external number plates. Choose outer-edge Lucide resource icons (default) or text labels. Number and label fonts fit their measured width and height; independent clipped viewports and a check of actual TMP glyph bounds prevent overlap. Numbers have priority, and names are hidden completely if they cannot fit at the height-appropriate size. The large Forsaken power tile spans three rows; it reads the selected power and cooldown directly and renders a grayscale version of its original runtime sprite when recovering. A thin blue magic barrier meter above health displays remaining absorption while active. Unavailable eitr and adrenaline are hidden by default. Three vertically aligned food slots at the lower left show native item icons, native blinking and timers, and a duration track. Modded additional food slots are displayed if present.

Settings: enable player HUD, show unused resources, show barrier, avoid ValheimInventory bottom quick slots, resource labels (icons/text, default icons), width per 200 points (300), primary bar height (36, range 24–48; other rows and power scale together), horizontal offset (0), bottom offset (16); food icon size (64), left (20) and bottom (16) offsets. Values are logical UI units, scaled with ModCore. Existing saved slider values are retained. The replacement keeps native presentation masked through temporarily hidden HUD states (including loading/portals) and restores vanilla when disabled or genuinely unavailable. Status effects, minimap and summon cards are not replaced. Disable ValHUD and BubbleBar for testing the full replacement. No changes to damage, shield recasts, food, resources or boss powers. Resource glyphs: [Lucide](https://lucide.dev/) (see THIRD_PARTY_NOTICES.md).

## Summon HUD (0.1.1)

A compact passive panel to the left of the minimap. While using the vanilla status-effect HUD, it is positioned immediately below the visible effects. The first row shows your Dead Raiser skeletons; the second shows your Spirit Caller animal spirits (wolf, boar, moose, bear). Empty rows collapse. Each creature has a separate icon and color-coded health bar within the opaque icon plate; optionally a thin blue barrier bar or frame. No grouping, text labels, or artificial summon cap. The icons use native trophy sprites at runtime, with a letter fallback if unavailable. The panel hides when empty or the small minimap is unavailable.

English, Russian and German live settings: Escape → Mod settings → ValheimHUD. Icon size (default 64, range 20–96), spacing (default 4), horizontal offset (0), vertical offset (-64), placement, shield indicator (bar/frame/off), enabled state. Existing saved settings are retained. Auto placement uses the vanilla status effects; Top is for a replacement buff HUD. This version does not replace buffs. No gameplay, AI, save or server changes.

## Install / test

Requires BepInExPack Valheim 5.4.2360 and ValheimModCore 0.2.4 or compatible newer. Install the experimental DLL in BepInEx/plugins, or import the inner Thunderstore ZIP using your mod manager. Only the player using it needs the mod. This release is for testing; see [test plan](docs/test-plan.md) for limitations and in-game checks.

See [development notes](docs/DEVELOPMENT.md). MIT.
