# Experimental in-game checklist

- Install Core 0.2.4 and HUD DLL; verify startup log and Escape → Mod settings → ValheimHUD.
- Character without summons: no added HUD. Summon one skeleton, then multiple; separate icons and health tracks. Summon all four kinds of spirit: a distinct icon per animal in the lower row. Only spirits: one row. No cap at 4 in either row.
- Damage and heal individual summons; colors green/yellow/red; shield cast, damage, expiry, recast; switch Bar/Frame/Off live. Check shield with another network simulator owning it (may be unavailable). Kill/despawn/unload a summon: its icon disappears, a witnessed death briefly tints. No falsely reported deaths.
- Two players with separate summons: only the local follower/previously seen stayer shown, no network behavior changes. If another player with identical loaded name joins, fail closed. Check leave world, reconnect, switch character, death/respawn, teleport, and dedicated server without mod.
- No buffs, several buffs, multi-row debuffs, old effects removed, Top vs Auto, map hidden and large map, loading, resolution change, UI scale. Verify native buffs, map, Navigation, pause/settings and inventory remain untouched; HUD cannot intercept mouse/controller input.
- Adjust icon size, spacing, offsets live; use large and small screens; test extreme counts and no clipping. Check trophy sprites, fallback letters, icon order, no flicker. Test with other mods that relocate HUD.
- CI tests pure classification, ownership policy and layout geometry; it cannot run Valheim or validate actual Unity visuals, effect synchronization, prefab/HUD compatibility.

## 0.1.1 regression

- Fresh config: 64 / 4 / 0 / -64, Auto, Bar. Upgrade from 0.1.0: existing configured values retained; verify slider max 96.
- Compare skull optical centering against the original screenshot; check wolves, boars, bears and moose. At 20, 64 and 96 ensure health/barrier never leave the frame or overlap the portrait. Test dark walls, bright snow and bright sky.
- With damaged/unshielded and shielded summons, verify equal card size, solid dark track to the right of the fill, clear differentiation between green/yellow/red health and blue shield, and no movement as shields appear or disappear.

## Player HUD 0.2.0 (in-game)

- Test fresh character and loaded mage: health/stamina numbers and fill, no food/eitr/adrenaline, then eat three foods, cast and sprint; verify timers and eitr; verify adrenaline with an equipped accessory.
- Change boss power, check icon/cooldown during activation and expiry. Cast barrier, take damage, break/expire it: remaining absorption and maximum should match, bar disappears afterwards. No recast or damage changes.
- Test all three food slots, expiration and replacement, 1080p/1440p/ultrawide, HUD scale and offsets, Inventory quick slots bottom/upper/both and construction mode. Look for overlap and clipping.
- Toggle player HUD off/on in live ModCore settings, open/close big map, hide HUD, die/respawn, return to menu and load another world. Ensure vanilla controls reappear, no duplicate meters, status effects and summon panel unaffected. If HUD fails closed, capture BepInEx LogOutput.log and screen.
- Run with and without ValheimInventory, ValHUD and BubbleBar; test while latter two are removed for full player HUD.

## 0.2.1 visual and transition checks
- Portal both directions several times, including death/respawn, hide HUD, and big map. No vanilla flash or duplicate guardian icon; disable new HUD while playing to verify vanilla restoration.
- Compare guardian icon when ready, active, cooldown, expired, and after changing abilities. Compare native cooldown desaturation. Test alongside Inventory lower quick slots.
- At 25 max HP, 50 max stamina and 65 max adrenaline: proportional small tracks, no title clipping, full current/max appears in or beside the track. Repeat with all food, depleted HP/stamina, 380 barrier, and different resolutions. Left fills from the center, right fills from the center.
- Select icons/text at runtime; check outer-edge resource icons and text hiding, readable number beside tiny tracks. Food vertical and native blink at renewal/expiry.

## 0.2.2 visual checks
- 21 HP / 25 max, 50 stamina, zero adrenaline: each bar shows one current number inside, consistently padded at the center edge. Test icons and text modes; no separate numeric boxes or clipped titles.
- Change bar height to 24, 36 and 48; rows, external icons, center tile and bottom alignment should remain coherent. Test shield, depleted resources, food/no food, and Inventory lower quickslots.
- Select and activate multiple boss powers; color at ready, grayscale during cooldown, no disappearance and no vanilla blank square next to the quickslots. Change powers during cooldown; verify visuals are restored when the module is disabled. GPU readback occurs once per selected power with a visible tinted fallback if needed.
- Repeat portal and loading tests, and check no unrelated HUD or quickslot graphics are masked. Native guardian touch artwork is replaced as part of the HUD; keyboard/controller activation is unchanged.

