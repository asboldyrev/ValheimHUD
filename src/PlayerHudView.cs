using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimModCore;
using ValheimModCore.UI;

namespace ValheimHUD
{
    // Original compact Core layout: rectangular resource cards, a framed
    // central power tile and a separate vertical column of meals.
    internal sealed class PlayerHudView : IDisposable
    {
        private UiCanvas canvas;
        private RectTransform vitals,foodRoot,power;
        private Meter health,stamina,eitr,adrenaline,shield;
        private Image powerIcon;
        private TextMeshProUGUI powerTime;
        private readonly ResourceIcons icons=new ResourceIcons();
        private readonly GuardianPowerArt guardianArt=new GuardianPowerArt();
        private readonly List<FoodTile> foods=new List<FoodTile>();
        private TextProbe numberProbe,labelProbe;
        // Never measure on the displayed TMP object: its dimensions, autosize
        // state and processing buffer can depend on the previous render.
        private sealed class TextProbe
        {
            private readonly TextMeshProUGUI probe;
            private readonly Dictionary<string,MeterTextExtent> cache=new Dictionary<string,MeterTextExtent>();
            private float widestDigit,digitHeight;
            internal TextProbe(Transform parent,TextRole role)
            {
                probe=ModCore.UI.Text(parent,"",role,Tone.Ink,TextAlignmentOptions.Center,role==TextRole.Data);
                Ui.Place(probe.rectTransform,Vector2.zero,Vector2.zero,-10000,-10000,2048,2048);
                probe.color=Color.clear;probe.richText=false;probe.raycastTarget=false;
                probe.enableAutoSizing=false;probe.fontSize=MeterTextLayout.ReferenceFont;
                probe.textWrappingMode=TextWrappingModes.NoWrap;
                probe.overflowMode=TextOverflowModes.Overflow;probe.margin=Vector4.zero;
            }
            internal MeterTextExtent Measure(string value)
            {
                if(string.IsNullOrEmpty(value))return default;
                if(cache.TryGetValue(value,out var found))return found;
                // Explicit unconstrained measurement at a constant font size.
                var size=probe.GetPreferredValues(value,32768,32768);
                float w=MeterValue.Finite(size.x)&&size.x>0?size.x:value.Length*MeterTextLayout.ReferenceFont*.65f;
                float h=MeterValue.Finite(size.y)&&size.y>0?size.y:MeterTextLayout.ReferenceFont*1.4f;
                // Preferred metrics alone can underestimate fallback glyphs.
                // Measure the actual character geometry in the same font too.
                Ui.Set(probe,value);
                probe.ForceMeshUpdate(true,true);
                if(TryGlyphBounds(probe,out var lo,out var hi))
                {
                    w=Mathf.Max(w,hi.x-lo.x);h=Mathf.Max(h,hi.y-lo.y);
                }
                found=new MeterTextExtent(w,h);
                if(cache.Count>=512)cache.Clear();
                cache[value]=found;return found;
            }
            internal MeterTextExtent Numeric(string value,int maximumDigits)
            {
                var current=Measure(value);
                if(maximumDigits<=0)return current;
                if(widestDigit<=0)
                {
                    for(int i=0;i<10;i++)
                    {
                        var digit=Measure(i.ToString());
                        widestDigit=Mathf.Max(widestDigit,digit.Width);
                        digitHeight=Mathf.Max(digitHeight,digit.Height);
                    }
                }
                // A changing value must not squeeze or flicker the label.
                return new MeterTextExtent(Mathf.Max(current.Width,widestDigit*maximumDigits),
                    Mathf.Max(current.Height,digitHeight));
            }
        }
        private sealed class Meter
        {
            internal RectTransform Root,Fill,LabelBounds,NumberBounds,IconPlate;
            internal TextMeshProUGUI Label,Number;
            internal bool TextReady,LastLeft;
            internal float LastWidth,LastHeight;
            internal int LastDigits;
            internal MeterLabelMode LastMode;
            internal string LastLabel,LastNumber;
        }
        private sealed class FoodTile
        {
            internal RectTransform Root,Fill;
            internal Image Icon;
            internal TextMeshProUGUI Time;
        }
        internal void Hide()=>canvas?.Visible(false);
        private static string L(string en,string ru,string de)=>ModCore.Translate(en,ru,de);
        private void Ensure()
        {
            if(canvas!=null)return;
            canvas=new UiCanvas("ValheimHUD player",UiLayers.Hud,false);
            vitals=Ui.Node(canvas.Root,"Player resources");
            foodRoot=Ui.Node(canvas.Root,"Food column");
            numberProbe=new TextProbe(canvas.Root,TextRole.Data);
            labelProbe=new TextProbe(canvas.Root,TextRole.Caption);
            health=CreateMeter("Health",ResourceIcon.Health,new Color32(158,47,45,255));
            stamina=CreateMeter("Stamina",ResourceIcon.Stamina,new Color32(168,117,25,255));
            eitr=CreateMeter("Eitr",ResourceIcon.Eitr,new Color32(100,72,160,255));
            adrenaline=CreateMeter("Adrenaline",ResourceIcon.Adrenaline,new Color32(158,74,32,255));
            shield=CreateMeter("Magic barrier",ResourceIcon.Barrier,new Color32(42,112,151,255));
            var u=ModCore.UI;
            power=u.Panel(vitals,"Forsaken power",Surface.Card,1,false);
            var icon=Ui.Node(power,"Native power sprite");
            Ui.Stretch(icon,3,20,3,3);
            powerIcon=icon.gameObject.AddComponent<Image>();powerIcon.preserveAspect=true;powerIcon.raycastTarget=false;
            powerTime=u.Text(power,"",TextRole.Caption,Tone.Ink,TextAlignmentOptions.Center,false);
            
            StyleText(powerTime,14,10);
        }
        private Meter CreateMeter(string name,ResourceIcon kind,Color32 color)
        {
            var u=ModCore.UI;
            var panel=u.Panel(vitals,name,Surface.Card,1,false);
            var track=Solid(panel,"Track",new Color32(21,19,17,255));
            Ui.Stretch(track,2,2,2,2);
            var fill=Solid(track,"Fill",color);
            // Each readout has its own clip region. Even if a font's
            // preferred metrics are inaccurate, its glyphs cannot overlap
            // the other readout or spill out of the track.
            var titleSlot=Ui.Node(panel,"Resource name viewport");
            titleSlot.gameObject.AddComponent<RectMask2D>();
            var numberSlot=Ui.Node(panel,"Resource number viewport");
            numberSlot.gameObject.AddComponent<RectMask2D>();
            var title=u.Text(titleSlot,"",TextRole.Caption,Tone.Ink,TextAlignmentOptions.MidlineLeft,false);
            var value=u.Text(numberSlot,"",TextRole.Data,Tone.Ink,TextAlignmentOptions.MidlineRight,true);
            Ui.Stretch(title.rectTransform);Ui.Stretch(value.rectTransform);
            var iconPlate=u.Panel(vitals,name+" icon",Surface.Card,1,false);
            var node=Ui.Node(iconPlate,"Lucide resource icon");Ui.Stretch(node,2,2,2,2);
            var glyph=node.gameObject.AddComponent<Image>();glyph.sprite=icons.Get(kind);glyph.preserveAspect=true;
            glyph.color=new Color32(250,243,224,255);glyph.raycastTarget=false;
            StyleText(title,14,10);StyleText(value,15,10);
            // Manual fitting below handles both dimensions. Ellipsis can
            // erase an entire single-line string at certain rect heights.
            title.enableAutoSizing=false;value.enableAutoSizing=false;
            title.overflowMode=TextOverflowModes.Overflow;value.overflowMode=TextOverflowModes.Overflow;
            return new Meter{Root=panel,Fill=fill,Label=title,Number=value,LabelBounds=titleSlot,
                NumberBounds=numberSlot,IconPlate=iconPlate};
        }
        private static void StyleText(TextMeshProUGUI label,float size,float min)
        {
            label.fontSize=size;label.enableAutoSizing=true;label.fontSizeMin=min;label.fontSizeMax=size;
            label.textWrappingMode=TextWrappingModes.NoWrap;label.overflowMode=TextOverflowModes.Ellipsis;
            label.margin=Vector4.zero;label.color=new Color32(250,243,224,255);
        }
        private static RectTransform Solid(Transform parent,string name,Color32 color)
        {
            var r=Ui.Node(parent,name);var image=r.gameObject.AddComponent<Image>();
            image.color=color;image.raycastTarget=false;return r;
        }
        private static void Fill(RectTransform rect,float amount,bool mirrored=false)
        {
            amount=Mathf.Clamp01(amount);
            rect.anchorMin=new Vector2(PlayerHudLayout.FillStart(amount,mirrored),0);
            rect.anchorMax=new Vector2(PlayerHudLayout.FillEnd(amount,mirrored),1);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
        }
        private static void Place(RectTransform node,float x,float y,float width,float height)
            =>Ui.Place(node,Vector2.zero,Vector2.zero,x,y,width,height);

