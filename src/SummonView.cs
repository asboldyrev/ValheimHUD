using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimModCore;
using ValheimModCore.UI;

namespace ValheimHUD
{
    internal sealed class SummonView : IDisposable
    {
        private UiCanvas canvas;
        private RectTransform root;
        private readonly Dictionary<SummonState, Icon> icons = new Dictionary<SummonState, Icon>();
        private readonly HashSet<SummonState> active = new HashSet<SummonState>();
        private readonly List<SummonState> removed = new List<SummonState>();
        private readonly Dictionary<SummonKind, Sprite> sprites = new Dictionary<SummonKind, Sprite>();
        private ObjectDB database;

        private sealed class Icon
        {
            internal RectTransform Root, Portrait, Health, Shield, ShieldFill, Border;
            internal Image Picture, Fill, Plate;
            internal TextMeshProUGUI Fallback;
        }

        internal void Hide() => canvas?.Visible(false);
        internal void Reset()
        {
            Hide();
            if (root != null) Ui.Clear(root);
            icons.Clear(); active.Clear(); removed.Clear(); sprites.Clear(); database = null;
        }
        internal void Render(IReadOnlyList<SummonState> states, Rect map, float? buffBottom,
            bool useVanilla, int size, int gap, int offsetX, int offsetY, ShieldDisplay shieldMode, Rect? customEffects)
        {
            if (states.Count == 0) { Reset(); return; }
            if (canvas == null)
            {
                canvas = new UiCanvas("ValheimHUD summons", UiLayers.Hud, false);
                root = Ui.Node(canvas.Root,"Summon icons");
            }
            if (database != ObjectDB.instance) { sprites.Clear(); database = ObjectDB.instance; }
            float factor = canvas.Scale(ModCore.InterfaceScale);
            float right = Mathf.Min(Screen.width / factor - 4, map.xMin / factor - 8 + offsetX);
            float? bottom = buffBottom.HasValue ? (float?)(buffBottom.Value / factor) : null;
            float top = Mathf.Min(Screen.height / factor - 2,
                SummonPolicy.Top(map.yMax / factor, bottom, useVanilla, 6) + offsetY);
            int skeletons = 0, spirits = 0;
            foreach (var state in states)
                if (SummonPolicy.Row(state.Kind) == 0) skeletons++; else spirits++;
            int maxCount = Math.Max(skeletons, spirits);
            // Preserve fixed configured size on normal layouts; only protect
            // against clipping if other mods/exceptional summon counts overflow.
            float actualSize = SummonPolicy.FitSize(maxCount, right - 4, size, gap);
            if (actualSize < 14) { Hide(); return; }
            var layout = new SummonCardLayout(actualSize);
            float rowHeight = layout.Height;
            int rows = skeletons > 0 && spirits > 0 ? 2 : 1;
            float totalHeight = rows * rowHeight + (rows-1) * gap;
            if(customEffects.HasValue)
            {
                var e=customEffects.Value;
                top=SummonPolicy.AvoidTop(right-SummonPolicy.RowWidth(maxCount,actualSize,gap),right,top,totalHeight,
                    e.xMin/factor,e.xMax/factor,e.yMin/factor,e.yMax/factor,6);
            }
            if (top < totalHeight + 2) { Hide(); return; }

            Ui.Place(root, Vector2.zero, new Vector2(1,1), right, top,
                SummonPolicy.RowWidth(maxCount,actualSize,gap), totalHeight);
            active.Clear(); removed.Clear();
            int first = 0, second = 0;
            foreach (var state in states)
            {
                active.Add(state);
                if (!icons.TryGetValue(state,out var icon))
                {
                    icon = Create(state.Kind);
                    icons.Add(state,icon);
                }
                bool isSkeleton = SummonPolicy.Row(state.Kind) == 0;
                int index = isSkeleton ? first++ : second++;
                int row = isSkeleton || skeletons == 0 ? 0 : 1;
                // Right-aligned rows grow towards the left, next to minimap.
                Ui.Place(icon.Root,new Vector2(1,1),new Vector2(1,1),
                    -index * (actualSize+gap),-row * (rowHeight+gap),actualSize,rowHeight);
                Update(icon,state,layout,shieldMode);
            }
            foreach (var pair in icons)
                if (!active.Contains(pair.Key)) removed.Add(pair.Key);
            foreach (var state in removed)
            {
                var old = icons[state].Root;
                old.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(old.gameObject);
                icons.Remove(state);
            }
            canvas.Visible(true);
        }

