using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ValheimHUD
{
    // Keep vanilla's effect objects and update logic alive. The mask only
    // owns the presentation of Hud.m_statusEffectListRoot.
    internal sealed class NativeStatusEffects : IDisposable
    {
        private static readonly FieldInfo Root=AccessTools.Field(typeof(Hud),"m_statusEffectListRoot");
        private RectTransform root;
        private CanvasGroup group;
        private bool created,blocks,interactive;
        private float alpha;
        internal bool Resolve(Hud hud)
        {
            var next=hud==null?null:Root?.GetValue(hud) as RectTransform;
            if(next!=root){Restore();root=next;}
            if(root==null||root.GetComponent<Canvas>()!=null)return false;
            // A descendant can explicitly ignore ancestor groups. Don't
            // suppress the original list if masking would be incomplete.
            foreach(var child in root.GetComponentsInChildren<CanvasGroup>(false))
                if(child.transform!=root&&child.ignoreParentGroups)return false;
            return true;
        }
        internal bool Hide()
        {
            if(root==null)return false;
            if(group==null)
            {
                group=root.GetComponent<CanvasGroup>();
                created=group==null;
                if(created)group=root.gameObject.AddComponent<CanvasGroup>();
                if(group==null)return false;
                alpha=group.alpha;blocks=group.blocksRaycasts;interactive=group.interactable;
            }
            group.alpha=0;group.blocksRaycasts=false;group.interactable=false;
            return true;
        }
        internal void Restore()
        {
            if(group!=null)
            {
                group.alpha=alpha;group.blocksRaycasts=blocks;group.interactable=interactive;
                if(created)UnityEngine.Object.Destroy(group);
            }
            root=null;group=null;created=false;
        }
        public void Dispose()=>Restore();
    }
}