        // Keep the number against the inner edge of every bar. No external
        // readout plates, so short capacities stay visually aligned.
        private float DrawMeter(Meter meter,string label,MeterValue value,bool visible,PlayerHudLayout layout,
            bool left,float y,float height,MeterLabelMode mode,string overrideText=null)
        {
            meter.Root.gameObject.SetActive(visible);
            meter.IconPlate.gameObject.SetActive(visible&&mode==MeterLabelMode.Icons);
            if(!visible){meter.TextReady=false;return 0;}
            float width=layout.BarWidth(value.Maximum),x=layout.BarX(width,left);
            string number=overrideText??value.Text;
            Place(meter.Root,x,y,width,height);Fill(meter.Fill,value.Fraction,left);
            int digits=overrideText==null?value.MaximumDigits:0;
            if(!meter.TextReady||meter.LastWidth!=width||meter.LastHeight!=height||
                meter.LastNumber!=number||meter.LastLabel!=label||meter.LastDigits!=digits||
                meter.LastLeft!=left||meter.LastMode!=mode)
            {
                meter.TextReady=LayoutText(meter,label,number,digits,width,height,left,mode);
                meter.LastWidth=width;meter.LastHeight=height;meter.LastNumber=number;
                meter.LastLabel=label;meter.LastDigits=digits;meter.LastLeft=left;meter.LastMode=mode;
            }
            float extent=width;
            if(mode==MeterLabelMode.Icons)
            {
                float size=layout.IconSize;
                float xp=left?x-PlayerHudLayout.IconGap-size:x+extent+PlayerHudLayout.IconGap;
                Place(meter.IconPlate,xp,y+(height-size)*.5f,size,size);
                extent+=PlayerHudLayout.IconGap+size;
            }
            return extent;
        }
        private static bool TryGlyphBounds(TMP_Text text,out Vector2 lo,out Vector2 hi)
        {
            lo=new Vector2(float.PositiveInfinity,float.PositiveInfinity);
            hi=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
            var info=text.textInfo;bool any=false;
            if(info==null||info.characterInfo==null)return false;
            for(int i=0;i<info.characterCount&&i<info.characterInfo.Length;i++)
            {
                var c=info.characterInfo[i];
                if(!c.isVisible)continue;
                var bottomLeft=new Vector2(c.bottomLeft.x,c.bottomLeft.y);
                var topLeft=new Vector2(c.topLeft.x,c.topLeft.y);
                var topRight=new Vector2(c.topRight.x,c.topRight.y);
                var bottomRight=new Vector2(c.bottomRight.x,c.bottomRight.y);
                lo=Vector2.Min(lo,Vector2.Min(Vector2.Min(bottomLeft,topLeft),Vector2.Min(topRight,bottomRight)));
                hi=Vector2.Max(hi,Vector2.Max(Vector2.Max(bottomLeft,topLeft),Vector2.Max(topRight,bottomRight)));
                any=true;
            }
            return any&&MeterValue.Finite(lo.x)&&MeterValue.Finite(lo.y)&&
                MeterValue.Finite(hi.x)&&MeterValue.Finite(hi.y)&&hi.x>lo.x&&hi.y>lo.y;
        }

