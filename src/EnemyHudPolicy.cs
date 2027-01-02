using System;
using System.Globalization;

namespace ValheimHUD
{
    internal enum EnemyDamage { Slash,Blunt,Pierce,Fire,Frost,Lightning,Poison,Spirit }
    internal enum EnemyResistanceTone { Neutral,Weak,Resistant,VeryResistant,Immune }
    internal static class EnemyHudPolicy
    {
        internal const int DefaultWidth=240,MinWidth=160,MaxWidth=400;
        // Exact vanilla enum names; never pretend an unfamiliar modded
        // modifier is normal damage. These are resistance factors, not final
        // hit damage (which also depends on weak spots, armor, etc.).
        internal static bool TryMultiplier(string modifier,out float value)
        {
            switch(modifier)
            {
                case "Normal": value=1;return true;
                case "SlightlyResistant": value=.75f;return true;
                case "Resistant": value=.5f;return true;
                case "VeryResistant": value=.25f;return true;
                case "SlightlyWeak": value=1.25f;return true;
                case "Weak": value=1.5f;return true;
                case "VeryWeak": value=2;return true;
                case "Immune": case "Ignore": value=0;return true;
                default:value=0;return false;
            }
        }
        internal static string Multiplier(float value)=>"×"+value.ToString("0.##",CultureInfo.InvariantCulture);
        internal static EnemyResistanceTone Tone(float value)
            =>value==0?EnemyResistanceTone.Immune:value>1?EnemyResistanceTone.Weak:
                value<=.25f?EnemyResistanceTone.VeryResistant:value<1?EnemyResistanceTone.Resistant:EnemyResistanceTone.Neutral;
        internal static bool Include(float value,bool showNeutral)=>showNeutral||value!=1;
        internal static string Stars(int level)
        {
            int stars=Math.Max(0,level-1);
            return stars==0?"":stars<=3?new string('★',stars):"★×"+stars.ToString(CultureInfo.InvariantCulture);
        }
        internal static bool Details(bool onlyTarget,bool hovered,bool boss,int visibleCount)
            =>!onlyTarget||hovered||boss||visibleCount==1;
        internal static string Health(MeterValue value)=>value.Known?value.Text+" / "+new MeterValue(value.Maximum,value.Maximum).Text:"";
    }
    internal readonly struct EnemyCardLayout
    {
        internal const float Pad=4,Gap=3,TitleHeight=21,HealthHeight=20,ShieldHeight=13,ModifierTextWidth=56,ModifierHeight=23,ModifierIconSize=17,EffectSize=36;
        internal readonly float Width,Height,ModifierWidth;
        internal readonly int ModColumns,EffectColumns,ModRows,EffectRows;
        internal readonly float ShieldY,ModifierY,EffectY;
        internal EnemyCardLayout(float desiredWidth,float availableWidth,bool boss,bool shield,int modifiers,int effects,bool showMultipliers)
        {
            Width=Math.Max(0,Math.Min(availableWidth,boss?desiredWidth*1.6f:desiredWidth));
            float inner=Math.Max(0,Width-2*Pad);
            ModifierWidth=showMultipliers?ModifierTextWidth:ModifierHeight;
            ModColumns=Math.Max(1,(int)Math.Floor((inner+Gap)/(ModifierWidth+Gap)));
            EffectColumns=Math.Max(1,(int)Math.Floor((inner+Gap)/(EffectSize+Gap)));
            ModRows=Rows(modifiers,ModColumns);EffectRows=Rows(effects,EffectColumns);
            float y=Pad+TitleHeight+Gap+HealthHeight;
            ShieldY=y+Gap;
            if(shield)y=ShieldY+ShieldHeight;
            ModifierY=y+Gap;
            if(ModRows>0)y=ModifierY+ModRows*(ModifierHeight+Gap)-Gap;
            EffectY=y+Gap;
            if(EffectRows>0)y=EffectY+EffectRows*(EffectSize+Gap)-Gap;
            Height=y+Pad;
        }
        private static int Rows(int count,int columns)=>count<=0?0:1+(count-1)/columns;
        internal float CenteredX(int index,int total,int columns,float cell)
        {
            int count=Math.Min(columns,total-index/columns*columns);
            return (Width-count*cell-(count-1)*Gap)*.5f+index%columns*(cell+Gap);
        }
        internal float ModX(int index,int total)=>CenteredX(index,total,ModColumns,ModifierWidth);
        internal float ModY(int index)=>ModifierY+index/ModColumns*(ModifierHeight+Gap);
        internal float EffectX(int index,int total)=>CenteredX(index,total,EffectColumns,EffectSize);
        internal float EffectTop(int index)=>EffectY+index/EffectColumns*(EffectSize+Gap);
    }
}
