using System;
using System.Collections.Generic;

namespace ValheimHUD
{
    internal sealed class EnemyHudData
    {
        internal string Name;
        internal int Level;
        internal MeterValue Health;
        internal BarrierValue Barrier;
        internal bool Alerted,Aware;
        internal readonly List<Modifier> Modifiers=new List<Modifier>(8);
        internal readonly StatusEffectData Effects=new StatusEffectData();
        internal struct Modifier
        {
            internal EnemyDamage Damage;
            internal float Factor;
        }
        private static readonly HitData.DamageType[] DamageTypes={
            HitData.DamageType.Slash,HitData.DamageType.Blunt,HitData.DamageType.Pierce,HitData.DamageType.Fire,
            HitData.DamageType.Frost,HitData.DamageType.Lightning,HitData.DamageType.Poison,HitData.DamageType.Spirit
        };
        internal bool Read(Character character,bool details,bool barrier,bool modifiers,bool effects,Action<string> warn)
        {
            Health=new MeterValue(character.GetHealth(),character.GetMaxHealth());
            if(!Health.Available)return false;
            Name=character.GetHoverName();
            if(Localization.instance!=null)Name=Localization.instance.Localize(Name);
            if(string.IsNullOrEmpty(Name))return false;
            Level=character.GetLevel();
            Barrier=default;Modifiers.Clear();Effects.Clear();
            if(barrier)
            {
                try{if(character.GetSEMan()!=null)Barrier=BarrierReader.Read(character);}
                catch(Exception e){warn("Enemy barrier data unavailable: "+e.Message);}
            }
            if(details&&modifiers)
            {
                try
                {
                    // A null weak spot asks for the character's current
                    // ordinary body profile, including local status modifiers.
                    var profile=character.GetDamageModifiers(null);
                    for(int i=0;i<DamageTypes.Length;i++)
                        if(EnemyHudPolicy.TryMultiplier(profile.GetModifier(DamageTypes[i]).ToString(),out var factor))
                            Modifiers.Add(new Modifier{Damage=(EnemyDamage)i,Factor=factor});
                    Modifiers.Sort((a,b)=>{int order=b.Factor.CompareTo(a.Factor);return order!=0?order:a.Damage.CompareTo(b.Damage);});
                }
                catch(Exception e){Modifiers.Clear();warn("Enemy resistance data unavailable: "+e.Message);}
            }
            if(details&&effects)
            {
                try{if(!Effects.Read(character,true))Effects.Clear();}
                catch(Exception e){Effects.Clear();warn("Enemy status effect data unavailable: "+e.Message);}
            }
            return true;
        }
    }
}
