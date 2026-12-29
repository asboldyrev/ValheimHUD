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
