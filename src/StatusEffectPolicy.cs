using System;
using System.Collections.Generic;

namespace ValheimHUD
{
    internal enum EffectTone { Neutral, Beneficial, Harmful }
    internal static class StatusEffectPolicy
    {
        internal const int DefaultSize=64, MinSize=32, MaxSize=96, DefaultGap=4, DefaultColumns=8;
        internal const int DefaultX=0, DefaultY=88, MinRenderSize=24;
        private static readonly HashSet<string> Harmful=new HashSet<string>(StringComparer.Ordinal)
        {
            "burning","poison","frost","wet","cold","freezing","smoked","smoke","sick","encumbered",
            "tared","tarred","slimed","stagger","staggered","bleeding","bleed","weak","weakened"
        };
        private static readonly HashSet<string> Beneficial=new HashSet<string>(StringComparer.Ordinal)
        {
            "rested","resting","shelter","fire","warm","shield","magicbarrier","featherfall",
            "wisplight","megingjord","wishbone","light","eikthyr","elder","bonemass","moder","yagluth","queen","fader"
        };
        private static string Key(string value)
        {
            if(string.IsNullOrEmpty(value))return "";
            var s=value.Trim().Replace("(Clone)","").ToLowerInvariant();
            if(s.StartsWith("$"))s=s.Substring(1);
            if(s.StartsWith("se_"))s=s.Substring(3);
            if(s.EndsWith("_name",StringComparison.Ordinal))s=s.Substring(0,s.Length-5);
            return s.Replace("_","").Replace("-","").Replace(" ","");
        }
        // Never derive polarity from localized display text or guess that
        // every unknown (including modded) effect is a bonus or a penalty.
        internal static EffectTone Classify(string id,string nameToken,string type,string category)
        {
            string tag=Key(category);
            if(tag=="debuff"||tag=="negative"||tag=="harmful")return EffectTone.Harmful;
            if(tag=="buff"||tag=="positive"||tag=="beneficial")return EffectTone.Beneficial;
            string a=Key(id),b=Key(nameToken),c=Key(type);
            if(Harmful.Contains(a)||Harmful.Contains(b)||Harmful.Contains(c))return EffectTone.Harmful;
            if(Beneficial.Contains(a)||Beneficial.Contains(b)||Beneficial.Contains(c)||
                a.StartsWith("gp",StringComparison.Ordinal)&&id!=null&&id.StartsWith("GP_",StringComparison.OrdinalIgnoreCase))
                return EffectTone.Beneficial;
            return EffectTone.Neutral;
        }
        internal static bool IsHarmful(EffectTone tone)=>tone==EffectTone.Harmful;
        internal static bool SeparateRow(EffectTone tone,bool separate)=>separate&&IsHarmful(tone);
    }

    internal readonly struct EffectTiming
    {
        internal readonly bool Known;
        internal readonly float Remaining,Fraction;
        internal EffectTiming(float duration,float elapsed)
        {
            Known=MeterValue.Finite(duration)&&duration>0&&MeterValue.Finite(elapsed);
            Remaining=Known?Math.Max(0,Math.Min(duration,duration-elapsed)):0;
            Fraction=Known?SummonPolicy.Fraction(Remaining,duration):0;
        }
        internal string Text=>Known?PlayerHudLayout.Timer(Remaining):"";
    }

    // Rows are centered independently. Positive and unknown effects share
    // the first group; harmful effects start a separate row group.
    internal readonly struct EffectGridLayout
    {
        internal readonly bool Fits;
        internal readonly int Columns,FirstCount,SecondCount,FirstRows,SecondRows;
        internal readonly float Size,Gap,Width,Height;
        private static int Rows(int count,int columns)=>count==0?0:1+(count-1)/columns;
        internal EffectGridLayout(int first,int second,int columns,float desired,float gap,float availableWidth,float availableHeight)
        {
            FirstCount=Math.Max(0,first);SecondCount=Math.Max(0,second);
            Gap=Math.Max(0,gap);Columns=1;Size=Width=Height=0;FirstRows=SecondRows=0;Fits=false;
            if(FirstCount==0&&SecondCount==0){Fits=true;return;}
            if(!MeterValue.Finite(availableWidth)||!MeterValue.Finite(availableHeight)||
                availableWidth<StatusEffectPolicy.MinRenderSize||availableHeight<StatusEffectPolicy.MinRenderSize)return;
            int requested=Math.Max(1,Math.Min(16,columns));
            float upper=Math.Min(StatusEffectPolicy.MaxSize,Math.Min(desired,Math.Min(availableWidth,availableHeight)));
            for(float size=upper;size>=StatusEffectPolicy.MinRenderSize;size-=1)
            {
                int cols=Math.Max(1,Math.Min(requested,(int)Math.Floor((availableWidth+Gap)/(size+Gap))));
                int a=Rows(FirstCount,cols),b=Rows(SecondCount,cols);
                int rows=a+b;
                float height=rows*size+Math.Max(0,rows-1)*Gap+(a>0&&b>0?Gap:0);
                if(height>availableHeight+.001f)continue;
                Columns=cols;Size=size;FirstRows=a;SecondRows=b;Height=height;
                Width=SummonPolicy.RowWidth(Math.Min(cols,Math.Max(FirstCount,SecondCount)),size,Gap);
                Fits=true;return;
            }
        }
        internal int CountInRow(bool harmful,int index)
        {
            int count=harmful?SecondCount:FirstCount;
            return Math.Min(Columns,count-index/Columns*Columns);
        }
        internal float X(bool harmful,int index)
        {
            float width=SummonPolicy.RowWidth(CountInRow(harmful,index),Size,Gap);
            return -width*.5f+(index%Columns)*(Size+Gap);
        }
        internal float Y(bool harmful,int index)
            => -(index/Columns+(harmful?FirstRows:0))*(Size+Gap)-(harmful&&FirstRows>0?Gap:0);
    }
}
