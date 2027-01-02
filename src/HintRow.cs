using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimModCore;
using ValheimModCore.UI;

namespace ValheimHUD
{
    // Native row is still owned and updated by KeyHints. Only presentation
    // state is changed; never replace the native binding/localization logic.
    internal sealed class HintRow : IDisposable
    {
        private const string PlateName="ValheimHUD hint plate";
        internal readonly RectTransform Root;
        private RectTransform backdrop;
        private readonly List<Graphic> graphics=new List<Graphic>();
        private readonly Dictionary<TMP_Text,TextStyle> textStyles=new Dictionary<TMP_Text,TextStyle>();
        private readonly Dictionary<Text,Color> legacyStyles=new Dictionary<Text,Color>();
        private readonly Dictionary<Image,Keycap> keycaps=new Dictionary<Image,Keycap>();
        private CanvasGroup veil;
        private bool addedVeil,blocks,interactable;
        private float originalAlpha;
        private Vector2 basePosition,lastPosition;
        private Vector3 baseScale,lastScale;
        private bool moved;
        private bool? gamepadStyle;
        private readonly Dictionary<CanvasGroup,float> ignoredGroups=new Dictionary<CanvasGroup,float>();
        private sealed class TextStyle
        {
            internal TMP_FontAsset Font;
            internal Material Material;
            internal Color Color;
            internal FontStyles Style;
        }
        private sealed class Keycap
        {
            internal RectTransform Plate;
            internal Color Color;
        }
        internal HintRow(RectTransform root){Root=root;}
        internal bool Active=>Root!=null&&Root.gameObject.activeInHierarchy;

