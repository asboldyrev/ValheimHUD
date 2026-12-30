using System;
using UnityEngine;

namespace ValheimHUD
{
    // Do not copy the vanilla power Image's color/material: the vanilla UI
    // encodes cooldown in the alpha channel of a specialized shader. A
    // normal Image must always keep its alpha opaque.
    internal sealed class GuardianPowerArt : IDisposable
    {
        private Sprite source,gray;
        private Texture2D texture;
        private bool attempted;

        internal Sprite Get(Sprite original,bool coolingDown,out Color tint)
        {
            if(source!=original)
            {
                Dispose();source=original;
            }
            tint=Color.white;
            if(!coolingDown||source==null)return source;
            if(!attempted)
            {
                attempted=true;
                try { gray=CreateGray(source,out texture); }
                catch(Exception e)
                {
                    if(texture!=null)UnityEngine.Object.Destroy(texture);
                    texture=null;
                    Debug.LogWarning("ValheimHUD guardian icon grayscale fallback: "+e.Message);
                }
            }
            if(gray!=null)return gray;
            // Keep the original icon visible even on an unsupported graphics device.
            tint=new Color(.65f,.65f,.65f,1);
            return source;
        }

        private static Sprite CreateGray(Sprite sprite,out Texture2D output)
        {
            output=null;
            var tex=sprite.texture;
            var uv=sprite.uv;
            var vertices=sprite.vertices;
            var tris=sprite.triangles;
            if(tex==null||uv.Length==0||uv.Length!=vertices.Length||tris.Length<3)
                throw new InvalidOperationException("Guardian sprite has no readable geometry");

            // Read only the icon's source rectangle from the GPU. The Sprite
            // may be non-readable, trimmed or atlas-rotated; reconstruct
            // its original geometry from vertices and UVs, not atlas guesses.
            float minX=1,minY=1,maxX=0,maxY=0;
            foreach(var p in uv)
            {
                minX=Mathf.Min(minX,p.x);minY=Mathf.Min(minY,p.y);
                maxX=Mathf.Max(maxX,p.x);maxY=Mathf.Max(maxY,p.y);
            }
            int x0=Mathf.Clamp(Mathf.FloorToInt(minX*tex.width),0,tex.width-1);
            int y0=Mathf.Clamp(Mathf.FloorToInt(minY*tex.height),0,tex.height-1);
            int x1=Mathf.Clamp(Mathf.CeilToInt(maxX*tex.width),x0+1,tex.width);
            int y1=Mathf.Clamp(Mathf.CeilToInt(maxY*tex.height),y0+1,tex.height);
            int cw=x1-x0,ch=y1-y0;
            var previous=RenderTexture.active;
            RenderTexture rt=null;
            Texture2D read=null;
            Color32[] pixels;
            try
            {
                rt=RenderTexture.GetTemporary(cw,ch,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default);
                Graphics.Blit(tex,rt,new Vector2((float)cw/tex.width,(float)ch/tex.height),
                    new Vector2((float)x0/tex.width,(float)y0/tex.height));
                RenderTexture.active=rt;
                read=new Texture2D(cw,ch,TextureFormat.RGBA32,false);
                read.ReadPixels(new Rect(0,0,cw,ch),0,0,false);read.Apply(false,false);
                pixels=read.GetPixels32();
            }
            finally
            {
                RenderTexture.active=previous;
                if(rt!=null)RenderTexture.ReleaseTemporary(rt);
                if(read!=null)UnityEngine.Object.Destroy(read);
            }
            var rect=sprite.rect;
            float scale=Mathf.Min(1,128f/Mathf.Max(rect.width,rect.height));
            int w=Mathf.Max(1,Mathf.RoundToInt(rect.width*scale)),h=Mathf.Max(1,Mathf.RoundToInt(rect.height*scale));
            for(int i=0;i<vertices.Length;i++)
                vertices[i]=vertices[i]*sprite.pixelsPerUnit+sprite.pivot;

            var result=new Color32[w*h];bool hasVisiblePixel=false;
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                var point=new Vector2((x+.5f)*rect.width/w,(y+.5f)*rect.height/h);
                for(int t=0;t+2<tris.Length;t+=3)
                {
                    int ia=tris[t],ib=tris[t+1],ic=tris[t+2];
                    var a=vertices[ia];var ab=vertices[ib]-a;var ac=vertices[ic]-a;var ap=point-a;
                    float det=Cross(ab,ac);
                    if(Mathf.Abs(det)<.00001f)continue;
                    float u=Cross(ap,ac)/det,v=Cross(ab,ap)/det;
                    if(u<-.00001f||v<-.00001f||u+v>1.00001f)continue;
                    var sample=uv[ia]+(uv[ib]-uv[ia])*u+(uv[ic]-uv[ia])*v;
                    int sx=Mathf.Clamp(Mathf.FloorToInt(sample.x*tex.width)-x0,0,cw-1);
                    int sy=Mathf.Clamp(Mathf.FloorToInt(sample.y*tex.height)-y0,0,ch-1);
                    var p=pixels[sy*cw+sx];
                    // Slightly lift the luminance of dark red/blue power art.
                    int luminance=(54*p.r+183*p.g+19*p.b+128)>>8;
                    byte gray=(byte)Mathf.Clamp(Mathf.RoundToInt(luminance*.85f+24f),0,255);
                    result[y*w+x]=new Color32(gray,gray,gray,p.a);
                    hasVisiblePixel|=p.a>0;
                    break;
                }
            }
            if(!hasVisiblePixel)throw new InvalidOperationException("Guardian icon readback was transparent");
            output=new Texture2D(w,h,TextureFormat.RGBA32,false);
            output.name="ValheimHUD guardian cooldown";
            output.wrapMode=TextureWrapMode.Clamp;output.filterMode=FilterMode.Bilinear;
            output.SetPixels32(result);output.Apply(false,true);
            var icon=Sprite.Create(output,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            if(icon==null)throw new InvalidOperationException("Could not build cooldown sprite");
            return icon;
        }
        private static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;

        public void Dispose()
        {
            if(gray!=null)UnityEngine.Object.Destroy(gray);
            if(texture!=null)UnityEngine.Object.Destroy(texture);
            source=null;gray=null;texture=null;attempted=false;
        }
    }
}