        // null means that no mesh is available yet (for example during
        // initial canvas activation). Recheck next tick rather than hiding
        // a legitimately fitting label permanently.
        private static bool? InspectText(TextMeshProUGUI text,out Vector2 size)
        {
            size=Vector2.zero;
            if(!text.gameObject.activeInHierarchy)return null;
            text.rectTransform.ForceUpdateRectTransforms();
            text.ForceMeshUpdate(true,true);
            if(!TryGlyphBounds(text,out var lo,out var hi))return null;
            size=hi-lo;
            var r=text.rectTransform.rect;
            return MeterTextLayout.GlyphsFit(lo.x,lo.y,hi.x,hi.y,r.xMin,r.yMin,r.xMax,r.yMax);
        }

        private bool LayoutText(Meter meter,string label,string number,int digits,float width,float height,
            bool left,MeterLabelMode mode)
        {
            Ui.Set(meter.Label,label);Ui.Set(meter.Number,number);
            var numberExtent=numberProbe.Numeric(number,digits);
            var labelExtent=mode==MeterLabelMode.Text?labelProbe.Measure(label):default;
            var layout=new MeterTextLayout(width,height,numberExtent,labelExtent,mode==MeterLabelMode.Text);
            meter.Label.alignment=left?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.MidlineRight;
            meter.Number.alignment=left?TextAlignmentOptions.MidlineRight:TextAlignmentOptions.MidlineLeft;
            float pad=PlayerHudLayout.NumberInset,vpad=MeterTextLayout.VerticalInset;
            float inner=width-2*pad,h=height-2*vpad;
            float n=layout.NumberWidth;
            bool show=layout.ShowLabel,ready=true;
            meter.LabelBounds.gameObject.SetActive(show);
            Place(meter.NumberBounds,left?width-pad-n:pad,vpad,n,h);
            meter.Number.fontSize=layout.NumberFont;

            if(show)
            {
                // Check the actual numerals before giving any space to the
                // name. If the estimated slot is too small, number wins.
                var numberFits=InspectText(meter.Number,out _);
                if(numberFits==false)show=false;
                else if(!numberFits.HasValue)ready=false;
                if(show)
                {
                    Place(meter.LabelBounds,left?pad:pad+n+MeterTextLayout.Gap,
                        vpad,layout.LabelWidth,h);
                    meter.Label.fontSize=layout.LabelFont;
                    var labelFits=InspectText(meter.Label,out var actual);
                    // Height mismatch may be caused by fallback ascenders.
                    // Shrink height only; never let a long name encroach
                    // horizontally on the number, even by a single glyph.
                    if(labelFits==false&&actual.x<=layout.LabelWidth-.5f&&actual.y>0)
                    {
                        float ratio=Mathf.Min(.96f,(h-.8f)/actual.y);
                        meter.Label.fontSize=Mathf.Max(.1f,meter.Label.fontSize*ratio);
                        labelFits=InspectText(meter.Label,out _);
                    }
                    if(labelFits==false)show=false;
                    else if(!labelFits.HasValue)ready=false;
                }
            }
            meter.LabelBounds.gameObject.SetActive(show);
            if(!show)
            {
                // No label: always give the complete inset width to the
                // current value. Fit its real mesh if metrics were off.
                Place(meter.NumberBounds,pad,vpad,inner,h);
                meter.Number.fontSize=layout.NumberFont;
                for(int attempt=0;attempt<5;attempt++)
                {
                    var fits=InspectText(meter.Number,out var actual);
                    if(!fits.HasValue){ready=false;break;}
                    if(fits.Value)break;
                    float ratio=Mathf.Min(.92f,Mathf.Min(
                        (inner-.5f)/Mathf.Max(.1f,actual.x),(h-.5f)/Mathf.Max(.1f,actual.y)));
                    meter.Number.fontSize=Mathf.Max(.1f,meter.Number.fontSize*Mathf.Max(.1f,ratio));
                }
            }
            return ready;
        }

