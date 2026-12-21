using UnityEngine;
using static UnityEngine.Mathf;

namespace Abyss
{
    public sealed partial class WorldView
    {
        Texture2D wearMap,lampCookie;

        void ApplyCookies()
        {
            foreach(var lamp in lights)
            {
                if(!lamp || lamp.type!=LightType.Spot)continue;
                if(app.Config.lightCookies && !lampCookie)lampCookie=MakeCookie();
                lamp.cookie=app.Config.lightCookies?lampCookie:null;
            }
        }

        // All the hanging lights share one soft, ribbed shade in the URP cookie atlas.
        static Texture2D MakeCookie()
        {
            const int size=128;
            var map=new Texture2D(size,size,TextureFormat.RGBA32,false,true)
                {name="Переплёт фонаря",wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=(x+.5f)*2/size-1,v=(y+.5f)*2/size-1;
                float r=Sqrt(u*u+v*v);
                float bars=Min(Abs(u),Abs(v));
                float spokes=1-SmoothStep(0,1,InverseLerp(.008f,.072f,bars));
                float rim=Exp(-690*(r-.41f)*(r-.41f));
                float shade=(.35f*spokes+.22f*rim)*Clamp01((r-.055f)*11);
                byte value=(byte)RoundToInt(255*(1-shade));
                pixels[y*size+x]=new Color32(value,value,value,255);
            }
            map.SetPixels32(pixels);map.Apply(false,true);
            return map;
        }

        // Deterministic tile of grain, pitting and hairline scratches. Mips suppress distant shimmer.
        static Texture2D MakeWearMap()
        {
            const int size=256;
            var random=new System.Random(3327);
            var map=new Texture2D(size,size,TextureFormat.RGBA32,true,true)
                {name="Потёртости",wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
            var pixels=new Color32[size*size];
            for(int i=0;i<pixels.Length;i++)
                pixels[i]=new Color32((byte)random.Next(60,196),0,0,255);
            for(int i=0;i<680;i++)
            {
                float x=random.Next(size),y=random.Next(size);
                float angle=(float)random.NextDouble()*PI;
                int length=i<180?random.Next(6,39):1;
                int radius=length==1?random.Next(1,6):1;
                for(int j=0;j<length;j++)
                {
                    int cx=RoundToInt(x+j*Cos(angle)),cy=RoundToInt(y+j*Sin(angle));
                    for(int b=-radius;b<=radius;b++)
                    for(int a=-radius;a<=radius;a++)
                    {
                        int k=((cy+b+size)%size)*size+(cx+a+size)%size;
                        float weight=1-(a*a+b*b)/(radius*radius+.25f);
                        if(length==1)pixels[k].g=(byte)Max(pixels[k].g,weight*215);
                        else pixels[k].b=(byte)Max(pixels[k].b,weight*255);
                    }
                }
            }
            map.SetPixels32(pixels);map.Apply(true,true);
            return map;
        }
    }
}
