using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimHUD
{
    // Discover the native HUD on demand; no modification to its transforms.
    internal sealed class HudAnchor
    {
        private static readonly FieldInfo SmallImage = AccessTools.Field(typeof(Minimap), "m_mapImageSmall");
        private static readonly FieldInfo BuffRoot = AccessTools.Field(typeof(Hud), "m_statusEffectListRoot");
        private static readonly FieldInfo Loading = AccessTools.Field(typeof(Hud), "m_loadingScreen");
        private readonly Vector3[] corners = new Vector3[4];
        internal bool TryGet(bool useVanillaBuffs, out Rect map, out float? buffBottom)
        {
            map = default; buffBottom = null;
            var hud = Hud.instance;
            var mini = Minimap.instance;
            if (hud == null || mini == null || !hud.isActiveAndEnabled ||
                mini.m_mode != Minimap.MapMode.Small) return false;
            var loading = Loading?.GetValue(hud);
            if (loading is GameObject go && go.activeInHierarchy) return false;
            if (loading is Component comp && comp.gameObject.activeInHierarchy) return false;
            var image = SmallImage?.GetValue(mini) as RawImage;
            if (image == null || !image.isActiveAndEnabled || image.canvasRenderer.cull ||
                !Bounds(image.rectTransform, out map)) return false;
            var root = BuffRoot?.GetValue(hud) as RectTransform;
            if (!useVanillaBuffs || root == null || !root.gameObject.activeInHierarchy) return true;
            // Each active effect is a child of this native container. Ignore
            // inactive templates and use actual rendered widget bounds.
            for (int i = 0; i < root.childCount; i++)
            {
                var child = root.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeInHierarchy || !Bounds(child, out var rect)) continue;
                if (rect.width < 1 || rect.height < 1) continue;
                if (rect.xMax < 0 || rect.xMin >= map.xMin || rect.yMax < map.yMin ||
                    rect.yMin > Screen.height) continue;
                buffBottom = buffBottom.HasValue ? Math.Min(buffBottom.Value, rect.yMin) : rect.yMin;
            }
            return true;
        }
        private bool Bounds(RectTransform rect, out Rect bounds)
        {
            bounds = default;
            var canvas = rect.GetComponentInParent<Canvas>();
            if (canvas == null || !canvas.isActiveAndEnabled) return false;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            rect.GetWorldCorners(corners);
            var min = new Vector2(float.PositiveInfinity,float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity,float.NegativeInfinity);
            foreach (var corner in corners)
            {
                var p = RectTransformUtility.WorldToScreenPoint(camera,corner);
                min = Vector2.Min(min,p); max = Vector2.Max(max,p);
            }
            bounds = Rect.MinMaxRect(min.x,min.y,max.x,max.y);
            return bounds.width > 0 && bounds.height > 0;
        }
    }
}