        private FoodTile CreateFood()
        {
            var u=ModCore.UI;
            var tile=u.Panel(foodRoot,"Food slot",Surface.Card,1,false);
            var icon=Ui.Node(tile,"Native item sprite");var picture=icon.gameObject.AddComponent<Image>();
            picture.preserveAspect=true;picture.raycastTarget=false;
            var timer=u.Text(tile,"",TextRole.Caption,Tone.Ink,TextAlignmentOptions.Center,false);
            StyleText(timer,14,8);
            var track=Solid(tile,"Time track",new Color32(14,15,14,255));
            var fill=Solid(track,"Remaining duration",new Color32(192,148,72,255));
            return new FoodTile{Root=tile,Icon=picture,Time=timer,Fill=fill};
        }
        private void DrawFood(PlayerHudData data,int count,float size)
        {
            while(foods.Count<count)foods.Add(CreateFood());
            for(int i=0;i<foods.Count;i++)
            {
                var tile=foods[i];tile.Root.gameObject.SetActive(i<count);
                if(i>=count)continue;
                Place(tile.Root,0,(count-1-i)*(size+PlayerHudLayout.FoodGap),size,size);
                float footer=Mathf.Clamp(size*.29f,12,22);
                Ui.Stretch(tile.Icon.rectTransform,3,footer+3,3,3);
                Place(tile.Time.rectTransform,2,2,size-4,footer);
                Place(tile.Fill.parent as RectTransform,2,1,size-4,2);
                bool present=i<data.Food.Count;
                if(present)
                {
                    var meal=data.Food[i];
                    tile.Icon.sprite=meal.Sprite;tile.Icon.enabled=meal.Sprite!=null;
                    Ui.Set(tile.Time,PlayerHudLayout.Timer(meal.Seconds));
                    Fill(tile.Fill,SummonPolicy.Fraction(meal.Seconds,meal.Duration));
                    Color32 tint=meal.Eitr>meal.Health&&meal.Eitr>meal.Stamina?new Color32(143,104,219,255):
                        meal.Stamina>=meal.Health?new Color32(210,158,50,255):new Color32(202,77,65,255);
                    tile.Fill.GetComponent<Image>().color=tint;tile.Time.color=new Color32(250,243,224,255);
                }
                else
                {
                    tile.Icon.sprite=null;tile.Icon.enabled=false;
                    Ui.Set(tile.Time,"—");Fill(tile.Fill,0);tile.Time.color=new Color32(135,126,108,255);
                }
            }
        }
        // Synchronize food appearance with the native icons while keeping
        // guardian art independent of the hidden UI's color and material.
        internal void SyncNativeArt(PlayerHudData data,Hud hud)
        {
            var nativeFood=PlayerHudData.NativeFoodIcons(hud);
            var nativeTimers=PlayerHudData.NativeFoodTimers(hud);
            for(int i=0;i<foods.Count&&i<data.Food.Count;i++)
            {
                var tile=foods[i];var meal=data.Food[i];
                var original=nativeFood!=null&&i<nativeFood.Count?nativeFood[i] as Image:null;
                var timer=nativeTimers!=null&&i<nativeTimers.Count?nativeTimers[i] as TMP_Text:null;
                if(original!=null&&original.sprite==meal.Sprite)
                {
                    tile.Icon.color=original.color*original.canvasRenderer.GetColor();tile.Icon.material=original.material;
                }
                else
                {
                    // Extra food slots may not have corresponding native icons.
                    // Use the game's own eligibility predicate for their pulse.
                    float alpha=meal.CanEatAgain ? .55f+.45f*(.5f+.5f*Mathf.Cos(Time.time*6)) : 1f;
                    tile.Icon.color=new Color(1,1,1,alpha);tile.Icon.material=null;
                }
                tile.Time.color=timer!=null?timer.color*timer.canvasRenderer.GetColor():new Color(250f/255,243f/255,224f/255,1);
            }
        }
        internal bool Render(PlayerHudData data,int desiredWidth,int desiredHeight,int offsetX,int offsetY,
            int desiredFoodSize,int foodX,int foodY,bool showUnused,bool showShield,MeterLabelMode mode,Rect? quickSlots)
        {
            Ensure();
            float factor=canvas.Scale(ModCore.InterfaceScale);
            float sw=Screen.width/factor,sh=Screen.height/factor;
            float minCenter=PlayerHudLayout.MinimumHalfWidth(desiredHeight);
            if(sw<2*minCenter+8){Hide();return false;}
            float center=Mathf.Clamp(sw*.5f+offsetX,minCenter+4,sw-minCenter-4);
            bool hasShield=showShield&&data.Shield.Present;
            bool hasEitr=data.Eitr.Visible(showUnused),hasAdrenaline=data.Adrenaline.Visible(showUnused);
            float leftMax=Mathf.Max(data.Health.Maximum,Mathf.Max(hasEitr?data.Eitr.Maximum:0,hasShield?data.Shield.Capacity.Maximum:0));
            float rightMax=Mathf.Max(data.Stamina.Maximum,hasAdrenaline?data.Adrenaline.Maximum:0);
            var layout=new PlayerHudLayout(desiredWidth,center-4,sw-center-4,leftMax,rightMax,desiredHeight);
            if(!layout.Fits){Hide();return false;}
            float left=center-layout.CenterX,bottom=Mathf.Max(4,offsetY);
            int count=Math.Max(3,data.Food.Count);
            float size=PlayerHudLayout.FoodSize(count,sh-8,desiredFoodSize);
            if(size<24){Hide();return false;}
            float foodHeight=PlayerHudLayout.FoodHeight(count,size);
            float mealLeft=Mathf.Clamp(foodX,4,sw-size-4),mealBottom=Mathf.Max(4,foodY);
            float leftExtent=0,rightExtent=0;
            leftExtent=Mathf.Max(leftExtent,DrawMeter(health,L("Health","Здоровье","Gesundheit"),data.Health,true,layout,true,layout.PrimaryY,layout.PrimaryHeight,mode));
            leftExtent=Mathf.Max(leftExtent,DrawMeter(eitr,L("Eitr","Эйтр","Eitr"),data.Eitr,hasEitr,layout,true,0,layout.SecondaryHeight,mode));
            rightExtent=Mathf.Max(rightExtent,DrawMeter(stamina,L("Stamina","Выносливость","Ausdauer"),data.Stamina,true,layout,false,layout.PrimaryY,layout.PrimaryHeight,mode));
            rightExtent=Mathf.Max(rightExtent,DrawMeter(adrenaline,L("Adrenaline","Адреналин","Adrenalin"),data.Adrenaline,hasAdrenaline,layout,false,0,layout.SecondaryHeight,mode));
            leftExtent=Mathf.Max(leftExtent,DrawMeter(shield,L("Barrier","Барьер","Barriere"),data.Shield.Capacity,hasShield,layout,true,layout.ShieldY,layout.ShieldHeight,mode,data.Shield.Known?null:"?"));
            // Use actual occupied bounds (not the extra space reserved for
            // narrow numeric labels) when avoiding existing quick slots.
            float actualLeft=left+layout.LeftSide-leftExtent,actualRight=left+layout.RightX+rightExtent;
            if(quickSlots.HasValue)
            {
                var q=quickSlots.Value;
                float ql=q.xMin/factor,qr=q.xMax/factor,qb=q.yMin/factor,qt=q.yMax/factor;
                bottom=PlayerHudLayout.Avoid(actualLeft,actualRight,bottom,bottom+layout.Height,ql,qr,qb,qt,6);
                mealBottom=PlayerHudLayout.Avoid(mealLeft,mealLeft+size,mealBottom,mealBottom+foodHeight,ql,qr,qb,qt,6);
            }
            mealBottom=PlayerHudLayout.Avoid(mealLeft,mealLeft+size,mealBottom,mealBottom+foodHeight,
                actualLeft,actualRight,bottom,bottom+layout.Height,6);
            if(bottom+layout.Height>sh-4||mealBottom+foodHeight>sh-4){Hide();return false;}
            Place(vitals,left,bottom,layout.Width,layout.Height);
            Place(foodRoot,mealLeft,mealBottom,size,foodHeight);
            // Constant size keeps the center and bars stationary when a
            // shield is applied or expires; its top matches the third bar.
            Place(power,layout.PowerX,0,layout.Power,layout.Height);
            float footer=Mathf.Clamp(layout.PrimaryHeight*.56f,16,26);
            Ui.Stretch(powerIcon.rectTransform,4,footer+3,4,4);
            Place(powerTime.rectTransform,4,1,layout.Power-8,footer);
            powerTime.fontSizeMax=Mathf.Clamp(footer-2,12,18);powerTime.fontSizeMin=10;
            powerIcon.sprite=guardianArt.Get(data.PowerIcon,data.PowerCoolingDown,out var tint);
            powerIcon.material=null;powerIcon.color=tint;powerIcon.enabled=data.PowerAvailable;
            Ui.Set(powerTime,data.PowerAvailable?(data.PowerCoolingDown?PlayerHudLayout.Timer(data.PowerCooldown):
                L("Ready","Готово","Bereit")):"—");
            DrawFood(data,count,size);
            canvas.Visible(true);return true;
        }
        public void Dispose()
        {
            canvas?.Dispose();canvas=null;vitals=null;foodRoot=null;power=null;foods.Clear();numberProbe=null;labelProbe=null;icons.Dispose();guardianArt.Dispose();
        }
    }
}
