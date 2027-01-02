using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimModCore;
using ValheimModCore.UI;

namespace ValheimHUD
{
    // Passive, independent content widget; all placement is isolated here
    // for a future Core-managed HUD registration.
    internal sealed class StatusEffectView : IDisposable
    {
        private UiCanvas canvas;
        private RectTransform root;
        private readonly List<Tile> tiles=new List<Tile>();
        internal Rect? Bounds {get;private set;}
        private sealed class Tile
        {
            internal RectTransform Root,Picture,Track,Fill;
            internal Image Icon;
            internal TextMeshProUGUI Footer;
            internal Image[] Edges;
        }
        internal void Hide(){canvas?.Visible(false);Bounds=null;}
        private void Ensure()
        {
            if(canvas!=null)return;
            canvas=new UiCanvas("ValheimHUD effects",UiLayers.Hud,false);
            root=Ui.Node(canvas.Root,"Status effects");
        }
        internal bool Render(List<StatusEffectData.Entry> entries,int size,int gap,int columns,int x,int y,Rect? map,bool separateDebuffs)
        {
            if(entries.Count==0){Hide();return true;}
            Ensure();
            float factor=canvas.Scale(ModCore.InterfaceScale);
            float sw=Screen.width/factor,sh=Screen.height/factor;
            float right=map.HasValue?Mathf.Min(sw-4,map.Value.xMin/factor-8):sw-4;
            float top=Mathf.Clamp(sh-y,4,sh-4);
            // Keep the default footprint in the central area, and never
            // cover the minimap. Wrap or shrink only when actually required.
            float available=Mathf.Min(right-4,sw*.60f);
            int first=0,second=0;
            foreach(var entry in entries)if(StatusEffectPolicy.SeparateRow(entry.Tone,separateDebuffs))second++;else first++;
            var layout=new EffectGridLayout(first,second,columns,size,gap,available,Mathf.Min(top-4,sh*.45f));
            if(!layout.Fits){Hide();return false;}
            float center=Mathf.Clamp(sw*.5f+x,4+layout.Width*.5f,right-layout.Width*.5f);
            Ui.Place(root,Vector2.zero,new Vector2(.5f,1),center,top,layout.Width,layout.Height);
            while(tiles.Count<entries.Count)tiles.Add(Create());
            int a=0,b=0,i=0;
            foreach(var entry in entries)
            {
                bool bad=StatusEffectPolicy.SeparateRow(entry.Tone,separateDebuffs);
                int index=bad?b++:a++;
                var tile=tiles[i++];
                tile.Root.gameObject.SetActive(true);
                Ui.Place(tile.Root,new Vector2(.5f,1),new Vector2(0,1),
                    layout.X(bad,index),layout.Y(bad,index),layout.Size,layout.Size);
                Update(tile,entry,layout.Size);
            }
            for(;i<tiles.Count;i++)tiles[i].Root.gameObject.SetActive(false);
            Bounds=Rect.MinMaxRect((center-layout.Width*.5f)*factor,(top-layout.Height)*factor,
                (center+layout.Width*.5f)*factor,top*factor);
            canvas.Visible(true);return true;
        }
        private Tile Create()
        {
            var u=ModCore.UI;
            var t=new Tile{Root=u.Panel(root,"Effect",Surface.Card,1,false),Edges=new Image[4]};
            t.Picture=Ui.Node(t.Root,"Native effect icon");
            t.Icon=t.Picture.gameObject.AddComponent<Image>();t.Icon.preserveAspect=true;t.Icon.raycastTarget=false;
            t.Footer=u.Text(t.Root,"",TextRole.Data,Tone.Ink,TextAlignmentOptions.Center,false,true);
            t.Footer.margin=Vector4.zero;t.Footer.enableAutoSizing=true;
            t.Footer.textWrappingMode=TextWrappingModes.NoWrap;t.Footer.overflowMode=TextOverflowModes.Overflow;
            t.Track=Flat(t.Root,"Duration track",new Color32(15,15,12,255));
            t.Fill=Flat(t.Track,"Duration remaining",new Color32(202,160,79,255));
            for(int i=0;i<4;i++)
            {
                var r=Flat(t.Root,"Frame edge",Color.white);
                t.Edges[i]=r.GetComponent<Image>();
                if(i<2)
                {
                    r.anchorMin=new Vector2(i,0);r.anchorMax=new Vector2(i,1);
                    r.pivot=new Vector2(i,.5f);r.sizeDelta=new Vector2(1.5f,0);
                }
                else
                {
                    r.anchorMin=new Vector2(0,i-2);r.anchorMax=new Vector2(1,i-2);
                    r.pivot=new Vector2(.5f,i-2);r.sizeDelta=new Vector2(0,1.5f);
                }
                r.anchoredPosition=Vector2.zero;
            }
            return t;
        }
        private static RectTransform Flat(Transform parent,string name,Color color)
        {
            var r=Ui.Node(parent,name);var image=r.gameObject.AddComponent<Image>();
            image.color=color;image.raycastTarget=false;return r;
        }
        private static void Update(Tile tile,StatusEffectData.Entry entry,float size)
        {
            Color32 tint=entry.Tone==EffectTone.Harmful?new Color32(206,83,70,255):
                entry.Tone==EffectTone.Beneficial?new Color32(111,168,91,255):new Color32(173,146,91,255);
            foreach(var edge in tile.Edges)edge.color=tint;
            tile.Icon.sprite=entry.Sprite;tile.Icon.color=Color.white;
            bool timer=!string.IsNullOrEmpty(entry.Footer),bar=entry.Timing.Known;
            float progress=bar?Mathf.Clamp(size*.06f,2,4):0;
            float footer=timer?Mathf.Clamp(size*.28f,9,23):0;
            float inset=Mathf.Clamp(size*.05f,2,4);
            Ui.Stretch(tile.Picture,inset,inset+progress+footer,inset,inset);
            tile.Footer.gameObject.SetActive(timer);
            if(timer)
            {
                Ui.Place(tile.Footer.rectTransform,Vector2.zero,Vector2.zero,inset,inset+progress,size-2*inset,footer);
                tile.Footer.fontSizeMax=Mathf.Clamp(footer*.86f,7,18);
                tile.Footer.fontSizeMin=Mathf.Min(5,tile.Footer.fontSizeMax);
                Ui.Set(tile.Footer,entry.Footer);
            }
            tile.Track.gameObject.SetActive(bar);
            if(bar)
            {
                Ui.Place(tile.Track,Vector2.zero,Vector2.zero,inset,inset,size-2*inset,progress);
                tile.Fill.anchorMin=Vector2.zero;tile.Fill.anchorMax=new Vector2(entry.Timing.Fraction,1);
                tile.Fill.offsetMin=tile.Fill.offsetMax=Vector2.zero;
                tile.Fill.GetComponent<Image>().color=tint;
            }
        }
        public void Dispose(){canvas?.Dispose();canvas=null;root=null;tiles.Clear();Bounds=null;}
    }
}
