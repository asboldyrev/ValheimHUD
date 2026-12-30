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
    // central power tile and a separate horizontal row of meals.
    internal sealed class PlayerHudView : IDisposable
    {
        private UiCanvas canvas;
        private RectTransform vitals,foodRoot,power;
        private Meter health,stamina,eitr,adrenaline,shield;
        private Image powerIcon;
        private TextMeshProUGUI powerTime;
        private readonly List<FoodTile> foods=new List<FoodTile>();
        private sealed class Meter
        {
            internal RectTransform Root,Fill,LabelBounds,NumberBounds;
            internal TextMeshProUGUI Label,Number;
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
            foodRoot=Ui.Node(canvas.Root,"Food row");
            health=CreateMeter("Health",new Color32(158,47,45,255));
            stamina=CreateMeter("Stamina",new Color32(168,117,25,255));
            eitr=CreateMeter("Eitr",new Color32(100,72,160,255));
            adrenaline=CreateMeter("Adrenaline",new Color32(158,74,32,255));
            shield=CreateMeter("Magic barrier",new Color32(42,112,151,255));
            var u=ModCore.UI;
            power=u.Panel(vitals,"Forsaken power",Surface.Card,1,false);
            var icon=Ui.Node(power,"Native power sprite");
            Ui.Stretch(icon,3,17,3,3);
            powerIcon=icon.gameObject.AddComponent<Image>();powerIcon.preserveAspect=true;powerIcon.raycastTarget=false;
            powerTime=u.Text(power,"",TextRole.Caption,Tone.Ink,TextAlignmentOptions.Center,false);
            Ui.Place(powerTime.rectTransform,new Vector2(.5f,0),new Vector2(.5f,0),0,1,PlayerHudLayout.Power-4,17);
            StyleText(powerTime,12,9);
        }
        private Meter CreateMeter(string name,Color32 color)
        {
            var u=ModCore.UI;
            var panel=u.Panel(vitals,name,Surface.Card,1,false);
            var track=Solid(panel,"Track",new Color32(21,19,17,255));
            Ui.Stretch(track,2,2,2,2);
            var fill=Solid(track,"Fill",color);
            var title=u.Text(panel,"",TextRole.Caption,Tone.Ink,TextAlignmentOptions.MidlineLeft,false);
            var value=u.Text(panel,"",TextRole.Data,Tone.Ink,TextAlignmentOptions.MidlineRight,false);
            StyleText(title,14,9);StyleText(value,15,10);
            return new Meter{Root=panel,Fill=fill,Label=title,Number=value,LabelBounds=title.rectTransform,NumberBounds=value.rectTransform};
        }
        private static void StyleText(TextMeshProUGUI label,float size,float min)
        {
            label.fontSize=size;label.enableAutoSizing=true;label.fontSizeMin=min;label.fontSizeMax=size;
            label.enableWordWrapping=false;label.overflowMode=TextOverflowModes.Ellipsis;
            label.margin=Vector4.zero;label.color=new Color32(250,243,224,255);
        }
        private static RectTransform Solid(Transform parent,string name,Color32 color)
        {
            var r=Ui.Node(parent,name);var image=r.gameObject.AddComponent<Image>();
            image.color=color;image.raycastTarget=false;return r;
        }
        private static void Fill(RectTransform rect,float amount)
        {
            rect.anchorMin=Vector2.zero;rect.anchorMax=new Vector2(Mathf.Clamp01(amount),1);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
        }
        private static void Place(RectTransform node,float x,float y,float width,float height)
            =>Ui.Place(node,Vector2.zero,Vector2.zero,x,y,width,height);

        private static void DrawMeter(Meter meter,string label,MeterValue value,bool visible,float x,float y,float width,float height,string overrideText=null)
        {
            meter.Root.gameObject.SetActive(visible);
            if(!visible)return;
            Place(meter.Root,x,y,width,height);
            float left=(width-12)*.48f;
            Place(meter.LabelBounds,6,0,left,height);
            Place(meter.NumberBounds,6+left,0,width-12-left,height);
            Ui.Set(meter.Label,label);
            Ui.Set(meter.Number,overrideText??value.Text);
            Fill(meter.Fill,value.Fraction);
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
                Place(tile.Root,i*(size+PlayerHudLayout.FoodGap),0,size,size);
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
        internal bool Render(PlayerHudData data,int desiredWidth,int offsetX,int offsetY,
            int desiredFoodSize,int foodX,int foodY,bool showUnused,bool showShield,Rect? quickSlots)
        {
            Ensure();
            float factor=canvas.Scale(ModCore.InterfaceScale);
            float sw=Screen.width/factor,sh=Screen.height/factor;
            var layout=new PlayerHudLayout(desiredWidth,sw-8);
            if(!layout.Fits){Hide();return false;}
            float left=Mathf.Clamp(sw*.5f+offsetX-layout.Width*.5f,4,sw-layout.Width-4);
            float bottom=Mathf.Max(4,offsetY);
            int count=Math.Max(3,data.Food.Count);
            float size=PlayerHudLayout.FoodSize(count,sw-8,desiredFoodSize);
            if(size<24){Hide();return false;}
            float foodWidth=PlayerHudLayout.FoodWidth(count,size);
            float mealLeft=Mathf.Clamp(foodX,4,sw-foodWidth-4),mealBottom=Mathf.Max(4,foodY);
            if(quickSlots.HasValue)
            {
                var q=quickSlots.Value;
                // The Inventory strip is measured in screen pixels and
                // converted to the identical logical coordinate system.
                float ql=q.xMin/factor,qr=q.xMax/factor,qb=q.yMin/factor,qt=q.yMax/factor;
                bottom=PlayerHudLayout.Avoid(left,left+layout.Width,bottom,bottom+PlayerHudLayout.Height,ql,qr,qb,qt,6);
                mealBottom=PlayerHudLayout.Avoid(mealLeft,mealLeft+foodWidth,mealBottom,mealBottom+size,ql,qr,qb,qt,6);
            }
            mealBottom=PlayerHudLayout.Avoid(mealLeft,mealLeft+foodWidth,mealBottom,mealBottom+size,
                left,left+layout.Width,bottom,bottom+PlayerHudLayout.Height,6);
            if(bottom+PlayerHudLayout.Height>sh-4||mealBottom+size>sh-4){Hide();return false;}
            Place(vitals,left,bottom,layout.Width,PlayerHudLayout.Height);
            Place(foodRoot,mealLeft,mealBottom,foodWidth,size);
            float w=layout.BarWidth;
            DrawMeter(health,L("Health","Здоровье","Gesundheit"),data.Health,true,0,PlayerHudLayout.PrimaryY,w,PlayerHudLayout.PrimaryHeight);
            DrawMeter(eitr,L("Eitr","Эйтр","Eitr"),data.Eitr,data.Eitr.Visible(showUnused),0,0,w,PlayerHudLayout.SecondaryHeight);
            DrawMeter(stamina,L("Stamina","Выносливость","Ausdauer"),data.Stamina,true,layout.RightX,PlayerHudLayout.PrimaryY,w,PlayerHudLayout.PrimaryHeight);
            DrawMeter(adrenaline,L("Adrenaline","Адреналин","Adrenalin"),data.Adrenaline,data.Adrenaline.Visible(showUnused),layout.RightX,0,w,PlayerHudLayout.SecondaryHeight);
            DrawMeter(shield,L("Barrier","Барьер","Barriere"),data.Shield.Capacity,showShield&&data.Shield.Present,0,
                PlayerHudLayout.ShieldY,w,PlayerHudLayout.ShieldHeight,data.Shield.Known?null:"?");
            Place(power,layout.PowerX,0,PlayerHudLayout.Power,PlayerHudLayout.PrimaryY+PlayerHudLayout.PrimaryHeight);
            powerIcon.sprite=data.PowerIcon;powerIcon.enabled=data.PowerAvailable;
            Ui.Set(powerTime,data.PowerAvailable?data.PowerCooldown:"—");
            DrawFood(data,count,size);
            canvas.Visible(true);return true;
        }
        public void Dispose()
        {
            canvas?.Dispose();canvas=null;vitals=null;foodRoot=null;power=null;foods.Clear();
        }
    }
}
