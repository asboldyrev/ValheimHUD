using System;
using System.Collections.Generic;

namespace ValheimHUD
{
    // Screen-space rectangles, bottom-left coordinates. Pure so we can
    // verify docking without Unity, including multiple occupied panels.
    internal readonly struct HintRect
    {
        internal readonly float X,Y,W,H;
        internal HintRect(float x,float y,float w,float h){X=x;Y=y;W=w;H=h;}
        internal float Right=>X+W;
        internal float Top=>Y+H;
        internal bool Overlaps(HintRect other,float gap)
            =>X<other.Right+gap&&Right>other.X-gap&&Y<other.Top+gap&&Top>other.Y-gap;
        internal HintRect At(float x,float y)=>new HintRect(x,y,W,H);
    }
    internal static class HintDockPolicy
    {
        internal const int DefaultPercent=65,MinPercent=50,MaxPercent=100;
        private static float Clamp(float value,float min,float max)=>Math.Max(min,Math.Min(max,value));
        internal static float Scale(int percent,float width,float height,float sw,float sh,float margin)
        {
            float requested=Clamp(percent,MinPercent,MaxPercent)/100f;
            // Do not enlarge a row to fit; automatically compact very wide
            // contexts further when needed, but keep a readable lower limit.
            return Math.Min(requested,Math.Max(MinPercent/100f,FitScale(width,height,sw,sh,margin)));
        }
        internal static HintRect PreserveAnchor(HintRect native,HintRect scaled,float screenWidth)
        {
            float left=native.X,right=screenWidth-native.Right;
            // Centered native rows stay centered. Otherwise keep the near
            // screen edge, even when the native transform has a different pivot.
            float x=Math.Abs(left-right)<=screenWidth*.02f
                ?native.X+(native.W-scaled.W)*.5f
                :left<right?native.X:native.Right-scaled.W;
            return scaled.At(x,native.Y);
        }
        internal static float FitScale(float width,float height,float sw,float sh,float margin)
        {
            if(width<=0||height<=0)return 1;
            return Math.Max(0,Math.Min(1,Math.Min((sw-2*margin)/width,(sh-2*margin)/height)));
        }
        // Keep the native location if possible. Prefer the lowest available
        // lane, then the x coordinate nearest the native hint row.
        internal static bool TryDock(HintRect wanted,float sw,float sh,float margin,float gap,
            IReadOnlyList<HintRect> obstacles,out HintRect result)
        {
            result=wanted;
            if(wanted.W<=0||wanted.H<=0||wanted.W>sw-2*margin||wanted.H>sh-2*margin)return false;
            float maxX=sw-margin-wanted.W,maxY=sh-margin-wanted.H;
            float px=Clamp(wanted.X,margin,maxX),py=Clamp(wanted.Y,margin,maxY);
            var initial=wanted.At(px,py);
            bool initialFree=true;
            foreach(var obstacle in obstacles)
                if(initial.Overlaps(obstacle,gap)){initialFree=false;break;}
            if(initialFree){result=initial;return true;}
            bool found=false;float bestY=float.PositiveInfinity,bestDx=float.PositiveInfinity;
            // Each free rectangle begins at a screen/obstacle edge or the
            // original anchor. Evaluate both sides of obstacles, not only
            // moving vertically above the entire player HUD.
            for(int j=-1;j<obstacles.Count;j++)
            {
                float y=j<0?py:obstacles[j].Top+gap;
                if(y<py||y>maxY||found&&y>bestY+.01f)continue;
                for(int i=-3;i<obstacles.Count*2;i++)
                {
                    float x=i==-3?px:i==-2?margin:i==-1?maxX:
                        i%2==0?obstacles[i/2].X-gap-wanted.W:obstacles[i/2].Right+gap;
                    if(x<margin||x>maxX)continue;
                    var proposed=wanted.At(x,y);bool free=true;
                    foreach(var obstacle in obstacles)
                        if(proposed.Overlaps(obstacle,gap)){free=false;break;}
                    if(!free)continue;
                    float dx=Math.Abs(x-px);
                    if(!found||y<bestY-.01f||(Math.Abs(y-bestY)<.01f&&dx<bestDx))
                    {result=proposed;bestY=y;bestDx=dx;found=true;}
                }
            }
            return found;
        }
    }
}
