using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ValheimHUD
{
    internal sealed class SummonState
    {
        internal Character Character;
        internal SummonKind Kind;
        internal long Order;
        internal float Health;
        internal bool ShieldPresent, ShieldKnown;
        internal float Shield;
        internal float DeadUntil;
        internal bool Dead => DeadUntil > 0;
    }

    // Passive local observation. Never claim network ownership, write ZDOs,
    // modify summon limits, or infer a summoner from network simulation ownership.
    internal sealed class SummonTracker
    {
        private readonly Dictionary<Character, SummonState> tracked = new Dictionary<Character, SummonState>();
        private readonly HashSet<Character> seen = new HashSet<Character>();
        private readonly List<Character> stale = new List<Character>();
        private readonly List<SummonState> visible = new List<SummonState>();
        private static readonly FieldInfo ShieldTotal = AccessTools.Field(typeof(SE_Shield), "m_totalAbsorbDamage");
        private static readonly FieldInfo ShieldDamage = AccessTools.Field(typeof(SE_Shield), "m_damage");
        private Player local;
        private long sequence;
        internal void Clear()
        {
            tracked.Clear(); seen.Clear(); stale.Clear(); visible.Clear(); local = null; sequence = 0;
        }
        internal IReadOnlyList<SummonState> Scan(Player player, float now)
        {
            if (player != local) { Clear(); local = player; }
            seen.Clear(); stale.Clear(); visible.Clear();
            if (player == null) return visible;
            var characters = Character.GetAllCharacters();
            string name = player.GetPlayerName();
            bool ambiguous = false;
            foreach (var character in characters)
                if (character is Player other && other != player && other.GetPlayerName() == name)
                { ambiguous = true; break; }
            foreach (var character in characters)
            {
                if (character == null || character is Player) continue;
                var kind = SummonPolicy.Identify(Utils.GetPrefabName(character.gameObject));
                if (kind == SummonKind.Unknown) continue;
                var view = character.GetComponent<ZNetView>();
                if (view == null || !view.IsValid()) continue;
                string following = view.GetZDO().GetString(ZDOVars.s_follow, "");
                bool observed = tracked.TryGetValue(character, out var item);
                if (!SummonPolicy.Belongs(following, name, observed, ambiguous)) continue;
                if (character.IsDead())
                {
                    if (observed && !item.Dead) MarkDead(item, now);
                    if (observed) seen.Add(character);
                    continue;
                }
                if (!observed)
                {
                    item = new SummonState { Character = character, Kind = kind, Order = ++sequence };
                    tracked.Add(character, item);
                }
                seen.Add(character);
                item.DeadUntil = 0;
                item.Health = SummonPolicy.Fraction(character.GetHealth(), character.GetMaxHealth());
                ReadShield(character, item);
            }
            foreach (var pair in tracked)
            {
                var item = pair.Value;
                if (ambiguous) { stale.Add(pair.Key); continue; }
                if (!seen.Contains(pair.Key) && !item.Dead)
                {
                    // A destroyed/unloaded/unsummoned object isn't evidence of death.
                    stale.Add(pair.Key);
                    continue;
                }
                if (item.Dead && now >= item.DeadUntil) { stale.Add(pair.Key); continue; }
                visible.Add(item);
            }
            foreach (var key in stale) tracked.Remove(key);
            visible.Sort((a,b) =>
            {
                int row = SummonPolicy.Row(a.Kind).CompareTo(SummonPolicy.Row(b.Kind));
                if (row != 0) return row;
                int species = a.Kind.CompareTo(b.Kind);
                return species != 0 ? species : a.Order.CompareTo(b.Order);
            });
            return visible;
        }
        private static void MarkDead(SummonState item, float now)
        {
            item.DeadUntil = now + .8f; item.Health = 0;
            item.ShieldPresent = false; item.ShieldKnown = false; item.Shield = 0;
        }
        // Status effects are authoritative on their simulation owner. Do not
        // fabricate barrier durability if those fields are unavailable.
        private static void ReadShield(Character character, SummonState item)
        {
            item.ShieldPresent = false; item.ShieldKnown = false; item.Shield = 0;
            var manager = character.GetSEMan();
            if (manager == null) return;
            foreach (var effect in manager.GetStatusEffects())
            {
                if (!(effect is SE_Shield shield)) continue;
                item.ShieldPresent = true;
                if (ShieldTotal?.GetValue(shield) is float total &&
                    ShieldDamage?.GetValue(shield) is float damage && total > 0 &&
                    !float.IsNaN(total) && !float.IsInfinity(total) &&
                    !float.IsNaN(damage) && !float.IsInfinity(damage))
                {
                    item.ShieldKnown = true;
                    item.Shield = SummonPolicy.Fraction(total - damage, total);
                }
                return;
            }
        }
    }
}