## 0.2.3
- In text and icon modes, slowly drag bar-height slider through every value 24–48 (especially 24, 26, 32, 36) and width slider 160–440. Check wide health/stamina/eitr/shield numbers and text never vanish; short tracks may omit titles but must retain numbers. Repeat after changing resource values and at different UI scales.
- Verify label space is stable when current value changes digits. No overlap, clipping, or detached numerals. Check guardian, food and summon panels unchanged.

## 0.2.4
- In text mode, test the 65-capacity adrenaline track at width 300 per 200 points, every primary bar height 24–48, including the reported large-height overlap at 0. Test values 0, 9, 10, 65. At each size show the whole name only if it fits beside the number, otherwise show only the number. Check health, eitr, stamina and barrier at small/large maximum values, mirrored edges, multiple languages and UI scales; switch between text and icons live. No clipping, overlap or missing numeric value.

## 0.2.5
- Upgrade from text mode and icon mode alike: check the resource-label choice is absent in Mod settings and all visible bars show external icons only. Unused/hidden resources must hide their icon too.
- At every height 24–48 and width 160–440, check numbers 0, 9, 10, 65 and larger resources. No resource names, clipping, overlap or missing numeric values. Try narrow HP, shield, different UI scales and quick slots. Existing settings remain intact.

## 0.2.6
- Install alongside ValheimModCore 0.2.4, replacing the previous HUD DLL. Confirm BepInEx loads ValheimHUD 0.2.6, the ValheimHUD tab appears in Mod settings, custom bars/food/power return and summon HUD works. Existing text-mode settings remain ignored.

## 0.3.0
- With Core 0.2.4, enable custom effects, test none, one, multiple and mixed beneficial/harmful effects, including wet, poison, frost, burning, rested/resting comfort, guardian effects, shield, mead cooldowns and permanent equipment effects. Compare to vanilla list; unknown effects remain neutral and no timed effect is silently dropped. Check timer/stack/comfort text and bar countdown; indefinite effects have no misleading timer bar.
- Toggle live while effects are active; vanilla status icons must restore, no duplicate, disappearance or gameplay change. Test portals, death/respawn, hidden HUD, full map, menu, reconnect and other mods. Confirm native and custom guardian cooldown remain as before.
- Resize 32–96, spacing 1–12, maximum columns 1–16 and offsets; check centered wrapping, group spacing, clipping, compact text and overflow fallback. Test UI scale and supported screen sizes. Check overlap with compass, weather, Inventory widgets; adjust offsets if necessary. With summons present, automatic placement follows vanilla if disabled, otherwise freed top area unless custom effect bounds intersect.

## 0.4.0
- Change separate debuff rows on/off during mixed status effects; keep colors, timers and ordering, wrap naturally; fresh config uses 64, old settings remain.
- Test one and multiple hostile creatures, normal/starred, bosses, tame/allied animals, players, health damage/heal/death and vanishing bars. Only native visible hostile entries should be replaced. Check native fallback on disable, full map/loading, portal, respawn and missing metadata. Compare on-screen anchoring near all borders, UI scales and extreme widths. Check boss bar around the compass and player effects.
- Compare resistance factors to known in-game types; neutral hidden by default and toggle restores ×1. Toggle damage multipliers off/on live: icons remain colored, tiles become square, rows reflow and effects move up/down with no empty text space. Test both modes with narrow and wide cards, including bosses. Test changing creature damage modifiers, including effects and modded creatures. These are body factors, not hit-specific final damage. Verify local and remote creature effects and barrier lifecycle; do not treat absent remote values as authoritative. Toggle each display setting, including details-only-target, while playing. Disable WiresEnemyHUD/ValHUD/SeneaL for isolated test. Confirm native bars recover.

## Control hints
- Test combat with melee/ranged weapon and key chords; build, repair, inventory, chest, crafting, split stack, fishing, radial and barber contexts. Verify text/keys follow native bindings and game language; switch keyboard/gamepad and confirm controller glyphs remain. Change HUD scale, bar width/offset, food position, inventory window and quick-slot layout, and test wide/narrow screens. Verify hints retain native placement when free and move beside/above occupied panels when necessary. Toggle show/hidden/native style repeatedly; verify context switches, loading, portal, death and uninstall restore native appearance without changing any input bindings. Test native hints disabled in game settings and confirm they stay absent.

- Test control hint scale at 50%, default 65%, and 100% in all contexts. Verify text, key icon frames and row backplate scale together; long rows remain within free HUD space, alignment stays native and repeated scale changes do not compound or drift. Turning custom styling off restores vanilla scale and position.
