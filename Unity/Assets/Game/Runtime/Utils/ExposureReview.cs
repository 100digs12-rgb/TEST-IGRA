#if ABYSS_QA
using UnityEngine;

namespace Abyss
{
    public sealed partial class GameApp
    {
        Texture2D luminance;
        RenderTexture lightMeter;
        float brightest,maxWhite,rise,previousY;
        int scanned;
        void CheckGlare()
        {
            if(suite!="fire" && suite!="beam" && suite!="showcase" && suite!="gallery" && suite!="factory" &&
               suite!="magic" && suite!="lift" && suite!="hands" && suite!="shaders")return;
            const int w=80,h=45;
            if(!lightMeter)
            {
                lightMeter=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32);
                luminance=new Texture2D(w,h,TextureFormat.RGBA32,false);
            }
            var was=RenderTexture.active;
            Graphics.Blit(reviewTarget,lightMeter);
            RenderTexture.active=lightMeter;
            luminance.ReadPixels(new Rect(0,0,w,h),0,0,false);
            RenderTexture.active=was;
            var bytes=luminance.GetRawTextureData<Color32>();
            int sum=0,white=0;
            foreach(var x in bytes)
            {
                sum+=x.r*54+x.g*183+x.b*19;
                if(x.r>=225 && x.g>=225 && x.b>=225)white++;
            }
            float mean=sum/(w*h*255f*256),fraction=white/(float)(w*h);
            if(scanned>0)rise=Mathf.Max(mean-previousY,rise);
            previousY=mean;scanned++;
            brightest=Mathf.Max(mean,brightest);
            maxWhite=Mathf.Max(fraction,maxWhite);
            if(fraction>.12f || mean>.79f)
            {
                Shot("Glare-"+scanned);
                Require(false,$"Светлый кадр {scanned} белые {fraction:P2}, яркость {mean:P1}");
            }
        }
        void ReportGlare()
        {
            if(scanned==0)return;
            Debug.Log($"ABYSS Light | images={scanned}, peak={brightest:F4}, white={maxWhite:F4}, step={rise:F4}");
            lightMeter.Release();Destroy(lightMeter);Destroy(luminance);
        }
    }
}
#endif