        private Icon Create(SummonKind kind)
        {
            var u = ModCore.UI;
            var i = new Icon { Root = Ui.Node(root,"Summon "+kind) };
            i.Portrait = u.Panel(i.Root,"Portrait",Surface.Card,1,false);
            i.Plate = i.Portrait.GetComponent<Image>();
            Ui.Stretch(i.Portrait);
            var picture = Ui.Node(i.Portrait,"Native trophy");
            Ui.Stretch(picture,2,2,2,2);
            i.Picture = picture.gameObject.AddComponent<Image>();
            i.Picture.raycastTarget = false; i.Picture.preserveAspect = true;
            i.Fallback = u.Text(i.Portrait, kind.ToString().Substring(0,1),TextRole.Caption,Tone.Ink,TextAlignmentOptions.Center,false);
            Ui.Stretch(i.Fallback.rectTransform,1,1,1,1);

            i.Health = Flat(i.Portrait,"Health track",new Color32(13,13,11,255));
            var fill = Flat(i.Health,"Health fill",Color.green);
            i.Fill = fill.GetComponent<Image>();
            i.Shield = Flat(i.Portrait,"Barrier track",new Color32(12,21,28,255));
            i.ShieldFill = Flat(i.Shield,"Barrier fill",new Color32(100,190,239,255));
            i.Border = Ui.Node(i.Portrait,"Barrier frame");
            Ui.Stretch(i.Border);
            for (int n=0; n<4; n++)
            {
                var edge = Flat(i.Border,"Edge "+n,new Color32(100,190,239,255));
                if (n<2)
                {
                    edge.anchorMin = new Vector2(n,0); edge.anchorMax = new Vector2(n,1);
                    edge.pivot = new Vector2(n,.5f); edge.sizeDelta = new Vector2(2,0);
                }
                else
                {
                    edge.anchorMin = new Vector2(0,n-2); edge.anchorMax = new Vector2(1,n-2);
                    edge.pivot = new Vector2(.5f,n-2); edge.sizeDelta = new Vector2(0,2);
                }
                edge.anchoredPosition = Vector2.zero;
            }
            return i;
        }
        private void Update(Icon i, SummonState state, SummonCardLayout layout, ShieldDisplay mode)
        {
            // The same opaque Core plate is behind the portrait, health and
            // shield tracks. Keep a small inset so both bars and the frame read
            // clearly on bright snow, dark walls and other terrain.
            float inset = layout.Inset;
            float width = layout.Width - 2*inset;
            Ui.Place(i.Health,new Vector2(0,1),new Vector2(0,1),inset,-inset,width,layout.HealthHeight);
            Ui.Place(i.Shield,new Vector2(0,1),new Vector2(0,1),inset,-layout.ShieldTop,width,layout.ShieldHeight);
            Ui.Stretch(i.Picture.rectTransform,inset,layout.ArtBottom,inset,layout.PictureTop(state.Kind));
            Ui.Stretch(i.Fallback.rectTransform,inset,layout.ArtBottom,inset,layout.ArtTop);
            Fill(i.Fill.rectTransform,state.Health);
            i.Fill.color = state.Health <= .25f ? new Color32(193,61,51,255) :
                state.Health <= .5f ? new Color32(207,163,66,255) : new Color32(91,161,75,255);
            i.Picture.sprite = SpriteFor(state.Kind);
            i.Picture.enabled = i.Picture.sprite != null;
            i.Fallback.gameObject.SetActive(i.Picture.sprite == null);
            i.Fallback.fontSize = layout.Width*.56f;
            i.Picture.color = state.Dead ? new Color(.6f,.22f,.22f,.65f) : Color.white;
            i.Plate.color = state.Dead ? new Color(1,.35f,.35f,1) : Color.white;
            bool barrier = state.ShieldPresent && !state.Dead && mode != ShieldDisplay.Off;
            i.Shield.gameObject.SetActive(barrier && mode == ShieldDisplay.Bar && state.ShieldKnown);
            Fill(i.ShieldFill,state.Shield);
            i.Border.gameObject.SetActive(barrier && (mode == ShieldDisplay.Frame || !state.ShieldKnown));
        }
        private Sprite SpriteFor(SummonKind kind)
        {
            if (sprites.TryGetValue(kind,out var sprite) && sprite != null) return sprite;
            if (database == null) return null;
            var prefab = database.GetItemPrefab(SummonPolicy.Trophy(kind));
            var item = prefab == null ? null : prefab.GetComponent<ItemDrop>();
            sprite = item == null ? null : item.m_itemData.GetIcon();
            if (sprite != null) sprites[kind] = sprite;
            return sprite;
        }
        private static RectTransform Flat(Transform parent,string name,Color color)
        {
            var r = Ui.Node(parent,name);
            var img = r.gameObject.AddComponent<Image>(); img.color = color; img.raycastTarget = false;
            return r;
        }
        private static void Fill(RectTransform rect,float fraction)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = new Vector2(fraction,1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        internal void CollectHintBounds(List<Rect> bounds)
        {
            if(HintScreenBounds.Try(root,out var rect))bounds.Add(rect);
        }
        public void Dispose()
        {
            Reset(); canvas?.Dispose(); canvas = null; root = null;
        }
    }
}
