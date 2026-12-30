using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimHUD
{
    internal sealed class PlayerHudData
    {
        internal MeterValue Health,Stamina,Eitr,Adrenaline;
        internal BarrierValue Shield;
        internal Sprite PowerIcon;
        internal float PowerCooldown;
        internal bool PowerCoolingDown=>PowerCooldown>0;
        internal bool PowerAvailable;
        internal readonly List<Meal> Food=new List<Meal>(3);
        internal struct Meal
        {
            internal Sprite Sprite;
            internal float Seconds,Duration;
            internal float Health,Stamina,Eitr;
            internal bool CanEatAgain;
        }
        // Optional API is resolved once. The rest of the player values use
        // the ordinary getters, so no food or resource mechanics are changed.
        private static readonly MethodInfo AdrenalineValue=AccessTools.Method(typeof(Player),"GetAdrenaline",Type.EmptyTypes);
        private static readonly MethodInfo AdrenalineMax=AccessTools.Method(typeof(Player),"GetMaxAdrenaline",Type.EmptyTypes);
        // Read the selected guardian power independently of its hidden HUD image.
        // The by-ref signature works with both publicized ref and out declarations.
        private static readonly MethodInfo GuardianPower=AccessTools.Method(typeof(Player),"GetGuardianPowerHUD",
            new[]{typeof(StatusEffect).MakeByRefType(),typeof(float).MakeByRefType()});
        private readonly object[] powerArgs=new object[2];
        private static readonly FieldInfo FoodIconField=AccessTools.Field(typeof(Hud),"m_foodIcons");
        private static readonly FieldInfo FoodTimeField=AccessTools.Field(typeof(Hud),"m_foodTime");
        internal bool Read(Player player,Hud hud)
        {
            Health=new MeterValue(player.GetHealth(),player.GetMaxHealth());
            Stamina=new MeterValue(player.GetStamina(),player.GetMaxStamina());
            Eitr=new MeterValue(player.GetEitr(),player.GetMaxEitr());
            Adrenaline=ReadAdrenaline(player);
            Shield=BarrierReader.Read(player);
            Food.Clear();
            var foods=player.GetFoods();
            if(foods==null)return false;
            foreach(var meal in foods)
            {
                if(meal==null||meal.m_item==null||meal.m_item.m_shared==null)return false;
                var shared=meal.m_item.m_shared;
                Food.Add(new Meal{Sprite=meal.m_item.GetIcon(),Seconds=meal.m_time,Duration=shared.m_foodBurnTime,
                    Health=shared.m_food,Stamina=shared.m_foodStamina,Eitr=shared.m_foodEitr,CanEatAgain=meal.CanEatAgain()});
            }
            if(GuardianPower==null)return false;
            powerArgs[0]=null;powerArgs[1]=0f;
            GuardianPower.Invoke(player,powerArgs);
            var effect=powerArgs[0] as StatusEffect;
            PowerIcon=effect!=null?effect.m_icon:null;
            PowerAvailable=PowerIcon!=null;
            PowerCooldown=powerArgs[1] is float remaining&&MeterValue.Finite(remaining)?Math.Max(0,remaining):0;
            return Health.Available&&Stamina.Available&&Eitr.Known&&Adrenaline.Known;
        }
        internal static IList NativeFoodIcons(Hud hud)=>FoodIconField?.GetValue(hud) as IList;
        internal static IList NativeFoodTimers(Hud hud)=>FoodTimeField?.GetValue(hud) as IList;
        private static MeterValue ReadAdrenaline(Player player)
        {
            if(AdrenalineValue==null||AdrenalineMax==null)return default;
            object current=AdrenalineValue.Invoke(player,null), max=AdrenalineMax.Invoke(player,null);
            if(current is float c&&max is float m)return new MeterValue(c,m);
            if(current is int ci&&max is int mi)return new MeterValue(ci,mi);
            return default;
        }
    }
}
