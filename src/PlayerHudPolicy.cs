using System;

namespace ValheimHUD
{
    internal readonly struct MeterValue
    {
        internal readonly float Current, Maximum;
        internal readonly bool Known;
        internal MeterValue(float current,float maximum)
        {
            Known=Finite(current)&&Finite(maximum)&&maximum>=0;
            Maximum=Known?maximum:0;
            Current=Known?Math.Max(0,Math.Min(current,maximum)):0;
        }
        internal float Fraction=>SummonPolicy.Fraction(Current,Maximum);
        internal bool Available=>Known&&Maximum>0;
        internal bool Visible(bool showUnused)=>Available||(Known&&showUnused);
        internal static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        internal string Text=>Known?Number(Current)+" / "+Number(Maximum):"—";
        private static string Number(float value)=>Math.Ceiling(value).ToString("0");
    }
    internal readonly struct BarrierValue
    {
        internal readonly bool Present,Known;
        internal readonly MeterValue Capacity;
        internal BarrierValue(bool present,float total,float damage)
        {
            Present=present;
            Known=present&&MeterValue.Finite(total)&&MeterValue.Finite(damage)&&total>0;
            Capacity=Known?new MeterValue(total-damage,total):default;
        }
    }
    internal readonly struct PlayerHudLayout
    {
        internal const float Gap=8, Power=64, PrimaryHeight=28, SecondaryHeight=22, ShieldHeight=20;
        internal const float SecondaryY=0, PrimaryY=26, ShieldY=58, Height=78;
        internal const float FoodGap=4;
        internal readonly float BarWidth;
        internal PlayerHudLayout(float desiredWidth,float available)
        {
            BarWidth=Math.Max(0,Math.Min(desiredWidth,(available-Power-2*Gap)/2));
        }
        internal bool Fits=>BarWidth>=128;
        internal float Width=>2*BarWidth+Power+2*Gap;
        internal float PowerX=>BarWidth+Gap;
        internal float RightX=>PowerX+Power+Gap;
        internal static float FoodWidth(int count,float size)=>count>0?count*size+(count-1)*FoodGap:0;
        internal static float FoodSize(int count,float width,float desired)
            =>count>0?Math.Max(0,Math.Min(desired,(width-(count-1)*FoodGap)/count)):desired;
        internal static bool Overlap(float a0,float a1,float b0,float b1)=>a0<b1&&b0<a1;
        internal static float Avoid(float left,float right,float bottom,float top,
            float obstacleLeft,float obstacleRight,float obstacleBottom,float obstacleTop,float gap)
            =>Overlap(left,right,obstacleLeft,obstacleRight)&&Overlap(bottom,top,obstacleBottom,obstacleTop)
                ?obstacleTop+gap:bottom;
        internal static string Timer(float seconds)
        {
            if(!MeterValue.Finite(seconds)||seconds<=0)return "0:00";
            // Avoid overflow for unusually long modded foods.
            int t=(int)Math.Min(int.MaxValue,Math.Ceiling((double)seconds));
            return (t/60).ToString()+":"+(t%60).ToString("00");
        }
    }
}
