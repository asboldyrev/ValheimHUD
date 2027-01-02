using UnityEngine;

namespace ValheimHUD
{
    internal static class HintScreenBounds
    {
        internal static Camera CameraFor(RectTransform rect)
        {
            var canvas=rect.GetComponentInParent<Canvas>();
            return canvas==null||canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        }
        internal static bool Try(RectTransform rect,out Rect bounds)
        {
            bounds=default;
            if(rect==null||!rect.gameObject.activeInHierarchy)return false;
            var canvas=rect.GetComponentInParent<Canvas>();
            if(canvas==null||!canvas.isActiveAndEnabled)return false;
            return Local(rect,rect.rect,out bounds);
        }
        internal static bool Local(RectTransform rect,Rect area,out Rect bounds)
        {
            bounds=default;
            if(rect==null)return false;
            var camera=CameraFor(rect);
            var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);
            var max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
            for(int i=0;i<4;i++)
            {
                var world=rect.TransformPoint(new Vector3((i&1)==0?area.xMin:area.xMax,(i&2)==0?area.yMin:area.yMax,0));
                var point=RectTransformUtility.WorldToScreenPoint(camera,world);
                min=Vector2.Min(min,point);max=Vector2.Max(max,point);
            }
            if(!MeterValue.Finite(min.x)||!MeterValue.Finite(min.y)||!MeterValue.Finite(max.x)||!MeterValue.Finite(max.y)||
                max.x-min.x<.1f||max.y-min.y<.1f)return false;
            bounds=Rect.MinMaxRect(min.x,min.y,max.x,max.y);return true;
        }
        internal static Rect Union(Rect a,Rect b)=>Rect.MinMaxRect(Mathf.Min(a.xMin,b.xMin),Mathf.Min(a.yMin,b.yMin),
            Mathf.Max(a.xMax,b.xMax),Mathf.Max(a.yMax,b.yMax));
        internal static HintRect DockRect(Rect r)=>new HintRect(r.xMin,r.yMin,r.width,r.height);
    }
}
