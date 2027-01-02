using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimModCore;
using ValheimModCore.UI;

namespace ValheimHUD
{
    internal sealed class EnemyHudView : IDisposable
    {
        private UiCanvas canvas;
        private readonly ResourceIcons icons=new ResourceIcons();
        private static readonly ResourceIcon[] DamageIcons={ResourceIcon.Slash,ResourceIcon.Blunt,ResourceIcon.Pierce,
            ResourceIcon.Adrenaline,ResourceIcon.Frost,ResourceIcon.Stamina,ResourceIcon.Poison,ResourceIcon.Spirit};
        internal sealed class Card
        {
            internal RectTransform Root,Health,HealthFill,Shield,ShieldFill;
            internal TextMeshProUGUI Name,HealthText,ShieldText;
            internal readonly List<ModifierTile> Modifiers=new List<ModifierTile>();
            internal readonly List<EffectTile> Effects=new List<EffectTile>();
            internal readonly List<EnemyHudData.Modifier> VisibleMods=new List<EnemyHudData.Modifier>();
        }
        internal sealed class ModifierTile
        {
            internal RectTransform Root;
            internal Image Icon;
            internal TextMeshProUGUI Number;
        }
        internal sealed class EffectTile
        {
            internal RectTransform Root,Picture,Track,Fill;
            internal Image Icon,Frame;
            internal TextMeshProUGUI Time;
        }
        private void Ensure()
        {
            if(canvas==null)canvas=new UiCanvas("ValheimHUD enemies",UiLayers.Hud,false);
        }
        internal Card Create()
        {
            Ensure();var u=ModCore.UI;
            var c=new Card{Root=u.Panel(canvas.Root,"Enemy card",Surface.Card,1,false)};
            c.Name=Text(c.Root,TextRole.Body,16,true);
            c.Health=Flat(c.Root,"Health track",new Color32(14,13,11,255));
            c.HealthFill=Flat(c.Health,"Health remaining",new Color32(161,48,44,255));
            c.HealthText=Text(c.Health,TextRole.Data,14,true);
            c.Shield=Flat(c.Root,"Barrier track",new Color32(17,25,32,255));
            c.ShieldFill=Flat(c.Shield,"Barrier remaining",new Color32(72,156,206,255));
            c.ShieldText=Text(c.Shield,TextRole.Data,10,true);
            Ui.Stretch(c.HealthText.rectTransform,3,1,3,1);
            Ui.Stretch(c.ShieldText.rectTransform,3,0,3,0);
            return c;
        }
        internal void Remove(Card c)
        {
            if(c?.Root!=null){c.Root.gameObject.SetActive(false);UnityEngine.Object.Destroy(c.Root.gameObject);}
        }
        internal void Visible(bool value)=>canvas?.Visible(value);
        private static TextMeshProUGUI Text(Transform parent,TextRole role,float font,bool bold)
        {
            var t=ModCore.UI.Text(parent,"",role,Tone.Ink,TextAlignmentOptions.Center,false,bold);
            t.margin=Vector4.zero;t.textWrappingMode=TextWrappingModes.NoWrap;
            t.enableAutoSizing=true;t.fontSizeMax=font;t.fontSizeMin=6;t.overflowMode=TextOverflowModes.Overflow;
            t.color=new Color32(250,243,224,255);return t;
        }
        private static RectTransform Flat(Transform parent,string name,Color color)
        {
            var r=Ui.Node(parent,name);var i=r.gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=false;return r;
        }
        private static void PlaceTop(RectTransform r,float x,float y,float width,float height)
            =>Ui.Place(r,new Vector2(0,1),new Vector2(0,1),x,-y,width,height);
        private static void Fill(RectTransform rect,float amount)
        {
            rect.anchorMin=Vector2.zero;rect.anchorMax=new Vector2(Mathf.Clamp01(amount),1);
            rect.offsetMin=rect.offsetMax=Vector2.zero;
        }
        internal bool Draw(Card c,EnemyHudData data,Rect native,bool boss,int width,int offset,bool level,bool numbers,
            bool shield,bool modifiers,bool multipliers,bool neutral,bool effects,Rect? playerEffects)
        {
            Ensure();float factor=canvas.Scale(ModCore.InterfaceScale);
            float sw=Screen.width/factor,sh=Screen.height/factor;
            if(sw<EnemyHudPolicy.MinWidth+8)return false;
            bool hasShield=shield&&data.Barrier.Present;
            var mods=c.VisibleMods;mods.Clear();
            if(modifiers)foreach(var m in data.Modifiers)if(EnemyHudPolicy.Include(m.Factor,neutral))mods.Add(m);
            int effectCount=effects?data.Effects.Entries.Count:0;
            var layout=new EnemyCardLayout(width,sw-8,boss,hasShield,mods.Count,effectCount,multipliers);
            if(layout.Height>sh-8)return false;
            float left=Mathf.Clamp(native.center.x/factor-layout.Width*.5f,4,sw-layout.Width-4);
            // For creatures grow upward from the native health bar; for
            // bosses preserve the native top-of-screen anchor and grow down.
            float top=boss?native.yMax/factor+EnemyCardLayout.TitleHeight+5:native.yMin/factor+layout.Height;
            top=Mathf.Clamp(top+offset,layout.Height+4,sh-4);
            if(playerEffects.HasValue)
            {
                var e=playerEffects.Value;
                float moved=SummonPolicy.AvoidTop(left,left+layout.Width,top,layout.Height,
                    e.xMin/factor,e.xMax/factor,e.yMin/factor,e.yMax/factor,5);
                if(moved!=top)
                {
                    if(moved<layout.Height+4)return false;
                    top=moved;
                }
            }
            Ui.Place(c.Root,Vector2.zero,new Vector2(0,1),left,top,layout.Width,layout.Height);
            float pad=EnemyCardLayout.Pad,inner=layout.Width-2*pad;
            PlaceTop(c.Name.rectTransform,pad,pad,inner,EnemyCardLayout.TitleHeight);
            var stars=level?EnemyHudPolicy.Stars(data.Level):"";
            Ui.Set(c.Name,data.Name+(stars.Length>0?"  "+stars:""));
            c.Name.color=data.Alerted?new Color32(241,133,117,255):data.Aware?new Color32(238,193,113,255):new Color32(250,243,224,255);
            PlaceTop(c.Health,pad,pad+EnemyCardLayout.TitleHeight+EnemyCardLayout.Gap,inner,EnemyCardLayout.HealthHeight);
            Fill(c.HealthFill,data.Health.Fraction);
            Ui.Set(c.HealthText,numbers?EnemyHudPolicy.Health(data.Health):"");
            c.Shield.gameObject.SetActive(hasShield);
            if(hasShield)
            {
                PlaceTop(c.Shield,pad,layout.ShieldY,inner,EnemyCardLayout.ShieldHeight);
                Fill(c.ShieldFill,data.Barrier.Known?data.Barrier.Capacity.Fraction:0);
                Ui.Set(c.ShieldText,data.Barrier.Known?EnemyHudPolicy.Health(data.Barrier.Capacity):"?");
            }
            for(int i=0;i<mods.Count;i++)
            {
                if(i==c.Modifiers.Count)c.Modifiers.Add(CreateModifier(c.Root));
                var tile=c.Modifiers[i];tile.Root.gameObject.SetActive(true);
                PlaceTop(tile.Root,layout.ModX(i,mods.Count),layout.ModY(i),layout.ModifierWidth,EnemyCardLayout.ModifierHeight);
                var mod=mods[i];var tint=ResistanceColor(mod.Factor);
                tile.Icon.sprite=icons.Get(DamageIcons[(int)mod.Damage]);tile.Icon.color=tint;
                tile.Number.gameObject.SetActive(multipliers);
                // Square tiles use the same icon size and padding as the
                // extended tiles, without reserving any space for a number.
                float iconSize=EnemyCardLayout.ModifierIconSize;
                float iconX=multipliers?3:(layout.ModifierWidth-iconSize)*.5f;
                PlaceTop(tile.Icon.rectTransform,iconX,(EnemyCardLayout.ModifierHeight-iconSize)*.5f,iconSize,iconSize);
                if(multipliers)
                {
                    tile.Number.color=tint;Ui.Set(tile.Number,EnemyHudPolicy.Multiplier(mod.Factor));
                }
            }
            for(int i=mods.Count;i<c.Modifiers.Count;i++)c.Modifiers[i].Root.gameObject.SetActive(false);
            for(int i=0;i<effectCount;i++)
            {
                if(i==c.Effects.Count)c.Effects.Add(CreateEffect(c.Root));
                var tile=c.Effects[i];tile.Root.gameObject.SetActive(true);
                PlaceTop(tile.Root,layout.EffectX(i,effectCount),layout.EffectTop(i),EnemyCardLayout.EffectSize,EnemyCardLayout.EffectSize);
                UpdateEffect(tile,data.Effects.Entries[i]);
            }
            for(int i=effectCount;i<c.Effects.Count;i++)c.Effects[i].Root.gameObject.SetActive(false);
            c.Root.gameObject.SetActive(true);return true;
        }
        private static Color32 ResistanceColor(float factor)
        {
            switch(EnemyHudPolicy.Tone(factor))
            {
                case EnemyResistanceTone.Weak:return new Color32(142,207,109,255);
                case EnemyResistanceTone.Resistant:return new Color32(230,177,89,255);
                case EnemyResistanceTone.VeryResistant:return new Color32(230,104,89,255);
                case EnemyResistanceTone.Immune:return new Color32(162,162,159,255);
                default:return new Color32(232,222,198,255);
            }
        }
        private static ModifierTile CreateModifier(Transform parent)
        {
            var t=new ModifierTile{Root=ModCore.UI.Panel(parent,"Damage resistance",Surface.Card,1,false)};
            var node=Ui.Node(t.Root,"Damage type");
            PlaceTop(node,3,3,17,17);
            t.Icon=node.gameObject.AddComponent<Image>();t.Icon.preserveAspect=true;t.Icon.raycastTarget=false;
            t.Number=Text(t.Root,TextRole.Data,13,true);
            Ui.Stretch(t.Number.rectTransform,22,1,2,1);
            return t;
        }
        private static EffectTile CreateEffect(Transform parent)
        {
            var t=new EffectTile{Root=Flat(parent,"Effect frame",new Color32(173,146,91,255))};
            t.Frame=t.Root.GetComponent<Image>();
            var plate=Flat(t.Root,"Effect plate",new Color32(23,21,17,255));Ui.Stretch(plate,1.5f,1.5f,1.5f,1.5f);
            t.Picture=Ui.Node(plate,"Native effect");
            t.Icon=t.Picture.gameObject.AddComponent<Image>();t.Icon.preserveAspect=true;t.Icon.raycastTarget=false;
            t.Time=Text(plate,TextRole.Data,10,true);
            t.Track=Flat(plate,"Duration track",new Color32(12,12,10,255));t.Fill=Flat(t.Track,"Duration",Color.white);
            return t;
        }
        private static void UpdateEffect(EffectTile t,StatusEffectData.Entry effect)
        {
            var tint=effect.Tone==EffectTone.Harmful?new Color32(206,83,70,255):
                effect.Tone==EffectTone.Beneficial?new Color32(111,168,91,255):new Color32(173,146,91,255);
            t.Frame.color=tint;t.Icon.sprite=effect.Sprite;
            bool timed=effect.Timing.Known,footer=!string.IsNullOrEmpty(effect.Footer);
            float bottom=2+(timed?2:0)+(footer?10:0);
            Ui.Stretch(t.Picture,2,bottom,2,2);
            t.Time.gameObject.SetActive(footer);
            if(footer){Ui.Place(t.Time.rectTransform,Vector2.zero,Vector2.zero,1,1+(timed?2:0),31,10);Ui.Set(t.Time,effect.Footer);}
            t.Track.gameObject.SetActive(timed);
            if(timed)
            {
                Ui.Place(t.Track,Vector2.zero,Vector2.zero,1,1,31,2);
                Fill(t.Fill,effect.Timing.Fraction);t.Fill.GetComponent<Image>().color=tint;
            }
        }
        public void Dispose(){canvas?.Dispose();canvas=null;icons.Dispose();}
    }
}
