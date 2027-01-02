using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ValheimHUD
{
    // Observe only the game's existing, visible EnemyHud entries, never run
    // a proximity scan or reveal creatures the game is not showing.
    internal static class NativeEnemyHud
    {
        private static readonly FieldInfo Huds=AccessTools.Field(typeof(EnemyHud),"m_huds");
        private static readonly Type Data=AccessTools.Inner(typeof(EnemyHud),"HudData");
        private static readonly FieldInfo Gui=Data==null?null:AccessTools.Field(Data,"m_gui");
        private static readonly FieldInfo Health=Data==null?null:AccessTools.Field(Data,"m_healthFast");
        private static readonly FieldInfo Name=Data==null?null:AccessTools.Field(Data,"m_name");
        private static readonly FieldInfo Alert=Data==null?null:AccessTools.Field(Data,"m_alerted");
        private static readonly FieldInfo Aware=Data==null?null:AccessTools.Field(Data,"m_aware");
        internal static bool Available=>Huds!=null&&Gui!=null&&(Health!=null||Name!=null);
        internal static IDictionary Entries(EnemyHud hud)=>Huds?.GetValue(hud) as IDictionary;
        private static GameObject ObjectOf(object value)
        {
            if(value is GameObject go)return go;
            if(value is Component c&&c!=null)return c.gameObject;
            return null;
        }
        private static RectTransform RectOf(object value)=>ObjectOf(value)?.transform as RectTransform;
        internal static bool TryEntry(object value,Vector3[] corners,out RectTransform root,out Rect anchor,out bool alerted,out bool aware)
        {
            root=null;anchor=default;alerted=aware=false;
            if(value==null)return false;
            root=RectOf(Gui?.GetValue(value));
            if(root==null||!root.gameObject.activeInHierarchy||root.GetComponent<Canvas>()!=null)return false;
            var target=RectOf(Health?.GetValue(value))??RectOf(Name?.GetValue(value));
            if(target==null||!target.IsChildOf(root)||!target.gameObject.activeInHierarchy)return false;
            var canvas=target.GetComponentInParent<Canvas>();
            if(canvas==null||!canvas.isActiveAndEnabled)return false;
            var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            target.GetWorldCorners(corners);
            var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);
            var max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
            foreach(var corner in corners)
            {
                var point=RectTransformUtility.WorldToScreenPoint(camera,corner);
                min=Vector2.Min(min,point);max=Vector2.Max(max,point);
            }
            if(!MeterValue.Finite(min.x)||!MeterValue.Finite(min.y)||!MeterValue.Finite(max.x)||!MeterValue.Finite(max.y)||
                max.x-min.x<1||max.y-min.y<1)return false;
            anchor=Rect.MinMaxRect(min.x,min.y,max.x,max.y);
            // Do not turn offscreen vanilla entries into edge indicators.
            if(anchor.center.x<0||anchor.center.x>Screen.width||anchor.center.y<0||anchor.center.y>Screen.height)return false;
            alerted=ObjectOf(Alert?.GetValue(value))?.activeInHierarchy==true;
            aware=ObjectOf(Aware?.GetValue(value))?.activeInHierarchy==true;
            return true;
        }
        internal sealed class Mask : IDisposable
        {
            private CanvasGroup group;
            private bool created,blocks,interactive;
            private float alpha;
            internal readonly RectTransform Root;
            internal Mask(RectTransform root){Root=root;}
            internal bool Hide()
            {
                if(Root==null)return false;
                if(group==null)
                {
                    // Don't hide a subtree whose presentation ignores parent
                    // CanvasGroups or contains an independent canvas.
                    foreach(var nested in Root.GetComponentsInChildren<CanvasGroup>(false))
                        if(nested.transform!=Root&&nested.ignoreParentGroups)return false;
                    foreach(var nested in Root.GetComponentsInChildren<Canvas>(false))
                        if(nested.transform!=Root)return false;
                    group=Root.GetComponent<CanvasGroup>();created=group==null;
                    if(created)group=Root.gameObject.AddComponent<CanvasGroup>();
                    if(group==null)return false;
                    alpha=group.alpha;blocks=group.blocksRaycasts;interactive=group.interactable;
                }
                group.alpha=0;group.blocksRaycasts=false;group.interactable=false;
                return true;
            }
            public void Dispose()
            {
                if(group!=null)
                {
                    group.alpha=alpha;group.blocksRaycasts=blocks;group.interactable=interactive;
                    if(created)UnityEngine.Object.Destroy(group);
                }
                group=null;created=false;
            }
        }
    }
}
