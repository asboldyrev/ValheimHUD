# ValheimHUD

Client-only HUD improvements for Valheim, powered by [ValheimModCore](https://github.com/asboldyrev/ValheimModCore).

## Experimental 0.1.1 — summons

A compact passive panel to the left of the minimap. While using the vanilla status-effect HUD, it is positioned immediately below the visible effects. The first row shows your Dead Raiser skeletons; the second shows your Spirit Caller animal spirits (wolf, boar, moose, bear). Empty rows collapse. Each creature has a separate icon and color-coded health bar within the opaque icon plate; optionally a thin blue barrier bar or frame. No grouping, text labels, or artificial summon cap. The icons use native trophy sprites at runtime, with a letter fallback if unavailable. The panel hides when empty or the small minimap is unavailable.

English, Russian and German live settings: Escape → Mod settings → ValheimHUD. Icon size (default 64, range 20–96), spacing (default 4), horizontal offset (0), vertical offset (-64), placement, shield indicator (bar/frame/off), enabled state. Existing saved settings are retained. Auto placement uses the vanilla status effects; Top is for a replacement buff HUD. This version does not replace buffs. No gameplay, AI, save or server changes.

## Install / test

Requires BepInExPack Valheim 5.4.2360 and ValheimModCore 0.2.4 or compatible newer. Install the experimental DLL in BepInEx/plugins, or import the inner Thunderstore ZIP using your mod manager. Only the player using it needs the mod. This release is for testing; see [test plan](docs/test-plan.md) for limitations and in-game checks.

See [development notes](docs/DEVELOPMENT.md). MIT.