        // A CanvasGroup does not alter SetActive, so the game still selects
        // the appropriate hints for input/context while they are hidden.
        internal void Hide()
        {
            if(Root==null)return;
            RestoreAppearance();
            if(veil==null)
            {
                veil=Root.GetComponent<CanvasGroup>();addedVeil=veil==null;
                if(addedVeil)veil=Root.gameObject.AddComponent<CanvasGroup>();
                originalAlpha=veil.alpha;blocks=veil.blocksRaycasts;interactable=veil.interactable;
            }
            veil.alpha=0;veil.blocksRaycasts=false;veil.interactable=false;
            // Some nested hint widgets ignore parent groups. Mask those
            // hint-only groups too without disabling their gameobjects.
            foreach(var group in Root.GetComponentsInChildren<CanvasGroup>(true))
                if(group!=veil&&group.ignoreParentGroups)
                {
                    if(!ignoredGroups.ContainsKey(group))ignoredGroups.Add(group,group.alpha);
                    group.alpha=0;
                }
        }
        private void Reveal()
        {
            foreach(var entry in ignoredGroups)
                if(entry.Key!=null&&entry.Key.alpha==0)entry.Key.alpha=entry.Value;
            ignoredGroups.Clear();
            if(veil==null)return;
            if(veil.alpha==0)veil.alpha=originalAlpha;
            if(!veil.blocksRaycasts)veil.blocksRaycasts=blocks;
            if(!veil.interactable)veil.interactable=interactable;
            if(addedVeil)UnityEngine.Object.Destroy(veil);
            veil=null;addedVeil=false;
        }
        internal void Vanilla(){Reveal();RestoreAppearance();}
        private static RectTransform Plate(Transform parent,string name)
        {
            var r=ModCore.UI.Panel(parent,name,Surface.Card,.96f,false);
            var e=r.gameObject.AddComponent<LayoutElement>();e.ignoreLayout=true;
            r.SetAsFirstSibling();return r;
        }
        private static bool IsOwn(Graphic g)
            =>g!=null&&(g.name==PlateName||g.name=="ValheimHUD keycap");
        private static bool Plain(string text)
        {
            if(string.IsNullOrEmpty(text)||text.IndexOf('<')>=0)return false;
            foreach(char c in text)if(char.IsSurrogate(c)||(c>='\uE000'&&c<='\uF8FF'))return false;
            return true;
        }
        private static bool Supports(TMP_FontAsset font,string text)
        {
            if(font==null||!Plain(text))return false;
            foreach(char c in text)if(!char.IsWhiteSpace(c)&&!font.HasCharacter(c))return false;
            return true;
        }
        private bool IsKeycap(Image image)
        {
            if(image==null||image.rectTransform==Root||image.sprite==null||image.color.a<.01f||IsOwn(image))return false;
            // A native keyboard cap is a small image with a single label
            // inside. Do not recolor a controller symbol or a whole row.
            if(!HintScreenBounds.Try(image.rectTransform,out var bounds)||bounds.height>Screen.height*.10f||
                bounds.width>bounds.height*6)return false;
            int texts=0;
            foreach(var t in image.GetComponentsInChildren<TMP_Text>(false))
            {
                if(!t.isActiveAndEnabled||string.IsNullOrEmpty(t.text))continue;
                if(!Plain(t.text))return false;
                texts++;
            }
            foreach(var t in image.GetComponentsInChildren<Text>(false))
                if(t.isActiveAndEnabled&&!string.IsNullOrEmpty(t.text))texts++;
            if(texts!=1)return false;
            foreach(var i in image.GetComponentsInChildren<Image>(false))
                if(i!=image&&i.isActiveAndEnabled&&!IsOwn(i)&&i.sprite!=null)return false;
            return true;
        }
        private bool InKeycap(Transform t)
        {
            foreach(var k in keycaps)
                if(k.Key!=null&&t.IsChildOf(k.Key.transform))return true;
            return false;
        }
        private void Style()
        {
            bool gamepad=ZInput.IsGamepadActive();
            if(gamepadStyle.HasValue&&gamepadStyle.Value!=gamepad)RestoreAppearance();
            gamepadStyle=gamepad;
            graphics.Clear();Root.GetComponentsInChildren(false,graphics);
            foreach(var g in graphics)
            {
                if(gamepad||!(g is Image image)||!g.isActiveAndEnabled||IsOwn(g))continue;
                if(!keycaps.TryGetValue(image,out var cap))
                {
                    if(!IsKeycap(image))continue;
                    cap=new Keycap{Color=image.color,Plate=Plate(image.transform,"ValheimHUD keycap")};
                    Ui.Stretch(cap.Plate);keycaps.Add(image,cap);
                }
                // Keep the native image's rect and preferred layout size.
                // A separate Core backplate means no native sprite swap.
                var c=image.color;
                if(c.a>.001f){cap.Color=c;c.a=0;image.color=c;}
            }
            var font=ModCore.UI.Theme.Font(TextRole.Body);
            var ink=ModCore.UI.C(Tone.Ink);var accent=ModCore.UI.C(Tone.Accent);
            foreach(var g in graphics)
            {
                if(g==null||!g.isActiveAndEnabled||IsOwn(g))continue;
                bool key=InKeycap(g.transform);
                Color tint=key?accent:ink;
                if(g is TMP_Text t)
                {
                    if(!textStyles.TryGetValue(t,out var s))
                    {
                        s=new TextStyle{Font=t.font,Material=t.fontSharedMaterial,Color=t.color,Style=t.fontStyle};
                        textStyles.Add(t,s);
                    }
                    // Special TMP sprites, rich tags and unsupported glyphs
                    // retain their native font/material (e.g. controller UI).
                    bool useTheme=!gamepad&&Supports(font,t.text);
                    var desired=useTheme?font:s.Font;
                    if(desired!=null&&t.font!=desired)t.font=desired;
                    var mat=useTheme?font.material:s.Material;
                    if(mat!=null&&t.fontSharedMaterial!=mat)t.fontSharedMaterial=mat;
                    if(useTheme)
                    {
                        var c=new Color(tint.r,tint.g,tint.b,s.Color.a);
                        if(t.color!=c)t.color=c;
                        var style=key?FontStyles.Bold:FontStyles.Normal;
                        if(t.fontStyle!=style)t.fontStyle=style;
                    }
                    else {if(t.color!=s.Color)t.color=s.Color;if(t.fontStyle!=s.Style)t.fontStyle=s.Style;}
                }
                else if(g is Text legacy)
                {
                    if(!legacyStyles.TryGetValue(legacy,out var c)){c=legacy.color;legacyStyles.Add(legacy,c);}
                    var color=new Color(tint.r,tint.g,tint.b,c.a);
                    if(legacy.color!=color)legacy.color=color;
                }
            }
        }
        private bool VisualBounds(out Rect bounds)
        {
            bounds=default;bool any=false;
            graphics.Clear();Root.GetComponentsInChildren(false,graphics);
            foreach(var g in graphics)
            {
                if(g==null||!g.isActiveAndEnabled||g.name==PlateName||g.color.a<.01f||g is TMP_SubMeshUI)continue;
                Rect b;
                if(g is TMP_Text t)
                {
                    if(string.IsNullOrWhiteSpace(t.text))continue;
                    var glyphs=t.textBounds;
                    // Text rects can span an entire layout group even when
                    // the visible label is short. Use actual glyph bounds.
                    if(glyphs.size.x>.1f&&glyphs.size.y>.1f)
                    {
                        if(!HintScreenBounds.Local(t.rectTransform,Rect.MinMaxRect(glyphs.min.x,glyphs.min.y,glyphs.max.x,glyphs.max.y),out b))continue;
                    }
                    else if(!HintScreenBounds.Try(t.rectTransform,out b))continue;
                }
                else if(g is Text legacy)
                {
                    if(string.IsNullOrWhiteSpace(legacy.text)||!HintScreenBounds.Try(legacy.rectTransform,out b))continue;
                }
                else if(!HintScreenBounds.Try(g.rectTransform,out b))continue;
                bounds=any?HintScreenBounds.Union(bounds,b):b;any=true;
            }
            return any;
        }
        private static Rect Inflate(Rect b,float x,float y)=>Rect.MinMaxRect(b.xMin-x,b.yMin-y,b.xMax+x,b.yMax+y);
        private void DrawBackdrop(Rect b)
        {
            if(backdrop==null)backdrop=Plate(Root,PlateName);
            var camera=HintScreenBounds.CameraFor(Root);
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(Root,b.min,camera,out var lo)||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(Root,b.max,camera,out var hi))
            {backdrop.gameObject.SetActive(false);return;}
            backdrop.gameObject.SetActive(true);
            Ui.Place(backdrop,Root.pivot,Vector2.zero,lo.x,lo.y,hi.x-lo.x,hi.y-lo.y);
        }
        private void RestorePosition()
        {
            if(!moved||Root==null)return;
            if((Root.anchoredPosition-lastPosition).sqrMagnitude<.01f)Root.anchoredPosition=basePosition;
            if((Root.localScale-lastScale).sqrMagnitude<.00001f)Root.localScale=baseScale;
            moved=false;
        }
        private void RememberPosition()
        {
            lastPosition=Root.anchoredPosition;lastScale=Root.localScale;moved=true;
        }
        internal bool Render(List<HintRect> obstacles,int scalePercent,out HintRect occupied)
        {
            occupied=default;Reveal();RestorePosition();
            if(!Active)return false;
            Style();
            if(!VisualBounds(out var bounds))
            {if(backdrop!=null)backdrop.gameObject.SetActive(false);return false;}
            float unit=Mathf.Max(.55f,Screen.height/1080f*ModCore.InterfaceScale);
            float margin=6*unit,padX=6*unit,padY=4*unit,gap=6*unit;
            var framed=Inflate(bounds,padX,padY);
            basePosition=Root.anchoredPosition;baseScale=Root.localScale;
            var native=HintScreenBounds.DockRect(framed);
            float fit=HintDockPolicy.Scale(scalePercent,framed.width,framed.height,Screen.width,Screen.height,margin);
            if(fit<1)
            {
                Root.localScale=new Vector3(baseScale.x*fit,baseScale.y*fit,baseScale.z);RememberPosition();
                if(!VisualBounds(out bounds))
                {
                    RestorePosition();
                    if(backdrop!=null)backdrop.gameObject.SetActive(false);
                    return false;
                }
                framed=Inflate(bounds,padX*fit,padY*fit);
            }
            var actual=HintScreenBounds.DockRect(framed);
            // Scale is measured before selecting a free lane. Retain the
            // native right/left/center alignment independently of root pivot.
            var desired=HintDockPolicy.PreserveAnchor(native,actual,Screen.width);
            if(!HintDockPolicy.TryDock(desired,Screen.width,Screen.height,margin,gap,obstacles,out var dock))
                dock=desired;
            if(Root.parent is RectTransform p)
            {
                var camera=HintScreenBounds.CameraFor(Root);
                if(RectTransformUtility.ScreenPointToLocalPointInRectangle(p,new Vector2(actual.X,actual.Y),camera,out var from)&&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(p,new Vector2(dock.X,dock.Y),camera,out var to))
                {
                    var shift=to-from;
                    if(shift.sqrMagnitude>.0001f)
                    {
                        Root.anchoredPosition+=shift;RememberPosition();
                        framed.position+=new Vector2(dock.X-actual.X,dock.Y-actual.Y);
                    }
                }
            }
            DrawBackdrop(framed);
            occupied=HintScreenBounds.DockRect(framed);return true;
        }
        private static void Remove(RectTransform r)
        {
            if(r==null)return;
            r.gameObject.SetActive(false);UnityEngine.Object.Destroy(r.gameObject);
        }
        private void RestoreAppearance()
        {
            RestorePosition();Remove(backdrop);backdrop=null;
            foreach(var p in keycaps)
            {
                if(p.Key!=null&&p.Key.color.a<.001f)p.Key.color=p.Value.Color;
                Remove(p.Value.Plate);
            }
            keycaps.Clear();
            foreach(var p in textStyles)
            {
                var t=p.Key;var s=p.Value;if(t==null)continue;
                if(s.Font!=null)t.font=s.Font;
                if(s.Material!=null)t.fontSharedMaterial=s.Material;
                t.color=s.Color;t.fontStyle=s.Style;
            }
            textStyles.Clear();
            foreach(var p in legacyStyles)if(p.Key!=null)p.Key.color=p.Value;
            legacyStyles.Clear();graphics.Clear();gamepadStyle=null;
        }
        public void Dispose()=>Vanilla();
    }
}
