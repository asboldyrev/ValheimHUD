# Development

Keep the same workflow as ValheimInventory and ValheimNavigation: versioned experimental branches, CI tests and downloadable DLL/Thunderstore artifacts; test in game before making a release branch and publishing to Thunderstore. Initial branch experimental/0.1.0. No automatic Thunderstore upload.

.NET SDK 8, net462, Pfhoenix.Valheim.ModProjectReferences 1.0.26, HarmonyX 2.10.2, Core release 0.2.4 pinned to 41adf001e74fc93fc53fa759833126ea92748579. The project reference is not bundled. For local builds check out that Core commit next to this repository, or use -p:CoreRoot=/path/to/core. Run:

```sh
dotnet run --project tests/HudTests/HudTests.csproj -c Release
dotnet restore src/ValheimHUD.csproj --configfile src/NuGet.Config
dotnet build src/ValheimHUD.csproj -c Release --no-restore
python3 package_mod.py
```

Architecture: HudPlugin (localized live settings/lifecycle), SummonTracker (passive observation), SummonPolicy (pure rules/tests), HudAnchor (native HUD bounds), SummonView (Core-themed passive UI). Future buff module can set CustomBuffsActive when the original status area is released. The current module does not hide native status effects. Do not copy third-party mod code or assets; game trophy sprites are referenced only at runtime. No server install, patches, RPCs or ZDO writes. Unknown prefabs ignored. Read native follow target, not ZDO owner; duplicate loaded player names fail closed. Previously observed stationary summons are tracked while loaded; unload/disconnect clears observations. No claim to know the status of an unloaded summon. Durability is available only when the shield effect and fields are locally readable; known shield with unavailable durability uses the frame. The disappearance of an object is not proof of death. A locally observed death is tinted briefly; sudden destruction simply removes the icon.

## 0.1.1

Keep the total visual footprint at default size close to the tested 0.1.0 screenshot. Each card is a single opaque Core plate with two inset tracks and a separate portrait area. Reserve the shield area even when the barrier is absent, its strength is unknown, or the indicator is set to frame/off, so the icon does not move during combat. The skeleton trophy receives a small size-relative optical correction based on the test screenshot; other trophies are unshifted. Default icon size is 64 (range 20–96), gap 4, X 0, Y -64. Config keys are unchanged; existing user values are not overwritten. Test actual optical alignment and readable bar contrast in Valheim.

## 0.2.0

PlayerHudModule independently owns settings and lifecycle; PlayerHudData reads authoritative local runtime values, PlayerHudPolicy is pure layout/value logic, PlayerHudView draws a passive Core canvas; NativePlayerHud masks vanilla presentation using reversible CanvasGroups and checks for protected controls, falling back on missing bindings. BarrierReader shares passive shield reading with summon HUD. No third-party mod code or sprites included; food and power sprites are read from the game at runtime. Test native visibility and restoration in the actual game before any release.

## 0.2.1

ResourceIcons embeds anti-aliased Lucide alpha masks at 48x48 (source assets and license in assets/lucide; notices included with packages). PlayerHudLayout defines common capacity scale and mirrored fill, with numeric and icon bounds reserved. Actual text widths measured through TMP. NativePlayerHud explicitly masks direct guardian Graphics in addition to original reversible CanvasGroups; only visual presentation is changed. PlayerHudView copies the native food colors/materials and guardian icon color/material each frame without changing gameplay. Temporary loading/hidden states preserve masks and refresh immediately on return.

## 0.2.2

PlayerHudData obtains the selected guardian StatusEffect and remaining cooldown using GetGuardianPowerHUD. GuardianPowerArt uses the original game Sprite at runtime and caches one alpha-preserving grayscale sprite per selected power, reconstructing even trimmed/packed sprites via vertices/UVs. On GPU readback failure the original remains visible with opaque tint. NativePlayerHud masks the actual guardian group graphics (including backplates/touch visual), protecting separately referenced foreign HUD subtrees. PlayerHudView places all resource numbers inside each track, near the central tile, with padding; a minimum legible width protects very small capacities. Primary height is configurable; all rows and center tile track its scale. No game mechanics changed.

## 0.2.3

MeterTextLayout computes independent font and horizontal slots from fixed-reference text metrics, with finite positive numeric font size, two-dimensional fits, number priority, and stable digit reservation. PlayerHudView uses offscreen transparent TMP probes with explicit unbounded measurement dimensions and bounded caches, rather than calling GetPreferredValues on rendering components. Disable automatic fitting/ellipsis for resource text only; explicitly place the final rect and set font sizes. Tests sweep each supported primary height and scaled rows plus mixed width/height cases. No settings or gameplay changes.

## 0.2.4

Preferred TMP metrics can underestimate visible fallback glyph bounds. Measure using fixed-size probes with the matching text style, then validate live generated bounds whenever text layout inputs change. Separate RectMask2D viewports provide a hard no-overlap boundary. A name that cannot fit at its height-appropriate font size is omitted instead of horizontally compressed; the numeric value receives the entire inset region and is fitted to actual glyph bounds. Verify in-game fonts and clipping at every slider height.

## 0.2.5

Remove the resource name mode, registration, label probe, title objects, slots and conditional fit logic. Existing saved label-mode values are ignored; resource icons are unconditional for visible bars. MeterNumberLayout fits only the current value in the full padded track; actual glyph verification remains. Icon extent and placement are pure layout policy and covered by tests. All other settings and native HUD behavior are unchanged.

## 0.2.6

The HUD version and minimum Core version are independent. In 0.2.5 a broad version replacement accidentally changed the BepInEx Core requirement without changing the manifest or pinned Core revision. CI now runs `python3 tests/check_metadata.py --core-root _core` to verify version metadata and the pinned dependency before compiling. Update each version explicitly rather than doing global replacement.

## 0.3.0

StatusEffectModule owns settings, update and reversible native masking lifecycle; StatusEffectData reads the game's HUD-filtered list through SEMan.GetHUDStatusEffects, native icon text and known finite lifetime. Effect polarity is conservative: explicit metadata and known internal identifiers only; unknown/modified effects are neutral. StatusEffectPolicy/EffectGridLayout are pure and tested. StatusEffectView owns a passive independent Core canvas and exposes its actual screen bounds; HudPlugin uses that to avoid summon collisions. No global placement system exists in Core 0.2.4 yet; placement is isolated for later migration. Native UI is restored if the API, container, layout or rendering cannot be validated. No changes to damage, status effects, or server state.

## 0.4.0

EnemyHudModule is an independent observer of the native EnemyHud.UpdateHuds postfix. It reads visible native HudData anchors, filters hostile creatures only, and never alters the native visibility test or scans for extra enemies. NativeEnemyHud owns each reversible CanvasGroup mask, applied only after a replacement card is ready. EnemyHudData reads body damage modifiers from Character.GetDamageModifiers(null), maps only recognized modifier enums, and uses the existing barrier/status readers for locally available data. EnemyHudPolicy and layout are pure regression-tested; EnemyHudView owns passive Core canvas placement for future Core integration. Game-specific and other-mod status effects may be unavailable on non-owning clients; weak spots and final damage are not represented. Lucide assets and notices are included. Avoid modifying game mechanics or third-party code. Keep the 0.2.4 Core dependency.

## 1.0.0

First public release from the in-game-tested experimental/0.4.0 branch. Keep all existing settings, Core dependency and HUD behavior unchanged. The English README references the original WebP screenshots in this versioned release branch; screenshots are documentation assets, not installed plugin files. No automatic Thunderstore upload.
