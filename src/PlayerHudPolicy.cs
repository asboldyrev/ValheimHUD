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
        internal string Text=>Known?Number(Current):"—";
        internal int MaximumDigits=>Known?Number(Maximum).Length:0;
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

    // All metrics are measured using an independent, fixed-size TMP probe.
    // Fitting is deterministic and never relies on the live mesh/ellipsis.
    internal readonly struct MeterTextExtent
    {
        internal readonly float Width,Height;
        internal MeterTextExtent(float width,float height)
        {
            Width=Math.Max(0,width);Height=Math.Max(0,height);
        }
    }

    internal readonly struct MeterTextLayout
    {
        internal const float ReferenceFont=18, VerticalInset=1, Gap=6, WidthGuard=4;
        internal readonly float NumberFont,LabelFont,NumberWidth,LabelWidth;
        internal readonly bool ShowLabel;
        internal MeterTextLayout(float width,float height,MeterTextExtent number,MeterTextExtent label,bool wantsLabel)
        {
            float innerWidth=Math.Max(1,width-2*PlayerHudLayout.NumberInset);
            float innerHeight=Math.Max(1,height-2*VerticalInset);
            NumberFont=Fit(number,PlayerHudLayout.NumberFont(height),innerWidth-WidthGuard,innerHeight);
            float numberSlot=Math.Min(innerWidth,(float)Math.Ceiling(number.Width*NumberFont/ReferenceFont+WidthGuard));
            float availableLabel=Math.Max(0,innerWidth-numberSlot-Gap);
            // Keep the label at its height-limited size. Do not squeeze a
            // long name into the numeric slot; hide it cleanly instead.
            LabelFont=Fit(label,Math.Min(16,PlayerHudLayout.NumberFont(height)),float.MaxValue,innerHeight);
            float neededLabel=label.Width*LabelFont/ReferenceFont+WidthGuard;
            ShowLabel=wantsLabel&&label.Width>0&&availableLabel>=neededLabel;
            NumberWidth=ShowLabel?numberSlot:innerWidth;
            LabelWidth=ShowLabel?availableLabel:0;
        }
        // Runtime glyph bounds are checked in the text component's local
        // coordinates after TMP generates the actual mesh.
        internal static bool GlyphsFit(float minX,float minY,float maxX,float maxY,
            float left,float bottom,float right,float top)
        {
            const float tolerance=.25f;
            return MeterValue.Finite(minX)&&MeterValue.Finite(minY)&&MeterValue.Finite(maxX)&&MeterValue.Finite(maxY)&&
                maxX>minX&&maxY>minY&&minX>=left-tolerance&&maxX<=right+tolerance&&
                minY>=bottom-tolerance&&maxY<=top+tolerance;
        }
        private static float Fit(MeterTextExtent text,float preferred,float width,float height)
        {
            float w=text.Width>0?Math.Max(0,width)*ReferenceFont/text.Width:preferred;
            float h=text.Height>0?Math.Max(0,height)*ReferenceFont/text.Height:preferred;
            // Keep a finite positive font size, even for unusually long modded
            // values. Real HUD tracks have at least 20 logical text units.
            return Math.Max(.1f,Math.Min(preferred,Math.Min(w,h)));
        }
    }


    internal readonly struct PlayerHudLayout
    {
        internal const float Gap=8, RowGap=4, DefaultPrimaryHeight=36, MinPrimaryHeight=24, MaxPrimaryHeight=48;
        internal const float FoodGap=4, DefaultFoodSize=64, ReferenceCapacity=200;
        internal const float MinTrack=36, IconGap=4, NumberInset=8;
        internal readonly float UnitsPerPoint,LeftMax,RightMax,LeftSide,RightSide;
        internal readonly float PrimaryHeight,SecondaryHeight,ShieldHeight,PrimaryY,ShieldY,Height,Power,IconSize,OuterReserve;
        private readonly bool hasRoom;
        internal PlayerHudLayout(float desiredWidth,float leftAvailable,float rightAvailable,float leftCapacity,float rightCapacity,
            float primaryHeight=DefaultPrimaryHeight)
        {
            PrimaryHeight=Math.Max(MinPrimaryHeight,Math.Min(MaxPrimaryHeight,primaryHeight));
            SecondaryHeight=Secondary(PrimaryHeight);ShieldHeight=Shield(PrimaryHeight);
            PrimaryY=SecondaryHeight+RowGap;ShieldY=PrimaryY+PrimaryHeight+RowGap;
            Height=ShieldY+ShieldHeight;Power=PowerWidth(PrimaryHeight);
            IconSize=ShieldHeight;OuterReserve=IconSize+IconGap;
            LeftMax=Math.Max(0,leftCapacity);RightMax=Math.Max(0,rightCapacity);
            float le=Math.Max(0,leftAvailable-Power/2-Gap-OuterReserve);
            float re=Math.Max(0,rightAvailable-Power/2-Gap-OuterReserve);
            hasRoom=le>=MinTrack&&re>=MinTrack;
            UnitsPerPoint=Math.Max(0,Math.Min(desiredWidth/ReferenceCapacity,
                Math.Min(LeftMax>0?le/LeftMax:float.MaxValue,RightMax>0?re/RightMax:float.MaxValue)));
            LeftSide=Math.Max(MinTrack,LeftMax*UnitsPerPoint)+OuterReserve;
            RightSide=Math.Max(MinTrack,RightMax*UnitsPerPoint)+OuterReserve;
        }
        private static float Secondary(float height)=>(float)Math.Round(height*.8f);
        private static float Shield(float height)=>(float)Math.Round(height*.72f);
        private static float PowerWidth(float height)=>(float)Math.Round((height+Secondary(height)+Shield(height)+2*RowGap)*92f/78f);
        internal static float MinimumHalfWidth(float primaryHeight)=>PowerWidth(primaryHeight)/2+Gap+Shield(primaryHeight)+IconGap+MinTrack;
        internal bool Fits=>hasRoom&&UnitsPerPoint>0;
        internal float Width=>LeftSide+RightSide+Power+2*Gap;
        internal float PowerX=>LeftSide+Gap;
        internal float RightX=>PowerX+Power+Gap;
        internal float CenterX=>PowerX+Power/2;
        // A minimum legible track is used only below the ordinary base HP width.
        internal float BarWidth(float maximum)=>Math.Max(MinTrack,Math.Max(0,maximum)*UnitsPerPoint);
        internal float BarX(float width,bool left)=>left?LeftSide-width:RightX;
        internal static float NumberFont(float height)=>Math.Max(12,Math.Min(18,height-8));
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
