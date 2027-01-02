# ValheimHUD

**A compact, configurable client-side HUD overhaul for Valheim, powered by [ValheimModCore](https://thunderstore.io/c/valheim/p/asboldyrev/ValheimModCore/).**

Keep your resources, food, Forsaken power, active effects, summons and enemy information visible in a consistent interface, without changing game mechanics.

Version **1.0.0** is the first public release.

![ValheimHUD player resources, food, power and status effects in the Black Forest](https://raw.githubusercontent.com/asboldyrev/ValheimHUD/release/1.0.0/docs/screenshots/overview.webp)

Screenshots show ValheimHUD alongside optional [ValheimInventory](https://github.com/asboldyrev/ValheimInventory) (quick slots) and [ValheimNavigation](https://github.com/asboldyrev/ValheimNavigation) (compass and minimap markers). Those features are provided by the respective mods, not ValheimHUD.

## Features

### Player HUD

- Centered health, stamina, eitr and adrenaline meters with resource icons and current values. Track widths reflect maximum capacity on a shared scale.
- Large Forsaken power icon with cooldown and grayscale appearance while recovering.
- Thin blue magic barrier meter when absorption is available.
- Vertical food column with native icons, remaining duration and progress.
- Adjustable meter height, capacity scale, position and food icon size. Optionally show unavailable eitr/adrenaline and avoid ValheimInventory quick slots.

![Active blue magic barrier above the resource bars, together with individual shielded summons](https://raw.githubusercontent.com/asboldyrev/ValheimHUD/release/1.0.0/docs/screenshots/barrier.webp)

### Summon HUD

Track your own Dead Raiser skeletons and Spirit Caller animal spirits in two compact rows beside the minimap.

- Individual creature icons and color-coded health bars; empty rows collapse.
- Magic shield as a thin bar, frame, or hidden indicator.
- Configurable icon size, spacing and position, with automatic placement to avoid the status-effect HUD.
- No artificial summon cap. Only locally observed, loaded summons can be tracked.

![Individual health cards for skeletons and animal spirits beside the minimap](https://raw.githubusercontent.com/asboldyrev/ValheimHUD/release/1.0.0/docs/screenshots/summons.webp)

### Player status effects

- Native effect icons, remaining time or native counters, and progress bars for known finite timers.
- Green borders for known positive effects, red for known harmful effects, and gold for neutral/unknown effects.
- Separate debuff rows or a single mixed wrapping grid, with configurable icon size, spacing, column count and offsets.

![Potion buffs and separate wet and poison debuffs with timers; enemy card displaying icon-only resistances](https://raw.githubusercontent.com/asboldyrev/ValheimHUD/release/1.0.0/docs/screenshots/status-effects.webp)

### Enemy HUD

Replaces the presentation of **hostile creatures already visible through the game's native enemy HUD**, including bosses. Tamed and allied creatures and players retain their native displays.

- Localized name, level stars, current/max health and optional magic barrier.
- Recognizable damage-type icons with optional numerical multipliers. Normal damage types are hidden by default.
- Green = weakness, amber = resistance, red = strong resistance, gray = zero damage.
- Locally available active effects with native icons and timers.
- Independently configurable details, card width and offset; optional details-only-on-target mode.

**With damage multipliers**

![Skeleton card with colored weaknesses, resistances and numerical damage multipliers](https://raw.githubusercontent.com/asboldyrev/ValheimHUD/release/1.0.0/docs/screenshots/enemy-multipliers.webp)

**Icon-only mode**

![Enemy card with colored damage-type icons and an active burning effect](https://raw.githubusercontent.com/asboldyrev/ValheimHUD/release/1.0.0/docs/screenshots/enemy-icons.webp)

Damage modifiers describe the creature's locally available body resistances, not final attack damage or hit-specific weak spots. Some remote effects or barrier values may be unavailable.

### Control hints

Native contextual hints use matching Core-themed keycaps and compact panels. The mod preserves the game's current labels, bindings, controller glyphs and context selection.

- Toggle hints completely, restore the vanilla style, or adjust the custom scale (50–100%, default 65%).
- Collision-aware placement around available HUD and inventory panels; native position is a fallback when free space is unavailable.

## Settings

Open **Escape → Mod settings → ValheimHUD**. Settings apply immediately and the menu supports English, Russian and German.

Separate sections control summons, player HUD, food, status effects, enemies and control hints. Modules can be independently disabled; where supported, disabling a replacement restores the corresponding native display.

![Player HUD configuration in ValheimModCore's in-game settings menu](https://raw.githubusercontent.com/asboldyrev/ValheimHUD/release/1.0.0/docs/screenshots/settings-player.webp)

More configuration screenshots: [Summons](https://raw.githubusercontent.com/asboldyrev/ValheimHUD/release/1.0.0/docs/screenshots/settings-summons.webp) · [Food column](https://raw.githubusercontent.com/asboldyrev/ValheimHUD/release/1.0.0/docs/screenshots/settings-food.webp) · [Status effects](https://raw.githubusercontent.com/asboldyrev/ValheimHUD/release/1.0.0/docs/screenshots/settings-effects.webp) · [Enemy HUD](https://raw.githubusercontent.com/asboldyrev/ValheimHUD/release/1.0.0/docs/screenshots/settings-enemies.webp) · [Control hints](https://raw.githubusercontent.com/asboldyrev/ValheimHUD/release/1.0.0/docs/screenshots/settings-controls.webp).

[Full screenshot gallery](https://github.com/asboldyrev/ValheimHUD/blob/release/1.0.0/docs/screenshots/README.md)

## Installation and compatibility

- Install with your Thunderstore-compatible mod manager, or copy the DLL to `BepInEx/plugins` with its dependencies installed.
- Requires BepInExPack Valheim **5.4.2360** and ValheimModCore **0.2.4** (or compatible newer versions).
- Client-only: only players who want the HUD need to install it. No server installation is required.
- Compatible with the optional ValheimInventory and ValheimNavigation integration described above. Avoid running overlapping HUD replacements (e.g. ValHUD, BubbleBar or WiresEnemyHUD) at the same time unless their overlapping features are disabled.
- The replacement observes game data and does not change damage, resource consumption, food, summons, AI, world saves or multiplayer state. Native presentation is retained or restored when a replacement is unavailable.

## Source and credits

[GitHub repository](https://github.com/asboldyrev/ValheimHUD) · [Changelog](https://github.com/asboldyrev/ValheimHUD/blob/release/1.0.0/CHANGELOG.md) · [MIT license](https://github.com/asboldyrev/ValheimHUD/blob/release/1.0.0/LICENSE).

Damage-type and resource glyphs use [Lucide](https://lucide.dev/). See [third-party notices](https://github.com/asboldyrev/ValheimHUD/blob/release/1.0.0/THIRD_PARTY_NOTICES.md). In-game item, creature and status-effect sprites are referenced at runtime.
