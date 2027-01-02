using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ValheimHUD
{
    internal sealed class StatusEffectData
    {
        private static readonly MethodInfo Fill=AccessTools.Method(typeof(SEMan),"GetHUDStatusEffects",new[]{typeof(List<StatusEffect>)});
        private static readonly MethodInfo Get=AccessTools.Method(typeof(SEMan),"GetHUDStatusEffects",Type.EmptyTypes);
        private static readonly MethodInfo IconText=AccessTools.Method(typeof(StatusEffect),"GetIconText",Type.EmptyTypes);
        private static readonly FieldInfo Ttl=AccessTools.Field(typeof(StatusEffect),"m_ttl");
        private static readonly FieldInfo Time=AccessTools.Field(typeof(StatusEffect),"m_time");
        private static readonly FieldInfo Name=AccessTools.Field(typeof(StatusEffect),"m_name");
        private static readonly FieldInfo Category=AccessTools.Field(typeof(StatusEffect),"m_category");
        private readonly List<StatusEffect> native=new List<StatusEffect>();
        internal readonly List<Entry> Entries=new List<Entry>();
        internal struct Entry
        {
            internal StatusEffect Effect;
            internal Sprite Sprite;
            internal EffectTone Tone;
            internal EffectTiming Timing;
            internal string Footer;
        }
        internal void Clear(){native.Clear();Entries.Clear();}
        internal bool Read(Character character,bool allVisibleIcons=false)
        {
            Clear();
            var manager=character.GetSEMan();
            if(manager==null)return false;
            // Use the game's HUD-filtered list, not every effect in SEMan.
            // If that contract is unavailable, leave vanilla visible.
            if(allVisibleIcons)
            {
                foreach(var effect in manager.GetStatusEffects())if(effect!=null&&effect.m_icon!=null)native.Add(effect);
            }
            else if(Fill!=null)Fill.Invoke(manager,new object[]{native});
            else if(Get!=null&&Get.Invoke(manager,null) is IEnumerable<StatusEffect> effects)native.AddRange(effects);
            else return false;
            foreach(var effect in native)
            {
                if(effect==null||effect.m_icon==null)return false;
                var timing=Ttl?.GetValue(effect) is float total&&Time?.GetValue(effect) is float elapsed?
                    new EffectTiming(total,elapsed):default;
                string nativeText=IconText?.Invoke(effect,null) as string;
                if(!string.IsNullOrEmpty(nativeText)&&Localization.instance!=null)
                    nativeText=Localization.instance.Localize(nativeText);
                // Preserve game-specific counters/comfort and other icon text.
                // For ordinary timed effects the game's own time text is used;
                // the duration bar is present only for known finite timers.
                string footer=string.IsNullOrWhiteSpace(nativeText)?timing.Text:nativeText.Trim();
                Entries.Add(new Entry{Effect=effect,Sprite=effect.m_icon,Timing=timing,Footer=footer,
                    Tone=StatusEffectPolicy.Classify(effect.name,Name?.GetValue(effect) as string,
                        effect.GetType().Name,Category?.GetValue(effect)?.ToString())});
            }
            return true;
        }
    }
}
