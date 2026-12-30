using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimHUD
{
    // This adapter hides only the presentation of the vanilla widgets.
    // Their Update methods, data, transforms and gameplay controls remain live.
    internal sealed class NativePlayerHud : IDisposable
    {
        private enum Part { None,Health,Stamina,Eitr,Adrenaline,Food,Power }
        private static readonly FieldInfo Root=AccessTools.Field(typeof(Hud),"m_rootObject");
        private static readonly FieldInfo PowerRoot=AccessTools.Field(typeof(Hud),"m_gpRoot");
        private static readonly FieldInfo Loading=AccessTools.Field(typeof(Hud),"m_loadingScreen");
        private static readonly FieldInfo[] Fields=typeof(Hud).GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        private readonly Dictionary<RectTransform,Mask> masks=new Dictionary<RectTransform,Mask>();
        // The guardian icon can ignore an ancestor CanvasGroup or be moved
        // by another HUD mod. Hide its individual presentation graphics too.
        private readonly List<Graphic> powerGraphics=new List<Graphic>();
        private readonly Dictionary<Graphic,bool> powerMasks=new Dictionary<Graphic,bool>();
        private readonly List<RectTransform> targets=new List<RectTransform>();
        private readonly List<RectTransform> protectedTargets=new List<RectTransform>();
        private readonly List<RectTransform> powerProtected=new List<RectTransform>();
        private readonly List<Widget> widgets=new List<Widget>();
        private readonly Vector3[] corners=new Vector3[4];
        private Hud current;
        private RectTransform quickSlots;
        private float nextQuickSearch;
        private bool resolved;
        internal string Failure {get;private set;}
        private struct Widget { internal RectTransform Rect; internal Part Part; }
        private sealed class Mask
        {
            internal CanvasGroup Group;
            internal bool Created,Blocks,Interactive;
            internal float Alpha;
        }
        private static GameObject GameObjectOf(object value)
        {
            if(value is GameObject go)return go;
            if(value is Component c&&c!=null)return c.gameObject;
            return null;
        }
        internal static bool Visible(Hud hud)
        {
            if(hud==null||!hud.isActiveAndEnabled)return false;
            var root=GameObjectOf(Root?.GetValue(hud));
            if(root==null||!root.activeInHierarchy)return false;
            var loading=GameObjectOf(Loading?.GetValue(hud));
            if(loading!=null&&loading.activeInHierarchy)return false;
            var map=Minimap.instance;
            return map==null||map.m_mode!=Minimap.MapMode.Large;
        }
        private static Part Classify(string name)
        {
            if(name.StartsWith("m_health",StringComparison.Ordinal))return Part.Health;
            if(name.StartsWith("m_stamina",StringComparison.Ordinal))return Part.Stamina;
            if(name.StartsWith("m_eitr",StringComparison.Ordinal))return Part.Eitr;
            if(name.StartsWith("m_adrenaline",StringComparison.Ordinal))return Part.Adrenaline;
            if(name.StartsWith("m_food",StringComparison.Ordinal))return Part.Food;
            if(name.StartsWith("m_gp",StringComparison.Ordinal)&&!name.Contains("Touch"))return Part.Power;
            return Part.None;
        }
        private static bool Descendant(RectTransform candidate,RectTransform child)
            =>candidate!=null&&child!=null&&(candidate==child||child.IsChildOf(candidate));
        private static IEnumerable<RectTransform> Rectangles(object value)
        {
            // Arrays of native food widgets are included; do not traverse
            // arbitrary data objects or use hierarchy name guesses.
            if(value is IList list)
            {
                foreach(var entry in list)
                {
                    if(entry is Animator)continue;
                    var obj=GameObjectOf(entry);
                    if(obj!=null&&obj.transform is RectTransform rect)yield return rect;
                }
                yield break;
            }
            if(value is Animator)yield break;
            var go=GameObjectOf(value);
            if(go!=null&&go.transform is RectTransform r)yield return r;
        }
        internal bool Resolve(Hud hud)
        {
            if(current!=hud)
            {
                Reset();current=hud;
            }
            if(resolved)return true;
            Failure=null;targets.Clear();widgets.Clear();protectedTargets.Clear();powerProtected.Clear();powerGraphics.Clear();
            var nativeRoot=GameObjectOf(Root?.GetValue(hud));
            if(nativeRoot==null){Failure="native HUD root unavailable";return false;}
            foreach(var field in Fields)
            {
                var part=Classify(field.Name);
                object fieldValue=field.GetValue(hud);
                if(field.Name.StartsWith("m_gp",StringComparison.Ordinal))
                {
                    var graphic=fieldValue as Graphic;
                    if(graphic==null)graphic=GameObjectOf(fieldValue)?.GetComponent<Graphic>();
                    if(graphic!=null&&!powerGraphics.Contains(graphic))powerGraphics.Add(graphic);
                }
                foreach(var rect in Rectangles(fieldValue))
                {
                    if(rect==null||!rect.IsChildOf(nativeRoot.transform)||rect==nativeRoot.transform)continue;
                    if(part==Part.None)protectedTargets.Add(rect);
                    else widgets.Add(new Widget{Rect=rect,Part=part});
                    if(!field.Name.StartsWith("m_gp",StringComparison.Ordinal))powerProtected.Add(rect);
                }
            }
            // The guardian group has artwork/backplates not all exposed as
            // Hud fields. Mask its own entire visual subtree, including the
            // touch-button artwork, without moving or deactivating the group.
            // Leave all unrelated referenced HUD subtrees and other mods alone.
            var guardianRoot=GameObjectOf(PowerRoot?.GetValue(hud));
            if(guardianRoot!=null)
            {
                foreach(var graphic in guardianRoot.GetComponentsInChildren<Graphic>(true))
                {
                    if(graphic==null||powerGraphics.Contains(graphic))continue;
                    bool protectedGraphic=false;
                    foreach(var p in powerProtected)
                    {
                        if(p!=null&&p.IsChildOf(guardianRoot.transform)&&graphic.transform.IsChildOf(p))
                        {protectedGraphic=true;break;}
                    }
                    for(Transform t=graphic.transform;t!=null&&t!=guardianRoot.transform;t=t.parent)
                        if(t.name.StartsWith("ValheimInventory.",StringComparison.Ordinal)||
                            t.name.StartsWith("ValheimHUD",StringComparison.Ordinal)){protectedGraphic=true;break;}
                    if(!protectedGraphic)powerGraphics.Add(graphic);
                }
            }
            foreach(var w in widgets)
            {
                if(w.Rect==null||w.Rect.GetComponent<Canvas>()!=null)continue;
                bool unsafeRoot=false;
                foreach(var p in protectedTargets)
                    if(Descendant(w.Rect,p)){unsafeRoot=true;break;}
                if(!unsafeRoot&&!targets.Contains(w.Rect))targets.Add(w.Rect);
            }
            // Only keep top-level selected presentation roots. If the
            // health panel contains food/power, one mask is sufficient.
            for(int j=targets.Count-1;j>=0;j--)
            {
                var child=targets[j];
                bool redundant=false;
                for(int i=0;i<targets.Count;i++)
                    if(i!=j&&Descendant(targets[i],child)){redundant=true;break;}
                if(redundant)targets.RemoveAt(j);
            }
            foreach(Part part in new[]{Part.Health,Part.Stamina,Part.Eitr,Part.Adrenaline,Part.Food,Part.Power})
            {
                bool covered=false;
                foreach(var w in widgets)
                {
                    if(w.Part!=part)continue;
                    foreach(var t in targets)
                        if(Descendant(t,w.Rect)){covered=true;break;}
                    if(covered)break;
                }
                if(part==Part.Power&&powerGraphics.Count>0)covered=true;
                if(!covered){Failure="native "+part+" widget unavailable or unsafe to hide";targets.Clear();return false;}
            }
            resolved=true;
            return true;
        }

        internal bool HideNative()
        {
            if(!resolved)return false;
            foreach(var t in targets)
            {
                if(t==null){Reset();return false;}
                if(!masks.TryGetValue(t,out var entry)||entry.Group==null)
                {
                    var existing=t.GetComponent<CanvasGroup>();
                    var group=existing!=null?existing:t.gameObject.AddComponent<CanvasGroup>();
                    if(group==null){Restore();return false;}
                    entry=new Mask{Group=group,Created=existing==null,Alpha=group.alpha,
                        Blocks=group.blocksRaycasts,Interactive=group.interactable};
                    masks[t]=entry;
                }
                // Do not disable GameObjects or stop native animations.
                entry.Group.alpha=0;entry.Group.blocksRaycasts=false;entry.Group.interactable=false;
            }
            // Hide the actual power graphics and their backplates while the
            // native group, timers, transforms and gameplay processing stay live.
            foreach(var graphic in powerGraphics)
            {
                if(graphic==null){Reset();return false;}
                if(!powerMasks.ContainsKey(graphic))powerMasks[graphic]=graphic.enabled;
                else if(graphic.enabled)powerMasks[graphic]=true;
                graphic.enabled=false;
            }
            return true;
        }
        internal void Restore()
        {
            foreach(var entry in masks.Values)
            {
                var g=entry.Group;
                if(g==null)continue;
                if(g.alpha==0)g.alpha=entry.Alpha;
                if(!g.blocksRaycasts)g.blocksRaycasts=entry.Blocks;
                if(!g.interactable)g.interactable=entry.Interactive;
                if(entry.Created)UnityEngine.Object.Destroy(g);
            }
            masks.Clear();
            foreach(var p in powerMasks)
                if(p.Key!=null&&!p.Key.enabled)p.Key.enabled=p.Value;
            powerMasks.Clear();
        }
        internal bool TryQuickSlotBounds(Hud hud,out Rect rect)
        {
            rect=default;
            if(quickSlots==null&&Time.unscaledTime>=nextQuickSearch)
            {
                nextQuickSearch=Time.unscaledTime+1f;
                foreach(var t in hud.GetComponentsInChildren<RectTransform>(true))
                    if(t.name=="ValheimInventory.QuickSlots.Hud"){quickSlots=t;break;}
            }
            if(quickSlots==null||!quickSlots.gameObject.activeInHierarchy)return false;
            var canvas=quickSlots.GetComponentInParent<Canvas>();
            if(canvas==null||!canvas.isActiveAndEnabled)return false;
            var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            quickSlots.GetWorldCorners(corners);
            var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);
            var max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
            foreach(var p in corners)
            {
                var v=RectTransformUtility.WorldToScreenPoint(camera,p);
                min=Vector2.Min(min,v);max=Vector2.Max(max,v);
            }
            rect=Rect.MinMaxRect(min.x,min.y,max.x,max.y);
            return rect.width>0&&rect.height>0;
        }
        internal void Reset()
        {
            Restore();targets.Clear();widgets.Clear();protectedTargets.Clear();powerGraphics.Clear();
            resolved=false;current=null;quickSlots=null;nextQuickSearch=0;Failure=null;
        }
        public void Dispose()=>Reset();
    }
}
