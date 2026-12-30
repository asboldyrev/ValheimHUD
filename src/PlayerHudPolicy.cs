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
    internal enum MeterLabelMode { Text, Icons }

    internal readonly struct PlayerHudLayout
    {
        internal const float Gap=8, Power=92, PrimaryHeight=28, SecondaryHeight=22, ShieldHeight=20;
        internal const float SecondaryY=0, PrimaryY=26, ShieldY=58, Height=78;
        internal const float FoodGap=4, DefaultFoodSize=64, ReferenceCapacity=200;
        internal const float MinTrack=6, IconSize=22, IconGap=4, OuterReserve=124;
        internal readonly float UnitsPerPoint,LeftMax,RightMax,LeftSide,RightSide;
        internal PlayerHudLayout(float desiredWidth,float leftAvailable,float rightAvailable,float leftCapacity,float rightCapacity)
        {
            LeftMax=Math.Max(0,leftCapacity);RightMax=Math.Max(0,rightCapacity);
            float le=Math.Max(0,leftAvailable-Power/2-Gap-OuterReserve);
            float re=Math.Max(0,rightAvailable-Power/2-Gap-OuterReserve);
            UnitsPerPoint=Math.Max(0,Math.Min(desiredWidth/ReferenceCapacity,
                Math.Min(LeftMax>0?le/LeftMax:float.MaxValue,RightMax>0?re/RightMax:float.MaxValue)));
            LeftSide=BarWidth(LeftMax)+OuterReserve;RightSide=BarWidth(RightMax)+OuterReserve;
        }
        internal bool Fits=>UnitsPerPoint>0;
        internal float Width=>LeftSide+RightSide+Power+2*Gap;
        internal float PowerX=>LeftSide+Gap;
        internal float RightX=>PowerX+Power+Gap;
        internal float CenterX=>PowerX+Power/2;
        internal float BarWidth(float maximum)=>Math.Max(MinTrack,Math.Max(0,maximum)*UnitsPerPoint);
        internal float BarX(float width,bool left)=>left?LeftSide-width:RightX;
        internal static bool NumberFits(float barWidth,float measuredNumber)=>barWidth>=measuredNumber+8;
        internal static bool LabelFits(float barWidth,float numberWidth,float labelWidth)
            =>barWidth>=numberWidth+labelWidth+18;
        internal static float FillStart(float fraction,bool left)=>left?1-fraction:0;
        internal static float FillEnd(float fraction,bool left)=>left?1:fraction;
        internal static float FoodHeight(int count,float size)=>count>0?count*size+(count-1)*FoodGap:0;
        internal static float FoodSize(int count,float height,float desired)
            =>count>0?Math.Max(0,Math.Min(desired,(height-(count-1)*FoodGap)/count)):desired;
        internal static bool Overlap(float a0,float a1,float b0,float b1)=>a0<b1&&b0<a1;
        internal static float Avoid(float left,float right,float bottom,float top,
            float obstacleLeft,float obstacleRight,float obstacleBottom,float obstacleTop,float gap)
            =>Overlap(left,right,obstacleLeft,obstacleRight)&&Overlap(bottom,top,obstacleBottom,obstacleTop)
                ?obstacleTop+gap:bottom;
        internal static string Timer(float seconds)
        {
            if(!MeterValue.Finite(seconds)||seconds<=0)return "0:00";
            int t=(int)Math.Min(int.MaxValue,Math.Ceiling((double)seconds));
            return (t/60).ToString()+":"+(t%60).ToString("00");
        }
    }
}
